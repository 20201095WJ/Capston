using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro; // [추가됨] TextMeshPro 기능 사용을 위한 선언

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

    void Start()
    {
        startButton.interactable = false; // 처음에 곡을 선택하기 전까진 시작 버튼 비활성화
        if (titleText != null) titleText.text = "곡을 선택해주세요";
        LoadSongList();
    }

    void LoadSongList()
    {
        string songsDirectory = Path.Combine(Application.streamingAssetsPath, "Songs");

        if (!Directory.Exists(songsDirectory)) return;

        string[] directories = Directory.GetDirectories(songsDirectory);

        foreach (string dir in directories)
        {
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
            btn.onClick.AddListener(() => OnSongButtonClicked(songName, dir));
        }
    }

    // 버튼을 클릭했을 때 실행되는 함수
    void OnSongButtonClicked(string songName, string fullPath)
    {
        SelectedSongFolderName = songName;
        currentSongPath = fullPath;

        // 제목 업데이트
        if (titleText != null) titleText.text = songName;

        // 스펙트로그램 이미지 불러오기
        LoadSpectrogram(songName);

        // 시작 버튼 활성화
        startButton.interactable = true;
    }

    void LoadSpectrogram(string songName)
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
        }
    }

    // Start 버튼의 OnClick 이벤트에 연결할 함수
    public void GoToInGameScene()
    {
        // 원준님의 실제 인게임 씬 이름("SampleScene")을 입력하세요.
        SceneManager.LoadScene("SampleScene");
    }
}
