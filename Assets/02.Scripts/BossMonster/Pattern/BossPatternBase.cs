using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 보스 공격 패턴의 부모 컴포넌트. 보스 아래 패턴 전용 자식 오브젝트(Boss_AttackPatterns)에 붙이며,
/// BossCombatModule이 수집해 Initialize한다. 위치·방향 기준은 항상 이 오브젝트가 아니라 보스 루트다.
/// 사용 조건(GetBlockReason)·쿨타임과 동작을 패턴이 직접 가지고, BossAttackState는 Begin / Tick / Cancel만 호출한다.
///
/// 시점은 애니메이션 이벤트가 정한다 (OnTelegraph(int), OnHit(int), OnPatternEnd()).
/// 이벤트는 BossAnimationEventRelay → BossCombatModule을 거쳐 Handle...로 들어오며,
/// 실행 중이 아니거나 이 패턴의 클립이 보낸 이벤트가 아니면 무시한다 (취소 후 크로스페이드 중 발동한 이벤트 등).
/// </summary>
public abstract class BossPatternBase : MonoBehaviour
{
    private const int AnimatorLayer = 0;

    protected BossController boss;

    private int _stateHash;
    private int _triggerHash;
    private float _deadline;
    private float _cooldownEndTime;

    //TODO : 각 패턴의 Raycast들을 위한 collider 배열을 두는게 좋을듯? size는 const로 두고

    #region Properties
    public abstract BossPatternSO Data { get; }
    public bool IsInitialized { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsFinished { get; protected set; }
    public bool IsOnCooldown => Time.time < _cooldownEndTime;
    #endregion

    // 경고 알림. 보스 VFX 컨트롤러가 구독해 경고 VFX를 스폰·제거한다.
    public event Action<BossAreaTelegraph> TelegraphStarted;
    public event Action<BossAreaTelegraph> TelegraphEnded;

    // 판정 알림. 판정 순간(OnHit)의 범위를 넘긴다. 타격 VFX 컨트롤러가 구독해 이펙트를 생성한다.
    public event Action<BossAreaTelegraph> AreaHit;

    /// <summary>
    /// BossCombatModule이 Awake 단계에서 호출한다. 실패한 패턴은 선택 후보에서 빠진다.
    /// </summary>
    public bool Initialize(BossController owner)
    {
        boss = owner;
        IsInitialized = false;
        _cooldownEndTime = 0f;

        if (Data == null)
        {
            Debug.LogError($"[{GetType().Name}] 패턴 데이터(SO)가 할당되지 않았습니다.", this);
            return false;
        }

        if (Data.Clip == null || string.IsNullOrEmpty(Data.AnimatorStateName))
        {
            Debug.LogError($"[{GetType().Name}] 패턴 SO에 Clip 또는 AnimatorStateName이 없습니다.", this);
            return false;
        }

        _stateHash = Animator.StringToHash(Data.AnimatorStateName);
        _triggerHash = string.IsNullOrEmpty(Data.AnimatorTrigger) ? 0 : Animator.StringToHash(Data.AnimatorTrigger);

        if (!OnInitialize()) return false;

        IsInitialized = true;
        return true;
    }

    /// <summary>
    /// 이번 선택에서 이 패턴을 쓸 수 없는 이유. 쓸 수 있으면 None.
    /// 쿨타임 중이 아니고, 대상이 Min/Max Range 안에 있고, 패턴 고유 조건을 만족해야 한다.
    /// </summary>
    /// <param name="forPlanning">
    /// 다음 패턴으로 예약할 수 있는지 판정할 때 true. 다가가거나 기다리면 풀리는 이유(TooFar, ClipStillPlaying)는 막지 않는다.
    /// </param>
    public PatternBlockReason GetBlockReason(in BossSelectionContext context, bool forPlanning = false)
    {
        if (!IsInitialized) return PatternBlockReason.NotInitialized;
        if (IsRunning) return PatternBlockReason.Running;
        if (IsOnCooldown) return PatternBlockReason.OnCooldown;
        if (!context.HasTarget) return PatternBlockReason.NoTarget;
        if (Data.IsTooClose(context.TargetDistance)) return PatternBlockReason.TooClose;
        if (!forPlanning && Data.IsTooFar(context.TargetDistance)) return PatternBlockReason.TooFar;

        // 취소·타임아웃 뒤 이전 실행의 클립이 아직 재생 중이면, 그 클립의 이벤트가 새 실행에 섞이므로 기다린다
        if (!forPlanning && IsOwnClipPlaying()) return PatternBlockReason.ClipStillPlaying;

        return CheckCondition() ? PatternBlockReason.None : PatternBlockReason.ConditionFailed;
    }

    /// <summary>
    /// 패턴이 끝났을 때(정상 종료·타임아웃·취소 모두) BossCombatModule이 호출한다.
    /// </summary>
    public void StartCooldown()
    {
        _cooldownEndTime = Time.time + Data.Cooldown;
    }

    public void Begin()
    {
        IsRunning = true;
        IsFinished = false;
        _deadline = Time.time + Data.MaxDuration;

        if (_triggerHash != 0)
        {
            boss.Animator.SetTrigger(_triggerHash);
        }

        OnBegin();
    }

    public void Tick()
    {
        if (!IsRunning) return;

        if (Time.time >= _deadline)
        {
            Debug.LogWarning($"[{GetType().Name}] 종료 이벤트 없이 MaxDuration({Data.MaxDuration}초)이 지나 강제 종료합니다.", this);
            Cancel();
            return;
        }

        OnTick();
    }

    /// <summary>
    /// 패턴을 중단한다 (그로기, 사망, 타임아웃 등). 이후 도착하는 애니메이션 이벤트는 무시된다.
    /// </summary>
    public void Cancel()
    {
        if (!IsRunning) return;

        IsRunning = false;
        if (_triggerHash != 0)
        {
            boss.Animator.ResetTrigger(_triggerHash);
        }

        OnCancel();
    }

    protected void Finish()
    {
        if (!IsRunning) return;

        IsRunning = false;
        IsFinished = true;
        OnFinish();
    }

    #region Animation Event Entry
    public void HandleTelegraph(AnimationEvent animationEvent)
    {
        if (!AcceptsEvent(animationEvent)) return;
        OnTelegraph(animationEvent.intParameter);
    }

    public void HandleHit(AnimationEvent animationEvent)
    {
        if (!AcceptsEvent(animationEvent)) return;
        OnHit(animationEvent.intParameter);
    }

    public void HandlePatternEnd(AnimationEvent animationEvent)
    {
        if (!AcceptsEvent(animationEvent)) return;
        OnPatternEnd();
    }

    // 실행 중이고, 이 패턴의 클립이 보낸 이벤트만 받는다.
    // 취소 후 계속 재생되거나 크로스페이드로 빠져나가는 다른 패턴 클립의 이벤트를 걸러낸다.
    private bool AcceptsEvent(AnimationEvent animationEvent)
    {
        return IsRunning && OwnsClip(animationEvent.animatorClipInfo.clip);
    }
    #endregion

    #region Overridables
    protected virtual bool OnInitialize() => true;
    protected virtual bool CheckCondition() => true;

    protected virtual void OnBegin() { }
    protected virtual void OnTick() { }
    protected virtual void OnCancel() { }
    protected virtual void OnFinish() { }

    /// <summary>
    /// 공격위치와 vfx를 출력시키는 용도의 함수
    /// </summary>
    /// <param name="attackIndex">몇 번째 타인지 (0부터). 클립 이벤트의 Int 값이며 SO의 Hits 배열 번호와 같다</param>
    protected virtual void OnTelegraph(int attackIndex) { }
    protected virtual void OnHit(int attackIndex) { }
    protected virtual void OnPatternEnd() => Finish();

    /// <summary>
    /// 이 패턴이 재생하는 클립인지. 이 클립이 보낸 애니메이션 이벤트만 받는다.
    /// 클립을 여러 개 쓰는 패턴은 override해 자기 클립을 모두 포함시킨다.
    /// </summary>
    protected virtual bool OwnsClip(AnimationClip clip) => clip == Data.Clip;

    /// <summary>
    /// 이전 실행의 클립이 아직 재생 중인지. 재생 중이면 그 클립의 이벤트가 새 실행에 섞이므로 다시 선택하지 않는다.
    /// 클립을 여러 개 쓰는 패턴은 override해 자기 State를 모두 확인한다.
    /// </summary>
    protected virtual bool IsOwnClipPlaying() => GetClipTime() >= 0f;
    #endregion

    #region Helpers
    /// <summary>
    /// 범위 계산 기준이 되는 보스 루트. 에디터(초기화 전)에서는 부모에서 찾는다.
    /// </summary>
    protected Transform GetBossTransform()
    {
        if (boss != null) return boss.transform;

        BossController owner = GetComponentInParent<BossController>();
        return owner != null ? owner.transform : transform;
    }

    protected void RaiseTelegraphStarted(BossAreaTelegraph telegraph) => TelegraphStarted?.Invoke(telegraph);
    protected void RaiseTelegraphEnded(BossAreaTelegraph telegraph) => TelegraphEnded?.Invoke(telegraph);
    protected void RaiseAreaHit(BossAreaTelegraph telegraph) => AreaHit?.Invoke(telegraph);

    /// <summary>
    /// 패턴 클립의 현재 재생 위치(초, 클립 기준)를 반환한다. State Speed와 무관하게 클립 이벤트 시간과 비교할 수 있다.
    /// 아직 패턴 State에 진입하지 않았으면 -1.
    /// </summary>
    protected float GetClipTime()
    {
        return GetClipTime(_stateHash, Data.Clip);
    }

    /// <summary>
    /// stateHash State가 재생하는 clip의 현재 재생 위치(초, 클립 기준)를 반환한다. 그 State에 진입하지 않았으면 -1.
    /// 클립을 여러 개 쓰는 패턴이 각 State를 확인할 때 쓴다.
    /// </summary>
    protected float GetClipTime(int stateHash, AnimationClip clip)
    {
        Animator animator = boss.Animator;

        // 패턴 State로 들어가는 전환 중이면 다음 State가 패턴 클립이다
        if (animator.IsInTransition(AnimatorLayer))
        {
            AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(AnimatorLayer);
            if (next.shortNameHash == stateHash)
            {
                return next.normalizedTime * clip.length;
            }
        }

        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(AnimatorLayer);
        if (current.shortNameHash == stateHash)
        {
            return current.normalizedTime * clip.length;
        }

        return -1f;
    }

    /// <summary>
    /// 클립에서 functionName 이벤트의 시간을 intParameter 순서대로 읽는다.
    /// 0 ~ count-1이 정확히 한 번씩 있어야 성공한다.
    /// </summary>
    protected bool TryGetEventTimes(string functionName, int count, out float[] times)
    {
        times = new float[count];
        bool[] found = new bool[count];
        int foundCount = 0;

        foreach (AnimationEvent animationEvent in Data.Clip.events)
        {
            if (animationEvent.functionName != functionName) continue;

            int attackIndex = animationEvent.intParameter;
            if (attackIndex < 0 || attackIndex >= count || found[attackIndex])
            {
                Debug.LogError($"[{GetType().Name}] 클립 '{Data.Clip.name}'의 {functionName}({attackIndex}) 이벤트가 범위를 벗어났거나 중복입니다. (기대: 0 ~ {count - 1})", this);
                return false;
            }

            times[attackIndex] = animationEvent.time;
            found[attackIndex] = true;
            foundCount++;
        }

        if (foundCount != count)
        {
            Debug.LogError($"[{GetType().Name}] 클립 '{Data.Clip.name}'의 {functionName} 이벤트가 {foundCount}개입니다. (기대: {count}개)", this);
            return false;
        }

        return true;
    }

    protected bool HasEvent(string functionName)
    {
        foreach (AnimationEvent animationEvent in Data.Clip.events)
        {
            if (animationEvent.functionName == functionName) return true;
        }

        return false;
    }

    /// <summary>
    /// 범위(원 또는 부채꼴)를 Scene 뷰에 그린다. progress만큼 안쪽을 채워 판정까지 남은 시간을 보여준다.
    /// </summary>
    protected static void DrawAreaGizmo(Vector3 center, Vector3 forward, float radius, float angle, float progress, Color color)
    {
#if UNITY_EDITOR
        const float groundOffset = 0.05f;
        center += Vector3.up * groundOffset;

        bool isCircle = angle >= 360f;
        Vector3 from = isCircle ? forward : Quaternion.AngleAxis(-angle * 0.5f, Vector3.up) * forward;
        float sweep = isCircle ? 360f : angle;

        Handles.color = color;
        Handles.DrawWireArc(center, Vector3.up, from, sweep, radius, 2f);
        if (!isCircle)
        {
            Vector3 to = Quaternion.AngleAxis(angle, Vector3.up) * from;
            Handles.DrawLine(center, center + from * radius, 2f);
            Handles.DrawLine(center, center + to * radius, 2f);
        }

        if (progress > 0f)
        {
            Handles.color = new Color(color.r, color.g, color.b, color.a * 0.35f);
            Handles.DrawSolidArc(center, Vector3.up, from, sweep, radius * progress);
        }
#endif
    }
    #endregion
}
