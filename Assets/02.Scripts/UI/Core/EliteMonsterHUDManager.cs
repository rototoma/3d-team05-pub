using UnityEngine;

/// <summary>
/// 엘리트 몬스터의 체력·빛 스택을 머리 위 체력바 대신 보스 체력바(NamedMonsterHUD)에 표시하는 창구.
/// Monster의 Use Named Monster HUD를 켠 몬스터가 스폰될 때 등록하고, 체력·빛 스택이 바뀔 때마다 이곳에 알린다.
/// HUD는 한 번에 한 마리만 표시한다. 여러 마리가 등록되면 마지막에 등록된 몬스터를 표시한다.
/// </summary>
public class EliteMonsterHUDManager : MonoBehaviourSingleton<EliteMonsterHUDManager>
{
    [Tooltip("엘리트 몬스터의 체력바·이름을 표시할 보스 HUD. 비워 두면 씬에서 찾는다")]
    [SerializeField] private NamedMonsterHUDController _hud;

    private Monster _current;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        if (_hud == null)
        {
            _hud = FindAnyObjectByType<NamedMonsterHUDController>(FindObjectsInactive.Include);
        }
    }

    /// <summary>몬스터가 스폰(초기화)될 때 호출한다. HUD를 띄우고 현재 상태로 연출 없이 맞춘다.</summary>
    public void Register(Monster monster)
    {
        if (_hud == null)
        {
            Debug.LogWarning($"{name} : NamedMonsterHUDController가 씬에 존재하지 않습니다!", this);
            return;
        }

        _current = monster;

        _hud.Show();
        _hud.SetBossName(monster.DisplayName);
        // 엘리트는 속성·그로기가 없으므로 속성 엠블럼과 그로기 게이지를 숨기고 그림자 배경은 중립으로 둔다
        _hud.SetEmblemVisible(false);
        _hud.SetGroggyVisible(false);
        _hud.ResetBossAttribute(DamageType.None);
        _hud.ResetHp(monster.CurrentHealth, monster.MaxHealth);
        _hud.InitializeLightStack(monster.LightStack, monster.MaxLightStack);
    }

    /// <summary>몬스터가 죽거나 비활성화(풀 반환·파괴)될 때 호출한다. 표시 중인 몬스터면 HUD를 내린다.</summary>
    public void Unregister(Monster monster)
    {
        if (_current != monster) return;

        _current = null;

        if (_hud != null)
        {
            _hud.Hide();
        }
    }

    /// <summary>체력이 바뀐 직후 호출한다. 줄어든 만큼 잔상이 남는다.</summary>
    public void OnHpChanged(Monster monster)
    {
        if (!IsShowing(monster)) return;

        _hud.SetHp(monster.CurrentHealth, monster.MaxHealth);
    }

    /// <summary>빛 스택 또는 최대 빛 스택이 바뀐 직후 호출한다.</summary>
    public void OnLightStackChanged(Monster monster)
    {
        if (!IsShowing(monster)) return;

        _hud.SetLightStack(monster.LightStack, monster.MaxLightStack);
    }

    /// <summary>빛 폭발로 스택을 비우기 직전에 호출한다. 마커가 감소 연출 대신 폭발 연출을 한다.</summary>
    public void OnLightBurst(Monster monster)
    {
        if (!IsShowing(monster)) return;

        _hud.PlayLightBurst();
    }

    private bool IsShowing(Monster monster)
    {
        return _hud != null && _current != null && _current == monster;
    }
}
