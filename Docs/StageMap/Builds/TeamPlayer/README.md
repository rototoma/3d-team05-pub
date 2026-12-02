# C안: 팀 플레이어 캐릭터 연결

2026-11-11. 사용자가 현재 씬에 가져온 `Player`와 `@PlayerManager`를 실제 플레이 대상으로 연결했다. 대상은 `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`다.

## 변경

- 이동용 더미 `StageMap_SleepingWoods_C/09_MapPreview_Player`를 씬에서 제거했다. 더미용 공용 스크립트 파일은 다른 씬에서도 사용할 수 있으므로 유지했다.
- 새 `Player`는 이전 더미의 시작 위치 `(0,0.08,-30)`와 방향에 배치했다.
- 기존 Main Camera의 `StageMapThirdPersonCamera._target`을 새 Player로 연결했다. 숄더뷰·마우스 회전·충돌 회피·Tab 조감도 등 맵 미리보기 기능은 유지했다. 팀원의 `CameraController`를 중복 부착하지 않았다.
- `@PlayerManager`의 비어 있던 `_player` 참조를 새 Player로 연결했다.
- 팀원의 `PlayerMovement`, `PlayerDodge`, `PlayerController`, `PlayerModeController`, `PlayerAim`, `PlayerStatus`, 빛/어둠 공격 컴포넌트와 해당 수치는 그대로 사용한다. 기존 더미 이동과 중복 실행되지 않는다.
- 원본 Humanoid Avatar, `PlayerAC.controller`, 스탯 SO, 광탄 프리팹, 스킨드 메시, FBX 내 `Paladin_MAT`의 URP/Lit 재질은 유지했다. 캐릭터에 환경 스타일러나 색 테마를 적용하지 않았다.
- 가운데의 독립적인 `Cube`·`Capsule`은 과거 재질 테스트용 오브젝트이므로 유지했다. 실제 이동용 플레이어와는 별개다.

## 검증

- `validation.json`: 이동용 더미 및 활성 StageMapPreviewRig 0, 카메라/매니저 참조 정상, 팀 이동/컨트롤러 활성, 원본 Humanoid Animator 연결 확인. 허용한 Player 루트 위치·방향, 카메라 타겟, 매니저 타겟, 더미 제거 외 기존 씬 컴포넌트 보존 검사 통과.
- 작업 시작 당시 존재한 스크립트·플레이어 모델/프리팹/애니메이션/스탯·맵 모델/재질·NavMesh·Settings 파일의 해시 변경 0. 다른 작업 중이던 스타일 도구 변경도 유지했다.
- 실제 Play에서 새 캐릭터가 이동하고 지형 높이를 따라 접지하며 카메라가 추적하는 것을 관찰했다. `play-inspection.json`에 스탯 초기화, Humanoid 애니메이터 초기화, 양손 본, PlayerManager, 조준 카메라, 단일 카메라 제어 컴포넌트를 기록했다.
- `play-team-player.png`는 실제 Play 카메라 화면이다. 확인 도중 사용자 이동·시점 변화가 있어 초기 스폰 시점과는 다를 수 있다.
- 콘솔 오류/경고 0. 팀 `.husky/pre-commit` 실제 검사 종료 코드 0.
- 전투 입력과 전체 콤보·피격·회피 밸런스를 자동 검증한 것은 아니다. 기존 공격·회피 코드를 변경하지 않고 연결 상태와 플레이어의 기본 이동/카메라 실행을 확인했다.

씬은 연결 직후 편집 모드에서 저장했다. 사용자가 이어서 조작할 수 있도록 완료 시 Play를 켜둔다. Play 중 이동한 위치는 기본 스폰 위치로 저장하지 않았다. 커밋·스테이징·푸시는 하지 않았다.

현재 조작: WASD 이동, 마우스 시점, Space 회피, Shift 모드 전환, 좌클릭 공격. 카메라 부가 기능은 V 시점 변경, Tab 조감도, Esc 커서 해제다. 이전 더미 컴포넌트의 R 리셋/GUI는 함께 제거됐다.

후속 복구: 초기 연결에서 누락했던 `ModeCameraEffect`를 Main Camera에 추가하고 새 Player에 연결했다. 모드 Volume 우선순위를 20으로 두어 C안의 기존 우선순위10 후처리보다 높은 우선순위로 적용되도록 했다. 좌우 Shift로 빛↔어둠 상태와 화면 효과가 실제 전환되는 것을 확인했다. 상세 기록은 `ModeSwitch/README.md`를 참고한다.

실행 도구는 `AgentScripts/StageMap/IntegrateTeamPlayer.cs`의 `Prepare → Apply`다. 적용 전 가져온 캐릭터와 미저장 변경까지 포함한 복사본은 `Temp/StageMap/TeamPlayer/C-before-team-player-*.unity`에 있다. 이는 Git에 포함되지 않는 로컬 임시 보존본이다. 팀원 코드·원본 프리팹을 수정하거나 새 런타임 어댑터를 추가하지 않았다.
