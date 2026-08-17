using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameHudSkin : MonoBehaviour
{
    private const float GameplayWidth = 672f;
    private const float GameplayCenterOffset = 56f;
    private const float HpAnimationSpeed = 8f;
    private const float HpTrailSpeed = 3f;
    private ChartManager manager;
    private RectTransform hudRoot;
    private TextMeshProUGUI scoreLabel;
    private TextMeshProUGUI hpLabel;
    private RectTransform hpFillRect;
    private RectTransform hpTrailRect;
    private Image hpFillImage;
    private Image hpTrailImage;
    private float displayedHp = 1f;
    private float trailedHp = 1f;
    private float targetHp = 1f;

    private void Awake()
    {
        manager = GetComponent<ChartManager>();
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (manager == null || canvas == null) return;

        BuildHud(canvas.transform);
        StyleGameplayText();
        ConfigureVideoSurface();
        manager.SessionChanged += RefreshSession;
        RefreshSession(manager.CurrentSession);
    }

    private void OnDestroy()
    {
        if (manager != null) manager.SessionChanged -= RefreshSession;
    }

    private void Update()
    {
        AnimateHpGauge();
    }

    private void LateUpdate()
    {
        if (hudRoot != null) hudRoot.SetAsLastSibling();
    }

    private void BuildHud(Transform canvas)
    {
        GameObject root = new GameObject("CapSt Gameplay HUD", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        hudRoot = root.GetComponent<RectTransform>();
        SongSelectUi.Stretch(hudRoot);

        GameObject header = Panel("HUD Header", root.transform, WithAlpha(SongSelectUi.Stage900, 0.88f));
        SongSelectUi.SetRect(header.GetComponent<RectTransform>(), new Vector2(0f, 1f), Vector2.one,
            new Vector2(0f, -88f), Vector2.zero);

        SongSelectUi.Label("NOW PLAYING", header.transform, 13, FontStyles.Bold, SongSelectUi.Cyan400,
            new Vector2(32f, -18f), new Vector2(240f, 24f), TextAlignmentOptions.Left);
        string songName = PlayerPrefs.GetString("SelectedSong", "SELECTED TRACK");
        SongSelectUi.Label(songName, header.transform, 24, FontStyles.Bold, SongSelectUi.Ink100,
            new Vector2(32f, -40f), new Vector2(580f, 38f), TextAlignmentOptions.Left);

        TopRightLabel("ESC  설정", header.transform, 18, FontStyles.Bold,
            SongSelectUi.Ink100, new Vector2(-32f, -40f), new Vector2(228f, 34f));
        BuildScore(header.transform);

        BuildVideoFrame(root.transform);
        BuildVerticalHp(root.transform);
    }

    private void BuildScore(Transform header)
    {
        scoreLabel = TopRightLabel("SCORE  0000000", header, 22, FontStyles.Bold,
            SongSelectUi.Ink100, new Vector2(-244f, -12f), new Vector2(360f, 32f));
    }

    private void BuildVerticalHp(Transform parent)
    {
        GameObject panel = Panel("HP Rail", parent, WithAlpha(SongSelectUi.Stage900, 0.94f));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = Vector2.zero;
        panelRect.anchoredPosition = new Vector2(16f, 116f);
        panelRect.sizeDelta = new Vector2(52f, 812f);

        hpLabel = SongSelectUi.Label("HP\n100", panel.transform, 14, FontStyles.Bold,
            SongSelectUi.Cyan400, new Vector2(0f, -6f), new Vector2(52f, 54f),
            TextAlignmentOptions.Center);

        GameObject track = Panel("HP Track", panel.transform, SongSelectUi.Stage700);
        RectTransform trackRect = track.GetComponent<RectTransform>();
        SongSelectUi.SetRect(trackRect, Vector2.zero, Vector2.one,
            new Vector2(12f, 14f), new Vector2(-12f, -62f));

        GameObject trail = Panel("HP Damage Trail", track.transform,
            WithAlpha(SongSelectUi.Danger400, 0.7f));
        hpTrailRect = StretchVerticalFill(trail.GetComponent<RectTransform>(), 3f);
        hpTrailImage = trail.GetComponent<Image>();

        GameObject fill = Panel("HP Fill", track.transform, SongSelectUi.Cyan400);
        hpFillRect = StretchVerticalFill(fill.GetComponent<RectTransform>(), 3f);
        hpFillImage = fill.GetComponent<Image>();

        GameObject cap = Panel("HP Cap", panel.transform, WithAlpha(SongSelectUi.Ink100, 0.85f));
        SongSelectUi.SetRect(cap.GetComponent<RectTransform>(), new Vector2(0f, 1f), Vector2.one,
            new Vector2(8f, -62f), new Vector2(-8f, -59f));
    }

    private void BuildVideoFrame(Transform parent)
    {
        GameObject divider = Panel("Gameplay Video Divider", parent, SongSelectUi.Cyan400);
        SongSelectUi.SetRect(divider.GetComponent<RectTransform>(), Vector2.zero, new Vector2(0f, 1f),
            new Vector2(GameplayWidth - 2f, 0f), new Vector2(GameplayWidth + 2f, -88f));

        GameObject bottomEdge = Panel("Video Bottom Edge", parent, WithAlpha(SongSelectUi.Cyan400, 0.6f));
        SongSelectUi.SetRect(bottomEdge.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1f, 0f),
            new Vector2(GameplayWidth, 0f), new Vector2(0f, 3f));
    }

    private void StyleGameplayText()
    {
        if (manager.judgeText != null)
        {
            RectTransform judgeRect = manager.judgeText.rectTransform;
            judgeRect.anchorMin = judgeRect.anchorMax = new Vector2(0f, 0.5f);
            judgeRect.pivot = new Vector2(0.5f, 0.5f);
            judgeRect.anchoredPosition = new Vector2(GameplayWidth * 0.5f + GameplayCenterOffset, 96f);
            judgeRect.sizeDelta = new Vector2(600f, 116f);
            manager.judgeText.fontSize = 64;
            manager.judgeText.fontStyle = FontStyle.Bold;
            manager.judgeText.alignment = TextAnchor.MiddleCenter;
            manager.judgeText.color = SongSelectUi.Ink100;
            manager.judgeText.raycastTarget = false;
            manager.judgeText.transform.SetAsLastSibling();
        }

        if (manager.comboText != null)
        {
            RectTransform comboRect = manager.comboText.rectTransform;
            comboRect.anchorMin = comboRect.anchorMax = new Vector2(0f, 0.5f);
            comboRect.pivot = new Vector2(0.5f, 0.5f);
            comboRect.anchoredPosition = new Vector2(GameplayWidth * 0.5f + GameplayCenterOffset, 28f);
            comboRect.sizeDelta = new Vector2(500f, 76f);
            manager.comboText.fontSize = 36;
            manager.comboText.fontStyle = FontStyle.Bold;
            manager.comboText.alignment = TextAnchor.MiddleCenter;
            manager.comboText.color = SongSelectUi.Cyan400;
            manager.comboText.raycastTarget = false;
            manager.comboText.transform.SetAsLastSibling();
        }
    }

    private static void ConfigureVideoSurface()
    {
        GameObject video = GameObject.Find("BGA_UI");
        if (video == null) return;

        RawImage image = video.GetComponent<RawImage>();
        if (image == null) return;

        image.color = Color.white;
        image.raycastTarget = false;
    }

    private void RefreshSession(RhythmGameSession session)
    {
        if (session == null) return;

        if (scoreLabel != null) scoreLabel.text = $"SCORE  {session.Score:0000000}";
        if (hpLabel != null) hpLabel.text = $"HP\n{Mathf.CeilToInt(session.Hp):000}";
        if (hpFillImage == null) return;

        targetHp = Mathf.Clamp01(session.Hp / RhythmGameSession.MaxHp);
        Color hpColor = HpColor(session.Hp);
        hpFillImage.color = hpColor;
        hpLabel.color = hpColor;
    }

    private void AnimateHpGauge()
    {
        if (hpFillRect == null || hpTrailRect == null) return;

        displayedHp = Mathf.Lerp(displayedHp, targetHp,
            1f - Mathf.Exp(-HpAnimationSpeed * Time.unscaledDeltaTime));
        float trailTarget = Mathf.Max(targetHp, displayedHp);
        trailedHp = Mathf.Lerp(trailedHp, trailTarget,
            1f - Mathf.Exp(-HpTrailSpeed * Time.unscaledDeltaTime));
        hpFillRect.localScale = new Vector3(1f, displayedHp, 1f);
        hpTrailRect.localScale = new Vector3(1f, trailedHp, 1f);

        if (hpTrailImage != null)
        {
            float damageGlow = Mathf.Clamp01((trailedHp - displayedHp) * 10f);
            hpTrailImage.color = WithAlpha(SongSelectUi.Danger400, 0.25f + damageGlow * 0.65f);
        }

        if (hpFillImage != null && targetHp <= 0.1f)
        {
            float pulse = 0.72f + Mathf.PingPong(Time.unscaledTime * 2.4f, 0.28f);
            hpFillImage.color = WithAlpha(SongSelectUi.Danger400, pulse);
        }
    }

    private static RectTransform StretchVerticalFill(RectTransform rect, float inset)
    {
        SongSelectUi.Stretch(rect, inset);
        rect.pivot = new Vector2(0.5f, 0f);
        return rect;
    }

    private static Color HpColor(float hp)
    {
        if (hp <= 10f) return SongSelectUi.Danger400;
        if (hp <= 30f) return SongSelectUi.Warning400;
        return SongSelectUi.Cyan400;
    }

    private static GameObject Panel(string name, Transform parent, Color color)
    {
        GameObject panel = SongSelectUi.Panel(name, parent, color);
        panel.GetComponent<Image>().raycastTarget = false;
        return panel;
    }

    private static TextMeshProUGUI TopRightLabel(string text, Transform parent, float size, FontStyles style,
        Color color, Vector2 position, Vector2 dimensions)
    {
        TextMeshProUGUI label = SongSelectUi.Label(text, parent, size, style, color,
            Vector2.zero, dimensions, TextAlignmentOptions.Right);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        return label;
    }

    private static void SetTopRight(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

}
