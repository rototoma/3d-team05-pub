using TMPro;
using UnityEngine;

// HpBar 왼쪽에 몬스터의 빛 스택 수를 표시한다. 값은 Monster가 갖고, 여기서는 그리기만 한다.
public class LightStackView : MonoBehaviour
{
    private RectTransform _rect;
    [SerializeField] private TextMeshProUGUI _count;

    public void Show(int stack)
    {
        // 스택이 없으면 숨김
        gameObject.SetActive(stack > 0);

        if (stack > 0)
        {
            _count.text = $"x{stack}";
        }
    }
}
