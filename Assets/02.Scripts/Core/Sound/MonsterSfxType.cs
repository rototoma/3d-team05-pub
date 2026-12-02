/// <summary>
/// SoundManager.PlayMonsterSfx의 분류. 몬스터 종류와 상관없이 분류마다 동시에 재생되는 수를 제한한다.
/// 이름은 MonsterSfxFeedback의 기본 슬롯 이름(WindUp·Strike·Damaged·Die)에 맞췄다.
/// 그 밖의 슬롯은 성격이 비슷한 분류에 넣는다(예: 도약 낙하 착지 → Strike, 사망 연출 → Die).
/// </summary>
public enum MonsterSfxType
{
    /// <summary>공격 준비(선딜)</summary>
    WindUp,
    /// <summary>공격(판정 순간)</summary>
    Strike,
    /// <summary>피격</summary>
    Damaged,
    /// <summary>죽음</summary>
    Die,
    /// <summary>발소리·발 구르기·평상시 울음처럼 움직이는 동안 나는 소리</summary>
    Movement,
    /// <summary>쌓인 빛 스택이 어둠 공격에 터지는 빛 폭발</summary>
    LightBurst,
    /// <summary>바닥 포탈에서 몬스터가 소환되는 소리</summary>
    Spawn,
}
