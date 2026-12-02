using UnityEngine;

/// <summary>
/// 렌더러의 머티리얼 슬롯 하나에서 Base Color와 Emission Color를 목표 색까지 트위닝한다.
/// 보스 속성 전환, 그로기처럼 메시 색을 부드럽게 바꿀 때 쓴다. 같은 슬롯의 색은 이 컴포넌트 하나에만 맡긴다.
/// 머티리얼 인스턴스를 만들지 않고 MaterialPropertyBlock으로 색을 덮어쓴다. 그래서 이 렌더러는 SRP Batcher에서 빠진다.
/// 트윈 도중 새 목표가 들어오면 지금 보이는 색에서 다시 시작한다.
/// 색은 Material.GetColor가 돌려주는 값 그대로 넘긴다(Base Color는 감마, Emission Color는 리니어 HDR).
/// </summary>
public class RendererColorTween : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");         // URP Lit의 Base Map 색
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor"); // URP Lit의 Emission 색(HDR)

    [Header("Target")]
    [Tooltip("색을 바꿀 메시 렌더러")]
    [SerializeField] private Renderer _targetRenderer;
    [Tooltip("색을 바꿀 머티리얼 슬롯 번호")]
    [Min(0)]
    [SerializeField] private int _materialIndex;

    [Header("Tween")]
    [Tooltip("시간을 따로 넘기지 않을 때 쓰는 트윈 시간(초). 0이면 바로 바뀐다")]
    [Min(0f)]
    [SerializeField] private float _defaultDuration = 0.5f;
    [Tooltip("경과 비율(0~1)에 따른 진행도(0~1)")]
    [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private MaterialPropertyBlock _propertyBlock;
    private Color _fromBaseColor;
    private Color _fromEmissionColor;
    private Color _toBaseColor;
    private Color _toEmissionColor;
    private Color _currentBaseColor;
    private Color _currentEmissionColor;
    private float _duration;
    private float _elapsed;
    private bool _isTweening;

    #region Properties
    public Renderer TargetRenderer => _targetRenderer;
    public int MaterialIndex => _materialIndex;
    public bool IsTweening => _isTweening;
    public Color CurrentBaseColor => _currentBaseColor;
    public Color CurrentEmissionColor => _currentEmissionColor;

    /// <summary>
    /// 대상 슬롯의 공유 머티리얼. 렌더러가 없거나 슬롯 번호가 범위를 벗어나면 null
    /// </summary>
    public Material TargetMaterial
    {
        get
        {
            if (_targetRenderer == null) return null;

            Material[] materials = _targetRenderer.sharedMaterials;
            return _materialIndex < materials.Length ? materials[_materialIndex] : null;
        }
    }
    #endregion

    private void Awake()
    {
        Material material = TargetMaterial;
        if (material == null)
        {
            Debug.LogError($"[{nameof(RendererColorTween)}] Target Renderer가 없거나 {_materialIndex}번 머티리얼 슬롯이 비어 있습니다.", this);
            enabled = false;
            return;
        }

        _propertyBlock = new MaterialPropertyBlock();
        _currentBaseColor = material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
        _currentEmissionColor = material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.black;
        _toBaseColor = _currentBaseColor;
        _toEmissionColor = _currentEmissionColor;
    }

    private void OnDisable()
    {
        if (!_isTweening) return;

        SetColors(_toBaseColor, _toEmissionColor);
    }

    private void Update()
    {
        if (!_isTweening) return;

        _elapsed += Time.deltaTime;
        float ratio = Mathf.Clamp01(_elapsed / _duration);
        float progress = _curve.Evaluate(ratio);

        _currentBaseColor = Color.LerpUnclamped(_fromBaseColor, _toBaseColor, progress);
        _currentEmissionColor = Color.LerpUnclamped(_fromEmissionColor, _toEmissionColor, progress);
        Apply();

        if (ratio >= 1f)
        {
            SetColors(_toBaseColor, _toEmissionColor);
        }
    }

    /// <summary>
    /// 지금 색에서 목표 색까지 Default Duration 동안 트위닝한다.
    /// </summary>
    public void TweenTo(Color baseColor, Color emissionColor)
    {
        TweenTo(baseColor, emissionColor, _defaultDuration);
    }

    /// <summary>
    /// 지금 색에서 목표 색까지 duration초 동안 트위닝한다. duration이 0 이하이거나 컴포넌트가 꺼져 있으면 바로 바꾼다.
    /// </summary>
    public void TweenTo(Color baseColor, Color emissionColor, float duration)
    {
        if (duration <= 0f || !isActiveAndEnabled)
        {
            SetColors(baseColor, emissionColor);
            return;
        }

        _fromBaseColor = _currentBaseColor;
        _fromEmissionColor = _currentEmissionColor;
        _toBaseColor = baseColor;
        _toEmissionColor = emissionColor;
        _duration = duration;
        _elapsed = 0f;
        _isTweening = true;
    }

    /// <summary>
    /// 진행 중인 트윈을 멈추고 색을 바로 바꾼다.
    /// </summary>
    public void SetColors(Color baseColor, Color emissionColor)
    {
        _isTweening = false;
        _toBaseColor = baseColor;
        _toEmissionColor = emissionColor;
        _currentBaseColor = baseColor;
        _currentEmissionColor = emissionColor;
        Apply();
    }

    private void Apply()
    {
        if (_propertyBlock == null || _targetRenderer == null) return;

        _targetRenderer.GetPropertyBlock(_propertyBlock, _materialIndex);
        _propertyBlock.SetColor(BaseColorId, _currentBaseColor);
        _propertyBlock.SetVector(EmissionColorId, _currentEmissionColor);
        _targetRenderer.SetPropertyBlock(_propertyBlock, _materialIndex);
    }
}
