using UnityEngine;

/// <summary>
/// 자식 파티클 시스템 전체의 Start Color를 색 하나로 맞춘다. 포탈처럼 여러 파티클로 된 이펙트의 색을 한 곳에서 바꿀 때 쓴다.
/// Start Color는 정점 색으로 셰이더에 넘어가므로, 머티리얼은 정점 색을 곱하는 셰이더(URP Particles/Unlit 등)를 써야 색이 바뀐다.
/// 머티리얼의 Base Color는 흰색 계열로 두고 밝기(HDR 세기)만 맡긴다. 색조는 이 컴포넌트가 맡는다.
/// 색을 바꿔도 이미 나와 있는 파티클은 그대로이고, 새로 나오는 파티클부터 바뀐다.
/// </summary>
public class PortalColorSetter : MonoBehaviour
{
    [Tooltip("자식 파티클 전체에 적용할 Start Color")]
    [SerializeField] private Color _color = Color.white;

    [Tooltip("색을 바꾸지 않을 파티클 시스템")]
    [SerializeField] private ParticleSystem[] _excluded;

    public Color Color => _color;

    private void Awake()
    {
        Apply();
    }

    public void SetColor(Color color)
    {
        _color = color;
        Apply();
    }

    private void Apply()
    {
        ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem system in systems)
        {
            if (IsExcluded(system))
            {
                continue;
            }

            ParticleSystem.MainModule main = system.main;
            main.startColor = _color;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(system);
            }
#endif
        }
    }

    private bool IsExcluded(ParticleSystem system)
    {
        if (_excluded == null) return false;

        foreach (ParticleSystem excluded in _excluded)
        {
            if (excluded == system) return true;
        }

        return false;
    }

#if UNITY_EDITOR
    // 인스펙터에서 색을 바꾸면 바로 자식 파티클에 반영해 에디터에서 미리 볼 수 있게 한다.
    private void OnValidate()
    {
        Apply();
    }
#endif
}
