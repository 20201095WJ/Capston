using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SongSelectUi
{
    public static readonly Color Stage950 = Hex("050812");
    public static readonly Color Stage900 = Hex("091120");
    public static readonly Color Stage800 = Hex("101B30");
    public static readonly Color Stage700 = Hex("192A45");
    public static readonly Color Ink100 = Hex("F2F7FF");
    public static readonly Color Ink400 = Hex("91A4C4");
    public static readonly Color Cyan400 = Hex("45D9FF");
    public static readonly Color Cyan600 = Hex("168CB8");
    public static readonly Color Magenta400 = Hex("E45BFF");
    public static readonly Color Warning400 = Hex("FFB840");
    public static readonly Color Danger400 = Hex("FF6685");

    public static GameObject Modal(Transform parent, string title)
    {
        GameObject modal = Panel(title + " Modal", parent, new Color(0.01f, 0.02f, 0.05f, 0.86f));
        Stretch(modal.GetComponent<RectTransform>());
        GameObject card = Panel(title + " Card", modal.transform, Stage900);
        Center(card.GetComponent<RectTransform>(), new Vector2(620f, 320f));
        Label(title, card.transform, 30, FontStyles.Bold, Ink100,
            new Vector2(40f, -38f), new Vector2(540f, 52f), TextAlignmentOptions.Left);
        return modal;
    }

    public static ScrollRect ScrollArea(Transform parent)
    {
        GameObject viewport = Panel("Viewport", parent, Color.clear);
        SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(16f, 16f), new Vector2(-16f, -16f));
        viewport.AddComponent<RectMask2D>();

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = parent.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 28f;
        return scroll;
    }

    public static Slider SliderControl(Transform parent, Vector2 position, Vector2 size)
    {
        GameObject track = Panel("Volume Slider", parent, Stage800);
        SetTopLeft(track.GetComponent<RectTransform>(), position, size);
        Slider slider = track.AddComponent<Slider>();

        GameObject fill = Panel("Fill", track.transform, Cyan400);
        Stretch(fill.GetComponent<RectTransform>(), 8f);
        slider.fillRect = fill.GetComponent<RectTransform>();

        GameObject handle = Panel("Handle", track.transform, Ink100);
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(28f, 48f);
        slider.handleRect = handleRect;
        slider.targetGraphic = handle.GetComponent<Image>();
        return slider;
    }

    public static Button ActionButton(Transform parent, string text, Vector2 position, Vector2 size,
        UnityEngine.Events.UnityAction action, bool topLeft = false)
    {
        GameObject buttonObject = Panel(text + " Button", parent, Cyan600);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        if (topLeft) SetTopLeft(rect, position, size);
        else SetBottomRight(rect, position, size);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.colors = Colors(Cyan600, Cyan400, Cyan600, Cyan400, Stage700);
        button.onClick.AddListener(action);

        TextMeshProUGUI label = Label(text, buttonObject.transform, 22, FontStyles.Bold, Ink100,
            Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        return button;
    }

    public static TextMeshProUGUI Label(string name, Transform parent, float size, FontStyles style,
        Color color, Vector2 position, Vector2 dimensions, TextAlignmentOptions alignment, bool top = true)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        label.text = name;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = alignment;
        label.overflowMode = TextOverflowModes.Ellipsis;
        if (top) SetTopLeft(label.rectTransform, position, dimensions);
        else SetBottomLeft(label.rectTransform, position, dimensions);
        return label;
    }

    public static GameObject Panel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    public static ColorBlock Colors(Color normal, Color highlighted, Color pressed,
        Color selected, Color disabled)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = selected;
        colors.disabledColor = disabled;
        colors.fadeDuration = 0.12f;
        return colors;
    }

    public static void Stretch(RectTransform rect, float inset = 0f)
    {
        SetRect(rect, Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));
    }

    public static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    public static void Center(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetBottomRight(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetBottomLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString("#" + value, out Color color);
        return color;
    }
}
