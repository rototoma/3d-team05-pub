using UnityEngine;

public class BossManager : MonoBehaviourSingleton<BossManager>
{
    [Header("Boss Module References")]
    [Tooltip("현재 보스. 보스가 Start에서 RegisterBoss로 스스로 등록한다.")]
    [SerializeField] private BossController _bossMonster;

    [Header("UI")]
    [Tooltip("보스 체력바·이름 등을 표시하는 HUD. 보스 상태가 바뀌면 이 HUD에 반영을 요청한다.")]
    [SerializeField] private NamedMonsterHUDController _bossHUD;

    [Header("CutScene")]
    [Tooltip("보스가 죽으면 재생할 사망 컷신")]
    [SerializeField] private BossDeathCutsceneController _deathCutscene;

    public BossController Boss => _bossMonster;
    public BossStatus BossStatus => _bossMonster != null ? _bossMonster.Status : null;
    public Transform BossTransform => _bossMonster != null ? _bossMonster.transform : null;

    /// <summary>
    /// 보스가 생성된 뒤 스스로 등록한다. 씬에 미리 배치한 보스와 런타임에 스폰한 보스 모두 이 경로를 쓴다.
    /// (MEMO)아마 ISpawnable같은거 구현하면 이런 로직 있어야할지도?
    /// </summary>
    public void RegisterBoss(BossController boss)
    {
        if (_bossMonster != null && _bossMonster != boss)
        {
            Debug.LogWarning($"{name} : 이미 등록된 보스({_bossMonster.name})를 {boss.name}(으)로 교체합니다.", this);
        }

        _bossMonster = boss;
        InitializeHUD(boss);
    }

    // 등록된 보스의 현재 상태로 HUD를 연출 없이 맞춘다. 빛 스택 마커 자리는 이때 최대 빛 스택만큼 배치된다.
    private void InitializeHUD(BossController boss)
    {
        if (_bossHUD == null)
        {
            _bossHUD = FindAnyObjectByType<NamedMonsterHUDController>();
            if (_bossHUD == null)
            {
                Debug.LogWarning($"{name} : NamedMonsterHUDController가 씬에 존재하지 않습니다!");
                return;
            }
        }

        _bossHUD.Show();

        BossStatus status = boss.Status;
        if (status == null) return;

        _bossHUD.ResetHp(status.CurrentHp, status.MaxHp);
        _bossHUD.ResetBossAttribute(status.CurrentAttribute);

        if (status.Groggy != null)
        {
            _bossHUD.ResetGroggyGauge(status.Groggy.CurrentGroggyGauge, status.Groggy.MaxGroggyGauge);
        }

        if (status.LightStack != null)
        {
            _bossHUD.InitializeLightStack(status.LightStack.LightStack, status.LightStack.MaxLightStack);
        }
    }

    /// <summary>등록된 보스가 파괴될 때 호출한다. 다른 보스로 교체된 뒤라면 무시한다. (MEMO)아마 ISpawnable같은거 구현하면 이런 로직 있어야할지도?</summary>
    public void UnregisterBoss(BossController boss)
    {
        if (_bossMonster == boss)
        {
            _bossMonster = null;
        }
    }

    /// <summary>BossStatus가 체력이 바뀐 직후 현재 체력과 최대 체력과 함께 호출한다.</summary>
    public void OnHpChanged(float currentHp, float maxHp)
    {
        if (_bossHUD != null)
        {
            _bossHUD.SetHp(currentHp, maxHp);
        }
    }

    /// <summary>보스 이름이 정해지거나 바뀔 때 호출한다.</summary>
    public void OnBossNameChanged(string bossName)
    {
        if (_bossHUD != null)
        {
            _bossHUD.SetBossName(bossName);
        }
    }

    /// <summary>BossGroggyModule이 그로기 게이지가 바뀐 직후 현재 게이지와 기준값과 함께 호출한다.</summary>
    public void OnGroggyGaugeChanged(float currentGauge, float maxGauge)
    {
        if (_bossHUD != null)
        {
            _bossHUD.SetGroggyGauge(currentGauge, maxGauge);
        }
    }

    /// <summary>BossLightStack이 빛 스택 또는 최대 빛 스택이 바뀐 직후 현재 스택과 최대 스택과 함께 호출한다.</summary>
    public void OnLightStackChanged(int currentStack, int maxStack)
    {
        if (_bossHUD != null)
        {
            _bossHUD.SetLightStack(currentStack, maxStack);
        }
    }

    /// <summary>BossLightStack이 빛 폭발로 스택을 비우기 직전에 소모할 스택 수와 함께 호출한다.</summary>
    public void OnLightBurst(int consumedStack)
    {
        if (_bossHUD != null)
        {
            _bossHUD.PlayLightBurst();
        }
    }

    /// <summary>BossLightStack이 빛 폭발 없이 스택을 비우기(초기화·사망·페이즈 전환) 직전에 호출한다.</summary>
    public void OnLightStackReset()
    {
        if (_bossHUD != null)
        {
            _bossHUD.ResetLightStack();
        }
    }

    /// <summary>BossStatus가 보스 속성이 바뀐 직후 바뀐 속성과 함께 호출한다.</summary>
    public void OnBossAttributeChanged(DamageType attribute)
    {
        if (_bossHUD != null)
        {
            _bossHUD.SetBossAttribute(attribute);
        }
    }

    /// <summary>BossPhaseControlModule이 다음 페이즈로 넘어간 직후 바뀐 페이즈 번호(1부터)와 함께 호출한다.</summary>
    public void OnPhaseChanged(int phase)
    {
        // TODO: 페이즈 전환 UI·연출
        Debug.Log($"보스 페이즈 {phase}");
    }

    /// <summary>BossStatus가 체력이 0이 된 순간 한 번 호출한다.</summary>
    public void OnDied()
    {
        if (_bossHUD != null)
        {
            _bossHUD.Hide();
        }

        if (_deathCutscene != null)
        {
            DamageType deathAttribute = BossStatus != null ? BossStatus.CurrentAttribute : DamageType.None;
            _deathCutscene.Play(deathAttribute);
        }
        else
        {
            Debug.LogWarning($"{name} : 사망 컷신이 할당되지 않아 재생하지 않습니다.", this);
        }

        // TODO: 런 클리어 처리
        Debug.Log("보스 사망");
    }
}
