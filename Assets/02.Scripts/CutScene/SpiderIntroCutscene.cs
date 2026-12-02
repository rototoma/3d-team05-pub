using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;

/// <summary>
/// 거미 엘리트(3번째 웨이브 수호자) 등장 연출. 진행은 Timeline(SpiderIntro.playable)이 정한다.
/// - 시작: 거미가 등장 포효(SpiderEliteMonster.IntroStarted)를 시작하면 진행을 넘겨받고(TakeOverIntro),
///   연출 루트를 거미 위치·방향에 맞춘 뒤 소환된 거미의 Animator를 Timeline의 거미 트랙에 연결해 재생한다.
///   Timeline이 거미 애니메이션(Roar → WebPullUpFast), 카메라 궤도(아래 → 위, 시계 방향 한 바퀴, 줌인),
///   Cinemachine 샷을 함께 재생한다. 카메라는 RotationComposer로 거미 머리를 화면 정중앙보다 살짝 아래에 둔다.
/// - Signal(Timeline → SignalReceiver → 아래 public 함수):
///   PlayRoarShake : 포효 순간 카메라 흔들림
///   FreezeOnRoar  : Timeline을 멈춰 카메라와 애니메이션을 고정하고 이름 띠(LumenHUD_MonsterNameBanner)를 띄운다. 띠가 사라지면 다시 재생한다.
///                   소개 연출(BossIntroduceSequence)이 연결되어 있으면 보스 등장처럼 섬광 → 소개 이미지 + 이름 띠 → 섬광 후 다시 재생한다
///   StartExit     : 상승 시작. 카메라 시선을 고정해 거미가 화면 위로 빠져나가게 한다
///   FinishCutscene: 연출을 마치고(재생 종료 시에도 호출) 거미를 등장 낙하로 넘긴다
/// - 건너뛰기: 연출 동안만 UI_HoldToSkip을 켜 두고, ESC를 끝까지 누르면 Skip()으로 바로 등장 낙하로 넘긴다.
/// </summary>
public class SpiderIntroCutscene : MonoBehaviour
{
    [Header("Timeline")]
    [SerializeField] private PlayableDirector _director;
    [Tooltip("소환된 거미의 Animator를 연결할 Timeline 애니메이션 트랙 이름")]
    [SerializeField] private string _spiderTrackName = "Spider";

    [Header("Cinemachine")]
    [Tooltip("CinemachineBrain이 달린 컷신 전용 카메라. 평소에는 꺼 두고, 연출 동안만 켠다")]
    [SerializeField] private Camera _cutsceneCamera;
    [Tooltip("궤도를 도는 카메라 (Timeline이 부모 리그를 움직인다). 거미 머리를 바라본다")]
    [SerializeField] private CinemachineCamera _orbitCamera;
    [SerializeField] private CinemachineImpulseSource _impulseSource;
    [Tooltip("포효 흔들림 세기 (CinemachineImpulseSource에 줄 힘)")]
    [SerializeField, Min(0f)] private float _roarShakeForce = 1.4f;

    [Header("초점")]
    [Tooltip("카메라가 바라볼 거미 본 이름 (머리·두흉부)")]
    [SerializeField] private string _focusBoneName = "Spider";

    [Header("포효 주둥이 연출")]
    [Tooltip("포효할 때 주둥이에서 재생할 침 파티클 + 아지랑이 왜곡 프리팹")]
    [SerializeField] private SpiderRoarMouthVFX _roarMouthVfxPrefab;
    [Tooltip("연출을 붙일 거미 주둥이 오브젝트 이름")]
    [SerializeField] private string _mouthName = "WebMuzzle";

    [Header("포효 정지 + 이름 띠")]
    [Tooltip("멈춘 순간 LumenHUD_MonsterNameBanner(UI_MonsterNameBanner)에 띄울 이름. 비우면 띄우지 않는다")]
    [SerializeField] private string _monsterName = "거대 거미";
    [Tooltip("이름 띠가 다 드러난 채 머무는 시간(초)")]
    [SerializeField, Min(0f)] private float _bannerHoldDuration = 1.8f;
    [Tooltip("이름 띠를 띄울 수 없을 때 멈춰 있는 시간(초)")]
    [SerializeField, Min(0f)] private float _freezeFallbackDuration = 2f;

    [Header("소개 연출 (선택)")]
    [Tooltip("포효 정지 순간 재생할 소개 연출(섬광 + 소개 이미지). 비우면 이름 띠만 띄운다")]
    [SerializeField] private BossIntroduceSequence _introduceSequence;
    [Tooltip("소개 연출 동안 이름 띠를 옮겨 둘 자리. 소개 이미지와 섬광 사이에 둔다. 비우면 연출용 오버레이 캔버스를 만들어 옮긴다")]
    [SerializeField] private RectTransform _bannerSlot;
    [Tooltip("소개 이미지가 뜨는 순간(첫 섬광이 가장 밝을 때) 재생할 효과음 키. 게임 시간이 멈춘 동안이라 UI 효과음으로 낸다. 비우면 재생하지 않는다")]
    [SerializeField] private string _introduceSfxKey = "Monster_EliteIntroTing";

    [Header("Gameplay")]
    [Tooltip("연출 동안 숨길 인게임 HUD의 CanvasGroup. 비우면 숨기지 않는다")]
    [SerializeField] private CanvasGroup _gameplayHud;

    [Header("Skip")]
    [Tooltip("연출 동안만 켜 두는 건너뛰기 UI(ESC 길게 누르기). 숨긴 HUD 밖의 캔버스에 둔다. 비우면 건너뛸 수 없다")]
    [SerializeField] private UI_HoldToSkip _holdToSkip;

    private SpiderEliteMonster _spider;
    private Transform _focus;
    private SpiderRoarMouthVFX _roarMouthVfx;
    private TrackAsset _spiderTrack;
    private bool _isPlaying;
    private bool _isFrozen;
    // 상승(StartExit)을 이미 시작했는지. 그 전에 건너뛰면 상승 자세로 맞춘 뒤 낙하로 넘긴다
    private bool _hasStartedExit;
    private Coroutine _resumeRoutine;
    // 이름 띠는 HUD 캔버스(LumenHUD) 안에 있어, HUD를 숨기면(부모 CanvasGroup 알파 0) 같이 숨는다.
    // 중첩 Canvas라 ignoreParentGroups로는 빠져나오지 못하므로, 띄우는 동안만 연출용 오버레이 캔버스로 옮겼다가 되돌린다
    private Canvas _bannerCanvas;
    private Transform _bannerParent;
    private int _bannerSiblingIndex;

    public bool IsPlaying => _isPlaying;

    private void Awake()
    {
        if (_director == null)
        {
            _director = GetComponent<PlayableDirector>();
        }

        if (_director != null)
        {
            _director.playOnAwake = false;
            _director.stopped += HandleDirectorStopped;
        }

        SetCameraActive(false);
        SetSkipVisible(false);
    }

    private void OnDestroy()
    {
        if (_director != null)
        {
            _director.stopped -= HandleDirectorStopped;
        }
    }

    private void OnEnable()
    {
        SpiderEliteMonster.IntroStarted += HandleIntroStarted;
        SpiderEliteMonster.IntroAborted += HandleIntroAborted;
        if (_holdToSkip != null)
        {
            _holdToSkip.Completed.AddListener(Skip);
        }
    }

    private void OnDisable()
    {
        SpiderEliteMonster.IntroStarted -= HandleIntroStarted;
        SpiderEliteMonster.IntroAborted -= HandleIntroAborted;
        if (_holdToSkip != null)
        {
            _holdToSkip.Completed.RemoveListener(Skip);
        }

        if (_isPlaying)
        {
            EndCutscene(completeIntro: true);
        }
    }

    private void HandleIntroStarted(SpiderEliteMonster spider)
    {
        if (_isPlaying || _director == null || _director.playableAsset == null || _cutsceneCamera == null) return;

        _spiderTrack = FindTrack(_spiderTrackName);
        Animator spiderAnimator = spider.GetComponent<Animator>();
        if (_spiderTrack == null || spiderAnimator == null) return;

        spider.TakeOverIntro();
        _spider = spider;
        _isPlaying = true;
        _isFrozen = false;
        _hasStartedExit = false;

        // 카메라 궤도는 거미 기준(앞 = 거미가 바라보는 쪽)으로 만들어져 있으므로 연출 루트를 거미에 맞춘다
        Vector3 forward = Vector3.ProjectOnPlane(spider.transform.forward, Vector3.up);
        transform.SetPositionAndRotation(spider.transform.position,
            forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward) : Quaternion.identity);

        _focus = FindChild(spider.transform, _focusBoneName);
        if (_focus == null)
        {
            _focus = spider.transform;
        }

        if (_orbitCamera != null)
        {
            _orbitCamera.LookAt = _focus;
        }

        _director.SetGenericBinding(_spiderTrack, spiderAnimator);

        MatchMainCamera();
        SetCameraActive(true);

        SetGameplayHudVisible(false);
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.StopPlayerInput();
        }

        SetSkipVisible(true);
        _director.time = 0d;
        _director.Play();
    }

    private void HandleIntroAborted(SpiderEliteMonster spider)
    {
        if (!_isPlaying || spider != _spider) return;

        EndCutscene(completeIntro: false);
    }

    private void HandleDirectorStopped(PlayableDirector director)
    {
        FinishCutscene();
    }

    /// <summary>Timeline Signal용. 포효 순간 카메라를 흔든다.</summary>
    public void PlayRoarShake()
    {
        if (!_isPlaying || _impulseSource == null) return;

        _impulseSource.GenerateImpulseWithForce(_roarShakeForce);
    }

    /// <summary>Timeline Signal용. 포효하며 입을 벌리는 순간 주둥이에서 침이 튀고 주변 공기가 떨린다.</summary>
    public void PlayRoarMouthVfx()
    {
        if (!_isPlaying || _roarMouthVfxPrefab == null || _spider == null) return;

        Transform mouth = FindChild(_spider.transform, _mouthName);
        if (mouth == null) return;

        if (_roarMouthVfx == null)
        {
            // 연출 루트는 거미에 맞춰 옮겨지므로, 스케일 영향 없이 씬 루트에 둔다
            _roarMouthVfx = Instantiate(_roarMouthVfxPrefab);
            _roarMouthVfx.name = _roarMouthVfxPrefab.name;
        }

        _roarMouthVfx.Play(mouth, _focus);
    }

    /// <summary>
    /// Timeline Signal용. Timeline을 멈춰 카메라와 거미 애니메이션을 그 자세로 고정하고 이름 띠를 띄운다.
    /// 이름 띠가 다 사라지면 다시 재생한다 (띠를 띄울 수 없으면 _freezeFallbackDuration 뒤).
    /// </summary>
    public void FreezeOnRoar()
    {
        if (!_isPlaying || _isFrozen) return;

        SetDirectorSpeed(0d);
        _isFrozen = true;

        // 튄 침과 아지랑이도 그 자리에 멈춘다
        if (_roarMouthVfx != null)
        {
            _roarMouthVfx.Pause();
        }

        // 소개 연출이 있으면 보스 등장처럼 섬광 → 소개 이미지 + 이름 띠 → 섬광 뒤 다시 재생한다
        if (_introduceSequence != null)
        {
            _introduceSequence.Shown += HandleIntroduceShown;
            _introduceSequence.Finished += HandleIntroduceFinished;
            if (_introduceSequence.TryPlay()) return;

            UnsubscribeIntroduce();
        }

        if (!string.IsNullOrEmpty(_monsterName) && UI_MonsterNameBanner.HasInstance)
        {
            UI_MonsterNameBanner banner = UI_MonsterNameBanner.Instance;
            LiftBannerAboveHud(banner);

            if (banner.Play(_monsterName, _bannerHoldDuration, OnBannerHidden) > 0f) return;

            RestoreBanner();
        }

        _resumeRoutine = StartCoroutine(ResumeAfter(_freezeFallbackDuration));
    }

    /// <summary>Timeline Signal용. 상승을 시작한다. 시선을 고정해 거미가 화면 위로 빠져나가게 한다.</summary>
    public void StartExit()
    {
        if (!_isPlaying) return;

        _hasStartedExit = true;
        if (_orbitCamera != null)
        {
            _orbitCamera.LookAt = null;
        }

        if (_spider != null)
        {
            _spider.PlayIntroExit();
        }
    }

    /// <summary>
    /// Timeline Signal용. 연출을 마치고 거미를 등장 낙하로 넘긴다.
    /// Signal을 놓치거나 재생이 중간에 멈춰도 끝나도록 재생 종료 때도 부른다. 두 번째 호출부터는 무시한다.
    /// </summary>
    public void FinishCutscene()
    {
        if (!_isPlaying) return;

        EndCutscene(completeIntro: true);
    }

    /// <summary>
    /// 연출을 건너뛰고 거미를 바로 등장 낙하로 넘긴다. 건너뛰기 UI(ESC 길게 누르기)가 다 차면 부른다. 연출 중이 아니면 무시한다.
    /// 소개 연출의 시간 정지와 이름 띠를 정리하고, 아직 상승 전이면 Timeline이 끝까지 재생됐을 때와 같은 상승 자세로 맞춘다.
    /// </summary>
    public void Skip()
    {
        if (!_isPlaying) return;

        CancelIntroduceAndBanner();
        EndCutscene(completeIntro: true, playExit: !_hasStartedExit);
    }

    private void EndCutscene(bool completeIntro, bool playExit = false)
    {
        SpiderEliteMonster spider = _spider;

        _isPlaying = false;
        _isFrozen = false;
        _spider = null;
        _focus = null;
        SetSkipVisible(false);

        // 소개 연출 도중에 끝나도 이름 띠가 연출 자리에 남지 않게 한다 (소개 연출은 실제 시간으로 스스로 끝나며 게임 시간을 되돌린다)
        UnsubscribeIntroduce();
        RestoreBanner();

        if (_roarMouthVfx != null)
        {
            _roarMouthVfx.Stop();
        }

        if (_resumeRoutine != null)
        {
            StopCoroutine(_resumeRoutine);
            _resumeRoutine = null;
        }

        if (_director != null)
        {
            if (_director.state == PlayState.Playing)
            {
                _director.Stop();
            }

            if (_spiderTrack != null)
            {
                _director.SetGenericBinding(_spiderTrack, null);
            }
        }

        if (_orbitCamera != null)
        {
            _orbitCamera.LookAt = null;
        }

        SetCameraActive(false);

        SetGameplayHudVisible(true);
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.ResumePlayerInput();
        }

        // Timeline을 멈추고 거미 트랙 연결을 푼 뒤에 Animator를 상승 스테이트로 맞춰야 Timeline 출력에 덮이지 않는다
        if (playExit && spider != null)
        {
            spider.PlayIntroExit();
        }

        if (completeIntro && spider != null)
        {
            spider.CompleteIntro();
        }
    }

    // 건너뛸 때 진행 중인 소개 연출(섬광·소개 이미지·시간 정지)과 이름 띠를 끊는다
    private void CancelIntroduceAndBanner()
    {
        if (_introduceSequence != null)
        {
            UnsubscribeIntroduce();
            _introduceSequence.Cancel();
        }

        if (UI_MonsterNameBanner.HasInstance)
        {
            UI_MonsterNameBanner.Instance.Hide();
        }
    }

    private void SetSkipVisible(bool isVisible)
    {
        if (_holdToSkip != null)
        {
            _holdToSkip.gameObject.SetActive(isVisible);
        }
    }

    private void OnBannerHidden()
    {
        RestoreBanner();
        Resume();
    }

    // 소개 이미지가 뜬 순간(첫 섬광이 가장 밝을 때) 효과음을 내고, 이름 띠를 이미지 위로 옮겨 이미지가 보이는 동안 띄운다
    private void HandleIntroduceShown()
    {
        if (!_isPlaying) return;

        if (!string.IsNullOrEmpty(_introduceSfxKey))
        {
            SoundManager.PlayUiSfx(_introduceSfxKey);
        }

        if (string.IsNullOrEmpty(_monsterName) || !UI_MonsterNameBanner.HasInstance) return;

        UI_MonsterNameBanner banner = UI_MonsterNameBanner.Instance;
        LiftBannerAboveHud(banner);
        banner.Play(_monsterName, _introduceSequence.ShowDuration);
    }

    // 둘째 섬광이 덮은 순간 소개 연출이 시간을 되돌린다. 이름 띠를 지우고 제자리로 돌린 뒤 Timeline을 다시 재생한다
    private void HandleIntroduceFinished()
    {
        UnsubscribeIntroduce();

        if (UI_MonsterNameBanner.HasInstance)
        {
            UI_MonsterNameBanner.Instance.Hide();
        }

        RestoreBanner();
        Resume();
    }

    private void UnsubscribeIntroduce()
    {
        if (_introduceSequence == null) return;

        _introduceSequence.Shown -= HandleIntroduceShown;
        _introduceSequence.Finished -= HandleIntroduceFinished;
    }

    // 숨긴 HUD 아래에 있는 이름 띠를 HUD 위로 옮긴다.
    // 이름 띠 자리(_bannerSlot)가 있으면 그곳(소개 이미지 위·섬광 아래)으로, 없으면 HUD 위에 그리는 오버레이 캔버스로 옮긴다 (크기·배율은 원래 캔버스와 같게)
    private void LiftBannerAboveHud(UI_MonsterNameBanner banner)
    {
        if (_bannerSlot != null)
        {
            _bannerParent = banner.transform.parent;
            _bannerSiblingIndex = banner.transform.GetSiblingIndex();
            banner.transform.SetParent(_bannerSlot, false);
            return;
        }

        if (_gameplayHud == null || !banner.transform.IsChildOf(_gameplayHud.transform)) return;

        Canvas sourceCanvas = banner.GetComponentInParent<Canvas>();
        Canvas rootCanvas = sourceCanvas != null ? sourceCanvas.rootCanvas : null;
        if (rootCanvas == null) return;

        if (_bannerCanvas == null)
        {
            var canvasObject = new GameObject("SpiderIntro_BannerCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            _bannerCanvas = canvasObject.GetComponent<Canvas>();
            _bannerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (rootCanvas.TryGetComponent(out UnityEngine.UI.CanvasScaler sourceScaler))
            {
                scaler.uiScaleMode = sourceScaler.uiScaleMode;
                scaler.referenceResolution = sourceScaler.referenceResolution;
                scaler.screenMatchMode = sourceScaler.screenMatchMode;
                scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
                scaler.scaleFactor = sourceScaler.scaleFactor;
            }
        }

        _bannerCanvas.sortingOrder = rootCanvas.sortingOrder + 1;
        _bannerCanvas.gameObject.SetActive(true);

        _bannerParent = banner.transform.parent;
        _bannerSiblingIndex = banner.transform.GetSiblingIndex();
        banner.transform.SetParent(_bannerCanvas.transform, false);
    }

    // 이름 띠를 원래 HUD 자리로 되돌린다
    private void RestoreBanner()
    {
        if (_bannerParent == null) return;

        if (UI_MonsterNameBanner.HasInstance)
        {
            Transform banner = UI_MonsterNameBanner.Instance.transform;
            banner.SetParent(_bannerParent, false);
            banner.SetSiblingIndex(_bannerSiblingIndex);
        }

        _bannerParent = null;

        if (_bannerCanvas != null)
        {
            _bannerCanvas.gameObject.SetActive(false);
        }
    }

    private IEnumerator ResumeAfter(float delay)
    {
        yield return new WaitForSeconds(delay);

        _resumeRoutine = null;
        Resume();
    }

    private void Resume()
    {
        if (!_isPlaying || !_isFrozen) return;

        _isFrozen = false;
        SetDirectorSpeed(1d);

        if (_roarMouthVfx != null)
        {
            _roarMouthVfx.Resume();
        }
    }

    private void SetDirectorSpeed(double speed)
    {
        if (_director == null || !_director.playableGraph.IsValid()) return;

        _director.playableGraph.GetRootPlayable(0).SetSpeed(speed);
    }

    private TrackAsset FindTrack(string trackName)
    {
        if (!(_director.playableAsset is TimelineAsset timeline)) return null;

        foreach (TrackAsset track in timeline.GetOutputTracks())
        {
            if (track.name == trackName) return track;
        }

        return null;
    }

    // 플레이 카메라 위에 그리도록 깊이를 올리고, 후처리 설정을 맞춘다
    private void MatchMainCamera()
    {
        Camera main = CameraController.Instance != null ? CameraController.Instance.GetComponent<Camera>() : Camera.main;
        if (main == null) return;

        _cutsceneCamera.depth = main.depth + 1f;

        if (main.TryGetComponent(out UniversalAdditionalCameraData mainData)
            && _cutsceneCamera.TryGetComponent(out UniversalAdditionalCameraData cutsceneData))
        {
            cutsceneData.renderPostProcessing = mainData.renderPostProcessing;
            cutsceneData.antialiasing = mainData.antialiasing;
        }
    }

    private void SetCameraActive(bool isActive)
    {
        if (_cutsceneCamera != null)
        {
            _cutsceneCamera.gameObject.SetActive(isActive);
        }
    }

    private void SetGameplayHudVisible(bool isVisible)
    {
        if (_gameplayHud == null) return;

        _gameplayHud.alpha = isVisible ? 1f : 0f;
        _gameplayHud.interactable = isVisible;
        _gameplayHud.blocksRaycasts = isVisible;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        if (string.IsNullOrEmpty(childName)) return null;

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName) return child;
        }

        return null;
    }
}
