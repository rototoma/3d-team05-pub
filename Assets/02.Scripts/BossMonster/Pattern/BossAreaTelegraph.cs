using UnityEngine;

/// <summary>
/// 경고 범위 1개의 런타임 상태. 패턴이 갱신하고, VFX 컨트롤러는 읽기만 한다.
/// Progress는 경고 시작(0)부터 판정 순간(1)까지의 진행률이며, 애니메이터 재생 시간으로 계산된다.
/// </summary>
public class BossAreaTelegraph
{
    public BossAreaTelegraph(int hitIndex)
    {
        HitIndex = hitIndex;
    }

    #region Properties
    public int HitIndex { get; }
    public bool IsActive { get; private set; }
    public Vector3 Center { get; private set; }
    public Vector3 Forward { get; private set; }
    public float Radius { get; private set; }
    public float Angle { get; private set; }
    public float Progress { get; private set; }
    #endregion

    internal void Activate(Vector3 center, Vector3 forward, float radius, float angle)
    {
        Center = center;
        Forward = forward;
        Radius = radius;
        Angle = angle;
        Progress = 0f;
        IsActive = true;
    }

    internal void SetProgress(float progress)
    {
        Progress = Mathf.Clamp01(progress);
    }

    internal void Deactivate()
    {
        IsActive = false;
    }
}
