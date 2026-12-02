using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CodexBoundaryRockAudit
{
    private const string Output = "Temp/StageMap/ClosedBoundaryRocks";

    [InitializeOnLoadMethod]
    private static void Schedule()
    {
        EditorApplication.delayCall += Audit;
        EditorApplication.update += Poll;
    }

    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Output + "/apply.request")) return;
        File.Delete(Output + "/apply.request");
        Apply();
    }

    private static void Apply()
    {
        try
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.path.EndsWith("Test_Stage_Map_C.unity", StringComparison.Ordinal))
                throw new InvalidOperationException("C scene in Edit Mode required.");
            if (File.Exists(Output + "/before-live.unity")) throw new IOException("Already prepared; refusing to overwrite backup.");
            if (!EditorSceneManager.SaveScene(scene, Output + "/before-live.unity", true)) throw new IOException("Cannot back up live scene.");
            var map = scene.GetRootGameObjects().Single(g => g.name == "StageMap_SleepingWoods_C").transform;
            var boundary = map.Find("02_Boundary_Cliffs");
            var targets = boundary.Cast<Transform>().Where(t => t.name.StartsWith("BoundaryCliff_", StringComparison.Ordinal)
                && Analyze(t.GetComponentInChildren<MeshFilter>(true).sharedMesh).openEdges > 0).ToArray();
            if (targets.Length != 6) throw new InvalidOperationException("Expected exactly six open boundary rocks.");
            var oldVisuals = targets.Select(t => PrefabUtility.GetNearestPrefabInstanceRoot(t.GetComponentInChildren<MeshFilter>(true).gameObject)).ToArray();
            var excluded = new HashSet<int>(oldVisuals.SelectMany(g => g.GetComponentsInChildren<Component>(true)).Select(c => c.GetInstanceID()));
            var protectedComponents = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c != null && !excluded.Contains(c.GetInstanceID()) && !(c is Transform) && !(c is ParticleSystem) && !(c is ParticleSystemRenderer))
                .ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            var protectedTransforms = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .Where(t => !excluded.Contains(t.GetInstanceID())).ToDictionary(t => t, TransformState);
            var replacements = new List<Replacement>();
            string root = "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env/Clif/";
            string[] variants = { "01a", "01b", "01c", "01a", "01b", "01c" };
            for (int i = 0; i < targets.Length; i++)
            {
                var holder = targets[i];
                var original = oldVisuals[i];
                var oldMesh = original.GetComponentInChildren<MeshFilter>(true).sharedMesh;
                var oldBounds = LocalBounds(original, holder);
                var oldWorldBounds = original.GetComponentInChildren<Renderer>(true).bounds;
                string replacementPath = root + "EA01_Env_Clif_" + variants[i] + "_PRE.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(replacementPath);
                if (prefab == null || prefab.GetComponentsInChildren<MeshFilter>(true).Any(f => Analyze(f.sharedMesh).openEdges != 0))
                    throw new InvalidOperationException("Replacement must be closed: " + replacementPath);
                Capture(holder, Output + "/before-" + holder.name + ".png");
                var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
                replacement.transform.localPosition = Vector3.zero;
                replacement.transform.localRotation = Quaternion.identity;
                var freshBounds = LocalBounds(replacement, holder);
                replacement.transform.localScale = Vector3.Scale(replacement.transform.localScale, new Vector3(
                    oldBounds.size.x / freshBounds.size.x, oldBounds.size.y / freshBounds.size.y, oldBounds.size.z / freshBounds.size.z));
                freshBounds = LocalBounds(replacement, holder);
                replacement.transform.localPosition += oldBounds.center - freshBounds.center;
                foreach (var collider in replacement.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                var sourceRenderer = original.GetComponentInChildren<MeshRenderer>(true);
                foreach (var renderer in replacement.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.sharedMaterials = sourceRenderer.sharedMaterials;
                    renderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
                    renderer.receiveShadows = sourceRenderer.receiveShadows;
                    renderer.renderingLayerMask = sourceRenderer.renderingLayerMask;
                    renderer.gameObject.layer = sourceRenderer.gameObject.layer;
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, GameObjectUtility.GetStaticEditorFlags(sourceRenderer.gameObject));
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(replacement.transform);
                foreach (var renderer in replacement.GetComponentsInChildren<MeshRenderer>(true)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                Object.DestroyImmediate(original);
                var actual = replacement.GetComponentInChildren<MeshRenderer>(true).bounds;
                if ((actual.center - oldWorldBounds.center).magnitude > 0.01f || (actual.size - oldWorldBounds.size).magnitude > 0.02f)
                    throw new InvalidOperationException("Boundary rock bounds changed: " + holder.name);
                Capture(holder, Output + "/after-" + holder.name + ".png");
                replacements.Add(new Replacement
                {
                    name = holder.name,
                    oldMesh = oldMesh.name,
                    newPrefab = replacementPath,
                    centerError = (actual.center - oldWorldBounds.center).magnitude,
                    sizeError = (actual.size - oldWorldBounds.size).magnitude
                });
            }
            foreach (var pair in protectedComponents)
            {
                if (pair.Key == null || EditorJsonUtility.ToJson(pair.Key) != pair.Value) throw new InvalidOperationException("Unrelated component changed: " + pair.Key);
            }
            foreach (var pair in protectedTransforms)
            {
                if (pair.Key == null || TransformState(pair.Key) != pair.Value) throw new InvalidOperationException("Unrelated transform changed.");
            }
            var surface = map.GetComponent<NavMeshSurface>();
            string navPath = AssetDatabase.GetAssetPath(surface.navMeshData);
            int boundaryColliders = boundary.GetComponentsInChildren<Collider>(true).Length;
            if (boundaryColliders != 8) throw new InvalidOperationException("Expected eight unchanged boundary colliders.");
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Scene save failed.");
            scene = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
            map = scene.GetRootGameObjects().Single(g => g.name == "StageMap_SleepingWoods_C").transform;
            boundary = map.Find("02_Boundary_Cliffs");
            if (boundary.Cast<Transform>().Where(t => t.name.StartsWith("BoundaryCliff_", StringComparison.Ordinal))
                .Any(t => t.GetComponentsInChildren<MeshFilter>(true).Any(f => Analyze(f.sharedMesh).openEdges != 0)))
                throw new InvalidOperationException("Open boundary rock survived saved scene reload.");
            if (AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData) != navPath)
                throw new InvalidOperationException("Navigation data changed.");
            if (!NavMesh.SamplePosition(Vector3.zero, out var center, 1.5f, NavMesh.AllAreas)) throw new InvalidOperationException("No center NavMesh.");
            int paths = 0;
            foreach (Transform anchor in map.Find("07_Layout_Anchors"))
            {
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(anchor.position, out var point, 1.5f, NavMesh.AllAreas)
                    || !NavMesh.CalculatePath(point.position, center.position, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) throw new InvalidOperationException("Disconnected path: " + anchor.name);
                paths++;
            }
            File.WriteAllText(Output + "/verification.json", JsonUtility.ToJson(new Verification
            {
                replacements = replacements,
                unchangedComponents = protectedComponents.Count,
                unchangedTransforms = protectedTransforms.Count,
                boundaryColliders = boundaryColliders,
                connectedPaths = paths,
                allBoundaryMeshesClosed = true,
                sceneReloaded = true,
                originalNavMesh = navPath
            }, true));
            Debug.Log("CODEX_CLOSED_BOUNDARY_SUCCESS: six rocks replaced; all sixteen closed; boundary colliders and NavMesh unchanged.");
        }
        catch (Exception exception)
        {
            File.WriteAllText(Output + "/apply-error.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    private static string TransformState(Transform t)
    {
        return t.name + "|" + (t.parent == null ? 0 : t.parent.GetInstanceID()) + "|" + t.localPosition.ToString("R")
            + "|" + t.localRotation.ToString("R") + "|" + t.localScale.ToString("R") + "|" + t.gameObject.activeSelf;
    }

    private static Bounds LocalBounds(GameObject visual, Transform root)
    {
        bool initialized = false;
        var result = new Bounds();
        foreach (var filter in visual.GetComponentsInChildren<MeshFilter>(true))
        {
            var b = filter.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var point = root.InverseTransformPoint(filter.transform.TransformPoint(corner));
                if (!initialized) { result = new Bounds(point, Vector3.zero); initialized = true; }
                else result.Encapsulate(point);
            }
        }
        return result;
    }

    private static void Capture(Transform holder, string file)
    {
        var b = holder.GetComponentInChildren<MeshRenderer>(true).bounds;
        var obj = new GameObject("CodexBoundaryCapture") { hideFlags = HideFlags.HideAndDontSave };
        var cam = obj.AddComponent<Camera>();
        cam.CopyFrom(Camera.main);
        cam.enabled = false; cam.orthographic = false; cam.fieldOfView = 45; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300;
        var outward = new Vector3(b.center.x, 0, b.center.z).normalized;
        cam.transform.position = b.center + (outward + Vector3.up * 0.14f).normalized * b.extents.magnitude * 2.8f;
        cam.transform.LookAt(b.center);
        var target = RenderTexture.GetTemporary(960, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var previous = RenderTexture.active;
        var image = new Texture2D(960, 640, TextureFormat.RGB24, false);
        bool fog = RenderSettings.fog;
        try
        {
            RenderSettings.fog = false;
            cam.targetTexture = target; cam.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 960, 640), 0, 0); image.Apply(); File.WriteAllBytes(file, image.EncodeToPNG());
        }
        finally
        {
            RenderSettings.fog = fog; RenderTexture.active = previous; cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(target); Object.DestroyImmediate(image); Object.DestroyImmediate(obj);
        }
    }

    [Serializable]
    private class Replacement
    {
        public string name, oldMesh, newPrefab;
        public float centerError, sizeError;
    }

    [Serializable]
    private class Verification
    {
        public List<Replacement> replacements;
        public int unchangedComponents, unchangedTransforms, boundaryColliders, connectedPaths;
        public bool allBoundaryMeshesClosed, sceneReloaded;
        public string originalNavMesh;
    }

    private static void Audit()
    {
        if (!File.Exists(Output + "/audit.request")) return;
        File.Delete(Output + "/audit.request");
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
            var scene = SceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Test_Stage_Map_C.unity", StringComparison.Ordinal)) throw new InvalidOperationException("C scene required.");
            var map = scene.GetRootGameObjects().Single(g => g.name == "StageMap_SleepingWoods_C");
            var boundary = map.transform.Find("02_Boundary_Cliffs");
            var data = new AuditData();
            foreach (Transform child in boundary)
            {
                if (!child.name.StartsWith("BoundaryCliff_", StringComparison.Ordinal)) continue;
                var filter = child.GetComponentInChildren<MeshFilter>(true);
                var record = Analyze(filter.sharedMesh);
                record.name = child.name;
                record.prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(filter.gameObject);
                record.worldCenter = filter.GetComponent<Renderer>().bounds.center;
                record.worldSize = filter.GetComponent<Renderer>().bounds.size;
                data.boundary.Add(record);
            }
            string root = "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env";
            foreach (string path in Directory.GetFiles(root, "*.prefab", SearchOption.AllDirectories)
                .Where(p => p.Contains("/Rock/") || p.Contains("\\Rock\\") || p.Contains("/Clif/") || p.Contains("\\Clif\\")))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
                foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var record = Analyze(filter.sharedMesh);
                    record.prefab = path.Replace('\\', '/');
                    record.name = filter.name;
                    data.candidates.Add(record);
                }
            }
            data.sceneDirty = scene.isDirty;
            File.WriteAllText(Output + "/audit.json", JsonUtility.ToJson(data, true));
            Debug.Log("CODEX_BOUNDARY_AUDIT_SUCCESS " + data.boundary.Count + " boundary rocks inspected.");
        }
        catch (Exception exception)
        {
            File.WriteAllText(Output + "/audit-error.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    public static MeshRecord Analyze(Mesh mesh)
    {
        var vertices = mesh.vertices;
        var triangles = mesh.triangles;
        float tolerance = Mathf.Max(mesh.bounds.size.magnitude * 0.000001f, 0.00001f);
        var unique = new Dictionary<Vector3Int, int>();
        var welded = new int[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var p = vertices[i] / tolerance;
            var key = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (!unique.TryGetValue(key, out int index))
            {
                index = unique.Count;
                unique.Add(key, index);
            }
            welded[i] = index;
        }
        var edges = new Dictionary<ulong, int>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = welded[triangles[i]], b = welded[triangles[i + 1]], c = welded[triangles[i + 2]];
            if (a == b || b == c || c == a) continue;
            AddEdge(edges, a, b); AddEdge(edges, b, c); AddEdge(edges, c, a);
        }
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long fileId);
        return new MeshRecord
        {
            mesh = mesh.name,
            meshPath = AssetDatabase.GetAssetPath(mesh),
            meshGuid = guid,
            meshFileId = fileId,
            vertices = vertices.Length,
            triangles = triangles.Length / 3,
            openEdges = edges.Count(p => p.Value == 1),
            nonManifoldEdges = edges.Count(p => p.Value > 2),
            localCenter = mesh.bounds.center,
            localSize = mesh.bounds.size
        };
    }

    private static void AddEdge(Dictionary<ulong, int> edges, int a, int b)
    {
        ulong key = ((ulong)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
        edges.TryGetValue(key, out int count);
        edges[key] = count + 1;
    }

    [Serializable]
    private class AuditData
    {
        public bool sceneDirty;
        public List<MeshRecord> boundary = new List<MeshRecord>();
        public List<MeshRecord> candidates = new List<MeshRecord>();
    }

    [Serializable]
    public class MeshRecord
    {
        public string name, prefab, mesh, meshPath, meshGuid;
        public long meshFileId;
        public int vertices, triangles, openEdges, nonManifoldEdges;
        public Vector3 localCenter, localSize, worldCenter, worldSize;
    }
}
