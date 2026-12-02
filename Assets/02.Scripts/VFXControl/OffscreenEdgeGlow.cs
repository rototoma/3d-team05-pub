using UnityEngine;

/// <summary>
/// 대상이 카메라 화면 밖에 있으면, 대상이 있는 방향의 화면 가장자리를 빛나게 한다.
/// Screen Space - Overlay 캔버스 안에 두고, _glow는 화면 가운데에 앵커를 둔 이미지 묶음이다. 색은 이미지 색으로 정한다.
/// 대상이 카메라 뒤에 있어도 화면을 기준으로 뒤집어 가장 가까운 가장자리를 가리킨다.
/// 대상은 SetTarget으로 지정하고, 다른 조건이 필요하면 TryGetTargetPosition을 override한다.
/// </summary>
public class OffscreenEdgeGlow : MonoBehaviour
{
    [Tooltip("가장자리에 놓을 빛 이미지 묶음. 로컬 X축이 화면 가장자리를 따라 눕도록 회전한다")]
    [SerializeField] private RectTransform _glow;
    [SerializeField] private CanvasGroup _canvasGroup;

    [Header("판정")]
    [Tooltip("뷰포트 밖으로 이만큼(0~0.5) 더 나가야 화면 밖으로 본다. 가장자리에서 깜빡이지 않게 한다")]
    [SerializeField, Range(0f, 0.5f)] private float _viewportMargin = 0.02f;

    [Header("표시")]
    [Tooltip("빛 중심을 화면 가장자리에서 안쪽으로 들이는 거리(캔버스 단위). 0이면 빛의 절반이 화면 밖에 걸친다")]
    [SerializeField] private float _edgeInset = 0f;
    [Tooltip("빛 중심이 화면 모서리에 이 거리(캔버스 단위)보다 가까워지지 않게 한다. 모서리 쪽에서도 빛이 변 위에 남도록 Core 이미지 폭의 절반 정도로 둔다")]
    [SerializeField, Min(0f)] private float _cornerInset = 90f;
    [Tooltip("초당 투명도 변화량. 나타나고 사라지는 속도")]
    [SerializeField, Min(0.01f)] private float _fadeSpeed = 6f;
    [Tooltip("맥동 속도(라디안/초)")]
    [SerializeField, Min(0f)] private float _pulseSpeed = 7f;
    [Tooltip("맥동 세기(0이면 맥동 없음)")]
    [SerializeField, Range(0f, 1f)] private float _pulseAmount = 0.3f;

    private Transform _target;
    private Camera _camera;
    private Canvas _canvas;
    private float _alpha;

    public Transform Target => _target;

    protected virtual void Awake()
    {
        _canvas = GetComponentInParent<Canvas>();

        _alpha = 0f;
        if (_canvasGroup != null) _canvasGroup.alpha = 0f;
    }

    /// <summary>표시할 대상을 바꾼다. null이면 서서히 사라진다.</summary>
    public void SetTarget(Transform target)
    {
        _target = target;
    }

    private void LateUpdate()
    {
        if (_glow == null || _canvasGroup == null) return;

        bool isVisible = TryGetEdgePosition(out Vector2 position, out float angle);
        if (isVisible)
        {
            _glow.anchoredPosition = position;
            _glow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        _alpha = Mathf.MoveTowards(_alpha, isVisible ? 1f : 0f, _fadeSpeed * Time.deltaTime);
        float pulse = 1f - _pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * _pulseSpeed));
        _canvasGroup.alpha = _alpha * pulse;
    }

    /// <summary>가리킬 월드 위치. 표시하지 않을 때는 false.</summary>
    protected virtual bool TryGetTargetPosition(out Vector3 position)
    {
        position = Vector3.zero;
        if (_target == null || !_target.gameObject.activeInHierarchy) return false;

        position = _target.position;
        return true;
    }

    // 대상이 화면 밖이면 대상 방향의 화면 가장자리 위치(캔버스 가운데 기준)와 회전 각도를 구한다.
    private bool TryGetEdgePosition(out Vector2 position, out float angle)
    {
        position = Vector2.zero;
        angle = 0f;

        if (!TryGetTargetPosition(out Vector3 worldPosition)) return false;
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return false;

        Vector3 viewport = _camera.WorldToViewportPoint(worldPosition);
        bool isBehind = viewport.z < 0f;
        if (!isBehind && IsInsideViewport(viewport)) return false;

        // 카메라 뒤의 점은 뷰포트 좌표가 뒤집혀 나오므로 되돌린다.
        Vector2 direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
        if (isBehind) direction = -direction;
        if (direction.sqrMagnitude < 0.000001f) direction = Vector2.down;

        // 화면 비율을 반영한 방향으로 화면 사각형과 만나는 점을 구한다.
        Vector2 halfSize = GetCanvasHalfSize();
        Vector2 scaled = new Vector2(direction.x * halfSize.x * 2f, direction.y * halfSize.y * 2f);
        float toEdgeX = Mathf.Abs(scaled.x) > 0.0001f ? halfSize.x / Mathf.Abs(scaled.x) : float.MaxValue;
        float toEdgeY = Mathf.Abs(scaled.y) > 0.0001f ? halfSize.y / Mathf.Abs(scaled.y) : float.MaxValue;
        Vector2 edge = scaled * Mathf.Min(toEdgeX, toEdgeY);

        // 만나는 변에 빛을 평평하게 붙인다. 모서리 쪽이어도 대각선으로 기울지 않고 그 변을 따라 눕는다.
        bool isSideEdge = toEdgeX <= toEdgeY;
        Vector2 outward = isSideEdge
            ? new Vector2(Mathf.Sign(scaled.x), 0f)
            : new Vector2(0f, Mathf.Sign(scaled.y));

        if (isSideEdge)
        {
            float limitY = Mathf.Max(0f, halfSize.y - _cornerInset);
            position = new Vector2(outward.x * (halfSize.x - _edgeInset), Mathf.Clamp(edge.y, -limitY, limitY));
        }
        else
        {
            float limitX = Mathf.Max(0f, halfSize.x - _cornerInset);
            position = new Vector2(Mathf.Clamp(edge.x, -limitX, limitX), outward.y * (halfSize.y - _edgeInset));
        }

        // 이미지의 로컬 +Y가 화면 안쪽을 향하도록 회전한다.
        angle = Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg + 90f;
        return true;
    }

    private bool IsInsideViewport(Vector3 viewport)
    {
        float min = -_viewportMargin;
        float max = 1f + _viewportMargin;
        return viewport.x >= min && viewport.x <= max && viewport.y >= min && viewport.y <= max;
    }

    private Vector2 GetCanvasHalfSize()
    {
        if (_canvas != null && _canvas.transform is RectTransform canvasRect)
        {
            return canvasRect.rect.size * 0.5f;
        }

        return new Vector2(Screen.width, Screen.height) * 0.5f;
    }
}
