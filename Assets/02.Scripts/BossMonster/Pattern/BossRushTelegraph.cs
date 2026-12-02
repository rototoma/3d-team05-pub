using UnityEngine;

/// <summary>
/// 돌진 경고 범위(직사각형)의 런타임 상태. 돌진 패턴이 갱신하고, VFX 컨트롤러는 읽기만 한다.
/// Origin에서 Forward 방향으로 Length만큼, 좌우 폭 Width인 직사각형이다.
/// 준비(조준) 중에는 보스를 따라 위치·방향이 바뀌고, 돌진을 시작하면 그 자리에 고정된다.
/// Progress는 준비 시작(0)부터 돌진 시작(1)까지의 진행률이다.
/// </summary>
public class BossRushTelegraph
{
    #region Properties
    public bool IsActive { get; private set; }
    public Vector3 Origin { get; private set; }
    public Vector3 Forward { get; private set; }
    public float Length { get; private set; }
    public float Width { get; private set; }
    public float Progress { get; private set; }
    #endregion

    internal void Activate(Vector3 origin, Vector3 forward, float length, float width)
    {
        Origin = origin;
        Forward = forward;
        Length = length;
        Width = width;
        Progress = 0f;
        IsActive = true;
    }

    internal void SetPose(Vector3 origin, Vector3 forward)
    {
        Origin = origin;
        Forward = forward;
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
