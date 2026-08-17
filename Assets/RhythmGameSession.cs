using System;

public enum RhythmJudgement
{
    Perfect,
    Good,
    Miss
}

public sealed class RhythmGameSession
{
    public const float MaxHp = 100f;
    public const float MissDamage = 5f;
    public const int RecoveryComboThreshold = 10;
    public const float PerfectRecovery = 0.5f;
    public const float GoodRecovery = 0.25f;
    public const int MaximumScore = 1000000;

    public int TotalNotes { get; }
    public int PerfectCount { get; private set; }
    public int GoodCount { get; private set; }
    public int MissCount { get; private set; }
    public int CurrentCombo { get; private set; }
    public int MaxCombo { get; private set; }
    public float Hp { get; private set; } = MaxHp;
    public bool IsFinished { get; private set; }
    public bool IsFailed { get; private set; }

    public float AccuracyPercent
    {
        get
        {
            if (TotalNotes <= 0) return 0f;
            return (PerfectCount + GoodCount * 0.7f) / TotalNotes * 100f;
        }
    }

    public int Score => (int)Math.Round(AccuracyPercent / 100f * MaximumScore);
    public string Grade => GetGrade(AccuracyPercent);

    public RhythmGameSession(int totalNotes)
    {
        TotalNotes = Math.Max(0, totalNotes);
    }

    public void ApplyJudgement(RhythmJudgement judgement)
    {
        if (IsFinished) return;

        switch (judgement)
        {
            case RhythmJudgement.Perfect:
                PerfectCount++;
                RegisterSuccessfulHit(PerfectRecovery);
                break;
            case RhythmJudgement.Good:
                GoodCount++;
                RegisterSuccessfulHit(GoodRecovery);
                break;
            case RhythmJudgement.Miss:
                MissCount++;
                CurrentCombo = 0;
                Hp = Math.Max(0f, Hp - MissDamage);
                if (Hp <= 0f) FailSong();
                break;
        }
    }

    public void AddHoldCombo(int bonusCombo)
    {
        if (IsFinished || bonusCombo <= 0) return;

        CurrentCombo += bonusCombo;
        MaxCombo = Math.Max(MaxCombo, CurrentCombo);
    }

    public void CompleteSong()
    {
        if (IsFinished) return;
        IsFinished = true;
    }

    public void FailSong()
    {
        if (IsFinished) return;
        IsFailed = true;
        IsFinished = true;
    }

    public static string GetGrade(float accuracyPercent)
    {
        if (accuracyPercent >= 95f) return "S";
        if (accuracyPercent >= 90f) return "A";
        if (accuracyPercent >= 80f) return "B";
        return "C";
    }

    private void RegisterSuccessfulHit(float recovery)
    {
        CurrentCombo++;
        MaxCombo = Math.Max(MaxCombo, CurrentCombo);
        if (CurrentCombo >= RecoveryComboThreshold)
        {
            Hp = Math.Min(MaxHp, Hp + recovery);
        }
    }
}
