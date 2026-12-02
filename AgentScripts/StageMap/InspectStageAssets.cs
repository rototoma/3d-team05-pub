using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace Team05.StageMap.Tools
{
    public static class InspectStageAssets
    {
        public static object Run()
        {
            const string root = "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/";
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { root.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.Contains("/Tree/") || p.Contains("/Clif/") || p.Contains("/Rock/") || p.Contains("/Bridge/") || p.Contains("/Bush/"))
                .Where(p => !p.Contains("Dried") && !p.Contains("SandRock") && !p.Contains("Hanging") && !p.Contains("Pier"))
                .ToArray();
            var rows = new List<object>();
            foreach (var path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                rows.Add(new { path, size = new[] { bounds.size.x, bounds.size.y, bounds.size.z }, center = new[] { bounds.center.x, bounds.center.y, bounds.center.z }, min = new[] { bounds.min.x, bounds.min.y, bounds.min.z },
                    shaders = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.shader.name).Distinct().ToArray(),
                    materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => AssetDatabase.GetAssetPath(m)).Distinct().ToArray(),
                    lods = prefab.GetComponentsInChildren<LODGroup>(true).Length });
            }
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(new { scene = SceneManager.GetActiveScene().path, rows }, Newtonsoft.Json.Formatting.Indented);
            System.IO.Directory.CreateDirectory("Temp/StageMap");
            System.IO.File.WriteAllText("Temp/StageMap/asset-inspection.json", json);
            return json;
        }
    }
}
