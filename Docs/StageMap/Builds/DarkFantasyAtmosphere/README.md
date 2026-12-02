# C안 다크 판타지 분위기

2026-11-10. 사용자 요청에 따라 스타일러 대신 씬의 조명·안개·스카이박스·후처리만 조정했다. 대상은 `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

## 방향

근거리 교전 공간은 걸을 곳과 경사면을 읽을 수 있게 유지하고, 원경은 채도가 낮은 청회색 안개와 남색 하늘로 분리한다. 배경에 보라색이나 강한 금빛을 넓게 쓰지 않아 빛/어둠 효과에 강조색을 남긴다. 강한 전체 색 필터 대신 어두운 영역 위주로 차가운 색을 적용하며 밝은 효과의 색은 중립적으로 유지한다.

첫 렌더는 어두운 면의 가독성이 부족해 달빛과 약한 무그림자 보조광을 보강했다. 화면 전체를 검게 누르는 방식으로 마무리하지 않았다.

## 최종 설정

| 항목 | 설정 |
|---|---|
| 주광원 | 차가운 달빛 `#CBD4E7`, 강도 1.02, 회전 (38, -42, 0), 부드러운 그림자 강도 0.9 |
| 보조광 | `StageMap_SleepingWoods_C/08_Atmosphere/Atmosphere_ReadabilityFill`, Directional, `#9CACBA`, 강도 0.12, 회전 (64,145,0), 그림자 없음 |
| 주변광 | Trilight, 하늘 `#63788D` / 수평 `#3F5265` / 바닥 `#253549` |
| 안개 | Linear, `#4D6271`, 시작 24m / 끝 120m. 거리 안개이며 볼류메트릭·높이 안개가 아님 |
| 스카이박스 | 기존 `Team05/StageMap/AtmosphereSky` 셰이더를 쓰는 새 머티리얼. 원본 셰이더는 수정하지 않음 |
| 노출·대비·채도 | +0.15 EV / 10 / -8, Color Filter 흰색 |
| 톤매핑 | ACES |
| 블룸 | 강도 0.32 / 임계값 1.1 / 산란 0.55, 중립 색 |
| 비네트 | 강도 0.15 / 부드러움 0.4 |
| 영역별 색 보정 | ShadowsMidtonesHighlights: 차가운 그림자, 중립 하이라이트 |

전용 에셋: `Assets/06.Materials/StageMap/DarkFantasyAtmosphere/C_NightSky.mat`, `C_DarkFantasy_Profile.asset`. Volume의 Shared Profile과 RenderSettings의 Skybox 참조만 새 에셋으로 연결한다. 원래 `RoR2Study/C_Atmosphere.mat`와 `C_Atmosphere_Profile.asset`은 유지했다. 새 Volume 컴포넌트는 모두 프로필의 영구 subasset으로 저장했다.

## 보존과 검증

- 스타일러 Editor 코드·프리셋·기존 셰이더·오브젝트 재질·텍스처를 수정하지 않았다. `StageStylized.shader`에 남아 있는 기존 미커밋 변경은 앞선 스타일 도구 작업분이며 이번 작업에서 바뀌지 않았다.
- 기존 Renderer/Collider/MeshFilter 직렬화와 관련 폴더 파일의 SHA-256을 적용 전후 비교했다. `validation.json`의 `stylersMaterialsGeometryAndNavigationUnchanged: true`. Player·VFX 원본, 기존 파이프라인 설정, 모델·NavMesh·카메라 코드도 포함한다.
- 지형·배치·충돌·미리보기 캐릭터·카메라 조작은 유지했다. 기존에 저장되지 않았던 씬 상태까지 `Temp/StageMap/DarkFantasyAtmosphere/C-before-atmosphere-*.unity`로 먼저 보존했다. Temp는 Git에서 제외되는 로컬 임시 보존본이다.
- Play에서 HDR·후처리 활성, 적용된 블룸/노출/채도, 두 광원, 캐릭터 접지를 확인했다. `play-check.json` 참조.
- Play 종료 후 보존 검사 재통과, 씬 저장 완료, 임시 대조 샘플 없음. 확인 시점 콘솔 오류·경고 0.
- 보조광 하나를 추가했으므로 렌더 비용이 완전히 동일하다는 뜻은 아니다. 최종 전투 부하의 성능 측정은 별도다.

## 화면

- `before-shoulder.png` / `after-shoulder.png`: 동일한 고정 어깨 시점.
- `before-highground.png` / `after-highground.png`: 높은 고원에서의 지형 가독성.
- `before-overview.png` / `after-overview.png`: 전체 분위기.
- `before-contrast-samples.png` / `after-contrast-samples.png`: 같은 HDR 금빛/보라색 임시 샘플의 대비와 블룸 확인. **실제 공격 VFX가 아니며 씬에 저장하지 않았다.** 현재 C안에는 실제 빛/어둠 공격 연출이 통합되어 있지 않아 최종 연출은 통합 후 추가 확인해야 한다.
- `play-shoulder.png`: 실제 Play 카메라 렌더.

비교 캡처는 HDR RenderTexture에서 블룸·톤매핑을 계산한 후 sRGB PNG로 변환했다. 적용 전 이미지도 보존된 기존 하늘·프로필과 기록된 이전 조명을 일시적으로 재현해 같은 HDR 경로로 촬영했고, 이후 즉시 새 분위기로 복귀했다. 이 과정에서 원본 에셋을 수정하지 않았다.

실행 도구: `AgentScripts/StageMap/ApplyDarkFantasyAtmosphere.cs`. Unity Pipeline `run_script` 사용. 추가 패키지, 공용 렌더러 변경, VFX 셰이더 수정은 없다. 씬은 편집 모드로 종료했다.
