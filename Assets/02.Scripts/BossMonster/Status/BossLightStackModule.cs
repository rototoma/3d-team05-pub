using System;
using UnityEngine;

/// <summary>
/// 보스의 빛 스택을 관리한다. 일반 몬스터(Monster)와 같은 규칙을 따른다.
/// 빛 공격에 맞으면 쌓이고, 어둠 공격에 맞으면 모두 소모되며, 빛 공격을 일정 시간 받지 않으면 1씩 줄어든다.
/// 피격 처리는 BossStatus.TakeDamage가 이 컴포넌트를 호출해 수행하고,
/// 최대 스택·감소 시간은 BossStatus가 페이즈 데이터(BossBasicStatusSO)로 ApplySettings()를 호출해 넣어준다.
/// </summary>
public class BossLightStackModule : MonoBehaviour, ILightStackable
{
    [Header("Runtime Status")]
    [SerializeField] private int _lightStack;
    [SerializeField] private int _maxLightStack;
    [SerializeField] private float _declineTime;        // 빛 공격을 이 시간 동안 받지 않으면 감소 시작
    [SerializeField] private float _declineInterval;    // 감소 시작 후 1씩 줄어드는 간격
    [Tooltip("페이즈 전환 등으로 빛 스택이 쌓이거나 소모되지 않도록 잠겼는지")]
    [SerializeField] private bool _isLocked;

    private float _declineTimer;
    private float _declineIntervalTimer;

    /// <summary>
    /// 빛 스택 또는 최대 빛 스택이 바뀐 직후 현재 스택과 최대 스택과 함께 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(표식 VFX 등)에서 사용하기 위한 용도. 이 외에는 BossManager를 참조할 것.
    /// </summary>
    public event Action<int, int> OnLightStackChanged;

    /// <summary>
    /// 쌓인 빛 스택이 어둠 공격으로 소모(빛 폭발)됐을 때 소모한 스택 수와 함께 호출되는 읽기전용 이벤트. Boss 전용 컴포넌트(폭발 VFX 등)에서 사용하기 위한 용도.
    /// </summary>
    public event Action<int> OnLightBurst;

    public int LightStack => _lightStack;
    public int MaxLightStack => _maxLightStack;
    public bool IsLocked => _isLocked;

    private void Update()
    {
        DeclineLightStackByTimer();
    }

    /// <summary>
    /// 페이즈 데이터의 빛 스택 수치를 적용한다. BossStatus가 초기화와 페이즈 전환 때 호출한다.
    /// 최대치가 줄면 넘는 스택은 잘린다.
    /// </summary>
    public void ApplySettings(int maxLightStack, float declineTime, float declineInterval)
    {
        _declineTime = Mathf.Max(0f, declineTime);
        _declineInterval = Mathf.Max(0f, declineInterval);
        ChangeMaxLightStack(maxLightStack);
    }

    /// <summary>
    /// 빛 폭발 없이 스택을 0으로 비운다. BossStatus가 초기화와 사망 때 호출한다.
    /// </summary>
    public void ResetStack()
    {
        ResetTimer();

        // HUD 마커가 감소 연출 없이 바로 꺼지도록 스택을 비우기 전에 먼저 알린다
        if (BossManager.HasInstance)
        {
            BossManager.Instance.OnLightStackReset();
        }

        SetLightStack(0);
    }

    /// <summary>
    /// 잠긴 동안 빛 공격으로 스택이 쌓이지 않고, 어둠 공격으로 소모(빛 폭발)되지도 않는다.
    /// 초기화(ResetStack)와 시간 감소는 잠금과 무관하게 동작한다. BossPhaseControlModule이 페이즈 전환 포효 동안 잠근다.
    /// </summary>
    public void SetLocked(bool isLocked)
    {
        _isLocked = isLocked;
    }

    public void AddLightStack(int amount)
    {
        if (_isLocked) return;

        ResetTimer();
        SetLightStack(Mathf.Clamp(_lightStack + amount, 0, _maxLightStack));
    }

    public int ConsumeLightStack()
    {
        if (_isLocked) return 0;

        int consumed = _lightStack;

        ResetTimer();

        // HUD 마커가 감소 연출 대신 폭발 연출을 하도록 스택을 비우기 전에 먼저 알린다
        if (consumed > 0 && BossManager.HasInstance)
        {
            BossManager.Instance.OnLightBurst(consumed);
        }

        SetLightStack(0);

        if (consumed > 0)
        {
            OnLightBurst?.Invoke(consumed);
        }

        return consumed;
    }

    public void MinusLightStack(int amount)
    {
        SetLightStack(Mathf.Max(0, _lightStack - amount));
    }

    public void ChangeMaxLightStack(int maxLightStack)
    {
        _maxLightStack = Mathf.Max(0, maxLightStack);
        SetLightStack(Mathf.Min(_maxLightStack, _lightStack), forceNotify: true);
    }

    private void SetLightStack(int value, bool forceNotify = false)
    {
        if (_lightStack == value && !forceNotify) return;

        _lightStack = value;
        OnLightStackChanged?.Invoke(_lightStack, _maxLightStack);

        if (BossManager.HasInstance)
        {
            BossManager.Instance.OnLightStackChanged(_lightStack, _maxLightStack);
        }
    }

    private void DeclineLightStackByTimer()
    {
        if (_lightStack <= 0) return;

        _declineTimer += Time.deltaTime;
        if (_declineTimer < _declineTime) return;

        _declineIntervalTimer += Time.deltaTime;
        if (_declineIntervalTimer < _declineInterval) return;

        MinusLightStack(1);
        _declineIntervalTimer = 0f;
    }

    private void ResetTimer()
    {
        _declineTimer = 0f;
        _declineIntervalTimer = 0f;
    }
}
