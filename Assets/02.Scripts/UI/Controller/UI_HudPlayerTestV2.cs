using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UI_HudPlayerTestV2 : MonoBehaviour
{
    // The experience sprite occupies 135 degrees of a full radial image.
    private const float ExperienceSweep = 135f / 360f;

    [SerializeField] private Slider _experience;
    [SerializeField] private Image _experienceArc;
    [SerializeField] private TMP_Text _levelSource;
    [SerializeField] private TMP_Text _levelBadge;
    [SerializeField] private Image _secondaryIcon;
    [SerializeField] private Sprite _darkSecondaryIcon;
    [SerializeField] private Image _primaryIcon;
    [SerializeField] private Sprite _lightPrimaryIcon;
    [SerializeField] private Sprite _darkPrimaryIcon;
    [SerializeField] private Image[] _skillFrames;
    [SerializeField] private Sprite _lightFrame;
    [SerializeField] private Sprite _darkFrame;
    [SerializeField] private AugmentationDataSO[] _sampleAugmentations;
    [SerializeField] private Image[] _augmentationCardIcons;
    [SerializeField] private Sprite _fallbackAugmentationIcon;

    private void Start()
    {
        for (int i = 0; i < _sampleAugmentations.Length; i++)
        {
            UIManager.Instance.OnAugmentationRestored(_sampleAugmentations[i], i == 0 ? 2 : 1);
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || Time.timeScale == 0f) return;

        UIManager manager = UIManager.Instance;
        if (keyboard.f2Key.wasPressedThisFrame)
        {
            manager.OnPlayerLevelUp();
            return;
        }

        if (keyboard.f3Key.wasPressedThisFrame)
        {
            bool showDamage = _experience.normalizedValue > 0.5f;
            manager.OnHealthChanged(showDamage ? 460f : 820f, 1000f);
            manager.OnExpChanged(showDamage ? 24f : 62f, 100f);
            manager.OnLevelChanged(showDamage ? 11 : 12);
        }

        PlayerMode mode = _secondaryIcon.sprite == _darkSecondaryIcon ? PlayerMode.Dark : PlayerMode.Light;
        if (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame)
        {
            mode = mode == PlayerMode.Light ? PlayerMode.Dark : PlayerMode.Light;
            manager.OnPlayerModeChanged(mode);
        }

        if (keyboard.qKey.wasPressedThisFrame)
        {
            manager.OnUltimateUsed(mode, 8f);
        }
    }

    private void LateUpdate()
    {
        _experienceArc.fillAmount = _experience.normalizedValue * ExperienceSweep;
        string level = _levelSource.text;
        if (level.StartsWith("Lv: ")) level = level.Substring(4);
        if (_levelBadge.text != level) _levelBadge.text = level;

        bool isDark = _secondaryIcon.sprite == _darkSecondaryIcon;
        _primaryIcon.sprite = isDark ? _darkPrimaryIcon : _lightPrimaryIcon;
        Sprite frame = isDark ? _darkFrame : _lightFrame;
        foreach (Image skillFrame in _skillFrames)
        {
            skillFrame.sprite = frame;
        }

        foreach (Image cardIcon in _augmentationCardIcons)
        {
            if (cardIcon.isActiveAndEnabled && cardIcon.sprite == null)
            {
                cardIcon.sprite = _fallbackAugmentationIcon;
            }
        }
    }
}
