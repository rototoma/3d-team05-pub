# C안: 큰 나무 제거 · 플레이 경계 NavMesh · 수관 장식

2026-11-12. 대상: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

## 큰 나무와 이동 영역

- 플레이 영역 안에서 가장 큰 `06_Landmark_and_Gimmick_Visuals/Landmark_AncientTree`(높이 18m, 위치 9,0,39)를 제거했다. 별도 오브젝트 `03_Forest/Landmark_Canopy`도 함께 제거했다. 해당 나무의 CapsuleCollider와 Not Walkable Modifier도 함께 없어졌다.
- 팔각형 플레이 경계는 기존과 동일하다: `|x|≤46`, `|z|≤46`, `|x|+|z|≤80`. 지형 메시와 물리 바운더리 8개는 유지했다.
- `11_PlayableNavMeshBounds`에 Not Walkable NavMeshModifierVolume 8개를 추가했다. 바깥쪽 반공간을 제외하고 베이크 오차 여유를 두었다. Collider나 보이는 벽을 추가하는 기능은 아니다. 이후 다시 베이크할 때도 외부가 제외된다.
- 기존 NavMeshSurface의 수집 범위(자식 계층), Physics Colliders, 에이전트 설정·보셀 크기는 유지했다. 새 C안 전용 `Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C-Playable.asset`을 생성해 연결했다. 기존 Rounded 데이터는 파일을 변경하지 않고 연결에서 분리했다.
- NavMesh의 경계 밖 정점은 **608 → 0개**. 최종 350정점·146삼각형이며 가장 바깥 정점도 플레이 경계 안에 약 0.82m 여유가 있다. 시작 지점·고원·경사로·다리·포탈·수호자 구역·제거한 나무 자리까지 22개 지점에서 중앙까지 완전한 경로를 확인했다.

## 이동을 방해하지 않는 수관 장식

- 사용자 선택에 따라 낮은 바닥 소품 대신 매달린 덩굴과 나무 위 장식을 넣었다.
- 기존 `InnerEdgeTree_0~5` 주변에 매달린 덩굴 11개, 가지를 감는 덩굴 5개, 늘어진 잎 장식 9개, **총 25개**를 `12_CanopyDressing`에 배치했다. 실제 나무 메시 표면을 레이캐스트해 부착 위치를 구했다.
- 원본: EmaceArt Swamp Nature의 Liana 01a·01c·03a·04a·05a·05d. `vine-shapes.png`와 `vine-sources.json`에 비교 기록이 있다. 원본 프리팹·메시·텍스처는 변경하지 않았다.
- 초기 배치에서 잎 덩어리에 묻힌 부분을 수관 아랫면 쪽으로 정리했다. 최종 렌더러 경계와 지형 샘플 기준 최저 여유는 약 **4.22m**다. 새 Collider·Rigidbody·NavMeshObstacle은 없고, 그룹의 NavMeshModifier는 ignoreFromBuild=true다. 장식 때문에 이동 지형이 새로 생기거나 통로가 막히지 않는다.
- C안 전용 공유 재질 1개를 `Assets/06.Materials/StageMap/CanopyDressing`에 만들고 기존 ReadabilityStylized 셰이더를 사용했다. 기존 텍스처 참조를 유지하고 새 장식의 명암·약한 자체 밝기만 조정했다. 공통 스타일 도구·기존 셰이더·씬 조명·안개·후처리는 유지했고 새 Light는 없다.
- 작은 발광 버섯은 **50개·3종 그대로**다. 중앙 전투 공간과 경사로에 바닥 장식은 추가하지 않았다. 원래 나무 배치를 옮기면 별도 수관 장식의 부착 위치도 함께 조정해야 한다.

## 확인과 파일

- `validation.json`: 나무·수관 제거, 경계 밖 NavMesh 0개, 22개 경로 연결, 장식 여유 높이·충돌체 없음, 기존 대상 외 컴포넌트·보호 파일 보존을 확인한다. 플레이 종료 후 최종 편집 상태에서도 재검사했다.
- `play-verification.json`, `play.png`: 실제 Play에서도 같은 NavMesh와 경로가 로드되고 장식 25개·새 충돌체 0개임을 확인했다. 플레이 확인 시점에는 새 실행 오류가 없었다(오류 커서 300 이후 0개). 플레이 종료 전환이 끝난 뒤 편집 검사를 진행해야 한다.
- `decorations.json`: 최초 표면 부착 정보와 장식 추가 전후 NavMesh 데이터 파일 해시 보존. `attachment-tuning.json`: 최종 아랫면 부착·높이 기록.
- `before/cleared/after-*.png`: 동일 시점 비교. `after-vines-close.png`는 최종 덩굴 근접 화면이다.
- 실제 `bash .husky/pre-commit` 종료 코드 0. 작업 중인 다른 변경을 보존했고 스테이징·커밋·푸시는 하지 않았다. 목표 기기 FPS 측정은 하지 않았다.

편집 도구: `AgentScripts/StageMap/RefinePlayableForest.cs`. 실행 순서 `Prepare → RemoveTreeAndBake → Decorate → TuneAttachments → Validate`. 생성 단계는 중복 실행을 거부한다. `CapturePlay`는 Play 전용이다.

적용 전 씬 복사본: `Temp/StageMap/CanopyNavigationPass/C-before-forest-pass-20261112-172258.unity`(로컬 임시 보존, Git 제외).
