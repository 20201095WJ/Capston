using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SongSelectModalVisualCheck
{
    private const string ScenePath = "Assets/Scenes/SongSelectScene.unity";
    private const string SessionKey = "CapSt.SongSelectModalVisualCheck";
    private static readonly string EvidenceDirectory = Path.Combine(
        Path.GetDirectoryName(Application.dataPath), ".omx", "evidence", "song-select-modals");
    private static readonly string[] ModalNames =
    {
        "Song Generator Modal",
        "설정 Modal",
        "게임을 종료할까요? Modal"
    };
    private static readonly string[] CaptureNames = { "generator.png", "settings.png", "quit.png" };
    private static int captureIndex;
    private static double deadline;

    public static void Run()
    {
        Directory.CreateDirectory(EvidenceDirectory);
        foreach (string captureName in CaptureNames)
        {
            string path = Path.Combine(EvidenceDirectory, captureName);
            if (File.Exists(path)) File.Delete(path);
        }

        captureIndex = 0;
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
        if (EditorApplication.timeSinceStartup > deadline) Fail("Timed out capturing song-select modals.");

        GameObject root = GameObject.Find("CapSt Song Select");
        if (root == null) return;

        CaptureModal(captureIndex);
        captureIndex++;
        if (captureIndex == ModalNames.Length)
        {
            Debug.Log("Song-select modal captures saved to " + EvidenceDirectory);
            Complete(0);
        }
    }

    private static void CaptureModal(int index)
    {
        GameObject selected = null;
        for (int modalIndex = 0; modalIndex < ModalNames.Length; modalIndex++)
        {
            GameObject modal = FindIncludingInactive(ModalNames[modalIndex]);
            Require(modal != null, ModalNames[modalIndex] + " was not created.");
            bool active = modalIndex == index;
            modal.SetActive(active);
            if (active) selected = modal;
        }

        RectTransform modalRect = selected.GetComponent<RectTransform>();
        RectTransform cardRect = selected.transform.GetChild(0) as RectTransform;
        Require(cardRect != null, selected.name + " has no card.");
        Canvas.ForceUpdateCanvases();
        Require(Vector2.Distance(cardRect.anchoredPosition, Vector2.zero) < 0.01f,
            selected.name + " card is not anchored at the screen center.");
        Require(Vector2.Distance(cardRect.rect.center, Vector2.zero) < 0.01f,
            selected.name + " card pivot is not centered.");
        Require(modalRect.anchorMin == Vector2.zero && modalRect.anchorMax == Vector2.one,
            selected.name + " backdrop does not fill the screen.");

        Capture(Path.Combine(EvidenceDirectory, CaptureNames[index]));
    }

    private static GameObject FindIncludingInactive(string objectName)
    {
        foreach (Transform transform in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (transform.gameObject.scene.IsValid() && transform.name == objectName)
                return transform.gameObject;
        }
        return null;
    }

    private static void Capture(string path)
    {
        const int width = 1920;
        const int height = 1080;
        Camera camera = Camera.main;
        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        Require(camera != null, "Main camera was not found.");
        Require(canvas != null, "Song-select canvas was not found.");

        RenderTexture target = new RenderTexture(width, height, 24);
        Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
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
            image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = originalMode;
            canvas.worldCamera = originalCanvasCamera;
            camera.targetTexture = originalTarget;
            RenderTexture.active = originalActive;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
        }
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
        Debug.LogError("Song-select modal visual check failed: " + message);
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
