using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class SongSelectManager : MonoBehaviour
{
    // 다른 씬으로 넘어갈 때 곡 이름을 전달하기 위한 전역 변수
    public static string SelectedSongFolderName = "";

    [Header("UI 연결")]
    public Transform contentPanel;          // Scroll View 안의 Content
    public GameObject songButtonPrefab;     // 아까 만든 버튼 프리팹

    [Header("곡 정보 UI")]
    public TextMeshProUGUI titleText;       // [수정됨] 일반 Text에서 TextMeshProUGUI로 변경
    public RawImage spectrogramImage;       // 멜스펙트로그램 띄울 이미지
    public Button startButton;              // 게임 시작 버튼

    private string currentSongPath = "";
    private string pendingDeleteFolderName = "";
    private string pendingDeleteFolderPath = "";
    private GameObject deleteConfirmModal;
    private TMP_Text deleteConfirmText;

    void Start()
    {
        startButton.interactable = false; // 처음에 곡을 선택하기 전까진 시작 버튼 비활성화
        if (titleText != null) titleText.text = "곡을 선택해주세요";
        BuildDeleteConfirmModal();
        LoadSongList();
    }

    void LoadSongList()
    {
        string songsDirectory = Path.Combine(Application.streamingAssetsPath, "Songs");

        if (!Directory.Exists(songsDirectory))
        {
            ClearSongList();
            return;
        }

        ClearSongList();

        string[] directories = Directory.GetDirectories(songsDirectory);
        System.Array.Sort(directories);

        for (int index = 0; index < directories.Length; index++)
        {
            string dir = directories[index];
            string songName = new DirectoryInfo(dir).Name;

            // 1. 버튼 생성
            GameObject newBtnObj = Instantiate(songButtonPrefab, contentPanel);

            // 2. 버튼 텍스트 변경 (TextMeshPro 호환)
            TextMeshProUGUI btnText = newBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                btnText.text = songName;
            }
            else
            {
                // 혹시 버튼 프리팹이 예전 버전의 일반 Text를 쓰고 있을 경우를 대비한 안전장치
                Text oldText = newBtnObj.GetComponentInChildren<Text>();
                if (oldText != null) oldText.text = songName;
            }

            SongButtonSelector selector = newBtnObj.GetComponent<SongButtonSelector>();
            if (selector != null)
            {
                selector.SetSongFolderName(songName);
            }

            // 3. 버튼 클릭 이벤트 연결
            Button btn = newBtnObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.interactable = false;
                btn.onClick.RemoveAllListeners();
            }

            string capturedSongName = songName;
            string capturedPath = dir;
            BuildSongSelectButton(newBtnObj, capturedSongName, capturedPath);
            BuildDeleteButton(newBtnObj, capturedSongName, capturedPath);
        }

        if (contentPanel == null) return;

        if (contentPanel.childCount == 0 && titleText != null)
        {
            titleText.text = "곡을 선택해주세요";
        }
    }

    // 버튼을 클릭했을 때 실행되는 함수
    void OnSongButtonClicked(string songName, string fullPath)
    {
        SelectedSongFolderName = songName;
        currentSongPath = fullPath;
        PlayerPrefs.SetString("SelectedSong", songName);
        PlayerPrefs.Save();

        // 제목 업데이트
        if (titleText != null) titleText.text = songName;

        // 스펙트로그램 이미지 불러오기
        LoadSpectrogram();

        // 시작 버튼 활성화
        startButton.interactable = true;
    }

    void LoadSpectrogram()
    {
        string imagePath = Path.Combine(currentSongPath, "spectrogram.png");

        if (File.Exists(imagePath))
        {
            byte[] fileData = File.ReadAllBytes(imagePath);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(fileData);

            spectrogramImage.texture = tex;
            spectrogramImage.color = Color.white; // 투명도 원상복구
        }
        else
        {
            Debug.LogWarning("스펙트로그램 이미지가 없습니다: " + imagePath);
            spectrogramImage.color = new Color(0, 0, 0, 0); // 없으면 투명하게 처리
            spectrogramImage.texture = null;
        }
    }

    // Start 버튼의 OnClick 이벤트에 연결할 함수
    public void GoToInGameScene()
    {
        // 원준님의 실제 인게임 씬 이름("SampleScene")을 입력하세요.
        SceneManager.LoadScene("SampleScene");
    }

    private void BuildSongSelectButton(GameObject item, string songName, string fullPath)
    {
        if (item == null) return;

        GameObject selectButtonObject = new GameObject("SelectButton", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(Button));
        selectButtonObject.transform.SetParent(item.transform, false);

        RectTransform selectRect = selectButtonObject.GetComponent<RectTransform>();
        selectRect.anchorMin = Vector2.zero;
        selectRect.anchorMax = Vector2.one;
        selectRect.offsetMin = new Vector2(8f, 8f);
        selectRect.offsetMax = new Vector2(-72f, -8f);

        Image selectBackground = selectButtonObject.GetComponent<Image>();
        selectBackground.color = new Color(0, 0, 0, 0f);

        Button selectButton = selectButtonObject.GetComponent<Button>();
        selectButton.targetGraphic = selectBackground;
        selectButton.colors = SongSelectUi.Colors(Color.clear, new Color(1f, 1f, 1f, 0.05f),
            new Color(1f, 1f, 1f, 0.1f), new Color(1f, 1f, 1f, 0.08f), Color.clear);
        selectButton.onClick.AddListener(() => OnSongButtonClicked(songName, fullPath));
    }

    private void BuildDeleteButton(GameObject item, string songName, string fullPath)
    {
        if (item == null) return;

        GameObject deleteButtonObject = new GameObject("DeleteButton", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(Button));
        deleteButtonObject.transform.SetParent(item.transform, false);

        RectTransform deleteRect = deleteButtonObject.GetComponent<RectTransform>();
        deleteRect.anchorMin = deleteRect.anchorMax = deleteRect.pivot = new Vector2(1f, 1f);
        deleteRect.anchoredPosition = new Vector2(-10f, -10f);
        deleteRect.sizeDelta = new Vector2(54f, 34f);

        Image background = deleteButtonObject.GetComponent<Image>();
        background.color = SongSelectUi.Danger400;

        Button deleteButton = deleteButtonObject.GetComponent<Button>();
        deleteButton.targetGraphic = background;
        deleteButton.colors = SongSelectUi.Colors(SongSelectUi.Danger400, SongSelectUi.Warning400, SongSelectUi.Warning400,
            SongSelectUi.Warning400, SongSelectUi.Stage700);
        deleteButton.onClick.AddListener(() => { RequestDeleteSong(songName, fullPath); });

        TextMeshProUGUI deleteLabel = SongSelectUi.Label("삭제", deleteButtonObject.transform, 15f, FontStyles.Bold,
            SongSelectUi.Ink100, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        SongSelectUi.Stretch(deleteLabel.rectTransform);
    }

    private void BuildDeleteConfirmModal()
    {
        if (contentPanel == null) return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        deleteConfirmModal = SongSelectUi.Modal(canvas.transform, "곡 삭제");
        deleteConfirmModal.SetActive(false);

        Transform card = deleteConfirmModal.transform.GetChild(0);
        deleteConfirmText = SongSelectUi.Label("정말 삭제하시겠습니까?", card, 20f, FontStyles.Normal,
            SongSelectUi.Ink100, new Vector2(40f, -108f), new Vector2(540f, 40f), TextAlignmentOptions.Left);
        Button deleteButton = SongSelectUi.ActionButton(card, "삭제", new Vector2(-236f, 36f), new Vector2(180f, 56f),
            ExecuteDeleteSong);
        deleteButton.GetComponent<Image>().color = SongSelectUi.Danger400;
        deleteButton.GetComponentInChildren<TextMeshProUGUI>().color = SongSelectUi.Ink100;
        SongSelectUi.ActionButton(card, "취소", new Vector2(-40f, 36f), new Vector2(180f, 56f),
            HideDeleteConfirmModal);
    }

    private void RequestDeleteSong(string songName, string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath)) return;

        pendingDeleteFolderName = songName;
        pendingDeleteFolderPath = folderPath;

        if (deleteConfirmText != null)
        {
            deleteConfirmText.text = $"'{songName}' 곡을 삭제할까요?\n삭제한 뒤에는 복구할 수 없습니다.";
        }

        if (deleteConfirmModal != null)
        {
            deleteConfirmModal.SetActive(true);
            deleteConfirmModal.transform.SetAsLastSibling();
        }
    }

    private void ExecuteDeleteSong()
    {
        if (string.IsNullOrWhiteSpace(pendingDeleteFolderPath) || !Directory.Exists(pendingDeleteFolderPath))
        {
            HideDeleteConfirmModal();
            LoadSongList();
            return;
        }

        try
        {
            Directory.Delete(pendingDeleteFolderPath, true);
            string metaPath = pendingDeleteFolderPath + ".meta";
            if (File.Exists(metaPath))
            {
                File.Delete(metaPath);
            }

            if (!string.IsNullOrEmpty(SelectedSongFolderName) && SelectedSongFolderName == pendingDeleteFolderName)
            {
                SelectedSongFolderName = string.Empty;
                currentSongPath = string.Empty;
                PlayerPrefs.DeleteKey("SelectedSong");
                if (titleText != null) titleText.text = "곡을 선택해주세요";
                if (spectrogramImage != null)
                {
                    spectrogramImage.texture = null;
                    spectrogramImage.color = Color.clear;
                }

                if (startButton != null) startButton.interactable = false;
            }

            LoadSongList();
        }
        catch (IOException ioEx)
        {
            Debug.LogError($"곡 삭제 실패: {ioEx.Message}");
            if (titleText != null) titleText.text = "삭제 실패: 파일이 사용 중입니다.";
        }
        finally
        {
            HideDeleteConfirmModal();
            pendingDeleteFolderName = string.Empty;
            pendingDeleteFolderPath = string.Empty;
        }
    }

    private void HideDeleteConfirmModal()
    {
        if (deleteConfirmModal != null)
        {
            deleteConfirmModal.SetActive(false);
        }
    }

    private void ClearSongList()
    {
        if (contentPanel == null) return;

        for (int i = contentPanel.childCount - 1; i >= 0; i--)
        {
            Destroy(contentPanel.GetChild(i).gameObject);
        }
    }
}
