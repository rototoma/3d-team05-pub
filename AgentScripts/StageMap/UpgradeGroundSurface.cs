using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class UpgradeGroundSurface
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Output = "Assets/06.Materials/StageMap/GroundDetail";
        private const string Reports = "Docs/StageMap/Builds/GroundDetail";
        private const string Temporary = "Temp/GroundDetail";

        public static string Inspect()
        {
            var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Select(s => new { s.path, s.isDirty, active = s == SceneManager.GetActiveScene() });
            var grounds = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name.Contains("ContinuousGround")).Select(r => new { r.name, scene = r.gameObject.scene.path, material = AssetDatabase.GetAssetPath(r.sharedMaterial), bounds = r.bounds.ToString(), vertices = r.GetComponent<MeshFilter>().sharedMesh.vertexCount });
            return JsonConvert.SerializeObject(new { scenes, grounds, cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Select(c => new { c.name, scene = c.gameObject.scene.path, position = c.transform.position.ToString(), rotation = c.transform.eulerAngles.ToString(), c.fieldOfView }) });
        }

        private static MeshRenderer Ground()
        {
            return SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)).Single(r => r.name.Contains("ContinuousGround"));
        }

        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
            if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Expected the C scene.");
        }

        public static string Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Guard();
            Directory.CreateDirectory(Temporary);
            Directory.CreateDirectory(Reports);
            if (File.Exists(Temporary + "/contract.json")) throw new IOException("Ground detail baseline already exists; inspect before replacing.");
            string backup = Temporary + "/C-before-ground-detail-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Could not preserve the current scene.");
            File.WriteAllText(Temporary + "/contract.json", Contract());
            File.WriteAllText(Temporary + "/old-material.txt", AssetDatabase.GetAssetPath(Ground().sharedMaterial));
            var files = new SortedDictionary<string, string>();
            foreach (string folder in new[] { "Assets/02.Scripts", "Assets/05.Models/StageMap", "Assets/06.Materials/StageMap", "Assets/Settings", "Assets/11.DataTables" }.Where(Directory.Exists))
            {
                foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    string path = file.Replace('\\', '/');
                    if (!path.StartsWith(Output + "/", StringComparison.Ordinal)) files[path] = Hash(path);
                }
            }
            File.WriteAllText(Temporary + "/source-hashes.json", JsonConvert.SerializeObject(files));
            Capture("before");
            return JsonConvert.SerializeObject(new { backup, protectedFiles = files.Count, ground = Ground().name, material = AssetDatabase.GetAssetPath(Ground().sharedMaterial) });
        }

        public static string Apply()
        {
            Guard();
            if (!File.Exists(Temporary + "/contract.json")) throw new IOException("Prepare first.");
            if (File.Exists(Output + "/C_ForestFloor.mat")) throw new IOException("Material already exists; use Tune after inspection.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Output + "/ForestFloor_Albedo.png");
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Output + "/ForestFloor.shader");
            if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Forest floor shader has errors.");
            var renderer = Ground();
            var material = new Material(renderer.sharedMaterial) { name = "C_ForestFloor", shader = shader };
            material.SetTexture("_GroundDetailMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Output + "/ForestFloor_Albedo.png"));
            material.SetTexture("_SlopeDetailMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Textures/Cliffwall.png"));
            material.SetFloat("_SlopeTileSize", 5);
            material.SetColor("_SlopeSurfaceTint", new Color(0.75f, 0.85f, 0.78f));
            material.SetFloat("_GroundTileSize", 7.5f);
            material.SetFloat("_GroundDetailWeight", 0.88f);
            material.SetFloat("_GroundDetailBrightness", 1.45f);
            material.SetFloat("_GroundDetailContrast", 1.15f);
            material.SetFloat("_GroundMacroStrength", 0.18f);
            material.SetFloat("_GroundBumpStrength", 0.22f);
            material.SetFloat("_GroundFillStrength", 0.032f);
            material.SetFloat("_MossEmissionStrength", 0.035f);
            material.SetFloat("_StyleSaturation", 0.72f);
            AssetDatabase.CreateAsset(material, Output + "/C_ForestFloor.mat");
            AssetDatabase.SaveAssetIfDirty(material);
            Undo.RecordObject(renderer, "Improve C ground surface");
            renderer.sharedMaterial = material;
            EditorSceneManager.MarkSceneDirty(renderer.gameObject.scene);
            if (!EditorSceneManager.SaveScene(renderer.gameObject.scene)) throw new IOException("Scene save failed.");
            Capture("after");
            return Validate();
        }

        public static string Tune(float tileSize, float weight, float brightness, float bump)
        {
            Guard();
            var material = AssetDatabase.LoadAssetAtPath<Material>(Output + "/C_ForestFloor.mat");
            if (material == null || Ground().sharedMaterial != material) throw new InvalidOperationException("Ground material not applied.");
            material.SetFloat("_GroundTileSize", tileSize);
            material.SetFloat("_GroundDetailWeight", weight);
            material.SetFloat("_GroundDetailBrightness", brightness);
            material.SetFloat("_GroundBumpStrength", bump);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            Capture("after");
            return Validate();
        }

        public static string RefineSlopes()
        {
            Guard();
            AssetDatabase.ImportAsset(Output + "/ForestFloor.shader", ImportAssetOptions.ForceSynchronousImport);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Output + "/C_ForestFloor.mat");
            if (material == null || Ground().sharedMaterial != material) throw new InvalidOperationException("Ground material not applied.");
            material.SetTexture("_SlopeDetailMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Textures/Cliffwall.png"));
            material.SetFloat("_SlopeTileSize", 5);
            material.SetColor("_SlopeSurfaceTint", new Color(0.75f, 0.85f, 0.78f));
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            Capture("after");
            return Validate();
        }

        public static string Validate()
        {
            Guard();
            var files = JsonConvert.DeserializeObject<SortedDictionary<string, string>>(File.ReadAllText(Temporary + "/source-hashes.json"));
            var changed = files.Where(p => !File.Exists(p.Key) || Hash(p.Key) != p.Value).Select(p => p.Key).ToArray();
            var shader = Ground().sharedMaterial.shader;
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
            var report = new { scene = ScenePath, material = AssetDatabase.GetAssetPath(Ground().sharedMaterial), shader = shader.name, protectedFiles = files.Count, changedExistingFiles = changed, sceneComponentsPreserved = File.ReadAllText(Temporary + "/contract.json") == Contract(), shaderErrors = errors, applied = Ground().sharedMaterial.name == "C_ForestFloor" };
            File.WriteAllText(Reports + "/verification.json", JsonConvert.SerializeObject(report, Formatting.Indented));
            return JsonConvert.SerializeObject(report);
        }

        private static string Contract()
        {
            var ground = Ground();
            var scene = SceneManager.GetActiveScene();
            var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true))
                .Where(c => c != null && c != ground).OrderBy(c => c.GetInstanceID())
                .Select(c => new { id = c.GetInstanceID(), type = c.GetType().FullName, data = EditorJsonUtility.ToJson(c) }).ToArray();
            return JsonConvert.SerializeObject(new { components, sky = AssetDatabase.GetAssetPath(RenderSettings.skybox), RenderSettings.fog, fogColor = RenderSettings.fogColor.ToString("R"), RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, ambient = RenderSettings.ambientLight.ToString("R") });
        }

        private static void Capture(string prefix)
        {
            var source = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).First(c => c.CompareTag("MainCamera"));
            var go = new GameObject("TemporaryGroundReviewCamera", typeof(Camera), typeof(UniversalAdditionalCameraData));
            var camera = go.GetComponent<Camera>();
            camera.CopyFrom(source);
            EditorUtility.CopySerialized(source.GetUniversalAdditionalCameraData(), camera.GetUniversalAdditionalCameraData());
            camera.enabled = false;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(source.gameObject.scene);
            try
            {
                var views = new[] {
                    new { name = "start", position = new Vector3(0.85f, 2.6f, -38.4f), look = new Vector3(0, 1.4f, -22) },
                    new { name = "ground", position = new Vector3(-5, 3.2f, -24), look = new Vector3(1, 0.05f, -17) },
                    new { name = "ramp", position = new Vector3(-24, 6, -18), look = new Vector3(-16, 1, -7) },
                    new { name = "overview", position = new Vector3(0, 65, -48), look = new Vector3(0, 0, 0) }
                };
                foreach (var view in views)
                {
                    camera.orthographic = view.name == "overview";
                    if (camera.orthographic) camera.orthographicSize = 53;
                    camera.transform.position = view.position;
                    camera.transform.LookAt(view.look);
                    camera.fieldOfView = 60;
                    SaveFrame(camera, Reports + "/" + prefix + "-" + view.name + ".png");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        private static void SaveFrame(Camera camera, string path)
        {
            var hdr = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(1600, 900, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var target = camera.targetTexture;
            var active = RenderTexture.active;
            bool srgb = GL.sRGBWrite;
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = hdr;
                camera.aspect = 1600f / 900;
                camera.Render();
                GL.sRGBWrite = true;
                Graphics.Blit(hdr, ldr);
                RenderTexture.active = ldr;
                texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = target;
                RenderTexture.active = active;
                GL.sRGBWrite = srgb;
                RenderTexture.ReleaseTemporary(hdr);
                RenderTexture.ReleaseTemporary(ldr);
                Object.DestroyImmediate(texture);
            }
        }

        private static string Hash(string path)
        {
            using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
        }
    }
}
