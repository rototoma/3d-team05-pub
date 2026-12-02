# C안: 발광 버섯 숲 분위기

2026-11-11. 사용자 제공 이미지의 어두운 거목·뿌리 실루엣, 청록색 거리 안개, 밝은 버섯 아랫면을 C안에 적용했다. 참고 이미지의 고밀도 텍스처를 그대로 복제하는 작업이 아니라, 기존 로우폴리 맵에 같은 색·명암·크기 대비를 만드는 작업이다.

## 적용 위치

- 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.
- 새 배치 그룹: `StageMap_SleepingWoods_C/10_BioluminescentForest`.
- 전용 재질·셰이더·하늘·후처리: `Assets/06.Materials/StageMap/BioluminescentForest`.
- 생성 메시: `Assets/05.Models/StageMap/BioluminescentForest`.
- 실행 도구: `AgentScripts/StageMap/ApplyBioluminescentForest.cs` (Assets 밖의 편집용 도구, 런타임 컴포넌트 추가 없음).

## 구성

- 환경 재질 502슬롯을 C안 전용 재질 8종으로 분리했다. 원본 텍스처 연결을 유지하면서 C안에서만 그림자 밝기·채도·환경 색을 조정했다. 공용 스타일러·역할 프리셋·색 테마 기본값은 변경하지 않았다.
- 큰 버섯 8개, 거목 6개, 굵은 뿌리 4개, 매달린 뿌리 캐노피 4개, 선반형 발광 버섯 8개, 작은 버섯 24개를 추가했다.
- 뿌리·거목·작은 버섯·선반 버섯은 기존 EmaceArt 모델을 사용했다. 큰 버섯은 넓고 얕은 갓과 긴 굽은 줄기가 되도록 로우폴리 메시 2종을 생성해 공유한다. 매달린 덩굴은 하나의 메시로 합쳤다.
- `FungalGlow.shader`: 어두운 윗면, 갓 아래쪽 발광, 제한적인 표면 반점, 약한 줄기 발광. URP Deferred의 ForwardOnly, 그림자·Depth·DepthNormals 패스를 지원한다. 원본 이미지 텍스처를 덮어쓰지 않는다.
- 낮은 강도의 청록색 달빛, 어두운 주변광, 전용 하늘, 거리 안개(18~150m), Bloom을 조합했다. 전체 화면 Color Filter는 흰색이다.
- 작은 버섯 군락에 그림자 없는 Point Light 6개, 최대 100개로 제한한 포자 ParticleSystem 1개를 추가했다. 포자용 작은 원형 텍스처는 절차적으로 생성했다. 추가 광원이 없는 기존 씬보다 렌더 비용은 늘며 FPS·목표 기기 성능 측정은 수행하지 않았다.

## 보존 및 검증

- 캐릭터와 테스트 Capsule의 재질 연결·기본 색·텍스처를 수정하지 않았다. 최종 화면에는 환경 조명과 후처리가 영향을 준다.
- 기존 지형·경사로·다리·장애물·이동 경계 Collider·NavMesh 파일·미리보기 코드·공용 스타일 도구와 기존 재질 파일 보존 검사 통과. 기존 Transform에서 의도적으로 바꾼 것은 달빛의 회전뿐이다.
- 큰 장식의 AABB는 모두 플레이 경계 밖에 있다. 최소 여유 약 1.91m. 새 Collider 0개. 중앙 전투 동선과 점프 없는 이동 구조는 유지했다.
- 기존 국소 바운더리 안개의 밀도 0.14666666과 내부 시작 거리 +0.8m는 유지하고 색만 전용 재질에서 바꿨다. 팔각형 내부에서 밀도를 0으로 제한하는 기존 셰이더도 그대로다. 별도로 전체 거리 안개는 플레이 영역에서도 작용한다.
- `validation.json`: 위 보존 검사, 새 충돌체, 큰 장식의 경계 밖 배치, 셰이더 오류 0, 씬 저장 확인.
- 실제 Play 카메라 렌더를 확인하고 Play를 종료했다. 이후 편집 상태 보존 검사도 다시 통과했다. Play 중 새 실행 오류는 없었다. 초기 Pipeline 명령 시간 초과 1건은 연결 처리 중 발생한 과거 항목이며, 이후 자동 틱 설정 확인 후 정상 동작했다.
- 실제 팀 `.husky/pre-commit` 검사 통과(종료 코드 0). hook과 `.editorconfig`는 수정하지 않았다. 커밋·스테이징·푸시는 하지 않았다.

## 화면 및 작업 보존

- `before-start/forest/east/overview.png`와 대응하는 `after-*.png`는 동일한 고정 카메라 시점이다.
- `play-start.png`는 실제 Play 중의 화면이다. 사용자의 이동·카메라 방향에 따라 고정 비교 화면과 시점이 다를 수 있다.
- `asset-silhouettes.png`, `asset-inspection.json`은 기존 팩 모델을 비교한 기록이다.
- 적용 전 미저장 변경까지 포함한 복사본: `Temp/StageMap/BioluminescentForest/C-before-bioluminescence-*.unity`. Temp는 로컬 임시 보존이며 Git에 포함되지 않는다.
- 생성 과정은 `Prepare → Apply → Tune → Review/Validate`였다. 기존 배치가 있는 씬에서 Apply는 중복 생성을 거부한다. Tune은 이 작업의 형태 보완 단계이므로, 이후 수작업 수정이 있는 씬에 무심코 재실행하지 않는다.
