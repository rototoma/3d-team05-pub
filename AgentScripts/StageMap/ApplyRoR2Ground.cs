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
    public static class ApplyRoR2Ground
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Output = "Assets/06.Materials/StageMap/RoR2Ground";
        private const string Reports = "Docs/StageMap/Builds/RoR2Ground";
        private const string Temporary = "Temp/RoR2Ground";
        private const string GrassRoot = "RoR2GroundGrass_C";
        private const string ModelRoot = "Assets/05.Models/StageMap/RoR2Ground";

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
            if (File.Exists(Output + "/C_RoR2Ground.mat") || GameObject.Find(GrassRoot) != null) throw new IOException("RoR2 ground already exists; inspect before applying again.");
            BakeSplat();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Output + "/RoR2InspiredGround.shader");
            var grassShader = AssetDatabase.LoadAssetAtPath<Shader>(Output + "/RoR2GroundGrass.shader");
            foreach (var item in new[] { shader, grassShader })
            {
                if (item == null || !item.isSupported || ShaderUtil.ShaderHasError(item)) throw new InvalidOperationException("Ground/grass shader failed.");
            }
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/06.Materials/StageMap/ReadabilityLighting/C_TerrainReadability.mat");
            var material = new Material(source) { name = "C_RoR2Ground", shader = shader };
            material.SetTexture("_GroundSplat", AssetDatabase.LoadAssetAtPath<Texture2D>(Output + "/C_GroundSplat.png"));
            material.SetVector("_GroundSplatRect", new Vector4(-88, -88, 176, 176));
            material.SetColor("_GrassSurfaceColor", new Color(0.46f, 0.60f, 0.35f));
            material.SetColor("_EarthSurfaceColor", new Color(0.38f, 0.42f, 0.36f));
            material.SetColor("_RockSurfaceColor", new Color(0.28f, 0.37f, 0.44f));
            material.SetFloat("_GrassCoverageBias", 0.10f);
            material.SetFloat("_SurfaceDetailStrength", 0.06f);
            material.SetFloat("_GroundFillStrength", 0.035f);
            material.SetFloat("_MossEmissionStrength", 0);
            material.SetFloat("_TerrainEdgeStrength", 0.03f);
            material.SetFloat("_RaisedSurfaceLift", 0.012f);
            material.SetFloat("_StyleSaturation", 0.82f);
            AssetDatabase.CreateAsset(material, Output + "/C_RoR2Ground.mat");
            AssetDatabase.SaveAssetIfDirty(material);
            var grassMaterial = new Material(grassShader) { name = "C_RoR2Grass", enableInstancing = true };
            grassMaterial.SetColor("_BaseColor", new Color(0.49f, 0.64f, 0.37f));
            grassMaterial.SetColor("_StyleTint", source.GetColor("_StyleTint"));
            grassMaterial.SetColor("_ShadowColor", new Color(0.28f, 0.34f, 0.34f));
            grassMaterial.SetColor("_LightColor", new Color(0.95f, 0.98f, 0.88f));
            grassMaterial.SetFloat("_ShadeThreshold", 0.18f);
            grassMaterial.SetFloat("_ShadeSoftness", 0.16f);
            grassMaterial.SetFloat("_Midtone", 0.65f);
            grassMaterial.SetFloat("_AmbientStrength", 0.45f);
            grassMaterial.SetFloat("_RimStrength", 0);
            grassMaterial.SetFloat("_StyleSaturation", 0.82f);
            grassMaterial.SetFloat("_Cull", 0);
            AssetDatabase.CreateAsset(grassMaterial, Output + "/C_RoR2Grass.mat");
            AssetDatabase.SaveAssetIfDirty(grassMaterial);
            Undo.RecordObject(Ground(), "Apply RoR2-inspired ground");
            Ground().sharedMaterial = material;
            BuildGrass(grassMaterial);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene())) throw new IOException("Scene save failed.");
            Capture("after");
            return Validate();
        }

        public static string Polish()
        {
            Guard();
            AssetDatabase.ImportAsset(Output + "/RoR2InspiredGround.shader", ImportAssetOptions.ForceSynchronousImport);
            var material = Ground().sharedMaterial;
            if (material.name != "C_RoR2Ground") throw new InvalidOperationException("Expected the RoR2 ground material.");
            material.SetColor("_EarthSurfaceColor", new Color(0.38f, 0.42f, 0.36f));
            material.SetFloat("_GrassCoverageBias", 0.10f);
            material.SetFloat("_SurfaceDetailStrength", 0.06f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            BuildGrass(AssetDatabase.LoadAssetAtPath<Material>(Output + "/C_RoR2Grass.mat"));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Capture("after");
            return Validate();
        }

        private static float Smooth(float low, float high, float value)
        {
            float t = Mathf.Clamp01((value - low) / (high - low));
            return t * t * (3 - 2 * t);
        }

        private static float Coverage(float x, float z)
        {
            float broad = Mathf.PerlinNoise(x * 0.047f + 31, z * 0.047f + 71);
            float edges = Mathf.PerlinNoise(x * 0.31f + 51, z * 0.31f + 17);
            float grass = Smooth(0.36f, 0.65f, broad + (edges - 0.5f) * 0.20f);
            float center = 1 - Smooth(5.5f, 10, new Vector2(x, z).magnitude);
            float start = 1 - Smooth(3.5f, 7, new Vector2(x, z + 34).magnitude);
            float route = (1 - Smooth(2.8f, 5.2f, Mathf.Abs(x))) * (1 - Smooth(0, 7, z)) * Smooth(-39, -33, z);
            return grass * (1 - Mathf.Max(Mathf.Max(center, start), route) * 0.72f);
        }

        private static void BakeSplat()
        {
            const int size = 2048;
            var pixels = new Color32[size * size];
            for (int z = 0; z < size; z++)
            {
                float wz = (z + 0.5f) / size * 176 - 88;
                for (int x = 0; x < size; x++)
                {
                    float wx = (x + 0.5f) / size * 176 - 88;
                    float grass = Coverage(wx, wz);
                    float rock = Smooth(0.58f, 0.76f, Mathf.PerlinNoise(wx * 0.16f + 9, wz * 0.16f + 21)) * (1 - grass);
                    float fine = Mathf.PerlinNoise(wx * 1.25f + 41, wz * 1.25f + 13);
                    pixels[z * size + x] = new Color(grass, rock, fine, 1);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false, true);
            try { texture.SetPixels32(pixels); texture.Apply(); File.WriteAllBytes(Output + "/C_GroundSplat.png", texture.EncodeToPNG()); }
            finally { Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(Output + "/C_GroundSplat.png", ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Output + "/C_GroundSplat.png");
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static void BuildGrass(Material material)
        {
            var collider = Ground().GetComponent<Collider>();
            if (collider == null) throw new InvalidOperationException("Terrain collider required for grass placement.");
            var random = new System.Random(7331);
            float Next(float min, float max) { return min + (float)random.NextDouble() * (max - min); }
            var positions = new List<Vector3>[8];
            for (int i = 0; i < positions.Length; i++) positions[i] = new List<Vector3>();
            var obstacles = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Collider>(true)).Where(c => c != collider && !c.isTrigger && c.enabled).ToArray();
            int tufts = 0;
            for (float z = -43; z <= 43; z += 0.95f)
            {
                for (float x = -43; x <= 43; x += 0.95f)
                {
                    float wx = x + Next(-0.40f, 0.40f), wz = z + Next(-0.40f, 0.40f);
                    if (Mathf.Abs(wx) + Mathf.Abs(wz) > 75 || Coverage(wx, wz) < 0.48f) continue;
                    if (new Vector2(wx, wz).magnitude < 8.5f || new Vector2(wx, wz + 34).magnitude < 5) continue;
                    if (Mathf.Abs(wx) < 3.7f && wz < 5) continue;
                    if (Mathf.PerlinNoise(wx * 0.25f + 5, wz * 0.25f + 49) < 0.49f) continue;
                    if (!collider.Raycast(new Ray(new Vector3(wx, 50, wz), Vector3.down), out var hit, 100) || hit.normal.y < 0.90f) continue;
                    if (obstacles.Any(c => c.bounds.SqrDistance(hit.point + Vector3.up * 0.25f) < 0.16f)) continue;
                    int sector = (wx < 0 ? 0 : 1) + (wz < 0 ? 0 : 2) + (Mathf.Abs(wx) > 23 ? 4 : 0);
                    positions[sector].Add(hit.point + Vector3.up * 0.015f);
                    tufts++;
                }
            }
            var root = GameObject.Find(GrassRoot);
            if (root == null)
            {
                root = new GameObject(GrassRoot);
                Undo.RegisterCreatedObjectUndo(root, "Add low grass silhouettes");
            }
            int totalVertices = 0, triangles = 0, chunks = 0;
            for (int sector = 0; sector < positions.Length; sector++)
            {
                if (positions[sector].Count == 0) continue;
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var colors = new List<Color>();
                var indices = new List<int>();
                foreach (var position in positions[sector])
                {
                    int blades = random.Next(4, 7);
                    for (int blade = 0; blade < blades; blade++)
                    {
                        float angle = Next(0, Mathf.PI * 2);
                        var right = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        var facing = new Vector3(-right.z, 0, right.x);
                        var origin = position + new Vector3(Next(-0.20f, 0.20f), 0, Next(-0.20f, 0.20f));
                        float height = Next(0.30f, 0.58f), width = Next(0.012f, 0.026f);
                        var bend = facing * Next(-0.08f, 0.08f);
                        int start = vertices.Count;
                        vertices.Add(origin - right * width);
                        vertices.Add(origin + right * width);
                        vertices.Add(origin + Vector3.up * height * 0.58f - right * width * 0.58f + bend * 0.45f);
                        vertices.Add(origin + Vector3.up * height * 0.58f + right * width * 0.58f + bend * 0.45f);
                        vertices.Add(origin + Vector3.up * height + bend);
                        float tone = Next(0.82f, 1);
                        for (int v = 0; v < 5; v++)
                        {
                            float level = v < 2 ? 0 : v < 4 ? 0.58f : 1;
                            float value = Mathf.Lerp(0.52f, tone, level);
                            colors.Add(new Color(value, value, value, level));
                            normals.Add((Vector3.up * 0.8f + facing * 0.45f).normalized);
                        }
                        foreach (int index in new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3 }) indices.Add(start + index);
                    }
                }
                string meshPath = ModelRoot + "/C_GroundGrass_" + sector + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                bool fresh = mesh == null;
                if (fresh) mesh = new Mesh { name = "C_GroundGrass_" + sector };
                else mesh.Clear();
                if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(indices, 0); mesh.RecalculateBounds();
                if (fresh) AssetDatabase.CreateAsset(mesh, meshPath);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
                var child = root.transform.Find("GrassSector_" + sector);
                var go = child != null ? child.gameObject : new GameObject("GrassSector_" + sector, typeof(MeshFilter), typeof(MeshRenderer));
                if (child == null) go.transform.SetParent(root.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                totalVertices += vertices.Count; triangles += indices.Count / 3; chunks++;
            }
            File.WriteAllText(Reports + "/grass.json", JsonConvert.SerializeObject(new { tufts, chunks, vertices = totalVertices, triangles, newColliders = root.GetComponentsInChildren<Collider>().Length, centralClearingPreserved = true, densitySeed = 7331 }, Formatting.Indented));
        }

        public static string Validate()
        {
            Guard();
            var files = JsonConvert.DeserializeObject<SortedDictionary<string, string>>(File.ReadAllText(Temporary + "/source-hashes.json"));
            var changed = files.Where(p => !File.Exists(p.Key) || Hash(p.Key) != p.Value).Select(p => p.Key).ToArray();
            var shader = Ground().sharedMaterial.shader;
            var grassShader = AssetDatabase.LoadAssetAtPath<Shader>(Output + "/RoR2GroundGrass.shader");
            var errors = new[] { shader, grassShader }.SelectMany(s => ShaderUtil.GetShaderMessages(s)).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
            var grass = GameObject.Find(GrassRoot);
            int newColliders = grass != null ? grass.GetComponentsInChildren<Collider>().Length : -1;
            bool preserved = File.ReadAllText(Temporary + "/contract.json") == Contract();
            var report = new { scene = ScenePath, material = AssetDatabase.GetAssetPath(Ground().sharedMaterial), shader = shader.name, protectedFiles = files.Count, changedExistingFiles = changed, sceneComponentsPreserved = preserved, shaderErrors = errors, grassNewColliders = newColliders, applied = Ground().sharedMaterial.name == "C_RoR2Ground", passed = changed.Length == 0 && preserved && errors.Length == 0 && newColliders == 0 };
            File.WriteAllText(Reports + "/verification.json", JsonConvert.SerializeObject(report, Formatting.Indented));
            return JsonConvert.SerializeObject(report);
        }

        private static string Contract()
        {
            var ground = Ground();
            var scene = SceneManager.GetActiveScene();
            var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true))
                .Where(c => c != null && c != ground && c.transform.root.name != GrassRoot).OrderBy(c => c.GetInstanceID())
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
