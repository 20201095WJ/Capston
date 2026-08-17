using UnityEngine;
using TMPro;

public class SongButtonSelector : MonoBehaviour
{
    [Header("버튼 안에 있는 Text (TMP) 오브젝트")]
    public TMP_Text songNameText;

    private string songFolderName;

    public void SetSongFolderName(string folderName)
    {
        songFolderName = folderName;
    }

    // 버튼을 클릭했을 때 이 함수가 실행됩니다.
    public void SelectThisSong()
    {
        if (string.IsNullOrEmpty(songFolderName))
        {
            Debug.LogError("곡 폴더 이름이 설정되지 않았습니다.");
            return;
        }

        PlayerPrefs.SetString("SelectedSong", songFolderName);
        Debug.Log("곡 선택이 저장되었습니다: " + songFolderName);
    }
}
