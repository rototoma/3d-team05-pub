using System;

// 증강 효과가 붙는 공격·시스템 (상세기획서 6번 문서 3-1항)
// 분류(빛·어둠·공통)와 다를 수 있다. 예: 파열 증폭은 어둠 분류지만 빛 폭발을 강화한다.
// 에셋에 비트 값으로 저장되므로 기존 값을 바꾸지 말고, 새 항목은 다음 비트로 추가한다.
[Flags]
public enum AugmentationTarget
{
    None = 0,
    LightBeam = 1 << 0,     // 우클릭 광선
    LightMissile = 1 << 1,  // 좌클릭 유도 광탄
    OrbitalBeam = 1 << 2,   // 빛 Q 궤도 광선
    LightBurst = 1 << 3,    // 빛 폭발
    Sword = 1 << 4,         // 어둠 검 베기(기본 공격)
    Dash = 1 << 5,          // 어둠 우클릭 돌진
    ShadowFrenzy = 1 << 6,  // 어둠 Q 그림자 난무
    Health = 1 << 7,        // 플레이어 체력
    Movement = 1 << 8,      // 플레이어 이동
    ModeSwitch = 1 << 9,    // 빛·어둠 모드 전환
}
