using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 스킬 슬롯 하나의 연출. 슬롯(UI_SkillSlot)과 같은 오브젝트에 붙이고, UI_ActionBar가 순간마다 호출한다.
// - 준비 완료: 테두리(Diamond Frame)를 켜며 번쩍이고, 아이콘을 펀치 스케일로 튕기고, 빛 줄기가 한 번 지나간다.
//   쿨타임 중(또는 충전 0)에는 테두리를 끈다.
// - 사용: 슬롯이 눌리듯 작아졌다 돌아오고 아이콘이 번쩍인다.
// - 사용 불가: 슬롯이 좌우로 흔들리고 붉게 번쩍인다.
// - 충전 칸: 한 칸이 다 차면 커지며 빛나고, 쓰면 두 조각으로 깨지며 사라진다.
// - 모드 전환: 아이콘을 뒤집으며 바꾸고, 테두리·빛·충전 칸 색을 금색(빛)/밝은 보라색(어둠)으로 바꾼다.
// - 대기 빛(궁극기): 켜져 있는 동안 은은한 빛이 맥동하고 작은 빛이 테두리를 따라 돈다.
// 증강 선택처럼 게임이 멈춘 동안에도 연출이 끝나도록 실제 시간(unscaled)을 쓴다.
public class UI_SkillSlotFX : MonoBehaviour
{
    private const float RepeatGuard = 0.12f; // 같은 연출이 한 번의 입력으로 두 번 겹쳐 나오지 않게 막는 간격(초)

    [Header("구성")]
    [Tooltip("눌림·흔들림을 줄 대상. 비우면 이 오브젝트")]
    [SerializeField] private RectTransform _body;
    [SerializeField] private RectTransform _icon;
    [SerializeField] private Image _back;      // Diamond Back
    [SerializeField] private Image _frame;     // Diamond Frame
    [SerializeField] private Image _readyGlow; // 테두리 뒤 번진 빛
    [SerializeField] private Image _flash;     // 슬롯 모양의 번쩍임(사용: 흰색, 사용 불가: 붉은색)
    [Tooltip("Mask 안에서 슬롯을 가로지르는 빛 줄기")]
    [SerializeField] private Image _sweepBeam;
    [SerializeField] private float _sweepDistance = 80f;

    [Header("준비 완료")]
    [SerializeField] private float _readyGlowDuration = 0.7f;
    [SerializeField] private float _readyPunch = 0.35f;
    [SerializeField] private float _sweepDuration = 0.45f;
    [Tooltip("쿨타임 중 테두리 투명도. 0이면 완전히 끈다")]
    [SerializeField, Range(0f, 1f)] private float _coolingFrameAlpha = 0f;

    [Header("사용 / 사용 불가")]
    [SerializeField] private float _pressScale = 0.86f;
    [SerializeField] private Color _pressFlashColor = new Color(1f, 0.97f, 0.88f, 0.55f);
    [SerializeField] private Color _deniedFlashColor = new Color(1f, 0.12f, 0.08f, 0.65f);
    [SerializeField] private float _deniedShake = 9f;

    [Header("충전 칸")]
    [SerializeField] private RectTransform[] _chargeCells; // Charge 1, 2 ...
    [SerializeField] private Image[] _chargeReady;         // 칸마다 Ready 이미지
    [Tooltip("칸마다 바깥 테두리 Image(Charge 1, 2). 모드에 따라 Ready와 같이 색을 바꾼다")]
    [SerializeField] private Image[] _chargeBorders;
    [Tooltip("어둠 모드의 충전 칸 색. 빛 모드는 씬에 칠해 둔 원래 색을 쓴다")]
    [SerializeField] private Color _darkChargeColor = new Color(0.72f, 0.54f, 1f, 1f);
    [Tooltip("칸이 찰 때 번지는 빛")]
    [SerializeField] private Sprite _glowSprite;

    [Header("대기 빛 (궁극기)")]
    [Tooltip("테두리를 따라 도는 빛. CanvasGroup을 붙인다. 비우면 맥동만 한다")]
    [SerializeField] private CanvasGroup _orbit;
    [Tooltip("슬롯 가운데에서 마름모 꼭짓점까지 거리(px)")]
    [SerializeField] private float _orbitRadius = 48f;
    [SerializeField] private float _orbitPeriod = 2.4f;
    [SerializeField, Range(0f, 1f)] private float _idleGlowAlpha = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _idlePulse = 0.4f;
    [SerializeField] private float _idlePulsePeriod = 1.6f;

    [Header("모드")]
    [SerializeField] private Sprite _lightFrame;
    [SerializeField] private Sprite _darkFrame;
    [SerializeField] private Sprite _lightGlow;
    [SerializeField] private Sprite _darkGlow;
    [SerializeField] private Color _lightBackTint = Color.white;
    [SerializeField] private Color _darkBackTint = new Color(0.8f, 0.76f, 1f, 1f);
    [SerializeField] private float _flipDuration = 0.12f;
    [SerializeField] private float _flipAngle = 25f;

    private Vector2 _bodyPosition;
    private Color[] _chargeColors;      // 지금 모드의 Ready 색 (차는 연출 뒤 돌아갈 색)
    private Color[] _lightChargeColors; // 빛 모드 Ready 색
    private Color[] _lightBorderColors; // 빛 모드 테두리 색

    private bool _readyKnown;
    private bool _isReady;
    private bool _idleOn;
    private float _glowFlash;  // 준비 완료·모드 전환 번쩍임 세기 (0~1)
    private float _idleWeight; // 대기 빛 세기 (0~1)
    private float _lastPressTime = -1f;
    private float _lastDeniedTime = -1f;

    private Tween _bodyScaleTween;
    private Tween _bodyMoveTween;
    private Tween _iconTween;
    private Tween _frameTween;
    private Tween _flashTween;
    private Tween _glowTween;
    private Tween _idleTween;
    private Tween _sweepTween;
    private Sequence _modeSequence;

    private RectTransform Body => _body != null ? _body : (RectTransform)transform;

    private void Awake()
    {
        _bodyPosition = Body.anchoredPosition;

        if (_frame != null) _frame.gameObject.SetActive(true);
        UI_FXUtil.SetAlpha(_frame, _coolingFrameAlpha);
        UI_FXUtil.SetAlpha(_flash, 0f);
        UI_FXUtil.SetAlpha(_readyGlow, 0f);
        if (_sweepBeam != null) _sweepBeam.gameObject.SetActive(false);
        if (_orbit != null) _orbit.alpha = 0f;

        int count = _chargeReady != null ? _chargeReady.Length : 0;
        _chargeColors = new Color[count];
        _lightChargeColors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            _lightChargeColors[i] = _chargeReady[i] != null ? _chargeReady[i].color : Color.white;
            _chargeColors[i] = _lightChargeColors[i];
        }

        int borderCount = _chargeBorders != null ? _chargeBorders.Length : 0;
        _lightBorderColors = new Color[borderCount];
        for (int i = 0; i < borderCount; i++)
        {
            _lightBorderColors[i] = _chargeBorders[i] != null ? _chargeBorders[i].color : Color.white;
        }
    }

    // 충전 칸(Ready·테두리)을 모드 색으로 칠한다.
    private void ApplyChargeColors(bool isLight)
    {
        for (int i = 0; i < _chargeColors.Length; i++)
        {
            _chargeColors[i] = isLight ? _lightChargeColors[i] : _darkChargeColor;
            if (_chargeReady[i] == null) continue;

            _chargeReady[i].DOKill();
            _chargeReady[i].color = _chargeColors[i];
        }

        for (int i = 0; i < _lightBorderColors.Length; i++)
        {
            if (_chargeBorders[i] != null) _chargeBorders[i].color = isLight ? _lightBorderColors[i] : _darkChargeColor;
        }
    }

    private void OnDisable()
    {
        // 꺼진 동안 남은 연출이 모양을 틀어 두지 않게 제자리로 돌린다.
        KillAll();
        Body.localScale = Vector3.one;
        Body.anchoredPosition = _bodyPosition;
        if (_icon != null)
        {
            _icon.localScale = Vector3.one;
            _icon.localRotation = Quaternion.identity;
        }

        _glowFlash = 0f;
        UI_FXUtil.SetAlpha(_flash, 0f);
        if (_sweepBeam != null) _sweepBeam.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        float idle = 0f;
        if (_idleWeight > 0f)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / Mathf.Max(_idlePulsePeriod, 0.01f));
            idle = _idleWeight * _idleGlowAlpha * (1f - _idlePulse + _idlePulse * wave);
        }

        UI_FXUtil.SetAlpha(_readyGlow, Mathf.Max(_glowFlash, idle));
        UpdateOrbit();
    }

    // ───────── 준비 완료 ─────────

    /// 스킬을 지금 쓸 수 있는지 매 프레임 알려 준다. 쓸 수 없다가 쓸 수 있게 된 순간 animate면 준비 완료 연출을 낸다.
    public void SetReady(bool ready, bool animate)
    {
        if (_readyKnown && ready == _isReady) return;

        bool wasKnown = _readyKnown;
        _readyKnown = true;
        _isReady = ready;

        _frameTween?.Kill();
        if (!ready)
        {
            if (animate && wasKnown && _frame != null)
            {
                _frameTween = _frame.DOFade(_coolingFrameAlpha, 0.15f).SetUpdate(true).SetLink(gameObject);
            }
            else
            {
                UI_FXUtil.SetAlpha(_frame, _coolingFrameAlpha);
            }

            return;
        }

        if (animate && wasKnown)
        {
            PlayReady();
        }
        else
        {
            UI_FXUtil.SetAlpha(_frame, 1f);
        }
    }

    /// 준비 완료 연출. 테두리를 켜며 번쩍이고 아이콘을 튕기고 빛 줄기를 지나가게 한다.
    public void PlayReady()
    {
        _frameTween?.Kill();
        if (_frame != null)
        {
            UI_FXUtil.SetAlpha(_frame, 0f);
            _frameTween = _frame.DOFade(1f, 0.08f).SetUpdate(true).SetLink(gameObject);
        }

        FlashGlow(1f, _readyGlowDuration);
        PunchIcon(_readyPunch, 0.45f);
        Flash(UI_FXUtil.WithAlpha(_pressFlashColor, 0.35f), 0.35f);
        PlaySweep();
    }

    private void PlaySweep()
    {
        if (_sweepBeam == null) return;

        _sweepTween?.Kill();
        RectTransform beam = _sweepBeam.rectTransform;
        beam.gameObject.SetActive(true);
        beam.anchoredPosition = new Vector2(-_sweepDistance, 0f);
        _sweepTween = beam.DOAnchorPosX(_sweepDistance, _sweepDuration)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(() => beam.gameObject.SetActive(false));
    }

    // ───────── 사용 / 사용 불가 ─────────

    /// 스킬을 쓴 순간. 슬롯이 눌리듯 작아졌다 돌아오고 아이콘이 번쩍인다.
    public void PlayPress()
    {
        if (Time.unscaledTime - _lastPressTime < RepeatGuard) return;
        _lastPressTime = Time.unscaledTime;

        RectTransform body = Body;
        _bodyScaleTween?.Kill();
        body.localScale = Vector3.one;
        _bodyScaleTween = DOTween.Sequence()
            .Append(body.DOScale(_pressScale, 0.05f).SetEase(Ease.OutQuad))
            .Append(body.DOScale(1f, 0.22f).SetEase(Ease.OutBack))
            .SetUpdate(true)
            .SetLink(gameObject);

        Flash(_pressFlashColor, 0.28f);
    }

    /// 쓸 수 없을 때 누른 순간. 슬롯이 좌우로 흔들리고 붉게 번쩍인다.
    public void PlayDenied()
    {
        if (Time.unscaledTime - _lastDeniedTime < RepeatGuard) return;
        _lastDeniedTime = Time.unscaledTime;

        RectTransform body = Body;
        _bodyMoveTween?.Kill();
        body.anchoredPosition = _bodyPosition;
        _bodyMoveTween = body.DOPunchAnchorPos(new Vector2(_deniedShake, 0f), 0.35f, 14, 0.6f)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnKill(() => body.anchoredPosition = _bodyPosition);

        Flash(_deniedFlashColor, 0.4f);
    }

    // ───────── 충전 칸 ─────────

    /// index번째 칸이 다 찬 순간. 칸이 커지며 빛난다.
    public void PlayChargeFilled(int index)
    {
        RectTransform cell = GetCell(index);
        if (cell == null) return;

        cell.DOKill(true);
        cell.localScale = Vector3.one;
        cell.DOPunchScale(new Vector3(0.6f, 0.9f, 0f), 0.35f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);

        Image ready = GetReady(index);
        if (ready != null)
        {
            Color baseColor = _chargeColors[index];
            ready.DOKill();
            ready.color = Color.white;
            ready.DOColor(baseColor, 0.4f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        if (_glowSprite != null)
        {
            Color glowColor = UI_FXUtil.WithAlpha(index < _chargeColors.Length ? _chargeColors[index] : Color.white, 0.9f);
            Image glow = UI_FXUtil.CreateImage("FX_ChargeGlow", cell, _glowSprite, glowColor, null, cell.rect.size * 2.6f);
            glow.rectTransform.localScale = Vector3.one * 0.6f;
            glow.rectTransform.DOScale(1.3f, 0.4f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(glow.gameObject);
            glow.DOFade(0f, 0.4f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(glow.gameObject)
                .OnComplete(() => Destroy(glow.gameObject));
        }
    }

    /// index번째 칸을 쓴 순간. 칸이 두 조각으로 깨지며 사라진다.
    public void PlayChargeBroken(int index)
    {
        RectTransform cell = GetCell(index);
        if (cell == null) return;

        Image ready = GetReady(index);
        Sprite sprite = ready != null ? ready.sprite : null;
        Color color = index < _chargeColors.Length ? _chargeColors[index] : Color.white;
        Vector2 size = ready != null ? ready.rectTransform.rect.size : cell.rect.size;
        Vector2 half = new Vector2(size.x * 0.5f, size.y);

        for (int side = -1; side <= 1; side += 2)
        {
            Image shard = UI_FXUtil.CreateImage("FX_ChargeShard", cell, sprite, color, null, half);
            RectTransform rect = shard.rectTransform;
            rect.anchoredPosition = new Vector2(side * size.x * 0.25f, 0f);

            const float duration = 0.4f;
            rect.DOAnchorPos(new Vector2(side * (size.x * 0.25f + 9f), -7f), duration).SetEase(Ease.OutCubic)
                .SetUpdate(true).SetLink(shard.gameObject);
            rect.DOLocalRotate(new Vector3(0f, 0f, -side * 50f), duration).SetEase(Ease.OutCubic)
                .SetUpdate(true).SetLink(shard.gameObject);
            rect.DOScale(0.5f, duration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(shard.gameObject);
            shard.DOFade(0f, duration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(shard.gameObject)
                .OnComplete(() => Destroy(shard.gameObject));
        }

        cell.DOKill(true);
        cell.localScale = Vector3.one;
        cell.DOPunchAnchorPos(new Vector2(0f, -2f), 0.2f, 8, 0.5f).SetUpdate(true).SetLink(gameObject);
    }

    // ───────── 대기 빛 ─────────

    /// 궁극기처럼 준비된 동안 계속 도는 은은한 빛을 켜고 끈다.
    public void SetIdleGlow(bool on)
    {
        if (on == _idleOn) return;
        _idleOn = on;

        _idleTween?.Kill();
        _idleTween = DOTween.To(() => _idleWeight, v => _idleWeight = v, on ? 1f : 0f, on ? 0.6f : 0.2f)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void UpdateOrbit()
    {
        if (_orbit == null) return;

        _orbit.alpha = _idleWeight;
        if (_idleWeight <= 0f) return;

        // 위 꼭짓점에서 시작해 시계 방향으로 마름모 테두리를 돈다.
        float t = Mathf.Repeat(Time.unscaledTime / Mathf.Max(_orbitPeriod, 0.01f), 1f) * 4f;
        int segment = Mathf.FloorToInt(t) % 4;
        Vector2 from = DiamondCorner(segment);
        Vector2 to = DiamondCorner(segment + 1);
        RectTransform orbit = (RectTransform)_orbit.transform;
        orbit.anchoredPosition = Vector2.Lerp(from, to, t - Mathf.Floor(t));
        orbit.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 90f);
    }

    private Vector2 DiamondCorner(int index)
    {
        switch (index % 4)
        {
            case 0: return new Vector2(0f, _orbitRadius);
            case 1: return new Vector2(_orbitRadius, 0f);
            case 2: return new Vector2(0f, -_orbitRadius);
            default: return new Vector2(-_orbitRadius, 0f);
        }
    }

    // ───────── 모드 ─────────

    /// 모드를 바꾼다. swapIcon이 있으면 아이콘을 뒤집는 중간에 부른다. delay초 뒤에 시작한다.
    public void SetMode(bool isLight, Action swapIcon, float delay, bool animate)
    {
        Sprite frame = isLight ? _lightFrame : _darkFrame;
        Sprite glow = isLight ? _lightGlow : _darkGlow;
        Color tint = isLight ? _lightBackTint : _darkBackTint;

        void Apply()
        {
            if (_frame != null && frame != null) _frame.sprite = frame;
            if (_readyGlow != null && glow != null) _readyGlow.sprite = glow;
            ApplyChargeColors(isLight);
            swapIcon?.Invoke();
        }

        _modeSequence?.Kill();
        ResetIcon();

        if (!animate)
        {
            Apply();
            if (_back != null) _back.color = tint;
            return;
        }

        _modeSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        _modeSequence.AppendInterval(delay);

        if (swapIcon != null && _icon != null)
        {
            float angle = isLight ? -_flipAngle : _flipAngle;
            _modeSequence.Append(_icon.DOScaleX(0f, _flipDuration).SetEase(Ease.InQuad));
            _modeSequence.Join(_icon.DOLocalRotate(new Vector3(0f, 0f, angle), _flipDuration).SetEase(Ease.InQuad));
            _modeSequence.AppendCallback(Apply);
            _modeSequence.Append(_icon.DOScaleX(1f, _flipDuration * 2f).SetEase(Ease.OutBack));
            _modeSequence.Join(_icon.DOLocalRotate(Vector3.zero, _flipDuration * 2f).SetEase(Ease.OutBack));
        }
        else
        {
            _modeSequence.AppendCallback(Apply);
        }

        _modeSequence.InsertCallback(delay + (swapIcon != null ? _flipDuration : 0f), () => FlashGlow(0.9f, 0.6f));
        if (_back != null) _modeSequence.Insert(delay, _back.DOColor(tint, 0.3f));
    }

    // ───────── 공통 ─────────

    private void Flash(Color color, float duration)
    {
        if (_flash == null) return;

        _flashTween?.Kill();
        _flash.color = color;
        _flashTween = _flash.DOFade(0f, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }

    private void FlashGlow(float strength, float duration)
    {
        _glowTween?.Kill();
        _glowFlash = strength;
        _glowTween = DOTween.To(() => _glowFlash, v => _glowFlash = v, 0f, duration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void PunchIcon(float strength, float duration)
    {
        if (_icon == null) return;

        // 모드 전환으로 아이콘을 뒤집는 중이면 그 연출을 우선한다.
        if (_modeSequence != null && _modeSequence.IsActive() && _modeSequence.IsPlaying()) return;

        _iconTween?.Kill();
        _icon.localScale = Vector3.one;
        _iconTween = _icon.DOPunchScale(Vector3.one * strength, duration, 7, 0.7f)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnKill(() => _icon.localScale = Vector3.one);
    }

    private void ResetIcon()
    {
        _iconTween?.Kill();
        if (_icon == null) return;

        _icon.localScale = Vector3.one;
        _icon.localRotation = Quaternion.identity;
    }

    private RectTransform GetCell(int index)
    {
        if (_chargeCells == null || index < 0 || index >= _chargeCells.Length) return null;

        RectTransform cell = _chargeCells[index];
        return cell != null && cell.gameObject.activeInHierarchy ? cell : null;
    }

    private Image GetReady(int index)
    {
        if (_chargeReady == null || index < 0 || index >= _chargeReady.Length) return null;
        return _chargeReady[index];
    }

    private void KillAll()
    {
        _bodyScaleTween?.Kill();
        _bodyMoveTween?.Kill();
        _iconTween?.Kill();
        _frameTween?.Kill();
        _flashTween?.Kill();
        _glowTween?.Kill();
        _sweepTween?.Kill();
        _modeSequence?.Kill();
    }
}
