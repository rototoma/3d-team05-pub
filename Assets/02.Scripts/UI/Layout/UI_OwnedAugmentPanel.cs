using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// ESC 창에 지금 보유한 증강을 아이콘으로 늘어놓는다. 아이콘에 마우스를 올리면 설명 툴팁을 띄운다.
/// 창이 열릴 때(이 오브젝트가 켜질 때)마다 플레이어의 보유 증강(PlayerAugmentation.Stacks)을 읽어 다시 그린다.
/// 증강은 고른 순서대로 놓인다. 플레이어 코드는 읽기만 하고 고치지 않는다.
/// 창이 닫히면(꺼지면) 툴팁도 함께 숨긴다.
/// </summary>
public class UI_OwnedAugmentPanel : MonoBehaviour
{
    [Header("구성")]
    [Tooltip("아이콘이 놓일 부모(GridLayoutGroup)")]
    [SerializeField] private Transform _slotContainer;
    [Tooltip("복제해서 쓸 아이콘 칸. 꺼 둔 채로 둔다")]
    [SerializeField] private UI_OwnedAugmentSlot _slotTemplate;
    [Tooltip("보유한 증강이 없을 때 보이는 안내 문구")]
    [SerializeField] private GameObject _emptyMessage;
    [Tooltip("제목 옆 보유 개수 표시. 비워도 된다")]
    [SerializeField] private TextMeshProUGUI _countText;
    [SerializeField] private UI_AugmentTooltip _tooltip;

    [Header("아이콘")]
    [Tooltip("증강 카드와 같은 아이콘을 쓰도록 같은 아이콘 묶음을 연결한다. 비우면 증강 데이터의 이미지를 쓴다")]
    [SerializeField] private AugmentIconSetSO _iconSet;

    [Header("분류별 색")]
    [SerializeField] private AugmentTypeColors _lightColors = AugmentTypeColors.DefaultLight;
    [SerializeField] private AugmentTypeColors _darkColors = AugmentTypeColors.DefaultDark;
    [SerializeField] private AugmentTypeColors _commonColors = AugmentTypeColors.DefaultCommon;

    [Header("문구")]
    [Tooltip("{0}에 보유한 증강 종류 수가 들어간다")]
    [SerializeField] private string _countFormat = "{0}종 보유";

    private readonly List<UI_OwnedAugmentSlot> _slots = new List<UI_OwnedAugmentSlot>();
    private UI_OwnedAugmentSlot _hoveredSlot;

    private void OnEnable()
    {
        Refresh();
    }

    private void OnDisable()
    {
        HideTooltip();
    }

    /// <summary>플레이어의 보유 증강을 다시 읽어 아이콘을 새로 놓는다.</summary>
    public void Refresh()
    {
        HideTooltip();
        ClearSlots();

        IReadOnlyDictionary<AugmentationDataSO, int> stacks = GetOwnedStacks();
        int count = 0;
        if (stacks != null)
        {
            foreach (KeyValuePair<AugmentationDataSO, int> pair in stacks)
            {
                if (pair.Key == null || pair.Value <= 0) continue;

                CreateSlot(pair.Key, pair.Value);
                count++;
            }
        }

        if (_emptyMessage != null)
        {
            _emptyMessage.SetActive(count == 0);
        }

        if (_countText != null)
        {
            _countText.text = string.Format(_countFormat, count);
        }
    }

    private static IReadOnlyDictionary<AugmentationDataSO, int> GetOwnedStacks()
    {
        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null) return null;

        PlayerStatus status = PlayerManager.Instance.Player.GetComponent<PlayerStatus>();
        return status != null && status.Augmentation != null ? status.Augmentation.Stacks : null;
    }

    private void CreateSlot(AugmentationDataSO data, int stackCount)
    {
        UI_OwnedAugmentSlot slot = Instantiate(_slotTemplate, _slotContainer);
        slot.gameObject.SetActive(true);
        slot.name = data.NameText;

        Sprite icon = _iconSet != null && _iconSet.TryGetIcon(data, out Sprite setIcon) ? setIcon : data.Image;
        slot.SetUp(data, stackCount, icon, GetColors(data.Type), ShowTooltip, HandleHoverEnd);
        _slots.Add(slot);
    }

    private void ClearSlots()
    {
        foreach (UI_OwnedAugmentSlot slot in _slots)
        {
            if (slot != null)
            {
                // Destroy는 프레임 끝에 지우므로, 그 전에 격자 배치에서 빠지도록 먼저 끈다.
                slot.gameObject.SetActive(false);
                Destroy(slot.gameObject);
            }
        }

        _slots.Clear();
    }

    private AugmentTypeColors GetColors(AugmentationType type)
    {
        return type switch
        {
            AugmentationType.Light => _lightColors,
            AugmentationType.Dark => _darkColors,
            _ => _commonColors,
        };
    }

    private void ShowTooltip(UI_OwnedAugmentSlot slot)
    {
        _hoveredSlot = slot;
        if (_tooltip != null)
        {
            // 툴팁은 이 창 바깥 옆에 띄워 다른 아이콘을 가리지 않게 한다.
            _tooltip.Show(slot.Data, slot.StackCount, slot.Colors, slot.RectTransform, (RectTransform)transform);
        }
    }

    // 다른 아이콘으로 바로 옮겨 가면 새 아이콘의 Enter가 먼저 올 수 있으므로, 지금 보여 주는 아이콘에서 나갈 때만 숨긴다.
    private void HandleHoverEnd(UI_OwnedAugmentSlot slot)
    {
        if (_hoveredSlot == slot)
        {
            HideTooltip();
        }
    }

    private void HideTooltip()
    {
        _hoveredSlot = null;
        if (_tooltip != null)
        {
            _tooltip.Hide();
        }
    }
}
