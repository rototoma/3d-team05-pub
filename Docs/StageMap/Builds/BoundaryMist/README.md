# C안 바운더리 국소 안개

2026-11-10. 외곽의 반복되는 바위 배치를 덜 보이게 하려는 요청으로 추가했다. 기존 거리 안개를 더 짙게 하지 않고 팔각형 경계 주변에 별도 안개 띠를 배치했다.

## 위치와 조정

- 씬: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.
- Hierarchy: `StageMap_SleepingWoods_C/08_Atmosphere/BoundaryFogVolume`. 이 오브젝트를 끄면 이번 국소 안개만 제거된다.
- 재질: `Assets/06.Materials/StageMap/DarkFantasyAtmosphere/C_BoundaryMist.mat`.
- 전용 셰이더: 같은 폴더의 `BoundaryMist.shader`, 메뉴 이름 `Team05/StageMap/BoundaryMist`.

| 재질 항목 | 최종값 | 의미 |
|---|---|---|
| Mist Color | RGB (0.33, 0.42, 0.49) | 기존 청회색 밤 분위기와 이어지는 색 |
| Density Per Meter | 0.22 | 안개 농도. 낮추면 바위가 더 잘 보임 |
| Inner Edge Start | -10m | 경계 안쪽 10m부터 부드럽게 시작 |
| Full Density Edge | +1m | 경계 바깥 1m에서 수평 농도 최대 |
| Outer Fade Start/End | +20m/+38m | 외곽 끝에서 안개가 자연스럽게 사라지는 구간 |
| Height Falloff | 16m | 높이에 따른 농도 감소 |
| Top Fade Height | 27m | 위쪽 안개 소멸 높이 |
| Drift Speed | 0.08 | 낮은 주파수의 느린 농도 변화 |

현재 92m 팔각형 맵의 원점과 경계 식을 기준으로 한 씬 전용 표현이다. 다른 크기·위치의 맵에는 경계 식을 맞춰야 한다. Cube의 크기는 안개를 그릴 수 있는 범위이며, 내부 밀도는 경계·높이 식으로 결정된다.

## 구성과 보존

한 개의 투명 MeshRenderer에서 32단계 레이 적분으로 국소 밀도를 표현한다. 씬 깊이에서 적분을 종료해 앞쪽 불투명 물체 뒤로 안개가 새지 않게 했다. 투시/직교 카메라를 지원하며 중앙의 빈 영역은 가능한 구간을 건너뛴다. 별도의 볼류메트릭 조명 산란이나 그림자 계산을 추가한 것은 아니다.

Render Queue 2950으로 일반적인 Queue 3000의 투명 전투 VFX보다 먼저 그린다. 불투명 효과는 실제 깊이와 위치에 따라 안개가 적용된다. 사용자 지정 큐의 특수 효과는 통합 시 확인이 필요하다.

Collider, 그림자, 라이트프로브, 반사프로브는 없다. 돌·나무·배치·충돌·NavMesh·스타일러·원본 재질·기존 조명/거리 안개/하늘/화면 보정은 유지했다. 공용 PC 렌더러와 패키지를 변경하지 않았고 기존 Depth Texture를 이용했다.

투명 안개 렌더링 비용은 추가된다. 실제 목표 GPU와 최종 전투 부하의 성능 비교는 별도로 필요하다.

## 검증

- `before/after-start.png`: 같은 시작 어깨 시점. 중앙 지면과 캐릭터는 선명하고 외곽 돌벽은 옅어짐.
- `before/after-west-wall.png`: 서쪽 돌벽의 여러 겹 윤곽 감소.
- `before/after-north-wall.png`: 고목은 남기고 뒤쪽 바위가 안개에 섞임.
- `before/after-overview.png`: 전체 팔각형 경계와 중앙 시야.
- `play-start.png`: 실제 Play 카메라에서 확인한 결과.
- `validation.json`: 기존 Renderer/Collider/MeshFilter 직렬화 및 관련 파일 해시 일치, 기존 스타일·분위기 유지, Fog Renderer 1개/Collider 0개, 셰이더 오류 0, 저장 완료. Play 종료 후에도 재확인.
- 고정 시작 이미지의 전경 지면 RGB 평균 변화는 약 0.000017, 원경 바운더리는 약 0.0395 (0~1 정규화). 전경 보존/바운더리 변화 검사 통과.
- Play 확인 시 콘솔 오류·경고 0.

도구: `AgentScripts/StageMap/AddBoundaryMist.cs`. Unity Pipeline `run_script` 사용. 추가 전 씬은 `Temp/StageMap/BoundaryMist/C-before-boundary-fog-*.unity`에 보존했다. Temp는 Git에서 제외되는 임시 복사본이다. 커밋·푸시는 하지 않았다.
