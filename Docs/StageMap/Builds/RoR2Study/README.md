# C안 그래픽 스타일 실험

2026-11-10. 사용자 지정 대상: `Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity`.

Risk of Rain 2의 공식 스크린샷에서 관찰한 큰 명암 면, 청남색 그림자, 거리별 색 분리, 선택적인 가장자리 강조를 참고한 첫 적용본이다. 원작 셰이더나 에셋을 사용한 것은 아니다. 성능 개선을 입증한 최적화 작업도 아니다.

## 변경

- C안의 491개 재질 슬롯을 전용 복제본 6종으로 교체. 비활성 LOD의 Renderer도 포함한 수치이며 실제 드로콜 수가 아니다.
- 지면·숲 아틀라스 팔레트 복제, 따뜻한 녹색 지면과 청남색 암석·그림자 조합.
- 부드러운 경계를 가진 단계형 명암, 약한 배경 림, 청록색 미리보기 플레이어 림, 금빛 수정의 제한적인 발광.
- 씬의 태양, 거리 안개, 구름 없는 그라데이션 하늘 조정.
- 공용 Volume Profile을 컴포넌트까지 복제한 C안 전용 프로필. ACES, 노출, 대비, 블룸 조정.
- 공격·폭발 VFX 및 최종 캐릭터 모델은 이번 적용 범위에 포함하지 않았다.

전용 그래픽 에셋은 `Assets/06.Materials/StageMap/RoR2Study`에 있다. 공용 렌더러·패키지, EmaceArt 원본, A안 재질과 프로필은 수정하지 않았다. 기존에 수정되어 있던 카메라·이동 스크립트도 이번 작업에서 변경하지 않았다.

## 셰이더

`Team05/StageMap/StylizedRamp`는 현재 URP 17.3 Deferred에서 `UniversalForwardOnly`로 렌더한다. ShadowCaster, DepthOnly, DepthNormalsOnly 패스와 인스턴싱 변형을 포함한다. 실시간 주광원 그림자, SSAO, 추가 광원, URP 안개를 반영한다. 모든 패스는 동일한 UnityPerMaterial 레이아웃을 공유한다. 공용 PC_Renderer에 Renderer Feature를 추가하지 않았다.

밝기·그림자색·명암 경계·림은 전용 머티리얼에서 조절한다. 이 실험의 검증 대상은 현재 PC Deferred 설정이다. 별도 타깃 플랫폼이나 다른 렌더 경로, TAA·모션 벡터·라이트맵 베이크는 검증하지 않았다.

## 비교 화면

동일한 카메라 위치와 FOV에서 촬영했다.

| 시점 | 적용 전 | 적용 후 |
|---|---|---|
| 어깨 시점 | before-shoulder.png | after-shoulder.png |
| 높은 고원 | before-highground.png | after-highground.png |
| 조감도 | before-overview.png | after-overview.png |

`play-shoulder.png`는 실제 Play 중인 카메라의 렌더다. 고정 비교 시점과 카메라 방향은 다르다.

## 검증 결과

- `validation.json`: 셰이더 컴파일 오류 0, 사용 셰이더 지원 확인. 적용 전후 콜라이더 직렬화·위치·회전·스케일, 메시 참조·정점 수, NavMesh 데이터 파일 SHA-256 동일. Play 종료 후에도 재확인했다.
- `play-check.json`: 가상 키보드 W 이동 약 3.83m, 카메라 추적, 접지, 어깨 시점, Tab 조감도 전환·복귀 통과. 가상 입력 장치는 해제하고 캐릭터는 시작점으로 복귀했다.
- 검증 기간 새 콘솔 오류 0. 확인 시점 Editor 콘솔 오류·경고 0. 기존 로그 버퍼에 남아 있던 Unity 인증 실패와 첫 Pipeline 타임아웃은 이번 셰이더 오류가 아니다.
- CPU/GPU 성능 비교, 최종 적·투사체가 함께 나오는 전투 가독성 검증은 아직 수행하지 않았다.

## 도구 및 원본 보존

외부 실행 도구: `AgentScripts/StageMap/ApplyStageStylizedLook.cs`. 기존 팀 Unity Pipeline의 `run_script`로 실행한다. 추가 Unity 패키지는 없다.

- `Prepare`: 적용 전 씬 복사와 충돌·메시·NavMesh 기준 기록, before 이미지 생성. 기존 백업이 있으면 중단한다.
- `Apply`, 이어서 `Polish`: 전용 재질과 분위기 적용. 원본 에셋은 수정하지 않는다.
- `Capture` 인자 `["after"]`: 카메라를 일시적으로 이동해 3개 시점을 촬영하고 원래 설정으로 복귀한다.
- `Validate`: 편집 모드에서 보존 항목·셰이더를 확인한다.
- `PlayCheck`: Play 모드에서 이동·카메라를 점검한다.

적용 직전 씬은 `Temp/StageMap/RoR2Study/Test_Stage_Map_C-before-style.unity`에 복사했다. 이는 Git에서 제외된 임시 보존본으로 팀에 전달되거나 영구 보관되지 않는다. 원본을 확인할 때 현재 C안의 추가 작업을 먼저 보존하고 이 복사본을 확인한다. 이번 작업에서는 커밋·푸시하지 않았다.

참고: [Risk of Rain 2 공식 Steam 화면](https://store.steampowered.com/app/632360/Risk_of_Rain_2/), [Unity Deferred 셰이더 호환 문서](https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/universal-render-pipeline/introduction/urp-concepts/rendering-paths/deferred-rendering-path/make-shader-compatible-with-deferred).
