using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 사망 이펙트 프리팹의 루트에 붙는다. 몸에서 피어오르는 입자(_bodyEmitters)가
/// 사망 순간의 플레이어 자세(스킨드 메시)를 따라 생기도록 메시를 구워 Shape 모듈에 넣고 재생한다.
/// 연출(입자 수·색·시간)은 프리팹과 머티리얼(SG_PlayerDeathGlow, SG_PlayerDeathSmoke)에서 조절한다.
/// 자식 파티클까지 모두 끝나면 스스로 사라진다.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class PlayerDeathEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] _bodyEmitters;

    private ParticleSystem _root;
    private Mesh _bodyMesh;
    private bool _isPlaying;

    private void Awake()
    {
        _root = GetComponent<ParticleSystem>();
    }

    private void Update()
    {
        if (_isPlaying && !_root.IsAlive(true))
        {
            Destroy(gameObject);
        }
    }

    /// <summary>bodies의 현재 자세를 메시로 구워 몸 입자의 발생 위치로 쓰고 이펙트 전체를 재생한다.</summary>
    public void Play(IReadOnlyList<SkinnedMeshRenderer> bodies)
    {
        _bodyMesh = BakeBody(bodies);
        if (_bodyMesh != null && _bodyEmitters != null)
        {
            foreach (ParticleSystem emitter in _bodyEmitters)
            {
                if (emitter == null) continue;

                // 이미 재생 중이면 Shape를 바꿀 수 없으므로 멈춘 뒤 바꾼다.
                emitter.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.ShapeModule shape = emitter.shape;
                shape.shapeType = ParticleSystemShapeType.Mesh;
                shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
                shape.mesh = _bodyMesh;
                // 몸 메시는 이펙트 루트 기준으로 구웠으므로 에미터 자신의 위치·회전을 되돌린다.
                Transform emitterTransform = emitter.transform;
                shape.position = emitterTransform.InverseTransformPoint(transform.position);
                shape.rotation = (Quaternion.Inverse(emitterTransform.rotation) * transform.rotation).eulerAngles;
                shape.scale = Vector3.one;
            }
        }

        _root.Play(true);
        _isPlaying = true;
    }

    private void OnDestroy()
    {
        if (_bodyMesh != null)
        {
            Destroy(_bodyMesh);
        }
    }

    // 켜져 있는 스킨드 메시를 모두 현재 자세로 구워 이펙트 루트 기준 메시 하나로 합친다.
    private Mesh BakeBody(IReadOnlyList<SkinnedMeshRenderer> bodies)
    {
        if (bodies == null) return null;

        var combine = new List<CombineInstance>();
        var baked = new List<Mesh>();
        Matrix4x4 toLocal = transform.worldToLocalMatrix;

        foreach (SkinnedMeshRenderer skinned in bodies)
        {
            if (skinned == null || !skinned.enabled || !skinned.gameObject.activeInHierarchy) continue;
            if (skinned.sharedMesh == null) continue;

            var mesh = new Mesh();
            // useScale: 정점에 렌더러 스케일이 이미 들어가므로 위치·회전만 곱한다.
            skinned.BakeMesh(mesh, true);
            baked.Add(mesh);

            Transform rendererTransform = skinned.transform;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                combine.Add(new CombineInstance
                {
                    mesh = mesh,
                    subMeshIndex = i,
                    transform = toLocal * Matrix4x4.TRS(rendererTransform.position, rendererTransform.rotation,
                        Vector3.one),
                });
            }
        }

        Mesh result = null;
        if (combine.Count > 0)
        {
            result = new Mesh { name = "PlayerDeathBody", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            result.CombineMeshes(combine.ToArray(), true, true);
        }

        foreach (Mesh mesh in baked)
        {
            Destroy(mesh);
        }

        return result;
    }
}