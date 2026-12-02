using UnityEngine;

/// <summary>
/// 패턴을 고를 때 한 번 계산해 모든 패턴·가중치 Modifier에 넘기는 판정 값 묶음.
/// 조건 판정이 직접 GetComponent 등을 하지 않도록, 판정에 필요한 값은 여기에 추가한다.
/// </summary>
public readonly struct BossSelectionContext
{
    #region Properties
    public bool HasTarget { get; }

    /// <summary>
    /// 대상까지의 수평(XZ) 거리 (m). 대상이 없으면 PositiveInfinity
    /// </summary>
    public float TargetDistance { get; }

    /// <summary>
    /// 보스 현재 체력 비율 (0~1)
    /// </summary>
    public float BossHpRatio { get; }
    #endregion

    public BossSelectionContext(bool hasTarget, float targetDistance, float bossHpRatio)
    {
        HasTarget = hasTarget;
        TargetDistance = targetDistance;
        BossHpRatio = bossHpRatio;
    }

    public static BossSelectionContext Create(BossController boss)
    {
        Transform target = boss.Target;
        bool hasTarget = target != null;

        float distance = float.PositiveInfinity;
        if (hasTarget)
        {
            Vector3 offset = target.position - boss.transform.position;
            offset.y = 0f;
            distance = offset.magnitude;
        }

        float maxHp = boss.Status.MaxHp;
        float hpRatio = maxHp > 0f ? Mathf.Clamp01(boss.Status.CurrentHp / maxHp) : 0f;

        return new BossSelectionContext(hasTarget, distance, hpRatio);
    }
}
