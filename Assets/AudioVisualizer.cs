using UnityEngine;
using UnityEngine.UI;

public class AudioVisualizer : MonoBehaviour
{
    [Header("연결 설정")]
    public AudioSource audioSource; // 음악이 나오는 오디오 소스 (보통 GameManager나 BGA_Manager에 있음)
    public GameObject barPrefab;    // 아까 만든 막대기 프리팹

    [Header("비주얼라이저 설정")]
    public int numberOfBars = 64;         // 생성할 막대기 개수
    public float heightMultiplier = 500f; // 막대기 높이 증폭값 (노래 소리가 작으면 이 값을 키우세요)
    public float smoothSpeed = 15f;       // 움직임 부드러움 정도
    public float minHeight = 10f;         // 막대기 최소 높이 (기본 두께)
    public float barWidth = 15f;          // 막대기 가로 너비

    private RectTransform[] bars;
    private float[] spectrumData = new float[512]; // 유니티 스펙트럼 분석용 배열 (2의 제곱수여야 함)

    void Start()
    {
        // 시작할 때 막대기들을 정해진 개수만큼 생성합니다.
        bars = new RectTransform[numberOfBars];
        for (int i = 0; i < numberOfBars; i++)
        {
            GameObject newBar = Instantiate(barPrefab, transform);
            bars[i] = newBar.GetComponent<RectTransform>();

            // 막대기 너비 설정
            Vector2 size = bars[i].sizeDelta;
            size.x = barWidth;
            bars[i].sizeDelta = size;
        }
    }

    void Update()
    {
        // 오디오가 없거나 재생 중이 아니면 멈춤
        if (audioSource == null || !audioSource.isPlaying) return;

        // 핵심 기술! 현재 재생 중인 음악의 주파수 데이터를 512개로 쪼개서 가져옵니다.
        audioSource.GetSpectrumData(spectrumData, 0, FFTWindow.BlackmanHarris);

        for (int i = 0; i < numberOfBars; i++)
        {
            // 고음역대(i가 클수록)는 수치가 너무 작게 나와서 (i * 0.1f + 1f)를 곱해 보정해 줍니다.
            float targetHeight = spectrumData[i] * heightMultiplier * (i * 0.1f + 1f);

            // 높이가 너무 작아지거나 커지지 않게 제한
            targetHeight = Mathf.Clamp(targetHeight, minHeight, 800f); // 800f는 최대 높이

            // 현재 막대기의 사이즈 가져오기
            Vector2 currentSize = bars[i].sizeDelta;

            // Lerp를 사용해 목표 높이까지 부드럽게 움직이도록 설정 (딱딱 끊기는 느낌 방지)
            currentSize.y = Mathf.Lerp(currentSize.y, targetHeight, Time.deltaTime * smoothSpeed);

            // 실제 크기 적용
            bars[i].sizeDelta = currentSize;
        }
    }
}