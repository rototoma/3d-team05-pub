# 바운더리 동서남북 풍경 및 겹침 수정

대상: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.
경계 밖의 형태 차이로 방향을 구별하도록 꾸미고, 2026-11-16 피드백에 따라 겹침·발광·남쪽 테마를 수정했다.

| 방향 | 최종 풍경 | 배치물 |
|---|---|---:|
| 북 / +Z | 고목 뿌리 아치 | 3 |
| 동 / +X | 은은한 청백색 발광과 가장자리 빛을 가진 높은 암석 | 5 |
| 남 / -Z | 큰 잎, 둥근 수풀, 낮은 둥근 돌 | 8 |
| 서 / -X | 쓰러진 고사목과 부러진 줄기 | 8 |

신규 배치 루트: `StageMap_SleepingWoods_C/14_BoundaryDirectionScenery`.
기존 48개 장식을 24개로 줄이고, 교차하던 뿌리 밑동과 바위 받침 장식을 제거했다.
기존 배경 바위 16개는 씬 인스턴스의 위치만 뒤로 옮겨 새 장식과 분리했다.
새 장식의 월드 Bounds끼리와 기존 배경 바위 Bounds 사이의 교차는 각각 0건이다.
자연스러운 기존 숲의 가지·수관 전체에 대한 교차 검사는 이 수치에 포함하지 않는다.

남쪽의 새 버섯 군락 14개를 모두 교체했다. 동·남쪽의 기존 거대 버섯 3개와 선반 버섯 4개는
씬에서 비활성화해 암석과 잎의 실루엣을 드러냈다. 제거한 버섯에 연결되어 있던 덩굴 59가닥은
전용 복제 메시에서 제외했고, 나머지 95가닥은 유지했다. 원본 메시 에셋은 수정하지 않았다.
북·서쪽의 기존 발광 버섯은 숲 배경으로 남겨 두었다.

동쪽 높은 암석은 전용 복제 재질의 Emission RGB `(0.14, 0.32, 0.42)`와 약한 Rim으로 표현했다.
새 실시간 Light는 없다. 원본 프리팹·공유 모델·공유 재질과 다른 팀원의 스크립트는 수정하지 않았다.

검증 결과:

- 모든 새 장식 Bounds가 PlayBoundary 바깥으로 최소 2.73m 떨어져 있다.
- 신규 Collider·Rigidbody·NavMeshObstacle 없음. 새 루트는 NavMesh 빌드에서 제외된다.
- 기존 물리 콜라이더 설정 보존, 경계 충돌 8면과 나무 줄기 콜라이더 6개 유지.
- 기존 NavMesh 파일 해시 일치, 주요 기준점 21곳의 중앙 경로 연결 유지.
- 암석의 실제 발광 재질 값과 실시간 Light 미추가 검사 통과.
- 셰이더 오류·누락 스크립트·현재 Unity 컴파일/콘솔 오류 없음.
- 저장된 씬을 별도 Preview Scene으로 다시 읽어 4방향 / 24개 배치물과 내비게이션 설정 확인.
- 실제 pre-commit 검사 결과는 `pre-commit-verification.txt`에 기록한다.

최종 화면:

- `cardinal-boundary-refined.png`: 경계 가까운 플레이어 높이의 네 방향.
- `cardinal-boundary-center-refined.png`: 중앙에서 본 네 방향.
- `refined-[north|east|south|west].png`: 각 방향 원본 캡처.

현재 씬의 조명·안개·후처리를 사용했다. 방향 라벨은 검토 이미지에만 붙였다.
`before-*`, `after-*`, 기존 `*-review.png`는 수정 전 비교 기록이며 최종 화면이 아니다.
초기 `application.json`의 48개 배치/Transform 보존 결과 역시 최초 적용 시점의 기록이다.

최종 검증: `revision-verification.json`, `saved-scene-verification.txt`.
수정 내역: `revision-application.json`, `layering-revision.json`, `fungal-cleanup.json`.
씬 복구용 Temp 사본 경로는 각 적용 기록의 `backup` 필드에 있다.
실행 도구: `AgentScripts/StageMap/DecorateCardinalBoundary.cs`.
전용 재질 및 덩굴 메시: `Assets/06.Materials/StageMap/CardinalBoundary`.
