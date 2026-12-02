using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 액션바 전체의 빛/어둠 모드 전환 연출. UI_ActionBar와 같은 오브젝트에 붙이고, 모드가 바뀐 순간 UI_ActionBar가 부른다.
// - ModeSwitch 아이콘이 한 바퀴 돌며 튕긴다.
// - 액션바 가운데에서 모드 색의 고리와 빛이 퍼진다.
// 화면 가장자리(비네팅) 연출은 플레이어 쪽에서 맡는다.
// 슬롯마다의 아이콘 뒤집기와 색 바꾸기는 UI_SkillSlotFX가 맡는다.
public class UI_ActionBarFX : MonoBehaviour
{
    [Header("모드 색")]
    [SerializeField] private Color _lightColor = new Color(1f, 0.8f, 0.42f, 1f);
    [SerializeField] private Color _darkColor = new Color(0.6f, 0.36f, 1f, 1f);

    [Header("ModeSwitch 아이콘")]
    [SerializeField] private RectTransform _modeIcon;
    [SerializeField] private float _modeIconSpinDuration = 0.55f;

    [Header("퍼지는 빛")]
    [SerializeField] private Image _burstRing;
    [SerializeField] private Image _burstGlow;
    [SerializeField] private float _burstDuration = 0.6f;
    [SerializeField] private float _burstScale = 1.8f;
    [SerializeField, Range(0f, 1f)] private float _burstRingAlpha = 0.9f;
    [SerializeField, Range(0f, 1f)] private float _burstGlowAlpha = 0.55f;

    private Sequence _sequence;

    private void Awake()
    {
        UI_FXUtil.SetAlpha(_burstRing, 0f);
        UI_FXUtil.SetAlpha(_burstGlow, 0f);
    }

    public Color GetModeColor(bool isLight) => isLight ? _lightColor : _darkColor;

    /// 모드가 바뀐 순간. animate가 false면 색만 바로 맞춘다(시작할 때).
    public void PlayModeSwitch(bool isLight, bool animate)
    {
        Color color = GetModeColor(isLight);

        _sequence?.Kill(true);

        if (!animate) return;

        _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        if (_modeIcon != null)
        {
            _modeIcon.localRotation = Quaternion.identity;
            _modeIcon.localScale = Vector3.one;
            float spin = isLight ? -360f : 360f;
            _sequence.Insert(0f, _modeIcon.DOLocalRotate(new Vector3(0f, 0f, spin), _modeIconSpinDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.OutCubic));
            _sequence.Insert(0f, _modeIcon.DOPunchScale(Vector3.one * 0.3f, _modeIconSpinDuration, 6, 0.6f));
            _sequence.InsertCallback(_modeIconSpinDuration, () => _modeIcon.localRotation = Quaternion.identity);
        }

        InsertBurst(_burstRing, color, _burstRingAlpha, 0.35f, _burstScale);
        InsertBurst(_burstGlow, color, _burstGlowAlpha, 0.6f, _burstScale * 0.7f);
    }

    private void InsertBurst(Image image, Color color, float alpha, float fromScale, float toScale)
    {
        if (image == null) return;

        RectTransform rect = image.rectTransform;
        rect.localScale = Vector3.one * fromScale;
        image.color = UI_FXUtil.WithAlpha(color, alpha);
        _sequence.Insert(0f, rect.DOScale(toScale, _burstDuration).SetEase(Ease.OutCubic));
        _sequence.Insert(0f, image.DOFade(0f, _burstDuration).SetEase(Ease.InQuad));
    }
}
