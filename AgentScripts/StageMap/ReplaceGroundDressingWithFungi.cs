using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    // External Edit Mode helper. Never runs at import or in the player build.
    public static class ReplaceGroundDressingWithFungi
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string DressingPath = "StageMap_SleepingWoods_C/04_Rocks_and_Ground_Dressing";
        private const string GroupName = "GroundFungi_Replacements";
        private const string Output = "Assets/06.Materials/StageMap/GroundFungi";
        private const string Reports = "Docs/StageMap/Builds/GroundFungi";
        private const string Temporary = "Temp/StageMap/GroundFungi";
        private const string ShaderName = "Team05/StageMap/GroundFungusGlow";
        private const string Forest = "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/Prefabs/Env/Mushroom/";
        private static readonly string[] Sources =
        {
            Forest + "EA01_Env_Mushroom_01_PRE.prefab",
            Forest + "EA01_Env_Mushroom_03_PRE.prefab",
            Forest + "EA01_Env_Mushroom_06_PRE.prefab",
            Forest + "EA01_Env_Mushroom_09_PRE.prefab",
            Forest + "EA01_Env_Mushroom_10_PRE.prefab",
            "Assets/EmaceArt/Swamp_Nature/Prefabs/Fungus/EA_Swamp_Fungus_02a_PRE.prefab",
            "Assets/EmaceArt/Swamp_Nature/Prefabs/Fungus/EA_Swamp_Fungus_03a_PRE.prefab"
        };
        private static readonly string[] Tones = { "Cyan", "IceBlue", "Mint" };

        private static Transform Dressing => GameObject.Find(DressingPath).transform;
        private static Transform Group => Dressing.Find(GroupName);
        private static bool IsSmall(Transform t) => t.parent == Dressing && (t.name.StartsWith("Understory_") || t.name.StartsWith("SmallRock_"));
        private static Transform[] SmallObjects() => Dressing.Cast<Transform>().Where(IsSmall).OrderBy(t => int.Parse(t.name.Substring(t.name.LastIndexOf('_') + 1))).ToArray();
        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath)
            {
                throw new InvalidOperationException("Open C in Edit Mode.");
            }
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) throw new IOException("No mesh: " + go.name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static bool InReplacement(Transform t)
        {
            for (var node = t; node != null; node = node.parent)
            {
                if (IsSmall(node) || (node.parent == Dressing && node.name == GroupName)) return true;
            }
            return false;
        }

        private static JObject Contract()
        {
            var rows = new JObject();
            foreach (var c in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)))
            {
                if (c == null || InReplacement(c.transform) || c is ParticleSystem || c is ParticleSystemRenderer) continue;
                string data = c is Transform t ? JsonConvert.SerializeObject(new
                {
                    t.name, parent = t.parent == null ? 0 : t.parent.GetInstanceID(),
                    position = t.localPosition.ToString("R"), rotation = t.localRotation.ToString("R"), scale = t.localScale.ToString("R"), t.gameObject.activeSelf
                }) : EditorJsonUtility.ToJson(c);
                rows[c.GetInstanceID().ToString()] = data;
            }
            rows["environment"] = JsonConvert.SerializeObject(new
            {
                sky = AssetDatabase.GetAssetPath(RenderSettings.skybox), RenderSettings.fog, RenderSettings.fogMode,
                color = RenderSettings.fogColor.ToString("R"), RenderSettings.fogStartDistance, RenderSettings.fogEndDistance,
                skyAmbient = RenderSettings.ambientSkyColor.ToString("R"), equator = RenderSettings.ambientEquatorColor.ToString("R"),
                ground = RenderSettings.ambientGroundColor.ToString("R"), RenderSettings.ambientIntensity, RenderSettings.reflectionIntensity
            });
            return rows;
        }

        private static Dictionary<string, string> ProtectedFiles()
        {
            var files = new HashSet<string>(AssetDatabase.GetDependencies(Sources, true).Where(File.Exists));
            foreach (string root in new[] { "Assets/02.Scripts", "Assets/06.Materials/StageMap", "ProjectSettings", "Packages" })
            {
                foreach (string path in Directory.GetFiles(root, "*", SearchOption.AllDirectories)) files.Add(path.Replace('\\', '/'));
            }
            foreach (var path in Directory.GetFiles("Assets/01.Scenes", "*.unity", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).Where(p => p != ScenePath)) files.Add(path);
            foreach (var path in Directory.GetFiles("Assets", "*.asset", SearchOption.AllDirectories).Where(p => p.IndexOf("NavMesh", StringComparison.OrdinalIgnoreCase) >= 0)) files.Add(path.Replace('\\', '/'));
            using (var hash = SHA256.Create()) return files.ToDictionary(p => p, p => BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p))));
        }

        public static string Prepare()
        {
            Guard();
            if (Group != null || File.Exists(Temporary + "/baseline.json")) throw new IOException("Already prepared/applied; do not duplicate.");
            var targets = SmallObjects();
            if (targets.Length != 100 || targets.Any(t => t.GetComponentsInChildren<Collider>(true).Length > 0)) throw new IOException("Unexpected dressing selection; inspect first.");
            foreach (var source in Sources)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(source) == null) throw new IOException("Missing prefab: " + source);
            }
            Directory.CreateDirectory(Reports);
            Directory.CreateDirectory(Temporary);
            string backup = Temporary + "/C-before-ground-fungi-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), backup, true)) throw new IOException("Backup failed.");
            File.WriteAllText(Temporary + "/baseline.json", Contract().ToString());
            File.WriteAllText(Temporary + "/files.json", JsonConvert.SerializeObject(ProtectedFiles()));
            File.WriteAllText(Reports + "/replaced-objects.json", JsonConvert.SerializeObject(targets.Select(t => new
            {
                t.name, position = t.position.ToString("R"), size = BoundsOf(t.gameObject).size.ToString("R")
            }), Formatting.Indented));
            Capture("before");
            return JsonConvert.SerializeObject(new { targets = targets.Length, shrubs = targets.Count(t => t.name.StartsWith("Understory_")), stones = targets.Count(t => t.name.StartsWith("SmallRock_")), backup });
        }

        public static string Apply()
        {
            Guard();
            if (Group != null || AssetDatabase.IsValidFolder(Output) || !File.Exists(Temporary + "/baseline.json")) throw new IOException("Prepare first, or changes already applied.");
            var targets = SmallObjects();
            if (targets.Length != 100) throw new IOException("Selection changed after Prepare.");
            if (!JToken.DeepEquals(Contract(), JObject.Parse(File.ReadAllText(Temporary + "/baseline.json")))) throw new IOException("Other scene objects changed after Prepare; inspect first.");
            AssetDatabase.CreateFolder("Assets/06.Materials/StageMap", "GroundFungi");
            string shader = File.ReadAllText("Assets/06.Materials/StageMap/BioluminescentForest/FungalGlow.shader");
            shader = shader.Replace("Team05/StageMap/FungalGlow", ShaderName)
                .Replace("        _SpeckleStrength(\"Cap Speckles\"", "        _CapGlow(\"Cap Surface Glow\", Range(0,1)) = 0.15\n        _SpeckleStrength(\"Cap Speckles\"")
                .Replace("half _GlowStrength, _SpeckleStrength;", "half _GlowStrength, _SpeckleStrength, _CapGlow;")
                .Replace("half glow = cap * (down", "half glow = cap * (_CapGlow + down");
            if (!shader.Contains("cap * (_CapGlow + down")) throw new IOException("Unexpected source shader.");
            File.WriteAllText(Output + "/GroundFungusGlow.shader", shader);
            AssetDatabase.ImportAsset(Output + "/GroundFungusGlow.shader", ImportAssetOptions.ForceSynchronousImport);
            var glowShader = Shader.Find(ShaderName);
            if (glowShader == null || ShaderUtil.ShaderHasError(glowShader)) throw new IOException("New shader has an error.");
            var rows = new List<object>();
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Replace small dressing with luminous fungi");
            try
            {
                var group = new GameObject(GroupName);
                group.transform.SetParent(Dressing, false);
                Undo.RegisterCreatedObjectUndo(group, "Ground fungi group");
                for (int i = 0; i < targets.Length; i++)
                {
                    var source = targets[i];
                    var old = BoundsOf(source.gameObject);
                    int variant = i % Sources.Length;
                    // Mostly cyan, with small groups of ice-blue and mint; no global color grading.
                    int tone = i % 10 < 6 ? 0 : i % 10 < 8 ? 1 : 2;
                    var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Sources[variant]), SceneManager.GetActiveScene());
                    PrefabUtility.UnpackPrefabInstance(obj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    obj.name = "GlowFungus_" + (i + 1).ToString("000") + "_V" + (variant + 1) + "_" + Tones[tone];
                    obj.transform.SetParent(group.transform, false);
                    Undo.RegisterCreatedObjectUndo(obj, "Luminous mushroom");
                    obj.transform.rotation = Quaternion.Euler(0, (i * 137.508f + 29) % 360, 0) * obj.transform.rotation;
                    var bounds = BoundsOf(obj);
                    float width = Mathf.Clamp(Mathf.Max(old.size.x, old.size.z), 0.5f, 1.5f);
                    float height = Mathf.Clamp(old.size.y, 0.5f, 1.15f);
                    float scale = Mathf.Min(width / Mathf.Max(bounds.size.x, bounds.size.z), height / bounds.size.y);
                    obj.transform.localScale *= scale;
                    bounds = BoundsOf(obj);
                    // Keep the old dressing anchor exactly; raycast only the continuous terrain, never props.
                    float y = GroundHeight(source.position.x, source.position.z);
                    obj.transform.position += new Vector3(source.position.x - bounds.center.x, y - 0.025f - bounds.min.y, source.position.z - bounds.center.z);
                    foreach (var c in obj.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    foreach (var b in obj.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(b);
                    foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                        var up = renderer.transform.InverseTransformDirection(Vector3.up).normalized;
                        var heights = mesh.vertices.Select(v => Vector3.Dot(v, up)).ToArray();
                        string path = Output + "/C_" + mesh.name + "_" + Tones[tone] + ".mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (material == null)
                        {
                            material = new Material(glowShader) { name = "C_" + mesh.name + "_" + Tones[tone], enableInstancing = true };
                            material.SetVector("_LocalUp", new Vector4(up.x, up.y, up.z, 0));
                            material.SetVector("_HeightData", new Vector4(heights.Min(), heights.Max() - heights.Min(), variant >= 5 ? 0.05f : 0.35f, 0));
                            material.SetColor("_CapColor", Hex(new[] { "163E46", "173B52", "294A43" }[tone]));
                            material.SetColor("_StemColor", Hex("244947"));
                            material.SetColor("_GlowColor", Hex(new[] { "36DAEC", "70BDF3", "8AE3BA" }[tone]) * new[] { 1.8f, 1.9f, 1.65f }[tone]);
                            material.SetFloat("_GlowStrength", 0.65f);
                            material.SetFloat("_SpeckleStrength", 0.3f);
                            material.SetFloat("_CapGlow", variant >= 5 ? 0.13f : 0.18f);
                            AssetDatabase.CreateAsset(material, path);
                        }
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(m => material).ToArray();
                    }
                    var final = BoundsOf(obj);
                    rows.Add(new { original = source.name, replacement = obj.name, prefab = Sources[variant], tone = Tones[tone], originalWidth = Mathf.Max(old.size.x, old.size.z), originalHeight = old.size.y, width = Mathf.Max(final.size.x, final.size.z), height = final.size.y, anchor = source.position.ToString("R"), center = final.center.ToString("R"), groundedAt = y, bottom = final.min.y });
                }
                foreach (var source in targets) Undo.DestroyObjectImmediate(source.gameObject);
                File.WriteAllText(Reports + "/application.json", JsonConvert.SerializeObject(rows, Formatting.Indented));
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene())) throw new IOException("Scene save failed.");
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                throw;
            }
            finally { Undo.CollapseUndoOperations(undo); }
            Capture("after");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Validate();
        }

        private static float GroundHeight(float x, float z)
        {
            var ground = GameObject.Find("StageMap_SleepingWoods_C/01_Terrain_and_Ramps").GetComponentsInChildren<MeshCollider>().First(c => c.name.Contains("ContinuousGround"));
            if (!ground.Raycast(new Ray(new Vector3(x, 100, z), Vector3.down), out var hit, 200)) throw new IOException("No terrain below fungi.");
            return hit.point.y;
        }

        public static string Validate()
        {
            Guard();
            var before = JObject.Parse(File.ReadAllText(Temporary + "/baseline.json"));
            var after = Contract();
            var changed = before.Properties().Where(p => !JToken.DeepEquals(p.Value, after[p.Name])).Select(p => p.Name).ToArray();
            var hashes = JObject.Parse(File.ReadAllText(Temporary + "/files.json"));
            var changedFiles = new List<string>();
            using (var hash = SHA256.Create())
            {
                foreach (var f in hashes.Properties())
                {
                    if (!File.Exists(f.Name) || BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(f.Name))) != (string)f.Value) changedFiles.Add(f.Name);
                }
            }
            var instances = Group == null ? new Transform[0] : Group.Cast<Transform>().ToArray();
            var mappings = JArray.Parse(File.ReadAllText(Reports + "/application.json"));
            int newColliders = Group == null ? -1 : Group.GetComponentsInChildren<Collider>(true).Length;
            int newLights = Group == null ? -1 : Group.GetComponentsInChildren<Light>(true).Length;
            bool shaders = !ShaderUtil.ShaderHasError(Shader.Find(ShaderName));
            bool anchors = instances.Length == 100 && mappings.All(row =>
            {
                var obj = Group.Find((string)row["replacement"]);
                var b = BoundsOf(obj.gameObject);
                var anchor = ParseVector((string)row["anchor"]);
                return Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(anchor.x, anchor.z)) < 0.002f
                    && Mathf.Abs(b.min.y - GroundHeight(anchor.x, anchor.z) + 0.025f) < 0.002f
                    && b.size.y <= Mathf.Clamp((float)row["originalHeight"], 0.5f, 1.15f) + 0.002f
                    && Mathf.Max(b.size.x, b.size.z) <= Mathf.Clamp((float)row["originalWidth"], 0.5f, 1.5f) + 0.002f;
            });
            var result = new
            {
                scene = ScenePath, oldDressingRemaining = SmallObjects().Length, replacements = instances.Length, shapeVariants = Sources.Length,
                tones = instances.GroupBy(t => t.name.Split('_').Last()).ToDictionary(g => g.Key, g => g.Count()),
                newColliders, newLights, sameAnchorsAndSizeEnvelope = anchors,
                changedOtherComponents = changed, addedOtherComponents = after.Properties().Where(p => before[p.Name] == null).Select(p => p.Name).ToArray(),
                protectedFiles = hashes.Count, changedProtectedFiles = changedFiles, shaderCompiles = shaders,
                sceneSaved = !SceneManager.GetActiveScene().isDirty,
                passed = SmallObjects().Length == 0 && instances.Length == 100 && anchors && newColliders == 0 && newLights == 0 && changed.Length == 0 && changedFiles.Count == 0 && shaders
            };
            string json = JsonConvert.SerializeObject(result, Formatting.Indented);
            File.WriteAllText(Reports + "/validation.json", json);
            return json;
        }

        public static string ReduceDensity()
        {
            Guard();
            if (Group == null || Group.childCount != 100) throw new IOException("Expected the original 100 replacements; inspect before running again.");
            var before = Contract();
            var originals = Group.Cast<Transform>().OrderBy(t => t.name).ToArray();
            string backup = Temporary + "/C-before-thinning-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), backup, true)) throw new IOException("Backup failed.");
            var files = ProtectedFiles();
            var centers = originals.ToDictionary(t => t, t =>
            {
                var b = BoundsOf(t.gameObject);
                return new Vector2(b.center.x, b.center.z);
            });
            // Farthest-point selection keeps the whole existing distribution instead of deleting one half of the map.
            var kept = new List<Transform> { originals.OrderBy(t => centers[t].sqrMagnitude).First() };
            while (kept.Count < 50)
            {
                kept.Add(originals.Where(t => !kept.Contains(t)).OrderByDescending(t => kept.Min(k => (centers[t] - centers[k]).sqrMagnitude)).ThenBy(t => t.name).First());
            }
            int[] forms = { 2, 5, 6 }; // pointed cap, broad curved cap, layered fungus
            var templates = forms.ToDictionary(v => v, v => originals.First(t => t.name.Contains("_V" + v + "_")));
            var mapping = new List<object>();
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Reduce luminous ground fungi to 50 and three forms");
            try
            {
                for (int i = 0; i < kept.Count; i++)
                {
                    var anchor = kept[i];
                    var oldBounds = BoundsOf(anchor.gameObject);
                    int form = forms[i % forms.Length];
                    string tone = anchor.name.Split('_').Last();
                    var template = templates[form];
                    var obj = Object.Instantiate(template.gameObject, Group);
                    obj.name = anchor.name.Split('_')[0] + "_" + anchor.name.Split('_')[1] + "_V" + form + "_" + tone;
                    Undo.RegisterCreatedObjectUndo(obj, "Retained luminous mushroom");
                    obj.transform.rotation = Quaternion.Euler(0, anchor.eulerAngles.y - template.eulerAngles.y, 0) * obj.transform.rotation;
                    var b = BoundsOf(obj);
                    obj.transform.localScale *= Mathf.Min(Mathf.Max(oldBounds.size.x, oldBounds.size.z) / Mathf.Max(b.size.x, b.size.z), oldBounds.size.y / b.size.y);
                    b = BoundsOf(obj);
                    obj.transform.position += new Vector3(oldBounds.center.x - b.center.x, GroundHeight(oldBounds.center.x, oldBounds.center.z) - 0.025f - b.min.y, oldBounds.center.z - b.center.z);
                    foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                        var material = AssetDatabase.LoadAssetAtPath<Material>(Output + "/C_" + mesh.name + "_" + tone + ".mat");
                        if (material == null) throw new IOException("Expected existing fungus material: " + mesh.name + " / " + tone);
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(m => material).ToArray();
                    }
                    var finalBounds = BoundsOf(obj);
                    if (Vector2.Distance(new Vector2(finalBounds.center.x, finalBounds.center.z), centers[anchor]) > 0.002f
                        || finalBounds.size.y > oldBounds.size.y + 0.002f
                        || Mathf.Max(finalBounds.size.x, finalBounds.size.z) > Mathf.Max(oldBounds.size.x, oldBounds.size.z) + 0.002f)
                    {
                        throw new IOException("Replacement exceeds its retained anchor size.");
                    }
                    mapping.Add(new { original = anchor.name, replacement = obj.name, prefab = Sources[form - 1], position = finalBounds.center.ToString("R"), size = finalBounds.size.ToString("R") });
                }
                foreach (var old in originals) Undo.DestroyObjectImmediate(old.gameObject);
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene())) throw new IOException("Scene save failed.");
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                throw;
            }
            finally { Undo.CollapseUndoOperations(undo); }
            Capture("reduced");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            var after = Contract();
            var changed = before.Properties().Where(p => !JToken.DeepEquals(p.Value, after[p.Name])).Select(p => p.Name).ToArray();
            var added = after.Properties().Where(p => before[p.Name] == null).Select(p => p.Name).ToArray();
            string[] changedFiles;
            using (var hash = SHA256.Create()) changedFiles = files.Where(p => !File.Exists(p.Key) || BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p.Key))) != p.Value).Select(p => p.Key).ToArray();
            var current = Group.Cast<Transform>().ToArray();
            var result = new
            {
                scene = ScenePath, backup, beforeCount = originals.Length, afterCount = current.Length,
                forms = current.GroupBy(t => t.name.Split('_')[2]).ToDictionary(g => g.Key, g => g.Count()),
                removedAnchors = originals.Length - kept.Count, originalAnchorAndSizeChecksPassed = true,
                changedOtherComponents = changed, addedOtherComponents = added, changedProtectedFiles = changedFiles,
                colliders = Group.GetComponentsInChildren<Collider>(true).Length, lights = Group.GetComponentsInChildren<Light>(true).Length,
                sceneSaved = !SceneManager.GetActiveScene().isDirty,
                passed = current.Length == 50 && current.Select(t => t.name.Split('_')[2]).Distinct().Count() == 3 && changed.Length == 0 && added.Length == 0 && changedFiles.Length == 0
            };
            File.WriteAllText(Reports + "/reduced-application.json", JsonConvert.SerializeObject(mapping, Formatting.Indented));
            string json = JsonConvert.SerializeObject(result, Formatting.Indented);
            File.WriteAllText(Reports + "/reduced-validation.json", json);
            return json;
        }

        private static Vector3 ParseVector(string value)
        {
            var values = value.Trim('(', ')').Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(values[0], values[1], values[2]);
        }

        public static string Capture(string prefix)
        {
            Guard();
            var go = new GameObject("__GroundFungiPreviewCamera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            EditorUtility.CopySerialized(Camera.main.GetUniversalAdditionalCameraData(), go.AddComponent<UniversalAdditionalCameraData>());
            try
            {
                cam.orthographic = false; cam.fieldOfView = 60;
                cam.transform.SetPositionAndRotation(new Vector3(0.85f, 3.08f, -36.8f), Quaternion.Euler(10, 0, 0));
                SaveFrame(cam, Reports + "/" + prefix + "-start.png");
                cam.transform.position = new Vector3(-10, 3, -21); cam.transform.LookAt(new Vector3(-6, 0.6f, -12));
                SaveFrame(cam, Reports + "/" + prefix + "-detail.png");
                cam.transform.position = new Vector3(31, 2.4f, -41); cam.transform.LookAt(new Vector3(34, 0.65f, -34));
                SaveFrame(cam, Reports + "/" + prefix + "-east.png");
                cam.orthographic = true; cam.orthographicSize = 53;
                cam.transform.position = new Vector3(0, 102, -76); cam.transform.LookAt(new Vector3(0, 0, 4));
                SaveFrame(cam, Reports + "/" + prefix + "-overview.png");
            }
            finally { Object.DestroyImmediate(go); }
            return Reports + "/" + prefix + "-*.png";
        }

        private static void SaveFrame(Camera camera, string path)
        {
            var hdr = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(1600, 900, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var target = camera.targetTexture; var active = RenderTexture.active;
            var picture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = hdr; camera.Render(); bool srgb = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(hdr, ldr); } finally { GL.sRGBWrite = srgb; }
                RenderTexture.active = ldr; picture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); picture.Apply();
                File.WriteAllBytes(path, picture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = target; RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr); Object.DestroyImmediate(picture);
            }
        }

        public static string CapturePlay()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            SaveFrame(Camera.main, Reports + "/play.png");
            return Reports + "/play.png";
        }
    }
}
