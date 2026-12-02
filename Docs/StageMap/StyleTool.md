# 선택 오브젝트 스타일 도구

2026-11-10. Unity 6000.3 / URP 17.3, `Team05/StageMap/StylizedRamp`용 Editor 도구.

## 사용

1. 새 오브젝트를 씬에 배치하고 **Hierarchy에서 선택**한다. 여러 오브젝트와 자식 계층을 함께 처리할 수 있다.
2. **Tools → Team05 → Stage Style**을 연다.
3. **기본 프리셋 선택**에서 역할을 선택한다. **색 테마는 기본 ‘없음’**이다. 비캐릭터 대상에 색 분위기를 추가하고 싶을 때만 **색 테마 선택**을 사용한다. 목록에서 변환 가능/건너뜀 이유를 확인한다.
4. **재질 저장 분류**에서 보스·몬스터·플레이어·스테이지/맵·공용 또는 직접 지정을 고른다. 필요하면 **세부 폴더**에 `Boss_Titan`, `Forest` 같은 이름을 넣고 **생성 / 정리 위치**를 확인한다. **선택 오브젝트에 스타일 적용**을 누르면 결과 수치와 오류가 창 하단에 표시된다.
5. 필요하면 **Ctrl+Z**로 연결을 되돌린다. 결과를 유지하려면 씬을 저장한다.
6. 반복 배치할 오브젝트는 루트를 선택하고 **선택 루트를 프리팹 / Variant로 저장**한다. 프리팹 인스턴스의 루트는 Variant, 일반 씬 오브젝트는 일반 프리팹으로 저장된다. 새 경로만 허용하며 기존 에셋을 덮어쓰지 않는다.

씬을 통째로 일괄 변환하기보다 새로 가져온 오브젝트부터 확인하는 것을 권장한다. 임포트 시 자동 실행되거나 런타임에 실행되는 컴포넌트는 없다.

## 기본 프리셋

| 선택 | 에셋 | 용도 |
|---|---|---|
| 지면 | Ground | 가장자리 강조 없음, 부드러운 명암, 원본 색 유지 |
| 배경 소품 | Environment | 명암 단계와 약한 무채색 가장자리 강조, 원본 색 유지 |
| 캐릭터·적 | Character | 원본 기본 색·텍스처·UV·채도 유지, 약한 무채색 가장자리 강조. 색 테마 제외 |
| 수정·상호작용 | Interactable | 원본 기본 색에서 계산한 발광과 무채색 가장자리 강조. 금빛 등 특정 색을 강제하지 않음 |
| 식생·컷아웃 | Foliage | 부드러운 명암과 낮은 가장자리 강조. 일반 정적/알파 컷아웃 재질 대상 |
| VFX | Vfx | 전용 셰이더로 단계 명암·선명한 윤곽 적용. LightOrb·Aura·LightBeam·LightArrow·URP Unlit 파티클 지원 |

프리셋 에셋: `Assets/06.Materials/StageMap/Styling/Presets`.

**프리셋 위치 찾기**로 에셋을 찾고 선택하면 Inspector에서 Role, 그림자/밝은 면의 밝기, 명암 경계, 림 강도, 원본 색 기반 발광 강도 등을 수정할 수 있다. 표현 프리셋에는 색 팔레트를 넣지 않는다. Project 우클릭 **Create → Team05 → Stage Map → Style Preset**으로 팀 전용 표현 프리셋을 추가할 수도 있다. 새 프리셋은 먼저 에셋으로 저장한 뒤 창의 프리셋 필드에 넣는다.

색 테마가 없으면 Style Tint=흰색, Saturation=1, Texture Weight=1을 적용해 원본 색/텍스처를 유지한다. 그림자 밝기 계수는 RGB에 동일하게 곱하며 색조를 추가하는 회색 페인트가 아니다. 씬의 유색 조명·안개·후처리 영향까지 없애거나 원래 Lit 셰이더와 픽셀 색을 일치시키는 것은 아니다.

## 선택형 색 테마와 캐릭터 보존

색 테마는 `Assets/06.Materials/StageMap/Styling/ColorThemes`의 **Forest / Swamp / Graveyard / DarkFantasy** 4종이다. 기본값은 None이며, 창의 **색 테마 선택** 또는 **색 테마 (선택)** 필드에서 지정한다. 테마는 색조·채도·그림자·밝은 면·가장자리 색을 조절한다. 텍스처 이미지를 새로 만들거나 씬 조명·안개·스카이박스를 바꾸지 않는다. 테마 에셋을 복제하거나 **Create → Team05 → Stage Map → Color Theme**로 새 테마를 만들 수 있다.

Character 역할은 API에 색 테마를 전달해도 무시한다. 원본 기본 색/기본 텍스처/UV를 유지하고, 채도·텍스처 반영 강도도 1로 고정한다. PBR 세부 맵이 있으면 강제 단순화를 요청해도 해당 재질을 건너뛰어 원본을 보존한다. 현재 공통 셰이더에 없는 노멀·발광맵 등의 표현을 조용히 제거하지 않기 위한 동작이다. 특수 캐릭터 셰이더나 그런 맵까지 유지하면서 스타일을 변경하려면 별도 셰이더 통합이 필요하다.

기존 5개 기본 프리셋은 GUID를 유지한 채 새 색 정책으로 갱신했다. **이미 생성된 재질과 씬은 자동 변경하지 않는다.** 이전 유색 캐시를 사용하던 대상에 다시 적용하면 기록된 원본에서 새로운 원본색/테마 캐시를 생성·연결한다. 이전 캐시는 그대로 남아 다른 씬의 외형을 보존한다.

## 생성 재질 폴더 관리 (2026-11-11)

StageMap 고정 출력을 제거했다. 처음 열면 저장 분류를 선택해야 적용할 수 있고, 이후 마지막 분류·세부 폴더·직접 지정 경로를 프로젝트별·사용자별로 기억한다. 표현 프리셋과 저장 분류는 별개다. 캐릭터 프리셋을 쓴 보스도 저장 분류는 **보스**로 선택한다. 분류를 바꾸면 이전 세부 폴더명은 비운다.

| 분류 | 출력 위치 |
|---|---|
| 보스 | `Assets/06.Materials/Monster/Boss/Styling/Generated` |
| 몬스터 | `Assets/06.Materials/Monster/Styling/Generated` |
| 플레이어 | `Assets/06.Materials/Player/Styling/Generated` |
| 스테이지 / 맵 | `Assets/06.Materials/StageMap/Styling/Generated` |
| 공용 | `Assets/06.Materials/CommonMT/Styling/Generated` |
| VFX | `Assets/06.Materials/VFX/Styling/Generated` |
| 직접 지정 | 현재 프로젝트의 Assets 하위 경로 |

세부 폴더는 위 경로 뒤에 붙는다. 예를 들어 보스 + `Boss_Titan`이면 `Assets/06.Materials/Monster/Boss/Styling/Generated/Boss_Titan`이다. **폴더 직접 선택**으로 기존 폴더를 고를 수도 있고, 아직 없는 유효한 경로는 적용/정리할 때 만든다. 목록에는 현재 연결된 재질의 경로도 표시한다.

이미 StageMap에 만들어진 보스 재질은 Hierarchy에서 보스를 선택하고 저장 분류·세부 폴더를 정한 다음 **기존 생성 재질 N개를 출력 폴더로 정리**를 누른다. 선택 오브젝트가 현재 사용하는 도구 생성 재질만 중복을 제거해 이동한다. 원본·사용하지 않는 과거 생성본은 이동하지 않는다. 같은 이름의 파일이 있으면 덮어쓰지 않고 전체 이동을 시작 전에 중단한다. 이동 중 실패하면 완료된 이동을 되돌리고, 복구 실패가 있으면 오류에 표시한다.

이동은 Unity AssetDatabase를 사용해 `.meta`와 GUID, 원본 연결 기록, 수동 조정값을 유지한다. 같은 재질을 쓰는 다른 씬·프리팹도 참조를 유지한다. 파일 이동은 Ctrl+Z 대상이 아니므로 되돌릴 때는 이전 폴더를 직접 지정해 정리한다. 재질을 공유하는 여러 대상 중 일부만 별도 재질로 분리하려면 새 폴더에 **스타일 적용**으로 복제·연결하고 씬을 저장한다.

기존 씬·프리팹이나 생성 재질은 창을 열었다고 자동으로 이동하지 않는다. 기존 창에 남아 있던 StageMap 기본 경로는 저장 분류를 다시 선택하도록 전환하며, 직접 입력했던 다른 경로는 보존한다.

## 원본과 재사용

- 원본 재질·텍스처·모델·충돌·원본 프리팹·씬 조명은 수정하지 않는다.
- 출력은 저장 분류와 세부 폴더 또는 직접 지정 경로로 정한다. API의 공용 기본 경로는 `Assets/06.Materials/CommonMT/Styling/Generated`다.
- 재질의 기본 색, 기본 텍스처, 텍스처 반복·오프셋, 컷아웃 임계값, Cull 설정을 옮긴다. URP Lit/Simple Lit/Unlit, Standard, 일부 단순 Built-in 셰이더를 인식한다.
- 원본 재질 GUID + FBX 내 하위 재질 ID + 표현 프리셋 GUID + 색 테마 GUID(None 포함) + 색 정책 버전을 기준으로 **정확히 같은 출력 폴더 안에서만 재사용**한다. 하위 폴더는 검색하지 않아 몬스터 폴더에서 보스 폴더의 재질을 가져오지 않는다. 파일명에는 짧은 해시를 사용한다. 이름이 같은 서로 다른 재질은 구분하며, 원본 이름을 바꿔도 재사용한다. 캐릭터는 테마별 중복을 만들지 않는다.
- 원본 연결 정보는 각 생성 재질의 `.meta` userData에 저장한다. 중앙 JSON 레지스트리는 만들지 않는다. Git에 생성 `.mat`과 `.meta`, 표현 프리셋·색 테마와 각각의 `.meta`를 함께 포함해야 한다.
- 변환된 재질에 다른 프리셋을 적용할 때도 기록된 원본에서 시작한다. 원본을 삭제하거나 `.meta`를 누락하면 검토 대상으로 표시될 수 있다.
- 기본 재사용은 수동 조정한 변환 재질을 보존한다. 원본이나 프리셋 변경을 반영하려면 **기존 변환 재질 갱신**을 체크하고 적용한다. 해당 재질을 공유하는 모든 오브젝트에 반영되며 재질 설정도 Undo 가능하다.
- Undo는 재질 연결/갱신을 되돌린다. 이미 생성한 재질 파일은 재사용을 위해 남긴다. 프리팹 파일 저장은 새 파일 생성이며 연결 Undo와는 별개다.
- 씬은 자동 저장하지 않는다. 원본 프리팹 에셋이나 Prefab Mode는 적용 대상에서 제외한다.

## 자동 변환하지 않는 대상

- 일반 표면 프리셋에서는 물·굴절·투명 재질, 미지의 커스텀 셰이더, 바람 등 특수 동작을 가진 식생 셰이더.
- 일반 표면 프리셋에서는 ParticleSystemRenderer, TrailRenderer, SpriteRenderer 등. VFX 프리셋은 아래 별도 정책을 사용한다.
- MaterialPropertyBlock이 설정된 Renderer, 저장되지 않은 재질, 원본 연결을 찾을 수 없는 변환 재질.
- 노멀·금속·반사·패럴랙스·디테일·발광맵 등을 가진 재질은 기본적으로 검토 대상으로 분류한다. **PBR 세부 표현 단순화**를 체크하면 해당 표현을 생략하고 기본 색/텍스처 중심으로 변환한다. 이것은 특수 기능을 자동 재현한다는 뜻이 아니다.

Foliage 프리셋은 알파 컷아웃을 유지하지만 바람 셰이더를 새로 구현하지 않는다. 런타임 스크립트가 재질을 교체하는 작업물은 별도 통합 확인이 필요하다. 임의의 셰이더, 모든 플랫폼, 최종 전투 가독성 및 성능은 이 도구가 자동 검증하지 않는다.

## 파일과 검증

- Editor 코드: `Assets/02.Scripts/Stage/Editor/Styling`. Player 빌드의 게임 코드와 분리했다.
- 공통 셰이더: `Assets/06.Materials/StageMap/RoR2Study/StageStylized.shader`.
- 검증 도구: `AgentScripts/StageMap/VerifyStageStyleTool.cs` (`run_script`, Edit Mode).
- 결과: `Docs/StageMap/Builds/StyleTool/verification.json`.

2026-11-11, 임시 additive 씬과 전용 scratch 에셋에서 48항목을 확인했다. 기존 40항목(원본 재질·파일·텍스처 보존, UV 변환, 여러 슬롯/SkinnedMesh, 재사용·재임포트·이름 변경, Undo/Redo, 특수 재질 보호, 컷아웃, Primitive/Standard, 실제 Variant, 원본 프리팹 보존, 선택형 테마와 캐릭터 색 보존 등)에 폴더 분류·경로 검증, 이동 후 GUID·설정·참조 보존, 저장한 씬·프리팹을 다시 열었을 때의 참조 보존, 반복 이동, 이동한 캐시 재사용, 하위 폴더 캐시 분리, 이름 충돌 방지를 추가했다. 테스트 임시 자산은 제거했고 작업 중인 씬의 저장/미저장 상태를 보존했다.

## VFX 그래픽 스타일 (2026-11-13)

리스크 오브 레인 2에서 연상되는 선명한 형태와 전투 가독성을 목표로 한 프로젝트 전용 해석이다. 특정 게임의 셰이더나 리소스를 복제하지 않는다. 기존 색 보정 시험 기능을 전용 스타일 셰이더를 사용하는 방식으로 바꿨다.

1. Hierarchy에서 VFX 루트를 선택한다.
2. **Tools → Team05 → Stage Style → 기본 프리셋 선택 → VFX**를 선택한다.
3. **재질 저장 분류 → VFX** 또는 원하는 분류를 선택하고 스타일을 적용한다. Ctrl+Z로 원래 재질 연결을 복구한다.
4. **프리셋 위치 찾기**에서 Inspector의 `Vfx Style Strength`(0=원본 표현, 1=스타일 전체), `Vfx Bands`(기본 3), `Vfx Edge Threshold`, `Vfx Edge Softness`, `Vfx Glow`를 조정한다. `Vfx Ring Width`와 `Vfx Pulse`는 LightOrb 전용이다. Tint·Brightness·Saturation은 스타일 출력의 색감을 조절한다.
5. 프리셋 변경을 이미 생성한 재질에 반영하려면 **기존 변환 재질 갱신**을 켜고 다시 적용한다. 해당 재질을 공유하는 모든 대상에 반영된다.

### 표현과 지원 범위

| 원본 셰이더 | 스타일 |
|---|---|
| `LightOrb/AnimatedOrbURP` | 밝은 핵·12각형 외곽 링·회전 호·8방향 광선·단계적인 내부 명암. 기존 Speed·Intensity·Opacity 유지. 전체 스타일에서는 원본의 세밀한 wisp/spark 레이어 대신 단순한 구조 사용 |
| `FireOrb/Aura` | 밝기 단계 분리·짧고 선명한 외곽·금빛 팔레트·약한 잔광 |
| `LightBeam/Beam`, `LightBeam/BeamLine`, `LightBeam/ParticleAdditive`, `LightBeam/MagicCircle` | 기존 움직임과 형상을 바탕으로 밝기 단계를 나누고 흐린 가장자리를 줄임 |
| `Universal Render Pipeline/Particles/Unlit` | 텍스처 알파 윤곽 정리·단계 명암. 원본 파티클 정점 색·수명 페이드·Flipbook·Soft Particles·Camera Fade·블렌딩 경로 유지 |

Arrow에 사용된 NAMU 그래프를 제외한 다른 미등록 Shader Graph나 커스텀 셰이더는 **VFX 스타일 셰이더 미지원**으로 표시하고 건너뛴다. 이전처럼 색만 바꾼 결과를 스타일 적용 성공으로 취급하지 않는다. SpriteRenderer와 VFX Graph는 지원하지 않는다. 다른 이펙트를 지원하려면 `StageVfxStyleShaders`에 명시적인 어댑터를 추가한다.

원본 재질·텍스처·프리팹·파티클 모듈은 수정하지 않는다. 전용 셰이더는 `Assets/09.VisualEffects/Styling/Shaders`에 있으며 기존 텍스처·UV·재질 속성·블렌딩·렌더 큐를 복제한다. 원본 알파 속성과 파티클 페이드는 유지하지만, 스타일 강도에 따라 텍스처의 흐린 윤곽과 출력 밝기는 의도적으로 달라진다. 셰이더의 색을 PropertyBlock으로 덮어쓰는 대상은 건너뛰고 엔진 내부 파티클·라인 PropertyBlock은 유지한다. 색 테마와 PBR 단순화는 적용하지 않는다.

생성 재질은 VFX 스타일 버전 2를 별도로 기록한다. 이전 색 보정 재질과 캐시를 덮어쓰지 않으며, 이전 적용본에서 다시 적용해도 기록된 원본에서 새 그래픽 스타일 재질을 만든다. 이미 적용된 씬은 자동 갱신하지 않는다.

### 비교와 재사용

**Tools → Team05 → VFX Style Comparison**은 선택한 VFX를 복제해 새 additive 비교 씬을 저장한다. 선택이 없으면 `LightOrb_Gold`를 사용한다. 왼쪽은 원본, 오른쪽은 적용본이다. 크기에 맞춰 카메라를 잡고, 비교용 복사본에 한해 같은 시드·반복 재생·게임플레이 스크립트 비활성화를 적용한다. 기존 씬을 저장하지 않는다.

- 비교 씬: `Assets/01.Scenes/LookDevelopment/VfxGraphicComparison_LightOrb_Gold.unity`. 단독으로 열고 Play하면 양쪽 애니메이션을 비교할 수 있다.
- 렌더: `Docs/StageMap/Builds/VfxStyle/graphic-comparison.png`.
- 재사용 Variant: `Assets/03.Prefabs/VFX/Styling/LightOrb_Gold_Graphic.prefab`. 원본의 추종 스크립트와 계층을 상속하고 본체·Aura의 재질만 오버라이드한다.
- 이전 `VfxStyleComparison.unity`와 `comparison.png`는 초기 색 보정 시험 결과로 보존한다.

검증: VFX 51항목(11개 어댑터, 실제 LightOrb·LightBeam·LightArrow 두 프리팹의 모든 재질, 이전 캐시 분리, 원본/Undo/이동 보존, GPU 출력 비교) 및 기존 표면 스타일 48항목 통과. 스타일 강도 0에서 원본과 같은 프레임의 GPU 출력을 비교하고, 강도 1에서 형태와 명암이 달라지는 것을 확인했다. Unity C# 컴파일과 실제 pre-commit 검사도 통과했다. 검증은 현재 Windows Editor에서 수행했으며 모든 그래픽 API나 타깃 기기의 성능까지 검증한 것은 아니다.

스크립트: `AgentScripts/StageMap/VerifyVfxStyleTool.cs` (`Run`, `Preview`, `Capture`, `SaveVariant`). 셰이더 어댑터 재생성: `AgentScripts/StageMap/GenerateVfxStyleShaders.ps1` (원본·패키지는 수정하지 않으며, 전용 어댑터 파일을 다시 작성한다). URP 파티클 어댑터는 현재 URP 17.3 기반이므로 패키지 갱신 시 확인이 필요하다.
보고서: `Docs/StageMap/Builds/VfxStyle/verification.json`, `Docs/StageMap/Builds/StyleTool/verification.json`.

### LightArrow 추가 지원 (2026-11-13)

`LightArrowVFX/Solar Particle Additive URP`, `LightArrowVFX/Radiant Additive URP`, `LightArrowVFX/Glow Particle Additive URP`, `NAMU/MasterShader/Normal/SH_Base_Alp`를 VFX 스타일 지원 목록에 추가했다. ArrowBody·ArrowTrail·ArrowFlash·ArrowMask 전용 셰이더로 복제·연결하며 기존 Style Strength/Bands/Edge/Glow 설정을 사용한다.

- `Assets/03.Prefabs/Player/LightArrowVFX.prefab`: 본체와 파티클 트레일 2슬롯.
- `Assets/03.Prefabs/VFX/Attack/LightArrow.prefab`: 본체·파티클 트레일·섬광·바람 잔상 4슬롯.
- Hierarchy의 루트를 선택하고 기본 프리셋 VFX → 목록 새로고침 → 스타일 적용. Project의 원본 프리팹 에셋은 계속 직접 수정 대상에서 제외한다.

트레일의 수명 알파를 곱하기 전에 형태와 밝기를 단계화해 잔상이 사라지는 흐름을 유지한다. NAMU 어댑터는 해당 그래프가 생성하는 셰이더를 별도 `.shader`로 저장하고 fragment의 BaseColor 출력에만 스타일을 넣었다. UV·텍스처·디졸브·Custom Data·Vertex Color·Alpha 계산과 렌더 패스는 유지한다. 이는 임의의 Shader Graph를 자동 변환하는 기능이 아니다.

Arrow 전용 16항목을 추가로 확인했다. 두 프리팹의 모든 슬롯 적용, 원본의 모든 셰이더 속성·텍스처·UV·키워드·큐·파티클 모듈·공격 스크립트 보존, Undo/Redo, 캐시 재사용, 원본 파일 불변을 통과했다. VFX 통합 검증은 51항목으로 늘었다. Unity 컴파일과 실제 pre-commit 검사 통과. 원본 수식에서 유래한 `pow` 컴파일 경고는 남아 있고 컴파일 오류는 없다.

비교 씬: `Assets/01.Scenes/LookDevelopment/VfxGraphicComparison_LightArrow.unity` (왼쪽 원본, 오른쪽 적용본). 렌더: `Docs/StageMap/Builds/VfxStyle/arrow-comparison.png`. 비교용 복사본만 변경하며 원래 작업 씬과 원본 프리팹은 수정하지 않는다.
검증/생성: `AgentScripts/StageMap/VerifyArrowStyleTool.cs` (`Run`, `Preview`, `Capture`). 보고서: `Docs/StageMap/Builds/VfxStyle/arrow-verification.json`.

셰이더 재생성 시 일반 어댑터는 `GenerateVfxStyleShaders.ps1`, NAMU 스냅샷은 Unity Pipeline에서 `AgentScripts/StageMap/GenerateArrowMaskStyle.cs`의 `Team05.StageMap.Tools.GenerateArrowMaskStyle.Run`을 순서대로 실행한다. 후자는 현재 Shader Graph의 내부 생성 API에 의존하므로 패키지 갱신 때 재확인이 필요하다. 생성 코드는 전용 폴더에만 작성하고 원본 그래프·서브그래프·셰이더는 수정하지 않는다.
