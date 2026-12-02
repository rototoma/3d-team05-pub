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
    public static class DecorateCardinalBoundary
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string GroupName = "14_BoundaryDirectionScenery";
        private const string Reports = "Docs/StageMap/Builds/CardinalBoundary";
        private const string Materials = "Assets/06.Materials/StageMap/CardinalBoundary";
        private const string Pack = "Assets/EmaceArt/";
        private static readonly string[] Sources =
        {
            Pack + "Necropoly/Prefabs/Environment/Root/EA_Environment_Nature_Root_1c_PRE.prefab",
            Pack + "Necropoly/Prefabs/Environment/Root/EA_Environment_Nature_Root_1e_PRE.prefab",
            Pack + "Necropoly/Prefabs/Environment/Nature/EA03_Environment_Nature_Tree_1a_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Clif/EA01_Env_Clif_01a_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Clif/EA01_Env_Clif_01b_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Clif/EA01_Env_Clif_01c_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/EA01_Env_Mushroom_01_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/EA01_Env_Mushroom_03_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/EA01_Env_Mushroom_06_PRE.prefab",
            Pack + "Swamp_Nature/Prefabs/Trees/EA_Swamp_BrokenTree_01a_PRE.prefab",
            Pack + "Swamp_Nature/Prefabs/Trees/EA_Swamp_BrokenTree_02a_PRE.prefab",
            Pack + "Swamp_Nature/Prefabs/SwampRoots/EA_Swamp_Root_05a_PRE.prefab",
            Pack + "Swamp_Nature/Prefabs/Fungus/EA_Swamp_Fungus_02a_PRE.prefab",
            Pack + "Swamp_Nature/Prefabs/SwampRoots/EA_Swamp_Root_02c_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Bush/EA01_Env_Bush_02b_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Bush/EA01_Env_Bush_02f_PRE.prefab",
            Pack + "Swamp_Nature/Prefabs/Bushes/EA_Swamp_Leaf_01c_PRE.prefab",
            Pack + "Low Poly Nature Project - Forest Meadows/Prefabs/Env/Rock/EA01_Env_Rock_01b_PRE.prefab",
            Pack + "Swamp_Nature/Prefabs/Grass/EA_Swamp_Grass_03b_PRE.prefab"
        };

        private static Transform Map()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath) throw new InvalidOperationException("C scene in Edit Mode required.");
            return scene.GetRootGameObjects().Single(g => g.name == "StageMap_SleepingWoods_C").transform;
        }

        private static Bounds BoundsOf(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("No renderable geometry on " + obj.name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static float Ground(Transform map, float x, float z)
        {
            var terrain = map.Find("01_Terrain_and_Ramps").GetComponentsInChildren<MeshCollider>().Single();
            if (!terrain.Raycast(new Ray(new Vector3(x, 150, z), Vector3.down), out var hit, 300))
                throw new InvalidOperationException("No ground below decoration: " + x + "," + z);
            return hit.point.y;
        }

        public static string InspectAndCapture()
        {
            Transform map = Map();
            Directory.CreateDirectory(Reports);
            Capture("before");
            var preview = EditorSceneManager.NewPreviewScene();
            var neutral = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            neutral.SetColor("_BaseColor", new Color(0.52f, 0.6f, 0.61f));
            var sheet = new Texture2D(1200, 900, TextureFormat.RGB24, false);
            try
            {
                var cameraObject = new GameObject("Asset Camera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, preview);
                var camera = cameraObject.GetComponent<Camera>();
                camera.scene = preview;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.055f, 0.075f, 0.085f);
                camera.fieldOfView = 38;
                camera.farClipPlane = 1000;
                var lightObject = new GameObject("Asset Light", typeof(Light));
                SceneManager.MoveGameObjectToScene(lightObject, preview);
                var light = lightObject.GetComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.3f;
                light.transform.rotation = Quaternion.Euler(35, -35, 0);
                var rows = new List<object>();
                for (int i = 0; i < Sources.Length; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Sources[i]);
                    if (prefab == null) throw new InvalidOperationException("Missing scenery: " + Sources[i]);
                    var instance = Object.Instantiate(prefab);
                    SceneManager.MoveGameObjectToScene(instance, preview);
                    foreach (var lod in instance.GetComponentsInChildren<LODGroup>(true)) lod.ForceLOD(0);
                    var bounds = BoundsOf(instance);
                    rows.Add(new { index = i, source = Sources[i], size = bounds.size.ToString("F2"), center = bounds.center.ToString("F2") });
                    foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterials = renderer.sharedMaterials.Select(m => neutral).ToArray();
                    camera.transform.position = bounds.center + new Vector3(0.6f, 0.3f, -1).normalized * bounds.extents.magnitude * 3.4f;
                    camera.transform.LookAt(bounds.center);
                    var frame = RenderFrame(camera, 240, 300);
                    sheet.SetPixels(i % 5 * 240, (2 - i / 5) * 300, 240, 300, frame.GetPixels());
                    Object.DestroyImmediate(frame);
                    Object.DestroyImmediate(instance);
                }
                sheet.Apply();
                File.WriteAllBytes(Reports + "/asset-silhouettes.png", sheet.EncodeToPNG());
                File.WriteAllText(Reports + "/asset-inspection.json", JsonConvert.SerializeObject(rows, Formatting.Indented));
            }
            finally
            {
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(neutral);
                EditorSceneManager.ClosePreviewScene(preview);
            }
            string json = JsonConvert.SerializeObject(new
            {
                scene = SceneManager.GetActiveScene().path, dirty = SceneManager.GetActiveScene().isDirty,
                camera = Camera.main == null ? "none" : Camera.main.transform.position.ToString(),
                fog = new { RenderSettings.fog, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance },
                groups = map.Cast<Transform>().Select(t => new { t.name, children = t.childCount }),
                boundaryMaterial = map.Find("02_Boundary_Cliffs").GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sharedMaterial == null ? "null" : r.sharedMaterial.shader.name).Distinct(),
                nav = AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData)
            }, Formatting.Indented);
            File.WriteAllText(Reports + "/before-inspection.json", json);
            return json;
        }

        public static string Capture(string prefix)
        {
            Transform map = Map();
            Directory.CreateDirectory(Reports);
            var cameraObject = new GameObject("Boundary Review Camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = cameraObject.AddComponent<Camera>();
            Camera main = Camera.main;
            camera.CopyFrom(main);
            camera.enabled = false;
            camera.orthographic = false;
            camera.fieldOfView = 65;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 260;
            var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            if (main.TryGetComponent<UniversalAdditionalCameraData>(out var mainData)) EditorUtility.CopySerialized(mainData, data);
            data.renderPostProcessing = true;
            data.renderType = CameraRenderType.Base;
            string[] names = { "north", "east", "south", "west" };
            Vector3[] directions = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            try
            {
                for (int i = 0; i < names.Length; i++)
                {
                    Vector3 direction = directions[i];
                    Vector3 position = direction * 22;
                    position.y = Ground(map, position.x, position.z) + 2.2f;
                    camera.transform.position = position;
                    camera.transform.LookAt(direction * 61 + Vector3.up * 11);
                    var image = RenderFrame(camera, 1280, 720);
                    File.WriteAllBytes(Reports + "/" + prefix + "-" + names[i] + ".png", image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                    camera.transform.position = new Vector3(0, Ground(map, 0, 0) + 2.2f, 0);
                    camera.transform.LookAt(direction * 61 + Vector3.up * 11);
                    image = RenderFrame(camera, 1280, 720);
                    File.WriteAllBytes(Reports + "/" + prefix + "-center-" + names[i] + ".png", image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                }
            }
            finally { Object.DestroyImmediate(cameraObject); }
            return Reports + "/" + prefix + "-[north|east|south|west].png";
        }

        private static Texture2D RenderFrame(Camera camera, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                return image;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static BoxCollider[] Boundary(Transform map) => map.Find("02_Boundary_Cliffs").GetComponentsInChildren<BoxCollider>(true)
            .Where(c => c.name.StartsWith("PlayBoundary_", StringComparison.Ordinal)).ToArray();

        private static float Clearance(Transform map, Bounds bounds)
        {
            float result = float.NegativeInfinity;
            foreach (var wall in Boundary(map))
            {
                Vector3 center = wall.transform.TransformPoint(wall.center);
                Vector3 normal = wall.transform.right;
                normal.y = 0;
                normal.Normalize();
                if (Vector3.Dot(center - map.position, normal) < 0) normal = -normal;
                float support = Mathf.Abs(normal.x) * bounds.extents.x + Mathf.Abs(normal.z) * bounds.extents.z;
                float halfWidth = wall.size.x * Mathf.Abs(wall.transform.lossyScale.x) * 0.5f;
                result = Mathf.Max(result, Vector3.Dot(bounds.center - center, normal) - support - halfWidth);
            }
            return result;
        }

        private static string State(Transform t) => t.name + "|" + (t.parent == null ? 0 : t.parent.GetInstanceID())
            + "|" + t.localPosition.ToString("R") + "|" + t.localRotation.ToString("R") + "|" + t.localScale.ToString("R")
            + "|" + t.gameObject.activeSelf + "|" + t.gameObject.layer;

        private static string Hash(string path)
        {
            using (var hash = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
        }

        private static string Direction(Vector3 p)
        {
            if (Mathf.Abs(p.z) >= Mathf.Abs(p.x)) return p.z >= 0 ? "North" : "South";
            return p.x >= 0 ? "East" : "West";
        }

        private static Color Tint(string direction)
        {
            if (direction == "North") return new Color(0.72f, 0.84f, 0.72f);
            if (direction == "East") return new Color(0.80f, 0.91f, 1f);
            if (direction == "South") return new Color(0.92f, 0.83f, 0.69f);
            return new Color(0.73f, 0.77f, 0.8f);
        }

        private static Material SceneryMaterial(Material source, string direction, Dictionary<string, Material> cache)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long id);
            string key = direction + "_" + guid + "_" + id;
            if (cache.TryGetValue(key, out var cached)) return cached;
            string materialPath = Materials + "/" + key + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (existing != null) { cache.Add(key, existing); return existing; }
            var exemplar = Map().Find("02_Boundary_Cliffs").GetComponentsInChildren<MeshRenderer>(true)
                .Select(r => r.sharedMaterial).First(m => m.shader.name == "Team05/StageMap/ReadabilityStylized");
            var material = new Material(exemplar) { name = "C_Border_" + direction + "_" + source.name, enableInstancing = true };
            string texture = source.HasProperty("_BaseMap") ? "_BaseMap" : source.HasProperty("_MainTex") ? "_MainTex" : null;
            material.SetTexture("_BaseMap", texture == null ? null : source.GetTexture(texture));
            if (texture != null)
            {
                material.SetTextureScale("_BaseMap", source.GetTextureScale(texture));
                material.SetTextureOffset("_BaseMap", source.GetTextureOffset(texture));
            }
            Color baseColor = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
            material.SetColor("_BaseColor", baseColor * Tint(direction));
            material.SetColor("_StyleTint", Color.white);
            material.SetFloat("_StyleSaturation", direction == "West" ? 0.55f : 0.8f);
            material.SetFloat("_AmbientStrength", 0.7f);
            material.SetColor("_ShadowColor", Color.white * 0.55f);
            material.SetColor("_LightColor", Color.white * (direction == "East" ? 1.18f : 1.04f));
            material.SetColor("_EmissionColor", Tint(direction).linear * (direction == "East" ? 0.055f : 0.025f));
            AssetDatabase.CreateAsset(material, materialPath);
            cache.Add(key, material);
            return material;
        }

        private static GameObject Place(Transform parent, int sourceIndex, string name, Vector2 position,
            Vector3 size, Vector3 rotation, float sink, Dictionary<string, Material> materials)
        {
            Transform map = Map();
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(holder, "Boundary scenery");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Sources[sourceIndex]);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
            instance.transform.SetParent(holder.transform, false);
            var bounds = BoundsOf(instance);
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale,
                new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z));
            bounds = BoundsOf(instance);
            instance.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            holder.transform.SetPositionAndRotation(new Vector3(position.x, 0, position.y), Quaternion.Euler(rotation));
            bounds = BoundsOf(instance);
            // Recenter after tilting fallen wood so its visual placement matches the requested footprint.
            holder.transform.position += new Vector3(position.x - bounds.center.x, 0, position.y - bounds.center.z);
            Vector3 outward = new Vector3(position.x, 0, position.y).normalized;
            int attempts = 0;
            while (Clearance(map, BoundsOf(instance)) < 1.2f && attempts++ < 40) holder.transform.position += outward * 0.5f;
            if (Clearance(map, BoundsOf(instance)) < 1.1f) throw new InvalidOperationException("Scenery intrudes into playable area: " + name);
            bounds = BoundsOf(instance);
            Vector3 center = bounds.center;
            holder.transform.position += Vector3.up * (Ground(map, center.x, center.z) - sink - bounds.min.y);
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var body in instance.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            foreach (var obstacle in instance.GetComponentsInChildren<NavMeshObstacle>(true)) Object.DestroyImmediate(obstacle);
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => SceneryMaterial(m, parent.name.Split('_')[0], materials)).ToArray();
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.renderingLayerMask = 1;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return holder;
        }

        public static string Apply()
        {
            Transform map = Map();
            if (map.Find(GroupName) != null || AssetDatabase.IsValidFolder(Materials)) throw new InvalidOperationException("Directional border already exists; inspect before reapplying.");
            Directory.CreateDirectory(Reports);
            Directory.CreateDirectory("Temp/StageMap/CardinalBoundary");
            var scene = SceneManager.GetActiveScene();
            string backup = "Temp/StageMap/CardinalBoundary/before-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Cannot preserve live scene.");
            var original = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).Where(c => c != null).ToArray();
            var originalTransforms = original.OfType<Transform>().ToDictionary(t => t, State);
            // Existing repeated glowing mushrooms outside the boundary are toned down in N/E/W only.
            var glowRenderers = map.Find("10_BioluminescentForest").GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => Clearance(map, r.bounds) > 1f && Direction(r.bounds.center) != "South"
                    && r.sharedMaterials.Any(m => m != null && m.HasProperty("_GlowStrength"))).ToArray();
            var allowed = new HashSet<Component>(glowRenderers);
            var originalComponents = original.Where(c => !(c is Transform) && !(c is ParticleSystem) && !(c is ParticleSystemRenderer) && !allowed.Contains(c))
                .ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            string nav = AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData);
            string navHash = Hash(nav);
            var sourceFiles = Sources.SelectMany(p => AssetDatabase.GetDependencies(p, true)).Where(File.Exists).Distinct().ToDictionary(p => p, Hash);
            var materials = new Dictionary<string, Material>();
            var materialPaths = new List<string>();
            var glowChanges = new List<object>();
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Differentiate boundary scenery by direction");
            try
            {
                AssetDatabase.CreateFolder("Assets/06.Materials/StageMap", "CardinalBoundary");
                var group = new GameObject(GroupName);
                group.transform.SetParent(map, false);
                Undo.RegisterCreatedObjectUndo(group, "Directional boundary scenery");
                group.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var north = new GameObject("North_RootArches").transform; north.SetParent(group.transform, false);
                var east = new GameObject("East_StoneRidge").transform; east.SetParent(group.transform, false);
                var south = new GameObject("South_MushroomGrove").transform; south.SetParent(group.transform, false);
                var west = new GameObject("West_FallenTimber").transform; west.SetParent(group.transform, false);

                Place(north, 1, "North_HangingRootArch_Hero", new Vector2(-2, 55), new Vector3(4, 18, 29), new Vector3(0, 90, 0), 1.6f, materials);
                Place(north, 0, "North_RootArch_Left", new Vector2(-23, 59), new Vector3(4, 13, 21), new Vector3(0, 70, 0), 1.5f, materials);
                Place(north, 0, "North_RootArch_Right", new Vector2(23, 59), new Vector3(4, 15, 22), new Vector3(0, 110, 0), 1.4f, materials);
                Place(north, 2, "North_AncientTree_Left", new Vector2(-17, 72), new Vector3(24, 31, 23), new Vector3(0, 25, 0), 1.1f, materials);
                Place(north, 2, "North_AncientTree_Right", new Vector2(15, 72), new Vector3(25, 35, 25), new Vector3(0, 230, 0), 1.3f, materials);
                for (int i = 0; i < 5; i++) Place(north, 13, "North_RootFoot_" + i, new Vector2(-29 + i * 14, 52 + i % 2 * 3), new Vector3(6.5f, 5 + i % 3, 6), new Vector3(0, i * 67, 0), 0.7f, materials);

                float[] eastZ = { -27, -12, 4, 21, 33 };
                float[] eastHeight = { 13, 20, 27, 17, 11 };
                for (int i = 0; i < eastZ.Length; i++) Place(east, 3 + i % 3, "East_StoneSpire_" + i, new Vector2(59 + i % 2 * 5, eastZ[i]), new Vector3(10 + i % 2 * 2, eastHeight[i], 12), new Vector3(0, i * 43 + 10, 0), 2.3f, materials);
                for (int i = 0; i < 6; i++) Place(east, 3 + i % 3, "East_FootBoulder_" + i, new Vector2(52 + i % 2 * 2, -32 + i * 12), new Vector3(6 + i % 3, 4 + i % 2 * 2, 7), new Vector3(0, 37 * i, 0), 0.9f, materials);

                for (int i = 0; i < 7; i++)
                {
                    int source = i % 3 == 0 ? 6 : i % 3 == 1 ? 8 : 7;
                    float h = i == 3 ? 13 : 6 + i % 3 * 1.5f;
                    Place(south, source, "South_MushroomCrown_" + i, new Vector2(-32 + i * 10.5f, -53 - i % 2 * 6), new Vector3(h * 0.85f, h, h * 0.8f), new Vector3(0, 35 + 51 * i, 0), 0.45f, materials);
                }
                for (int i = 0; i < 7; i++) Place(south, 12, "South_ShelfFungus_" + i, new Vector2(-29 + i * 9.5f, -51 - i % 3 * 2), new Vector3(4.5f, 3.5f + i % 2, 4.5f), new Vector3(0, 71 * i, 0), 0.5f, materials);

                Place(west, 9, "West_FallenTrunk_Hero", new Vector2(-54, -4), new Vector3(4.5f, 25, 4.5f), new Vector3(78, 2, 0), 0.9f, materials);
                Place(west, 10, "West_FallenTrunk_North", new Vector2(-57, 23), new Vector3(4.4f, 20, 4.5f), new Vector3(73, 170, 0), 1.0f, materials);
                Place(west, 9, "West_FallenTrunk_South", new Vector2(-56, -28), new Vector3(4, 17, 4), new Vector3(82, 12, 0), 0.8f, materials);
                for (int i = 0; i < 5; i++) Place(west, 9 + i % 2, "West_BrokenSnag_" + i, new Vector2(-61 - i % 2 * 4, -31 + i * 15), new Vector3(4.5f, 11 + i % 3 * 4, 5), new Vector3(0, 43 * i, 9 - i * 4), 0.6f, materials);
                for (int i = 0; i < 5; i++) Place(west, 11, "West_SplinteredRoot_" + i, new Vector2(-52 - i % 2 * 3, -29 + i * 14), new Vector3(5, 6 + i % 2 * 2, 5), new Vector3(0, 33 + i * 72, 0), 0.9f, materials);

                var glowCache = new Dictionary<string, Material>();
                foreach (var renderer in glowRenderers)
                {
                    string direction = Direction(renderer.bounds.center);
                    Undo.RecordObject(renderer, "Reduce repeated boundary fungus glow");
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(source =>
                    {
                        if (!source.HasProperty("_GlowStrength")) return source;
                        string key = direction + "_" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
                        if (glowCache.TryGetValue(key, out var cached)) return cached;
                        var clone = new Material(source) { name = "C_BorderGlow_" + key, enableInstancing = true };
                        clone.SetFloat("_GlowStrength", source.GetFloat("_GlowStrength") * (direction == "North" ? 0.18f : direction == "East" ? 0.12f : 0.08f));
                        clone.SetFloat("_SpeckleStrength", 0.05f);
                        AssetDatabase.CreateAsset(clone, Materials + "/Glow_" + key + ".mat");
                        glowCache.Add(key, clone);
                        return clone;
                    }).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    glowChanges.Add(new { renderer = renderer.name, direction });
                }
                foreach (var pair in originalTransforms)
                {
                    if (pair.Key == null || State(pair.Key) != pair.Value) throw new InvalidOperationException("Original transform changed: " + pair.Key);
                }
                foreach (var pair in originalComponents)
                {
                    if (pair.Key == null || EditorJsonUtility.ToJson(pair.Key) != pair.Value) throw new InvalidOperationException("Protected scene component changed: " + pair.Key);
                }
                if (Hash(nav) != navHash || AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData) != nav) throw new InvalidOperationException("Navigation changed.");
                foreach (var pair in sourceFiles)
                {
                    if (Hash(pair.Key) != pair.Value) throw new InvalidOperationException("Source asset changed: " + pair.Key);
                }
                string report = Verify();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Scene save failed.");
                File.WriteAllText(Reports + "/application.json", JsonConvert.SerializeObject(new
                {
                    scene = scene.path, backup, protectedComponents = originalComponents.Count, protectedTransforms = originalTransforms.Count,
                    protectedSourceFiles = sourceFiles.Count, nav, navHash, materialCount = materials.Count + glowCache.Count, outsideGlowChanges = glowChanges
                }, Formatting.Indented));
                Capture("after");
                return report;
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                throw;
            }
            finally { Undo.CollapseUndoOperations(undo); }
        }

        public static string Verify()
        {
            Transform map = Map();
            Transform group = map.Find(GroupName);
            if (group == null) throw new InvalidOperationException("Missing directional scenery.");
            var props = group.Cast<Transform>().SelectMany(t => t.Cast<Transform>()).ToArray();
            float clearance = props.Min(t => Clearance(map, BoundsOf(t.gameObject)));
            if (clearance < 1f || group.GetComponentsInChildren<Collider>(true).Length != 0
                || !group.GetComponent<NavMeshModifier>().ignoreFromBuild) throw new InvalidOperationException("New dressing affects gameplay boundary.");
            var shaderErrors = group.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Distinct()
                .SelectMany(m => ShaderUtil.GetShaderMessages(m.shader)).Where(m => m.severity.ToString() == "Error").Select(m => m.message).Distinct().ToArray();
            if (shaderErrors.Length > 0) throw new InvalidOperationException(string.Join(";", shaderErrors));
            int blockedFaces = 0;
            foreach (var wall in Boundary(map))
            {
                Vector3 wallCenter = wall.transform.TransformPoint(wall.center);
                Vector3 normal = wall.transform.right.normalized;
                if (Vector3.Dot(wallCenter - map.position, normal) < 0) normal = -normal;
                if (wall.Raycast(new Ray(wallCenter - normal * 2f, normal), out _, 4f)) blockedFaces++;
            }
            if (blockedFaces != 8) throw new InvalidOperationException("A boundary face no longer blocks movement.");
            if (!NavMesh.SamplePosition(map.position, out var center, 2, NavMesh.AllAreas)) throw new InvalidOperationException("No center navigation.");
            int connected = 0;
            foreach (Transform anchor in map.Find("07_Layout_Anchors"))
            {
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(anchor.position, out var position, 2, NavMesh.AllAreas)
                    || !NavMesh.CalculatePath(position.position, center.position, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) throw new InvalidOperationException("Disconnected route: " + anchor.name);
                connected++;
            }
            string json = JsonConvert.SerializeObject(new
            {
                scenery = group.Cast<Transform>().Select(t => new { zone = t.name, props = t.childCount }), minimumOutsideClearance = clearance,
                addedColliders = 0, navigationExcluded = true, connectedAnchorPaths = connected, shaderErrors,
                rendererCount = group.GetComponentsInChildren<MeshRenderer>(true).Length,
                innerTreeColliders = map.Find("03_Forest").GetComponentsInChildren<Collider>(true).Length,
                existingBoundaryColliders = Boundary(map).Length, blockedBoundaryFaces = blockedFaces
            }, Formatting.Indented);
            File.WriteAllText(Reports + "/verification.json", json);
            return json;
        }

        public static string PolishAndReview()
        {
            Transform map = Map();
            Transform group = map.Find(GroupName);
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Materials }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!material.name.StartsWith("C_Border_South_", StringComparison.Ordinal)) continue;
                material.SetFloat("_StyleSaturation", 0.5f);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            Capture("after");
            var cameraObject = new GameObject("Boundary Overall Review") { hideFlags = HideFlags.HideAndDontSave };
            var camera = cameraObject.AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.transform.SetPositionAndRotation(Camera.main.transform.position, Camera.main.transform.rotation);
            camera.enabled = false;
            var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            if (Camera.main.TryGetComponent<UniversalAdditionalCameraData>(out var mainData)) EditorUtility.CopySerialized(mainData, data);
            var renderers = map.Find("10_BioluminescentForest").GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.sharedMaterials.Any(m => m != null && AssetDatabase.GetAssetPath(m).StartsWith(Materials + "/Glow_", StringComparison.Ordinal))).ToArray();
            var current = renderers.ToDictionary(r => r, r => r.sharedMaterials);
            bool enabled = group.gameObject.activeSelf;
            try
            {
                group.gameObject.SetActive(false);
                foreach (var renderer in renderers)
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                    {
                        if (!AssetDatabase.GetAssetPath(m).StartsWith(Materials + "/Glow_", StringComparison.Ordinal)) return m;
                        string guid = m.name.Split('_').Last();
                        return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    }).ToArray();
                }
                var image = RenderFrame(camera, 1600, 900);
                File.WriteAllBytes(Reports + "/before-overview.png", image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            finally
            {
                group.gameObject.SetActive(enabled);
                foreach (var pair in current) pair.Key.sharedMaterials = pair.Value;
            }
            try
            {
                var image = RenderFrame(camera, 1600, 900);
                File.WriteAllBytes(Reports + "/after-overview.png", image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            finally { Object.DestroyImmediate(cameraObject); }
            string report = Verify();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return report;
        }

        public static string VerifySaved()
        {
            var active = SceneManager.GetActiveScene();
            var preview = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var map = preview.GetRootGameObjects().Single(g => g.name == "StageMap_SleepingWoods_C").transform;
                var group = map.Find(GroupName);
                int expectedProps = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Reports + "/verification.json"))["scenery"]
                    .Sum(t => (int)t["props"]);
                if (group == null || group.childCount != 4 || group.Cast<Transform>().Sum(t => t.childCount) != expectedProps)
                    throw new InvalidOperationException("Saved directional scenery is incomplete.");
                if (group.GetComponentsInChildren<Collider>(true).Length != 0 || !group.GetComponent<NavMeshModifier>().ignoreFromBuild)
                    throw new InvalidOperationException("Saved scenery affects navigation.");
                var application = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Reports + "/application.json"));
                string nav = AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData);
                if (nav != (string)application["nav"] || Hash(nav) != (string)application["navHash"])
                    throw new InvalidOperationException("Original navigation was changed.");
                int missingScripts = group.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                if (missingScripts != 0) throw new InvalidOperationException("Missing scenery scripts.");
                string report = "PASS: saved scene independently reloaded; four directional boundary zones / " + expectedProps + " props; no added collision; excluded from navigation; NavMesh hash unchanged; no missing scripts.";
                File.WriteAllText(Reports + "/saved-scene-verification.txt", report);
                return report;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
                if (SceneManager.GetActiveScene() != active) throw new InvalidOperationException("Active scene changed.");
            }
        }

        public static string InspectRevision()
        {
            Transform map = Map();
            var group = map.Find(GroupName);
            var rocks = map.Find("02_Boundary_Cliffs").Cast<Transform>().Where(t => t.name.StartsWith("BoundaryCliff_", StringComparison.Ordinal)).ToArray();
            var rows = group.Cast<Transform>().SelectMany(t => t.Cast<Transform>()).Select(t => new
            {
                t.name, position = t.position.ToString("F2"), bounds = BoundsOf(t.gameObject).ToString("F2"),
                intersectedRocks = rocks.Where(r => BoundsOf(r.gameObject).Intersects(BoundsOf(t.gameObject))).Select(r => r.name)
            }).ToArray();
            var southFungi = map.Find("10_BioluminescentForest").Cast<Transform>().Where(t => t.gameObject.activeSelf && t.name.Contains("Fungus")
                && Direction(BoundsOf(t.gameObject).center) == "South" && Clearance(map, BoundsOf(t.gameObject)) > 1).Select(t => new
                { t.name, position = t.position.ToString("F2"), bounds = BoundsOf(t.gameObject).ToString("F2") }).ToArray();
            var oldRocks = rocks.Select(t => new { t.name, position = t.position.ToString("F2"), scale = t.localScale.ToString("F2"), bounds = BoundsOf(t.gameObject).ToString("F2") });
            string report = JsonConvert.SerializeObject(new { props = rows, southFungi, oldRocks }, Formatting.Indented);
            File.WriteAllText(Reports + "/revision-inspection.json", report);
            return "Scenery props: " + rows.Length + "; intersecting old boundary rock bounds: " + rows.Count(r => r.intersectedRocks.Any()) + "; southern giant fungi: " + southFungi.Length;
        }

        private static void MoveByBounds(Transform map, Transform prop, Vector2 center, float sink)
        {
            Bounds bounds = BoundsOf(prop.gameObject);
            prop.position += new Vector3(center.x - bounds.center.x, 0, center.y - bounds.center.z);
            bounds = BoundsOf(prop.gameObject);
            prop.position += Vector3.up * (Ground(map, center.x, center.y) - sink - bounds.min.y);
        }

        private static void Separate(Transform map, Transform prop, Transform[] oldRocks, List<Bounds> occupied)
        {
            Bounds original = BoundsOf(prop.gameObject);
            Vector3 oldPosition = prop.position;
            string direction = Direction(original.center);
            Vector2 normal = direction == "North" ? Vector2.up : direction == "South" ? Vector2.down : direction == "East" ? Vector2.right : Vector2.left;
            Vector2 tangent = new Vector2(normal.y, -normal.x);
            float[] shifts = { 0, 0.5f, -0.5f, 1, -1, 1.5f, -1.5f, 2, -2, 3, -3, 4, -4, 6, -6, 8, -8, 10, -10, 14, -14 };
            foreach (float outward in new[] { 0f, 2f, 4f, 6f, 8f })
            {
                foreach (float sideways in shifts)
                {
                    Vector2 center = new Vector2(original.center.x, original.center.z) + normal * outward + tangent * sideways;
                    if (Mathf.Abs(center.x) > 86 || Mathf.Abs(center.y) > 86) continue;
                    prop.position = oldPosition;
                    MoveByBounds(map, prop, center, 0.6f);
                    var bounds = BoundsOf(prop.gameObject);
                    if (Clearance(map, bounds) < 1.15f) continue;
                    var padded = bounds;
                    padded.Expand(new Vector3(1.2f, 0.5f, 1.2f));
                    if (oldRocks.Any(r => padded.Intersects(BoundsOf(r.gameObject))) || occupied.Any(padded.Intersects)) continue;
                    occupied.Add(bounds);
                    return;
                }
            }
            prop.position = oldPosition;
            throw new InvalidOperationException("No separated position for " + prop.name);
        }

        public static string RefineOverlapsAndSouth()
        {
            Transform map = Map();
            Transform group = map.Find(GroupName);
            if (group.Find("South_LeafyGrove") != null) throw new InvalidOperationException("Revision already applied.");
            var scene = SceneManager.GetActiveScene();
            string backup = "Temp/StageMap/CardinalBoundary/before-cleanup-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Cannot preserve current scene.");
            Transform[] oldRocks = map.Find("02_Boundary_Cliffs").Cast<Transform>().Where(t => t.name.StartsWith("BoundaryCliff_", StringComparison.Ordinal)).ToArray();
            var hiddenFungi = map.Find("10_BioluminescentForest").Cast<Transform>().Where(t => t.gameObject.activeSelf && t.name.Contains("Fungus")
                && Direction(BoundsOf(t.gameObject).center) == "South" && Clearance(map, BoundsOf(t.gameObject)) > 1).ToArray();
            var editable = new HashSet<Transform>(group.GetComponentsInChildren<Transform>(true));
            var transforms = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .Where(t => !editable.Contains(t) && !hiddenFungi.Contains(t)).ToDictionary(t => t, State);
            var components = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c != null && !(c is Transform) && !(c is ParticleSystem) && !(c is ParticleSystemRenderer) && !editable.Contains(c.transform))
                .ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            string nav = AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData);
            string navHash = Hash(nav);
            var sourceHashes = Sources.SelectMany(p => AssetDatabase.GetDependencies(p, true)).Where(File.Exists).Distinct().ToDictionary(p => p, Hash);
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Separate boundary props and replace southern fungi");
            try
            {
                // Remove small repeated supports that intersect the large existing rock shelf.
                foreach (Transform zone in group)
                {
                    foreach (Transform prop in zone.Cast<Transform>().ToArray())
                    {
                        if (zone.name.StartsWith("South_", StringComparison.Ordinal) || prop.name.StartsWith("North_RootFoot_", StringComparison.Ordinal)
                            || prop.name.StartsWith("North_AncientTree_", StringComparison.Ordinal) || prop.name.StartsWith("East_FootBoulder_", StringComparison.Ordinal)
                            || prop.name.StartsWith("West_SplinteredRoot_", StringComparison.Ordinal)) Undo.DestroyObjectImmediate(prop.gameObject);
                    }
                }
                Transform south = group.Find("South_MushroomGrove");
                Undo.RecordObject(south.gameObject, "Replace southern scenery theme");
                south.name = "South_LeafyGrove";
                var materials = new Dictionary<string, Material>();
                Place(south, 15, "South_LeafyCrown_Hero", new Vector2(10, -59), new Vector3(10.5f, 7.5f, 6), Vector3.zero, 0.4f, materials);
                Place(south, 14, "South_RoundedBush_Left", new Vector2(-18, -58), new Vector3(4.7f, 4.7f, 4), new Vector3(0, 18, 0), 0.4f, materials);
                Place(south, 14, "South_LowBush_Left", new Vector2(-18, -51), new Vector3(4, 2.8f, 3.2f), new Vector3(0, 14, 0), 0.35f, materials);
                Place(south, 16, "South_BroadLeaves_Center", new Vector2(5, -51), new Vector3(4, 2.9f, 3.5f), new Vector3(0, 8, 0), 0.3f, materials);
                Place(south, 14, "South_LowBush_Right", new Vector2(15, -51), new Vector3(4, 3.1f, 3.2f), new Vector3(0, 12, 0), 0.35f, materials);
                Place(south, 17, "South_RoundStone_Left", new Vector2(-18, -65), new Vector3(3.4f, 2.3f, 3.2f), Vector3.zero, 0.35f, materials);
                Place(south, 17, "South_RoundStone_Center", new Vector2(6, -66), new Vector3(3, 2, 3), new Vector3(0, 17, 0), 0.35f, materials);
                Place(south, 17, "South_RoundStone_Right", new Vector2(15, -66), new Vector3(3.4f, 2.2f, 3), new Vector3(0, 21, 0), 0.35f, materials);

                var southMaterials = new Dictionary<Material, Material>();
                foreach (var renderer in south.GetComponentsInChildren<MeshRenderer>(true))
                {
                    bool stone = renderer.transform.parent.name.Contains("RoundStone");
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(source =>
                    {
                        if (southMaterials.TryGetValue(source, out var cached)) return cached;
                        string path = Materials + "/South_LeafyRevision_" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source)) + ".mat";
                        var clone = AssetDatabase.LoadAssetAtPath<Material>(path);
                        bool fresh = clone == null;
                        if (fresh) clone = new Material(source) { name = "C_South_Leafy_" + source.name, enableInstancing = true };
                        clone.SetColor("_BaseColor", stone ? new Color(0.7f, 0.83f, 0.74f) : new Color(0.72f, 0.96f, 0.7f));
                        clone.SetFloat("_StyleSaturation", 0.85f);
                        clone.SetColor("_EmissionColor", new Color(0.018f, 0.03f, 0.016f));
                        clone.SetFloat("_Cull", 0);
                        if (fresh) AssetDatabase.CreateAsset(clone, path);
                        else { EditorUtility.SetDirty(clone); AssetDatabase.SaveAssetIfDirty(clone); }
                        southMaterials.Add(source, clone);
                        return clone;
                    }).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                foreach (Transform fungus in hiddenFungi)
                {
                    Undo.RecordObject(fungus.gameObject, "Remove southern giant fungus landmark");
                    fungus.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(fungus.gameObject);
                }

                Transform north = group.Find("North_RootArches");
                MoveByBounds(map, north.Find("North_HangingRootArch_Hero"), new Vector2(0, 74), 1f);
                MoveByBounds(map, north.Find("North_RootArch_Left"), new Vector2(-27, 72), 1f);
                MoveByBounds(map, north.Find("North_RootArch_Right"), new Vector2(28, 75), 1f);
                Transform east = group.Find("East_StoneRidge");
                foreach (Transform prop in east)
                {
                    int i = int.Parse(prop.name.Split('_').Last());
                    MoveByBounds(map, prop, new Vector2(80 + i % 2 * 2, new[] { -27f, -12f, 4f, 21f, 33f }[i]), 1.2f);
                }
                var baseStone = AssetDatabase.FindAssets("t:Material", new[] { Materials }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)))
                    .First(m => m != null && Path.GetFileName(AssetDatabase.GetAssetPath(m)).StartsWith("East_", StringComparison.Ordinal)
                        && !Path.GetFileName(AssetDatabase.GetAssetPath(m)).Contains("Subtle"));
                string glowPath = Materials + "/East_SubtleSpireGlow_0.mat";
                var spireGlow = AssetDatabase.LoadAssetAtPath<Material>(glowPath);
                if (spireGlow == null)
                {
                    spireGlow = new Material(baseStone) { name = "C_East_Spire_SubtleGlow", enableInstancing = true };
                    AssetDatabase.CreateAsset(spireGlow, glowPath);
                }
                spireGlow.SetColor("_EmissionColor", new Color(0.14f, 0.32f, 0.42f));
                spireGlow.SetColor("_RimColor", new Color(0.3f, 1.1f, 1.5f));
                spireGlow.SetFloat("_RimStrength", 0.45f);
                spireGlow.SetFloat("_RimPower", 3.5f);
                EditorUtility.SetDirty(spireGlow);
                AssetDatabase.SaveAssetIfDirty(spireGlow);
                foreach (var renderer in east.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Undo.RecordObject(renderer, "Subtle rock glow");
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(source => spireGlow).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                Transform west = group.Find("West_FallenTimber");
                foreach (Transform prop in west)
                {
                    Bounds b = BoundsOf(prop.gameObject);
                    MoveByBounds(map, prop, new Vector2(prop.name.Contains("FallenTrunk") ? -77f : -84f, b.center.z), 0.6f);
                }
                var occupied = new List<Bounds>();
                foreach (Transform zone in group)
                {
                    foreach (Transform prop in zone.Cast<Transform>().OrderByDescending(p => BoundsOf(p.gameObject).size.sqrMagnitude))
                    {
                        Undo.RecordObject(prop, "Separate boundary scenery volumes");
                        Separate(map, prop, oldRocks, occupied);
                    }
                }
                foreach (var pair in transforms)
                {
                    if (pair.Key == null || State(pair.Key) != pair.Value) throw new InvalidOperationException("Protected placement changed: " + pair.Key);
                }
                foreach (var pair in components)
                {
                    if (pair.Key == null || EditorJsonUtility.ToJson(pair.Key) != pair.Value) throw new InvalidOperationException("Protected component changed: " + pair.Key);
                }
                foreach (var pair in sourceHashes)
                {
                    if (Hash(pair.Key) != pair.Value) throw new InvalidOperationException("Source asset changed: " + pair.Key);
                }
                if (Hash(nav) != navHash) throw new InvalidOperationException("Navigation changed.");
                string report = VerifyRevision();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Scene save failed.");
                File.WriteAllText(Reports + "/revision-application.json", JsonConvert.SerializeObject(new
                {
                    backup, scene = scene.path, hiddenSouthernFungi = hiddenFungi.Select(t => t.name), protectedComponents = components.Count,
                    protectedTransforms = transforms.Count, protectedSourceFiles = sourceHashes.Count, nav, navHash
                }, Formatting.Indented));
                Capture("refined");
                return report;
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
            finally { Undo.CollapseUndoOperations(undo); }
        }

        public static string VerifyRevision()
        {
            Transform map = Map();
            Transform group = map.Find(GroupName);
            var props = group.Cast<Transform>().SelectMany(t => t.Cast<Transform>()).ToArray();
            var rocks = map.Find("02_Boundary_Cliffs").Cast<Transform>().Where(t => t.name.StartsWith("BoundaryCliff_", StringComparison.Ordinal)).ToArray();
            var overlaps = new List<string>();
            for (int i = 0; i < props.Length; i++)
            {
                Bounds bounds = BoundsOf(props[i].gameObject);
                foreach (var rock in rocks)
                {
                    if (bounds.Intersects(BoundsOf(rock.gameObject))) overlaps.Add(props[i].name + " / " + rock.name);
                }
                for (int j = i + 1; j < props.Length; j++)
                {
                    if (bounds.Intersects(BoundsOf(props[j].gameObject))) overlaps.Add(props[i].name + " / " + props[j].name);
                }
            }
            if (overlaps.Count != 0) throw new InvalidOperationException("Remaining scenic overlaps: " + string.Join(",", overlaps));
            if (group.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("South_Mushroom", StringComparison.Ordinal) || t.name.StartsWith("South_ShelfFungus", StringComparison.Ordinal)))
                throw new InvalidOperationException("Southern mushroom dressing remains.");
            var eastMaterials = group.Find("East_StoneRidge").GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).Distinct().ToArray();
            if (eastMaterials.Length == 0 || eastMaterials.Any(m => m == null || !m.HasProperty("_EmissionColor") ||
                Mathf.Max(m.GetColor("_EmissionColor").r, m.GetColor("_EmissionColor").g, m.GetColor("_EmissionColor").b) <= 0 ||
                Mathf.Max(m.GetColor("_EmissionColor").r, m.GetColor("_EmissionColor").g, m.GetColor("_EmissionColor").b) > 0.5f))
                throw new InvalidOperationException("Eastern spires require restrained emissive materials.");
            if (group.GetComponentsInChildren<Light>(true).Length != 0) throw new InvalidOperationException("Scenery added realtime lights.");
            string standard = Verify();
            string report = JsonConvert.SerializeObject(new { standard = Newtonsoft.Json.Linq.JObject.Parse(standard), oldRockIntersections = 0, newPropIntersections = 0, southernMushroomDressing = 0,
                spireEmission = eastMaterials.Select(m => new { m.name, color = m.GetColor("_EmissionColor").ToString("F3") }), addedLights = 0 }, Formatting.Indented);
            File.WriteAllText(Reports + "/revision-verification.json", report);
            return report;
        }

        public static string InspectRefinedState()
        {
            Transform map = Map();
            var rows = map.Find(GroupName).Cast<Transform>().SelectMany(t => t.Cast<Transform>()).Select(t => new
            {
                t.name, active = t.gameObject.activeInHierarchy, bounds = BoundsOf(t.gameObject).ToString("F2"),
                renderers = t.GetComponentsInChildren<MeshRenderer>(true).Select(r => new { r.name, r.enabled, active = r.gameObject.activeInHierarchy, materials = r.sharedMaterials.Select(m => m == null ? "NULL" : m.name) })
            });
            var southern = map.Find("10_BioluminescentForest").Cast<Transform>().Select(t => new
            {
                t.name, t.gameObject.activeSelf, position = t.position.ToString("F2"), meshes = t.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh == null ? "NULL" : f.sharedMesh.name)
            });
            string result = JsonConvert.SerializeObject(new { props = rows, existingForest = southern }, Formatting.Indented);
            File.WriteAllText(Reports + "/refined-state.json", result);
            return "Scenery and existing bioluminescent forest inspected.";
        }

        public static string RemoveObscuringFungi()
        {
            Transform map = Map();
            Transform forest = map.Find("10_BioluminescentForest");
            var hidden = forest.Cast<Transform>().Where(t =>
                (t.name.StartsWith("GiantFungus_", StringComparison.Ordinal) || t.name.StartsWith("GlowShelf_", StringComparison.Ordinal)) &&
                (Direction(t.position) == "East" || Direction(t.position) == "South")).ToArray();
            string nav = AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData);
            string navHash = Hash(nav);
            var hiddenGiants = hidden.Where(t => t.name.StartsWith("GiantFungus_", StringComparison.Ordinal)).Select(t => BoundsOf(t.gameObject)).ToArray();
            foreach (var prop in hidden)
            {
                if (prop.GetComponentsInChildren<Collider>(true).Length != 0) throw new InvalidOperationException("Cannot hide collision scenery: " + prop.name);
            }
            Transform vines = forest.Find("HangingFungalVines");
            Mesh original = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/05.Models/StageMap/BioluminescentForest/C_HangingFungalVines.asset");
            var vertices = original.vertices;
            if (vertices.Length % 16 != 0) throw new InvalidOperationException("Unexpected hanging vine mesh layout.");
            var removed = new HashSet<int>();
            for (int first = 0; first < vertices.Length; first += 16)
            {
                Vector3 top = Vector3.zero;
                for (int j = 0; j < 4; j++) top += vines.TransformPoint(vertices[first + j]) * 0.25f;
                if (hiddenGiants.Any(b => b.Contains(top))) removed.Add(first / 16);
            }
            if (removed.Count == 0) throw new InvalidOperationException("No dangling strands matched the removed mushrooms.");
            var triangles = original.triangles;
            var kept = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (!removed.Contains(triangles[i] / 16)) kept.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
            }
            string meshPath = Materials + "/BoundaryRetainedFungalVines.asset";
            Mesh filtered = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (filtered == null)
            {
                filtered = Object.Instantiate(original);
                filtered.name = "BoundaryRetainedFungalVines";
                AssetDatabase.CreateAsset(filtered, meshPath);
            }
            Undo.RecordObject(filtered, "Remove detached mushroom strands");
            filtered.triangles = kept.ToArray();
            EditorUtility.SetDirty(filtered);
            foreach (var prop in hidden)
            {
                Undo.RecordObject(prop.gameObject, "Clear southern and eastern mushroom silhouettes");
                prop.gameObject.SetActive(false);
            }
            var filter = vines.GetComponent<MeshFilter>();
            Undo.RecordObject(filter, "Use retained hanging vine geometry");
            filter.sharedMesh = filtered;
            if (Hash(nav) != navHash) throw new InvalidOperationException("Navigation changed.");
            AssetDatabase.SaveAssetIfDirty(filtered);
            string verification = VerifyRevision();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.WriteAllText(Reports + "/fungal-cleanup.json", JsonConvert.SerializeObject(new
            {
                hiddenVisuals = hidden.Select(t => t.name), removedDetachedStrands = removed.Count,
                retainedStrands = vertices.Length / 16 - removed.Count, originalMesh = AssetDatabase.GetAssetPath(original), filteredMesh = meshPath,
                navHash, verification = Newtonsoft.Json.Linq.JObject.Parse(verification)
            }, Formatting.Indented));
            Capture("refined");
            return "Cleared obstructing east/south mushroom scenery and " + removed.Count + " detached hanging strands; original model assets unchanged.";
        }

        public static string BringLandmarksForward()
        {
            Transform map = Map();
            var scene = SceneManager.GetActiveScene();
            var group = map.Find(GroupName);
            var oldRocks = map.Find("02_Boundary_Cliffs").Cast<Transform>().Where(t => t.name.StartsWith("BoundaryCliff_", StringComparison.Ordinal)).ToArray();
            string nav = AssetDatabase.GetAssetPath(map.GetComponent<NavMeshSurface>().navMeshData);
            string navHash = Hash(nav);
            var colliders = map.GetComponentsInChildren<Collider>(true).ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            var oldPositions = oldRocks.Select(t => new { t.name, position = t.position.ToString("F3"), scale = t.localScale.ToString("F3") }).ToArray();
            string backup = "Temp/StageMap/CardinalBoundary/before-layering-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".unity";
            EditorSceneManager.SaveScene(scene, backup, true);
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Separate foreground landmarks and background rocks");
            try
            {
                foreach (Transform rock in oldRocks)
                {
                    if (rock.GetComponentsInChildren<Collider>(true).Length != 0) throw new InvalidOperationException("Cannot move collision rock: " + rock.name);
                    Bounds b = BoundsOf(rock.gameObject);
                    string direction = Direction(b.center);
                    Vector2 center = new Vector2(b.center.x, b.center.z);
                    if (Mathf.Abs(center.x) > 38 && Mathf.Abs(center.y) > 38)
                        center = new Vector2(Mathf.Sign(center.x) * 76, Mathf.Sign(center.y) * 76);
                    else if (direction == "North" || direction == "South") center.y = Mathf.Sign(center.y) * 81;
                    else center.x = Mathf.Sign(center.x) * 81;
                    Undo.RecordObject(rock, "Move visual rock backdrop outward");
                    MoveByBounds(map, rock, center, 1f);
                }
                Transform north = group.Find("North_RootArches");
                MoveByBounds(map, north.Find("North_HangingRootArch_Hero"), new Vector2(0, 55), 0.8f);
                MoveByBounds(map, north.Find("North_RootArch_Left"), new Vector2(-27, 57), 0.8f);
                MoveByBounds(map, north.Find("North_RootArch_Right"), new Vector2(28, 58), 0.8f);
                foreach (Transform prop in group.Find("East_StoneRidge"))
                {
                    int i = int.Parse(prop.name.Split('_').Last());
                    MoveByBounds(map, prop, new Vector2(58 + i % 2 * 3, new[] { -27f, -12f, 4f, 21f, 33f }[i]), 1f);
                }
                foreach (Transform prop in group.Find("West_FallenTimber"))
                {
                    Bounds b = BoundsOf(prop.gameObject);
                    MoveByBounds(map, prop, new Vector2(prop.name.Contains("FallenTrunk") ? -54f : -64f, b.center.z), 0.6f);
                }
                Transform south = group.Find("South_LeafyGrove");
                MoveByBounds(map, south.Find("South_LeafyCrown_Hero"), new Vector2(7, -54), 0.35f);
                MoveByBounds(map, south.Find("South_RoundedBush_Left"), new Vector2(-19, -54), 0.3f);
                MoveByBounds(map, south.Find("South_LowBush_Left"), new Vector2(-31, -52), 0.3f);
                MoveByBounds(map, south.Find("South_BroadLeaves_Center"), new Vector2(-6, -51), 0.25f);
                MoveByBounds(map, south.Find("South_LowBush_Right"), new Vector2(27, -52), 0.3f);
                MoveByBounds(map, south.Find("South_RoundStone_Left"), new Vector2(-30, -59), 0.3f);
                MoveByBounds(map, south.Find("South_RoundStone_Center"), new Vector2(-10, -59), 0.3f);
                MoveByBounds(map, south.Find("South_RoundStone_Right"), new Vector2(26, -59), 0.3f);
                var occupied = new List<Bounds>();
                foreach (Transform zone in group)
                {
                    foreach (Transform prop in zone.Cast<Transform>().OrderByDescending(t => BoundsOf(t.gameObject).size.sqrMagnitude))
                        Separate(map, prop, oldRocks, occupied);
                }
                foreach (var pair in colliders)
                {
                    if (pair.Key == null || EditorJsonUtility.ToJson(pair.Key) != pair.Value) throw new InvalidOperationException("Gameplay collider changed.");
                }
                if (Hash(nav) != navHash) throw new InvalidOperationException("Navigation changed.");
                string report = VerifyRevision();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                File.WriteAllText(Reports + "/layering-revision.json", JsonConvert.SerializeObject(new
                {
                    backup, oldBackdropPlacements = oldPositions, movedVisualRocks = oldRocks.Length, preservedColliders = colliders.Count,
                    nav, navHash
                }, Formatting.Indented));
                Capture("refined");
                return report;
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
            finally { Undo.CollapseUndoOperations(undo); }
        }
    }
}
