using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameSettingsOverlay : MonoBehaviour
{
    public const string VolumePrefKey = "GameVolume";
    private const string LaneKeyPrefix = "LaneKey_";

    private readonly KeyCode[] keyCandidates = (KeyCode[])Enum.GetValues(typeof(KeyCode));

    private ChartManager chartManager;
    private GameObject canvasObject;
    private GameObject panelObject;
    private Slider volumeSlider;
    private TextMeshProUGUI volumeValueText;
    private TextMeshProUGUI statusText;
    private TextMeshProUGUI[] keyValueTexts;
    private int waitingLane = -1;

    public static string GetLaneKeyPrefKey(int lane)
    {
        return LaneKeyPrefix + lane;
    }

    public void Initialize(ChartManager manager)
    {
        chartManager = manager;
        keyValueTexts = new TextMeshProUGUI[4];
        BuildUi();
        RefreshUi();
        SetVisible(false);
    }

    void Update()
    {
        if (chartManager == null) return;

        if (waitingLane >= 0)
        {
            CaptureLaneKey();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetVisible(!panelObject.activeSelf);
        }
    }

    void BuildUi()
    {
        EnsureEventSystem();

        canvasObject = new GameObject("설정 창", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        panelObject = CreatePanel(canvasObject.transform);
        RectTransform content = CreateContent(panelObject.transform);

        AddText(content, "설정", 42, FontStyles.Bold);
        AddVolumeRow(content);
        AddText(content, "노트 키 설정", 30, FontStyles.Bold);

        for (int i = 0; i < 4; i++)
        {
            AddKeyRow(content, i);
        }

        statusText = AddText(content, "이스케이프 키를 누르면 설정창을 닫습니다.", 24, FontStyles.Normal);
        AddActionRow(content);
    }

    GameObject CreatePanel(Transform parent)
    {
        GameObject background = new GameObject("설정 배경", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(parent, false);
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        background.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        GameObject panel = new GameObject("설정 패널", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(background.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 720f);
        panelRect.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.11f, 0.96f);
        return background;
    }

    RectTransform CreateContent(Transform parent)
    {
        GameObject contentObject = new GameObject("설정 내용", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(parent.GetChild(0), false);
        RectTransform rect = contentObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(48f, 36f);
        rect.offsetMax = new Vector2(-48f, -36f);

        VerticalLayoutGroup layout = contentObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        return rect;
    }

    void AddVolumeRow(Transform parent)
    {
        RectTransform row = CreateRow(parent, 58f);
        AddText(row, "게임 소리", 26, FontStyles.Normal);

        GameObject sliderObject = new GameObject("소리 조절", typeof(RectTransform), typeof(Slider), typeof(Image));
        sliderObject.transform.SetParent(row, false);
        sliderObject.GetComponent<Image>().color = new Color(0.12f, 0.15f, 0.18f, 1f);
        volumeSlider = sliderObject.GetComponent<Slider>();
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.fillRect = CreateSliderFill(sliderObject.transform);
        volumeSlider.targetGraphic = CreateSliderHandle(sliderObject.transform);
        volumeSlider.handleRect = volumeSlider.targetGraphic.rectTransform;
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        ConfigureLayout(sliderObject, 320f, 44f);

        volumeValueText = AddText(row, "100%", 26, FontStyles.Normal);
        ConfigureLayout(volumeValueText.gameObject, 96f, 44f);
    }

    void AddKeyRow(Transform parent, int lane)
    {
        RectTransform row = CreateRow(parent, 58f);
        AddText(row, (lane + 1) + "번 레인", 26, FontStyles.Normal);

        keyValueTexts[lane] = AddText(row, "", 26, FontStyles.Bold);
        ConfigureLayout(keyValueTexts[lane].gameObject, 180f, 44f);

        Button button = AddButton(row, "변경");
        int capturedLane = lane;
        button.onClick.AddListener(() => StartKeyCapture(capturedLane));
    }

    void AddActionRow(Transform parent)
    {
        RectTransform row = CreateRow(parent, 58f);
        Button resetButton = AddButton(row, "기본값");
        resetButton.onClick.AddListener(ResetSettings);

        Button closeButton = AddButton(row, "닫기");
        closeButton.onClick.AddListener(() => SetVisible(false));
    }

    RectTransform CreateRow(Transform parent, float height)
    {
        GameObject rowObject = new GameObject("설정 줄", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowObject.transform.SetParent(parent, false);
        ConfigureLayout(rowObject, 0f, height);

        HorizontalLayoutGroup layout = rowObject.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;
        return rowObject.GetComponent<RectTransform>();
    }

    TextMeshProUGUI AddText(Transform parent, string text, int size, FontStyles style)
    {
        GameObject textObject = new GameObject(text, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        ConfigureLayout(textObject, 0f, Mathf.Max(44f, size + 18f));
        return label;
    }

    Button AddButton(Transform parent, string text)
    {
        GameObject buttonObject = new GameObject(text + " 버튼", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        buttonObject.GetComponent<Image>().color = new Color(0.18f, 0.24f, 0.32f, 1f);
        ConfigureLayout(buttonObject, 150f, 48f);

        TextMeshProUGUI label = AddText(buttonObject.transform, text, 24, FontStyles.Bold);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        return buttonObject.GetComponent<Button>();
    }

    RectTransform CreateSliderFill(Transform parent)
    {
        GameObject fillArea = new GameObject("소리 채움 영역", typeof(RectTransform));
        fillArea.transform.SetParent(parent, false);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
        fillAreaRect.offsetMin = new Vector2(12f, 0f);
        fillAreaRect.offsetMax = new Vector2(-12f, 0f);

        GameObject fill = new GameObject("소리 채움", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = new Color(0.35f, 0.65f, 0.95f, 1f);
        return fillRect;
    }

    Image CreateSliderHandle(Transform parent)
    {
        GameObject handle = new GameObject("소리 손잡이", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(parent, false);
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(28f, 40f);
        handle.GetComponent<Image>().color = Color.white;
        return handle.GetComponent<Image>();
    }

    void ConfigureLayout(GameObject target, float preferredWidth, float preferredHeight)
    {
        LayoutElement layout = target.GetComponent<LayoutElement>();
        if (layout == null) layout = target.AddComponent<LayoutElement>();
        if (preferredWidth > 0f) layout.preferredWidth = preferredWidth;
        layout.preferredHeight = preferredHeight;
    }

    void SetVisible(bool isVisible)
    {
        if (panelObject == null) return;

        panelObject.SetActive(isVisible);
        waitingLane = -1;
        chartManager.SetSettingsOpen(isVisible);
        statusText.text = isVisible ? "이스케이프 키를 누르면 설정창을 닫습니다." : "";
        RefreshUi();
    }

    void StartKeyCapture(int lane)
    {
        waitingLane = lane;
        statusText.text = (lane + 1) + "번 레인에 사용할 키를 눌러주세요. 이스케이프 키는 취소입니다.";
    }

    void CaptureLaneKey()
    {
        foreach (KeyCode key in keyCandidates)
        {
            if (!Input.GetKeyDown(key)) continue;

            if (key == KeyCode.Escape)
            {
                waitingLane = -1;
                statusText.text = "키 입력이 취소되었습니다.";
                return;
            }

            if (!CanUseForLane(key)) return;

            chartManager.SetLaneKey(waitingLane, key);
            statusText.text = (waitingLane + 1) + "번 레인 키가 " + FormatKey(key) + "(으)로 변경되었습니다.";
            waitingLane = -1;
            RefreshUi();
            return;
        }
    }

    void OnVolumeChanged(float value)
    {
        if (chartManager == null) return;

        chartManager.SetMusicVolume(value);
        volumeValueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    void ResetSettings()
    {
        chartManager.ResetGameplaySettings();
        statusText.text = "설정이 기본값으로 돌아갔습니다.";
        RefreshUi();
    }

    void RefreshUi()
    {
        if (chartManager == null || volumeSlider == null) return;

        float volume = chartManager.GetMusicVolume();
        volumeSlider.SetValueWithoutNotify(volume);
        volumeValueText.text = Mathf.RoundToInt(volume * 100f) + "%";

        for (int i = 0; i < keyValueTexts.Length; i++)
        {
            keyValueTexts[i].text = FormatKey(chartManager.GetLaneKey(i));
        }
    }

    bool CanUseForLane(KeyCode key)
    {
        string keyName = key.ToString();
        return key != KeyCode.None
            && !keyName.StartsWith("Mouse", StringComparison.Ordinal)
            && !keyName.StartsWith("Joystick", StringComparison.Ordinal);
    }

    string FormatKey(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.Space:
                return "스페이스";
            case KeyCode.LeftArrow:
                return "왼쪽 방향키";
            case KeyCode.RightArrow:
                return "오른쪽 방향키";
            case KeyCode.UpArrow:
                return "위쪽 방향키";
            case KeyCode.DownArrow:
                return "아래쪽 방향키";
            case KeyCode.LeftShift:
                return "왼쪽 시프트";
            case KeyCode.RightShift:
                return "오른쪽 시프트";
            case KeyCode.LeftControl:
                return "왼쪽 컨트롤";
            case KeyCode.RightControl:
                return "오른쪽 컨트롤";
            case KeyCode.Return:
                return "엔터";
            default:
                return key.ToString().Replace("Alpha", "").Replace("Keypad", "숫자패드 ");
        }
    }

    void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        new GameObject("이벤트 시스템", typeof(EventSystem), typeof(StandaloneInputModule));
    }
}
