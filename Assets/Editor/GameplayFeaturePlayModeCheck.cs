using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameplayFeaturePlayModeCheck
{
    private const string CheckModeKey = "CapSt.GameplayFeatureCheckMode";
    private static double deadline;
    private static bool scenarioTriggered;
    private static bool playClockStarted;

    public static void RunFailure()
    {
        Begin("failure");
    }

    public static void RunClear()
    {
        Begin("clear");
    }

    public static void OpenFailure()
    {
        Begin("open_failure");
    }

    public static void OpenClear()
    {
        Begin("open_clear");
    }

    [InitializeOnLoadMethod]
    private static void Resume()
    {
        if (!string.IsNullOrEmpty(SessionState.GetString(CheckModeKey, string.Empty))) Attach();
    }

    private static void Begin(string mode)
    {
        SessionState.SetString(CheckModeKey, mode);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        Attach();
        EditorApplication.isPlaying = true;
    }

    private static void Attach()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= CaptureError;
        Application.logMessageReceived += CaptureError;
        deadline = EditorApplication.timeSinceStartup + 40d;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;

        string mode = SessionState.GetString(CheckModeKey, string.Empty);

        if (!playClockStarted)
        {
            playClockStarted = true;
            deadline = EditorApplication.timeSinceStartup + (mode.StartsWith("open_") ? 120d : 40d);
        }

        if (EditorApplication.timeSinceStartup > deadline)
        {
            Fail("Timed out waiting for gameplay feature scenario.");
            return;
        }

        ChartManager manager = UnityEngine.Object.FindFirstObjectByType<ChartManager>();
        if (manager == null || manager.CurrentSession == null) return;
        if (!mode.StartsWith("open_") && manager.musicSource.clip == null) return;

        if (!scenarioTriggered)
        {
            scenarioTriggered = true;
            if (mode.Contains("failure"))
            {
                MethodInfo apply = typeof(ChartManager).GetMethod("ApplyJudgement",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                for (int miss = 0; miss < 20; miss++)
                    apply.Invoke(manager, new object[] { RhythmJudgement.Miss });
            }
            else
            {
                MethodInfo finish = typeof(ChartManager).GetMethod("FinishSession",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                finish.Invoke(manager, new object[] { false });
            }
        }

        GameResultScreen result = UnityEngine.Object.FindFirstObjectByType<GameResultScreen>();
        if (result == null) return;

        bool expectedFailure = mode.Contains("failure");
        Require(manager.CurrentSession.IsFailed == expectedFailure,
            $"Expected failed={expectedFailure}, got {manager.CurrentSession.IsFailed}.");
        Require(manager.CurrentSession.IsFinished, "Result screen opened before session finished.");
        if (expectedFailure) Require(manager.CurrentSession.Hp == 0f, "Failure result requires zero HP.");
        Require(!manager.musicSource.isPlaying, "Music must stop before the result screen opens.");

        string expectedStatus = expectedFailure ? "FAILED" : "CLEAR";
        bool statusFound = false;
        foreach (TextMeshProUGUI label in result.GetComponentsInChildren<TextMeshProUGUI>())
        {
            if (label.text == expectedStatus) statusFound = true;
        }
        Require(statusFound, $"Result screen did not show {expectedStatus}.");

        if (mode.StartsWith("open_"))
        {
            SessionState.EraseString(CheckModeKey);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= CaptureError;
            Debug.Log($"Gameplay {mode} result is ready for visual inspection.");
            return;
        }

        Debug.Log($"Gameplay {mode} Play Mode check passed.");
        Complete(0);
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
        Debug.LogError("Gameplay feature Play Mode check failed: " + message);
        Complete(1);
    }

    private static void Complete(int exitCode)
    {
        SessionState.EraseString(CheckModeKey);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CaptureError;
        EditorApplication.Exit(exitCode);
    }
}
