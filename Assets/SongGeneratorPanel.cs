using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SongGeneratorPanel
{
    public static void Build(SongGeneratorUI generator, Transform parent)
    {
        GameObject modal = SongSelectUi.Panel("Song Generator Modal", parent,
            new Color(0.01f, 0.02f, 0.05f, 0.92f));
        SongSelectUi.Stretch(modal.GetComponent<RectTransform>());

        GameObject card = SongSelectUi.Panel("Song Generator Card", modal.transform, SongSelectUi.Stage900);
        SongSelectUi.Center(card.GetComponent<RectTransform>(), new Vector2(1160f, 660f));

        AddHeader(card.transform);
        BuildInputArea(generator, card.transform);
        BuildPreviewArea(generator, card.transform);
        BuildActions(generator, card.transform);

        generator.popupPanel = modal;
        modal.SetActive(false);
    }

    private static void AddHeader(Transform parent)
    {
        SongSelectUi.Label("NEW TRACK", parent, 14, FontStyles.Bold, SongSelectUi.Cyan400,
            new Vector2(48f, -36f), new Vector2(260f, 28f), TextAlignmentOptions.Left);
        SongSelectUi.Label("노래 생성", parent, 36, FontStyles.Bold, SongSelectUi.Ink100,
            new Vector2(48f, -68f), new Vector2(460f, 54f), TextAlignmentOptions.Left);
        SongSelectUi.Label("링크 또는 파일 경로를 입력하면 곡을 분석하고 채보를 준비합니다.", parent,
            17, FontStyles.Normal, SongSelectUi.Ink400, new Vector2(50f, -122f),
            new Vector2(760f, 36f), TextAlignmentOptions.Left);
    }

    private static void BuildInputArea(SongGeneratorUI generator, Transform parent)
    {
        SongSelectUi.Label("URL 또는 MP3 경로", parent, 18, FontStyles.Bold, SongSelectUi.Ink100,
            new Vector2(50f, -194f), new Vector2(420f, 36f), TextAlignmentOptions.Left);

        generator.urlInputField = InputField(parent, new Vector2(50f, -238f), new Vector2(620f, 64f));
        generator.statusText = SongSelectUi.Label("URL 또는 MP3 경로를 입력하세요.", parent, 17,
            FontStyles.Normal, SongSelectUi.Ink400, new Vector2(50f, -322f),
            new Vector2(620f, 70f), TextAlignmentOptions.TopLeft);
        generator.statusText.enableWordWrapping = true;
        generator.statusText.overflowMode = TextOverflowModes.Overflow;
        generator.statusText.textWrappingMode = TextWrappingModes.Normal;

        generator.tipText = SongSelectUi.Label("분석이 완료되었습니다. 닫은 뒤 목록에서 새 곡을 선택하세요.",
            parent, 15, FontStyles.Normal, SongSelectUi.Cyan400, new Vector2(50f, -398f),
            new Vector2(620f, 64f), TextAlignmentOptions.TopLeft);
        generator.tipText.enableWordWrapping = true;
        generator.tipText.overflowMode = TextOverflowModes.Overflow;
        generator.tipText.textWrappingMode = TextWrappingModes.Normal;
        generator.tipText.gameObject.SetActive(false);

        GameObject guide = SongSelectUi.Panel("Source Guide", parent, SongSelectUi.Stage800);
        SetTopLeft(guide.GetComponent<RectTransform>(), new Vector2(50f, -474f), new Vector2(620f, 82f));
        SongSelectUi.Label("지원 입력", guide.transform, 14, FontStyles.Bold, SongSelectUi.Cyan400,
            new Vector2(18f, -12f), new Vector2(120f, 26f), TextAlignmentOptions.Left);
        SongSelectUi.Label("YouTube URL  ·  로컬 MP3 파일 경로", guide.transform, 16,
            FontStyles.Normal, SongSelectUi.Ink400, new Vector2(18f, -40f),
            new Vector2(570f, 28f), TextAlignmentOptions.Left);
    }

    private static void BuildPreviewArea(SongGeneratorUI generator, Transform parent)
    {
        GameObject preview = SongSelectUi.Panel("Analysis Preview", parent, SongSelectUi.Stage800);
        SetTopLeft(preview.GetComponent<RectTransform>(), new Vector2(706f, -194f), new Vector2(404f, 362f));

        SongSelectUi.Label("ANALYSIS PREVIEW", preview.transform, 14, FontStyles.Bold,
            SongSelectUi.Cyan400, new Vector2(24f, -20f), new Vector2(300f, 28f),
            TextAlignmentOptions.Left);
        SongSelectUi.Label("생성 중 분석 이미지가\n이곳에 표시됩니다.", preview.transform, 18,
            FontStyles.Normal, SongSelectUi.Ink400, new Vector2(24f, -132f),
            new Vector2(356f, 74f), TextAlignmentOptions.Center);

        GameObject imageObject = new GameObject("Generated Spectrum", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
        imageObject.transform.SetParent(preview.transform, false);
        SongSelectUi.SetRect(imageObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(20f, 20f), new Vector2(-20f, -60f));
        generator.spectrogramImage = imageObject.GetComponent<RawImage>();
        generator.spectrogramImage.color = Color.white;
        AspectRatioFitter fitter = imageObject.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 2.25f;
        imageObject.SetActive(false);
    }

    private static void BuildActions(SongGeneratorUI generator, Transform parent)
    {
        generator.startButton = SongSelectUi.ActionButton(parent, "분석 시작",
            new Vector2(50f, -576f), new Vector2(220f, 60f), generator.StartGeneratingSong, true);
        generator.closeButton = SongSelectUi.ActionButton(parent, "완료",
            new Vector2(-50f, 34f), new Vector2(190f, 60f), generator.ClosePopup);
        generator.closeButton.gameObject.SetActive(false);

        Button cancel = SongSelectUi.ActionButton(parent, "취소",
            new Vector2(-256f, 34f), new Vector2(190f, 60f), () => generator.popupPanel.SetActive(false));
        cancel.colors = SongSelectUi.Colors(SongSelectUi.Stage800, SongSelectUi.Stage700,
            SongSelectUi.Stage700, SongSelectUi.Stage700, SongSelectUi.Stage800);
        generator.startButton.onClick.AddListener(() =>
        {
            if (!string.IsNullOrWhiteSpace(generator.urlInputField.text))
            {
                cancel.gameObject.SetActive(false);
            }
        });

        if (generator.urlInputField != null)
        {
            generator.urlInputField.onValueChanged.AddListener(value =>
            {
                if (generator.startButton != null)
                {
                    generator.startButton.interactable = !string.IsNullOrWhiteSpace(value);
                }
            });
        }
    }

    private static TMP_InputField InputField(Transform parent, Vector2 position, Vector2 size)
    {
        GameObject fieldObject = SongSelectUi.Panel("Song Source Input", parent, SongSelectUi.Stage800);
        SetTopLeft(fieldObject.GetComponent<RectTransform>(), position, size);

        TMP_InputField field = fieldObject.AddComponent<TMP_InputField>();
        field.targetGraphic = fieldObject.GetComponent<Image>();
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.contentType = TMP_InputField.ContentType.Standard;
        field.characterLimit = 2048;
        field.caretColor = SongSelectUi.Cyan400;
        field.selectionColor = new Color(0.27f, 0.85f, 1f, 0.28f);
        field.colors = SongSelectUi.Colors(SongSelectUi.Stage800, SongSelectUi.Stage700,
            SongSelectUi.Stage800, SongSelectUi.Stage700, SongSelectUi.Stage800);

        GameObject viewport = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(fieldObject.transform, false);
        SongSelectUi.Stretch(viewport.GetComponent<RectTransform>(), 18f);
        field.textViewport = viewport.GetComponent<RectTransform>();

        TextMeshProUGUI placeholder = Text("https://... 또는 C:\\Music\\track.mp3",
            viewport.transform, SongSelectUi.Ink400);
        TextMeshProUGUI value = Text("", viewport.transform, SongSelectUi.Ink100);
        placeholder.fontStyle = FontStyles.Italic;
        field.placeholder = placeholder;
        field.textComponent = value;
        return field;
    }

    private static TextMeshProUGUI Text(string content, Transform parent, Color color)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        SongSelectUi.Stretch(textObject.GetComponent<RectTransform>());
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = 18f;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    private static void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
