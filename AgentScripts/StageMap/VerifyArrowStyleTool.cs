using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Team05.StageMap.Editor;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class VerifyArrowStyleTool
    {
        private const string Attack = "Assets/03.Prefabs/VFX/Attack/LightArrow.prefab";
        private const string Player = "Assets/03.Prefabs/Player/LightArrowVFX.prefab";
        private const string Scratch = "Assets/06.Materials/ArrowStyleVerificationScratch";

        public static string Run()
        {
            if (Application.isPlaying || AssetDatabase.IsValidFolder(Scratch)) throw new InvalidOperationException("Stop Play / inspect existing scratch first.");
            var previous = SceneManager.GetActiveScene();
            bool dirty = previous.isDirty;
            var selection = Selection.objects;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var checks = new List<string>();
            void Check(string name, bool pass)
            {
                if (!pass) throw new InvalidOperationException("FAIL: " + name);
                checks.Add(name);
            }
            try
            {
                var preset = StageStyleConverter.EnsureDefaultPresets().Single(p => p.IsVfx);
                foreach (string path in new[] { Player, Attack })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    string prefabBefore = File.ReadAllText(path);
                    var originalMaterials = prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
                    var snapshots = originalMaterials.ToDictionary(m => m, EditorJsonUtility.ToJson);
                    var files = originalMaterials.SelectMany(m => new[] { AssetDatabase.GetAssetPath(m), AssetDatabase.GetAssetPath(m.shader) }).Append(path).Distinct().ToDictionary(p => p, File.ReadAllText);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    var modules = instance.GetComponentsInChildren<ParticleSystem>(true).ToDictionary(p => p, EditorJsonUtility.ToJson);
                    var scripts = instance.GetComponentsInChildren<MonoBehaviour>(true).Where(b => b != null).ToDictionary(b => b, EditorJsonUtility.ToJson);
                    var rows = StageStyleConverter.Analyze(new[] { instance }, true, false, true);
                    int expected = path == Player ? 2 : 4;
                    Check("all arrow slots eligible: " + path, rows.Count(r => r.CanApply) == expected && rows.Where(r => r.Current != null).All(r => r.CanApply));
                    string output = Scratch + "/" + (path == Player ? "Player" : "Attack");
                    var result = StageStyleConverter.Apply(new[] { instance }, preset, output);
                    Check("all slots applied: " + path, result.ChangedSlots == expected && result.Errors.Count == 0);
                    bool propertiesPreserved = true;
                    foreach (var row in rows.Where(r => r.CanApply))
                    {
                        var target = row.Renderer.sharedMaterials[row.Index];
                        var source = row.Source;
                        propertiesPreserved &= target.renderQueue == source.renderQueue && target.enableInstancing == source.enableInstancing
                            && target.shaderKeywords.OrderBy(k => k).SequenceEqual(source.shaderKeywords.OrderBy(k => k));
                        for (int i = 0; i < source.shader.GetPropertyCount(); i++)
                        {
                            string property = source.shader.GetPropertyName(i);
                            if (!target.HasProperty(property)) { propertiesPreserved = false; continue; }
                            switch (source.shader.GetPropertyType(i))
                            {
                                case ShaderPropertyType.Color: propertiesPreserved &= source.GetColor(property) == target.GetColor(property); break;
                                case ShaderPropertyType.Vector: propertiesPreserved &= source.GetVector(property) == target.GetVector(property); break;
                                case ShaderPropertyType.Texture:
                                    propertiesPreserved &= source.GetTexture(property) == target.GetTexture(property)
                                        && source.GetTextureScale(property) == target.GetTextureScale(property) && source.GetTextureOffset(property) == target.GetTextureOffset(property);
                                    break;
                                default: propertiesPreserved &= Mathf.Approximately(source.GetFloat(property), target.GetFloat(property)); break;
                            }
                        }
                    }
                    Check("all original shader properties, textures, UV, keywords, queues preserved: " + path, propertiesPreserved);
                    Check("particle modules and attack scripts untouched: " + path, modules.All(p => EditorJsonUtility.ToJson(p.Key) == p.Value) && scripts.All(p => EditorJsonUtility.ToJson(p.Key) == p.Value));
                    Undo.FlushUndoRecordObjects();
                    Undo.PerformUndo();
                    Check("Undo restores every arrow slot: " + path, rows.All(r => r.Renderer.sharedMaterials[r.Index] == r.Current));
                    Undo.PerformRedo();
                    Check("Redo restores graphic shaders: " + path, rows.All(r => r.Renderer.sharedMaterials[r.Index].shader.name.StartsWith(StageVfxStyleShaders.Prefix)));
                    var again = StageStyleConverter.Apply(new[] { instance }, preset, output);
                    Check("reapply reuses cache: " + path, again.CreatedMaterials == 0 && again.Errors.Count == 0);
                    Check("original materials, shader graph, shaders and prefab unchanged: " + path, files.All(p => File.ReadAllText(p.Key) == p.Value) && snapshots.All(p => EditorJsonUtility.ToJson(p.Key) == p.Value) && File.ReadAllText(path) == prefabBefore);
                    Object.DestroyImmediate(instance);
                }
                return string.Join("\n", checks);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(previous);
                Selection.objects = selection;
                AssetDatabase.DeleteAsset(Scratch);
                if (previous.isDirty != dirty) throw new InvalidOperationException("Existing scene dirty state changed.");
                Directory.CreateDirectory("Docs/StageMap/Builds/VfxStyle");
                File.WriteAllText("Docs/StageMap/Builds/VfxStyle/arrow-verification.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { count = checks.Count, checks }, Newtonsoft.Json.Formatting.Indented));
            }
        }

        public static string Preview()
        {
            return StageVfxStylePreview.Create(AssetDatabase.LoadAssetAtPath<GameObject>(Attack));
        }

        public static string Capture()
        {
            var scene = SceneManager.GetSceneByPath("Assets/01.Scenes/LookDevelopment/VfxGraphicComparison_LightArrow.unity");
            var camera = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>()).Single();
            camera.scene = scene;
            foreach (var particle in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ParticleSystem>()))
            {
                particle.Simulate(0.12f, false, true, true);
                particle.Pause(false);
            }
            var target = RenderTexture.GetTemporary(1600, 900, 24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                texture.Apply();
                const string path = "Docs/StageMap/Builds/VfxStyle/arrow-comparison.png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                return path;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(texture);
            }
        }
    }
}
