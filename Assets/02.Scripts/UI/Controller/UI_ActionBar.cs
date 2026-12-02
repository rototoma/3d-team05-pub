using UnityEngine;
using UnityEngine.InputSystem;

// 화면 오른쪽 아래 스킬 슬롯 줄.
// - 모드(빛/어둠)에 따라 M1·M2·Q 아이콘을 바꾼다.
// - Q: 빛·어둠 궁극기 쿨타임을 따로 센다. 숨겨진 모드의 쿨타임도 계속 흐르고, 슬롯에는 현재 모드의 것만 보여 준다.
// - M2: 빛 광선은 지금은 쿨타임 없는 채널링이지만, 쿨타임이 생길 경우를 대비해 쿨타임을 받으면 Q처럼 표시한다.
//   어둠 돌진은 충전 대신 어둠 마나를 쓰므로 충전 칸·쿨타임을 표시하지 않는다.
// - Space: 회피도 충전식이라 같은 방식으로 표시한다. 모드와 상관없다.
//
// 값은 플레이어가 모드를 바꾸거나 스킬을 쓴 순간 UIManager를 거쳐 한 번 들어온다.
// 남은 시간과 충전 진행은 여기서 직접 센다.
//
// 연출(UI_SkillSlotFX, UI_ActionBarFX)은 여기서 순간을 골라 부른다.
// - 준비 완료/충전 칸 차기/충전 칸 깨지기/모드 전환/궁극기 대기 빛
// - 키를 누른 순간: 쓸 수 있으면 눌림, 쿨타임 중이거나 충전이 0이면 흔들림. 키는 플레이어와 같은 것을 직접 읽는다.
public class UI_ActionBar : MonoBehaviour
{
    [SerializeField] private UI_ChargeSkillSlot _firstSlot;     // M1
    [SerializeField] private UI_ChargeSkillSlot _secondarySlot; // M2
    [SerializeField] private UI_SkillSlot _skillQSlot;          // Q
    [SerializeField] private UI_ChargeSkillSlot _dodgeSlot;     // Space

    [Header("모드별 아이콘")]
    [SerializeField] private Sprite _firstLightIcon;
    [SerializeField] private Sprite _firstDarkIcon;
    [SerializeField] private Sprite _secondaryLightIcon;
    [SerializeField] private Sprite _secondaryDarkIcon;
    [SerializeField] private Sprite _skillQLightIcon;
    [SerializeField] private Sprite _skillQDarkIcon;

    // 스킬을 한 번도 쓰기 전에 보여 줄 칸 수. 첫 사용 때부터는 플레이어가 넘겨 준 값을 쓴다.
    [Header("시작 표시")]
    [SerializeField] private int _dodgeStartMaxCharges = 2;

    [Header("연출")]
    [SerializeField] private UI_ActionBarFX _fx;
    [Tooltip("모드 전환 때 슬롯마다 아이콘을 뒤집는 시작 간격(초). M1 → M2 → Q → Space 순서로 물결친다")]
    [SerializeField] private float _modeSwitchStagger = 0.05f;

    [Header("입력 (플레이어와 같은 키, 눌림/사용 불가 연출용)")]
    [SerializeField] private string _firstBinding = "<Mouse>/leftButton";
    [SerializeField] private string _secondaryBinding = "<Mouse>/rightButton";
    [SerializeField] private string _skillQBinding = "<Keyboard>/q";
    [SerializeField] private string _dodgeBinding = "<Keyboard>/space";

    [Header("테스트 (컴포넌트 메뉴 ⋮ > Test/...)")]
    [SerializeField] private float _testLightBeamCooldown = 3f;
    [SerializeField] private float _testLightUltimateCooldown = 8f;
    [SerializeField] private float _testDarkUltimateCooldown = 8f;
    [SerializeField] private float _testDodgeRechargeTime = 1.2f;

    // 값 타입이므로 readonly로 두지 않는다. (readonly면 메서드 호출이 복사본에 적용된다)
    private CooldownTimer _lightBeamTimer;
    private CooldownTimer _lightUltimateTimer;
    private CooldownTimer _darkUltimateTimer;
    private ChargeState _dodge;

    private PlayerMode _mode = PlayerMode.Light;
    private bool _isModeApplied;
    private bool _animateReady = true;

    private InputAction _firstAction;
    private InputAction _secondaryAction;
    private InputAction _skillQAction;
    private InputAction _dodgeAction;

    // 스킬을 쓴 프레임. 플레이어가 같은 프레임에 먼저 써서 쿨타임/충전이 바뀌었어도 사용 불가로 보지 않기 위해 기억한다.
    private int _secondaryUsedFrame = -1;
    private int _skillQUsedFrame = -1;
    private int _dodgeUsedFrame = -1;

    // 어둠 돌진은 마나만 있으면 쓸 수 있어 액션바에서는 항상 사용 가능으로 본다.
    private bool IsSecondaryReady => _mode == PlayerMode.Dark || !_lightBeamTimer.IsRunning;
    private bool IsSkillQReady => !(_mode == PlayerMode.Light ? _lightUltimateTimer : _darkUltimateTimer).IsRunning;
    private bool IsDodgeReady => _dodge.Charges > 0;

    private void Awake()
    {
        if (_fx == null) _fx = GetComponent<UI_ActionBarFX>();

        _firstAction = CreateAction("UI_First", _firstBinding);
        _secondaryAction = CreateAction("UI_Secondary", _secondaryBinding);
        _skillQAction = CreateAction("UI_SkillQ", _skillQBinding);
        _dodgeAction = CreateAction("UI_Dodge", _dodgeBinding);
    }

    private void OnEnable()
    {
        _firstAction?.Enable();
        _secondaryAction?.Enable();
        _skillQAction?.Enable();
        _dodgeAction?.Enable();
    }

    private void OnDisable()
    {
        _firstAction?.Disable();
        _secondaryAction?.Disable();
        _skillQAction?.Disable();
        _dodgeAction?.Disable();
    }

    private void OnDestroy()
    {
        _firstAction?.Dispose();
        _secondaryAction?.Dispose();
        _skillQAction?.Dispose();
        _dodgeAction?.Dispose();
    }

    private void Start()
    {
        _dodge.Reset(_dodgeStartMaxCharges);

        ApplyMode(_mode, false);
    }

    private void Update()
    {
        // 모드와 상관없이 모든 타이머를 흘린다.
        float deltaTime = Time.deltaTime;
        _lightBeamTimer.Tick(deltaTime);
        _lightUltimateTimer.Tick(deltaTime);
        _darkUltimateTimer.Tick(deltaTime);

        if (_dodge.Tick(deltaTime)) PlayChargeFilled(_dodgeSlot, _dodge.Charges - 1);

        HandleInput();
        Refresh();
    }

    /// 모드를 바꾼 순간.
    public void SetMode(PlayerMode mode)
    {
        ApplyMode(mode, _isModeApplied && mode != _mode);
    }

    /// 궁극기(Q)를 쓴 순간. mode는 쓴 궁극기의 모드, cooldown은 이번 쿨타임(초).
    public void OnUltimateUsed(PlayerMode mode, float cooldown)
    {
        if (mode == PlayerMode.Light)
        {
            _lightUltimateTimer.Start(cooldown);
        }
        else
        {
            _darkUltimateTimer.Start(cooldown);
        }

        _skillQUsedFrame = Time.frameCount;
        if (mode == _mode) PlayPress(_skillQSlot);
        Refresh();
    }

    /// 돌고 있는 궁극기(Q) 쿨타임을 seconds만큼 줄인다(증강 "폭풍 난무"). 전체 시간(Duration)은 그대로 둔다.
    public void ReduceUltimateCooldown(PlayerMode mode, float seconds)
    {
        if (mode == PlayerMode.Light)
        {
            _lightUltimateTimer.Reduce(seconds);
        }
        else
        {
            _darkUltimateTimer.Reduce(seconds);
        }

        Refresh();
    }

    /// 빛 광선(M2)을 쓴 순간. cooldown은 이번 쿨타임(초). 쿨타임이 없으면 부르지 않아도 된다.
    public void OnLightBeamUsed(float cooldown)
    {
        _lightBeamTimer.Start(cooldown);

        _secondaryUsedFrame = Time.frameCount;
        if (_mode == PlayerMode.Light) PlayPress(_secondarySlot);
        Refresh();
    }

    /// 회피(Space)를 쓴 순간. charges는 쓰고 남은 충전 횟수, rechargeTime은 한 칸 충전 시간(초).
    public void OnDodgeUsed(int charges, int maxCharges, float rechargeTime)
    {
        int previous = _dodge.Charges;
        _dodge.OnUsed(charges, maxCharges, rechargeTime);

        _dodgeUsedFrame = Time.frameCount;
        PlayPress(_dodgeSlot);
        PlayChargesBroken(_dodgeSlot, charges, previous);

        Refresh();
    }

    private void ApplyMode(PlayerMode mode, bool animate)
    {
        _mode = mode;
        _isModeApplied = true;
        bool isLight = mode == PlayerMode.Light;

        ApplyModeToSlot(_firstSlot, isLight ? _firstLightIcon : _firstDarkIcon, isLight, animate, 0f);
        ApplyModeToSlot(_secondarySlot, isLight ? _secondaryLightIcon : _secondaryDarkIcon, isLight, animate, _modeSwitchStagger);
        ApplyModeToSlot(_skillQSlot, isLight ? _skillQLightIcon : _skillQDarkIcon, isLight, animate, _modeSwitchStagger * 2f);
        ApplyModeToSlot(_dodgeSlot, null, isLight, animate, _modeSwitchStagger * 3f); // 회피는 아이콘이 같아 색만 바꾼다

        if (_fx != null) _fx.PlayModeSwitch(isLight, animate);

        // 모드가 바뀌며 보이는 쿨타임이 달라져도 준비 완료 연출은 내지 않는다.
        _animateReady = false;
        Refresh();
        _animateReady = true;
    }

    private static void ApplyModeToSlot(UI_SkillSlot slot, Sprite icon, bool isLight, bool animate, float delay)
    {
        if (slot == null) return;

        if (slot.FX == null)
        {
            slot.SetIcon(icon);
            return;
        }

        System.Action swapIcon = icon != null ? () => slot.SetIcon(icon) : null;
        slot.FX.SetMode(isLight, swapIcon, delay, animate);
    }

    private void HandleInput()
    {
        // 증강 선택 등으로 게임이 멈춘 동안이나 컷씬 등으로 입력이 막힌 동안에는 스킬을 쓸 수 없으므로 반응하지 않는다.
        if (Time.timeScale <= 0f || PlayerManager.IsInputBlocked) return;

        int frame = Time.frameCount;
        if (WasPressed(_firstAction)) PlayPress(_firstSlot);
        if (WasPressed(_secondaryAction)) PressOrDeny(_secondarySlot, IsSecondaryReady || _secondaryUsedFrame == frame);
        if (WasPressed(_skillQAction)) PressOrDeny(_skillQSlot, IsSkillQReady || _skillQUsedFrame == frame);
        if (WasPressed(_dodgeAction)) PressOrDeny(_dodgeSlot, IsDodgeReady || _dodgeUsedFrame == frame);
    }

    private void Refresh()
    {
        RefreshSecondary();
        RefreshSkillQ();
        RefreshDodge();
        RefreshReady();
    }

    private void RefreshSecondary()
    {
        if (_secondarySlot == null) return;

        // M2는 빛·어둠 모두 충전식이 아니다. 빛 광선은 쿨타임이 돌고 있지 않으면 ShowCooldown이 표시를 숨기고,
        // 어둠 돌진은 마나를 쓰므로 쿨타임도 표시하지 않는다.
        _secondarySlot.HideCharges();
        if (_mode == PlayerMode.Light)
        {
            _secondarySlot.ShowCooldown(_lightBeamTimer.Remaining, _lightBeamTimer.Duration);
        }
        else
        {
            _secondarySlot.HideCooldown();
        }
    }

    private void RefreshSkillQ()
    {
        if (_skillQSlot == null) return;

        CooldownTimer timer = _mode == PlayerMode.Light ? _lightUltimateTimer : _darkUltimateTimer;
        _skillQSlot.ShowCooldown(timer.Remaining, timer.Duration);
    }

    private void RefreshDodge()
    {
        if (_dodgeSlot == null) return;

        _dodgeSlot.ShowCharges(_dodge.Charges, _dodge.MaxCharges, _dodge.Recharge.Remaining, _dodge.Recharge.Duration);
    }

    // 쓸 수 있는지에 따라 테두리를 켜고 끈다. 쓸 수 없다가 쓸 수 있게 된 순간 준비 완료 연출이 나온다.
    private void RefreshReady()
    {
        SetReady(_firstSlot, true); // 기본 공격은 쿨타임이 없다
        SetReady(_secondarySlot, IsSecondaryReady);
        SetReady(_dodgeSlot, IsDodgeReady);

        bool skillQReady = IsSkillQReady;
        SetReady(_skillQSlot, skillQReady);
        if (_skillQSlot != null && _skillQSlot.FX != null) _skillQSlot.FX.SetIdleGlow(skillQReady);
    }

    private void SetReady(UI_SkillSlot slot, bool ready)
    {
        if (slot != null && slot.FX != null) slot.FX.SetReady(ready, _animateReady);
    }

    private static void PressOrDeny(UI_SkillSlot slot, bool usable)
    {
        if (usable)
        {
            PlayPress(slot);
        }
        else if (slot != null && slot.FX != null)
        {
            slot.FX.PlayDenied();
        }
    }

    private static void PlayPress(UI_SkillSlot slot)
    {
        if (slot != null && slot.FX != null) slot.FX.PlayPress();
    }

    private static void PlayChargeFilled(UI_SkillSlot slot, int index)
    {
        if (slot != null && slot.FX != null) slot.FX.PlayChargeFilled(index);
    }

    // previous칸에서 charges칸으로 줄었으면 비게 된 칸들을 깨뜨린다.
    private static void PlayChargesBroken(UI_SkillSlot slot, int charges, int previous)
    {
        if (slot == null || slot.FX == null) return;

        for (int i = Mathf.Max(charges, 0); i < previous; i++)
        {
            slot.FX.PlayChargeBroken(i);
        }
    }

    private static InputAction CreateAction(string name, string binding)
    {
        return string.IsNullOrEmpty(binding) ? null : new InputAction(name, InputActionType.Button, binding);
    }

    private static bool WasPressed(InputAction action)
    {
        return action != null && action.WasPressedThisFrame();
    }

    // 남은 시간을 세는 타이머 하나. 화면에 보이지 않아도 계속 흐른다.
    private struct CooldownTimer
    {
        public float Remaining { get; private set; }
        public float Duration { get; private set; }
        public bool IsRunning => Remaining > 0f;

        public void Start(float duration)
        {
            Duration = duration;
            Remaining = duration;
        }

        public void Stop()
        {
            Remaining = 0f;
        }

        /// 남은 시간을 seconds만큼 줄인다. 0 아래로는 내려가지 않는다.
        public void Reduce(float seconds)
        {
            Remaining = Mathf.Max(Remaining - seconds, 0f);
        }

        /// 시간을 흘린다. 이번 호출에서 막 끝났으면 true.
        public bool Tick(float deltaTime)
        {
            if (Remaining <= 0f) return false;

            Remaining = Mathf.Max(Remaining - deltaTime, 0f);
            return Remaining <= 0f;
        }
    }

    // 충전식 스킬 하나의 상태. 플레이어 쪽과 같이 한 번에 한 칸씩 충전한다.
    private struct ChargeState
    {
        public int Charges;
        public int MaxCharges;
        public float RechargeTime;
        public CooldownTimer Recharge;

        public void Reset(int maxCharges)
        {
            Charges = maxCharges;
            MaxCharges = maxCharges;
            Recharge.Stop();
        }

        /// 스킬을 쓴 직후. 충전이 돌고 있지 않았으면 새로 시작하고, 돌고 있었으면 그대로 이어 간다.
        public void OnUsed(int charges, int maxCharges, float rechargeTime)
        {
            Charges = charges;
            MaxCharges = maxCharges;
            RechargeTime = rechargeTime;

            if (Charges < MaxCharges && !Recharge.IsRunning) Recharge.Start(RechargeTime);
        }

        /// 시간을 흘린다. 한 칸이 차면 횟수를 올리고, 덜 찼으면 다음 칸 충전을 이어서 시작한다. 한 칸이 찼으면 true.
        public bool Tick(float deltaTime)
        {
            if (!Recharge.Tick(deltaTime)) return false;

            Charges = Mathf.Min(Charges + 1, MaxCharges);
            if (Charges < MaxCharges) Recharge.Start(RechargeTime);
            return true;
        }
    }

    // 플레이어 연결 없이 표시를 확인하기 위한 테스트. Play 중 Inspector의 컴포넌트 메뉴(⋮)에서 실행한다.
    [ContextMenu("Test/Toggle Mode")]
    private void TestToggleMode()
    {
        if (!IsPlayingForTest()) return;

        PlayerMode next = _mode == PlayerMode.Light ? PlayerMode.Dark : PlayerMode.Light;

        // 실제 모드 전환처럼 UIManager를 거쳐 체력 HUD(모드 아이콘 등)도 함께 바꾼다. UIManager가 없는 씬에서는 액션바만 바꾼다.
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnPlayerModeChanged(next);
        }
        else
        {
            SetMode(next);
        }
    }

    [ContextMenu("Test/Use M1")]
    private void TestUseFirst()
    {
        if (!IsPlayingForTest()) return;

        PlayPress(_firstSlot);
    }

    // 쿨타임 중에 다시 실행하면 사용 불가 연출을 낸다.
    [ContextMenu("Test/Use Q (Current Mode)")]
    private void TestUseSkillQ()
    {
        if (!IsPlayingForTest()) return;

        if (!IsSkillQReady)
        {
            PressOrDeny(_skillQSlot, false);
            return;
        }

        float cooldown = _mode == PlayerMode.Light ? _testLightUltimateCooldown : _testDarkUltimateCooldown;
        OnUltimateUsed(_mode, cooldown);
    }

    [ContextMenu("Test/Use Light Beam")]
    private void TestUseLightBeam()
    {
        if (!IsPlayingForTest()) return;

        if (_lightBeamTimer.IsRunning)
        {
            if (_mode == PlayerMode.Light) PressOrDeny(_secondarySlot, false);
            return;
        }

        OnLightBeamUsed(_testLightBeamCooldown);
    }

    [ContextMenu("Test/Use Dodge")]
    private void TestUseDodge()
    {
        if (!IsPlayingForTest()) return;

        if (_dodge.Charges <= 0)
        {
            PressOrDeny(_dodgeSlot, false);
            return;
        }

        OnDodgeUsed(_dodge.Charges - 1, _dodge.MaxCharges, _testDodgeRechargeTime);
    }

    private bool IsPlayingForTest()
    {
        if (Application.isPlaying) return true;

        Debug.LogWarning($"[{nameof(UI_ActionBar)}] Play 모드에서만 테스트할 수 있습니다.", this);
        return false;
    }
}
