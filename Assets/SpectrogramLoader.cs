using UnityEngine;
using UnityEngine.UI;
using System.IO;

public class SpectrogramLoader : MonoBehaviour
{
    public RawImage spectrogramDisplay;

    // 노래 선택 화면이 켜지거나, 새로운 곡이 생성되었을 때 호출합니다.
    public void LoadSpectrogram()
    {
        string imagePath = Path.Combine(Application.streamingAssetsPath, "temp_spectrogram.png");

        if (File.Exists(imagePath))
        {
            byte[] fileData = File.ReadAllBytes(imagePath);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(fileData); // 바이트 데이터를 이미지로 변환

            spectrogramDisplay.texture = tex;
            spectrogramDisplay.color = Color.white; // 이미지가 잘 보이도록 알파값 초기화
            Debug.Log("<color=blue>스펙트로그램 로드 성공!</color>");
        }
        else
        {
            Debug.LogError("스펙트로그램 이미지를 찾을 수 없습니다: " + imagePath);
        }
    }
}