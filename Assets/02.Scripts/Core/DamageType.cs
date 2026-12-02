/// <summary>피해의 속성. 빛 스택·빛 폭발·그로기 판정처럼 속성에 따라 달라지는 규칙에 쓴다.</summary>
public enum DamageType
{
    /// <summary>속성이 없는 피해 (몬스터의 공격 등)</summary>
    None,
    /// <summary>빛 공격. 대상에게 빛 스택을 쌓는다.</summary>
    Light,
    /// <summary>어둠 공격. 대상에게 빛 스택이 있으면 빛 폭발을 일으킨다.</summary>
    Dark
}