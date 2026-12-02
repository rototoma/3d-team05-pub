using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_AugmentSlot : MonoBehaviour
{
    private Image _icon;
    private TextMeshProUGUI _stackCount;

    // TODO : Slot에 마우스 호버링 했을 때 증강 설명이 뜨게끔 description 변수 등을 추가

    private void Awake()
    {
        _icon = GetComponentInChildren<Image>();
        _stackCount = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void Init(Sprite icon, int stackCount)
    {
        // 아이콘이 없는 증강은 프리팹 기본 아이콘을 그대로 두고, 개수는 항상 표시한다.
        if (icon != null) _icon.sprite = icon;

        SetStackCount(stackCount);
    }

    public void SetStackCount(int stackCount)
    {
        _stackCount.text = $"x{stackCount}";
    }
}
