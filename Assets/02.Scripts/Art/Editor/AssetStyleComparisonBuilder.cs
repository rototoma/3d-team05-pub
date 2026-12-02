using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Team05.StageMap.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.Art.Editor
{
    // Editor-only look development. Source prefabs, materials and import settings are never saved.
    public static class AssetStyleComparisonBuilder
    {
        private const string ScenePath = "Assets/01.Scenes/LookDevelopment/AssetStyleComparison.unity";
        private const string AssetRoot = "Assets/06.Materials/LookDevelopment/AssetStyleComparison";
        private const string ReportRoot = "Docs/Art/AssetStyleComparison";
        private const string ShaderName = "Team05/LookDevelopment/UnifiedToon";
        private const string Forest = "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env/";
        private static readonly string[] DetailedMaps = { "_BumpMap", "_NormalMap", "_MetallicGlossMap", "_SpecGlossMap", "_OcclusionMap", "_ParallaxMap", "_DetailAlbedoMap", "_DetailNormalMap" };
        private static readonly string[] SupportedShaders = { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Unlit", "Standard", "Standard (Specular setup)", "Unlit/Texture", "Unlit/Color", "Legacy Shaders/Diffuse" };

        private sealed class Sample
        {
            public string Name;
            public string Path;
            public int Role;
            public Vector3 Position;
            public float Height;

            public Sample(string name, string path, int role, Vector3 position, float height)
            {
                Name = name;
                Path = path;
                Role = role;
                Position = position;
                Height = height;
            }
        }

        [MenuItem("Tools/Team05/Asset Style Comparison/Build Comparison Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                throw new InvalidOperationException("Run in Edit Mode after compilation finishes.");
            }
            if (File.Exists(ScenePath) || AssetDatabase.IsValidFolder(AssetRoot + "/Generated"))
            {
                throw new IOException("Comparison already exists. Open its scene; existing work is never overwritten.");
            }
            var shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
            {
                throw new InvalidOperationException("UnifiedToon shader is unavailable or has compile errors.");
            }

            var samples = new[]
            {
                new Sample("Player", "Assets/05.Models/Player/Paladin WProp J Nordstrom.fbx", 2, new Vector3(-4, 0, -3), 2.2f),
                new Sample("Beholder", "Assets/05.Models/Monster/RPGMonsterPartnersPBRPolyart/Prefabs/Character/BeholderPolyartDefault.prefab", 2, new Vector3(0, 0, -3), 2f),
                new Sample("Slime", "Assets/05.Models/Monster/RPG Monster DUO PBR Polyart/Prefabs/PolyartDefault/SlimePolyart.prefab", 2, new Vector3(4, 0, -3), 1.4f),
                new Sample("Forest tree", Forest + "Tree/EA01_Env_Tree_01c_PRE.prefab", 4, new Vector3(-4, 0, 4), 5.3f),
                new Sample("Swamp tree", "Assets/EmaceArt/Swamp_Nature/Prefabs/Trees/EA_Swamp_tree9_PRE.prefab", 4, new Vector3(4, 0, 4), 5.3f),
                new Sample("Forest rock", Forest + "Rock/EA01_Env_Rock_01a_PRE.prefab", 1, new Vector3(-5.8f, 0, 0), 1.5f),
                new Sample("Necropoly rock", "Assets/EmaceArt/Necropoly/Prefabs/Environment/Stone/EA_Environment_Stone_01b_PRE.prefab", 1, new Vector3(5.8f, 0, 0), 1.5f)
            };
            foreach (var sample in samples)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(sample.Path) == null)
                {
                    throw new FileNotFoundException("Missing comparison sample", sample.Path);
                }
            }

            // Include dependency meta files to catch accidental importer or source changes.
            var sourcePaths = AssetDatabase.GetDependencies(samples.Select(s => s.Path).ToArray(), true)
                .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)).ToArray();
            var sourceHashes = sourcePaths.Concat(sourcePaths.Select(p => p + ".meta"))
                .Where(File.Exists).Distinct().ToDictionary(p => p, Hash);
            Directory.CreateDirectory("Temp/AssetStyleComparison");
            File.WriteAllText("Temp/AssetStyleComparison/source-hashes.json", Newtonsoft.Json.JsonConvert.SerializeObject(sourceHashes));
            var previousScene = SceneManager.GetActiveScene();
            var previousDirty = previousScene.isDirty;
            var previousRoots = previousScene.GetRootGameObjects().Select(EditorJsonUtility.ToJson).ToArray();
            Directory.CreateDirectory(ReportRoot);
            EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            EnsureFolder(AssetRoot + "/Generated");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                ConfigureLighting();
                var presets = CreatePresets();
                var materials = new Dictionary<string, Material>();
                var rows = new List<object>();
                var original = new GameObject("01_Original_Materials");
                var unified = new GameObject("02_Unified_Toon");
                original.transform.position = new Vector3(-11, 0, 0);
                unified.transform.position = new Vector3(11, 0, 0);
                var floorSource = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "NeutralGround_Source" };
                floorSource.SetColor("_BaseColor", new Color(0.32f, 0.38f, 0.32f));
                floorSource.SetFloat("_Smoothness", 0.05f);
                AssetDatabase.CreateAsset(floorSource, AssetRoot + "/NeutralGround_Source.mat");

                foreach (var group in new[] { original, unified })
                {
                    bool styled = group == unified;
                    var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    floor.name = "Ground";
                    floor.transform.SetParent(group.transform, false);
                    floor.transform.localPosition = new Vector3(0, -0.18f, 0);
                    floor.transform.localScale = new Vector3(18, 0.36f, 17);
                    floor.GetComponent<Renderer>().sharedMaterial = styled ? Convert(floorSource, 0, presets, shader, materials, rows) : floorSource;
                    foreach (var sample in samples)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(sample.Path), scene);
                        instance.name = sample.Name;
                        instance.transform.SetParent(group.transform, false);
                        instance.transform.localRotation = Quaternion.Euler(0, 180, 0);
                        foreach (var behaviour in instance.GetComponentsInChildren<Behaviour>(true))
                        {
                            behaviour.enabled = false;
                        }
                        foreach (var lod in instance.GetComponentsInChildren<LODGroup>(true)) lod.ForceLOD(0);
                        var bounds = BoundsOf(instance);
                        float scale = sample.Height / Mathf.Max(0.01f, bounds.size.y);
                        instance.transform.localScale *= scale;
                        bounds = BoundsOf(instance);
                        instance.transform.position += group.transform.position + sample.Position
                            - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                        if (styled)
                        {
                            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                            {
                                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Convert(m, sample.Role, presets, shader, materials, rows)).ToArray();
                                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                            }
                        }
                        Label(sample.Name, group.transform, sample.Position + new Vector3(0, 0.025f, -1.35f), 0.27f);
                    }
                    Label(styled ? "UNIFIED TOON" : "ORIGINAL MATERIALS", group.transform, new Vector3(0, 0.03f, -7), 0.65f);
                }

                var overview = CreateCamera("Main Camera - Comparison", scene, new Vector3(0, 24, -34), new Vector3(0, 1.5f, 0), true);
                overview.tag = "MainCamera";
                overview.orthographicSize = 12.8f;
                var shoulder = CreateCamera("Shoulder Preview - Unified", scene, new Vector3(7.85f, 2.6f, -6.4f), new Vector3(11, 1.8f, 1.5f), false);
                shoulder.enabled = false;
                shoulder.fieldOfView = 60;
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save comparison scene.");
                CaptureScene(scene);
                EditorSceneManager.SaveScene(scene);

                var changedSources = sourceHashes.Where(p => !File.Exists(p.Key) || Hash(p.Key) != p.Value).Select(p => p.Key).ToArray();
                bool previousScenePreserved = previousScene.isDirty == previousDirty
                    && previousScene.GetRootGameObjects().Select(EditorJsonUtility.ToJson).SequenceEqual(previousRoots);
                var shaderErrors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
                var report = new
                {
                    scene = ScenePath,
                    samples = samples.Select(s => new { s.Name, s.Path, previewHeight = s.Height }),
                    materialCount = materials.Count,
                    materials = rows,
                    sourceFilesChecked = sourceHashes.Count,
                    changedSources,
                    previousScenePreserved,
                    shaderErrors,
                    passed = changedSources.Length == 0 && previousScenePreserved && shaderErrors.Length == 0,
                    note = "Preview-only uniform scale; source meshes/normals unchanged. PBR normal/metallic/AO detail is intentionally omitted in cloned toon materials. Base maps/colors/UV and active emission maps are preserved. No color theme, outline, fog or bloom."
                };
                File.WriteAllText(ReportRoot + "/verification.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
                if (!report.passed) throw new InvalidOperationException("Comparison verification failed; inspect verification.json.");
                Selection.activeGameObject = unified;
                if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Frame(new Bounds(new Vector3(0, 2, 0), new Vector3(42, 8, 20)), false);
                Debug.Log("Asset style comparison complete: " + ScenePath);
            }
            finally
            {
                // Leave the user's original scene active so its dirty state and lighting remain intact.
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
            }
        }

        [MenuItem("Tools/Team05/Asset Style Comparison/Refresh Preview Captures %#F8")]
        public static void RefreshCaptures()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            var previous = SceneManager.GetActiveScene();
            bool wasDirty = previous.isDirty;
            string[] previousRoots = previous.GetRootGameObjects().Select(EditorJsonUtility.ToJson).ToArray();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                foreach (var label in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TextMesh>(true)))
                {
                    label.transform.localScale = Vector3.one * 0.15f;
                }
                // Volumes are selected by layer independently of scene culling. Reserve a
                // numeric layer only inside this comparison scene, without editing TagManager.
                foreach (var volume in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Volume>(true)))
                {
                    volume.gameObject.layer = 31;
                }
                foreach (var camera in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)))
                {
                    camera.GetUniversalAdditionalCameraData().volumeLayerMask = 1 << 31;
                }
                CaptureScene(scene);
                EditorSceneManager.SaveScene(scene);
                if (previous != scene && (previous.isDirty != wasDirty || !previous.GetRootGameObjects().Select(EditorJsonUtility.ToJson).SequenceEqual(previousRoots)))
                {
                    throw new InvalidOperationException("The previously active scene changed during capture.");
                }
                Debug.Log("Comparison captures refreshed. Original scene preserved.");
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }

        private static void CaptureScene(Scene scene)
        {
            // A camera's scene property alone does not isolate every URP culling path.
            ulong mask = EditorSceneManager.CalculateAvailableSceneCullingMask();
            EditorSceneManager.SetSceneCullingMask(scene, mask);
            var roots = scene.GetRootGameObjects();
            var original = roots.Single(r => r.name == "01_Original_Materials");
            var cameras = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).ToArray();
            foreach (var camera in cameras) camera.overrideSceneCullingMask = mask;
            var overview = cameras.Single(c => c.orthographic);
            var shoulder = cameras.Single(c => !c.orthographic);
            Vector3 overviewPosition = overview.transform.position;
            Vector3 shoulderPosition = shoulder.transform.position;
            float size = overview.orthographicSize;
            bool originalActive = original.activeSelf;
            try
            {
                original.SetActive(true);
                Capture(overview, ReportRoot + "/comparison.png", 2200, 1100);
                Capture(shoulder, ReportRoot + "/shoulder-unified.png", 1600, 900);
                shoulder.transform.position += new Vector3(-22, 0, 0);
                Capture(shoulder, ReportRoot + "/shoulder-original.png", 1600, 900);
                original.SetActive(false);
                overview.transform.position += new Vector3(11, 0, 0);
                overview.orthographicSize = 9;
                Capture(overview, ReportRoot + "/unified.png", 1600, 1000);
            }
            finally
            {
                overview.transform.position = overviewPosition;
                overview.orthographicSize = size;
                shoulder.transform.position = shoulderPosition;
                original.SetActive(originalActive);
                EditorSceneManager.SetSceneCullingMask(scene, SceneCullingMasks.DefaultSceneCullingMask);
                foreach (var camera in cameras) camera.overrideSceneCullingMask = 0;
                SceneView.RepaintAll();
            }
        }

        private static StageStylePreset[] CreatePresets()
        {
            EnsureFolder(AssetRoot + "/Presets");
            return Enumerable.Range(0, 5).Select(i =>
            {
                var preset = ScriptableObject.CreateInstance<StageStylePreset>();
                preset.ConfigureDefault(i);
                preset.name = ((StageStyleRole)i).ToString();
                AssetDatabase.CreateAsset(preset, AssetRoot + "/Presets/" + preset.name + ".asset");
                return preset;
            }).ToArray();
        }

        private static Material Convert(Material source, int role, StageStylePreset[] presets, Shader shader, Dictionary<string, Material> cache, List<object> rows)
        {
            if (source == null) throw new InvalidOperationException("A sample contains an empty material slot.");
            if (!SupportedShaders.Contains(source.shader.name)) throw new InvalidOperationException("Review custom source shader before converting: " + source.shader.name);
            if (source.renderQueue >= 3000 || Read(source, "_Surface", 0) > 0.5f || Read(source, "_Mode", 0) >= 2)
            {
                throw new InvalidOperationException("Transparent material needs a separate style: " + source.name);
            }
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long localId);
            string key = guid + "_" + localId + "_" + role;
            if (cache.TryGetValue(key, out var existing)) return existing;
            var material = new Material(shader) { name = source.name + "_" + (StageStyleRole)role };
            string baseProperty = source.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            CopyTexture(source, baseProperty, material, "_BaseMap");
            Color baseColor = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
            material.SetColor("_BaseColor", baseColor);
            bool emission = source.IsKeywordEnabled("_EMISSION");
            material.SetColor("_EmissionColor", emission && source.HasProperty("_EmissionColor") ? source.GetColor("_EmissionColor") : Color.black);
            if (emission) CopyTexture(source, "_EmissionMap", material, "_EmissionMap");
            bool cutout = source.IsKeywordEnabled("_ALPHATEST_ON") || Read(source, "_AlphaClip", 0) > 0.5f || Mathf.Approximately(Read(source, "_Mode", 0), 1);
            material.SetFloat("_AlphaClip", cutout ? 1 : 0);
            material.SetFloat("_Cutoff", Read(source, "_Cutoff", 0.5f));
            material.SetFloat("_Cull", Read(source, "_Cull", 2));
            if (cutout) material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
            material.renderQueue = cutout ? 2450 : 2000;
            material.enableInstancing = true;
            presets[role].ApplyTo(material);
            string folder = AssetRoot + "/Generated/" + (StageStyleRole)role;
            EnsureFolder(folder);
            string path = folder + "/" + key + ".mat";
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssetIfDirty(material);
            bool identityPreserved = material.GetColor("_BaseColor") == baseColor
                && material.GetTexture("_BaseMap") == source.GetTexture(baseProperty)
                && material.GetTextureScale("_BaseMap") == source.GetTextureScale(baseProperty)
                && material.GetTextureOffset("_BaseMap") == source.GetTextureOffset(baseProperty);
            if (!identityPreserved) throw new InvalidOperationException("Base map/color/UV changed unexpectedly: " + source.name);
            rows.Add(new { source = AssetDatabase.GetAssetPath(source), target = path, role = ((StageStyleRole)role).ToString(), identityPreserved, cutout, emissionMapPreserved = emission && source.HasProperty("_EmissionMap") && source.GetTexture("_EmissionMap") != null, omittedMaps = DetailedMaps.Where(p => source.HasProperty(p) && source.GetTexture(p) != null).ToArray(), sourceMetallic = Read(source, "_Metallic", 0) });
            cache.Add(key, material);
            return material;
        }

        private static void ConfigureLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.53f, 0.55f, 0.58f);
            RenderSettings.ambientIntensity = 1;
            RenderSettings.fog = false;
            var sun = new GameObject("03_Neutral_Key_Light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color.white;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48, -35, 0);
            RenderSettings.sun = sun;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "NeutralComparisonVolume";
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
            var adjustments = profile.Add<ColorAdjustments>(true);
            adjustments.postExposure.value = 0;
            adjustments.contrast.value = 0;
            adjustments.saturation.value = 0;
            AssetDatabase.CreateAsset(profile, AssetRoot + "/NeutralComparisonVolume.asset");
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            var volume = new GameObject("04_Neutral_Global_Volume", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100;
            volume.gameObject.layer = 31;
            volume.sharedProfile = profile;
        }

        private static Camera CreateCamera(string name, Scene scene, Vector3 position, Vector3 lookAt, bool orthographic)
        {
            var camera = new GameObject(name, typeof(Camera)).GetComponent<Camera>();
            camera.scene = scene;
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            camera.orthographic = orthographic;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 150;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.15f, 0.18f);
            camera.allowHDR = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.GetUniversalAdditionalCameraData().volumeLayerMask = 1 << 31;
            camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            return camera;
        }

        private static void Capture(Camera camera, string path, int width, int height)
        {
            var hdr = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            bool previousSrgb = GL.sRGBWrite;
            try
            {
                camera.targetTexture = hdr;
                camera.aspect = (float)width / height;
                camera.Render();
                GL.sRGBWrite = true;
                Graphics.Blit(hdr, ldr);
                RenderTexture.active = ldr;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                GL.sRGBWrite = previousSrgb;
                camera.targetTexture = previousTarget;
                camera.ResetAspect();
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(hdr);
                RenderTexture.ReleaseTemporary(ldr);
                Object.DestroyImmediate(texture);
            }
        }

        private static void Label(string text, Transform parent, Vector3 position, float size)
        {
            var label = new GameObject(text + " Label", typeof(TextMesh)).GetComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.transform.localScale = Vector3.one * 0.15f;
            label.transform.localRotation = Quaternion.Euler(90, 0, 0);
            label.text = text;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = size;
            label.fontSize = 64;
            label.color = new Color(0.88f, 0.92f, 0.94f);
        }

        private static Bounds BoundsOf(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("No mesh renderers: " + instance.name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static float Read(Material material, string property, float fallback)
        {
            return material.HasProperty(property) ? material.GetFloat(property) : fallback;
        }

        private static void CopyTexture(Material source, string sourceProperty, Material target, string targetProperty)
        {
            if (!source.HasProperty(sourceProperty)) return;
            target.SetTexture(targetProperty, source.GetTexture(sourceProperty));
            target.SetTextureScale(targetProperty, source.GetTextureScale(sourceProperty));
            target.SetTextureOffset(targetProperty, source.GetTextureOffset(sourceProperty));
        }

        private static string Hash(string path)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
