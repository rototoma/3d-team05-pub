using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
    public static class RefinePlayableForest
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string MapName = "StageMap_SleepingWoods_C";
        private const string TreePath = "06_Landmark_and_Gimmick_Visuals/Landmark_AncientTree";
        private const string CrownPath = "03_Forest/Landmark_Canopy";
        private const string BoundsName = "11_PlayableNavMeshBounds";
        private const string DecorName = "12_CanopyDressing";
        private const string Reports = "Docs/StageMap/Builds/CanopyNavigationPass";
        private const string Temporary = "Temp/StageMap/CanopyNavigationPass";
        private const string Output = "Assets/06.Materials/StageMap/CanopyDressing";
        private const string NavPath = "Assets/11.DataTables/StageMap/SleepingWoods/NavMesh-SleepingWoods-C-Playable.asset";
        private const string VineRoot = "Assets/EmaceArt/Swamp_Nature/Prefabs/Liana/";
        private static readonly string[] VineSources = { "EA_Swamp_Vine_01a_PRE", "EA_Swamp_Vine_01c_PRE", "EA_Swamp_Vine_03a_PRE", "EA_Swamp_Vine_04a_PRE", "EA_Swamp_Vine_05a_PRE", "EA_Swamp_Vine_05d_PRE" };
        private static Transform Map => GameObject.Find(MapName).transform;
        private static NavMeshSurface Surface => Map.GetComponent<NavMeshSurface>();
        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("C Edit Mode only.");
        }
        private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
        private static bool Intended(Transform t)
        {
            string path = PathOf(t);
            return new[] { TreePath, CrownPath, BoundsName, DecorName }.Any(p => path == MapName + "/" + p || path.StartsWith(MapName + "/" + p + "/", StringComparison.Ordinal));
        }
        private static JObject Contract()
        {
            var data = new JObject();
            foreach (var c in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)))
            {
                if (c == null || Intended(c.transform) || c == Surface || c is ParticleSystem || c is ParticleSystemRenderer) continue;
                data[c.GetInstanceID().ToString()] = c is Transform t ? JsonConvert.SerializeObject(new
                {
                    t.name, parent = t.parent == null ? 0 : t.parent.GetInstanceID(), p = t.localPosition.ToString("R"), r = t.localRotation.ToString("R"), s = t.localScale.ToString("R"), t.gameObject.activeSelf
                }) : EditorJsonUtility.ToJson(c);
            }
            data["renderSettings"] = JsonConvert.SerializeObject(new
            {
                sky = AssetDatabase.GetAssetPath(RenderSettings.skybox), RenderSettings.fog, RenderSettings.fogMode,
                fogColor = RenderSettings.fogColor.ToString("R"), RenderSettings.fogStartDistance, RenderSettings.fogEndDistance,
                ambientSky = RenderSettings.ambientSkyColor.ToString("R"), ambientEquator = RenderSettings.ambientEquatorColor.ToString("R"), ambientGround = RenderSettings.ambientGroundColor.ToString("R")
            });
            data["navSettings"] = JsonConvert.SerializeObject(new { Surface.agentTypeID, Surface.collectObjects, Surface.useGeometry, layer = Surface.layerMask.value, Surface.overrideVoxelSize, Surface.voxelSize, Surface.overrideTileSize, Surface.tileSize, Surface.minRegionArea });
            return data;
        }
        private static Dictionary<string, string> Files()
        {
            var paths = new HashSet<string>();
            foreach (var root in new[] { "Assets/02.Scripts", "Assets/06.Materials/StageMap", "Assets/11.DataTables/StageMap", "ProjectSettings", "Packages" })
            {
                foreach (string p in Directory.GetFiles(root, "*", SearchOption.AllDirectories)) paths.Add(p.Replace('\\', '/'));
            }
            foreach (string p in Directory.GetFiles("Assets/01.Scenes", "*.unity", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).Where(p => p != ScenePath)) paths.Add(p);
            foreach (string p in AssetDatabase.GetDependencies(VineSources.Select(n => VineRoot + n + ".prefab").ToArray(), true).Where(File.Exists)) paths.Add(p);
            using (var hash = SHA256.Create()) return paths.ToDictionary(p => p, p => BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p))));
        }
        private static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<MeshRenderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
        private static Color Hex(string text)
        {
            ColorUtility.TryParseHtmlString("#" + text, out var result);
            return result;
        }
        private static float Ground(float x, float z)
        {
            var col = Map.Find("01_Terrain_and_Ramps").GetComponentsInChildren<MeshCollider>().First(c => c.name.Contains("ContinuousGround"));
            if (!col.Raycast(new Ray(new Vector3(x, 100, z), Vector3.down), out var hit, 200)) throw new IOException("No terrain below decoration.");
            return hit.point.y;
        }
        private static float Outside(Vector3 p) => Mathf.Max(Mathf.Abs(p.x) - 46, Mathf.Abs(p.z) - 46, (Mathf.Abs(p.x) + Mathf.Abs(p.z) - 80) / Mathf.Sqrt(2));

        public static string Prepare()
        {
            Guard();
            if (File.Exists(Temporary + "/baseline.json")) throw new IOException("Already prepared.");
            Directory.CreateDirectory(Temporary); Directory.CreateDirectory(Reports);
            string backup = Temporary + "/C-before-forest-pass-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), backup, true)) throw new IOException("Backup failed.");
            File.WriteAllText(Temporary + "/baseline.json", Contract().ToString());
            File.WriteAllText(Temporary + "/files.json", JsonConvert.SerializeObject(Files()));
            File.WriteAllText(Reports + "/before-nav.json", JsonConvert.SerializeObject(NavReport(), Formatting.Indented));
            Capture("before");
            InspectVines();
            return JsonConvert.SerializeObject(new { backup, sourceSheet = Reports + "/vine-shapes.png", nav = NavReport() });
        }

        public static string RemoveTreeAndBake()
        {
            Guard();
            if (!File.Exists(Temporary + "/baseline.json") || Map.Find(TreePath) == null || Map.Find(BoundsName) != null || File.Exists(NavPath)) throw new IOException("Prepare first; do not duplicate this pass.");
            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Remove largest playable tree and restrict navigation");
            var previous = Surface.navMeshData;
            try
            {
                Undo.DestroyObjectImmediate(Map.Find(TreePath).gameObject);
                var crown = Map.Find(CrownPath);
                if (crown != null) Undo.DestroyObjectImmediate(crown.gameObject);
                var root = new GameObject(BoundsName); root.transform.SetParent(Map, false);
                Undo.RegisterCreatedObjectUndo(root, "Playable NavMesh bounds");
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    var normal = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    float distance = (i % 2 == 0 ? 46 : 80 / Mathf.Sqrt(2)) - 0.4f;
                    var obj = new GameObject("Outside_NotWalkable_" + (i * 45)); obj.transform.SetParent(root.transform, false);
                    obj.transform.position = normal * (distance + 60) + Vector3.up * 24;
                    obj.transform.rotation = Quaternion.Euler(0, -i * 45, 0);
                    var volume = obj.AddComponent<NavMeshModifierVolume>(); volume.center = Vector3.zero; volume.size = new Vector3(120, 80, 280); volume.area = NavMesh.GetAreaFromName("Not Walkable");
                }
                Undo.RecordObject(Surface, "C playable NavMesh data");
                Surface.BuildNavMesh();
                var data = Surface.navMeshData;
                if (data == null || data == previous) throw new IOException("NavMesh bake failed.");
                data.name = "NavMesh-SleepingWoods-C-Playable";
                AssetDatabase.CreateAsset(data, NavPath);
                EditorUtility.SetDirty(Surface);
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene())) throw new IOException("Scene save failed.");
            }
            catch
            {
                Surface.RemoveData(); Surface.navMeshData = previous; Surface.AddData();
                Undo.RevertAllDownToGroup(undo); throw;
            }
            finally { Undo.CollapseUndoOperations(undo); }
            Capture("cleared");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Validate();
        }

        public static string Decorate()
        {
            Guard();
            if (Map.Find(TreePath) != null || Map.Find(BoundsName) == null || Map.Find(DecorName) != null || AssetDatabase.IsValidFolder(Output)) throw new IOException("Remove tree and bake first, or already decorated.");
            var trees = Map.Find("03_Forest").Cast<Transform>().Where(t => t.name.StartsWith("InnerEdgeTree_", StringComparison.Ordinal)).OrderBy(t => t.name).ToArray();
            if (trees.Length != 6) throw new IOException("Inspect the changed tree layout first.");
            string navHash;
            using (var h = SHA256.Create()) navHash = BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(NavPath)));
            AssetDatabase.CreateFolder("Assets/06.Materials/StageMap", "CanopyDressing");
            var shader = Shader.Find("Team05/StageMap/ReadabilityStylized");
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new IOException("Missing readable foliage shader.");
            var materials = new Dictionary<Material, Material>();
            var rows = new List<object>();
            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("C non-blocking canopy vines");
            try
            {
                var root = new GameObject(DecorName); root.transform.SetParent(Map, false); Undo.RegisterCreatedObjectUndo(root, "Canopy dressing");
                root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                for (int i = 0; i < trees.Length; i++)
                {
                    var tree = trees[i];
                    var filter = tree.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.Contains("LOD0"));
                    var treeBounds = BoundsOf(tree.gameObject);
                    var temporary = new GameObject("__CanopyAttachmentProbe") { hideFlags = HideFlags.HideAndDontSave };
                    temporary.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation); temporary.transform.localScale = filter.transform.lossyScale;
                    var col = temporary.AddComponent<MeshCollider>(); col.sharedMesh = filter.sharedMesh;
                    try
                    {
                        for (int j = 0; j < 6; j++)
                        {
                            float angle = j * Mathf.PI / 3 + i * 0.63f;
                            float radius = Mathf.Min(treeBounds.extents.x, treeBounds.extents.z) * 0.58f;
                            RaycastHit hit = new RaycastHit(); bool found = false;
                            for (int attempt = 0; attempt < 4; attempt++)
                            {
                                var p = treeBounds.center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius * (1 - attempt * 0.2f);
                                if (col.Raycast(new Ray(new Vector3(p.x, treeBounds.max.y + 1, p.z), Vector3.down), out hit, treeBounds.size.y + 2) && hit.point.y - Ground(p.x, p.z) > 6)
                                {
                                    found = true; break;
                                }
                            }
                            if (!found) continue;
                            int sourceIndex = j == 0 ? 2 : j == 1 ? 3 : j == 2 ? 5 : j == 3 ? (i % 2) : j == 4 ? 4 : 5;
                            string category = j < 3 ? "Hanging" : j == 3 ? "BranchTwine" : "Epiphyte";
                            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VineRoot + VineSources[sourceIndex] + ".prefab");
                            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
                            PrefabUtility.UnpackPrefabInstance(obj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                            obj.name = category + "_Tree" + i + "_" + j;
                            obj.transform.SetParent(root.transform, false); Undo.RegisterCreatedObjectUndo(obj, "Overhead foliage");
                            obj.transform.rotation = Quaternion.Euler(0, i * 73 + j * 59, 0) * obj.transform.rotation;
                            var b = BoundsOf(obj);
                            float ground = Ground(hit.point.x, hit.point.z);
                            float height = Mathf.Min(j < 3 ? 1.6f + 0.15f * (j % 2) : 1.25f, hit.point.y - ground - 5.15f);
                            obj.transform.localScale *= Mathf.Min(height / b.size.y, (j == 3 ? 2.4f : 0.85f) / Mathf.Max(b.size.x, b.size.z));
                            b = BoundsOf(obj);
                            obj.transform.position += new Vector3(hit.point.x - b.center.x, hit.point.y - 0.18f - b.max.y, hit.point.z - b.center.z);
                            foreach (var collider in obj.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                            foreach (var body in obj.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
                            foreach (var obstacle in obj.GetComponentsInChildren<NavMeshObstacle>(true)) Object.DestroyImmediate(obstacle);
                            foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>(true))
                            {
                                renderer.sharedMaterials = renderer.sharedMaterials.Select(source =>
                                {
                                    if (materials.TryGetValue(source, out var cached)) return cached;
                                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long id);
                                    var mat = new Material(shader) { name = "C_CanopyVines_" + materials.Count, enableInstancing = true };
                                    string tex = source.HasProperty("_BaseMap") ? "_BaseMap" : source.HasProperty("_MainTex") ? "_MainTex" : null;
                                    mat.SetTexture("_BaseMap", tex == null ? null : source.GetTexture(tex));
                                    if (tex != null) { mat.SetTextureScale("_BaseMap", source.GetTextureScale(tex)); mat.SetTextureOffset("_BaseMap", source.GetTextureOffset(tex)); }
                                    mat.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
                                    mat.SetColor("_StyleTint", Hex("A3B9A6")); mat.SetFloat("_StyleSaturation", 0.82f); mat.SetFloat("_TextureWeight", 1);
                                    mat.SetColor("_ShadowColor", Color.white * 0.38f); mat.SetColor("_LightColor", Color.white * 0.94f);
                                    mat.SetFloat("_AmbientStrength", 0.6f); mat.SetFloat("_ShadeSoftness", 0.17f); mat.SetFloat("_ShadeThreshold", 0.18f); mat.SetFloat("_Midtone", 0.52f);
                                    mat.SetColor("_RimColor", Color.white); mat.SetFloat("_RimStrength", 0.025f); mat.SetFloat("_RimPower", 4); mat.SetColor("_EmissionColor", Color.black);
                                    AssetDatabase.CreateAsset(mat, Output + "/C_CanopyVines_" + guid.Substring(0, 8) + "_" + id + ".mat");
                                    materials.Add(source, mat); return mat;
                                }).ToArray();
                            }
                            b = BoundsOf(obj);
                            float clearance = Clearance(b);
                            if (clearance < 5) obj.transform.position += Vector3.up * (5.05f - clearance);
                            rows.Add(new { obj.name, tree = tree.name, source = VineSources[sourceIndex], attachedAt = hit.point.ToString("R"), clearance = Clearance(BoundsOf(obj)) });
                        }
                    }
                    finally { Object.DestroyImmediate(temporary); }
                }
                if (root.transform.childCount < 24) throw new IOException("Not enough safe branch attachment points; inspect before retry.");
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
            finally { Undo.CollapseUndoOperations(undo); }
            string finalHash;
            using (var h = SHA256.Create()) finalHash = BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(NavPath)));
            File.WriteAllText(Reports + "/decorations.json", JsonConvert.SerializeObject(new { objects = rows, materials = materials.Count, navDataUnchangedByDecorations = finalHash == navHash }, Formatting.Indented));
            Capture("after"); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Validate();
        }

        public static string TuneAttachments()
        {
            Guard();
            var root = Map.Find(DecorName);
            if (root == null || File.Exists(Reports + "/attachment-tuning.json")) throw new IOException("Decorate first, or already tuned.");
            var rows = new List<object>(); bool oldBackfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                foreach (var tree in Map.Find("03_Forest").Cast<Transform>().Where(t => t.name.StartsWith("InnerEdgeTree_")))
                {
                    string suffix = "_Tree" + tree.name.Split('_').Last() + "_";
                    var filter = tree.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.Contains("LOD0"));
                    var temporary = new GameObject("__CanopyUndersideProbe") { hideFlags = HideFlags.HideAndDontSave };
                    temporary.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation); temporary.transform.localScale = filter.transform.lossyScale;
                    var collider = temporary.AddComponent<MeshCollider>(); collider.sharedMesh = filter.sharedMesh;
                    try
                    {
                        foreach (var obj in root.Cast<Transform>().Where(t => t.name.Contains(suffix)))
                        {
                            var b = BoundsOf(obj.gameObject); float ground = Ground(b.center.x, b.center.z);
                            var origin = new Vector3(b.center.x, ground + 4.7f, b.center.z); float attachment = b.max.y;
                            for (int n = 0; n < 12; n++)
                            {
                                if (!collider.Raycast(new Ray(origin, Vector3.up), out var hit, 10)) break;
                                if (hit.point.y - ground >= 5.05f) { attachment = hit.point.y + 0.07f; break; }
                                origin = hit.point + Vector3.up * 0.02f;
                            }
                            Undo.RecordObject(obj, "Canopy underside attachment");
                            float desiredHeight = Mathf.Min(b.size.y, attachment - ground - 4.22f);
                            obj.localScale *= desiredHeight / b.size.y;
                            b = BoundsOf(obj.gameObject);
                            obj.position += new Vector3(origin.x - b.center.x, attachment - b.max.y, origin.z - b.center.z);
                            float clearance = Clearance(BoundsOf(obj.gameObject));
                            if (clearance < 4.2f) obj.position += Vector3.up * (4.22f - clearance);
                            rows.Add(new { obj.name, attachmentY = attachment, clearance = Clearance(BoundsOf(obj.gameObject)) });
                        }
                    }
                    finally { Object.DestroyImmediate(temporary); }
                }
            }
            finally { Physics.queriesHitBackfaces = oldBackfaces; }
            foreach (var material in root.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).Distinct())
            {
                Undo.RecordObject(material, "Canopy leaf readability");
                material.SetColor("_StyleTint", Color.white); material.SetColor("_ShadowColor", Color.white * 0.48f); material.SetFloat("_AmbientStrength", 0.8f);
                material.SetColor("_EmissionColor", Hex("3F6653") * 0.035f); material.SetFloat("_RimStrength", 0.045f);
                EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material);
            }
            File.WriteAllText(Reports + "/attachment-tuning.json", JsonConvert.SerializeObject(rows, Formatting.Indented));
            Capture("after"); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Validate();
        }

        private static float Clearance(Bounds b)
        {
            float ground = Ground(b.center.x, b.center.z);
            foreach (float x in new[] { b.min.x, b.max.x })
            {
                foreach (float z in new[] { b.min.z, b.max.z }) ground = Mathf.Max(ground, Ground(x, z));
            }
            return b.min.y - ground;
        }

        private static object NavReport()
        {
            var tri = NavMesh.CalculateTriangulation();
            var failures = new List<string>(); var paths = new List<object>();
            bool centerFound = NavMesh.SamplePosition(Vector3.zero, out var center, 1.5f, NavMesh.AllAreas);
            var probes = Map.Find("07_Layout_Anchors").Cast<Transform>().Select(t => new KeyValuePair<string, Vector3>(t.name, t.position)).ToList();
            probes.Add(new KeyValuePair<string, Vector3>("RemovedTreeSite", new Vector3(9, 0, 39)));
            foreach (var p in probes)
            {
                var path = new NavMeshPath();
                bool sampled = NavMesh.SamplePosition(p.Value, out var hit, 1.5f, NavMesh.AllAreas);
                bool connected = sampled && centerFound && NavMesh.CalculatePath(hit.position, center.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                if (!connected) failures.Add(p.Key);
                paths.Add(new { name = p.Key, sampled, connected });
            }
            return new { data = AssetDatabase.GetAssetPath(Surface.navMeshData), vertices = tri.vertices.Length, triangles = tri.indices.Length / 3, outsideVertices = tri.vertices.Count(v => Outside(v) > 0.001f), maximumBoundaryExcess = tri.vertices.Length == 0 ? 0 : tri.vertices.Max(Outside), checks = paths, failures };
        }

        public static string Validate()
        {
            Guard();
            var before = JObject.Parse(File.ReadAllText(Temporary + "/baseline.json")); var after = Contract();
            var changed = before.Properties().Where(p => !JToken.DeepEquals(p.Value, after[p.Name])).Select(p => p.Name).ToArray();
            var added = after.Properties().Where(p => before[p.Name] == null).Select(p => p.Name).ToArray();
            var files = JObject.Parse(File.ReadAllText(Temporary + "/files.json")); var changedFiles = new List<string>();
            using (var hash = SHA256.Create())
            {
                foreach (var f in files.Properties())
                {
                    if (!File.Exists(f.Name) || BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(f.Name))) != (string)f.Value) changedFiles.Add(f.Name);
                }
            }
            var nav = JObject.FromObject(NavReport());
            var decor = Map.Find(DecorName);
            var decorations = decor == null ? new Transform[0] : decor.Cast<Transform>().ToArray();
            float minimumClearance = decorations.Length == 0 ? 0 : decorations.Min(t => Clearance(BoundsOf(t.gameObject)));
            int decorColliders = decor == null ? 0 : decor.GetComponentsInChildren<Collider>(true).Length;
            int decorLights = decor == null ? 0 : decor.GetComponentsInChildren<Light>(true).Length;
            var result = new
            {
                scene = ScenePath, largestTreeRemoved = Map.Find(TreePath) == null, treeCanopyRemoved = Map.Find(CrownPath) == null,
                nav, changedOtherComponents = changed, addedOtherComponents = added, changedProtectedFiles = changedFiles,
                boundaryColliderCount = Map.Find("02_Boundary_Cliffs").GetComponentsInChildren<Collider>(true).Length,
                smallFungi = Map.Find("04_Rocks_and_Ground_Dressing/GroundFungi_Replacements").childCount,
                canopyObjects = decorations.Length, minimumClearance, decorColliders, decorLights,
                navigationIgnoresCanopy = decor == null || decor.GetComponent<NavMeshModifier>().ignoreFromBuild,
                sceneSaved = !SceneManager.GetActiveScene().isDirty,
                passed = Map.Find(TreePath) == null && Map.Find(CrownPath) == null && (int)nav["outsideVertices"] == 0 && !nav["failures"].Any() && changed.Length == 0 && added.Length == 0 && changedFiles.Count == 0 && (decor == null || minimumClearance >= 4.19f) && decorColliders == 0 && decorLights == 0
            };
            string json = JsonConvert.SerializeObject(result, Formatting.Indented); File.WriteAllText(Reports + "/validation.json", json); return json;
        }

        private static void InspectVines()
        {
            var cameraGo = new GameObject("__VineAssetCamera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = cameraGo.AddComponent<Camera>(); camera.enabled = false; camera.fieldOfView = 35; camera.farClipPlane = 200; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Hex("273E47");
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.SetColor("_BaseColor", Hex("99B9AD")); material.SetFloat("_Smoothness", 0);
            var sheet = new Texture2D(1200, 800, TextureFormat.RGB24, false); var rows = new List<object>();
            try
            {
                for (int i = 0; i < VineSources.Length; i++)
                {
                    var obj = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(VineRoot + VineSources[i] + ".prefab"));
                    try
                    {
                        obj.transform.position = new Vector3(10000, 0, 10000);
                        foreach (var lod in obj.GetComponentsInChildren<LODGroup>()) lod.ForceLOD(0);
                        foreach (var r in obj.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(m => material).ToArray();
                        var b = BoundsOf(obj);
                        rows.Add(new { index = i, source = VineSources[i], size = b.size.ToString("R"), meshes = obj.GetComponentsInChildren<MeshFilter>(true).Select(m => m.sharedMesh.name).ToArray() });
                        camera.transform.position = b.center + new Vector3(0.35f, 0.1f, -1).normalized * b.extents.magnitude * 3.8f; camera.transform.LookAt(b.center);
                        var frame = Frame(camera, 400, 400);
                        sheet.SetPixels(i % 3 * 400, (1 - i / 3) * 400, 400, 400, frame.GetPixels()); Object.DestroyImmediate(frame);
                    }
                    finally { Object.DestroyImmediate(obj); }
                }
                sheet.Apply(); File.WriteAllBytes(Reports + "/vine-shapes.png", sheet.EncodeToPNG());
                File.WriteAllText(Reports + "/vine-sources.json", JsonConvert.SerializeObject(rows, Formatting.Indented));
            }
            finally { Object.DestroyImmediate(sheet); Object.DestroyImmediate(material); Object.DestroyImmediate(cameraGo); }
        }

        public static string Capture(string prefix)
        {
            Guard();
            var go = new GameObject("__CanopyPassCamera") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main); cam.enabled = false;
            EditorUtility.CopySerialized(Camera.main.GetUniversalAdditionalCameraData(), go.AddComponent<UniversalAdditionalCameraData>());
            try
            {
                cam.orthographic = false; cam.fieldOfView = 60;
                cam.transform.SetPositionAndRotation(new Vector3(0.85f, 3.08f, -36.8f), Quaternion.Euler(10, 0, 0)); SaveFrame(cam, Reports + "/" + prefix + "-start.png");
                cam.transform.position = new Vector3(0, 4, 17); cam.transform.LookAt(new Vector3(9, 9, 39)); SaveFrame(cam, Reports + "/" + prefix + "-tree-site.png");
                cam.transform.position = new Vector3(30, 3, 10); cam.transform.LookAt(new Vector3(41, 6, 20)); SaveFrame(cam, Reports + "/" + prefix + "-canopy.png");
                cam.transform.position = new Vector3(-35, 2.4f, 16); cam.transform.LookAt(new Vector3(-40, 5, 20)); SaveFrame(cam, Reports + "/" + prefix + "-vines-close.png");
                cam.orthographic = true; cam.orthographicSize = 53; cam.transform.position = new Vector3(0, 102, -76); cam.transform.LookAt(new Vector3(0, 0, 4)); SaveFrame(cam, Reports + "/" + prefix + "-overview.png");
            }
            finally { Object.DestroyImmediate(go); }
            return Reports + "/" + prefix + "-*.png";
        }
        private static Texture2D Frame(Camera camera, int width, int height)
        {
            var hdr = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var target = camera.targetTexture; var active = RenderTexture.active; var result = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = hdr; camera.Render(); bool srgb = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(hdr, ldr); } finally { GL.sRGBWrite = srgb; }
                RenderTexture.active = ldr; result.ReadPixels(new Rect(0, 0, width, height), 0, 0); result.Apply(); return result;
            }
            finally { camera.targetTexture = target; RenderTexture.active = active; RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr); }
        }
        private static void SaveFrame(Camera camera, string path)
        {
            var frame = Frame(camera, 1600, 900);
            try { File.WriteAllBytes(path, frame.EncodeToPNG()); } finally { Object.DestroyImmediate(frame); }
        }

        public static string CapturePlay()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            SaveFrame(Camera.main, Reports + "/play.png");
            var result = new { nav = NavReport(), treeRemoved = Map.Find(TreePath) == null, canopyDecorations = Map.Find(DecorName).childCount, newColliders = Map.Find(DecorName).GetComponentsInChildren<Collider>(true).Length };
            string json = JsonConvert.SerializeObject(result, Formatting.Indented);
            File.WriteAllText(Reports + "/play-verification.json", json);
            return json;
        }
    }
}
