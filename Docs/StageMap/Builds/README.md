# 잠든 숲 A안 — Unity 맵 초안

2026-11-09. 대상 씬: Assets/01.Scenes/Test_Stage_Map.unity.

이 문서는 Concepts/2026-11-09의 설계 이후 실제로 생성·검증한 결과를 기록한다. 조감도를 그대로 렌더한 것이 아니라 기존 EmaceArt 숲 프리팹과 생성 지형을 이용한 플레이 가능한 환경 초안이다.

## 구성

- 최대 92×92m 팔각형 이동 경계. 주변 장식 지형은 그보다 넓게 확장.
- 중앙 반경 8m, 시작 지점 반경 6m의 평지 보존.
- 6개 고원, 각 2개 경사로. 높이 2~2.5m, 경사로 폭 6m, 길이 8~10m.
- 2개 목재 다리와 단순화한 통행 충돌.
- 외곽 절벽·나무, 북쪽 고목, 바위·하층 식생.
- 빛 수정 3개·회복 제단 2개·암흑 안개의 시각 초안. 게임플레이 효과는 아직 연결하지 않음.
- 중앙 PortalSpawn_AfterWave3는 빈 위치 표시. 활성 포탈은 생성하지 않음.
- 기본 Agent용 베이크된 NavMesh와 점프 없는 미리보기 캐릭터.

씬 계층에서 StageMap_SleepingWoods_A 아래에 기능별로 구분했다. Main Camera와 Directional Light는 씬의 기존 오브젝트를 사용했다.

## 사용

1. Test_Stage_Map 씬을 열면 조감도 카메라로 전체 구성을 볼 수 있다.
2. Play를 누르면 시작 지점의 캡슐 미리보기 캐릭터를 조작한다.
3. 조작
   - WASD 이동, 마우스 이동으로 시점 회전
   - V 시점 전환 (어깨 너머 ↔ 회전), 휠 확대·축소 (회전 시점만)
   - Esc 커서 해제, 왼쪽 클릭으로 시점 조작 복귀. 커서를 해제한 상태에서는 마우스 오른쪽 드래그로도 회전 가능
   - Tab 전체 보기, R 시작점 복귀
   - 점프 없음
4. 실제 플레이어·거대 거미·웨이브 시스템은 별도 통합 대상이다. 미리보기 캡슐은 최종 플레이어가 아니다.

카메라는 StageMapThirdPersonCamera 컴포넌트로 분리했고, Target에 player를 지정한다.

- **기본 시점 (2026-11-10, 어깨 너머):** Risk of Rain 2 방식이다. 카메라 위치 = 피벗 + Euler(pitch, yaw) × (어깨, 0, -거리)이고, 카메라는 조준 방향을 그대로 본다.
  - 수치는 상세기획서 1번 문서 3항 값이다: 뒤 6.8m, 오른쪽 0.85m, 피벗 높이 1.9m, 아래 60°·위 26°, 충돌 시 최소 0.9m, FOV 60°.
  - 캐릭터는 항상 조준 방향(수평)을 본다. 화면 중앙에 십자선이 있다.
  - 벽·지형에 막히면 즉시 거리를 줄이고, 벽이 사라지면 0.5초에 걸쳐 원래 거리로 돌아간다.
- **회전 시점 (V로 전환):** 기존 방식이다. 초기 거리 6.5m, 줌 2.5~12m, 상하 각도 -15~70°, FOV 65°. 벽·지형이 가리면 SphereCast로 즉시 거리를 줄인다.
- 두 시점 모두 플레이어 자신의 콜라이더는 시야 차단 검사에서 제외한다.

## C안 1단계: 엄폐 바위·빛 수정 재배치 (2026-11-10)

C안(`Concepts/2026-11-10/design-brief-c.md`) 프로토타입 순서의 1단계를 A안 위에 적용했다. 고원·다리·제단은 A안 그대로다.

| 대상 | 변경 |
|---|---|
| 엄폐 바위 4개 (`10_C_Step1_CoverRocks`) | CoverRock_1_W (-14,6), CoverRock_2_E (15,0), CoverRock_3_SW (-19,-12), CoverRock_4_N (7,11). 폭 3.1~3.6m, 높이 약 2.5m, 캡슐 콜라이더 r1.8 h3.0 |
| 빛 수정 1 | (-10,16) → (-12,11) |
| 빛 수정 2 | (21,-13) → (11,6) |
| 빛 수정 3 | (-21,-13) → (8,-19) |

- **C안과 다른 좌표:** 바위 2개는 A안 지형과 겹쳐서 옮겼다.
  - C안 (-14,-12)는 A안 서쪽 다리와 겹쳐서 (-19,-12)로 옮겼다.
  - C안 (-3,13)은 A안 수호자 평지(0,22, 반경 10m) 안이라 (7,11)로 옮겼다.
  - C안 (14,-2)는 동쪽 다리에 너무 가까워서 (15,0)으로 옮겼다.
- **NavMesh 섬 방지:** 바위 꼭대기에 지면과 끊긴 NavMesh 섬이 생겨서, 바위마다 NavMeshModifier(Not Walkable)를 붙였다.
- **NavMesh 재 bake:** NavMesh-SleepingWoods-A.asset을 같은 GUID로 다시 bake했다. 미리보기 캡슐은 bake하는 동안 껐다.

**검증 (에디터 쿼리, Humanoid Agent)**

- 고원·경사로·시작 기준점 20곳 → 중앙 경로: 모두 PathComplete.
- 바위 양쪽 8m 경로: 4개 모두 9.6m로 돌아서 통과.
- 수정 3개 → 중앙·시작 경로: 모두 PathComplete.
- 이동 경계 안 NavMesh 삼각형 574개 중 중앙과 끊긴 것: 12개. 모두 고목 (0,37)의 줄기 속·수관 위이고, 1단계 이전부터 있었다. 웨이브 스폰이 여기에 걸리지 않도록 고목에도 같은 처리가 필요하다.
- 렌더: c-step1-overview.png, c-step1-shoulder-start.png, c-step1-shoulder-west.png.
- 아직 안 한 것: Play Mode 이동 검사, 실제 몬스터·웨이브 테스트, 원거리형 투사체 차단 확인.

## 검증

- Unity 스크립트 컴파일 성공, 확인 시점 콘솔 오류 0.
- NavMesh: 경사로 12곳의 하단·중간·상단 탐색 및 중앙까지 완전 경로 확인. 실패 0.
- Play Mode CharacterController: 경사로 12곳 직접 왕복. 모두 등반·하강 성공.
- Play Mode CharacterController: 목재 다리 2곳 직접 통과. 실패 0.
- Play Mode CharacterController: 경계 8면 바깥으로 이동을 시도했으며 모두 차단.
- 중앙·시작 보호 구역에 지형 및 미리보기 캐릭터를 제외한 장애물 콜라이더 없음.
- 검증 캐릭터는 높이 1.8m, 반경 0.35m, slopeLimit 40°, stepOffset 0.3m. 실제 팀 플레이어와 대형 수호자로 추가 검증 필요.
- 경로 결과는 sleeping-woods-validation.json, 이동 결과는 sleeping-woods-walking-checks.json.
- 실제 Unity 렌더: sleeping-woods-overview.png, sleeping-woods-walk-preview.png.
- 3인칭 카메라 Play Mode 검증: 마우스 회전, 카메라 기준 WASD 이동, 2.5~12m 줌 제한, 이동 추적, 벽 앞 거리 축소·벽 제거 후 복귀, 상하 각도 제한, 전체 보기 전환, Esc 커서 해제 통과. 결과: third-person-camera-checks.json.

## 협업 범위

- 원본 Assets/EmaceArt, 다른 팀원 코드·씬, Packages, 공용 렌더 파이프라인 설정을 수정하지 않음.
- 미리보기 코드: Assets/02.Scripts/Stage/Preview.
- 생성 메시: Assets/05.Models/StageMap/SleepingWoods.
- 복제·신규 머티리얼: Assets/06.Materials/StageMap/SleepingWoods.
- NavMesh·씬 전용 Volume Profile: Assets/11.DataTables/StageMap/SleepingWoods.
- 생성 도구: AgentScripts/StageMap. Assets 밖에서 Pipeline run_script로 실행해 반복적인 도메인 리로드를 줄임.
- 실행 전 저장되지 않은 씬 상태는 Temp/StageMap/Test_Stage_Map-before-build-20261109-180945.unity로 보존했다. Temp는 Git에서 제외되므로 장기 보관용 백업이 아니다.

## 생성 도구

BuildSleepingWoods.Build는 해당 씬에서 맵이 아직 없을 때만 실행한다. 기존 맵이 있으면 중단하므로 반복 실행으로 작업을 덮어쓰지 않는다. 초기 Build 후 Polish를 실행해 최종 나무 배치·조명·배경·안개 재질을 적용한다. Validate, Capture, FinalAudit는 후속 점검용이다. CheckWalking은 Play Mode에서 미리보기 캐릭터를 사용하고 종료 시 시작점으로 복귀한다.

현재는 공간 배치와 통행을 검증한 환경 초안이다. 최종 아트, 실제 캐릭터·수호자 전투, 저사양 성능 측정, 런 진행 시스템의 완료를 뜻하지 않는다.

## C안 전체 블록아웃 (2026-11-10)

> 현재 C안 지형은 2026-11-11 [둥근 지형 · 개울 제거](RoundedTerrain/README.md)를 적용했다. 아래 개울·여울·절벽 및 경로 수치는 초기 블록아웃 기록이며, 현재 씬의 지형·NavMesh와 다르다.

C안 「뒤틀린 순환 숲」(`Concepts/2026-11-10/design-brief-c.md`)을 별도 씬으로 만들었다.
- A안과 비교 테스트할 수 있도록 A안 씬과 A안 에셋은 그대로 둔다.
- 씬: `Assets/01.Scenes/Test_Stage_Map_C.unity`, 루트: `StageMap_SleepingWoods_C`.

**만든 방법:** `AgentScripts/StageMap/BuildSleepingWoodsC.cs`
- `Build()`
  - A안 씬을 복제해서 지형·바위·다리·기믹·기준점만 C안으로 바꾼다.
  - 외곽 절벽·숲·조명·미리보기 캐릭터·카메라는 A안 것을 쓴다.
  - C 씬이나 C 에셋이 이미 있으면 덮어쓰지 않고 멈춘다.
- `RebuildTerrainAndNavMesh()`: C 씬에서 지형 메시·텍스처·NavMesh만 같은 파일로 다시 만든다.
- `Validate()`: 경로 검사만 다시 돌린다.

**새 에셋 (모두 `-C` 접미사)**
- `Assets/05.Models/StageMap/SleepingWoods/SleepingWoods-C-Ground.asset`
- `Assets/06.Materials/StageMap/SleepingWoods/SleepingWoods-C-Ground.mat`, `SleepingWoods-C-Ground-Albedo.png`
- `Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C.asset`

**구성**

| 요소 | 내용 |
|---|---|
| 고원 | 원형(약간 불규칙) 5개: P1 +2.2, P2 +2.4, P3 +2.0, P4 +2.5, H1 +4.5. 절벽면은 지형, 바위 장식은 충돌 없음 |
| 경사로 | 폭 7m, 9개, 10~15°. H1은 P1 상부로만 이어짐 (기획서 5-3 "한 방향 경사로") |
| 개울 | 동쪽, 폭 5m, 깊이 1m. 둑은 약 59°라 걸어서 못 오름 |
| 다리 | B1 (21,-8), B2 (31,-9.5). 상판 충돌 6×8m |
| 여울 | 개울 구간마다 남쪽 둑으로 걸어 나오는 5m 완만한 출구 3개 |
| 엄폐 바위 | (-14,6), (14,-2), (-14,-12), (-3,13). 외곽 바위 6개. 모두 NavMeshModifier(Not Walkable) |
| 기믹 (시각 전용) | 빛 수정 (-12,11), (11,6), (8,-19). 제단 A1 P3 위 (-20,-26), A2 P2 위 (28,10). 암흑 안개 (-35,-6) |
| 고목 | (9,39)로 이동. 수관 함께 이동. NavMeshModifier(Not Walkable) |
| 나무 이동 | 안쪽 나무 2그루: InnerEdgeTree_3 → (43,-19), InnerEdgeTree_5 → (25,40) |

**여울을 둔 이유:** 처음 bake했을 때 개울 동쪽 구간이 NavMesh 섬이 됐다. 다리 상판 밑 공간이 1m라서 키 2m인 Agent가 다리 밑을 못 지나가고, 개울 바닥이 다리마다 끊긴 것이다. 몬스터가 떨어지면 진행이 막히므로 구간마다 여울을 냈다.

**검증 (`Validate()`, Humanoid Agent, 에디터 쿼리)**

- 44개 지점 → 중앙 경로: 모두 PathComplete.
  - 고원 상부 5곳
  - 경사로 9개 × 하단·중간·상단
  - 다리 상판 2곳
  - 개울 바닥 3구간
  - 수정 3곳, 제단 2곳, 안개, 시작 지점
- 높이 확인: 고원 상부는 각 높이, 제단은 고원 위, 개울 바닥은 -1m.
- 개울 남북 횡단: (36,-16)→(36,-4)는 13.7m(직선 12m), (26,-15)→(26,-2)는 14.5m. 개울이 장애물로 작동하고 다리가 지름길이 된다.
- 이동 경계 안 NavMesh 삼각형 573개 중 중앙과 끊긴 것: 0개. 바위·고목 위 섬도 없다.
- 렌더: sleeping-woods-c-top.png, sleeping-woods-c-overview.png, sleeping-woods-c-shoulder-start.png, sleeping-woods-c-stream-bridges.png, sleeping-woods-c-from-h1.png

**아직 안 한 것**

- Play Mode 이동 검사 (CharacterController로 경사로·여울·다리 왕복)
- 실제 Player·몬스터·거대 거미 테스트
- Slime·BossMonsterAgent용 NavMesh (현재 Humanoid만 bake)
- 암흑 안개 위치에서의 시야
- 어깨 너머 카메라가 H1·고원 절벽에 가려지는 구간
