# C안: 색 테마 없는 스타일 프리셋 적용

2026-11-10. 대상 `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`. 새 색 정책을 실제 작업 씬에 적용하고 화면 비교했다.

## 적용

- Ground 1슬롯, Environment 254슬롯, Foliage 236슬롯, Interactable 11슬롯, Character 2슬롯. 총 504슬롯이며 비활성 LOD Renderer를 포함한다. 드로콜 수가 아니다.
- 색 테마는 전부 None. 표현 프리셋은 역할에 따라 선택했다.
- Character는 `09_MapPreview_Player`와 씬의 테스트 `Capsule`에 적용했다. Cube는 Environment다.
- 새 재질 10종은 `Assets/06.Materials/StageMap/Styling/C_OriginalColors`에 분리해 다른 씬에서 공유할 수 있는 기존 재질을 수정하지 않았다.
- 바운더리 안개와 DarkMist 파티클은 특수 재질이므로 변환에서 제외했다.

## 색 보존의 기준

도구가 인식한 입력 재질의 기본 색·기본 텍스처·UV를 그대로 유지했다. 과거 도구가 만든 재질에 원본 연결 메타데이터가 있으면 그 원본에서 다시 변환했다. 수동 제작된 C안 전용 재질은 해당 재질이 입력이다.

따라서 **C안에 이미 연결된 `C_Forest_Palette`/`C_Ground_Palette` 색 보정 이미지를 원본 패키지 이미지로 되돌리는 작업은 하지 않았다.** 미리보기 플레이어에 설정된 기존 기본 색도 유지했다. 이번 적용은 재질의 유색 그림자·밝은 면·림을 제거하고 새 표현 규칙을 연결하는 작업이다.

기본 색을 보존한다고 최종 픽셀 색이 원래 Lit 재질과 동일해지는 것은 아니다. C안의 차가운 달빛·주변광·청회색 안개·스카이박스·후처리도 그대로여서 화면에 청회색 분위기는 남는다. 재질의 추가 청록색 보정과 씬의 분위기를 구분해야 한다.

## 검증

- `application.json`: 역할별 적용 수치와 제외한 특수 슬롯.
- `validation.json`: 504슬롯의 입력 기본 색·텍스처·UV 보존, Style Tint=흰색/Saturation=1/Texture Weight=1, RGB가 동일한 명암 계수, 흰색 림 확인. 실패 0.
- 기존 Transform·Collider·MeshFilter·광원·Volume, 조명/안개/스카이박스, 기존 재질·셰이더·텍스처·NavMesh·PC 설정 파일 보존 검사 통과.
- 셰이더 오류 0. 씬 저장 완료.
- `before/after-start`, `before/after-west`, `before/after-capsule`, `before/after-overview`는 동일한 고정 시점의 HDR 비교 렌더. Capsule 근접 이미지에서 유색 림 감소를 확인할 수 있다.
- `play-start.png`는 적용 후 실제 Play 카메라 렌더.

실행 도구: `AgentScripts/StageMap/ApplyCOriginalColorStyle.cs`. 적용 전 씬은 `Temp/StageMap/COriginalColorStyle/C-before-original-color-*.unity`로 보존했다. Temp는 Git에서 제외되는 로컬 임시 보존본이다. 커밋·푸시는 하지 않았다.
