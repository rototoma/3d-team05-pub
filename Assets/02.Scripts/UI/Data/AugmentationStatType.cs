// 증강 수치의 종류
// 배율(Rate)은 0.6 = +60%, 감소(Reduction)는 0.3 = -30%, 시간은 초 단위로 저장한다.
// 에셋에 정수로 저장되므로 기존 값의 번호를 바꾸거나 지우지 말고, 새 항목은 끝에 번호를 붙여 추가한다.
public enum AugmentationStatType
{
    None = 0,

    // 빛 - 우클릭 광선
    BeamWidthRate = 100,          // 광선 폭 증가율
    BeamLengthRate = 101,         // 광선 길이 증가율
    BeamExtraCount = 102,         // 추가 광선 수
    BeamSpreadAngle = 103,        // 광선 갈래 각도(조준 방향 기준 ±도)
    BeamOverlapDamageRate = 104,  // 같은 적에게 겹친 두 번째 광선의 피해 배율
    BeamManaDrainMultiplier = 105,   // 광선 유지 중 초당 마나 소모 배수
    BeamHitIntervalMultiplier = 106, // 광선 타격 간격 배수

    // 빛 - 좌클릭 광탄
    MissileExtraCount = 110,      // 좌클릭마다 추가 빛 미사일 수
    MissileBounceCount = 111,     // 적에게 닿은 빛 미사일의 최대 튕김 횟수
    MissileBounceDamageMultiplier = 112, // 튕긴 광탄의 원래 명중 피해 대비 배수

    // 빛 폭발
    LightBurstRadiusRate = 120,   // 빛 폭발 반경 증가율
    LightBurstDamageRate = 121,   // 빛 폭발 피해 증가율

    // 빛 Q - 궤도 광선
    OrbitalCooldownReduction = 130, // 쿨타임 감소율
    OrbitalDurationBonus = 131,     // 지속 시간 증가(초)
    OrbitalLightStacksPerHit = 132, // 빛의 창 보유 시 타격당 빛 스택

    // 어둠 - 검 베기
    SwordDamageRate = 200,        // 검 베기 피해 증가율(그림자 난무에도 적용)
    SwordRangeRate = 201,         // 검 베기 범위 증가율

    // 어둠 - 우클릭 돌진
    DashDistanceRate = 210,       // 돌진 거리 증가율
    DashRechargeReduction = 211,  // 돌진 충전 시간 감소율. 돌진이 마나식으로 바뀌어 쓰지 않는다(2026-11-23). 번호 유지를 위해 남겨 둔다
    ShadowAccelerationDuration = 212,             // 그림자 가속 지속 시간(초)
    ShadowAccelerationMoveSpeedRate = 213,        // 그림자 가속 중 이동속도 증가율
    ShadowAccelerationBasicAttackSpeedRate = 214, // 그림자 가속 중 기본 공격속도 증가율

    // 그림자 잔상
    AfterimageDuration = 220,     // 잔상이 남는 시간(초)
    AfterimageTickInterval = 221, // 잔상 피해 간격(초)
    AfterimageDamageRate = 222,   // 잔상 피해 = 공격력 × 값
    AfterimageDashDelay = 223,    // 원래 돌진 종료 후 잔상이 돌진하기까지 걸리는 시간(초)
    AfterimageDashDamageMultiplier = 224, // 잔상 돌진의 기본 돌진 피해 대비 배수

    // 어둠 Q - 그림자 난무
    FrenzyDurationBonus = 230,    // 지속 시간 증가(초)
    HomingShadowCount = 231,      // 난무 시작 시 유도 그림자 수
    HomingShadowDamageRate = 232, // 유도 그림자 피해 = 공격력 × 값
    FrenzyEndInvincibilityDuration = 233, // 그림자 난무 종료 후 무적 시간(초)
    FrenzyCooldownReductionPerKill = 234, // 그림자 난무로 처치할 때마다 줄이는 남은 쿨타임(초)

    // 어둠 기본 공격
    BasicComboCount = 240,        // 기본 공격 콤보 타수
    BasicAttackSpeedRate = 241,   // 기본 공격 공격속도 증가율
    BasicAttackRangeMultiplier = 242, // 기본 공격 범위 배수
    DarkBasicAttackManaCost = 243,     // 어둠 기본 공격 1회에 소모하는 어둠 마나

    // 공통
    MaxHealthBonus = 300,         // 최대 체력 증가량
    InstantHeal = 301,            // 고를 때 즉시 회복량
    MoveSpeedRate = 302,          // 이동속도 증가율
    SwitchInvincibleDuration = 310, // 모드 전환 무적 시간(초)
    SwitchInvincibleCooldown = 311, // 전환 무적 재발동 대기(초)
    SwitchStrikeDamageRate = 320,   // 전환 직후 첫 공격 피해 증가율
    SwitchStrikeBeamDamageRate = 321, // 광선으로 시작할 때 처음 피해 증가율
    SwitchStrikeBeamDecayTime = 322,  // 광선 증가분이 원래대로 돌아오는 시간(초)
    SwitchStrikeCooldown = 323,       // 전환 일격 재발동 대기(초)
    DawnMissileCount = 330,   // 여명에서 발사하는 광탄 수
    DawnCooldown = 331,      // 여명 재발동 대기(초)
    DuskSwordCount = 340,     // 황혼에서 회전하는 검 수
    DuskDuration = 341,      // 황혼 검의 지속 시간(초)
    DuskCooldown = 342,      // 황혼 재발동 대기(초)
    DuskSwordDamageMultiplier = 343, // 황혼 회전 검 1회 명중의 공격력 대비 피해 배수
}
