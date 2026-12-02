using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Run in the isolated Temp/ExperienceOrbBuildProject, not the shared editor.
public static class BuildExperienceOrbPrefab
{
    private const string PrefabPath = "Assets/03.Prefabs/Stage/ExperienceOrb_RoR2.prefab";
    private const string Materials = "Assets/06.Materials/Stage/ExperienceOrb";
    private static readonly List<GameObject> Moving = new List<GameObject>();
    private static readonly List<string> Checks = new List<string>();
    private static Camera _camera;
    private static PlayerStatus _receiver;
    private static bool _captured;
    private static double _deadline;

    public static void Run()
    {
        try
        {
            if (!Application.dataPath.Replace('\\', '/').Contains("/Temp/ExperienceOrbBuildProject/")) throw new InvalidOperationException("Use the isolated authoring project.");
            if (File.Exists(PrefabPath)) throw new IOException("Prefab already exists; inspect before rebuilding.");
            Directory.CreateDirectory("Docs/ExperienceOrb");
            Folder("Assets/03.Prefabs/Stage");
            Folder(Materials);
            Folder("Assets/PreviewSettings");
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, "Assets/PreviewSettings/Renderer.asset");
            var pipeline = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(pipeline, "Assets/PreviewSettings/Pipeline.asset");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            var coreMaterial = Material("Core", "Team05/Stage/ExperienceOrb");
            var trailMaterial = Material("Trail", "Team05/Stage/ExperienceOrbTrail");
            var sparkMaterial = Material("Motes", "Team05/Stage/ExperienceOrbTrail");
            sparkMaterial.SetFloat("_Round", 1);
            sparkMaterial.SetFloat("_Intensity", 0.6f);
            sparkMaterial.SetColor("_Tint", new Color(0.06f, 0.65f, 1.1f, 1));
            EditorUtility.SetDirty(sparkMaterial);
            AssetDatabase.SaveAssetIfDirty(sparkMaterial);

            var root = new GameObject("ExperienceOrb_RoR2");
            var pickup = root.AddComponent<Exp>();
            pickup.SetAmount(1);
            var fields = new SerializedObject(pickup);
            fields.FindProperty("_range").floatValue = 5;
            fields.FindProperty("_duration").floatValue = 0.5f;
            fields.FindProperty("_arcHeight").floatValue = 1;
            fields.FindProperty("_targetHeight").floatValue = 1;
            fields.ApplyModifiedPropertiesWithoutUndo();

            var core = GameObject.CreatePrimitive(PrimitiveType.Quad);
            core.name = "Core_WhiteCyan";
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = Vector3.up * 0.12f;
            core.transform.localScale = Vector3.one * 0.26f;
            ConfigureRenderer(core.GetComponent<MeshRenderer>(), coreMaterial);

            var trailObject = new GameObject("MotionTrail");
            trailObject.transform.SetParent(root.transform, false);
            trailObject.transform.localPosition = Vector3.up * 0.12f;
            var trail = trailObject.AddComponent<TrailRenderer>();
            ConfigureRenderer(trail, trailMaterial);
            trail.time = 0.28f;
            trail.minVertexDistance = 0.008f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.055f), new Keyframe(0.35f, 0.03f), new Keyframe(1, 0));
            trail.widthMultiplier = 1;
            trail.colorGradient = FadeGradient(new Color(0.6f, 0.95f, 1), new Color(0.02f, 0.45f, 1), 0.85f);
            trail.numCapVertices = 2;
            trail.numCornerVertices = 2;
            trail.alignment = LineAlignment.View;
            trail.textureMode = LineTextureMode.Stretch;
            trail.autodestruct = false;

            var motesObject = new GameObject("SparseMotes");
            motesObject.transform.SetParent(root.transform, false);
            motesObject.transform.localPosition = Vector3.up * 0.12f;
            var motes = motesObject.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = true;
            main.duration = 1;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = 0.025f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.018f);
            main.startColor = new Color(0.3f, 0.9f, 1, 0.6f);
            main.maxParticles = 3;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            var emission = motes.emission;
            emission.rateOverTime = 1.5f;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.085f;
            var color = motes.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeGradient(Color.white, new Color(0.1f, 0.5f, 1), 0.5f));
            ConfigureRenderer(motes.GetComponent<ParticleSystemRenderer>(), sparkMaterial);
            motes.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
            Check("prefab saved at Stage root", saved && prefab != null);
            Check("existing Exp component and default amount", prefab.GetComponent<Exp>() != null && new SerializedObject(prefab.GetComponent<Exp>()).FindProperty("_amount").intValue == 1);
            Check("unit root scale and three visual renderers", prefab.transform.localScale == Vector3.one && prefab.GetComponentsInChildren<Renderer>().Length == 3);
            Check("no colliders, rigidbodies or per-orb lights", prefab.GetComponentsInChildren<Collider>().Length == 0 && prefab.GetComponentsInChildren<Rigidbody>().Length == 0 && prefab.GetComponentsInChildren<Light>().Length == 0);
            Object.DestroyImmediate(root);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _camera = new GameObject("Preview Camera", typeof(Camera)).GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 1.05f;
            _camera.transform.position = new Vector3(0, 1.5f, -5);
            _camera.transform.LookAt(new Vector3(0, 0.35f, 0));
            _camera.backgroundColor = new Color(0.009f, 0.018f, 0.035f);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.allowHDR = true;

            var detail = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            detail.name = "Detail_3x_VisualOnly";
            detail.GetComponent<Exp>().enabled = false;
            detail.transform.position = new Vector3(-1.0f, 0.18f, 0);
            detail.transform.localScale = Vector3.one * 3;
            detail.GetComponentInChildren<TrailRenderer>().Clear();

            var target = new GameObject("CollectionTarget");
            target.transform.position = new Vector3(1.28f, -0.62f, 0);
            _receiver = target.AddComponent<PlayerStatus>();
            var manager = new GameObject("IsolatedTestManager").AddComponent<PlayerManager>();
            manager.Configure(target.transform);
            Vector3[] starts = { new Vector3(0.1f, -0.4f, 0), new Vector3(0.25f, 0.25f, 0), new Vector3(0.8f, -0.6f, 0) };
            for (int i = 0; i < starts.Length; i++)
            {
                var moving = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                moving.transform.position = starts[i];
                moving.GetComponent<Exp>().SetAmount(i + 1);
                moving.GetComponentInChildren<TrailRenderer>().Clear();
                Moving.Add(moving);
            }
            // The isolated harness uses the unmodified Exp.cs and a minimal receiver with the same API.
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            _deadline = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > _deadline) throw new TimeoutException("Preview did not complete.");
            if (!EditorApplication.isPlaying || Time.timeSinceLevelLoad < 0.22f) return;
            if (!_captured)
            {
                Check("moving pickup creates a real trail", Moving.Exists(g => g != null && g.GetComponentInChildren<TrailRenderer>().positionCount > 2));
                Capture();
                _captured = true;
            }
            if (Time.timeSinceLevelLoad < 0.8f) return;
            Check("unchanged Exp script awards each pickup once", Mathf.Approximately(_receiver.ReceivedExp, 6));
            Check("all three collected pickups destroyed", Moving.TrueForAll(g => g == null));
            foreach (string name in new[] { "Team05/Stage/ExperienceOrb", "Team05/Stage/ExperienceOrbTrail" })
            {
                var shader = Shader.Find(name);
                Check("shader compiles after rendering: " + name, shader != null && !ShaderUtil.ShaderHasError(shader));
            }
            File.WriteAllText("Docs/ExperienceOrb/verification.json", JsonUtility.ToJson(new Report { checks = Checks.ToArray(), count = Checks.Count }, true));
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void Capture()
    {
        var target = RenderTexture.GetTemporary(1600, 900, 24);
        var previous = RenderTexture.active;
        var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        try
        {
            _camera.targetTexture = target;
            _camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            texture.Apply();
            File.WriteAllBytes("Docs/ExperienceOrb/ExperienceOrb_RoR2_preview.png", texture.EncodeToPNG());
        }
        finally
        {
            _camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(texture);
        }
    }

    private static Material Material(string name, string shaderName)
    {
        var shader = Shader.Find(shaderName);
        if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Shader unavailable: " + shaderName);
        var material = new Material(shader) { name = "ExperienceOrb_" + name };
        AssetDatabase.CreateAsset(material, Materials + "/" + material.name + ".mat");
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void ConfigureRenderer(Renderer renderer, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }

    private static Gradient FadeGradient(Color start, Color end, float alpha)
    {
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(start, 0), new GradientColorKey(end, 1) }, new[] { new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha * 0.4f, 0.5f), new GradientAlphaKey(0, 1) });
        return gradient;
    }

    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = path.Substring(0, path.LastIndexOf('/'));
        if (parent != "Assets") Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void Check(string name, bool pass)
    {
        if (!pass) throw new InvalidOperationException("FAIL: " + name);
        Checks.Add(name);
    }

    private static void Fail(Exception ex)
    {
        Debug.LogException(ex);
        Directory.CreateDirectory("Docs/ExperienceOrb");
        File.WriteAllText("Docs/ExperienceOrb/failure.txt", ex.ToString());
        EditorApplication.update -= Tick;
        EditorApplication.Exit(1);
    }

    [Serializable]
    private sealed class Report { public int count; public string[] checks; }
}
