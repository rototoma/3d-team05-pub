using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 쿨타임 동안 남은 시간 비율만큼 아이콘을 어둡게 덮고(CooldownOverlay) 남은 초를 보여 준다(CooldownSeconds). 끝나면 둘 다 숨긴다.
// 충전식 스킬은 UI_ChargeSkillSlot을 쓴다. 준비 완료·사용 등 연출은 UI_SkillSlotFX가 맡는다.
public class UI_SkillSlot : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private Image _cooldownOverlay;            // Filled 이미지
    [SerializeField] private TextMeshProUGUI _cooldownSeconds;
    [SerializeField] private UI_SkillSlotFX _fx;                // 연출. 비우면 같은 오브젝트에서 찾는다

    public UI_SkillSlotFX FX => _fx;

    // StartCooldown으로 시작한 쿨타임만 여기서 직접 줄인다. ShowCooldown으로 받은 값은 보내는 쪽이 매 프레임 갱신한다.
    private bool _isSelfTicking;
    private float _duration;
    private float _remaining;

    public bool IsCoolingDown => _remaining > 0f;

    protected virtual void Awake()
    {
        if (_fx == null) _fx = GetComponent<UI_SkillSlotFX>();
        HideCooldown();
    }

    private void Update()
    {
        if (!_isSelfTicking) return;

        // 스킬 쿨타임(PlayerManager)과 같이 게임 시간 기준으로 줄인다. 일시정지 중에는 멈춘다.
        _remaining -= Time.deltaTime;
        if (_remaining <= 0f)
        {
            HideCooldown();
            return;
        }

        RefreshCooldown();
    }

    public void SetIcon(Sprite icon)
    {
        if (_icon != null && icon != null) _icon.sprite = icon;
    }

    /// 쿨타임 표시를 duration초부터 시작하고 이 슬롯이 직접 줄여 간다. 이미 돌고 있으면 새 값으로 다시 시작한다.
    public void StartCooldown(float duration)
    {
        ShowCooldown(duration, duration);
        _isSelfTicking = IsCoolingDown;
    }

    /// 밖에서 계산한 쿨타임을 그대로 표시한다. remaining이 0 이하면 숨긴다.
    public void ShowCooldown(float remaining, float duration)
    {
        _isSelfTicking = false;

        if (remaining <= 0f || duration <= 0f)
        {
            HideCooldown();
            return;
        }

        _remaining = remaining;
        _duration = duration;

        if (_cooldownOverlay != null) _cooldownOverlay.enabled = true;
        if (_cooldownSeconds != null) _cooldownSeconds.enabled = true;

        RefreshCooldown();
    }

    public void HideCooldown()
    {
        _isSelfTicking = false;
        _remaining = 0f;
        if (_cooldownOverlay != null) _cooldownOverlay.enabled = false;
        if (_cooldownSeconds != null) _cooldownSeconds.enabled = false;
    }

    private void RefreshCooldown()
    {
        if (_cooldownOverlay != null) _cooldownOverlay.fillAmount = _remaining / _duration;
        if (_cooldownSeconds != null) _cooldownSeconds.text = _remaining.ToString("0.0");
    }
}
