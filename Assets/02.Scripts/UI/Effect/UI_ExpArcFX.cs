using UnityEngine;
using UnityEngine.UI;

// 경험치 호의 색과 흐르는 빛. SG_UI_ExpArc 머티리얼을 쓰는 Image에 붙인다.
// Inspector의 색·수치를 이 Image만의 머티리얼 사본에 넣으므로, 머티리얼 에셋을 건드리지 않고 오브젝트마다 색을 바꿀 수 있다.
// Image.color는 그대로 곱해지므로 흰색으로 두고 색은 여기서 정한다.
[RequireComponent(typeof(Graphic))]
public class UI_ExpArcFX : MonoBehaviour, IMaterialModifier
{
    private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
    private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
    private static readonly int FlowSpeedId = Shader.PropertyToID("_FlowSpeed");
    private static readonly int FlowStrengthId = Shader.PropertyToID("_FlowStrength");
    private static readonly int PulseId = Shader.PropertyToID("_Pulse");

    [Tooltip("경험치 호의 기본 색")]
    [SerializeField] private Color _fillColor = new Color(0.69f, 0.322f, 0.929f, 1f);
    [Tooltip("호를 따라 흐르는 빛의 색. 알파가 빛의 세기에 곱해진다")]
    [SerializeField] private Color _glowColor = new Color(0.93f, 0.82f, 1f, 1f);
    [Tooltip("흐르는 빛의 속도(초당 바퀴 수). 음수면 반대로 흐른다")]
    [SerializeField] private float _flowSpeed = 0.25f;
    [SerializeField, Range(0f, 1f)] private float _flowStrength = 0.7f;
    [Tooltip("밝기가 숨 쉬듯 오르내리는 정도")]
    [SerializeField, Range(0f, 1f)] private float _pulse = 0.12f;

    private Graphic _graphic;
    private Material _material;

    private Graphic Graphic
    {
        get
        {
            if (_graphic == null) _graphic = GetComponent<Graphic>();
            return _graphic;
        }
    }

    public Color FillColor
    {
        get => _fillColor;
        set
        {
            _fillColor = value;
            Graphic.SetMaterialDirty();
        }
    }

    public Color GlowColor
    {
        get => _glowColor;
        set
        {
            _glowColor = value;
            Graphic.SetMaterialDirty();
        }
    }

    private void OnEnable()
    {
        Graphic.SetMaterialDirty();
    }

    private void OnDisable()
    {
        if (_graphic != null) _graphic.SetMaterialDirty();
    }

    private void OnDestroy()
    {
        if (_material != null) DestroyImmediate(_material);
    }

    public Material GetModifiedMaterial(Material baseMaterial)
    {
        if (!isActiveAndEnabled || baseMaterial == null || !baseMaterial.HasProperty(FillColorId)) return baseMaterial;

        if (_material == null)
        {
            _material = new Material(baseMaterial) { hideFlags = HideFlags.HideAndDontSave };
        }
        else if (_material.shader != baseMaterial.shader)
        {
            _material.shader = baseMaterial.shader;
        }

        _material.CopyPropertiesFromMaterial(baseMaterial);
        _material.SetColor(FillColorId, _fillColor);
        _material.SetColor(GlowColorId, _glowColor);
        _material.SetFloat(FlowSpeedId, _flowSpeed);
        _material.SetFloat(FlowStrengthId, _flowStrength);
        _material.SetFloat(PulseId, _pulse);
        return _material;
    }

#if UNITY_EDITOR
    // Inspector에서 바꾼 값이 바로 보이도록 한다.
    private void OnValidate()
    {
        if (Graphic != null) Graphic.SetMaterialDirty();
    }
#endif
}
