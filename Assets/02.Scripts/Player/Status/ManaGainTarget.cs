/// <summary>
/// 우클릭(광선·돌진)으로 반대 모드 마나를 채울 때 맞힌 적 한 명을 몇 명으로 셀지 정한다(6-2 마나).
/// 보스전은 맞힐 적이 하나뿐이라 마나가 거의 차지 않으므로, 수호자·문지기는 여러 명으로 센다.
/// </summary>
public static class ManaGainTarget
{
    /// <summary>
    /// target을 몇 명으로 셀지. 문지기(BossStatus)와 수호자는 bossWeight(PlayerBasicStatusSO.BossManaGainWeight), 나머지는 1.
    /// 수호자는 공통 부모가 없어 종류별로 확인한다. 새 수호자(스테이지 3 거대 뱀 등)가 생기면 여기에 더한다.
    /// </summary>
    public static int GetWeight(IDamageable target, int bossWeight)
    {
        bool isBoss = target is BossStatus || target is SpiderEliteMonster || target is SandWormEliteMonster;
        return isBoss ? bossWeight : 1;
    }
}
