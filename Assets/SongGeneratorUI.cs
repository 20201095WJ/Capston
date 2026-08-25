using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SongGeneratorUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject popupPanel;
    public TMP_InputField urlInputField;
    public Button startButton;
    public Button closeButton;
    public TMP_Text statusText;
    public TMP_Text tipText;
    public RawImage spectrogramImage;

    [Header("Paths")]
    public string pythonExecutable = "python";

    [Header("Generation")]
    [Tooltip("파이썬 프로세스 최대 대기 시간(초)")]
    public int generationTimeoutSeconds = 180;

    private const string ResultPrefix = "GEN_RESULT_JSON:";

    private string PythonScriptPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName,
        "Ai", "generator.py");

    private string BaseSongsPath => Path.Combine(Application.streamingAssetsPath, "Songs");

    void Start()
    {
        if (popupPanel == null)
        {
            return;
        }

        CenterPopup();
        popupPanel.SetActive(false);
    }

    public void OpenPopup()
    {
        CenterPopup();

        popupPanel.SetActive(true);
        if (urlInputField != null) urlInputField.gameObject.SetActive(true);
        if (startButton != null) startButton.gameObject.SetActive(true);
        if (statusText != null) statusText.text = "URL 또는 MP3 경로를 입력하세요.";
        if (spectrogramImage != null) spectrogramImage.gameObject.SetActive(false);
        if (tipText != null) tipText.gameObject.SetActive(false);
        if (closeButton != null) closeButton.gameObject.SetActive(false);
        if (urlInputField != null) urlInputField.text = string.Empty;
        SetControlsInteractive(true);
        if (startButton != null) startButton.interactable = false;
    }

    public async void StartGeneratingSong()
    {
        if (urlInputField == null || statusText == null)
        {
            return;
        }

        string input = urlInputField.text.Trim();
        if (string.IsNullOrEmpty(input))
        {
            statusText.text = "입력값이 비어 있습니다.";
            return;
        }

        startButton.interactable = false;
        if (urlInputField != null)
        {
            urlInputField.interactable = false;
        }

        if (spectrogramImage != null)
        {
            spectrogramImage.gameObject.SetActive(false);
        }

        if (tipText != null)
        {
            tipText.gameObject.SetActive(false);
        }

        if (closeButton != null)
        {
            closeButton.gameObject.SetActive(false);
        }

        if (statusText != null)
        {
            statusText.text = "노래 생성이 진행 중입니다...";
        }

        GenerationResult result = await RunPythonAsync(input);

        if (!result.Success)
        {
            if (statusText != null)
            {
                statusText.text = $"생성 실패: {result.Message}";
            }

            SetControlsInteractive(true);
            if (startButton != null)
            {
                startButton.interactable = true;
            }

            return;
        }

        if (statusText != null)
        {
            statusText.text = $"생성 완료: {result.SongTitle} ({result.NoteCount}개)";
        }

        if (startButton != null)
        {
            startButton.interactable = false;
        }

        if (closeButton != null)
        {
            closeButton.gameObject.SetActive(true);
        }

        if (tipText != null)
        {
            tipText.text = "분석이 완료되었습니다. 닫은 뒤 목록에서 새 곡을 선택하세요.\n" +
                "파랑(시안) 세로선은 일반 노트, 노랑 선/영역은 롱노트 시작 및 지속 구간입니다.";
            tipText.gameObject.SetActive(true);
        }

        string newest = result.SongFolder;
        if (string.IsNullOrWhiteSpace(newest))
        {
            newest = GetNewestFolder(BaseSongsPath);
        }

        if (newest != null)
        {
            LoadImage(Path.Combine(newest, "spectrogram.png"));
        }

        SetControlsInteractive(false);
    }

    public void ClosePopup()
    {
        if (popupPanel != null) popupPanel.SetActive(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SetControlsInteractive(bool interactive)
    {
        if (urlInputField != null) urlInputField.interactable = interactive;
        if (startButton != null) startButton.interactable = interactive;
    }

    private async Task<GenerationResult> RunPythonAsync(string input)
    {
        return await Task.Run(() =>
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(pythonExecutable,
                    $"\"{PythonScriptPath}\" \"{input}\"")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(PythonScriptPath)
                };
                psi.EnvironmentVariables["CAPST_SONG_DIR"] = BaseSongsPath;

                using (var p = new Process())
                {
                    p.StartInfo = psi;
                    if (!p.Start())
                    {
                        return new GenerationResult(false, null, string.Empty, 0, 0, "파이썬 프로세스 실행 실패");
                    }

                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    bool exited = p.WaitForExit(Mathf.Max(1, generationTimeoutSeconds) * 1000);

                    if (!exited)
                    {
                        try
                        {
                            p.Kill();
                        }
                        catch
                        {
                            // ignore kill failure on already closed process
                        }

                        return new GenerationResult(false, null, string.Empty, 0, 0,
                            $"생성 시간이 초과되었습니다. ({generationTimeoutSeconds}초)");
                    }

                    if (p.ExitCode != 0)
                    {
                        string message = string.IsNullOrWhiteSpace(stderr)
                            ? "파이썬 스크립트 실행 오류"
                            : NormalizeErrorMessage(stderr.Trim());
                        return new GenerationResult(false, null, string.Empty, 0, 0, message);
                    }

                    GeneratorResultPayload payload = ParseGeneratorResult(stdout);
                    if (payload == null)
                    {
                        return new GenerationResult(false, null, "결과 파싱 실패", 0, 0,
                            "GEN_RESULT_JSON 응답이 없습니다. 에러 로그: " + GetErrorLogPath());
                    }

                    if (!string.Equals(payload.status, "ok", StringComparison.OrdinalIgnoreCase))
                    {
                        return new GenerationResult(false, payload.songFolder, payload.songTitle ?? string.Empty,
                            payload.noteCount, payload.holdCount, payload.message ?? "생성 실패");
                    }

                    return new GenerationResult(true, payload.songFolder, payload.songTitle ?? string.Empty,
                        payload.noteCount, payload.holdCount,
                        payload.message ?? string.Empty);
                }
            }
            catch (Exception ex)
            {
                return new GenerationResult(false, null, string.Empty, 0, 0,
                    ex.Message);
            }
        });
    }

    private GeneratorResultPayload ParseGeneratorResult(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return null;

        int markerIndex = output.LastIndexOf(ResultPrefix, StringComparison.Ordinal);
        if (markerIndex < 0) return null;

        string json = output[(markerIndex + ResultPrefix.Length)..].Trim();
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonUtility.FromJson<GeneratorResultPayload>(json);
        }
        catch
        {
            return null;
        }
    }

    private string NormalizeErrorMessage(string stderr)
    {
        if (stderr.Contains("HTTP Error 403") || stderr.Contains("unable to download video data"))
        {
            return "YouTube 다운로드가 403(Forbidden)로 차단되어 실패했습니다. 링크를 다시 확인하거나, 로컬 MP3로 시도해 보세요.";
        }

        if (stderr.Contains("ModuleNotFoundError"))
        {
            return "Python 모듈이 없습니다. requirements.txt 의 패키지를 설치해 주세요.";
        }

        if (stderr.Contains("Could not find a version"))
        {
            return "yt-dlp 또는 ffmpeg/의존 패키지 환경이 맞지 않습니다.";
        }

        return stderr;
    }

    private string GetErrorLogPath()
    {
        return Path.Combine(BaseSongsPath, "파이썬_에러로그.txt");
    }

    private void LoadImage(string path)
    {
        if (!File.Exists(path) || spectrogramImage == null) return;

        byte[] data = File.ReadAllBytes(path);
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(data);
        spectrogramImage.texture = tex;
        spectrogramImage.gameObject.SetActive(true);
    }

    private string GetNewestFolder(string root)
    {
        if (!Directory.Exists(root)) return null;

        DirectoryInfo[] dirs = new DirectoryInfo(root).GetDirectories();
        if (dirs.Length == 0) return null;

        Array.Sort(dirs, (a, b) => b.LastWriteTime.CompareTo(a.LastWriteTime));
        return dirs[0].FullName;
    }

    private void CenterPopup()
    {
        if (popupPanel == null) return;

        RectTransform popupRect = popupPanel.GetComponent<RectTransform>();
        if (popupRect == null) return;

        Canvas parentCanvas = popupRect.GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            popupRect.SetParent(parentCanvas.transform, false);
        }

        popupRect.SetAsLastSibling();
        popupRect.anchorMin = Vector2.zero;
        popupRect.anchorMax = Vector2.one;
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.offsetMin = Vector2.zero;
        popupRect.offsetMax = Vector2.zero;
        popupRect.anchoredPosition = Vector2.zero;
        popupRect.sizeDelta = Vector2.zero;
    }

    [Serializable]
    private class GeneratorResultPayload
    {
        public string status;
        public string songFolder;
        public string songTitle;
        public int noteCount;
        public int holdCount;
        public string message;
        public string source;
    }

    private class GenerationResult
    {
        public bool Success;
        public string SongFolder;
        public string SongTitle;
        public int NoteCount;
        public int HoldCount;
        public string Message;

        public GenerationResult(bool success, string songFolder, string songTitle, int noteCount, int holdCount, string message)
        {
            Success = success;
            SongFolder = songFolder;
            SongTitle = songTitle;
            NoteCount = noteCount;
            HoldCount = holdCount;
            Message = message;
        }
    }
}
