using UnityEngine;

/// <summary>
/// 증강 "그림자 잔상"의 모습. 플레이어의 돌진 자세를 본뜬 메시에 단색 머티리얼을 입힌 프리팹(ShadowAfterimage.prefab)에 붙인다.
/// 프리팹 루트의 원점은 플레이어 루트와 같은 발밑이고, +Z가 플레이어 정면이다.
/// DarkStrongAttack이 돌진 출발 위치에 만들어 경로를 따라 옮기고, 끝나면 FadeOutAndDestroy로 없앤다.
/// </summary>
public class ShadowAfterimage : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Tooltip("사라질 때 알파를 줄일 렌더러. 비우면 자식에서 모두 찾는다")]
    [SerializeField] private Renderer[] _renderers;

    private MaterialPropertyBlock _block;
    private float _fadeTime;
    private float _fadeElapsed;
    private bool _isFading;

    private void Awake()
    {
        if (_renderers == null || _renderers.Length == 0)
        {
            _renderers = GetComponentsInChildren<Renderer>();
        }
    }

    /// <summary>fadeTime초 동안 투명해진 뒤 스스로 사라진다. 0 이하면 바로 사라진다.</summary>
    public void FadeOutAndDestroy(float fadeTime)
    {
        if (fadeTime <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        _block ??= new MaterialPropertyBlock();
        _fadeTime = fadeTime;
        _fadeElapsed = 0f;
        _isFading = true;
    }

    private void Update()
    {
        if (!_isFading)
        {
            return;
        }

        _fadeElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_fadeElapsed / _fadeTime);
        ApplyAlpha(1f - t);
        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }

    // 머티리얼에 정해 둔 색은 그대로 두고 알파만 줄인다.
    private void ApplyAlpha(float alpha)
    {
        foreach (Renderer renderer in _renderers)
        {
            if (renderer == null || renderer.sharedMaterial == null)
            {
                continue;
            }

            Color color = renderer.sharedMaterial.GetColor(BaseColorId);
            color.a *= alpha;
            renderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(_block);
        }
    }
}
