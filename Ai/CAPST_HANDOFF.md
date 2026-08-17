# CapSt 작업 인수인계

마지막 동기화: 2026-07-30  
Unity 저장소: `C:\Users\swsx1\CapSt`  
AI/데이터셋 작업 폴더: `C:\Users\swsx1\OneDrive\바탕 화면\20201095OSUPROJECT`

이 문서는 과거 Codex App 대화와 현재 파일 상태를 대조해 만든 연속 작업 컨텍스트다.
다음 작업을 시작할 때 이 문서와 `C:\Users\swsx1\CapSt\AGENTS.md`를 먼저 읽고,
Unity 작업은 CapSt 저장소에서, 학습·생성기·데이터셋 작업은 현재 폴더에서 수행한다.

## 프로젝트 목표와 현재 흐름

CapSt는 Unity 6000.0.32f1 기반 4키 리듬게임이다.

```text
SongSelectScene
  -> 곡 목록 / 멜스펙트로그램 / 생성 / 설정 / 종료
  -> 선택 곡을 PlayerPrefs["SelectedSong"]에 저장
  -> SampleScene
  -> ChartManager가 chart.json, audio.mp3, video.mp4를 로드
```

생성 파이프라인은 현재 다음 두 위치를 함께 사용한다.

```text
20201095OSUPROJECT/generator.py
  -> C:\Users\swsx1\CapSt\Assets\StreamingAssets\Songs에 곡 생성
  -> SongGeneratorUI가 새 폴더와 spectrogram.png를 다시 로드
```

## 과거 요청과 완료된 작업

### Unity 설정 및 키 바인딩

- 게임 중 `ESC`로 설정 창을 열고 닫는 흐름이 구현되어 있다.
- 기본 레인 키는 `S`, `D`, `J`, `K`다.
- 레인 키는 설정 화면에서 변경할 수 있고 `PlayerPrefs`의
  `LaneKey_0..3`에 저장된다.
- 마우스와 조이스틱 입력은 레인 키로 등록되지 않도록 막혀 있다.
- 한글 UI를 위해 `NEXONLv1GothicBold SDF` 폰트 자산이 사용된다.
- 사용자가 추후 참고 이미지를 보내면 설정 창 UI를 그 디자인에 맞게
  다시 다듬기로 했다. 해당 시각 개편은 아직 새 이미지가 없어 미완료다.

관련 파일:

- `C:\Users\swsx1\CapSt\Assets\GameSettingsOverlay.cs`
- `C:\Users\swsx1\CapSt\Assets\ChartManager.cs`
- `C:\Users\swsx1\CapSt\Assets\Font\NEXONLv1GothicBold SDF.asset`

### Song Select 화면 개편

사용자가 제공한 참고 이미지에 맞춰 왼쪽 난이도 메뉴를 다음 메뉴로 교체했다.

1. 노래
2. 노래 생성
3. 설정
4. 게임 종료

구현된 동작:

- 곡 폴더 목록 로드
- 곡 선택 시 멜스펙트로그램 표시
- 곡 선택 후 게임 시작 버튼 활성화
- `SampleScene` 전환
- 전체 볼륨 조절 및 저장
- 종료 확인 팝업
- 1920×1080 기준 반응형 Canvas
- 스펙트로그램 종횡비 유지

관련 파일:

- `C:\Users\swsx1\CapSt\Assets\SongSelectScreen.cs`
- `C:\Users\swsx1\CapSt\Assets\SongSelectUi.cs`
- `C:\Users\swsx1\CapSt\Assets\SongSelectManager.cs`
- `C:\Users\swsx1\CapSt\Assets\Scenes\SongSelectScene.unity`
- `C:\Users\swsx1\CapSt\DESIGN.md`

### 곡 생성 팝업 개편

- URL/MP3 경로 입력창
- 지원 형식 안내
- 분석 시작 버튼
- 생성 상태 메시지
- 분석 중 멜스펙트로그램 미리보기
- 완료 안내와 완료 버튼
- 생성 중 닫기 방지
- 기존 Python 생성 프로세스 유지

관련 파일:

- `C:\Users\swsx1\CapSt\Assets\SongGeneratorPanel.cs`
- `C:\Users\swsx1\CapSt\Assets\SongGeneratorUI.cs`
- `C:\Users\swsx1\CapSt\Assets\SongSelectScreen.cs`

### 인게임 HUD 개편

- 상단 `NOW PLAYING` 곡 정보
- BGA/VIDEO 영역 테두리와 레이블
- 판정 텍스트 위치·크기·색상 정리
- 콤보 텍스트 위치·크기·색상 정리
- 하단 4개 레인의 현재 키 표시
- `ESC 설정` 안내
- 키 설정 변경 시 키 표시 자동 갱신

판정·콤보 계산 로직과 기존
`VideoPlayer -> RenderTexture -> BGA_UI RawImage` 연결은 변경하지 않았다.

관련 파일:

- `C:\Users\swsx1\CapSt\Assets\GameHudSkin.cs`
- `C:\Users\swsx1\CapSt\Assets\Scenes\SampleScene.unity`

### AI 생성 파이프라인 진단

중요한 결론:

- `Ai.py`는 `rhythm_ai_master_model.keras`를 학습·저장한다.
- 현재 `generator.py`는 그 모델을 불러오거나 `predict()`하지 않는다.
- 현재 생성 결과는 `librosa` 온셋 검출과 무작위 4레인 배치, 확률적
  롱노트 생성에 가깝다.
- 따라서 데이터만 늘리고 재학습해도 현재 Unity 생성 결과는 개선되지 않는다.

확인된 학습 구조 문제:

- 전체 26개 중 즉시 사용할 수 있는 4K Mania 채보는 14개뿐이다.
- 7K Mania 10개와 osu!standard 2개가 섞여 있다.
- 같은 곡의 인접 프레임이 train/validation에 함께 들어갈 수 있다.
- 노트가 없는 프레임이 압도적으로 많은 클래스 불균형이 있다.
- 롱노트 종료와 길이를 학습하지 않는다.
- 단순 accuracy는 생성 품질 평가 지표로 부적절하다.
- LSTM의 10프레임 문맥은 약 0.23초로 리듬 문맥에 짧다.

권장 우선순위:

1. 검사기의 `eligible_4k` 채보만 사용
2. 곡 단위 train/validation/test 분리
3. note presence, lane, hold start/end를 분리한 정답 구조
4. 시간 허용 오차 기반 F1, precision, recall 평가
5. 모델을 `generator.py`의 실제 추론 경로에 연결
6. Unity에서 난이도·밀도·생성 결과 미리보기 지원
7. 검증된 4K Mania 데이터를 최소 수백 곡 이상으로 확대

관련 파일:

- `Ai.py`
- `generator.py`
- `rhythm_ai_master_model.keras`

### 데이터셋 검사기

현재 폴더에 다음 산출물이 있다.

- `dataset_inspector.py`
- `test_dataset_inspector.py`
- `dataset_report.md`
- `dataset_report.json`

2026-07-30 재검증 결과:

- Python 3.12.10
- 단위 테스트 3개 모두 통과
- 전체 채보 26개
- 4K Mania 적합 14개
- 7K Mania 10개
- osu!standard 2개
- 오디오 연결 누락 1개
- 전체 노트 77,916개
- 롱노트 24,670개
- 동일 채보·오디오 해시 중복 없음

재실행:

```powershell
$env:PYTHONUTF8 = "1"
$env:PYTHONIOENCODING = "utf-8"
python -m unittest -v test_dataset_inspector.py
python dataset_inspector.py dataset --markdown dataset_report.md --json dataset_report.json
```

한국어 폴더명을 보존하려면 위 UTF-8 환경 변수를 설정한 상태에서 보고서를
재생성한다.

## 현재 CapSt 저장소 상태

브랜치:

- `main`, 원격 `origin/main` 추적
- 기록된 커밋은 현재 `35c3f1b Preserve Unity rhythm game project baseline`

커밋되지 않은 사용자 작업이 있으므로 절대 초기화하거나 덮어쓰지 않는다.

수정됨:

- `Assets/Font/NEXONLv1GothicBold SDF.asset`
- `Assets/Scenes/SampleScene.unity`
- `Assets/Scenes/SongSelectScene.unity`

추적되지 않음:

- `.codex-staging/`
- `Assets/GameHudSkin.cs` 및 `.meta`
- `Assets/SongGeneratorPanel.cs` 및 `.meta`
- `Assets/SongSelectScreen.cs` 및 `.meta`
- `Assets/SongSelectUi.cs` 및 `.meta`
- 새 `Assets/StreamingAssets/Songs/...` 곡 폴더와 `.meta`
- `DESIGN.md`

새 작업 전 반드시 `git status --short --branch`를 다시 확인한다.

## 현재 알려진 위험과 미완료 검증

- 과거 Unity C# 변경은 Roslyn 컴파일이 통과했다.
- 당시 다른 Unity 인스턴스가 프로젝트를 점유해 Play Mode 시각 검증과
  버튼 클릭 E2E 검증은 하지 못했다.
- `SongGeneratorUI.cs`의 Python 스크립트 경로와 곡 출력 경로가 로컬 절대
  경로로 하드코딩되어 있다.
- `ProjectSettings/EditorBuildSettings.asset`에는 `SampleScene.unity`만
  활성화되어 있어 빌드 시작 화면이 Song Select가 아닐 수 있다.
- 설정 화면은 전체 볼륨과 레인 키 변경까지만 확인되었으며 해상도,
  전체화면 등의 옵션은 없다.
- Unity 시각 작업을 재개할 때는 현재 에디터 화면을 캡처해 실제 배치,
  영상 재생, 콤보/판정 표시, 팝업 입력과 버튼 동작을 수동 검증해야 한다.

## 다음 작업 재개 지점

AI 품질 개선을 이어갈 경우 가장 작은 올바른 다음 단계:

1. `dataset_inspector.py` 결과를 `Ai.py`의 입력 필터로 연결한다.
2. 곡 단위 데이터 분할과 평가 스크립트를 먼저 만든다.
3. 현재 모델을 `generator.py`에서 실제로 로드·추론한다.
4. 기존 온셋 기반 생성은 낮은 신뢰도 구간의 보조 경로로만 사용한다.

Unity UI를 이어갈 경우:

1. Unity에서 `SongSelectScene`과 `SampleScene`을 Play Mode로 실행한다.
2. 곡 선택, 생성 팝업, 설정, 종료, 영상, 판정, 콤보를 실제 조작한다.
3. 화면 캡처를 기준으로 시각 오류를 고친다.
4. 빌드 시작 장면을 Song Select로 바꿀지 확인한다.

## 원본 Codex 세션

메인 세션:

- `019f1c28-1171-7dd1-9686-a532b751a215` — CapSt 구조/규칙 초기화
- `019f1c75-3c4b-7142-8d6e-12b8a633731c` — OMX 사용 관련 대화
- `019f1d6e-e768-7e72-b728-18d3beb443cc` — 키 설정/설정 UI 작업과 후속 디자인 대화
- `019f9dba-d4fa-7c82-8e91-f33589e8e7c1` — Song Select, 생성 팝업, HUD, AI 진단, 데이터셋 검사기
- `019f9dc2-4682-7962-a88f-8d6101e512f9` — 위 세션의 자동 검토
- `019f9edb-8ab3-7d41-ad95-66dc9be3c36c` — 검사기 산출물 복사 승인

초기 구조 분석 세션 `019f1c28-1171-7dd1-9686-a532b751a215`에는 5개
하위 탐색 세션이 연결되어 있다. 원본은
`C:\Users\swsx1\.codex\sessions\2026\07\01`과
`C:\Users\swsx1\.codex\sessions\2026\07\26` 아래 JSONL에 보존되어 있다.

실제 사용자 메시지와 최종 응답만 다시 추출해야 할 때:

```powershell
python .omx/session_extract.py <rollout-jsonl-path>
```

---

## 2026-08-01 체크포인트: 점수·HP·결과 화면

사용자가 승인한 규칙:

- 점수는 Miss 때 기존 점수를 직접 차감하지 않는다.
- 전체 노트 대비 판정 가중치로 최대 `1,000,000`점을 정규화한다.
- Perfect `1.0`, Good `0.7`, Miss `0.0`.
- 등급은 S `95% 이상`, A `90% 이상`, B `80% 이상`, C `80% 미만`.
- HP는 100에서 시작하고 Miss마다 5 감소한다.
- 10콤보부터 Perfect `+0.5`, Good `+0.25`씩 HP가 회복된다.
- HP 0이면 음악/BGA/노트/입력을 즉시 중지하고 `FAILED` 결과 화면을 연다.
- 정상 종료는 `CLEAR` 결과 화면을 연다.

승인된 상세 계획:

- `.omx/plans/capst-score-hp-results.md`

현재 구현된 파일 (`C:\Users\swsx1\CapSt`):

- `Assets/RhythmGameSession.cs`
  - 점수, 정확도, 등급, HP, 현재/최대 콤보, 판정 횟수, 성공/실패 상태 계산.
- `Assets/ChartManager.cs`
  - 세션 상태 연결, 판정별 갱신, HP 0 즉시 실패, 음악 종료 성공 처리,
    음악/BGA/노트 정리, 결과 화면 호출.
  - 실제 시각 QA 중 HP 0 시 큐를 먼저 비운 뒤 다시 `Dequeue`하던
    `Queue empty` 예외를 발견해 미스 노트를 먼저 제거한 후 실패 처리하도록 수정.
- `Assets/GameHudSkin.cs`
  - 상단 HUD에 `SCORE 0000000`, HP 숫자와 fill bar 추가.
  - HP 30 이하 경고색, 10 이하 위험색.
- `Assets/GameResultScreen.cs`
  - `CLEAR`/`FAILED`, S~C 등급, 7자리 점수, 정확도, Perfect/Good/Miss,
    최대 콤보, 재도전, 곡 선택 버튼을 런타임 모달로 생성.
  - BGA/HUD 위 표시가 항상 보장되도록 sorting order 2000의 전용
    `Screen Space Overlay` 캔버스로 분리.
- `ProjectSettings/EditorBuildSettings.asset`
  - `SongSelectScene`을 활성 빌드 씬으로 추가.
- `Assets/Editor/RhythmGameSessionRegressionCheck.cs`
  - 점수 가중치, 등급 경계, 10콤보 회복, HP 0 즉시 실패 검사.
- `Assets/Editor/GameplayFeaturePlayModeCheck.cs`
  - 실패/성공 Play Mode 통합 검사와 시각 QA 진입 메서드.

완료된 검증:

- `RhythmGameSessionRegressionCheck.Run`: 통과, Unity 종료 코드 0.
- `GameplayFeaturePlayModeCheck.RunFailure`: 통과.
  - HP 0, `IsFailed`, 음악 정지, `FAILED` 결과 화면을 확인.
- `GameplayFeaturePlayModeCheck.RunClear`: 통과.
  - 정상 완료, 음악 정지, `CLEAR` 결과 화면을 확인.
- 최종 안정 상태에서 Unity C# 컴파일 오류 0.
- HUD의 실제 1920×1080 캡처:
  - `.omx/evidence/capst-score-hp/gameplay-hud.png`
- 실패 결과 화면 실제 Unity 창 캡처:
  - `.omx/evidence/capst-score-hp/result-failed-editor.png`
  - CJK 텍스트, 7자리 점수, C 등급, 판정 통계, 버튼이 렌더링됨.
- 성공 결과 화면 실제 Unity 창 캡처:
  - `.omx/evidence/capst-score-hp/result-clear-editor.png`
- 최종 결과 화면에서 `MAX COMBO`와 하단 버튼의 간격을 조정해 겹침 제거.
- 2026-08-01 21시대 최종 재검증:
  - 계산 회귀, 실패 Play Mode, 성공 Play Mode 모두 Unity 종료 코드 0.
  - `git diff --check` 통과.

현재 남은 작업:

- 없음. 최신 HUD/CLEAR/FAILED 세 화면을 두 독립 시각 QA 리뷰어가 확인했고
  최종 판정은 모두 `PASS`.

중요한 작업 트리 주의:

- 사용자와 이전 에이전트의 커밋되지 않은 UI/씬 변경이 많이 있다.
- `git reset`, `git checkout --`, 기존 씬/파일 되돌리기를 하지 않는다.
- 이번 기능 외 기존 변경을 정리하거나 덮어쓰지 않는다.
