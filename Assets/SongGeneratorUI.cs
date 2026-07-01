using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class SongGeneratorUI : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject popupPanel;
    public TMP_InputField urlInputField;
    public Button startButton;
    public Button closeButton;
    public TMP_Text statusText;
    public TMP_Text tipText; // [추가됨] 팁 안내 문구를 연결할 변수
    public RawImage spectrogramImage;

    [Header("경로 설정")]
    public string pythonScriptPath = @"C:\Users\swsx1\OneDrive\바탕 화면\20201095OSUPROJECT\generator.py";
    public string baseSongsPath = @"C:\Users\swsx1\CapSt\Assets\StreamingAssets\Songs";

    void Start()
    {
        if (popupPanel != null) popupPanel.SetActive(false);
    }

    public void OpenPopup()
    {
        popupPanel.SetActive(true);
        urlInputField.gameObject.SetActive(true);
        startButton.gameObject.SetActive(true);
        statusText.text = "URL 또는 MP3 경로를 입력하세요.";
        if (spectrogramImage != null) spectrogramImage.gameObject.SetActive(false);
        if (tipText != null) tipText.gameObject.SetActive(false); // [추가됨] 처음엔 팁 문구 숨기기
        closeButton.gameObject.SetActive(false);
    }

    public async void StartGeneratingSong()
    {
        string input = urlInputField.text.Trim();
        if (string.IsNullOrEmpty(input)) return;

        urlInputField.gameObject.SetActive(false);
        startButton.gameObject.SetActive(false);
        if (spectrogramImage != null) spectrogramImage.gameObject.SetActive(true);
        if (tipText != null) tipText.gameObject.SetActive(false); // [추가됨] 분석 중일 때도 팁 문구 숨기기
        statusText.text = "다운로드 및 분석 중...";

        await RunPythonAsync(input);

        // --- 분석 완료 후 ---
        statusText.text = "다운로드가 완료되었습니다!";
        closeButton.gameObject.SetActive(true);

        // [추가됨] 분석이 끝나면 팁 문구를 화면에 켭니다!
        if (tipText != null) tipText.gameObject.SetActive(true);

        string newest = GetNewestFolder(baseSongsPath);
        if (newest != null) LoadImage(Path.Combine(newest, "spectrogram.png"));
    }

    private Task RunPythonAsync(string input)
    {
        return Task.Run(() =>
        {
            ProcessStartInfo psi = new ProcessStartInfo("python", $"\"{pythonScriptPath}\" \"{input}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            };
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
}