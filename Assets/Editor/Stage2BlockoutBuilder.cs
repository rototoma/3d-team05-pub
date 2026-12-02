using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
    // Stage 2 terrain-only proposal. Does not clone art, actors, or gameplay from C.
    public static class Stage2BlockoutBuilder
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity";
        private const string SourcePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Models = "Assets/05.Models/StageMap/Stage2Blockout";
        private const string Materials = "Assets/06.Materials/StageMap/Stage2Blockout";
        private const string Data = "Assets/11.DataTables/StageMap/Stage2Blockout";
        private const string Reports = "Docs/StageMap/Builds/Stage2Blockout";
        private const string Request = "Temp/Stage2Blockout/build.request";
        private static readonly Vector2 Start = new Vector2(0, -30);

        private sealed class Island
        {
            public string Id;
            public Vector2 Center;
            public float Radius, Height;
            public float[] Angles;
            public Island(string id, float x, float z, float radius, float height, params float[] angles)
            {
                Id = id; Center = new Vector2(x, z); Radius = radius; Height = height; Angles = angles;
            }
        }

        private static readonly Island[] Islands =
        {
            new Island("I1_West", -27, 7, 8, 2.2f, 0, 90),
            new Island("I2_East", 28, 8, 8, 2.4f, 180, 90),
            new Island("I3_SouthWest", -26, -23, 8, 2.0f, 0, 90),
            new Island("I4_SouthEast", 26, -23, 8, 2.6f, 180, 90),
            new Island("I5_NorthHigh", -8, 31, 7, 4.8f, -45)
        };

        private static readonly Vector2[] WestWater = { new Vector2(-18, -13), new Vector2(-18, 6), new Vector2(-14, 23), new Vector2(-20, 42) };
        private static readonly Vector2[] EastWater = { new Vector2(18, -39), new Vector2(18, -12), new Vector2(17, 5), new Vector2(23, 26), new Vector2(18, 42) };
        private static readonly Vector2[] BridgeCenters = { new Vector2(-18, -6), new Vector2(18, -10), new Vector2(22, 22) };

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (!EditorApplication.isCompiling && !EditorApplication.isUpdating && File.Exists("Temp/Stage2Blockout/capture.request"))
            {
                File.Delete("Temp/Stage2Blockout/capture.request");
                try { VerifySavedAndCapture(); }
                catch (Exception exception)
                {
                    File.WriteAllText("Temp/Stage2Blockout/capture-error.txt", exception.ToString());
                    Debug.LogException(exception);
                }
            }
            if (!EditorApplication.isCompiling && !EditorApplication.isUpdating && File.Exists("Temp/Stage2Blockout/refine.request"))
            {
                File.Delete("Temp/Stage2Blockout/refine.request");
                try { RefineSaved(); }
                catch (Exception exception)
                {
                    File.WriteAllText("Temp/Stage2Blockout/refine-error.txt", exception.ToString());
                    Debug.LogException(exception);
                }
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request)) return;
            File.Delete(Request);
            try { Build(); }
            catch (Exception exception)
            {
                File.WriteAllText("Temp/Stage2Blockout/error.txt", exception.ToString());
                Debug.LogException(exception);
            }
        }

        [MenuItem("Tools/Stage Map/Build Test_2_Stage Terrain Blockout")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            if (File.Exists(ScenePath) || Directory.Exists(Models) || Directory.Exists(Materials) || Directory.Exists(Data))
                throw new InvalidOperationException("Stage 2 output already exists; refusing to overwrite it.");
            string sourceHash = Hash(SourcePath);
            var previous = SceneManager.GetActiveScene();
            bool wasDirty = previous.isDirty;
            var selection = Selection.objects;
            var others = Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s => s.gameObject.scene.IsValid() && s.isActiveAndEnabled).ToArray();
            Directory.CreateDirectory(Reports);
            EnsureFolder(Models); EnsureFolder(Materials); EnsureFolder(Data);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            NavMeshSurface surface = null;
            try
            {
                var root = Group("Stage2_SunkenVillage_Blockout", null);
                var terrainRoot = Group("01_Terrain_and_Ramps", root);
                var structures = Group("02_Structural_Bridges", root);
                var bounds = Group("03_Playable_Bounds", root);
                var anchors = Group("04_Layout_Anchors", root);
                var outside = Group("05_NavMesh_Exclusions", root);
                var colors = new[] { new Color(.42f, .43f, .37f), new Color(.65f, .64f, .52f), new Color(.55f, .58f, .46f), new Color(.26f, .35f, .34f), new Color(.32f, .34f, .30f) };
                var materialNames = new[] { "Mud_Base", "Island_Tops", "Ramp_Approaches", "Shallow_Marsh", "Boundary_Ridge" };
                var mats = colors.Select((color, i) => MakeMaterial(materialNames[i], color)).ToArray();
                var groundMesh = GroundMesh();
                groundMesh.name = "Stage2_Ground";
                AssetDatabase.CreateAsset(groundMesh, Models + "/Stage2_Ground.asset");
                var ground = MeshObject("Ground_92m_Octagon_With_Five_Islands", terrainRoot, groundMesh, mats);
                var groundCollider = ground.GetComponent<MeshCollider>();
                var bridgeMaterial = MakeMaterial("Structural_Deck", new Color(.61f, .47f, .32f));
                var colliders = new List<Collider> { groundCollider };
                for (int i = 0; i < BridgeCenters.Length; i++)
                {
                    var mesh = BridgeMesh(BridgeCenters[i]);
                    mesh.name = "Stage2_Bridge_" + (i + 1);
                    AssetDatabase.CreateAsset(mesh, Models + "/Stage2_Bridge_" + (i + 1) + ".asset");
                    var bridge = MeshObject("B" + (i + 1) + "_Wide_Deck_With_Sloped_Ends", structures, mesh, new[] { bridgeMaterial });
                    bridge.transform.position = new Vector3(BridgeCenters[i].x, 0, BridgeCenters[i].y);
                    colliders.Add(bridge.GetComponent<MeshCollider>());
                    Anchor("B" + (i + 1) + "_DeckCenter", anchors, new Vector3(BridgeCenters[i].x, .35f, BridgeCenters[i].y));
                }
                Anchor("PlayerStart_R6", anchors, new Vector3(0, 0, -30));
                Anchor("PortalCenter_Clear_R8", anchors, Vector3.zero);
                Anchor("Guardian_Combat_Clear_R14", anchors, Vector3.zero);
                foreach (var island in Islands)
                {
                    Anchor(island.Id + "_Top", anchors, At(island.Center));
                    foreach (float angle in island.Angles)
                    {
                        Vector2 direction = Direction(angle);
                        float run = island.Height > 4 ? 20 : 12;
                        for (int k = 0; k <= 6; k++)
                        {
                            var p = island.Center + direction * Mathf.Lerp(island.Radius - 1.5f, island.Radius + run, k / 6f);
                            Anchor(island.Id + "_Ramp" + angle + "_" + k, anchors, At(p));
                        }
                    }
                }
                foreach (var p in new[] { new Vector2(0, -38), new Vector2(-34, -30), new Vector2(-39, -5), new Vector2(-35, 22),
                    new Vector2(-14, 40), new Vector2(15, 37), new Vector2(39, 14), new Vector2(37, -24), new Vector2(15, -38) })
                    Anchor("OuterLoop_" + anchors.childCount, anchors, At(p));
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45;
                    var normal = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0, Mathf.Sin(angle * Mathf.Deg2Rad));
                    float distance = i % 2 == 0 ? 46 : 80 / Mathf.Sqrt(2);
                    var wall = Group("PlayBoundary_" + angle, bounds);
                    wall.position = normal * (distance + .5f) + Vector3.up * 8;
                    wall.rotation = Quaternion.Euler(0, -angle, 0);
                    var box = wall.gameObject.AddComponent<BoxCollider>();
                    box.size = new Vector3(1, 20, i % 2 == 0 ? 69 : 19);
                    var modifier = wall.gameObject.AddComponent<NavMeshModifier>(); modifier.ignoreFromBuild = true;
                    var volume = Group("Outside_NotWalkable_" + angle, outside);
                    volume.position = normal * (distance - .4f + 60) + Vector3.up * 24;
                    volume.rotation = Quaternion.Euler(0, -angle, 0);
                    var exclusion = volume.gameObject.AddComponent<NavMeshModifierVolume>();
                    exclusion.size = new Vector3(120, 80, 280); exclusion.area = NavMesh.GetAreaFromName("Not Walkable");
                }
                var sun = Group("Directional Light", null).gameObject.AddComponent<Light>();
                sun.type = LightType.Directional; sun.intensity = 1.5f; sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(48, -35, 0);
                RenderSettings.sun = sun; RenderSettings.skybox = null; RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.57f, .61f, .66f);
                RenderSettings.ambientEquatorColor = new Color(.43f, .45f, .42f);
                RenderSettings.ambientGroundColor = new Color(.27f, .28f, .25f);
                var camera = Group("Main Camera", null).gameObject.AddComponent<Camera>();
                camera.tag = "MainCamera"; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.10f, .13f, .15f); camera.allowHDR = true;
                camera.nearClipPlane = .1f; camera.farClipPlane = 400;
                camera.orthographic = true; camera.orthographicSize = 65;
                camera.transform.position = new Vector3(77, 83, -82); camera.transform.LookAt(new Vector3(0, 0, 4));
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                surface = root.gameObject.AddComponent<NavMeshSurface>();
                surface.collectObjects = CollectObjects.Children; surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.overrideVoxelSize = true; surface.voxelSize = .16f; surface.minRegionArea = 2;
                surface.BuildNavMesh();
                if (surface.navMeshData == null) throw new InvalidOperationException("NavMesh bake failed.");
                AssetDatabase.CreateAsset(surface.navMeshData, Data + "/NavMesh-Test_2_Stage.asset");
                EditorUtility.SetDirty(surface); AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Scene save failed.");
                foreach (var other in others) other.RemoveData();
                var validation = Validate(root, groundCollider, colliders, anchors);
                File.WriteAllText(Reports + "/verification.json", JsonConvert.SerializeObject(validation, Formatting.Indented));
                if (Hash(SourcePath) != sourceHash) throw new InvalidOperationException("Source C scene changed.");
                File.WriteAllText(Reports + "/source-preservation.json", JsonConvert.SerializeObject(new { source = SourcePath, sha256 = sourceHash, unchanged = true, previousSceneDirtyBefore = wasDirty, previousSceneDirtyAfter = previous.isDirty }, Formatting.Indented));
                Debug.Log("STAGE2_BLOCKOUT_SUCCESS: five islands, nine ramps, three structural bridges; " + anchors.childCount + " connected probes.");
            }
            finally
            {
                if (surface != null) surface.RemoveData();
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                foreach (var other in others) if (other != null && other.isActiveAndEnabled) other.AddData();
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                Selection.objects = selection;
            }
            VerifySavedAndCapture();
        }

        private static object Validate(Transform root, MeshCollider ground, List<Collider> surfaces, Transform anchors)
        {
            Physics.SyncTransforms();
            if (ground.sharedMesh != ground.GetComponent<MeshFilter>().sharedMesh) throw new InvalidOperationException("Ground collision mismatch.");
            foreach (var collider in surfaces.OfType<MeshCollider>())
                if (collider.sharedMesh != collider.GetComponent<MeshFilter>().sharedMesh) throw new InvalidOperationException("Structural collision mismatch.");
            int flatSamples = 0;
            foreach (var clear in new[] { (Vector2.zero, 8f), (Start, 6f) })
            {
                for (float x = -clear.Item2; x <= clear.Item2; x++)
                    for (float z = -clear.Item2; z <= clear.Item2; z++)
                    {
                        var offset = new Vector2(x, z); if (offset.magnitude > clear.Item2) continue;
                        var p = clear.Item1 + offset;
                        if (!ground.Raycast(new Ray(new Vector3(p.x, 60, p.y), Vector3.down), out var hit, 100) || Mathf.Abs(hit.point.y) > .01f)
                            throw new InvalidOperationException("Reserved clear area is not flat.");
                        flatSamples++;
                    }
            }
            if (!NavMesh.SamplePosition(Vector3.zero, out var center, .8f, NavMesh.AllAreas)) throw new InvalidOperationException("No central NavMesh.");
            var paths = new List<object>();
            foreach (Transform anchor in anchors)
            {
                var ray = new Ray(anchor.position + Vector3.up * 50, Vector3.down);
                float y = float.NegativeInfinity;
                foreach (var collider in surfaces) if (collider.Raycast(ray, out var hit, 100)) y = Mathf.Max(y, hit.point.y);
                if (float.IsNegativeInfinity(y)) throw new InvalidOperationException("No ground below " + anchor.name);
                var p = new Vector3(anchor.position.x, y, anchor.position.z);
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(p, out var point, 1f, NavMesh.AllAreas) || Mathf.Abs(point.position.y - y) > .5f
                    || !NavMesh.CalculatePath(point.position, center.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("Unreachable structure probe: " + anchor.name);
                paths.Add(new { anchor.name, height = y, corners = path.corners.Length });
            }
            var nav = NavMesh.CalculateTriangulation();
            int disconnected = 0;
            for (int i = 0; i < nav.indices.Length; i += 3)
            {
                var p = (nav.vertices[nav.indices[i]] + nav.vertices[nav.indices[i + 1]] + nav.vertices[nav.indices[i + 2]]) / 3;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(p, center.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) disconnected++;
            }
            if (disconnected != 0 || nav.vertices.Any(p => Boundary(new Vector2(p.x, p.z)) > .1f))
                throw new InvalidOperationException("Disconnected NavMesh or out-of-bounds vertices: " + disconnected);
            var all = root.GetComponentsInChildren<Transform>(true);
            if (all.Any(t => PrefabUtility.IsPartOfPrefabInstance(t.gameObject))) throw new InvalidOperationException("Decorative prefab found.");
            return new
            {
                scene = ScenePath,
                islands = 5,
                ramps = 9,
                structuralBridges = 3,
                decorativePrefabs = 0,
                gameplayActors = 0,
                terrainMeshMatchesCollider = true,
                flatAreaSamples = flatSamples,
                boundaryColliders = root.Find("03_Playable_Bounds").GetComponentsInChildren<BoxCollider>().Length,
                connectedProbeCount = paths.Count,
                probes = paths,
                navMeshTriangles = nav.indices.Length / 3,
                disconnectedNavMeshTriangles = disconnected,
                outsideNavMeshVertices = 0
            };
        }

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name); if (parent != null) go.transform.SetParent(parent, false); return go.transform;
        }
        private static void Anchor(string name, Transform parent, Vector3 position) { Group(name, parent).position = position; }
        private static Vector2 Direction(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
        private static Vector3 At(Vector2 p) => new Vector3(p.x, Height(p), p.y);
        private static float Boundary(Vector2 p) => Mathf.Max(Mathf.Abs(p.x) - 46, Mathf.Abs(p.y) - 46, (Mathf.Abs(p.x) + Mathf.Abs(p.y) - 80) / Mathf.Sqrt(2));
        private static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        private static float WaterDistance(Vector2 p, Vector2[] line)
        {
            float distance = float.PositiveInfinity;
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector2 ab = line[i + 1] - line[i];
                distance = Mathf.Min(distance, Vector2.Distance(p, line[i] + ab * Mathf.Clamp01(Vector2.Dot(p - line[i], ab) / ab.sqrMagnitude)));
            }
            return distance;
        }
        private static float RampHeight(Island island, Vector2 p, float degrees)
        {
            var direction = Direction(degrees); var delta = p - island.Center;
            float run = island.Height > 4 ? 20 : 12;
            float along = Vector2.Dot(delta, direction);
            if (along < island.Radius - 2 || along > island.Radius + run + 1) return 0;
            float across = Mathf.Abs(delta.x * direction.y - delta.y * direction.x);
            return island.Height * (1 - Smooth(island.Radius - 1.5f, island.Radius + run, along)) * (1 - Smooth(4, 5.5f, across));
        }
        private static float Height(Vector2 p)
        {
            float h = .12f * (Mathf.PerlinNoise(p.x * .065f + 10, p.y * .065f + 10) - .5f);
            float water = Mathf.Min(WaterDistance(p, WestWater), WaterDistance(p, EastWater));
            h = Mathf.Lerp(-.18f, h, Smooth(2.5f, 5, water));
            foreach (var island in Islands)
            {
                float shoulder = island.Height > 4 ? 1.1f : 2.2f;
                float top = island.Height * (1 - Smooth(island.Radius - .3f, island.Radius + shoulder, Vector2.Distance(p, island.Center)));
                foreach (float angle in island.Angles) top = Mathf.Max(top, RampHeight(island, p, angle));
                if (top > 0) h = Mathf.Max(h, top);
            }
            h *= Smooth(8.5f, 11, p.magnitude) * Smooth(6.5f, 9, Vector2.Distance(p, Start));
            float outside = Boundary(p);
            return Mathf.Lerp(h, 6 + 1.2f * Mathf.Sin(p.x * .19f) * Mathf.Cos(p.y * .13f), Smooth(.7f, 7, outside));
        }
        private static int Zone(Vector2 p)
        {
            if (Boundary(p) > .7f) return 4;
            foreach (var island in Islands) if (Vector2.Distance(p, island.Center) < island.Radius - .2f) return 1;
            foreach (var island in Islands) foreach (float angle in island.Angles) if (RampHeight(island, p, angle) > .08f) return 2;
            return Mathf.Min(WaterDistance(p, WestWater), WaterDistance(p, EastWater)) < 4 && p.magnitude > 11 && Vector2.Distance(p, Start) > 9 ? 3 : 0;
        }
        private static Mesh GroundMesh()
        {
            const int n = 217; const float step = .5f;
            var vertices = new List<Vector3>(); var uv = new List<Vector2>();
            var triangles = Enumerable.Range(0, 5).Select(_ => new List<int>()).ToArray();
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                var p = new Vector2(-54 + x * step, -54 + z * step); vertices.Add(At(p)); uv.Add(p * .1f);
            }
            bool Inside(int index) { var v = vertices[index]; return Mathf.Abs(v.x) + Mathf.Abs(v.z) <= 94.001f; }
            void Triangle(int a, int b, int c)
            {
                if (!Inside(a) || !Inside(b) || !Inside(c)) return;
                var p = (vertices[a] + vertices[b] + vertices[c]) / 3;
                triangles[Zone(new Vector2(p.x, p.z))].AddRange(new[] { a, b, c });
            }
            for (int z = 0; z < n - 1; z++) for (int x = 0; x < n - 1; x++)
            {
                int a = z * n + x; Triangle(a, a + n, a + 1); Triangle(a + 1, a + n, a + n + 1);
            }
            var edges = new Dictionary<ulong, (int a, int b, int count)>();
            foreach (var list in triangles) for (int i = 0; i < list.Count; i += 3) for (int k = 0; k < 3; k++)
            {
                int a = list[i + k], b = list[i + (k + 1) % 3]; ulong key = ((ulong)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);
                if (edges.TryGetValue(key, out var edge)) edges[key] = (edge.a, edge.b, edge.count + 1); else edges[key] = (a, b, 1);
            }
            int bottomCenter = vertices.Count; vertices.Add(new Vector3(0, -4, 0)); uv.Add(Vector2.zero);
            foreach (var edge in edges.Values.Where(e => e.count == 1))
            {
                int a = vertices.Count; var va = vertices[edge.a]; var vb = vertices[edge.b];
                vertices.Add(new Vector3(va.x, -4, va.z)); uv.Add(new Vector2(va.x, va.z));
                vertices.Add(new Vector3(vb.x, -4, vb.z)); uv.Add(new Vector2(vb.x, vb.z));
                triangles[4].AddRange(new[] { edge.a, edge.b, a + 1, edge.a, a + 1, a, bottomCenter, a + 1, a });
            }
            var mesh = new Mesh { name = "Stage2_Terrain_ClosedShell", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.subMeshCount = 5;
            for (int i = 0; i < 5; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        private static Mesh BridgeMesh(Vector2 center)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            float[] xs = { -9, -5, 5, 9 };
            foreach (float x in xs)
            {
                float y = Mathf.Abs(x) > 8 ? Mathf.Max(Height(center + new Vector2(x, -4)), Height(center + new Vector2(x, 4))) + .02f : .35f;
                vertices.Add(new Vector3(x, y, -4)); vertices.Add(new Vector3(x, y, 4));
                vertices.Add(new Vector3(x, y - .20f, -4)); vertices.Add(new Vector3(x, y - .20f, 4));
            }
            for (int i = 0; i < 3; i++)
            {
                int a = i * 4, b = a + 4;
                triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1, a + 2, b + 2, a + 3, b + 2, b + 3, a + 3,
                    a, b, b + 2, a, b + 2, a + 2, a + 1, a + 3, b + 3, a + 1, b + 3, b + 1 });
            }
            triangles.AddRange(new[] { 0, 2, 3, 0, 3, 1, 12, 13, 15, 12, 15, 14 });
            var mesh = new Mesh { name = "Stage2_Wide_Deck_ClosedShell" }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        public static void RefineSaved()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
            string sourceHash = Hash(SourcePath);
            var previous = SceneManager.GetActiveScene();
            var opened = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(opened);
                var map = opened.GetRootGameObjects().Single(g => g.name == "Stage2_SunkenVillage_Blockout").transform;
                var ground = map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshFilter>();
                var freshGround = GroundMesh(); freshGround.name = "Stage2_Ground";
                EditorUtility.CopySerialized(freshGround, ground.sharedMesh); Object.DestroyImmediate(freshGround);
                ground.GetComponent<MeshCollider>().sharedMesh = null; ground.GetComponent<MeshCollider>().sharedMesh = ground.sharedMesh;
                EditorUtility.SetDirty(ground.sharedMesh);
                for (int i = 0; i < 3; i++)
                {
                    var filter = map.Find("02_Structural_Bridges").GetChild(i).GetComponent<MeshFilter>();
                    var fresh = BridgeMesh(BridgeCenters[i]); fresh.name = "Stage2_Bridge_" + (i + 1);
                    EditorUtility.CopySerialized(fresh, filter.sharedMesh); Object.DestroyImmediate(fresh);
                    filter.GetComponent<MeshCollider>().sharedMesh = null; filter.GetComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    EditorUtility.SetDirty(filter.sharedMesh);
                }
                var surface = map.GetComponent<NavMeshSurface>();
                surface.RemoveData(); surface.navMeshData = null; surface.BuildNavMesh();
                var newData = surface.navMeshData;
                if (newData == null) throw new InvalidOperationException("Refined navigation bake failed.");
                string path = Data + "/NavMesh-Test_2_Stage.asset";
                if (!AssetDatabase.DeleteAsset(path)) throw new IOException("Could not replace this builder's navigation output.");
                newData.name = "NavMesh-Test_2_Stage"; AssetDatabase.CreateAsset(newData, path);
                EditorUtility.SetDirty(surface); AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(opened)) throw new IOException("Refined scene save failed.");
            }
            finally
            {
                SceneManager.SetActiveScene(previous); EditorSceneManager.CloseScene(opened, true);
            }
            if (Hash(SourcePath) != sourceHash) throw new InvalidOperationException("Source C scene changed during refinement.");
            VerifySavedAndCapture();
        }

        public static void VerifySavedAndCapture()
        {
            string sourceHash = Hash(SourcePath);
            var previous = SceneManager.GetActiveScene();
            bool previousDirty = previous.isDirty;
            var others = Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s => s.gameObject.scene.IsValid() && s.isActiveAndEnabled).ToArray();
            foreach (var other in others) other.RemoveData();
            var preview = EditorSceneManager.OpenPreviewScene(ScenePath);
            var previewNav = new NavMeshDataInstance();
            var lighting = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(lighting);
                RenderSettings.fog = false; RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.65f, .65f, .65f);
                var roots = preview.GetRootGameObjects();
                RenderSettings.sun = roots.SelectMany(g => g.GetComponentsInChildren<Light>()).Single();
                var map = roots.Single(g => g.name == "Stage2_SunkenVillage_Blockout").transform;
                var ground = map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();
                var colliders = new List<Collider> { ground };
                colliders.AddRange(map.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>());
                var surface = map.GetComponent<NavMeshSurface>();
                // NavMeshSurface deliberately ignores preview scenes. Register the saved data explicitly.
                previewNav = NavMesh.AddNavMeshData(surface.navMeshData, surface.transform.position, surface.transform.rotation);
                File.WriteAllText(Reports + "/verification.json", JsonConvert.SerializeObject(Validate(map, ground, colliders, map.Find("04_Layout_Anchors")), Formatting.Indented));
                if (!ground.Raycast(new Ray(new Vector3(-18, 60, -6), Vector3.down), out var bed, 100) || bed.point.y > -.10f)
                    throw new InvalidOperationException("Shallow channel depression did not persist.");
                var camera = roots.SelectMany(g => g.GetComponentsInChildren<Camera>()).Single();
                camera.scene = preview; camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
                Capture(camera, Reports + "/overview.png");
                camera.orthographicSize = 59; camera.transform.SetPositionAndRotation(new Vector3(0, 120, 0), Quaternion.Euler(90, 0, 0));
                Capture(camera, Reports + "/top.png");
                camera.orthographic = false; camera.fieldOfView = 62;
                camera.transform.position = new Vector3(1.4f, 2.2f, -33); camera.transform.LookAt(new Vector3(0, 1.5f, 12));
                Capture(camera, Reports + "/start.png");
                File.WriteAllText(Reports + "/saved-scene-verification.json", JsonConvert.SerializeObject(new
                {
                    reloadedFromDisk = true,
                    isolatedPreviewScene = true,
                    decorativePrefabs = 0,
                    sourceSceneUnchanged = Hash(SourcePath) == sourceHash,
                    sourceSceneDirtyStatePreserved = previous.isDirty == previousDirty,
                    shallowBedHeight = bed.point.y,
                    colliderMeshMatchesRenderer = true
                }, Formatting.Indented));
            }
            finally
            {
                previewNav.Remove();
                EditorSceneManager.ClosePreviewScene(preview);
                SceneManager.SetActiveScene(previous); EditorSceneManager.CloseScene(lighting, true);
                foreach (var other in others) if (other != null && other.isActiveAndEnabled) other.AddData();
            }
            Debug.Log("STAGE2_SAVED_SCENE_VERIFIED: isolated scene render, original C unchanged.");
        }
        private static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material[] materials)
        {
            var go = Group(name, parent).gameObject; go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials; go.AddComponent<MeshCollider>().sharedMesh = mesh; return go;
        }
        private static Material MakeMaterial(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit"); if (shader == null) throw new InvalidOperationException("URP Lit is unavailable.");
            var material = new Material(shader) { name = "Stage2_" + name }; material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", .05f);
            AssetDatabase.CreateAsset(material, Materials + "/" + material.name + ".mat"); return material;
        }
        private static void EnsureFolder(string path)
        {
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        private static string Hash(string path)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
        private static void Capture(Camera camera, string path)
        {
            var hdr = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(1600, 1000, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active; var target = camera.targetTexture; var image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = hdr; camera.Render(); bool sRGB = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(hdr, ldr); } finally { GL.sRGBWrite = sRGB; }
                RenderTexture.active = ldr; image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); image.Apply(); File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = target; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr); Object.DestroyImmediate(image);
            }
        }
    }
}
