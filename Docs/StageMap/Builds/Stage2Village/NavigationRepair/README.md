# Test_2_Stage 접지와 NavMesh 재베이크

보이는 목조 다리와 숨겨진 구조용 충돌면의 높이가 달랐다. 기존 구조용 충돌체는 양쪽 높은 지형을 기준으로 만든 넓은 경사 끝단을 포함했으며, B1은 판자보다 최대 약 0.61m, B2는 1.76m, B3는 1.43m 높았다. CharacterController는 NavMesh가 아니라 이 보이지 않는 충돌면을 밟고 있었다. NavMesh 역시 그 충돌면을 입력으로 사용했다.

## 수정

- 세 다리의 보이는 판자 상면을 메시의 위쪽 면 면적으로 측정했다. B1·B3는 약 0.379m, B2는 0.370m다.
- 판자 상면의 평면 외곽을 따라 두께 0.14m의 닫힌 전용 충돌 메시를 만들고 숨겨진 구조용 경사를 대체했다. 다리 모델과 지형은 움직이거나 변형하지 않았다. 지형이 판자보다 높은 곳은 원래 지형 충돌을 그대로 사용한다.
- 새 충돌 메시와 NavMesh는 전용 `NavigationRepair` Models 폴더와 `NavMesh-Test_2_Stage-Grounded.asset`에 저장했다. 기존 공유 메시·NavMesh·프리팹은 수정하지 않았다.
- Physics Colliders를 기준으로 voxel 0.04m, tile 64, Height Mesh 활성화로 베이크했다.
- 이 맵의 베이크 입력에만 최대 단차 0.35m를 적용했다. 원래 0.75m 설정으로 연결되던, 플레이어가 실제로 넘지 못하는 급경사 가장자리 경로를 제거했다. 공유 Agent 설정이나 플레이어 코드는 변경하지 않았다.

사용 중인 Unity AI Navigation 패키지의 source 수집·modifier 처리를 재사용하고 이 맵의 빌드 설정만 제한한다. 도구는 `AgentScripts/StageMap/RebakeSecondStageNavigation.cs`의 `Repair()`, 재베이크는 `RefineBake()`, 검토는 `Validate()`다. 일반 Surface Bake 버튼은 공유 Agent의 단차 값을 다시 사용하므로 동일한 검증 설정을 재현하려면 이 도구를 사용한다.

## 검증

- 저장 후 별도 Preview Scene에 해당 NavMesh만 올려 검사했다.
- 실제 사용되는 높이 상세 정보를 포함한 NavMesh 높이 표본 13,900개를 지면·다리 충돌면과 비교했다. 최대 오차 0.06484m, 지지면이 없는 표본 0개, 분리된 NavMesh 삼각형 0개.
- 표시용 단순 삼각망은 높이 상세 메시와 다르며, 단순 보간의 최대 오차는 약 0.287m였다. 위 6.5cm 수치는 NavMesh.SamplePosition의 실제 높이와 그 위치의 실제 충돌면을 비교한 값이다.
- 실제 플레이어와 같은 CharacterController를 사용해 세 다리 × 좌·중앙·우 위치 × 양방향 = 판자 위 18회 통과를 확인했다. 평탄 판자 위의 최대 접지 발높이 차는 약 0.08003m로 원래 CharacterController skinWidth 0.08m 범위다.
- NavMesh 경로를 따라 양쪽 육지 사이를 실제 충돌·중력 이동으로 왕복한 검사 6회를 통과했다. 단순히 NavMesh 경로 존재만 확인하지 않았다.
- 기존 이동 기준점 83개 연결을 통과했다. 최종 NavMesh 삼각형은 3,475개다.
- 기존 하부 통과 15회, H1·H4 실내 진입 차단 8회도 새 NavMesh 상태에서 다시 통과했다.
- 오두막·식생·다리 외형·기존 차단 상자의 위치·크기와 원래 지형 메시가 작업 전과 같음을 확인했다.
- 실제 `.husky/pre-commit` 종료 코드 0을 확인했다. 직접 입력을 통한 전체 Play Mode 테스트와 FPS 측정은 포함하지 않았다.

`application.json`은 변경 명세, `verification.json`은 접지·경로·플레이어 충돌 검사 결과다. 수정 전 씬 및 원인 감사 자료는 `Temp/Stage2NavigationRepair`에 보관했다.
