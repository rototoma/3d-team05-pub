# 바운더리 안 나무·바위 충돌

대상: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

- 경계는 실제 `PlayBoundary_0~7` 콜라이더의 안쪽 면으로 판정했다.
- 안쪽 나무 `InnerEdgeTree_0~5` 여섯 그루에 `Collision_Interior_Trunk` 자식을 추가했다.
  각 LOD0 메시에서 지면에 연결된 줄기·가지 부분만 별도 메시로 추출하여 정적 MeshCollider로 사용한다.
  분리된 잎 덩어리는 제외하며, 원본 모델·프리팹·머티리얼을 수정하지 않았다.
- 콜라이더가 나무의 자식이므로 나무 배치물을 이동·회전하면 함께 움직인다.
- 안쪽 바위 `CoverRock_1~4`, `RockObstacle_01~06`에는 이미 활성화된 비 Trigger 콜라이더가 있어 유지했다.
- 외곽 숲, 경계 절벽, 장식물, 기존 플레이어/몬스터 스크립트는 수정하지 않았다.

나무의 새 콜라이더에는 Not Walkable NavMeshModifier를 붙였다. 기존 NavMesh 에셋은 보존하고
`Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C-NatureCollision.asset`을 새로 구워
이 씬의 NavMeshSurface 참조만 바꿨다. 나무를 나중에 옮기면 NavMesh를 다시 구워야 한다.

검증:

- 16개 배치물의 충돌 표면을 Raycast로 확인했다.
- 각각의 실제 콜라이더를 격리한 뒤 높이 1.8m, 반경 0.3m CharacterController의 이동이 막히는지 확인했다.
- 주요 기준점 21곳에서 중앙까지 NavMesh 경로가 모두 연결되어 있다.
- 기존 컴포넌트·Transform 및 원본 메시 파일, 기존 NavMesh 파일의 보존을 검사했다.
- 저장된 씬을 별도 Preview Scene으로 다시 읽어 여섯 나무 콜라이더와 열 바위 콜라이더 및 NavMesh 참조를 확인했다.

기록: `applied.json`, `verification.json`, `saved-scene-verification.txt`.
도구: `AgentScripts/StageMap/AddInteriorNatureColliders.cs`.
복구용 씬 사본의 위치는 `applied.json`의 `backup`에 기록했다. Temp 사본은 Git에 포함되지 않는다.
