using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_PlayerStatus : MonoBehaviour
{
    // 모드에 따라 스프라이트가 바뀌는 이미지 (모드 아이콘, 체력 바 테두리, 경험치 채움 등)
    [Serializable]
    private struct ModeSprite
    {
        public Image target;
        public Sprite light;
        public Sprite dark;
    }

    // 경험치 호 스프라이트는 원형(Radial360) 이미지의 135°만 차지한다. 경험치가 가득 차면 fillAmount가 이 값이 된다.
    private const float ExperienceArcSweep = 135f / 360f;

    [SerializeField] private TextMeshProUGUI _level;
    [SerializeField] private TextMeshProUGUI _healthText;
    [SerializeField] private Slider _healthBar;
    [SerializeField] private Slider _expBar;

    [Header("HUD 표시")]
    [Tooltip("화면에 보이는 경험치 호(Experience Fill). 비우면 _expBar만 갱신한다.")]
    [SerializeField] private Image _experienceArc;
    [Tooltip("화면에 보이는 레벨 배지 숫자(Level Badge). 숫자만 쓴다. 비우면 _level만 갱신한다.")]
    [SerializeField] private TMP_Text _levelBadge;

    [Header("체력 트레일")]
    [SerializeField] private Slider _healthTrail;      // 체력 바 뒤에 겹친 슬라이더. 깎인 범위를 잠깐 남겨 보여 준다.
    [SerializeField] private float _trailDelay = 0.4f; // 피해를 받은 뒤 트레일이 줄어들기 시작할 때까지(초)
    [SerializeField] private float _trailSpeed = 0.6f; // 초당 줄어드는 양(최대 체력 대비 비율)

    [Header("증감 Trail 바")]
    [Tooltip("넣으면 체력 Slider(_healthBar, _healthTrail) 대신 이 바로 체력을 그린다. 늘고 줄어든 범위를 Trail로 보여 준다.")]
    [SerializeField] private UI_TrailBar _healthTrailBar;
    [Tooltip("넣으면 경험치 Slider(_expBar) 대신 이 바로 경험치를 그린다.")]
    [SerializeField] private UI_TrailBar _expTrailBar;

    [Header("모드")]
    [Tooltip("현재 모드(빛/어둠)에 따라 스프라이트를 바꿀 이미지. 씬에는 빛 모드 스프라이트를 넣어 둔다.")]
    [SerializeField] private ModeSprite[] _modeSprites;

    private float _trailHoldUntil;

    private void Update()
    {
        if (_healthTrail == null || _healthBar == null) return;
        if (Time.unscaledTime < _trailHoldUntil) return;

        // 증강 선택처럼 게임이 멈춘 동안에도 줄어들도록 unscaled 시간을 쓴다.
        float step = _trailSpeed * _healthTrail.maxValue * Time.unscaledDeltaTime;
        _healthTrail.value = Mathf.MoveTowards(_healthTrail.value, _healthBar.value, step);
    }

    public void SetHpBar(float currentHp, float maxHp)
    {
        if (_healthTrailBar != null)
        {
            _healthTrailBar.SetValue(currentHp, maxHp);
            SetHealthText(currentHp, maxHp);
            return;
        }

        if (_healthBar == null)
        {
            Debug.LogError($"[{nameof(UI_PlayerStatus)}] {nameof(_healthBar)}가 비어있습니다.", this);
            return;
        }

        // 최대 체력이 바뀌어도 맞게 비교하도록 비율로 비교한다. (씬 초기값처럼 max가 다른 상태에서 처음 불려도 안전)
        float newRatio = maxHp > 0f ? currentHp / maxHp : 0f;
        bool isDamaged = newRatio < _healthBar.normalizedValue;

        _healthBar.maxValue = maxHp;
        _healthBar.value = currentHp;

        SetHealthText(currentHp, maxHp);
        UpdateTrail(currentHp, maxHp, isDamaged);
    }

    public void SetExpBar(float currentExp, float maxExp)
    {
        if (_expBar == null && _experienceArc == null && _expTrailBar == null)
        {
            Debug.LogError($"[{nameof(UI_PlayerStatus)}] {nameof(_expBar)}, {nameof(_experienceArc)}, {nameof(_expTrailBar)}가 모두 비어있습니다.", this);
            return;
        }

        if (_expTrailBar != null)
        {
            _expTrailBar.SetValue(currentExp, maxExp);
        }

        if (_expBar != null)
        {
            _expBar.maxValue = maxExp;
            _expBar.value = currentExp;
        }

        if (_experienceArc != null)
        {
            float ratio = maxExp > 0f ? Mathf.Clamp01(currentExp / maxExp) : 0f;
            _experienceArc.fillAmount = ratio * ExperienceArcSweep;
        }
    }

    public void SetLevel(int level)
    {
        if (_level == null && _levelBadge == null)
        {
            Debug.LogError($"[{nameof(UI_PlayerStatus)}] {nameof(_level)}과 {nameof(_levelBadge)}이 모두 비어있습니다.", this);
            return;
        }

        if (_level != null)
        {
            _level.text = $"Lv: {level}";
        }

        if (_levelBadge != null)
        {
            _levelBadge.text = level.ToString();
        }
    }

    public void SetMode(PlayerMode mode)
    {
        if (_modeSprites == null) return;

        bool isLight = mode == PlayerMode.Light;
        foreach (ModeSprite modeSprite in _modeSprites)
        {
            if (modeSprite.target != null) modeSprite.target.sprite = isLight ? modeSprite.light : modeSprite.dark;
        }
    }

    private void SetHealthText(float currentHp, float maxHp)
    {
        if (_healthText != null)
        {
            _healthText.text = $"{(int)currentHp} / {(int)maxHp}";
        }
    }

    // 피해를 받으면 트레일을 이전 체력에 남겨 두고 잠깐 멈춘다. 회복하면 바로 맞춘다.
    private void UpdateTrail(float currentHp, float maxHp, bool isDamaged)
    {
        if (_healthTrail == null) return;

        // maxValue를 바꾸면 같은 value라도 화면 위치가 달라지므로, 바꾸기 전 비율을 기억해 두었다가 되돌린다.
        float trailRatio = _healthTrail.normalizedValue;
        _healthTrail.maxValue = maxHp;

        if (isDamaged)
        {
            _healthTrail.value = trailRatio * maxHp;
            _trailHoldUntil = Time.unscaledTime + _trailDelay;
        }
        else
        {
            _healthTrail.value = currentHp;
        }
    }
}
