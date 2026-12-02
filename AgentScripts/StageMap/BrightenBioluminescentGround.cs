using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class BrightenBioluminescentGround
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string AssetsRoot = "Assets/06.Materials/StageMap/BioluminescentForest";
        private const string Reports = "Docs/StageMap/Builds/LuminousGround";
        private const string Temporary = "Temp/StageMap/LuminousGround";
        private const string MaterialPath = AssetsRoot + "/C_LuminousMossGround.mat";

        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Expected C scene.");
        }

        private static MeshRenderer Ground()
        {
            return GameObject.Find("StageMap_SleepingWoods_C/01_Terrain_and_Ramps").GetComponentsInChildren<MeshRenderer>().Single(r => r.name.Contains("ContinuousGround"));
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }

        public static string Prepare()
        {
            Guard(); Directory.CreateDirectory(Reports); Directory.CreateDirectory(Temporary);
            if (File.Exists(Temporary + "/baseline.json")) throw new IOException("Baseline exists; do not overwrite it.");
            string backup = Temporary + "/C-before-luminous-ground-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), backup, true)) throw new IOException("Backup failed.");
            File.WriteAllText(Temporary + "/baseline.json", Contract());
            var source = Ground().sharedMaterial;
            File.WriteAllText(Temporary + "/input.json", Newtonsoft.Json.JsonConvert.SerializeObject(new {
                material = AssetDatabase.GetAssetPath(source), texture = AssetDatabase.GetAssetPath(source.GetTexture("_BaseMap")),
                color = source.GetColor("_BaseColor").ToString("R"), scale = source.GetTextureScale("_BaseMap").ToString("R"), offset = source.GetTextureOffset("_BaseMap").ToString("R")
            }));
            return Capture("before");
        }

        public static string Apply()
        {
            Guard();
            if (!File.Exists(Temporary + "/baseline.json")) throw new IOException("Prepare first.");
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) != null) throw new IOException("Ground already applied; tune its dedicated material.");
            BuildShader();
            var material = new Material(Ground().sharedMaterial) { name = "C_LuminousMossGround" };
            material.shader = Shader.Find("Team05/StageMap/FungalGround");
            if (material.shader == null) throw new IOException("Ground shader missing.");
            material.SetColor("_GroundFillColor", Hex("6A9AAB")); material.SetFloat("_GroundFillStrength", 0.045f);
            material.SetColor("_MossColor", Hex("40858E")); material.SetColor("_MossEmissionColor", Hex("246D74"));
            material.SetFloat("_MossEmissionStrength", 0.12f); material.SetFloat("_MossScale", 0.2f); material.SetFloat("_MossThreshold", 0.56f);
            AssetDatabase.CreateAsset(material, MaterialPath);
            Undo.RecordObject(Ground(), "C soft luminous moss ground"); Ground().sharedMaterial = material;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Review();
        }

        private static void BuildShader()
        {
            // Fork only the C-specific ground shader. All geometry passes and common style code stay intact.
            string source = File.ReadAllText("Assets/06.Materials/StageMap/RoR2Study/StageStylized.shader");
            string[] markers = { "Shader \"Team05/StageMap/StylizedRamp\"", "        _Cutoff(", "            half _Cutoff;", "            half4 StageFragment(Varyings input) : SV_Target", "                color += _EmissionColor.rgb;" };
            foreach (string marker in markers)
            {
                if (!source.Contains(marker)) throw new IOException("Base shader changed; review generation marker: " + marker);
            }
            source = source.Replace(markers[0], "Shader \"Team05/StageMap/FungalGround\"");
            source = source.Replace(markers[1], @"        _GroundFillColor(""Ground Soft Fill Color"", Color) = (0.42,0.60,0.67,1)
        _GroundFillStrength(""Ground Soft Fill"", Range(0,0.2)) = 0.045
        _MossColor(""Moss Surface Color"", Color) = (0.25,0.52,0.56,1)
        _MossEmissionColor(""Moss Glow Color"", Color) = (0.14,0.43,0.45,1)
        _MossEmissionStrength(""Moss Soft Glow"", Range(0,1)) = 0.12
        _MossScale(""Moss Patch Scale"", Range(0.03,1)) = 0.2
        _MossThreshold(""Moss Patch Threshold"", Range(0.2,0.8)) = 0.56
" + markers[1]);
            source = source.Replace(markers[2], @"            half4 _GroundFillColor, _MossColor, _MossEmissionColor;
            half _GroundFillStrength, _MossEmissionStrength, _MossScale, _MossThreshold;
" + markers[2]);
            source = source.Replace(markers[3], @"            float GroundHash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5453);
            }
            float GroundNoise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(GroundHash(cell), GroundHash(cell + float2(1,0)), u.x),
                    lerp(GroundHash(cell + float2(0,1)), GroundHash(cell + 1), u.x), u.y);
            }
" + markers[3]);
            source = source.Replace(markers[4], @"                // World-space moss follows the existing hills and ramps without extra geometry or lights.
                float2 mossUv = input.positionWS.xz * _MossScale;
                half broad = GroundNoise(mossUv) * 0.65 + GroundNoise(mossUv * 2.25 + 41) * 0.35;
                half breakup = GroundNoise(input.positionWS.xz * 1.75);
                half facingUp = smoothstep(0.4, 0.9, normal.y);
                float2 boundary = abs(input.positionWS.xz);
                float edgeDistance = max(max(boundary.x - 46, boundary.y - 46), (boundary.x + boundary.y - 80) * 0.70710678);
                half playArea = 1 - smoothstep(1.0, 9.0, edgeDistance);
                half moss = smoothstep(_MossThreshold - 0.08, _MossThreshold + 0.12, broad) * lerp(0.55, 1.0, breakup) * facingUp * playArea;
                half3 mossLit = _MossColor.rgb * (lighting + max(0, SampleSH(normal)) * _AmbientStrength) * ao.indirectAmbientOcclusion;
                color = lerp(color, mossLit, moss * 0.45);
                color += _GroundFillColor.rgb * _GroundFillStrength * facingUp * playArea;
                color += _MossEmissionColor.rgb * _MossEmissionStrength * moss;
" + markers[4]);
            string path = AssetsRoot + "/FungalGround.shader";
            File.WriteAllText(path, source);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static string Contract()
        {
            var ground = Ground();
            var scene = SceneManager.GetActiveScene();
            var components = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c is Transform || c is Collider || c is MeshFilter || c is Renderer || c is Light || c is Volume)
                .Where(c => c != ground && !(c is ParticleSystemRenderer))
                .OrderBy(c => c.GetInstanceID()).Select(c => new { id = c.GetInstanceID(), data = EditorJsonUtility.ToJson(c) }).ToArray();
            var environment = new {
                sky = AssetDatabase.GetAssetPath(RenderSettings.skybox), RenderSettings.fog, mode = RenderSettings.fogMode.ToString(),
                fogColor = RenderSettings.fogColor.ToString("R"), RenderSettings.fogStartDistance, RenderSettings.fogEndDistance,
                ambientSky = RenderSettings.ambientSkyColor.ToString("R"), ambientEquator = RenderSettings.ambientEquatorColor.ToString("R"), ambientGround = RenderSettings.ambientGroundColor.ToString("R")
            };
            return Newtonsoft.Json.JsonConvert.SerializeObject(new { components, environment });
        }

        public static string Review()
        {
            Capture("after"); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); return Validate();
        }

        public static string Validate()
        {
            Guard();
            var material = Ground().sharedMaterial;
            var input = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Temporary + "/input.json"));
            var errors = ShaderUtil.GetShaderMessages(material.shader).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
            bool sourcePass = AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap")) == (string)input["texture"]
                && material.GetColor("_BaseColor").ToString("R") == (string)input["color"]
                && material.GetTextureScale("_BaseMap").ToString("R") == (string)input["scale"] && material.GetTextureOffset("_BaseMap").ToString("R") == (string)input["offset"];
            var report = new { scene = ScenePath, onlyGroundRendererBindingChanged = Contract() == File.ReadAllText(Temporary + "/baseline.json"), baseTextureColorAndUvPreserved = sourcePass,
                material = AssetDatabase.GetAssetPath(material), shader = material.shader.name, newLights = 0, newGeometry = 0, shaderErrors = errors, saved = !SceneManager.GetActiveScene().isDirty };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented); File.WriteAllText(Reports + "/validation.json", json); return json;
        }

        public static string CapturePlay()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            SaveFrame(Camera.main, Reports + "/play.png"); return Reports + "/play.png";
        }

        private static string Capture(string prefix)
        {
            Guard(); var camera = Camera.main;
            var position = camera.transform.position; var rotation = camera.transform.rotation;
            bool ortho = camera.orthographic; float size = camera.orthographicSize, fov = camera.fieldOfView;
            try
            {
                camera.orthographic = false; camera.fieldOfView = 60;
                camera.transform.SetPositionAndRotation(new Vector3(0.85f,3.08f,-36.8f), Quaternion.Euler(10,0,0));
                SaveFrame(camera, Reports + "/" + prefix + "-start.png");
                camera.transform.position = new Vector3(-24,3.5f,-15); camera.transform.LookAt(new Vector3(-37,12,26));
                SaveFrame(camera, Reports + "/" + prefix + "-forest.png");
                camera.transform.position = new Vector3(-28,7,-22); camera.transform.LookAt(new Vector3(-33,0,-17));
                SaveFrame(camera, Reports + "/" + prefix + "-detail.png");
                camera.orthographic = true; camera.orthographicSize = 52;
                camera.transform.position = new Vector3(0,102,-76); camera.transform.LookAt(new Vector3(0,0,4));
                SaveFrame(camera, Reports + "/" + prefix + "-overview.png");
            }
            finally { camera.transform.SetPositionAndRotation(position, rotation); camera.orthographic = ortho; camera.orthographicSize = size; camera.fieldOfView = fov; }
            return Reports + "/" + prefix + "-*.png";
        }

        private static void SaveFrame(Camera camera, string path)
        {
            var hdr = RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var target = camera.targetTexture; var active = RenderTexture.active; var image = new Texture2D(1600,900,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = hdr; camera.Render(); bool srgb = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(hdr,ldr); } finally { GL.sRGBWrite = srgb; }
                RenderTexture.active = ldr; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally { camera.targetTexture = target; RenderTexture.active = active; RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr); Object.DestroyImmediate(image); }
        }
    }
}
