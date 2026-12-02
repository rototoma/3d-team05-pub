# C안 외곽: 바위 감량·뿌리 혼합·안개 후퇴

2026-11-10. 대상: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

## 결과

- 바운더리 장식 바위 **32 → 16개**. 남긴 바위의 높이·간격을 조정하고 경계 바깥으로 정리했다.
- 뿌리 **12그룹** 추가. 긴 변에는 Necropoly의 `EA_Environment_Nature_Root_1c/1e_PRE` 8개, 모서리에는 Swamp_Nature의 `EA_Swamp_Root_02c_PRE` 4개를 사용했다. 긴 뿌리는 기울이고 일부를 땅에 묻어 공중 울타리처럼 보이지 않도록 보완했다.
- 뿌리는 `02_Boundary_Cliffs/BoundaryRoots` 아래에 분리했다. 원본 프리팹을 변경하지 않고 인스턴스에서만 충돌을 제거하고 재질을 교체했다.
- 원본 텍스처를 유지한 전용 스타일 재질 2종은 `Assets/06.Materials/StageMap/BoundaryRoots/Materials`에 있다. 기존 스타일 도구와 Environment 프리셋을 사용했으며 공통 스타일러 코드·프리셋은 변경하지 않았다.

## 국소 안개

- `C_BoundaryMist.mat` Density: **0.22 → 0.14666666**, 이전 값의 정확한 2/3 비율.
- Inner Edge Start **+0.8m**, Full Density Edge **+9m**. 기존 -10m부터 시작하던 안개를 플레이 경계 바깥으로 옮겼다.
- `BoundaryMist.shader`에 팔각형 경계 내부(`edge <= 0`)의 밀도를 항상 0으로 반환하는 제한을 추가했다. 재질 값을 음수로 바꾸더라도 내부 밀도가 생기지 않는다.
- 기존의 전체 거리 안개·달빛·하늘·화면 보정은 이번 작업에서 바꾸지 않았다. 이번 제한은 바운더리용 국소 안개에 적용된다.
- 이전 생성 도구 `AddBoundaryMist.Apply`의 기본값도 현재 농도/위치로 맞췄다.

## 보존·검증

- `validation.json`: 바위 16, 뿌리 12, 장식 전체 AABB의 경계 밖 거리 하한 최소 1.5m, 새 뿌리 Collider 0, 기존 이동 경계 8면 차단 유지.
- 지형·NavMesh·기존 Collider·내부 오브젝트/재질·스타일러·원본 프리팹/재질 파일 보존 검사 통과.
- `fog-exclusion-check.json`: 카메라를 플레이 영역 안쪽 x=43m에 두고 국소 안개 ON/OFF를 실제 렌더 비교했다. 전방의 플레이 지면 ROI 평균 RGB 차이 0, 침범 검사 통과. 이는 해당 뷰의 픽셀 비교이며 코드의 내부 밀도 제한과 함께 확인했다.
- 셰이더 오류 0. 실제 Play 화면 `play-start.png` 확인 후 편집 모드로 종료.
- 기존 경계 Collider와 NavMesh를 유지했으므로 재베이크하지 않았다.

`before/after-start`, `before/after-west`, `before/after-north`, `before/after-overview`는 같은 고정 시점이다. `after-corner`는 굵은 뿌리와 바위가 섞인 모서리 확인용이며 대응하는 before 이미지는 없다.

실행 도구: `AgentScripts/StageMap/RefineBoundaryRoots.cs`. `Prepare`로 씬 복사/기준 기록 후 `Apply`, 이어 `GroundRoots`를 실행했다. `GroundRoots`는 현재 구성 보완 단계이므로 기존 맵을 확인하지 않고 반복 실행하지 않는다. `Capture`, `CheckFogExclusion`, `Validate`는 후속 점검용이다. 백업은 `Temp/StageMap/BoundaryRoots/C-before-refinement-*.unity`이며 Git에서 제외된 로컬 임시 복사본이다. 커밋·푸시는 하지 않았다.
