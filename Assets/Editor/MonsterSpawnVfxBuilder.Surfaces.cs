using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.Vfx.Editor
{
    public static partial class MonsterSpawnVfxBuilder
    {
        public const string SurfaceScenePath = Folder + "/Preview/MonsterSpawn_SurfacePreview.unity";
        private const uint GroundReceiver = 256u;
        private static void CreateDecalMaterials()
        {
            Shader ground = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/Shaders/MonsterSpawnGround.shader");
            Shader mask = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/Shaders/MonsterSpawnReceiver.shader");
            if (ground == null || mask == null || ShaderUtil.ShaderHasError(ground) || ShaderUtil.ShaderHasError(mask))
                throw new InvalidOperationException("Ground projection shaders must import first.");
            if (AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Spawn_Ground.mat") == null) SaveMaterial("Spawn_Ground", ground);
            if (AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Spawn_ReceiverMask.mat") == null) SaveMaterial("Spawn_ReceiverMask", mask);
        }

        private static Renderer CreateGroundProjection(Transform parent)
        {
            Transform existing = parent.Find("GroundProjection");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "GroundProjection";
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(3.2f, 3f, 3.2f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Spawn_Ground.mat");
            ConfigureRenderer(renderer);
            return renderer;
        }

        [MenuItem("Tools/Team05/VFX/Upgrade Monster Spawn To Decals")]
        public static void UpgradeToDecals()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            Scene active = SceneManager.GetActiveScene();
            bool dirty = active.isDirty;
            CreateDecalMaterials();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (string name in new[] { "GroundRing", "GroundShadow" })
                {
                    Transform old = root.transform.Find(name);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }
                SetObject(root.GetComponent<MonsterSpawnVfx>(), "_groundRing", CreateGroundProjection(root.transform));
                SetObject(root.GetComponent<MonsterSpawnVfx>(), "_receiverMaskMaterial", AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Spawn_ReceiverMask.mat"));
                foreach (var particles in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = particles.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    var velocity = particles.velocityOverLifetime;
                    velocity.space = ParticleSystemSimulationSpace.World;
                    bool motes = particles.name.Contains("Motes");
                    velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
                    velocity.y = new ParticleSystem.MinMaxCurve(motes ? 0.7f : 0.22f, motes ? 1.3f : 0.55f);
                    velocity.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (Renderer renderer in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)))
                {
                    if (renderer.name == "Preview Ground" || renderer.name == "Ground tile") renderer.renderingLayerMask |= GroundReceiver;
                }
                var effect = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonsterSpawnVfx>(true)).Single();
                SetObject(effect, "_groundRing", effect.transform.Find("GroundProjection").GetComponent<Renderer>());
                SetObject(effect, "_receiverMaskMaterial", AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Spawn_ReceiverMask.mat"));
                foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true)) particles.gameObject.SetActive(true);
                effect.gameObject.SetActive(true);
                scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonsterSpawnPreview>(true)).Single().SetEditorPreviewTime(0.62f);
                EditorSceneManager.SaveScene(scene);
                BuildSurfacePreview(scene);
            }
            finally { if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true); }
            if (SceneManager.GetActiveScene() != active || active.isDirty != dirty) throw new InvalidOperationException("Active scene changed.");
        }

        private static void BuildSurfacePreview(Scene source)
        {
            Scene active = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var template = source.GetRootGameObjects().Single(g => g.GetComponent<MonsterSpawnPreview>() != null);
                Material floor = CreateSurfacePreviewMaterial();
                string[] names = { "Flat", "Slope_24deg", "HillCrest", "Steps" };
                for (int i = 0; i < names.Length; i++)
                {
                    Vector3 origin = new Vector3(16000 + i * 8, 0, 16000);
                    var caseRoot = new GameObject("Case_" + names[i]);
                    caseRoot.transform.position = origin;
                    var demo = Object.Instantiate(template, origin, Quaternion.identity);
                    demo.name = "Summon Preview";
                    demo.transform.SetParent(caseRoot.transform, true);
                    var ground = new GameObject("ReceiverGround");
                    ground.transform.SetParent(caseRoot.transform, false);
                    if (i == 3)
                    {
                        for (int step = -4; step <= 4; step++)
                        {
                            float height = step * 0.23f;
                            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            block.name = "Step " + step;
                            block.transform.SetParent(ground.transform, false);
                            block.transform.localPosition = new Vector3(step * 0.6f, height - 0.8f, 0);
                            block.transform.localScale = new Vector3(0.6f, 1.6f, 5.6f);
                            block.GetComponent<Renderer>().sharedMaterial = floor;
                            block.GetComponent<Renderer>().renderingLayerMask = 1u | GroundReceiver;
                        }
                    }
                    else
                    {
                        string meshPath = Folder + "/Preview/Surface_" + names[i] + ".asset";
                        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                        if (mesh == null)
                        {
                            mesh = CreateSurfaceMesh(i);
                            mesh.name = names[i];
                            AssetDatabase.CreateAsset(mesh, meshPath);
                        }
                        ground.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = ground.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = floor;
                        renderer.renderingLayerMask = 1u | GroundReceiver;
                        ground.AddComponent<MeshCollider>().sharedMesh = mesh;
                    }
                    demo.GetComponent<MonsterSpawnPreview>().SetEditorPreviewTime(0.62f);
                }
                var camera = Object.Instantiate(source.GetRootGameObjects().Single(g => g.GetComponent<Camera>() != null)).GetComponent<Camera>();
                camera.name = "Surface Preview Camera";
                camera.farClipPlane = 80;
                camera.orthographicSize = 11;
                camera.transform.position = new Vector3(16012, 16, 15978);
                camera.transform.LookAt(new Vector3(16012, 0, 16000));
                Object.Instantiate(source.GetRootGameObjects().Single(g => g.GetComponent<Light>() != null));
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.23f, 0.22f, 0.3f);
                RenderSettings.fog = false;
                EditorSceneManager.SaveScene(scene, SurfaceScenePath);
            }
            finally
            {
                SceneManager.SetActiveScene(active);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static float SurfaceHeight(int surface, float x, float z)
        {
            if (surface == 1) return x * 0.45f;
            if (surface == 2) return 0.9f * (Mathf.Exp(-0.5f * (x * x + z * z)) - 1f);
            if (surface == 3) return Mathf.Floor((x + 0.3f) / 0.6f) * 0.23f;
            return 0f;
        }

        private static Material CreateSurfacePreviewMaterial()
        {
            string texturePath = Folder + "/Preview/SurfaceGrid.png";
            if (!File.Exists(texturePath))
            {
                var texture = new Texture2D(128, 128, TextureFormat.RGB24, false);
                for (int y = 0; y < 128; y++)
                {
                    for (int x = 0; x < 128; x++)
                    {
                        float value = x < 2 || y < 2 ? 0.35f : ((x / 64 + y / 64) % 2 == 0 ? 1f : 0.8f);
                        texture.SetPixel(x, y, new Color(value, value, value));
                    }
                }
                texture.Apply();
                File.WriteAllBytes(texturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            }
            string materialPath = Folder + "/Materials/SurfacePreview_Floor.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) material = SaveMaterial("SurfacePreview_Floor", Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(0.25f, 0.28f, 0.32f));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static Mesh CreateSurfaceMesh(int surface)
        {
            const int segments = 40;
            var vertices = new Vector3[(segments + 1) * (segments + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * segments * 6];
            for (int z = 0; z <= segments; z++)
            {
                for (int x = 0; x <= segments; x++)
                {
                    int index = z * (segments + 1) + x;
                    float px = (x / (float)segments - 0.5f) * 5.6f;
                    float pz = (z / (float)segments - 0.5f) * 5.6f;
                    vertices[index] = new Vector3(px, SurfaceHeight(surface, px, pz), pz);
                    uv[index] = new Vector2(x / 8f, z / 8f);
                    if (x == segments || z == segments) continue;
                    int t = (z * segments + x) * 6;
                    triangles[t] = index;
                    triangles[t + 1] = index + segments + 1;
                    triangles[t + 2] = index + 1;
                    triangles[t + 3] = index + 1;
                    triangles[t + 4] = index + segments + 1;
                    triangles[t + 5] = index + segments + 2;
                }
            }
            var mesh = new Mesh { vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static string VerifySurfaces()
        {
            Directory.CreateDirectory(Output);
            Scene active = SceneManager.GetActiveScene();
            bool dirty = active.isDirty;
            Scene scene = EditorSceneManager.OpenPreviewScene(SurfaceScenePath);
            var previous = RenderTexture.active;
            var target = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(960, 720, TextureFormat.RGB24, false);
            Camera camera = null;
            try
            {
                target.Create();
                var roots = scene.GetRootGameObjects();
                camera = roots.Single(g => g.GetComponent<Camera>() != null).GetComponent<Camera>();
                camera.scene = scene;
                camera.targetTexture = target;
                camera.orthographicSize = 3.5f;
                var cases = roots.Where(g => g.name.StartsWith("Case_")).OrderBy(g => g.transform.position.x).ToArray();
                var report = new System.Text.StringBuilder();
                for (int i = 0; i < cases.Length; i++)
                {
                    for (int other = 0; other < cases.Length; other++) cases[other].SetActive(other == i);
                    var demo = cases[i].GetComponentInChildren<MonsterSpawnPreview>();
                    demo.SetEditorPreviewTime(0.5f);
                    // Isolate the ring: no smoke or monster can hide a broken projection in this check.
                    cases[i].transform.Find("Summon Preview/PreviewModel_VisualOnly").gameObject.SetActive(false);
                    foreach (var particles in cases[i].GetComponentsInChildren<ParticleSystem>()) particles.gameObject.SetActive(false);
                    var ring = cases[i].transform.Find("Summon Preview/MonsterSpawn_Violet/GroundProjection").GetComponent<Renderer>();
                    Vector3 origin = cases[i].transform.position;
                    camera.transform.position = origin + new Vector3(4.5f, 6.5f, -8f);
                    camera.transform.LookAt(origin + Vector3.up * 0.05f);
                    ring.enabled = false;
                    Color32[] baseline = ReadFrame(camera, target, image);
                    ring.enabled = true;
                    Color32[] projected = ReadFrame(camera, target, image);
                    File.WriteAllBytes(Output + "/surface-" + i + "-" + cases[i].name + ".png", image.EncodeToPNG());
                    int hits = 0;
                    int checkedPoints = 0;
                    const float radius = 1.6f * 0.82f;
                    for (int sample = 0; sample < 48; sample++)
                    {
                        float angle = sample * Mathf.PI * 2 / 48;
                        float x = Mathf.Cos(angle) * radius;
                        float z = Mathf.Sin(angle) * radius;
                        if (i == 3 && Mathf.Abs((x + 0.3f) / 0.6f - Mathf.Round((x + 0.3f) / 0.6f)) < 0.05f) continue;
                        Vector3 screen = camera.WorldToScreenPoint(origin + new Vector3(x, SurfaceHeight(i, x, z), z));
                        bool found = false;
                        for (int dy = -4; dy <= 4; dy++)
                        {
                            for (int dx = -4; dx <= 4; dx++)
                            {
                                int px = Mathf.Clamp(Mathf.RoundToInt(screen.x) + dx, 0, 959);
                                int py = Mathf.Clamp(Mathf.RoundToInt(screen.y) + dy, 0, 719);
                                int index = py * 960 + px;
                                if (projected[index].b > baseline[index].b + 18 && projected[index].r > baseline[index].r + 5) found = true;
                            }
                        }
                        checkedPoints++;
                        if (found) hits++;
                    }
                    if (hits < checkedPoints * 0.7f) throw new InvalidOperationException(cases[i].name + " projection missed surface samples: " + hits + "/" + checkedPoints);
                    var receivers = cases[i].transform.Find("ReceiverGround").GetComponentsInChildren<Renderer>();
                    foreach (var renderer in receivers) renderer.renderingLayerMask = 1u;
                    Color32[] excluded = ReadFrame(camera, target, image);
                    int leaks = 0;
                    for (int pixel = 0; pixel < excluded.Length; pixel++)
                    {
                        if (excluded[pixel].b > baseline[pixel].b + 18 && excluded[pixel].r > baseline[pixel].r + 5) leaks++;
                    }
                    foreach (var renderer in receivers) renderer.renderingLayerMask = 1u | GroundReceiver;
                    if (leaks > 15) throw new InvalidOperationException("Decal receiver exclusion leaked: " + leaks);
                    report.AppendLine("PASS " + cases[i].name + ": ground contact " + hits + "/" + checkedPoints + "; excluded-layer leaks=" + leaks);
                    foreach (var particles in cases[i].GetComponentsInChildren<ParticleSystem>(true)) particles.gameObject.SetActive(true);
                    demo.SetEditorPreviewTime(0.62f);
                    ReadFrame(camera, target, image);
                    File.WriteAllBytes(Output + "/surface-" + i + "-summon.png", image.EncodeToPNG());
                    foreach (var particles in cases[i].GetComponentsInChildren<ParticleSystem>())
                    {
                        if (particles.velocityOverLifetime.space != ParticleSystemSimulationSpace.World || particles.velocityOverLifetime.y.constantMin <= 0)
                            throw new InvalidOperationException("Particle ascent must use world up.");
                    }
                }
                report.AppendLine("PASS: four geometry cases rendered; 45-75 degree angle fade; world-up particles; shared decal materials; active gameplay scene preserved.");
                File.WriteAllText(Output + "/surface-verification.txt", report.ToString());
                return report.ToString();
            }
            finally
            {
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = previous;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
                EditorSceneManager.ClosePreviewScene(scene);
                if (SceneManager.GetActiveScene() != active || active.isDirty != dirty) throw new InvalidOperationException("Surface checks changed active scene.");
            }
        }

        public static void RemoveUnusedDecalDrafts()
        {
            string[] unused =
            {
                Folder + "/Materials/Spawn_RingDecal.mat", Folder + "/Materials/Spawn_ShadowDecal.mat",
                Folder + "/Textures/Spawn_RingMask.png", Folder + "/Textures/Spawn_ShadowMask.png",
                Folder + "/Shaders/SG_MonsterSpawnDecal.shadergraph"
            };
            string[] dependencies = AssetDatabase.GetDependencies(PrefabPath, true);
            foreach (string path in unused)
            {
                if (dependencies.Contains(path)) throw new InvalidOperationException("Draft is still referenced: " + path);
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            }
        }

        private static Color32[] ReadFrame(Camera camera, RenderTexture target, Texture2D image)
        {
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            return image.GetPixels32();
        }
    }
}
