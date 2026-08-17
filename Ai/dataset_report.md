# osu! 데이터셋 검사 보고서

## 요약

- 전체 채보: **26개**
- 4K Mania 학습 적합: **14개**
- 오디오 파일: **26개**
- 노트: **77,916개** (롱노트 24,670개, 31.7%)
- 고유 곡/아티스트/매퍼: **26/26/24**
- 동일 채보/오디오 그룹: **0/0**

## 판정

- ⚠️ Only 14 eligible 4K charts; hundreds to thousands are recommended before judging model generalization.
- ⚠️ Non-4K charts must be filtered or converted before training.
- ⚠️ At least one chart references a missing audio file.

## 채보별 결과

| 파일 | Mode | 키 | 노트 | LN | 오디오 | 판정 |
|---|---:|---:|---:|---:|---|---|
| song1/test.osu | 3 | 4 | 528 | 83 | OK | 적합 |
| song10/Aiobahn +81 feat. Nanahira & Pmarusama. - Ten Ten Tengoku Jigokugoku (Bacon Haniwa) [Hell on Heaven].osu | 3 | 4 | 4210 | 0 | OK | 적합 |
| song2/ELISA - ebullient future (English Ver.) (Stella-) [ever forever].osu | 3 | 4 | 2577 | 0 | OK | 적합 |
| song3/Arkitech - Dehumanise 2007 (tyrcs) [Metaphorical Self-Reference].osu | 3 | 7 | 9309 | 3362 | OK | not_4k |
| song4/AAAA - Devil Connection (Murumoo) [AAAAFanboy's Normal].osu | 3 | 4 | 328 | 83 | OK | 적합 |
| song5/TIA feat. Le Thien Hieu - Ai Dua Em Ve (Cukak Remix) (Agnes Tachyon Low Cortisol Edit) (Cut Ver.) (Slowpoke104) [High Cortisol Normal].osu | 3 | 4 | 95 | 25 | OK | 적합 |
| song6/Maeshima Ami - Wish for you (TV Size) (mirac1e_xf) [nai's Easy].osu | 3 | 4 | 273 | 55 | OK | 적합 |
| song7/Mrs. GREEN APPLE - lulu. (TV Size) (Kibitz) [Sava's Normal].osu | 3 | 4 | 512 | 91 | OK | 적합 |
| song8/Discord Registers - Kiri Kakaru Meiya ~Foggy Night~ (M4xWasHere) [Normal].osu | 3 | 4 | 923 | 31 | OK | 적합 |
| song9/MIMI feat. Kasane Teto SV - Trick Heart (Dereck101026) [Normal].osu | 3 | 4 | 784 | 10 | OK | 적합 |
| 새 폴더/Lindsey Stirling - Senbonzakura (MrSergio) [Normal].osu | 0 | 3.5 | 268 | 0 | OK | not_mania, not_4k |
| 새 폴더 (2)/penoreri - Vacant Rhapsody (ruka) [Empty and Fervor].osu | 3 | 7 | 7600 | 2600 | OK | not_4k |
| 새 폴더 (2) - 복사본/Sayuri x MY FIRST STORY - Reimei (ExNeko) [Foredawn.].osu | 3 | 7 | 6700 | 5960 | OK | not_4k |
| 새 폴더 (3) - 복사본/kei_iwata feat. Lycoris Radiata - Frontier Explorer (Blocko) [Voyager].osu | 3 | 7 | 4482 | 0 | OK | not_4k |
| 새 폴더 (4) - 복사본/nowisee - Ko Inu (ruka) [euphotic].osu | 3 | 4 | 3500 | 2300 | OK | 적합 |
| 새 폴더 - 복사본/Veil of Maya - Mikasa (Bergy) [Normal].osu | 0 | 3.1 | 156 | 0 | OK | not_mania, not_4k |
| 새 폴더 - 복사본 (10)/jizue - rosso (Live at Kyoto Concert Hall 2019.10.19) (Evening) [unconditionally].osu | 3 | 7 | 9619 | 2712 | 누락 | not_4k, missing_audio |
| 새 폴더 - 복사본 (11)/EZFG - Glucagon (Critical_Star) [4K Easy].osu | 3 | 4 | 476 | 0 | OK | 적합 |
| 새 폴더 - 복사본 (2)/xi - .357 Magnum (Akali) [4K Normal].osu | 3 | 4 | 525 | 52 | OK | 적합 |
| 새 폴더 - 복사본 (3)/BEMANI Sound Team HuMeR feat. Fernweh - Sakazuki (Wonki) [aci's Against].osu | 3 | 7 | 4130 | 305 | OK | not_4k |
| 새 폴더 - 복사본 (4)/Co shu Nie - asphyxia (ruka) [eZmmR's 4K anesthesia].osu | 3 | 4 | 2533 | 1976 | OK | 적합 |
| 새 폴더 - 복사본 (5)/YOASOBI - Idol (eZmmR) [Kana  4K Normal].osu | 3 | 4 | 1347 | 612 | OK | 적합 |
| 새 폴더 - 복사본 (6)/Sayuri - Hana no Tou (Lung_P) [Taikutsu].osu | 3 | 7 | 7100 | 4300 | OK | not_4k |
| 새 폴더 - 복사본 (7)/DJ Sharpnel - KLASSIKER EINHEIT (Arona) [BMS LV.23 [Yasashiku]].osu | 3 | 7 | 6876 | 21 | OK | not_4k |
| 새 폴더 - 복사본 (8)/Kraus - Pitch Fucker (capsafangirl) [diplacusis].osu | 3 | 7 | 2607 | 0 | OK | not_4k |
| 새 폴더 - 복사본 (9)/MisoilePunch ~Take No Complete~ - Levier'n NabYss (taba2) [NOVICE].osu | 3 | 7 | 458 | 92 | OK | not_4k |

## 권장 조치

1. `eligible_4k=true`인 채보만 현재 4레인 모델 학습에 사용합니다.
2. 곡 단위로 train/validation/test를 분리해 같은 곡이 여러 분할에 들어가지 않게 합니다.
3. 최소 수백 곡, 가능하면 수천 채보까지 확장한 뒤 난이도·BPM·장르 분포를 다시 검사합니다.
4. 생성 결과는 노트 밀도, 동시치기, 롱노트 비율과 실제 플레이 테스트로 평가합니다.
