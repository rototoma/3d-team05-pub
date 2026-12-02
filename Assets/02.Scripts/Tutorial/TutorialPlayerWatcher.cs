using System;
using UnityEngine;

/// <summary>
/// 튜토리얼이 "그 스킬을 써 봤는지", "기본 공격으로 마나를 얼마나 채웠는지"를 알 수 있도록 플레이어 상태를 매 프레임 살핀다.
/// 플레이어 코드는 건드리지 않고, 각 스킬 컴포넌트가 이미 공개한 상태(IsDodging·IsChanneling·IsDashing·IsActive)와
/// PlayerStatus의 마나 값만 읽는다. 상태가 꺼짐 → 켜짐으로 바뀐 프레임을 스킬을 쓴 순간으로 본다.
/// 빛 기본 공격(좌클릭)은 켜짐 상태가 없으므로, 쏠 때마다 부르는 LightBasicAttack.TargetSelected를 받아 한 번 쓴 것으로 센다.
///
/// 기본 공격 마나 판정: 기본 공격은 휘두를(쏠) 때마다 반대 모드 마나를 채운다(빛 → 어둠, 어둠 → 빛).
/// 그래서 반대 모드 마나가 이번 프레임에 늘어난 양에서 자연 회복분을 빼고, 1 이상 남으면 기본 공격으로 채운 것으로 센다.
/// 우클릭(광선·돌진)도 반대 모드 마나를 채우므로 우클릭이 진행 중인 프레임과 모드가 바뀐 프레임은 세지 않는다.
/// </summary>
public class TutorialPlayerWatcher
{
    // 자연 회복은 한 프레임에 0.1도 안 되고 기본 공격은 한 번에 5~6씩 채우므로, 그 사이 값을 문턱으로 둔다.
    private const float BasicManaGainThreshold = 1f;

    private readonly PlayerStatus _status;
    private readonly PlayerModeController _modeController;
    private readonly PlayerDodge _dodge;
    private readonly LightBasicAttack _lightBasic;
    private readonly LightStrongAttack _lightStrong;
    private readonly DarkStrongAttack _darkStrong;
    private readonly LightOrbitalBeam _lightUltimate;
    private readonly DarkUltimateAttack _darkUltimate;

    private bool _wasDodging;
    private bool _wasChanneling;
    private bool _wasDashing;
    private bool _wasLightUltimateActive;
    private bool _wasDarkUltimateActive;
    private PlayerMode _previousMode;
    private float _previousLightMana;
    private float _previousDarkMana;
    private bool _hasSample;

    /// <summary>스킬을 쓰기 시작한 프레임에 그 스킬 종류와 함께 호출된다. (LightBasic, Dodge, LightStrong, DarkStrong, LightUltimate, DarkUltimate)</summary>
    public event Action<PlayerSkillType> SkillUsed;

    /// <summary>기본 공격으로 반대 모드 마나가 찬 프레임에 (기본 공격 종류, 찬 모드, 찬 양) 과 함께 호출된다.</summary>
    public event Action<PlayerSkillType, PlayerMode, float> BasicManaGained;

    public TutorialPlayerWatcher(Transform player)
    {
        _status = player.GetComponent<PlayerStatus>();
        _modeController = player.GetComponent<PlayerModeController>();
        _dodge = player.GetComponent<PlayerDodge>();
        _lightBasic = player.GetComponent<LightBasicAttack>();
        _lightStrong = player.GetComponent<LightStrongAttack>();
        _darkStrong = player.GetComponent<DarkStrongAttack>();
        _lightUltimate = player.GetComponent<LightOrbitalBeam>();
        _darkUltimate = player.GetComponent<DarkUltimateAttack>();

        if (_lightBasic != null)
        {
            _lightBasic.TargetSelected += HandleLightBasicFired;
        }
    }

    /// <summary>플레이어 컴포넌트에 걸어 둔 구독을 푼다. 튜토리얼이 끝나거나 사라질 때 부른다.</summary>
    public void Dispose()
    {
        if (_lightBasic != null)
        {
            _lightBasic.TargetSelected -= HandleLightBasicFired;
        }
    }

    // 빛 기본 공격은 클릭(연사 중에는 한 발)마다 대상을 고른 직후 이 이벤트를 부른다. 맞혔는지와 관계없이 쏜 횟수를 센다.
    private void HandleLightBasicFired(Collider target)
    {
        SkillUsed?.Invoke(PlayerSkillType.LightBasic);
    }

    /// <summary>
    /// 마나 기준값을 지금 값으로 다시 잡는다. 튜토리얼이 마나를 직접 비운 직후처럼
    /// 기본 공격이 아닌 이유로 마나가 바뀐 뒤에 불러, 그 변화를 기본 공격으로 세지 않게 한다.
    /// </summary>
    public void ResetManaSample()
    {
        _hasSample = false;
    }

    /// <summary>매 프레임 한 번 부른다.</summary>
    public void Tick()
    {
        // 광선·돌진이 이번 프레임에 끝났어도 마지막 충전이 들어올 수 있으므로, 지난 프레임에 진행 중이었으면 우클릭 충전으로 본다.
        bool isLightStrongActive = _wasChanneling || (_lightStrong != null && _lightStrong.IsActive);
        bool isDarkStrongActive = _wasDashing || (_darkStrong != null && _darkStrong.IsDashing);

        CheckSkillStarted(_dodge != null && _dodge.IsDodging, ref _wasDodging, PlayerSkillType.Dodge);
        CheckSkillStarted(_lightStrong != null && _lightStrong.IsChanneling, ref _wasChanneling, PlayerSkillType.LightStrong);
        CheckSkillStarted(_darkStrong != null && _darkStrong.IsDashing, ref _wasDashing, PlayerSkillType.DarkStrong);
        // 궤도 광선은 시전 동작(IsCasting)이 끝난 뒤에야 IsActive가 켜지므로 둘 중 먼저 켜지는 쪽을 시작으로 본다.
        CheckSkillStarted(_lightUltimate != null && (_lightUltimate.IsCasting || _lightUltimate.IsActive), ref _wasLightUltimateActive, PlayerSkillType.LightUltimate);
        CheckSkillStarted(_darkUltimate != null && _darkUltimate.IsActive, ref _wasDarkUltimateActive, PlayerSkillType.DarkUltimate);

        CheckBasicManaGain(isLightStrongActive, isDarkStrongActive);
    }

    private void CheckSkillStarted(bool isActive, ref bool wasActive, PlayerSkillType skillType)
    {
        if (isActive && !wasActive)
        {
            SkillUsed?.Invoke(skillType);
        }

        wasActive = isActive;
    }

    private void CheckBasicManaGain(bool isLightStrongActive, bool isDarkStrongActive)
    {
        if (_status == null || _modeController == null) return;

        PlayerMode mode = _modeController.CurrentMode;
        float lightMana = _status.GetMana(PlayerMode.Light);
        float darkMana = _status.GetMana(PlayerMode.Dark);

        if (_hasSample && mode == _previousMode)
        {
            // 자연 회복은 두 마나에 모두 같은 양이 들어오므로 이번 프레임의 회복분을 빼고 본다.
            float regen = _status.BasicStatus != null ? _status.BasicStatus.ManaRegenPerSecond * Time.deltaTime : 0f;

            if (mode == PlayerMode.Light && !isLightStrongActive)
            {
                ReportGain(PlayerSkillType.LightBasic, PlayerMode.Dark, darkMana - _previousDarkMana - regen);
            }
            else if (mode == PlayerMode.Dark && !isDarkStrongActive)
            {
                ReportGain(PlayerSkillType.DarkBasic, PlayerMode.Light, lightMana - _previousLightMana - regen);
            }
        }

        _previousMode = mode;
        _previousLightMana = lightMana;
        _previousDarkMana = darkMana;
        _hasSample = true;
    }

    private void ReportGain(PlayerSkillType skillType, PlayerMode mode, float gain)
    {
        if (gain < BasicManaGainThreshold) return;

        // 회복분을 빼며 생긴 소수 오차가 쌓이지 않도록 정수로 맞춘다(기본 공격 충전량은 정수다).
        BasicManaGained?.Invoke(skillType, mode, Mathf.Round(gain));
    }
}
