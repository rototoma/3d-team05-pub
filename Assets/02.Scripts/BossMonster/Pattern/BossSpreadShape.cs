using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 부채꼴 탄막 한 번의 구체 배치. 각도는 플레이어 방향 기준(0)이며 오른쪽이 +다.
/// 범위(Arc Angle) 안에 간격(Angle Spacing)마다 구체를 놓되, 남는 각도는 양쪽에 나눠 가운데로 맞춘다.
/// 틈은 항상 좌우 대칭이다. 플레이어 방향에서 ±Gap Center Angle 위치에 폭 Gap Width인 틈을 하나씩 비운다 (경계는 포함하지 않음).
/// 수평 방향 수 = floor(범위 / 간격) + 1에서 틈 안에 든 방향을 뺀 수다.
///   예) 범위 90°, 간격 5° → -45° ~ 45°의 19방향. 틈 중심 20°·폭 30°(5° 초과 35° 미만을 좌우로 비움)를 빼면 9방향.
///       범위 45°, 간격 5° → -22.5° ~ 22.5°의 10방향. 범위 180° → 37방향.
/// 수직 단(Pitch Angles)마다 이 수평 방향을 모두 쏜다. 발 수 = 수평 방향 수 × 수직 단 수.
///   직선 투사체는 단마다 위아래로 기울어 날고, 곡사 투사체는 단마다 다른 거리에 떨어진다 (속도가 같으면 45°에 가까울수록 멀리).
/// </summary>
[Serializable]
public struct BossSpreadShape
{
    private const float Epsilon = 0.0001f;

    [Tooltip("부채꼴 전체 각도 (도). 플레이어 방향을 가운데에 둔다. 0이면 정면으로 1발")]
    [SerializeField, Range(0f, 360f)] private float _arcAngle;
    [Tooltip("구체 사이 각도 (도)")]
    [SerializeField, Min(0.1f)] private float _angleSpacing;
    [Tooltip("틈의 중심 각도 (도). 플레이어 방향에서 좌우로 이만큼 떨어진 두 곳에 틈을 낸다. 0이면 정면에 틈 하나")]
    [SerializeField, Range(0f, 180f)] private float _gapCenterAngle;
    [Tooltip("틈 하나의 폭 (도). 0이면 틈이 없다")]
    [SerializeField, Min(0f)] private float _gapWidth;
    [Tooltip("수직 단 목록 (도, 위쪽이 +). 단마다 수평 방향을 모두 쏜다. 비어 있으면 0° 한 단")]
    [SerializeField] private float[] _pitchAngles;

    #region Properties
    public float ArcAngle => _arcAngle;
    public float AngleSpacing => _angleSpacing;
    public float GapCenterAngle => _gapCenterAngle;
    public float GapWidth => _gapWidth;
    public float[] PitchAngles => _pitchAngles;
    public bool IsValid => _angleSpacing > 0f;
    #endregion

    /// <summary>
    /// 발사할 방향의 각도(도, 플레이어 방향 기준)를 왼쪽부터 채운다. 간격이 0 이하면 아무것도 채우지 않는다.
    /// </summary>
    public void BuildAngles(List<float> angles)
    {
        angles.Clear();
        if (!IsValid) return;

        int slotCount = Mathf.FloorToInt(_arcAngle / _angleSpacing + Epsilon) + 1;
        float startAngle = -(slotCount - 1) * _angleSpacing * 0.5f;

        for (int i = 0; i < slotCount; i++)
        {
            float angle = startAngle + i * _angleSpacing;
            if (IsInGap(angle)) continue;

            angles.Add(angle);
        }
    }

    /// <summary>
    /// 수직 단 각도(도, 위쪽이 +)를 채운다. 지정한 단이 없으면 0° 한 단.
    /// </summary>
    public void BuildPitches(List<float> pitches)
    {
        pitches.Clear();
        if (_pitchAngles == null || _pitchAngles.Length == 0)
        {
            pitches.Add(0f);
            return;
        }

        pitches.AddRange(_pitchAngles);
    }

    // 좌우 대칭이므로 절댓값으로 한쪽 틈과만 비교한다
    private bool IsInGap(float angle)
    {
        if (_gapWidth <= 0f) return false;

        return Mathf.Abs(Mathf.Abs(angle) - _gapCenterAngle) < _gapWidth * 0.5f - Epsilon;
    }
}
