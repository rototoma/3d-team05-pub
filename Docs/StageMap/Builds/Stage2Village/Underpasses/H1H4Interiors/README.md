# H1·H4 실내 진입 차단

H1과 H4의 큰 충돌 영역 하단을 실제 실내 바닥 높이에 맞춰 실내 진입을 막았다. H1의 충돌 하단은 약 2.35m, H4는 약 3.00m다. 땅까지 막는 전체 장애물로 되돌리지 않았으며 낮은 쪽 하부 통로는 유지했다. 건물·데크·다리 길이·지형·플레이어 코드는 변경하지 않았다.

H2·H3·H5·H6·H7의 충돌체 위치·크기와 NavMesh 제외 볼륨은 수정 전과 동일함을 확인했다. 모든 오두막의 외형과 원래 지형 메시도 유지했다. 최종 이동 데이터는 `NavMesh-Test_2_Stage-H1H4-InteriorsBlocked.asset`이다.

실제 플레이어와 같은 높이 2m, 반경 0.5m CharacterController로 H1·H4의 실내 바닥 높이에서 각각 네 방향 진입을 시도해 총 8회 차단을 확인했다. 동시에 H1·H2·H4·H6의 하부 직선 통과 15회와 기존 83개·하부 24개, 총 107개 경로 기준점의 중앙 연결을 확인했다. 기존 H4의 급경사 방향 제한은 그대로 두었다. 실제 `.husky/pre-commit` 검사도 통과했다.

`interior-entry-verification.json`에 실내 차단 결과, `verification.json`에 하부 통과·경로 검증, `application.json`에 충돌 하단 조정 내용을 기록했다. 수정 전 씬 사본은 `Temp/Stage2H1H4Interiors`에 보관했다.
