using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 빛 폭발(상세기획서 2번 문서). 빛 스택이 있는 적이 어둠 공격에 맞으면, 피해를 받는 쪽(Monster·BossStatus)의
/// TakeDamage가 어둠 피해를 먼저 적용하고 스택을 0으로 만든 뒤 Explode를 부른다.
/// 폭발 피해는 빛 속성에 IsExplosion = true로 TakeDamage를 다시 부르므로 스택을 쌓거나 다른 폭발을 일으키지 않는다(연쇄 없음).
/// 대괄호 수치는 미확정이라 상수로 분리해 둔다.
/// </summary>
public static class LightBurst
{
    // 맞은 적 피해 = 스택 수 × 공격력 × [48%] × (1 + 파열 증폭)
    private const float DamageRatePerStack = 0.48f;
    // 주변 적 피해 = 맞은 적 피해의 [50%]
    private const float SplashDamageRate = 0.5f;
    // 반경 = ([2.2m] + 스택 수 × [0.4m]) × (1 + 광휘 확산)
    private const float BaseRadius = 2.2f;
    private const float RadiusPerStack = 0.4f;

    public static void Explode(IDamageable target, Vector3 center, int consumedStack, GameObject attacker)
    {
        if (consumedStack <= 0 || attacker == null || !attacker.TryGetComponent(out PlayerStatus status))
        {
            return;
        }

        PlayerAugmentation augmentation = status.Augmentation;
        float damageBonus =
            augmentation != null ? augmentation.GetValue(AugmentationStatType.LightBurstDamageRate) : 0f;
        float radiusBonus =
            augmentation != null ? augmentation.GetValue(AugmentationStatType.LightBurstRadiusRate) : 0f;

        float damage = consumedStack * status.AttackPower * DamageRatePerStack * (1f + damageBonus);
        float splashDamage = damage * SplashDamageRate;
        float radius = (BaseRadius + consumedStack * RadiusPerStack) * (1f + radiusBonus);

        // 주변 적은 맞은 적에게 폭발 피해를 주기 전에 모은다. 맞은 적이 폭발 피해로 죽어 사라져도 범위는 같다.
        // 피해 중에 다른 판정이 공용 버퍼를 다시 쓸 수 있으므로 폭발마다 리스트를 따로 둔다.
        List<DamageableHit> hits = new List<DamageableHit>();
        DamageableFinder.OverlapSphere(center, radius, ~0, attacker.transform, hits);

        target.TakeDamage(new DamageInfo(damage, DamageType.Light, attacker: attacker, hitPoint: center,
            isExplosion: true));

        foreach (DamageableHit hit in hits)
        {
            if (hit.Target == target || (hit.Target is Object unityObject && unityObject == null))
            {
                continue;
            }

            Vector3 hitPoint = hit.Collider != null ? hit.Collider.bounds.center : center;
            Vector3 direction = hitPoint - center;
            direction.y = 0f;
            hit.Target.TakeDamage(new DamageInfo(splashDamage, DamageType.Light, attacker: attacker,
                hitPoint: hitPoint,
                hitDirection: direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero,
                isExplosion: true));
        }
    }
}