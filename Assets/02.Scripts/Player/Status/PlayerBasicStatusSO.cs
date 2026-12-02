using UnityEngine;

/// <summary>
/// 플레이어의 기본 스탯 데이터. 수치는 기획 문서(플레이어 조작 & 전투 1번) 기준이며 모두 미확정 값이다.
/// </summary>
[CreateAssetMenu(fileName = "PlayerBasicStatusSO", menuName = "Scriptable Objects/PlayerBasicStatusSO")]
public class PlayerBasicStatusSO : ScriptableObject
{
    [Header("체력")]
    [SerializeField] private float _maxHp = 100f;
    [SerializeField] private float _hitInvincibleTime = 0.6f;

    [Header("이동")]
    [SerializeField] private float _moveSpeed = 7.5f;

    [Header("전투")]
    [SerializeField] private float _attackPower = 10f;

    [Header("마나 (6-2, 제안)")]
    [Tooltip("빛 마나 최대치")]
    [SerializeField] private float _maxLightMana = 100f;
    [Tooltip("어둠 마나 최대치")]
    [SerializeField] private float _maxDarkMana = 100f;
    [Tooltip("빛·어둠 마나가 각각 초당 자동으로 차는 양. 현재 모드와 관계없이 항상 찬다.")]
    [SerializeField] private float _manaRegenPerSecond = 2f;
    [Tooltip("우클릭(광선·돌진)으로 마나를 채울 때 수호자·문지기 한 명을 몇 명으로 셀지")]
    [SerializeField] private int _bossManaGainWeight = 3;

    // 스킬별 소모량은 모두 "쓰는 순간 한 번에" 빠지는 양이다. 0이면 마나 없이도 쓸 수 있다.
    // 빛 스킬은 빛 마나를, 어둠 스킬은 어둠 마나를 쓰고, 채우는 쪽은 반대 모드의 마나다.
    [Header("마나 - 빛 좌클릭 (유도 광탄)")]
    [Tooltip("클릭 1회마다 쓰는 빛 마나. 모자라면 공격이 나가지 않는다.")]
    [SerializeField] private float _lightBasicManaCost = 0f;
    [Tooltip("클릭 1회마다 채우는 어둠 마나. 빗맞혀도 채운다.")]
    [SerializeField] private float _lightBasicDarkManaGain = 5f;

    [Header("마나 - 빛 우클릭 (광선)")]
    [Tooltip("광선을 시작하는 순간 쓰는 빛 마나")]
    [SerializeField] private float _lightBeamStartManaCost = 0f;
    [Tooltip("광선을 시작하려면 있어야 하는 빛 마나")]
    [SerializeField] private float _lightBeamMinManaToStart = 10f;
    [Tooltip("쏘는 동안 초당 쓰는 빛 마나. 0이 되면 광선이 끝난다.")]
    [SerializeField] private float _lightBeamManaCostPerSecond = 25f;
    [Tooltip("적을 처음 맞힐 때 적 1명당 채우는 어둠 마나. 한 번 쏘는 동안 같은 적은 1번만 센다.")]
    [SerializeField] private float _lightBeamDarkManaGainPerTarget = 3f;
    [Tooltip("한 번 쏘는 동안 채울 수 있는 어둠 마나 최대치")]
    [SerializeField] private float _lightBeamMaxDarkManaGain = 15f;

    [Header("마나 - 빛 Q (궤도 광선)")]
    [Tooltip("시전하는 순간 쓰는 빛 마나. 모자라면 시전되지 않는다.")]
    [SerializeField] private float _lightUltimateManaCost = 0f;

    [Header("마나 - 어둠 좌클릭 (검)")]
    [Tooltip("휘두르기 1회마다 쓰는 어둠 마나. 삼격봉인 증강의 소모량(DarkBasicAttackManaCost)이 여기에 더해진다.")]
    [SerializeField] private float _darkBasicManaCost = 0f;
    [Tooltip("휘두르기 1회마다 채우는 빛 마나. 빗맞혀도 채운다.")]
    [SerializeField] private float _darkBasicLightManaGain = 6f;

    [Header("마나 - 어둠 우클릭 (관통 돌진)")]
    [Tooltip("돌진 1회에 쓰는 어둠 마나. 모자라면 돌진하지 않는다.")]
    [SerializeField] private float _darkDashManaCost = 15f;
    [Tooltip("벤 적 1명당 채우는 빛 마나")]
    [SerializeField] private float _darkDashLightManaGainPerTarget = 3f;
    [Tooltip("돌진 1회에 채울 수 있는 빛 마나 최대치")]
    [SerializeField] private float _darkDashMaxLightManaGain = 15f;

    [Header("마나 - 어둠 Q (그림자 난무)")]
    [Tooltip("시전하는 순간 쓰는 어둠 마나. 대상이 없어 발동하지 않으면 쓰지 않는다.")]
    [SerializeField] private float _darkUltimateManaCost = 0f;

    [Header("경험치")]
    [Tooltip("1레벨에서 2레벨로 오르는 데 필요한 경험치")]
    [SerializeField] private int _baseNeedExp = 18;
    [Tooltip("레벨이 1 오를 때마다 늘어나는 필요 경험치")]
    [SerializeField] private int _needExpPerLevel = 11;

    public float MaxHp => _maxHp;
    public float HitInvincibleTime => _hitInvincibleTime;
    public float MoveSpeed => _moveSpeed;
    public float AttackPower => _attackPower;
    public float MaxLightMana => _maxLightMana;
    public float MaxDarkMana => _maxDarkMana;
    public float ManaRegenPerSecond => _manaRegenPerSecond;
    public int BossManaGainWeight => _bossManaGainWeight;

    public float LightBasicManaCost => _lightBasicManaCost;
    public float LightBasicDarkManaGain => _lightBasicDarkManaGain;
    public float LightBeamStartManaCost => _lightBeamStartManaCost;
    public float LightBeamMinManaToStart => _lightBeamMinManaToStart;
    public float LightBeamManaCostPerSecond => _lightBeamManaCostPerSecond;
    public float LightBeamDarkManaGainPerTarget => _lightBeamDarkManaGainPerTarget;
    public float LightBeamMaxDarkManaGain => _lightBeamMaxDarkManaGain;
    public float LightUltimateManaCost => _lightUltimateManaCost;

    public float DarkBasicManaCost => _darkBasicManaCost;
    public float DarkBasicLightManaGain => _darkBasicLightManaGain;
    public float DarkDashManaCost => _darkDashManaCost;
    public float DarkDashLightManaGainPerTarget => _darkDashLightManaGainPerTarget;
    public float DarkDashMaxLightManaGain => _darkDashMaxLightManaGain;
    public float DarkUltimateManaCost => _darkUltimateManaCost;
    public int BaseNeedExp => _baseNeedExp;
    public int NeedExpPerLevel => _needExpPerLevel;

    /// <summary>현재 레벨에서 다음 레벨까지 필요한 경험치. 18 + 11 × (레벨 − 1). 최고 레벨 제한은 없다.</summary>
    public int GetNeedExp(int level)
    {
        return _baseNeedExp + _needExpPerLevel * (Mathf.Max(level, 1) - 1);
    }
}