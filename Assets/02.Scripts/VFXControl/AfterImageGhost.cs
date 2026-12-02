using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 잔상 하나. AfterImageVFX가 만들고 풀링한다.
/// 렌더러의 지금 모습(SkinnedMeshRenderer는 그 순간의 자세)을 본떠 제자리에 남은 뒤, 수명 동안 알파를 줄이며 사라진다.
/// 스스로 페이드하므로 AfterImageVFX가 꺼진 뒤에도 이미 남긴 잔상은 끝까지 사라진다. 다 사라지면 꺼지고 Released를 알린다.
/// 색은 머티리얼 인스턴스를 만들지 않고 MaterialPropertyBlock의 _BaseColor로 넣는다.
/// </summary>
public class AfterImageGhost : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private MeshFilter _filter;
    private MeshRenderer _renderer;
    private MaterialPropertyBlock _block;
    private Mesh _bakedMesh;   // SkinnedMeshRenderer를 본뜬 메시. 일반 메시는 원본 sharedMesh를 그대로 쓴다
    private Color _color;
    private float _lifetime;
    private float _age;

    public event Action<AfterImageGhost> Released;

    private void Awake()
    {
        _filter = gameObject.AddComponent<MeshFilter>();
        _renderer = gameObject.AddComponent<MeshRenderer>();
        _renderer.shadowCastingMode = ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        _renderer.lightProbeUsage = LightProbeUsage.Off;
        _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        _block = new MaterialPropertyBlock();
    }

    private void OnDestroy()
    {
        if (_bakedMesh != null)
        {
            Destroy(_bakedMesh);
        }
    }

    /// <summary>
    /// source의 지금 모습을 본떠 그 자리에 놓고 페이드를 시작한다.
    /// </summary>
    public void Show(Renderer source, Material material, Color color, float lifetime)
    {
        Transform sourceTransform = source.transform;
        Mesh mesh = CaptureMesh(source);
        if (mesh == null)
        {
            Release();
            return;
        }

        // 서브메시마다 같은 머티리얼을 깔아야 모든 부위가 그려진다
        Material[] materials = _renderer.sharedMaterials;
        if (materials.Length != mesh.subMeshCount)
        {
            materials = new Material[mesh.subMeshCount];
        }

        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = material;
        }

        _renderer.sharedMaterials = materials;
        _filter.sharedMesh = mesh;
        transform.SetPositionAndRotation(sourceTransform.position, sourceTransform.rotation);
        transform.localScale = sourceTransform.lossyScale;

        _color = color;
        _lifetime = Mathf.Max(lifetime, 0.01f);
        _age = 0f;
        gameObject.SetActive(true);
        ApplyFade(0f);
    }

    private void Update()
    {
        _age += Time.deltaTime;
        float t = _age / _lifetime;
        if (t >= 1f)
        {
            Release();
            return;
        }

        ApplyFade(t);
    }

    // 색은 그대로 두고 알파만 줄여서 사라진다 (처음엔 빠르게, 끝으로 갈수록 천천히)
    private void ApplyFade(float t)
    {
        float fade = (1f - t) * (1f - t);
        Color color = _color;
        color.a *= fade;
        _block.SetColor(BaseColorId, color);
        _renderer.SetPropertyBlock(_block);
    }

    private Mesh CaptureMesh(Renderer source)
    {
        if (source is SkinnedMeshRenderer skinned)
        {
            if (_bakedMesh == null)
            {
                _bakedMesh = new Mesh { name = "AfterImage" };
                _bakedMesh.MarkDynamic();
            }

            // useScale: true면 렌더러 로컬 공간(스케일 미적용)으로 구워지므로, 잔상에 원본 lossyScale을 그대로 준다
            skinned.BakeMesh(_bakedMesh, true);
            return _bakedMesh;
        }

        MeshFilter filter = source.GetComponent<MeshFilter>();
        return filter != null ? filter.sharedMesh : null;
    }

    private void Release()
    {
        gameObject.SetActive(false);
        Released?.Invoke(this);
    }
}
