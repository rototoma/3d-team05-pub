using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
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
    public static class RoundSleepingWoodsTerrain
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Temporary = "Temp/RoundedTerrain";
        private const string Reports = "Docs/StageMap/Builds/RoundedTerrain";
        private const string ModelRoot = "Assets/05.Models/StageMap/RoundedTerrain";
        private const string GrassRoot = "RoR2GroundGrass_C";
        private const string MeshPath = ModelRoot + "/C_RoundedGround.asset";
        private const string NavPath = "Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C-Rounded.asset";

        private static MeshRenderer Ground() => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)).Single(r => r.name.Contains("ContinuousGround"));
        private static Transform Root() => Ground().transform.root;
        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
            if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Expected C scene.");
        }

        public static string Inspect()
        {
            Guard();
            var ground = Ground();
            var root = Root();
            var surface = root.GetComponent<NavMeshSurface>();
            return JsonConvert.SerializeObject(new {
                scene = ScenePath, dirty = SceneManager.GetActiveScene().isDirty,
                ground = new { mesh = AssetDatabase.GetAssetPath(ground.GetComponent<MeshFilter>().sharedMesh), transform = ground.transform.localToWorldMatrix.ToString(), material = AssetDatabase.GetAssetPath(ground.sharedMaterial) },
                surface = EditorJsonUtility.ToJson(surface), nav = AssetDatabase.GetAssetPath(surface.navMeshData),
                groups = Enumerable.Range(0, root.childCount).Select(i => new { name = root.GetChild(i).name, children = root.GetChild(i).childCount }),
                shoulders = root.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("CliffShoulder")).Select(t => new { t.name, active = t.gameObject.activeSelf, p = t.position.ToString(), size = t.GetComponentsInChildren<Renderer>().Select(r => r.bounds.ToString()) }),
                bridges = root.Find("05_Bridges").GetComponentsInChildren<Collider>(true).Select(c => new { c.name, p = c.transform.position.ToString(), bounds = c.bounds.ToString(), c.enabled })
            });
        }

        public static string Prepare()
        {
            Guard();
            Directory.CreateDirectory(Temporary);
            Directory.CreateDirectory(Reports);
            if (File.Exists(Temporary + "/before.unity")) throw new IOException("Baseline already exists.");
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Temporary + "/before.unity", true)) throw new IOException("Backup failed.");
            File.WriteAllText(Temporary + "/inspection.json", Inspect());
            File.WriteAllText(Temporary + "/gameplay.json", Gameplay());
            return Inspect();
        }

        private static string Gameplay()
        {
            return JsonConvert.SerializeObject(SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                .Where(c => c != null && !(c is NavMeshSurface) && !(c is NavMeshModifier) && !(c is NavMeshLink))
                .OrderBy(c => c.GetInstanceID()).Select(c => new { id = c.GetInstanceID(), type = c.GetType().FullName, data = EditorJsonUtility.ToJson(c) }));
        }

        // Smooth a copy of the existing heightfield. Never rewrite the original mesh or nav asset.
        public static string Apply()
        {
            Guard();
            if (!File.Exists(Temporary + "/before.unity")) throw new IOException("Prepare first.");
            if (File.Exists(MeshPath)) throw new IOException("Rounded terrain already exists.");
            Directory.CreateDirectory(ModelRoot);
            AssetDatabase.Refresh();
            Capture("before");
            var ground = Ground();
            var original = ground.GetComponent<MeshFilter>().sharedMesh;
            var vertices = original.vertices;
            int n = Mathf.RoundToInt(Mathf.Sqrt(vertices.Length));
            if (n != 353 || vertices.Length != n * n || ground.transform.localToWorldMatrix != Matrix4x4.identity) throw new InvalidOperationException("Unexpected heightfield layout.");
            var oldHeights = vertices.Select(v => v.y).ToArray();
            var filled = oldHeights.Select(h => Mathf.Max(0, h)).ToArray();
            // Sigma 2m, radius 6m: round the cliff shoulders, ramp sides and ramp lips together.
            const int radius = 12;
            var weights = Enumerable.Range(-radius, radius * 2 + 1).Select(i => Mathf.Exp(-i * i / 32f)).ToArray();
            float sum = weights.Sum();
            for (int i = 0; i < weights.Length; i++) weights[i] /= sum;
            var horizontal = new float[filled.Length];
            var rounded = new float[filled.Length];
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    for (int k = -radius; k <= radius; k++) horizontal[z * n + x] += filled[z * n + Mathf.Clamp(x + k, 0, n - 1)] * weights[k + radius];
                }
            }
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    int index = z * n + x;
                    for (int k = -radius; k <= radius; k++) rounded[index] += horizontal[Mathf.Clamp(z + k, 0, n - 1) * n + x] * weights[k + radius];
                    vertices[index].y = rounded[index];
                }
            }
            var mesh = Object.Instantiate(original);
            mesh.name = "C_RoundedGround_NoRiverCuts";
            mesh.vertices = vertices;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, MeshPath);
            Undo.RecordObject(ground.GetComponent<MeshFilter>(), "Round terrain shoulders");
            Undo.RecordObject(ground.GetComponent<MeshCollider>(), "Update terrain collision");
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = null;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            var material = new Material(ground.sharedMaterial) { name = "C_RoR2Ground_Rounded" };
            // The old baked edge mask describes the previous sharp cliffs and river bank.
            material.SetFloat("_TerrainEdgeStrength", 0);
            material.SetFloat("_RaisedSurfaceLift", 0);
            AssetDatabase.CreateAsset(material, ModelRoot + "/C_RoR2Ground_Rounded.mat");
            Undo.RecordObject(ground, "Match shading to rounded terrain");
            ground.sharedMaterial = material;

            var moved = new List<object>();
            foreach (string groupName in new[] { "03_Forest", "04_Rocks_and_Ground_Dressing", "06_Landmark_and_Gimmick_Visuals", "07_Layout_Anchors", "10_BioluminescentForest" })
            {
                foreach (Transform child in Root().Find(groupName))
                {
                    if (child.name.Contains("CliffShoulder"))
                    {
                        Undo.RecordObject(child.gameObject, "Remove angular cliff dressing");
                        child.gameObject.SetActive(false);
                        continue;
                    }
                    if (child.name == "HangingFungalVines" || child.name == "AmbientSpores") continue;
                    var point = child.position;
                    var renderers = child.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0 && groupName == "10_BioluminescentForest")
                    {
                        var bounds = renderers[0].bounds;
                        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                        point.x = bounds.center.x; point.z = bounds.center.z;
                    }
                    float delta = Sample(rounded, point.x, point.z) - Sample(oldHeights, point.x, point.z);
                    if (Mathf.Abs(delta) > 0.002f)
                    {
                        Undo.RecordObject(child, "Seat dressing on rounded ground");
                        child.position += Vector3.up * delta;
                        moved.Add(new { child.name, delta });
                    }
                    if (child.name == "Stream_Bed_East") child.name = "FilledGround_East";
                    if (child.name == "Stream_WestExit") child.name = "FilledGround_West";
                }
            }
            Physics.SyncTransforms();
            BuildGrass(AssetDatabase.LoadAssetAtPath<Material>("Assets/06.Materials/StageMap/RoR2Ground/C_RoR2Grass.mat"));
            var surface = Root().GetComponent<NavMeshSurface>();
            Undo.RecordObject(surface, "Rebake rounded ground navigation");
            surface.RemoveData(); surface.navMeshData = null;
            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new InvalidOperationException("Navigation bake failed.");
            surface.navMeshData.name = "NavMesh-SleepingWoods-C-Rounded";
            AssetDatabase.CreateAsset(surface.navMeshData, NavPath);
            EditorUtility.SetDirty(surface);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.WriteAllText(Reports + "/changes.json", JsonConvert.SerializeObject(new { smoothingSigmaMeters = 2, kernelRadiusMeters = 6, removedDepressionVertices = oldHeights.Count(h => h < 0), disabledCliffShoulders = Root().GetComponentsInChildren<Transform>(true).Count(t => t.name.Contains("CliffShoulder") && !t.gameObject.activeSelf), moved, originalMesh = AssetDatabase.GetAssetPath(original), roundedMesh = MeshPath, navMesh = NavPath }, Formatting.Indented));
            Capture("after");
            return Validate();
        }

        private static float Sample(float[] heights, float x, float z)
        {
            float gx = Mathf.Clamp((x + 88) * 2, 0, 352), gz = Mathf.Clamp((z + 88) * 2, 0, 352);
            int ix = Mathf.Min(351, Mathf.FloorToInt(gx)), iz = Mathf.Min(351, Mathf.FloorToInt(gz));
            return Mathf.Lerp(Mathf.Lerp(heights[iz * 353 + ix], heights[iz * 353 + ix + 1], gx - ix), Mathf.Lerp(heights[(iz + 1) * 353 + ix], heights[(iz + 1) * 353 + ix + 1], gx - ix), gz - iz);
        }

        public static string CheckWalking()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode required.");
            var source = Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).First(c => c.gameObject.scene.path == ScenePath && c.enabled);
            var temporary = new GameObject("TemporaryRoundedGroundWalkCheck");
            var controller = temporary.AddComponent<CharacterController>();
            controller.height = source.height; controller.radius = source.radius; controller.center = source.center;
            controller.slopeLimit = source.slopeLimit; controller.stepOffset = source.stepOffset; controller.skinWidth = source.skinWidth;
            var heights = Ground().GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => v.y).ToArray();
            var centers = new[] { new Vector2(-25, 8), new Vector2(25, 14), new Vector2(-23, -22), new Vector2(22, -24), new Vector2(-25, 31) };
            var radii = new[] { 8f, 7, 7, 8, 6.5f };
            var ramps = new[] { new Vector3(0, -45, 11), new Vector3(0, 160, 9), new Vector3(1, 180, 10), new Vector3(1, -45, 10), new Vector3(2, 0, 10), new Vector3(2, 90, 11), new Vector3(3, 135, 11), new Vector3(3, 0, 11), new Vector3(4, -90, 8.5f) };
            var routes = new List<(string name, Vector2 from, Vector2 to)>();
            for (int index = 0; index < ramps.Length; index++)
            {
                var ramp = ramps[index]; int i = (int)ramp.x;
                var direction = new Vector2(Mathf.Cos(ramp.y * Mathf.Deg2Rad), Mathf.Sin(ramp.y * Mathf.Deg2Rad));
                routes.Add(("Ramp_" + index, centers[i] + direction * (radii[i] + ramp.z + 1), centers[i] + direction * (radii[i] - 3)));
            }
            routes.Add(("Bridge_B1", new Vector2(21, -15), new Vector2(21, -2)));
            routes.Add(("Bridge_B2", new Vector2(31, -17), new Vector2(31, -2)));
            routes.Add(("Filled_Stream_Between_Bridges", new Vector2(26, -16), new Vector2(26, -2)));
            routes.Add(("Filled_Stream_East", new Vector2(40, -17), new Vector2(40, -3)));
            var checks = new List<object>();
            bool passed = true;
            try
            {
                foreach (var route in routes)
                {
                    foreach (bool reverse in new[] { false, true })
                    {
                        var start = reverse ? route.to : route.from;
                        var end = reverse ? route.from : route.to;
                        controller.enabled = false;
                        temporary.transform.position = new Vector3(start.x, Sample(heights, start.x, start.y) + 0.06f, start.y);
                        controller.enabled = true;
                        Physics.SyncTransforms();
                        for (int i = 0; i < 10; i++) controller.Move(Vector3.down * 0.05f);
                        int steps = Mathf.CeilToInt(Vector2.Distance(start, end) / 0.08f);
                        var step = (end - start) / steps;
                        for (int i = 0; i < steps; i++) controller.Move(new Vector3(step.x, -0.08f, step.y));
                        var final = temporary.transform.position;
                        float error = Vector2.Distance(new Vector2(final.x, final.z), end);
                        bool ok = error < 0.5f && Mathf.Abs(final.y - Sample(heights, final.x, final.z)) < 0.3f;
                        passed &= ok;
                        checks.Add(new { route.name, reverse, horizontalError = error, finalHeight = final.y, passed = ok });
                    }
                }
            }
            finally { Object.DestroyImmediate(temporary); }
            var report = new { source = source.name, source.height, source.radius, source.slopeLimit, source.stepOffset, checks, passed };
            File.WriteAllText(Reports + "/walking.json", JsonConvert.SerializeObject(report, Formatting.Indented));
            var camera = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.CompareTag("MainCamera"));
            SaveFrame(camera, Reports + "/play.png");
            return JsonConvert.SerializeObject(report);
        }

        public static string Validate()
        {
            Guard();
            var ground = Ground();
            var mesh = ground.GetComponent<MeshFilter>().sharedMesh;
            var collider = ground.GetComponent<MeshCollider>();
            var filter = new NavMeshQueryFilter { agentTypeID = Root().GetComponent<NavMeshSurface>().agentTypeID, areaMask = NavMesh.AllAreas };
            var heights = mesh.vertices.Select(v => v.y).ToArray();
            var points = new List<Vector2> { Vector2.zero, new Vector2(0, -34), new Vector2(-25, 8), new Vector2(25, 14), new Vector2(-23, -22), new Vector2(22, -24), new Vector2(-25, 31), new Vector2(21, -8), new Vector2(31, -9.5f), new Vector2(17, -7), new Vector2(26, -9), new Vector2(40, -10.6f) };
            var centers = new[] { new Vector2(-25, 8), new Vector2(25, 14), new Vector2(-23, -22), new Vector2(22, -24), new Vector2(-25, 31) };
            var radii = new[] { 8f, 7, 7, 8, 6.5f };
            var ramps = new[] { new Vector3(0, -45, 11), new Vector3(0, 160, 9), new Vector3(1, 180, 10), new Vector3(1, -45, 10), new Vector3(2, 0, 10), new Vector3(2, 90, 11), new Vector3(3, 135, 11), new Vector3(3, 0, 11), new Vector3(4, -90, 8.5f) };
            foreach (var ramp in ramps)
            {
                int i = (int)ramp.x;
                var direction = new Vector2(Mathf.Cos(ramp.y * Mathf.Deg2Rad), Mathf.Sin(ramp.y * Mathf.Deg2Rad));
                foreach (float t in new[] { 0.1f, 0.5f, 0.9f }) points.Add(centers[i] + direction * (radii[i] + ramp.z * t));
            }
            NavMesh.SamplePosition(Vector3.zero, out var center, 1.5f, filter);
            var checks = points.Select(point => {
                var position = new Vector3(point.x, Sample(heights, point.x, point.y), point.y);
                bool collision = collider.Raycast(new Ray(position + Vector3.up * 20, Vector3.down), out var hit, 40) && Mathf.Abs(hit.point.y - position.y) < 0.12f;
                bool sampled = NavMesh.SamplePosition(position, out var nav, 1.5f, filter);
                var path = new NavMeshPath();
                bool connected = sampled && Mathf.Abs(nav.position.y - position.y) < 0.55f && NavMesh.CalculatePath(nav.position, center.position, filter, path) && path.status == NavMeshPathStatus.PathComplete;
                return new { x = point.x, z = point.y, height = position.y, collision, connected };
            }).ToArray();
            var errors = ShaderUtil.GetShaderMessages(ground.sharedMaterial.shader).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray();
            bool gameplay = File.ReadAllText(Temporary + "/gameplay.json") == Gameplay();
            var report = new { scene = ScenePath, mesh = AssetDatabase.GetAssetPath(mesh), colliderMatchesMesh = collider.sharedMesh == mesh, minimumGroundHeight = heights.Min(), shaderErrors = errors, gameplayComponentsPreserved = gameplay, pathChecks = checks, passed = checks.All(c => c.collision && c.connected) && heights.Min() >= 0 && errors.Length == 0 && gameplay && collider.sharedMesh == mesh };
            File.WriteAllText(Reports + "/verification.json", JsonConvert.SerializeObject(report, Formatting.Indented));
            return JsonConvert.SerializeObject(report);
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
                    new { name = "overview", position = new Vector3(0, 65, -48), look = new Vector3(0, 0, 0) },
                    new { name = "hill", position = new Vector3(-12, 5, -36), look = new Vector3(-23, 1, -22) },
                    new { name = "bridge", position = new Vector3(27, 6, -23), look = new Vector3(26, 0, -8) }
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

    }
}
