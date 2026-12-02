using System;
using UnityEngine;

/// <summary>
/// 증강 분류(빛·어둠·공통)마다 쓰는 색 묶음. 보유 증강 아이콘의 테두리·바탕과 설명 툴팁의 배지에 쓴다.
/// 기본값은 증강 선택 카드(UI_Augmentation)의 분류별 스타일과 같은 색이다.
/// </summary>
[Serializable]
public struct AugmentTypeColors
{
    [Tooltip("아이콘 테두리·툴팁 이름·툴팁 테두리 색")]
    public Color Accent;
    [Tooltip("호버 중 아이콘 테두리 색")]
    public Color AccentHover;
    [Tooltip("아이콘 뒤 바탕 색")]
    public Color IconBack;
    public Color BadgeBackground;
    public Color BadgeText;
    [Tooltip("분류 배지에 쓸 글자")]
    public string BadgeLabel;

    public AugmentTypeColors(Color accent, Color accentHover, Color iconBack, Color badgeBackground, Color badgeText, string badgeLabel)
    {
        Accent = accent;
        AccentHover = accentHover;
        IconBack = iconBack;
        BadgeBackground = badgeBackground;
        BadgeText = badgeText;
        BadgeLabel = badgeLabel;
    }

    public static AugmentTypeColors DefaultLight => new AugmentTypeColors(
        new Color(0.847f, 0.753f, 0.502f), new Color(0.961f, 0.890f, 0.659f), new Color(0.090f, 0.078f, 0.059f),
        new Color(0.243f, 0.200f, 0.118f), new Color(0.973f, 0.941f, 0.753f), "빛");

    public static AugmentTypeColors DefaultDark => new AugmentTypeColors(
        new Color(0.612f, 0.498f, 0.878f), new Color(0.796f, 0.706f, 1.000f), new Color(0.078f, 0.067f, 0.125f),
        new Color(0.220f, 0.157f, 0.361f), new Color(0.910f, 0.847f, 0.973f), "어둠");

    public static AugmentTypeColors DefaultCommon => new AugmentTypeColors(
        new Color(0.722f, 0.753f, 0.784f), new Color(0.894f, 0.925f, 0.957f), new Color(0.078f, 0.106f, 0.133f),
        new Color(0.176f, 0.224f, 0.290f), new Color(0.973f, 0.973f, 0.973f), "공통");
}
