using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 돌진: 제자리에서 대상을 조준한 뒤, 정면으로 정해진 거리만큼 빠르게 직진한다.
//
// 단계는 클립 이벤트가 아니라 시간·거리로 진행한다.
//   Ready : ReadyDuration 동안 대상 쪽으로 회전한다.            (RushReadyStart → Rush Ready Loop)
//   Rush  : 시작할 때의 정면 방향으로 RushDistance만큼 직진한다. (RushAttackLoop) 방향은 바꾸지 않는다.
//           NavMesh 경계 등에 막혀 더 나아가지 못하면 남은 거리를 버리고 마무리로 넘어간다.
//           돌진 중 접촉한 대상은 돌진 한 번에 한 번만 피해를 받는다.
//   End   : 마무리 클립(SO의 Clip, RushAttackEnd)이 끝나면 Finish한다.클립에 OnPatternEnd 이벤트가 있으면 그때 끝난다.
//
// 경고(BossRushTelegraph): 준비 State에 들어가면 RushTelegraphStarted를 알린다. 준비 중에는 보스 위치·방향을 따라가며 채워지고,
//   돌진을 시작하면 그 자리에 고정된다. 돌진 이동이 끝나거나(End 진입) 패턴이 취소·종료되면 RushTelegraphEnded를 알린다.
//   범위는 돌진 중 접촉 판정이 닿는 영역이다. 길이 = 돌진 거리 + 판정 중심 앞쪽 오프셋 + 판정 반경, 폭 = 판정 반경 × 2.
//
// 돌진 알림: 실제로 달리기 시작할 때(Rush 진입) RushStarted(돌진 방향)를 알린다. 돌진 이동이 끝나거나(End 진입)
//   돌진 도중 패턴이 취소·종료되면 RushEnded를 한 번 알린다. 보스 VFX 컨트롤러(BossRushVFX)가 구독해 돌진 이펙트를 켜고 끈다.
//
// 행동 속도 배율(BossStatus.ActionSpeedMultiplier, 2페이즈 ×1.2)을 패턴 시작 시 읽어 적용한다.
//   조준 시간 ÷ 배율, 조준 회전 속도 × 배율, 돌진 속도 × 배율 (돌진 거리는 그대로라 시간만 짧아진다).
//   애니메이션 재생 속도는 애니메이터의 ActionSpeedMultiplier 파라미터를 각 돌진 State의 Speed Multiplier로 연결해 맞춘다.
public class BossRushPattern : BossPatternBase
{
    private enum Phase
    {
        Ready,
        Rush,
        End
    }

    [SerializeField] private BossRushPatternSO _data;

    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
    private readonly BossRushTelegraph _telegraph = new BossRushTelegraph();

    private int _readyStateHash;
    private int _rushTriggerHash;
    private int _endTriggerHash;

    private Phase _phase;
    private bool _isReadyAnimStarted;
    private float _readyTimer;
    private float _traveledDistance;
    private Vector3 _rushDirection;
    private float _actionSpeedMultiplier = 1f;   // 패턴 시작 시 고정한 행동 속도 배율 (패턴 도중에는 페이즈가 바뀌지 않는다)
    private bool _isRushNotified;                // RushStarted를 알린 뒤 아직 RushEnded를 알리지 않았으면 true

    #region Properties

    public override BossPatternSO Data => _data;
    public BossRushTelegraph Telegraph => _telegraph;

    #endregion

    // 돌진 경고 알림. 보스 VFX 컨트롤러가 구독해 직사각형 경고 VFX를 띄우고 거둔다.
    public event Action<BossRushTelegraph> RushTelegraphStarted;
    public event Action<BossRushTelegraph> RushTelegraphEnded;

    // 돌진 알림. 달리기를 시작할 때 돌진 방향(수평, 정규화)을 넘기고, 돌진 이동이 끝나면 RushEnded를 알린다.
    public event Action<Vector3> RushStarted;
    public event Action RushEnded;

    protected override bool OnInitialize()
    {
        if (string.IsNullOrEmpty(_data.RushTrigger) || string.IsNullOrEmpty(_data.EndTrigger))
        {
            Debug.LogError($"[{nameof(BossRushPattern)}] {_data.name}의 Rush / End 트리거 이름이 비어 있습니다.", this);
            return false;
        }

        _readyStateHash = string.IsNullOrEmpty(_data.ReadyStateName) ? 0 : Animator.StringToHash(_data.ReadyStateName);
        _rushTriggerHash = Animator.StringToHash(_data.RushTrigger);
        _endTriggerHash = Animator.StringToHash(_data.EndTrigger);

        float expected = _data.ExpectedActionDuration + _data.Clip.length;
        if (_data.MaxDuration < expected)
        {
            Debug.LogWarning(
                $"[{nameof(BossRushPattern)}] {_data.name}의 MaxDuration({_data.MaxDuration:F2}s)이 예상 소요 시간({expected:F2}s)보다 짧아 돌진 도중 강제 종료될 수 있습니다.",
                this);
        }

        return true;
    }

    protected override void OnBegin()
    {
        boss.Movement.StopImmediately(); // 추적 중 바로 패턴에 들어오면 감속하며 미끄러지지 않게 한다
        _phase = Phase.Ready;
        _isReadyAnimStarted = _readyStateHash == 0;
        _readyTimer = 0f;
        _traveledDistance = 0f;
        _actionSpeedMultiplier = boss.Status.ActionSpeedMultiplier;
        _hitTargets.Clear();
    }

    protected override void OnTick()
    {
        switch (_phase)
        {
            case Phase.Ready:
                TickReady();
                break;
            case Phase.Rush:
                TickRush();
                break;
            case Phase.End:
                TickEnd();
                break;
        }
    }

    protected override void OnCancel()
    {
        boss.Movement.Stop();
        ResetPhaseTriggers();
        EndTelegraph();
        NotifyRushEnded();
    }

    protected override void OnFinish()
    {
        boss.Movement.Stop();
        ResetPhaseTriggers();
        EndTelegraph();
        NotifyRushEnded();
    }

    #region Phases

    private void TickReady()
    {
        if (boss.Target != null)
        {
            Vector3 direction = boss.Target.position - boss.transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                boss.Movement.RotateTowardsRotation(Quaternion.LookRotation(direction), _data.ReadyTurnSpeed * _actionSpeedMultiplier);
            }
        }

        // 걷기 → Idle → 준비 State로 넘어오는 동안은 준비 시간을 세지 않는다 (준비 동작이 n초 동안 보이도록)
        if (!_isReadyAnimStarted)
        {
            _isReadyAnimStarted = IsInAnimatorState(_readyStateHash);
            if (!_isReadyAnimStarted) return;
        }

        if (!_telegraph.IsActive)
        {
            StartTelegraph();
        }

        _readyTimer += Time.deltaTime;
        float readyDuration = _data.ReadyDuration / _actionSpeedMultiplier;
        UpdateTelegraph(readyDuration > 0f ? _readyTimer / readyDuration : 1f);

        if (_readyTimer >= readyDuration)
        {
            EnterRush();
        }
    }

    // 현재 State이거나 전환 중인 다음 State가 인자로 넘겨받은 stateHash이면 true
    private bool IsInAnimatorState(int stateHash)
    {
        Animator animator = boss.Animator;
        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == stateHash) return true;

        return animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == stateHash;
    }

    private void EnterRush()
    {
        _phase = Phase.Rush;

        _rushDirection = Vector3.ProjectOnPlane(boss.transform.forward, Vector3.up).normalized;
        boss.Animator.SetTrigger(_rushTriggerHash);

        // 이후로는 경고를 갱신하지 않으므로 돌진을 시작한 자리·방향에 그대로 남는다
        if (_telegraph.IsActive)
        {
            _telegraph.SetPose(boss.transform.position, _rushDirection);
            _telegraph.SetProgress(1f);
        }

        _isRushNotified = true;
        RushStarted?.Invoke(_rushDirection);
    }

    private void TickRush()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;

        float remaining = _data.RushDistance - _traveledDistance;
        float expectedStep = Mathf.Min(_data.RushSpeed * _actionSpeedMultiplier * deltaTime, remaining);

        Vector3 before = boss.transform.position;
        boss.Movement.MoveByDelta(_rushDirection * expectedStep);

        Vector3 moved = boss.transform.position - before;
        moved.y = 0f;
        float actualStep = moved.magnitude;
        _traveledDistance += actualStep;

        ApplyContactHit();

        bool isBlocked = actualStep < expectedStep * _data.BlockedSpeedRatio;
        if (isBlocked || _traveledDistance >= _data.RushDistance - 0.001f)
        {
            EnterEnd();
        }
    }

    private void EnterEnd()
    {
        _phase = Phase.End;

        boss.Movement.Stop();
        boss.Animator.ResetTrigger(_rushTriggerHash);
        boss.Animator.SetTrigger(_endTriggerHash);
        EndTelegraph();
        NotifyRushEnded();
    }

    // 돌진 이동이 끝났음을 한 번만 알린다 (End 진입 뒤 Finish, 돌진 도중 취소 모두 이 경로를 지난다)
    private void NotifyRushEnded()
    {
        if (!_isRushNotified) return;

        _isRushNotified = false;
        RushEnded?.Invoke();
    }

    // 마무리 State에 들어간 뒤 클립을 끝까지 재생했으면 끝낸다 (OnPatternEnd 이벤트가 없을 때의 종료 경로)
    private void TickEnd()
    {
        if (GetClipTime() >= _data.Clip.length)
        {
            Finish();
        }
    }

    private void ResetPhaseTriggers()
    {
        boss.Animator.ResetTrigger(_rushTriggerHash);
        boss.Animator.ResetTrigger(_endTriggerHash);
    }

    #endregion

    #region Telegraph

    // 돌진 접촉 판정이 닿는 길이. 판정 구가 돌진 끝 지점에서 앞쪽 오프셋 + 반경만큼 더 나간다
    private float GetTelegraphLength()
    {
        return _data.RushDistance + Mathf.Max(0f, _data.HitLocalOffset.z) + _data.HitRadius;
    }

    private Vector3 GetFlatForward()
    {
        return Vector3.ProjectOnPlane(boss.transform.forward, Vector3.up).normalized;
    }

    private void StartTelegraph()
    {
        _telegraph.Activate(boss.transform.position, GetFlatForward(), GetTelegraphLength(), _data.HitRadius * 2f);
        RushTelegraphStarted?.Invoke(_telegraph);
    }

    // 준비 중에는 조준 회전을 따라가도록 매 프레임 위치·방향을 갱신한다
    private void UpdateTelegraph(float progress)
    {
        if (!_telegraph.IsActive) return;

        _telegraph.SetPose(boss.transform.position, GetFlatForward());
        _telegraph.SetProgress(progress);
    }

    private void EndTelegraph()
    {
        if (!_telegraph.IsActive) return;

        _telegraph.Deactivate();
        RushTelegraphEnded?.Invoke(_telegraph);
    }

    #endregion

    #region Hit

    private Vector3 GetHitCenter()
    {
        Transform bossTransform = GetBossTransform();
        return bossTransform.position + bossTransform.rotation * _data.HitLocalOffset; // 스케일 영향을 받지 않도록 위치 + 회전으로 계산한다
    }

    /// <summary>
    /// 돌진 시 접촉한 개체들에게 데미지 주는 로직
    /// </summary>
    private void ApplyContactHit()
    {
        Vector3 center = GetHitCenter();
        int damage = Mathf.RoundToInt(boss.Status.BasicAttackPower * _data.DamageRate);
        Collider[] colliders =
            Physics.OverlapSphere(center, _data.HitRadius, _data.TargetLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider collider in colliders)
        {
            if (collider.transform.IsChildOf(boss.transform)) continue;

            IDamageable target = collider.GetComponentInParent<IDamageable>();
            if (target == null || _hitTargets.Contains(target)) continue;

            // 높이 차가 허용 범위(+대상 크기) 밖이면 맞지 않은 것으로 본다
            Bounds bounds = collider.bounds;
            if (Mathf.Abs(bounds.center.y - center.y) > _data.HeightRange + bounds.extents.y) continue;

            _hitTargets.Add(target);
            target.TakeDamage(new DamageInfo(damage, attacker: boss.gameObject));
        }
    }

    #endregion

    #region Gizmos

    // 선택했을 때 현재 보스 위치 기준으로 돌진 경로와 접촉 판정 범위를 보여준다
    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        Transform bossTransform = GetBossTransform();
        bool isRushing = IsRunning && _phase == Phase.Rush;

        Vector3 forward =
            isRushing ? _rushDirection : Vector3.ProjectOnPlane(bossTransform.forward, Vector3.up).normalized;
        float remaining = isRushing ? Mathf.Max(_data.RushDistance - _traveledDistance, 0f) : _data.RushDistance;
        Vector3 start = bossTransform.position + Vector3.up * 0.05f;
        Vector3 end = start + forward * remaining;

        Gizmos.color = new Color(1f, 0.3f, 0.1f);
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(GetHitCenter(), _data.HitRadius);
        if (forward.sqrMagnitude > 0.0001f)
        {
            Gizmos.DrawWireSphere(
                bossTransform.position + forward * remaining + Quaternion.LookRotation(forward) * _data.HitLocalOffset,
                _data.HitRadius);
        }

#if UNITY_EDITOR
        if (IsRunning)
        {
            Handles.Label(bossTransform.position + Vector3.up * 4f, $"Rush: {_phase}");
        }
#endif
    }

    #endregion
}