using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.Video;

[System.Serializable]
public class NoteData { public int time; public int lane; public int duration; }
[System.Serializable]
public class ChartData { public List<NoteData> notes; }

public class ChartManager : MonoBehaviour
{
    [Header("기본 곡 설정")]
    public string targetSongFolder = "RADWIMPS 스파클";

    [Header("노트 생성 설정")]
    public GameObject notePrefab;
    public Transform[] spawnPoints;
    public AudioSource musicSource;

    [Header("비디오 설정")]
    public VideoPlayer bgaPlayer;

    [Header("싱크 및 조작 설정")]
    public float fallTime = 2.0f;
    public float noteSpeed = 5.0f;
    public float hitLineY = -4.0f;
    public KeyCode[] laneKeys = { KeyCode.S, KeyCode.D, KeyCode.J, KeyCode.K };

    [Header("시각 피드백 설정")]
    public Text judgeText;
    public Text comboText;
    public SpriteRenderer[] laneLights;
    [Range(0, 1)] public float maxEffectAlpha = 0.5f;
    [Tooltip("롱노트 지속 입력 시 탭 입력 대비 이펙트 투명도 배율")]
    [Range(0, 1)] public float holdEffectAlpha = 0.25f;
    [Tooltip("롱노트 입력 이펙트 알파의 최대값")]
    [Range(0, 1)] public float holdEffectAlphaCap = 0.05f;
    [Header("롱노트 보너스")]
    [Tooltip("롱노트 홀드 입력 시간 간격(초)마다 추가되는 콤보량(단위는 콤보 포인트). 0이면 비활성화됨")]
    [Range(0f, 5f)] public float holdComboAwardSeconds = 0.2f;

    public static float CurrentTimeMs { get; private set; }
    public event Action<RhythmGameSession> SessionChanged;
    public RhythmGameSession CurrentSession { get; private set; }

    private ChartData currentChart;
    private int noteIndex = 0;
    private float gameTimer;
    private bool isGameStarted = false;
    private bool isGameplayPaused = false;
    private bool resumeMusicAfterSettings = false;
    private bool resumeVideoAfterSettings = false;
    private bool hasMusicPlaybackStarted = false;
    private bool isSessionFinished = false;
    private Queue<NoteInfo>[] noteQueues = new Queue<NoteInfo>[4];

    private class NoteInfo
    {
        public float targetTimeMs;
        public float durationMs;
        public GameObject noteObject;
        public bool isHit = false;
        public float holdComboProgressMs;
    }
    private NoteInfo[] activeHoldNotes = new NoteInfo[4];

    void Start()
    {
        LoadSavedSettings();
        GameSettingsOverlay settingsOverlay = GetComponent<GameSettingsOverlay>();
        if (settingsOverlay == null) settingsOverlay = gameObject.AddComponent<GameSettingsOverlay>();
        settingsOverlay.Initialize(this);

        if (judgeText != null) judgeText.text = "";
        if (comboText != null) comboText.text = "";
        foreach (var light in laneLights) if (light != null) light.color = new Color(1, 1, 1, 0);
        for (int i = 0; i < 4; i++) noteQueues[i] = new Queue<NoteInfo>();

        StartCoroutine(LoadGameData());
    }

    IEnumerator LoadGameData()
    {
        // 1. 선택된 노래 폴더 경로 설정 (PlayerPrefs 활용)
        string selectedSong = PlayerPrefs.GetString("SelectedSong", targetSongFolder);
        string basePath = Path.Combine(Application.streamingAssetsPath, "Songs", selectedSong);

        // 2. JSON 로드
        string jsonPath = Path.Combine(basePath, "chart.json");
        if (File.Exists(jsonPath))
        {
            string jsonText = File.ReadAllText(jsonPath);
            currentChart = JsonUtility.FromJson<ChartData>(jsonText);
            if (currentChart.notes == null) currentChart.notes = new List<NoteData>();
            CurrentSession = new RhythmGameSession(currentChart.notes.Count);
            SessionChanged?.Invoke(CurrentSession);
            Debug.Log("<color=blue>[Chart] 채보 로드 완료: </color>" + selectedSong);
        }
        else
        {
            Debug.LogError("<color=red>[Chart] 파일을 찾을 수 없습니다: </color>" + jsonPath);
        }

        yield return new WaitForSeconds(0.5f);

        // 3. 비디오 로드 (잔상 제거 로직 포함)
        string videoPath = FindVideoPath(basePath);
        if (!string.IsNullOrEmpty(videoPath))
        {
            if (bgaPlayer != null)
            {
                bgaPlayer.Stop();
                if (bgaPlayer.targetTexture != null) bgaPlayer.targetTexture.Release();

                bgaPlayer.source = VideoSource.Url;
                bgaPlayer.url = videoPath;
                bgaPlayer.Prepare();

                float waitTime = 0;
                while (!bgaPlayer.isPrepared && waitTime < 5.0f)
                {
                    waitTime += Time.deltaTime;
                    yield return null;
                }
            }
        }

        // 4. 오디오 로드 (한글 경로 문제 해결)
        string audioPath = Path.Combine(basePath, "audio.mp3");
        string uri = new System.Uri(audioPath).AbsoluteUri;

        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
        {
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
            {
                musicSource.clip = DownloadHandlerAudioClip.GetContent(www);
                Debug.Log("<color=blue>[Audio] 오디오 로드 완료!</color>");
                gameTimer = -fallTime;
                isGameStarted = true;
            }
            else
            {
                Debug.LogError("<color=red>[Audio] 로드 실패: </color>" + www.error);
            }
        }
    }

    void Update()
    {
        if (!isGameStarted || currentChart == null) return;
        if (isGameplayPaused) return;

        gameTimer += Time.deltaTime;

        if (gameTimer >= 0 && !hasMusicPlaybackStarted)
        {
            musicSource.Play();
            hasMusicPlaybackStarted = true;
            if (bgaPlayer != null && bgaPlayer.isPrepared) bgaPlayer.Play();
        }

        CurrentTimeMs = gameTimer < 0 ? gameTimer * 1000f : musicSource.time * 1000f;

        SpawnNotes();
        HandleInput();
        CheckMissedNotes(CurrentTimeMs);

        if (hasMusicPlaybackStarted && musicSource.clip != null &&
            gameTimer >= musicSource.clip.length && !musicSource.isPlaying)
        {
            FinishSession(false);
        }

    }

    private string FindVideoPath(string basePath)
    {
        if (string.IsNullOrWhiteSpace(basePath))
        {
            return string.Empty;
        }

        if (!Directory.Exists(basePath))
        {
            return string.Empty;
        }

        string[] prioritizedExtensions = { ".mp4", ".webm", ".mkv", ".m4v", ".mov", ".avi" };
        foreach (string extension in prioritizedExtensions)
        {
            string candidatePath = Path.Combine(basePath, $"video{extension}");
            if (File.Exists(candidatePath))
            {
                return candidatePath;
            }
        }

        string[] files = Directory.GetFiles(basePath, "video.*");
        if (files == null || files.Length == 0)
        {
            return string.Empty;
        }

        return files[0];
    }

    void LoadSavedSettings()
    {
        if (laneKeys == null || laneKeys.Length < 4)
        {
            laneKeys = new[] { KeyCode.S, KeyCode.D, KeyCode.J, KeyCode.K };
        }

        for (int i = 0; i < 4; i++)
        {
            string savedKey = PlayerPrefs.GetString(GameSettingsOverlay.GetLaneKeyPrefKey(i), laneKeys[i].ToString());
            if (Enum.TryParse(savedKey, out KeyCode parsedKey))
            {
                laneKeys[i] = parsedKey;
            }
        }

        ApplyMusicVolume(PlayerPrefs.GetFloat(GameSettingsOverlay.VolumePrefKey, 1f));
    }

    public KeyCode GetLaneKey(int lane)
    {
        if (lane < 0 || lane >= laneKeys.Length) return KeyCode.None;
        return laneKeys[lane];
    }

    public void SetLaneKey(int lane, KeyCode key)
    {
        if (lane < 0 || lane >= laneKeys.Length) return;

        laneKeys[lane] = key;
        PlayerPrefs.SetString(GameSettingsOverlay.GetLaneKeyPrefKey(lane), key.ToString());
        PlayerPrefs.Save();
    }

    public float GetMusicVolume()
    {
        return musicSource != null ? musicSource.volume : PlayerPrefs.GetFloat(GameSettingsOverlay.VolumePrefKey, 1f);
    }

    public void SetMusicVolume(float volume)
    {
        float clampedVolume = Mathf.Clamp01(volume);
        ApplyMusicVolume(clampedVolume);
        PlayerPrefs.SetFloat(GameSettingsOverlay.VolumePrefKey, clampedVolume);
        PlayerPrefs.Save();
    }

    public void ResetGameplaySettings()
    {
        KeyCode[] defaultKeys = { KeyCode.S, KeyCode.D, KeyCode.J, KeyCode.K };
        for (int i = 0; i < defaultKeys.Length; i++)
        {
            SetLaneKey(i, defaultKeys[i]);
        }

        SetMusicVolume(1f);
    }

    public void SetSettingsOpen(bool isOpen)
    {
        if (isGameplayPaused == isOpen) return;

        isGameplayPaused = isOpen;
        if (isOpen)
        {
            resumeMusicAfterSettings = musicSource != null && musicSource.isPlaying;
            resumeVideoAfterSettings = bgaPlayer != null && bgaPlayer.isPlaying;
            if (musicSource != null) musicSource.Pause();
            if (bgaPlayer != null) bgaPlayer.Pause();
            return;
        }

        if (resumeMusicAfterSettings && musicSource != null) musicSource.UnPause();
        if (resumeVideoAfterSettings && bgaPlayer != null && bgaPlayer.isPrepared) bgaPlayer.Play();
        resumeMusicAfterSettings = false;
        resumeVideoAfterSettings = false;
    }

    void ApplyMusicVolume(float volume)
    {
        if (musicSource != null) musicSource.volume = Mathf.Clamp01(volume);
    }

    void SpawnNotes()
    {
        float spawnOffsetMs = fallTime * 1000f;
        while (noteIndex < currentChart.notes.Count)
        {
            float targetTimeMs = currentChart.notes[noteIndex].time;
            if (CurrentTimeMs < targetTimeMs - spawnOffsetMs) break;

            int lane = currentChart.notes[noteIndex].lane;
            GameObject newNote = Instantiate(notePrefab, spawnPoints[lane].position, Quaternion.identity);
            int noteDuration = currentChart.notes[noteIndex].duration;

            newNote.GetComponent<NoteBehavior>()?.Initialize(targetTimeMs, noteSpeed, hitLineY, noteDuration);
            noteQueues[lane].Enqueue(new NoteInfo { targetTimeMs = targetTimeMs, durationMs = noteDuration, noteObject = newNote });
            noteIndex++;
        }
    }

    void HandleInput()
    {
        for (int i = 0; i < 4; i++)
        {
            bool keyHeld = Input.GetKey(laneKeys[i]);
            bool keyPressed = Input.GetKeyDown(laneKeys[i]);
            bool keyReleased = Input.GetKeyUp(laneKeys[i]);

            if (keyPressed) JudgeNote(i, CurrentTimeMs);
            TryStartHoldByHoldingKey(i, CurrentTimeMs, keyHeld);
            UpdateHoldNote(i, CurrentTimeMs, keyHeld, keyReleased);

            if (laneLights[i] != null)
            {
                Color c = laneLights[i].color;
                bool isHoldActive = activeHoldNotes[i] != null;
                float holdAlpha = Mathf.Clamp01(holdEffectAlpha);
                float holdTapAlpha = Mathf.Clamp01(maxEffectAlpha);
                float pressedAlpha = isHoldActive ? Mathf.Min(holdTapAlpha * holdAlpha, holdEffectAlphaCap) : holdTapAlpha;
                c.a = Input.GetKey(laneKeys[i]) ? pressedAlpha : Mathf.Max(0, c.a - Time.deltaTime * 5f);
                laneLights[i].color = c;
            }
        }
    }

    void JudgeNote(int lane, float currentTimeMs)
    {
        if (noteQueues[lane].Count == 0) return;
        NoteInfo targetNote = noteQueues[lane].Peek();
        if (activeHoldNotes[lane] != null) return;

        float diff = Mathf.Abs(targetNote.targetTimeMs - currentTimeMs);
        if (diff <= 150f)
        {
            RhythmJudgement judgement = diff <= 50f ? RhythmJudgement.Perfect : RhythmJudgement.Good;
            ShowJudgement(judgement == RhythmJudgement.Perfect ? "PERFECT" : "GOOD");
            ApplyJudgement(judgement);

            if (targetNote.durationMs > 0f)
            {
                targetNote.isHit = true;
                targetNote.holdComboProgressMs = 0f;
                activeHoldNotes[lane] = targetNote;
                if (targetNote.noteObject != null)
                {
                    NoteBehavior noteBehavior = targetNote.noteObject.GetComponent<NoteBehavior>();
                    if (noteBehavior != null) noteBehavior.isBeingHit = true;
                }
                return;
            }

            Destroy(targetNote.noteObject);
            noteQueues[lane].Dequeue();
        }
    }

    void TryStartHoldByHoldingKey(int lane, float currentTimeMs, bool keyHeld)
    {
        if (!keyHeld) return;
        if (activeHoldNotes[lane] != null) return;
        if (noteQueues[lane].Count == 0) return;

        NoteInfo targetNote = noteQueues[lane].Peek();
        if (targetNote.durationMs <= 0f) return;
        if (Mathf.Abs(targetNote.targetTimeMs - currentTimeMs) > 150f) return;

        JudgeNote(lane, currentTimeMs);
    }

    void UpdateHoldNote(int lane, float currentTimeMs, bool keyHeld, bool keyReleased)
    {
        NoteInfo holdNote = activeHoldNotes[lane];
        if (holdNote == null) return;

        float holdEndTime = holdNote.targetTimeMs + holdNote.durationMs;
        bool reachedEnd = currentTimeMs >= holdEndTime;
        if (!isSessionFinished && holdComboAwardSeconds > 0f)
        {
            float holdComboAwardIntervalMs = Mathf.Max(1f, holdComboAwardSeconds * 1000f);
            float heldMs = Mathf.Max(0f, currentTimeMs - holdNote.targetTimeMs);
            float cappedHeldMs = Mathf.Min(holdEndTime - holdNote.targetTimeMs, heldMs);
            while (holdNote.holdComboProgressMs + holdComboAwardIntervalMs <= cappedHeldMs)
            {
                holdNote.holdComboProgressMs += holdComboAwardIntervalMs;
                AwardHoldCombo(1);
            }
        }

        if (keyReleased || !keyHeld)
        {
            if (reachedEnd)
            {
                if (holdNote.noteObject != null)
                {
                    NoteBehavior noteBehavior = holdNote.noteObject.GetComponent<NoteBehavior>();
                    if (noteBehavior != null) noteBehavior.isBeingHit = false;
                }
                noteQueues[lane].Dequeue();
                if (holdNote.noteObject != null) Destroy(holdNote.noteObject);
                activeHoldNotes[lane] = null;
                return;
            }

            if (holdNote.noteObject != null)
            {
                NoteBehavior noteBehavior = holdNote.noteObject.GetComponent<NoteBehavior>();
                if (noteBehavior != null) noteBehavior.isBeingHit = false;
            }
            noteQueues[lane].Dequeue();
            if (holdNote.noteObject != null) Destroy(holdNote.noteObject);
            activeHoldNotes[lane] = null;
            ShowJudgement("MISS");
            ApplyJudgement(RhythmJudgement.Miss);
            return;
        }

        if (reachedEnd)
        {
            if (holdNote.noteObject != null)
            {
                NoteBehavior noteBehavior = holdNote.noteObject.GetComponent<NoteBehavior>();
                if (noteBehavior != null) noteBehavior.isBeingHit = false;
            }
            noteQueues[lane].Dequeue();
            if (holdNote.noteObject != null) Destroy(holdNote.noteObject);
            activeHoldNotes[lane] = null;
        }
    }

    void ShowJudgement(string text) { if (judgeText != null) judgeText.text = text; }

    void CheckMissedNotes(float currentTimeMs)
    {
        for (int i = 0; i < 4; i++)
        {
            if (noteQueues[i].Count == 0) continue;
            NoteInfo targetNote = noteQueues[i].Peek();
            if (targetNote.isHit && targetNote.durationMs > 0f) continue;
            if (activeHoldNotes[i] == targetNote) continue;

            if (currentTimeMs - targetNote.targetTimeMs > 150f)
            {
                NoteInfo missedNote = noteQueues[i].Dequeue();
                Destroy(missedNote.noteObject);
                ShowJudgement("MISS"); ApplyJudgement(RhythmJudgement.Miss);
            }
        }
    }

    void ApplyJudgement(RhythmJudgement judgement)
    {
        if (CurrentSession == null || isSessionFinished) return;

        CurrentSession.ApplyJudgement(judgement);
        UpdateComboUI();
        SessionChanged?.Invoke(CurrentSession);
        if (CurrentSession.IsFailed) FinishSession(true);
    }

    private void AwardHoldCombo(int bonusCombo)
    {
        if (CurrentSession == null || isSessionFinished) return;

        CurrentSession.AddHoldCombo(bonusCombo);
        UpdateComboUI();
        SessionChanged?.Invoke(CurrentSession);
    }

    void FinishSession(bool failed)
    {
        if (isSessionFinished || CurrentSession == null) return;

        isSessionFinished = true;
        isGameStarted = false;
        if (failed) CurrentSession.FailSong();
        else CurrentSession.CompleteSong();

        if (musicSource != null) musicSource.Stop();
        if (bgaPlayer != null) bgaPlayer.Stop();
        foreach (Queue<NoteInfo> queue in noteQueues)
        {
            while (queue.Count > 0)
            {
                NoteInfo note = queue.Dequeue();
                if (note.noteObject != null) Destroy(note.noteObject);
            }
        }

        SessionChanged?.Invoke(CurrentSession);
        GameResultScreen.Show(CurrentSession);
    }

    void UpdateComboUI()
    {
        if (comboText != null && CurrentSession != null)
            comboText.text = CurrentSession.CurrentCombo + " COMBO";
    }
}
