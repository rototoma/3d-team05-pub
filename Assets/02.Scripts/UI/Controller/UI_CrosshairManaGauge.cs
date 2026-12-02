using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 조준점 좌우의 빛·어둠 마나 게이지. 왼쪽 금색 호가 빛 마나, 오른쪽 보라 호가 어둠 마나이며 아래에서 위로 찬다.
// 숫자는 표시하지 않는다. 호와 눈금은 Awake에서 이 오브젝트 아래에 만든다(UI_ArcGraphic).
//
// 값은 두 가지 방법으로 받는다.
//  1) _autoBindPlayer가 켜져 있으면 PlayerManager.Player의 PlayerStatus·PlayerModeController·증강을 매 프레임 읽는다.
//     게임 로직을 고치지 않고 마나·모드·삼격봉인 보유·비용을 따라간다.
//  2) 플레이어가 없는 씬(UI 테스트 씬)이나 UIManager를 거쳐 넣을 때는 SetMana·SetMode·SetTripleSeal·SetCosts를 부른다.
// 마나 부족으로 공격이 나가지 않은 순간은 플레이어 쪽에 알림이 없으므로 PlayAttackFailed를 불러야 보인다.
public class UI_CrosshairManaGauge : MonoBehaviour
{
    private const int GaugeCount = 2;
    private const float GaugeShakeFrequency = 28f;

    [Header("참조")]
    [Tooltip("가운데 십자선. 마나 부족 때 흔들리고, 게이지와 함께 숨긴다")]
    [SerializeField] private RectTransform _crosshair;
    [Tooltip("이 오브젝트 중 하나라도 켜져 있으면 게이지와 십자선을 숨긴다(증강 선택·결과 화면 등)")]
    [SerializeField] private GameObject[] _hideWhileActive;
    [Tooltip("Time.timeScale이 0이면(증강 선택·일시정지·사망 후 결과 화면) 게이지와 십자선을 숨긴다")]
    [SerializeField] private bool _hideWhenTimeStopped = true;
    [Tooltip("켜면 PlayerManager의 플레이어에서 마나·모드·삼격봉인을 직접 읽는다. 끄면 Set 메서드로 넣은 값만 쓴다")]
    [SerializeField] private bool _autoBindPlayer = true;

    [Header("모양 (1920×1080 기준 px, 제안)")]
    [Tooltip("조준점 중심에서 호 중심선까지의 반지름 [44]")]
    [SerializeField] private float _radius = 44f;
    [Tooltip("호 두께 [4]")]
    [SerializeField] private float _thickness = 4f;
    [Tooltip("호 하나의 각도(°) [110]")]
    [SerializeField, Range(10f, 170f)] private float _arcAngle = 110f;
    [Tooltip("가장자리를 부드럽게 흐리는 폭")]
    [SerializeField] private float _feather = 1f;
    [Tooltip("현재 모드 게이지의 발광 폭(호 바깥으로 퍼지는 px)")]
    [SerializeField] private float _glowWidth = 3f;
    [Tooltip("현재 모드 게이지의 발광 세기")]
    [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.3f;

    [Header("색")]
    [SerializeField] private Color _lightColor = new Color(0.98f, 0.78f, 0.35f, 1f);
    [SerializeField] private Color _darkColor = new Color(0.68f, 0.47f, 1f, 1f);
    [Tooltip("빈 부분(어두운 트랙)")]
    [SerializeField] private Color _trackColor = new Color(0.16f, 0.16f, 0.15f, 0.85f);
    [Tooltip("쓴 양 잔상")]
    [SerializeField] private Color _spentColor = new Color(1f, 1f, 1f, 0.95f);
    [Tooltip("남은 양 1회분 이하일 때 깜빡이는 게이지 끝")]
    [SerializeField] private Color _lowTipColor = Color.white;
    [Tooltip("광선 시작·돌진 비용 눈금")]
    [SerializeField] private Color _tickColor = new Color(0.93f, 0.89f, 0.76f, 1f);
    [Tooltip("삼격봉인 기본공격 비용 보조 눈금")]
    [SerializeField] private Color _sealTickColor = new Color(0.8f, 0.68f, 1f, 1f);
    [Tooltip("마나 부족 공격 실패")]
    [SerializeField] private Color _failColor = new Color(1f, 0.25f, 0.25f, 1f);
    [Tooltip("회복 예고 구간 색을 속성 색에서 흰색 쪽으로 얼마나 옅게 할지 [0.55]")]
    [SerializeField, Range(0f, 1f)] private float _gainLighten = 0.55f;
    [Tooltip("회복 예고 구간 불투명도 [0.7]")]
    [SerializeField, Range(0f, 1f)] private float _gainAlpha = 0.7f;

    [Header("십자선 색")]
    [Tooltip("켜면 십자선 색을 현재 모드 색으로 바꾼다. 끄면 원래 색을 쓴다")]
    [SerializeField] private bool _tintCrosshairByMode = true;
    [SerializeField] private Color _lightCrosshairColor = new Color(0.98f, 0.78f, 0.35f, 1f);
    [SerializeField] private Color _darkCrosshairColor = new Color(0.72f, 0.52f, 1f, 1f);

    [Header("시간 (초, 제안)")]
    [Tooltip("쓴 양 잔상이 남는 시간 [0.15]")]
    [SerializeField] private float _spentDuration = 0.15f;
    [Tooltip("모드를 바꿀 때 두 게이지 밝기가 서로 바뀌는 시간 [0.15]")]
    [SerializeField] private float _modeFadeDuration = 0.15f;
    [Tooltip("마나 부족 때 게이지가 빨갛게 깜빡이는 시간 [0.3]")]
    [SerializeField] private float _failDuration = 0.3f;
    [Tooltip("남은 양 1회분 이하일 때 게이지 끝이 깜빡이는 횟수(초당)")]
    [SerializeField] private float _lowBlinkRate = 3f;
    [Tooltip("마나를 얻었을 때 옅은 회복 구간만 먼저 보여 주는 시간 [0.25]")]
    [SerializeField] private float _gainHoldDuration = 0.25f;
    [Tooltip("회복 구간이 보인 뒤 게이지가 그 끝까지 차오르는 시간 [0.3]")]
    [SerializeField] private float _gainFillDuration = 0.3f;
    [Tooltip("한 번에 이 값 이상 늘어날 때만 회복 구간을 보여 준다. 초당 자연 회복처럼 조금씩 오르는 값은 바로 채운다 [1]")]
    [SerializeField] private float _gainMinAmount = 1f;

    [Header("현재 모드 표시")]
    [Tooltip("다른 모드 게이지의 불투명도 [60%]")]
    [SerializeField, Range(0f, 1f)] private float _inactiveAlpha = 0.6f;

    [Header("눈금")]
    [SerializeField] private float _tickLength = 11f;
    [SerializeField] private float _tickWidth = 2f;
    [SerializeField] private float _sealTickLength = 7f;
    [SerializeField] private float _sealTickWidth = 1.5f;
    [Tooltip("남은 양 경고 때 흰색으로 깜빡이는 게이지 끝 길이(px)")]
    [SerializeField] private float _lowTipLength = 7f;

    [Header("비용 (제안). 플레이어가 있으면 PlayerBasicStatusSO·증강 값을 쓰고, 그 값이 0이면 아래 값을 쓴다")]
    [Tooltip("빛 호 눈금: 광선 시작 고정 비용 [10]. 이 값 이하에서 빛 게이지 끝이 깜빡인다")]
    [SerializeField] private float _lightBeamCost = 10f;
    [Tooltip("어둠 호 눈금: 돌진 1회 비용 [15]. 삼격봉인이 없으면 이 값 이하에서 어둠 게이지 끝이 깜빡인다")]
    [SerializeField] private float _darkDashCost = 15f;
    [Tooltip("어둠 호 보조 눈금: 삼격봉인 기본공격 최소 비용 [7]. 삼격봉인 보유 시 이 값 이하에서 깜빡인다")]
    [SerializeField] private float _sealBasicCost = 7f;
    [Tooltip("플레이어가 있을 때 비용을 PlayerBasicStatusSO·증강에서 읽는다")]
    [SerializeField] private bool _useCostsFromPlayer = true;

    [Header("마나 부족 피드백")]
    [Tooltip("십자선이 흔들리는 최대 폭(px)")]
    [SerializeField] private float _failShake = 3f;
    [Tooltip("마나가 부족할 때 해당 속성 마나 HUD가 흔들리는 최대 폭(px)")]
    [SerializeField] private float _gaugeShake = 2f;
    [Tooltip("짧은 \"칙\" 효과음 키(SoundLibrarySO). 비어 있으면 재생하지 않는다")]
    [SerializeField] private string _failSfxKey = "";

    private readonly UI_Gauge[] _gauges = new UI_Gauge[GaugeCount];
    private CanvasGroup _rootGroup;
    private CanvasGroup _crosshairGroup;
    private Graphic _crosshairGraphic;
    private Color _crosshairBaseColor = Color.white;
    private Vector2 _crosshairBasePosition;

    private PlayerMode _mode = PlayerMode.Light;
    // 0이면 빛 게이지가, 1이면 어둠 게이지가 현재 모드로 선명하게 보인다.
    private float _modeBlend;
    private bool _hasMode;
    private bool _hasTripleSeal;
    private bool _isHiddenByCaller;

    private Transform _boundPlayer;
    private PlayerStatus _status;
    private PlayerModeController _modeController;

    // 빛·어둠 게이지 하나의 상태와 그래픽
    public class UI_Gauge
    {
        public PlayerMode Mode;
        public RectTransform Root;
        public Vector2 BasePosition;
        public float ShakeSeed;
        public CanvasGroup Group;
        public UI_ArcGraphic Glow;
        public UI_ArcGraphic FailGlow;
        public UI_ArcGraphic Track;
        public UI_ArcGraphic Gain;
        public UI_ArcGraphic Fill;
        public UI_ArcGraphic Spent;
        public UI_ArcGraphic Fail;
        public UI_ArcGraphic LowTip;
        public UI_ArcGraphic Tick;
        public UI_ArcGraphic SealTick;

        public float Current = 100f;
        public float Max = 100f;
        public bool HasValue;
        public float FailStartTime = float.NegativeInfinity;
        // 줄어들기 직전 값과 그 시각. 잔상 위쪽 끝은 최근 _spentDuration초 안의 가장 큰 값이다.
        public readonly List<Vector2> SpentSamples = new List<Vector2>();

        // 진한 게이지가 실제로 그려진 값. 회복 중에는 Current보다 낮고, 그 사이를 옅은 회복 구간으로 그린다.
        public float Displayed = 100f;
        public bool IsGaining;
        public float GainStartTime;
        public float GainFrom;

        public float Ratio => Max > 0f ? Mathf.Clamp01(Current / Max) : 0f;
        public float DisplayedRatio => Max > 0f ? Mathf.Clamp01(Displayed / Max) : 0f;
    }

    private void Awake()
    {
        _rootGroup = GetComponent<CanvasGroup>();
        if (_rootGroup == null) _rootGroup = gameObject.AddComponent<CanvasGroup>();
        _rootGroup.interactable = false;
        _rootGroup.blocksRaycasts = false;

        if (_crosshair != null)
        {
            _crosshairBasePosition = _crosshair.anchoredPosition;
            _crosshairGraphic = _crosshair.GetComponent<Graphic>();
            if (_crosshairGraphic != null) _crosshairBaseColor = _crosshairGraphic.color;
            _crosshairGroup = _crosshair.GetComponent<CanvasGroup>();
            if (_crosshairGroup == null) _crosshairGroup = _crosshair.gameObject.AddComponent<CanvasGroup>();
            _crosshairGroup.interactable = false;
            _crosshairGroup.blocksRaycasts = false;
        }

        _gauges[(int)PlayerMode.Light] = CreateGauge(PlayerMode.Light);
        _gauges[(int)PlayerMode.Dark] = CreateGauge(PlayerMode.Dark);
        ApplyShape();
    }

    private void OnDisable()
    {
        if (_crosshair != null) _crosshair.anchoredPosition = _crosshairBasePosition;
        if (_crosshairGroup != null) _crosshairGroup.alpha = 1f;
        foreach (UI_Gauge gauge in _gauges)
        {
            if (gauge != null && gauge.Root != null)
            {
                gauge.Root.anchoredPosition = gauge.BasePosition;
            }
        }
    }

    private void LateUpdate()
    {
        if (_autoBindPlayer) ReadPlayer();

        float now = Time.unscaledTime;
        float target = _mode == PlayerMode.Dark ? 1f : 0f;
        float step = _modeFadeDuration > 0f ? Time.unscaledDeltaTime / _modeFadeDuration : 1f;
        _modeBlend = Mathf.MoveTowards(_modeBlend, target, step);

        float shake = 0f;
        float failTint = 0f;
        for (int i = 0; i < GaugeCount; i++)
        {
            float fail = UpdateGauge(_gauges[i], now);
            float failShake = FailShakeWeight(_gauges[i], now);
            UpdateGaugeShake(_gauges[i], now, failShake);
            shake = Mathf.Max(shake, failShake);
            failTint = Mathf.Max(failTint, fail);
        }

        UpdateCrosshair(shake, failTint);
        UpdateVisibility();
    }

    // ───────── 외부에서 부르는 API ─────────

    /// mode 마나의 현재·최대 값을 넣는다. 값이 줄었으면 줄어든 만큼 흰 잔상을 잠깐 보여 준다.
    /// 한 번에 _gainMinAmount 이상 늘었으면 늘어난 범위를 속성 색의 옅은 색으로 먼저 보여 준 뒤 그 끝까지 차오른다.
    /// (PlayerManager.OnManaChanged → UIManager를 거쳐 부르면 된다)
    public void SetMana(PlayerMode mode, float currentMana, float maxMana)
    {
        UI_Gauge gauge = _gauges[(int)mode];
        if (gauge == null) return;

        float max = Mathf.Max(0f, maxMana);
        float current = Mathf.Clamp(currentMana, 0f, max);
        if (gauge.HasValue && current < gauge.Current - 0.0001f)
        {
            gauge.SpentSamples.Add(new Vector2(Time.unscaledTime, gauge.Current));
        }

        if (!gauge.HasValue || current <= gauge.Displayed)
        {
            // 처음 값이거나 줄었으면 진한 게이지를 바로 맞춘다.
            gauge.Displayed = current;
            gauge.IsGaining = false;
        }
        else if (!gauge.IsGaining)
        {
            if (current - gauge.Displayed >= _gainMinAmount)
            {
                gauge.IsGaining = true;
                gauge.GainStartTime = Time.unscaledTime;
                gauge.GainFrom = gauge.Displayed;
            }
            else
            {
                gauge.Displayed = current;
            }
        }
        // 회복 연출 중에 더 늘어나면 옅은 구간 끝만 늘어나고, 차오르는 목표도 함께 따라간다.

        gauge.Current = current;
        gauge.Max = max;
        gauge.HasValue = true;
    }

    /// 현재 모드를 정한다. instant가 아니면 _modeFadeDuration초에 걸쳐 두 게이지 밝기가 서로 바뀐다.
    public void SetMode(PlayerMode mode, bool instant = false)
    {
        bool first = !_hasMode;
        _mode = mode;
        _hasMode = true;
        if (instant || first) _modeBlend = mode == PlayerMode.Dark ? 1f : 0f;
    }

    /// 삼격봉인 보유 여부. 가지면 어둠 호에 기본공격 최소 비용 보조 눈금이 생기고 경고 기준이 그 값으로 바뀐다.
    public void SetTripleSeal(bool hasTripleSeal)
    {
        _hasTripleSeal = hasTripleSeal;
    }

    /// 눈금·경고 기준 비용을 바꾼다. 플레이어에서 읽는 중(_useCostsFromPlayer)이면 다음 프레임에 덮어쓴다.
    public void SetCosts(float lightBeamCost, float darkDashCost, float sealBasicCost)
    {
        _lightBeamCost = Mathf.Max(0f, lightBeamCost);
        _darkDashCost = Mathf.Max(0f, darkDashCost);
        _sealBasicCost = Mathf.Max(0f, sealBasicCost);
    }

    /// 마나가 모자라 공격이 나가지 않은 순간 부른다. 그 모드 게이지 전체가 빨갛게 깜빡이고 십자선이 흔들리며 효과음이 난다.
    /// 광선(빛), 관통 돌진(어둠), 삼격봉인 적용 중 어둠 기본공격이 대상이다. 버튼을 누른 순간 한 번만 부른다.
    public void PlayAttackFailed(PlayerMode mode)
    {
        UI_Gauge gauge = _gauges[(int)mode];
        if (gauge == null) return;

        gauge.FailStartTime = Time.unscaledTime;
        if (!string.IsNullOrEmpty(_failSfxKey)) SoundManager.PlaySfx(_failSfxKey);
    }

    /// 화면을 덮는 UI(일시정지 등)가 직접 게이지와 십자선을 숨기거나 다시 보이게 할 때 부른다.
    public void SetHidden(bool hidden)
    {
        _isHiddenByCaller = hidden;
    }

    // ───────── 플레이어 값 읽기 ─────────

    private void ReadPlayer()
    {
        PlayerManager manager = PlayerManager.Instance;
        Transform player = manager != null ? manager.Player : null;
        if (player != _boundPlayer)
        {
            _boundPlayer = player;
            _status = player != null ? player.GetComponent<PlayerStatus>() : null;
            _modeController = player != null ? player.GetComponent<PlayerModeController>() : null;
        }

        if (_status == null) return;

        SetMana(PlayerMode.Light, _status.GetMana(PlayerMode.Light), _status.GetMaxMana(PlayerMode.Light));
        SetMana(PlayerMode.Dark, _status.GetMana(PlayerMode.Dark), _status.GetMaxMana(PlayerMode.Dark));
        if (_modeController != null) SetMode(_modeController.CurrentMode);

        PlayerAugmentation augmentation = _status.Augmentation;
        SetTripleSeal(augmentation != null && augmentation.Has(AugmentationId.TripleSeal));

        PlayerBasicStatusSO stats = _status.BasicStatus;
        if (!_useCostsFromPlayer || stats == null) return;

        float beamCost = Mathf.Max(stats.LightBeamMinManaToStart, stats.LightBeamStartManaCost);
        float sealCost = stats.DarkBasicManaCost
            + (augmentation != null ? augmentation.GetValue(AugmentationStatType.DarkBasicAttackManaCost) : 0f);
        if (beamCost > 0f) _lightBeamCost = beamCost;
        if (stats.DarkDashManaCost > 0f) _darkDashCost = stats.DarkDashManaCost;
        if (sealCost > 0f) _sealBasicCost = sealCost;
    }

    // ───────── 그리기 ─────────

    // 반환값은 실패 깜빡임 세기(0~1)
    private float UpdateGauge(UI_Gauge gauge, float now)
    {
        float activeWeight = gauge.Mode == PlayerMode.Dark ? _modeBlend : 1f - _modeBlend;
        float targetRatio = gauge.Ratio;
        float fail = FailFlash(gauge, now);

        gauge.Group.alpha = Mathf.Max(Mathf.Lerp(_inactiveAlpha, 1f, activeWeight), fail);

        // 회복 연출: _gainHoldDuration초 동안 옅은 구간만 보이고, 이어서 _gainFillDuration초에 걸쳐 진한 게이지가 차오른다.
        if (gauge.IsGaining)
        {
            float t = _gainFillDuration > 0f
                ? (now - gauge.GainStartTime - _gainHoldDuration) / _gainFillDuration
                : (now - gauge.GainStartTime >= _gainHoldDuration ? 1f : 0f);
            if (t >= 1f)
            {
                gauge.Displayed = gauge.Current;
                gauge.IsGaining = false;
            }
            else if (t > 0f)
            {
                float eased = 1f - (1f - t) * (1f - t);
                gauge.Displayed = Mathf.Max(gauge.Displayed, Mathf.Lerp(gauge.GainFrom, gauge.Current, eased));
            }
        }

        float ratio = gauge.DisplayedRatio;
        Color modeColor = gauge.Mode == PlayerMode.Light ? _lightColor : _darkColor;

        bool showGain = targetRatio > ratio + 0.0001f;
        gauge.Gain.enabled = showGain;
        if (showGain)
        {
            Color pale = Color.Lerp(modeColor, Color.white, _gainLighten);
            gauge.Gain.color = UI_FXUtil.WithAlpha(pale, modeColor.a * _gainAlpha);
            SetRange(gauge, gauge.Gain, ratio, targetRatio);
        }

        gauge.Fill.color = modeColor;
        SetRange(gauge, gauge.Fill, 0f, ratio);

        gauge.Glow.color = UI_FXUtil.WithAlpha(modeColor, modeColor.a * _glowAlpha * activeWeight);
        SetRange(gauge, gauge.Glow, 0f, ratio);

        // 쓴 양 잔상
        float spentTop = 0f;
        float spentAge = 0f;
        for (int i = gauge.SpentSamples.Count - 1; i >= 0; i--)
        {
            Vector2 sample = gauge.SpentSamples[i];
            float age = now - sample.x;
            if (age > _spentDuration)
            {
                gauge.SpentSamples.RemoveAt(i);
                continue;
            }

            if (sample.y > spentTop)
            {
                spentTop = sample.y;
                spentAge = age;
            }
        }

        float spentRatio = gauge.Max > 0f ? Mathf.Clamp01(spentTop / gauge.Max) : 0f;
        bool showSpent = spentRatio > targetRatio + 0.0001f;
        gauge.Spent.enabled = showSpent;
        if (showSpent)
        {
            float fade = _spentDuration > 0f ? spentAge / _spentDuration : 1f;
            gauge.Spent.color = UI_FXUtil.WithAlpha(_spentColor, _spentColor.a * Mathf.Lerp(1f, 0.35f, fade));
            SetRange(gauge, gauge.Spent, targetRatio, spentRatio);
        }

        // 눈금
        float tickCost = gauge.Mode == PlayerMode.Light ? _lightBeamCost : _darkDashCost;
        PlaceTick(gauge, gauge.Tick, tickCost, _tickWidth);
        bool showSealTick = gauge.Mode == PlayerMode.Dark && _hasTripleSeal;
        gauge.SealTick.enabled = showSealTick;
        if (showSealTick) PlaceTick(gauge, gauge.SealTick, _sealBasicCost, _sealTickWidth);

        // 남은 양 1회분 이하: 게이지 끝을 흰색으로 깜빡인다.
        float warnCost = gauge.Mode == PlayerMode.Light ? _lightBeamCost
            : _hasTripleSeal ? _sealBasicCost : _darkDashCost;
        bool isLow = gauge.HasValue && warnCost > 0f && gauge.Current <= warnCost;
        gauge.LowTip.enabled = isLow;
        if (isLow)
        {
            float blink = 0.5f + 0.5f * Mathf.Cos(now * _lowBlinkRate * Mathf.PI * 2f);
            gauge.LowTip.color = UI_FXUtil.WithAlpha(_lowTipColor, _lowTipColor.a * Mathf.Lerp(0.15f, 1f, blink));
            float tip = PxToRatio(_lowTipLength);
            float tipStart = Mathf.Max(0f, ratio - tip);
            // 비어 있어도 맨 아래에 흰 점이 보이도록 최소 길이를 둔다.
            float tipEnd = Mathf.Max(ratio, PxToRatio(_thickness * 0.5f));
            SetRange(gauge, gauge.LowTip, tipStart, tipEnd);
        }

        // 마나 부족 공격 실패: 게이지 전체를 빨갛게
        gauge.Fail.enabled = fail > 0f;
        gauge.FailGlow.enabled = fail > 0f;
        if (fail > 0f)
        {
            gauge.Fail.color = UI_FXUtil.WithAlpha(_failColor, _failColor.a * fail);
            gauge.FailGlow.color = UI_FXUtil.WithAlpha(_failColor, _failColor.a * _glowAlpha * 1.4f * fail);
        }

        return fail;
    }

    // 실패 깜빡임 세기. 켜짐 → 잠깐 꺼짐 → 다시 켜졌다가 사라지는 두 번 깜빡임
    private float FailFlash(UI_Gauge gauge, float now)
    {
        if (_failDuration <= 0f) return 0f;

        float p = (now - gauge.FailStartTime) / _failDuration;
        if (p < 0f || p >= 1f) return 0f;
        if (p < 0.35f) return 1f;
        if (p < 0.5f) return 0.2f;
        return 1f - (p - 0.5f) / 0.5f * 0.7f;
    }

    private float FailShakeWeight(UI_Gauge gauge, float now)
    {
        if (_failDuration <= 0f) return 0f;

        float p = (now - gauge.FailStartTime) / _failDuration;
        return p >= 0f && p < 1f ? 1f - p : 0f;
    }

    private void UpdateCrosshair(float shake, float failTint)
    {
        if (_crosshair == null) return;

        Vector2 offset = shake > 0f ? Random.insideUnitCircle * (_failShake * shake) : Vector2.zero;
        _crosshair.anchoredPosition = _crosshairBasePosition + offset;

        if (_crosshairGraphic == null) return;

        Color baseColor = _tintCrosshairByMode
            ? Color.Lerp(_lightCrosshairColor, _darkCrosshairColor, _modeBlend)
            : _crosshairBaseColor;
        _crosshairGraphic.color = Color.Lerp(baseColor, _failColor, failTint);
    }

    private void UpdateGaugeShake(UI_Gauge gauge, float now, float weight)
    {
        if (gauge.Root == null) return;

        if (weight <= 0f)
        {
            gauge.Root.anchoredPosition = gauge.BasePosition;
            return;
        }

        float phase = now * GaugeShakeFrequency * Mathf.PI * 2f + gauge.ShakeSeed;
        Vector2 direction = new Vector2(Mathf.Sin(phase), Mathf.Cos(phase * 1.17f));
        gauge.Root.anchoredPosition = gauge.BasePosition + direction * (_gaugeShake * weight);
    }

    private void UpdateVisibility()
    {
        bool hidden = _isHiddenByCaller || (_hideWhenTimeStopped && Time.timeScale <= 0f);
        if (!hidden && _hideWhileActive != null)
        {
            foreach (GameObject blocker in _hideWhileActive)
            {
                if (blocker != null && blocker.activeInHierarchy)
                {
                    hidden = true;
                    break;
                }
            }
        }

        float alpha = hidden ? 0f : 1f;
        _rootGroup.alpha = alpha;
        if (_crosshairGroup != null) _crosshairGroup.alpha = alpha;
    }

    // ───────── 배치 도우미 ─────────

    // 게이지 비율(0 = 아래 끝, 1 = 위 끝)을 각도로 바꾼다. 왼쪽 호는 왼쪽(180°)을, 오른쪽 호는 오른쪽(0°)을 가운데로 둔다.
    private float AngleAt(PlayerMode mode, float ratio)
    {
        float half = _arcAngle * 0.5f;
        return mode == PlayerMode.Light
            ? 180f + half - _arcAngle * ratio
            : -half + _arcAngle * ratio;
    }

    private void SetRange(UI_Gauge gauge, UI_ArcGraphic arc, float from, float to)
    {
        arc.SetAngles(AngleAt(gauge.Mode, from), AngleAt(gauge.Mode, to));
    }

    // 비용 위치에 호를 가로지르는 짧은 선을 둔다. 비용이 0이거나 최대치를 넘으면 숨긴다.
    private void PlaceTick(UI_Gauge gauge, UI_ArcGraphic tick, float cost, float widthPx)
    {
        bool visible = gauge.Max > 0f && cost > 0f && cost < gauge.Max;
        tick.enabled = visible;
        if (!visible) return;

        float center = cost / gauge.Max;
        float half = PxToRatio(widthPx) * 0.5f;
        SetRange(gauge, tick, center - half, center + half);
    }

    // 호를 따라 잰 길이(px)를 게이지 비율로 바꾼다.
    private float PxToRatio(float px)
    {
        float arcLength = _radius * _arcAngle * Mathf.Deg2Rad;
        return arcLength > 0f ? px / arcLength : 0f;
    }

    private UI_Gauge CreateGauge(PlayerMode mode)
    {
        RectTransform root = CreateRect(mode == PlayerMode.Light ? "LightManaArc" : "DarkManaArc", transform);
        var gauge = new UI_Gauge
        {
            Mode = mode,
            Root = root,
            BasePosition = root.anchoredPosition,
            ShakeSeed = mode == PlayerMode.Light ? 0f : 1.7f,
            Group = root.gameObject.AddComponent<CanvasGroup>(),
        };
        gauge.Group.interactable = false;
        gauge.Group.blocksRaycasts = false;

        // 아래에 있는 것부터 그린다.
        gauge.Glow = CreateArc("Glow", root);
        gauge.FailGlow = CreateArc("FailGlow", root);
        gauge.Track = CreateArc("Track", root);
        gauge.Gain = CreateArc("Gain", root);
        gauge.Fill = CreateArc("Fill", root);
        gauge.Spent = CreateArc("Spent", root);
        gauge.Fail = CreateArc("Fail", root);
        gauge.LowTip = CreateArc("LowTip", root);
        gauge.Tick = CreateArc("Tick", root);
        gauge.SealTick = CreateArc("SealTick", root);
        return gauge;
    }

    // Inspector의 모양 값을 그래픽에 넣는다. Awake와 Play 중 값을 바꿨을 때(OnValidate) 부른다.
    private void ApplyShape()
    {
        float glowThickness = _thickness + _glowWidth * 2f;
        foreach (UI_Gauge gauge in _gauges)
        {
            if (gauge == null) continue;

            SetArcShape(gauge.Glow, glowThickness, glowThickness, true);
            SetArcShape(gauge.FailGlow, glowThickness, glowThickness, true);
            SetArcShape(gauge.Track, _thickness, _feather, true);
            SetArcShape(gauge.Gain, _thickness, _feather, true);
            SetArcShape(gauge.Fill, _thickness, _feather, true);
            SetArcShape(gauge.Spent, _thickness, _feather, true);
            SetArcShape(gauge.Fail, _thickness, _feather, true);
            SetArcShape(gauge.LowTip, _thickness + 1f, _feather, true);
            SetArcShape(gauge.Tick, _tickLength, 0.75f, false);
            SetArcShape(gauge.SealTick, _sealTickLength, 0.75f, false);

            gauge.Track.color = _trackColor;
            gauge.Tick.color = _tickColor;
            gauge.SealTick.color = _sealTickColor;
            SetRange(gauge, gauge.Track, 0f, 1f);
            SetRange(gauge, gauge.Fail, 0f, 1f);
            SetRange(gauge, gauge.FailGlow, 0f, 1f);
        }
    }

    private void SetArcShape(UI_ArcGraphic arc, float thickness, float feather, bool roundCaps)
    {
        arc.Radius = _radius;
        arc.Thickness = thickness;
        arc.Feather = feather;
        arc.RoundCaps = roundCaps;
        float size = (_radius + thickness) * 2f + 4f;
        arc.rectTransform.sizeDelta = new Vector2(size, size);
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        return rect;
    }

    private static UI_ArcGraphic CreateArc(string objectName, Transform parent)
    {
        RectTransform rect = CreateRect(objectName, parent);
        var arc = rect.gameObject.AddComponent<UI_ArcGraphic>();
        arc.raycastTarget = false;
        return arc;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying && _gauges[0] != null) ApplyShape();
    }
#endif

    // ───────── 테스트 (Play 중 Inspector의 컴포넌트 메뉴(⋮)에서 실행) ─────────
    // 테스트 메뉴를 쓰면 플레이어 값 읽기를 끈다. 다시 켜려면 "Test/Resume Player Binding".

    [ContextMenu("Test/1 Light Mode - Normal")]
    private void TestLightNormal()
    {
        if (!BeginTest(PlayerMode.Light, 82f, 82f)) return;

        // 광선 시작처럼 빛 마나를 한 번에 쓴다.
        SetMana(PlayerMode.Light, 72f, 100f);
    }

    [ContextMenu("Test/2 Dark Mode - Normal")]
    private void TestDarkNormal()
    {
        if (!BeginTest(PlayerMode.Dark, 80f, 48f)) return;

        // 돌진처럼 어둠 마나를 한 번에 쓴다.
        SetMana(PlayerMode.Dark, 33f, 100f);
    }

    [ContextMenu("Test/3 Low Mana (light <= beam cost)")]
    private void TestLowMana()
    {
        BeginTest(PlayerMode.Light, 6f, 92f);
    }

    [ContextMenu("Test/4 Attack Failed (light empty)")]
    private void TestAttackFailed()
    {
        if (!BeginTest(PlayerMode.Light, 0f, 85f)) return;

        PlayAttackFailed(PlayerMode.Light);
    }

    [ContextMenu("Test/5 Mana Gain (light hit -> dark mana)")]
    private void TestManaGain()
    {
        if (!BeginTest(PlayerMode.Light, 70f, 30f)) return;

        // 빛 기본공격 적중처럼 어둠 마나를 한 번에 얻는다.
        SetMana(PlayerMode.Dark, 55f, 100f);
    }

    [ContextMenu("Test/Switch Mode")]
    private void TestSwitchMode()
    {
        if (!BeginManualControl()) return;

        SetMode(_mode == PlayerMode.Light ? PlayerMode.Dark : PlayerMode.Light);
    }

    [ContextMenu("Test/Toggle Triple Seal")]
    private void TestToggleTripleSeal()
    {
        if (!BeginManualControl()) return;

        SetTripleSeal(!_hasTripleSeal);
    }

    [ContextMenu("Test/Resume Player Binding")]
    private void TestResumeBinding()
    {
        _autoBindPlayer = true;
    }

    // 플레이어 값 읽기를 끄고, 이전 테스트의 잔상·실패 표시를 지운 뒤 모드와 마나를 바로 맞춘다.
    private bool BeginTest(PlayerMode mode, float lightMana, float darkMana)
    {
        if (!BeginManualControl()) return false;

        foreach (UI_Gauge gauge in _gauges)
        {
            gauge.SpentSamples.Clear();
            gauge.FailStartTime = float.NegativeInfinity;
            gauge.HasValue = false;
        }

        SetMana(PlayerMode.Light, lightMana, 100f);
        SetMana(PlayerMode.Dark, darkMana, 100f);
        SetMode(mode, true);
        return true;
    }

    // 테스트 메뉴로 값을 직접 넣는 동안 플레이어 값 읽기를 끈다.
    private bool BeginManualControl()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning($"[{nameof(UI_CrosshairManaGauge)}] Play 모드에서만 테스트할 수 있습니다.", this);
            return false;
        }

        _autoBindPlayer = false;
        return true;
    }
}
