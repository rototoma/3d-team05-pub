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
    public static class RefineLowPolyGround
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Output = "Assets/06.Materials/StageMap/LowPolyGround";
        private const string Reports = "Docs/StageMap/Builds/LowPolyGround";
        private const string Temporary = "Temp/LowPolyGround";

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
            if (File.Exists(Output + "/C_LowPolyGround.mat")) throw new IOException("Low-poly surface already exists; inspect before applying again.");
            BakeDesignMask();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Output + "/LowPolyForestGround.shader");
            if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Low-poly surface shader failed.");
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/06.Materials/StageMap/ReadabilityLighting/C_TerrainReadability.mat");
            var material = new Material(source) { name = "C_LowPolyGround", shader = shader };
            material.SetTexture("_SurfaceDesignMask", AssetDatabase.LoadAssetAtPath<Texture2D>(Output + "/C_UniqueGroundDesign.png"));
            material.SetVector("_SurfaceDesignRect", new Vector4(-88, -88, 176, 176));
            material.SetColor("_SoilSurfaceColor", new Color(0.46f, 0.42f, 0.31f));
            material.SetColor("_MossSurfaceColor", new Color(0.29f, 0.47f, 0.31f));
            material.SetColor("_PebbleSurfaceColor", new Color(0.58f, 0.58f, 0.48f));
            material.SetFloat("_SurfaceDesignWeight", 0.88f);
            material.SetFloat("_FacetStrength", 0.22f);
            material.SetFloat("_GroundFillStrength", 0.04f);
            material.SetFloat("_MossEmissionStrength", 0.025f);
            material.SetFloat("_TerrainEdgeStrength", 0.065f);
            material.SetFloat("_StyleSaturation", 0.62f);
            AssetDatabase.CreateAsset(material, Output + "/C_LowPolyGround.mat");
            AssetDatabase.SaveAssetIfDirty(material);
            var ground = Ground();
            Undo.RecordObject(ground, "Match C ground to low-poly assets");
            ground.sharedMaterial = material;
            EditorSceneManager.MarkSceneDirty(ground.gameObject.scene);
            if (!EditorSceneManager.SaveScene(ground.gameObject.scene)) throw new IOException("Scene save failed.");
            Capture("after");
            return Validate();
        }

        public static string PolishPalette()
        {
            Guard();
            BakeDesignMask();
            var material = AssetDatabase.LoadAssetAtPath<Material>(Output + "/C_LowPolyGround.mat");
            if (material == null || Ground().sharedMaterial != material) throw new InvalidOperationException("Low-poly ground not applied.");
            material.SetColor("_SoilSurfaceColor", new Color(0.46f, 0.42f, 0.31f));
            material.SetColor("_MossSurfaceColor", new Color(0.29f, 0.47f, 0.31f));
            material.SetColor("_PebbleSurfaceColor", new Color(0.58f, 0.58f, 0.48f));
            material.SetFloat("_SurfaceDesignWeight", 0.88f);
            material.SetFloat("_FacetStrength", 0.22f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            Capture("after");
            return Validate();
        }

        private static uint Mix(uint value)
        {
            value ^= value >> 16;
            value *= 0x7feb352d;
            value ^= value >> 15;
            value *= 0x846ca68b;
            return value ^ (value >> 16);
        }

        private static float Random(int x, int z, uint seed)
        {
            return (Mix(unchecked((uint)x * 374761393u + (uint)z * 668265263u + seed)) & 0xffffff) / 16777215f;
        }

        private static float Smooth(float low, float high, float value)
        {
            float t = Mathf.Clamp01((value - low) / (high - low));
            return t * t * (3 - 2 * t);
        }

        private static void BakeDesignMask()
        {
            const int resolution = 2048;
            const float extent = 176;
            var pixels = new Color32[resolution * resolution];
            // Cache irregular cell centres once. Every cell has a stable distinct value;
            // neither the colour layout nor the stamps repeat over this terrain.
            const int grid = 30;
            var centers = new Vector3[grid, grid];
            for (int z = 0; z < grid; z++)
            {
                for (int x = 0; x < grid; x++)
                {
                    int cellX = x - 15, cellZ = z - 15;
                    centers[x, z] = new Vector3((cellX + Random(cellX, cellZ, 173)) * 7.5f, (cellZ + Random(cellX, cellZ, 397)) * 7.5f, Random(cellX, cellZ, 659));
                }
            }
            for (int z = 0; z < resolution; z++)
            {
                float wz = (z + 0.5f) / resolution * extent - 88;
                for (int x = 0; x < resolution; x++)
                {
                    float wx = (x + 0.5f) / resolution * extent - 88;
                    float warpX = wx + (Mathf.PerlinNoise(wx * 0.045f + 31, wz * 0.045f + 17) - 0.5f) * 3;
                    float warpZ = wz + (Mathf.PerlinNoise(wx * 0.045f + 13, wz * 0.045f + 53) - 0.5f) * 3;
                    int gx = Mathf.FloorToInt(warpX / 7.5f) + 15;
                    int gz = Mathf.FloorToInt(warpZ / 7.5f) + 15;
                    float nearest = float.MaxValue;
                    Vector3 chosen = Vector3.zero;
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            var center = centers[Mathf.Clamp(gx + dx, 0, grid - 1), Mathf.Clamp(gz + dz, 0, grid - 1)];
                            float distance = (warpX - center.x) * (warpX - center.x) + (warpZ - center.y) * (warpZ - center.y);
                            if (distance < nearest) { nearest = distance; chosen = center; }
                        }
                    }
                    float broad = Mathf.PerlinNoise(wx * 0.038f + 17, wz * 0.038f + 41);
                    float breakup = Mathf.PerlinNoise(wx * 0.13f + 61, wz * 0.13f + 23);
                    float clearing = 1 - Smooth(5, 13, new Vector2(wx, wz).magnitude);
                    clearing = Mathf.Max(clearing, 1 - Smooth(3, 8, new Vector2(wx, wz + 34).magnitude));
                    float moss = Smooth(0.47f, 0.69f, broad + (breakup - 0.5f) * 0.16f) * (1 - clearing * 0.8f) * 0.75f;
                    float chip = 0;
                    if (chosen.z < 0.3f)
                    {
                        float angle = chosen.z / 0.3f * Mathf.PI * 2;
                        float dx = wx - chosen.x, dz = wz - chosen.y;
                        float u = dx * Mathf.Cos(angle) + dz * Mathf.Sin(angle);
                        float v = -dx * Mathf.Sin(angle) + dz * Mathf.Cos(angle);
                        float shape = Mathf.Max(Mathf.Abs(u) * 0.85f + Mathf.Abs(v) * 1.4f, Mathf.Abs(u + v) * 0.8f);
                        chip = shape < 0.45f + chosen.z * 1.3f ? 1 : 0;
                    }
                    pixels[z * resolution + x] = new Color(moss, 0.22f + chosen.z * 0.56f, chip, clearing);
                }
            }
            var scene = SceneManager.GetActiveScene();
            var anchors = new List<Vector3>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!PrefabUtility.IsAnyPrefabInstanceRoot(transform.gameObject)) continue;
                    string path = Hierarchy(transform);
                    if (!path.Contains("/03_Forest/") && !path.Contains("/04_Rocks_and_Ground_Dressing/")) continue;
                    var renderers = transform.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length == 0) continue;
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                    float radius = Mathf.Clamp((bounds.size.x + bounds.size.z) * 0.22f, 0.8f, 3);
                    anchors.Add(new Vector3(bounds.center.x, bounds.center.z, radius));
                }
            }
            foreach (var anchor in anchors)
            {
                int minX = Mathf.Clamp(Mathf.FloorToInt((anchor.x - anchor.z + 88) / extent * resolution), 0, resolution - 1);
                int maxX = Mathf.Clamp(Mathf.CeilToInt((anchor.x + anchor.z + 88) / extent * resolution), 0, resolution - 1);
                int minZ = Mathf.Clamp(Mathf.FloorToInt((anchor.y - anchor.z + 88) / extent * resolution), 0, resolution - 1);
                int maxZ = Mathf.Clamp(Mathf.CeilToInt((anchor.y + anchor.z + 88) / extent * resolution), 0, resolution - 1);
                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float wx = (x + 0.5f) / resolution * extent - 88, wz = (z + 0.5f) / resolution * extent - 88;
                        float distance = new Vector2(wx - anchor.x, wz - anchor.y).magnitude;
                        float moss = (1 - Smooth(anchor.z * 0.35f, anchor.z, distance)) * 0.72f;
                        int index = z * resolution + x;
                        var pixel = pixels[index];
                        pixel.r = (byte)Mathf.Max(pixel.r, Mathf.RoundToInt(moss * 255));
                        pixels[index] = pixel;
                    }
                }
            }
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(Output + "/C_UniqueGroundDesign.png", texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(Output + "/C_UniqueGroundDesign.png", ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Output + "/C_UniqueGroundDesign.png");
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = resolution;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            File.WriteAllText(Reports + "/design.json", JsonConvert.SerializeObject(new { resolution, worldRect = new[] { -88, -88, 176, 176 }, anchors = anchors.Count, repeatedAlbedo = false, channels = "R moss / G broad facet / B sparse stone chip / A clearing" }, Formatting.Indented));
        }

        private static string Hierarchy(Transform transform)
        {
            return transform.parent == null ? transform.name : Hierarchy(transform.parent) + "/" + transform.name;
        }

        public static string Validate()
        {
            Guard();
            var files = JsonConvert.DeserializeObject<SortedDictionary<string, string>>(File.ReadAllText(Temporary + "/source-hashes.json"));
            var changed = files.Where(p => !File.Exists(p.Key) || Hash(p.Key) != p.Value).Select(p => p.Key).ToArray();
            var shader = Ground().sharedMaterial.shader;
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
            var report = new { scene = ScenePath, material = AssetDatabase.GetAssetPath(Ground().sharedMaterial), shader = shader.name, protectedFiles = files.Count, changedExistingFiles = changed, sceneComponentsPreserved = File.ReadAllText(Temporary + "/contract.json") == Contract(), shaderErrors = errors, applied = Ground().sharedMaterial.name == "C_LowPolyGround" };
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
                    new { name = "close", position = new Vector3(-8, 1.3f, -25), look = new Vector3(-3, 0.05f, -21) },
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
