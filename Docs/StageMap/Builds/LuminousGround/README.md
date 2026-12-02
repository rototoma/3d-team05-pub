# C안: 밝은 기운을 머금은 바닥

2026-11-11. 발광 숲 분위기에 맞춰 지면의 가독성을 높이고 청록색 이끼가 은은하게 빛나는 느낌을 추가했다.

- 적용 대상: `Test_Stage_Map_C`의 `ContinuousGround_C_92m_PlayBoundary` 한 개 Renderer.
- 전용 재질: `Assets/06.Materials/StageMap/BioluminescentForest/C_LuminousMossGround.mat`.
- 전용 셰이더: 같은 폴더의 `FungalGround.shader` (`Team05/StageMap/FungalGround`).
- 실행 도구: `AgentScripts/StageMap/BrightenBioluminescentGround.cs`.

## 표현 방식

기존 바닥 텍스처 위에 월드 좌표 기반의 불규칙한 이끼 무늬를 합성했다. 지면의 위를 향한 면에는 약한 청회색 밝기를 더하고, 일부 이끼에는 청록색의 약한 자체 발광을 더했다. 무늬는 기존 언덕과 경사로의 표면을 따라간다. 플레이 경계 밖에서는 서서히 사라지며 가파른 벽면에는 약하게 적용된다.

지면 표면의 밝기를 표현하는 셰이더이며, 주변 오브젝트를 비추는 조명은 기존 광원을 사용한다. 추가 광원·메시·Collider·Renderer는 없다. 지면의 픽셀 셰이더에는 절차적 무늬 계산이 추가되었으며 GPU 성능 수치는 측정하지 않았다.

현재 값: `Ground Soft Fill` 0.045, `Moss Soft Glow` 0.12, `Moss Patch Scale` 0.2, `Moss Patch Threshold` 0.56. 위 재질 Inspector에서 밝기와 이끼 양을 조정할 수 있다. Threshold를 낮추면 이끼 영역이 늘어난다.

공용 `StageStylized.shader`를 기반으로 C안 전용 셰이더를 생성했다. 기존 공용 파일·스타일러·프리셋은 수정하지 않았다. ShadowCaster·DepthOnly·DepthNormalsOnly 및 URP Deferred의 ForwardOnly 구조를 유지했다.

## 보존 및 검증

- 기존 바닥의 기본 텍스처·기본 색·UV는 그대로다. 원본 이미지 파일을 수정하지 않았다.
- 바닥 Renderer의 재질 연결 외에 기존 Transform·지형 메시·Collider·다른 Renderer·광원·Volume·하늘·전체 안개·주변광은 보존 검사 통과.
- `validation.json`: 보존 검사 통과, 새 광원/지형 0, 셰이더 오류 0, 씬 저장 확인.
- `before/after-start`, `before/after-forest`, `before/after-detail`, `before/after-overview`는 동일 카메라·HDR 조건의 실제 Unity 렌더 비교다.
- 실제 팀 `.husky/pre-commit` 검사 통과(종료 코드 0). 커밋·스테이징·푸시는 하지 않았다.

적용 전 씬 복사본은 `Temp/StageMap/LuminousGround/C-before-luminous-ground-*.unity`에 있으며 로컬 임시 보존이다. 입력 재질도 별도 에셋으로 유지되어 있다. 초기 생성은 `Prepare → Apply`이며, 이후에는 전용 재질 값을 조정한다.
