using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 보스 HUD 뒤에 깔리는 그림자 실루엣 배경.
// UI/BossHUDShadow 셰이더로 그리고, 보스 속성에 맞춰 별빛(빛)·어둠 기운(어둠) 가중치를 크로스페이드한다.
// 인스턴스마다 다른 값(Rect 크기 px, 빛·어둠 가중치)은 머티리얼이 아니라 버텍스 UV1에 실어 보낸다.
// 그래서 Image는 공유 머티리얼 에셋을 그대로 그리고, 색·형태 설정은 머티리얼 Inspector에서 바로 고칠 수 있다.
// Rect 크기가 바뀌면 uGUI가 메시를 다시 만들므로 편집 화면에서도 실제 크기로 그려진다.
[RequireComponent(typeof(RectTransform))]
public class NamedMonsterHUDShadowView : BaseMeshEffect
{
    [SerializeField] private float _transitionDuration = 0.5f; // 속성이 바뀔 때 효과가 넘어가는 시간(초)

    private float _lightWeight = 0f;
    private float _darkWeight = 0f;
    private float _targetLightWeight = 0f;
    private float _targetDarkWeight = 0f;

    private readonly List<UIVertex> _vertices = new List<UIVertex>();

    protected override void OnEnable()
    {
        base.OnEnable();
        EnsureShaderChannel();
    }

    // 버텍스마다 UV1 = (Rect 너비 px, Rect 높이 px, 빛 가중치, 어둠 가중치)를 넣는다.
    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;

        Vector2 size = ((RectTransform)transform).rect.size;
        Vector4 data = new Vector4(size.x, size.y, _lightWeight, _darkWeight);

        _vertices.Clear();
        vh.GetUIVertexStream(_vertices);
        for (int i = 0; i < _vertices.Count; i++)
        {
            UIVertex vertex = _vertices[i];
            vertex.uv1 = data;
            _vertices[i] = vertex;
        }

        vh.Clear();
        vh.AddUIVertexTriangleStream(_vertices);
    }

    // 보스 속성을 반영한다. 이전 속성의 효과는 서서히 사라지고 새 속성의 효과가 서서히 나타난다.
    public void SetAttribute(DamageType attribute)
    {
        GetTargetWeights(attribute, out _targetLightWeight, out _targetDarkWeight);
    }

    // 연출 없이 즉시 맞춘다.
    public void Snap(DamageType attribute)
    {
        GetTargetWeights(attribute, out _targetLightWeight, out _targetDarkWeight);
        _lightWeight = _targetLightWeight;
        _darkWeight = _targetDarkWeight;
        RefreshMesh();
    }

    private void Update()
    {
        if (Mathf.Approximately(_lightWeight, _targetLightWeight) && Mathf.Approximately(_darkWeight, _targetDarkWeight)) return;

        float step = _transitionDuration > 0f ? Time.deltaTime / _transitionDuration : 1f;
        _lightWeight = Mathf.MoveTowards(_lightWeight, _targetLightWeight, step);
        _darkWeight = Mathf.MoveTowards(_darkWeight, _targetDarkWeight, step);
        RefreshMesh();
    }

    private static void GetTargetWeights(DamageType attribute, out float lightWeight, out float darkWeight)
    {
        lightWeight = (attribute == DamageType.Light ? 1f : 0f);
        darkWeight = (attribute == DamageType.Dark ? 1f : 0f);
    }

    private void RefreshMesh()
    {
        if (graphic != null) graphic.SetVerticesDirty();
    }

    private void EnsureShaderChannel()
    {
        Canvas canvas = graphic != null ? graphic.canvas : null;
        if (canvas == null) return;

        const AdditionalCanvasShaderChannels required = AdditionalCanvasShaderChannels.TexCoord1;
        if ((canvas.additionalShaderChannels & required) == required) return;

        canvas.additionalShaderChannels |= required;
    }
}
