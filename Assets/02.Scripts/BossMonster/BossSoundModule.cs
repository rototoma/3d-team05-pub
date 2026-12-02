using UnityEngine;

/// <summary>
/// 보스의 행동·패턴 타이밍에 맞춰 효과음을 재생한다. 재생은 모두 SoundManager(키 → SoundLibrarySO)에 맡긴다.
///
/// 타이밍은 두 경로로 받는다. 사운드 키는 모두 이 컴포넌트의 인스펙터에서 관리한다.
///   클립 이벤트 : Function = OnSoundEvent, String = 사운드 ID (BossAnimationEventRelay가 전달). ID를 아래 표의 키로 바꿔 재생한다.
///                 Footstep(Walking), Turn(Left/Right Turn, Turn Around), DeathImpact(DeathMotion),
///                 SlamTelegraph(Slam Ver3 팔 들기), RushEndSwing(RushAttackEnd 팔 휘두르기)
///                 페이즈 전환은 VFX와 같은 OnFeedbackEvent(PhaseCharge / PhaseRelease)를 함께 받는다.
///                 사망 뒤에는 DeathImpact만 재생한다 (사망 크로스페이드 중 공격 클립의 소리가 나지 않게).
///   코드 알림   : 피격, 그로기 시작, 사망, 빛 스택 증가·빛 폭발, 내려찍기 충격, 돌진, 부채꼴 발사, 소환.
///                 피격음은 연타에 겹쳐 쌓이지 않도록 최소 간격 안의 피격에는 재생하지 않는다.
///                 빛 스택음은 스택이 실제로 늘었을 때만(최대치에서 더 맞으면 재생 안 함), 빛 폭발음은 쌓인 스택이 있을 때만 재생한다.
///
/// 돌진 반복음은 돌진이 끝나거나, 보스가 죽거나, 이 컴포넌트가 꺼지면 끈다.
/// 키를 비워 두면 그 소리는 재생하지 않는다.
/// </summary>
public class BossSoundModule : MonoBehaviour
{
    // 클립 OnSoundEvent의 String 파라미터 (사운드 ID)
    private const string FootstepId = "Footstep";
    private const string TurnId = "Turn";
    private const string DeathImpactId = "DeathImpact";
    private const string SlamTelegraphId = "SlamTelegraph";
    private const string RushEndSwingId = "RushEndSwing";

    // 클립 OnFeedbackEvent의 String 파라미터 (BossPhaseFeedback과 공유)
    private const string PhaseChargeFeedbackId = "PhaseCharge";
    private const string PhaseReleaseFeedbackId = "PhaseRelease";

    private const int SlamFinalHitIndex = 2;                          // 내려찍기 3타 (0부터)

    [Header("References")]
    [Tooltip("자식 모델(Animator)에 붙은 이벤트 전달 컴포넌트. 비어 있으면 보스 계층에서 찾는다")]
    [SerializeField] private BossAnimationEventRelay _eventRelay;
    [Tooltip("패턴들이 있는 오브젝트. 비워 두면 보스(BossController) 아래 전체에서 찾는다")]
    [SerializeField] private Transform _patternRoot;

    [Header("Movement (클립 이벤트)")]
    [Tooltip("ID Footstep: Walking 클립의 발 디딤")]
    [SerializeField] private string _footstepKey = "Boss_Footstep";
    [Tooltip("ID Turn: Left Turn / Right Turn / Turn Around 클립의 발 디딤")]
    [SerializeField] private string _turnKey = "Boss_Turn";
    [Tooltip("ID DeathImpact: DeathMotion 클립의 무릎 충격. 사망 뒤에도 재생한다")]
    [SerializeField] private string _deathImpactKey = "Boss_DeathImpact";
    [Tooltip("체력이 0이 되어 사망한 순간")]
    [SerializeField] private string _deathKey = "Boss_Death";

    [Header("Hit")]
    [Tooltip("피해를 받았을 때 (빛 폭발 피해 포함)")]
    [SerializeField] private string _hitKey = "Boss_Hit";
    [Tooltip("피격음 사이 최소 간격(초). 0이면 맞을 때마다 낸다")]
    [SerializeField, Min(0f)] private float _hitMinInterval = 0.3f;

    [Header("Light Stack")]
    [Tooltip("빛 공격으로 스택이 늘었을 때")]
    [SerializeField] private string _lightStackedKey = "Boss_LightStacked";
    [Tooltip("어둠 공격으로 쌓인 스택이 터졌을 때 (스택이 없으면 재생하지 않음)")]
    [SerializeField] private string _lightBurstKey = "Boss_LightBurst";

    [Header("Groggy / Phase")]
    [SerializeField] private string _groggyStartKey = "Boss_GroggyStart";
    [Tooltip("Phase2_Enter 클립의 OnFeedbackEvent PhaseCharge")]
    [SerializeField] private string _phaseChargeKey = "Boss_PhaseCharge";
    [Tooltip("Phase2_Enter 클립의 OnFeedbackEvent PhaseRelease")]
    [SerializeField] private string _phaseReleaseKey = "Boss_PhaseRelease";

    [Header("Slam")]
    [Tooltip("ID SlamTelegraph: Slam Ver3 클립에서 매 타 팔을 들 때")]
    [SerializeField] private string _slamTelegraphKey = "Boss_SlamTelegraph";
    [Tooltip("1·2타 충격")]
    [SerializeField] private string _slamImpactKey = "Boss_SlamImpact";
    [Tooltip("3타 충격")]
    [SerializeField] private string _slamFinalImpactKey = "Boss_SlamFinalImpact";

    [Header("Rush")]
    [Tooltip("돌진 준비 자세에 들어갈 때")]
    [SerializeField] private string _rushReadyKey = "Boss_RushReady";
    [Tooltip("준비를 마치고 달리기 시작할 때")]
    [SerializeField] private string _rushStartKey = "Boss_RushStart";
    [Tooltip("돌진하는 동안 반복")]
    [SerializeField] private string _rushLoopKey = "Boss_RushLoop";
    [Tooltip("ID RushEndSwing: RushAttackEnd 클립에서 팔을 휘두를 때")]
    [SerializeField] private string _rushEndSwingKey = "Boss_RushEndSwing";

    [Header("Spread")]
    [Tooltip("한 타의 구체를 쏠 때마다")]
    [SerializeField] private string _spreadFireKey = "Boss_SpreadFire";

    [Header("Summon")]
    [SerializeField] private string _summonCircleStartKey = "Boss_SummonCircleStart";
    [SerializeField] private string _summonStartKey = "Boss_SummonStart";
    [Tooltip("몬스터 한 마리가 나올 때마다")]
    [SerializeField] private string _summonMonsterSpawnedKey = "Boss_SummonMonsterSpawned";

    private BossStatus _status;
    private BossGroggyModule _groggy;
    private BossLightStackModule _lightStack;
    private BossPhaseControlModule _phaseControl;
    private BossSlamPattern[] _slamPatterns;
    private BossRushPattern[] _rushPatterns;
    private BossSpreadPattern[] _spreadPatterns;
    private BossSummonPattern[] _summonPatterns;
    private bool _isRushLoopPlaying;
    private int _lastLightStack;                                      // 스택 증가 판별용 직전 값
    private float _nextHitTime;                                       // 피격음 최소 간격용

    private void Awake()
    {
        BossController boss = GetComponentInParent<BossController>();
        if (boss == null)
        {
            Debug.LogError($"[{nameof(BossSoundModule)}] 부모에서 BossController를 찾을 수 없어 보스 효과음을 재생하지 않습니다.", this);
            enabled = false;
            return;
        }

        _status = boss.GetComponent<BossStatus>();
        _groggy = boss.GetComponent<BossGroggyModule>();
        _lightStack = boss.GetComponent<BossLightStackModule>();
        _phaseControl = boss.GetComponent<BossPhaseControlModule>();

        if (_eventRelay == null)
        {
            _eventRelay = boss.GetComponentInChildren<BossAnimationEventRelay>(true);
        }

        if (_eventRelay == null)
        {
            Debug.LogWarning($"[{nameof(BossSoundModule)}] BossAnimationEventRelay를 찾을 수 없어 클립 이벤트 효과음(발소리·사망·팔 들기·페이즈 전환)을 재생하지 않습니다.", this);
        }

        Transform patternRoot = _patternRoot != null ? _patternRoot : boss.transform;
        _slamPatterns = patternRoot.GetComponentsInChildren<BossSlamPattern>(true);
        _rushPatterns = patternRoot.GetComponentsInChildren<BossRushPattern>(true);
        _spreadPatterns = patternRoot.GetComponentsInChildren<BossSpreadPattern>(true);
        _summonPatterns = patternRoot.GetComponentsInChildren<BossSummonPattern>(true);
    }

    private void OnEnable()
    {
        Subscribe(true);
    }

    private void OnDisable()
    {
        Subscribe(false);
        StopRushLoop();
    }

    // 구독과 해제를 한 곳에서 맞춘다 (Awake가 실패해 비어 있는 참조는 건너뛴다)
    private void Subscribe(bool isSubscribing)
    {
        if (_eventRelay != null)
        {
            if (isSubscribing)
            {
                _eventRelay.SoundEventRaised += HandleSoundEvent;
                _eventRelay.FeedbackEventRaised += HandleFeedbackEvent;
            }
            else
            {
                _eventRelay.SoundEventRaised -= HandleSoundEvent;
                _eventRelay.FeedbackEventRaised -= HandleFeedbackEvent;
            }
        }

        if (_status != null)
        {
            if (isSubscribing)
            {
                _status.OnHit += HandleHit;
                _status.OnDied += HandleDied;
            }
            else
            {
                _status.OnHit -= HandleHit;
                _status.OnDied -= HandleDied;
            }
        }

        if (_groggy != null)
        {
            if (isSubscribing)
            {
                _groggy.OnGroggyStarted += HandleGroggyStarted;
            }
            else
            {
                _groggy.OnGroggyStarted -= HandleGroggyStarted;
            }
        }

        if (_lightStack != null)
        {
            if (isSubscribing)
            {
                _lastLightStack = _lightStack.LightStack;
                _lightStack.OnLightStackChanged += HandleLightStackChanged;
                _lightStack.OnLightBurst += HandleLightBurst;
            }
            else
            {
                _lightStack.OnLightStackChanged -= HandleLightStackChanged;
                _lightStack.OnLightBurst -= HandleLightBurst;
            }
        }

        SubscribeSlam(isSubscribing);
        SubscribeRush(isSubscribing);
        SubscribeSpread(isSubscribing);
        SubscribeSummon(isSubscribing);
    }

    private void SubscribeSlam(bool isSubscribing)
    {
        if (_slamPatterns == null) return;

        foreach (BossSlamPattern pattern in _slamPatterns)
        {
            if (isSubscribing)
            {
                pattern.AreaHit += HandleSlamHit;
            }
            else
            {
                pattern.AreaHit -= HandleSlamHit;
            }
        }
    }

    private void SubscribeRush(bool isSubscribing)
    {
        if (_rushPatterns == null) return;

        foreach (BossRushPattern pattern in _rushPatterns)
        {
            if (isSubscribing)
            {
                pattern.RushTelegraphStarted += HandleRushTelegraphStarted;
                pattern.RushStarted += HandleRushStarted;
                pattern.RushEnded += HandleRushEnded;
            }
            else
            {
                pattern.RushTelegraphStarted -= HandleRushTelegraphStarted;
                pattern.RushStarted -= HandleRushStarted;
                pattern.RushEnded -= HandleRushEnded;
            }
        }
    }

    private void SubscribeSpread(bool isSubscribing)
    {
        if (_spreadPatterns == null) return;

        foreach (BossSpreadPattern pattern in _spreadPatterns)
        {
            if (isSubscribing)
            {
                pattern.VolleyFired += HandleVolleyFired;
            }
            else
            {
                pattern.VolleyFired -= HandleVolleyFired;
            }
        }
    }

    private void SubscribeSummon(bool isSubscribing)
    {
        if (_summonPatterns == null) return;

        foreach (BossSummonPattern pattern in _summonPatterns)
        {
            if (isSubscribing)
            {
                pattern.SummonStarted += HandleSummonStarted;
                pattern.SpawningStarted += HandleSpawningStarted;
                pattern.MonsterSpawned += HandleMonsterSpawned;
            }
            else
            {
                pattern.SummonStarted -= HandleSummonStarted;
                pattern.SpawningStarted -= HandleSpawningStarted;
                pattern.MonsterSpawned -= HandleMonsterSpawned;
            }
        }
    }

    #region Handlers
    // 클립 이벤트의 String 파라미터(사운드 ID)를 키로 바꿔 재생한다
    private void HandleSoundEvent(AnimationEvent animationEvent)
    {
        string id = animationEvent.stringParameter;
        if (IsDead() && id != DeathImpactId) return;

        if (!TryGetClipEventKey(id, out string key))
        {
            string clipName = animationEvent.animatorClipInfo.clip != null ? animationEvent.animatorClipInfo.clip.name : "알 수 없음";
            Debug.LogWarning($"[{nameof(BossSoundModule)}] 클립 '{clipName}'의 OnSoundEvent ID '{id}'에 해당하는 사운드가 없습니다.", this);
            return;
        }

        Play(key);
    }

    private bool TryGetClipEventKey(string id, out string key)
    {
        switch (id)
        {
            case FootstepId:
                key = _footstepKey;
                return true;
            case TurnId:
                key = _turnKey;
                return true;
            case DeathImpactId:
                key = _deathImpactKey;
                return true;
            case SlamTelegraphId:
                key = _slamTelegraphKey;
                return true;
            case RushEndSwingId:
                key = _rushEndSwingKey;
                return true;
            default:
                key = null;
                return false;
        }
    }

    // 페이즈 전환 포효 클립의 연출 이벤트를 함께 받는다. 포효 중이 아닐 때 들어온 이벤트는 무시한다 (BossPhaseFeedback과 같은 조건)
    private void HandleFeedbackEvent(AnimationEvent animationEvent)
    {
        if (_phaseControl == null || !_phaseControl.IsInPhaseTransition) return;

        switch (animationEvent.stringParameter)
        {
            case PhaseChargeFeedbackId:
                Play(_phaseChargeKey);
                break;
            case PhaseReleaseFeedbackId:
                Play(_phaseReleaseKey);
                break;
        }
    }

    // 연타에 피격음이 겹쳐 쌓이지 않도록 최소 간격 안의 피격은 소리를 내지 않는다
    private void HandleHit(DamageInfo damageInfo)
    {
        if (Time.time < _nextHitTime) return;

        _nextHitTime = Time.time + _hitMinInterval;
        Play(_hitKey);
    }

    private void HandleDied()
    {
        StopRushLoop();
        Play(_deathKey);
    }

    private void HandleGroggyStarted()
    {
        Play(_groggyStartKey);
    }

    // 감소·초기화·최대치 축소로 줄어든 경우는 무시하고, 빛 공격으로 늘었을 때만 재생한다
    private void HandleLightStackChanged(int lightStack, int maxLightStack)
    {
        bool isStacked = lightStack > _lastLightStack;
        _lastLightStack = lightStack;

        if (!isStacked || IsDead()) return;

        Play(_lightStackedKey);
    }

    // BossLightStackModule은 소모한 스택이 1 이상일 때만 OnLightBurst를 호출한다. 여기서도 한 번 더 막는다
    private void HandleLightBurst(int consumedStack)
    {
        if (consumedStack <= 0) return;

        Play(_lightBurstKey);
    }

    private void HandleSlamHit(BossAreaTelegraph telegraph)
    {
        Play(telegraph.HitIndex >= SlamFinalHitIndex ? _slamFinalImpactKey : _slamImpactKey);
    }

    private void HandleRushTelegraphStarted(BossRushTelegraph telegraph)
    {
        Play(_rushReadyKey);
    }

    private void HandleRushStarted(Vector3 direction)
    {
        Play(_rushStartKey);

        if (string.IsNullOrEmpty(_rushLoopKey)) return;

        SoundManager.PlayLoopSfx(_rushLoopKey);
        _isRushLoopPlaying = true;
    }

    private void HandleRushEnded()
    {
        StopRushLoop();
    }

    private void HandleVolleyFired(int volleyIndex)
    {
        Play(_spreadFireKey);
    }

    private void HandleSummonStarted()
    {
        Play(_summonCircleStartKey);
    }

    private void HandleSpawningStarted()
    {
        Play(_summonStartKey);
    }

    private void HandleMonsterSpawned(Vector3 position)
    {
        Play(_summonMonsterSpawnedKey);
    }
    #endregion

    private void StopRushLoop()
    {
        if (!_isRushLoopPlaying) return;

        _isRushLoopPlaying = false;
        SoundManager.StopLoopSfx(_rushLoopKey);
    }

    private bool IsDead()
    {
        return _status != null && _status.IsDead;
    }

    private static void Play(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        SoundManager.PlaySfx(key);
    }
}
