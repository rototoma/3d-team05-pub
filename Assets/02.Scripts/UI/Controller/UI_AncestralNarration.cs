using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 선조 기사 나레이션. 상황이 오면 자막을 펼치며 나타내고(Fade in), 음성(SoundManager)을 재생하고, 음성이 끝나면 사라진다(Fade out).
/// 어떤 상황에서 무엇을 재생할지는 AncestralNarrationSO가 정한다. 이 컴포넌트는 상황이 왔다는 알림만 받는다(UIManager가 전달).
/// 하나가 재생 중일 때 온 요청은 줄을 세워 차례로 재생한다. 사망은 줄의 맨 앞에 서고 기다리던 다른 요청은 버린다.
/// 연출은 게임 시간과 무관하게(증강 선택·시간 정지 중에도) 흐른다. UI 효과음이 시간 정지의 영향을 받지 않기 때문이다.
/// 프리팹이 꺼진 채 배치되어 있어도 되며, 재생할 때 스스로 켜고 끝나면 끈다.
/// 보스 체력바(NamedMonsterHUD, 보스·엘리트)가 떠 있는 동안에는 체력바를 가리지 않도록 화면 위쪽으로 옮겨 작게 표시한다.
/// 재생 중에 체력바가 뜨거나 사라지면 그 자리로 부드럽게 옮겨 간다.
/// </summary>
public class UI_AncestralNarration : MonoBehaviour
{
    // 포탈 생성 나레이션을 재생하는 스테이지 번호. ForestStage가 스테이지 1이다.
    private const int PortalNarrationStage = 1;
    // 나레이션을 전혀 재생하지 않는 씬. 튜토리얼은 런이 아니므로 런 상태(사망 기록 등)도 건드리지 않는다.
    private const string TutorialSceneName = "TutorialStage";

    // 런 상태. 씬이 바뀌어도 이어져야 해서 static으로 둔다. 런은 스테이지 1 입장에서 시작한다.
    private static readonly HashSet<AncestralNarrationSituation> PlayedThisRun = new HashSet<AncestralNarrationSituation>();
    private static readonly Dictionary<AncestralNarrationSituation, float> LastPlayedTime =
        new Dictionary<AncestralNarrationSituation, float>();
    // 이번 실행 중 한 번이라도 죽었으면 다음 런의 첫 스테이지에서 FirstStage 대신 NewJourney를 재생한다.
    private static bool _hasDied;

    [SerializeField] private CanvasGroup _canvasGroup;
    [Tooltip("자막이 표시되는 텍스트(StateTxt)")]
    [SerializeField] private TextMeshProUGUI _subtitleText;
    [Tooltip("상황별 나레이션 데이터. 같은 상황이 둘 이상이면 먼저 나온 것을 쓴다.")]
    [SerializeField] private AncestralNarrationSO[] _narrations;

    [Header("연출")]
    [SerializeField, Min(0f)] private float _fadeInDuration = 0.4f;
    [SerializeField, Min(0f)] private float _fadeOutDuration = 0.5f;
    [Tooltip("나타날 때 가로 크기 시작 배율. 이 값에서 1까지 펼쳐진다.")]
    [SerializeField, Range(0f, 1f)] private float _startScaleX = 0.8f;

    [Header("체력 경고")]
    [Tooltip("현재 체력 / 최대 체력이 이 값 미만이면 체력 경고 상황")]
    [SerializeField, Range(0f, 1f)] private float _lowHealthRatio = 0.3f;

    [Header("보스 체력바 회피")]
    [Tooltip("보스 체력바가 떠 있는 동안 자막을 둘 위치(Anchored Position). 체력바(화면 아래)와 조준점(화면 가운데)을 피해 화면 위쪽 가운데에 둔다")]
    [SerializeField] private Vector2 _bossHudAnchoredPosition = new Vector2(0f, 300f);
    [Tooltip("보스 체력바가 떠 있는 동안의 크기 배율. 위쪽 양옆의 플레이어 상태·증강 바·남은 적 수와 겹치지 않게 줄인다")]
    [SerializeField, Range(0.3f, 1f)] private float _bossHudScale = 0.75f;
    [Tooltip("재생 중에 보스 체력바가 뜨거나 사라질 때 자리를 옮기는 시간(초)")]
    [SerializeField, Min(0f)] private float _moveDuration = 0.3f;

    private readonly List<AncestralNarrationSO> _queue = new List<AncestralNarrationSO>();
    private Sequence _sequence;
    private Tween _placementTween;
    private bool _isPlaying;
    private bool _wasLowHealth;

    private RectTransform _rectTransform;
    private Vector2 _restAnchoredPosition;  // 평소 자리(프리팹에 배치된 위치)
    private float _avoidWeight;             // 0 = 평소 자리, 1 = 보스 체력바 회피 자리
    private float _reveal;                  // 나타나는 연출의 가로 펼침 진행도 (0 → 1)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PlayedThisRun.Clear();
        LastPlayedTime.Clear();
        _hasDied = false;
    }

    private void Awake()
    {
        _rectTransform = (RectTransform)transform;
        _restAnchoredPosition = _rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        NamedMonsterHUDController.AnyVisibleChanged += OnBossHudVisibleChanged;
    }

    private void OnDisable()
    {
        NamedMonsterHUDController.AnyVisibleChanged -= OnBossHudVisibleChanged;
    }

    private void OnDestroy()
    {
        if (_sequence != null) _sequence.Kill();
        if (_placementTween != null) _placementTween.Kill();
    }

    /// <summary>스테이지에 들어선 순간. 스테이지 1이면 새 런이 시작된 것이므로 런 상태를 지우고 첫 입장 나레이션을 재생한다.</summary>
    public void OnStageEntered(int stage)
    {
        if (IsNarrationDisabledScene()) return;
        if (stage != 1) return;

        PlayedThisRun.Clear();
        LastPlayedTime.Clear();
        Play(_hasDied ? AncestralNarrationSituation.NewJourney : AncestralNarrationSituation.FirstStage);
    }

    /// <summary>포탈이 생긴 순간. 스테이지 1(ForestStage)에서만 재생한다.</summary>
    public void OnPortalOpened(int stage)
    {
        if (stage != PortalNarrationStage) return;

        Play(AncestralNarrationSituation.PortalOpened);
    }

    /// <summary>플레이어가 죽은 순간</summary>
    public void OnPlayerDied()
    {
        if (IsNarrationDisabledScene()) return;

        _hasDied = true;
        Play(AncestralNarrationSituation.PlayerDied);
    }

    /// <summary>증강을 고른 직후. 런의 첫 증강일 때만 재생된다.</summary>
    public void OnAugmentationChosen()
    {
        Play(AncestralNarrationSituation.FirstAugment);
    }

    /// <summary>몬스터에게 빛 스택이 쌓인 순간. 런에서 처음 쌓였을 때만 재생된다.</summary>
    public void OnLightStackApplied()
    {
        Play(AncestralNarrationSituation.FirstLightStack);
    }

    /// <summary>체력이 바뀔 때마다. 체력 비율이 기준 아래로 내려가는 순간 한 번 재생한다.</summary>
    public void OnHealthChanged(float currentHp, float maxHp)
    {
        bool isLow = maxHp > 0f && currentHp > 0f && currentHp / maxHp < _lowHealthRatio;
        if (isLow && !_wasLowHealth) Play(AncestralNarrationSituation.LowHealth);

        _wasLowHealth = isLow;
    }

    /// <summary>situation에 맞는 나레이션을 재생한다. 등록되지 않았거나, 런에서 이미 재생했거나, 대기 시간 중이면 재생하지 않는다.</summary>
    public void Play(AncestralNarrationSituation situation)
    {
        if (IsNarrationDisabledScene()) return;

        AncestralNarrationSO data = Find(situation);
        if (data == null) return;

        if (data.PlayOncePerRun && PlayedThisRun.Contains(situation)) return;

        if (data.CooldownSeconds > 0f
            && LastPlayedTime.TryGetValue(situation, out float lastTime)
            && Time.realtimeSinceStartup - lastTime < data.CooldownSeconds)
        {
            return;
        }

        PlayedThisRun.Add(situation);
        LastPlayedTime[situation] = Time.realtimeSinceStartup;

        // 사망은 다른 대기 요청보다 먼저 재생한다.
        if (situation == AncestralNarrationSituation.PlayerDied) _queue.Clear();

        _queue.Add(data);
        ShowNext();
    }

    private static bool IsNarrationDisabledScene()
    {
        return SceneManager.GetActiveScene().name == TutorialSceneName;
    }

    private AncestralNarrationSO Find(AncestralNarrationSituation situation)
    {
        if (_narrations == null) return null;

        foreach (AncestralNarrationSO data in _narrations)
        {
            if (data != null && data.Situation == situation) return data;
        }

        return null;
    }

    private void ShowNext()
    {
        if (_isPlaying || _queue.Count == 0) return;

        AncestralNarrationSO data = _queue[0];
        _queue.RemoveAt(0);

        // 음성 길이만큼 자막을 보여 주므로 클립이 없으면 재생하지 않는다.
        if (!SoundManager.TryGetClip(data.SoundKey, out AudioClip clip, out _))
        {
            Debug.LogWarning($"[{nameof(UI_AncestralNarration)}] 사운드 키 '{data.SoundKey}'의 클립을 찾지 못해 건너뜁니다.", data);
            ShowNext();
            return;
        }

        _isPlaying = true;
        gameObject.SetActive(true);
        _subtitleText.text = data.Subtitle;
        // 자막이 마우스 입력을 가로막지 않게 한다.
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;
        _canvasGroup.alpha = 0f;

        // 보스 체력바가 떠 있으면 처음부터 회피 자리에서 나타난다
        if (_placementTween != null) _placementTween.Kill();
        _avoidWeight = NamedMonsterHUDController.IsAnyVisible ? 1f : 0f;
        _reveal = 0f;
        ApplyPlacement();

        if (_sequence != null) _sequence.Kill();
        // 게임 시간이 멈춰도(증강 선택 등) 소리와 같은 속도로 흐르도록 실제 시간을 쓴다.
        _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        _sequence.Append(_canvasGroup.DOFade(1f, _fadeInDuration));
        _sequence.Join(DOTween.To(() => _reveal, value => { _reveal = value; ApplyPlacement(); }, 1f, _fadeInDuration)
            .SetEase(Ease.OutCubic));
        _sequence.AppendCallback(() => SoundManager.PlayUiSfx(data.SoundKey));
        _sequence.AppendInterval(clip.length);
        _sequence.Append(_canvasGroup.DOFade(0f, _fadeOutDuration));
        _sequence.OnComplete(Finish);
    }

    private void Finish()
    {
        _isPlaying = false;
        _sequence = null;

        if (_queue.Count > 0)
        {
            ShowNext();
            return;
        }

        gameObject.SetActive(false);
    }

    // 재생 중에 보스 체력바가 뜨거나 사라지면 그에 맞는 자리로 옮겨 간다. 재생 중이 아니면 다음 재생 때 맞춘다.
    private void OnBossHudVisibleChanged(bool visible)
    {
        if (!_isPlaying) return;

        if (_placementTween != null) _placementTween.Kill();
        _placementTween = DOTween.To(() => _avoidWeight, value => { _avoidWeight = value; ApplyPlacement(); }, visible ? 1f : 0f, _moveDuration)
            .SetEase(Ease.InOutCubic)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    // 회피 정도(_avoidWeight)와 펼침 진행도(_reveal)로 위치·크기를 정한다.
    // 두 연출이 같은 Transform을 건드리므로 값만 따로 움직이고 반영은 여기서 한 번에 한다.
    private void ApplyPlacement()
    {
        _rectTransform.anchoredPosition = Vector2.LerpUnclamped(_restAnchoredPosition, _bossHudAnchoredPosition, _avoidWeight);

        float scale = Mathf.LerpUnclamped(1f, _bossHudScale, _avoidWeight);
        float revealScaleX = Mathf.LerpUnclamped(_startScaleX, 1f, _reveal);
        transform.localScale = new Vector3(scale * revealScaleX, scale, 1f);
    }

    // 재생 확인용. Play 중 Inspector의 컴포넌트 메뉴(⋮)에서 실행한다.
    [ContextMenu("Test/Play First Stage")]
    private void TestFirstStage()
    {
        if (!IsPlayingForTest()) return;

        Play(AncestralNarrationSituation.FirstStage);
    }

    [ContextMenu("Test/Play Low Health")]
    private void TestLowHealth()
    {
        if (!IsPlayingForTest()) return;

        Play(AncestralNarrationSituation.LowHealth);
    }

    private bool IsPlayingForTest()
    {
        if (Application.isPlaying) return true;

        Debug.LogWarning($"[{nameof(UI_AncestralNarration)}] Play 모드에서만 테스트할 수 있습니다.", this);
        return false;
    }
}
