using UnityEngine;
using UnityEngine.UI;

// 값이 바뀐 범위를 Trail로 잠깐 보여 주는 가로 바. 채움과 Trail은 Filled(Horizontal) Image이고, Trail을 채움 뒤에 둔다.
// - 줄어들면: 채움은 바로 새 값으로 줄고, Trail이 이전 값에 남았다가 잠시 뒤 채움까지 따라 내려온다. (감소 색)
// - 늘어나면: Trail이 바로 새 값까지 차고, 채움이 잠시 뒤 Trail까지 따라 올라간다. (증가 색)
// - _wrapOnDecrease를 켜면 비율이 줄어든 것을 '끝까지 채우고 넘어간 것'(경험치의 레벨업)으로 본다.
//   채움이 끝까지 오른 뒤 0에서 다시 새 값까지 오른다.
// 증강 선택처럼 게임이 멈춘 동안에도 움직이도록 실제 시간(unscaled)을 쓴다.
public class UI_TrailBar : MonoBehaviour
{
    [SerializeField] private Image _fill;
    [SerializeField] private Image _trail;

    [Header("Trail 색")]
    [SerializeField] private Color _decreaseColor = new Color(1f, 0.86f, 0.62f, 1f);
    [SerializeField] private Color _increaseColor = new Color(0.55f, 1f, 0.6f, 1f);

    [Header("움직임")]
    [Tooltip("값이 바뀐 뒤 Trail(감소)이나 채움(증가)이 움직이기 시작할 때까지(초)")]
    [SerializeField] private float _delay = 0.4f;
    [Tooltip("초당 움직이는 양(바 전체 대비 비율)")]
    [SerializeField] private float _speed = 0.6f;
    [Tooltip("비율이 줄어들면 끝까지 채운 뒤 0부터 다시 채운다(경험치 레벨업)")]
    [SerializeField] private bool _wrapOnDecrease;

    private float _target;       // 실제 값의 비율
    private float _fillRatio;    // 화면에 보이는 채움 비율
    private float _trailRatio;   // 화면에 보이는 Trail 비율 (항상 채움 이상)
    private bool _isIncreasing;  // true면 채움이 Trail을 따라 오르고, false면 Trail이 채움을 따라 내려온다
    private bool _isWrapping;    // 끝까지 채운 뒤 0에서 _target까지 다시 채우는 중
    private bool _hasValue;
    private float _holdUntil;

    private bool IsAnimating => _isWrapping || _trailRatio - _fillRatio > 0.0001f;

    public void SetValue(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        // 처음 받은 값(씬 시작·런 상태 복원)은 연출 없이 바로 맞춘다.
        if (!_hasValue)
        {
            _hasValue = true;
            Snap(ratio);
            return;
        }

        // 넘어가는 중에 들어온 값은 끝까지 채운 뒤 0부터 오를 목표로만 쓴다.
        if (_wrapOnDecrease && ratio < _target)
        {
            StartIncrease(1f);
            _isWrapping = true;
        }
        else if (!_isWrapping && ratio < _target)
        {
            // 채움은 바로 새 값으로, Trail은 지금 보이는 가장 높은 곳(이전 값)에 남겨 둔다.
            _trailRatio = Mathf.Max(_trailRatio, _fillRatio);
            _fillRatio = ratio;
            _isIncreasing = false;
            _holdUntil = Time.unscaledTime + _delay;
        }
        else if (!_isWrapping && ratio > _target)
        {
            StartIncrease(ratio);
        }

        _target = ratio;
        Apply();
    }

    private void StartIncrease(float trailRatio)
    {
        // 이미 오르는 중이면 멈추지 않고 이어서 오른다. 계속 경험치를 주워도 채움이 멈춰 있지 않게 한다.
        if (!(_isIncreasing && IsAnimating)) _holdUntil = Time.unscaledTime + _delay;

        _trailRatio = trailRatio;
        _fillRatio = Mathf.Min(_fillRatio, trailRatio);
        _isIncreasing = true;
    }

    private void Snap(float ratio)
    {
        _target = ratio;
        _fillRatio = ratio;
        _trailRatio = ratio;
        _isWrapping = false;
        Apply();
    }

    private void Update()
    {
        if (!_hasValue || !IsAnimating || Time.unscaledTime < _holdUntil) return;

        float step = _speed * Time.unscaledDeltaTime;
        if (_isIncreasing)
        {
            _fillRatio = Mathf.MoveTowards(_fillRatio, _trailRatio, step);

            // 끝까지 채웠으면 0에서 실제 값까지 다시 오른다.
            if (_isWrapping && _fillRatio >= _trailRatio)
            {
                _isWrapping = false;
                _fillRatio = 0f;
                _trailRatio = _target;
            }
        }
        else
        {
            _trailRatio = Mathf.MoveTowards(_trailRatio, _fillRatio, step);
        }

        Apply();
    }

    private void Apply()
    {
        if (_fill != null) _fill.fillAmount = _fillRatio;
        if (_trail == null) return;

        _trail.fillAmount = _trailRatio;
        _trail.color = _isIncreasing ? _increaseColor : _decreaseColor;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _delay = Mathf.Max(0f, _delay);
        _speed = Mathf.Max(0.01f, _speed);
    }
#endif
}
