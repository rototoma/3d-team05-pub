using UnityEngine;
using UnityEngine.UI;

// 원호(고리의 일부)를 메시로 그리는 UI 그래픽. 스프라이트 없이 반지름·두께·각도만으로 그린다.
// 각도는 RectTransform 피벗을 중심으로, 오른쪽(+x)이 0°이고 반시계 방향으로 커진다.
// 가장자리는 _feather 픽셀만큼 부드럽게 흐려 계단 현상을 줄인다. 색은 Graphic.color를 쓴다.
[RequireComponent(typeof(CanvasRenderer))]
public class UI_ArcGraphic : MaskableGraphic
{
    // 호를 쪼갤 때 한 조각의 최대 각도
    private const float MaxSegmentDegrees = 3f;
    private const int CapSegments = 8;

    [Tooltip("호 중심선까지의 반지름(px)")]
    [SerializeField] private float _radius = 44f;
    [Tooltip("호의 두께(px)")]
    [SerializeField] private float _thickness = 4f;
    [Tooltip("시작 각도(°). 오른쪽이 0°, 반시계 방향으로 커진다")]
    [SerializeField] private float _startAngle;
    [Tooltip("끝 각도(°)")]
    [SerializeField] private float _endAngle = 90f;
    [Tooltip("가장자리를 부드럽게 흐리는 폭(px)")]
    [SerializeField] private float _feather = 1f;
    [Tooltip("양 끝을 둥글게 그린다. 둥근 끝도 시작~끝 각도 안에 들어가도록 그린다")]
    [SerializeField] private bool _roundCaps = true;

    public float Radius
    {
        get => _radius;
        set => SetFloat(ref _radius, value);
    }

    public float Thickness
    {
        get => _thickness;
        set => SetFloat(ref _thickness, value);
    }

    public float Feather
    {
        get => _feather;
        set => SetFloat(ref _feather, value);
    }

    public bool RoundCaps
    {
        get => _roundCaps;
        set
        {
            if (_roundCaps == value) return;
            _roundCaps = value;
            SetVerticesDirty();
        }
    }

    /// 시작·끝 각도(°)를 함께 바꾼다. 값이 같으면 메시를 다시 만들지 않는다.
    public void SetAngles(float startAngle, float endAngle)
    {
        if (Mathf.Approximately(_startAngle, startAngle) && Mathf.Approximately(_endAngle, endAngle)) return;

        _startAngle = startAngle;
        _endAngle = endAngle;
        SetVerticesDirty();
    }

    private void SetFloat(ref float field, float value)
    {
        if (Mathf.Approximately(field, value)) return;

        field = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        float sweep = _endAngle - _startAngle;
        if (Mathf.Abs(sweep) < 0.01f || _radius <= 0f || _thickness <= 0f) return;

        Vector2 center = PivotOffset();
        float halfThickness = _thickness * 0.5f;
        float feather = Mathf.Clamp(_feather, 0f, _thickness);
        float sign = Mathf.Sign(sweep);
        float start = _startAngle;
        float end = _endAngle;

        // 둥근 끝이 각도 범위 밖으로 나가지 않도록 양 끝을 끝 반지름만큼 안으로 당긴다.
        // 너무 짧아 당길 수 없으면 가운데 한 점에 둥근 점으로 그린다.
        if (_roundCaps)
        {
            float inset = halfThickness / _radius * Mathf.Rad2Deg;
            if (Mathf.Abs(sweep) <= inset * 2f)
            {
                float mid = (start + end) * 0.5f;
                start = mid;
                end = mid;
            }
            else
            {
                start += inset * sign;
                end -= inset * sign;
            }
        }

        AddBand(vh, center, start, end, halfThickness, feather);

        if (_roundCaps)
        {
            AddCap(vh, center, start, -sign, halfThickness, feather);
            AddCap(vh, center, end, sign, halfThickness, feather);
        }
    }

    // 호 몸통. 각 각도마다 바깥 흐림·바깥·안·안 흐림 네 점을 두고 이웃 각도와 사각형으로 잇는다.
    private void AddBand(VertexHelper vh, Vector2 center, float start, float end, float halfThickness, float feather)
    {
        float sweep = end - start;
        if (Mathf.Abs(sweep) < 0.0001f) return;

        int segments = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweep) / MaxSegmentDegrees));
        float coreHalf = Mathf.Max(0f, halfThickness - feather * 0.5f);
        float outerHalf = halfThickness + feather * 0.5f;
        float[] radii = { _radius + outerHalf, _radius + coreHalf, _radius - coreHalf, _radius - outerHalf };
        float[] alphas = { 0f, 1f, 1f, 0f };

        int baseIndex = vh.currentVertCount;
        for (int i = 0; i <= segments; i++)
        {
            float angle = (start + sweep * i / segments) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (int k = 0; k < 4; k++)
            {
                AddVertex(vh, center + dir * Mathf.Max(0f, radii[k]), alphas[k]);
            }
        }

        for (int i = 0; i < segments; i++)
        {
            int a = baseIndex + i * 4;
            int b = a + 4;
            for (int k = 0; k < 3; k++)
            {
                vh.AddTriangle(a + k, b + k, b + k + 1);
                vh.AddTriangle(a + k, b + k + 1, a + k + 1);
            }
        }
    }

    // 끝 각도 지점에 반원을 붙인다. outward는 호가 진행하는 방향(+1 반시계, -1 시계).
    private void AddCap(VertexHelper vh, Vector2 center, float angleDeg, float outward, float halfThickness, float feather)
    {
        float angle = angleDeg * Mathf.Deg2Rad;
        Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Vector2 tangent = new Vector2(-radial.y, radial.x) * outward;
        Vector2 capCenter = center + radial * _radius;

        float coreHalf = Mathf.Max(0f, halfThickness - feather * 0.5f);
        float outerHalf = halfThickness + feather * 0.5f;

        int centerIndex = vh.currentVertCount;
        AddVertex(vh, capCenter, 1f);

        // 바깥쪽 법선(+radial)에서 진행 방향(tangent)을 지나 안쪽 법선(-radial)까지 반 바퀴
        for (int i = 0; i <= CapSegments; i++)
        {
            float t = Mathf.PI * i / CapSegments;
            Vector2 dir = radial * Mathf.Cos(t) + tangent * Mathf.Sin(t);
            AddVertex(vh, capCenter + dir * coreHalf, 1f);
            AddVertex(vh, capCenter + dir * outerHalf, 0f);
        }

        for (int i = 0; i < CapSegments; i++)
        {
            int core = centerIndex + 1 + i * 2;
            int nextCore = core + 2;
            vh.AddTriangle(centerIndex, core, nextCore);
            vh.AddTriangle(core, core + 1, nextCore + 1);
            vh.AddTriangle(core, nextCore + 1, nextCore);
        }
    }

    private void AddVertex(VertexHelper vh, Vector2 position, float alpha)
    {
        Color32 c = color;
        c.a = (byte)Mathf.RoundToInt(c.a * alpha);
        vh.AddVert(position, c, Vector4.zero);
    }

    // 메시 좌표는 RectTransform 피벗 기준이다. 피벗이 가운데가 아니어도 rect 가운데를 원의 중심으로 쓴다.
    private Vector2 PivotOffset()
    {
        return rectTransform.rect.center;
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        _thickness = Mathf.Max(0f, _thickness);
        _feather = Mathf.Max(0f, _feather);
    }
#endif
}
