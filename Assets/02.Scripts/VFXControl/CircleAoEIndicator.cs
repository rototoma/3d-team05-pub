using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 원형 범위 공격 경고 표시. Ring은 전체 반경을 보여 주고, Fill은 진행률에 따라 중심에서 바깥으로 커지는 원이다.
/// 공통 동작(진행률·페이드·자체 타이머·테두리 이미지·Released)은 AoEIndicator를 따른다.
///  - 외부 구동: Show(center, radius) → 매 프레임 SetProgress(0~1) → Hide.
///  - 자체 타이머: Play(center, radius, duration).
/// </summary>
[DisallowMultipleComponent]
public class CircleAoEIndicator : AoEIndicator
{
    [Header("Size")]
    [Tooltip("반경을 따로 넘기지 않을 때 쓰는 반경(m)")]
    [Min(0.01f)]
    [SerializeField] private float _defaultRadius = 3f;

    private float _radius;

    #region Properties
    public float Radius => _radius;
    #endregion

    /// <summary>
    /// 기본 반경으로 경고를 띄운다. 진행률은 SetProgress로 직접 넘긴다.
    /// </summary>
    public void Show(Vector3 center)
    {
        Show(center, _defaultRadius);
    }

    /// <summary>
    /// center를 중심으로 반경 radius인 경고를 띄운다. 진행률은 0에서 시작하며 SetProgress로 직접 넘긴다.
    /// </summary>
    public void Show(Vector3 center, float radius)
    {
        transform.position = center;
        _radius = Mathf.Max(MinSize, radius);
        BeginShow();
    }

    /// <summary>
    /// 경고를 띄우고 duration초 동안 스스로 채운다. 다 차면 Filled를 알리고 사라진다.
    /// </summary>
    public void Play(Vector3 center, float radius, float duration)
    {
        Show(center, radius);
        BeginTimer(duration);
    }

    /// <summary>
    /// 반경을 바꾼다. 표시 중에도 바로 반영된다.
    /// </summary>
    public void SetRadius(float radius)
    {
        _radius = Mathf.Max(MinSize, radius);
        ApplyVisuals();
    }

    protected override void InitializeDefaultSize()
    {
        if (_radius <= 0f)
        {
            _radius = _defaultRadius;
        }
    }

    protected override void ApplyShape(DecalProjector ringProjector, DecalProjector fillProjector, float projectionDepth, float fillRatio)
    {
        float diameter = _radius * 2f;
        ringProjector.pivot = Vector3.zero;
        ringProjector.size = new Vector3(diameter, diameter, projectionDepth);

        float fillDiameter = diameter * fillRatio;
        float visibleDiameter = Mathf.Max(fillDiameter, MinVisibleFill);
        fillProjector.enabled = fillDiameter > MinVisibleFill;
        fillProjector.pivot = Vector3.zero;
        fillProjector.size = new Vector3(visibleDiameter, visibleDiameter, projectionDepth);
    }
}
