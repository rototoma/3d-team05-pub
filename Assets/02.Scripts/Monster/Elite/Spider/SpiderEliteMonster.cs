using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

// 거미 엘리트 몬스터
// 공격 패턴 2개 (SpiderEliteDataSO에 연결)
//  - 도약 낙하 : 공중으로 뛰어올라 대상 위치에 떨어지며, 착지 지점 주변에 범위 피해
//  - 거미줄 발사 : 대상을 향해 거미줄 뭉치 투사체를 발사
// 추적 중 매 프레임 사거리·쿨타임을 만족하는 패턴을 찾고, 여러 개면 가중치로 하나를 고른다
// 다가가는 거리는 MonsterDataSO의 AttackRange, 패턴 사이 공통 최소 간격은 AttackCoolTime을 사용한다
// 선딜·후딜·사용 사거리·패턴별 쿨타임은 각 패턴 SO의 값을 사용한다
// 소환되면 거미줄 상승 없이 소환 지점 하늘에서 시작해 대상 위치로 도약 낙하(등장 낙하)한다
// 등장 포효를 켜면 그 전에 거미줄을 타고 내려와 포효(Roar) → 화면 위로 상승(WebPullUpFast)한 뒤 등장 낙하로 이어진다.
// 등장 포효 동안은 무적이다. 씬에 등장 연출 Timeline(SpiderIntroCutscene)이 있으면 IntroStarted를 받아
// TakeOverIntro()로 진행을 넘겨받고, Timeline이 끝나면 CompleteIntro()로 등장 낙하를 시작시킨다.
// 연출이 없는 씬에서는 클립 길이만큼 기다리며 Animator 스테이트로 직접 진행한다
[RequireComponent(typeof(NavMeshAgent))]
public class SpiderEliteMonster : Monster
{
    private const float LandingSampleDistance = 3f; // 착지 지점 근처에서 NavMesh 위치를 찾는 반경(m)

    /// <summary>등장 포효를 시작할 때 (거미줄을 타고 내려오기 시작). 연출이 진행을 넘겨받으려면 이 안에서 TakeOverIntro를 부른다.</summary>
    public static event Action<SpiderEliteMonster> IntroStarted;
    /// <summary>등장 포효가 중간에 끊겼을 때 (비활성화·풀 반환 등).</summary>
    public static event Action<SpiderEliteMonster> IntroAborted;

    [Tooltip("거미줄이 발사되는 위치. 비어 있으면 몬스터 위치에서 1m 위")]
    [SerializeField] private Transform _webMuzzle;

    [Header("등장 포효 (소환 직후, 등장 낙하 전)")]
    [Tooltip("켜면 소환 직후 거미줄을 타고 내려와 포효하고, 화면 위로 상승한 뒤 등장 낙하로 이어진다")]
    [SerializeField] private bool _playRoarIntro = true;
    [Tooltip("연출 Timeline이 없을 때: 포효(Roar) 클립 길이(초). Spider_Elite_Roar 228프레임 = 227/24초")]
    [SerializeField, Min(0f)] private float _introRoarDuration = 227f / 24f;
    [Tooltip("연출 Timeline이 없을 때: 상승(WebPullUpFast)을 시작해 다리 끝까지 화면 밖으로 나가기까지(초). 64프레임 = 63/24초. 이후 등장 낙하를 시작한다")]
    [SerializeField, Min(0f)] private float _introExitDuration = 63f / 24f;

    [Header("등장 낙하 (소환 직후 도약 낙하)")]
    [Tooltip("켜면 소환 직후 하늘에서 대상 위치로 도약 낙하하며 등장한다. 착지 범위·피해·경고 표시는 도약 낙하 패턴 값을 사용한다")]
    [SerializeField] private bool _playSpawnEntrance = true;
    [Tooltip("등장 낙하 때 루트를 소환 지점보다 추가로 띄울 높이(m).\n" +
             "낙하 클립(Spider_AerialDrop_Attack)이 이미 몸통을 루트 위 약 17m에서 떨어뜨리므로 보통 0으로 둔다.\n" +
             "값을 주면 클립 높이 위에 더해져 몸통이 화면 위로 벗어난다 (15면 몸통이 약 32m에서 시작)")]
    [SerializeField, Min(0f)] private float _entranceHeight = 0f;
    [Tooltip("하늘에서 착지하기까지 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _entranceFallTime = 1.2f;

    [Header("카메라 흔들림")]
    [Tooltip("도약 낙하(등장 낙하 포함)로 땅에 착지할 때의 카메라 흔들림")]
    [SerializeField] private MonsterCameraShake _landingShake = new MonsterCameraShake(0.25f, 0.4f, 6f, 25f);

    private readonly Dictionary<EliteAttackPatternSO, float> _patternReadyTimes = new Dictionary<EliteAttackPatternSO, float>(); // 패턴을 다시 쓸 수 있는 시각
    private readonly List<EliteAttackPatternSO> _candidates = new List<EliteAttackPatternSO>(2);

    private EliteAttackPatternSO _currentPattern; // 이번 공격에 쓰는 패턴. 공격 상태가 아니면 null
    private CircleAoEIndicator _landingIndicator;

    // 도약 낙하 진행 상태
    private Vector3 _jumpStart;
    private Vector3 _landingPoint;
    private Vector3 _groundFallback; // 착지 지점을 찾지 못하거나 공중에서 끊겼을 때 내려놓을 지면 위치 (패턴 시작 지점)
    private float _airTimer;
    private bool _isAirborne;
    // 도약 낙하 진행 중 (거미줄 상승 WebPullUp → 낙하 공격 AerialDrop, 착지 후 정리 동작까지).
    // 이 동안은 피해를 받지 않고 체력바도 띄우지 않는다
    private bool _isJumpSlamming;
    // 이번 도약 낙하가 소환 직후의 등장 낙하인지. 착지(또는 중단)로 공격 상태를 벗어나면 꺼진다
    private bool _isEntrance;
    // 등장 포효(내려와 포효 → 상승) 진행 중
    private bool _isIntroPlaying;
    // 등장 연출(Timeline)이 진행을 넘겨받았는지
    private bool _isIntroDrivenExternally;
    private Coroutine _introRoutine;

    private SpiderEliteDataSO SpiderData => Data as SpiderEliteDataSO;
    private SpiderEliteFeedback SpiderFeedback => Feedback as SpiderEliteFeedback;

    // 도약 낙하 패턴과 등장 포효가 진행되는 동안 무적
    public bool IsInvulnerable => _isJumpSlamming || _isIntroPlaying;
    public bool IsIntroPlaying => _isIntroPlaying;

    // 피격 모션이 없는 몬스터다. 맞아도 피격 경직(DamagedState)으로 넘어가지 않아 추적·공격이 끊기지 않는다
    public override bool HasSuperArmor => true;

    // 등장 낙하는 거미줄 상승(선딜) 없이 바로 낙하한다
    public override float AttackWindUpTime
    {
        get
        {
            if (_isEntrance) return 0f;

            return _currentPattern != null ? _currentPattern.WindUpTime : base.AttackWindUpTime;
        }
    }
    public override float AttackRecoveryTime => _currentPattern != null ? _currentPattern.RecoveryTime : base.AttackRecoveryTime;

    protected override void Init()
    {
        _currentPattern = null;
        _isAirborne = false;
        _isJumpSlamming = false;
        _isEntrance = false;
        _patternReadyTimes.Clear();

        if (SpiderData == null)
        {
            Debug.LogError($"{name}의 Data가 SpiderEliteDataSO가 아닙니다.", this);
        }

        base.Init();

        // 등장 포효가 있으면 먼저 거미줄을 타고 내려와 포효하고, 끝난 뒤 등장 낙하로 넘어간다
        if (_playRoarIntro && SpiderFeedback != null)
        {
            StopRoarIntro(notify: false);
            _introRoutine = StartCoroutine(RoarIntroRoutine());
            return;
        }

        // 추적을 시작하기 전에 바로 등장 낙하로 넘어간다 (지면에 서 있는 모습이 보이지 않도록 같은 프레임에 시작)
        TryStartEntrance();
    }

    // 소환 지점 하늘에서 대상 위치로 도약 낙하하며 등장한다. 시작하지 못하면 false
    private bool TryStartEntrance()
    {
        if (!_playSpawnEntrance || SpiderData == null || SpiderData.JumpSlam == null || Target == null) return false;

        _isEntrance = true;
        _currentPattern = SpiderData.JumpSlam;
        ChangeState(AttackState);
        return true;
    }

    // 거미줄을 타고 내려와 포효(Roar) → 화면 위로 상승(WebPullUpFast) → 등장 낙하.
    // 이동을 멈추고(IdleState) 무적으로 둔다. 연출 Timeline이 넘겨받으면 CompleteIntro가 불릴 때까지 기다린다
    private IEnumerator RoarIntroRoutine()
    {
        _isIntroPlaying = true;
        _isIntroDrivenExternally = false;
        ChangeState(IdleState);

        if (HpBarManager.Instance != null)
        {
            HpBarManager.Instance.Release(this);
        }

        SpiderFeedback.PlayIntroRoar();
        IntroStarted?.Invoke(this);

        if (_isIntroDrivenExternally)
        {
            _introRoutine = null;
            yield break;
        }

        // 연출이 없는 씬 : 클립 길이만큼 기다리며 직접 진행한다
        yield return new WaitForSeconds(_introRoarDuration);

        SpiderFeedback.PlayIntroExit();

        yield return new WaitForSeconds(_introExitDuration);

        _introRoutine = null;
        CompleteIntro();
    }

    /// <summary>IntroStarted 안에서 부른다. 이후 진행(애니메이션·카메라)은 부른 쪽(Timeline)이 맡고, 끝나면 CompleteIntro를 불러야 한다.</summary>
    public void TakeOverIntro()
    {
        if (_isIntroPlaying)
        {
            _isIntroDrivenExternally = true;
        }
    }

    /// <summary>포효가 끝나 화면 위로 상승하기 시작한다. Animator도 상승 스테이트로 맞춰 둔다 (Timeline이 끝난 뒤 이어지는 자세).</summary>
    public void PlayIntroExit()
    {
        if (_isIntroPlaying && SpiderFeedback != null)
        {
            SpiderFeedback.PlayIntroExit();
        }
    }

    /// <summary>등장 포효를 마치고 등장 낙하로 넘어간다. 두 번째 호출부터는 무시한다.</summary>
    public void CompleteIntro()
    {
        if (!_isIntroPlaying) return;

        _isIntroPlaying = false;
        _isIntroDrivenExternally = false;

        // 등장 낙하가 꺼져 있거나 시작할 수 없으면 IK 걷기로 돌아와 바로 추적한다
        if (!TryStartEntrance())
        {
            SpiderFeedback.StopPatternAnimation();
            ChangeState(TrackingState);
        }
    }

    // 등장 포효를 중단한다. notify면 연출에도 끊겼다고 알린다
    private void StopRoarIntro(bool notify)
    {
        if (_introRoutine != null)
        {
            StopCoroutine(_introRoutine);
            _introRoutine = null;
        }

        if (!_isIntroPlaying) return;

        _isIntroPlaying = false;
        _isIntroDrivenExternally = false;
        if (notify)
        {
            IntroAborted?.Invoke(this);
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        StopRoarIntro(notify: true);
        HideLandingIndicator();
    }

    private void OnDestroy()
    {
        if (_landingIndicator != null)
        {
            Destroy(_landingIndicator.gameObject);
        }
    }

    // 올라가는 중(무적)에는 피해·빛 스택·피격 반응을 모두 무시한다 (플레이어 무적과 같은 Miss 처리)
    public override DamageResult TakeDamage(DamageInfo damageInfo)
    {
        if (IsInvulnerable) return DamageResult.Miss;

        return base.TakeDamage(damageInfo);
    }

    // 공통 최소 간격이 지났으면 사거리·쿨타임을 만족하는 패턴 중 가중치로 하나를 고른다
    public override bool TrySelectAttack()
    {
        _currentPattern = null;

        if (!IsAttackReady || SpiderData == null || Target == null) return false;
        // 절벽 링크를 타고 오르내리는 중(SpiderCliffClimber)에는 위치를 직접 옮기는 패턴을 시작하지 않는다
        if (Agent.enabled && Agent.isOnNavMesh && Agent.isOnOffMeshLink) return false;

        float distance = GetHorizontalDistance(Target.position);

        _candidates.Clear();
        AddIfUsable(SpiderData.JumpSlam, distance);
        AddIfUsable(SpiderData.WebShot, distance);

        _currentPattern = PickByWeight(_candidates);
        return _currentPattern != null;
    }

    // 공통 최소 간격(AttackCoolTime)과 고른 패턴의 쿨타임을 함께 시작한다
    public override void StartAttackCooldown()
    {
        base.StartAttackCooldown();

        if (_currentPattern != null)
        {
            _patternReadyTimes[_currentPattern] = Time.time + _currentPattern.CoolTime;
        }
    }

    // 패턴별 사거리·쿨타임으로 다음 공격을 고르므로 기다리지 않고 기존 추적 흐름을 따른다
    public override bool ShouldWaitForAttack()
    {
        return false;
    }

    public override void OnAttackStart()
    {
        if (_currentPattern is JumpSlamPatternSO jumpSlam)
        {
            _airTimer = 0f;
            _isAirborne = false;
            _isJumpSlamming = true;
            _groundFallback = transform.position;
            _landingPoint = FindLandingPoint();

            // 이미 떠 있던 체력바를 내린다. 패턴 동안은 무적이라 피격으로 다시 뜨지 않는다
            if (HpBarManager.Instance != null)
            {
                HpBarManager.Instance.Release(this);
            }

            if (_isEntrance)
            {
                // 거미줄 상승을 건너뛰고 바로 낙하를 시작한다. 공중 높이는 낙하 클립이 몸통 위치로 만든다
                BeginAirborne(jumpSlam, transform.position + Vector3.up * _entranceHeight);
            }
            else if (SpiderFeedback != null)
            {
                SpiderFeedback.PlayJumpSlam();
            }
        }
        else if (_currentPattern is WebShotPatternSO)
        {
            if (SpiderFeedback != null)
            {
                SpiderFeedback.PlayWebShot();
            }
        }
    }

    // 선딜(거미줄을 타고 올라가는 동안) 동안 착지 지점이 대상을 따라간다. 낙하를 시작하는 순간 위치가 정해진다
    // (TrackTargetInAir가 꺼져 있으면 고정). 경고 표시는 낙하가 시작될 때 띄운다
    public override void OnAttackWindUp(float progress)
    {
        if (!(_currentPattern is JumpSlamPatternSO)) return;

        _landingPoint = FindLandingPoint();
    }

    public override bool UpdateAttackActive()
    {
        if (_currentPattern is JumpSlamPatternSO jumpSlam)
        {
            return UpdateJumpSlam(jumpSlam);
        }

        PerformAttack();
        return true;
    }

    // 도약 낙하는 착지 순간, 거미줄은 선딜이 끝난 순간 호출된다
    public override void PerformAttack()
    {
        if (_currentPattern is JumpSlamPatternSO jumpSlam)
        {
            HitLanding(jumpSlam);
        }
        else if (_currentPattern is WebShotPatternSO webShot)
        {
            FireWeb(webShot);
        }
    }

    // 피격·사망으로 공격이 끊겨도 호출된다. 공중에서 끊기면 그 자리 아래 바닥으로 내려놓는다
    public override void OnAttackExit()
    {
        _isJumpSlamming = false;
        _isEntrance = false;

        if (_isAirborne)
        {
            Vector3 groundPoint = NavMesh.SamplePosition(transform.position, out NavMeshHit hit, LandingSampleDistance * 4f, Agent.areaMask)
                ? hit.position
                : _groundFallback;
            EndAirborne(groundPoint);
        }

        HideLandingIndicator();

        if (SpiderFeedback != null)
        {
            SpiderFeedback.StopPatternAnimation();
        }

        _currentPattern = null;
    }

    // 출발 지점 → 착지 지점을 포물선으로 이동한다. 이동 중에는 NavMeshAgent가 위치를 덮어쓰지 않도록 끊어 둔다
    private bool UpdateJumpSlam(JumpSlamPatternSO jumpSlam)
    {
        // 등장 낙하는 OnAttackStart에서 이미 하늘에서 체공을 시작했다
        if (!_isAirborne)
        {
            BeginAirborne(jumpSlam, transform.position);
        }

        _airTimer += Time.deltaTime;

        if (jumpSlam.TrackTargetInAir)
        {
            _landingPoint = FindLandingPoint();
        }

        float t = Mathf.Clamp01(_airTimer / GetAirTime(jumpSlam));
        // 수평 이동은 체공 초반(TravelPortion)에 끝내고, 나머지 시간은 착지 지점 위에서 수직으로 떨어진다
        float travel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / jumpSlam.TravelPortion));
        Vector3 position = Vector3.Lerp(_jumpStart, _landingPoint, travel);

        if (_isEntrance)
        {
            // 하늘에서 시작하므로 뛰어오르는 포물선 없이 점점 빨라지며 떨어진다
            position.y = Mathf.Lerp(_jumpStart.y, _landingPoint.y, t * t);
        }
        else
        {
            position.y += jumpSlam.JumpHeight * 4f * t * (1f - t);
        }

        transform.position = position;

        UpdateLandingIndicator(t);

        if (t < 1f) return false;

        EndAirborne(_landingPoint);
        HideLandingIndicator();

        if (SpiderFeedback != null)
        {
            SpiderFeedback.OnJumpSlamLanded();
        }

        PerformAttack();
        return true;
    }

    // startPosition에서 체공을 시작한다. NavMeshAgent가 위치를 덮어쓰지 않도록 먼저 끊은 뒤 옮긴다
    private void BeginAirborne(JumpSlamPatternSO jumpSlam, Vector3 startPosition)
    {
        _isAirborne = true;
        _airTimer = 0f;
        Agent.updatePosition = false;
        _jumpStart = startPosition;
        transform.position = startPosition;
        ShowLandingIndicator(jumpSlam);

        if (SpiderFeedback != null)
        {
            SpiderFeedback.PlayJumpSlamDrop(GetAirTime(jumpSlam));
        }
    }

    private float GetAirTime(JumpSlamPatternSO jumpSlam)
    {
        return _isEntrance ? _entranceFallTime : jumpSlam.AirTime;
    }

    private void EndAirborne(Vector3 groundPoint)
    {
        _isAirborne = false;
        Agent.updatePosition = true;
        Agent.Warp(groundPoint);
    }

    // 착지 지점 주변(수평 거리 LandingRadius 안)의 대상에게 피해
    private void HitLanding(JumpSlamPatternSO jumpSlam)
    {
        if (jumpSlam.LandingVfxPrefab != null)
        {
            // TODO : 오브젝트 풀링 적용
            Instantiate(jumpSlam.LandingVfxPrefab, transform.position, Quaternion.identity);
        }

        _landingShake.Play(transform.position);

        if (Target == null) return;
        if (GetHorizontalDistance(Target.position) > jumpSlam.LandingRadius) return;

        IDamageable damageable = Target.GetComponentInParent<IDamageable>();

        if (damageable == null) return;

        damageable.TakeDamage(new DamageInfo((int)(Damage * jumpSlam.DamageRate), attacker: gameObject));
    }

    // 대상을 향해 거미줄 뭉치를 쏜다. 명중 여부는 투사체가 판정
    private void FireWeb(WebShotPatternSO webShot)
    {
        if (Target == null) return;

        if (webShot.ProjectilePrefab == null)
        {
            Debug.LogWarning($"{name}의 거미줄 패턴에 투사체 프리팹이 연결되지 않았습니다.", this);
            return;
        }

        Vector3 origin = _webMuzzle != null ? _webMuzzle.position : transform.position + Vector3.up;
        Vector3 aimPoint = Target.position + Vector3.up * webShot.AimHeight;

        // TODO : 오브젝트 풀링 적용
        WebProjectile projectile = Instantiate(webShot.ProjectilePrefab, origin, Quaternion.identity);
        projectile.Launch(aimPoint - origin, webShot.ProjectileSpeed, (int)(Damage * webShot.DamageRate), gameObject);
    }

    private void AddIfUsable(EliteAttackPatternSO pattern, float distance)
    {
        if (pattern == null || !pattern.IsInRange(distance)) return;
        if (_patternReadyTimes.TryGetValue(pattern, out float readyTime) && Time.time < readyTime) return;

        _candidates.Add(pattern);
    }

    private static EliteAttackPatternSO PickByWeight(List<EliteAttackPatternSO> candidates)
    {
        float totalWeight = 0f;
        foreach (EliteAttackPatternSO pattern in candidates)
        {
            totalWeight += pattern.Weight;
        }

        if (totalWeight <= 0f) return null;

        float pick = Random.Range(0f, totalWeight);
        foreach (EliteAttackPatternSO pattern in candidates)
        {
            pick -= pattern.Weight;
            if (pick <= 0f) return pattern;
        }

        return candidates[candidates.Count - 1];
    }

    // 대상 발밑에서 가장 가까운 NavMesh 위치. 찾지 못하면 패턴을 시작한 지면 위치
    // (공중에서 다시 계산될 수 있으므로 현재 위치를 쓰면 허공에 착지한다)
    private Vector3 FindLandingPoint()
    {
        if (Target != null
            && NavMesh.SamplePosition(Target.position, out NavMeshHit hit, LandingSampleDistance, Agent.areaMask))
        {
            return hit.position;
        }

        return _groundFallback;
    }

    private float GetHorizontalDistance(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    // 몬스터가 이동해도 경고 표시가 따라가지 않도록 씬 루트에 생성
    private void ShowLandingIndicator(JumpSlamPatternSO jumpSlam)
    {
        if (_landingIndicator == null)
        {
            if (jumpSlam.IndicatorPrefab == null) return;

            _landingIndicator = Instantiate(jumpSlam.IndicatorPrefab);
            _landingIndicator.name = $"{name}_LandingIndicator";
            _landingIndicator.gameObject.SetActive(false);
        }

        _landingIndicator.Show(_landingPoint, jumpSlam.LandingRadius);
    }

    // progress : 체공(낙하) 진행도. 낙하가 시작될 때 0, 착지하는 순간 1까지 채운다
    private void UpdateLandingIndicator(float progress)
    {
        if (_landingIndicator == null || !_landingIndicator.IsShowing) return;

        _landingIndicator.transform.position = _landingPoint;
        _landingIndicator.SetProgress(progress);
    }

    private void HideLandingIndicator()
    {
        if (_landingIndicator != null)
        {
            _landingIndicator.Hide();
        }
    }
}
