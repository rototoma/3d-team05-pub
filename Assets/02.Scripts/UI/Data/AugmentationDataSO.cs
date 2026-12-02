using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "Augmentation", menuName = "Data/UI/Augmentation")]
public class AugmentationDataSO : ScriptableObject
{
    [SerializeField] private AugmentationType _type;
    [SerializeField] private Sprite _image;
    [SerializeField] private string _nameText;

    [Tooltip("숫자를 직접 쓰지 않고 {수치이름:형식}으로 적는다. 예: 우클릭 광선 폭 +{BeamWidthRate:%}")]
    [SerializeField]
    [TextArea(1, 4)] private string _descriptionText;

    [Header("증강 수치")]
    [SerializeField] private AugmentationId _id;

    [Tooltip("같은 증강을 고를 수 있는 최대 횟수")]
    [Min(1)]
    [SerializeField] private int _maxStack = 1;

    [Tooltip("효과가 붙는 공격·시스템. 분류와 다를 수 있다(예: 파열 증폭은 어둠 분류지만 빛 폭발).")]
    [SerializeField] private AugmentationTarget _targets;

    [Tooltip("효과 구현 방식")]
    [SerializeField] private AugmentationEffectKind _effectKinds;

    [SerializeField] private AugmentationStat[] _stats = Array.Empty<AugmentationStat>();

    public AugmentationType Type => _type;
    public Sprite Image => _image;
    public string NameText => _nameText;

    // 1중첩 기준으로 수치를 채운 설명. 중첩별 설명은 GetDescription / GetUpgradeDescription을 쓴다.
    public string DescriptionText => GetDescription(1);
    // 수치를 채우기 전의 원문 템플릿
    public string DescriptionTemplate => _descriptionText;

    public AugmentationId Id => _id;
    public int MaxStack => _maxStack;
    public AugmentationTarget Targets => _targets;
    public AugmentationEffectKind EffectKinds => _effectKinds;
    public AugmentationStat[] Stats => _stats;

    // stackCount 중첩일 때의 설명 (HUD·일시정지·결과 화면)
    public string GetDescription(int stackCount) => AugmentationTextFormatter.Format(this, stackCount);

    // 선택 카드 설명. 이미 가진 증강이면 "+60% → +120%"처럼 다음 단계를 함께 보여준다.
    public string GetUpgradeDescription(int currentStack) => AugmentationTextFormatter.FormatUpgrade(this, currentStack);

    public bool HasTarget(AugmentationTarget target) => (_targets & target) != 0;
    public bool HasEffectKind(AugmentationEffectKind kind) => (_effectKinds & kind) != 0;

    // 수치가 없으면 0을 반환한다. stackCount : 이 증강을 고른 횟수(1부터)
    public float GetValue(AugmentationStatType statType, int stackCount = 1)
    {
        return TryGetValue(statType, stackCount, out float value) ? value : 0f;
    }

    public bool TryGetValue(AugmentationStatType statType, int stackCount, out float value)
    {
        if (TryGetStat(statType, out AugmentationStat stat))
        {
            value = stat.GetValue(stackCount);
            return true;
        }

        value = 0f;
        return false;
    }

    public bool TryGetStat(AugmentationStatType statType, out AugmentationStat result)
    {
        if (_stats != null)
        {
            foreach (AugmentationStat stat in _stats)
            {
                if (stat.Type == statType)
                {
                    result = stat;
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    public void Apply()
    {
        // 플레이어의 증강 데이터를 적용하는 메서드를 호출
        // ex) PlayerManager.Instance.ApplyAug(증강 데이터 변수);
    }
}
