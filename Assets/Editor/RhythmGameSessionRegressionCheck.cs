using System;
using UnityEngine;

public static class RhythmGameSessionRegressionCheck
{
    public static void Run()
    {
        VerifyScoreWeights();
        VerifyGradeBoundaries();
        VerifyComboRecovery();
        VerifyImmediateFailure();
        Debug.Log("Rhythm game session regression checks passed.");
    }

    private static void VerifyScoreWeights()
    {
        RhythmGameSession session = new RhythmGameSession(4);
        session.ApplyJudgement(RhythmJudgement.Perfect);
        session.ApplyJudgement(RhythmJudgement.Good);
        session.ApplyJudgement(RhythmJudgement.Miss);

        Require(session.Score == 425000, $"Expected score 425000, got {session.Score}.");
        Require(Math.Abs(session.AccuracyPercent - 42.5f) < 0.001f,
            $"Expected accuracy 42.5, got {session.AccuracyPercent}.");
    }

    private static void VerifyGradeBoundaries()
    {
        Require(RhythmGameSession.GetGrade(95f) == "S", "95% must be S.");
        Require(RhythmGameSession.GetGrade(94.99f) == "A", "94.99% must be A.");
        Require(RhythmGameSession.GetGrade(90f) == "A", "90% must be A.");
        Require(RhythmGameSession.GetGrade(89.99f) == "B", "89.99% must be B.");
        Require(RhythmGameSession.GetGrade(80f) == "B", "80% must be B.");
        Require(RhythmGameSession.GetGrade(79.99f) == "C", "79.99% must be C.");
    }

    private static void VerifyComboRecovery()
    {
        RhythmGameSession session = new RhythmGameSession(30);
        session.ApplyJudgement(RhythmJudgement.Miss);
        for (int hit = 0; hit < 9; hit++) session.ApplyJudgement(RhythmJudgement.Perfect);
        Require(Math.Abs(session.Hp - 95f) < 0.001f, "HP recovered before 10 combo.");

        session.ApplyJudgement(RhythmJudgement.Perfect);
        Require(Math.Abs(session.Hp - 95.5f) < 0.001f, "Perfect recovery at 10 combo must be 0.5.");
        session.ApplyJudgement(RhythmJudgement.Good);
        Require(Math.Abs(session.Hp - 95.75f) < 0.001f, "Good recovery must be 0.25.");
    }

    private static void VerifyImmediateFailure()
    {
        RhythmGameSession session = new RhythmGameSession(20);
        for (int miss = 0; miss < 20; miss++) session.ApplyJudgement(RhythmJudgement.Miss);

        Require(session.Hp == 0f, $"Expected zero HP, got {session.Hp}.");
        Require(session.IsFinished && session.IsFailed, "Zero HP must immediately fail the session.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
