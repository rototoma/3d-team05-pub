using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 빛 모드 Q 궤도 광선을 시전하며 오브를 바닥에 내리꽂는 순간의 플레이어 이펙트. 금색으로 두 가지를 보여 준다.
///  1) 몸체: 캐릭터 색이 밝은 금백색 쪽으로 섞이고(재질마다의 원래 색에서 섞음), 몸 모양을 본뜬 가산(Additive) 빛 껍질이 겹쳐 빛난다.
///  2) 오오라: 몸을 둘러싸고 돌며 피어오르는 빛 입자(시작할 때 한 번 터지고, 지속 동안 계속 나온다).
/// 플레이어(또는 그 자식)에 붙이고 Play를 부르면 일정 시간(_duration) 동안 보여 주고 스스로 Stop한다.
/// DarkDashVFX와 같은 방식(MaterialPropertyBlock 색 섞기, 코드로 만든 파티클·머티리얼)으로 만든다.
/// </summary>
public class LightCastVFX : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("Timing")]
    // 이펙트가 유지되는 시간(초). 지나면 스스로 Stop한다.
    [SerializeField] private float _duration = 0.5f;

    [Header("Color (알파는 아래 Alpha 값으로 조절)")]
    [SerializeField] private Color _color = new Color(1f, 0.78f, 0.3f, 1f);
    [SerializeField] private Color _coreColor = new Color(1f, 0.96f, 0.8f, 1f);

    [Header("Body (밝게 빛나기)")]
    // 몸 색이 섞여 가는 밝은 색과 최대로 섞이는 비율(0~1)
    [SerializeField] private Color _bodyColor = new Color(1f, 0.93f, 0.7f, 1f);
    [SerializeField] private float _bodyBrightness = 0.7f;
    [SerializeField] private float _bodyEmission = 1.2f;
    [SerializeField] private float _bodyFadeInTime = 0.06f;
    [SerializeField] private float _bodyFadeOutTime = 0.35f;
    [SerializeField] private string _keepColorName = "Sword";

    [Header("Glow Shell (몸을 본뜬 가산 빛 껍질)")]
    [SerializeField] private float _shellAlpha = 0.55f;
    [SerializeField] private float _shellScale = 1.025f;
    [SerializeField] private float _shellPulseSpeed = 18f;
    [SerializeField] private float _shellPulseAmount = 0.25f;

    [Header("Aura (몸을 감싸는 빛 입자)")]
    [SerializeField] private Color _auraColor = new Color(1f, 0.85f, 0.4f, 1f);
    [SerializeField] private float _auraAlpha = 1f;
    [SerializeField] private float _auraRate = 160f;
    [SerializeField] private float _auraSize = 0.1f;
    [SerializeField] private float _auraLifetime = 0.9f;
    [SerializeField] private float _auraHeight = 1f;
    [SerializeField] private float _auraRadius = 0.65f;
    // 몸 둘레를 도는 속도(회전/초)와 위로 피어오르는 속도(m/s)
    [SerializeField] private float _auraSwirl = 2.2f;
    [SerializeField] private Vector2 _auraRise = new Vector2(0.6f, 1.8f);
    [SerializeField] private int _auraStartBurst = 40;

    [Header("Material")]
    [SerializeField] private Material _material;
    // 빛 입자용 머티리얼. 우클릭 광선 이펙트의 Spark(LightBeam/ParticleAdditive)를 넣는다. 비우면 코드로 만든다.
    [SerializeField] private Material _particleMaterial;

    private class BodyTarget
    {
        public Renderer Renderer;
        public Color[] OriginalColors;
    }

    // 몸 모양을 본뜬 가산 빛 껍질. 렌더러 하나마다 하나씩 만든다.
    private class Shell
    {
        public SkinnedMeshRenderer Source;
        public GameObject Object;
        public MeshFilter Filter;
        public MeshRenderer Renderer;
        public Mesh BakedMesh;
    }

    private readonly List<SkinnedMeshRenderer> _skinned = new List<SkinnedMeshRenderer>();
    private readonly List<BodyTarget> _bodyTargets = new List<BodyTarget>();
    private readonly List<Shell> _shells = new List<Shell>();
    private MaterialPropertyBlock _block;

    private Transform _shellRoot;
    private ParticleSystem _aura;
    private Material _runtimeMaterial;
    private Material _shellMaterial;
    private Material _softMaterial;
    private Texture2D _softTexture;

    private bool _isPlaying;
    private float _playTime;
    private float _bodyAmount;

    public bool IsPlaying => _isPlaying;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        GetComponentsInChildren(true, _skinned);
        CollectBodyTargets();
        CreateAura();
    }

    private void OnDisable()
    {
        Stop();
        _bodyAmount = 0f;
        ApplyBody();
        HideShells();
    }

    private void OnDestroy()
    {
        DestroyIfExists(_runtimeMaterial);
        if (_material == null)
        {
            DestroyIfExists(_shellMaterial); // 코드로 만든 것만 지운다(지정한 에셋은 건드리지 않는다)
        }

        DestroyIfExists(_softMaterial);
        DestroyIfExists(_softTexture);

        foreach (Shell shell in _shells)
        {
            DestroyIfExists(shell.BakedMesh);
        }

        if (_shellRoot != null)
        {
            Destroy(_shellRoot.gameObject);
        }
    }

    private static void DestroyIfExists(Object target)
    {
        if (target != null)
        {
            Destroy(target);
        }
    }

    /// <summary>이펙트 시작. 오브를 바닥에 내리꽂는 순간에 부른다.</summary>
    public void Play()
    {
        _isPlaying = true;
        _playTime = 0f;

        ParticleSystem.EmissionModule emission = _aura.emission;
        emission.rateOverTime = _auraRate;
        _aura.Play(true);
        _aura.Emit(_auraStartBurst);
    }

    /// <summary>이펙트 끝. 이미 나온 입자와 몸의 빛은 자연스럽게 사라진다.</summary>
    public void Stop()
    {
        if (!_isPlaying)
        {
            return;
        }

        _isPlaying = false;
        if (_aura != null)
        {
            _aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void LateUpdate()
    {
        if (_isPlaying)
        {
            _playTime += Time.deltaTime;
            _aura.transform.position = transform.position + Vector3.up * _auraHeight;

            if (_playTime >= _duration)
            {
                Stop();
            }
        }

        UpdateBody();
        UpdateShells();
    }

    // ---------- 몸체 ----------

    // 각 렌더러·칸의 원래 색을 기억해 둔다. 칸마다 색이 달라서(가죽·천·피부) 한 가지 색으로 덮지 않고 밝은 색 쪽으로 섞는다.
    private void CollectBodyTargets()
    {
        foreach (SkinnedMeshRenderer source in _skinned)
        {
            if (!string.IsNullOrEmpty(_keepColorName) && source.name.Contains(_keepColorName))
            {
                continue;
            }

            Material[] materials = source.sharedMaterials;
            Color[] colors = new Color[materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                colors[i] = materials[i] != null && materials[i].HasProperty(BaseColorId)
                    ? materials[i].GetColor(BaseColorId)
                    : Color.white;
            }

            _bodyTargets.Add(new BodyTarget { Renderer = source, OriginalColors = colors });
        }
    }

    private void UpdateBody()
    {
        float target = _isPlaying ? 1f : 0f;
        if (Mathf.Approximately(_bodyAmount, target))
        {
            return;
        }

        float time = _isPlaying ? _bodyFadeInTime : _bodyFadeOutTime;
        float step = time > 0f ? Time.deltaTime / time : 1f;
        _bodyAmount = Mathf.MoveTowards(_bodyAmount, target, step);
        ApplyBody();
    }

    private void ApplyBody()
    {
        foreach (BodyTarget target in _bodyTargets)
        {
            if (target.Renderer == null)
            {
                continue;
            }

            for (int slot = 0; slot < target.OriginalColors.Length; slot++)
            {
                if (_bodyAmount <= 0f)
                {
                    target.Renderer.SetPropertyBlock(null, slot); // 원래 머티리얼 색으로 복귀
                    continue;
                }

                Color color = Color.Lerp(target.OriginalColors[slot], _bodyColor, _bodyAmount * _bodyBrightness);
                color.a = target.OriginalColors[slot].a;
                target.Renderer.GetPropertyBlock(_block, slot);
                _block.SetColor(BaseColorId, color);
                // 재질에 Emission이 켜져 있으면 함께 빛난다(꺼져 있으면 무시된다).
                _block.SetColor(EmissionColorId, _bodyColor * (_bodyEmission * _bodyAmount));
                target.Renderer.SetPropertyBlock(_block, slot);
            }
        }
    }

    // ---------- 빛 껍질 ----------

    private void UpdateShells()
    {
        if (_bodyAmount <= 0f)
        {
            HideShells();
            return;
        }

        float pulse = 1f + _shellPulseAmount * Mathf.Sin(Time.time * _shellPulseSpeed);
        Color color = Color.Lerp(_color, _coreColor, 0.4f);
        color.a = _shellAlpha * _bodyAmount * pulse;
        _block.Clear();
        _block.SetColor(BaseColorId, color);

        foreach (SkinnedMeshRenderer source in _skinned)
        {
            if (source == null || !source.enabled || !source.gameObject.activeInHierarchy
                || (!string.IsNullOrEmpty(_keepColorName) && source.name.Contains(_keepColorName)))
            {
                continue;
            }

            Shell shell = GetShell(source);
            source.BakeMesh(shell.BakedMesh);
            shell.Filter.sharedMesh = shell.BakedMesh;
            shell.Object.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            shell.Object.transform.localScale = source.transform.lossyScale * _shellScale;
            shell.Renderer.SetPropertyBlock(_block);
            shell.Object.SetActive(true);
        }
    }

    private void HideShells()
    {
        foreach (Shell shell in _shells)
        {
            if (shell.Object != null && shell.Object.activeSelf)
            {
                shell.Object.SetActive(false);
            }
        }
    }

    private Shell GetShell(SkinnedMeshRenderer source)
    {
        foreach (Shell existing in _shells)
        {
            if (existing.Source == source)
            {
                return existing;
            }
        }

        if (_shellRoot == null)
        {
            // 플레이어를 따라 움직이지 않도록 월드에 둔다(위치는 매 프레임 본체에 맞춘다).
            _shellRoot = new GameObject("LightCastShells").transform;
        }

        GameObject go = new GameObject("CastShell");
        go.transform.SetParent(_shellRoot, false);
        Shell shell = new Shell
        {
            Source = source,
            Object = go,
            Filter = go.AddComponent<MeshFilter>(),
            Renderer = go.AddComponent<MeshRenderer>(),
            BakedMesh = new Mesh { name = "CastShell" },
        };
        shell.BakedMesh.MarkDynamic();
        shell.Renderer.sharedMaterial = GetShellMaterial();
        shell.Renderer.shadowCastingMode = ShadowCastingMode.Off;
        shell.Renderer.receiveShadows = false;
        _shells.Add(shell);
        return shell;
    }

    // ---------- 오오라 ----------

    private void CreateAura()
    {
        GameObject go = new GameObject("CastAura");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * _auraHeight;

        _aura = go.AddComponent<ParticleSystem>();
        _aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _aura.main;
        main.loop = true;
        main.playOnAwake = false;
        // 플레이어를 따라 움직이며 감싼다(월드가 아니라 로컬).
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(_auraLifetime * 0.6f, _auraLifetime);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(_auraSize * 0.6f, _auraSize * 1.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 400;
        Gradient startColor = new Gradient();
        startColor.SetKeys(
            new[] { new GradientColorKey(_coreColor, 0f), new GradientColorKey(_auraColor, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(startColor);

        ParticleSystem.EmissionModule emission = _aura.emission;
        emission.rateOverTime = 0f;

        // 몸을 감싼 세로로 긴 타원의 겉면에서 나온다.
        ParticleSystem.ShapeModule shape = _aura.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = _auraRadius;
        shape.radiusThickness = 0.15f;
        shape.scale = new Vector3(1f, 1.55f, 1f);

        // 몸 둘레를 돌며 위로 피어오른다. x·y·z는 같은 모드여야 한다.
        ParticleSystem.VelocityOverLifetimeModule velocity = _aura.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(_auraRise.x, _auraRise.y);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(_auraSwirl * 0.7f, _auraSwirl * 1.3f);
        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystem.NoiseModule noise = _aura.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 1.2f;
        noise.scrollSpeed = 1.5f;
        noise.damping = true;

        ParticleSystem.SizeOverLifetimeModule size = _aura.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.2f)));

        // 알파만 시간에 따라 변한다(색은 그대로).
        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = _aura.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(_auraAlpha, 0.15f),
                new GradientAlphaKey(_auraAlpha * 0.7f, 0.6f),
                new GradientAlphaKey(0f, 1f),
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetParticleMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    // ---------- 머티리얼 ----------

    private Material GetParticleMaterial()
    {
        if (_particleMaterial != null)
        {
            return _particleMaterial;
        }

        if (_softMaterial != null)
        {
            return _softMaterial;
        }

        // 가장자리가 부드럽게 흐려지는 둥근 빛 모양. 네모난 입자로 보이지 않도록 코드로 만든다.
        const int size = 64;
        _softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "CastAuraSoft",
            wrapMode = TextureWrapMode.Clamp,
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float distance = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                _softTexture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(1f - distance, 2f)));
            }
        }

        _softTexture.Apply();

        _softMaterial = new Material(CreateAdditiveMaterial("LightCastVFX_Aura"));
        _softMaterial.SetTexture("_BaseMap", _softTexture);
        _softMaterial.mainTexture = _softTexture;
        return _softMaterial;
    }

    private Material GetShellMaterial()
    {
        if (_shellMaterial == null)
        {
            _shellMaterial = _material != null ? _material : CreateAdditiveMaterial("LightCastVFX_Shell");
        }

        return _shellMaterial;
    }

    // 알파를 곱해 더하는(가산) 파티클 머티리얼
    private Material CreateAdditiveMaterial(string materialName)
    {
        if (_runtimeMaterial != null)
        {
            return new Material(_runtimeMaterial) { name = materialName };
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            Debug.LogWarning("LightCastVFX: Particles/Unlit 셰이더를 찾지 못했습니다. _material을 지정하세요.");
            shader = Shader.Find("Sprites/Default");
        }

        _runtimeMaterial = new Material(shader) { name = "LightCastVFX_Runtime" };
        _runtimeMaterial.SetFloat("_Surface", 1f);
        _runtimeMaterial.SetFloat("_Blend", 2f); // Additive
        _runtimeMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        _runtimeMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
        _runtimeMaterial.SetFloat("_ZWrite", 0f);
        _runtimeMaterial.SetFloat("_Cull", 0f);
        _runtimeMaterial.SetColor(BaseColorId, Color.white);
        _runtimeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        _runtimeMaterial.SetOverrideTag("RenderType", "Transparent");
        _runtimeMaterial.renderQueue = (int)RenderQueue.Transparent;
        return new Material(_runtimeMaterial) { name = materialName };
    }
}
