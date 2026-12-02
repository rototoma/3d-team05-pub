using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 어둠 모드 우클릭 돌진 이펙트. 보라색으로 세 가지를 보여 준다. 알파 블렌딩이라 색과 불투명도가 서로 독립이다.
///  1) 잔상: 일정 간격으로 캐릭터 모습을 본뜬 보라 실루엣을 남기고 서서히 사라진다.
///  2) 궤적: 가슴 높이에 뒤로 길게 끌리는 보라 꼬리.
///  3) 속도선: 돌진 방향의 반대로 쏟아지는 가늘고 긴 보라 선과 시작 순간의 파편.
///  4) 몸체: 돌진 동안 캐릭터 색이 검게 물든다(재질마다의 원래 색에서 검정으로 섞음).
///  5) 오오라: 몸 주위에서 피어올라 흩날리는 진보라 연기.
/// 플레이어(또는 그 자식)에 붙이고 돌진이 시작·끝날 때 Play / Stop을 부른다.
/// 머티리얼을 비워 두면 URP Particles/Unlit 알파 블렌딩 머티리얼을 코드로 만든다.
/// </summary>
public class DarkDashVFX : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    // 속도선 굵기(m). 얇을수록 평면이 아니라 입자가 스치는 느낌이 난다.
    private const float LineMinWidth = 0.025f;
    private const float LineMaxWidth = 0.06f;

    // 색(RGB)과 불투명도(알파)는 따로 정한다. 알파는 아래 각 항목의 Alpha 값으로만 조절한다.
    [Header("Color (알파는 아래 Alpha 값으로 조절)")]
    [SerializeField] private Color _color = new Color(0.4f, 0.1f, 0.7f, 1f);
    [SerializeField] private Color _coreColor = new Color(0.65f, 0.4f, 0.95f, 1f);

    [Header("Alpha")]
    [SerializeField] private float _ghostAlpha = 0.6f;
    [SerializeField] private float _trailAlpha = 0.85f;
    [SerializeField] private float _lineAlpha = 0.9f;

    [Header("Body (검게 물들기)")]
    [SerializeField] private Color _bodyColor = new Color(0.02f, 0.008f, 0.04f, 1f);
    [SerializeField] private float _bodyDarkness = 0.92f;
    [SerializeField] private float _bodyFadeInTime = 0.05f;
    [SerializeField] private float _bodyFadeOutTime = 0.3f;

    [SerializeField] private string _keepColorName = "Sword";

    [Header("Aura (진보라 연기)")]
    [SerializeField] private Color _auraColor = new Color(0.22f, 0.04f, 0.42f, 1f);
    [SerializeField] private float _auraAlpha = 0.75f;
    [SerializeField] private float _auraRate = 90f;
    [SerializeField] private float _auraSize = 0.55f;
    [SerializeField] private float _auraLifetime = 0.8f;
    [SerializeField] private int _auraStartBurst = 20;

    [Header("Material")]
    [SerializeField] private Material _material;

    [Header("Afterimage")]
    [SerializeField] private float _ghostInterval = 0.025f;
    [SerializeField] private float _ghostLifetime = 0.32f;
    [SerializeField] private float _ghostEndScale = 0.9f;

    [Header("Trail")]
    [SerializeField] private float _trailHeight = 1f;
    [SerializeField] private float _trailTime = 0.3f;
    [SerializeField] private float _trailWidth = 0.7f;

    [Header("Speed Lines")]
    [SerializeField] private float _lineRate = 140f;
    [SerializeField] private float _lineSpeed = 28f;
    [SerializeField] private float _lineLength = 3.5f;
    [SerializeField] private Vector3 _lineArea = new Vector3(3.2f, 2.4f, 1.5f);
    [SerializeField] private int _startBurst = 24;

    private class Ghost
    {
        public GameObject Object;
        public MeshFilter Filter;
        public MeshRenderer Renderer;
        public Mesh BakedMesh; // SkinnedMeshRenderer에서 본뜬 메시. 일반 메시는 null
        public float Age;
        public Vector3 StartScale;
    }

    // 검게 물들일 렌더러와 칸(슬롯)마다의 원래 색
    private class BodyTarget
    {
        public Renderer Renderer;
        public Color[] OriginalColors;
    }

    private readonly List<BodyTarget> _bodyTargets = new List<BodyTarget>();
    private float _bodyAmount;
    private ParticleSystem _aura;
    private Material _auraMaterial;
    private Texture2D _softTexture;

    private readonly List<Ghost> _active = new List<Ghost>();
    private readonly Stack<Ghost> _pool = new Stack<Ghost>();
    private readonly List<SkinnedMeshRenderer> _skinned = new List<SkinnedMeshRenderer>();
    private readonly List<MeshRenderer> _meshes = new List<MeshRenderer>();
    private MaterialPropertyBlock _block;

    private Transform _root; // 잔상이 사는 곳. 플레이어를 따라 움직이지 않도록 월드에 둔다.
    private TrailRenderer _trail;
    private ParticleSystem _lines;
    private Material _runtimeMaterial;

    private bool _isPlaying;
    // 돌진이 아니라 몸 물들기와 오오라만 보여 주는 중(PlayAura). 그림자 난무 시전처럼 잔상·꼬리·속도선이 필요 없을 때 쓴다.
    private bool _isAuraPlaying;
    // PlayAuraFadeOut이 스스로 끝낼 시각(Time.time). 직접 StopAura를 불러야 하는 경우는 무한대
    private float _autoStopTime = float.PositiveInfinity;
    // true인 동안 오오라 입자는 계속 나오지만 몸 색은 이미 원래대로 돌아가는 중이다(PlayAuraFadeOut)
    private bool _isAuraFadingOut;
    private float _ghostTimer;

    public bool IsPlaying => _isPlaying;
    public bool IsAuraPlaying => _isAuraPlaying;

    /// <summary>오오라 입자를 그리는 렌더러인지. 플레이어를 숨길 때 오오라까지 같이 숨기지 않도록 가려내는 데 쓴다.</summary>
    public bool IsAuraRenderer(Renderer renderer)
    {
        return _aura != null && renderer == _aura.GetComponent<ParticleSystemRenderer>();
    }

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        CollectSources();
        CreateTrail();
        CreateSpeedLines();
        CollectBodyTargets();
        CreateAura();
    }

    private void OnDisable()
    {
        Stop();
        StopAura();
        ClearGhosts();
        _bodyAmount = 0f;
        ApplyBody();
    }

    private void OnDestroy()
    {
        if (_runtimeMaterial != null)
        {
            Destroy(_runtimeMaterial);
        }

        if (_auraMaterial != null)
        {
            Destroy(_auraMaterial);
        }

        if (_softTexture != null)
        {
            Destroy(_softTexture);
        }

        foreach (Ghost ghost in _pool)
        {
            DestroyGhost(ghost);
        }

        foreach (Ghost ghost in _active)
        {
            DestroyGhost(ghost);
        }

        if (_root != null)
        {
            Destroy(_root.gameObject);
        }
    }

    /// <summary>돌진 시작. direction은 돌진 방향(월드, 정규화).</summary>
    public void Play(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = transform.forward;
        }

        direction.Normalize();
        _isPlaying = true;
        _ghostTimer = 0f;

        // 속도선은 돌진 반대 방향으로 흐르도록 방출기를 돌려 둔다(상자 모양은 로컬 +Z로 방출).
        _lines.transform.rotation = Quaternion.LookRotation(-direction);
        _lines.transform.position = transform.position + Vector3.up * _trailHeight;

        AlignTrail();
        _trail.Clear();
        _trail.emitting = true;

        ParticleSystem.EmissionModule emission = _lines.emission;
        emission.rateOverTime = _lineRate;
        _lines.Play(true);
        _lines.Emit(_startBurst);

        ParticleSystem.EmissionModule auraEmission = _aura.emission;
        auraEmission.rateOverTime = _auraRate;
        _aura.Play(true);
        _aura.Emit(_auraStartBurst);

        SpawnGhosts();
    }

    /// <summary>돌진 끝. 이미 나온 잔상·꼬리·속도선은 자연스럽게 사라진다.</summary>
    public void Stop()
    {
        if (!_isPlaying)
        {
            return;
        }

        _isPlaying = false;
        if (_trail != null)
        {
            _trail.emitting = false;
        }

        if (_lines != null)
        {
            _lines.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (_aura != null)
        {
            _aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    /// <summary>
    /// 몸이 검게 물들고 주위에 검은 입자가 흩날리는 이펙트만 시작한다(돌진의 잔상·꼬리·속도선은 없다).
    /// 그림자 난무를 시전하기 직전에 부르고, 끝나면 StopAura를 부른다.
    /// </summary>
    public void PlayAura()
    {
        _isAuraPlaying = true;
        _isAuraFadingOut = false;
        _autoStopTime = float.PositiveInfinity;

        _aura.transform.position = transform.position + Vector3.up * _trailHeight;
        ParticleSystem.EmissionModule auraEmission = _aura.emission;
        auraEmission.rateOverTime = _auraRate;
        _aura.Play(true);
        _aura.Emit(_auraStartBurst);
    }

    /// <summary>
    /// 이미 검게 물든 모습으로 나타나서 서서히 원래 모습으로 돌아오는 이펙트. 그림자 난무가 끝나고 다시 나타날 때 부른다.
    /// 몸이 곧바로 검게 물든 상태에서 시작해 몸 색 복귀 시간(_bodyFadeOutTime) 동안 입자를 내고, 그 뒤 스스로 끝난다.
    /// </summary>
    public void PlayAuraFadeOut()
    {
        PlayAura();

        // 페이드인 없이 처음부터 검게 보이게 한다.
        _bodyAmount = 1f;
        ApplyBody();
        _isAuraFadingOut = true;
        _autoStopTime = Time.time + _bodyFadeOutTime;
    }

    /// <summary>PlayAura로 시작한 이펙트를 끝낸다. 이미 나온 입자는 자연스럽게 사라지고 몸 색은 서서히 돌아온다.</summary>
    public void StopAura()
    {
        if (!_isAuraPlaying)
        {
            return;
        }

        _isAuraPlaying = false;

        // 돌진 이펙트가 같이 돌고 있으면 그쪽이 오오라를 계속 쓴다.
        if (!_isPlaying && _aura != null)
        {
            _aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    // 꼬리 방출기의 Z축을 위로 세운다(플레이어가 어느 쪽을 보든 리본은 수평). 점이 찍힐 때의 방향이 쓰이므로 매 프레임 맞춘다.
    private void AlignTrail()
    {
        _trail.transform.rotation = Quaternion.LookRotation(Vector3.up, transform.forward);
    }

    private void LateUpdate()
    {
        UpdateBody();
        AlignTrail();

        if (_isPlaying || _isAuraPlaying)
        {
            _aura.transform.position = transform.position + Vector3.up * _trailHeight;
        }

        if (_isAuraPlaying && Time.time >= _autoStopTime)
        {
            StopAura();
        }

        if (_isPlaying)
        {
            _lines.transform.position = transform.position + Vector3.up * _trailHeight;

            _ghostTimer += Time.deltaTime;
            while (_ghostTimer >= _ghostInterval)
            {
                _ghostTimer -= _ghostInterval;
                SpawnGhosts();
            }
        }

        UpdateGhosts();
    }

    // ---------- 잔상 ----------

    // 본뜰 렌더러를 모은다. 이 이펙트와 다른 이펙트(파티클·꼬리)는 메시가 아니므로 자연히 빠진다.
    private void CollectSources()
    {
        GetComponentsInChildren(true, _skinned);
        GetComponentsInChildren(true, _meshes);
    }

    private void SpawnGhosts()
    {
        foreach (SkinnedMeshRenderer source in _skinned)
        {
            if (source != null && source.enabled && source.gameObject.activeInHierarchy)
            {
                Ghost ghost = RentGhost();
                if (ghost.BakedMesh == null)
                {
                    ghost.BakedMesh = new Mesh { name = "DashGhost" };
                    ghost.BakedMesh.MarkDynamic();
                }

                source.BakeMesh(ghost.BakedMesh);
                ghost.Filter.sharedMesh = ghost.BakedMesh;
                Place(ghost, source.transform);
            }
        }

        foreach (MeshRenderer source in _meshes)
        {
            if (source == null || !source.enabled || !source.gameObject.activeInHierarchy)
            {
                continue;
            }

            MeshFilter filter = source.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                continue;
            }

            Ghost ghost = RentGhost();
            ghost.Filter.sharedMesh = filter.sharedMesh;
            Place(ghost, source.transform);
        }
    }

    private void Place(Ghost ghost, Transform source)
    {
        ghost.Object.transform.SetPositionAndRotation(source.position, source.rotation);
        ghost.StartScale = source.lossyScale;
        ghost.Object.transform.localScale = ghost.StartScale;
        ghost.Age = 0f;
        ApplyFade(ghost, 0f);
        _active.Add(ghost);
    }

    private void UpdateGhosts()
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Ghost ghost = _active[i];
            ghost.Age += Time.deltaTime;
            float t = ghost.Age / _ghostLifetime;

            if (t >= 1f)
            {
                ReturnGhost(ghost);
                _active.RemoveAt(i);
                continue;
            }

            ApplyFade(ghost, t);
        }
    }

    // 색은 그대로 두고 알파만 줄여서 사라진다.
    private void ApplyFade(Ghost ghost, float t)
    {
        float fade = (1f - t) * (1f - t);
        Color color = Color.Lerp(_color, _coreColor, (1f - t) * 0.35f);
        color.a = _ghostAlpha * fade;

        _block.SetColor(BaseColorId, color);
        ghost.Renderer.SetPropertyBlock(_block);
        ghost.Object.transform.localScale = ghost.StartScale * Mathf.Lerp(1f, _ghostEndScale, t);
    }

    private Ghost RentGhost()
    {
        Ghost ghost;
        if (_pool.Count > 0)
        {
            ghost = _pool.Pop();
        }
        else
        {
            if (_root == null)
            {
                _root = new GameObject("DarkDashGhosts").transform;
            }

            GameObject go = new GameObject("DashGhost");
            go.transform.SetParent(_root, false);
            ghost = new Ghost
            {
                Object = go,
                Filter = go.AddComponent<MeshFilter>(),
                Renderer = go.AddComponent<MeshRenderer>(),
            };
            ghost.Renderer.sharedMaterial = GetMaterial();
            ghost.Renderer.shadowCastingMode = ShadowCastingMode.Off;
            ghost.Renderer.receiveShadows = false;
        }

        ghost.Object.SetActive(true);
        return ghost;
    }

    private void ReturnGhost(Ghost ghost)
    {
        ghost.Object.SetActive(false);
        _pool.Push(ghost);
    }

    private void ClearGhosts()
    {
        foreach (Ghost ghost in _active)
        {
            ReturnGhost(ghost);
        }

        _active.Clear();
    }

    private static void DestroyGhost(Ghost ghost)
    {
        if (ghost.BakedMesh != null)
        {
            Destroy(ghost.BakedMesh);
        }
    }

    // ---------- 꼬리 ----------

    private void CreateTrail()
    {
        GameObject go = new GameObject("DashTrail");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * _trailHeight;

        _trail = go.AddComponent<TrailRenderer>();
        _trail.sharedMaterial = GetMaterial();
        _trail.time = _trailTime;
        _trail.minVertexDistance = 0.1f;
        // 카메라를 보는 판(View)이 아니라, 트랜스폼 Z축에 수직인 판으로 만든다.
        // Z축을 위로 세워 두므로(AlignTrail) 리본이 바닥과 평행하게 눕는다.
        _trail.alignment = LineAlignment.TransformZ;
        _trail.shadowCastingMode = ShadowCastingMode.Off;
        _trail.receiveShadows = false;
        _trail.emitting = false;

        _trail.widthCurve = new AnimationCurve(
            new Keyframe(0f, _trailWidth), new Keyframe(0.2f, _trailWidth * 0.8f), new Keyframe(1f, 0f));

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(_coreColor, 0f),
                new GradientColorKey(_color, 0.3f),
                new GradientColorKey(_color, 1f),
            },
            new[]
            {
                new GradientAlphaKey(_trailAlpha, 0f),
                new GradientAlphaKey(_trailAlpha * 0.7f, 0.4f),
                new GradientAlphaKey(0f, 1f),
            });
        _trail.colorGradient = gradient;
    }

    // ---------- 속도선 ----------

    private void CreateSpeedLines()
    {
        GameObject go = new GameObject("DashSpeedLines");
        go.transform.SetParent(transform, false);

        _lines = go.AddComponent<ParticleSystem>();
        _lines.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _lines.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(_lineSpeed * 0.7f, _lineSpeed * 1.2f);
        // 굵기는 아주 가늘게. 길이는 굵기에 비례하므로 입자마다 길이도 제각각이 된다.
        main.startSize = new ParticleSystem.MinMaxCurve(LineMinWidth, LineMaxWidth);
        main.maxParticles = 600;
        Gradient startColor = new Gradient();
        startColor.SetKeys(
            new[] { new GradientColorKey(_coreColor, 0f), new GradientColorKey(_color, 1f) },
            new[] { new GradientAlphaKey(_lineAlpha, 0f), new GradientAlphaKey(_lineAlpha, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(startColor);

        ParticleSystem.EmissionModule emission = _lines.emission;
        emission.rateOverTime = 0f;

        // 플레이어 주위의 상자 안에서 나와 로컬 +Z(= 돌진 반대)로 날아간다.
        ParticleSystem.ShapeModule shape = _lines.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = _lineArea;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = _lines.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

        // 날아가는 동안 점점 가늘어져 꼬리가 끊기듯 사라진다.
        ParticleSystem.SizeOverLifetimeModule size = _lines.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        // Stretch의 길이는 입자 크기의 배수이므로, 평균 굵기로 나눠 평균 _lineLength(m)만큼 길어지게 한다.
        renderer.lengthScale = _lineLength / ((LineMinWidth + LineMaxWidth) * 0.5f);
        renderer.velocityScale = 0f;
        // 가운데가 밝고 끝이 흐린 부드러운 재질이라 평평한 막대가 아니라 빛줄기처럼 보인다.
        renderer.sharedMaterial = GetAuraMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    // ---------- 몸체 ----------

    // 각 렌더러·칸의 원래 색을 기억해 둔다. 칸마다 색이 달라서(가죽·천·피부) 한 가지 색으로 덮지 않고 검정 쪽으로 섞는다.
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
        bool isDark = _isPlaying || (_isAuraPlaying && !_isAuraFadingOut);
        float target = isDark ? 1f : 0f;
        if (Mathf.Approximately(_bodyAmount, target))
        {
            return;
        }

        float time = isDark ? _bodyFadeInTime : _bodyFadeOutTime;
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

                Color color = Color.Lerp(target.OriginalColors[slot], _bodyColor, _bodyAmount * _bodyDarkness);
                color.a = target.OriginalColors[slot].a;
                target.Renderer.GetPropertyBlock(_block, slot);
                _block.SetColor(BaseColorId, color);
                target.Renderer.SetPropertyBlock(_block, slot);
            }
        }
    }

    // ---------- 오오라 ----------

    private void CreateAura()
    {
        GameObject go = new GameObject("DashAura");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * _trailHeight;

        _aura = go.AddComponent<ParticleSystem>();
        _aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _aura.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World; // 지나온 자리에 남아 흩날린다
        main.startLifetime = new ParticleSystem.MinMaxCurve(_auraLifetime * 0.6f, _auraLifetime);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(_auraSize * 0.6f, _auraSize * 1.3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 300;
        main.startColor = new Color(_auraColor.r, _auraColor.g, _auraColor.b, 1f);

        ParticleSystem.EmissionModule emission = _aura.emission;
        emission.rateOverTime = 0f;

        // 몸을 감싼 세로로 긴 타원 안에서 나온다.
        ParticleSystem.ShapeModule shape = _aura.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.55f;
        shape.scale = new Vector3(1f, 1.6f, 1f);

        // 바깥으로 퍼지며 위로 피어오른다.
        ParticleSystem.VelocityOverLifetimeModule velocity = _aura.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        // x·y·z는 같은 모드(범위)여야 한다.
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.radial = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);

        ParticleSystem.NoiseModule noise = _aura.noise;
        noise.enabled = true;
        noise.strength = 1.1f;
        noise.frequency = 0.8f;
        noise.scrollSpeed = 1.2f;
        noise.damping = true;

        ParticleSystem.SizeOverLifetimeModule size = _aura.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.6f)));

        // 알파만 시간에 따라 변한다(색은 그대로).
        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = _aura.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(_auraAlpha, 0.2f),
                new GradientAlphaKey(_auraAlpha * 0.6f, 0.6f),
                new GradientAlphaKey(0f, 1f),
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystem.RotationOverLifetimeModule rotation = _aura.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetAuraMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    // 가장자리가 부드럽게 흐려지는 둥근 연기 모양. 네모난 입자로 보이지 않도록 코드로 만든다.
    private Material GetAuraMaterial()
    {
        if (_auraMaterial != null)
        {
            return _auraMaterial;
        }

        const int size = 64;
        _softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "DashAuraSoft",
            wrapMode = TextureWrapMode.Clamp,
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float distance = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float alpha = Mathf.Pow(1f - distance, 1.6f);
                _softTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        _softTexture.Apply();

        _auraMaterial = new Material(GetMaterial()) { name = "DarkDashVFX_Aura" };
        _auraMaterial.SetTexture("_BaseMap", _softTexture);
        _auraMaterial.mainTexture = _softTexture;
        return _auraMaterial;
    }

    // ---------- 머티리얼 ----------

    private Material GetMaterial()
    {
        if (_material != null)
        {
            return _material;
        }

        if (_runtimeMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("DarkDashVFX: Particles/Unlit 셰이더를 찾지 못했습니다. _material을 지정하세요.");
                shader = Shader.Find("Sprites/Default");
            }

            _runtimeMaterial = new Material(shader) { name = "DarkDashVFX_Runtime" };
            _runtimeMaterial.SetFloat("_Surface", 1f);
            _runtimeMaterial.SetFloat("_Blend", 0f); // Alpha
            _runtimeMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            _runtimeMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            _runtimeMaterial.SetFloat("_ZWrite", 0f);
            _runtimeMaterial.SetFloat("_Cull", 0f); // 수평 리본은 위·아래 어느 쪽에서 봐도 보이게
            _runtimeMaterial.SetColor(BaseColorId, Color.white);
            _runtimeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _runtimeMaterial.SetOverrideTag("RenderType", "Transparent");
            _runtimeMaterial.renderQueue = (int)RenderQueue.Transparent;
        }

        return _runtimeMaterial;
    }
}