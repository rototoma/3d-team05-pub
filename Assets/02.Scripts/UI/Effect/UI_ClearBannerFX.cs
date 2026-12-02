using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// 웨이브를 모두 클리어했을 때의 배너 연출. 배너 루트에 붙인다.
// 1. 가운데에서 빛이 반짝인다: 별빛이 커지며 돌고, 가로 빛줄기가 양옆으로 뻗고, 빛 입자가 사방으로 튄다.
// 2. 빛줄기에서 배너가 위아래로 펼쳐지며 나오고, 배너 전체가 한 번 밝게 번쩍인다.
// 3. 배너 아래에 안내 문구가 떠오른다.
// 4. holdDuration초 동안 머문 뒤 함께 흐려지며 사라진다.
// 시간은 다른 스테이지 배너(UI_BannerSweep)와 같이 게임 시간(timeScale)을 따른다.
// 마지막 적을 잡으며 레벨업해 증강 선택으로 게임이 멈추면 배너도 멈췄다가, 선택이 끝나면 이어서 보여 준다.
public class UI_ClearBannerFX : MonoBehaviour
{
    [Header("구성")]
    [Tooltip("배너 전체. 나타날 때 켜고 사라지며 투명해진다")]
    [SerializeField] private CanvasGroup _group;
    [Tooltip("배너 본체(배경·제목). 위아래로 펼쳐지며 나온다")]
    [SerializeField] private RectTransform _body;
    [Tooltip("배너 전체를 한 번 밝히는 가산 이미지")]
    [SerializeField] private Image _flash;
    [SerializeField] private RectTransform _title;
    [Tooltip("배너 아래 안내 문구")]
    [SerializeField] private TextMeshProUGUI _guide;

    [Header("빛")]
    [Tooltip("가운데에서 커지며 도는 별빛")]
    [SerializeField] private Image _star;
    [Tooltip("양옆으로 뻗는 가로 빛줄기")]
    [SerializeField] private Image _lightLine;
    [Tooltip("배너 뒤에 번지는 빛")]
    [SerializeField] private Image _glow;
    [SerializeField, Range(0f, 1f)] private float _glowHoldAlpha = 0.35f;

    [Header("입자")]
    [Tooltip("입자를 붙일 곳. 배너 가운데")]
    [SerializeField] private RectTransform _particleLayer;
    [Tooltip("입자 원본(꺼 둔 Image). 매번 이 중 하나를 골라 만든다")]
    [SerializeField] private Image[] _particleTemplates;
    [SerializeField] private int _particleCount = 22;
    [SerializeField] private Vector2 _particleDistance = new Vector2(180f, 620f);
    [SerializeField] private Vector2 _particleLifetime = new Vector2(0.6f, 1.1f);
    [Tooltip("위아래로 퍼지는 정도. 1이면 원형, 작을수록 가로로 납작하게 퍼진다")]
    [SerializeField, Range(0f, 1f)] private float _particleVerticalRatio = 0.35f;

    [Header("시간")]
    [SerializeField] private float _sparkleDuration = 0.5f;
    [Tooltip("반짝임이 시작된 뒤 배너가 펼쳐지기 시작하기까지(초)")]
    [SerializeField] private float _bodyDelay = 0.12f;
    [SerializeField] private float _bodyOpenDuration = 0.4f;
    [Tooltip("반짝임이 시작된 뒤 안내 문구가 떠오르기 시작하기까지(초)")]
    [SerializeField] private float _guideDelay = 0.65f;
    [SerializeField] private float _guideFadeDuration = 0.45f;
    [SerializeField] private float _hideDuration = 0.6f;

    // 효과음은 SoundManager의 사운드 라이브러리 키로 재생한다. 클립·볼륨은 라이브러리에서 바꾼다.
    // 배너가 게임 시간을 따르므로 인게임 효과음으로 재생해, 증강 선택으로 시간이 멈추면 소리도 함께 멈춘다.
    [Header("효과음 키 (비워 두면 소리 없음)")]
    [Tooltip("빛이 터지며 배너가 나타나기 시작할 때")]
    [SerializeField] private string _showSfxKey;

    private Sequence _sequence;
    private Vector2 _guidePosition;
    private float _starAlpha = 1f;
    private float _lineAlpha = 1f;
    private float _glowAlpha = 1f;
    private float _flashAlpha = 1f;

    public bool IsPlaying => _sequence != null && _sequence.IsActive();

    private bool _initialized;

    private void Awake()
    {
        Initialize();
    }

    // 씬에 배치해 둔 위치·투명도를 기준값으로 읽는다. 다른 코드가 값을 바꾸기 전에 한 번만 읽어야 한다.
    // 꺼진 채로 Stop이 먼저 불리면 Awake보다 앞서므로, Awake 대신 여기서 처음 한 번만 읽는다.
    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        if (_guide != null) _guidePosition = _guide.rectTransform.anchoredPosition;

        // 씬에 칠해 둔 투명도를 최대값으로 쓴다.
        _starAlpha = GetAlpha(_star, 1f);
        _lineAlpha = GetAlpha(_lightLine, 1f);
        _glowAlpha = GetAlpha(_glow, 0.8f);
        _flashAlpha = GetAlpha(_flash, 0.7f);
        if (_flashAlpha <= 0f) _flashAlpha = 0.7f;

        if (_particleTemplates != null)
        {
            foreach (Image template in _particleTemplates)
            {
                if (template != null) template.gameObject.SetActive(false);
            }
        }
    }

    private void OnDisable()
    {
        Stop();
    }

    /// 빛이 반짝이며 배너가 나오고, holdDuration초 동안 머문 뒤 사라진다. 다 사라지면 onHidden을 부른다.
    /// 호출한 순간부터 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float Play(float holdDuration, Action onHidden)
    {
        Initialize();
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        Stop();

        float shownAt = Mathf.Max(_bodyDelay + _bodyOpenDuration, _guideDelay + _guideFadeDuration);
        float hideStart = shownAt + Mathf.Max(0f, holdDuration);
        float total = hideStart + _hideDuration;

        PrepareHidden();

        _sequence = DOTween.Sequence().SetLink(gameObject);

        InsertSparkle();
        InsertBody();
        InsertGuide();
        _sequence.InsertCallback(0.05f, EmitParticles);
        if (!string.IsNullOrEmpty(_showSfxKey))
        {
            _sequence.InsertCallback(0f, () => SoundManager.PlaySfx(_showSfxKey));
        }

        // 사라지기: 전체가 살짝 커지며 흐려진다.
        if (_group != null) _sequence.Insert(hideStart, _group.DOFade(0f, _hideDuration).SetEase(Ease.InQuad));
        _sequence.Insert(hideStart, transform.DOScale(1.04f, _hideDuration).SetEase(Ease.OutQuad));

        _sequence.OnComplete(() =>
        {
            _sequence = null;
            onHidden?.Invoke();
            ResetVisible();
        });

        return total;
    }

    /// 진행 중인 연출을 멈추고 다 보이는 상태로 되돌린다.
    public void Stop()
    {
        if (_sequence != null)
        {
            _sequence.Kill();
            _sequence = null;
        }

        // 기준값을 읽기 전에 되돌리면 위치가 (0, 0)으로 덮어써지므로, 한 번도 켜지지 않았다면 건드리지 않는다.
        if (!_initialized) return;

        ClearParticles();
        ResetVisible();
    }

    private void InsertSparkle()
    {
        if (_star != null)
        {
            RectTransform star = _star.rectTransform;
            _sequence.Insert(0f, star.DOScale(1.4f, _sparkleDuration).SetEase(Ease.OutCubic));
            _sequence.Insert(0f, star.DOLocalRotate(new Vector3(0f, 0f, -90f), _sparkleDuration + 0.3f).SetEase(Ease.OutCubic));
            _sequence.Insert(0f, _star.DOFade(_starAlpha, 0.06f));
            _sequence.Insert(_sparkleDuration * 0.4f, _star.DOFade(0f, _sparkleDuration * 0.9f).SetEase(Ease.InQuad));
        }

        if (_lightLine != null)
        {
            RectTransform line = _lightLine.rectTransform;
            _sequence.Insert(0f, line.DOScaleX(1f, _sparkleDuration * 0.6f).SetEase(Ease.OutCubic));
            _sequence.Insert(0f, _lightLine.DOFade(_lineAlpha, 0.05f));
            _sequence.Insert(_sparkleDuration * 0.5f, _lightLine.DOFade(0f, _sparkleDuration).SetEase(Ease.InQuad));
            // 배너가 펼쳐질 때 빛줄기도 위아래로 얇아지며 사라진다.
            _sequence.Insert(_bodyDelay, line.DOScaleY(0.3f, _bodyOpenDuration + 0.2f).SetEase(Ease.InQuad));
        }

        if (_glow != null)
        {
            _sequence.Insert(0f, _glow.rectTransform.DOScale(1f, _sparkleDuration).SetEase(Ease.OutCubic));
            _sequence.Insert(0f, _glow.DOFade(_glowAlpha, 0.1f));
            _sequence.Insert(_sparkleDuration * 0.6f, _glow.DOFade(_glowAlpha * _glowHoldAlpha, 0.6f).SetEase(Ease.OutQuad));
        }
    }

    private void InsertBody()
    {
        if (_body != null)
        {
            _sequence.Insert(_bodyDelay, _body.DOScaleY(1f, _bodyOpenDuration).SetEase(Ease.OutBack));
        }

        if (_flash != null)
        {
            float flashAt = _bodyDelay + _bodyOpenDuration * 0.5f;
            _sequence.Insert(_bodyDelay, _flash.DOFade(_flashAlpha, 0.06f));
            _sequence.Insert(flashAt, _flash.DOFade(0f, 0.55f).SetEase(Ease.InQuad));
        }

        if (_title != null)
        {
            _sequence.Insert(_bodyDelay, _title.DOScale(1f, _bodyOpenDuration + 0.25f).SetEase(Ease.OutCubic));
        }
    }

    private void InsertGuide()
    {
        if (_guide == null) return;

        RectTransform rect = _guide.rectTransform;
        _sequence.Insert(_guideDelay, _guide.DOFade(1f, _guideFadeDuration).SetEase(Ease.OutQuad));
        _sequence.Insert(_guideDelay, rect.DOAnchorPos(_guidePosition, _guideFadeDuration).SetEase(Ease.OutCubic));
    }

    // 시작 직전 모습. 빛은 보이지 않고 배너는 납작하게 접혀 있다.
    private void PrepareHidden()
    {
        transform.localScale = Vector3.one;
        if (_group != null) _group.alpha = 1f;

        if (_star != null)
        {
            _star.rectTransform.localScale = Vector3.one * 0.1f;
            _star.rectTransform.localRotation = Quaternion.identity;
            UI_FXUtil.SetAlpha(_star, 0f);
        }

        if (_lightLine != null)
        {
            _lightLine.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            UI_FXUtil.SetAlpha(_lightLine, 0f);
        }

        if (_glow != null)
        {
            _glow.rectTransform.localScale = Vector3.one * 0.4f;
            UI_FXUtil.SetAlpha(_glow, 0f);
        }

        if (_body != null) _body.localScale = new Vector3(1f, 0f, 1f);
        if (_title != null) _title.localScale = Vector3.one * 1.15f;
        UI_FXUtil.SetAlpha(_flash, 0f);

        if (_guide != null)
        {
            _guide.alpha = 0f;
            _guide.rectTransform.anchoredPosition = _guidePosition + new Vector2(0f, -14f);
        }
    }

    // 다 드러난 모습. 편집 중이나 연출이 멈췄을 때 이 모습으로 둔다.
    private void ResetVisible()
    {
        transform.localScale = Vector3.one;
        if (_group != null) _group.alpha = 1f;
        if (_body != null) _body.localScale = Vector3.one;
        if (_title != null) _title.localScale = Vector3.one;
        UI_FXUtil.SetAlpha(_flash, 0f);
        UI_FXUtil.SetAlpha(_star, 0f);
        UI_FXUtil.SetAlpha(_lightLine, 0f);
        UI_FXUtil.SetAlpha(_glow, _glowAlpha * _glowHoldAlpha);

        if (_guide != null)
        {
            _guide.alpha = 1f;
            _guide.rectTransform.anchoredPosition = _guidePosition;
        }
    }

    private void EmitParticles()
    {
        if (_particleLayer == null || _particleTemplates == null || _particleTemplates.Length == 0) return;

        for (int i = 0; i < _particleCount; i++)
        {
            Image template = _particleTemplates[Random.Range(0, _particleTemplates.Length)];
            if (template == null) continue;

            Image particle = Instantiate(template, _particleLayer);
            particle.gameObject.SetActive(true);
            particle.raycastTarget = false;

            RectTransform rect = particle.rectTransform;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * _particleVerticalRatio);
            Vector2 target = direction * Random.Range(_particleDistance.x, _particleDistance.y);
            float life = Random.Range(_particleLifetime.x, _particleLifetime.y);
            float alpha = template.color.a;

            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one * Random.Range(0.6f, 1.3f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            UI_FXUtil.SetAlpha(particle, alpha);

            Sequence move = DOTween.Sequence().SetTarget(particle).SetLink(particle.gameObject);
            move.Insert(0f, rect.DOAnchorPos(target, life).SetEase(Ease.OutCubic));
            move.Insert(0f, rect.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-180f, 180f)), life, RotateMode.LocalAxisAdd));
            move.Insert(life * 0.3f, particle.DOFade(0f, life * 0.7f).SetEase(Ease.InQuad));
            move.Insert(life * 0.3f, rect.DOScale(0f, life * 0.7f).SetEase(Ease.InQuad));
            move.OnComplete(() => Destroy(particle.gameObject));
        }
    }

    private void ClearParticles()
    {
        if (_particleLayer == null) return;

        for (int i = _particleLayer.childCount - 1; i >= 0; i--)
        {
            Transform child = _particleLayer.GetChild(i);
            if (IsTemplate(child)) continue;

            DOTween.Kill(child.GetComponent<Image>());
            Destroy(child.gameObject);
        }
    }

    private bool IsTemplate(Transform child)
    {
        if (_particleTemplates == null) return false;

        foreach (Image template in _particleTemplates)
        {
            if (template != null && template.transform == child) return true;
        }

        return false;
    }

    private static float GetAlpha(Graphic graphic, float fallback)
    {
        return graphic != null ? graphic.color.a : fallback;
    }
}
