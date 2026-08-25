import json
import os
import shutil
import sys
import time
import traceback

import librosa
import librosa.display
import matplotlib.pyplot as plt
import numpy as np
import yt_dlp

AI_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_DIR = os.path.dirname(AI_DIR)
BASE_SONG_DIR = os.environ.get(
    "CAPST_SONG_DIR",
    os.path.join(PROJECT_DIR, "Assets", "StreamingAssets", "Songs"),
)
MODEL_DEFAULT_PATH = os.path.join(PROJECT_DIR, "Ai", "rhythm_ai_master_model.keras")
RESULT_MARKER = "GEN_RESULT_JSON:"

YTDLP_BASE_HEADERS = {
    "User-Agent": (
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) "
        "AppleWebKit/537.36 (KHTML, like Gecko) "
        "Chrome/128.0.0.0 Safari/537.36"
    ),
    "Accept-Language": "en-US,en;q=0.9,ko;q=0.8",
}


def _configure_console_encoding() -> None:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if hasattr(sys.stderr, "reconfigure"):
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")


def _sanitize_title(raw_title: str, fallback: str = "Unknown_Song") -> str:
    title = "".join(
        ch if ch.isalnum() or ch in (" ", "_", "-", ".") else "_"
        for ch in raw_title.strip()
    )
    return title or fallback


def _resolve_input() -> tuple[str, str]:
    if len(sys.argv) > 1:
        target_path = sys.argv[1].strip()
        input_type = "1" if target_path.startswith("http") else "2"
        return target_path, input_type

    print("1: 유튜브 링크")
    print("2: 로컬 MP3 파일")
    input_type = input("작업 방식을 선택하세요 (1 또는 2): ").strip()
    if input_type == "1":
        target_path = input("유튜브 링크를 입력하세요: ").strip()
    elif input_type == "2":
        target_path = input("로컬 MP3 파일의 절대 경로를 입력하세요: ").strip().strip('"')
    else:
        raise ValueError("잘못된 입력입니다.")
    return target_path, input_type


def _make_song_directory(base_dir: str, raw_title: str) -> tuple[str, str]:
    title = _sanitize_title(raw_title)
    song_dir = os.path.join(base_dir, title)
    if os.path.exists(song_dir):
        suffix = time.strftime("%Y%m%d_%H%M%S")
        song_dir = os.path.join(base_dir, f"{title}_{suffix}")
    os.makedirs(song_dir, exist_ok=True)
    return song_dir, title


def _build_youtube_download_options(
    song_dir: str,
    format_value: str,
    player_clients: list[str] | None = None,
    output_name: str = "audio",
    media_type: str = "audio",
    remux_to_mp4: bool = False,
) -> dict:
    ydl_opts = {
        "format": format_value,
        "outtmpl": os.path.join(song_dir, f"{output_name}.%(ext)s"),
        "noplaylist": True,
        "quiet": True,
        "retries": 6,
        "extractor_retries": 6,
        "socket_timeout": 30,
        "http_headers": YTDLP_BASE_HEADERS,
        "youtube_include_dash_manifest": True,
    }

    if player_clients:
        ydl_opts["extractor_args"] = {"youtube": {"player_client": player_clients}}

    cookie_path = os.environ.get("CAPST_YT_COOKIES")
    if cookie_path and os.path.exists(cookie_path):
        ydl_opts["cookiefile"] = cookie_path

    if media_type == "audio":
        ydl_opts["postprocessors"] = [
            {
                "key": "FFmpegExtractAudio",
                "preferredcodec": "mp3",
                "preferredquality": "192",
            }
        ]
    elif media_type == "video":
        if remux_to_mp4:
            ydl_opts["postprocessors"] = [
                {
                    "key": "FFmpegVideoConvertor",
                    "preferedformat": "mp4",
                }
            ]

    return ydl_opts


def _download_youtube_audio_with_retry(target_path: str, song_dir: str) -> None:
    attempts = [
        ("오디오 중심 방식(M4A) + 다중 클라이언트", "bestaudio[ext=m4a]/bestaudio/best", ["ios", "android", "web", "web_creator"]),
        ("오디오 중심 방식(다음 후보) + 웹/안드로이드", "bestaudio[ext=m4a]/bestaudio/best", ["web", "android"]),
        ("오디오 단일 방식 + 창작자/임베드", "bestaudio/best", ["android_creator", "web_creator"]),
        ("오디오 단일 방식(최종 백업)", "bestaudio/best", None),
    ]

    last_error: Exception | None = None
    for index, (label, format_value, player_clients) in enumerate(attempts, start=1):
        try:
            print(f"[2/4] 오디오 다운로드 시도 {index}/{len(attempts)}: {label}")
            ydl_opts = _build_youtube_download_options(song_dir, format_value, player_clients)
            with yt_dlp.YoutubeDL(ydl_opts) as ydl:
                ydl.download([target_path])
            return
        except Exception as error:
            last_error = error
            print(f"[WARN] 시도 {index} 실패: {error}")

    if last_error is not None:
        raise last_error

    raise RuntimeError("유튜브 다운로드에 실패했습니다.")


def _download_youtube_video_with_retry(target_path: str, song_dir: str) -> None:
    attempts = [
        (
            "비디오 단일 방식(MP4 우선)",
            "best[ext=mp4]/best",
            ["ios", "android", "web", "web_creator"],
            False,
        ),
        (
            "비디오 중심 방식(다중 클라이언트, remux)",
            "bestvideo[ext=mp4][height<=1080]+bestaudio[ext=m4a]/bestvideo[ext=mp4]+bestaudio[ext=m4a]/best",
            ["web", "android"],
            True,
        ),
        (
            "비디오 단일 방식(최종 백업)",
            "best[ext=mp4]/best",
            None,
            False,
        ),
    ]

    last_error: Exception | None = None
    for index, (label, format_value, player_clients, remux_to_mp4) in enumerate(attempts, start=1):
        try:
            print(f"[3/4] 비디오 다운로드 시도 {index}/{len(attempts)}: {label}")
            ydl_opts = _build_youtube_download_options(
                song_dir,
                format_value,
                player_clients=player_clients,
                output_name="video",
                media_type="video",
                remux_to_mp4=remux_to_mp4,
            )
            with yt_dlp.YoutubeDL(ydl_opts) as ydl:
                ydl.download([target_path])
            _ensure_video_file(song_dir)
            return
        except Exception as error:
            print(f"[WARN] 시도 {index} 실패: {error}")
            last_error = error

    if last_error is not None:
        raise last_error


def _find_downloaded_video(song_dir: str) -> str | None:
    for name in os.listdir(song_dir):
        if name.startswith("video."):
            return os.path.join(song_dir, name)
    return None


def _ensure_video_file(song_dir: str) -> None:
    base_video = os.path.join(song_dir, "video.mp4")
    if os.path.exists(base_video):
        return

    candidate = _find_downloaded_video(song_dir)
    if candidate is None:
        raise FileNotFoundError("동영상 파일을 찾지 못했습니다.")

    os.replace(candidate, base_video)


def _prepare_source(target_path: str, input_type: str) -> tuple[str, str, str]:
    if input_type == "1":
        print("\n[1/4] 유튜브 영상 정보 가져오는 중...")
        title_errors = []
        metadata_clients = [
            ["ios", "android", "web", "web_creator"],
            ["web", "android"],
            None,
        ]
        raw_title = "Unknown_Song"
        for index, player_clients in enumerate(metadata_clients, start=1):
            try:
                opts = {
                    "quiet": True,
                    "noplaylist": True,
                    "retries": 4,
                    "extractor_retries": 4,
                    "socket_timeout": 30,
                    "http_headers": YTDLP_BASE_HEADERS,
                    "youtube_include_dash_manifest": True,
                }
                if player_clients is not None:
                    opts["extractor_args"] = {"youtube": {"player_client": player_clients}}

                print(f"[1/4] 메타데이터 조회 시도 {index}/{len(metadata_clients)}...")
                with yt_dlp.YoutubeDL(opts) as ydl:
                    info_dict = ydl.extract_info(target_path, download=False)
                    raw_title = info_dict.get("title", "Unknown_Song")
                    break
            except Exception as error:
                title_errors.append(str(error))

        if raw_title == "Unknown_Song" and title_errors:
            print(f"[WARN] 메타데이터 조회 실패 이력: {title_errors[-1]}")

        song_dir, song_title = _make_song_directory(BASE_SONG_DIR, raw_title)
        print(f"[{song_title}] 전용 폴더 생성 완료: {song_dir}")
        print(f"\n[2/4] [{song_title}] 음원 다운로드 시작...")
        _download_youtube_audio_with_retry(target_path, song_dir)
        print(f"\n[3/4] [{song_title}] 동영상 다운로드 시작...")
        try:
            _download_youtube_video_with_retry(target_path, song_dir)
        except Exception as error:
            print(f"[WARN] 동영상 다운로드 실패(무시): {error}")

        return song_dir, song_title, "youtube"

    if input_type != "2":
        raise ValueError("잘못된 입력입니다.")

    if not os.path.exists(target_path):
        raise FileNotFoundError(f"입력한 파일 경로를 찾을 수 없습니다: {target_path}")

    raw_title = os.path.splitext(os.path.basename(target_path))[0]
    song_dir, song_title = _make_song_directory(BASE_SONG_DIR, raw_title)
    print(f"[{song_title}] 전용 폴더 생성 완료: {song_dir}")
    print(f"\n[2/4] [{song_title}] 로컬 음원 파일 복사 중...")
    shutil.copy(target_path, os.path.join(song_dir, "audio.mp3"))
    return song_dir, song_title, "local"


def _load_audio_features(audio_path: str) -> tuple[np.ndarray, np.ndarray, int, int]:
    print("\n[3/4] 음원 로드 및 멜스펙트로그램 분석 중...")
    y, sr = librosa.load(audio_path, sr=22050)
    mel_spec = librosa.feature.melspectrogram(y=y, sr=sr, n_mels=80, hop_length=512)
    mel_db = librosa.power_to_db(mel_spec, ref=np.max)
    duration_ms = int((len(y) / sr) * 1000)
    return y, mel_db, sr, duration_ms


def _load_model_if_available():
    model_path = os.environ.get("CAPST_AI_MODEL", MODEL_DEFAULT_PATH)
    if not os.path.exists(model_path):
        return None

    try:
        import tensorflow as tf  # type: ignore

        print(f"[AI] 학습 모델 로드: {model_path}")
        return tf.keras.models.load_model(model_path)
    except Exception:
        print("[AI] 모델 로드 실패, 온셋 기반 방식으로 전환합니다.")
        return None


def _predict_from_model(model, mel_db: np.ndarray, sr: int, hop_length: int) -> list[dict]:
    if model is None:
        return []

    frames = mel_db.T
    if len(frames) < 12:
        return []

    normalized = (frames - np.mean(frames, axis=0, keepdims=True)) / (np.std(frames, axis=0, keepdims=True) + 1e-6)
    window_size = 10
    sequences = []
    for i in range(len(normalized) - window_size):
        sequences.append(normalized[i : i + window_size])

    probs = model.predict(np.array(sequences, dtype=np.float32), verbose=0)
    if probs.ndim != 2:
        return []

    notes = []
    lane_last_time = [-1_000_000] * 4
    min_gap = 100
    for frame_idx, probs_per_lane in enumerate(probs):
        lane = int(np.argmax(probs_per_lane))
        confidence = float(probs_per_lane[lane])
        if confidence < 0.45:
            continue

        time_ms = int(librosa.frames_to_time(frame_idx + window_size - 1, sr=sr, hop_length=hop_length) * 1000)
        if time_ms - lane_last_time[lane] < min_gap:
            continue

        lane_last_time[lane] = time_ms
        notes.append({"time": time_ms, "lane": lane, "duration": 0})
    return notes


def _predict_from_onset(y: np.ndarray, sr: int, hop_length: int) -> list[dict]:
    onset_env = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop_length)
    onset_frames = librosa.onset.onset_detect(onset_envelope=onset_env, sr=sr, hop_length=hop_length)
    onset_times = librosa.frames_to_time(onset_frames, sr=sr, hop_length=hop_length)

    notes = []
    random_seed = int(os.environ.get("CAPST_RANDOM_SEED", "2026"))
    rng = np.random.default_rng(random_seed)

    lane_last_time = [-1_000_000] * 4
    min_gap = 100
    for time_ms in (int(t * 1000) for t in onset_times):
        lanes = [0, 1, 2, 3]
        rng.shuffle(lanes)

        for lane in lanes:
            if time_ms - lane_last_time[lane] >= min_gap:
                notes.append({"time": time_ms, "lane": lane, "duration": 0})
                lane_last_time[lane] = time_ms
                break
    return notes


def _merge_and_sanitize(notes: list[dict], min_gap: int = 100) -> list[dict]:
    sorted_notes = sorted(notes, key=lambda note: note["time"])
    last_time_per_lane = [-1_000_000] * 4
    merged = []

    for note in sorted_notes:
        time_ms = note["time"]
        lane = note["lane"]
        if time_ms < 0:
            continue
        if lane < 0 or lane > 3:
            continue

        if time_ms - last_time_per_lane[lane] >= min_gap:
            merged.append(note)
            last_time_per_lane[lane] = time_ms
    return merged


def _add_holds(notes: list[dict]) -> list[dict]:
    if not notes:
        return notes

    random_seed = int(os.environ.get("CAPST_RANDOM_SEED", "2026"))
    rng = np.random.default_rng(random_seed + 17)
    updated = []
    for idx, note in enumerate(notes):
        gap = 0
        if idx < len(notes) - 1:
            gap = notes[idx + 1]["time"] - note["time"]

        duration = 0
        if gap >= 450 and rng.random() > 0.4:
            duration = min(max(gap - 100, 80), 2000)

        updated.append(
            {
                "time": note["time"],
                "lane": note["lane"],
                "duration": duration,
            }
        )
    return updated


def _save_chart(song_dir: str, notes: list[dict], duration_ms: int, source: str) -> int:
    chart_path = os.path.join(song_dir, "chart.json")
    hold_count = sum(1 for note in notes if note["duration"] > 0)

    chart_data = {
        "meta": {
            "source": source,
            "duration_ms": duration_ms,
            "note_count": len(notes),
            "hold_count": hold_count,
            "created_at": time.strftime("%Y-%m-%d %H:%M:%S"),
            "tool": "generator.py",
        },
        "notes": notes,
    }

    with open(chart_path, "w", encoding="utf-8") as f:
        json.dump(chart_data, f, indent=4, ensure_ascii=False)

    return hold_count


def _save_spectrogram(song_dir: str, mel_db: np.ndarray, sr: int, hop_length: int, notes: list[dict]) -> None:
    spec_path = os.path.join(song_dir, "spectrogram.png")
    plt.figure(figsize=(10, 2))
    librosa.display.specshow(mel_db, sr=sr, hop_length=hop_length)
    plt.axis("off")

    for note in notes:
        note_time_sec = note["time"] / 1000.0
        start_frame = note_time_sec * (sr / hop_length)
        note_duration = note["duration"] / 1000.0

        if note_duration > 0:
            end_frame = (note_time_sec + note_duration) * (sr / hop_length)
            plt.axvspan(start_frame, end_frame, color="yellow", alpha=0.4)
            plt.axvline(x=start_frame, color="yellow", linestyle="-", alpha=0.8, linewidth=1.5)
        else:
            plt.axvline(x=start_frame, color="cyan", linestyle="-", alpha=0.6, linewidth=1)

    plt.savefig(spec_path, bbox_inches="tight", pad_inches=0)
    plt.close()


def _emit_result(song_dir: str, song_title: str, notes: list[dict], success: bool, message: str, source: str = "") -> None:
    payload = {
        "status": "ok" if success else "error",
        "songFolder": song_dir,
        "songTitle": song_title,
        "noteCount": len(notes),
        "holdCount": sum(1 for note in notes if note["duration"] > 0),
        "message": message,
        "source": source,
    }
    print(f"{RESULT_MARKER}{json.dumps(payload, ensure_ascii=False)}")


def _select_source_notes(y: np.ndarray, mel_db: np.ndarray, sr: int, hop_length: int) -> list[dict]:
    model = _load_model_if_available()
    model_notes = _predict_from_model(model, mel_db, sr, hop_length)
    onset_notes = _predict_from_onset(y, sr, hop_length)

    if model is not None and len(model_notes) > 0:
        if len(model_notes) >= max(4, int((len(mel_db.T) / sr) * 2)):
            return _merge_and_sanitize(model_notes)

    return _merge_and_sanitize(onset_notes)


def download_and_process() -> None:
    start_time = time.time()
    target_path, input_type = _resolve_input()
    print(f"유니티에서 전달받은 경로: {target_path}")

    song_dir, song_title, source = _prepare_source(target_path, input_type)
    audio_path = os.path.join(song_dir, "audio.mp3")

    y, mel_db, sr, duration_ms = _load_audio_features(audio_path)
    notes = _select_source_notes(y, mel_db, sr, hop_length=512)
    notes = _add_holds(notes)

    if len(notes) == 0:
        raise RuntimeError("유효한 노트를 생성하지 못했습니다.")

    notes = sorted(notes, key=lambda note: note["time"])
    notes = notes[:4000]
    hold_count = _save_chart(song_dir, notes, duration_ms, source)
    _save_spectrogram(song_dir, mel_db, sr, hop_length=512, notes=notes)

    elapsed_ms = int((time.time() - start_time) * 1000)
    print(f"채보 파일(chart.json) 저장 완료! 총 {len(notes)}개의 노트가 생성되었습니다.")
    print(f"롱노트: {hold_count}개, 총 길이: {duration_ms}ms, 소요 시간: {elapsed_ms}ms")
    _emit_result(song_dir, song_title, notes, True, "", source)


if __name__ == "__main__":
    _configure_console_encoding()
    try:
        download_and_process()
    except Exception:
        _emit_result("", "", [], False, str(traceback.format_exc()))
        error_log_path = os.path.join(BASE_SONG_DIR, "파이썬_에러로그.txt")
        with open(error_log_path, "w", encoding="utf-8") as f:
            f.write(traceback.format_exc())
