using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    // Atmosphere only. No style-converter, object-material, texture, collider or navigation edits.
    public static class ApplyDarkFantasyAtmosphere
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string AssetRoot = "Assets/06.Materials/StageMap/DarkFantasyAtmosphere";
        private const string ReportRoot = "Docs/StageMap/Builds/DarkFantasyAtmosphere";
        private const string TempRoot = "Temp/StageMap/DarkFantasyAtmosphere";
        private static readonly string[] ProtectedFolders = {
            "Assets/02.Scripts/Stage/Editor/Styling", "Assets/02.Scripts/Stage/Preview",
            "Assets/06.Materials/StageMap/RoR2Study", "Assets/06.Materials/StageMap/Styling",
            "Assets/05.Models/StageMap/SleepingWoods", "Assets/11.DataTables/StageMap/SleepingWoods",
            "Assets/Settings", "Assets/Free Slash VFX", "Assets/06.Materials/Player", "Assets/03.Prefabs/Player"
        };

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }

        private static void Guard()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Edit Mode only.");
            if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Expected C scene.");
        }

        public static string Prepare()
        {
            Guard();
            Directory.CreateDirectory(ReportRoot);
            Directory.CreateDirectory(TempRoot);
            if (File.Exists(TempRoot + "/baseline.json")) throw new IOException("Baseline already exists; inspect before replacing.");
            string backup = TempRoot + "/C-before-atmosphere-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), backup, true)) throw new IOException("Scene backup failed.");
            File.WriteAllText(TempRoot + "/baseline.json", Contract());
            File.WriteAllText(ReportRoot + "/before-settings.json", Settings());
            return Capture("before");
        }

        public static string Apply()
        {
            Guard();
            if (!File.Exists(TempRoot + "/baseline.json")) throw new IOException("Prepare first.");
            EnsureFolder(AssetRoot);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(AssetRoot + "/C_NightSky.mat");
            if (sky == null)
            {
                sky = new Material(RenderSettings.skybox) { name = "C_NightSky" };
                AssetDatabase.CreateAsset(sky, AssetRoot + "/C_NightSky.mat");
            }
            sky.SetColor("_Zenith", Hex("111E34"));
            sky.SetColor("_Horizon", Hex("708695"));
            sky.SetColor("_Ground", Hex("263B4C"));
            sky.SetColor("_SunColor", Hex("6F8BA5") * 0.2f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            var sun = RenderSettings.sun;
            Undo.RecordObject(sun, "Dark fantasy moonlight");
            Undo.RecordObject(sun.transform, "Dark fantasy moon direction");
            sun.color = Hex("CBD4E7");
            sun.intensity = 1.02f;
            sun.transform.rotation = Quaternion.Euler(38, -42, 0);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.9f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("63788D");
            RenderSettings.ambientEquatorColor = Hex("3F5265");
            RenderSettings.ambientGroundColor = Hex("253549");
            RenderSettings.reflectionIntensity = 0.35f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("4D6271");
            RenderSettings.fogStartDistance = 24;
            RenderSettings.fogEndDistance = 120;

            var atmosphere = GameObject.Find("StageMap_SleepingWoods_C/08_Atmosphere").transform;
            var fillTransform = atmosphere.Find("Atmosphere_ReadabilityFill");
            Light fill;
            if (fillTransform == null)
            {
                var fillObject = new GameObject("Atmosphere_ReadabilityFill");
                fillObject.transform.SetParent(atmosphere, false);
                Undo.RegisterCreatedObjectUndo(fillObject, "Atmosphere readability fill");
                fill = fillObject.AddComponent<Light>();
            }
            else fill = fillTransform.GetComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = Hex("9CACBA");
            fill.intensity = 0.12f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(64, 145, 0);

            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (volume.gameObject.scene.path != ScenePath) continue;
                string path = AssetRoot + "/C_DarkFantasy_Profile.asset";
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
                if (profile == null)
                {
                    profile = ScriptableObject.CreateInstance<VolumeProfile>();
                    profile.name = "C_DarkFantasy_Profile";
                    AssetDatabase.CreateAsset(profile, path);
                    foreach (var component in volume.sharedProfile.components)
                    {
                        var copy = Object.Instantiate(component);
                        copy.name = component.name;
                        profile.components.Add(copy);
                        AssetDatabase.AddObjectToAsset(copy, profile);
                    }
                }
                var colors = Component<ColorAdjustments>(profile);
                colors.postExposure.Override(0.15f);
                colors.contrast.Override(10);
                colors.saturation.Override(-8);
                colors.colorFilter.Override(Color.white);
                var bloom = Component<Bloom>(profile);
                bloom.threshold.Override(1.1f);
                bloom.intensity.Override(0.32f);
                bloom.scatter.Override(0.55f);
                bloom.tint.Override(Color.white);
                var tone = Component<Tonemapping>(profile);
                tone.mode.Override(TonemappingMode.ACES);
                var vignette = Component<Vignette>(profile);
                vignette.color.Override(Hex("030810"));
                vignette.intensity.Override(0.15f);
                vignette.smoothness.Override(0.4f);
                var grading = Component<ShadowsMidtonesHighlights>(profile);
                grading.shadows.Override(new Vector4(0.9f, 0.97f, 1.08f, 0));
                grading.midtones.Override(new Vector4(0.97f, 1, 1.03f, 0));
                grading.highlights.Override(new Vector4(1, 1, 1, 0));
                grading.shadowsStart.Override(0);
                grading.shadowsEnd.Override(0.3f);
                grading.highlightsStart.Override(0.65f);
                grading.highlightsEnd.Override(1);
                foreach (var component in profile.components)
                {
                    if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(component))) AssetDatabase.AddObjectToAsset(component, profile);
                    EditorUtility.SetDirty(component);
                }
                EditorUtility.SetDirty(profile);
                Undo.RecordObject(volume, "C scene atmosphere profile");
                volume.sharedProfile = profile;
                AssetDatabase.SaveAssetIfDirty(profile);
            }
            AssetDatabase.SaveAssetIfDirty(sky);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Settings();
        }

        private static T Component<T>(VolumeProfile profile) where T : VolumeComponent
        {
            return profile.TryGet<T>(out var component) ? component : profile.Add<T>();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            if (parent != "Assets") EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static string Contract()
        {
            var scene = SceneManager.GetActiveScene();
            var components = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c is Renderer || c is Collider || c is MeshFilter)
                .OrderBy(c => c.GetInstanceID()).Select(c => new { id = c.GetInstanceID(), data = EditorJsonUtility.ToJson(c) }).ToArray();
            var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
            using (var hash = SHA256.Create())
            {
                foreach (var folder in ProtectedFolders.Where(Directory.Exists))
                foreach (var path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Where(p => !p.EndsWith(".log", StringComparison.OrdinalIgnoreCase)))
                    files[path.Replace('\\', '/')] = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
            }
            return Newtonsoft.Json.JsonConvert.SerializeObject(new { components, files });
        }

        private static string Settings()
        {
            var light = RenderSettings.sun;
            return Newtonsoft.Json.JsonConvert.SerializeObject(new {
                scene = SceneManager.GetActiveScene().path,
                sky = AssetDatabase.GetAssetPath(RenderSettings.skybox),
                sun = new { light.intensity, color = light.color.ToString(), rotation = light.transform.eulerAngles.ToString(), light.shadowStrength },
                ambient = new { sky = RenderSettings.ambientSkyColor.ToString(), equator = RenderSettings.ambientEquatorColor.ToString(), ground = RenderSettings.ambientGroundColor.ToString() },
                fog = new { RenderSettings.fog, mode = RenderSettings.fogMode.ToString(), color = RenderSettings.fogColor.ToString(), start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance },
                profiles = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).Select(v => AssetDatabase.GetAssetPath(v.sharedProfile)).ToArray()
            }, Newtonsoft.Json.Formatting.Indented);
        }

        public static string Capture(string prefix)
        {
            Guard();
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
                camera.orthographic = false;
                camera.transform.position = new Vector3(0, 4, -29);
                camera.transform.LookAt(new Vector3(0, 1.4f, -14));
                var samples = ContrastSamples();
                try { SaveFrame(camera, ReportRoot + "/" + prefix + "-contrast-samples.png"); }
                finally
                {
                    var materials = samples.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct().ToArray();
                    Object.DestroyImmediate(samples);
                    foreach (var material in materials) Object.DestroyImmediate(material);
                }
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

        public static string CaptureBefore()
        {
            Guard();
            var sky = RenderSettings.skybox;
            var sun = RenderSettings.sun;
            var sunColor = sun.color;
            float intensity = sun.intensity, shadow = sun.shadowStrength;
            var rotation = sun.transform.rotation;
            var ambientSky = RenderSettings.ambientSkyColor;
            var ambientEquator = RenderSettings.ambientEquatorColor;
            var ambientGround = RenderSettings.ambientGroundColor;
            var fogColor = RenderSettings.fogColor;
            float fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance;
            var volumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            var profiles = volumes.Select(v => v.sharedProfile).ToArray();
            var fill = GameObject.Find("StageMap_SleepingWoods_C/08_Atmosphere/Atmosphere_ReadabilityFill").GetComponent<Light>();
            bool fillEnabled = fill.enabled;
            try
            {
                // Recorded pre-task C setup; read the original sky/profile without editing them.
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/06.Materials/StageMap/RoR2Study/C_Atmosphere.mat");
                sun.color = Hex("F6F4D2"); sun.intensity = 1.25f; sun.shadowStrength = 1;
                sun.transform.rotation = Quaternion.Euler(43, -38, 0);
                RenderSettings.ambientSkyColor = Hex("638C9D");
                RenderSettings.ambientEquatorColor = Hex("355E70");
                RenderSettings.ambientGroundColor = Hex("192A41");
                RenderSettings.fogColor = Hex("668D91");
                RenderSettings.fogStartDistance = 30; RenderSettings.fogEndDistance = 155;
                foreach (var volume in volumes) volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/06.Materials/StageMap/RoR2Study/C_Atmosphere_Profile.asset");
                fill.enabled = false;
                return Capture("before");
            }
            finally
            {
                RenderSettings.skybox = sky;
                sun.color = sunColor; sun.intensity = intensity; sun.shadowStrength = shadow; sun.transform.rotation = rotation;
                RenderSettings.ambientSkyColor = ambientSky;
                RenderSettings.ambientEquatorColor = ambientEquator;
                RenderSettings.ambientGroundColor = ambientGround;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
                for (int i = 0; i < volumes.Length; i++) volumes[i].sharedProfile = profiles[i];
                fill.enabled = fillEnabled;
            }
        }

        // Temporary gold/violet contrast gauges, not gameplay VFX and never saved into the scene.
        private static GameObject ContrastSamples()
        {
            var root = new GameObject("Temporary_Contrast_Samples") { hideFlags = HideFlags.HideAndDontSave };
            var positions = new[] { new Vector3(-3, 1.6f, -15), new Vector3(3, 1.6f, -15) };
            var colors = new[] { new Color(5, 2.6f, 0.2f), new Color(2.5f, 0.2f, 5) };
            for (int i = 0; i < 2; i++)
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.SetColor("_BaseColor", colors[i]);
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.transform.SetParent(root.transform);
                sphere.transform.position = positions[i];
                sphere.transform.localScale = Vector3.one * 0.36f;
                Object.DestroyImmediate(sphere.GetComponent<Collider>());
                sphere.GetComponent<Renderer>().sharedMaterial = material;
                var halo = new GameObject("Ring").AddComponent<LineRenderer>();
                halo.transform.SetParent(root.transform);
                halo.sharedMaterial = material;
                halo.positionCount = 65;
                halo.widthMultiplier = 0.04f;
                halo.numCornerVertices = 2;
                for (int j = 0; j < 65; j++)
                {
                    float angle = j * Mathf.PI * 2 / 64;
                    halo.SetPosition(j, positions[i] + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.62f);
                }
            }
            return root;
        }

        private static void SaveFrame(Camera camera, string path)
        {
            // Keep HDR until bloom/tone mapping, then convert to an sRGB PNG target.
            var rt = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(1600, 900, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                bool srgb = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(rt, ldr); }
                finally { GL.sRGBWrite = srgb; }
                RenderTexture.active = ldr;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                RenderTexture.ReleaseTemporary(ldr);
                Object.DestroyImmediate(image);
            }
        }

        public static string Validate()
        {
            Guard();
            var rendererMaterials = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
            var errors = rendererMaterials.Select(m => m.shader).Concat(new[] { RenderSettings.skybox.shader }).Distinct().SelectMany(ShaderUtil.GetShaderMessages).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
            var report = new {
                scene = ScenePath,
                stylersMaterialsGeometryAndNavigationUnchanged = File.ReadAllText(TempRoot + "/baseline.json") == Contract(),
                shaderErrors = errors,
                contrastSamplesRemoved = GameObject.Find("Temporary_Contrast_Samples") == null,
                saved = !SceneManager.GetActiveScene().isDirty
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(ReportRoot + "/validation.json", json);
            File.WriteAllText(ReportRoot + "/after-settings.json", Settings());
            return json;
        }

        public static async Task<string> PlayCheck()
        {
            if (!Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("Run in C scene Play Mode.");
            await Task.Delay(250);
            var camera = Camera.main;
            SaveFrame(camera, ReportRoot + "/play-shoulder.png");
            var stack = VolumeManager.instance.stack;
            var color = stack.GetComponent<ColorAdjustments>();
            var bloom = stack.GetComponent<Bloom>();
            var player = GameObject.Find("StageMap_SleepingWoods_C/09_MapPreview_Player");
            var controller = player.GetComponent<CharacterController>();
            var report = new {
                scene = ScenePath, Application.isPlaying,
                hdr = camera.allowHDR,
                postProcessing = camera.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing,
                playerGrounded = controller.isGrounded,
                sky = AssetDatabase.GetAssetPath(RenderSettings.skybox),
                bloomIntensity = bloom.intensity.value, bloomThreshold = bloom.threshold.value,
                exposure = color.postExposure.value, saturation = color.saturation.value,
                lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Select(l => new { l.name, l.intensity }).ToArray()
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(ReportRoot + "/play-check.json", json);
            return json;
        }
    }
}
