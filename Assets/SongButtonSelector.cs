using UnityEngine;
using TMPro;

public class SongButtonSelector : MonoBehaviour
{
    [Header("버튼 안에 있는 Text (TMP) 오브젝트")]
    public TMP_Text songNameText;

    // 버튼을 클릭했을 때 이 함수가 실행됩니다.
    public void SelectThisSong()
    {
        // 텍스트에 적힌 노래 제목을 "SelectedSong"이라는 이름표를 달아 저장
        PlayerPrefs.SetString("SelectedSong", songNameText.text);
        Debug.Log(" 곡 선택이 저장되었습니다: " + songNameText.text);
    }
}