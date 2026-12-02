/// <summary>
/// 일정 시간 이동·공격을 멈출 수 있는 대상. 정지 중에 다시 Stun이 불리면 남은 시간을 duration으로 되돌린다(겹쳐서 늘어나지 않음).
/// 수호자·문지기처럼 정지가 통하지 않는 대상은 구현하지 않거나 Stun을 무시한다.
/// </summary>
public interface IStunnable
{
    public void Stun(float duration);
}
