using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    // Scene-only art experiment. Never edits source pack materials, geometry, navigation or PC_RPAsset.
    public static class ApplyStageStylizedLook
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string RootName = "StageMap_SleepingWoods_C";
        private const string ArtRoot = "Assets/06.Materials/StageMap/RoR2Study";
        private const string ReportRoot = "Docs/StageMap/Builds/RoR2Study";
        private const string BackupPath = "Temp/StageMap/RoR2Study/Test_Stage_Map_C-before-style.unity";

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        private static GameObject Root()
        {
            if (SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("Open the C scene first: " + ScenePath);
            return GameObject.Find(RootName) ?? throw new InvalidOperationException("C map root missing.");
        }

        public static string Prepare()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var root = Root();
            Directory.CreateDirectory(Path.GetDirectoryName(BackupPath));
            Directory.CreateDirectory(ReportRoot);
            if (File.Exists(BackupPath)) throw new IOException("A pre-style backup already exists. Inspect before replacing it.");
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), BackupPath, true))
                throw new IOException("Could not preserve original scene.");
            File.WriteAllText("Temp/StageMap/RoR2Study/baseline-contract.json", Contract(root));
            return Capture("before");
        }

        public static string Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var root = Root();
            if (!File.Exists(BackupPath)) throw new IOException("Run Prepare before Apply.");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ArtRoot + "/StageStylized.shader");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("Stylized shader unavailable.");
            if (ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Shader has compile errors.");

            int changed = 0;
            var copies = new Dictionary<Material, Material>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || AssetDatabase.GetAssetPath(source).StartsWith(ArtRoot + "/")) continue;
                    if (!copies.TryGetValue(source, out var copy))
                    {
                        copy = CreateMaterial(source, shader);
                        copies.Add(source, copy);
                    }
                    materials[i] = copy;
                    changed++;
                }
                Undo.RecordObject(renderer, "Stage C stylized materials");
                renderer.sharedMaterials = materials;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }

            var sun = RenderSettings.sun;
            Undo.RecordObject(sun, "Stage C directional light");
            Undo.RecordObject(sun.transform, "Stage C sun direction");
            sun.color = Hex("F6F4D2");
            sun.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(43, -38, 0);
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("638C9D");
            RenderSettings.ambientEquatorColor = Hex("355E70");
            RenderSettings.ambientGroundColor = Hex("192A41");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("668D91");
            RenderSettings.fogStartDistance = 24;
            RenderSettings.fogEndDistance = 145;
            var sky = LoadOrCreate(ArtRoot + "/C_Atmosphere.mat", Shader.Find("Team05/StageMap/AtmosphereSky"));
            sky.SetColor("_Zenith", Hex("28536D"));
            sky.SetColor("_Horizon", Hex("A1C9BF"));
            sky.SetColor("_Ground", Hex("507A80"));
            sky.SetColor("_SunColor", Hex("F5EDBC"));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            foreach (var volume in root.GetComponentsInChildren<Volume>(true))
            {
                Undo.RecordObject(volume, "Stage C isolated post processing");
                volume.sharedProfile = CreateProfile(volume.sharedProfile);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            var report = Validate();
            return Newtonsoft.Json.JsonConvert.SerializeObject(new { changedMaterialSlots = changed, clonedMaterials = copies.Count, report });
        }

        private static Material CreateMaterial(Material source, Shader shader)
        {
            string path = ArtRoot + "/C_" + source.name.Replace('/', '_') + ".mat";
            bool transparent = source.HasProperty("_Surface") && source.GetFloat("_Surface") > 0.5f;
            var material = LoadOrCreate(path, transparent ? source.shader : shader);
            if (transparent)
            {
                material.CopyPropertiesFromMaterial(source);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.14f, 0.08f, 0.28f, 0.22f));
                EditorUtility.SetDirty(material);
                return material;
            }

            Texture texture = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : null;
            bool ground = source.name.Contains("Ground");
            bool atlas = source.name.Contains("Colorsheet");
            bool gold = source.name.Contains("Gold");
            bool player = source.name.Contains("Player");
            if (texture != null && (atlas || ground)) texture = Recolor(texture, ground, atlas);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", texture != null ? Color.white : source.GetColor("_BaseColor"));
            material.SetColor("_ShadowColor", Hex(ground ? "354C64" : "293B5D"));
            material.SetColor("_LightColor", Hex("E3EACA"));
            material.SetFloat("_ShadeThreshold", ground ? 0.38f : 0.18f);
            material.SetFloat("_ShadeSoftness", ground ? 0.16f : 0.09f);
            material.SetFloat("_Midtone", 0.52f);
            material.SetFloat("_AmbientStrength", 0.2f);
            material.SetColor("_RimColor", Hex("79B9B4"));
            material.SetFloat("_RimStrength", ground ? 0 : 0.065f);
            material.SetFloat("_RimPower", 5);
            material.SetColor("_EmissionColor", Color.black);
            if (gold)
            {
                material.SetColor("_BaseColor", Hex("FFD76F"));
                material.SetColor("_EmissionColor", Hex("FFC84F").linear * 1.6f);
                material.SetColor("_RimColor", Hex("FFE9A0"));
                material.SetFloat("_RimStrength", 0.8f);
            }
            if (player)
            {
                material.SetColor("_BaseColor", Hex("35596E"));
                material.SetColor("_RimColor", Hex("8DE7E0"));
                material.SetFloat("_RimStrength", 0.65f);
                material.SetFloat("_RimPower", 3.5f);
                material.SetColor("_ShadowColor", Hex("253B66"));
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreate(string path, Shader shader)
        {
            if (shader == null) throw new InvalidOperationException("Missing shader for " + path);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            return material;
        }

        private static Texture Recolor(Texture source, bool ground, bool atlas)
        {
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            string path = ArtRoot + (ground ? "/C_Ground_Palette.png" : "/C_Forest_Palette.png");
            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                pixels.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                var colors = pixels.GetPixels();
                for (int i = 0; i < colors.Length; i++)
                {
                    var original = colors[i];
                    Color.RGBToHSV(original, out float h, out float s, out float v);
                    Color target;
                    if (ground)
                    {
                        float pathWeight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.77f, 1.08f, original.r / Mathf.Max(0.01f, original.g)));
                        var moss = Color.Lerp(Hex("465E39"), Hex("748854"), Mathf.InverseLerp(0.2f, 0.55f, v));
                        var earth = Color.Lerp(Hex("687355"), Hex("929C72"), Mathf.InverseLerp(0.2f, 0.55f, v));
                        target = Color.Lerp(moss, earth, pathWeight * 0.8f);
                    }
                    else if (h > 0.16f && h < 0.46f && s > 0.22f)
                    {
                        target = Color.HSVToRGB(Mathf.Lerp(0.23f, 0.31f, Mathf.InverseLerp(0.16f, 0.46f, h)), Mathf.Clamp(s * 0.82f, 0.3f, 0.68f), Mathf.Clamp(v * 0.85f + 0.04f, 0.08f, 0.82f));
                    }
                    else if (s < 0.25f)
                        target = Color.Lerp(Hex("203246"), Hex("849CA1"), Mathf.Pow(v, 0.85f));
                    else if (h < 0.16f)
                        target = Color.Lerp(Hex("242E35"), Hex("9B9667"), v);
                    else target = Color.HSVToRGB(h, s * 0.78f, v * 0.9f);
                    target.a = original.a;
                    colors[i] = target;
                }
                pixels.SetPixels(colors);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(pixels);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = atlas ? FilterMode.Point : FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static VolumeProfile CreateProfile(VolumeProfile source)
        {
            const string path = ArtRoot + "/C_Atmosphere_Profile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                foreach (var component in source.components)
                {
                    var copy = Object.Instantiate(component);
                    copy.name = component.name;
                    profile.components.Add(copy);
                    AssetDatabase.AddObjectToAsset(copy, profile);
                }
            }
            if (!profile.TryGet<ColorAdjustments>(out var colors)) colors = profile.Add<ColorAdjustments>();
            colors.postExposure.Override(0.25f);
            colors.contrast.Override(12);
            colors.saturation.Override(3);
            colors.colorFilter.Override(Color.white);
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.22f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.55f);
            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            foreach (var component in profile.components) EditorUtility.SetDirty(component);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static string Hierarchy(Transform t)
        {
            return t.parent == null ? t.name : Hierarchy(t.parent) + "/" + t.name;
        }

        private static string Contract(GameObject root)
        {
            var colliders = root.GetComponentsInChildren<Collider>(true).Select(c => new {
                path = Hierarchy(c.transform), type = c.GetType().Name, c.enabled, c.isTrigger,
                position = new[] { c.transform.position.x, c.transform.position.y, c.transform.position.z },
                scale = new[] { c.transform.lossyScale.x, c.transform.lossyScale.y, c.transform.lossyScale.z },
                rotation = new[] { c.transform.rotation.x, c.transform.rotation.y, c.transform.rotation.z, c.transform.rotation.w },
                json = EditorJsonUtility.ToJson(c)
            }).OrderBy(c => c.path).ToArray();
            var meshes = root.GetComponentsInChildren<MeshFilter>(true).Select(m => new {
                path = Hierarchy(m.transform), mesh = AssetDatabase.GetAssetPath(m.sharedMesh),
                vertices = m.sharedMesh == null ? 0 : m.sharedMesh.vertexCount
            }).OrderBy(m => m.path).ToArray();
            using (var sha = SHA256.Create())
            {
                var nav = "Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C.asset";
                string navHash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(nav)));
                return Newtonsoft.Json.JsonConvert.SerializeObject(new { colliders, meshes, navHash });
            }
        }

        public static string Capture(string prefix)
        {
            Root();
            Directory.CreateDirectory(ReportRoot);
            var camera = Camera.main;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            bool ortho = camera.orthographic;
            float size = camera.orthographicSize;
            float fov = camera.fieldOfView;
            try
            {
                camera.orthographic = false;
                camera.fieldOfView = 60;
                camera.transform.SetPositionAndRotation(new Vector3(0.85f, 3.08f, -36.8f), Quaternion.Euler(10, 0, 0));
                SaveFrame(camera, ReportRoot + "/" + prefix + "-shoulder.png");
                camera.transform.position = new Vector3(-25, 7, 31);
                camera.transform.LookAt(new Vector3(8, 1.3f, 10));
                SaveFrame(camera, ReportRoot + "/" + prefix + "-highground.png");
                camera.orthographic = true;
                camera.orthographicSize = 58;
                camera.transform.position = new Vector3(0, 102, -76);
                camera.transform.LookAt(new Vector3(0, 0, 4));
                SaveFrame(camera, ReportRoot + "/" + prefix + "-overview.png");
            }
            finally
            {
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.orthographic = ortho;
                camera.orthographicSize = size;
                camera.fieldOfView = fov;
            }
            return ReportRoot + "/" + prefix + "-*.png";
        }

        private static void SaveFrame(Camera camera, string path)
        {
            var rt = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
            }
        }

        public static string Validate()
        {
            var root = Root();
            string baseline = File.ReadAllText("Temp/StageMap/RoR2Study/baseline-contract.json");
            var shaders = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.shader).Concat(new[] { RenderSettings.skybox.shader }).Distinct().ToArray();
            var errors = shaders.SelectMany(s => ShaderUtil.GetShaderMessages(s)).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
            var shader = Shader.Find("Team05/StageMap/StylizedRamp");
            var report = new {
                scene = ScenePath, Application.isPlaying,
                geometryAndCollisionUnchanged = baseline == Contract(root),
                shaderErrors = errors,
                shaders = shaders.Select(s => new { s.name, s.isSupported }).ToArray(),
                passes = Enumerable.Range(0, shader.passCount).Select(i => shader.FindPassTagValue(i, new ShaderTagId("LightMode")).name).ToArray(),
                materials = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(AssetDatabase.GetAssetPath).Distinct().ToArray(),
                pipeline = AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline)
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(ReportRoot + "/validation.json", json);
            return json;
        }

        public static string Polish()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            Root();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { ArtRoot }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader.name != "Team05/StageMap/StylizedRamp") continue;
                material.SetColor("_ShadowColor", Hex(material.name.Contains("Ground") ? "8196B2" : "7189B0"));
                material.SetFloat("_AmbientStrength", 0.32f);
                if (material.name.Contains("Gold"))
                {
                    material.SetColor("_EmissionColor", Hex("FFB83F").linear * 0.5f);
                    material.SetFloat("_RimStrength", 1.2f);
                }
                EditorUtility.SetDirty(material);
            }
            RenderSettings.fogStartDistance = 30;
            RenderSettings.fogEndDistance = 155;
            var sky = RenderSettings.skybox;
            sky.SetColor("_Zenith", Hex("377596") * 1.2f);
            sky.SetColor("_Horizon", Hex("BDE5D7") * 1.3f);
            EditorUtility.SetDirty(sky);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ArtRoot + "/C_Atmosphere_Profile.asset");
            if (profile.TryGet<ColorAdjustments>(out var color))
            {
                color.postExposure.Override(0.55f);
                color.contrast.Override(7);
                EditorUtility.SetDirty(color);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Capture("after");
        }

        public static async Task<string> PlayCheck()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Run in Play Mode.");
            var root = Root();
            var player = root.transform.Find("09_MapPreview_Player");
            var movement = player.GetComponent<Team05.StageMap.StageMapPreviewRig>();
            var rig = Camera.main.GetComponent<Team05.StageMap.StageMapThirdPersonCamera>();
            var previousKeyboard = Keyboard.current;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            bool originalRunInBackground = Application.runInBackground;
            try
            {
                Application.runInBackground = true;
                keyboard.MakeCurrent();
                movement.ResetPreview();
                await Task.Delay(200);
                var initial = player.position;
                var initialCamera = Camera.main.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                await Task.Delay(650);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(120);
                float moved = Vector3.Distance(initial, player.position);
                float followed = Vector3.Distance(initialCamera, Camera.main.transform.position);
                bool grounded = player.GetComponent<CharacterController>().isGrounded;
                bool shoulder = rig.Style == Team05.StageMap.StageMapThirdPersonCamera.ViewStyle.OverShoulder && !Camera.main.orthographic;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                await Task.Delay(120);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(80);
                bool overview = rig.IsOverview && Camera.main.orthographic;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                await Task.Delay(120);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(80);
                bool restored = !rig.IsOverview && !Camera.main.orthographic;
                movement.ResetPreview();
                await Task.Delay(150);
                SaveFrame(Camera.main, ReportRoot + "/play-shoulder.png");
                var errors = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.shader).Distinct().SelectMany(ShaderUtil.GetShaderMessages).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
                var result = new { shoulder, movedMeters = moved, moved = moved > 1, cameraFollowedMeters = followed, cameraFollowed = followed > 0.5f, grounded, overview, restored, shaderErrors = errors };
                string json = Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(ReportRoot + "/play-check.json", json);
                return json;
            }
            finally
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.RemoveDevice(keyboard);
                if (previousKeyboard != null) previousKeyboard.MakeCurrent();
                movement.ResetPreview();
                Application.runInBackground = originalRunInBackground;
            }
        }
    }
}
