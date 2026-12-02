// 몬스터 공통 상태 (디버그 / Animator 파라미터용)

public enum MonsterState
{
    Idle,
    Roaming,
    Tracking,
    Attacking,
    Dizzle,
    Damaged,
    Dead
}

// 모든 몬스터 State의 부모 클래스 (MonoBehaviour 아님)
// Monster의 Update에서 현재 State의 Update를 대신 호출해 줌
public abstract class MonsterStateBase
{
    protected Monster monster;

    protected MonsterStateBase(Monster monster)
    {
        this.monster = monster;
    }

    public virtual void Enter()
    {
    }

    public virtual void Update()
    {
    }

    public virtual void Exit()
    {
    }
}