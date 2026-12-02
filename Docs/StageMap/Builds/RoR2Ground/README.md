# C안 지면 — Risk of Rain 2 표현 조사와 적용

2026-11-11. 적용 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

## 조사

공식 Steam 스크린샷 6장을 확인했다. 아래는 화면에서 관찰한 특징과 이번 C안 적용의 대응이다. 원작 셰이더 소스나 게임 에셋을 가져온 구현은 아니다.

| 관찰한 표현 | C안 적용 |
|---|---|
| 녹색 잔디 윗면과 차가운 암석 측면의 큰 색·명암 차이 | 잔디·흙·암석을 분리하고 표면 방향에 따라 암석 측면을 드러냄 |
| 풀과 흙 사이의 불규칙한 경계 | 맵 전용 블렌드 마스크와 작은 경계 변화, 픽셀 크기에 맞춘 경계 완화 |
| 바닥 색 위로 실제 풀잎 실루엣이 솟음 | 가늘고 낮은 풀 메시를 군락으로 배치 |
| 열린 땅과 식생 군락이 함께 존재 | 시작점·중앙 전투 공간·중앙 남쪽 이동축의 풀 배치 제외 |
| 작은 표면 변화보다 큰 지형·재질 면이 우선함 | 대형 무작위 다각형·흰 돌 아이콘·촘촘한 잔디 그림을 제거하고 약한 표면 변화만 사용 |

주요 시각 근거:

- [공식 Steam 제품 페이지](https://store.steampowered.com/app/632360/Risk_of_Rain_2/)
- [공식 스크린샷: 녹색 잔디·차가운 암석·풀 군락](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/632360/ss_85548e86c50ff654c6a49235ea686a956f8ee9ec.1920x1080.jpg)
- [공식 스크린샷: 가까운 풀 실루엣](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/632360/ss_2bb49071317f7b241a527cf6e7aabd2cb6af055b.1920x1080.jpg)
- [공식 스크린샷: 지면과 암석의 재질 구분](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/632360/ss_328d6fcb223f848c2a1047bb86702c4175d92317.1920x1080.jpg)

기술 참고로 [RoR2 모딩 작성자의 HG Triplanar Terrain Blend 설명](https://risk-of-thunder.github.io/R2Wiki/Mod-Creation/Assets/Shaders/HG-Triplanar-Terrain-Blend/)도 읽었다. 작성자가 직접 셰이더 값을 조절해 설명한 커뮤니티 자료이며 공식 개발 문서는 아니다. RGB 재질 계층, 표면 방향에 따른 윗면·측면 구분, 영역 비중 조절을 참고했다. 이번 셰이더는 이 원리를 현재 URP 환경에 맞춰 별도로 구현했다.

참고 화면은 로컬 연구용으로 `Temp/RoR2Ground/References`에만 보존하고 프로젝트 에셋으로 사용하지 않았다.

## 적용

- 새 재질·셰이더·블렌드 마스크: `Assets/06.Materials/StageMap/RoR2Ground`.
- `C_RoR2Ground.mat`: 잔디·흙·차가운 암석의 3계층, 표면 방향에 따른 색 분리. 원본 C안의 밤 조명·안개·하늘은 유지한다.
- `C_GroundSplat.png`: 2048×2048 선형 RGB 데이터. 전체 176×176m 지면에 Clamp 방식으로 한 번만 펼친다. R은 잔디 비중, G는 노출 암석 비중, B는 작은 경계·색 변화다. 반복되는 알베도 타일을 사용하지 않는다.
- `RoR2InspiredGround.shader`: 월드 좌표와 표면 법선으로 재질을 구분한다. 암석 변화를 세 방향의 절차적 패턴으로 혼합하므로 수직면에 잔디 그림이 늘어나지 않는다. 원작과 동일한 텍스처나 전체 조명 모델을 복제한 것은 아니다.
- `C_RoR2Grass.mat`, `RoR2GroundGrass.shader`: 실제 기하 풀잎. 뿌리는 고정하고 끝부분에 작은 바람 변형을 준다. 배경 그림자·SSAO·깊이/노멀 패스를 지원한다. 풀 Renderer의 그림자 투사는 껐다.
- 풀 군락 1,029개를 8개 메시로 합쳤다. 총 25,470정점 / 15,282삼각형. 8개 메시는 실제 전체 드로콜 수를 뜻하지 않는다. 메시 에셋은 `Assets/05.Models/StageMap/RoR2Ground`.
- 풀잎 높이는 약 0.30~0.58m. 경계 밖·가파른 면·시작점·중앙 전투 공간·중앙 남쪽 이동축·다른 Collider 내부는 배치에서 제외한다. 새 Collider는 0개다.
- 씬의 `RoR2GroundGrass_C` 루트 아래에서 풀을 확인할 수 있다. 지면·경사로의 실제 메시, Collider, NavMesh는 바꾸지 않았다.

## 검증과 비교

`before/after-start`, `ground`, `ramp`, `overview`는 동일한 고정 카메라 렌더다. `play.png`는 실제 Play 모드의 Main Camera 캡처이며, 확인 후 편집 모드로 복귀했다.

`verification.json`: 기존 파일 413개 해시 변경 0, 지면 Renderer의 재질 교체 및 새 풀 루트 외 기존 씬 컴포넌트 보존, 지면·풀 셰이더 오류 0, 새 풀 Collider 0. Play 종료 후에도 재검증했다. `grass.json`에 메시 수치를 기록했다.

실제 `bash .husky/pre-commit` 종료 코드 0. 게임 C#·공용 렌더러 설정·패키지 변경 없음. 커밋·스테이징·푸시 없음.

풀 기하와 셰이더가 추가되어 이전의 단순한 지면보다 렌더 비용이 늘었다. 목표 기기의 FPS/GPU 시간은 측정하지 않았다. 기존 C안 지형의 모양과 밤 분위기를 유지한 지면 적용본이며, 원작의 개별 스테이지와 같은 전체 장면을 만들었다는 의미는 아니다.

## 수정 도구와 복귀

`AgentScripts/StageMap/ApplyRoR2Ground.cs`를 Unity Pipeline 서버의 `run_script`로 실행했다. 컴퓨터 유즈와 CLI MCP는 사용하지 않았다.

- `Prepare`: 현재 씬을 복사하고 보호 기준·적용 전 화면을 기록한다. 기존 기준은 덮어쓰지 않는다.
- `Apply`: 첫 재질·마스크·풀 메시 생성과 연결. 기존 결과가 있으면 중단한다.
- `Polish`: 현재 시안의 색·밀도를 적용하고 같은 GUID의 풀 메시를 갱신한다. 수작업 조정 후에는 내용을 확인하고 사용한다.
- `Validate`: 보호 파일, 기존 씬 컴포넌트, 두 셰이더, 새 Collider 검사.

적용 전 로컬 씬 복사본: `Temp/RoR2Ground/C-before-ground-detail-20261111-173352.unity`.

이전 지면으로 복귀하려면 지면 Renderer에 `Assets/06.Materials/StageMap/LowPolyGround/C_LowPolyGround.mat`를 다시 연결하고 `RoR2GroundGrass_C` 루트를 비활성화한다. 이전 재질·생성 결과는 보존했다.
