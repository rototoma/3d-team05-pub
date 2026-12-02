using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어가 피해를 받으면 맞은 자리에 피격 이펙트 프리팹(피 튀김 + 상처)을 재생한다.
/// 맞은 위치는 DamageInfo.HitPoint를 쓰고, 비어 있으면 공격자 쪽 몸 표면을 고른다.
/// 이펙트는 가장 가까운 뼈에 붙어 애니메이션을 따라 움직이며, 프리팹의 +Z가 몸 표면 바깥을 향한다.
/// 연출(입자 수·색·상처 유지 시간)은 프리팹과 머티리얼(SG_BloodParticle)에서 조절한다.
/// </summary>
[RequireComponent(typeof(PlayerStatus))]
public class PlayerHitBloodVFX : MonoBehaviour
{
    [Tooltip("피격 이펙트 프리팹. 루트의 ParticleSystem을 재생한다.")]
    [SerializeField] private ParticleSystem _hitEffectPrefab;
    [Tooltip("동시에 재생할 수 있는 이펙트 수. 넘으면 가장 오래된 것을 다시 쓴다.")]
    [SerializeField] private int _poolSize = 6;
    [Tooltip("몸 표면에서 띄우는 거리(m). 상처가 몸에 파묻히면 늘린다.")]
    [SerializeField] private float _surfaceOffset = 0.012f;

    private class Effect
    {
        public ParticleSystem System;
        public float StartTime;
        public bool IsPlaying;
    }

    private PlayerStatus _status;
    private CharacterController _controller;
    private SkinnedMeshRenderer[] _skinnedRenderers;
    private readonly Dictionary<SkinnedMeshRenderer, Mesh> _bakedMeshes = new Dictionary<SkinnedMeshRenderer, Mesh>();
    private readonly List<Vector3> _vertices = new List<Vector3>();
    private readonly List<Vector3> _normals = new List<Vector3>();
    private readonly List<Effect> _effects = new List<Effect>();

    private void Awake()
    {
        _status = GetComponent<PlayerStatus>();
        _controller = GetComponent<CharacterController>();
        _skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);

        if (_hitEffectPrefab == null)
        {
            Debug.LogWarning($"[{nameof(PlayerHitBloodVFX)}] 피격 이펙트 프리팹이 비어 있습니다.", this);
        }
    }

    private void OnEnable()
    {
        _status.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        _status.Damaged -= OnDamaged;
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in _bakedMeshes.Values)
        {
            Destroy(mesh);
        }
    }

    private void Update()
    {
        // 다 끝난 이펙트는 뼈에서 떼어 플레이어 아래로 되돌린다.
        foreach (Effect effect in _effects)
        {
            if (!effect.IsPlaying || effect.System.IsAlive(true)) continue;

            effect.IsPlaying = false;
            effect.System.transform.SetParent(transform, false);
            effect.System.gameObject.SetActive(false);
        }
    }

    private void OnDamaged(DamageInfo damageInfo)
    {
        if (_hitEffectPrefab == null || _poolSize <= 0) return;

        Vector3 outward = GetOutwardDirection(damageInfo);
        Vector3 reference = damageInfo.HitPoint != Vector3.zero
            ? damageInfo.HitPoint
            : GetChestPosition() + outward + Vector3.up * Random.Range(-0.3f, 0.3f);

        if (!TryFindBodySurface(reference, out Vector3 point, out Vector3 normal, out Transform bone))
        {
            point = GetChestPosition() + outward * GetBodyRadius();
            normal = outward;
            bone = transform;
        }

        // 뒤쪽 면을 잡았으면 공격자 쪽을 향하도록 뒤집는다.
        if (Vector3.Dot(normal, outward) < 0f)
        {
            normal = outward;
        }

        Play(point + normal * _surfaceOffset, normal, bone);
    }

    private void Play(Vector3 position, Vector3 normal, Transform bone)
    {
        Effect effect = GetFreeEffect();
        ParticleSystem system = effect.System;
        Transform effectTransform = system.transform;

        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        effectTransform.SetParent(bone, false);
        effectTransform.SetPositionAndRotation(position, Quaternion.LookRotation(normal));
        // 프리팹의 Scaling Mode가 Local이라 뼈 스케일과 상관없이 같은 크기로 보인다.
        effectTransform.localScale = Vector3.one;

        system.gameObject.SetActive(true);
        system.Play(true);
        effect.StartTime = Time.time;
        effect.IsPlaying = true;
    }

    private Effect GetFreeEffect()
    {
        Effect oldest = null;
        foreach (Effect effect in _effects)
        {
            if (!effect.IsPlaying) return effect;

            if (oldest == null || effect.StartTime < oldest.StartTime)
            {
                oldest = effect;
            }
        }

        if (_effects.Count < _poolSize)
        {
            ParticleSystem system = Instantiate(_hitEffectPrefab, transform);
            system.gameObject.SetActive(false);

            var created = new Effect { System = system };
            _effects.Add(created);
            return created;
        }

        return oldest;
    }

    // 몸 중심에서 공격자 쪽(수평)을 향하는 방향
    private Vector3 GetOutwardDirection(DamageInfo damageInfo)
    {
        Vector3 direction = Vector3.zero;
        if (damageInfo.Attacker != null)
        {
            direction = damageInfo.Attacker.transform.position - transform.position;
        }
        else if (damageInfo.HitDirection != Vector3.zero)
        {
            direction = -damageInfo.HitDirection;
        }

        direction.y = 0f;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
    }

    private Vector3 GetChestPosition()
    {
        if (_controller != null)
        {
            return transform.TransformPoint(_controller.center) + Vector3.up * (_controller.height * 0.15f);
        }

        return transform.position + Vector3.up * 1.2f;
    }

    private float GetBodyRadius()
    {
        return _controller != null ? _controller.radius : 0.35f;
    }

    // 현재 자세의 메시에서 reference에 가장 가까운 정점과 그 정점에 가장 가까운 뼈를 찾는다.
    private bool TryFindBodySurface(Vector3 reference, out Vector3 point, out Vector3 normal, out Transform bone)
    {
        point = Vector3.zero;
        normal = Vector3.zero;
        bone = null;
        float bestDistance = float.MaxValue;
        SkinnedMeshRenderer bestRenderer = null;

        foreach (SkinnedMeshRenderer skinned in _skinnedRenderers)
        {
            if (skinned == null || !skinned.enabled || !skinned.gameObject.activeInHierarchy) continue;
            if (skinned.sharedMesh == null) continue;

            if (!_bakedMeshes.TryGetValue(skinned, out Mesh baked))
            {
                baked = new Mesh();
                _bakedMeshes.Add(skinned, baked);
            }

            // useScale: 정점에 렌더러 스케일이 이미 들어가므로 위치·회전만 곱한다.
            skinned.BakeMesh(baked, true);
            baked.GetVertices(_vertices);
            baked.GetNormals(_normals);

            Transform rendererTransform = skinned.transform;
            Vector3 origin = rendererTransform.position;
            Quaternion rotation = rendererTransform.rotation;

            for (int i = 0; i < _vertices.Count; i++)
            {
                Vector3 world = origin + rotation * _vertices[i];
                float distance = (world - reference).sqrMagnitude;
                if (distance >= bestDistance) continue;

                bestDistance = distance;
                point = world;
                normal = i < _normals.Count ? rotation * _normals[i] : Vector3.zero;
                bestRenderer = skinned;
            }
        }

        if (bestRenderer == null) return false;

        bone = FindClosestBone(bestRenderer, point);
        if (normal.sqrMagnitude < 0.0001f)
        {
            normal = (point - GetChestPosition()).normalized;
        }

        normal.Normalize();
        return true;
    }

    private Transform FindClosestBone(SkinnedMeshRenderer skinned, Vector3 point)
    {
        Transform best = skinned.rootBone != null ? skinned.rootBone : skinned.transform;
        float bestDistance = float.MaxValue;

        foreach (Transform candidate in skinned.bones)
        {
            if (candidate == null) continue;

            float distance = (candidate.position - point).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return best;
    }
}
