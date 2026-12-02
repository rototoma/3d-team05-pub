using TMPro;
using UnityEngine;

// 화면 중앙 아래에 뜨는 상호작용 안내. 예: [E] 다음 구역으로 이동
// 표시 여부는 상호작용 대상(포탈 등)이 UIManager를 거쳐 정한다.
public class UI_InteractPrompt : MonoBehaviour
{
    [SerializeField] private GameObject _content;
    [SerializeField] private TextMeshProUGUI _keyText;
    [SerializeField] private TextMeshProUGUI _labelText;

    [Tooltip("패널 최소 너비. 문구가 길면 문구에 맞춰 넓어진다.")]
    [SerializeField, Min(0f)] private float _minWidth = 320f;

    private void Awake()
    {
        Hide();
    }

    public void Show(string key, string label)
    {
        if (_keyText != null) _keyText.text = key;
        if (_labelText != null) _labelText.text = label;

        _content.SetActive(true);
        FitWidthToLabel();
    }

    // 문구는 패널 좌우 여백 안에 늘어나 있으므로, 여백을 유지한 채 문구 길이만큼 패널을 넓힌다.
    private void FitWidthToLabel()
    {
        if (_labelText == null) return;

        var contentRect = (RectTransform)_content.transform;
        float padding = contentRect.rect.width - _labelText.rectTransform.rect.width;
        float width = Mathf.Max(_minWidth, _labelText.preferredWidth + padding);
        contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    public void Hide()
    {
        _content.SetActive(false);
    }
}
