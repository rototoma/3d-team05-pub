using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 런 종료 후 영구 강화 선택 화면(6번 문서). 체력·공격력·이동속도 카드 중 1장을 고르면 단계를 올려 저장하고 콜백으로 알린다.
// 최대 단계인 선택지는 카드를 비활성화한다. 셋 다 최대이면 Show가 false를 돌려주고 화면을 띄우지 않는다.
// 꺼진 오브젝트의 Awake는 처음 켜질 때 실행되므로 여기서 스스로 끄지 않는다. 씬에 꺼진 채로 둔다.
public class UI_EnhancementPanel : MonoBehaviour
{
    [SerializeField] private PlayerMetaUpgradeSO _metaUpgrade;
    [Tooltip("왼쪽부터 체력, 공격력, 이동속도 카드")]
    [SerializeField] private UI_Enhancement[] _cards;

    private static readonly MetaUpgradeType[] CardTypes =
    {
        MetaUpgradeType.MaxHp,
        MetaUpgradeType.AttackPower,
        MetaUpgradeType.MoveSpeed,
    };

    private Action<MetaUpgradeType> _onSelected;
    private bool _isSelected;

    // 패널이 켜져 있는 동안 1·2·3 키로 왼쪽·가운데·오른쪽 카드를 고른다(숫자 패드 포함).
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
        {
            SelectCard(0);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
        {
            SelectCard(1);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
        {
            SelectCard(2);
        }
    }

    /// <summary>
    /// 카드를 채워 화면을 띄운다. 고르면 단계를 올려 저장한 뒤 onSelected를 부른다.
    /// 참조가 비었거나 모든 선택지가 최대 단계이면 띄우지 않고 false를 돌려준다.
    /// </summary>
    public bool Show(Action<MetaUpgradeType> onSelected)
    {
        if (!Validate() || _metaUpgrade.IsAllMaxLevel())
        {
            return false;
        }

        _onSelected = onSelected;
        _isSelected = false;

        for (int i = 0; i < _cards.Length; i++)
        {
            MetaUpgradeType type = CardTypes[i];
            PlayerMetaUpgradeSO.Entry entry = _metaUpgrade.Get(type);
            int level = _metaUpgrade.GetLevel(type);
            string description = $"{GetDescription(type, entry.ValuePerLevel)}\n({level} / {entry.MaxLevel})";

            _cards[i].SetUp(type, GetName(type), description, !_metaUpgrade.IsMaxLevel(type), Select);
        }

        gameObject.SetActive(true);
        return true;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void SelectCard(int index)
    {
        if (_cards != null && index < _cards.Length && _cards[index] != null)
        {
            _cards[index].Select();
        }
    }

    // 클릭과 키 입력이 같은 프레임에 겹쳐도 한 번만 반영한다.
    private void Select(MetaUpgradeType type)
    {
        if (_isSelected || !_metaUpgrade.TryLevelUp(type))
        {
            return;
        }

        _isSelected = true;
        Hide();
        _onSelected?.Invoke(type);
    }

    private static string GetName(MetaUpgradeType type)
    {
        switch (type)
        {
            case MetaUpgradeType.MaxHp:
            {
                return "체력 강화";
            }
            case MetaUpgradeType.AttackPower:
            {
                return "공격력 강화";
            }
            case MetaUpgradeType.MoveSpeed:
            {
                return "이동속도 강화";
            }
            default:
            {
                return type.ToString();
            }
        }
    }

    private static string GetDescription(MetaUpgradeType type, float valuePerLevel)
    {
        switch (type)
        {
            case MetaUpgradeType.MaxHp:
            {
                return $"최대 체력 +{valuePerLevel:0.##}";
            }
            case MetaUpgradeType.AttackPower:
            {
                return $"공격력 +{valuePerLevel:0.##}";
            }
            case MetaUpgradeType.MoveSpeed:
            {
                return $"이동속도 +{valuePerLevel:0.##}m/s";
            }
            default:
            {
                return string.Empty;
            }
        }
    }

    // Inspector에서 할당해야 하는 참조를 검사한다. 패널은 꺼진 채 시작하므로 Show에서 검사한다.
    private bool Validate()
    {
        bool isValid = true;

        if (_metaUpgrade == null)
        {
            Debug.LogError($"[{nameof(UI_EnhancementPanel)}] {nameof(_metaUpgrade)}가 할당되지 않았습니다.", this);
            isValid = false;
        }

        if (_cards == null || _cards.Length != CardTypes.Length)
        {
            Debug.LogError($"[{nameof(UI_EnhancementPanel)}] {nameof(_cards)}에 카드 {CardTypes.Length}장이 필요합니다.", this);
            return false;
        }

        for (int i = 0; i < _cards.Length; i++)
        {
            if (_cards[i] == null)
            {
                Debug.LogError($"[{nameof(UI_EnhancementPanel)}] {nameof(_cards)}[{i}]이 할당되지 않았습니다.", this);
                isValid = false;
            }
        }

        return isValid;
    }
}
