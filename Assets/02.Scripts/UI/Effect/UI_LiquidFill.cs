using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Sprites;
using UnityEngine.UI;

// 체력 구슬 속 액체. SG_UI_LiquidOrb 머티리얼을 쓰는 Filled(세로) Image에 붙인다.
// 셰이더가 비스듬히 보이는 평평한 타원 수면, 액체 속 결, 둥근 입체감, 유리 반사광을 그린다.
// - Filled Image는 채움 높이에서 메시를 직선으로 잘라 버려 타원 수면을 그릴 자리가 없다.
//   그래서 메시는 이미지 전체 사각형으로 되돌리고, 채움 비율(fillAmount)은 셰이더의 _Fill로 넘겨 셰이더가 수면을 그린다.
// - Slider가 fillAmount를 바꾸는 방식은 그대로라 UI_PlayerStatus 등 기존 코드는 손대지 않는다.
// 피격·저체력 연출은 같은 오브젝트의 UI_HealthOrbFX가 맡는다.
// 셰이더는 스프라이트 UV가 0~1이라고 가정한다(아틀라스에 묶지 않은 단독 스프라이트).
[RequireComponent(typeof(Image))]
public class UI_LiquidFill : BaseMeshEffect, IMaterialModifier
{
    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int EmptyFromId = Shader.PropertyToID("_EmptyFrom");
    private static readonly int DrawOverlayId = Shader.PropertyToID("_DrawOverlay");

    [Tooltip("유리 반사광과 빈 곳의 연출(피격·저체력)을 이 액체가 그릴지. 겹쳐 그리는 액체(체력 트레일)는 꺼서 두 번 그려지지 않게 한다")]
    [FormerlySerializedAs("_drawGlass")]
    [SerializeField] private bool _drawOverlay = true;

    private Image _image;
    private Material _material;
    private float _lastFill = -1f;

    private Image Image
    {
        get
        {
            if (_image == null) _image = GetComponent<Image>();
            return _image;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _lastFill = Image.fillAmount;
        Image.SetMaterialDirty();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (_image != null) _image.SetMaterialDirty();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (_material != null) DestroyImmediate(_material);
    }

    // Slider가 fillAmount를 바꾸면 메시만 다시 만들어지므로, 셰이더의 _Fill도 갱신하도록 머티리얼을 다시 만든다.
    private void LateUpdate()
    {
        float fill = Image.fillAmount;
        if (Mathf.Approximately(fill, _lastFill)) return;

        _lastFill = fill;
        Image.SetMaterialDirty();
    }

    // Filled Image가 잘라 낸 메시 대신 이미지 전체를 덮는 사각형 하나를 그린다.
    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;

        Image image = Image;
        Rect rect = image.GetPixelAdjustedRect();
        Sprite sprite = image.overrideSprite;
        Vector4 uv = sprite != null ? DataUtility.GetOuterUV(sprite) : new Vector4(0f, 0f, 1f, 1f);
        Color32 color = image.color;

        vh.Clear();
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), color, new Vector2(uv.x, uv.y));
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), color, new Vector2(uv.x, uv.w));
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), color, new Vector2(uv.z, uv.w));
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), color, new Vector2(uv.z, uv.y));
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }

    // 이 Image만의 머티리얼 사본에 채움 비율을 넣는다. (Mask의 스텐실 설정은 baseMaterial에서 그대로 복사된다)
    public Material GetModifiedMaterial(Material baseMaterial)
    {
        if (!IsActive() || baseMaterial == null || !baseMaterial.HasProperty(FillId)) return baseMaterial;

        if (_material == null)
        {
            _material = new Material(baseMaterial) { hideFlags = HideFlags.HideAndDontSave };
        }
        else if (_material.shader != baseMaterial.shader)
        {
            _material.shader = baseMaterial.shader;
        }

        _material.CopyPropertiesFromMaterial(baseMaterial);
        float fill = Image.fillAmount;
        _material.SetFloat(FillId, fill);
        // 빈 곳 연출이 시작되는 높이. UI_HealthOrbFX가 깎인 범위까지 올려 다시 쓴다.
        _material.SetFloat(EmptyFromId, fill);
        _material.SetFloat(DrawOverlayId, _drawOverlay ? 1f : 0f);
        return _material;
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        if (_image != null) _image.SetMaterialDirty();
    }
#endif
}
