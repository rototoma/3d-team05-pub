# 에셋 스타일 비교 씬 — 1차 시안 (제안)

2026-11-11. Unity 6000.3.22f1 / URP 17.3.

씬: `Assets/01.Scenes/LookDevelopment/AssetStyleComparison.unity`.

씬을 열면 왼쪽 `01_Original_Materials`와 오른쪽 `02_Unified_Toon`에서 동일한 모델을 같은 조명으로 비교할 수 있다. 기존 C안 맵에 스타일을 적용하는 작업은 포함하지 않았다. 플레이 가능한 전투 씬이 아닌 재질 검토용 씬이다.

## 구성과 의도

- 플레이어 모델, Beholder, Slime, Forest Meadows 나무·바위, Swamp 나무, Necropoly 돌의 7개 샘플과 공통 바닥.
- 원본 기본색·기본 텍스처·UV·메시·노멀 유지. 금속·노멀맵·AO 등 PBR 세부 표현은 복제한 툰 재질에서 생략하도록 구현했다. 해당 맵의 사용 여부는 `verification.json`에 기록된다.
- 역할별 명암과 림 라이트를 적용했다. 바닥에는 림을 넣지 않고, 환경·식생은 약하게, 캐릭터는 더 강하게 표현한다. 그림자와 림의 기본색은 무채색이다.
- 전용 셰이더는 URP의 일반 Forward와 클러스터 추가 조명 경로, 그림자, 깊이/노멀 패스, 안개, 알파 컷아웃, 활성 발광맵을 지원한다. 이번 샘플은 불투명 재질이며 발광맵·컷아웃의 별도 시각 검증은 하지 않았다.
- 원본 팔레트를 유지한 1차 비교다. 색 테마·외곽선·Bloom·안개를 적용하지 않았다. Global Volume은 Neutral Tonemapping, 노출·대비·채도 보정 0이다.
- 두 비교군의 배치·크기·카메라 설정은 같다. 샘플의 비교용 높이를 맞췄으므로 게임 내 실제 크기 비율을 판단하는 자료로 쓰지 않는다.
- 플레이어 FBX는 임포트된 기본 흰색 재질을 그대로 사용한다. 텍스처가 있는 `Paladin_diffuse.mat`으로 바꾸는 작업은 이 시안에 포함하지 않았다. 애니메이션·게임 동작은 비활성화한 정지 포즈다.

## 확인하는 방법

2026-11-11 추가 조정: 캐릭터·환경·식생의 중간 명암을 없애 2단계 명암으로 강화했다. 그림자 밝기는 기존 0.55에서 캐릭터 0.20 / 환경 0.25 / 식생 0.28로 낮추고, 명암 경계 폭은 0.018~0.03, 주변광 기여도는 0.08~0.10으로 낮췄다. 바닥은 그림자 0.38, 경계 폭 0.06으로 상대적으로 부드럽게 유지한다. 생성 재질 7개와 비교 씬 전용 프리셋 4개에 적용했으며, 기본색·텍스처·UV·발광 등 다른 재질 속성이 동일함을 파일 비교로 확인했다. 변경 전 이미지는 `soft-comparison.png`, `soft-shoulder-unified.png`에 보존했다.

1. 비교 씬을 열고 Game 뷰에서 왼쪽과 오른쪽을 비교한다.
2. 오른쪽 모델을 선택한 뒤 Renderer의 복제 재질을 조정한다. `Shade Threshold`, `Shade Softness`, `Middle Tone`, `Cool Shadow`, `Edge Strength`가 주요 항목이다.
3. `Tools → Team05 → Asset Style Comparison → Refresh Preview Captures` 또는 `Ctrl+Shift+F8`로 이미지를 다시 만든다. 비교 씬의 글자 배율과 Volume 분리 설정을 정리하고 씬을 저장한다.
4. 원본 씬을 동시에 열어 두어도 캡처 중에는 씬 컬링 마스크와 Volume 레이어를 분리한다. 캡처 종료 후 일반 Scene/Game 뷰 표시를 복원한다.

`Build Comparison Scene`은 결과가 없는 경우의 최초 생성용이다. 기존 비교 씬이나 생성 재질 폴더가 있으면 중단한다. `Presets`는 생성 시 재질에 값을 복사하는 프리셋이다. 프리셋을 수정해도 기존 재질이 자동으로 갱신되지는 않는다.

## 파일

| 파일 | 내용 |
|---|---|
| `comparison.png` | 같은 조명에서 원본/툰 재질 전체 비교 |
| `shoulder-original.png`, `shoulder-unified.png` | 동일 위치·방향의 원본/툰 숄더뷰 비교 |
| `unified.png` | 툰 적용군 확대 |
| `verification.json` | 재질별 색·텍스처·UV 보존 및 원본 파일·셰이더 검사 |

코드: `Assets/02.Scripts/Art/Editor/AssetStyleComparisonBuilder.cs`.

전용 셰이더·생성 재질·복제 프리셋·Volume: `Assets/06.Materials/LookDevelopment/AssetStyleComparison`.

## 검증과 범위

Unity 컴파일과 실제 렌더를 확인했고, 저장 후 씬을 다시 열어 확인했다. 최초 생성 중 원본 의존 파일 74개를 비교했으며, Unity가 Beholder 재질의 호환용 `_MainTex` 속성을 자동 갱신한 것을 검사에서 발견했다. 해당 속성은 원래 값으로 복원하고 최종 Git diff로 원본 재질에 변경이 없음을 확인했다. 초기 검사의 실패와 최종 복원 결과는 검증 JSON에 구분해 기록한다.

기존 게임 코드와 스타일 도구 파일은 수정하지 않았다. 작업 중 별도로 저장된 C안 씬 변경은 보존했다. `.husky/pre-commit` 실제 실행 종료 코드 0을 확인했다. 스테이징·커밋·푸시는 하지 않았다. 목표 기기 성능과 실제 전투 화면의 가독성 검증은 후속 작업이다.
