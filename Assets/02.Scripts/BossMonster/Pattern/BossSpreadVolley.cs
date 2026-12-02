using System;
using UnityEngine;

/// <summary>
/// 부채꼴 탄막 패턴의 한 타. 클립 하나를 재생하고, 그 클립의 OnHit 이벤트에서 구체를 부채꼴로 한 번 쏜다.
/// 발사 뒤 Delay After Fire만큼 기다렸다가 다음 타의 클립을 시작한다 (마지막 타는 이 시간이 후딜이고, 끝나면 패턴이 끝난다).
/// 시간은 1페이즈(행동 속도 배율 1) 기준이며, 실행 시 BossStatus.ActionSpeedMultiplier로 나눈다.
/// 배치는 페이즈마다 다를 수 있다. Shapes By Phase의 i번 원소가 (i+1)페이즈 배치이고, 원소가 모자라면 마지막 원소를 쓴다.
///
/// 이 타는 어디서(Spawn Anchor) 무엇을(Projectile Prefab) 어느 방향으로(배치의 수평 각도 × 수직 단) 쏠지만 정한다.
/// 날아가는 방식은 투사체 프리팹이 정한다: 직선 BossOrbProjectile, 곡사 EnergyBallProjectile, 추적 BossHomingProjectile.
/// SO에는 보스의 Transform을 넣을 수 없으므로, Anchor는 BossSpreadPattern 컴포넌트의 Spawn Anchors 배열에서 번호로 고른다.
/// </summary>
[Serializable]
public struct BossSpreadVolley
{
    [Header("Animation")]
    [Tooltip("이 타에서 재생하는 클립. OnHit 이벤트(Int = 이 타의 번호, 0부터)가 정확히 1개 있어야 한다")]
    [SerializeField] private AnimationClip _clip;
    [Tooltip("클립을 재생하는 Animator State 이름 (Base Layer)")]
    [SerializeField] private string _animatorStateName;
    [Tooltip("이 State로 넘어갈 때의 크로스페이드 시간 (초)")]
    [SerializeField, Min(0f)] private float _crossFadeDuration;

    [Header("Projectile")]
    [Tooltip("발사할 투사체 프리팹. 날아가는 방식(직선·곡사·추적)은 프리팹의 투사체 종류가 정한다")]
    [SerializeField] private BossProjectile _projectilePrefab;
    [Tooltip("투사체 처음 속도 (m/s). 페이즈 행동 속도 배율의 영향을 받지 않는다")]
    [SerializeField, Min(0.1f)] private float _projectileSpeed;
    [Tooltip("투사체 한 발의 피해 = 보스 공격력 × 이 배율")]
    [SerializeField, Min(0f)] private float _damageRate;

    [Header("Spawn")]
    [Tooltip("켜면 BossSpreadPattern의 Spawn Anchors[Spawn Anchor Index]에서 쏜다. 끄면 보스 루트에서 쏜다")]
    [SerializeField] private bool _useSpawnAnchor;
    [Tooltip("BossSpreadPattern의 Spawn Anchors 배열 번호 (0부터). Use Spawn Anchor가 켜져 있을 때만 쓴다")]
    [SerializeField, Min(0)] private int _spawnAnchorIndex;
    [Tooltip("생성 위치. 기준(Anchor 또는 보스 루트)의 로컬 위치 (z가 앞쪽, 스케일 무시)")]
    [SerializeField] private Vector3 _spawnLocalOffset;

    [Header("Timing")]
    [Tooltip("발사 뒤 다음 타의 클립을 시작할 때까지 기다리는 시간 (초, 1페이즈 기준). 마지막 타는 후딜이며, 끝나면 패턴이 끝난다")]
    [SerializeField, Min(0f)] private float _delayAfterFire;

    [Header("Shape")]
    [Tooltip("페이즈별 구체 배치. i번 원소 = (i+1)페이즈. 원소가 모자라면 마지막 원소를 쓴다")]
    [SerializeField] private BossSpreadShape[] _shapesByPhase;

    #region Properties
    public AnimationClip Clip => _clip;
    public string AnimatorStateName => _animatorStateName;
    public float CrossFadeDuration => _crossFadeDuration;
    public BossProjectile ProjectilePrefab => _projectilePrefab;
    public float ProjectileSpeed => _projectileSpeed;
    public float DamageRate => _damageRate;
    public bool UseSpawnAnchor => _useSpawnAnchor;
    public int SpawnAnchorIndex => _spawnAnchorIndex;
    public Vector3 SpawnLocalOffset => _spawnLocalOffset;
    public float DelayAfterFire => _delayAfterFire;
    public BossSpreadShape[] ShapesByPhase => _shapesByPhase;
    #endregion

    /// <summary>
    /// phaseIndex(0 = 1페이즈)에 쓸 배치 번호. 원소가 모자라면 마지막 원소, 배치가 없으면 -1.
    /// </summary>
    public int GetShapeIndex(int phaseIndex)
    {
        if (_shapesByPhase == null || _shapesByPhase.Length == 0) return -1;

        return Mathf.Clamp(phaseIndex, 0, _shapesByPhase.Length - 1);
    }
}
