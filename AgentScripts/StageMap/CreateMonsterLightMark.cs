using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    // Run through Unity Pipeline run_script; no runtime component or domain reload required.
    public static class CreateMonsterLightMark
    {
        private const string Folder = "Assets/03.Prefabs/Stage/LightMark";
        private const string PrefabPath = "Assets/03.Prefabs/Stage/MonsterLightMark.prefab";
        private const string Output = "Docs/StageMap/Builds/MonsterLightMark";

        public static string Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            if (File.Exists(PrefabPath)) return UpdateExisting();
            var active = SceneManager.GetActiveScene();
            bool dirty = active.isDirty;
            AssetDatabase.ImportAsset(Folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/MonsterLightMark.shader");
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Light mark shader failed to import.");

            var material = new Material(shader) { name = "MonsterLightMark_Gold" };
            AssetDatabase.CreateAsset(material, Folder + "/MonsterLightMark_Gold.mat");
            var mesh = new Mesh { name = "MonsterLightMark_Billboard" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateNormals();
            // Covers the material's maximum size and camera offset in any view direction.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10);
            AssetDatabase.CreateAsset(mesh, Folder + "/MonsterLightMark_Billboard.asset");

            var preview = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("MonsterLightMark");
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.allowOcclusionWhenDynamic = false;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (prefab == null) throw new InvalidOperationException("Prefab save failed.");
                AssetDatabase.SetLabels(prefab, new[] { "Stage", "VFX", "Monster", "LightMark" });
                AssetDatabase.SaveAssetIfDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
            if (SceneManager.GetActiveScene() != active || active.isDirty != dirty) throw new InvalidOperationException("Active scene changed.");
            return Verify();
        }

        public static string UpdateExisting()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            AssetDatabase.ImportAsset(Folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/MonsterLightMark_Gold.mat");
            material.SetFloat("_Size", 0.75f);
            material.SetFloat("_Intensity", 1.1f);
            material.SetFloat("_GlowStrength", 0.65f);
            material.SetFloat("_Stack", 1);
            material.SetFloat("_MaxStacks", 6);
            material.SetFloat("_StackGrowth", 0.18f);
            material.SetFloat("_PulseAmount", 0.025f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (root.GetComponent<Team05.StageMap.MonsterLightMarkView>() == null) root.AddComponent<Team05.StageMap.MonsterLightMarkView>();
                root.GetComponent<MeshRenderer>().enabled = true;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return Verify();
        }

        public static string Verify()
        {
            AssetDatabase.ImportAsset(Folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
            var active = SceneManager.GetActiveScene();
            bool dirty = active.isDirty;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Missing prefab.");
            if (prefab.GetComponentsInChildren<Team05.StageMap.MonsterLightMarkView>(true).Length != 1) throw new InvalidOperationException("Missing stack view.");
            if (prefab.transform.localPosition != Vector3.zero || prefab.transform.localRotation != Quaternion.identity || prefab.transform.localScale != Vector3.one) throw new InvalidOperationException("Root is not an identity pivot.");
            if (prefab.GetComponentsInChildren<Collider>(true).Length != 0) throw new InvalidOperationException("Unexpected collider.");
            string[] dependencies = AssetDatabase.GetDependencies(PrefabPath);
            if (dependencies.Any(p => !p.StartsWith("Assets/03.Prefabs/Stage/") && p != "Assets/02.Scripts/Stage/Visuals/MonsterLightMarkView.cs")) throw new InvalidOperationException("Unexpected external asset dependency.");

            Directory.CreateDirectory(Output);
            var preview = EditorSceneManager.NewPreviewScene();
            GameObject root = null;
            Material material = null;
            Material backdropMaterial = null;
            RenderTexture rt = null;
            Texture2D image = null;
            Camera camera = null;
            var previousRenderTarget = RenderTexture.active;
            try
            {
                root = Object.Instantiate(prefab);
                SceneManager.MoveGameObjectToScene(root, preview);
                var renderer = root.GetComponent<MeshRenderer>();
                material = new Material(renderer.sharedMaterial);
                renderer.sharedMaterial = material;
                material.SetFloat("_AnimationSpeed", 0);
                material.SetFloat("_Phase", 0);
                var view = root.GetComponent<Team05.StageMap.MonsterLightMarkView>();
                view.SetStack(1, 6);

                var cameraObject = new GameObject("LightMarkPreviewCamera");
                SceneManager.MoveGameObjectToScene(cameraObject, preview);
                camera = cameraObject.AddComponent<Camera>();
                camera.scene = preview;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.025f, 0.037f, 0.065f);
                camera.orthographic = true;
                camera.orthographicSize = 0.48f;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = 20;
                camera.transform.position = new Vector3(0, 0, -3);
                camera.transform.LookAt(Vector3.zero);
                camera.allowHDR = false;
                rt = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                rt.Create();
                camera.targetTexture = rt;
                image = new Texture2D(640, 640, TextureFormat.RGB24, false);

                Capture(camera, rt, image, "01-sigil.png");
                int visible = CountBright(image);
                if (visible < 500) throw new InvalidOperationException("Mark did not render.");

                double previousEnergy = 0;
                int previousArea = 0;
                var comparison = new Texture2D(640 * 4, 640, TextureFormat.RGB24, false);
                int[] stacks = { 0, 1, 3, 6 };
                var progression = new System.Collections.Generic.List<string>();
                for (int s = 0; s < stacks.Length; s++)
                {
                    view.SetStack(stacks[s], 6);
                    Capture(camera, rt, image, "stack-" + stacks[s] + ".png");
                    var pixels = image.GetPixels32();
                    double energy = pixels.Sum(p => (double)p.r + p.g + p.b);
                    int area = CountBright(image);
                    if (s > 0 && (energy <= previousEnergy || area <= previousArea)) throw new InvalidOperationException("Stack brightness/area did not increase.");
                    if (s == 0 && area != 0) throw new InvalidOperationException("Stack zero not hidden.");
                    progression.Add("Stack " + stacks[s] + ": energy=" + energy + ", bright pixels=" + area);
                    comparison.SetPixels(s * 640, 0, 640, 640, image.GetPixels());
                    previousEnergy = energy;
                    previousArea = area;
                }
                comparison.Apply();
                File.WriteAllBytes(Output + "/stack-comparison.png", comparison.EncodeToPNG());
                Object.DestroyImmediate(comparison);
                view.SetStack(1, 6);
                Capture(camera, rt, image, "01-sigil.png");

                // Rotating the parent must not rotate the camera-facing emblem.
                var first = image.GetPixels32();
                root.transform.rotation = Quaternion.Euler(53, 124, 77);
                Capture(camera, rt, image, "02-rotated-pivot.png");
                int rotationDifference = PixelDifference(first, image.GetPixels32());
                if (rotationDifference > 500) throw new InvalidOperationException("Billboard rotated with its parent.");
                root.transform.rotation = Quaternion.identity;
                material.SetFloat("_Phase", 0.6f);
                Capture(camera, rt, image, "03-pulse.png");
                int pulseDifference = PixelDifference(first, image.GetPixels32());
                if (pulseDifference < 200) throw new InvalidOperationException("Pulse did not animate.");
                material.SetFloat("_Phase", 0);

                // Opaque geometry at the pivot should sit behind the pushed-forward mark.
                var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(body, preview);
                body.transform.localScale = Vector3.one * 0.85f;
                backdropMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                backdropMaterial.SetColor("_BaseColor", new Color(0.055f, 0.17f, 0.2f));
                body.GetComponent<Renderer>().sharedMaterial = backdropMaterial;
                Capture(camera, rt, image, "04-center-pivot-body.png");
                if (CountBright(image) < 500) throw new InvalidOperationException("Body hid the mark.");

                // A wall closer to the camera still hides the mark: no through-wall overlay.
                body.transform.position = new Vector3(0, 0, -1.2f);
                body.transform.localScale = new Vector3(2, 2, 0.2f);
                Capture(camera, rt, image, "05-wall-occlusion.png");
                if (CountBright(image) > 100) throw new InvalidOperationException("Mark leaked through an opaque occluder.");
                body.SetActive(false);
                view.SetStack(0, 6);
                Capture(camera, rt, image, "06-hidden.png");
                if (CountBright(image) > 100) throw new InvalidOperationException("Visibility zero did not hide the mark.");

                // Exercise the real read-only Monster binding without entering Play Mode or dealing damage.
                var fixture = new GameObject("IsolatedLightStackSource");
                SceneManager.MoveGameObjectToScene(fixture, preview);
                var monster = fixture.AddComponent<MeleeMonster>();
                var model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                SceneManager.MoveGameObjectToScene(model, preview);
                model.transform.SetParent(fixture.transform, false);
                model.transform.localPosition = new Vector3(0.2f, 1.4f, 0.3f);
                root.transform.SetParent(fixture.transform, false);
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                typeof(Monster).GetField("_currentHealth", flags).SetValue(monster, 100f);
                typeof(Monster).GetField("_maxLightStack", flags).SetValue(monster, 6);
                typeof(Monster).GetField("_lightStack", flags).SetValue(monster, 4);
                var viewType = view.GetType();
                viewType.GetField("_transitionSeconds", flags).SetValue(view, 0f);
                view.FollowParentMonster();
                viewType.GetMethod("LateUpdate", flags).Invoke(view, null);
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                if (block.GetFloat("_Stack") != 4 || block.GetFloat("_MaxStacks") != 6) throw new InvalidOperationException("Live Monster stack binding failed.");
                if (Vector3.Distance(root.transform.position, model.GetComponent<Renderer>().bounds.center) > 0.001f) throw new InvalidOperationException("Model center tracking failed.");
                if (renderer.sharedMaterial.GetFloat("_Stack") != 1) throw new InvalidOperationException("Changed shared material stack.");
                typeof(Monster).GetField("_lightStack", flags).SetValue(monster, 0);
                viewType.GetMethod("LateUpdate", flags).Invoke(view, null);
                if (renderer.enabled) throw new InvalidOperationException("Consumed stack did not hide the mark.");
                view.SetStack(6, 6);
                viewType.GetMethod("OnDisable", flags).Invoke(view, null);
                viewType.GetMethod("OnEnable", flags).Invoke(view, null);
                viewType.GetMethod("LateUpdate", flags).Invoke(view, null);
                if (renderer.enabled) throw new InvalidOperationException("Pool reuse retained stale stacks.");

                if (ShaderUtil.ShaderHasError(material.shader)) throw new InvalidOperationException("Shader compilation errors after rendering.");
                string report = "PASS: centered identity pivot; stack view attached; no colliders; shader compiles; cross glow renders without Bloom; stacks 0/1/3/6 progressively brighter/larger; parent rotation keeps billboard; pulse changes pixels; centered body visibility; wall depth occlusion; zero stacks hides; active scene preserved.\n" +
                    "PASS: actual Monster.LightStack/MaxLightStack binding; model bounds center tracking; shared material isolation; consumed stack hides; pool reuse resets. No Play Mode or live scene changes.\n" +
                    string.Join("\n", progression) + "\n" +
                    "Bright pixels: " + visible + "; parent rotation pixel difference: " + rotationDifference + "; pulse pixel difference: " + pulseDifference + "\n" +
                    "Prefab: " + PrefabPath + "\nDependencies:\n" + string.Join("\n", dependencies) + "\n";
                File.WriteAllText(Output + "/verification.txt", report);
                return report;
            }
            finally
            {
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = previousRenderTarget;
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                if (image != null) Object.DestroyImmediate(image);
                if (material != null) Object.DestroyImmediate(material);
                if (backdropMaterial != null) Object.DestroyImmediate(backdropMaterial);
                EditorSceneManager.ClosePreviewScene(preview);
                if (SceneManager.GetActiveScene() != active || active.isDirty != dirty) throw new InvalidOperationException("Preview changed the active scene.");
            }
        }

        private static void Capture(Camera camera, RenderTexture rt, Texture2D image, string name)
        {
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Output + "/" + name, image.EncodeToPNG());
        }

        private static int CountBright(Texture2D image)
        {
            return image.GetPixels32().Count(p => p.r > 140 && p.g > 80);
        }

        private static int PixelDifference(Color32[] first, Color32[] second)
        {
            int count = 0;
            for (int i = 0; i < first.Length; i++)
            {
                if (Math.Abs(first[i].r - second[i].r) + Math.Abs(first[i].g - second[i].g) + Math.Abs(first[i].b - second[i].b) > 2) count++;
            }
            return count;
        }
    }
}
