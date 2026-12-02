# C안 지면 — 로우폴리 색면으로 수정

후속 요청으로 [Risk of Rain 2 표현을 조사한 지면](../RoR2Ground/README.md)을 새로 적용했다. 아래는 이전 로우폴리 색면 시안의 기록이다.

2026-11-11. 반복되는 잔디 무늬와 주변 에셋에 비해 과한 표면 디테일이라는 피드백을 반영했다. 현재 C안은 `GroundDetail`의 고밀도 잔디 표면 대신 이 문서의 재질을 사용한다.

## 표현

- 잔디·잎사귀가 빽빽한 반복 알베도와 표면 요철 효과를 제거했다.
- 넓고 단순한 흙·이끼 색면, 불규칙한 면별 밝기 차이, 적은 수의 평면 돌 조각으로 주변 로우폴리 나무·바위와 디테일 수준을 맞췄다.
- 176×176m 지면 전체에 2048×2048 데이터 마스크 한 장을 Clamp 방식으로 펼친다. 작은 이미지를 여러 번 반복하지 않는다. 원본 C안의 넓은 기본색 텍스처도 유지한다.
- 마스크 R은 이끼, G는 큰 색면, B는 드문 돌 조각, A는 빈 공간이다. A는 생성 시 중앙·시작 공간의 이끼를 줄이는 데 반영하며, 셰이더에서는 RGB를 사용한다.
- 씬에서 찾은 나무·바위 프리팹 235개 위치 주변에 이끼를 더하고 중앙·시작 공간의 이끼는 줄였다. 가파른 측면은 단순한 명암을 유지한다. 실제 돌 메시·충돌체를 추가한 것은 아니다.
- 조명·안개·캐릭터·몬스터·지형·경사로·기존 경계 강조를 유지했다. 경계 강조 강도는 새 재질에서 0.065로 낮췄다.

## 파일

- 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`
- 새 재질: `Assets/06.Materials/StageMap/LowPolyGround/C_LowPolyGround.mat`
- 셰이더: `Assets/06.Materials/StageMap/LowPolyGround/LowPolyForestGround.shader`
- 맵 전용 데이터 마스크: `Assets/06.Materials/StageMap/LowPolyGround/C_UniqueGroundDesign.png`
- 실행 도구: `AgentScripts/StageMap/RefineLowPolyGround.cs`

`before-*.png`는 이전 반복 잔디 표면, `after-*.png`는 수정 후다. `after-close.png`는 추가 근접 시점이다.

마스크는 C안 지형 범위와 배치에 맞춘 데이터다. 나무·바위 배치나 맵 범위를 바꾸면 재생성이 필요하다. `PolishPalette`는 마스크를 재생성하고 현재 시안의 색·강도도 다시 적용하므로 수작업 재질 조정 이후에는 내용을 확인하고 실행한다. 새 재질의 `Muted Earth`, `Broad Moss`, `Sparse Stone Chips`, `Ground Palette Weight`, `Broad Facet Variation`으로 색과 면 구분을 조절할 수 있다.

## 검증

Unity Pipeline 서버로 편집 상태에서 적용·저장·렌더했다. 기존 파일 406개 해시 변경 0, 지면 Renderer 외 씬 컴포넌트 보존, 셰이더 오류 0을 확인했다. 적용 전후 씬 파일 차이는 지면 재질 GUID 교체 1줄이다. 실제 `.husky/pre-commit` 종료 코드 0. 게임 C# 변경·스테이징·커밋·푸시는 하지 않았다.

적용 전 로컬 씬 복사본은 `Temp/LowPolyGround/C-before-ground-detail-20261111-172059.unity`다. 이전 재질·생성 이미지는 보존했다. 이번 수정 후에는 편집기 렌더를 확인했으며 Play 모드 재검사와 목표 기기 성능 측정은 하지 않았다.
