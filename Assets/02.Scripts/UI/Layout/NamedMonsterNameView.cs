using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 보스 이름 표시
public class NamedMonsterNameView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private Image _emblem;
    [SerializeField] private Sprite _lightSprite;
    [SerializeField] private Sprite _darkSprite;

    public void SetAttribute(DamageType attribute)
    {
        if (_emblem == null) return;

        if (attribute == DamageType.Light) _emblem.sprite = _lightSprite;
        else if (attribute == DamageType.Dark) _emblem.sprite = _darkSprite;
    }

    // 엠블럼을 보이거나 숨긴다. 이름 줄의 레이아웃이 남은 요소를 가운데로 다시 정렬한다.
    public void SetEmblemVisible(bool visible)
    {
        if (_emblem == null) return;

        _emblem.gameObject.SetActive(visible);
    }

    public void SetName(string bossName)
    {
        if (_text == null) return;

        _text.text = bossName;
    }
}
