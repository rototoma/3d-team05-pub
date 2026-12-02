using System;
using System.IO;
using System.Linq;
using Team05.Vfx;
using Team05.Vfx.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class VerifySpawnStageMaterial
{
    public static string Run()
    {
        return Check(false);
    }

    public static string Perspective()
    {
        return Check(true);
    }

    private static string Check(bool perspective)
    {
        var active = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenPreviewScene(MonsterSpawnVfxBuilder.SurfaceScenePath);
        var target = new RenderTexture(640, 480, 24);
        var image = new Texture2D(640, 480, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        Camera camera = null;
        try
        {
            var root = scene.GetRootGameObjects().Single(g => g.name == "Case_Flat");
            root.GetComponentInChildren<MonsterSpawnPreview>().SetEditorPreviewTime(0.5f);
            root.transform.Find("Summon Preview/PreviewModel_VisualOnly").gameObject.SetActive(false);
            foreach (var particles in root.GetComponentsInChildren<ParticleSystem>()) particles.gameObject.SetActive(false);
            var ground = root.transform.Find("ReceiverGround").GetComponent<Renderer>();
            ground.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/06.Materials/StageMap/RoR2Ground/C_RoR2Ground.mat");
            camera = scene.GetRootGameObjects().Single(g => g.GetComponent<Camera>() != null).GetComponent<Camera>();
            camera.scene = scene;
            camera.orthographic = !perspective;
            camera.transform.position = root.transform.position + new Vector3(4.5f, 6.5f, -8f);
            camera.transform.LookAt(root.transform.position);
            camera.orthographicSize = 3.5f;
            target.Create();
            camera.targetTexture = target;
            var projectors = root.GetComponentsInChildren<Renderer>().Where(r => r.name == "GroundProjection").ToArray();
            foreach (var projector in projectors) projector.enabled = false;
            Color32[] baseline = Capture(camera, target, image);
            foreach (var projector in projectors) projector.enabled = true;
            Color32[] projected = Capture(camera, target, image);
            int changed = 0;
            for (int i = 0; i < baseline.Length; i++)
            {
                if (projected[i].b > baseline[i].b + 18 && projected[i].r > baseline[i].r + 5) changed++;
            }
            string suffix = perspective ? "-perspective" : "";
            File.WriteAllBytes("Docs/VFX/MonsterSpawn/stage-material-check" + suffix + ".png", image.EncodeToPNG());
            string report = "PASS Stage material: " + ground.sharedMaterial.shader.name + "; decal pixels=" + changed + "; perspective=" + perspective;
            if (changed < 100) throw new InvalidOperationException(report);
            File.WriteAllText("Docs/VFX/MonsterSpawn/stage-material-check" + suffix + ".txt", report);
            return report;
        }
        finally
        {
            if (camera != null) camera.targetTexture = null;
            RenderTexture.active = previous;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(scene);
            SceneManager.SetActiveScene(active);
        }
    }

    private static Color32[] Capture(Camera camera, RenderTexture target, Texture2D image)
    {
        camera.Render();
        RenderTexture.active = target;
        image.ReadPixels(new Rect(0, 0, 640, 480), 0, 0);
        image.Apply();
        return image.GetPixels32();
    }
}
