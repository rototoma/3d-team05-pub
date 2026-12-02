using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Team05.Vfx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.Vfx.Editor
{
    /// <summary>전용 에셋과 독립 데모 씬만 생성하며 열려 있는 팀 씬은 수정하지 않는다.</summary>
    public static partial class MonsterSpawnVfxBuilder
    {
        public const string Folder = "Assets/09.VisualEffects/Monster/Spawn";
        public const string PrefabPath = Folder + "/MonsterSpawn_Violet.prefab";
        public const string ScenePath = Folder + "/Preview/MonsterSpawn_Preview.unity";
        private const string Output = "Docs/VFX/MonsterSpawn";
        private const string ModelPath = "Assets/05.Models/Monster/RPGMonsterPartnersPBRPolyart/Prefabs/Character/BeholderPolyartDefault.prefab";

        [MenuItem("Tools/Team05/VFX/Build Monster Spawn")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
                throw new InvalidOperationException("Spawn prefab already exists. Edit the dedicated assets instead of overwriting them.");

            EnsureFolder(Folder + "/Materials");
            EnsureFolder(Folder + "/Preview");
            var particleShader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/Shaders/MonsterSpawnParticle.shader");
            if (particleShader == null || ShaderUtil.ShaderHasError(particleShader))
                throw new InvalidOperationException("Spawn shaders must import successfully first.");

            CreateDecalMaterials();
            Material smoke = SaveMaterial("Spawn_Smoke", particleShader);
            smoke.SetColor("_Tint", new Color(0.31f, 0.14f, 0.44f, 0.7f));
            smoke.SetFloat("_Smoke", 1f);
            Material sparks = SaveMaterial("Spawn_Motes", particleShader);
            sparks.SetColor("_Tint", new Color(1.5f, 0.4f, 2.8f, 1f));
            sparks.SetFloat("_Smoke", 0f);

            Scene active = SceneManager.GetActiveScene();
            bool dirty = active.isDirty;
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("MonsterSpawn_Violet");
                SceneManager.MoveGameObjectToScene(root, preview);
                var ring = CreateGroundProjection(root.transform);

                var mist = CreateParticles(root.transform, "AnticipationMist", smoke, 0f, 0.25f, 7, 0.55f, 0.08f, 0.95f, 0.8f, 101);
                var burst = CreateParticles(root.transform, "RevealSmoke", smoke, 0.5f, 0f, 12, 0.52f, 0.6f, 0.9f, 0.55f, 102);
                var motes = CreateParticles(root.transform, "RisingMotes", sparks, 0.16f, 0.35f, 10, 0.55f, 0.1f, 0.095f, 1f, 103);
                var burstMotes = CreateParticles(root.transform, "RevealMotes", sparks, 0.5f, 0f, 8, 0.50f, 0.25f, 0.075f, 0.8f, 104);

                var effect = root.AddComponent<MonsterSpawnVfx>();
                SetObject(effect, "_groundRing", ring);
                SetObject(effect, "_receiverMaskMaterial", AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Spawn_ReceiverMask.mat"));
                var serialized = new SerializedObject(effect);
                var array = serialized.FindProperty("_particles");
                ParticleSystem[] systems = { mist, burst, motes, burstMotes };
                array.arraySize = systems.Length;
                for (int i = 0; i < systems.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = systems[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            AssetDatabase.SaveAssetIfDirty(smoke);
            AssetDatabase.SaveAssetIfDirty(sparks);
            BuildPreview();
            if (SceneManager.GetActiveScene() != active || active.isDirty != dirty)
                throw new InvalidOperationException("Active scene state changed.");
            Debug.Log("Monster Spawn: dedicated prefab and preview scene created.");
        }

        private static ParticleSystem CreateParticles(Transform parent, string name, Material material, float delay,
            float spread, int count, float lifetime, float speed, float size, float radius, uint seed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * (name.Contains("Motes") ? 0.18f : 0.3f);
            go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.useAutoRandomSeed = false;
            particles.randomSeed = seed;
            var main = particles.main;
            main.duration = 1.1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startDelay = delay;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.8f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.stopAction = ParticleSystemStopAction.None;
            var emission = particles.emission;
            emission.rateOverTime = 0;
            if (spread > 0)
            {
                var bursts = new ParticleSystem.Burst[count];
                for (int i = 0; i < count; i++) bursts[i] = new ParticleSystem.Burst(spread * i / count, (short)1);
                emission.SetBursts(bursts);
            }
            else emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0.7f;
            shape.randomDirectionAmount = name.Contains("Smoke") ? 0.45f : 0.1f;
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            velocity.y = new ParticleSystem.MinMaxCurve(name.Contains("Motes") ? 0.7f : 0.22f, name.Contains("Motes") ? 1.3f : 0.55f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            var color = particles.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.85f, 0.12f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = name.Contains("Motes")
                ? new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.2f, 1), new Keyframe(1, 0))
                : new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.3f, 1), new Keyframe(1, 1.5f));
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.maxParticleSize = 0.4f;
            ConfigureRenderer(renderer);
            return particles;
        }

        private static void BuildPreview()
        {
            Scene active = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                // Keep the preview away from any currently loaded gameplay geometry.
                Vector3 origin = new Vector3(12000, 0, 12000);
                var stage = new GameObject("Monster Spawn Preview - Play to loop");
                stage.transform.position = origin;
                var effect = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
                effect.transform.SetParent(stage.transform, false);
                var effectComponent = effect.GetComponent<MonsterSpawnVfx>();
                var serialized = new SerializedObject(effectComponent);
                serialized.FindProperty("_destroyWhenFinished").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var visual = new GameObject("PreviewModel_VisualOnly");
                visual.transform.SetParent(stage.transform, false);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), scene);
                model.transform.SetParent(visual.transform, false);
                foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(behaviour);
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                float scale = 1.65f / Mathf.Max(0.1f, bounds.size.y);
                model.transform.localScale *= scale;
                model.transform.localPosition = new Vector3(-bounds.center.x + origin.x, -bounds.min.y, -bounds.center.z + origin.z) * scale;
                model.transform.localRotation = Quaternion.Euler(0, 160, 0);
                // Source materials remain read-only. Their URP compatibility is checked during rendering.
                var demo = stage.AddComponent<MonsterSpawnPreview>();
                SetObject(demo, "_effect", effectComponent);
                SetObject(demo, "_model", visual.transform);

                Material floorMat = SaveMaterial("Preview_Floor", Shader.Find("Universal Render Pipeline/Lit"));
                floorMat.SetColor("_BaseColor", new Color(0.12f, 0.14f, 0.17f));
                floorMat.SetFloat("_Smoothness", 0.12f);
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Preview Ground";
                floor.transform.position = origin + new Vector3(0, -0.12f, 0);
                floor.transform.localScale = new Vector3(16, 0.2f, 16);
                floor.GetComponent<Renderer>().sharedMaterial = floorMat;
                floor.GetComponent<Renderer>().renderingLayerMask |= 256u;
                Object.DestroyImmediate(floor.GetComponent<Collider>());
                for (int x = -3; x <= 3; x++)
                {
                    for (int z = -3; z <= 3; z++)
                    {
                        var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        tile.name = "Ground tile";
                        tile.transform.position = origin + new Vector3(x * 1.5f, -0.035f, z * 1.5f);
                        tile.transform.localScale = new Vector3(1.47f, 0.06f, 1.47f);
                        tile.GetComponent<Renderer>().sharedMaterial = floorMat;
                        tile.GetComponent<Renderer>().renderingLayerMask |= 256u;
                        Object.DestroyImmediate(tile.GetComponent<Collider>());
                    }
                }
                var cameraObject = new GameObject("Preview Camera", typeof(Camera));
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 2.9f;
                camera.transform.position = origin + new Vector3(5, 6.5f, -8);
                camera.transform.LookAt(origin + Vector3.up * 0.45f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.035f, 0.04f, 0.055f);
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 40;
                camera.allowHDR = true;
                var light = new GameObject("Preview Key Light", typeof(Light)).GetComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.color = new Color(0.76f, 0.8f, 1f);
                light.transform.rotation = Quaternion.Euler(48, -35, 0);
                light.shadows = LightShadows.Soft;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.23f, 0.22f, 0.3f);
                RenderSettings.fog = false;
                demo.SetEditorPreviewTime(0.64f);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssetIfDirty(floorMat);
            }
            finally
            {
                SceneManager.SetActiveScene(active);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem("Tools/Team05/VFX/Open Monster Spawn Preview")]
        public static void OpenPreview()
        {
            // Additive open preserves any unsaved gameplay scene.
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        public static string VerifyAndCapture()
        {
            Directory.CreateDirectory(Output);
            Scene active = SceneManager.GetActiveScene();
            bool dirty = active.isDirty;
            Scene scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            RenderTexture target = null;
            Texture2D image = null;
            RenderTexture previous = RenderTexture.active;
            Camera camera = null;
            try
            {
                var roots = scene.GetRootGameObjects();
                var demo = roots.SelectMany(r => r.GetComponentsInChildren<MonsterSpawnPreview>(true)).Single();
                camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single();
                camera.scene = scene;
                var effect = demo.GetComponentInChildren<MonsterSpawnVfx>(true);
                if (effect == null || effect.GetComponentsInChildren<ParticleSystem>().Length != 4)
                    throw new InvalidOperationException("Spawn prefab or particle systems missing.");
                if (effect.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidOperationException("VFX must not contain gameplay colliders.");
                var volume = effect.transform.Find("GroundProjection").GetComponent<MeshFilter>();
                if (volume == null || volume.sharedMesh.bounds.size.y < 0.9f)
                    throw new InvalidOperationException("Ground must use a projection volume, not a flat mesh.");
                foreach (var transform in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                {
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) != 0)
                        throw new InvalidOperationException("Missing scripts: " + transform.name);
                }
                foreach (var material in effect.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct())
                {
                    if (ShaderUtil.ShaderHasError(material.shader)) throw new InvalidOperationException("Shader errors: " + material.name);
                }

                target = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32);
                target.Create();
                image = new Texture2D(960, 720, TextureFormat.RGB24, false);
                camera.targetTexture = target;
                float[] times = { 0.28f, 0.62f, 0.88f };
                string[] names = { "01-anticipation.png", "02-materialize.png", "03-residue.png" };
                int[] purplePixels = new int[times.Length];
                for (int i = 0; i < times.Length; i++)
                {
                    demo.SetEditorPreviewTime(times[i]);
                    camera.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 960, 720), 0, 0);
                    image.Apply();
                    Color32[] pixels = image.GetPixels32();
                    purplePixels[i] = pixels.Count(p => p.b > p.g * 1.35f && p.r > p.g * 1.1f && p.b > 95);
                    if (pixels.Count(p => p.r > 220 && p.b > 220 && p.g < 35) > 200)
                        throw new InvalidOperationException("Pink error material visible.");
                    File.WriteAllBytes(Output + "/" + names[i], image.EncodeToPNG());
                }
                if (purplePixels[0] < 100 || purplePixels[1] < 100)
                    throw new InvalidOperationException("VFX is not visible in rendered preview: " + string.Join(",", purplePixels));
                camera.targetTexture = null;

                string lifecycle = VerifyLifecycle(effect);
                string report = "PASS: Unity prefab loads; four bounded particle systems; no missing scripts or colliders; shaders compile; three frames rendered.\n" +
                    "Purple pixels by phase: " + string.Join(", ", purplePixels) + "\n" + lifecycle + "\n" +
                    "Active gameplay scene preserved.\nPrefab: " + PrefabPath + "\nPreview: " + ScenePath + "\n";
                File.WriteAllText(Output + "/verification.txt", report);
                return report;
            }
            finally
            {
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = previous;
                if (target != null) { target.Release(); Object.DestroyImmediate(target); }
                if (image != null) Object.DestroyImmediate(image);
                EditorSceneManager.ClosePreviewScene(scene);
                if (SceneManager.GetActiveScene() != active || active.isDirty != dirty)
                    throw new InvalidOperationException("Verification changed active gameplay scene.");
            }
        }

        public static string CaptureAnimation()
        {
            string frames = "Temp/MonsterSpawn/Frames";
            Directory.CreateDirectory(frames);
            Scene active = SceneManager.GetActiveScene();
            bool dirty = active.isDirty;
            Scene scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            RenderTexture target = null;
            Texture2D image = null;
            RenderTexture previous = RenderTexture.active;
            Camera camera = null;
            try
            {
                var roots = scene.GetRootGameObjects();
                var demo = roots.SelectMany(r => r.GetComponentsInChildren<MonsterSpawnPreview>(true)).Single();
                camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single();
                camera.scene = scene;
                target = new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32);
                target.Create();
                image = new Texture2D(640, 480, TextureFormat.RGB24, false);
                camera.targetTexture = target;
                for (int frame = 0; frame < 44; frame++)
                {
                    demo.SetEditorPreviewTime(frame / 20f);
                    camera.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 640, 480), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(frames + "/" + frame.ToString("D3") + ".png", image.EncodeToPNG());
                }
                return "44 rendered Unity frames: " + frames;
            }
            finally
            {
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = previous;
                if (target != null) { target.Release(); Object.DestroyImmediate(target); }
                if (image != null) Object.DestroyImmediate(image);
                EditorSceneManager.ClosePreviewScene(scene);
                if (SceneManager.GetActiveScene() != active || active.isDirty != dirty)
                    throw new InvalidOperationException("Capture changed active gameplay scene.");
            }
        }

        private static string VerifyLifecycle(MonsterSpawnVfx effect)
        {
            // Drive the real controller without entering global Play Mode or enabling monster AI.
            MethodInfo advance = typeof(MonsterSpawnVfx).GetMethod("Advance", BindingFlags.NonPublic | BindingFlags.Instance);
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("_destroyWhenFinished").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            int reveals = 0;
            int completions = 0;
            effect.Revealed.AddListener(() => reveals++);
            effect.Completed.AddListener(() => completions++);
            effect.Play();
            advance.Invoke(effect, new object[] { 0.49f });
            if (reveals != 0) throw new InvalidOperationException("Revealed before warning finished.");
            advance.Invoke(effect, new object[] { 0.02f });
            advance.Invoke(effect, new object[] { 0.02f });
            if (reveals != 1) throw new InvalidOperationException("Reveal event must fire exactly once.");
            advance.Invoke(effect, new object[] { 0.7f });
            if (completions != 1 || effect.gameObject.activeSelf) throw new InvalidOperationException("Cleanup did not disable the effect.");
            effect.gameObject.SetActive(true);
            effect.Play();
            advance.Invoke(effect, new object[] { 0.51f });
            if (reveals != 2) throw new InvalidOperationException("Pool replay did not reset reveal event.");
            effect.SetEditorPreviewTime(0.62f);
            effect.gameObject.SetActive(false);
            typeof(MonsterSpawnVfx).GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(effect, null);
            foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (particles.particleCount != 0) throw new InvalidOperationException("Cancellation retained particles.");
            }
            return "PASS: reveal waits 0.5s and fires once; completion disables; replay resets; cancellation clears particles.";
        }

        private static Material SaveMaterial(string name, Shader shader)
        {
            var material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, Folder + "/Materials/" + name + ".mat");
            return material;
        }

        private static void ConfigureRenderer(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        private static void SetObject(Object target, string name, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
