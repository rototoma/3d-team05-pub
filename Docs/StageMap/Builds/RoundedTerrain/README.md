# C안 둥근 지형 · 개울 제거 (2026-11-11)

현재 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

언덕·경사로를 둥글게 만들고 다리 주변의 강처럼 파인 지형을 없애 달라는 요청을 반영했다. Unity Pipeline 서버의 `run_script`로 적용했으며 컴퓨터 유즈와 CLI MCP는 사용하지 않았다.

## 적용

- 기존 0.5m 격자 메시의 음수 높이 825개를 지면 높이로 메웠다. 동쪽 개울과 세 여울의 파인 부분이 사라졌다.
- 높이장 전체에 표준편차 2m, 반경 6m의 가우시안 필터를 적용했다. 고원 어깨, 경사로 양옆, 상단·하단의 꺾임을 함께 둥글게 연결했다. 고원 중심 높이는 약 2.2 / 2.4 / 2.0 / 2.5 / 4.5m로 유지된다.
- 가파른 절벽 모양을 만들던 `CliffShoulder` 장식 40개를 비활성화했다. 원본 오브젝트는 복귀용으로 씬에 남겼다.
- 나무·바닥 장식·기믹·기준점·발광 숲 장식의 높이를 새 지면 변화에 맞췄다. 두 다리는 기존 위치에 유지했다.
- 풀을 새 지면 Collider에 다시 배치했다. 1,030개 군집, 8개 메시, 25,490개 정점, 15,294개 삼각형이며 추가 Collider는 없다.
- 현재 RoR2 참고 지면 재질을 복제하고, 이전의 가파른 지형 윤곽을 표현하던 고정 마스크 강조를 껐다.
- 메시와 MeshCollider가 같은 새 메시를 참조하도록 연결하고 Humanoid NavMesh를 다시 구웠다.

원본 지형 메시·원본 NavMesh·이전 지면 재질·이전 풀 메시를 덮어쓰지 않았다. 새 지형·풀·재질은 `Assets/05.Models/StageMap/RoundedTerrain/`, 새 NavMesh는 `Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C-Rounded.asset`에 있다.

## 확인

- `verification.json`: 시작점, 고원 5곳, 경사로 9개 × 3지점, 두 다리, 메운 개울 구간을 포함한 **39곳**에서 Collider 높이 및 중앙까지의 NavMesh 경로를 확인했다. 전부 통과했다.
- 최저 지면 높이 0m, 지형 렌더·충돌 메시 일치, 지면 셰이더 오류 0.
- `walking.json`: Play 모드에서 실제 Player의 CharacterController 규격(높이 2m, 반경 0.5m, slopeLimit 52°, stepOffset 0.5m)을 복사한 임시 캡슐로 **13개 경로를 왕복한 26회 검사**를 통과했다. 경사로 9개, 다리 2개, 메운 구간 2개다. 물리 충돌을 이용한 이동 검사이며 사용자 입력과 카메라 조작의 자동화 검사는 아니다.
- Play 종료 후 편집 모드에서 재검증했다. NavMesh 관련 컴포넌트를 제외한 기존 MonoBehaviour의 직렬화 내용이 적용 전과 일치한다.
- 최종 C# 도구 수정 후 실제 `bash .husky/pre-commit` 종료 코드 0.

`before/after-hill.png`, `bridge.png`, `ramp.png`, `overview.png` 등은 동일 카메라의 비교 화면이며 `play.png`는 실제 플레이 화면이다. `changes.json`에는 높이를 조정한 배치물과 원본/신규 메시 경로가 기록되어 있다.

## 도구 · 복귀

도구: `AgentScripts/StageMap/RoundSleepingWoodsTerrain.cs`.

- `Prepare`: 현재 C 씬을 `Temp/RoundedTerrain/before.unity`로 복사하고 게임플레이 컴포넌트 기준을 보존한다. 기존 백업을 덮어쓰지 않는다.
- `Apply`: 새 메시·재질·풀·NavMesh 생성, 씬 연결, 비교 화면 및 검사 결과 기록. 이미 적용했다면 중단한다.
- `Validate`: 편집 모드에서 충돌·NavMesh 경로·셰이더·컴포넌트 보존 확인.
- `CheckWalking`: Play 모드에서 임시 CharacterController의 충돌 이동 검사 후 삭제, 플레이 화면 저장.

이전 C 지형 생성기 `BuildSleepingWoodsC.RebuildTerrainAndNavMesh`는 개울이 있는 초기 블록아웃을 만드는 과거 도구다. 현재 씬에 재적용하면 이번 지형이 교체되므로 현재 시안의 재생성 도구로 사용하지 않는다. 복귀가 필요하면 저장된 로컬 백업을 별도 씬으로 열어 비교한다. `Temp` 백업은 Git에 포함되지 않는다.

지형 통행 구조가 바뀌어 기존의 '다리를 통한 지름길'과 'H1 한 방향 접근'은 더 이상 보장하지 않는다. 이번 요청대로 둥근 지형과 막힘 없는 다리 주변을 우선했다. 다른 Agent 타입, 실제 적의 추적과 전투 밸런스는 별도 검증 대상이다. 커밋·스테이징·푸시는 하지 않았다.
