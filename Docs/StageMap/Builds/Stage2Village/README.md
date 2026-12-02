# Test_2_Stage — 가라앉은 늪 마을 꾸미기

2026-11-17. 대상: `Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity`.

기존 둔덕 5곳·경사로 9개·통행 다리 3개의 블록아웃 위에 보유 에셋과 전용 변형을 배치한 환경 초안이다. 중앙과 시작점, 기존 기준 동선을 비워 전투 공간을 유지했다. 노션 기획서는 수정하지 않았다.

## 참고와 적용

[상세기획 5번 · 스테이지 & 게임 흐름](https://app.notion.com/p/410bb7fd237c816e9201dc5466ce6900)의 2구역 이미지와 배치 규칙을 확인했다.

- [ModulaCraft Swamp Builder](https://www.fab.com/listings/29778ace-81cf-4151-b759-96a002dc0150): 낡은 판재·덧댄 지붕·데크·목조 망루. 프로젝트의 SwampArch_2025 프리팹을 사용했다.
- [New World Reekwater](https://www.newworld.com/en-gb/news/articles/secrets-of-the-swamp-november-alpha-update): 침수된 하부 구조, 물가의 뿌리·늘어진 식생, 공간의 깊이감.
- [Daria Zariankina · Abandoned Village](https://www.behance.net/gallery/167647013/UE5-Level-Art-Abandoned-village): 문 앞과 다리 접점의 따뜻한 등불. 배경은 기획의 올리브·갈색 계열로 조정했다.

실사 레퍼런스의 세부 표현을 그대로 재현하는 대신, 보유 로우폴리 에셋의 형태와 넓은 전투 공터를 유지했다. 외부 레퍼런스 이미지는 결과물에 복사하지 않았다.

| 배치 | 수량·내용 |
|---|---|
| 판잣집 | 7채. 서·동·남쪽 둔덕과 외곽 물가에 분산 |
| 집 Variant | MossRoof / WarmTimber / Stormworn 3종. 원본 프리팹 연결을 유지한 Variant이며 전용 복제 재질 사용 |
| 망루 | 북쪽 고지의 온전한 망루 1개, 동쪽 폐허 망루 1개 |
| 다리·기초 | 기존 3개 다리에 목조 외형 적용. 집 하부에 기둥·데크 조합 추가 |
| 등불 | 13개. 전용 주황 유리 발광과 그림자 없는 국소 Point Light |
| 외곽 식생 | 맹그로브·쓰러진 나무 등 38개 배치 |
| 물가 식생 | 갈대·잎·뿌리 조합 128개 배치. 통행 다리와 겹친 13개는 정리 |
| 소품 | 침수된 부서진 배 2척 |

## 지면·물·조명

- 지면 메시를 바꾸지 않고 보유 `Swamp.png` 패턴과 전용 URP 지면 셰이더로 진흙·이끼·경사면을 표현했다. 중앙과 시작점은 무늬를 낮춰 읽기 쉽게 했다.
- 물은 보유 `Custom/URP_LowPolyWater` 셰이더의 재질을 복제했다. 기존 낮은 물길과 그 주변의 낮은 둑에만 수면을 만들었다. 수면 높이는 0.035m, 원래 물길 바닥은 약 -0.18m다.
- 얕은 물은 Collider가 없고 이동속도·피해·기믹 기능을 추가하지 않는다. NavMesh 수집에서도 제외된다.
- 올리브빛 안개(시작 45m, 끝 160m), 부드러운 주변광, 따뜻한 등불과 전용 후처리 프로필을 사용했다. 항공 검토 이미지에서는 안개 거리를 맵 밖으로 밀어 배치가 보이도록 촬영했다. 플레이어 높이 검토 이미지는 저장된 안개 기준이다.

## 충돌·통행 확인

- 집과 망루 9곳에는 전용 솔리드 BoxCollider와 NavMesh 제외 영역이 있다. 건물 내부·옥상·하부에 NPC가 스폰되는 것을 방지한다. 원본 프리팹의 세부 Collider는 씬 인스턴스/Variant에서 제거했다.
- 기존 지면·다리 충돌 메시와 8면 경계는 보존했다. 나무·낮은 식생·다리 외형·소품은 별도 시각 그룹이며 새 지형을 만들지 않는다.
- 목조 다리의 외형은 원래 통행 콜라이더의 길이 18m·폭 8m와 중심에 맞췄다. 다리 외형과 겹치는 식생은 0개다.
- 전용 NavMesh를 새 에셋으로 저장했다. 기존 블록아웃 NavMesh는 덮어쓰지 않았다.
- 저장된 씬을 독립 Preview Scene으로 다시 읽고, 다른 열린 씬의 NavMesh를 잠시 분리해 검사했다.
- 기준점 83곳의 중앙 경로가 모두 연결된다. NavMesh 548개 삼각형 중 끊긴 영역 0개, 경계 밖 정점 0개다.
- 누락 스크립트 0개, 적용 셰이더 오류 0개. 공용 원본 에셋·C 씬·기존 지형/구조 메시의 해시를 비교해 보존을 확인했다.

일반 캐릭터의 수동 이동·몬스터 돌진 전투·목표 기기 FPS 측정은 이 검사에 포함하지 않는다. 실제 전투 전에는 건물 사이 회피 공간과 카메라 가림을 플레이 테스트해야 한다.

## 파일

- 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity`
- 배치 루트: `Stage2_SunkenVillage_Blockout/06_SunkenVillage_Art`
- 전용 Variant: `Assets/03.Prefabs/Stage/Stage2Village/`
- 전용 재질·프로필: `Assets/06.Materials/StageMap/Stage2Village/`
- 전용 수면 메시: `Assets/05.Models/StageMap/Stage2Village/`
- 전용 NavMesh: `Assets/11.DataTables/StageMap/Stage2Village/`
- 지면 셰이더: `Assets/Shaders/Stage2Village/SwampTerrain.shader`
- 작업 도구: `AgentScripts/StageMap/DecorateSecondStage.cs`. Unity Pipeline의 `run_script`로 실행한다. 최종 확인은 `ValidateAndCapture`, 검토용 열기는 `OpenForReview`다. `Apply`는 전용 출력이 이미 있으면 중단한다.
- 검증: `verification.json`, `layout-polish.json`, `application.json`.
- 검토 화면: `overview.png`, `top.png`, `start.png`, `west-bank.png`, `east-village.png`, `north-lookout.png`, `entry-lantern.png`.

적용 전 씬은 `Temp/Stage2Art/before-decoration.unity`에 있다. Temp는 Git에서 제외되는 로컬 복구 자료다. 커밋·스테이징·푸시는 하지 않았다.
