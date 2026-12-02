# C안: 바위·나무 조명과 지형 가장자리 구분

2026-11-11. `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`에 적용했다. 바위의 면, 나무의 줄기·잎 덩어리, 언덕과 경사로의 경계를 읽기 쉽게 만드는 작업이다.

## 조명

- 기존 `08_Atmosphere/Atmosphere_ReadabilityFill`: 강도 0.1 → 0.7, 색 `#C0D0D5`, 회전 (30,300,0). 주로 플레이어가 바라보는 면을 비춘다.
- 새 그룹 `08_Atmosphere/ReadabilityLighting`: 방향광 `Canopy_Rim` 0.3, Spot `Rock_WestFill` 20/범위24m, `Rock_EastFill` 18/23m, `Tree_LandmarkFill` 26/32m.
- 추가 광원 4개는 모두 그림자 없음. 기존 달빛·그림자·주변광·스카이박스·안개·후처리·발광 버섯 재질은 유지했다. 실시간 조명 계산 비용은 증가하며 목표 기기 FPS 측정은 하지 않았다.

## 추가 조명이 반영되지 않던 원인과 보완

기존 툰 셰이더는 일반 `_ADDITIONAL_LIGHTS`의 개수 기반 루프만 구현되어 있었다. 현재 URP에서 활성화되는 `_CLUSTER_LIGHT_LOOP` 경로를 처리하지 못해, 보조광을 추가해도 환경에 충분히 반영되지 않았다.

설치된 공식 URP 패키지의 `ShaderLibrary/RealtimeLights.hlsl`, `Lighting.hlsl`, `Core.hlsl`을 확인해, 추가 방향광 루프와 `LIGHT_LOOP_BEGIN/END`의 클러스터 루프를 C안 전용 셰이더에 구현했다. 일반 Forward 경로도 함께 지원한다. 추가 조명의 명암은 Lambert 성분과 부드러운 툰 단계를 혼합해 바위 면을 구분한다.

- 전용 파일: `Assets/06.Materials/StageMap/ReadabilityLighting/ReadabilityStylized.shader`, `TerrainReadability.shader`.
- 기존 환경 재질 9종을 같은 폴더에 복제해 536슬롯(비활성 LOD 포함)에 연결했다. 기본 색·기본 텍스처·UV 및 기존 재질 값은 복사하고 셰이더의 추가 조명 처리를 보완했다.
- 캐릭터·테스트 Capsule·발광 버섯·특수 안개/파티클은 위 환경 재질 변환 대상이 아니다.
- 공용 `RoR2Study/StageStylized.shader`와 스타일 도구·프리셋은 수정하지 않았다. 공용 셰이더를 사용하는 다른 씬의 추가 조명 처리는 별도 검토가 필요하다. 이 보완은 C안 전용이다.

## 언덕·경사로

- 지면 재질: `ReadabilityLighting/C_TerrainReadability.mat`. 이전 바닥 이끼·밝기 표현을 복사하고 지형 구분을 추가했다.
- `C_TerrainEdgeMask.png`: C안의 고원 5개와 폭7m 경사로 9개 배치를 기준으로 만든 512×512 선형 데이터 마스크. R은 고원 가장자리, G는 경사로 양옆, B는 높은 지면 영역이다.
- 고원 가장자리에 부드러운 이끼색 띠를 넣고 경사로 입구는 열어 두었다. 경사로 양옆에는 안쪽으로 옅은 띠를 넣어 이동 폭을 표시한다. 높은 지면 윗면은 조금 밝히고 가파른 비탈면은 상대적으로 어둡게 구분한다.
- Inspector의 `Terrain Edge Accent`, `Steep Slope Contrast`, `Raised Surface Lift`로 강도를 조절할 수 있다. 현재 값은 0.09, 0.2, 0.018이다.
- 실제 지형·Collider·NavMesh는 변경하지 않았다. 마스크는 현재 C안 배치에 맞춘 것이므로 향후 고원·경사로 위치나 폭을 변경하면 다시 생성해야 한다. 추가 지형 메시나 경계 Collider는 없다.

## 확인

- `validation.json`: 의도한 기존 채움광 조정과 환경 재질 연결 교체 외에, 기존 Transform·지형·Collider·캐릭터 재질·다른 광원·안개·하늘 보존 검사 통과. 작업 시작 당시 존재하던 스크립트·StageMap 재질/셰이더·모델·NavMesh·Settings 파일 해시 변경 0. 셰이더 오류 0, 씬 저장 확인.
- `light-response-on/control.png`: 동일한 셰이더·재질·카메라에서 새 광원을 켜고 끄고 기존 Fill을 원래 값으로 돌린 비교. `light-response.json`의 바위 전면 ROI 평균 sRGB 밝기는 약 2.51배다. 이는 특정 화면 영역의 비교이며 물리적 조도나 화면 전체 밝기 배율은 아니다.
- `before/after-start`, `forest`, `rocks`, `ramp`, `overview`는 동일한 고정 시점의 HDR 렌더 비교다. `play.png`는 실제 Play 카메라 렌더다.
- Play 확인 후 편집 모드로 종료했다. Unity Console 오류/경고 0. 실제 `.husky/pre-commit` 검사 종료 코드 0. 커밋·스테이징·푸시는 하지 않았다.

도구: `AgentScripts/StageMap/AddSceneReadability.cs`. 초기 적용 흐름은 `Prepare → Apply → FixAdditionalLighting → Tune → Review/Validate`. 중복 배치 방지를 위해 Apply는 기존 그룹이 있으면 거부한다. 후속 수작업이 있는 씬에 생성 단계를 무심코 재실행하지 않는다. 적용 전 미저장 작업까지 포함한 씬 복사본은 `Temp/StageMap/ReadabilityLighting/C-before-readability-*.unity`이며 로컬 임시 보존이다.
