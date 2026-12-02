using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 캐릭터 메시에 아웃라인을 씌운다. 몬스터·보스·플레이어 어디에나 붙여 쓸 수 있다.
/// 시작할 때 Source Renderers를 복제해 아웃라인 렌더러를 각 렌더러의 자식으로 만든다.
/// SkinnedMeshRenderer는 같은 뼈를 공유하므로 애니메이션을 그대로 따라간다(블렌드셰이프는 따라가지 않는다).
/// 인스펙터의 Is On을 바꾸거나 SetVisible / Show / Hide를 호출해 켜고 끈다. 켤 때와 끌 때 각각 설정한 시간 동안 페이드한다.
/// 머티리얼 인스턴스를 만들지 않고 MaterialPropertyBlock으로 색과 두께를 넣는다.
/// 완전히 사라지면 아웃라인 렌더러를 꺼서 그리기 비용을 없앤다.
/// </summary>
public class MeshOutlineVFX : MonoBehaviour
{
    private const string OutlineObjectSuffix = "_Outline";

    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

    [Header("Target")]
    [Tooltip("아웃라인을 씌울 메시 렌더러. MeshRenderer와 SkinnedMeshRenderer를 지원한다")]
    [SerializeField] private Renderer[] _sourceRenderers;
    [Tooltip("아웃라인 셰이더(VFX/MeshOutline)를 쓰는 머티리얼")]
    [SerializeField] private Material _outlineMaterial;

    [Header("Toggle")]
    [Tooltip("켜면 페이드 인, 끄면 페이드 아웃한다")]
    [SerializeField] private bool _isOn;

    [Header("Look")]
    [Tooltip("아웃라인 색. 알파는 최대 불투명도로 쓰인다")]
    [ColorUsage(true, true)]
    [SerializeField] private Color _color = Color.white;
    [Tooltip("아웃라인 두께(화면 픽셀 기준)")]
    [Min(0f)]
    [SerializeField] private float _width = 4f;

    [Header("Fade")]
    [Tooltip("켤 때 완전히 나타나기까지 걸리는 시간(초). 0이면 바로 나타난다")]
    [Min(0f)]
    [SerializeField] private float _fadeInDuration = 0.2f;
    [Tooltip("끌 때 완전히 사라지기까지 걸리는 시간(초). 0이면 바로 사라진다")]
    [Min(0f)]
    [SerializeField] private float _fadeOutDuration = 0.5f;

    private readonly List<Renderer> _outlineRenderers = new List<Renderer>();
    private MaterialPropertyBlock _propertyBlock;
    private float _fade;

    public bool IsOn => _isOn;

    private void Awake()
    {
        if (_outlineMaterial == null)
        {
            Debug.LogError($"[{nameof(MeshOutlineVFX)}] Outline Material이 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        _propertyBlock = new MaterialPropertyBlock();
        CreateOutlineRenderers();
        _fade = _isOn ? 1f : 0f;
    }

    private void OnEnable()
    {
        Apply();
    }

    // 컴포넌트가 꺼지면 페이드가 멈추므로 아웃라인도 함께 숨긴다
    private void OnDisable()
    {
        SetRenderersEnabled(false);
    }

    private void OnDestroy()
    {
        foreach (Renderer outline in _outlineRenderers)
        {
            if (outline != null)
            {
                Destroy(outline.gameObject);
            }
        }

        _outlineRenderers.Clear();
    }

    private void Update()
    {
        float target = _isOn ? 1f : 0f;
        if (_fade == target) return;

        float duration = _isOn ? _fadeInDuration : _fadeOutDuration;
        _fade = duration > 0f ? Mathf.MoveTowards(_fade, target, Time.deltaTime / duration) : target;
        Apply();
    }

    // 아웃라인 렌더러는 플레이 중에만 만들어지므로 색과 두께 변경도 플레이 중에만 바로 반영된다. Is On은 Update가 페이드한다.
    private void OnValidate()
    {
        if (!Application.isPlaying) return;

        Apply();
    }

    public void SetVisible(bool isOn)
    {
        _isOn = isOn;
    }

    public void Show()
    {
        SetVisible(true);
    }

    public void Hide()
    {
        SetVisible(false);
    }

    private void CreateOutlineRenderers()
    {
        if (_sourceRenderers == null) return;

        foreach (Renderer source in _sourceRenderers)
        {
            if (source == null) continue;

            Renderer outline = CreateOutlineRenderer(source, out Mesh mesh);
            if (outline == null)
            {
                Debug.LogWarning($"[{nameof(MeshOutlineVFX)}] '{source.name}'은(는) 메시가 없거나 지원하지 않는 렌더러라 아웃라인을 만들지 않습니다.", this);
                continue;
            }

            SetupOutlineRenderer(outline, mesh.subMeshCount);
            _outlineRenderers.Add(outline);
        }
    }

    private Renderer CreateOutlineRenderer(Renderer source, out Mesh mesh)
    {
        mesh = null;

        if (source is SkinnedMeshRenderer skinnedSource)
        {
            mesh = skinnedSource.sharedMesh;
            if (mesh == null) return null;

            SkinnedMeshRenderer skinned = CreateOutlineObject(source).AddComponent<SkinnedMeshRenderer>();
            skinned.sharedMesh = mesh;
            skinned.bones = skinnedSource.bones;
            skinned.rootBone = skinnedSource.rootBone;
            skinned.localBounds = skinnedSource.localBounds;
            skinned.quality = skinnedSource.quality;
            skinned.updateWhenOffscreen = skinnedSource.updateWhenOffscreen;
            skinned.skinnedMotionVectors = false;
            return skinned;
        }

        if (source is MeshRenderer && source.TryGetComponent(out MeshFilter sourceFilter))
        {
            mesh = sourceFilter.sharedMesh;
            if (mesh == null) return null;

            GameObject outlineObject = CreateOutlineObject(source);
            outlineObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            return outlineObject.AddComponent<MeshRenderer>();
        }

        return null;
    }

    private GameObject CreateOutlineObject(Renderer source)
    {
        GameObject outlineObject = new GameObject(source.name + OutlineObjectSuffix);
        outlineObject.layer = source.gameObject.layer;
        outlineObject.transform.SetParent(source.transform, false);
        return outlineObject;
    }

    private void SetupOutlineRenderer(Renderer outline, int subMeshCount)
    {
        Material[] materials = new Material[subMeshCount];
        for (int i = 0; i < subMeshCount; i++)
        {
            materials[i] = _outlineMaterial;
        }

        outline.sharedMaterials = materials;
        outline.shadowCastingMode = ShadowCastingMode.Off;
        outline.receiveShadows = false;
        outline.lightProbeUsage = LightProbeUsage.Off;
        outline.reflectionProbeUsage = ReflectionProbeUsage.Off;
        outline.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        outline.enabled = false;
    }

    private void Apply()
    {
        if (_propertyBlock == null) return;

        bool isVisible = _fade > 0f;
        SetRenderersEnabled(isVisible);
        if (!isVisible) return;

        Color color = _color;
        color.a *= _fade;

        _propertyBlock.SetColor(OutlineColorId, color);
        _propertyBlock.SetFloat(OutlineWidthId, _width);
        foreach (Renderer outline in _outlineRenderers)
        {
            if (outline != null)
            {
                outline.SetPropertyBlock(_propertyBlock);
            }
        }
    }

    private void SetRenderersEnabled(bool isEnabled)
    {
        foreach (Renderer outline in _outlineRenderers)
        {
            if (outline != null && outline.enabled != isEnabled)
            {
                outline.enabled = isEnabled;
            }
        }
    }
}
