using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면 고정 플레이어 HUD (체력·경험치·레벨, 현재 모드, 스킬 슬롯, 보유 증강, 남은 적, 보스 체력).
// 값은 다른 시스템이 Set* 메서드로 넣어 주고, 여기서는 그리기만 한다.
// 모드와 스킬 충전 상태는 PlayerManager의 플레이어에서 직접 읽는다.
public class PlayerHUD : MonoBehaviour
{
    private static PlayerHUD _instance;
    public static PlayerHUD Instance => _instance;

    // 모드에 따라 스프라이트가 바뀌는 이미지 (빛: 금색 테두리 / 어둠: 보라 테두리)
    [Serializable]
    private struct ModeSprite
    {
        public Image target;
        public Sprite light;
        public Sprite dark;
    }

    // 회피·어둠 돌진처럼 충전 횟수가 있는 스킬 슬롯
    [Serializable]
    private struct ChargeSlot
    {
        public Image cooldown;          // Filled Radial360. 남은 충전 시간 비율
        public TextMeshProUGUI charges; // 남은 충전 횟수
    }

    [Header("체력")]
    [SerializeField] private Image _hpFill;
    [SerializeField] private Image _hpTrail;
    [SerializeField] private TextMeshProUGUI _hpText;
    [SerializeField] private float _trailSpeed = 0.6f;

    [Header("경험치 / 레벨")]
    [SerializeField] private Image _expFill;
    [SerializeField] private TextMeshProUGUI _expText;
    [SerializeField] private TextMeshProUGUI _levelText;

    [Header("모드")]
    [SerializeField] private TextMeshProUGUI _modeNameText;
    [SerializeField] private Color _lightAccent = new Color(1f, 0.92f, 0.53f);
    [SerializeField] private Color _darkAccent = new Color(0.78f, 0.67f, 1f);
    [SerializeField] private List<ModeSprite> _modeSprites = new List<ModeSprite>();
    [SerializeField] private List<TextMeshProUGUI> _accentTexts = new List<TextMeshProUGUI>();

    [Header("스킬")]
    [SerializeField] private ChargeSlot _strongSlot; // 우클릭 (어둠 돌진은 충전식, 빛 광선은 채널링)
    [SerializeField] private ChargeSlot _dodgeSlot;

    [Header("보유 증강")]
    [SerializeField] private Image[] _augmentIcons;
    [SerializeField] private Image[] _augmentFrames;
    [SerializeField] private GameObject[] _augmentEmptyMarks;
    [SerializeField] private Sprite _lightCategoryIcon;
    [SerializeField] private Sprite _darkCategoryIcon;
    [SerializeField] private Sprite _commonCategoryIcon;
    [SerializeField] private Sprite _filledFrame;
    [SerializeField] private Sprite _emptyFrame;

    [Header("남은 적")]
    [SerializeField] private TextMeshProUGUI _enemyCountText;

    [Header("보스")]
    [SerializeField] private GameObject _bossRoot;
    [SerializeField] private Image _bossFill;
    [SerializeField] private TextMeshProUGUI _bossNameText;

    private PlayerModeController _mode;
    private DarkStrongAttack _darkStrong;
    private PlayerDodge _dodge;
    private int _augmentCount;

    // 충전 진행도는 플레이어 스크립트가 공개하지 않아 읽기 전용으로 리플렉션해서 쓴다.
    private static readonly FieldInfo DarkTimerField = typeof(DarkStrongAttack).GetField("_rechargeTimer", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo DarkTimeField = typeof(DarkStrongAttack).GetField("_rechargeTime", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo DodgeTimerField = typeof(PlayerDodge).GetField("_rechargeTimer", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo DodgeTimeField = typeof(PlayerDodge).GetField("_rechargeTime", BindingFlags.Instance | BindingFlags.NonPublic);

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        ClearAugments();
        if (_bossRoot != null) _bossRoot.SetActive(false);
    }

    private void Start()
    {
        Transform player = PlayerManager.Instance != null ? PlayerManager.Instance.Player : null;

        if (player != null)
        {
            _mode = player.GetComponentInChildren<PlayerModeController>();
            _darkStrong = player.GetComponentInChildren<DarkStrongAttack>();
            _dodge = player.GetComponentInChildren<PlayerDodge>();
        }

        if (_mode != null)
        {
            _mode.ModeChanged += ApplyMode;
            ApplyMode(_mode.CurrentMode);
        }
        else
        {
            ApplyMode(PlayerMode.Light);
        }
    }

    private void OnDestroy()
    {
        if (_mode != null) _mode.ModeChanged -= ApplyMode;
        if (_instance == this) _instance = null;
    }

    private void Update()
    {
        // 피해 잔상 바가 실제 체력까지 천천히 따라 내려온다
        if (_hpTrail != null && _hpFill != null)
        {
            _hpTrail.fillAmount = _hpTrail.fillAmount > _hpFill.fillAmount
                ? Mathf.MoveTowards(_hpTrail.fillAmount, _hpFill.fillAmount, _trailSpeed * Time.deltaTime)
                : _hpFill.fillAmount;
        }

        bool isDark = _mode != null && _mode.CurrentMode == PlayerMode.Dark;

        if (isDark && _darkStrong != null)
        {
            // 돌진은 충전 대신 어둠 마나를 쓰므로 충전 시간 배율이 없다.
            UpdateCharge(_strongSlot, _darkStrong.Charges, _darkStrong.MaxCharges, Read(DarkTimerField, _darkStrong), Read(DarkTimeField, _darkStrong));
        }
        else
        {
            // 빛 광선은 쿨타임 없는 채널링
            UpdateCharge(_strongSlot, 1, 1, 0f, 1f);
            if (_strongSlot.charges != null) _strongSlot.charges.text = string.Empty;
        }

        if (_dodge != null)
        {
            UpdateCharge(_dodgeSlot, _dodge.Charges, _dodge.MaxCharges, Read(DodgeTimerField, _dodge), Read(DodgeTimeField, _dodge));
        }
    }

    #region Public API
    public void SetHp(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (_hpFill != null) _hpFill.fillAmount = ratio;
        if (_hpText != null) _hpText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    public void SetExp(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (_expFill != null) _expFill.fillAmount = ratio;
        if (_expText != null) _expText.text = $"EXP {Mathf.FloorToInt(ratio * 100f)}%";
    }

    public void SetLevel(int level)
    {
        if (_levelText != null) _levelText.text = level.ToString();
    }

    public void SetEnemyCount(int count)
    {
        if (_enemyCountText != null) _enemyCountText.text = count.ToString();
    }

    // 증강을 고르면 보유 증강 슬롯 왼쪽부터 채운다. 데이터에 이미지가 없으면 분류 아이콘을 쓴다.
    public void AddAugment(AugmentationDataSO data)
    {
        if (data == null || _augmentIcons == null || _augmentCount >= _augmentIcons.Length)
        {
            return;
        }

        int i = _augmentCount++;
        Image icon = _augmentIcons[i];
        icon.sprite = data.Image != null ? data.Image : CategoryIcon(data.Type);
        icon.enabled = icon.sprite != null;
        SetSlotFilled(i, true);
    }

    public void ClearAugments()
    {
        _augmentCount = 0;
        if (_augmentIcons == null) return;

        for (int i = 0; i < _augmentIcons.Length; i++)
        {
            if (_augmentIcons[i] != null) _augmentIcons[i].enabled = false;
            SetSlotFilled(i, false);
        }
    }

    public void ShowBoss(string bossName, float ratio)
    {
        if (_bossRoot == null) return;
        _bossRoot.SetActive(true);
        if (_bossNameText != null) _bossNameText.text = bossName;
        if (_bossFill != null) _bossFill.fillAmount = Mathf.Clamp01(ratio);
    }

    public void HideBoss()
    {
        if (_bossRoot != null) _bossRoot.SetActive(false);
    }
    #endregion

    private void ApplyMode(PlayerMode mode)
    {
        bool isLight = mode == PlayerMode.Light;

        foreach (ModeSprite ms in _modeSprites)
        {
            if (ms.target != null) ms.target.sprite = isLight ? ms.light : ms.dark;
        }

        Color accent = isLight ? _lightAccent : _darkAccent;
        foreach (TextMeshProUGUI t in _accentTexts)
        {
            if (t != null) t.color = accent;
        }

        if (_modeNameText != null) _modeNameText.text = isLight ? "빛의 기사" : "어둠의 기사";
    }

    private void SetSlotFilled(int i, bool filled)
    {
        if (_augmentFrames != null && i < _augmentFrames.Length && _augmentFrames[i] != null)
        {
            _augmentFrames[i].sprite = filled ? _filledFrame : _emptyFrame;
            Color c = _augmentFrames[i].color;
            c.a = filled ? 1f : 0.45f;
            _augmentFrames[i].color = c;
        }

        if (_augmentEmptyMarks != null && i < _augmentEmptyMarks.Length && _augmentEmptyMarks[i] != null)
        {
            _augmentEmptyMarks[i].SetActive(!filled);
        }
    }

    private Sprite CategoryIcon(AugmentationType type)
    {
        switch (type)
        {
            case AugmentationType.Light: return _lightCategoryIcon;
            case AugmentationType.Dark: return _darkCategoryIcon;
            default: return _commonCategoryIcon;
        }
    }

    private static void UpdateCharge(ChargeSlot slot, int charges, int maxCharges, float timer, float time)
    {
        if (slot.cooldown != null)
        {
            // 충전이 하나도 없을 때만 어둡게 덮고, 다음 충전까지 남은 비율만큼 시계 방향으로 걷힌다
            slot.cooldown.fillAmount = charges > 0 || time <= 0f ? 0f : 1f - Mathf.Clamp01(timer / time);
        }

        if (slot.charges != null)
        {
            slot.charges.text = maxCharges > 1 ? charges.ToString() : string.Empty;
        }
    }

    private static float Read(FieldInfo field, object target)
    {
        return field != null && target != null ? (float)field.GetValue(target) : 0f;
    }
}
