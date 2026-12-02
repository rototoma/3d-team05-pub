# C안: Shift 모드 화면 전환 연결 복구

2026-11-11. 팀 캐릭터 연결 시 `PlayerModeController`는 유지했지만 `ModeCameraEffect`를 C안 Main Camera에 가져오지 않아 모드별 화면 변화가 없었다. 이 누락을 복구했다.

- Main Camera에 팀의 기존 `ModeCameraEffect`와 필요한 `Volume`을 추가했다.
- `_playerMode`를 새 `Player`의 `PlayerModeController`에 연결했다.
- C안 StageLocal_GlobalVolume의 우선순위가 10이므로 카메라 모드 Volume은 20, Weight=1, Global로 설정했다. 이로써 모드 효과가 기존 씬 후처리에 덮이지 않는다.
- 팀의 `ModeCameraEffect.cs`, `PlayerModeController.cs`는 수정하지 않았다. `hyewon`/`MonsterScene`과 같은 전환 코드·기본 프리셋을 사용한다.
- 원래 기본값은 빛 모드 Exposure +0.6/Contrast5/Saturation15, 어둠 모드 -1.3/30/-40 및 차가운 Color Filter다. 어둠 룩은 현재 숲에서 상당히 어둡게 보이는 원래 프리셋 값 그대로다.
- 캐릭터 재질이나 월드 조명을 바꾸는 대신 모드별 화면 후처리를 연결했다. 기존 C안의 조명·하늘·안개·스타일러 에셋은 유지한다.

## 확인

- `validation.json`: 컴포넌트·타겟·Volume 우선순위·원본 팀 스크립트 해시 보존·씬 저장 확인.
- `shift-verification.json`: 실제 Input System에 왼쪽/오른쪽 Shift 상태 이벤트를 전달해 Unity의 정상 입력 업데이트로 검사했다. LeftShift Light→Dark, RightShift Dark→Light, 각 룩 Exposure 변경, 전환 후 Time.timeScale=1 모두 통과했다. 임시 키보드는 제거했다.
- 초기 백그라운드 테스트는 Game View 포커스 및 Run In Background 정책에 의해 입력이 처리되지 않았다. 최종 자동 검사 중에만 런타임 백그라운드 입력을 임시 허용하고 모든 설정을 원래 값으로 복구했다. 영구 InputSettings나 프로젝트 설정을 바꾸지 않았다.
- `play-light/dark.json`과 `play-light/dark.png`에 모드·후처리 값과 실제 HDR Play 화면을 기록했다.
- 콘솔 오류·경고 0, 팀 `.husky/pre-commit` 검사 종료 코드 0.

Edit Mode에서 씬을 저장한 후 Play로 시험했다. 완료 시 빛 모드로 돌아왔고 Play는 유지했다. Game 창에 포커스를 두고 Shift를 누르면 된다. 스테이징·커밋·푸시는 하지 않았다.

도구: `AgentScripts/StageMap/RestorePlayerModeEffect.cs`. 적용 전 씬 복사본: `Temp/StageMap/TeamPlayer/ModeSwitch/C-before-mode-effect-*.unity` (로컬 임시 보존).
