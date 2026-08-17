using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SongSelectScreen : MonoBehaviour
{
    private SongSelectManager manager;
    private SongGeneratorUI generator;
    private GameObject settingsModal;
    private GameObject quitModal;

    private void Awake()
    {
        manager = GetComponent<SongSelectManager>();
        generator = FindFirstObjectByType<SongGeneratorUI>();

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (manager == null || canvas == null) return;

        ConfigureCanvas(canvas);
        HideLegacySurface();
        BuildSurface(canvas.transform);
    }

    private IEnumerator Start()
    {
        yield return null;

        for (int index = 0; index < manager.contentPanel.childCount; index++)
        {
            StyleSongButton(manager.contentPanel.GetChild(index).gameObject, index);
        }
    }

    private void BuildSurface(Transform canvas)
    {
        GameObject root = SongSelectUi.Panel("CapSt Song Select", canvas, SongSelectUi.Stage950);
        SongSelectUi.Stretch(root.GetComponent<RectTransform>());

        GameObject rail = SongSelectUi.Panel("Navigation Rail", root.transform, SongSelectUi.Stage900);
        SongSelectUi.SetRect(rail.GetComponent<RectTransform>(), Vector2.zero, new Vector2(0f, 1f),
            Vector2.zero, new Vector2(272f, 0f));
        BuildNavigation(rail.transform);

        GameObject workspace = SongSelectUi.Panel("Song Workspace", root.transform, SongSelectUi.Stage950);
        SongSelectUi.SetRect(workspace.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(288f, 24f), new Vector2(-32f, -24f));
        BuildWorkspace(workspace.transform);

        if (generator != null) SongGeneratorPanel.Build(generator, root.transform);
        settingsModal = BuildSettingsModal(root.transform);
        quitModal = BuildQuitModal(root.transform);
    }

    private void BuildNavigation(Transform parent)
    {
        SongSelectUi.Label("CAPST", parent, 36, FontStyles.Bold, SongSelectUi.Ink100,
            new Vector2(28f, -34f), new Vector2(216f, 52f), TextAlignmentOptions.Left);
        SongSelectUi.Label("RHYTHM STATION", parent, 14, FontStyles.Bold, SongSelectUi.Cyan400,
            new Vector2(30f, -82f), new Vector2(210f, 28f), TextAlignmentOptions.Left);

        MenuButton(parent, "01  노래", -156f, () => { }, true);
        MenuButton(parent, "02  노래 생성", -244f, OpenGenerator, false);
        MenuButton(parent, "03  설정", -332f, () => settingsModal.SetActive(true), false);
        MenuButton(parent, "04  게임 종료", -420f, () => quitModal.SetActive(true), false);

        SongSelectUi.Label("SELECT  ·  ENTER", parent, 14, FontStyles.Normal, SongSelectUi.Ink400,
            new Vector2(28f, 64f), new Vector2(216f, 28f), TextAlignmentOptions.Left, false);
    }

    private void BuildWorkspace(Transform parent)
    {
        SongSelectUi.Label("PLAYLIST", parent, 38, FontStyles.Bold, SongSelectUi.Ink100,
            new Vector2(24f, -18f), new Vector2(520f, 54f), TextAlignmentOptions.Left);
        SongSelectUi.Label("분석이 완료된 곡을 선택하세요", parent, 17, FontStyles.Normal, SongSelectUi.Ink400,
            new Vector2(26f, -68f), new Vector2(540f, 34f), TextAlignmentOptions.Left);

        GameObject listCard = SongSelectUi.Panel("Track List Card", parent, SongSelectUi.Stage900);
        SongSelectUi.SetRect(listCard.GetComponent<RectTransform>(), Vector2.zero, new Vector2(0.47f, 1f),
            new Vector2(16f, 24f), new Vector2(-12f, -124f));
        manager.contentPanel = SongSelectUi.ScrollArea(listCard.transform).content;

        GameObject preview = SongSelectUi.Panel("Spectrum Preview", parent, SongSelectUi.Stage900);
        SongSelectUi.SetRect(preview.GetComponent<RectTransform>(), new Vector2(0.47f, 0f), Vector2.one,
            new Vector2(12f, 24f), new Vector2(-16f, -124f));

        manager.titleText = SongSelectUi.Label("곡을 선택해주세요", preview.transform, 30, FontStyles.Bold,
            SongSelectUi.Ink100, new Vector2(28f, -28f), new Vector2(620f, 52f), TextAlignmentOptions.Left);
        SongSelectUi.Label("MEL SPECTROGRAM", preview.transform, 14, FontStyles.Bold, SongSelectUi.Cyan400,
            new Vector2(30f, -82f), new Vector2(300f, 30f), TextAlignmentOptions.Left);

        GameObject frame = SongSelectUi.Panel("Spectrum Frame", preview.transform, SongSelectUi.Stage800);
        SongSelectUi.SetRect(frame.GetComponent<RectTransform>(), new Vector2(0f, 0.36f), new Vector2(1f, 0.78f),
            new Vector2(28f, 0f), new Vector2(-28f, 0f));
        GameObject spectrum = new GameObject("Spectrum Image", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(RawImage), typeof(AspectRatioFitter));
        spectrum.transform.SetParent(frame.transform, false);
        SongSelectUi.Stretch(spectrum.GetComponent<RectTransform>(), 12f);
        manager.spectrogramImage = spectrum.GetComponent<RawImage>();
        manager.spectrogramImage.color = Color.clear;
        AspectRatioFitter fitter = spectrum.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 4f;

        SongSelectUi.Label("곡을 선택하면 분석된 음역과 리듬 패턴이 표시됩니다.", preview.transform, 16,
            FontStyles.Normal, SongSelectUi.Ink400, new Vector2(28f, 146f), new Vector2(620f, 42f),
            TextAlignmentOptions.Left, false);
        manager.startButton = SongSelectUi.ActionButton(preview.transform, "게임 시작",
            new Vector2(-28f, 28f), new Vector2(240f, 68f), manager.GoToInGameScene);
    }

    private Button MenuButton(Transform parent, string text, float y,
        UnityEngine.Events.UnityAction action, bool active)
    {
        Button button = SongSelectUi.ActionButton(parent, text, new Vector2(28f, y),
            new Vector2(216f, 76f), action, true);
        button.colors = SongSelectUi.Colors(active ? SongSelectUi.Cyan600 : SongSelectUi.Stage800,
            SongSelectUi.Stage700, SongSelectUi.Cyan600, SongSelectUi.Cyan600, SongSelectUi.Stage800);
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.margin = new Vector4(20f, 0f, 8f, 0f);
        return button;
    }

    private void StyleSongButton(GameObject songButton, int index)
    {
        songButton.GetComponent<Image>().color = SongSelectUi.Stage800;
        Button button = songButton.GetComponent<Button>();
        button.colors = SongSelectUi.Colors(SongSelectUi.Stage800, SongSelectUi.Stage700,
            SongSelectUi.Cyan600, SongSelectUi.Cyan600, SongSelectUi.Stage700);
        LayoutElement layout = songButton.GetComponent<LayoutElement>();
        if (layout == null) layout = songButton.AddComponent<LayoutElement>();
        layout.preferredHeight = 72f;

        TextMeshProUGUI text = songButton.GetComponentInChildren<TextMeshProUGUI>();
        if (text == null) return;
        text.text = $"{index + 1:00}    {text.text}\n<size=13><color=#91A4C4>분석 완료</color></size>";
        text.fontSize = 20f;
        text.fontStyle = FontStyles.Bold;
        text.color = SongSelectUi.Ink100;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.margin = new Vector4(20f, 6f, 14f, 6f);
    }

    private GameObject BuildSettingsModal(Transform parent)
    {
        GameObject modal = SongSelectUi.Modal(parent, "설정");
        Transform card = modal.transform.GetChild(0);
        SongSelectUi.Label("전체 볼륨", card, 20, FontStyles.Bold, SongSelectUi.Ink100,
            new Vector2(40f, -112f), new Vector2(170f, 42f), TextAlignmentOptions.Left);
        Slider slider = SongSelectUi.SliderControl(card, new Vector2(40f, -174f), new Vector2(450f, 40f));
        slider.value = PlayerPrefs.GetFloat(GameSettingsOverlay.VolumePrefKey, 1f);
        slider.onValueChanged.AddListener(SetVolume);
        SongSelectUi.ActionButton(card, "닫기", new Vector2(-40f, 36f), new Vector2(180f, 56f),
            () => modal.SetActive(false));
        modal.SetActive(false);
        return modal;
    }

    private GameObject BuildQuitModal(Transform parent)
    {
        GameObject modal = SongSelectUi.Modal(parent, "게임을 종료할까요?");
        Transform card = modal.transform.GetChild(0);
        SongSelectUi.Label("진행 중인 선택은 저장되지 않습니다.", card, 18, FontStyles.Normal,
            SongSelectUi.Ink400, new Vector2(40f, -116f), new Vector2(540f, 40f), TextAlignmentOptions.Left);
        SongSelectUi.ActionButton(card, "취소", new Vector2(-236f, 36f), new Vector2(180f, 56f),
            () => modal.SetActive(false));
        Button quit = SongSelectUi.ActionButton(card, "종료", new Vector2(-40f, 36f),
            new Vector2(180f, 56f), QuitGame);
        quit.GetComponent<Image>().color = SongSelectUi.Danger400;
        modal.SetActive(false);
        return modal;
    }

    private void OpenGenerator()
    {
        if (generator == null) return;

        generator.OpenPopup();
        generator.popupPanel.transform.SetAsLastSibling();
    }

    private static void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(GameSettingsOverlay.VolumePrefKey, value);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void ConfigureCanvas(Canvas canvas)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private static void HideLegacySurface()
    {
        foreach (string objectName in new[]
                 {
                     "Left_Panel", "Right_Panel", "Open_Generate_Button", "Generator_Popup_Panel"
                 })
        {
            GameObject legacy = GameObject.Find(objectName);
            if (legacy != null) legacy.SetActive(false);
        }
    }
}
