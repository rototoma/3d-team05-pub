using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// 배너를 빛으로 드러내고, 머문 뒤 어둠으로 지우는 연출.
// - _reveal(RectMask2D)의 padding을 움직여 배너를 가르고, softness로 경계를 부드럽게 만든다.
// - 그 경계를 따라 빛줄기/어둠줄기 묶음(UI_SweepFX.Root)을 움직이고 입자를 뿌린다.
// - Overlay 캔버스에서는 ParticleSystem이 보이지 않으므로, 입자는 UI Image를 풀링해 DOTween으로 움직인다.
// 방향은 두 가지다.
// - LeftToRight: 왼쪽부터 쓸어 드러내고, 다시 왼쪽부터 쓸어 지운다. (스테이지 배너)
// - CenterOut: 가운데에서 양옆으로 열리며 드러나고, 양끝에서 가운데로 닫히며 지워진다. (웨이브 배너)
//   이때 왼쪽 경계는 Root가, 오른쪽 경계는 MirrorRoot가 따라간다.
// 시간은 게임 시간(timeScale)을 따른다. StageManager가 같은 시간으로 배너가 끝나기를 기다리기 때문이다.
public class UI_BannerSweep : MonoBehaviour, IBannerFX
{
    public enum SweepDirection
    {
        LeftToRight,
        CenterOut,
    }

    [Serializable]
    private class UI_SweepFX
    {
        [Tooltip("왼쪽 경계를 따라 움직이는 묶음(빛줄기, 잔상 등). 배너 왼쪽 가운데에 앵커를 둔다.")]
        public RectTransform Root;
        [Tooltip("CenterOut에서 오른쪽 경계를 따라 움직이는 묶음. 보통 Root를 좌우로 뒤집어(scale.x = -1) 만든다.")]
        public RectTransform MirrorRoot;
        [Tooltip("Root와 MirrorRoot를 함께 담은 그룹. 두 묶음을 같이 나타나고 사라지게 한다.")]
        public CanvasGroup Group;

        [Header("입자")]
        [Tooltip("경계에서 뿌릴 입자 원본. 매번 이 중 하나를 골라 복제한다. 원본은 꺼 둔다.")]
        public Image[] ParticleTemplates;
        [Tooltip("초당 입자 수 (CenterOut은 양쪽 경계를 합친 수)")]
        public float ParticleRate = 70f;
        public Vector2 ParticleLifetime = new Vector2(0.5f, 1f);
        [Tooltip("원본 크기에 곱할 배율 범위. 입자 크기는 원본(템플릿)의 크기를 기준으로 한다")]
        public Vector2 ParticleSizeScale = new Vector2(0.6f, 1.2f);
        [Tooltip("입자를 뿌릴 세로 범위. 배너 가운데 기준 ±px")]
        public float ParticleSpreadY = 80f;
        [Tooltip("왼쪽 경계 입자가 수명 동안 움직이는 거리의 최솟값. x는 오른쪽(+), y는 위(+). 오른쪽 경계 입자는 x를 뒤집어 쓴다")]
        public Vector2 ParticleDriftMin = new Vector2(-20f, 10f);
        [Tooltip("움직이는 거리의 최댓값")]
        public Vector2 ParticleDriftMax = new Vector2(80f, 70f);
        [Tooltip("수명이 끝날 때의 크기 배율 범위. 빛은 작아지고(0 근처) 연기는 커진다(1보다 크게)")]
        public Vector2 ParticleEndScale = new Vector2(0f, 0.3f);
        [Tooltip("수명 동안 도는 각도의 최댓값(도). 방향은 무작위")]
        public float ParticleSpin = 90f;
    }

    [SerializeField] private RectMask2D _reveal; // 배너 배경과 글자를 담은 마스크
    [SerializeField] private RectTransform _particleLayer; // 입자를 붙일 곳. 배너 왼쪽 가운데에 앵커를 둔다
    [SerializeField] private int _edgeSoftness = 140; // 경계가 흐려지는 폭(px)
    [SerializeField] private SweepDirection _direction = SweepDirection.LeftToRight;

    [Header("나타나기 (빛)")]
    [SerializeField] private UI_SweepFX _light = new UI_SweepFX();
    [SerializeField] private float _showDuration = 0.7f;
    [SerializeField] private Ease _showEase = Ease.InOutSine;
    [Tooltip("다 드러난 순간 배너 전체를 한 번 밝히는 가산 이미지 (없어도 됨)")]
    [SerializeField] private Image _flash;
    [SerializeField] private float _flashAlpha = 0.5f;
    [Tooltip("드러날 때 크기가 줄어들며 자리 잡는 제목 (없어도 됨)")]
    [SerializeField] private RectTransform _title;
    [SerializeField] private float _titleStartScale = 1.08f;
    [SerializeField] private Ease _titleEase = Ease.OutCubic;

    [Header("사라지기 (어둠)")]
    [SerializeField] private UI_SweepFX _dark = new UI_SweepFX();
    [SerializeField] private float _hideDuration = 0.7f;
    [SerializeField] private Ease _hideEase = Ease.InOutSine;

    // 효과음은 SoundManager의 사운드 라이브러리 키로 재생한다. 클립·볼륨은 라이브러리에서 바꾼다.
    // 배너가 게임 시간을 따르므로 인게임 효과음으로 재생해, 시간이 멈추면 소리도 함께 멈춘다.
    [Header("효과음 키 (비워 두면 소리 없음)")]
    [Tooltip("빛이 쓸며 드러나기 시작할 때")]
    [SerializeField] private string _showSfxKey;
    [Tooltip("다 드러나 섬광이 번쩍이는 순간")]
    [SerializeField] private string _flashSfxKey;
    [Tooltip("어둠이 덮으며 사라지기 시작할 때")]
    [SerializeField] private string _hideSfxKey;
    [Tooltip("사라지기 시작한 뒤 사라지기 효과음을 낼 때까지(초). 소리의 끝맺음을 배너가 다 닫히는 순간에 맞출 때 쓴다")]
    [SerializeField] private float _hideSfxDelay;

    private readonly Dictionary<Image, Stack<Image>> _pools = new Dictionary<Image, Stack<Image>>();
    private readonly Dictionary<Image, Image> _templateOf = new Dictionary<Image, Image>();
    private readonly List<Image> _liveParticles = new List<Image>();

    private const float ParticleFadeOutTime = 0.2f;
    private const float ParticleFadeInRatio = 0.15f;
    private const float EmitUntilProgress = 0.85f; // FX가 흐려지기 시작하면 입자를 그만 뿌린다
    private const float FlashAtRatio = 0.8f; // 나타나기 시간 중 섬광이 번쩍이는 시점의 비율

    private Sequence _sequence;

    public bool IsPlaying => _sequence != null && _sequence.IsActive();
    public float ShowDuration => _showDuration;

    private void Awake()
    {
        HideTemplates(_light);
        HideTemplates(_dark);
        ResetToVisible();
    }

    private void OnDisable()
    {
        Stop();
    }

    /// delay초 동안 가려 둔 뒤 빛으로 나타나, holdDuration초 동안 다 보인 채 머물고, 어둠으로 사라진다.
    /// 다 사라지면 onHidden을 부른다. 호출한 순간부터 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    /// onHideStart는 사라지기 시작하는 순간에 부른다 (퇴장 효과음 등, 없어도 됨).
    public float Play(float holdDuration, Action onHidden, float delay = 0f, Action onHideStart = null)
    {
        float totalDuration = GetTotalDuration(holdDuration, delay);
        PlayWithin(totalDuration, onHidden, delay, onHideStart);
        return totalDuration;
    }

    /// 나타나기 + 머무르기(holdDuration) + 사라지기 시간에 delay를 더한 전체 시간(초).
    public float GetTotalDuration(float holdDuration, float delay = 0f)
    {
        return Mathf.Max(0f, delay) + _showDuration + Mathf.Max(0f, holdDuration) + _hideDuration;
    }

    /// 호출한 순간부터 totalDuration초 안에 모두 끝낸다. 머무는 시간은 나타나고 사라지고 남는 만큼이다.
    /// 다른 배너와 사라지는 시점을 맞출 때 쓴다.
    /// 남은 시간이 나타나기+사라지기보다 짧으면 두 연출을 비율대로 줄인다.
    /// playSfx가 false면 효과음 없이 재생한다 (다른 배너와 함께 나와 소리가 겹칠 때).
    public void PlayWithin(float totalDuration, Action onHidden, float delay = 0f, Action onHideStart = null,
        bool playSfx = true)
    {
        Stop();

        delay = Mathf.Clamp(delay, 0f, Mathf.Max(0f, totalDuration));
        float available = totalDuration - delay;

        float show = _showDuration;
        float hide = _hideDuration;
        float sweepTotal = show + hide;
        if (available > 0f && available < sweepTotal)
        {
            float ratio = available / sweepTotal;
            show *= ratio;
            hide *= ratio;
        }

        float showStart = delay;
        float hideStart = Mathf.Max(showStart + show, totalDuration - hide);

        ApplySweep(true, 0f); // 첫 프레임부터 가려 둔다

        _sequence = DOTween.Sequence().SetLink(gameObject);
        _sequence.Insert(showStart, CreateSweep(_light, true, show, _showEase));
        InsertShowAccents(showStart, show);
        _sequence.Insert(hideStart, CreateSweep(_dark, false, hide, _hideEase));
        if (playSfx)
        {
            // 사라지기 시간이 줄었으면 효과음 지연도 같은 비율로 줄인다
            float hideSfxDelay = _hideDuration > 0f ? Mathf.Max(0f, _hideSfxDelay) * hide / _hideDuration : 0f;
            InsertSfx(showStart, _showSfxKey);
            InsertSfx(showStart + show * FlashAtRatio, _flashSfxKey);
            InsertSfx(hideStart + hideSfxDelay, _hideSfxKey);
        }
        if (onHideStart != null)
        {
            _sequence.InsertCallback(hideStart, () => onHideStart());
        }

        // 배너가 꺼지면 남은 입자도 함께 사라지므로, 끝나기 직전에 남은 입자를 부드럽게 지운다.
        _sequence.InsertCallback(Mathf.Max(hideStart, hideStart + hide - ParticleFadeOutTime),
            () => FadeOutLiveParticles(ParticleFadeOutTime));
        _sequence.OnComplete(() =>
        {
            // onHidden에서 배너를 끄면 OnDisable → Stop이 불린다. 끝난 시퀀스를 다시 죽이지 않도록 먼저 비운다.
            _sequence = null;
            onHidden?.Invoke();
            ResetToVisible();
        });
    }

    /// 진행 중인 연출을 멈추고 배너를 다 보이는 상태로 되돌린다.
    public void Stop()
    {
        if (_sequence != null)
        {
            _sequence.Kill();
            _sequence = null;
        }

        ReleaseAllParticles();
        ResetToVisible();
    }

    // 키가 있으면 시퀀스의 at초에 효과음을 재생한다.
    private void InsertSfx(float at, string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        _sequence.InsertCallback(at, () => SoundManager.PlaySfx(key));
    }

    // 다 드러날 즈음 배너 전체 섬광과 제목이 자리 잡는 움직임.
    private void InsertShowAccents(float showStart, float show)
    {
        if (_flash != null)
        {
            SetAlpha(_flash, 0f);
            float flashAt = showStart + show * FlashAtRatio;
            _sequence.Insert(flashAt, _flash.DOFade(_flashAlpha, 0.08f).SetEase(Ease.OutQuad));
            _sequence.Insert(flashAt + 0.08f, _flash.DOFade(0f, 0.5f).SetEase(Ease.InQuad));
        }

        if (_title != null)
        {
            _title.localScale = Vector3.one * _titleStartScale;
            _sequence.Insert(showStart + show * 0.3f, _title.DOScale(1f, show * 0.9f).SetEase(_titleEase));
        }
    }

    // 진행도 0→1로 경계를 옮기며 배너를 드러내거나(reveal) 지운다. 경계를 따라 FX를 움직이고 입자를 뿌린다.
    private Sequence CreateSweep(UI_SweepFX fx, bool reveal, float duration, Ease ease)
    {
        bool isMirrored = _direction == SweepDirection.CenterOut;
        float progress = 0f;
        float spawnCarry = 0f;

        // 페이드 트윈이 시작 값을 읽기 전에 미리 투명하게 둔다.
        if (fx.Group != null) fx.Group.alpha = 0f;

        Sequence sweep = DOTween.Sequence();

        sweep.AppendCallback(() =>
        {
            spawnCarry = 0f;
            float fxX = ApplySweep(reveal, 0f);
            SetFXActive(fx, true, isMirrored);
            MoveFX(fx, fxX);
            if (fx.Group != null) fx.Group.alpha = 0f;
        });

        sweep.Append(DOTween.To(() => progress, value =>
        {
            progress = value;
            float fxX = ApplySweep(reveal, value);
            MoveFX(fx, fxX);

            if (value > EmitUntilProgress) return;

            // 첫 프레임처럼 deltaTime이 크게 튀어도 입자가 한꺼번에 쏟아지지 않게 막는다.
            spawnCarry += fx.ParticleRate * Mathf.Min(Time.deltaTime, 0.05f);
            while (spawnCarry >= 1f)
            {
                spawnCarry -= 1f;
                // CenterOut은 양쪽 경계에 번갈아 뿌린다.
                bool onMirror = isMirrored && Random.value < 0.5f;
                SpawnParticle(fx, onMirror ? RevealWidth - fxX : fxX, onMirror);
            }
        }, 1f, duration).SetEase(ease));

        if (fx.Group != null)
        {
            sweep.Insert(0f, fx.Group.DOFade(1f, duration * 0.15f));
            sweep.Insert(duration * 0.75f, fx.Group.DOFade(0f, duration * 0.25f));
        }

        sweep.AppendCallback(() => SetFXActive(fx, false, isMirrored));

        return sweep;
    }

    // 진행도 t(0→1)에 맞춰 마스크를 정하고, 왼쪽 경계 FX의 x 위치를 돌려준다.
    // FX는 경계가 흐려지는 구간의 가운데에 둔다.
    private float ApplySweep(bool reveal, float t)
    {
        float width = RevealWidth;
        float softness = _edgeSoftness;
        float left;
        float right;
        float fxX;

        if (_direction == SweepDirection.LeftToRight)
        {
            if (reveal)
            {
                // 보이는 오른쪽 끝을 0 → width+softness로 민다.
                float edge = Mathf.Lerp(0f, width + softness, t);
                left = 0f;
                right = width - edge;
                fxX = edge - softness * 0.5f;
            }
            else
            {
                // 보이는 왼쪽 끝을 -softness → width로 민다.
                float edge = Mathf.Lerp(-softness, width, t);
                left = edge;
                right = 0f;
                fxX = edge + softness * 0.5f;
            }
        }
        else
        {
            float half = width * 0.5f;
            // 드러내기: 가운데에서 양옆으로 연다. 지우기: 양끝에서 가운데로 닫는다.
            float inset = reveal
                ? half - Mathf.Lerp(0f, half + softness, t)
                : Mathf.Lerp(-softness, half, t);
            left = inset;
            right = inset;
            fxX = inset + softness * 0.5f;
        }

        if (_reveal != null) _reveal.padding = new Vector4(left, 0f, right, 0f);
        return fxX;
    }

    private void SpawnParticle(UI_SweepFX fx, float x, bool isMirrored)
    {
        if (_particleLayer == null || fx.ParticleTemplates == null || fx.ParticleTemplates.Length == 0) return;

        Image template = fx.ParticleTemplates[Random.Range(0, fx.ParticleTemplates.Length)];
        if (template == null) return;

        Image particle = GetParticle(template);
        RectTransform rect = particle.rectTransform;

        Vector2 start = new Vector2(x + Random.Range(-12f, 12f), Random.Range(-fx.ParticleSpreadY, fx.ParticleSpreadY));
        Vector2 size = template.rectTransform.sizeDelta * Random.Range(fx.ParticleSizeScale.x, fx.ParticleSizeScale.y);
        float life = Random.Range(fx.ParticleLifetime.x, fx.ParticleLifetime.y);
        Vector2 drift = new Vector2(
            Random.Range(fx.ParticleDriftMin.x, fx.ParticleDriftMax.x),
            Random.Range(fx.ParticleDriftMin.y, fx.ParticleDriftMax.y));
        if (isMirrored) drift.x = -drift.x;
        float endScale = Random.Range(fx.ParticleEndScale.x, fx.ParticleEndScale.y);
        float spin = Random.Range(-fx.ParticleSpin, fx.ParticleSpin);
        float alpha = template.color.a;
        float startAngle = Random.Range(0f, 360f);

        rect.anchoredPosition = start;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localEulerAngles = new Vector3(0f, 0f, startAngle);
        SetAlpha(particle, 0f);
        particle.gameObject.SetActive(true);
        _liveParticles.Add(particle);

        // 입자가 많아도 트윈 수가 늘지 않도록 진행도(0→1) 트윈 하나로 위치·크기·회전·투명도를 함께 움직인다.
        float progress = 0f;
        DOTween.To(() => progress, value =>
            {
                progress = value;
                ApplyParticle(particle, rect, value, start, drift, endScale, startAngle, spin, alpha);
            }, 1f, life)
            .SetEase(Ease.Linear)
            .SetTarget(particle)
            .SetLink(particle.gameObject)
            .OnComplete(() => ReleaseParticle(particle));
    }

    private static void ApplyParticle(Image particle, RectTransform rect, float t, Vector2 start, Vector2 drift,
        float endScale, float startAngle, float spin, float alpha)
    {
        float move = 1f - (1f - t) * (1f - t) * (1f - t); // OutCubic
        rect.anchoredPosition = start + drift * move;

        float scale = Mathf.Lerp(1f, endScale, t * t); // InQuad
        rect.localScale = new Vector3(scale, scale, 1f);

        rect.localEulerAngles = new Vector3(0f, 0f, startAngle + spin * t);

        // 짧게 나타났다가 천천히 사라진다.
        float fade;
        if (t < ParticleFadeInRatio)
        {
            fade = t / ParticleFadeInRatio;
        }
        else
        {
            float fadeOut = (t - ParticleFadeInRatio) / (1f - ParticleFadeInRatio);
            fade = 1f - fadeOut * fadeOut;
        }

        SetAlpha(particle, alpha * fade);
    }

    private Image GetParticle(Image template)
    {
        if (!_pools.TryGetValue(template, out Stack<Image> pool))
        {
            pool = new Stack<Image>();
            _pools.Add(template, pool);
        }

        if (pool.Count > 0) return pool.Pop();

        Image particle = Instantiate(template, _particleLayer);
        particle.raycastTarget = false;
        _templateOf.Add(particle, template);
        return particle;
    }

    private void ReleaseParticle(Image particle)
    {
        if (particle == null) return;

        _liveParticles.Remove(particle);
        particle.gameObject.SetActive(false);

        if (_templateOf.TryGetValue(particle, out Image template)) _pools[template].Push(particle);
    }

    private void FadeOutLiveParticles(float duration)
    {
        for (int i = _liveParticles.Count - 1; i >= 0; i--)
        {
            Image particle = _liveParticles[i];
            if (particle == null) continue;

            DOTween.Kill(particle);
            particle.DOFade(0f, duration).SetTarget(particle).SetLink(particle.gameObject)
                .OnComplete(() => ReleaseParticle(particle));
        }
    }

    private void ReleaseAllParticles()
    {
        for (int i = _liveParticles.Count - 1; i >= 0; i--)
        {
            Image particle = _liveParticles[i];
            if (particle == null) continue;

            DOTween.Kill(particle);
            ReleaseParticle(particle);
        }

        _liveParticles.Clear();
    }

    // 왼쪽 경계 FX는 x에, 오른쪽 경계 FX는 좌우 대칭 위치에 둔다.
    private void MoveFX(UI_SweepFX fx, float x)
    {
        SetX(fx.Root, x);
        if (_direction == SweepDirection.CenterOut) SetX(fx.MirrorRoot, RevealWidth - x);
    }

    private static void SetX(RectTransform rect, float x)
    {
        if (rect == null) return;

        Vector2 position = rect.anchoredPosition;
        position.x = x;
        rect.anchoredPosition = position;
    }

    private static void SetFXActive(UI_SweepFX fx, bool isActive, bool includeMirror)
    {
        if (fx.Root != null) fx.Root.gameObject.SetActive(isActive);
        if (fx.MirrorRoot != null) fx.MirrorRoot.gameObject.SetActive(isActive && includeMirror);
    }

    private void ResetToVisible()
    {
        if (_reveal != null)
        {
            _reveal.padding = Vector4.zero;
            _reveal.softness = new Vector2Int(_edgeSoftness, 0);
        }

        SetFXActive(_light, false, false);
        SetFXActive(_dark, false, false);
        if (_flash != null) SetAlpha(_flash, 0f);
        if (_title != null) _title.localScale = Vector3.one;
    }

    private static void HideTemplates(UI_SweepFX fx)
    {
        if (fx.ParticleTemplates == null) return;

        foreach (Image template in fx.ParticleTemplates)
        {
            if (template != null) template.gameObject.SetActive(false);
        }
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    private float RevealWidth => _reveal != null ? _reveal.rectTransform.rect.width : 0f;
}