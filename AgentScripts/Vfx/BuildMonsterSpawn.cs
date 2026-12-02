using Team05.Vfx.Editor;
using UnityEditor;
using UnityEngine;

public static class BuildMonsterSpawn
{
    public static string Build()
    {
        MonsterSpawnVfxBuilder.Build();
        return MonsterSpawnVfxBuilder.VerifyAndCapture();
    }

    public static string Verify()
    {
        return MonsterSpawnVfxBuilder.VerifyAndCapture();
    }

    public static string Capture()
    {
        return MonsterSpawnVfxBuilder.CaptureAnimation();
    }

    public static string Finish()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MonsterSpawnVfxBuilder.Folder + "/Materials/Spawn_Ground.mat");
        material.SetColor("_RingColor", new Color(0.55f, 0.10f, 1.65f, 1));
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return MonsterSpawnVfxBuilder.VerifyAndCapture() + MonsterSpawnVfxBuilder.CaptureAnimation();
    }

    public static string Upgrade()
    {
        MonsterSpawnVfxBuilder.UpgradeToDecals();
        string report = MonsterSpawnVfxBuilder.VerifyAndCapture() + MonsterSpawnVfxBuilder.VerifySurfaces() + MonsterSpawnVfxBuilder.CaptureAnimation();
        MonsterSpawnVfxBuilder.RemoveUnusedDecalDrafts();
        return report;
    }

    public static string Surfaces()
    {
        return MonsterSpawnVfxBuilder.VerifySurfaces();
    }
}
