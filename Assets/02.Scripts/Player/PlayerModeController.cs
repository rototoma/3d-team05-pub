using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shift로 빛 ↔ 어둠 모드를 전환한다. 전환 딜레이는 없다.
/// 모드가 바뀌면 ModeChanged 이벤트를 발생시키고, 공격·연출 등은 이 이벤트나 CurrentMode를 보고 동작을 바꾼다.
/// </summary>
public class PlayerModeController : MonoBehaviour
{
    [SerializeField] private PlayerMode _startMode = PlayerMode.Light;

    // 전환 효과음. 바뀌는 방향에 맞는 두 소리를 겹쳐 내고, 무기 교체 소리는 방향과 상관없이 함께 낸다.
    [Header("Sound")]
    [SerializeField] private string[] _toDarkSfxKeys = { "PlayerLightToDark", "PlayerLightToDarkDoubling" };
    [SerializeField] private string[] _toLightSfxKeys = { "PlayerDarkToLight", "PlayerDarkToLightDoubling" };
    [SerializeField] private string _changeWeaponSfxKey = "PlayerChangeWeapon";

    private InputAction _switchAction;
    private DarkUltimateAttack _darkUltimateAttack;
    private LightOrbitalBeam _lightOrbitalBeam;

    public PlayerMode CurrentMode { get; private set; }

    /// <summary>모드가 바뀐 직후 새 모드와 함께 호출된다.</summary>
    public event Action<PlayerMode> ModeChanged;

    private void Awake()
    {
        CurrentMode = _startMode;
        _darkUltimateAttack = GetComponent<DarkUltimateAttack>();
        _lightOrbitalBeam = GetComponent<LightOrbitalBeam>();
        _switchAction = new InputAction("SwitchMode", InputActionType.Button, "<Keyboard>/shift");
    }

    private void OnEnable()
    {
        _switchAction.Enable();
    }

    private void OnDisable()
    {
        _switchAction.Disable();
    }

    private void OnDestroy()
    {
        _switchAction.Dispose();
    }

    private void Update()
    {
        // 그림자 난무로 사라져 있는 동안에는 모드를 바꾸지 않는다.
        bool isVanished = _darkUltimateAttack != null && _darkUltimateAttack.IsActive;
        // 빛 Q(궤도 광선) 시전 동작 중에도 바꾸지 않는다. 바꾸면 시전이 끝나기 전에 어둠 공격이 나간다.
        bool isOrbitalCasting = _lightOrbitalBeam != null && _lightOrbitalBeam.IsCasting;
        // 증강을 고르는 동안에도 바꾸지 않는다.
        if (_switchAction.WasPressedThisFrame() && !isVanished && !isOrbitalCasting && !PlayerManager.IsInputBlocked)
        {
            SwitchMode();
            PlaySwitchSfx();
        }
    }

    // Shift로 직접 바꿀 때만 낸다. 씬을 넘어온 뒤 RestoreMode로 되돌릴 때는 소리를 내지 않는다.
    private void PlaySwitchSfx()
    {
        string[] keys = CurrentMode == PlayerMode.Dark ? _toDarkSfxKeys : _toLightSfxKeys;
        foreach (string key in keys)
        {
            if (!string.IsNullOrEmpty(key))
            {
                SoundManager.PlaySfx(key);
            }
        }

        if (!string.IsNullOrEmpty(_changeWeaponSfxKey))
        {
            SoundManager.PlaySfx(_changeWeaponSfxKey);
        }
    }

    /// <summary>
    /// 씬을 넘어온 뒤 모드를 되돌린다(PlayerRunSnapshot). 무기·HUD 등이 따라 바뀌도록 ModeChanged를 보낸다.
    /// 전환 증강(여명·황혼)이 발동하지 않도록 증강을 복원하기 전에 부른다.
    /// </summary>
    public void RestoreMode(PlayerMode mode)
    {
        if (CurrentMode == mode) return;

        SwitchMode();
    }

    public void SwitchMode()
    {
        CurrentMode = CurrentMode == PlayerMode.Light ? PlayerMode.Dark : PlayerMode.Light;
        ModeChanged?.Invoke(CurrentMode);

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnModeChanged(CurrentMode);
        }
    }
}