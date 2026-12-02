# 경험치 구슬 프리팹

- 프리팹: `Assets/03.Prefabs/Stage/ExperienceOrb_RoR2.prefab`
- 재질: `Assets/06.Materials/Stage/ExperienceOrb`
- 셰이더: `Assets/09.VisualEffects/ExperienceOrb`
- Unity 플레이 모드 렌더: `ExperienceOrb_RoR2_preview.png` (왼쪽 외형 3배 확대 / 오른쪽 실제 크기 3개)

청백색 핵, 청록 광채, 약한 맥동, 이동 시 짧고 가늘어지는 청색 꼬리와 최대 3개의 작은 입자로 구성했다. Unity 기본 Quad와 자체 URP 셰이더를 사용했다. 리스크 오브 레인 2의 경험치 구슬은 외형 참고이며 외부 게임 리소스를 가져오지 않았다.
참고: https://riskofrain2.wiki.gg/wiki/Level

기존 `Exp` 컴포넌트를 재사용한다. 몬스터의 `_expPrefab` 필드에 이 프리팹의 Exp를 연결하면 기존 `SetAmount` 호출을 그대로 사용할 수 있다. 원본 Item/Exp 프리팹과 몬스터·플레이어 코드는 수정하지 않았고, 몬스터 프리팹의 연결도 자동 교체하지 않았다. 기본 경험치 1은 직접 배치했을 때의 기본값이며 몬스터가 생성하면 기존 로직이 지급량을 지정한다. 현재 Exp의 범위 5, 이동 시간 0.5초, arcHeight 1, targetHeight 1을 프리팹에 설정했다.

기획의 여러 구슬 드롭·착지·흡수 대기·포탈 회수 기능은 별도 구현 범위다. 런타임 코드나 전역 조명·Bloom 설정은 추가하지 않았다. 루트 단위 스케일 1, Collider/Rigidbody/Light 없음, Renderer 3개다. 파티클 최대 3개이며 트레일은 이동할 때만 생성한다.

다른 세션의 열린 Unity를 조작하지 않도록 `Temp/ExperienceOrbBuildProject`의 별도 Unity 6000.3.22f1 / URP 17.3 / D3D11 환경에서 제작했다. 이 환경은 기존 Exp.cs 원문과 동일한 GUID를 사용하며 PlayerManager/PlayerStatus API의 테스트 대역만 Temp에 두었다. 테스트 대역·컴파일 결과·프리뷰 URP 설정은 실제 프로젝트로 가져오지 않았다. 기존 Exp.cs와 동작 계약(각 구슬 1회 지급, 흡수 후 제거)을 확인했으며 현재 게임 전체의 통합 테스트는 하지 않았다.

`verification.json`의 9항목 통과. 실제 이동으로 생성된 TrailRenderer와 셰이더 렌더를 확인하고 구슬 3개에 1·2·3 경험치를 설정해 총 6을 한 번씩 지급하는 것을 검증했다. 새 C# 게임 스크립트는 없으며 프리팹에는 기존 Exp만 연결한다. 제작 스크립트는 `AgentScripts/StageMap/BuildExperienceOrbPrefab.cs`이고 격리된 제작 프로젝트 전용이다.

상세기획 반영: 6번 성장 문서의 1-1 경험치 구슬 외형 시안에 실제 렌더 이미지를 업로드했고, 9번 에셋 목록과 메인 변경 이력을 갱신했다. 외형은 주황색 (제안)으로 표시했다.
