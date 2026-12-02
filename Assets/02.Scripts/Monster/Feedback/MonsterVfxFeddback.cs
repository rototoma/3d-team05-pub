using UnityEngine;

public class MonsterVfxFeddback : MonoBehaviour
{
    [Header("VFX")]
    [SerializeField] private GameObject _lightDamagePrefab;
    [Tooltip("어둠 공격에 피격됐을 때 피격 지점에 생성")]
    [SerializeField] private GameObject _darkDamagedPrefab;
    [Tooltip("빛 스택이 쌓인 상태에서 어둠 공격을 받아 스택이 터질 때 몬스터 발밑에 생성")]
    [SerializeField] private GameObject _lightBurstPrefab;
    [Tooltip("공격을 수행할 때 생성되는 VFX")]
    [SerializeField] private GameObject _attackPrefab;
    [Tooltip("돌진하는 동안 재생할 루프 VFX (몬스터 자식, Play On Awake 끔). 돌진형 몬스터만 연결")]
    [SerializeField] private ParticleSystem _chargeDust;
    [Tooltip("돌진 선딜에서 발로 땅을 긁을 때 한 번씩 뿜는 VFX (Play On Awake 끔, 방출량 0). 돌진형 몬스터만 연결")]
    [SerializeField] private ParticleSystem _pawDust;
    [SerializeField] private int _pawDustCount = 8; // 한 번 긁을 때 뿜는 먼지 입자 수
    [Tooltip("공격 선딜 동안 재생할 루프 VFX (몬스터 자식, Play On Awake 끔). 발사형 몬스터의 차징 등")]
    [SerializeField] private ParticleSystem _attackCharge;
    [Tooltip("공격 판정 순간 지정 위치에 생성하는 VFX. 풀에서 재사용하므로 Stop Action은 None으로 둔다")]
    [SerializeField] private GameObject _attackHitPrefab;

    [Header("VFX 유지 시간 (초). 지나면 Vfx 풀로 돌아간다(매니저가 없으면 파괴)")]
    [SerializeField, Min(0f)] private float _lightDamagedLifetime = 2.2f;
    [SerializeField, Min(0f)] private float _darkDamagedLifetime = 6.3f;
    [SerializeField, Min(0f)] private float _lightBurstLifetime = 6.1f;
    [SerializeField, Min(0f)] private float _attackHitLifetime = 1.9f;

    public void PlayDamaged(DamageInfo damageInfo)
    {
        if (damageInfo.Type == DamageType.Light)
        {
            ObjectSpawnManager.SpawnVfx(_lightDamagePrefab, damageInfo.HitPoint, Quaternion.identity, _lightDamagedLifetime);
        }
        else if (damageInfo.Type == DamageType.Dark)
        {
            ObjectSpawnManager.SpawnVfx(_darkDamagedPrefab, damageInfo.HitPoint, Quaternion.identity, _darkDamagedLifetime);
        }
    }

    public void PlayLightBurst(Vector3 position)
    {
        ObjectSpawnManager.SpawnVfx(_lightBurstPrefab, position, Quaternion.identity, _lightBurstLifetime);
    }

    public void PlayAttack()
    {
        if (_attackPrefab == null) return;

        _attackPrefab.SetActive(true);
    }

    public void PlayAttackStop()
    {
        if (_attackPrefab == null) return;

        _attackPrefab.SetActive(false);
    }

    public void PlayAttackCharge()
    {
        if (_attackCharge == null) return;

        _attackCharge.Play(true);
    }

    // 모인 기운이 발사와 함께 사라지도록 남은 입자도 지운다
    public void StopAttackCharge()
    {
        if (_attackCharge == null) return;

        _attackCharge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void PlayAttackHit(Vector3 position, Quaternion rotation)
    {
        ObjectSpawnManager.SpawnVfx(_attackHitPrefab, position, rotation, _attackHitLifetime);
    }

    public void PlayPawDust()
    {
        if (_pawDust == null) return;

        _pawDust.Emit(_pawDustCount);
    }

    public void PlayChargeDust()
    {
        if (_chargeDust == null) return;

        _chargeDust.Play(true);
    }

    // 방출만 멈춰서 이미 생긴 먼지는 수명대로 자연스럽게 사라지게 한다
    public void StopChargeDust()
    {
        if (_chargeDust == null) return;

        _chargeDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
