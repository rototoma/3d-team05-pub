using UnityEngine;

/// <summary>
/// 보스 속성(Light / Dark)별 시각 데이터. 메시 색과, 그 머티리얼의 Base Color에서 뽑는 이펙트 색의 단일 출처다.
/// BossAttributeMaterialFeedback(메시 색 트위닝)과 BossPhaseFeedback(이펙트 색조)이 함께 참조한다.
/// </summary>
[CreateAssetMenu(fileName = "BossAttributeVisualSO", menuName = "Scriptable Objects/Boss/BossAttributeVisualSO")]
public class BossAttributeVisualSO : ScriptableObject
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");         // URP Lit의 Base Map 색
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor"); // URP Lit의 Emission 색(HDR)

    [Tooltip("Light 속성일 때 보스 메시에 쓰는 머티리얼")]
    [SerializeField] private Material _lightMaterial;
    [Tooltip("Dark 속성일 때 보스 메시에 쓰는 머티리얼")]
    [SerializeField] private Material _darkMaterial;

    #region Properties
    public Material LightMaterial => _lightMaterial;
    public Material DarkMaterial => _darkMaterial;
    #endregion

    /// <summary>
    /// 속성에 해당하는 머티리얼. None이거나 비어 있으면 null
    /// </summary>
    public Material GetMaterial(DamageType attribute)
    {
        switch (attribute)
        {
            case DamageType.Light: return _lightMaterial;
            case DamageType.Dark: return _darkMaterial;
            default: return null;
        }
    }

    /// <summary>
    /// 속성 머티리얼의 Base Color를 이펙트 색으로 돌려준다.
    /// </summary>
    /// <returns>머티리얼이 없거나 _BaseColor 프로퍼티가 없으면 false</returns>
    public bool TryGetEffectColor(DamageType attribute, out Color color)
    {
        Material material = GetMaterial(attribute);
        if (material == null || !material.HasProperty(BaseColorId))
        {
            color = Color.white;
            return false;
        }

        color = material.GetColor(BaseColorId);
        return true;
    }

    /// <summary>
    /// 속성 머티리얼의 Base Color와 Emission Color를 메시 색으로 돌려준다. Emission 프로퍼티가 없으면 검정을 돌려준다.
    /// </summary>
    /// <returns>머티리얼이 없거나 _BaseColor 프로퍼티가 없으면 false</returns>
    public bool TryGetMeshColors(DamageType attribute, out Color baseColor, out Color emissionColor)
    {
        emissionColor = Color.black;
        if (!TryGetEffectColor(attribute, out baseColor)) return false;

        Material material = GetMaterial(attribute);
        if (material.HasProperty(EmissionColorId))
        {
            emissionColor = material.GetColor(EmissionColorId);
        }

        return true;
    }
}
