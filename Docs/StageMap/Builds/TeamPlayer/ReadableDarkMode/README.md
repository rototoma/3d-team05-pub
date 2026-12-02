# C안: 어둠 모드의 화면 가독성 유지

2026-11-12. Shift 어둠 전환 때 화면이 거의 검게 되던 문제를 C안에서 조정했다.

## 변경

- 공용 `Assets/02.Scripts/Camera/ModeCameraEffect.cs`에는 기존 `_lightLook`, `_darkLook`에 `[SerializeField]`만 추가했다. 원래 초기값과 전환 로직은 유지하면서 씬별 값을 Inspector에서 저장할 수 있게 했다. 새 모드 효과나 병행 제어 컴포넌트를 만들지 않았다.
- C안 Main Camera의 어둠 값만 재설정했다. 빛 모드 값은 유지했다.

| 어둠 모드 항목 | 이전 | C안 수정 |
|---|---|---|
| Post Exposure | -1.3 | +0.6 (빛 모드와 동일) |
| Contrast | 30 | 5 |
| Saturation | -40 | 0 |
| Color Filter | (0.6,0.58,0.82) | 흰색 |
| Vignette Intensity | 0.5 | 0.1 |
| Bloom Intensity | 0.3 | 0.75 |
| Bloom Tint | (0.6,0.4,1) | (0.82,0.83,1) |

어둠 모드는 밝기 저하 대신 낮은 채도와 차가운 발광 색으로 구분한다. 기존 Shift 입력, 0.25초 전환, 전환 중 시간 배속과 복구 로직은 그대로다. Inspector에서 Main Camera → Mode Camera Effect → Dark Look을 열어 C안 값만 다시 조정할 수 있다.

다른 씬 파일·플레이어 입력 코드는 수정하지 않았다. 다른 씬은 기존 초기값을 사용한다. 원본 캐릭터 재질·지형·월드 조명·안개·하늘과 기존 사용자 변경도 유지했다.

## 검증

- `validation.json`: C안에서 모드 효과 컴포넌트만 변경, 다른 씬·입력 파일 해시 변경 0, 빛/어둠 Exposure +0.6, 필터 흰색, 비네트 0.1, 타겟 연결 및 씬 저장 확인.
- `play-verification.json`: 실제 Input System 키 이벤트로 좌우 Shift 전환, 적용 값, Time.timeScale=1 복구를 확인했다. 자동 검사 중의 백그라운드 입력 설정은 원래 값으로 돌렸다.
- `light.png`, `dark.png`: 실제 Play의 HDR 렌더. 검사 화면 지면 영역의 평균 sRGB 밝기는 어둠/빛 약 1.04배였다. 특정 화면의 비교이며 모든 배치·카메라에서의 물리적 조도 보장을 뜻하지 않는다.
- Unity 컴파일 성공. 최종 `.husky/pre-commit` 검사 종료 코드 0. 작업 영역 로드 안내 경고는 있었지만 서식·코드 규칙 위반은 없었다.
- 테스트 Play의 현재 Console 오류/경고는 0이었다. Pipeline 누적 로그에는 작업 전 2026-11-12 13:19 KST의 `LightMissile(Clone)` ParticleSystem 누락 오류가 남아 있었다. 이번 모드 밝기 작업에서 광탄 코드나 프리팹은 변경하지 않았다.

검증 후 편집 모드로 종료하고 씬을 저장했다. 커밋·스테이징·푸시는 하지 않았다. 도구: `AgentScripts/StageMap/ConfigureReadableDarkMode.cs`. 적용 전 복사본은 `Temp/StageMap/ReadableDarkMode/C-before-readable-dark-*.unity` (로컬 임시 보존)다.
