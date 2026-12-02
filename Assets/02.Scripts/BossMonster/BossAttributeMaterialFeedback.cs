using UnityEngine;

/// <summary>
/// 보스 속성(Light / Dark)에 맞춰 메시 색을 바꾼다. BossStatus의 속성 변경 이벤트를 받아 동작한다.
/// 머티리얼을 갈아 끼우지 않고, BossAttributeVisualSO의 속성 머티리얼에서 Base / Emission Color를 읽어 RendererColorTween으로 트위닝한다.
/// RendererColorTween은 Light / Dark 머티리얼이 들어 있는 슬롯을 가리켜야 한다.
/// 시작 속성은 이벤트 없이 정해지므로 Start에서 현재 속성 색을 트윈 없이 바로 적용한다.
/// </summary>
public class BossAttributeMaterialFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossStatus _status;
    [Tooltip("보스 메시의 속성 머티리얼 슬롯 색을 트위닝하는 컴포넌트")]
    [SerializeField] private RendererColorTween _colorTween;
    [SerializeField] private BossAttributeVisualSO _attributeVisual;

    private void Awake()
    {
        if (_status == null)
        {
            _status = GetComponentInParent<BossStatus>();
        }

        if (_status == null || _colorTween == null || _attributeVisual == null)
        {
            Debug.LogError($"[{nameof(BossAttributeMaterialFeedback)}] BossStatus, Color Tween, Attribute Visual 중 할당되지 않은 것이 있습니다.", this);
            enabled = false;
            return;
        }

        Material slotMaterial = _colorTween.TargetMaterial;
        if (slotMaterial != _attributeVisual.LightMaterial && slotMaterial != _attributeVisual.DarkMaterial)
        {
            Debug.LogWarning($"[{nameof(BossAttributeMaterialFeedback)}] Color Tween이 가리키는 {_colorTween.MaterialIndex}번 슬롯에 Light / Dark 머티리얼이 없습니다. 다른 부위 색이 바뀔 수 있습니다.", this);
        }
    }

    private void OnEnable()
    {
        if (_status == null) return;

        _status.OnAttributeChanged += TweenToAttribute;
    }

    private void OnDisable()
    {
        if (_status == null) return;

        _status.OnAttributeChanged -= TweenToAttribute;
    }

    // BossController.Awake에서 BossStatus 초기화가 끝난 뒤에 시작 속성을 읽는다
    private void Start()
    {
        if (!_attributeVisual.TryGetMeshColors(_status.CurrentAttribute, out Color baseColor, out Color emissionColor)) return;

        _colorTween.SetColors(baseColor, emissionColor);
    }

    private void TweenToAttribute(DamageType attribute)
    {
        if (!_attributeVisual.TryGetMeshColors(attribute, out Color baseColor, out Color emissionColor)) return;

        _colorTween.TweenTo(baseColor, emissionColor);
    }
}
