# Test_2_Stage — 2구역 지형·구조 초안

> 이 문서는 배치물 추가 전의 지형 블록아웃 기록이다. 현재 씬의 늪 마을 배치와 최종 검토 이미지는 [Stage2Village](../Stage2Village/README.md)를 참고한다.

2026-11-17. 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity`.

노션 [5. 스테이지 & 게임 흐름](https://app.notion.com/p/410bb7fd237c816e9201dc5466ce6900)의 ‘가라앉은 늪 마을’과 현재 `Test_Stage_Map_C`의 경계·경사로·연속 지면 구조를 참고한 별도 블록아웃이다. 아래 좌표·개수·높이는 이 씬의 초안이며 팀 확정 배치를 뜻하지 않는다. 노션 기획서는 수정하지 않았다.

## 구성

- C와 같은 플레이 경계: `|x| ≤ 46`, `|z| ≤ 46`, `|x| + |z| ≤ 80`인 팔각형. 바깥의 능선도 지형 메시로 만들었다.
- 중앙 반경 8m와 시작점 `(0, -30)` 반경 6m를 높이 0으로 평탄하게 확보했다.
- 중앙의 넓은 진흙 공터, 외곽 순환 동선, 둔덕 섬 5곳, 경사로 9개, 구조 확인용 다리 3개를 배치했다.
- 낮은 섬은 경사로 2개씩, 북쪽 높은 섬은 남동쪽 경사로 1개로 연결한다. 경사로의 평탄한 유효 폭은 약 8m이며 가장자리는 완만하게 연결된다.
- 두 물가 띠는 최대 약 0.18m 낮은 얕은 지형이다. 물 셰이더나 감속·피해 기능은 없다. 깊은 물과 진입 제한은 이번 초안에 넣지 않았다.
- 다리는 폭 8m, 전체 길이 18m이며 양끝을 경사지게 연결한 단순 메시다. 최종 목조 에셋이 아니다.

| 섬 | 중심 `(x, z)` | 반경 | 상단 높이 | 접근 경사로 |
|---|---|---|---|---|
| I1 서쪽 | (-27, 7) | 8m | 2.2m | 동·북 |
| I2 동쪽 | (28, 8) | 8m | 2.4m | 서·북 |
| I3 남서쪽 | (-26, -23) | 8m | 2.0m | 동·북 |
| I4 남동쪽 | (26, -23) | 8m | 2.6m | 서·북 |
| I5 북쪽 고지 | (-8, 31) | 7m | 4.8m | 남동쪽 1개 |

집·망루·나무·바위·풀·기믹·적·플레이어·포탈 모델은 없다. 시작점·포탈·수호자 전투 자리와 동선은 빈 Transform 기준점으로만 표시했다. 향후 판잣집·망루를 추가할 자리를 강제로 막는 임시 상자도 두지 않았다.

## 파일과 확인 범위

- 지면 및 다리 메시: `Assets/05.Models/StageMap/Stage2Blockout/`.
- 단색 구분 재질: `Assets/06.Materials/StageMap/Stage2Blockout/`.
- 전용 Humanoid NavMesh: `Assets/11.DataTables/StageMap/Stage2Blockout/NavMesh-Test_2_Stage.asset`.
- 생성 도구: `Assets/Editor/Stage2BlockoutBuilder.cs`. `Tools > Stage Map > Build Test_2_Stage Terrain Blockout`은 출력이 이미 있으면 중단한다.
- `verification.json`: 중앙·시작점 평탄도, 지면/다리의 렌더·충돌 메시 일치, 섬·경사로·다리·외곽 순환 기준점의 중앙 연결, NavMesh의 끊긴 영역 및 경계 밖 정점 검사.
- `saved-scene-verification.json`: 저장된 씬을 독립 Preview Scene으로 다시 열어 확인한 결과. 다른 씬의 NavMesh를 일시 분리한 뒤 이 씬의 데이터만 검사한다.
- `source-preservation.json`: 원본 C 씬 파일 해시와 기존 씬의 미저장 상태 보존 기록.
- `overview.png`, `top.png`, `start.png`: 새 씬만 분리해서 촬영한 검토 화면.

원본 C 씬·공유 프리팹·공유 메시·기존 NavMesh·빌드 목록·스테이지 진행 코드는 변경하지 않는다. 플레이어·수호자의 실제 전투, CharacterController 조작, 다른 Agent 타입의 통행, 최종 물·건축 배치는 별도 검증 대상이다.
