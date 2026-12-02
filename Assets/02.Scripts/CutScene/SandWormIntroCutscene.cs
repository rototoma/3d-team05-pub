using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 샌드웜 엘리트(늪 스테이지 수호자) 등장 연출. 진행은 Timeline(SandWormIntro.playable)이 정한다.
/// 연출 루트는 맵 중앙 지면(등장 구멍)에 둔다.
/// - 시작: 샌드웜이 소환되면(SandWormEliteMonster.IntroStarted) 진행을 넘겨받고(TakeOverIntro) Timeline을 재생한다.
///   Timeline이 카메라(하늘에서 수직으로 내려다보며 시계 방향으로 천천히 회전, 땅 흔들림 노이즈, 솟구칠 때 하강)와
///   샌드웜 머리 목표점(WormHeadTarget : 땅속 → 구멍을 뚫고 카메라 쪽으로 솟구침 → 다시 구멍으로)을 함께 움직인다.
///   샌드웜 몸통은 절차적(DistantLands.Worm)이라 Animator가 없으므로, 이 컴포넌트가 매 프레임 머리 목표점 위치를 샌드웜에 넘긴다.
///   처음 _approachDuration 동안은 소환된 자리(땅속)에서 목표점으로 서서히 옮겨 가며 구멍 아래로 파고든다.
/// - Signal(Timeline → SignalReceiver → 아래 public 함수):
///   StartQuake     : 맵 전체에 흙먼지를 일으킨다
///   PlayBurst      : 머리가 땅을 뚫는 순간 큰 흙덩이 VFX와 카메라 흔들림
///   FreezeOnRoar   : Timeline을 멈추고 턱을 벌려 포효하며 이름 띠(LumenHUD_MonsterNameBanner)를 띄운다. 띠가 사라지면 다시 재생한다
///                    포효와 함께 주둥이에서 공기 충격파(화면 왜곡 링 + 아지랑이)가 터진다. 화면이 멈춰 있는 동안에도 퍼져 나간다
///   StopQuake      : 흙먼지를 그친다
///   FinishCutscene : 연출을 마치고(재생 종료 시에도 호출) 샌드웜을 첫 공격으로 넘긴다
/// 땅 뚫기·파고들기 흙 VFX와 효과음은 SandWormBurrowAttack이 머리가 지면을 지날 때 스스로 낸다.
/// - 건너뛰기: 연출 동안만 UI_HoldToSkip을 켜 두고, ESC를 끝까지 누르면 Skip()으로 바로 첫 공격으로 넘긴다.
/// </summary>
[DefaultExecutionOrder(-20)] // 샌드웜(SandWormBurrowAttack -10, Worm 0)보다 먼저 머리를 옮겨 같은 프레임에 몸통이 따라오게 한다
public class SandWormIntroCutscene : MonoBehaviour
{
    [Header("Timeline")]
    [SerializeField] private PlayableDirector _director;

    [Header("샌드웜 경로")]
    [Tooltip("Timeline이 움직이는 머리 목표점. 샌드웜 머리(NavTarget)가 이 위치를 따라간다")]
    [SerializeField] private Transform _headTarget;
    [Tooltip("소환된 자리에서 머리 목표점까지 땅속으로 옮겨 가는 시간(초). Timeline이 솟아오르기 시작하기 전에 끝나야 한다")]
    [SerializeField, Min(0.1f)] private float _approachDuration = 3.2f;

    [Header("Cinemachine")]
    [Tooltip("CinemachineBrain이 달린 컷신 전용 카메라. 평소에는 꺼 두고, 연출 동안만 켠다")]
    [SerializeField] private Camera _cutsceneCamera;
    [SerializeField] private CinemachineImpulseSource _impulseSource;
    [Tooltip("땅을 뚫고 나오는 순간의 흔들림 세기")]
    [SerializeField, Min(0f)] private float _burstShakeForce = 1.2f;
    [Tooltip("포효 흔들림 세기")]
    [SerializeField, Min(0f)] private float _roarShakeForce = 1.6f;

    [Header("VFX")]
    [Tooltip("맵 전체에 일어나는 흙먼지. 연출 루트(맵 중앙)의 자식으로 둔다")]
    [SerializeField] private ParticleSystem _quakeDust;
    [Tooltip("머리가 땅을 뚫는 순간 구멍에 생성할 흙덩이 VFX (재생이 끝나면 스스로 파괴되어야 한다)")]
    [SerializeField] private GameObject _burstVfxPrefab;
    [Tooltip("하늘에서도 잘 보이도록 흙덩이 VFX를 키우는 배율 (VFX의 Scaling Mode가 Hierarchy여야 한다)")]
    [SerializeField, Min(0.1f)] private float _burstVfxScale = 2.5f;

    [Header("포효 턱 벌리기")]
    [Tooltip("머리 본 아래에서 찾을 턱 본 이름들")]
    [SerializeField] private string[] _jawNames = { "Jaw 1", "Jaw 2", "Jaw 3", "Jaw 4" };
    [Tooltip("포효할 때 턱이 바깥으로 벌어지는 각도")]
    [SerializeField] private float _jawOpenAngle = 38f;
    [Tooltip("턱이 다 벌어지기(닫히기)까지의 시간(초)")]
    [SerializeField, Min(0.01f)] private float _jawOpenDuration = 0.12f;

    [Header("포효 충격파")]
    [Tooltip("포효할 때 주둥이에서 터지는 공기 충격파 (화면 왜곡 링 + 아지랑이). 루트 ParticleSystem을 Play(true)로 재생한다")]
    [SerializeField] private ParticleSystem _roarShockwavePrefab;
    [Tooltip("머리 본에서 입이 향하는 쪽으로 내미는 거리(m). 벌어진 턱 끝 근처에서 터지게 한다")]
    [SerializeField] private float _roarShockwaveForwardOffset = 2.5f;

    [Header("포효 정지 + 이름 띠")]
    [Tooltip("멈춘 순간 LumenHUD_MonsterNameBanner(UI_MonsterNameBanner)에 띄울 이름. 비우면 띄우지 않는다")]
    [SerializeField] private string _monsterName = "샌드웜";
    [Tooltip("이름 띠가 다 드러난 채 머무는 시간(초)")]
    [SerializeField, Min(0f)] private float _bannerHoldDuration = 1.8f;
    [Tooltip("이름 띠를 띄울 수 없을 때 멈춰 있는 시간(초)")]
    [SerializeField, Min(0f)] private float _freezeFallbackDuration = 2f;
    [Tooltip("켜면 이름 띠를 아래 색으로 띄운다. 끄면 이름 띠 프리팹의 기본 색(노랑)을 쓴다")]
    [SerializeField] private bool _useBannerColors = true;
    [Tooltip("주 띠 색. 샌드웜 메시의 보색 : 재질 색을 면적으로 평균한 색(#4E483F, 색상 37°)의 색상을 180° 돌린 217°에,\n" +
             "기본 띠(노랑)와 같은 채도·명도(0.95, 1)를 준 색")]
    [SerializeField] private Color _bannerBandColor = new Color(0.05f, 0.414f, 1f);
    [Tooltip("주 띠 아래 얇은 강조 띠 색. 기본 띠처럼 주 띠보다 짙게 보이도록 색상을 35° 더 돌린 남색 (채도 0.88, 명도 1)")]
    [SerializeField] private Color _bannerAccentColor = new Color(0.296f, 0.12f, 1f);

    [Header("소개 연출 (선택)")]
    [Tooltip("포효 정지 순간 재생할 소개 연출(섬광 + 소개 이미지). 비우면 이름 띠만 띄운다")]
    [SerializeField] private BossIntroduceSequence _introduceSequence;
    [Tooltip("소개 연출 동안 이름 띠를 옮겨 둘 자리. 소개 이미지와 섬광 사이에 둔다. 비우면 연출용 오버레이 캔버스를 만들어 옮긴다")]
    [SerializeField] private RectTransform _bannerSlot;
    [Tooltip("소개 이미지가 뜨는 순간(첫 섬광이 가장 밝을 때) 재생할 효과음 키. 게임 시간이 멈춘 동안이라 UI 효과음으로 낸다. 비우면 재생하지 않는다")]
    [SerializeField] private string _introduceSfxKey = "Monster_EliteIntroTing";
    [Tooltip("소개 이미지가 사라진 뒤에도 턱을 벌린 채 포효를 이어 가는 시간(초). 그동안 Timeline은 멈춰 있고 게임 시간은 흐른다")]
    [SerializeField, Min(0f)] private float _roarHoldAfterIntroduce = 1f;

    [Header("Gameplay")]
    [Tooltip("연출 동안 숨길 인게임 HUD의 CanvasGroup. 비우면 숨기지 않는다")]
    [SerializeField] private CanvasGroup _gameplayHud;

    [Header("Skip")]
    [Tooltip("연출 동안만 켜 두는 건너뛰기 UI(ESC 길게 누르기). 숨긴 HUD 밖의 캔버스에 둔다. 비우면 건너뛸 수 없다")]
    [SerializeField] private UI_HoldToSkip _holdToSkip;

    private SandWormEliteMonster _worm;
    private Transform _headBone;
    private ParticleSystem _roarShockwave;
    private Vector3 _headStart;
    private bool _isPlaying;
    private bool _isFrozen;
    private Coroutine _resumeRoutine;

    // 턱 본과 벌린 자세. 머리 본은 Worm이 매 프레임 돌리지만 턱 본은 건드리지 않으므로 로컬 회전만 바꾼다
    private Transform[] _jaws;
    private Quaternion[] _jawClosed;
    private Quaternion[] _jawOpened;
    private float _jawOpen;
    private float _jawOpenTarget;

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
        SandWormEliteMonster.IntroStarted += HandleIntroStarted;
        SandWormEliteMonster.IntroAborted += HandleIntroAborted;
        if (_holdToSkip != null)
        {
            _holdToSkip.Completed.AddListener(Skip);
        }
    }

    private void OnDisable()
    {
        SandWormEliteMonster.IntroStarted -= HandleIntroStarted;
        SandWormEliteMonster.IntroAborted -= HandleIntroAborted;
        if (_holdToSkip != null)
        {
            _holdToSkip.Completed.RemoveListener(Skip);
        }

        if (_isPlaying)
        {
            EndCutscene(completeIntro: true);
        }
    }

    // Timeline이 옮긴 머리 목표점을 샌드웜에 넘긴다. 처음에는 소환된 자리에서 목표점으로 서서히 옮겨 간다
    private void Update()
    {
        if (!_isPlaying || _worm == null || _headTarget == null) return;

        float approach = Mathf.SmoothStep(0f, 1f, (float)(_director.time / _approachDuration));
        _worm.SetIntroHeadPosition(Vector3.Lerp(_headStart, _headTarget.position, approach));
    }

    private void LateUpdate()
    {
        UpdateJaws();
    }

    private void HandleIntroStarted(SandWormEliteMonster worm)
    {
        if (_isPlaying || _director == null || _director.playableAsset == null || _cutsceneCamera == null || _headTarget == null) return;

        // 수직으로 솟아오르는 동안 몸통 등이 연출 루트의 앞쪽(카메라 화면 위쪽)을 보게 한다
        worm.TakeOverIntro(transform.position.y, transform.forward);
        _worm = worm;
        _headStart = worm.Burrow.HeadTargetPosition;
        _isPlaying = true;
        _isFrozen = false;

        _headBone = worm.Burrow.HeadBone;
        CacheJaws(_headBone);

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

    private void HandleIntroAborted(SandWormEliteMonster worm)
    {
        if (!_isPlaying || worm != _worm) return;

        EndCutscene(completeIntro: false);
    }

    private void HandleDirectorStopped(PlayableDirector director)
    {
        FinishCutscene();
    }

    /// <summary>Timeline Signal용. 땅이 흔들리며 맵 전체에 흙먼지가 일어난다.</summary>
    public void StartQuake()
    {
        if (!_isPlaying || _quakeDust == null) return;

        _quakeDust.Play(true);
    }

    /// <summary>Timeline Signal용. 흙먼지를 그친다 (남은 먼지는 서서히 가라앉는다).</summary>
    public void StopQuake()
    {
        if (_quakeDust != null)
        {
            _quakeDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    /// <summary>Timeline Signal용. 머리가 땅을 뚫는 순간 구멍에서 큰 흙덩이가 튀고 카메라가 흔들린다.</summary>
    public void PlayBurst()
    {
        if (!_isPlaying) return;

        if (_impulseSource != null)
        {
            _impulseSource.GenerateImpulseWithForce(_burstShakeForce);
        }

        if (_burstVfxPrefab != null)
        {
            // TODO : 오브젝트 풀링 적용
            GameObject vfx = Instantiate(_burstVfxPrefab, transform.position, Quaternion.LookRotation(transform.forward, Vector3.up));
            vfx.transform.localScale *= _burstVfxScale;
        }
    }

    /// <summary>
    /// Timeline Signal용. Timeline을 멈춰 카메라와 샌드웜을 그 자세로 고정하고, 턱을 벌려 포효하며 이름 띠를 띄운다.
    /// 이름 띠가 다 사라지면 다시 재생한다 (띠를 띄울 수 없으면 _freezeFallbackDuration 뒤).
    /// </summary>
    public void FreezeOnRoar()
    {
        if (!_isPlaying || _isFrozen) return;

        SetDirectorSpeed(0d);
        _isFrozen = true;

        _jawOpenTarget = 1f;
        if (_worm != null)
        {
            _worm.PlayIntroRoar();
        }

        PlayRoarShockwave();

        if (_impulseSource != null)
        {
            _impulseSource.GenerateImpulseWithForce(_roarShakeForce);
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

            float bannerDuration = _useBannerColors
                ? banner.Play(_monsterName, _bannerHoldDuration, _bannerBandColor, _bannerAccentColor, OnBannerHidden)
                : banner.Play(_monsterName, _bannerHoldDuration, OnBannerHidden);
            if (bannerDuration > 0f) return;

            RestoreBanner();
        }

        _resumeRoutine = StartCoroutine(ResumeAfter(_freezeFallbackDuration));
    }

    /// <summary>
    /// Timeline Signal용. 연출을 마치고 샌드웜을 첫 공격으로 넘긴다.
    /// Signal을 놓치거나 재생이 중간에 멈춰도 끝나도록 재생 종료 때도 부른다. 두 번째 호출부터는 무시한다.
    /// </summary>
    public void FinishCutscene()
    {
        if (!_isPlaying) return;

        EndCutscene(completeIntro: true);
    }

    /// <summary>
    /// 연출을 건너뛰고 샌드웜을 바로 첫 공격으로 넘긴다. 건너뛰기 UI(ESC 길게 누르기)가 다 차면 부른다. 연출 중이 아니면 무시한다.
    /// 소개 연출의 시간 정지와 이름 띠를 정리한 뒤 연출을 마친다.
    /// </summary>
    public void Skip()
    {
        if (!_isPlaying) return;

        if (_introduceSequence != null)
        {
            UnsubscribeIntroduce();
            _introduceSequence.Cancel();
        }

        if (UI_MonsterNameBanner.HasInstance)
        {
            UI_MonsterNameBanner.Instance.Hide();
        }

        EndCutscene(completeIntro: true);
    }

    private void EndCutscene(bool completeIntro)
    {
        SandWormEliteMonster worm = _worm;

        _isPlaying = false;
        _isFrozen = false;
        _worm = null;
        _headBone = null;
        SetSkipVisible(false);

        // 소개 연출 도중에 끝나도 이름 띠가 연출 자리에 남지 않게 한다 (소개 연출은 실제 시간으로 스스로 끝나며 게임 시간을 되돌린다)
        UnsubscribeIntroduce();

        if (_roarShockwave != null)
        {
            _roarShockwave.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (_resumeRoutine != null)
        {
            StopCoroutine(_resumeRoutine);
            _resumeRoutine = null;
        }

        RestoreBanner();
        StopQuake();
        ResetJaws();

        if (_director != null && _director.state == PlayState.Playing)
        {
            _director.Stop();
        }

        SetCameraActive(false);

        SetGameplayHudVisible(true);
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.ResumePlayerInput();
        }

        if (completeIntro && worm != null)
        {
            worm.CompleteIntro();
        }
    }

    // 벌어진 입 앞에서 공기 충격파를 터뜨린다. 링은 카메라를 향한 빌보드라 어느 각도에서 봐도 입을 중심으로 퍼진다
    private void PlayRoarShockwave()
    {
        if (_roarShockwavePrefab == null || _headBone == null) return;

        if (_roarShockwave == null)
        {
            // 연출 루트의 스케일·이동 영향 없이 씬 루트에 두고 재사용한다
            _roarShockwave = Instantiate(_roarShockwavePrefab);
            _roarShockwave.name = _roarShockwavePrefab.name;
        }

        Vector3 mouth = _headBone.position + _headBone.forward * _roarShockwaveForwardOffset;
        _roarShockwave.transform.SetPositionAndRotation(mouth, _headBone.rotation);
        _roarShockwave.Clear(true);
        _roarShockwave.Play(true);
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
        if (_useBannerColors)
        {
            banner.Play(_monsterName, _introduceSequence.ShowDuration, _bannerBandColor, _bannerAccentColor);
        }
        else
        {
            banner.Play(_monsterName, _introduceSequence.ShowDuration);
        }
    }

    // 둘째 섬광이 덮은 순간 소개 연출이 시간을 되돌린다. 이름 띠를 지우고 제자리로 돌린 뒤,
    // 이미지가 사라지자마자 땅으로 들어가지 않도록 잠시 더 포효하다가 Timeline을 다시 재생한다
    private void HandleIntroduceFinished()
    {
        UnsubscribeIntroduce();

        if (UI_MonsterNameBanner.HasInstance)
        {
            UI_MonsterNameBanner.Instance.Hide();
        }

        RestoreBanner();

        if (!_isPlaying) return;

        if (_roarHoldAfterIntroduce > 0f)
        {
            if (_resumeRoutine != null)
            {
                StopCoroutine(_resumeRoutine);
            }

            _resumeRoutine = StartCoroutine(ResumeAfter(_roarHoldAfterIntroduce));
            return;
        }

        Resume();
    }

    private void UnsubscribeIntroduce()
    {
        if (_introduceSequence == null) return;

        _introduceSequence.Shown -= HandleIntroduceShown;
        _introduceSequence.Finished -= HandleIntroduceFinished;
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
        _jawOpenTarget = 0f;
        SetDirectorSpeed(1d);
    }

    private void SetDirectorSpeed(double speed)
    {
        if (_director == null || !_director.playableGraph.IsValid()) return;

        _director.playableGraph.GetRootPlayable(0).SetSpeed(speed);
    }

    // 각 턱이 머리 중심축에서 바깥쪽(방사 방향)으로 젖혀지는 회전을 미리 구해 둔다
    private void CacheJaws(Transform head)
    {
        ResetJaws();
        _jaws = null;
        if (head == null || _jawNames == null) return;

        _jaws = new Transform[_jawNames.Length];
        _jawClosed = new Quaternion[_jawNames.Length];
        _jawOpened = new Quaternion[_jawNames.Length];

        for (int i = 0; i < _jawNames.Length; i++)
        {
            Transform jaw = FindChild(head, _jawNames[i]);
            _jaws[i] = jaw;
            if (jaw == null) continue;

            // 턱 본은 머리 본의 직계 자식이고, 본의 +Y가 턱 끝을 향한다. 머리 본의 +Z가 진행 방향(입이 향하는 쪽)이다
            Quaternion closed = jaw.localRotation;
            Vector3 tip = closed * Vector3.up;
            Vector3 radial = new Vector3(jaw.localPosition.x, jaw.localPosition.y, 0f);
            Vector3 axis = Vector3.Cross(tip, radial);

            _jawClosed[i] = closed;
            if (axis.sqrMagnitude < 1e-6f)
            {
                _jawOpened[i] = closed;
                continue;
            }

            Quaternion open = Quaternion.AngleAxis(_jawOpenAngle, axis.normalized);
            // 회전 방향(왼손 좌표계)을 확인해 턱 끝이 바깥으로 벌어지는 쪽을 고른다
            if (Vector3.Dot(open * tip, radial) < Vector3.Dot(tip, radial))
            {
                open = Quaternion.Inverse(open);
            }

            _jawOpened[i] = open * closed;
        }

        _jawOpen = 0f;
        _jawOpenTarget = 0f;
    }

    // Timeline이 멈춰 있어도 턱은 움직이도록 실제 시간으로 벌리고 닫는다
    private void UpdateJaws()
    {
        if (_jaws == null) return;

        _jawOpen = Mathf.MoveTowards(_jawOpen, _jawOpenTarget, Time.unscaledDeltaTime / _jawOpenDuration);
        float t = Mathf.SmoothStep(0f, 1f, _jawOpen);

        for (int i = 0; i < _jaws.Length; i++)
        {
            if (_jaws[i] != null)
            {
                _jaws[i].localRotation = Quaternion.Slerp(_jawClosed[i], _jawOpened[i], t);
            }
        }
    }

    private void ResetJaws()
    {
        if (_jaws == null) return;

        for (int i = 0; i < _jaws.Length; i++)
        {
            if (_jaws[i] != null)
            {
                _jaws[i].localRotation = _jawClosed[i];
            }
        }

        _jawOpen = 0f;
        _jawOpenTarget = 0f;
    }

    // 숨긴 HUD 아래에 있는 이름 띠를 HUD 위에 그리는 오버레이 캔버스로 옮긴다 (크기·배율은 원래 캔버스와 같게)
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
            var canvasObject = new GameObject("SandWormIntro_BannerCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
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
