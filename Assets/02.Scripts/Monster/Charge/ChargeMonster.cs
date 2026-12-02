using UnityEngine;
using UnityEngine.AI;

// 돌진형 몬스터
// Start(선딜) : 대상을 향해 돌면서 돌진 경로를 바닥에 표시
// Active(판정) : 선딜 마지막에 정해진 경로로 돌진. 경로 위의 플레이어에게 1회 피해. 피해를 입히면 그 자리에서 돌진 종료
// End(후딜) : 범위 표시 제거
[RequireComponent(typeof(NavMeshAgent))]
public class ChargeMonster : Monster
{
    private const float ArriveEpsilon = 0.01f;
    private const float TimeoutMargin = 0.3f; // 무언가에 막혀 진행이 안 될 때 돌진을 끝내기까지의 여유 시간

    [SerializeField] private RectangleAoEIndicator _rectangleAoEIndicatorPrefab;
    [SerializeField] private AnimationClip _windUpClip; // 선딜 애니메이션. 선딜 시간에 맞춰 재생 속도를 조절할 때 길이를 사용
    [Tooltip("선딜 애니메이션에서 발로 땅을 긁는 시점 (선딜 진행도 0~1, 오름차순). 선딜 애니메이션을 바꾸면 다시 맞춘다")]
    [SerializeField] private float[] _pawDustTimes = { 0.53f, 0.69f, 0.86f };

    private RectangleAoEIndicator _rectangleAoEIndicator;
    private int _nextPawDustIndex; // 이번 선딜에서 다음에 재생할 _pawDustTimes 인덱스

    private Vector3 _chargeDir;
    private float _chargeDistance; // 이번 돌진의 실제 거리 (벽에 막히면 최대 거리보다 짧음)
    private float _movedDistance;
    private float _activeTimer;
    private bool _hasHit;

    private ChargeMonsterDataSO ChargeData => Data as ChargeMonsterDataSO;

    public override void OnAttackStart()
    {
        _movedDistance = 0f;
        _activeTimer = 0f;
        _hasHit = false;
        _nextPawDustIndex = 0;

        if (ChargeData == null)
        {
            Debug.LogError($"{name}의 Data가 ChargeMonsterDataSO가 아닙니다.", this);
            return;
        }

        // 선딜 애니메이션이 선딜 시간과 같이 끝나도록 재생 속도를 맞춤
        if (_windUpClip != null && Data.AttackWindUpTime > 0f)
        {
            Feedback.SetWindUpSpeed(_windUpClip.length / Data.AttackWindUpTime);
        }

        EnsureIndicator();

        // 이전 돌진 위치가 한 프레임 보이지 않도록 경로를 먼저 계산하고 그 위치에서 표시
        CalculatePath();
        if (_rectangleAoEIndicator != null)
        {
            _rectangleAoEIndicator.Show(transform.position, _chargeDir, _chargeDistance, ChargeData.ChargeWidth);
        }

        UpdatePawDust(0f);
    }

    // 선딜 동안 몬스터가 회전하므로 경로를 매 프레임 다시 계산한다.
    // Active에서는 회전하지 않으므로 선딜 마지막 프레임의 경로가 그대로 돌진 경로가 된다
    public override void OnAttackWindUp(float progress)
    {
        if (ChargeData == null) return;

        CalculatePath();

        if (_rectangleAoEIndicator != null)
        {
            _rectangleAoEIndicator.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(_chargeDir, Vector3.up));
            _rectangleAoEIndicator.SetSize(_chargeDistance, ChargeData.ChargeWidth);
            _rectangleAoEIndicator.SetProgress(progress);
        }

        UpdatePawDust(progress);
    }

    public override bool UpdateAttackActive()
    {
        if (ChargeData == null) return true;

        // Active 첫 프레임 : 선딜 애니메이션 → 돌진 루프
        if (_activeTimer == 0f)
        {
            Feedback.PlayChargeRun();
        }

        _activeTimer += Time.deltaTime;

        float step = Mathf.Min(ChargeData.ChargeSpeed * Time.deltaTime, _chargeDistance - _movedDistance);
        Agent.Move(_chargeDir * step); // NavMesh 경계를 넘지 않음
        _movedDistance += step;

        // 플레이어에게 피해를 입히면 남은 거리를 가지 않고 바로 후딜(End)로 넘어간다
        bool isDamaged = TryHit();

        bool isArrived = _movedDistance >= _chargeDistance - ArriveEpsilon;
        bool isTimeout = _activeTimer > _chargeDistance / ChargeData.ChargeSpeed + TimeoutMargin;
        return isDamaged || isArrived || isTimeout;
    }

    public override void OnAttackEnd()
    {
        Feedback.PlayChargeStop();
        HideIndicator();
    }

    // 돌진 중 피격·사망으로 공격이 끊겨도 범위가 남지 않도록
    public override void OnAttackExit()
    {
        HideIndicator();
    }

    // UpdateAttackActive에서 돌진과 판정을 함께 처리하므로 사용하지 않는다
    public override void PerformAttack()
    {
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        HideIndicator();
    }

    private void OnDestroy()
    {
        if (_rectangleAoEIndicator != null)
        {
            Destroy(_rectangleAoEIndicator.gameObject);
        }
    }

    // 정면 방향으로 최대 돌진 거리만큼 경로를 잡고, 벽·NavMesh 끝에 막히면 그 앞까지로 자른다
    private void CalculatePath()
    {
        _chargeDir = transform.forward;
        _chargeDir.y = 0f;
        _chargeDir.Normalize();

        Vector3 start = transform.position;
        Vector3 end = start + _chargeDir * ChargeData.ChargeDistance;

        _chargeDistance = NavMesh.Raycast(start, end, out NavMeshHit hit, Agent.areaMask)
            ? hit.distance
            : ChargeData.ChargeDistance;
    }

    // 돌진 1회당 1번만 판정. 회피 무적은 PlayerStatus에서 처리
    // 피해가 실제로 들어갔으면 true. 회피 무적 등으로 빗나가면 false라 돌진은 끝까지 이어진다
    private bool TryHit()
    {
        if (_hasHit || Target == null) return false;

        Vector3 toTarget = Target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude > ChargeData.HitRadius) return false;

        IDamageable damageable = Target.GetComponentInParent<IDamageable>();

        if (damageable == null) return false;

        DamageResult result = damageable.TakeDamage(new DamageInfo(Damage, attacker: gameObject));

        _hasHit = true;
        return result.IsHit;
    }

    // 선딜 애니메이션은 선딜 시간에 맞춰 재생 속도가 조절되므로 진행도가 곧 애니메이션 진행도다.
    // 프레임이 길어 한 번에 여러 시점을 지나쳐도 빠짐없이 재생한다
    private void UpdatePawDust(float progress)
    {
        while (_nextPawDustIndex < _pawDustTimes.Length && progress >= _pawDustTimes[_nextPawDustIndex])
        {
            Feedback.PlayPawDust();
            _nextPawDustIndex++;
        }
    }

    // 몬스터가 이동해도 범위가 따라가지 않도록 씬 루트에 생성
    private void EnsureIndicator()
    {
        if (_rectangleAoEIndicator != null) return;

        if (_rectangleAoEIndicatorPrefab == null)
        {
            Debug.LogWarning($"{name}에 돌진 범위 프리팹이 연결되지 않았습니다.", this);
            return;
        }

        // Show 전에는 보이지 않도록 꺼 둔다 (Hide는 표시 중일 때만 동작)
        _rectangleAoEIndicator = Instantiate(_rectangleAoEIndicatorPrefab);
        _rectangleAoEIndicator.name = $"{name}_ChargeIndicator";
        _rectangleAoEIndicator.gameObject.SetActive(false);
    }

    private void HideIndicator()
    {
        if (_rectangleAoEIndicator != null)
        {
            _rectangleAoEIndicator.Hide();
        }
    }
}