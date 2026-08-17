using System;
using TMPro;
using UnityEngine;

public static class SongSelectionRegressionCheck
{
    private const string ExpectedFolder = "Darma Grand Prix";

    public static void Run()
    {
        const string decoratedLabel =
            "01    Darma Grand Prix\n<size=13><color=#91A4C4>분석 완료</color></size>";

        GameObject button = new GameObject("Song selection regression check");
        GameObject label = new GameObject("Label");
        label.transform.SetParent(button.transform);

        TMP_Text text = label.AddComponent<TextMeshProUGUI>();
        text.text = decoratedLabel;

        SongButtonSelector selector = button.AddComponent<SongButtonSelector>();
        selector.songNameText = text;
        selector.SetSongFolderName(ExpectedFolder);
        selector.SelectThisSong();

        string actualFolder = PlayerPrefs.GetString("SelectedSong", string.Empty);
        UnityEngine.Object.DestroyImmediate(button);

        if (!string.Equals(actualFolder, ExpectedFolder, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Expected '{ExpectedFolder}' but selection stored '{actualFolder}'.");
        }

        Debug.Log("Song selection regression check passed.");
    }
}
