import os
import sys
import json
import yt_dlp
import librosa
import librosa.display
import matplotlib.pyplot as plt
import numpy as np
import shutil
import traceback

AI_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_DIR = os.path.dirname(AI_DIR)
BASE_SONG_DIR = os.environ.get(
    "CAPST_SONG_DIR",
    os.path.join(PROJECT_DIR, "Assets", "StreamingAssets", "Songs"),
)

def download_and_process():
    input_type = ""
    target_path = ""

    if len(sys.argv) > 1:
        target_path = sys.argv[1]
        if target_path.startswith("http"):
            input_type = "1"
        else:
            input_type = "2"
        print(f"유니티에서 전달받은 경로: {target_path}")
    else:
        print("1: 유튜브 링크")
        print("2: 로컬 MP3 파일")
        input_type = input("작업 방식을 선택하세요 (1 또는 2): ")
        if input_type == '1':
            target_path = input("유튜브 링크를 입력하세요: ")
        elif input_type == '2':
            target_path = input("로컬 MP3 파일의 절대 경로를 입력하세요: ").strip('"')
        else:
            print("잘못된 입력입니다.")
            return

    song_title = "Unknown_Song"

    if input_type == '1':
        url = target_path
        print("\n[1/4] 유튜브 영상 정보 가져오는 중...")
        
        with yt_dlp.YoutubeDL({'quiet': True, 'noplaylist': True}) as ydl:
            info_dict = ydl.extract_info(url, download=False)
            raw_title = info_dict.get('title', 'Unknown_Song')
            song_title = "".join(c for c in raw_title if c.isalnum() or c in (' ', '_')).rstrip()
        
        song_dir = os.path.join(BASE_SONG_DIR, song_title)
        os.makedirs(song_dir, exist_ok=True)
        print(f"[{song_title}] 전용 폴더 생성 완료: {song_dir}")

        ydl_opts_video = {
            'format': 'bestvideo[ext=mp4][height<=1080]+bestaudio[ext=m4a]/best[ext=mp4]/best',
            'outtmpl': os.path.join(song_dir, 'video.%(ext)s'),
            'noplaylist': True,
            'postprocessors': [
                {'key': 'FFmpegVideoConvertor', 'preferedformat': 'mp4'},
                {'key': 'FFmpegEmbedSubtitle', 'already_have_subtitle': False}
            ],
            'postprocessor_args': {
                'video': ['-vcodec', 'libx264', '-pix_fmt', 'yuv420p', '-profile:v', 'high', '-level', '4.1'],
                'audio': ['-acodec', 'aac']
            }
        }
        
        ydl_opts_audio = {
            'format': 'bestaudio/best',
            'outtmpl': os.path.join(song_dir, 'audio.%(ext)s'),
            'noplaylist': True,
            'postprocessors': [{
                'key': 'FFmpegExtractAudio',
                'preferredcodec': 'mp3',
                'preferredquality': '192'
            }],
        }

        print(f"\n[2/4] [{song_title}] 영상 및 음원 다운로드 및 인코딩 시작...")
        with yt_dlp.YoutubeDL(ydl_opts_video) as ydl: ydl.download([url])
        with yt_dlp.YoutubeDL(ydl_opts_audio) as ydl: ydl.download([url])

    elif input_type == '2':
        if not os.path.exists(target_path):
            print("입력한 파일 경로를 찾을 수 없습니다.")
            return
        
        raw_title = os.path.splitext(os.path.basename(target_path))[0]
        song_title = "".join(c for c in raw_title if c.isalnum() or c in (' ', '_')).rstrip()
        
        song_dir = os.path.join(BASE_SONG_DIR, song_title)
        os.makedirs(song_dir, exist_ok=True)
        print(f"[{song_title}] 전용 폴더 생성 완료: {song_dir}")
        
        print(f"\n[2/4] [{song_title}] 로컬 음원 파일 복사 중...")
        shutil.copy(target_path, os.path.join(song_dir, "audio.mp3"))

    audio_path = os.path.join(song_dir, "audio.mp3")
    spec_path = os.path.join(song_dir, "spectrogram.png")
    chart_path = os.path.join(song_dir, "chart.json")
    
    print("\n[3/4] 음원 로드 및 멜스펙트로그램 분석 중...")
    y, sr = librosa.load(audio_path, sr=22050)
    
    mel_spec = librosa.feature.melspectrogram(y=y, sr=sr, n_mels=80, hop_length=512)
    S_dB = librosa.power_to_db(mel_spec, ref=np.max)
    
    print("\n[4/4] 롱노트가 포함된 채보 데이터 생성 중...")
    onset_env = librosa.onset.onset_strength(y=y, sr=sr)
    onset_frames = librosa.onset.onset_detect(onset_envelope=onset_env, sr=sr)
    onset_times = librosa.frames_to_time(onset_frames, sr=sr)
    
    notes = []
    min_gap = 100
    last_note_time = [-1000, -1000, -1000, -1000]
    
    # 롱노트 알고리즘 적용
    for i in range(len(onset_times)):
        time_ms = int(onset_times[i] * 1000)
        
        # 1. 다음 노트까지의 간격(gap) 계산
        if i < len(onset_times) - 1:
            next_time_ms = int(onset_times[i+1] * 1000)
            gap = next_time_ms - time_ms
        else:
            gap = 0
            
        duration = 0
        
        # 2. 다음 노트까지 400ms 이상 여유가 있다면 롱노트로 변환 시도
        if gap >= 400:
            # 60% 확률로 롱노트 생성 (원하시면 0.4 숫자를 조절해서 확률 변경 가능)
            if np.random.rand() > 0.4: 
                duration = gap - 100 # 다음 노트가 나오기 100ms 전에 손을 떼도록 설정
                duration = min(duration, 2000) # 아무리 길어도 2초(2000ms) 이상 넘지 않게 제한
                
        lane = int(np.random.randint(0, 4))
        
        if time_ms - last_note_time[lane] >= min_gap:
            notes.append({
                "time": time_ms,
                "lane": lane,
                "duration": duration
            })
            # 롱노트일 경우, 노트가 끝나는 시간까지 해당 레인을 잠금(겹침 방지)
            last_note_time[lane] = time_ms + duration
            
    chart_data = {"notes": notes}
    
    with open(chart_path, 'w', encoding='utf-8') as f:
        json.dump(chart_data, f, indent=4)
        
    print(f"채보 파일(chart.json) 저장 완료! 총 {len(notes)}개의 노트가 생성되었습니다.")

    print("\n[5/5] 스펙트로그램 이미지에 분석 선 표시 중 (숏노트/롱노트 구분)...")
    plt.figure(figsize=(10, 2))
    
    librosa.display.specshow(S_dB, sr=sr, hop_length=512)
    plt.axis('off')
    
    # 시간에 맞춰 시각화 선 긋기
    for note in notes:
        note_time_sec = note["time"] / 1000.0
        frame_idx = note_time_sec * (sr / 512.0)
        dur_sec = note["duration"] / 1000.0
        
        if dur_sec > 0:
            # 롱노트: 노란색 반투명 블록으로 길이를 표시하고, 시작점에 노란색 굵은 선 표시
            end_frame_idx = (note_time_sec + dur_sec) * (sr / 512.0)
            plt.axvspan(frame_idx, end_frame_idx, color='yellow', alpha=0.4)
            plt.axvline(x=frame_idx, color='yellow', linestyle='-', alpha=0.8, linewidth=1.5)
        else:
            # 숏노트: 기존처럼 얇은 하늘색 선 표시
            plt.axvline(x=frame_idx, color='cyan', linestyle='-', alpha=0.6, linewidth=1)
    
    plt.savefig(spec_path, bbox_inches='tight', pad_inches=0)
    plt.close()
    print("스펙트로그램 이미지 저장 완료!")

if __name__ == "__main__":
    try:
        download_and_process()
    except Exception as e:
        error_log_path = os.path.join(BASE_SONG_DIR, "파이썬_에러로그.txt")
        with open(error_log_path, "w", encoding='utf-8') as f:
            f.write(traceback.format_exc())
