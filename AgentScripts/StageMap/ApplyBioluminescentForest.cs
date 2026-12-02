using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class ApplyBioluminescentForest
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Root = "Assets/06.Materials/StageMap/BioluminescentForest";
        private const string Reports = "Docs/StageMap/Builds/BioluminescentForest";
        private const string Temporary = "Temp/StageMap/BioluminescentForest";
        private const string GroupName = "10_BioluminescentForest";
        private static readonly string[] Samples =
        {
            "Assets/EmaceArt/Swamp_Nature/Prefabs/Fungus/EA_Swamp_Fungus_01a_PRE.prefab",
            "Assets/EmaceArt/Swamp_Nature/Prefabs/Fungus/EA_Swamp_Fungus_02a_PRE.prefab",
            "Assets/EmaceArt/Swamp_Nature/Prefabs/Fungus/EA_Swamp_Fungus_03a_PRE.prefab",
            "Assets/EmaceArt/Swamp_Nature/Prefabs/Fungus/EA_Swamp_Fungus_04a_PRE.prefab",
            "Assets/EmaceArt/Swamp_Nature/Prefabs/SwampRoots/EA_Swamp_Root_02c_PRE.prefab",
            "Assets/EmaceArt/Swamp_Nature/Prefabs/SwampRoots/EA_Swamp_Root_05a_PRE.prefab",
            "Assets/EmaceArt/Necropoly/Prefabs/Environment/Root/EA_Environment_Nature_Root_1c_PRE.prefab",
            "Assets/EmaceArt/Necropoly/Prefabs/Environment/Nature/EA03_Environment_Nature_Tree_1a_PRE.prefab",
            "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/EA01_Env_Mushroom_01_PRE.prefab",
            "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/EA01_Env_Mushroom_03_PRE.prefab",
            "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/EA01_Env_Mushroom_06_PRE.prefab",
            "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/EA01_Env_Mushroom_10_PRE.prefab"
        };

        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Expected C scene.");
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            if (Directory.Exists(path))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                if (AssetDatabase.IsValidFolder(path)) return;
                throw new IOException("Existing folder has not been imported: " + path);
            }
            string parent = path.Substring(0, path.LastIndexOf('/'));
            if (parent != "Assets") Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static string Inspect()
        {
            Guard();
            Directory.CreateDirectory(Reports);
            var rows = new List<object>();
            var camObject = new GameObject("Temporary asset preview camera");
            var cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("253943");
            cam.fieldOfView = 40;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500;
            cam.allowHDR = true;
            cam.enabled = false;
            var neutral = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            neutral.SetColor("_BaseColor", Hex("99A7A8"));
            neutral.SetFloat("_Smoothness", 0);
            var sheet = new Texture2D(1200, 900, TextureFormat.RGB24, false);
            try
            {
                for (int i = 0; i < Samples.Length; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Samples[i]);
                    if (prefab == null) { rows.Add(new { index = i, path = Samples[i], missing = true }); continue; }
                    var instance = Object.Instantiate(prefab);
                    try
                    {
                        instance.transform.position = new Vector3(20000, 0, 20000);
                        foreach (var lod in instance.GetComponentsInChildren<LODGroup>()) lod.ForceLOD(0);
                        var renderers = instance.GetComponentsInChildren<MeshRenderer>();
                        var bounds = renderers[0].bounds;
                        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                        rows.Add(new { index = i, path = Samples[i], size = bounds.size.ToString(), center = (bounds.center - instance.transform.position).ToString(), meshes = instance.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh.name).ToArray(), materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct().ToArray() });
                        foreach (var renderer in renderers) renderer.sharedMaterials = renderer.sharedMaterials.Select(m => neutral).ToArray();
                        float radius = bounds.extents.magnitude;
                        cam.transform.position = bounds.center + new Vector3(0.6f, 0.32f, -1).normalized * radius * 3.1f;
                        cam.transform.LookAt(bounds.center);
                        var frame = Frame(cam, 300, 300);
                        sheet.SetPixels((i % 4) * 300, (2 - i / 4) * 300, 300, 300, frame.GetPixels());
                        Object.DestroyImmediate(frame);
                    }
                    finally { Object.DestroyImmediate(instance); }
                }
                sheet.Apply();
                File.WriteAllBytes(Reports + "/asset-silhouettes.png", sheet.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(sheet); Object.DestroyImmediate(neutral); Object.DestroyImmediate(camObject); }
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(rows, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Reports + "/asset-inspection.json", json);
            return json;
        }

        public static string Prepare()
        {
            Guard();
            Directory.CreateDirectory(Reports);
            Directory.CreateDirectory(Temporary);
            if (File.Exists(Temporary + "/baseline.json")) throw new IOException("Baseline already exists.");
            string backup = Temporary + "/C-before-bioluminescence-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), backup, true)) throw new IOException("Backup failed.");
            File.WriteAllText(Temporary + "/baseline.json", Contract());
            return Capture("before");
        }

        public static string Apply()
        {
            Guard();
            if (!File.Exists(Temporary + "/baseline.json")) throw new IOException("Prepare first.");
            var map = GameObject.Find("StageMap_SleepingWoods_C").transform;
            if (map.Find(GroupName) != null) throw new IOException("Biome already exists; use tuning instead of duplicating it.");
            Folder(Root);
            AssetDatabase.ImportAsset(Root + "/FungalGlow.shader", ImportAssetOptions.ForceSynchronousImport);
            if (Shader.Find("Team05/StageMap/FungalGlow") == null) throw new IOException("Fungal shader missing.");
            var group = new GameObject(GroupName);
            group.transform.SetParent(map, false);
            Undo.RegisterCreatedObjectUndo(group, "C bioluminescent forest");
            var materials = new Dictionary<Material, Material>();
            int slots = 0;
            foreach (var renderer in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)))
            {
                string hierarchy = PathOf(renderer.transform);
                if (hierarchy.Contains("09_MapPreview_Player") || renderer.transform.root.name == "Capsule") continue;
                var assigned = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < assigned.Length; i++)
                {
                    var source = assigned[i];
                    if (source == null || source.shader.name != "Team05/StageMap/StylizedRamp") continue;
                    if (!materials.TryGetValue(source, out var copy))
                    {
                        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
                        string name = new string(source.name.Take(30).Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
                        copy = Clone(source, "C_" + name + "_" + guid.Substring(0, 8));
                        bool ground = hierarchy.Contains("ContinuousGround");
                        bool foliage = hierarchy.Contains("03_Forest");
                        copy.SetColor("_ShadowColor", Color.white * (ground ? 0.24f : foliage ? 0.14f : 0.18f));
                        copy.SetColor("_LightColor", Color.white * 0.88f);
                        copy.SetColor("_StyleTint", Hex(ground ? "789D9B" : foliage ? "73999B" : "85A5B0"));
                        copy.SetFloat("_StyleSaturation", ground ? 0.55f : 0.72f);
                        copy.SetFloat("_AmbientStrength", ground ? 0.55f : 0.32f);
                        copy.SetFloat("_RimStrength", 0.018f);
                        EditorUtility.SetDirty(copy); AssetDatabase.SaveAssetIfDirty(copy);
                        materials.Add(source, copy);
                    }
                    assigned[i] = copy; slots++; changed = true;
                }
                if (changed)
                {
                    Undo.RecordObject(renderer, "C biome material"); renderer.sharedMaterials = assigned;
                    if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }
            Atmosphere();
            var bark = new Material(Shader.Find("Team05/StageMap/StylizedRamp"));
            bark.name = "C_DeepBark";
            bark.SetColor("_BaseColor", Hex("1B383E"));
            bark.SetColor("_StyleTint", Color.white); bark.SetFloat("_StyleSaturation", 1);
            bark.SetColor("_ShadowColor", Color.white * 0.18f); bark.SetColor("_LightColor", Color.white * 0.9f);
            bark.SetFloat("_AmbientStrength", 0.45f); bark.SetFloat("_RimStrength", 0.025f);
            bark.SetColor("_RimColor", Hex("6DA2A5")); bark.enableInstancing = true;
            AssetDatabase.CreateAsset(bark, Root + "/C_DeepBark.mat");

            float[,] giants = { {-59,-4,21,17,25}, {-52,39,25,18,135}, {-14,61,30,21,55}, {28,56,24,18,225}, {59,23,27,19,305}, {58,-22,22,16,185}, {-56,-40,23,17,285}, {33,-55,25,18,15} };
            var giantObjects = new List<GameObject>();
            for (int i = 0; i < giants.GetLength(0); i++)
            {
                var prop = Prop(Samples[i % 3 == 1 ? 9 : 10], group.transform, "GiantFungus_" + (i + 1).ToString("00"), new Vector2(giants[i,0], giants[i,1]), giants[i,2], giants[i,3], giants[i,4], 0, true);
                Fungal(prop, false); giantObjects.Add(prop);
            }
            float[,] trees = { {-80,20,48,40,40}, {-48,76,53,43,135}, {19,82,61,44,250}, {76,44,49,37,320}, {83,-28,55,39,65}, {-74,-46,47,36,180} };
            for (int i = 0; i < trees.GetLength(0); i++)
            {
                var tree = Prop(Samples[7], group.transform, "AncientTree_" + i, new Vector2(trees[i,0],trees[i,1]), trees[i,2], trees[i,3], trees[i,4], -1, true);
                Assign(tree, bark);
            }
            float[,] roots = { {-61,17,37,17,120}, {62,3,39,17,240}, {-25,65,43,19,25}, {44,54,38,16,145} };
            for (int i = 0; i < roots.GetLength(0); i++)
            {
                var root = Prop(Samples[5], group.transform, "AncientRoot_" + i, new Vector2(roots[i,0],roots[i,1]), roots[i,2], roots[i,3], roots[i,4], -1, true);
                Assign(root, bark);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -61 : 61; float z = i % 2 == 0 ? 5 : 38;
                var arch = Prop(Samples[6], group.transform, "RootCanopy_" + i, new Vector2(x,z), 8, 37, i % 2 == 0 ? 15 : 165, 18, true);
                Assign(arch, bark);
            }
            for (int i = 0; i < 8; i++)
            {
                bool left = i < 4;
                var shelf = Prop(Samples[i % 2 == 0 ? 3 : 0], group.transform, "GlowShelf_" + i,
                    new Vector2(left ? -52 : 52, (left ? 14 : 3) + (i % 4) * 3.3f), 1.1f, 6.5f, left ? 85 : 265, 3 + (i % 4) * 2.7f, true);
                Fungal(shelf, true);
            }
            Vector2[] clusters = { new Vector2(-33,-17), new Vector2(-36,20), new Vector2(32,28), new Vector2(32,-30), new Vector2(-7,36), new Vector2(36,-1) };
            for (int i = 0; i < clusters.Length; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    var p = clusters[i] + new Vector2(Mathf.Sin(j * 2.4f + i) * 1.3f, Mathf.Cos(j * 1.9f + i) * 1.1f);
                    var small = Prop(Samples[8 + j % 3], group.transform, "SmallFungus_" + i + "_" + j, p, 0.38f + j * 0.12f, 0.4f + j * 0.17f, i * 67 + j * 89, -0.02f, false);
                    Fungal(small, false);
                }
                var glow = new GameObject("FungalBounce_" + i); glow.transform.SetParent(group.transform, false);
                glow.transform.position = new Vector3(clusters[i].x, Height(clusters[i]) + 1, clusters[i].y);
                var light = glow.AddComponent<Light>(); light.type = LightType.Point; light.color = Hex("25C6D9"); light.intensity = 1.2f; light.range = 6; light.shadows = LightShadows.None;
            }
            HangingVines(giantObjects, group.transform, bark);
            Spores(group.transform);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(new { changedEnvironmentSlots = slots, newEnvironmentMaterials = materials.Count, giants = giantObjects.Count, smallFungi = clusters.Length * 4, addedShadowlessLights = clusters.Length, saved = true }, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Reports + "/application.json", json);
            return json;
        }

        private static Material Clone(Material source, string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/" + name + ".mat");
            if (material == null) { material = new Material(source) { name = name }; AssetDatabase.CreateAsset(material, Root + "/" + name + ".mat"); }
            return material;
        }

        private static void Atmosphere()
        {
            var sky = Clone(RenderSettings.skybox, "C_FungalSky");
            sky.SetColor("_Zenith", Hex("102C3C")); sky.SetColor("_Horizon", Hex("347D82"));
            sky.SetColor("_Ground", Hex("183B48")); sky.SetColor("_SunColor", Color.black);
            EditorUtility.SetDirty(sky); AssetDatabase.SaveAssetIfDirty(sky); RenderSettings.skybox = sky;
            var sun = RenderSettings.sun;
            Undo.RecordObject(sun, "C fungal moonlight"); Undo.RecordObject(sun.transform, "C fungal moonlight direction");
            sun.color = Hex("8BCAD2"); sun.intensity = 0.72f; sun.shadowStrength = 0.88f; sun.transform.rotation = Quaternion.Euler(46,-32,0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("508C94"); RenderSettings.ambientEquatorColor = Hex("326470"); RenderSettings.ambientGroundColor = Hex("193444");
            RenderSettings.reflectionIntensity = 0.18f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex("286976");
            RenderSettings.fogStartDistance = 18; RenderSettings.fogEndDistance = 150;
            var fill = GameObject.Find("StageMap_SleepingWoods_C/08_Atmosphere/Atmosphere_ReadabilityFill").GetComponent<Light>();
            Undo.RecordObject(fill, "C fungal readability"); fill.color = Hex("6E9EA9"); fill.intensity = 0.10f;
            var mist = GameObject.Find("StageMap_SleepingWoods_C/08_Atmosphere/BoundaryFogVolume").GetComponent<MeshRenderer>();
            var mistMaterial = Clone(mist.sharedMaterial, "C_FungalBoundaryMist");
            mistMaterial.SetColor("_FogColor", Hex("2C7480")); EditorUtility.SetDirty(mistMaterial); AssetDatabase.SaveAssetIfDirty(mistMaterial);
            Undo.RecordObject(mist, "C fungal mist color"); mist.sharedMaterial = mistMaterial;
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).Where(v => v.gameObject.scene.path == ScenePath))
            {
                var profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.name = "C_Bioluminescent_Profile";
                AssetDatabase.CreateAsset(profile, Root + "/C_Bioluminescent_Profile.asset");
                foreach (var original in volume.sharedProfile.components)
                {
                    var copy = Object.Instantiate(original); copy.name = original.name; profile.components.Add(copy); AssetDatabase.AddObjectToAsset(copy, profile);
                }
                var colors = profile.TryGet<ColorAdjustments>(out var c) ? c : profile.Add<ColorAdjustments>();
                colors.postExposure.Override(0.2f); colors.contrast.Override(14); colors.saturation.Override(-4); colors.colorFilter.Override(Color.white);
                var bloom = profile.TryGet<Bloom>(out var b) ? b : profile.Add<Bloom>();
                bloom.threshold.Override(1.05f); bloom.intensity.Override(0.5f); bloom.scatter.Override(0.65f); bloom.tint.Override(Color.white);
                var grading = profile.TryGet<ShadowsMidtonesHighlights>(out var g) ? g : profile.Add<ShadowsMidtonesHighlights>();
                grading.shadows.Override(new Vector4(1,1,1,0)); grading.midtones.Override(new Vector4(1,1,1,0)); grading.highlights.Override(new Vector4(1,1,1,0));
                foreach (var component in profile.components)
                {
                    if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(component))) AssetDatabase.AddObjectToAsset(component, profile);
                    EditorUtility.SetDirty(component);
                }
                EditorUtility.SetDirty(profile); AssetDatabase.SaveAssetIfDirty(profile);
                Undo.RecordObject(volume, "C fungal post processing"); volume.sharedProfile = profile;
            }
        }

        private static Bounds BoundsOf(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<MeshRenderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static float Height(Vector2 point)
        {
            var ground = GameObject.Find("StageMap_SleepingWoods_C/01_Terrain_and_Ramps").GetComponentsInChildren<MeshCollider>().First(c => c.name.Contains("ContinuousGround"));
            return ground.Raycast(new Ray(new Vector3(point.x, 150, point.y), Vector3.down), out var hit, 250) ? hit.point.y : 0;
        }

        private static float Outside(Bounds b)
        {
            float x = b.min.x > 0 ? b.min.x : b.max.x < 0 ? -b.max.x : 0;
            float z = b.min.z > 0 ? b.min.z : b.max.z < 0 ? -b.max.z : 0;
            return Mathf.Max(x - 46, z - 46, (x + z - 80) * 0.70710678f);
        }

        private static GameObject Prop(string path, Transform parent, string name, Vector2 center, float height, float width, float yaw, float raise, bool outside)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            // New decorative instances can be freely transformed; source prefab remains untouched.
            PrefabUtility.UnpackPrefabInstance(obj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            obj.name = name; obj.transform.SetParent(parent, false); obj.transform.rotation = Quaternion.Euler(0,yaw,0);
            var initial = BoundsOf(obj);
            obj.transform.localScale = new Vector3(width / Mathf.Max(initial.size.x,initial.size.z), height / initial.size.y, width / Mathf.Max(initial.size.x,initial.size.z));
            var bounds = BoundsOf(obj);
            obj.transform.position += new Vector3(center.x - bounds.center.x, 0, center.y - bounds.center.z);
            if (outside)
            {
                int tries = 0;
                while (Outside(BoundsOf(obj)) < 1.8f && tries++ < 60) obj.transform.position += new Vector3(center.x,0,center.y).normalized;
            }
            bounds = BoundsOf(obj);
            var xy = new Vector2(bounds.center.x,bounds.center.z);
            obj.transform.position += Vector3.up * (Height(xy) + raise - bounds.min.y);
            foreach (var collider in obj.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var body in obj.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>(true)) renderer.lightProbeUsage = LightProbeUsage.Off;
            return obj;
        }

        private static void Assign(GameObject obj, Material material)
        {
            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(m => material).ToArray();
        }

        private static void Fungal(GameObject obj, bool shelf)
        {
            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                string path = Root + "/C_Glow_" + mesh.name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("Team05/StageMap/FungalGlow")) { name = "C_Glow_" + mesh.name, enableInstancing = true };
                    var up = r.transform.InverseTransformDirection(Vector3.up).normalized;
                    var heights = mesh.vertices.Select(v => Vector3.Dot(v, up)).ToArray();
                    material.SetVector("_LocalUp", new Vector4(up.x,up.y,up.z,0));
                    material.SetVector("_HeightData", new Vector4(heights.Min(),heights.Max()-heights.Min(),shelf ? 0 : 0.38f,0));
                    material.SetColor("_CapColor", Hex("0A2A38")); material.SetColor("_StemColor", Hex("12353D"));
                    material.SetColor("_GlowColor", Hex("13CFE8") * 2.5f);
                    material.SetFloat("_GlowStrength", shelf ? 0.8f : 1.15f); material.SetFloat("_SpeckleStrength", 0.23f);
                    AssetDatabase.CreateAsset(material,path);
                }
                r.sharedMaterials = r.sharedMaterials.Select(m => material).ToArray();
            }
        }

        private static void HangingVines(List<GameObject> giants, Transform parent, Material bark)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            var random = new System.Random(511);
            foreach (var giant in giants)
            {
                var bounds = BoundsOf(giant);
                var temporaryColliders = giant.GetComponentsInChildren<MeshFilter>().Select(f => { var col = f.gameObject.AddComponent<MeshCollider>(); col.sharedMesh = f.sharedMesh; return col; }).ToArray();
                Physics.SyncTransforms();
                try
                {
                    for (int k = 0; k < 20; k++)
                    {
                        float theta = k * Mathf.PI * 2 / 20;
                        float x = bounds.center.x + Mathf.Cos(theta) * bounds.extents.x * 0.65f;
                        float z = bounds.center.z + Mathf.Sin(theta) * bounds.extents.z * 0.65f;
                        var ray = new Ray(new Vector3(x,bounds.max.y+1,z),Vector3.down);
                        var hits = temporaryColliders.Select(col => col.Raycast(ray,out var hit, bounds.size.y+2) ? hit : default(RaycastHit)).Where(hit => hit.collider != null).OrderBy(hit => hit.distance).ToArray();
                        if (hits.Length == 0) continue;
                        Vector3 start = hits[0].point - Vector3.up * 0.45f;
                        float length = 2 + (float)random.NextDouble() * 6;
                        int first = vertices.Count;
                        for (int j = 0; j < 4; j++)
                        {
                            float t = j / 3f; float w = Mathf.Lerp(0.055f,0.009f,t);
                            var p = start + new Vector3(Mathf.Sin(t*3+k)*0.15f,-length*t,Mathf.Sin(t*4+k)*0.16f);
                            for (int s = 0; s < 4; s++) vertices.Add(p + new Vector3(Mathf.Cos(s*Mathf.PI*0.5f)*w,0,Mathf.Sin(s*Mathf.PI*0.5f)*w));
                        }
                        for (int j = 0; j < 3; j++) for (int s = 0; s < 4; s++)
                        {
                            int a=first+j*4+s, b=first+j*4+(s+1)%4, c=a+4, d=b+4;
                            triangles.AddRange(new[] {a,c,b,b,c,d});
                        }
                    }
                }
                finally { foreach (var col in temporaryColliders) Object.DestroyImmediate(col); }
            }
            var mesh = new Mesh { name = "C_HangingFungalVines" }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Folder("Assets/05.Models/StageMap/BioluminescentForest");
            AssetDatabase.CreateAsset(mesh,"Assets/05.Models/StageMap/BioluminescentForest/C_HangingFungalVines.asset");
            var obj = new GameObject("HangingFungalVines"); obj.transform.SetParent(parent,false); obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var material = Clone(bark,"C_HangingVines"); material.SetColor("_EmissionColor",Hex("0A6C73") * 0.07f);
            EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material);
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void Spores(Transform parent)
        {
            var texture = new Texture2D(64,64,TextureFormat.RGBA32,false);
            for (int y=0;y<64;y++) for (int x=0;x<64;x++)
            {
                float distance=Vector2.Distance(new Vector2(x+0.5f,y+0.5f),new Vector2(32,32))/32;
                float pixelAlpha=Mathf.Pow(Mathf.Clamp01(1-distance),2);
                texture.SetPixel(x,y,new Color(1,1,1,pixelAlpha));
            }
            texture.Apply(); string path=Root+"/C_SporeSoft.png";
            File.WriteAllBytes(path,texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name="C_Spores" };
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path)); material.SetColor("_BaseColor",Hex("66D6E5")*1.6f);
            material.SetFloat("_Surface",1); material.SetFloat("_Blend",2); material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend",(float)BlendMode.One); material.SetFloat("_ZWrite",0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue=3000; AssetDatabase.CreateAsset(material,Root+"/C_Spores.mat");
            var obj=new GameObject("AmbientSpores"); obj.transform.SetParent(parent,false); obj.transform.position=new Vector3(0,3,0);
            var particles=obj.AddComponent<ParticleSystem>(); particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main; main.duration=30; main.loop=true; main.prewarm=true; main.startLifetime=20; main.startSpeed=0.06f; main.startSize=new ParticleSystem.MinMaxCurve(0.045f,0.12f); main.maxParticles=100; main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startColor=new ParticleSystem.MinMaxGradient(Hex("79D4C6"),Hex("78BCE4"));
            var emission=particles.emission; emission.rateOverTime=4;
            var shape=particles.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(82,7,82);
            var velocity=particles.velocityOverLifetime; velocity.enabled=true; velocity.y=0.08f;
            var noise=particles.noise; noise.enabled=true; noise.strength=0.15f; noise.frequency=0.12f; noise.scrollSpeed=0.08f;
            var alpha=particles.colorOverLifetime; alpha.enabled=true;
            var gradient=new Gradient(); gradient.SetKeys(new[] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[] {new GradientAlphaKey(0,0),new GradientAlphaKey(0.65f,0.15f),new GradientAlphaKey(0.65f,0.8f),new GradientAlphaKey(0,1)}); alpha.color=gradient;
            var renderer=particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
            particles.useAutoRandomSeed=false; particles.randomSeed=511; particles.Simulate(20,true,true); particles.Play();
        }

        public static string Review()
        {
            Capture("after");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Validate();
        }

        public static string DiagnoseContract()
        {
            var before=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Temporary+"/baseline.json"));
            var after=Newtonsoft.Json.Linq.JObject.Parse(Contract());
            var changed=new List<object>();
            foreach(var row in before["components"])
            {
                var current=after["components"].FirstOrDefault(c=>(int)c["id"]==(int)row["id"]);
                if(current==null||!Newtonsoft.Json.Linq.JToken.DeepEquals(row,current)) changed.Add(new {before=row,after=current});
            }
            return Newtonsoft.Json.JsonConvert.SerializeObject(new {components=changed,charactersMatch=Newtonsoft.Json.Linq.JToken.DeepEquals(before["characters"],after["characters"]),filesMatch=Newtonsoft.Json.Linq.JToken.DeepEquals(before["files"],after["files"])},Newtonsoft.Json.Formatting.Indented);
        }

        public static string Tune()
        {
            Guard();
            foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{Root}))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if(material.shader.name!="Team05/StageMap/StylizedRamp"||material.name.Contains("Bark")||material.name.Contains("Vines")) continue;
                bool ground=material.name.Contains("Ground"); bool foliage=material.name.Contains("Forest");
                material.SetColor("_ShadowColor",Color.white*(ground?0.52f:foliage?0.29f:0.36f));
                material.SetColor("_StyleTint",Hex(ground?"D2E4ED":foliage?"B8D4D9":"B2CCD8"));
                EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
            }
            ReplaceGiantShapes();
            foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{Root}))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if(material.shader.name!="Team05/StageMap/FungalGlow")continue;
                material.SetColor("_GlowColor",new Color(0.025f,1.15f,1.75f,1));material.SetFloat("_GlowStrength",0.9f);material.SetFloat("_SpeckleStrength",0.38f);
                EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
            }
            return Review();
        }

        private static void ReplaceGiantShapes()
        {
            const string models="Assets/05.Models/StageMap/BioluminescentForest";
            Folder(models);
            var parent=GameObject.Find("StageMap_SleepingWoods_C/"+GroupName).transform;
            var old=parent.Cast<Transform>().Where(t=>t.name.StartsWith("GiantFungus_")).ToArray();
            var anchors=old.Select(t=>new {name=t.name,center=BoundsOf(t.gameObject).center,size=BoundsOf(t.gameObject).size,rotation=t.eulerAngles.y}).ToArray();
            foreach(var transform in old)Object.DestroyImmediate(transform.gameObject);
            var vines=parent.Find("HangingFungalVines");if(vines!=null)Object.DestroyImmediate(vines.gameObject);
            var giants=new List<GameObject>();
            for(int variant=0;variant<2;variant++)
            {
                string path=models+"/C_BroadFungus_"+variant+".asset";
                if(AssetDatabase.LoadAssetAtPath<Mesh>(path)==null)AssetDatabase.CreateAsset(BroadFungus(variant),path);
            }
            for(int i=0;i<anchors.Length;i++)
            {
                var a=anchors[i];var obj=new GameObject(a.name);obj.transform.SetParent(parent,false);
                obj.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(models+"/C_BroadFungus_"+(i%2)+".asset");
                obj.AddComponent<MeshRenderer>();
                obj.transform.rotation=Quaternion.Euler(0,a.rotation,0);
                obj.transform.localScale=new Vector3(a.size.x,a.size.y,a.size.x);
                var b=BoundsOf(obj);obj.transform.position+=new Vector3(a.center.x-b.center.x,0,a.center.z-b.center.z);
                int tries=0;while(Outside(BoundsOf(obj))<1.8f&&tries++<60)obj.transform.position+=new Vector3(a.center.x,0,a.center.z).normalized;
                b=BoundsOf(obj);obj.transform.position+=Vector3.up*(Height(new Vector2(b.center.x,b.center.z))-b.min.y);
                Fungal(obj,false);giants.Add(obj);
            }
            var bark=AssetDatabase.LoadAssetAtPath<Material>(Root+"/C_DeepBark.mat");
            var meshPath=models+"/C_HangingFungalVines.asset";
            // Only this generated mesh is replaced; source pack meshes are never edited.
            AssetDatabase.DeleteAsset(meshPath);
            HangingVines(giants,parent,bark);
        }

        private static Mesh BroadFungus(int variant)
        {
            int sides=24;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            Vector3 capCenter=new Vector3(variant==0?0.055f:-0.04f,0,0.025f);
            Vector3[] stem={new Vector3(0,0,0),new Vector3(-0.035f,0.15f,0.02f),new Vector3(0.015f,0.43f,-0.02f),new Vector3(capCenter.x,0.79f,capCenter.z)};
            float[] radii={0.065f,0.04f,0.03f,0.065f};
            for(int j=0;j<stem.Length;j++)for(int s=0;s<sides;s++)
            {
                float angle=s*Mathf.PI*2/sides;
                vertices.Add(stem[j]+new Vector3(Mathf.Cos(angle)*radii[j],0,Mathf.Sin(angle)*radii[j]));
            }
            for(int j=0;j<stem.Length-1;j++)for(int s=0;s<sides;s++)
            {
                int a=j*sides+s,b=j*sides+(s+1)%sides,c=a+sides,d=b+sides;
                triangles.AddRange(new[]{a,c,b,b,c,d});
            }
            int start=vertices.Count;
            float[] capRadii={0,0.17f,0.36f,0.48f,0.50f,0.46f,0.29f,0.055f,0};
            float[] capHeights={0.97f,0.985f,0.95f,0.89f,0.85f,0.82f,0.79f,0.795f,0.81f};
            for(int j=0;j<capRadii.Length;j++)for(int s=0;s<sides;s++)
            {
                float angle=s*Mathf.PI*2/sides;
                float radius=capRadii[j]*(1+0.055f*Mathf.Sin(angle*3+variant)+0.025f*Mathf.Cos(angle*5+variant*2));
                float y=capHeights[j]+Mathf.Sin(angle*2+variant)*0.012f*(radius/0.5f);
                vertices.Add(capCenter+new Vector3(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius*(variant==0?0.91f:1.05f)));
            }
            for(int j=0;j<capRadii.Length-1;j++)for(int s=0;s<sides;s++)
            {
                int a=start+j*sides+s,b=start+j*sides+(s+1)%sides,c=a+sides,d=b+sides;
                triangles.AddRange(new[]{a,b,c,b,d,c});
            }
            var mesh=new Mesh{name="C_BroadFungus_"+variant};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }

        public static string Validate()
        {
            Guard();
            var before=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Temporary+"/baseline.json"));
            var after=Newtonsoft.Json.Linq.JObject.Parse(Contract());
            var failures=new List<string>();
            foreach(var row in before["components"])
            {
                var current=after["components"].FirstOrDefault(c=>(int)c["id"]==(int)row["id"]);
                if(current==null){failures.Add("Missing component "+row["id"]);continue;}
                string oldData=(string)row["data"],newData=(string)current["data"];
                if((int)row["id"]==RenderSettings.sun.transform.GetInstanceID())
                {
                    // Moon direction is the only intended existing Transform change.
                    var a=Newtonsoft.Json.Linq.JObject.Parse(oldData);var b=Newtonsoft.Json.Linq.JObject.Parse(newData);a.Remove("rotation");b.Remove("rotation");
                    if(!Newtonsoft.Json.Linq.JToken.DeepEquals(a,b))failures.Add("Unexpected sun transform change");
                }
                else if(oldData!=newData)failures.Add("Changed component "+row["id"]);
            }
            bool characterPass=Newtonsoft.Json.Linq.JToken.DeepEquals(before["characters"],after["characters"]);
            bool filePass=Newtonsoft.Json.Linq.JToken.DeepEquals(before["files"],after["files"]);
            var group=GameObject.Find("StageMap_SleepingWoods_C/"+GroupName);
            var meshes=group.GetComponentsInChildren<MeshRenderer>(true);
            var shaders=meshes.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader).Distinct().ToArray();
            var errors=shaders.SelectMany(ShaderUtil.GetShaderMessages).Where(m=>m.severity.ToString()=="Error").Select(m=>m.message).ToArray();
            var outside=group.transform.Cast<Transform>().Where(t=>t.name.StartsWith("Giant")||t.name.StartsWith("Ancient")||t.name.StartsWith("RootCanopy")||t.name.StartsWith("GlowShelf")).Select(t=>new {t.name,clearance=Outside(BoundsOf(t.gameObject))}).ToArray();
            var mist=GameObject.Find("StageMap_SleepingWoods_C/08_Atmosphere/BoundaryFogVolume").GetComponent<MeshRenderer>().sharedMaterial;
            var report=new {scene=ScenePath,existingGeometryCollidersCharacterMaterialsAndProtectedFilesUnchanged=failures.Count==0&&characterPass&&filePass,allowedExistingTransformChanges=new[]{"Directional Light.rotation"},componentFailures=failures,characterMaterialBindingsUnchanged=characterPass,protectedFilesUnchanged=filePass,newColliders=group.GetComponentsInChildren<Collider>(true).Length,largePropsOutsideBoundary=outside.All(p=>p.clearance>=1.79f),minimumLargePropClearance=outside.Min(p=>p.clearance),boundaryMistDensity=mist.GetFloat("_Density"),boundaryMistInnerStart=mist.GetFloat("_InnerStart"),newMeshRenderers=meshes.Length,addedShadowCastingLights=group.GetComponentsInChildren<Light>(true).Count(l=>l.shadows!=LightShadows.None),shaderErrors=errors,saved=!SceneManager.GetActiveScene().isDirty};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented); File.WriteAllText(Reports+"/validation.json",json);return json;
        }

        public static string CapturePlay()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play Mode only.");
            SaveFrame(Camera.main,Reports+"/play-start.png");
            return Reports+"/play-start.png";
        }

        private static string Contract()
        {
            var scene = SceneManager.GetActiveScene();
            var components = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c is Transform || c is Collider || c is MeshFilter)
                .Where(c => !PathOf(c.transform).Contains(GroupName))
                .OrderBy(c => c.GetInstanceID()).Select(c => new { id = c.GetInstanceID(), data = c is Transform t
                    ? Newtonsoft.Json.JsonConvert.SerializeObject(new { t.name, position = t.localPosition.ToString("R"), rotation = t.localRotation.ToString("R"), scale = t.localScale.ToString("R"), parent = t.parent == null ? 0 : t.parent.GetInstanceID(), t.gameObject.activeSelf })
                    : EditorJsonUtility.ToJson(c) }).ToArray();
            var characters = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
                .Where(r => PathOf(r.transform).Contains("09_MapPreview_Player") || r.transform.root.name == "Capsule")
                .Select(r => new { id = r.GetInstanceID(), materials = r.sharedMaterials.Select(AssetDatabase.GetAssetPath).ToArray() }).ToArray();
            var files = new SortedDictionary<string, string>();
            string[] folders = { "Assets/02.Scripts", "Assets/06.Materials/StageMap/RoR2Study", "Assets/06.Materials/StageMap/Styling", "Assets/06.Materials/StageMap/DarkFantasyAtmosphere", "Assets/06.Materials/StageMap/BoundaryRoots", "Assets/05.Models/StageMap/SleepingWoods", "Assets/11.DataTables/StageMap", "Assets/Settings" };
            using (var hash = SHA256.Create())
            {
                foreach (var folder in folders.Where(Directory.Exists))
                foreach (var path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                    files[path.Replace('\\', '/')] = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
            }
            return Newtonsoft.Json.JsonConvert.SerializeObject(new { components, characters, files });
        }

        private static string PathOf(Transform transform)
        {
            return transform.parent == null ? transform.name : PathOf(transform.parent) + "/" + transform.name;
        }

        public static string Capture(string prefix)
        {
            Guard();
            Directory.CreateDirectory(Reports);
            var camera = Camera.main;
            var p = camera.transform.position; var r = camera.transform.rotation;
            bool ortho = camera.orthographic; float fov = camera.fieldOfView, size = camera.orthographicSize;
            try
            {
                camera.orthographic = false; camera.fieldOfView = 60;
                camera.transform.SetPositionAndRotation(new Vector3(0.85f, 3.08f, -36.8f), Quaternion.Euler(10, 0, 0));
                SaveFrame(camera, Reports + "/" + prefix + "-start.png");
                camera.transform.position = new Vector3(-24, 3.5f, -15); camera.transform.LookAt(new Vector3(-37, 12, 26));
                SaveFrame(camera, Reports + "/" + prefix + "-forest.png");
                camera.transform.position = new Vector3(26, 4, 10); camera.transform.LookAt(new Vector3(33, 9, 35));
                SaveFrame(camera, Reports + "/" + prefix + "-east.png");
                camera.orthographic = true; camera.orthographicSize = 62;
                camera.transform.position = new Vector3(0, 102, -76); camera.transform.LookAt(new Vector3(0, 0, 4));
                SaveFrame(camera, Reports + "/" + prefix + "-overview.png");
            }
            finally { camera.transform.SetPositionAndRotation(p, r); camera.orthographic = ortho; camera.fieldOfView = fov; camera.orthographicSize = size; }
            return Reports + "/" + prefix + "-*.png";
        }

        private static Texture2D Frame(Camera camera, int width, int height)
        {
            var hdr = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var target = camera.targetTexture; var active = RenderTexture.active;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = hdr; camera.Render(); bool srgb = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(hdr, ldr); } finally { GL.sRGBWrite = srgb; }
                RenderTexture.active = ldr; image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                return image;
            }
            finally { camera.targetTexture = target; RenderTexture.active = active; RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr); }
        }

        private static void SaveFrame(Camera camera, string path)
        {
            var image = Frame(camera, 1600, 900);
            try { File.WriteAllBytes(path, image.EncodeToPNG()); } finally { Object.DestroyImmediate(image); }
        }
    }
}
