using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

// 증강 설명 템플릿의 {수치이름:형식}을 실제 값으로 바꾼다 (상세기획서 6번 문서 3-2항)
// 예: "광선(M2) 폭 +{BeamWidthRate:%}" → "광선(M2) 폭 +100%"
// 형식 : % = 증가율(0.6 → 60%), +% = 배수의 증가율((2 - 1) → 100%), 그 밖은 숫자 형식 문자열(0 = 정수, 0.# = 소수 한 자리까지). 생략하면 0.##
// 토큰 바로 앞의 부호(+, -, ×)는 다음 단계 미리보기("+60% → +120%")에서 양쪽 값에 함께 붙는다.
public static class AugmentationTextFormatter
{
    private const string PercentFormat = "%";
    private const string MultiplierBonusPercentFormat = "+%";
    private const string DefaultFormat = "0.##";
    private const string UpgradeArrow = " → ";

    private static readonly Regex TokenPattern = new Regex(
        @"(?<sign>[+\-×]?)\{(?<stat>\w+)(?::(?<format>[^}]+))?\}",
        RegexOptions.Compiled);

    // stackCount 중첩일 때의 설명. HUD·일시정지·결과 화면처럼 현재 값을 보여줄 때 쓴다.
    public static string Format(AugmentationDataSO data, int stackCount)
    {
        return Replace(data, (sign, stat, format) => sign + FormatValue(stat.GetValue(stackCount), format));
    }

    // 선택 카드용 설명. 아직 없는 증강은 1중첩 값을, 이미 가진 증강은 중첩당 수치에 "현재 → 다음"을 보여준다.
    public static string FormatUpgrade(AugmentationDataSO data, int currentStack)
    {
        int maxStack = Math.Max(1, data.MaxStack);
        int nextStack = Math.Min(Math.Max(0, currentStack) + 1, maxStack);

        return Replace(data, (sign, stat, format) =>
        {
            string next = sign + FormatValue(stat.GetValue(nextStack), format);
            if (currentStack <= 0 || !stat.IsPerStack || nextStack == currentStack) return next;

            return sign + FormatValue(stat.GetValue(currentStack), format) + UpgradeArrow + next;
        });
    }

    // 템플릿에 적혀 있지만 수치 목록에 없는 이름을 모은다 (에디터 검증용)
    public static List<string> FindMissingStats(AugmentationDataSO data)
    {
        List<string> missing = new List<string>();
        if (data == null || string.IsNullOrEmpty(data.DescriptionTemplate)) return missing;

        foreach (Match match in TokenPattern.Matches(data.DescriptionTemplate))
        {
            string statName = match.Groups["stat"].Value;
            if (!TryFindStat(data, statName, out _)) missing.Add(statName);
        }

        return missing;
    }

    private static string Replace(AugmentationDataSO data, Func<string, AugmentationStat, string, string> formatter)
    {
        if (data == null || string.IsNullOrEmpty(data.DescriptionTemplate)) return string.Empty;

        return TokenPattern.Replace(data.DescriptionTemplate, match =>
        {
            // 수치를 못 찾으면 토큰을 그대로 둔다. 에디터 검증 메뉴에서 잡는다.
            if (!TryFindStat(data, match.Groups["stat"].Value, out AugmentationStat stat)) return match.Value;

            return formatter(match.Groups["sign"].Value, stat, match.Groups["format"].Value);
        });
    }

    private static bool TryFindStat(AugmentationDataSO data, string statName, out AugmentationStat stat)
    {
        stat = default;
        if (!Enum.TryParse(statName, false, out AugmentationStatType statType) || statType == AugmentationStatType.None)
        {
            return false;
        }

        return data.TryGetStat(statType, out stat);
    }

    private static string FormatValue(float value, string format)
    {
        if (format == PercentFormat)
        {
            return (value * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        if (format == MultiplierBonusPercentFormat)
        {
            return ((value - 1f) * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        string numberFormat = string.IsNullOrEmpty(format) ? DefaultFormat : format;
        return value.ToString(numberFormat, CultureInfo.InvariantCulture);
    }
}
