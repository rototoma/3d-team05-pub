using UnityEngine;

public interface IDamageable
{
    public DamageResult TakeDamage(DamageInfo damageInfo);
}
