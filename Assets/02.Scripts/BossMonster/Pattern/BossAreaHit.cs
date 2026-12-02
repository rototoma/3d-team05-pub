using System;
using UnityEngine;

/// <summary>
/// 범위 공격 1타의 데이터. 위치는 보스 기준 로컬 오프셋이고, 판정 시점은 애니메이션 이벤트가 정한다. 만약 비율이 아닌 고정값 데미지가 필요하면 여기에 필드 추가
/// </summary>
[Serializable]
public struct BossAreaHit
{
    [Tooltip("보스 공격력에 곱하는 배율")]
    [SerializeField, Min(0f)] private float _damageRate;
    [SerializeField, Min(0f)] private float _radius;
    [Tooltip("보스 기준 범위 중심 (z가 앞쪽)")]
    [SerializeField] private Vector3 _localOffset;
    [Tooltip("부채꼴 각도. 360이면 원형")]
    [SerializeField, Range(0f, 360f)] private float _angle;

    #region Properties
    public float DamageRate => _damageRate;
    public float Radius => _radius;
    public Vector3 LocalOffset => _localOffset;
    public float Angle => _angle;
    #endregion
}
