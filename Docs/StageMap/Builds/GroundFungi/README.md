# C안: 작은 장식물을 발광 버섯으로 교체

2026-11-12. `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`에 적용하고 저장했다.

## 현재 상태: 50개·3종

사용자 요청으로 최초 100개·7종에서 50개·3종으로 줄였다. 기존 배치점 중 서로 떨어진 50곳을 골라 맵 전체에 남겼다. 남긴 위치와 크기 범위, 청록·파랑·민트 발광 재질은 유지했다.

- 뾰족한 갓: Forest Meadows `EA01_Env_Mushroom_03_PRE` 17개.
- 넓고 굽은 갓: Forest Meadows `EA01_Env_Mushroom_10_PRE` 17개.
- 층층이 버섯: Swamp Nature `EA_Swamp_Fungus_02a_PRE` 16개.
- 대상은 `GroundFungi_Replacements` 그룹이다. 기존 대형 배경 버섯과 이전 숲 연출은 유지했다.
- `reduced-validation.json`: 100 → 50개, 3종 확인. 교체 범위 밖 컴포넌트와 보호 파일 변경 0개, Collider·Light 추가 없음, 씬 저장 확인.
- `reduced-application.json`은 남긴 위치와 모델 대응표, `reduced-start/detail/east/overview.png`는 현재 화면이다. 아래의 최초 적용 보고서와 `play.png`는 100개 배치 당시 기록이다.
- 사용한 기존 모델·재질 에셋은 삭제하지 않았다. 이번 작업은 씬의 배치 수와 사용 형태만 정리했다. 실제 pre-commit 검사 종료 코드 0.
- 실행 도구의 `ReduceDensity` 단계는 원래 100개 상태에서 한 번만 실행한다. 적용 전 로컬 복사본: `Temp/StageMap/GroundFungi/C-before-thinning-20261112-170815.unity`.

## 최초 적용 기록: 100개·7종

- `04_Rocks_and_Ground_Dressing`의 `Understory_*` 덤불 75개와 `SmallRock_*` 잔돌 25개를 제거하고, 같은 100개 위치에 발광 버섯을 배치했다.
- 새 그룹: `StageMap_SleepingWoods_C/04_Rocks_and_Ground_Dressing/GroundFungi_Replacements`.
- 기존 Forest Meadows 버섯 5종과 Swamp Nature 층층이 버섯 2종, 총 7개 원본 프리팹의 메시를 사용했다. 갓·줄기·군락 형태를 섞고 회전을 다르게 했다. 새 원본 모델을 만들거나 원본 프리팹을 수정하지 않았다.
- 높이는 기존 장식물의 높이 범위(약 0.5~1.15m), 폭은 기존 장식물의 폭 범위(최대 1.5m) 안에 맞췄다. 균등 스케일로 원본 형태를 유지하므로 일부는 기존 장식물보다 작다. 기존 XZ 배치점을 유지하고 실제 지형 MeshCollider에 맞춰 바닥을 정렬했다.
- 청록 60개, 옅은 파랑 20개, 민트 20개. 메시별·발광 색별 공유 재질 21개를 `Assets/06.Materials/StageMap/GroundFungi`에 분리했다.
- 전용 `GroundFungusGlow.shader`는 기존 `FungalGlow.shader`를 복제해 작은 갓 윗면의 약한 발광을 추가했다. 아랫면은 상대적으로 밝으며 기존 Bloom과 함께 표현한다. 공용 스타일 툴·공용 셰이더·기존 발광 버섯 재질은 수정하지 않았다.
- 추가 Light 0개, Collider 0개. 기존 풀, 큰 나무·바위, 엄폐물, 경사로, 경계, 랜드마크, 캐릭터와 조명·안개·후처리 설정은 유지했다. 실제 FPS 비교는 수행하지 않았다.

## 확인

- `validation.json`: 100개 교체, 원래 장식물 잔여 0개, 같은 배치점·크기 제한·지면 정렬 확인. 교체 범위 밖 컴포넌트 변경/추가 0개, 보호 대상 기존 파일 488개 해시 변경 0개. 셰이더 컴파일 오류 없음, 씬 저장 확인.
- 실제 Play에서 캐릭터 카메라 화면을 `play.png`로 확인했다. 정상 플레이 진입 이후 Pipeline 오류 커서 276부터 새로운 실행 오류 0개, 플레이 종료 후 편집 상태 검증도 통과했다.
- Pipeline 누적 로그에는 작업 전의 `LightMissile.cs:63` ParticleSystem 오류와, 확인 중 잘못 사용한 `play` 명령 1회가 남아 있다. 이후 올바른 `editor_play`/`editor_stop`으로 확인했으며 게임 실행 오류는 새로 발생하지 않았다.
- 실제 `bash .husky/pre-commit` 종료 코드 0. `git diff --check`는 씬의 Unity 직렬화된 빈 `m_Name: ` 필드 2곳에 공백을 지적했다. 커밋·스테이징·푸시는 하지 않았다.

`before/after-start`, `detail`, `east`, `overview`는 같은 고정 시점의 HDR 비교 화면이다. `application.json`은 기존 이름과 교체 대상·원본 프리팹·치수·위치의 대응표다.

편집용 도구: `AgentScripts/StageMap/ReplaceGroundDressingWithFungi.cs`. 실행 순서는 `Prepare → Apply → Validate`이며 중복 적용을 거부한다. `Prepare`가 만든 로컬 복사본은 `Temp/StageMap/GroundFungi/C-before-ground-fungi-20261112-155904.unity`다. 기존 미커밋 변경을 포함해 보존했으며 Temp는 Git 관리 대상이 아니다.
