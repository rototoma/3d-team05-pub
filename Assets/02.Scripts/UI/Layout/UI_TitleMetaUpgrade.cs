using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면의 영구 강화 현황 창 (6번 문서 4항, 7번 문서 5항).
/// 체력·공격력·이동속도의 단계를 숫자와 칸으로 보여준다. 단계 수만큼 앞에서부터 칸이 켜진다.
/// </summary>
public class UI_TitleMetaUpgrade : UI_TitlePopup
{
    [Serializable]
    private class UI_MetaStatRow
    {
        [SerializeField] private MetaUpgradeType _type;
        [SerializeField] private TMP_Text _levelText;
        [Tooltip("단계 칸. 왼쪽부터 순서대로 넣는다. 최대 단계보다 많은 칸은 숨긴다.")]
        [SerializeField] private Image[] _cells;

        public MetaUpgradeType Type => _type;
        public TMP_Text LevelText => _levelText;
        public Image[] Cells => _cells;
    }

    [SerializeField] private PlayerMetaUpgradeSO _metaUpgrade;
    [SerializeField] private UI_MetaStatRow[] _rows;
    [SerializeField] private Button _closeButton;

    [Header("칸 모습")]
    [SerializeField] private Sprite _cellOnSprite;
    [SerializeField] private Sprite _cellOffSprite;
    [SerializeField] private Color _cellOnColor = new Color(1f, 0.918f, 0.533f, 1f);
    [SerializeField] private Color _cellOffColor = new Color(1f, 1f, 1f, 0.25f);

    private void Awake()
    {
        _closeButton.onClick.AddListener(Close);
    }

    protected override void OnOpened()
    {
        Refresh();
    }

    public void Refresh()
    {
        foreach (UI_MetaStatRow row in _rows)
        {
            int level = _metaUpgrade.GetLevel(row.Type);
            int maxLevel = _metaUpgrade.Get(row.Type).MaxLevel;

            row.LevelText.text = $"{level} / {maxLevel}";

            for (int i = 0; i < row.Cells.Length; i++)
            {
                Image cell = row.Cells[i];
                bool isOn = i < level;
                cell.gameObject.SetActive(i < maxLevel);
                cell.sprite = isOn ? _cellOnSprite : _cellOffSprite;
                cell.color = isOn ? _cellOnColor : _cellOffColor;
            }
        }
    }
}
