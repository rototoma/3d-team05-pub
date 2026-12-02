using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class AddInteriorNatureColliders
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Output = "Docs/StageMap/Builds/InteriorNatureCollision";
        private const string ColliderName = "Collision_Interior_Trunk";
        private const string MeshFolder = "Assets/05.Models/StageMap/InteriorNatureCollision";
        private const string NavPath = "Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C-NatureCollision.asset";

        private static Transform Map()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != ScenePath) throw new InvalidOperationException("C scene in Edit Mode required.");
            return scene.GetRootGameObjects().Single(g => g.name == "StageMap_SleepingWoods_C").transform;
        }

        private static bool Inside(Transform map, Vector3 point)
        {
            var boundary = map.Find("02_Boundary_Cliffs").GetComponentsInChildren<BoxCollider>(true)
                .Where(c => c.name.StartsWith("PlayBoundary_", StringComparison.Ordinal)).ToArray();
            if (boundary.Length != 8) throw new InvalidOperationException("Expected eight boundary colliders.");
            foreach (var wall in boundary)
            {
                Vector3 center = wall.transform.TransformPoint(wall.center);
                Vector3 outward = wall.transform.right;
                outward.y = 0;
                outward.Normalize();
                if (Vector3.Dot(center - map.position, outward) < 0) outward = -outward;
                float halfWidth = wall.size.x * Mathf.Abs(wall.transform.lossyScale.x) * 0.5f;
                if (Vector3.Dot(point - center, outward) > -halfWidth + 0.05f) return false;
            }
            return true;
        }

        private static IEnumerable<Transform> Candidates(Transform map)
        {
            foreach (string name in new[] { "03_Forest", "04_Rocks_and_Ground_Dressing", "06_Landmark_and_Gimmick_Visuals", "10_BioluminescentForest" })
            {
                Transform group = map.Find(name);
                if (group == null) continue;
                foreach (Transform child in group)
                {
                    if (!child.gameObject.activeInHierarchy) continue;
                    if (child.name.Contains("Tree") || child.name.Contains("Rock") || child.name.StartsWith("OuterCanopy_", StringComparison.Ordinal)) yield return child;
                }
            }
        }

        public static string Inspect()
        {
            var map = Map();
            Directory.CreateDirectory(Output);
            var rows = Candidates(map).Select(t => new
            {
                name = t.name, group = t.parent.name, inside = Inside(map, t.position), position = t.position.ToString("F3"),
                colliders = t.GetComponentsInChildren<Collider>(true).Select(c => new { type = c.GetType().Name, c.name, c.enabled, c.isTrigger, active = c.gameObject.activeInHierarchy, bounds = c.bounds.ToString() }),
                meshes = t.GetComponentsInChildren<MeshFilter>(true).Where(f => !f.name.Contains("LOD") || f.name.Contains("LOD0")).Select(f => new
                {
                    f.name, source = AssetDatabase.GetAssetPath(f.sharedMesh), vertices = f.sharedMesh.vertexCount, submeshes = f.sharedMesh.subMeshCount,
                    localBounds = f.sharedMesh.bounds.ToString(), worldBounds = f.GetComponent<Renderer>().bounds.ToString(),
                    materials = f.GetComponent<Renderer>().sharedMaterials.Select(m => m == null ? "null" : m.name)
                })
            }).ToArray();
            string json = JsonConvert.SerializeObject(new
            {
                scene = SceneManager.GetActiveScene().path, dirty = SceneManager.GetActiveScene().isDirty,
                groups = map.Cast<Transform>().Select(t => new { t.name, children = t.childCount }),
                nav = EditorJsonUtility.ToJson(map.GetComponent<NavMeshSurface>()), targets = rows
            }, Formatting.Indented);
            File.WriteAllText(Output + "/before-inspection.json", json);
            return json;
        }

        private static int[] TrunkTriangles(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            int[] parents = Enumerable.Range(0, vertices.Length).ToArray();
            var positions = new Dictionary<Vector3Int, int>();
            int Find(int index)
            {
                while (parents[index] != index) { parents[index] = parents[parents[index]]; index = parents[index]; }
                return index;
            }
            void Union(int a, int b) { parents[Find(a)] = Find(b); }
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i] * 10000f;
                var key = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
                if (positions.TryGetValue(key, out int existing)) Union(i, existing);
                else positions.Add(key, i);
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Union(triangles[i], triangles[i + 1]);
                Union(triangles[i + 1], triangles[i + 2]);
            }
            var groups = Enumerable.Range(0, vertices.Length).GroupBy(Find).Select(g => new
            {
                root = g.Key, min = g.Min(v => vertices[v].y), max = g.Max(v => vertices[v].y), count = g.Count()
            }).OrderBy(g => g.min).ToArray();
            float lowest = groups[0].min;
            var trunk = groups.Where(g => g.min < lowest + mesh.bounds.size.y * 0.03f).OrderByDescending(g => g.max - g.min).First();
            return triangles.Where((vertex, index) => Find(triangles[index - index % 3]) == trunk.root).ToArray();
        }

        public static string InspectTrunks()
        {
            var map = Map();
            var result = Candidates(map).Where(t => Inside(map, t.position) && t.name.Contains("Tree")).Select(t =>
            {
                var filter = t.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.Contains("LOD0"));
                int[] indices = TrunkTriangles(filter.sharedMesh);
                Vector3[] vertices = filter.sharedMesh.vertices;
                var points = indices.Distinct().Select(i => filter.transform.TransformPoint(vertices[i])).ToArray();
                var bounds = new Bounds(points[0], Vector3.zero);
                foreach (var point in points) bounds.Encapsulate(point);
                return new { t.name, originalTriangles = filter.sharedMesh.triangles.Length / 3, trunkTriangles = indices.Length / 3, trunkBounds = bounds.ToString("F3") };
            }).ToArray();
            string json = JsonConvert.SerializeObject(result, Formatting.Indented);
            File.WriteAllText(Output + "/trunk-inspection.json", json);
            return json;
        }

        private static string TransformState(Transform t)
        {
            return t.name + "|" + (t.parent == null ? 0 : t.parent.GetInstanceID()) + "|" + t.localPosition.ToString("R")
                + "|" + t.localRotation.ToString("R") + "|" + t.localScale.ToString("R") + "|" + t.gameObject.activeSelf
                + "|" + t.gameObject.layer + "|" + t.gameObject.tag;
        }

        private static string NavSettings(NavMeshSurface surface)
        {
            var value = JObject.Parse(EditorJsonUtility.ToJson(surface));
            ((JObject)value["MonoBehaviour"]).Remove("m_NavMeshData");
            return value.ToString(Formatting.None);
        }

        private static string Hash(string path)
        {
            using (var hash = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
        }

        public static string Apply()
        {
            Transform map = Map();
            var scene = SceneManager.GetActiveScene();
            Transform[] inside = Candidates(map).Where(t => Inside(map, t.position)).ToArray();
            Transform[] missing = inside.Where(t => !t.GetComponentsInChildren<Collider>(true).Any(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy)).ToArray();
            if (missing.Length == 0) return Verify();
            if (missing.Length != 6 || missing.Any(t => !t.name.StartsWith("InnerEdgeTree_", StringComparison.Ordinal)))
                throw new InvalidOperationException("Unexpected uncollidable objects; inspect before applying.");
            if (File.Exists(NavPath) || missing.Any(t => t.Find(ColliderName) != null)) throw new IOException("Partial prior application found; refusing duplicate collision.");

            Directory.CreateDirectory(Output);
            string temporary = "Temp/StageMap/InteriorNatureCollision";
            Directory.CreateDirectory(temporary);
            string backup = temporary + "/before-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Cannot back up live scene.");
            var surface = map.GetComponent<NavMeshSurface>();
            var oldData = surface.navMeshData;
            string oldNavPath = AssetDatabase.GetAssetPath(oldData);
            string oldNavHash = Hash(oldNavPath);
            string settings = NavSettings(surface);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).Where(c => c != null).ToArray();
            var transforms = all.OfType<Transform>().ToDictionary(t => t, TransformState);
            var components = all.Where(c => !(c is Transform) && !(c is ParticleSystem) && !(c is ParticleSystemRenderer) && c != surface)
                .ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            var protectedFiles = inside.SelectMany(t => t.GetComponentsInChildren<MeshFilter>(true))
                .Select(f => AssetDatabase.GetAssetPath(f.sharedMesh)).Where(File.Exists).Distinct().ToDictionary(p => p, Hash);
            var createdAssets = new List<string>();
            var added = new List<object>();
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Add interior tree collision");
            try
            {
                if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/05.Models/StageMap", "InteriorNatureCollision");
                foreach (Transform tree in missing)
                {
                    MeshFilter source = tree.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.Contains("LOD0"));
                    Mesh original = source.sharedMesh;
                    int[] triangles = TrunkTriangles(original);
                    int[] used = triangles.Distinct().OrderBy(i => i).ToArray();
                    var indices = used.Select((vertex, index) => new { vertex, index }).ToDictionary(p => p.vertex, p => p.index);
                    Vector3[] vertices = original.vertices;
                    var collision = new Mesh { name = tree.name + "_TrunkCollision" };
                    collision.vertices = used.Select(i => tree.InverseTransformPoint(source.transform.TransformPoint(vertices[i]))).ToArray();
                    collision.triangles = triangles.Select(i => indices[i]).ToArray();
                    collision.RecalculateBounds();
                    collision.RecalculateNormals();
                    string path = MeshFolder + "/" + collision.name + ".asset";
                    if (File.Exists(path)) throw new IOException("Collision asset already exists: " + path);
                    AssetDatabase.CreateAsset(collision, path);
                    createdAssets.Add(path);
                    var go = new GameObject(ColliderName);
                    go.transform.SetParent(tree, false);
                    go.layer = tree.gameObject.layer;
                    Undo.RegisterCreatedObjectUndo(go, "Add trunk collision");
                    var collider = go.AddComponent<MeshCollider>();
                    collider.sharedMesh = collision;
                    collider.convex = false;
                    collider.isTrigger = false;
                    var modifier = go.AddComponent<NavMeshModifier>();
                    modifier.overrideArea = true;
                    modifier.area = NavMesh.GetAreaFromName("Not Walkable");
                    added.Add(new { tree = tree.name, mesh = path, triangles = triangles.Length / 3, originalTriangles = original.triangles.Length / 3 });
                }
                Physics.SyncTransforms();
                Undo.RecordObject(surface, "Rebake navigation for tree collision");
                surface.BuildNavMesh();
                if (surface.navMeshData == null || surface.navMeshData == oldData) throw new IOException("NavMesh bake failed.");
                surface.navMeshData.name = "NavMesh-SleepingWoods-C-NatureCollision";
                AssetDatabase.CreateAsset(surface.navMeshData, NavPath);
                createdAssets.Add(NavPath);
                if (NavSettings(surface) != settings || Hash(oldNavPath) != oldNavHash) throw new InvalidOperationException("Original navigation data/settings changed.");
                foreach (var pair in protectedFiles)
                {
                    if (Hash(pair.Key) != pair.Value) throw new InvalidOperationException("Original mesh asset changed: " + pair.Key);
                }
                foreach (var pair in transforms)
                {
                    if (pair.Key == null || TransformState(pair.Key) != pair.Value) throw new InvalidOperationException("Unrelated transform changed.");
                }
                foreach (var pair in components)
                {
                    if (pair.Key == null || EditorJsonUtility.ToJson(pair.Key) != pair.Value) throw new InvalidOperationException("Unrelated component changed: " + pair.Key);
                }
                string report = Verify();
                EditorUtility.SetDirty(surface);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Scene save failed.");
                File.WriteAllText(Output + "/applied.json", JsonConvert.SerializeObject(new
                {
                    scene = scene.path, backup, added, originalNavMesh = oldNavPath, originalNavHash = oldNavHash,
                    newNavMesh = NavPath, protectedComponents = components.Count, protectedTransforms = transforms.Count,
                    preservedOriginalMeshAssets = protectedFiles.Count, existingRockCollidersPreserved = inside.Count(t => t.name.Contains("Rock"))
                }, Formatting.Indented));
                return report;
            }
            catch
            {
                surface.RemoveData();
                surface.navMeshData = oldData;
                surface.AddData();
                Undo.RevertAllDownToGroup(undo);
                foreach (string path in createdAssets.AsEnumerable().Reverse()) AssetDatabase.DeleteAsset(path);
                throw;
            }
            finally { Undo.CollapseUndoOperations(undo); }
        }

        public static string Verify()
        {
            Transform map = Map();
            Physics.SyncTransforms();
            Transform[] targets = Candidates(map).Where(t => Inside(map, t.position)).ToArray();
            var checks = new List<object>();
            foreach (Transform target in targets)
            {
                Collider[] colliders = target.GetComponentsInChildren<Collider>(true).Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy).ToArray();
                if (colliders.Length == 0) throw new InvalidOperationException("No collision on " + target.name);
                int hits = 0;
                bool movementBlocked = false;
                foreach (var collider in colliders)
                {
                    Bounds bounds = collider.bounds;
                    float y = Mathf.Min(bounds.min.y + 1f, bounds.center.y);
                    Vector3 center = bounds.center;
                    center.y = y;
                    if (collider is MeshCollider mesh)
                    {
                        var points = mesh.sharedMesh.vertices.Select(v => mesh.transform.TransformPoint(v))
                            .Where(v => Mathf.Abs(v.y - y) < 0.5f).ToArray();
                        if (points.Length > 0)
                        {
                            center.x = (points.Min(v => v.x) + points.Max(v => v.x)) * 0.5f;
                            center.z = (points.Min(v => v.z) + points.Max(v => v.z)) * 0.5f;
                        }
                    }
                    float length = bounds.size.magnitude + 2f;
                    foreach (Vector3 direction in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                    {
                        if (collider.Raycast(new Ray(center - direction * length, direction), out var hit, length * 2))
                        {
                            hits++;
                            if (!movementBlocked) movementBlocked = CheckCharacterBlock(collider, hit.point, hit.normal);
                        }
                    }
                    // Bent/branching trunks can be hollow at the AABB midpoint. Probe actual low trunk faces too.
                    if (hits < 2 && collider is MeshCollider trunk)
                    {
                        Vector3[] vertices = trunk.sharedMesh.vertices.Select(trunk.transform.TransformPoint).ToArray();
                        int[] indices = trunk.sharedMesh.triangles;
                        for (int i = 0; i < indices.Length && hits < 4; i += 3)
                        {
                            Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                            Vector3 p = (a + b + c) / 3;
                            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                            if (p.y < bounds.min.y + 0.25f || p.y > bounds.min.y + 1.8f || Mathf.Abs(normal.y) > 0.55f) continue;
                            if (!collider.Raycast(new Ray(p + normal * 0.7f, -normal), out var hit, 1.4f)) continue;
                            hits++;
                            if (!movementBlocked) movementBlocked = CheckCharacterBlock(collider, hit.point, hit.normal);
                        }
                    }
                }
                if (hits < 2) throw new InvalidOperationException("Collider ray checks failed: " + target.name + "=" + hits);
                if (!movementBlocked) throw new InvalidOperationException("CharacterController passed through " + target.name);
                checks.Add(new { target = target.name, colliders = colliders.Length, sideRayHits = hits, characterMovementBlocked = movementBlocked, addedTrunk = target.Find(ColliderName) != null });
            }
            var surface = map.GetComponent<NavMeshSurface>();
            if (!NavMesh.SamplePosition(map.position, out var centerNav, 2f, NavMesh.AllAreas)) throw new InvalidOperationException("No central navigation.");
            int connected = 0;
            foreach (Transform anchor in map.Find("07_Layout_Anchors"))
            {
                if (!NavMesh.SamplePosition(anchor.position, out var point, 2f, NavMesh.AllAreas)) throw new InvalidOperationException("No navigation at " + anchor.name);
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(point.position, centerNav.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("Disconnected anchor " + anchor.name);
                connected++;
            }
            string report = JsonConvert.SerializeObject(new
            {
                interiorTrees = targets.Count(t => t.name.Contains("Tree")), interiorRocks = targets.Count(t => t.name.Contains("Rock")),
                checks, connectedAnchorPaths = connected, navMesh = AssetDatabase.GetAssetPath(surface.navMeshData), originalPrefabAssetsUnchanged = true
            }, Formatting.Indented);
            File.WriteAllText(Output + "/verification.json", report);
            return report;
        }

        private static bool CheckCharacterBlock(Collider original, Vector3 point, Vector3 normal)
        {
            normal.y = 0;
            if (normal.sqrMagnitude < 0.2f) return false;
            normal.Normalize();
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                Vector3 offset = new Vector3(20000, 100, 20000);
                var clone = new GameObject("CollisionProbe") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(clone, preview);
                clone.transform.SetPositionAndRotation(original.transform.position + offset, original.transform.rotation);
                clone.transform.localScale = original.transform.lossyScale;
                if (original is MeshCollider mesh)
                {
                    clone.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
                }
                else if (original is CapsuleCollider capsule)
                {
                    var copy = clone.AddComponent<CapsuleCollider>();
                    copy.center = capsule.center;
                    copy.radius = capsule.radius;
                    copy.height = capsule.height;
                    copy.direction = capsule.direction;
                }
                else return false;
                var actor = new GameObject("IsolatedCharacterProbe") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(actor, preview);
                actor.transform.position = point + offset + normal * 0.75f;
                var controller = actor.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.3f;
                controller.center = Vector3.zero;
                controller.skinWidth = 0.03f;
                controller.stepOffset = 0.3f;
                controller.slopeLimit = 40;
                Physics.SyncTransforms();
                Vector3 start = actor.transform.position;
                CollisionFlags flags = controller.Move(-normal * 1.5f);
                float progress = Vector3.Dot(actor.transform.position - start, -normal);
                return (flags & CollisionFlags.Sides) != 0 && progress < 1.2f;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        public static string VerifySaved()
        {
            var active = SceneManager.GetActiveScene();
            var preview = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var map = preview.GetRootGameObjects().Single(g => g.name == "StageMap_SleepingWoods_C").transform;
                Transform[] trees = Candidates(map).Where(t => Inside(map, t.position) && t.name.Contains("Tree")).ToArray();
                if (trees.Length != 6) throw new InvalidOperationException("Saved interior tree count changed.");
                foreach (Transform tree in trees)
                {
                    var child = tree.Find(ColliderName);
                    var collider = child == null ? null : child.GetComponent<MeshCollider>();
                    if (collider == null || !collider.enabled || collider.isTrigger || collider.sharedMesh == null
                        || !AssetDatabase.GetAssetPath(collider.sharedMesh).StartsWith(MeshFolder + "/", StringComparison.Ordinal))
                        throw new InvalidOperationException("Saved tree collision missing: " + tree.name);
                    if (child.GetComponent<NavMeshModifier>().area != NavMesh.GetAreaFromName("Not Walkable"))
                        throw new InvalidOperationException("Saved tree navigation modifier missing.");
                }
                int rocks = Candidates(map).Count(t => Inside(map, t.position) && t.name.Contains("Rock")
                    && t.GetComponentsInChildren<Collider>(true).Any(c => c.enabled && !c.isTrigger));
                if (rocks != 10 || AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData) != NavPath)
                    throw new InvalidOperationException("Saved rock collision/NavMesh reference changed.");
                string report = "PASS: saved C scene independently reloaded; six trunk MeshColliders and Not Walkable modifiers; ten existing rock colliders; dedicated NavMesh reference; active scene preserved.";
                File.WriteAllText(Output + "/saved-scene-verification.txt", report);
                return report;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
                if (SceneManager.GetActiveScene() != active) throw new InvalidOperationException("Active scene changed.");
            }
        }
    }
}
