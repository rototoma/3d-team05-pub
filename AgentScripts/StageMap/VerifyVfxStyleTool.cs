using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Team05.StageMap.Editor;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class VerifyVfxStyleTool
    {
        public static string Run()
        {
            const string scratch = "Assets/06.Materials/VfxVerificationScratch";
            if (Application.isPlaying || AssetDatabase.IsValidFolder(scratch)) throw new InvalidOperationException("Stop Play / inspect existing scratch first.");
            var active = SceneManager.GetActiveScene();
            bool wasDirty = active.isDirty;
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
                StageStyleConverter.EnsureFolder(scratch);
                var presets = StageStyleConverter.EnsureDefaultPresets();
                var preset = presets.Single(p => p.IsVfx);
                EditorUtility.SetDirty(preset);
                AssetDatabase.SaveAssetIfDirty(preset);
                foreach (string name in new[] { "LightOrb", "OrbAura", "Beam", "BeamLine", "BeamParticle", "MagicCircle", "ParticlesUnlit", "ArrowBody", "ArrowTrail", "ArrowFlash", "ArrowMask" })
                {
                    var shader = Shader.Find(StageVfxStyleShaders.Prefix + name);
                    string diagnostics = shader == null ? "missing" : string.Join("; ", ShaderUtil.GetShaderMessages(shader).Select(m => m.message));
                    Check("graphic shader compiles: " + name + " " + diagnostics, shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader));
                }
                Check("six presets with VFX appended", presets.Length == 6 && presets[2].PreserveCharacterColors);
                Check("VFX output category", StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Vfx, "Attack", "") == "Assets/06.Materials/VFX/Styling/Generated/Attack");
                var source = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                source.SetColor("_BaseColor", new Color(0.6f, 0.2f, 0.08f, 0.37f));
                source.SetFloat("_Surface", 1);
                source.SetFloat("_Blend", 2);
                source.SetFloat("_QueueOffset", 7);
                source.SetFloat("_SoftParticlesEnabled", 1);
                source.SetFloat("_SrcBlend", 5);
                source.SetFloat("_DstBlend", 1);
                source.SetFloat("_ZWrite", 0);
                source.EnableKeyword("_SOFTPARTICLES_ON");
                source.renderQueue = 3101;
                var texture = new Texture2D(2, 2);
                AssetDatabase.CreateAsset(texture, scratch + "/Texture.asset");
                source.SetTexture("_BaseMap", texture);
                source.SetTextureScale("_BaseMap", new Vector2(2, 3));
                source.SetTextureOffset("_BaseMap", new Vector2(0.1f, 0.2f));
                AssetDatabase.CreateAsset(source, scratch + "/Source.mat");
                AssetDatabase.SaveAssetIfDirty(source);
                string before = EditorJsonUtility.ToJson(source);
                string fileBefore = File.ReadAllText(scratch + "/Source.mat");
                var root = new GameObject("Particle", typeof(ParticleSystem));
                var particle = root.GetComponent<ParticleSystem>();
                var trails = particle.trails;
                trails.enabled = true;
                var renderer = root.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = source;
                renderer.trailMaterial = source;
                string particleBefore = EditorJsonUtility.ToJson(particle);
                var trail = new GameObject("Trail", typeof(TrailRenderer));
                trail.transform.SetParent(root.transform);
                trail.GetComponent<TrailRenderer>().sharedMaterial = source;
                var line = new GameObject("Line", typeof(LineRenderer));
                line.transform.SetParent(root.transform);
                line.GetComponent<LineRenderer>().sharedMaterial = source;
                Check("ordinary mode still excludes particles and trails", !StageStyleConverter.Analyze(new[] { root }, true, false).Any(r => r.CanApply));
                var rows = StageStyleConverter.Analyze(new[] { root, trail }, true, false, true);
                Check("VFX supports particle, particle trail, trail, line with overlapping selection: " + string.Join("; ", rows.Select(r => r.Renderer.name + "/" + r.Index + "/" + r.IsParticleTrail + ":" + r.Message)), rows.Count == 4 && rows.All(r => r.CanApply) && rows.Count(r => r.IsParticleTrail) == 1);
                string output = scratch + "/Generated";
                var applied = StageStyleConverter.Apply(new[] { root }, preset, output);
                var styled = renderer.sharedMaterial;
                Check("one clone reused for all four slots", applied.ChangedSlots == 4 && applied.CreatedMaterials == 1 && applied.Errors.Count == 0 && renderer.trailMaterial == styled && trail.GetComponent<Renderer>().sharedMaterial == styled && line.GetComponent<Renderer>().sharedMaterial == styled);
                Check("graphic shader selected and source alpha preserved", styled.shader.name == StageVfxStyleShaders.Prefix + "ParticlesUnlit" && styled.GetColor("_BaseColor").a == source.GetColor("_BaseColor").a);
                Check("graphic controls applied without baking tint into source color", styled.GetFloat("_VfxStyleStrength") == 1 && styled.GetFloat("_VfxBands") == 3 && styled.GetColor("_BaseColor") == source.GetColor("_BaseColor"));
                Check("blend, queue, depth, keywords preserved: " + styled.renderQueue + "/" + styled.GetFloat("_SrcBlend") + "/" + styled.GetFloat("_DstBlend") + "/" + styled.GetFloat("_ZWrite") + "/" + string.Join(",", styled.shaderKeywords) + " vs " + string.Join(",", source.shaderKeywords), styled.renderQueue == source.renderQueue && styled.GetFloat("_SrcBlend") == source.GetFloat("_SrcBlend") && styled.GetFloat("_DstBlend") == source.GetFloat("_DstBlend") && styled.GetFloat("_ZWrite") == source.GetFloat("_ZWrite") && styled.shaderKeywords.SequenceEqual(source.shaderKeywords));
                Check("texture and UV preserved", styled.GetTexture("_BaseMap") == texture && styled.GetTextureScale("_BaseMap") == new Vector2(2, 3) && styled.GetTextureOffset("_BaseMap") == new Vector2(0.1f, 0.2f));
                Check("source asset and particle modules unchanged", before == EditorJsonUtility.ToJson(source) && fileBefore == File.ReadAllText(scratch + "/Source.mat") && particleBefore == EditorJsonUtility.ToJson(particle));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check("Undo includes particle trail material", renderer.sharedMaterial == source && renderer.trailMaterial == source && line.GetComponent<Renderer>().sharedMaterial == source);
                Undo.PerformRedo();
                Check("Redo restores cloned materials", renderer.sharedMaterial == styled && renderer.trailMaterial == styled);
                var repeat = StageStyleConverter.Apply(new[] { root }, preset, output, palette: StageStyleConverter.EnsureDefaultPalettes()[0]);
                Check("repeat uses original identity, ignores palette, no cumulative brightness", repeat.CreatedMaterials == 0 && repeat.ReusedMaterials == 1 && renderer.sharedMaterial == styled);
                var color = styled.GetColor("_BaseColor");
                var refreshed = StageStyleConverter.Apply(new[] { root }, preset, output, refreshExisting: true);
                Check("refresh starts from source", refreshed.Errors.Count == 0 && styled.GetColor("_BaseColor") == color);
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", Color.red);
                renderer.SetPropertyBlock(block);
                Check("property block protected", StageStyleConverter.Analyze(new[] { root }, true, false, true).Where(r => r.Renderer == renderer).All(r => !r.CanApply));
                renderer.SetPropertyBlock(null);
                string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(styled));
                Check("generated VFX collection includes all types", StageStyleConverter.GetGeneratedMaterials(new[] { root }).Length == 1);
                Check("VFX material move retains GUID and particle trail reference", StageStyleConverter.MoveGeneratedMaterials(new[] { root }, scratch + "/Moved") == 1 && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(styled)) == guid && renderer.trailMaterial == styled);
                string legacyFolder = scratch + "/LegacyCache";
                StageStyleConverter.EnsureFolder(legacyFolder);
                var legacy = new Material(source);
                AssetDatabase.CreateAsset(legacy, legacyFolder + "/OldTint.mat");
                var legacyImporter = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(legacy));
                legacyImporter.userData = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(styled)).userData.Replace("\"vfxStyleVersion\":2", "\"vfxStyleVersion\":0");
                AssetDatabase.WriteImportSettingsIfDirty(AssetDatabase.GetAssetPath(legacy));
                var legacyObject = new GameObject("LegacyTint", typeof(ParticleSystem));
                legacyObject.GetComponent<Renderer>().sharedMaterial = legacy;
                string legacyBefore = File.ReadAllText(AssetDatabase.GetAssetPath(legacy));
                var upgraded = StageStyleConverter.Apply(new[] { legacyObject }, preset, legacyFolder);
                Check("old tint cache remains unchanged and gets a separate graphic material", upgraded.CreatedMaterials == 1 && upgraded.Errors.Count == 0 && legacyObject.GetComponent<Renderer>().sharedMaterial != legacy && File.ReadAllText(AssetDatabase.GetAssetPath(legacy)) == legacyBefore);
                foreach (string path in new[] { "Assets/09.VisualEffects/Orb/Prefabs/LightOrb_Gold.prefab", "Assets/03.Prefabs/VFX/Attack/LightBeam_VFX.prefab", "Assets/03.Prefabs/Player/LightArrowVFX.prefab", "Assets/03.Prefabs/VFX/Attack/LightArrow.prefab" })
                {
                    string prefabBefore = File.ReadAllText(path);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Check("prefab asset excluded: " + path, StageStyleConverter.Analyze(new[] { prefab }, true, false, true).Count == 0);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    var test = StageStyleConverter.Apply(new[] { instance }, preset, scratch + "/RealPrefabs");
                    Check("real prefab instance applied without errors: " + path, test.ChangedSlots > 0 && test.Errors.Count == 0);
                    Check("all real prefab materials styled: " + path, StageStyleConverter.Analyze(new[] { instance }, true, false, true).Where(r => r.Current != null).All(r => r.CanApply && r.Current.shader.name.StartsWith(StageVfxStyleShaders.Prefix)));
                    Check("real source prefab untouched: " + path, File.ReadAllText(path) == prefabBefore);
                    Object.DestroyImmediate(instance);
                }
                var unsupported = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Free Slash VFX/Prefabs/Slash VFX.prefab"), scene);
                var unknownRows = StageStyleConverter.Analyze(new[] { unsupported }, true, false, true);
                Check("unknown Shader Graphs explicitly skipped instead of tint-only fallback", unknownRows.All(r => !r.CanApply && r.Message.Contains("미지원")) && StageStyleConverter.Apply(new[] { unsupported }, preset, output).ChangedSlots == 0);
                Object.DestroyImmediate(unsupported);
                VerifyRendering(scene, preset, scratch, Check);
                return string.Join("\n", checks);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(active);
                Selection.objects = selection;
                AssetDatabase.DeleteAsset(scratch);
                if (active.isDirty != wasDirty) throw new InvalidOperationException("Original scene dirty state changed.");
                Directory.CreateDirectory("Docs/StageMap/Builds/VfxStyle");
                File.WriteAllText("Docs/StageMap/Builds/VfxStyle/verification.json", JsonUtility.ToJson(new Report { checks = checks.ToArray(), count = checks.Count }, true));
            }
        }

        private static void VerifyRendering(Scene scene, StageStylePreset preset, string scratch, Action<string, bool> check)
        {
            var orb = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/09.VisualEffects/Orb/Prefabs/LightOrb_Gold.prefab"), scene);
            var center = new Vector3(20000, 0, 20000);
            var reference = Object.Instantiate(orb);
            reference.transform.position = center + Vector3.left * 0.5f;
            orb.transform.position = center + Vector3.right * 0.5f;
            var camera = new GameObject("GPU verification camera", typeof(Camera)).GetComponent<Camera>();
            camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            camera.orthographicSize = 0.5f;
            camera.transform.position = center + Vector3.back * 4;
            var rt = RenderTexture.GetTemporary(512, 256, 24);
            var texture = new Texture2D(512, 256, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            Color32[] Render()
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, 512, 256), 0, 0);
                texture.Apply();
                return texture.GetPixels32();
            }
            float Difference(Color32[] a, Color32[] b)
            {
                double sum = 0;
                for (int i = 0; i < a.Length; i++) sum += Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b);
                return (float)(sum / (a.Length * 3 * 255));
            }
            float PairDifference(Color32[] pixels)
            {
                // Compare the two halves of a single frame: URP uses realtime time in Edit Mode.
                var left = new Color32[256 * 256];
                var right = new Color32[256 * 256];
                for (int y = 0; y < 256; y++)
                {
                    Array.Copy(pixels, y * 512, left, y * 256, 256);
                    Array.Copy(pixels, y * 512 + 256, right, y * 256, 256);
                }
                return Difference(left, right);
            }
            try
            {
                var result = StageStyleConverter.Apply(new[] { orb }, preset, scratch + "/Gpu");
                var materials = orb.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct().ToArray();
                check("GPU fixture styles both orb and aura", result.ChangedSlots == 2 && result.Errors.Count == 0);
                foreach (var material in materials) material.SetFloat("_VfxStyleStrength", 0);
                var neutral = Render();
                float neutralError = PairDifference(neutral);
                check("strength zero reproduces original GPU output (error " + neutralError + ")", neutralError < 0.015f);
                foreach (var material in materials) material.SetFloat("_VfxStyleStrength", 1);
                var graphic = Render();
                float graphicDifference = PairDifference(graphic);
                check("graphic style materially changes rendered output (difference " + graphicDifference + ")", graphicDifference > 0.025f);
                foreach (var material in materials) material.SetFloat("_VfxStyleStrength", 0.5f);
                var blended = Render();
                check("style strength changes visible output", Difference(graphic, blended) > 0.01f && Difference(neutral, blended) > 0.01f);
                check("rendered adapter shaders have no errors", materials.All(m => !ShaderUtil.ShaderHasError(m.shader)));
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(orb);
                Object.DestroyImmediate(reference);
            }
        }

        public static string Preview()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/09.VisualEffects/Orb/Prefabs/LightOrb_Gold.prefab");
            string path = StageVfxStylePreview.Create(prefab);
            return path;
        }

        public static string SaveVariant()
        {
            const string sourcePath = "Assets/09.VisualEffects/Orb/Prefabs/LightOrb_Gold.prefab";
            string sourceBefore = File.ReadAllText(sourcePath);
            var previous = SceneManager.GetActiveScene();
            var selected = Selection.objects;
            bool wasDirty = previous.isDirty;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var preset = StageStyleConverter.EnsureDefaultPresets().Single(p => p.IsVfx);
                var result = StageStyleConverter.Apply(new[] { instance }, preset, "Assets/06.Materials/VFX/Styling/Generated/LightOrb_Graphic");
                if (result.ChangedSlots != 2 || result.Errors.Count > 0) throw new InvalidOperationException(result.ToString());
                const string folder = "Assets/03.Prefabs/VFX/Styling";
                StageStyleConverter.EnsureFolder(folder);
                string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/LightOrb_Gold_Graphic.prefab");
                var variant = StageStyleConverter.SaveStyledPrefab(instance, path);
                if (PrefabUtility.GetPrefabAssetType(variant) != PrefabAssetType.Variant || File.ReadAllText(sourcePath) != sourceBefore)
                    throw new InvalidOperationException("Variant/source preservation failed.");
                return path;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(previous);
                Selection.objects = selected;
                if (previous.isDirty != wasDirty) throw new InvalidOperationException("Existing scene dirty state changed.");
            }
        }

        public static string Capture()
        {
            var scene = SceneManager.GetSceneByPath("Assets/01.Scenes/LookDevelopment/VfxGraphicComparison_LightOrb_Gold.unity");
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
                const string path = "Docs/StageMap/Builds/VfxStyle/graphic-comparison.png";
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

        [Serializable]
        private sealed class Report
        {
            public int count;
            public string[] checks;
        }
    }
}
