using UnityEngine;
using UnityEngine.Rendering;

namespace Team05.StageMap.Editor
{
    public enum StageStyleRole { Ground, Environment, Character, Interactable, Foliage, Vfx }

    [CreateAssetMenu(menuName = "Team05/Stage Map/Style Preset", fileName = "StylePreset")]
    public sealed class StageStylePreset : ScriptableObject
    {
        [SerializeField] private StageStyleRole _role = StageStyleRole.Environment;
        [SerializeField, HideInInspector] private int _colorPolicyVersion;
        [SerializeField, Range(0, 1)] private float _shadowBrightness = 0.55f;
        [SerializeField, Range(0, 2)] private float _lightBrightness = 1f;
        [SerializeField, Range(-1, 1)] private float _shadeThreshold = 0.18f;
        [SerializeField, Range(0.01f, 0.5f)] private float _shadeSoftness = 0.09f;
        [SerializeField, Range(0, 1)] private float _midtone = 0.52f;
        [SerializeField, Range(0, 1)] private float _ambientStrength = 0.32f;
        [SerializeField, Range(0, 3)] private float _rimStrength = 0.065f;
        [SerializeField, Range(1, 10)] private float _rimPower = 5f;
        [SerializeField, Range(0, 2)] private float _emissionBoost;
        [SerializeField] private bool _preserveSourceEmission = true;
        [SerializeField, ColorUsage(false, false)] private Color _vfxTint = Color.white;
        [SerializeField, Range(0, 3)] private float _vfxBrightness = 1.25f;
        [SerializeField, Range(0, 2)] private float _vfxSaturation = 0.9f;
        [SerializeField, Range(0, 1), Tooltip("0: 원본 표현, 1: 선명한 단계 명암과 윤곽")] private float _vfxStyleStrength = 1f;
        [SerializeField, Range(2, 6)] private int _vfxBands = 3;
        [SerializeField, Range(0.01f, 0.6f)] private float _vfxEdgeThreshold = 0.16f;
        [SerializeField, Range(0.005f, 0.15f)] private float _vfxEdgeSoftness = 0.025f;
        [SerializeField, Range(0, 0.5f)] private float _vfxGlow = 0.08f;
        [SerializeField, Range(0.01f, 0.1f), Tooltip("LightOrb 외곽 링 두께")] private float _vfxRingWidth = 0.035f;
        [SerializeField, Range(0, 0.4f), Tooltip("LightOrb 핵·링의 맥동 강도")] private float _vfxPulse = 0.16f;

        public bool PreserveCharacterColors => _role == StageStyleRole.Character;
        public bool IsVfx => _role == StageStyleRole.Vfx;
        public int ColorPolicyVersion => _colorPolicyVersion;

        public static string FindVfxColorProperty(Material material)
        {
            if (material == null || material.shader == null) return null;
            var shader = material.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                if (shader.GetPropertyType(i) == ShaderPropertyType.Color
                    && (shader.GetPropertyFlags(i) & ShaderPropertyFlags.MainColor) != 0)
                {
                    return shader.GetPropertyName(i);
                }
            }
            foreach (string property in new[] { "_TintColor", "_BaseColor", "_Color" })
            {
                int index = shader.FindPropertyIndex(property);
                if (index >= 0 && shader.GetPropertyType(index) == ShaderPropertyType.Color) return property;
            }
            return null;
        }

        public void ApplyToVfx(Material material)
        {
            material.SetColor("_VfxStyleTint", _vfxTint);
            material.SetFloat("_VfxStyleBrightness", _vfxBrightness);
            material.SetFloat("_VfxStyleSaturation", _vfxSaturation);
            material.SetFloat("_VfxStyleStrength", _vfxStyleStrength);
            material.SetFloat("_VfxBands", _vfxBands);
            material.SetFloat("_VfxEdgeThreshold", _vfxEdgeThreshold);
            material.SetFloat("_VfxEdgeSoftness", _vfxEdgeSoftness);
            material.SetFloat("_VfxGlow", _vfxGlow);
            material.SetFloat("_VfxRingWidth", _vfxRingWidth);
            material.SetFloat("_VfxPulse", _vfxPulse);
        }

        public void ApplyTo(Material material)
        {
            // Identity color operations. Only brightness/shape are styled by this preset.
            material.SetColor("_StyleTint", Color.white);
            material.SetFloat("_StyleSaturation", 1);
            material.SetFloat("_TextureWeight", 1);
            material.SetColor("_ShadowColor", new Color(_shadowBrightness, _shadowBrightness, _shadowBrightness));
            material.SetColor("_LightColor", new Color(_lightBrightness, _lightBrightness, _lightBrightness));
            material.SetFloat("_ShadeThreshold", _shadeThreshold);
            material.SetFloat("_ShadeSoftness", _shadeSoftness);
            material.SetFloat("_Midtone", _midtone);
            material.SetFloat("_AmbientStrength", _ambientStrength);
            material.SetColor("_RimColor", Color.white);
            material.SetFloat("_RimStrength", _rimStrength);
            material.SetFloat("_RimPower", _rimPower);
            var sourceEmission = _preserveSourceEmission || PreserveCharacterColors ? material.GetColor("_EmissionColor") : Color.black;
            var boost = PreserveCharacterColors ? Color.black : material.GetColor("_BaseColor").linear * _emissionBoost;
            material.SetColor("_EmissionColor", sourceEmission + boost);
        }

        public void ConfigureDefault(int index)
        {
            _role = (StageStyleRole)index;
            _colorPolicyVersion = 2;
            if (index == 0) // Ground
            {
                _rimStrength = 0;
                _shadeThreshold = 0.38f;
                _shadeSoftness = 0.16f;
            }
            else if (index == 2) // Character
            {
                _rimStrength = 0.2f;
                _rimPower = 3.5f;
            }
            else if (index == 3) // Interactable
            {
                _rimStrength = 0.35f;
                _emissionBoost = 0.25f;
            }
            else if (index == 4) // Static/cutout foliage; animated shaders are reviewed separately.
            {
                _shadeSoftness = 0.14f;
                _rimStrength = 0.04f;
            }
        }

        public void UpgradeColorPolicy(int roleIndex)
        {
            // Existing generated materials have baked parameters and are intentionally not edited.
            _role = (StageStyleRole)roleIndex;
            _shadowBrightness = 0.55f;
            _lightBrightness = 1;
            _emissionBoost = roleIndex == 3 ? 0.25f : 0;
            if (roleIndex == 2) _rimStrength = 0.2f;
            if (roleIndex == 3) _rimStrength = 0.35f;
            _colorPolicyVersion = 2;
        }
    }
}
