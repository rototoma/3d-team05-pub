using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 직사각형 범위 공격(돌진 등) 경고 표시. 자신의 Transform 위치에서 앞(forward) 방향으로 길이만큼, 좌우로 폭만큼 그린다.
/// Decal Projector는 아래(-Y)를 향하도록 X축으로 90° 회전되어 있어야 한다(로컬 Y가 앞쪽).
/// Ring은 전체 범위를 보여 주고, Fill은 진행률에 따라 채워지는 직사각형이다. Fill 방향은 두 가지다.
///  - Lengthwise(세로): 시작점에서 앞쪽 끝으로 자란다.
///  - Widthwise(가로): 중심선에서 양옆으로 넓어진다.
/// 공통 동작(진행률·페이드·자체 타이머·테두리 이미지·Released)은 AoEIndicator를 따른다.
///  - 외부 구동: Show(origin, rotation, length, width) → 매 프레임 SetProgress(0~1) → Hide.
///  - 자체 타이머: Play(origin, rotation, length, width, duration).
/// 테두리 이미지는 정사각형이면 늘어나 보이므로 직사각형용 이미지를 쓴다.
/// </summary>
[DisallowMultipleComponent]
public class RectangleAoEIndicator : AoEIndicator
{
    /// <summary>
    /// Fill이 채워지는 방향.
    /// </summary>
    public enum FillDirection
    {
        Lengthwise, // 세로: 시작점 → 앞쪽 끝
        Widthwise,  // 가로: 중심선 → 양옆
    }

    [Header("Size")]
    [Tooltip("길이를 따로 넘기지 않을 때 쓰는 앞쪽 길이(m)")]
    [Min(0.01f)]
    [SerializeField] private float _defaultLength = 8f;
    [Tooltip("폭을 따로 넘기지 않을 때 쓰는 폭(m)")]
    [Min(0.01f)]
    [SerializeField] private float _defaultWidth = 2f;

    [Header("Fill")]
    [Tooltip("Fill이 채워지는 방향. Lengthwise는 시작점에서 앞으로, Widthwise는 중심선에서 양옆으로 채운다")]
    [SerializeField] private FillDirection _fillDirection = FillDirection.Lengthwise;

    private float _length;
    private float _width;

    #region Properties
    public float Length => _length;
    public float Width => _width;
    public FillDirection Direction => _fillDirection;
    #endregion

    /// <summary>
    /// 현재 Transform 위치·방향을 기준으로 기본 길이·폭의 경고를 띄운다.
    /// </summary>
    public void Show()
    {
        Show(_defaultLength, _defaultWidth);
    }

    /// <summary>
    /// 현재 Transform 위치·방향을 기준으로 앞쪽 length, 폭 width인 경고를 띄운다. 진행률은 0에서 시작하며 SetProgress로 직접 넘긴다.
    /// </summary>
    public void Show(float length, float width)
    {
        _length = Mathf.Max(MinSize, length);
        _width = Mathf.Max(MinSize, width);
        BeginShow();
    }

    /// <summary>
    /// origin에서 rotation의 앞쪽으로 기본 길이·폭의 경고를 띄운다.
    /// </summary>
    public void Show(Vector3 origin, Quaternion rotation)
    {
        Show(origin, rotation, _defaultLength, _defaultWidth);
    }

    /// <summary>
    /// origin에서 rotation의 앞쪽으로 length만큼, 기본 폭으로 경고를 띄운다.
    /// </summary>
    public void Show(Vector3 origin, Quaternion rotation, float length)
    {
        Show(origin, rotation, length, _defaultWidth);
    }

    /// <summary>
    /// origin에서 rotation의 앞쪽으로 length만큼, 폭 width인 경고를 띄운다.
    /// </summary>
    public void Show(Vector3 origin, Quaternion rotation, float length, float width)
    {
        transform.SetPositionAndRotation(origin, rotation);
        Show(length, width);
    }

    /// <summary>
    /// origin에서 direction 방향(수평 성분만 사용)으로 length만큼, 폭 width인 경고를 띄운다.
    /// direction의 수평 성분이 0이면 현재 방향을 유지한다.
    /// </summary>
    public void Show(Vector3 origin, Vector3 direction, float length, float width)
    {
        Show(origin, ToFlatRotation(direction), length, width);
    }

    /// <summary>
    /// 경고를 띄우고 duration초 동안 스스로 채운다. 다 차면 Filled를 알리고 사라진다.
    /// </summary>
    public void Play(Vector3 origin, Quaternion rotation, float length, float width, float duration)
    {
        Show(origin, rotation, length, width);
        BeginTimer(duration);
    }

    /// <summary>
    /// direction 방향(수평 성분만 사용)으로 경고를 띄우고 duration초 동안 스스로 채운다.
    /// </summary>
    public void Play(Vector3 origin, Vector3 direction, float length, float width, float duration)
    {
        Play(origin, ToFlatRotation(direction), length, width, duration);
    }

    /// <summary>
    /// 앞쪽 길이를 바꾼다. 표시 중에도 바로 반영된다.
    /// </summary>
    public void SetLength(float length)
    {
        _length = Mathf.Max(MinSize, length);
        ApplyVisuals();
    }

    /// <summary>
    /// 폭을 바꾼다. 표시 중에도 바로 반영된다.
    /// </summary>
    public void SetWidth(float width)
    {
        _width = Mathf.Max(MinSize, width);
        ApplyVisuals();
    }

    /// <summary>
    /// 길이와 폭을 함께 바꾼다. 표시 중에도 바로 반영된다.
    /// </summary>
    public void SetSize(float length, float width)
    {
        _length = Mathf.Max(MinSize, length);
        _width = Mathf.Max(MinSize, width);
        ApplyVisuals();
    }

    /// <summary>
    /// Fill이 채워지는 방향을 바꾼다. 표시 중에도 바로 반영된다.
    /// </summary>
    public void SetFillDirection(FillDirection direction)
    {
        _fillDirection = direction;
        ApplyVisuals();
    }

    protected override void InitializeDefaultSize()
    {
        if (_length <= 0f)
        {
            _length = _defaultLength;
        }

        if (_width <= 0f)
        {
            _width = _defaultWidth;
        }
    }

    protected override void ApplyShape(DecalProjector ringProjector, DecalProjector fillProjector, float projectionDepth, float fillRatio)
    {
        // Projector 로컬 X = 폭, 로컬 Y = 앞쪽, 로컬 Z = 투영 깊이. pivot을 앞으로 길이의 절반만큼 밀어 시작점이 Transform 위치가 되게 한다
        ringProjector.pivot = new Vector3(0f, _length * 0.5f, 0f);
        ringProjector.size = new Vector3(_width, _length, projectionDepth);

        float fillWidth = _width;
        float fillLength = _length;
        float filledSize;
        if (_fillDirection == FillDirection.Lengthwise)
        {
            filledSize = _length * fillRatio;
            fillLength = Mathf.Max(filledSize, MinVisibleFill);
        }
        else
        {
            filledSize = _width * fillRatio;
            fillWidth = Mathf.Max(filledSize, MinVisibleFill);
        }

        fillProjector.enabled = filledSize > MinVisibleFill;
        fillProjector.pivot = new Vector3(0f, fillLength * 0.5f, 0f);
        fillProjector.size = new Vector3(fillWidth, fillLength, projectionDepth);
    }

    private Quaternion ToFlatRotation(Vector3 direction)
    {
        direction.y = 0f;
        return direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction.normalized, Vector3.up) : transform.rotation;
    }
}
