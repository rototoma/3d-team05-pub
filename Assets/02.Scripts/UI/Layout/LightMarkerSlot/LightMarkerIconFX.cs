using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 수정 아이콘. 켜지면 튀고, 꺼지면 작아지며 사라졌다가 빈 칸으로 돌아오고, 터지면 잠시 뒤 빈 칸이 다시 나타난다.
public class LightMarkerIconFX : LightMarkerFX
{
    [Header("구성")]
    [SerializeField] private Image _icon;
    [SerializeField] private Sprite _offSprite;
    [SerializeField] private Sprite _onSprite;
    [SerializeField] private Color _onColor = Color.white;
    [SerializeField] private Color _offColor = Color.white;

    [Header("켜짐")]
    [SerializeField] private float _onPunch = 0.35f;
    [SerializeField] private float _onDuration = 0.35f;

    [Header("꺼짐")]
    [SerializeField] private float _offScale = 0.6f;
    [SerializeField] private float _offDuration = 0.25f;
    [SerializeField] private float _emptyFadeInDuration = 0.15f;

    [Header("폭발")]
    [Tooltip("조각이 날아간 뒤 빈 칸이 다시 나타나기까지(초)")]
    [SerializeField] private float _emptyReturnDelay = 0.15f;

    private Tween _tween;

    #region Properties
    public Image Icon => _icon;
    public Sprite OnSprite => _onSprite;
    #endregion

    public override void PlayOn()
    {
        Kill();
        if (_icon == null) return;

        _icon.sprite = _onSprite;
        _icon.color = _onColor;
        UI_FXUtil.SetAlpha(_icon, 1f);
        _tween = Prepare(_icon.rectTransform.DOPunchScale(Vector3.one * _onPunch, _onDuration, 6, 0.6f));
    }

    public override void PlayOff()
    {
        Kill();
        if (_icon == null) return;

        _tween = Prepare(DOTween.Sequence()
            .Append(_icon.rectTransform.DOScale(_offScale, _offDuration).SetEase(Ease.InBack))
            .Join(_icon.DOFade(0f, _offDuration))
            .AppendCallback(ShowEmptyIcon)
            .Append(_icon.DOFade(1f, _emptyFadeInDuration)));
    }

    public override void PlayBurst()
    {
        Kill();
        if (_icon == null) return;

        ShowEmptyIcon();
        _tween = Prepare(_icon.DOFade(1f, _emptyFadeInDuration).SetDelay(_emptyReturnDelay));
    }

    public override void Snap(bool on)
    {
        Kill();
        if (_icon == null) return;

        _icon.sprite = on ? _onSprite : _offSprite;
        _icon.color = on ? _onColor : _offColor;
        UI_FXUtil.SetAlpha(_icon, 1f);
    }

    public override void Kill()
    {
        _tween?.Kill();
        _tween = null;

        if (_icon != null) _icon.rectTransform.localScale = Vector3.one;
    }

    // 사라진 아이콘을 빈 칸 스프라이트로 바꾸고 원래 크기로 돌린다. 알파는 0에서 다시 올린다.
    private void ShowEmptyIcon()
    {
        if (_icon == null) return;

        _icon.sprite = _offSprite;
        _icon.color = _offColor;
        _icon.rectTransform.localScale = Vector3.one;
        UI_FXUtil.SetAlpha(_icon, 0f);
    }
}
