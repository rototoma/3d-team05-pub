# 현재 적용: 외형·지형 원복, 하부 충돌만 수정

다리의 숨은 경사 충돌과 NavMesh 접지 오류는 별도로 [NavigationRepair](../NavigationRepair/README.md)에서 수정했다. 오두막 외형·지형·실내 차단은 유지했다.

추가 지시로 H1·H4는 실제 실내 바닥 높이부터 건물 내부 진입을 막았다. 하부 통과는 유지했으며, 최신 검증은 [H1H4Interiors](H1H4Interiors/README.md)에 있다. 건물 높이·다리 길이·지형에는 추가 변경이 없다.

사용자의 최종 지시에 따라 통과를 위해 늘렸던 다리, 건물·데크 높이, 지형 변경을 모두 되돌렸다. H1·H2·H4·H6은 원래 외형 그대로 하부 충돌 영역만 수정했다. **현재 상태의 명세와 검증은 [CollisionOnly](CollisionOnly/README.md)에 있다.** 높이 변경용 미참조 모델과 NavMesh 에셋도 제거했다.

아래 내용은 이후 원복한 과거 적용 기록이다.

사용자의 추가 지정으로 H1·H2·H4도 통과 가능하게 수정했다. H6 수정은 유지했고 H3·H5·H7은 그대로 두었다. 최신 통합 검증은 [H1H2H4](H1H2H4/README.md)에 있다.

## 이전 범위 정정 기록

전체 오두막에 적용했던 높이·데크·충돌체·조명 및 지형 변경은 되돌렸다. 최종 대상은 사용자가 추가 사진으로 지정한 **H6_NorthEast_Weathered 한 채**다. 최신 결과는 [H6Only](H6Only/README.md)를 참고한다. 미참조 전체 적용용 모델과 NavMesh 에셋도 제거했다.

아래 본문과 이 폴더의 최초 JSON·이미지는 되돌리기 전의 과거 기록이다. 현재 적용 상태는 `H6Only/application.json`, `H6Only/verification.json`에 있다.

## 과거 전체 적용 기록 — 복구 완료

`Test_2_Stage`에서 오두막 아래로 플레이어가 지나갈 수 있도록 수정했다. 기존에는 지면부터 지붕까지 감싸는 `Collision_Solid_Building` 박스와 Not Walkable 볼륨이 오두막 하부 전체를 막았고, 일부 둔덕과 데크 사이에는 머리 위 공간도 부족했다.

## 변경

- 오두막 7채의 전체 박스·제외 볼륨을 제거했다. 망루 2개의 충돌체는 유지했다.
- 오두막과 하부 데크의 실제 기둥·벽·바닥 형상을 합친 고정 MeshCollider 14개로 교체했다. 기둥은 충돌하고 기둥 사이 공간으로 통과한다.
- 오두막과 데크를 위치별로 약 2.24~3.20m 높였다. 데크 높이와 가장 높은 지면을 기준으로 약 2.8m의 설계 여유를 확보했다.
- 지지대는 발끝을 지면에 유지하면서 위쪽을 늘렸고, 모든 LOD에 적용했다. 부속 입구 조명도 건물과 함께 올렸다.
- 오두막 아래 지면을 주변 높은 땅과 맞추고 바깥쪽 7m에 걸쳐 완만하게 연결했다. 원본 지형 에셋을 편집하지 않고 전용 복사본을 씬에 적용했다.
- 건물과 데크 위쪽에는 NavMesh가 생기지 않도록 하면서, 지면의 하부 통과 경로는 다시 구웠다. 새로운 NavMesh는 `NavMesh-Test_2_Stage-Underpasses-Graded.asset`이다.

전용 모델·충돌·지형 에셋은 `Assets/05.Models/StageMap/Stage2Village/Underpasses`, 도구는 `AgentScripts/StageMap/OpenSecondStageUnderpasses.cs`에 있다. 원본 프리팹·재질·기존 지형·기존 NavMesh와 3번째 맵의 에셋은 해시로 보존을 확인했다. 수정 전 씬 및 미저장 편집 사본은 `Temp/Stage2Underpasses`에 보관했다.

## 검증

저장된 씬을 다시 열고 별도 공간에 전체 맵 충돌체를 복제해 검사했다. 실제 플레이어 프리팹의 CharacterController 설정(높이 2m, 반경 0.5m, stepOffset 0.5m, slopeLimit 52도)을 그대로 사용했다.

- 오두막 7채 × 가로/세로 × 양방향 = 28회 통과. 실제 기둥을 피할 수 있는 통로를 선택해 속도 4m/s, 중력 26m/s², 점프 없이 검사했다.
- 기존 이동 기준점 83개 및 하부 공간 기준점 21개, 총 104개가 중앙과 연결.
- NavMesh 삼각형 1,236개, 분리된 삼각형 0개.
- 실제 `.husky/pre-commit` 검사를 실행했다.

`application.json`에 건물별 높이 변경과 지형 변경, `verification.json`에 선택한 실제 통과 위치와 검사 결과가 기록돼 있다. 키보드 입력·전투·FPS에 대한 Play Mode 테스트는 이번 검사에 포함하지 않았다.

![서쪽 오두막 하부 통로](H1_West_MossRoof.png)

![동쪽 오두막 하부 통로](H4_East_MossRoof.png)
