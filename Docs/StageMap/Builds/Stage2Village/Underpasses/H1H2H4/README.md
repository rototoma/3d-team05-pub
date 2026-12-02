# H1·H2·H4 추가 하부 통로

사용자가 지정한 H1, H2, H4 세 채에만 하부 통과 수정을 추가했다. H6의 기존 높이·메시·충돌체·부속 조명과 H3·H5·H7은 작업 시작 시점과 동일하게 유지했다.

- H1은 약 3.10m, H2는 2.24m, H4는 2.65m 높였다. 지지대 발끝을 유지하면서 하단을 늘렸고 모든 LOD에 반영했다.
- 세 채의 전체 박스와 제외 볼륨을 실제 오두막·기둥·데크 형상에 맞춘 MeshCollider 6개로 교체했다.
- 세 채 아래의 급경사를 높은 지면에 맞추고 주변 7m 범위에서 완만하게 연결했다. 지형 정점 4,111개를 조정한 전용 메시를 사용한다. 원본 지형 에셋은 보존했다.
- 전용 모델·충돌·지형은 `Assets/05.Models/StageMap/Stage2Village/Underpass_H1H2H4`에, 최종 NavMesh는 `NavMesh-Test_2_Stage-H1H2H4H6-Underpass-Graded.asset`에 저장했다.

저장된 씬을 다시 열어 플레이어와 같은 CharacterController로 H1·H2·H4·H6의 가로/세로 양방향 통과 16회를 검사했다. 기존 기준점 83개와 하부 기준점 12개, 총 95개가 중앙과 연결됐다. NavMesh 삼각형 945개, 분리된 삼각형 0개다.

수정하지 않은 네 채(H3·H5·H6·H7)의 위치·회전·메시·박스 충돌체 수를 백업과 비교했다. 기존 에셋과 3번째 맵도 해시로 보존을 확인했다. 실제 `.husky/pre-commit` 종료 코드 0을 확인했다. 입력·전투·FPS 테스트는 포함하지 않았다.

현재 명세는 `application.json`, 통과 위치와 검사 결과는 `verification.json`에 있다. 수정 전 씬과 미저장 편집은 `Temp/Stage2H1H2H4Underpass`에 보관했다. 도구의 `AddH1H2H4()`는 중복 적용을 막으며 `ValidateH1H2H4()`로 현재 상태를 검토할 수 있다.

![H2 하부 통로](H2_SouthWest_WarmWood.png)
