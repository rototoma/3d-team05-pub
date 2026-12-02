using UnityEngine;
using UnityEngine.UI;

// 보스 그로기 게이지 바.
// 게이지가 늘면 Trail이 바로 목표치까지 표시되고, Fill이 잠시 뒤 따라 차오른다.
// 게이지가 줄면(그로기가 끝나 0으로 리셋되는 경우 등) Fill과 Trail을 즉시 맞춘다.
// 그리기 순서는 Back → Trail → Fill → Frame 이다.
public class NamedMonsterGroggyBarView : MonoBehaviour
{
    [SerializeField] private Image _fill;
    [SerializeField] private Image _trail;
    [SerializeField] private float _fillDelay = 0.2f; // 게이지 증가 후 Fill이 차오르기 시작할 때까지의 시간
    [SerializeField] private float _fillSpeed = 1f;   // Fill이 차오르는 속도

    private float _targetValue = 0f;  // 실제 게이지 비율. Trail이 항상 이 값을 표시한다
    private float _fillValue = 0f;
    private float _delayElapsed = 0f;

    // 게이지 비율(0~1)을 반영한다.
    public void SetRatio(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);

        if (ratio > _targetValue)
        {
            _delayElapsed = 0f;
            SetTarget(ratio);
            return;
        }

        Snap(ratio);
    }

    // 연출 없이 즉시 맞춘다.
    public void Snap(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);

        SetTarget(ratio);
        SetFill(ratio);
        _delayElapsed = 0f;
    }

    private void Update()
    {
        if (_fillValue >= _targetValue) return;

        _delayElapsed += Time.deltaTime;

        if (_delayElapsed >= _fillDelay)
        {
            SetFill(Mathf.MoveTowards(_fillValue, _targetValue, _fillSpeed * Time.deltaTime));
        }
    }

    private void SetTarget(float ratio)
    {
        _targetValue = ratio;

        if (_trail != null)
        {
            _trail.fillAmount = _targetValue;
        }
    }

    private void SetFill(float ratio)
    {
        _fillValue = ratio;

        if (_fill != null)
        {
            _fill.fillAmount = _fillValue;
        }
    }
}
