using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 보스 등장 컷신의 시작과 끝을 맡는다. 연출 자체(카메라, VFX, 이름표 타이밍)는 Timeline이 정한다.
/// - 시작: 인게임 HUD를 숨기고 PlayerManager로 플레이어 입력을 막은 뒤 Timeline을 재생한다.
/// - 끝: Timeline 끝의 Signal(BossIntroEnd) 또는 재생 종료 시 컷신 전용 오브젝트를 끄고, 진짜 보스를 켜서 전투를 시작한다.
///   진짜 보스는 켜지는 순간 BossController.Start()에서 BossManager에 등록되고 BossHUD가 초기화된다.
/// - 건너뛰기: 컷신 중에만 UI_HoldToSkip을 켜 두고, 그 Completed(인스펙터)에서 Skip()을 부른다.
/// </summary>
public class BossIntroCutscene : MonoBehaviour
{
    [SerializeField] private PlayableDirector _director;

    [Header("Skip")]
    [Tooltip("컷신 동안만 켜 두는 건너뛰기 UI. Completed에 이 컴포넌트의 Skip()을 연결한다")]
    [SerializeField] private UI_HoldToSkip _holdToSkip;
    [Tooltip("건너뛸 때 끊을 보스 소개 연출. 비어 있으면 같은 오브젝트에서 찾는다")]
    [SerializeField] private BossIntroduceSequence _introduceSequence;
    [Tooltip("건너뛸 때 끌 컷신 캔버스. 이름 띠·이름표가 전투 화면에 남지 않게 한다")]
    [SerializeField] private GameObject _cutsceneCanvas;

    [Header("Gameplay")]
    [Tooltip("컷신 동안 숨길 인게임 HUD(Canvas (1))의 CanvasGroup")]
    [SerializeField] private CanvasGroup _gameplayHud;
    [Tooltip("컷신이 끝나면 켜서 전투를 시작할 보스. 컷신 전에는 꺼 둔다")]
    [SerializeField] private GameObject _gameplayBoss;

    [Header("Cutscene Only")]
    [Tooltip("컷신에서 일어나는 연출용 보스. 컷신이 끝나면 끈다")]
    [SerializeField] private GameObject _cutsceneBoss;
    [Tooltip("CinemachineBrain이 달린 컷신 전용 카메라. 컷신이 끝나면 끈다")]
    [SerializeField] private GameObject _cutsceneCamera;

    private bool _hasStarted;
    private bool _hasFinished;

    public bool IsPlaying => _hasStarted && !_hasFinished;

    private void Awake()
    {
        SetSkipVisible(false);

        if (_introduceSequence == null)
        {
            _introduceSequence = GetComponent<BossIntroduceSequence>();
        }

        if (_director == null)
        {
            _director = GetComponent<PlayableDirector>();
        }

        if (_director == null)
        {
            Debug.LogError($"[{nameof(BossIntroCutscene)}] PlayableDirector가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        _director.playOnAwake = false;
        _director.stopped += HandleDirectorStopped;
    }

    private void OnDestroy()
    {
        if (_director != null)
        {
            _director.stopped -= HandleDirectorStopped;
        }
    }

    /// <summary>컷신을 재생한다. 한 번만 재생되며, 이후 호출은 무시한다.</summary>
    public void Play()
    {
        if (!enabled || _hasStarted) return;

        _hasStarted = true;

        SetGameplayHudVisible(false);
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.StopPlayerInput();
        }

        SetSkipVisible(true);
        _director.Play();
    }

    /// <summary>
    /// 컷신을 건너뛰고 바로 전투를 시작한다. UI_HoldToSkip의 Completed(인스펙터)에서 부른다.
    /// 소개 연출의 시간 정지와 컷신 UI를 정리한 뒤 Timeline을 멈춘다. 재생 중이 아니면 무시한다.
    /// </summary>
    public void Skip()
    {
        if (!IsPlaying) return;

        if (_introduceSequence != null)
        {
            _introduceSequence.Cancel();
        }

        SetActive(_cutsceneCanvas, false);

        // 재생 종료 이벤트로 FinishCutscene과 BossIntroSoundModule의 보스 배경음이 함께 돈다.
        _director.Stop();
        FinishCutscene();
    }

    /// <summary>
    /// 컷신을 마치고 전투를 시작한다. Timeline의 BossIntroEnd Signal에서 부르며,
    /// Signal을 놓치거나 재생이 중간에 멈춰도 전투가 시작되도록 재생 종료 시에도 부른다. 두 번째 호출부터는 무시한다.
    /// </summary>
    public void FinishCutscene()
    {
        if (!_hasStarted || _hasFinished) return;

        _hasFinished = true;

        SetSkipVisible(false);
        SetActive(_cutsceneBoss, false);
        SetActive(_cutsceneCamera, false);
        SetActive(_gameplayBoss, true);

        SetGameplayHudVisible(true);
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.ResumePlayerInput();
        }
    }

    private void HandleDirectorStopped(PlayableDirector director)
    {
        FinishCutscene();
    }

    private void SetSkipVisible(bool isVisible)
    {
        if (_holdToSkip != null)
        {
            _holdToSkip.gameObject.SetActive(isVisible);
        }
    }

    private void SetGameplayHudVisible(bool isVisible)
    {
        if (_gameplayHud == null) return;

        _gameplayHud.alpha = isVisible ? 1f : 0f;
        _gameplayHud.interactable = isVisible;
        _gameplayHud.blocksRaycasts = isVisible;
    }

    private static void SetActive(GameObject target, bool isActive)
    {
        if (target != null)
        {
            target.SetActive(isActive);
        }
    }
}
