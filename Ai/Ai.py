import os
import json
import librosa
import numpy as np
import tensorflow as tf
from tensorflow.keras.models import Sequential
from tensorflow.keras.layers import LSTM, Dense, Dropout


# 1. 데이터 파싱 및 전처리 파트

def parse_mania_4k(file_path):
    notes = []
    audio_filename = "audio.mp3" 
    is_hit_objects = False
    
    with open(file_path, 'r', encoding='utf-8') as f:
        lines = f.readlines()
        
    for line in lines:
        line = line.strip()
        # [General] 섹션에서 오디오 파일 이름 자동 추출
        if line.startswith('AudioFilename:'):
            audio_filename = line.split(':')[1].strip()
            continue
            
        if '[HitObjects]' in line:
            is_hit_objects = True
            continue
            
        if not is_hit_objects or not line:
            continue
            
        parts = line.split(',')
        if len(parts) < 4: continue
        
        lane = int(parts[0]) * 4 // 512
        notes.append({'lane': lane, 'start': int(parts[2])})
        
    return notes, audio_filename

def extract_audio_features(audio_path, sr=22050, hop_length=512):
    y, sr = librosa.load(audio_path, sr=sr)
    mel_spec = librosa.feature.melspectrogram(y=y, sr=sr, n_mels=80, hop_length=hop_length)
    return librosa.power_to_db(mel_spec, ref=np.max), sr, hop_length

def create_training_labels(notes, num_frames, sr, hop_length):
    labels = np.zeros((num_frames, 4), dtype=np.float32)
    for note in notes:
        frame_idx = librosa.time_to_frames(note['start'] / 1000.0, sr=sr, hop_length=hop_length)
        if frame_idx < num_frames:
            labels[frame_idx, int(note['lane'])] = 1.0
    return labels

def create_sequences(X, Y, window_size=10):
    X_seq, Y_seq = [], []
    for i in range(len(X) - window_size):
        X_seq.append(X[i : i + window_size])
        Y_seq.append(Y[i + window_size - 1])
    return np.array(X_seq), np.array(Y_seq)


# 2. AI 딥러닝 모델 설계 파트

def build_lstm_model(input_shape):
    print(" LSTM 기반 인공지능 신경망 설계 중.")
    model = Sequential([
        LSTM(64, input_shape=input_shape, return_sequences=False),
        Dropout(0.2),
        Dense(32, activation='relu'),
        Dense(4, activation='sigmoid')
    ])
    model.compile(optimizer='adam', loss='binary_crossentropy', metrics=['accuracy'])
    return model


# 3.대량 데이터 자동 학습

if __name__ == "__main__":
    dataset_folder = "dataset" 
    WINDOW_SIZE = 10
    
    all_X_seq = []
    all_Y_seq = []
    
    print(" dataset 폴더 안의 모든 곡 데이터를 수집합니다")
    
    # 1. dataset 폴더를 뒤져서 모든 .osu 파일 찾기
    osu_files = []
    for root, dirs, files in os.walk(dataset_folder):
        for file in files:
            if file.endswith(".osu"):
                osu_files.append(os.path.join(root, file))
                
    if len(osu_files) == 0:
        print(f"에러: '{dataset_folder}' 폴더 안에 .osu 파일이 없습니다. 폴더를 만들고 파일을 넣어주세요")
        exit()
        
    print(f"총 {len(osu_files)}개의 채보 파일을 찾았습니다. 전처리를 시작합니다\n")
    
    # 2. 찾은 파일들을 하나씩 뜯어서 문제지(X)와 정답지(Y)로 만들기
    for osu_path in osu_files:
        try:
            # 채보 데이터와 필요한 mp3 파일명 가져오기
            parsed_notes, audio_name = parse_mania_4k(osu_path)
            
            # mp3 파일의 정확한 경로 완성 (osu 파일과 같은 폴더에 있다고 가정)
            osu_dir = os.path.dirname(osu_path)
            audio_path = os.path.join(osu_dir, audio_name)
            
            if not os.path.exists(audio_path):
                print(f"경고: {audio_name} 파일을 찾을 수 없어 {os.path.basename(osu_path)} 처리를 건너뜁니다.")
                continue
                
            print(f"분석 중: {os.path.basename(osu_path)}")
            mel_data, sr, hop_len = extract_audio_features(audio_path)
            
            X_data = mel_data.T
            Y_data = create_training_labels(parsed_notes, X_data.shape[0], sr, hop_len)
            
            X_seq, Y_seq = create_sequences(X_data, Y_data, window_size=WINDOW_SIZE)
            
            # 수집한 데이터를 거대한 전체 리스트에 합치기
            all_X_seq.append(X_seq)
            all_Y_seq.append(Y_seq)
            
        except Exception as e:
            print(f" {osu_path} 처리 중 에러 발생: {e}")

    # 3. 모인 데이터를 AI가 먹을 수 있게 하나의 거대한 덩어리로 압축
    if len(all_X_seq) > 0:
        final_X = np.concatenate(all_X_seq, axis=0)
        final_Y = np.concatenate(all_Y_seq, axis=0)
        print(f"\n[데이터 병합 완료] 총 {final_X.shape[0]}개의 조각 데이터가 모였습니다")
    else:
        print(" 유효한 데이터가 수집되지 않았습니다.")
        exit()

    # 4.데이터 학습
    print("\n 학습시작")
    model = build_lstm_model((WINDOW_SIZE, 80))
    
    # 데이터가 많아졌으므로 잘 학습하도록 epochs를 설정 늘리거나 줄이거나 설정 ##에폭값 조금씩 올리면서 정확도랑 손실값 등으로 체크  
    model.fit(final_X, final_Y, epochs=40, batch_size=64, validation_split=0.2)
    
    model.save("rhythm_ai_master_model.keras")
