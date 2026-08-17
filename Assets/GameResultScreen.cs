using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameResultScreen : MonoBehaviour
{
    public static void Show(RhythmGameSession session)
    {
        if (session == null || FindFirstObjectByType<GameResultScreen>() != null) return;

        GameObject host = new GameObject("CapSt Result Screen", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(GameResultScreen));
        Canvas canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        CanvasScaler scaler = host.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        SongSelectUi.Stretch(host.GetComponent<RectTransform>());
        host.GetComponent<GameResultScreen>().Build(session);
    }

    private void Build(RhythmGameSession session)
    {
        GameObject dimmer = SongSelectUi.Panel("Result Dimmer", transform, new Color(0.01f, 0.02f, 0.05f, 0.94f));
        SongSelectUi.Stretch(dimmer.GetComponent<RectTransform>());

        GameObject card = SongSelectUi.Panel("Result Card", dimmer.transform, SongSelectUi.Stage900);
        SongSelectUi.SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(-460f, -340f), new Vector2(460f, 340f));

        Color statusColor = session.IsFailed ? SongSelectUi.Danger400 : SongSelectUi.Cyan400;
        TextMeshProUGUI status = SongSelectUi.Label(session.IsFailed ? "FAILED" : "CLEAR", card.transform,
            24, FontStyles.Bold, statusColor, new Vector2(48f, -42f), new Vector2(360f, 40f),
            TextAlignmentOptions.Left);
        status.characterSpacing = 8f;

        SongSelectUi.Label("RESULT", card.transform, 14, FontStyles.Bold, SongSelectUi.Ink400,
            new Vector2(50f, -88f), new Vector2(300f, 30f), TextAlignmentOptions.Left);

        TextMeshProUGUI grade = SongSelectUi.Label(session.Grade, card.transform, 172, FontStyles.Bold,
            GradeColor(session.Grade), new Vector2(44f, -126f), new Vector2(330f, 220f),
            TextAlignmentOptions.Center);
        grade.enableAutoSizing = false;

        SongSelectUi.Label("SCORE", card.transform, 15, FontStyles.Bold, SongSelectUi.Ink400,
            new Vector2(420f, -48f), new Vector2(420f, 28f), TextAlignmentOptions.Right);
        TextMeshProUGUI score = SongSelectUi.Label(session.Score.ToString("0000000"), card.transform,
            58, FontStyles.Bold,
            SongSelectUi.Ink100, new Vector2(410f, -82f), new Vector2(430f, 78f),
            TextAlignmentOptions.Right);
        score.characterSpacing = 2f;
        SongSelectUi.Label($"ACCURACY  {session.AccuracyPercent:0.00}%", card.transform, 22,
            FontStyles.Bold, SongSelectUi.Cyan400, new Vector2(420f, -170f), new Vector2(420f, 40f),
            TextAlignmentOptions.Right);

        GameObject divider = SongSelectUi.Panel("Result Divider", card.transform, SongSelectUi.Stage700);
        SongSelectUi.SetRect(divider.GetComponent<RectTransform>(), new Vector2(0f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(48f, -18f), new Vector2(-48f, -16f));

        AddStat(card.transform, "PERFECT", session.PerfectCount, -360f, SongSelectUi.Cyan400);
        AddStat(card.transform, "GOOD", session.GoodCount, -420f, SongSelectUi.Ink100);
        AddStat(card.transform, "MISS", session.MissCount, -480f, SongSelectUi.Danger400);
        AddStat(card.transform, "MAX COMBO", session.MaxCombo, -540f, SongSelectUi.Ink100);

        SongSelectUi.ActionButton(card.transform, "재도전", new Vector2(-270f, 38f),
            new Vector2(210f, 62f), Retry);
        Button songSelect = SongSelectUi.ActionButton(card.transform, "곡 선택", new Vector2(-42f, 38f),
            new Vector2(210f, 62f), ReturnToSongSelect);
        songSelect.GetComponent<Image>().color = SongSelectUi.Stage700;
    }

    private static void AddStat(Transform parent, string label, int value, float y, Color valueColor)
    {
        SongSelectUi.Label(label, parent, 18, FontStyles.Bold, SongSelectUi.Ink400,
            new Vector2(54f, y), new Vector2(360f, 42f), TextAlignmentOptions.Left);
        SongSelectUi.Label(value.ToString("N0"), parent, 22, FontStyles.Bold, valueColor,
            new Vector2(500f, y), new Vector2(330f, 42f), TextAlignmentOptions.Right);
    }

    private static Color GradeColor(string grade)
    {
        if (grade == "S") return new Color(1f, 0.82f, 0.32f, 1f);
        if (grade == "A") return SongSelectUi.Cyan400;
        if (grade == "B") return new Color(0.89f, 0.36f, 1f, 1f);
        return SongSelectUi.Ink400;
    }

    private static void Retry()
    {
        SceneManager.LoadScene("SampleScene");
    }

    private static void ReturnToSongSelect()
    {
        SceneManager.LoadScene("SongSelectScene");
    }
}
