// 빛 스택 인터페이스
public interface ILightStackable
{
    // 현재 빛 스택
    int LightStack { get; }

    // 최대 빛 스택
    int MaxLightStack { get; }

    // 빛 스택을 amount만큼 올림
    // 최대치를 넘지 않고, 피격 시간에 따른 감소 타이머를 초기화한다
    void AddLightStack(int amount);

    // 일정 시간동안 빛 타입 공격을 피격당하지 않았을 때 스택을 감소시키는 함수
    void MinusLightStack(int amount);

    // 빛 스택을 모두 소모하고, 소모한 스택 수를 반환. 스택이 없으면 0
    int ConsumeLightStack();

    // 최대 빛 스택을 변경
    void ChangeMaxLightStack(int maxLightStack);
}
