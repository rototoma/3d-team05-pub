using System;
using UnityEngine;
using UnityEngine.AI;

// 샌드웜 엘리트 몬스터
// 공격 패턴 1개 (SandWormBurrowAttack) : 바닥을 뚫고 솟아오르기 4~5회 연속 → 머리를 내밀고 노출(공격 기회) → 땅속으로.
// 쿨타임(MonsterDataSO.AttackCoolTime)은 한 번의 공격이 모두 끝난 뒤부터 계산한다.
// 소환되면 땅속에 있는 상태 그대로 대기 없이 바로 땅속을 파고 이동하며 첫 공격을 시작한다.
// 몸통은 땅속과 지면을 오가며 DistantLands.Worm이 움직이므로, 몬스터 루트(NavMeshAgent)는 배치된 자리에 고정해 둔다.
//  - 루트가 움직이거나 회전하면 자식인 몸통 전체가 함께 끌려가므로 Agent의 이동·회전을 끈다
//  - 피격 판정은 Head·Spine 본에 붙은 콜라이더가 받고, DamageableFinder가 부모의 이 컴포넌트를 찾는다
//  - 머리가 땅속에 있으면 체력바를 숨긴다
// 씬에 등장 연출 Timeline(SandWormIntroCutscene)이 있으면 소환 직후 IntroStarted를 받아 TakeOverIntro()로 진행을 넘겨받고,
// 연출이 끝나면 CompleteIntro()로 첫 공격을 시작한다. 연출 동안은 공격하지 않고 무적이다 (노출 중에만 피해를 받으므로).
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(SandWormBurrowAttack))]
public class SandWormEliteMonster : Monster
{
    /// <summary>소환되어 등장 연출을 시작할 때. 연출이 진행을 넘겨받으려면 이 안에서 TakeOverIntro를 부른다.</summary>
    public static event Action<SandWormEliteMonster> IntroStarted;
    /// <summary>등장 연출 도중 비활성화(사망·풀 반환)로 끊겼을 때</summary>
    public static event Action<SandWormEliteMonster> IntroAborted;

    [Tooltip("켜면 머리를 내밀고 있는 노출 시간에만 피해를 받는다. 끄면 머리든 몸통이든 지면 위로 나와 있는 동안 언제든 피해를 받는다")]
    [SerializeField] private bool _vulnerableOnlyWhenExposed = true;
    [Tooltip("켜면 씬의 등장 연출(SandWormIntroCutscene)에 진행을 넘긴다. 연출이 없는 씬에서는 바로 공격을 시작한다")]
    [SerializeField] private bool _playIntro = true;

    private SandWormBurrowAttack _burrow;
    private float _deathSequenceDuration;
    private bool _isIntroPlaying;

    public bool IsIntroPlaying => _isIntroPlaying;
    public SandWormBurrowAttack Burrow => _burrow;

    // 피격 경직(DamagedState)으로 공격이 끊기지 않도록
    public override bool HasSuperArmor => true;

    // 사망 연출(땅속 → 솟아오름 → 꿈틀 → 쓰러짐)이 끝난 뒤부터 페이드 대기 시간을 센다
    public override float DeathFadeDelay => base.DeathFadeDelay + _deathSequenceDuration;

    // 경고 시간은 SandWormBurrowAttack이 처리하므로 선딜 없이 바로 판정 단계로 넘어간다
    public override float AttackWindUpTime => 0f;

    // 노출 시간 제한이 꺼져 있으면, 머리가 먼저 땅속으로 들어가도 아직 땅 위에 보이는 몸통을 때리면 피해가 들어간다
    public bool IsVulnerable => _vulnerableOnlyWhenExposed ? _burrow.IsExposed : _burrow.IsAnyPartAboveGround;

    // 루트는 배치된 자리에 고정되고 몸통만 움직이므로, 빛 폭발 등은 머리에서 터지게 한다
    public override Vector3 EffectPosition => _burrow != null ? _burrow.HeadPosition : transform.position;

    private void Awake()
    {
        _burrow = GetComponent<SandWormBurrowAttack>();

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.angularSpeed = 0f; // AttackState.FaceTarget이 루트를 돌리지 않도록
    }

    protected override void Init()
    {
        base.Init();

        // 등장 연출이 넘겨받으면(TakeOverIntro) 연출이 끝날 때까지 제자리에서 기다린다
        _isIntroPlaying = false;
        if (_playIntro)
        {
            IntroStarted?.Invoke(this);
        }

        if (_isIntroPlaying)
        {
            ChangeState(IdleState);
            return;
        }

        StartFirstAttack();
    }

    /// <summary>
    /// IntroStarted 안에서 부른다. 이후 머리 움직임은 부른 쪽(Timeline)이 SetIntroHeadPosition으로 맡고, 끝나면 CompleteIntro를 불러야 한다.
    /// groundY : 등장 구멍의 지면 높이, bodyUp : 수직으로 솟아오르는 동안의 몸통 등 방향 (수평)
    /// </summary>
    public void TakeOverIntro(float groundY, Vector3 bodyUp)
    {
        _isIntroPlaying = true;
        _burrow.BeginIntro(groundY, bodyUp);
    }

    /// <summary>등장 연출 중 머리 이동 목표를 옮긴다. 몸통은 Worm이 따라온다.</summary>
    public void SetIntroHeadPosition(Vector3 position)
    {
        if (!_isIntroPlaying) return;

        _burrow.SetIntroHeadPosition(position);
    }

    /// <summary>등장 연출에서 머리를 내밀고 포효한다 (효과음).</summary>
    public void PlayIntroRoar()
    {
        if (_isIntroPlaying)
        {
            _burrow.PlayIntroRoar();
        }
    }

    /// <summary>등장 연출을 마치고 첫 공격을 시작한다. 두 번째 호출부터는 무시한다.</summary>
    public void CompleteIntro()
    {
        if (!_isIntroPlaying) return;

        _isIntroPlaying = false;
        _burrow.EndIntro();
        StartFirstAttack();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (_isIntroPlaying)
        {
            _isIntroPlaying = false;
            IntroAborted?.Invoke(this);
        }
    }

    private void StartFirstAttack()
    {
        // 추적 상태에서 한 프레임 기다리지 않고 소환된 프레임에 바로 공격(땅속 이동 → 연속 솟아오르기)을 시작한다
        if (TrySelectAttack())
        {
            ChangeState(AttackState);
        }
    }

    protected override void Update()
    {
        base.Update();

        // 몸 전체가 땅속에 있으면 체력바를 내린다. 다시 피격되면 HpBarManager가 새로 띄운다
        if (!_burrow.IsAnyPartAboveGround && HpBarManager.Instance != null)
        {
            HpBarManager.Instance.Release(this);
        }
    }

    public override DamageResult TakeDamage(DamageInfo damageInfo)
    {
        if (!IsVulnerable) return DamageResult.Miss;

        return base.TakeDamage(damageInfo);
    }

    // 사거리 제한 없이 쿨타임만 끝나면 공격한다
    public override bool TrySelectAttack()
    {
        return Target != null
            && !_isIntroPlaying
            && IsAttackReady
            && !_burrow.IsBusy;
    }

    // 공격이 길어서 시작 시점에 쿨타임을 걸면 끝나자마자 다시 공격하므로, 끝난 뒤(OnAttackEnd)에 시작한다
    public override void StartAttackCooldown()
    {
    }

    public override void OnAttackStart()
    {
        _burrow.BeginCombo(Target, Mathf.RoundToInt(Damage));
    }

    // 연속 솟아오르기 → 노출 → 잠수까지 끝나면 공격 종료
    public override bool UpdateAttackActive()
    {
        return !_burrow.IsBusy;
    }

    public override void OnAttackEnd()
    {
        base.StartAttackCooldown();
    }

    // 루트가 고정되어 제자리 회전 문제가 없고, 쿨타임이 공격 종료 후 시작되므로 기다리지 않고 기존 추적 흐름을 따른다
    public override bool ShouldWaitForAttack()
    {
        return false;
    }

    // 피해 판정은 SandWormBurrowAttack이 솟아오르는 동안 직접 처리한다
    public override void PerformAttack()
    {
    }

    // 스턴·사망으로 공격이 도중에 끊기면 바로 땅속으로 들어간다.
    // 정상 종료라면 이미 땅속으로 들어간 뒤(IsBusy == false)라 아무것도 하지 않는다
    public override void OnAttackExit()
    {
        // 사망으로 공격이 끝난 경우 : 바로 땅속으로 숨지 않고 OnDie의 사망 연출이 이어받는다
        if (CurrentHealth <= 0f) return;

        if (_burrow.IsBusy)
        {
            _burrow.Abort();
            base.StartAttackCooldown();
        }
    }

    // 확인이 쉽도록 땅속에 사라지지 않고, 다시 솟아올라 꿈틀거린 뒤 쓰러진다
    public override void OnDie()
    {
        _deathSequenceDuration = _burrow.PlayDeath(Target);
    }
}
