using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

// 증강 데이터베이스 검증 메뉴
// - Validate Database : 프로젝트의 모든 AugmentationDatabaseSO를 규칙대로 검사하고 문제를 콘솔에 남긴다.
// - Print Stat Table  : 데이터베이스 수치를 Markdown 표로 출력한다. 상세기획서 6번 문서 표와 대조할 때 쓴다.
// 기획서 수치는 바뀔 수 있으므로 여기서는 값 자체가 아니라 구조 규칙만 검사한다.
public static class AugmentationDatabaseValidator
{
    private const string MenuRoot = "Tools/Team05/Augmentation/";
    private const string LogPrefix = "[증강 검증]";

    [MenuItem(MenuRoot + "Validate Database")]
    private static void ValidateFromMenu()
    {
        int problemCount = ValidateAll();
        if (problemCount == 0)
        {
            Debug.Log($"{LogPrefix} 문제 없음");
        }
        else
        {
            Debug.LogError($"{LogPrefix} 문제 {problemCount}건. 위 로그를 클릭하면 해당 에셋으로 이동합니다.");
        }
    }

    [MenuItem(MenuRoot + "Print Stat Table")]
    private static void PrintStatTable()
    {
        foreach (AugmentationDatabaseSO database in LoadAll<AugmentationDatabaseSO>())
        {
            Debug.Log(BuildStatTable(database), database);
        }
    }

    // 검사한 문제 수를 반환한다. 다른 에디터 코드나 테스트에서도 호출할 수 있다.
    public static int ValidateAll()
    {
        List<AugmentationDatabaseSO> databases = LoadAll<AugmentationDatabaseSO>();
        int problemCount = 0;

        if (databases.Count == 0)
        {
            Debug.LogError($"{LogPrefix} 프로젝트에 AugmentationDatabaseSO 에셋이 없습니다.");
            return 1;
        }

        HashSet<AugmentationDataSO> registered = new HashSet<AugmentationDataSO>();
        foreach (AugmentationDatabaseSO database in databases)
        {
            problemCount += ValidateDatabase(database, registered);
        }

        // 데이터베이스에 등록되지 않은 증강 에셋은 경고만 한다(임시·테스트용 에셋이 있을 수 있음).
        foreach (AugmentationDataSO data in LoadAll<AugmentationDataSO>())
        {
            if (!registered.Contains(data))
            {
                Debug.LogWarning($"{LogPrefix} {data.name} : 어느 데이터베이스에도 등록되지 않은 증강 에셋입니다.", data);
            }
        }

        return problemCount;
    }

    private static int ValidateDatabase(AugmentationDatabaseSO database, HashSet<AugmentationDataSO> registered)
    {
        int problemCount = 0;
        Dictionary<AugmentationId, AugmentationDataSO> byId = new Dictionary<AugmentationId, AugmentationDataSO>();
        IReadOnlyList<AugmentationDataSO> all = database.All;

        for (int i = 0; i < all.Count; i++)
        {
            AugmentationDataSO data = all[i];
            if (data == null)
            {
                problemCount += Report(database, $"{database.name} : 목록 {i}번이 비어 있습니다.");
                continue;
            }

            registered.Add(data);
            problemCount += ValidateData(data);

            if (data.Id == AugmentationId.None) continue;

            if (byId.TryGetValue(data.Id, out AugmentationDataSO other))
            {
                problemCount += Report(data, $"{data.name} : ID {data.Id}가 {other.name}와 중복됩니다.");
            }
            else
            {
                byId.Add(data.Id, data);
            }
        }

        foreach (AugmentationId id in Enum.GetValues(typeof(AugmentationId)))
        {
            // 교체된 증강의 ID는 기존 데이터 호환을 위해 남겨 둔다.
            if (id is AugmentationId.None
                or AugmentationId.TwinBeam
                or AugmentationId.BeamLength
                or AugmentationId.OrbitalMastery
                or AugmentationId.FrenzyExtension
                or AugmentationId.HomingShadow
                or AugmentationId.SwitchInvincibility
                or AugmentationId.SwitchStrike)
            {
                continue;
            }

            if (!byId.ContainsKey(id))
            {
                problemCount += Report(database, $"{database.name} : 증강 {id}의 에셋이 등록되지 않았습니다.");
            }
        }

        return problemCount;
    }

    private static int ValidateData(AugmentationDataSO data)
    {
        int problemCount = 0;

        if (data.Id == AugmentationId.None)
        {
            problemCount += Report(data, $"{data.name} : ID가 None입니다.");
        }
        else if (TryGetTypeFromId(data.Id, out AugmentationType expectedType) && expectedType != data.Type)
        {
            problemCount += Report(data, $"{data.name} : ID {data.Id}는 {expectedType} 분류인데 {data.Type}로 설정되어 있습니다.");
        }

        if (string.IsNullOrWhiteSpace(data.NameText))
        {
            problemCount += Report(data, $"{data.name} : 이름이 비어 있습니다.");
        }

        if (string.IsNullOrWhiteSpace(data.DescriptionTemplate))
        {
            problemCount += Report(data, $"{data.name} : 설명이 비어 있습니다.");
        }
        else
        {
            foreach (string statName in AugmentationTextFormatter.FindMissingStats(data))
            {
                problemCount += Report(data, $"{data.name} : 설명의 {{{statName}}}에 해당하는 수치가 없습니다.");
            }

            if (!data.DescriptionTemplate.Contains("{"))
            {
                Debug.LogWarning($"{LogPrefix} {data.name} : 설명에 수치 토큰이 없습니다. 숫자를 직접 적었다면 {{수치이름:형식}}으로 바꿔 주세요.", data);
            }
        }

        if (data.MaxStack < 1)
        {
            problemCount += Report(data, $"{data.name} : 최대 중첩이 1보다 작습니다. ({data.MaxStack})");
        }

        if (data.Targets == AugmentationTarget.None)
        {
            problemCount += Report(data, $"{data.name} : 적용 대상이 비어 있습니다.");
        }

        if (data.EffectKinds == AugmentationEffectKind.None)
        {
            problemCount += Report(data, $"{data.name} : 효과 방식이 비어 있습니다.");
        }

        AugmentationStat[] stats = data.Stats;
        if (stats == null || stats.Length == 0)
        {
            return problemCount + Report(data, $"{data.name} : 수치가 하나도 없습니다.");
        }

        HashSet<AugmentationStatType> statTypes = new HashSet<AugmentationStatType>();
        foreach (AugmentationStat stat in stats)
        {
            if (stat.Type == AugmentationStatType.None)
            {
                problemCount += Report(data, $"{data.name} : 수치 종류가 None인 항목이 있습니다.");
            }
            else if (!statTypes.Add(stat.Type))
            {
                problemCount += Report(data, $"{data.name} : 수치 {stat.Type}가 두 번 들어 있습니다.");
            }

            if (float.IsNaN(stat.Value) || float.IsInfinity(stat.Value))
            {
                problemCount += Report(data, $"{data.name} : 수치 {stat.Type}의 값이 올바르지 않습니다. ({stat.Value})");
            }
        }

        return problemCount;
    }

    // AugmentationId 번호대 규칙 : 100번대 빛, 200번대 어둠, 300번대 공통
    private static bool TryGetTypeFromId(AugmentationId id, out AugmentationType type)
    {
        switch ((int)id / 100)
        {
            case 1:
                type = AugmentationType.Light;
                return true;
            case 2:
                type = AugmentationType.Dark;
                return true;
            case 3:
                type = AugmentationType.Common;
                return true;
            default:
                type = default;
                return false;
        }
    }

    private static string BuildStatTable(AugmentationDatabaseSO database)
    {
        StringBuilder builder = new StringBuilder();
        builder.AppendLine($"{LogPrefix} {database.name} 수치표");
        builder.AppendLine("| 분류 | ID | 이름 | 최대 중첩 | 적용 대상 | 효과 방식 | 수치 | 설명(1중첩) | 선택 카드(최대 직전) |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");

        foreach (AugmentationDataSO data in database.All)
        {
            if (data == null) continue;

            List<string> stats = new List<string>();
            if (data.Stats != null)
            {
                foreach (AugmentationStat stat in data.Stats)
                {
                    string value = stat.Value.ToString("0.###", CultureInfo.InvariantCulture);
                    stats.Add(stat.IsPerStack ? $"{stat.Type}={value}/중첩" : $"{stat.Type}={value}");
                }
            }

            string description = data.GetDescription(1);
            string upgradeDescription = data.GetUpgradeDescription(data.MaxStack - 1);
            builder.AppendLine($"| {data.Type} | {data.Id} | {data.NameText} | {data.MaxStack} | {data.Targets} | {data.EffectKinds} | {string.Join(", ", stats)} | {description} | {upgradeDescription} |");
        }

        return builder.ToString();
    }

    private static int Report(UnityEngine.Object context, string message)
    {
        Debug.LogError($"{LogPrefix} {message}", context);
        return 1;
    }

    private static List<T> LoadAll<T>() where T : UnityEngine.Object
    {
        List<T> results = new List<T>();
        foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null) results.Add(asset);
        }

        return results;
    }
}
