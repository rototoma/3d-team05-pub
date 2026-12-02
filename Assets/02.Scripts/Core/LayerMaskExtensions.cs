using UnityEngine;

/// <summary>
/// 오브젝트의 레이어가 LayerMask에 들어 있는지 확인하는 확장 메서드.
/// </summary>
public static class LayerMaskExtensions
{
    /// <summary>
    /// 이 오브젝트의 레이어가 mask에 들어 있는지 확인한다.
    /// </summary>
    public static bool IsInLayerMask(this GameObject gameObject, LayerMask mask)
    {
        return (mask.value & (1 << gameObject.layer)) != 0;
    }

    /// <summary>
    /// 이 Transform이 붙은 오브젝트의 레이어가 mask에 들어 있는지 확인한다.
    /// </summary>
    public static bool IsInLayerMask(this Transform transform, LayerMask mask)
    {
        return transform.gameObject.IsInLayerMask(mask);
    }
}
