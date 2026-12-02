# 루멘 HUD 에셋과 전용 씬

최신 UI 시안과 `Docs/UI/LumenHUDComponentGuide.md`를 바탕으로 만든 배치용 UI다. 몬스터에 붙는 빛 스택 표식은 포함하지 않는다.

## 열어볼 파일

| 항목 | 경로 |
| --- | --- |
| 새 씬 | `Assets/01.Scenes/LumenHUD_Reference.unity` |
| 전체 HUD 프리팹 | `Assets/03.Prefabs/UI/LumenHUD/LumenHUD_Canvas.prefab` |
| 개별 UI 프리팹 | `Assets/03.Prefabs/UI/LumenHUD/`의 AugmentBar, EnemyCounter, PlayerStatus, ActionBar, Crosshair |
| 개별 아이콘 PNG 9종 | `Assets/04.Images/UI/LumenHUD/Icons/` |
| 아이콘 원본 시트 | `Assets/04.Images/UI/LumenHUD/Source/LumenHUD_Icons.png` |
| 바·패널·테두리·조준점용 기본 스프라이트 | `Assets/04.Images/UI/LumenHUD/Primitives/` |
| 전용 폰트 복사본 | `Assets/04.Images/UI/LumenHUD/Fonts/LumenHUD_Korean.asset` |
| HUD 없는 미리보기 배경 | `Assets/04.Images/UI/LumenHUD/Preview/LumenHUD_Backdrop.png` |
| Pipeline 생성·검증 스크립트 | `AgentScripts/UI/BuildLumenHud.cs` |

## 씬 구성

- `PreviewBackdrop_ToggleOffForGameplay`: 정적 미리보기 배경만 표시하는 별도 Canvas. 실제 전투 씬에 HUD를 옮길 때는 제외한다.
- `LumenHUD`: 좌상단 증강 목록, 우상단 남은 적 수, 중앙 조준점, 좌하단 레벨·경험치·체력 묶음, 우하단 행동 아이콘.
- `LumenHUD_PreviewCamera`: 배경색을 제공하는 미리보기 카메라.

기존 `UI_Scene`과 팀원 스크립트·프리팹은 수정하지 않았다. 전용 폰트는 기존 SDF 에셋을 복사해 사용하므로, 원본 폰트 에셋에 글자나 머티리얼 변경을 저장하지 않는다.

## Canvas 설정

`UI_Scene`에 저장된 Canvas 설정을 기준으로 새 Canvas에 적용했다.

| 설정 | 값 |
| --- | --- |
| Render Mode | Screen Space - Overlay |
| Pixel Perfect | Off |
| UI Scale Mode | Scale With Screen Size |
| Reference Resolution | 1920 × 1080 |
| Screen Match Mode | Match Width Or Height |
| Match | 0.5 |
| Reference Pixels Per Unit | 100 |
| Additional Shader Channels | TexCoord1, Normal, Tangent |

## 편집할 요소

| 요소 | 편집 위치 |
| --- | --- |
| 증강 아이콘·중첩 | `LumenHUD/AugmentBar/AugmentSlot_*` |
| 남은 적 수 | `LumenHUD/RemainingEnemiesPanel/RemainingCount`의 TMP 텍스트 |
| 레벨 | `LumenHUD/PlayerStatusPanel/Level`의 TMP 텍스트 |
| 경험치 | `PlayerStatusPanel/ExperienceTrack/ExperienceFill`의 Image Fill Amount |
| 체력 채움·수치 | `PlayerStatusPanel/HealthTrack/HealthFill`, `HealthValue` |
| 행동 아이콘·키 | `LumenHUD/ActionBar`의 각 슬롯 `IconBackground/Icon`, `KeyTag/Key` |
| 회피 쿨타임 | `ActionBar/Dodge/IconBackground/CooldownOverlay`, `CooldownSeconds` |

행동 순서는 `M1 → M2 → SPACE → SHIFT`이며 전환은 가장 오른쪽이다. 수치와 쿨타임은 배치 확인용 고정 예시다. 플레이어·증강 데이터·쿨타임 타이머와의 실시간 연결은 포함하지 않는다.

## 확인 결과와 남은 검증

- 새 씬의 로컬 fileID 참조와 중복 여부를 검사했다.
- 표시하는 글자들이 전용 폰트 복사본에 있는지 검사했다.
- 원본 `UI_Scene`의 파일 해시가 유지되는 것을 확인했다.
- 생성 스크립트를 프로젝트의 Unity DLL 참조로 컴파일했다.
- **씬의 UI 배치·구성은 사용자 육안 확인 완료.** 사용자가 씬과 구성이 정상적으로 들어간 것을 직접 확인했으며, 이를 이번 배치 작업의 확인 결과로 기록한다. 추가 자동 렌더 재검증은 생략한다. Pipeline 자동 렌더 실행 완료를 뜻하지는 않는다.
- 팀 pre-commit 실행은 Git Bash의 `NtCreateDirectoryObject / 0xC0000022` 오류로 실행할 수 없었다. hook의 `dotnet format` 명령도 솔루션 Restore 실패로 완료되지 않았다. 기존 게임 C# 파일은 수정하지 않았다.

구조 검사 결과는 `structural-checks.json`, 에셋 목록은 `asset-manifest.json`에 저장했다.

사용자 확인 결과는 `user-layout-review.json`에 기록했다.

## Pipeline에서 확인·다시 생성

연결 가능한 환경에서 새 씬을 연 다음 다음 명령으로 검증한다.

```powershell
unity command open_scene --path Assets/01.Scenes/LumenHUD_Reference.unity --additive true
unity command run_script --file AgentScripts/UI/BuildLumenHud.cs --entry Team05.LumenHud.Authoring.BuildLumenHud.Validate
```

열려 있는 전용 씬을 그대로 검증하고 해상도별 PNG를 렌더하려면 아래 명령을 실행한다. 씬을 닫을 필요는 없다. 원본 씬을 저장하거나 다시 생성하지 않고, 복사본을 격리된 미리보기 씬에 렌더한다.

```powershell
unity command run_script --file AgentScripts/UI/BuildLumenHud.cs --entry Team05.LumenHud.Authoring.BuildLumenHud.VerifyAndRender --timeout_ms 60000
```

`Run`도 전용 씬이 이미 열려 있으면 검증·렌더만 실행한다. 전용 씬이 닫혀 있을 때는 아래 명령으로 새로 생성한다. 이 경우 다른 씬은 닫거나 저장하지 않고 새 씬을 추가로 연다. **전용 씬과 전용 프리팹을 다시 저장**하므로, 그 파일에 별도 수정 사항이 있으면 먼저 보존한다.

```powershell
unity command set_autotick --enable true
unity command run_script --file AgentScripts/UI/BuildLumenHud.cs --entry Team05.LumenHud.Authoring.BuildLumenHud.Run --timeout_ms 60000
```

실행 단계·오류는 `execution-status.json`에 자동 저장된다. `stage`가 `completed`일 때 1920×1080, 1280×720, 2560×1080 미리보기와 투명 HUD PNG 생성까지 끝난 것이다. `verification.json`만 있는 상태는 렌더 완료를 뜻하지 않는다.
