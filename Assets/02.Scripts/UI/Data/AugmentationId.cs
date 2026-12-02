// 상세기획서 6번 문서 "증강 18종"의 고유 ID
// 에셋에 정수로 저장되므로 기존 값의 번호를 바꾸거나 지우지 말고, 새 증강은 끝에 번호를 붙여 추가한다.
public enum AugmentationId
{
    None = 0,

    // 빛
    BeamWidth = 100,          // 방사 형태 변형
    TwinBeam = 101,           // 광선 2갈래 발사 (이전 ID)
    BeamLength = 102,         // 광휘 연장 (이전 ID)
    MissileMultiply = 103,    // 광탄 증식
    LightBurstRadius = 104,   // 광휘 확산
    OrbitalMastery = 105,     // 궤도 숙련 (이전 ID)
    SpearOfLight = 106,       // 빛의 창
    EmpoweredBeam = 107,     // 강화 광선
    RadiantChain = 108,       // 광휘 연쇄

    // 어둠
    AbyssBlade = 200,         // 심연의 검
    AbyssDash = 201,          // 심연 질주
    ShadowAcceleration = 202, // 그림자 가속
    ShadowAfterimage = 203,   // 그림자 잔상
    LightBurstDamage = 204,   // 파열 증폭
    FrenzyExtension = 205,    // 난무 연장 (이전 ID)
    HomingShadow = 206,       // 유도 그림자 (이전 ID)
    TripleSeal = 207,         // 삼격봉인
    ShadowStealth = 208,      // 그림자 은신
    StormFrenzy = 209,        // 폭풍 난무

    // 공통
    MaxHealthUp = 300,        // 최대 체력 증가
    MoveSpeedUp = 301,        // 이동속도 증가
    SwitchInvincibility = 302, // 전환 무적 (이전 ID)
    SwitchStrike = 303,       // 전환 일격 (이전 ID)
    Dawn = 304,              // 여명
    Dusk = 305,              // 황혼
}
