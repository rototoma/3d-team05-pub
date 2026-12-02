using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 내려찍기: 제자리에서 3번 내려찍는다. 1타 전에 3타의 범위가 차례로 경고되고, 각 타는 범위와 피해가 다르다.
///
/// 시점: OnTelegraph(i) → 경고 시작, OnHit(i) → i타 판정, OnPatternEnd() → 종료 (모두 클립 이벤트)
/// 경고 진행률: 클립의 OnTelegraph(i) ~ OnHit(i) 시간 사이에서 애니메이터 재생 위치로 계산한다.
///            그래서 이벤트 위치나 State Speed가 바뀌어도 100%가 되는 순간과 판정이 일치한다.
/// 판정 위치: 경고가 시작될 때의 보스 위치·방향으로 고정한다. 첫 경고 이후에는 보스가 회전하지 않는다.
/// </summary>
public class BossSlamPattern : BossPatternBase
{
    private static readonly Color[] GizmoColors =
    {
        new Color(1f, 0.85f, 0.2f),
        new Color(1f, 0.5f, 0.1f),
        new Color(1f, 0.15f, 0.1f)
    };

    [SerializeField] private BossSlamPatternSO _data;

    private float[] _telegraphTimes;
    private float[] _hitTimes;
    private BossAreaTelegraph[] _telegraphs;
    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();

    private int _expectedTelegraph;
    private int _expectedHit;
    private bool _facingLocked;

    #region Properties
    public override BossPatternSO Data => _data;
    public IReadOnlyList<BossAreaTelegraph> Telegraphs => _telegraphs;
    #endregion

    protected override bool OnInitialize()
    {
        BossAreaHit[] hits = _data.Hits;
        if (hits == null || hits.Length == 0)
        {
            Debug.LogError($"[{nameof(BossSlamPattern)}] {_data.name}의 Hits가 비어 있습니다.", this);
            return false;
        }

        int count = hits.Length;
        if (!TryGetEventTimes(nameof(BossAnimationEventRelay.OnTelegraph), count, out _telegraphTimes)) return false;
        if (!TryGetEventTimes(nameof(BossAnimationEventRelay.OnHit), count, out _hitTimes)) return false;

        for (int i = 0; i < count; i++)
        {
            if (_telegraphTimes[i] >= _hitTimes[i])
            {
                Debug.LogError($"[{nameof(BossSlamPattern)}] {i}타의 OnTelegraph({_telegraphTimes[i]:F2}s)가 OnHit({_hitTimes[i]:F2}s)보다 늦습니다.", this);
                return false;
            }
        }

        if (!HasEvent(nameof(BossAnimationEventRelay.OnPatternEnd)))
        {
            Debug.LogWarning($"[{nameof(BossSlamPattern)}] 클립 '{_data.Clip.name}'에 OnPatternEnd 이벤트가 없습니다. MaxDuration 타임아웃으로만 끝납니다.", this);
        }

        _telegraphs = new BossAreaTelegraph[count];
        for (int i = 0; i < count; i++)
        {
            _telegraphs[i] = new BossAreaTelegraph(i);
        }

        return true;
    }

    protected override void OnBegin()
    {
        boss.Movement.Stop();
        _expectedTelegraph = 0;
        _expectedHit = 0;
        _facingLocked = false;
    }

    protected override void OnTick()
    {
        if (!_facingLocked && boss.Target != null)
        {
            boss.Movement.RotateTowards(boss.Target.position);
        }

        UpdateTelegraphProgress();
    }

    protected override void OnTelegraph(int attackIndex)
    {
        if (attackIndex != _expectedTelegraph) return;
        _expectedTelegraph++;

        _facingLocked = true;

        Transform bossTransform = boss.transform;
        BossAreaHit hit = _data.Hits[attackIndex];
        Vector3 forward = bossTransform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 center = bossTransform.position + bossTransform.rotation * hit.LocalOffset;  // 스케일 영향을 받지 않도록 TransformPoint 대신 위치 + 회전으로 계산한다

        BossAreaTelegraph telegraph = _telegraphs[attackIndex];
        telegraph.Activate(center, forward, hit.Radius, hit.Angle);
        UpdateTelegraphProgress();
        RaiseTelegraphStarted(telegraph);
    }

    protected override void OnHit(int attackIndex)
    {
        if (attackIndex != _expectedHit || attackIndex >= _expectedTelegraph) return;
        _expectedHit++;

        BossAreaTelegraph telegraph = _telegraphs[attackIndex];
        ApplyHit(telegraph, _data.Hits[attackIndex]);
        RaiseAreaHit(telegraph);
        EndTelegraph(telegraph);
    }

    protected override void OnCancel()
    {
        EndAllTelegraphs();
    }

    protected override void OnFinish()
    {
        EndAllTelegraphs();
    }

    private void UpdateTelegraphProgress()
    {
        float clipTime = GetClipTime();
        if (clipTime < 0f) return;

        for (int i = 0; i < _telegraphs.Length; i++)
        {
            BossAreaTelegraph telegraph = _telegraphs[i];
            if (!telegraph.IsActive) continue;

            telegraph.SetProgress(Mathf.InverseLerp(_telegraphTimes[i], _hitTimes[i], clipTime));
        }
    }

    private void ApplyHit(BossAreaTelegraph telegraph, BossAreaHit hit)
    {
        int damage = Mathf.RoundToInt(boss.Status.BasicAttackPower * hit.DamageRate);
        Collider[] colliders = Physics.OverlapSphere(telegraph.Center, telegraph.Radius, _data.TargetLayers, QueryTriggerInteraction.Ignore);

        _hitTargets.Clear();
        foreach (Collider collider in colliders)
        {
            if (collider.transform.IsChildOf(boss.transform)) continue;

            IDamageable target = collider.GetComponentInParent<IDamageable>();
            if (target == null || _hitTargets.Contains(target)) continue;

            if (!IsInArea(collider, telegraph)) continue;

            _hitTargets.Add(target);
            target.TakeDamage(new DamageInfo(damage, attacker: boss.gameObject));
        }
    }

    // 높이 차가 허용 범위(+대상 크기) 안이고, 수평 거리·각도가 범위 안이면 맞은 것으로 본다.
    private bool IsInArea(Collider collider, BossAreaTelegraph telegraph)
    {
        Bounds bounds = collider.bounds;
        if (Mathf.Abs(bounds.center.y - telegraph.Center.y) > _data.HeightRange + bounds.extents.y)
        {
            return false;
        }

        Vector3 toTarget = collider.ClosestPoint(telegraph.Center) - telegraph.Center;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < Mathf.Epsilon) return true;
        if (toTarget.sqrMagnitude > telegraph.Radius * telegraph.Radius) return false;

        return telegraph.Angle >= 360f || Vector3.Angle(telegraph.Forward, toTarget) <= telegraph.Angle * 0.5f;
    }

    private void EndTelegraph(BossAreaTelegraph telegraph)
    {
        if (!telegraph.IsActive) return;

        telegraph.Deactivate();
        RaiseTelegraphEnded(telegraph);
    }

    private void EndAllTelegraphs()
    {
        foreach (BossAreaTelegraph telegraph in _telegraphs)
        {
            EndTelegraph(telegraph);
        }
    }

    #region Gizmos
    private void OnDrawGizmos()
    {
        if (_telegraphs == null) return;

        foreach (BossAreaTelegraph telegraph in _telegraphs)
        {
            if (!telegraph.IsActive) continue;

            DrawAreaGizmo(telegraph.Center, telegraph.Forward, telegraph.Radius, telegraph.Angle, telegraph.Progress, GetGizmoColor(telegraph.HitIndex));
        }
    }

    // 선택했을 때 현재 보스 위치 기준으로 각 타의 범위를 미리 보여준다
    private void OnDrawGizmosSelected()
    {
        if (_data == null || _data.Hits == null) return;

        Transform bossTransform = GetBossTransform();
        Vector3 forward = bossTransform.forward;
        forward.y = 0f;
        forward.Normalize();

        for (int i = 0; i < _data.Hits.Length; i++)
        {
            BossAreaHit hit = _data.Hits[i];
            Vector3 center = bossTransform.position + bossTransform.rotation * hit.LocalOffset;
            Color color = GetGizmoColor(i);
            color.a = 0.6f;
            DrawAreaGizmo(center, forward, hit.Radius, hit.Angle, 0f, color);
#if UNITY_EDITOR
            Handles.Label(center + Vector3.up * 0.3f, $"{i + 1}타 x{hit.DamageRate}");
#endif
        }
    }

    private static Color GetGizmoColor(int attackIndex)
    {
        return GizmoColors[Mathf.Clamp(attackIndex, 0, GizmoColors.Length - 1)];
    }
    #endregion
}
