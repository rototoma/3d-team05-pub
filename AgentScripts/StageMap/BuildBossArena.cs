using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class BuildBossArena
    {
        private const string AssetsPath = "Assets/03.Prefabs/Stage/BossArena";
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Boss_Arena.unity";
        private const string PrefabPath = AssetsPath + "/BossArena.prefab";
        private const int Segments = 96;
        private const float BoundaryRadius = 30f;
        private const float DeckRadius = 32f;

        private static readonly (int Id, string Name, string AssetName)[] NavigationAgents =
        {
            (0, "Humanoid", "ArenaNavMesh"),
            (-1372625422, "BossMonsterAgent", "ArenaBossNavMesh"),
            (-334000983, "Slime", "ArenaSlimeNavMesh"),
            (1479372276, "Hover", "ArenaHoverNavMesh"),
            (-1923039037, "Boar", "ArenaBoarNavMesh"),
            (-902729914, "Spider", "ArenaSpiderNavMesh")
        };

        [MenuItem("Tools/Stage Map/Build and Verify Boss Arena")]
        public static void BuildAndVerify()
        {
            Build();
            Verify();
        }

        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build the arena in Edit Mode.");

            if (File.Exists(ScenePath) || Directory.Exists(AssetsPath))
                throw new IOException("Boss arena output already exists.");

            var previous = SceneManager.GetActiveScene();
            bool standalone = Application.isBatchMode && string.IsNullOrEmpty(previous.path);
            if (!standalone && string.IsNullOrEmpty(previous.path))
                throw new InvalidOperationException("Open a saved scene before building the arena.");

            var skyShader = RequireShader("Team05/Boss Arena/Galaxy Sky");
            var stoneShader = RequireShader("Team05/Boss Arena/Stone");
            var unlitShader = RequireShader("Universal Render Pipeline/Unlit");
            AssetDatabase.CreateFolder("Assets/03.Prefabs/Stage", "BossArena");
            var sky = MaterialAsset(skyShader, "GalaxySky", null);
            sky.SetFloat("_Exposure", 0.85f);
            var floor = MaterialAsset(stoneShader, "Flagstones", new Color(.38f, .43f, .51f));
            floor.SetFloat("_FloorPattern", 1f);
            var stone = MaterialAsset(stoneShader, "Basalt", new Color(.24f, .28f, .36f));
            var trim = MaterialAsset(stoneShader, "CutStone", new Color(.42f, .49f, .58f));
            var metal = MaterialAsset(stoneShader, "Bronze", new Color(.37f, .24f, .13f));
            var beacon = MaterialAsset(unlitShader, "Beacon", new Color(1f, .65f, .25f));
            EditorUtility.SetDirty(sky);
            EditorUtility.SetDirty(floor);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                standalone ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root = Group("BossArena", null);
                var deck = Group("Deck", root);
                SetMesh(deck, SaveMesh(Disc(DeckRadius), "ArenaDeck"), floor);
                SetMesh(Group("SuspendedFoundation", root), SaveMesh(Foundation(), "ArenaFoundation"), stone);
                var navigation = Group("WalkableFloor", root);
                var collisionMesh = SaveMesh(Disc(BoundaryRadius), "ArenaFloorCollision");
                navigation.gameObject.AddComponent<MeshCollider>().sharedMesh = collisionMesh;
                EnsureNavigation(navigation.gameObject);

                var perimeter = Group("Perimeter", root);
                for (int i = 0; i < 48; i++)
                {
                    float angle = 360f * i / 48f;
                    float apothem = BoundaryRadius * Mathf.Cos(Mathf.PI / 48f);
                    float width = 2f * BoundaryRadius * Mathf.Sin(Mathf.PI / 48f);
                    var segment = Group($"Edge_{i + 1:00}", perimeter);
                    segment.localPosition = Radial(angle, apothem, 0f);
                    segment.localRotation = Quaternion.Euler(0f, angle, 0f);
                    var barrier = segment.gameObject.AddComponent<BoxCollider>();
                    barrier.center = new Vector3(0f, 4.75f, .18f);
                    barrier.size = new Vector3(width + .14f, 10f, .55f);
                    Block("Coping", segment, new Vector3(0f, .29f, .44f),
                        new Vector3(width - .075f, .58f, 1.05f), i % 4 == 0 ? trim : stone);
                    Block("OuterBand", segment, new Vector3(0f, -.75f, 1.53f),
                        new Vector3(width + .1f, .23f, .66f), metal);
                }

                var ruins = Group("AstralRuins", root);
                MakeGate(ruins, stone, trim, metal, beacon);
                foreach (float angle in new[] { 41f, 79f, 112f, 158f, 202f, 248f, 281f, 319f })
                    MakePylon(ruins, angle, stone, trim, beacon);
                var dressedStone = SaveMesh(HewnStone(.12f, 0f), "DressedStone");
                foreach (var renderer in ruins.GetComponentsInChildren<MeshRenderer>())
                {
                    if (renderer.sharedMaterial != beacon)
                        renderer.GetComponent<MeshFilter>().sharedMesh = dressedStone;
                }

                var debris = Group("OuterFragments", root);
                var random = new System.Random(403);
                var fracturedStone = SaveMesh(HewnStone(.28f, .24f), "FracturedStone");
                for (int i = 0; i < 22; i++)
                {
                    float angle = 360f * i / 22f + random.Next(-7, 8);
                    float radius = random.Next(43, 77);
                    float size = random.Next(16, 46) / 10f;
                    var fragment = Block($"Fragment_{i + 1:00}", debris, Radial(angle, radius, random.Next(-23, 8)),
                        new Vector3(size * .68f, size * 1.63f, size), i % 4 == 0 ? trim : stone);
                    fragment.GetComponent<MeshFilter>().sharedMesh = i % 5 == 0 ? dressedStone : fracturedStone;
                    fragment.localRotation = Quaternion.Euler(random.Next(-50, 50), angle, random.Next(-76, 76));
                }

                var anchors = Group("Anchors", root);
                Group("PlayerStart", anchors).localPosition = new Vector3(0, 0, -23);
                Group("BossStart", anchors).localPosition = new Vector3(0, 0, 9);
                Group("ArenaCenter", anchors);
                PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, PrefabPath, InteractionMode.AutomatedAction);

                AddPreviewLighting(sky);
                var camera = Group("Main Camera", null).gameObject.AddComponent<Camera>();
                camera.tag = "MainCamera";
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.fieldOfView = 57f;
                camera.farClipPlane = 400f;
                Pose(camera, new Vector3(0, 4.6f, -26), new Vector3(0, 3.9f, 21));
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("Could not save the boss arena preview scene.");

                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (!standalone)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [MenuItem("Tools/Stage Map/Add Missing Boss Arena NavMeshes")]
        public static void AddMissingNavigation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Bake navigation in Edit Mode.");

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var floor = root.transform.Find("WalkableFloor").gameObject;
                int added = EnsureNavigation(floor);
                if (added > 0)
                {
                    if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) == null)
                        throw new IOException("Could not save the arena prefab's NavMesh surfaces.");

                    AssetDatabase.SaveAssets();
                }

                Debug.Log($"Boss arena: updated {added} NavMesh surfaces.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/Stage Map/Verify Boss Arena")]
        public static void Verify()
        {
            if (Application.isBatchMode)
            {
                VerifyScene(EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single), false);
                return;
            }

            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                VerifyScene(scene, true);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void VerifyScene(Scene scene, bool isPreviewScene)
        {
            var root = Array.Find(scene.GetRootGameObjects(), item => item.name == "BossArena");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(AssetsPath + "/GalaxySky.mat");
            if (root == null || sky == null || ShaderUtil.ShaderHasError(sky.shader))
                throw new InvalidOperationException("The saved scene is missing the arena or a valid skybox.");

            RequireShader("Team05/Boss Arena/Stone");
            var start = root.transform.Find("Anchors/PlayerStart").position;
            var boss = root.transform.Find("Anchors/BossStart").position;
            VerifyNavigation(root, start, boss, isPreviewScene);

            Physics.SyncTransforms();
            var floor = root.transform.Find("WalkableFloor").GetComponent<MeshCollider>();
            foreach (var location in new[] { start, boss, new Vector3(24f, 0f, 0f), new Vector3(-24f, 0f, 0f) })
            {
                var ray = new Ray(location + Vector3.up * 3f, Vector3.down);
                if (!floor.Raycast(ray, out var hit, 4f)
                    || Mathf.Abs(hit.point.y) > .01f)
                    throw new InvalidOperationException($"Arena floor is missing or uneven at {location}.");
            }

            var barriers = root.transform.Find("Perimeter").GetComponentsInChildren<BoxCollider>();
            for (int i = 0; i < 96; i++)
            {
                float angle = i * 360f / 96f;
                var ray = new Ray(Radial(angle, 27f, 1f), Radial(angle, 1f, 0f));
                if (!Array.Exists(barriers, barrier => barrier.Raycast(ray, out _, 4f)))
                    throw new InvalidOperationException($"Missing perimeter collider at {angle} degrees.");
            }

            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.sharedMaterial == null || ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader))
                    throw new InvalidOperationException($"Invalid material on {renderer.name}.");
            }

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                if (isPreviewScene)
                {
                    var previous = SceneManager.GetActiveScene();
                    var lighting = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    try
                    {
                        SceneManager.SetActiveScene(lighting);
                        var sun = Array.Find(scene.GetRootGameObjects(), item => item.name == "Moonlight").GetComponent<Light>();
                        SetRenderSettings(sky, sun);
                        CaptureViews(scene, true);
                    }
                    finally
                    {
                        SceneManager.SetActiveScene(previous);
                        EditorSceneManager.CloseScene(lighting, true);
                    }
                }
                else
                {
                    if (RenderSettings.skybox != sky)
                        throw new InvalidOperationException("The saved scene does not reference the galaxy sky material.");
                    CaptureViews(scene, false);
                }
            }

            Debug.Log($"Boss arena verified: {NavigationAgents.Length} agent types connect, four floor probes passed, all 96 perimeter probes passed, and materials are valid.");
        }

        private static void VerifyNavigation(GameObject root, Vector3 start, Vector3 boss, bool isPreviewScene)
        {
            var surfaces = root.GetComponentsInChildren<NavMeshSurface>();
            // With a regular scene loaded, test the surfaces Unity registers automatically.
            // Isolate preview-scene queries from whatever scene the user has open.
            var offset = isPreviewScene ? new Vector3(512f, 128f, 512f) : Vector3.zero;
            foreach (var agent in NavigationAgents)
            {
                var surface = Array.Find(surfaces, item => item.agentTypeID == agent.Id);
                if (surface == null || surface.navMeshData == null || !surface.isActiveAndEnabled)
                    throw new InvalidOperationException($"Missing active NavMesh surface for {agent.Name}.");

                var data = isPreviewScene
                    ? NavMesh.AddNavMeshData(surface.navMeshData, surface.transform.position + offset, surface.transform.rotation)
                    : default;
                try
                {
                    var filter = new NavMeshQueryFilter { agentTypeID = agent.Id, areaMask = NavMesh.AllAreas };
                    if (!NavMesh.SamplePosition(start + offset, out var destination, 1f, filter))
                        throw new InvalidOperationException($"Player start is outside the NavMesh for {agent.Name}.");

                    var path = new NavMeshPath();
                    CheckPath(boss);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 45f;
                        CheckPath(Radial(angle, 22f, 0f));
                        if (NavMesh.SamplePosition(offset + Radial(angle, 31f, 0f), out _, .5f, filter))
                            throw new InvalidOperationException($"Navigation extends beyond the arena for {agent.Name}.");
                    }

                    Debug.Log($"Boss arena: {agent.Name} can reach PlayerStart from BossStart and all eight interior probes.");

                    void CheckPath(Vector3 origin)
                    {
                        if (!NavMesh.SamplePosition(origin + offset, out var sample, 1f, filter)
                            || !NavMesh.CalculatePath(sample.position, destination.position, filter, path)
                            || path.status != NavMeshPathStatus.PathComplete)
                            throw new InvalidOperationException($"Navigation from {origin} to PlayerStart failed for {agent.Name}.");
                    }
                }
                finally
                {
                    if (data.valid)
                        data.Remove();
                }
            }
        }

        private static void CaptureViews(Scene scene, bool isPreviewScene)
        {
            const string output = "Logs/BossArena";
            var camera = Array.Find(scene.GetRootGameObjects(), item => item.name == "Main Camera").GetComponent<Camera>();
            if (isPreviewScene)
                camera.scene = scene;

            Directory.CreateDirectory(output);
            bool allowAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Capture(camera, Path.Combine(output, "boss-arena-entrance.png"));
                Pose(camera, new Vector3(33, 27, -42), new Vector3(0, -1, 2));
                Capture(camera, Path.Combine(output, "boss-arena-overview.png"));
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = allowAsync;
            }
        }

        private static void MakeGate(Transform parent, Material stone, Material trim, Material metal, Material beacon)
        {
            var gate = Group("FracturedObservatory", parent);
            gate.localPosition = new Vector3(0f, -.9f, 33f);
            foreach (float side in new[] { -1f, 1f })
            {
                var pier = Group(side < 0f ? "WestPier" : "EastPier", gate);
                pier.localPosition = new Vector3(side * 8.3f, 0f, 0f);
                Block("Footing", pier, new Vector3(0, 0, 0), new Vector3(4.5f, 1.8f, 6f), stone);
                Block("LowerShaft", pier, new Vector3(0, 4.1f, 0), new Vector3(3.1f, 7.1f, 3.4f), stone);
                Block("Capital", pier, new Vector3(0, 7.45f, 0), new Vector3(3.6f, .65f, 3.8f), trim);
                Block("SetbackCrown", pier, new Vector3(-side * .48f, 8.65f, 0),
                    new Vector3(2.9f, 2.15f, 3.45f), trim).localRotation = Quaternion.Euler(0, 0, side * 13f);
                Block("BrokenLintel", pier, new Vector3(-side * 2.4f, side < 0 ? 10.8f : 10.25f, 0),
                    new Vector3(side < 0 ? 4.8f : 3.4f, 1.9f, 3.2f), stone).localRotation =
                    Quaternion.Euler(0, side * 4f, side < 0 ? 23f : -18f);
                Block("Buttress", pier, new Vector3(side * 1.26f, 2.14f, -.96f),
                    new Vector3(1.5f, 4.3f, 2.17f), trim).localRotation = Quaternion.Euler(0, 0, side * 9f);
                Block("BronzeRib", pier, new Vector3(-side * .64f, 4.6f, -1.77f),
                    new Vector3(.45f, 5.6f, .2f), metal);
                Block("VerticalLight", pier, new Vector3(-side * .64f, 5.2f, -1.9f),
                    new Vector3(.13f, 3.8f, .12f), beacon);
            }
        }

        private static void MakePylon(Transform parent, float angle, Material stone, Material trim, Material beacon)
        {
            float height = angle == 79f || angle == 281f ? 5.4f : 3.4f;
            var pylon = Group($"Pylon_{angle:0}", parent);
            pylon.localPosition = Radial(angle, 31.1f, -.36f);
            pylon.localRotation = Quaternion.Euler(0, angle, 0);
            Block("Plinth", pylon, new Vector3(0, .42f, 0), new Vector3(2.3f, .84f, 1.9f), trim);
            Block("Shaft", pylon, new Vector3(0, height * .5f, .24f),
                new Vector3(1.5f, height, 1.35f), stone).localRotation = Quaternion.Euler(-9f, 0, 0);
            Block("Cap", pylon, new Vector3(0, height + .02f, .63f), new Vector3(1.67f, .28f, 1.48f), trim);
            Block("Beacon", pylon, new Vector3(0, height - .72f, -.16f), new Vector3(.2f, .79f, .17f), beacon);
        }

        private static int EnsureNavigation(GameObject floor)
        {
            var surfaces = floor.GetComponents<NavMeshSurface>();
            int updated = 0;
            foreach (var agent in NavigationAgents)
            {
                var surface = Array.Find(surfaces, item => item.agentTypeID == agent.Id);
                if (surface != null && surface.navMeshData != null)
                    continue;

                surface ??= floor.AddComponent<NavMeshSurface>();
                surface.agentTypeID = agent.Id;
                surface.collectObjects = CollectObjects.Children;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

                string path = AssetsPath + "/" + agent.AssetName + ".asset";
                surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
                if (surface.navMeshData == null)
                {
                    surface.BuildNavMesh();
                    if (surface.navMeshData == null)
                        throw new InvalidOperationException($"Baking navigation failed for {agent.Name}.");

                    surface.navMeshData.name = agent.AssetName;
                    AssetDatabase.CreateAsset(surface.navMeshData, path);
                }

                updated++;
            }

            return updated;
        }

        private static Mesh Disc(float radius)
        {
            var vertices = new Vector3[Segments + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[Segments * 3];
            for (int i = 0; i < Segments; i++)
            {
                Vector3 point = Radial(360f * i / Segments, radius, 0f);
                vertices[i + 1] = point;
                uv[i + 1] = new Vector2(point.x, point.z);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % Segments + 1;
            }
            return MakeMesh(vertices, triangles, uv);
        }

        private static Mesh Foundation()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var profile = new[] { (32f, -.04f), (32.45f, -.7f), (31.3f, -1.7f), (29.5f, -2.1f),
                (29f, -3.9f), (26f, -4.35f), (24.8f, -6.15f), (.03f, -6.8f) };
            for (int band = 0; band < profile.Length - 1; band++)
            {
                for (int i = 0; i < Segments; i++)
                {
                    float near = 360f * i / Segments;
                    float far = 360f * (i + 1) / Segments;
                    var upper = profile[band];
                    var lower = profile[band + 1];
                    int first = vertices.Count;
                    vertices.Add(Radial(near, upper.Item1, upper.Item2));
                    vertices.Add(Radial(far, upper.Item1, upper.Item2));
                    vertices.Add(Radial(far, lower.Item1, lower.Item2));
                    vertices.Add(Radial(near, lower.Item1, lower.Item2));
                    triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                }
            }
            return MakeMesh(vertices.ToArray(), triangles.ToArray(), new Vector2[vertices.Count]);
        }

        private static Mesh HewnStone(float chamfer, float lean)
        {
            float corner = .5f - chamfer;
            var outline = new[]
            {
                new Vector2(-corner, .5f), new Vector2(corner, .5f),
                new Vector2(.5f, corner), new Vector2(.5f, -corner),
                new Vector2(corner, -.5f), new Vector2(-corner, -.5f),
                new Vector2(-.5f, -corner), new Vector2(-.5f, corner)
            };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var levels = new[] { (.5f, .83f, lean), (.34f, 1f, lean * .48f),
                (-.35f, .96f, 0f), (-.5f, .77f, -lean * .27f) };

            Vector3 CornerAt(int level, int index)
            {
                var point = outline[index];
                var (height, size, shift) = levels[level];
                return new Vector3(point.x * size + shift, height, point.y * size);
            }

            for (int level = 0; level < levels.Length - 1; level++)
            {
                for (int i = 0; i < outline.Length; i++)
                {
                    int next = (i + 1) % outline.Length;
                    int first = vertices.Count;
                    vertices.Add(CornerAt(level, i));
                    vertices.Add(CornerAt(level, next));
                    vertices.Add(CornerAt(level + 1, next));
                    vertices.Add(CornerAt(level + 1, i));
                    triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                }
            }

            for (int face = 0; face < 2; face++)
            {
                int level = face == 0 ? 0 : levels.Length - 1;
                int first = vertices.Count;
                for (int i = 0; i < outline.Length; i++)
                    vertices.Add(CornerAt(level, i));

                for (int i = 1; i < outline.Length - 1; i++)
                {
                    if (face == 0)
                        triangles.AddRange(new[] { first, first + i, first + i + 1 });
                    else
                        triangles.AddRange(new[] { first, first + i + 1, first + i });
                }
            }

            return MakeMesh(vertices.ToArray(), triangles.ToArray(), new Vector2[vertices.Count]);
        }

        private static Mesh MakeMesh(Vector3[] vertices, int[] triangles, Vector2[] uv)
        {
            var mesh = new Mesh { vertices = vertices, triangles = triangles, uv = uv };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, AssetsPath + "/" + name + ".asset");
            return mesh;
        }

        private static Transform Group(string name, Transform parent)
        {
            var transform = new GameObject(name).transform;
            if (parent != null)
                transform.SetParent(parent, false);
            return transform;
        }

        private static Transform Block(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            Object.DestroyImmediate(block.GetComponent<BoxCollider>());
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            return block.transform;
        }

        private static void SetMesh(Transform target, Mesh mesh, Material material)
        {
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            target.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Vector3 Radial(float angle, float radius, float height)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians) * radius, height, Mathf.Cos(radians) * radius);
        }

        private static Shader RequireShader(string name)
        {
            var shader = Shader.Find(name);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException($"Shader unavailable or invalid: {name}.");
            return shader;
        }

        private static Material MaterialAsset(Shader shader, string name, Color? color)
        {
            var material = new Material(shader) { name = name };
            if (color.HasValue)
                material.SetColor("_BaseColor", color.Value);
            AssetDatabase.CreateAsset(material, AssetsPath + "/" + name + ".mat");
            return material;
        }

        private static void AddPreviewLighting(Material sky)
        {
            var light = Group("Moonlight", null).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(.76f, .85f, 1f);
            light.intensity = 1.05f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(52f, -33f, 0f);
            SetRenderSettings(sky, light);
        }

        private static void SetRenderSettings(Material sky, Light light)
        {
            RenderSettings.skybox = sky;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.40f, .47f, .66f);
            RenderSettings.ambientEquatorColor = new Color(.23f, .28f, .42f);
            RenderSettings.ambientGroundColor = new Color(.10f, .12f, .25f);
            RenderSettings.sun = light;
        }

        private static void Pose(Camera camera, Vector3 position, Vector3 target)
        {
            camera.transform.position = position;
            camera.transform.LookAt(target);
        }

        private static void Capture(Camera camera, string path)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("A graphics device is required for the arena previews.");

            var target = RenderTexture.GetTemporary(1440, 810, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest
                {
                    destination = target
                };
                RenderPipeline.SubmitRenderRequest(camera, request);
                // The first render initializes URP resources for this camera.
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }
    }
}
