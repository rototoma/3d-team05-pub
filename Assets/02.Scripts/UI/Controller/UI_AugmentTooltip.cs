using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 증강 아이콘 옆에 뜨는 설명 창: 이름, 분류 배지, 현재·최대 중첩, 현재 중첩 기준 설명.
/// 가로는 옆 기준(sideAnchor, 보통 아이콘들이 놓인 창) 오른쪽 바깥에, 세로는 아이콘 위끝에 맞춰 띄워 다른 아이콘을 가리지 않게 한다.
/// 화면(캔버스) 밖으로 나가면 왼쪽 바깥으로 옮기고 위아래도 안쪽으로 밀어 넣는다.
/// 마우스를 가로막지 않도록 툴팁의 그래픽은 레이캐스트를 받지 않게 둔다.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UI_AugmentTooltip : MonoBehaviour
{
    [SerializeField] private Image _border;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _badgeBackground;
    [SerializeField] private TextMeshProUGUI _badgeText;
    [SerializeField] private TextMeshProUGUI _stackText;
    [SerializeField] private TextMeshProUGUI _descriptionText;

    [Header("배치")]
    [Tooltip("아이콘과 툴팁 사이 간격(캔버스 단위)")]
    [SerializeField] private float _gap = 12f;
    [Tooltip("화면 가장자리와 띄울 최소 간격(캔버스 단위)")]
    [SerializeField] private float _screenMargin = 16f;

    [Header("문구")]
    [Tooltip("{0}에 현재 중첩, {1}에 최대 중첩이 들어간다")]
    [SerializeField] private string _stackFormat = "{0} / {1} 중첩";

    private RectTransform _rectTransform;
    private Canvas _canvas;

    // 툴팁은 평소 꺼 둔 채로 두므로 Awake 대신 처음 띄울 때 참조를 잡는다.
    private void EnsureReferences()
    {
        if (_rectTransform != null) return;

        _rectTransform = (RectTransform)transform;
        _canvas = GetComponentInParent<Canvas>(true).rootCanvas;
    }

    /// <summary>
    /// target(아이콘) 옆에 설명을 띄운다. sideAnchor를 주면 가로 위치는 그 영역의 바깥쪽에 맞춘다(비우면 아이콘 바깥쪽).
    /// </summary>
    public void Show(AugmentationDataSO data, int stackCount, AugmentTypeColors colors, RectTransform target, RectTransform sideAnchor = null)
    {
        if (data == null || target == null) return;

        EnsureReferences();

        _nameText.text = data.NameText;
        _nameText.color = colors.Accent;
        _border.color = colors.Accent;
        _badgeBackground.color = colors.BadgeBackground;
        _badgeText.color = colors.BadgeText;
        _badgeText.text = colors.BadgeLabel;
        _stackText.text = string.Format(_stackFormat, stackCount, Mathf.Max(1, data.MaxStack));
        _descriptionText.text = data.GetDescription(Mathf.Max(1, stackCount));

        gameObject.SetActive(true);
        // 문구 길이에 맞춰 크기가 정해진 뒤에 위치를 잡는다.
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
        PlaceNextTo(target, sideAnchor != null ? sideAnchor : target);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void PlaceNextTo(RectTransform target, RectTransform sideAnchor)
    {
        RectTransform canvasRect = (RectTransform)_canvas.transform;
        Rect bounds = canvasRect.rect;
        Vector2 size = _rectTransform.rect.size;
        Vector2 pivot = _rectTransform.pivot;

        GetCanvasRect(canvasRect, sideAnchor, out Vector2 sideMin, out Vector2 sideMax);
        GetCanvasRect(canvasRect, target, out _, out Vector2 targetMax);

        // 기본은 옆 기준의 오른쪽 바깥, 위쪽은 아이콘 위끝에 맞춘다. 오른쪽이 모자라면 왼쪽 바깥에 띄운다.
        float left = sideMax.x + _gap;
        if (left + size.x > bounds.xMax - _screenMargin)
        {
            left = sideMin.x - _gap - size.x;
        }

        float top = targetMax.y;
        left = Mathf.Clamp(left, bounds.xMin + _screenMargin, bounds.xMax - _screenMargin - size.x);
        top = Mathf.Clamp(top, bounds.yMin + _screenMargin + size.y, bounds.yMax - _screenMargin);

        Vector2 local = new Vector2(left + size.x * pivot.x, top - size.y * (1f - pivot.y));
        _rectTransform.position = canvasRect.TransformPoint(local);
    }

    // rect의 왼쪽 아래·오른쪽 위 모서리를 캔버스 좌표로 구한다.
    private static void GetCanvasRect(RectTransform canvasRect, RectTransform rect, out Vector2 min, out Vector2 max)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        min = canvasRect.InverseTransformPoint(corners[0]);
        max = canvasRect.InverseTransformPoint(corners[2]);
    }
}
