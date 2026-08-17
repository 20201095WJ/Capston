using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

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
    }

    public async void StartGeneratingSong()
    {
        if (urlInputField == null) return;

        string input = urlInputField.text.Trim();
        if (string.IsNullOrEmpty(input)) return;

        urlInputField.gameObject.SetActive(false);
        if (startButton != null) startButton.gameObject.SetActive(false);
        if (spectrogramImage != null) spectrogramImage.gameObject.SetActive(true);
        if (tipText != null) tipText.gameObject.SetActive(false);
        if (statusText != null) statusText.text = "노래 생성이 진행 중입니다...";

        await RunPythonAsync(input);

        if (statusText != null) statusText.text = "노래 생성이 완료되었습니다!";
        if (closeButton != null) closeButton.gameObject.SetActive(true);
        if (tipText != null) tipText.gameObject.SetActive(true);

        string newest = GetNewestFolder(BaseSongsPath);
        if (newest != null) LoadImage(Path.Combine(newest, "spectrogram.png"));
    }

    private Task RunPythonAsync(string input)
    {
        return Task.Run(() =>
        {
            ProcessStartInfo psi = new ProcessStartInfo(pythonExecutable,
                $"\"{PythonScriptPath}\" \"{input}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(PythonScriptPath)
            };
            psi.EnvironmentVariables["CAPST_SONG_DIR"] = BaseSongsPath;
            using (var p = Process.Start(psi)) { p.WaitForExit(); }
        });
    }

    private void LoadImage(string path)
    {
        if (!File.Exists(path) || spectrogramImage == null) return;
        byte[] data = File.ReadAllBytes(path);
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(data);
        spectrogramImage.texture = tex;
    }

    private string GetNewestFolder(string root)
    {
        if (!Directory.Exists(root)) return null;
        var dirs = new DirectoryInfo(root).GetDirectories();
        if (dirs.Length == 0) return null;
        System.Array.Sort(dirs, (a, b) => b.LastWriteTime.CompareTo(a.LastWriteTime));
        return dirs[0].FullName;
    }

    public void ClosePopup()
    {
        if (popupPanel != null) popupPanel.SetActive(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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
}
