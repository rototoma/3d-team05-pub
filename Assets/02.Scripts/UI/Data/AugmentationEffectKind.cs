using System;

// 증강 효과를 구현하는 방식 (상세기획서 6번 문서 3-1항)
// 에셋에 비트 값으로 저장되므로 기존 값을 바꾸지 말고, 새 항목은 다음 비트로 추가한다.
[Flags]
public enum AugmentationEffectKind
{
    None = 0,
    StatModifier = 1 << 0,  // 상시 수치. 기본값 × (1 + 증가율 × 중첩)으로 매번 다시 계산한다.
    OnAcquire = 1 << 1,     // 획득 즉시. 고를 때 한 번만 실행한다(예: 최대 체력 증가의 회복).
    EventTrigger = 1 << 2,  // 이벤트 발동. 모드 전환·돌진 등 특정 시점에 실행한다.
    PatternChange = 1 << 3, // 공격 방식 변경. 공격 코드 자체가 달라진다.
}
