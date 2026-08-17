using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameplayHudVisualCheck
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SessionKey = "CapSt.GameplayHudVisualCheck";
    private static readonly string CapturePath = Path.Combine(
        Path.GetDirectoryName(Application.dataPath), ".omx", "evidence",
        "gameplay-hud", "actual.png");
    private static double deadline;
    private static bool captureRequested;

    public static void Run()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(CapturePath));
        if (File.Exists(CapturePath)) File.Delete(CapturePath);
        SessionState.SetBool(SessionKey, true);
        EditorSceneManager.OpenScene(ScenePath);
        Attach();
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void Resume()
    {
        if (SessionState.GetBool(SessionKey, false)) Attach();
    }

    private static void Attach()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= CaptureError;
        Application.logMessageReceived += CaptureError;
        deadline = EditorApplication.timeSinceStartup + 60d;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (EditorApplication.timeSinceStartup > deadline) Fail("Timed out capturing the gameplay HUD.");

        ChartManager manager = UnityEngine.Object.FindFirstObjectByType<ChartManager>();
        if (manager == null || manager.CurrentSession == null) return;

        if (!captureRequested)
        {
            ValidateHud(manager);
            manager.judgeText.text = "PERFECT";
            manager.comboText.text = "128 COMBO";
            PrepareVisualizerSample();
            CaptureGameView();
            captureRequested = true;
            return;
        }

        if (!File.Exists(CapturePath) || new FileInfo(CapturePath).Length == 0) return;
        Debug.Log("Gameplay HUD visual capture saved to " + CapturePath);
        Complete(0);
    }

    private static void PrepareVisualizerSample()
    {
        GameObject visualizer = GameObject.Find("AudioVisualizer");
        RectTransform visualizerRect = visualizer.GetComponent<RectTransform>();
        int barCount = visualizerRect.childCount;
        for (int index = 0; index < barCount; index++)
        {
            RectTransform bar = visualizerRect.GetChild(index) as RectTransform;
            if (bar == null) continue;
            float step = (index % 8 + 1f) / 8f;
            Vector2 size = bar.sizeDelta;
            size.y = Mathf.Lerp(18f, visualizerRect.rect.height, step);
            bar.sizeDelta = size;
        }
        Canvas.ForceUpdateCanvases();
    }

    private static void CaptureGameView()
    {
        const int width = 1920;
        const int height = 1080;
        Camera camera = Camera.main;
        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        Require(camera != null, "Main camera was not found.");
        Require(canvas != null, "Gameplay canvas was not found.");

        RenderTexture target = new RenderTexture(width, height, 24);
        Texture2D capture = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderMode originalMode = canvas.renderMode;
        Camera originalCanvasCamera = canvas.worldCamera;
        RenderTexture originalTarget = camera.targetTexture;
        RenderTexture originalActive = RenderTexture.active;
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            capture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            capture.Apply();
            File.WriteAllBytes(CapturePath, capture.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = originalMode;
            canvas.worldCamera = originalCanvasCamera;
            camera.targetTexture = originalTarget;
            RenderTexture.active = originalActive;
            UnityEngine.Object.DestroyImmediate(capture);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    private static void ValidateHud(ChartManager manager)
    {
        Require(GameObject.Find("Lane Key Footer") == null, "Lane key footer must not be created.");
        Require(manager.judgeText.text == string.Empty, "Judgement should start empty.");
        Require(Mathf.Approximately(manager.judgeText.rectTransform.anchoredPosition.x, 392f),
            "Judgement must be centered over the 672px gameplay lane.");
        Require(Mathf.Approximately(manager.comboText.rectTransform.anchoredPosition.x, 392f),
            "Combo must be centered over the 672px gameplay lane.");

        GameObject hpRail = GameObject.Find("HP Rail");
        Require(hpRail != null, "HP rail was not created.");
        Require(Mathf.Approximately(hpRail.GetComponent<RectTransform>().anchoredPosition.x, 16f),
            "HP rail must remain in the left margin.");

        GameObject visualizer = GameObject.Find("AudioVisualizer");
        Require(visualizer != null, "Audio visualizer was not found.");
        RectTransform visualizerRect = visualizer.GetComponent<RectTransform>();
        Require(visualizerRect.anchoredPosition.x >= 96f,
            "Audio visualizer must not protrude past the note lane's left edge.");
    }

    private static void CaptureError(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Exception) Fail(condition + "\n" + stackTrace);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Fail(string message)
    {
        Debug.LogError("Gameplay HUD visual check failed: " + message);
        Complete(1);
    }

    private static void Complete(int exitCode)
    {
        SessionState.EraseBool(SessionKey);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CaptureError;
        EditorApplication.Exit(exitCode);
    }
}
