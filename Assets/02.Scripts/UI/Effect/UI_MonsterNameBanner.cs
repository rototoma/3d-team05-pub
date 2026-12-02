using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 엘리트·보스 몬스터가 등장해 포효할 때 화면 아래에 이름 띠를 띄우는 연출.
// 띠가 화면 왼쪽에서 오른쪽으로 빠르게 뻗고, 이름이 뒤따라 미끄러져 들어온 뒤, 머물렀다가 오른쪽으로 빠져나간다.
// 생김새(색·크기·글꼴·위치)는 프리팹에서, 움직임과 시간은 이 스크립트에서 정한다.
// HUD 캔버스에 프리팹 하나를 두고 어디서든 UI_MonsterNameBanner.Instance.Play("이름")으로 부른다.
// 싱글톤 등록(Awake)을 위해 루트 오브젝트는 켜 두고, 평소에는 _content만 꺼 둔다.
public class UI_MonsterNameBanner : MonoBehaviourSingleton<UI_MonsterNameBanner>
{
    [Header("구성")]
    [Tooltip("배너 전체의 투명도. 사라질 때 함께 흐려진다")]
    [SerializeField] private CanvasGroup _group;
    [Tooltip("띠와 이름을 함께 담은 묶음. 평소에는 꺼 두고, 사라질 때 통째로 오른쪽으로 빠져나간다")]
    [SerializeField] private RectTransform _content;
    [Tooltip("주 띠. 피벗을 왼쪽(x=0)에 둔다. 가로 배율을 0에서 1로 늘려 왼쪽부터 뻗게 한다")]
    [SerializeField] private Image _band;
    [Tooltip("주 띠 아래 얇은 강조 띠 (없어도 됨). 피벗을 왼쪽에 둔다")]
    [SerializeField] private Image _accent;
    [SerializeField] private TextMeshProUGUI _nameText;

    [Header("색상")]
    [Tooltip("주 띠 색")]
    [SerializeField] private Color _bandColor = new Color(1f, 0.85f, 0.05f);
    [Tooltip("주 띠 아래 얇은 강조 띠 색")]
    [SerializeField] private Color _accentColor = new Color(1f, 0.36f, 0.12f);
    [Tooltip("이름 글자 색. 외곽선·그림자 색은 글꼴 머티리얼(RIDIBatang SDF Banner Outline)에서 바꾼다")]
    [SerializeField] private Color _nameColor = Color.white;

    [Header("두께")]
    [Tooltip("주 띠의 두께(px). 띠는 Content 가운데를 기준으로 위아래로 두꺼워진다")]
    [Min(0f)]
    [SerializeField] private float _bandHeight = 96f;
    [Tooltip("강조 띠의 두께(px). 강조 띠는 주 띠 바로 아래에 붙는다")]
    [Min(0f)]
    [SerializeField] private float _accentHeight = 14f;
    [Tooltip("주 띠와 강조 띠 사이 간격(px)")]
    [Min(0f)]
    [SerializeField] private float _accentGap = 1f;

    [Header("나타나기")]
    [Tooltip("주 띠가 왼쪽 끝에서 오른쪽 끝까지 뻗는 시간(초)")]
    [SerializeField] private float _bandDuration = 0.22f;
    [SerializeField] private Ease _bandEase = Ease.OutCubic;
    [Tooltip("주 띠가 뻗기 시작한 뒤 강조 띠가 뻗기 시작할 때까지(초)")]
    [SerializeField] private float _accentDelay = 0.05f;
    [Tooltip("주 띠가 뻗기 시작한 뒤 이름이 들어오기 시작할 때까지(초)")]
    [SerializeField] private float _nameDelay = 0.08f;
    [Tooltip("이름이 미끄러져 제자리에 들어오는 시간(초)")]
    [SerializeField] private float _nameDuration = 0.35f;
    [Tooltip("이름이 출발하는 곳. 제자리 기준 가로 거리(px), 음수면 왼쪽")]
    [SerializeField] private float _nameStartOffset = -600f;
    [SerializeField] private Ease _nameEase = Ease.OutBack;

    [Header("머무르기")]
    [Tooltip("다 드러난 채 머무는 기본 시간(초). Play에 시간을 넘기지 않으면 이 값을 쓴다. 확정 전 값")]
    [SerializeField] private float _holdDuration = 1.8f;

    [Header("사라지기")]
    [Tooltip("띠와 이름이 오른쪽으로 빠져나가는 시간(초)")]
    [SerializeField] private float _hideDuration = 0.25f;
    [SerializeField] private Ease _hideEase = Ease.InCubic;

    [Header("기타")]
    [Tooltip("켜면 timeScale을 무시한다. 포효 중 슬로모션·시간 정지에도 같은 빠르기로 재생된다")]
    [SerializeField] private bool _ignoreTimeScale;
    [Tooltip("띠가 뻗기 시작할 때 재생할 UI 효과음 키. 비워 두면 소리 없음")]
    [SerializeField] private string _sfxKey;

    [Header("테스트 (컴포넌트 메뉴 ⋮ > Test/Play)")]
    [SerializeField] private string _testName = "거대 거미";

    private const float NameFadeRatio = 0.4f; // 이름이 들어오는 시간 중 다 보이게 되는 시점의 비율

    private Sequence _sequence;
    private Vector2 _contentRestPosition;
    private Vector2 _nameRestPosition;

    public bool IsPlaying => _sequence != null && _sequence.IsActive();

    // HUD 캔버스 안에 있어야 하므로 씬을 넘어 유지하지 않는다
    protected override bool IsPersistent => false;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        if (_content != null) _contentRestPosition = _content.anchoredPosition;
        if (_nameText != null) _nameRestPosition = _nameText.rectTransform.anchoredPosition;
        ApplyColors();
        ApplyThickness();
        SetContentVisible(false);
    }

    // Inspector에서 색·두께를 바꾸면 Edit 모드에서도 바로 띠와 글자에 반영한다
    private void OnValidate()
    {
        ApplyColors();
#if UNITY_EDITOR
        // OnValidate 안에서 RectTransform 크기를 바꾸면 Unity가 경고를 내므로 한 프레임 미룬다
        UnityEditor.EditorApplication.delayCall += ApplyThicknessDelayed;
#endif
    }

#if UNITY_EDITOR
    private void ApplyThicknessDelayed()
    {
        if (this == null) return;

        ApplyThickness();
    }
#endif

    private void OnDisable()
    {
        Stop();
    }

    /// 이름 띠를 보여 준다. 다 드러난 뒤 기본 시간(_holdDuration)만큼 머문다.
    /// 표시 중에 다시 부르면 처음부터 다시 보여 준다. 다 사라지면 onHidden을 부른다.
    /// 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float Play(string monsterName, Action onHidden = null)
    {
        return Play(monsterName, _holdDuration, onHidden);
    }

    /// 이름 띠를 보여 준다. 다 드러난 뒤 holdDuration초 동안 머문다.
    /// 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float Play(string monsterName, float holdDuration, Action onHidden = null)
    {
        if (!CanPlay()) return 0f;

        Stop();
        ApplyColors();
        return PlaySequence(monsterName, holdDuration, onHidden);
    }

    /// 몬스터마다 띠 색을 다르게 보여 준다 (예: 몬스터 몸 색의 보색). 이번 한 번만 적용되고,
    /// 색을 넘기지 않는 Play는 Inspector의 기본 색으로 되돌린다.
    /// 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float Play(string monsterName, float holdDuration, Color bandColor, Color accentColor, Action onHidden = null)
    {
        if (!CanPlay()) return 0f;

        Stop();
        ApplyColors();
        _band.color = bandColor;
        if (_accent != null) _accent.color = accentColor;
        return PlaySequence(monsterName, holdDuration, onHidden);
    }

    private bool CanPlay()
    {
        if (_content != null && _band != null && _nameText != null) return true;

        Debug.LogWarning($"[{nameof(UI_MonsterNameBanner)}] 구성 참조가 비어 있어 배너를 띄우지 않습니다.", this);
        return false;
    }

    private float PlaySequence(string monsterName, float holdDuration, Action onHidden)
    {

        _nameText.text = monsterName;
        ResetToHidden();
        SetContentVisible(true);

        float showEnd = BuildShow();
        float hideStart = showEnd + Mathf.Max(0f, holdDuration);
        BuildHide(hideStart);

        _sequence.OnComplete(() =>
        {
            _sequence = null;
            SetContentVisible(false);
            onHidden?.Invoke();
        });

        if (!string.IsNullOrEmpty(_sfxKey)) SoundManager.PlayUiSfx(_sfxKey);

        return hideStart + _hideDuration;
    }

    /// 연출을 멈추고 바로 숨긴다.
    public void Hide()
    {
        Stop();
        SetContentVisible(false);
    }

    private void Stop()
    {
        if (_sequence == null) return;

        _sequence.Kill();
        _sequence = null;
    }

    // 이름 글자의 투명도는 연출이 정하므로 색의 RGB만 맞춘다
    private void ApplyColors()
    {
        if (_band != null) _band.color = _bandColor;
        if (_accent != null) _accent.color = _accentColor;
        if (_nameText != null) _nameText.color = UI_FXUtil.WithAlpha(_nameColor, _nameText.color.a);
    }

    // 주 띠 두께를 맞추고, 강조 띠를 그 바로 아래(간격만큼 띄워)에 붙인다
    private void ApplyThickness()
    {
        if (_band == null) return;

        RectTransform bandRect = _band.rectTransform;
        bandRect.sizeDelta = new Vector2(bandRect.sizeDelta.x, _bandHeight);

        if (_accent == null) return;

        RectTransform accentRect = _accent.rectTransform;
        float bandBottom = bandRect.anchoredPosition.y - _bandHeight * 0.5f;
        accentRect.sizeDelta = new Vector2(accentRect.sizeDelta.x, _accentHeight);
        accentRect.anchoredPosition = new Vector2(accentRect.anchoredPosition.x,
            bandBottom - _accentGap - _accentHeight * 0.5f);
    }

    private void SetContentVisible(bool visible)
    {
        if (_content != null) _content.gameObject.SetActive(visible);
    }

    // 띠는 접고, 이름은 출발 자리에서 투명하게 둔다.
    private void ResetToHidden()
    {
        if (_group != null) _group.alpha = 1f;
        _content.anchoredPosition = _contentRestPosition;

        SetScaleX(_band.rectTransform, 0f);
        if (_accent != null) SetScaleX(_accent.rectTransform, 0f);

        _nameText.rectTransform.anchoredPosition = _nameRestPosition + new Vector2(_nameStartOffset, 0f);
        _nameText.alpha = 0f;
    }

    // 띠가 뻗고 이름이 들어오는 구간을 만든다. 다 드러나는 시점(초)을 돌려준다.
    private float BuildShow()
    {
        _sequence = DOTween.Sequence().SetUpdate(_ignoreTimeScale).SetLink(gameObject);

        _sequence.Insert(0f, _band.rectTransform.DOScaleX(1f, _bandDuration).SetEase(_bandEase));
        float showEnd = _bandDuration;

        if (_accent != null)
        {
            _sequence.Insert(_accentDelay, _accent.rectTransform.DOScaleX(1f, _bandDuration).SetEase(_bandEase));
            showEnd = Mathf.Max(showEnd, _accentDelay + _bandDuration);
        }

        RectTransform nameRect = _nameText.rectTransform;
        _sequence.Insert(_nameDelay, nameRect.DOAnchorPos(_nameRestPosition, _nameDuration).SetEase(_nameEase));
        _sequence.Insert(_nameDelay, _nameText.DOFade(1f, _nameDuration * NameFadeRatio).SetEase(Ease.OutQuad));
        showEnd = Mathf.Max(showEnd, _nameDelay + _nameDuration);

        return showEnd;
    }

    // 띠와 이름을 묶음째 오른쪽 화면 밖으로 밀어내며 흐리게 한다.
    private void BuildHide(float hideStart)
    {
        float distance = ((RectTransform)transform).rect.width;
        _sequence.Insert(hideStart,
            _content.DOAnchorPosX(_contentRestPosition.x + distance, _hideDuration).SetEase(_hideEase));

        if (_group != null)
        {
            _sequence.Insert(hideStart, _group.DOFade(0f, _hideDuration).SetEase(Ease.InQuad));
        }
    }

    private static void SetScaleX(RectTransform rect, float x)
    {
        Vector3 scale = rect.localScale;
        scale.x = x;
        rect.localScale = scale;
    }

    [ContextMenu("Test/Play")]
    private void TestPlay()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning($"[{nameof(UI_MonsterNameBanner)}] Play 모드에서만 테스트할 수 있습니다.", this);
            return;
        }

        Play(_testName);
    }
}
