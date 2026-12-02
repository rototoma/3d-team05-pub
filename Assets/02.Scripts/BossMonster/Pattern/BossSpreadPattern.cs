using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 부채꼴 탄막: 플레이어 쪽으로 구체를 부채꼴로 여러 번(기본 3타) 연달아 쏜다. 1타는 틈으로, 2타는 옆걸음으로, 3타는 기둥 뒤로 피하게 한다.
//
// 타마다 클립이 따로 있고, 패턴이 각 타의 State를 크로스페이드로 직접 재생한다.
//   WaitingForHit : 클립을 재생하며 대상 쪽으로 회전한다. 클립의 OnHit(Int = 타 번호) 이벤트에서 구체를 쏜다.
//   Delay         : 발사 뒤 Delay After Fire만큼 기다린다. 끝나면 다음 타를 시작하고, 마지막 타면 패턴을 끝낸다 (마지막 타의 대기는 후딜).
// 끝은 후딜 타이머가 정하므로 클립의 OnPatternEnd 이벤트는 쓰지 않는다.
//
// 발사 위치: 타의 Use Spawn Anchor가 켜져 있으면 Spawn Anchors[번호], 꺼져 있으면 보스 루트를 기준으로 Spawn Local Offset만큼 떨어진 곳.
//   Anchor를 손·입 같은 뼈 아래에 두면 OnHit 순간의 애니메이션 자세를 따라간다.
// 조준: 발사 순간 발사 위치 → 대상의 수평 방향을 0°로 두고, 배치(BossSpreadShape)의 수평 각도만큼 돌린 뒤 수직 단만큼 위아래로 기울여 쏜다.
//   대상이 없으면 보스 정면. 날아가는 방식(직선·곡사·추적)은 타의 투사체 프리팹이 정한다.
// 피해: 보스 공격력 × 타의 Damage Rate, 속성은 발사 순간 보스의 현재 속성(구체 색도 이 속성을 따른다).
// 이미 날아간 투사체는 패턴이 취소·종료돼도 그대로 날아간다.
//
// 행동 속도 배율(BossStatus.ActionSpeedMultiplier, 2페이즈 ×1.2)과 페이즈 번호는 패턴 시작 시 읽어 고정한다.
//   발사 뒤 대기 시간 ÷ 배율. 구체 속도는 그대로다.
//   애니메이션 재생 속도는 애니메이터의 ActionSpeedMultiplier 파라미터를 각 타 State의 Speed Multiplier로 연결해 맞춘다.
// 발사 순간 VolleyEffectRequested로 발사 기준 위치를 알린다.
public class BossSpreadPattern : BossPatternBase
{
    private enum StepPhase
    {
        WaitingForHit,
        Delay
    }

    private static readonly Color[] GizmoColors =
    {
        new Color(1f, 0.85f, 0.2f),
        new Color(1f, 0.5f, 0.1f),
        new Color(1f, 0.15f, 0.1f)
    };

    private static readonly List<float> GizmoAngles = new List<float>();
    private static readonly List<float> GizmoPitches = new List<float>();

    [SerializeField] private BossSpreadPatternSO _data;
    [Tooltip("타가 발사 위치로 고를 수 있는 기준점. 타의 Spawn Anchor Index가 이 배열의 번호다")]
    [SerializeField] private Transform[] _spawnAnchors;

    private int[] _stateHashes;
    private float[][][] _angles;    // [타][페이즈 배치] → 수평 각도 목록 (초기화 때 미리 계산)
    private float[][][] _pitches;   // [타][페이즈 배치] → 수직 단 각도 목록 (초기화 때 미리 계산)

    private int _step;
    private StepPhase _stepPhase;
    private float _delayTimer;
    private float _actionSpeedMultiplier = 1f;   // 패턴 시작 시 고정한 행동 속도 배율 (패턴 도중에는 페이즈가 바뀌지 않는다)
    private int _phaseIndex;                     // 패턴 시작 시 고정한 페이즈 (0 = 1페이즈)

    #region Properties
    public override BossPatternSO Data => _data;
    #endregion

    // 한 타의 구체를 쏠 때마다 타 번호(0부터)를 넘긴다
    public event Action<int> VolleyFired;

    /// <summary>
    /// 발사 기준 위치(Anchor 또는 보스 루트, Spawn Local Offset 미포함)를 알린다.
    /// </summary>
    public event Action<Vector3> VolleyEffectRequested;

    protected override bool OnInitialize()
    {
        BossSpreadVolley[] volleys = _data.Volleys;
        if (volleys == null || volleys.Length == 0)
        {
            Debug.LogError($"[{nameof(BossSpreadPattern)}] {_data.name}의 Volleys가 비어 있습니다.", this);
            return false;
        }

        int count = volleys.Length;
        _stateHashes = new int[count];
        _angles = new float[count][][];
        _pitches = new float[count][][];
        List<float> angles = new List<float>();
        List<float> pitches = new List<float>();
        float expectedDuration = 0f;

        for (int i = 0; i < count; i++)
        {
            BossSpreadVolley volley = volleys[i];
            if (!ValidateVolley(volley, i, out float hitTime)) return false;

            _stateHashes[i] = Animator.StringToHash(volley.AnimatorStateName);
            expectedDuration += hitTime + volley.DelayAfterFire;

            BossSpreadShape[] shapes = volley.ShapesByPhase;
            _angles[i] = new float[shapes.Length][];
            _pitches[i] = new float[shapes.Length][];
            for (int phase = 0; phase < shapes.Length; phase++)
            {
                shapes[phase].BuildAngles(angles);
                if (angles.Count == 0)
                {
                    Debug.LogWarning($"[{nameof(BossSpreadPattern)}] {_data.name}의 {i + 1}타 {phase + 1}페이즈 배치에 발사할 구체가 없습니다. 틈이 범위 전체를 덮고 있는지 확인하세요.", this);
                }

                shapes[phase].BuildPitches(pitches);
                _angles[i][phase] = angles.ToArray();
                _pitches[i][phase] = pitches.ToArray();
            }
        }

        if (_data.MaxDuration < expectedDuration)
        {
            Debug.LogWarning(
                $"[{nameof(BossSpreadPattern)}] {_data.name}의 MaxDuration({_data.MaxDuration:F2}s)이 예상 소요 시간({expectedDuration:F2}s)보다 짧아 패턴 도중 강제 종료될 수 있습니다.",
                this);
        }

        RegisterProjectilePools(volleys);
        return true;
    }

    // 전투 중 생성 스파이크가 없도록 투사체를 Projectile 풀에 미리 채운다. 착탄 이펙트는 씬의 Vfx 풀 Entries가 미리 만든다.
    // 앞 타의 구체가 아직 날아가는 중에 다음 타를 쏘므로, 같은 프리팹을 쓰는 타들의 최대 발 수를 더한 만큼 준비한다
    private void RegisterProjectilePools(BossSpreadVolley[] volleys)
    {
        if (!ObjectSpawnManager.HasInstance) return;

        Dictionary<BossProjectile, int> prewarmCounts = new Dictionary<BossProjectile, int>();
        for (int i = 0; i < volleys.Length; i++)
        {
            BossProjectile prefab = volleys[i].ProjectilePrefab;
            if (prefab == null) continue;

            int maxShots = 0;
            for (int phase = 0; phase < _angles[i].Length; phase++)
            {
                maxShots = Mathf.Max(maxShots, _angles[i][phase].Length * _pitches[i][phase].Length);
            }

            prewarmCounts.TryGetValue(prefab, out int count);
            prewarmCounts[prefab] = count + maxShots;
        }

        foreach (KeyValuePair<BossProjectile, int> pair in prewarmCounts)
        {
            ObjectSpawnManager.Instance.Register(pair.Key.gameObject, SpawnCategory.Projectile, pair.Value);
        }
    }

    protected override void OnBegin()
    {
        boss.Movement.StopImmediately(); // 추적 중 바로 패턴에 들어오면 감속하며 미끄러지지 않게 한다
        _actionSpeedMultiplier = Mathf.Max(0.01f, boss.Status.ActionSpeedMultiplier);
        _phaseIndex = boss.PhaseControl != null ? boss.PhaseControl.CurrentPhase - 1 : 0;
        StartStep(0);
    }

    protected override void OnTick()
    {
        switch (_stepPhase)
        {
            case StepPhase.WaitingForHit:
                if (boss.Target != null)
                {
                    boss.Movement.RotateTowards(boss.Target.position);
                }

                break;
            case StepPhase.Delay:
                TickDelay();
                break;
        }
    }

    protected override void OnHit(int attackIndex)
    {
        if (attackIndex != _step || _stepPhase != StepPhase.WaitingForHit) return;

        BossSpreadVolley volley = _data.Volleys[_step];
        Fire(volley, _step);
        VolleyFired?.Invoke(_step);
        VolleyEffectRequested?.Invoke(GetSpawnBasis(volley, boss.transform).position);
        _stepPhase = StepPhase.Delay;
        _delayTimer = _data.Volleys[_step].DelayAfterFire / _actionSpeedMultiplier;
    }

    // 끝은 마지막 타의 후딜 타이머가 정한다
    protected override void OnPatternEnd() { }

    protected override bool OwnsClip(AnimationClip clip)
    {
        if (clip == null) return false;

        foreach (BossSpreadVolley volley in _data.Volleys)
        {
            if (volley.Clip == clip) return true;
        }

        return false;
    }

    protected override bool IsOwnClipPlaying()
    {
        BossSpreadVolley[] volleys = _data.Volleys;
        for (int i = 0; i < volleys.Length; i++)
        {
            if (GetClipTime(_stateHashes[i], volleys[i].Clip) >= 0f) return true;
        }

        return false;
    }

    #region Steps
    private void StartStep(int step)
    {
        _step = step;
        _stepPhase = StepPhase.WaitingForHit;
        _delayTimer = 0f;

        BossSpreadVolley volley = _data.Volleys[step];
        boss.Animator.CrossFadeInFixedTime(_stateHashes[step], volley.CrossFadeDuration);
    }

    private void TickDelay()
    {
        _delayTimer -= Time.deltaTime;
        if (_delayTimer > 0f) return;

        int nextStep = _step + 1;
        if (nextStep >= _data.Volleys.Length)
        {
            Finish();
            return;
        }

        StartStep(nextStep);
    }

    private void Fire(BossSpreadVolley volley, int step)
    {
        int shapeIndex = volley.GetShapeIndex(_phaseIndex);
        float[] angles = _angles[step][shapeIndex];
        float[] pitches = _pitches[step][shapeIndex];
        if (angles.Length == 0) return;

        Transform bossTransform = boss.transform;
        Vector3 origin = GetSpawnOrigin(volley, bossTransform);
        Vector3 aim = GetAimDirection(bossTransform, origin);
        float groundHeight = bossTransform.position.y;

        int damage = Mathf.RoundToInt(boss.Status.BasicAttackPower * volley.DamageRate);
        DamageInfo damageInfo = new DamageInfo(damage, boss.Status.CurrentAttribute, attacker: boss.gameObject);

        foreach (float pitch in pitches)
        {
            foreach (float angle in angles)
            {
                Vector3 direction = GetFireDirection(aim, angle, pitch);

                BossProjectile projectile = ObjectSpawnManager.SpawnOrInstantiate(volley.ProjectilePrefab, origin, Quaternion.LookRotation(direction, Vector3.up), SpawnCategory.Projectile);
                projectile.Launch(new BossProjectileLaunch(damageInfo, direction, volley.ProjectileSpeed, boss.Target, groundHeight));
            }
        }
    }

    // 기준(Anchor 또는 보스 루트) + 로컬 오프셋. 스케일 영향을 받지 않도록 TransformPoint 대신 위치 + 회전으로 계산한다
    private Vector3 GetSpawnOrigin(BossSpreadVolley volley, Transform bossTransform)
    {
        Transform basis = GetSpawnBasis(volley, bossTransform);
        return basis.position + basis.rotation * volley.SpawnLocalOffset;
    }

    // Anchor를 쓰지 않거나 비어 있으면 보스 루트 (초기화 때 검사하므로 실행 중에는 비어 있지 않다)
    private Transform GetSpawnBasis(BossSpreadVolley volley, Transform bossTransform)
    {
        if (!volley.UseSpawnAnchor || !HasSpawnAnchor(volley.SpawnAnchorIndex)) return bossTransform;

        return _spawnAnchors[volley.SpawnAnchorIndex];
    }

    private bool HasSpawnAnchor(int index)
    {
        return _spawnAnchors != null && index >= 0 && index < _spawnAnchors.Length && _spawnAnchors[index] != null;
    }

    // 발사 위치 → 대상의 수평 방향. 대상이 없거나 겹쳐 있으면 보스 정면
    private Vector3 GetAimDirection(Transform bossTransform, Vector3 origin)
    {
        Vector3 forward = Vector3.ProjectOnPlane(bossTransform.forward, Vector3.up).normalized;
        if (boss.Target == null) return forward;

        Vector3 toTarget = boss.Target.position - origin;
        toTarget.y = 0f;
        return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : forward;
    }

    // 수평 조준 방향을 yaw(오른쪽 +)만큼 돌린 뒤 pitch(위쪽 +)만큼 기울인다.
    // Unity는 왼손 좌표계라 오른쪽 축 기준 양의 회전이 아래로 숙이므로 pitch의 부호를 뒤집는다
    private static Vector3 GetFireDirection(Vector3 aim, float yaw, float pitch)
    {
        Vector3 horizontal = Quaternion.AngleAxis(yaw, Vector3.up) * aim;
        Vector3 right = Vector3.Cross(Vector3.up, horizontal);
        return Quaternion.AngleAxis(-pitch, right) * horizontal;
    }
    #endregion

    #region Validation
    private bool ValidateVolley(BossSpreadVolley volley, int index, out float hitTime)
    {
        hitTime = 0f;
        string label = $"{_data.name}의 {index + 1}타";

        if (volley.Clip == null || string.IsNullOrEmpty(volley.AnimatorStateName))
        {
            Debug.LogError($"[{nameof(BossSpreadPattern)}] {label}에 Clip 또는 Animator State Name이 없습니다.", this);
            return false;
        }

        if (volley.ProjectilePrefab == null)
        {
            Debug.LogError($"[{nameof(BossSpreadPattern)}] {label}에 Projectile Prefab이 없습니다.", this);
            return false;
        }

        if (volley.UseSpawnAnchor && !HasSpawnAnchor(volley.SpawnAnchorIndex))
        {
            Debug.LogError($"[{nameof(BossSpreadPattern)}] {label}의 Spawn Anchor Index({volley.SpawnAnchorIndex})에 해당하는 Spawn Anchors 원소가 없습니다.", this);
            return false;
        }

        BossSpreadShape[] shapes = volley.ShapesByPhase;
        if (shapes == null || shapes.Length == 0)
        {
            Debug.LogError($"[{nameof(BossSpreadPattern)}] {label}의 Shapes By Phase가 비어 있습니다.", this);
            return false;
        }

        for (int phase = 0; phase < shapes.Length; phase++)
        {
            if (!shapes[phase].IsValid)
            {
                Debug.LogError($"[{nameof(BossSpreadPattern)}] {label} {phase + 1}페이즈 배치의 Angle Spacing이 0 이하입니다.", this);
                return false;
            }
        }

        return TryGetHitTime(volley.Clip, index, out hitTime);
    }

    // 클립에 OnHit 이벤트가 정확히 1개 있고, 그 Int 값이 타 번호와 같아야 한다
    private bool TryGetHitTime(AnimationClip clip, int index, out float hitTime)
    {
        hitTime = 0f;
        int hitCount = 0;

        foreach (AnimationEvent animationEvent in clip.events)
        {
            if (animationEvent.functionName != nameof(BossAnimationEventRelay.OnHit)) continue;

            hitCount++;
            if (animationEvent.intParameter != index)
            {
                Debug.LogError($"[{nameof(BossSpreadPattern)}] 클립 '{clip.name}'의 OnHit 이벤트 Int 값이 {animationEvent.intParameter}입니다. (기대: {index})", this);
                return false;
            }

            hitTime = animationEvent.time;
        }

        if (hitCount != 1)
        {
            Debug.LogError($"[{nameof(BossSpreadPattern)}] 클립 '{clip.name}'의 OnHit 이벤트가 {hitCount}개입니다. (기대: 1개)", this);
            return false;
        }

        return true;
    }
    #endregion

    #region Gizmos
    // 선택했을 때 현재 보스 정면 기준으로 각 타의 발사 위치와 방향(수평 각도 × 수직 단)을 미리 보여준다. 실행 중이면 현재 페이즈, 아니면 1페이즈 배치.
    private void OnDrawGizmosSelected()
    {
        if (_data == null || _data.Volleys == null) return;

        const float rayLength = 6f;
        const float labelSpacing = 0.4f;

        Transform bossTransform = GetBossTransform();
        Vector3 forward = Vector3.ProjectOnPlane(bossTransform.forward, Vector3.up).normalized;
        int phaseIndex = IsRunning ? _phaseIndex : 0;

        for (int i = 0; i < _data.Volleys.Length; i++)
        {
            BossSpreadVolley volley = _data.Volleys[i];
            int shapeIndex = volley.GetShapeIndex(phaseIndex);
            if (shapeIndex < 0) continue;

            BossSpreadShape shape = volley.ShapesByPhase[shapeIndex];
            shape.BuildAngles(GizmoAngles);
            shape.BuildPitches(GizmoPitches);

            Vector3 origin = GetSpawnOrigin(volley, bossTransform);
            Color color = GizmoColors[Mathf.Clamp(i, 0, GizmoColors.Length - 1)];
            color.a = 0.6f;
            Gizmos.color = color;

            // 타마다 길이를 조금씩 달리해 겹쳐도 구분되게 한다
            float length = rayLength * (1f - i * 0.15f);
            foreach (float pitch in GizmoPitches)
            {
                foreach (float angle in GizmoAngles)
                {
                    Gizmos.DrawLine(origin, origin + GetFireDirection(forward, angle, pitch) * length);
                }
            }

#if UNITY_EDITOR
            string projectileName = volley.ProjectilePrefab != null ? volley.ProjectilePrefab.GetType().Name : "없음";
            Handles.color = color;
            Handles.Label(origin + Vector3.up * (labelSpacing * (i + 1)),
                $"{i + 1}타 {GizmoAngles.Count * GizmoPitches.Count}발 x{volley.DamageRate} ({projectileName})");
#endif
        }
    }
    #endregion
}
