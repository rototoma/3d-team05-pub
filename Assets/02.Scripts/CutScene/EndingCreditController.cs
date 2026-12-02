using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 엔딩 크레딧 씬의 진행 담당.
/// - 시작: 이전 씬에서 이어진 배경음을 끄고 엔딩 Timeline을 재생한다. 연출(사진·스태프롤·음악)은 모두 Timeline에 있다.
/// - 끝: Timeline이 끝나면 다음 씬(타이틀)으로 이동한다.
/// - 건너뛰기: UI_HoldToSkip의 Completed(인스펙터)에서 Skip()을 부른다. 화면과 소리를 함께 어둡게 줄인 뒤 다음 씬으로 이동한다.
/// </summary>
public class EndingCreditController : MonoBehaviour
{
    [SerializeField] private PlayableDirector _director;
    [SerializeField] private UI_HoldToSkip _holdToSkip;
    [Tooltip("건너뛸 때 화면을 덮을 검은 이미지의 CanvasGroup")]
    [SerializeField] private CanvasGroup _fadeOverlay;

    [Header("시작")]
    [Tooltip("이전 씬에서 이어진 배경음을 줄여 끄는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _previousBgmFadeTime = 1f;

    [Header("끝")]
    [Tooltip("엔딩이 끝난 뒤 불러올 씬 이름")]
    [SerializeField] private string _nextSceneName = "TitleScene";
    [Tooltip("Timeline이 끝난 뒤 씬을 옮기기 전 대기 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _endHoldTime = 0.5f;
    [Tooltip("건너뛸 때 화면과 소리를 줄이는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _skipFadeDuration = 1f;

    private bool _isEnding;

    private void Awake()
    {
        if (_director != null)
        {
            _director.playOnAwake = false;
            _director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            _director.extrapolationMode = DirectorWrapMode.None;
        }

        if (_fadeOverlay != null)
        {
            _fadeOverlay.alpha = 0f;
            _fadeOverlay.blocksRaycasts = false;
        }
    }

    private void OnEnable()
    {
        if (_director != null)
        {
            _director.stopped += HandleDirectorStopped;
        }
    }

    private void OnDisable()
    {
        if (_director != null)
        {
            _director.stopped -= HandleDirectorStopped;
        }
    }

    private void Start()
    {
        SoundManager.StopBgm(_previousBgmFadeTime);

        if (_director == null)
        {
            Debug.LogWarning($"[{nameof(EndingCreditController)}] PlayableDirector가 할당되지 않았습니다.", this);
            return;
        }

        _director.Play();
    }

    private void OnDestroy()
    {
        // 건너뛰기 중에 줄인 전체 볼륨을 다음 씬에 넘기지 않는다.
        AudioListener.volume = 1f;
    }

    private void HandleDirectorStopped(PlayableDirector director)
    {
        EndSequence(false);
    }

    /// <summary>엔딩을 건너뛴다. UI_HoldToSkip의 Completed(인스펙터)에서 부른다.</summary>
    public void Skip()
    {
        EndSequence(true);
    }

    private void EndSequence(bool isSkipped)
    {
        if (_isEnding) return;

        _isEnding = true;
        if (_holdToSkip != null)
        {
            _holdToSkip.Interactable = false;
        }

        StartCoroutine(EndRoutine(isSkipped));
    }

    private IEnumerator EndRoutine(bool isSkipped)
    {
        if (isSkipped)
        {
            yield return FadeOutRoutine(_skipFadeDuration);

            if (_director != null)
            {
                _director.stopped -= HandleDirectorStopped;
                _director.Stop();
            }
        }
        else
        {
            yield return new WaitForSecondsRealtime(_endHoldTime);
        }

        LoadNextScene();
    }

    // 화면을 검게 덮으면서 Timeline 음악을 포함한 전체 소리를 함께 줄인다.
    private IEnumerator FadeOutRoutine(float duration)
    {
        float startAlpha = _fadeOverlay != null ? _fadeOverlay.alpha : 1f;
        float startVolume = AudioListener.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (_fadeOverlay != null)
            {
                _fadeOverlay.alpha = Mathf.Lerp(startAlpha, 1f, t);
            }

            AudioListener.volume = Mathf.Lerp(startVolume, 0f, t);
            yield return null;
        }

        if (_fadeOverlay != null)
        {
            _fadeOverlay.alpha = 1f;
        }

        AudioListener.volume = 0f;
    }

    private void LoadNextScene()
    {
        AudioListener.volume = 1f;

        if (!Application.CanStreamedLevelBeLoaded(_nextSceneName))
        {
            Debug.LogWarning($"[{nameof(EndingCreditController)}] 씬 '{_nextSceneName}'을(를) 불러올 수 없습니다. Build Profiles의 씬 목록을 확인하세요.", this);
            return;
        }

        // 이미 화면을 덮었으므로 공용 전환기는 검은 화면에서 바로 시작해 씬을 불러오고 밝힌다.
        SceneFader.LoadScene(_nextSceneName, startBlack: true);
    }
}
