# 몬스터 소환 이펙트 — 지형 투영 버전

이미지 콘셉트를 바탕으로 만든 실제 Unity URP 이펙트다. 예시 모델은 프로젝트의 Beholder이며,
소환 프리팹 자체에는 몬스터 모델·AI·충돌 판정이 들어 있지 않다.
기존 팀 스크립트, 몬스터 프리팹, 플레이용 스테이지는 수정하지 않았다.

## 확인하기

1. `Assets/09.VisualEffects/Monster/Spawn/Preview/MonsterSpawn_Preview.unity`를 연다.
2. 다른 게임 씬을 함께 실행하지 않도록 이 미리보기 씬만 열린 상태에서 Play한다.
3. 약 2.2초마다 예고 → 등장 → 잔여 이펙트가 반복된다.

경사 대응은 `Assets/09.VisualEffects/Monster/Spawn/Preview/MonsterSpawn_SurfacePreview.unity`에서
평지·약 24도 경사·둥근 언덕 꼭대기·계단 네 곳을 한 번에 확인할 수 있다.
`surface-comparison.png`는 실제 Unity 카메라로 렌더링한 비교 이미지다.

`Tools > Team05 > VFX > Open Monster Spawn Preview` 메뉴는 현재 작업 씬을 보존하기 위해
미리보기 씬을 Additive로 연다. 렌더링 검증은 Play Mode에 진입하지 않고 별도로 수행했다.

## 게임에 연결하기

- 프리팹: `Assets/09.VisualEffects/Monster/Spawn/MonsterSpawn_Violet.prefab`
- 위치: 바닥 기준 소환 좌표. 링을 위로 띄울 필요가 없으며, 실제 보이는 지면 깊이에 투영한다.
- 기본 크기: 링의 최대 지름 약 2.6m. 루트 Scale을 균일하게 조절한다.
- 활성화하면 자동 재생된다. 활성 상태에서 다시 재생할 때는 `Play()`를 호출한다.
- `Revealed` UnityEvent가 재생 시작 후 **0.5초**에 한 번 호출된다. 스포너의 실제 소환 처리를 여기에 연결한다.
- 기본 종료는 **1.1초**이며 인스턴스를 파괴한다. `Destroy When Finished`를 끄면 비활성화되어 풀에 재사용할 수 있다.
- `Completed`는 정상 종료에만 호출된다. 중간 비활성화는 취소로 취급하고 남은 입자를 즉시 지운다.
- 이펙트는 AI·무적·NavMesh·소환 위치 검증을 제어하지 않는다. 해당 처리는 스포너에서 담당한다.

예를 들어 전용 스포너에서는 다음처럼 연결할 수 있다. 기존 팀 스포너에 이 코드를 자동 삽입하지는 않았다.

```csharp
MonsterSpawnVfx effect = Instantiate(spawnVfxPrefab, spawnPosition, Quaternion.identity);
effect.Revealed.AddListener(() => Instantiate(monsterPrefab, spawnPosition, spawnRotation));
```

## 조정하기

- `Materials/Spawn_Ground.mat`: 링 색, 바닥 그림자 색. 모든 소환 인스턴스가 공유한다.
- `Materials/Spawn_Smoke.mat`: 연기 색과 불투명도.
- `Materials/Spawn_Motes.mat`: 입자 색과 밝기.
- 컨트롤러 `Ground Diameter`: 투영 박스의 가로·세로 크기. 링의 최대 지름은 이 값의 82%다.
- 컨트롤러 `Projection Depth`: 기준 높이 위아래 전체 투영 깊이. 기본 3m이며, 다른 층까지 닿지 않도록 조절한다.
- `GroundProjection`: 평면 링 대신 사용하는 투영 범위 박스. 화면에 박스 자체를 그리지 않는다.
- `AnticipationMist`: 예고 연기.
- `RevealSmoke`, `RevealMotes`: 등장 시점 Burst. 기본 Start Delay는 0.5초.
- `RisingMotes`: 예고 중부터 올라오는 입자.

컨트롤러의 Reveal Delay를 바꾸면 등장 파티클의 Start Delay도 함께 맞춘다.
입자의 가장 늦은 방출 시점 + 최대 수명이 Duration을 넘지 않도록 조정한다.
네 Particle System의 Max Particles 합계는 96개이고 기본 1회 방출량은 총 37개다.
외부 이펙트 텍스처나 Bloom 없이 자체 셰이더로 그린다. 연기·입자는 월드 위쪽으로 상승한다.

## 지형 투영 구현

PC URP 17 / Render Graph 환경을 기준으로 한다. 일반 URP Decal Projector는 이 프로젝트의
커스텀 `UniversalForwardOnly` 지면에서 가려져 표시되지 않았으므로, 소환 전용 화면 공간 데칼을 사용했다.
기존 AoE 그래프·공용 Renderer Asset·스테이지 지면 셰이더를 수정하지 않았다.

- 화면 깊이로 실제 표면의 월드 좌표를 복원하고 그 위치에서 링·바닥 그림자를 계산한다.
- 기존 **Rendering Layer > Decal Receiver**(비트 256)를 켠 불투명 표면만 수신한다.
  다른 물체에 가려진 지면이 캐릭터나 소품 위로 비쳐 나오지 않도록 가시 표면과 비교한다.
- 카메라당 수신 마스크를 한 번 만들며, 같은 프레임의 모든 소환이 공유한다.
  소환 링이 모두 사라지면 렌더 콜백 구독을 해제한다.
- 표면 기울기 45~75도에서 점차 흐려지며 수직 면에는 그리지 않는다.
  계단의 수직 면에서 링이 끊기는 것은 의도한 동작이다.
- 불투명 표면과 PC Render Graph에서 검증했다. 투명 물·잔디 표면, Mobile Renderer,
  Compatibility Mode 및 대량 동시 소환 성능은 검증하지 않았다.
- 투영은 소환 가능한 위치를 판단하지 않는다. 절벽 끝·다른 층·진입 불가능한 지형은
  실제 웨이브 스포너에서 NavMesh와 공간 검사를 통해 제외해야 한다.

## 검증 자료

- `01-anticipation.png`, `02-materialize.png`, `03-residue.png`: 실제 Unity 카메라 렌더.
- `monster-spawn-preview.gif`: 실제 Unity 렌더 프레임으로 만든 반복 미리보기.
- `verification.txt`: 프리팹·셰이더·렌더링·이벤트·재사용 검사 결과.
- `surface-verification.txt`: 지형별 링의 표면 접촉 위치와 수신 레이어 제외 검사.
- `stage-material-check*.png`, `stage-material-check*.txt`: 실제 스테이지 재질을 사용한 직교·원근 투영 검사.
- 생성/검증 코드: `Assets/Editor/MonsterSpawnVfxBuilder.cs`.
- 지형 생성/검증 코드: `Assets/Editor/MonsterSpawnVfxBuilder.Surfaces.cs`.
- 실행 중 수신 마스크 처리: `Assets/02.Scripts/VFXControl/MonsterSpawn/MonsterSpawnGroundProjection.cs`.
- 실행 래퍼: `AgentScripts/Vfx/BuildMonsterSpawn.cs`.

자동 검증은 독립 씬의 정지 화면과 실제 컨트롤러 메서드의 이벤트 순서를 확인한다.
실제 웨이브 스포너 연결, 다수 동시 소환 성능, 게임 플레이 중 AI 시작 시점은 아직 검증하지 않았다.
