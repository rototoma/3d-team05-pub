# C안 지면 디테일 개선

후속 피드백에 따라 이 방식은 [로우폴리 색면 지면](../LowPolyGround/README.md)으로 교체했다. 아래는 이전 시안의 생성·검증 기록이다.

2026-11-11. 적용 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

넓은 단색 면 위주였던 지면에 이끼·흙·작은 자갈이 섞인 표면을 추가했다. 기존 C안의 청록색 조명, 거리 안개, 발광 버섯과 부드러운 명암은 유지한다.

## 적용

- 새 텍스처: `Assets/06.Materials/StageMap/GroundDetail/ForestFloor_Albedo.png`. 내장 ImageGen으로 생성한 불투명 정사각형 표면 이미지다. 원본은 1254×1254이며 Unity의 기존 NPOT 가져오기 설정에 따라 가장 가까운 2의 거듭제곱 크기로 임포트한다. 생성 요청은 [generation-prompt.md](generation-prompt.md)에 보존했다.
- 새 재질: `Assets/06.Materials/StageMap/GroundDetail/C_ForestFloor.mat`. 기존 `ReadabilityLighting/C_TerrainReadability.mat`를 복제하여 전용 셰이더로 변경했다. 이전 재질과 셰이더는 보존했다.
- 새 셰이더: `Assets/06.Materials/StageMap/GroundDetail/ForestFloor.shader`, 이름 `Team05/StageMap/DetailedForestFloor`.
- 월드 좌표 기준 약 7.5m 타일, 무작위 오프셋 4개 샘플의 연속 혼합, 넓은 색 변화를 사용해 확대·반복 무늬를 줄인다. 원본 이미지의 가장자리가 완벽히 이어진다는 보장은 없으며, 샘플 혼합과 화면 확인으로 경계를 완화했다.
- 가파른 측면에는 기존 Forest Meadows의 `Textures/Cliffwall.png`를 5m 단위로 두 측면 방향에서 투영한다. 평평한 지면용 텍스처가 절벽에 세로로 늘어나는 현상을 줄였다. 이 원본 에셋은 수정하지 않았다.
- 표면 밝기 패턴에서 약한 미세 명암 변화를 계산한다. 물리적으로 제작된 높이맵·노멀맵이나 실제 메시 변형은 아니다.
- 지면의 기존 자체 발광은 줄여 텍스처가 덮여 보이는 것을 완화했다. 고원·경사로의 경계 마스크와 높낮이 구분은 유지한다.

## 조정과 복귀

새 재질의 `Surface Tile Size (Metres)`, `Surface Texture Weight`, `Surface Brightness`, `Surface Contrast`, `Broad Colour Variation`, `Surface Relief`로 밀도·강도를 조절한다.

되돌리려면 `ContinuousGround_C_92m_PlayBoundary`의 MeshRenderer에 기존 `Assets/06.Materials/StageMap/ReadabilityLighting/C_TerrainReadability.mat`를 다시 연결한다. 적용 전 미저장 상태까지 포함한 씬 복사본은 `Temp/GroundDetail/C-before-ground-detail-20261111-171125.unity`다. Temp는 Git 제외 로컬 보존본이다.

실행 도구: `AgentScripts/StageMap/UpgradeGroundSurface.cs`. Unity Pipeline 서버의 `/api/exec`에서 `run_script`를 사용했다. `Prepare → Apply → RefineSlopes → Validate`로 적용했으며, 기존 준비 기록이나 결과를 덮어쓰지 않도록 가드가 있다. `Tune`은 새 재질의 주요 값을 조절하고 재촬영한다. 컴퓨터 유즈와 CLI MCP는 사용하지 않았다.

## 검증

- 적용 전후 씬 파일 차이는 지면 Renderer의 재질 GUID 교체 1줄이다.
- `verification.json`: 기존 파일 399개 해시 변경 0, 지면 Renderer를 제외한 씬 컴포넌트 직렬화 보존, 셰이더 오류 0. Play 종료 후에도 재검사했다.
- `before/after-start`, `ground`, `ramp`, `overview`는 동일한 고정 카메라의 HDR 렌더다. 기존 카메라와 게임 로직을 변경하지 않도록 일시적인 순수 렌더 카메라를 사용하고 촬영 후 제거했다.
- `play.png`: 실제 Play 모드 Main Camera 캡처. 확인 후 편집 모드로 복귀했다.
- `console-check.json`: 적용·Play 확인 후 신규 오류 0, 컴파일 실패 없음. 앞서 잘못된 매개변수 이름으로 보낸 자동화 요청 오류는 수정했으며 기존 Console 기록은 지우지 않았다.
- 실제 `bash .husky/pre-commit` 종료 코드 0. 런타임 C# 변경 없음. 스테이징·커밋·푸시 없음.

무작위 혼합과 측면 투영으로 기존 셰이더보다 픽셀당 텍스처 샘플 수가 증가한다. 목표 기기의 FPS/GPU 시간은 측정하지 않았다.
