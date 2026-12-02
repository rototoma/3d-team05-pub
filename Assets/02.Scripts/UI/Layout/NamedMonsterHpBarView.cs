using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// 보스 체력바.
// 피해: Fill은 바로 줄고, DamageTrail이 잠시 머문 뒤 따라 줄어든다.
// 회복: HealTrail이 바로 늘어난 체력까지 표시되고, Fill이 잠시 뒤 따라 차오른다.
// 그리기 순서는 Back → DamageTrail → HealTrail → Fill → Frame 이다.
public class NamedMonsterHpBarView : MonoBehaviour
{
    [SerializeField] private Image _fill;

    [Header("Damage Trail")]
    [FormerlySerializedAs("_trail")]
    [SerializeField] private Image _damageTrail;
    [FormerlySerializedAs("_trailDelay")]
    [SerializeField] private float _damageTrailDelay = 0.4f; // 피격 후 잔상이 머무는 시간
    [FormerlySerializedAs("_trailSpeed")]
    [SerializeField] private float _damageTrailSpeed = 1.5f; // 잔상이 줄어드는 속도

    [Header("Heal Trail")]
    [SerializeField] private Image _healTrail;
    [SerializeField] private float _healFillDelay = 0.2f; // 회복 후 Fill이 차오르기 시작할 때까지의 시간
    [SerializeField] private float _healFillSpeed = 1f;   // Fill이 차오르는 속도

    private float _targetValue = 1f;  // 실제 체력 비율. HealTrail이 항상 이 값을 표시한다
    private float _fillValue = 1f;
    private float _damageTrailValue = 1f;
    private float _damageDelayElapsed = 0f;
    private float _healDelayElapsed = 0f;

    // 체력 비율(0~1)을 반영한다. 줄면 DamageTrail이, 늘면 HealTrail이 연출된다.
    public void SetRatio(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);

        if (ratio < _targetValue)
        {
            // 직전까지 보이던 체력 끝(회복 중이었다면 HealTrail 끝)에서 잔상을 시작한다
            SetDamageTrail(Mathf.Max(_damageTrailValue, _targetValue));
            _damageDelayElapsed = 0f;
            SetFill(Mathf.Min(_fillValue, ratio));
        }
        else if (ratio > _targetValue)
        {
            _healDelayElapsed = 0f;
        }

        SetTarget(ratio);
    }

    // 연출 없이 즉시 맞춘다. 보스 등록·교체 시 사용
    public void Snap(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);

        SetTarget(ratio);
        SetFill(ratio);
        SetDamageTrail(ratio);
        _damageDelayElapsed = 0f;
        _healDelayElapsed = 0f;
    }

    private void Update()
    {
        UpdateHealFill();
        UpdateDamageTrail();
    }

    private void UpdateHealFill()
    {
        if (_fillValue >= _targetValue) return;

        _healDelayElapsed += Time.deltaTime;

        if (_healDelayElapsed >= _healFillDelay)
        {
            SetFill(Mathf.MoveTowards(_fillValue, _targetValue, _healFillSpeed * Time.deltaTime));
        }
    }

    private void UpdateDamageTrail()
    {
        if (_damageTrailValue <= _targetValue) return;

        _damageDelayElapsed += Time.deltaTime;

        if (_damageDelayElapsed >= _damageTrailDelay)
        {
            SetDamageTrail(Mathf.MoveTowards(_damageTrailValue, _targetValue, _damageTrailSpeed * Time.deltaTime));
        }
    }

    private void SetTarget(float ratio)
    {
        _targetValue = ratio;

        if (_healTrail != null)
        {
            _healTrail.fillAmount = _targetValue;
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

    private void SetDamageTrail(float ratio)
    {
        _damageTrailValue = ratio;

        if (_damageTrail != null)
        {
            _damageTrail.fillAmount = _damageTrailValue;
        }
    }
}
