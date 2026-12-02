using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 디졸브로 사라지는 경계에서 입자를 떼어 내는 연출. DissolveVFX와 함께 재생한다.
/// 파티클 시스템의 Emission·Shape는 끄고, 이 컴포넌트가 스킨드 메시 표면에서 경계 높이 띠에 있는 점을 골라 직접 방출한다.
/// 바람·흔들림·색 변화(전달 색 → 검정)·발광 세기는 파티클 시스템과 머티리얼에서 정한다.
/// 경계 높이는 디졸브 셰이더(Team05/Boss/Dissolve Lit)의 DissolveValue를 노이즈만 빼고 역산한 근사값이다.
/// 셰이더 노이즈는 GPU sin 해시라 CPU에서 같은 값을 낼 수 없으므로, 노이즈가 흩뜨리는 높이 범위 전체를 띠로 보고
/// 띠 중심에 가까울수록 더 많이 방출한다.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ParticleSystem))]
public class DissolveParticleVFX : MonoBehaviour
{
    private const float NoiseMin = 0.25f;           // 셰이더 노이즈 값이 대부분 몰리는 범위 (DissolveValue 주석 기준)
    private const float NoiseMax = 0.75f;
    private const float CutoffEnd = 1.001f;         // 셰이더 DissolveClip의 cutoff 끝 값
    private const float MinDirectionWeight = 0.001f;
    private const int MaxEmitPerFrame = 256;        // 프레임이 크게 끊겨도 한 번에 쏟아내지 않도록 제한

    private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");
    private static readonly int DirectionWeightId = Shader.PropertyToID("_DirectionWeight");
    private static readonly int DissolveHeightRangeId = Shader.PropertyToID("_DissolveHeightRange");
    private static readonly int DissolveFromTopId = Shader.PropertyToID("_DissolveFromTop");
    private static readonly int EdgeWidthId = Shader.PropertyToID("_EdgeWidth");

    [Header("References")]
    [Tooltip("입자를 내보낼 파티클 시스템. Simulation Space는 World, Emission·Shape는 꺼 둔다")]
    [SerializeField] private ParticleSystem _particle;
    [Tooltip("입자가 떨어져 나올 스킨드 메시. 디졸브 머티리얼이 들어 있어야 한다")]
    [SerializeField] private SkinnedMeshRenderer _sourceRenderer;
    [Tooltip("진행도를 읽을 디졸브 연출")]
    [SerializeField] private DissolveVFX _dissolve;

    [Header("Emission")]
    [Tooltip("디졸브가 진행되는 동안 초당 방출하는 입자 수")]
    [Min(0f)]
    [SerializeField] private float _emissionRate = 300f;
    [Tooltip("메시의 현재 포즈를 다시 굽는 간격(초). 작을수록 애니메이션을 정확히 따라가지만 비용이 든다")]
    [Min(0f)]
    [SerializeField] private float _bakeInterval = 0.05f;
    [Tooltip("입자 하나를 띠 안에서 찾기 위해 표면 점을 뽑아 보는 최대 횟수")]
    [Min(1)]
    [SerializeField] private int _sampleAttempts = 8;
    [Tooltip("0이면 띠 전체에서 고르게, 1이면 띠 중심(가장 많이 사라지는 높이)에 몰아서 방출한다")]
    [Range(0f, 1f)]
    [SerializeField] private float _bandCenterWeight = 0.7f;
    [Tooltip("방출할 때 표면 법선 방향으로 주는 속도 범위 (x: 최소, y: 최대)")]
    [SerializeField] private Vector2 _normalSpeed = new Vector2(0.1f, 0.6f);

    [Header("Color")]
    [Tooltip("속성별 머티리얼. 속성 색은 이 머티리얼의 Base Color에서 가져온다")]
    [SerializeField] private BossAttributeVisualSO _attributeVisual;
    [Tooltip("처음 재생할 때 쓰는 속성 색")]
    [SerializeField] private DamageType _defaultAttribute = DamageType.Light;
    [Tooltip("Attribute Visual이 비었거나 색을 얻지 못했을 때 쓰는 색")]
    [SerializeField] private Color _fallbackColor = new Color(1f, 0.918f, 0.533f, 1f);

    private readonly List<Vector3> _vertices = new List<Vector3>();
    private readonly List<Vector3> _normals = new List<Vector3>();
    private int[] _triangles;
    private Mesh _bakedMesh;
    private Matrix4x4 _bakedToWorld;
    private float _bakeTimer;

    private Material _dissolveMaterial;
    private bool _isEmitting;
    private float _emitBudget;

    public bool IsEmitting => _isEmitting;

    private void Awake()
    {
        if (_particle == null)
        {
            _particle = GetComponent<ParticleSystem>();
        }

        if (_sourceRenderer == null || _dissolve == null)
        {
            Debug.LogError($"[{nameof(DissolveParticleVFX)}] Source Renderer 또는 Dissolve가 할당되지 않았습니다.", this);
        }

        _dissolveMaterial = FindDissolveMaterial(_sourceRenderer);
        if (_sourceRenderer != null && _dissolveMaterial == null)
        {
            Debug.LogWarning($"[{nameof(DissolveParticleVFX)}] {_sourceRenderer.name}에 디졸브 머티리얼이 없어 경계를 계산할 수 없습니다.", this);
        }

        SetAttribute(_defaultAttribute);
    }

    private void OnEnable()
    {
        if (_dissolve != null)
        {
            _dissolve.OnDissolveCompleted += StopEmitting;
        }
    }

    private void OnDisable()
    {
        if (_dissolve != null)
        {
            _dissolve.OnDissolveCompleted -= StopEmitting;
        }

        _isEmitting = false;
    }

    private void OnDestroy()
    {
        if (_bakedMesh != null)
        {
            Destroy(_bakedMesh);
        }
    }

    /// <summary>
    /// 디졸브 경계에서 입자 방출을 시작한다. 디졸브가 끝까지 진행되면 방출만 멈추고, 남은 입자는 수명대로 날아가 사라진다.
    /// </summary>
    public void Play()
    {
        if (_particle == null || _sourceRenderer == null || _dissolve == null || _dissolveMaterial == null) return;

        _isEmitting = true;
        _emitBudget = 0f;
        BakeMesh();
        _particle.Play(true);
    }

    /// <summary>새 입자 방출만 멈춘다. 이미 나온 입자는 수명이 다할 때까지 남는다.</summary>
    public void StopEmitting()
    {
        _isEmitting = false;
        if (_particle != null)
        {
            _particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    /// <summary>방출을 멈추고 남은 입자도 모두 지운다.</summary>
    public void Clear()
    {
        _isEmitting = false;
        if (_particle != null)
        {
            _particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    /// <summary>
    /// 앞으로 방출할 입자의 색을 바꾼다. 알파는 1로 맞춘다 (속성 머티리얼의 Base Color 알파가 0일 수 있다).
    /// 이미 나온 입자의 색은 바뀌지 않는다.
    /// </summary>
    public void SetColor(Color color)
    {
        if (_particle == null) return;

        color.a = 1f;
        ParticleSystem.MainModule main = _particle.main;
        main.startColor = color;
    }

    /// <summary>속성 머티리얼의 Base Color로 입자 색을 바꾼다. 색을 얻지 못하면 Fallback Color를 쓴다.</summary>
    public void SetAttribute(DamageType attribute)
    {
        if (_attributeVisual != null && _attributeVisual.TryGetEffectColor(attribute, out Color color))
        {
            SetColor(color);
            return;
        }

        SetColor(_fallbackColor);
    }

    /// <summary>Timeline Signal Receiver용. 빛 속성 색으로 바꾼다.</summary>
    public void UseLightColor()
    {
        SetAttribute(DamageType.Light);
    }

    /// <summary>Timeline Signal Receiver용. 어둠 속성 색으로 바꾼다.</summary>
    public void UseDarkColor()
    {
        SetAttribute(DamageType.Dark);
    }

    private void LateUpdate()
    {
        if (!_isEmitting) return;

        float amount = _dissolve.DissolveAmount;
        if (amount <= 0f) return;   // 디졸브가 아직 시작되지 않았다

        _bakeTimer -= Time.deltaTime;
        if (_bakeTimer <= 0f)
        {
            BakeMesh();
        }

        _emitBudget += _emissionRate * Time.deltaTime;
        int count = Mathf.Min((int)_emitBudget, MaxEmitPerFrame);
        _emitBudget -= count;
        if (count <= 0 || !TryGetBand(amount, out float bandMin, out float bandMax)) return;

        for (int i = 0; i < count; i++)
        {
            TryEmitInBand(bandMin, bandMax);
        }
    }

    // 셰이더 DissolveValue의 역산. 반환하는 띠는 셰이더의 height01(위에서부터 사라지면 뒤집은 값) 기준이다
    private bool TryGetBand(float amount, out float bandMin, out float bandMax)
    {
        float weight = Mathf.Clamp01(_dissolveMaterial.GetFloat(DirectionWeightId));
        float edgeWidth = Mathf.Max(_dissolveMaterial.GetFloat(EdgeWidthId), 1e-4f);

        if (weight < MinDirectionWeight)
        {
            // 높이 성분이 없으면 노이즈만으로 사라지므로 몸 전체가 경계다
            bandMin = 0f;
            bandMax = 1f;
            return true;
        }

        float noiseWeight = 1f - weight;
        float low = noiseWeight * NoiseMin;
        float high = weight + noiseWeight * NoiseMax;

        // 경계 띠는 value가 [cutoff, cutoff + edgeWidth]인 곳이다. value는 (raw - low) / (high - low)로 펴진 값
        float cutoff = Mathf.Lerp(-edgeWidth, CutoffEnd, amount);
        float rawStart = low + cutoff * (high - low);
        float rawEnd = low + (cutoff + edgeWidth) * (high - low);

        // raw = noiseWeight * noise + weight * height01 → 노이즈 범위로 height01 범위를 구한다
        bandMin = Mathf.Clamp01((rawStart - noiseWeight * NoiseMax) / weight);
        bandMax = Mathf.Clamp01((rawEnd - noiseWeight * NoiseMin) / weight);
        return bandMax > bandMin;
    }

    private void TryEmitInBand(float bandMin, float bandMax)
    {
        if (_triangles == null || _triangles.Length < 3) return;

        Vector4 heightRange = _dissolveMaterial.GetVector(DissolveHeightRangeId);
        float rangeLength = Mathf.Max(heightRange.y - heightRange.x, 1e-4f);
        bool fromTop = _dissolveMaterial.GetFloat(DissolveFromTopId) > 0.5f;
        float pivotY = GetPivotY();

        float bandCenter = (bandMin + bandMax) * 0.5f;
        float bandHalf = Mathf.Max((bandMax - bandMin) * 0.5f, 1e-4f);

        for (int attempt = 0; attempt < _sampleAttempts; attempt++)
        {
            SampleSurface(out Vector3 position, out Vector3 normal);

            float height01 = Mathf.Clamp01((position.y - pivotY - heightRange.x) / rangeLength);
            if (fromTop)
            {
                height01 = 1f - height01;
            }

            if (height01 < bandMin || height01 > bandMax) continue;

            // 띠 중심에서 멀수록 방출 확률을 낮춘다
            float distance = Mathf.Abs(height01 - bandCenter) / bandHalf;
            if (Random.value > 1f - (_bandCenterWeight * distance)) continue;

            var emitParams = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = normal * Random.Range(_normalSpeed.x, _normalSpeed.y),
                applyShapeToPosition = false
            };
            _particle.Emit(emitParams, 1);
            return;
        }
    }

    // 무작위 삼각형 안의 무작위 점과 그 법선을 월드 좌표로 돌려준다
    private void SampleSurface(out Vector3 position, out Vector3 normal)
    {
        int triangle = Random.Range(0, _triangles.Length / 3) * 3;
        int a = _triangles[triangle];
        int b = _triangles[triangle + 1];
        int c = _triangles[triangle + 2];

        float r1 = Mathf.Sqrt(Random.value);
        float r2 = Random.value;
        float wa = 1f - r1;
        float wb = r1 * (1f - r2);
        float wc = r1 * r2;

        Vector3 localPosition = (_vertices[a] * wa) + (_vertices[b] * wb) + (_vertices[c] * wc);
        position = _bakedToWorld.MultiplyPoint3x4(localPosition);

        if (_normals.Count == _vertices.Count)
        {
            Vector3 localNormal = (_normals[a] * wa) + (_normals[b] * wb) + (_normals[c] * wc);
            normal = _bakedToWorld.MultiplyVector(localNormal).normalized;
        }
        else
        {
            normal = Vector3.up;
        }
    }

    // 셰이더의 피벗은 오브젝트→월드 행렬의 위치다. 스킨드 메시는 루트 본 기준으로 그려진다
    private float GetPivotY()
    {
        Transform pivot = _sourceRenderer.rootBone != null ? _sourceRenderer.rootBone : _sourceRenderer.transform;
        return pivot.position.y;
    }

    // 현재 포즈를 굽는다. useScale을 끄면 굽힌 정점이 이미 월드 크기라(부모 스케일 0.2인 Titan에서 확인),
    // 월드 변환에는 위치·회전만 쓴다. useScale을 켜면 스케일만큼 정점이 거꾸로 커진다
    private void BakeMesh()
    {
        _bakeTimer = _bakeInterval;
        if (_sourceRenderer == null) return;

        if (_bakedMesh == null)
        {
            _bakedMesh = new Mesh { name = $"{name}_DissolveParticleBake" };
            _bakedMesh.MarkDynamic();
        }

        _sourceRenderer.BakeMesh(_bakedMesh, false);
        _bakedMesh.GetVertices(_vertices);
        _bakedMesh.GetNormals(_normals);
        _triangles ??= _bakedMesh.triangles;   // 정점 위치만 바뀌고 삼각형 구성은 그대로다

        Transform source = _sourceRenderer.transform;
        _bakedToWorld = Matrix4x4.TRS(source.position, source.rotation, Vector3.one);
    }

    private static Material FindDissolveMaterial(Renderer renderer)
    {
        if (renderer == null) return null;

        foreach (Material material in renderer.sharedMaterials)
        {
            if (material != null && material.HasProperty(DissolveAmountId) && material.HasProperty(DissolveHeightRangeId))
            {
                return material;
            }
        }

        return null;
    }

    private void Reset()
    {
        _particle = GetComponent<ParticleSystem>();
        _sourceRenderer = GetComponentInParent<SkinnedMeshRenderer>();
        _dissolve = GetComponentInParent<DissolveVFX>();
    }
}
