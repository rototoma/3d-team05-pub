/// <summary>
/// 모드별 기본공격(좌클릭 콤보). 입력·콤보 진행은 PlayerBasicAttack이 맡고, 실제 공격 효과는 이 인터페이스의 구현이 맡는다.
/// </summary>
public interface IBasicAttack
{
    /// <summary>콤보의 타수</summary>
    int ComboLength { get; }

    /// <summary>comboIndex(0부터)번째 공격 후 다음 공격이 가능해질 때까지의 시간</summary>
    float GetInterval(int comboIndex);

    /// <summary>
    /// 공격에 드는 마나를 낸다. 낼 수 없으면 아무것도 쓰지 않고 false를 돌려주며, 이번 공격은 나가지 않는다.
    /// Execute 바로 앞에서 한 번 부른다.
    /// </summary>
    bool TryPayCost();

    /// <summary>comboIndex(0부터)번째 공격을 실행한다. attackPower는 피해 계수를 곱하기 전의 공격력이다.</summary>
    void Execute(int comboIndex, float attackPower);
}
