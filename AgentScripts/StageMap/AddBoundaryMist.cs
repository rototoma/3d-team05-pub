using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class AddBoundaryMist
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string FogName = "BoundaryFogVolume";
        private const string AssetRoot = "Assets/06.Materials/StageMap/DarkFantasyAtmosphere";
        private const string Reports = "Docs/StageMap/Builds/BoundaryMist";
        private const string Temporary = "Temp/StageMap/BoundaryMist";

        private static void Guard()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("C scene Edit Mode only.");
        }

        public static string Prepare()
        {
            Guard();
            Directory.CreateDirectory(Reports); Directory.CreateDirectory(Temporary);
            if (File.Exists(Temporary + "/baseline.json")) throw new IOException("Inspect existing baseline first.");
            string backup = Temporary + "/C-before-boundary-fog-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), backup, true)) throw new IOException("Scene copy failed.");
            File.WriteAllText(Temporary + "/baseline.json", Contract());
            return Capture("before");
        }

        public static string Apply()
        {
            Guard();
            if (!File.Exists(Temporary + "/baseline.json")) throw new IOException("Prepare first.");
            AssetDatabase.ImportAsset(AssetRoot + "/BoundaryMist.shader", ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetRoot + "/BoundaryMist.shader");
            if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Boundary fog shader unavailable: " + string.Join(";", ShaderUtil.GetShaderMessages(shader).Select(m => m.message)));
            string path = AssetRoot + "/C_BoundaryMist.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(shader) { name = "C_BoundaryMist" }; AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_FogColor", new Color(0.33f, 0.42f, 0.49f, 1));
            material.SetFloat("_Density", 0.22f*2f/3f);
            material.SetFloat("_InnerStart", 0.8f);
            material.SetFloat("_InnerEnd", 9);
            material.SetFloat("_OuterStart", 20);
            material.SetFloat("_OuterEnd", 38);
            material.SetFloat("_HeightFalloff", 16);
            material.SetFloat("_MaxHeight", 27);
            material.SetFloat("_FlowSpeed", 0.08f);
            EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material);
            var parent = GameObject.Find("StageMap_SleepingWoods_C/08_Atmosphere").transform;
            var existing = parent.Find(FogName);
            GameObject fog;
            if (existing == null)
            {
                fog = GameObject.CreatePrimitive(PrimitiveType.Cube); fog.name = FogName;
                Object.DestroyImmediate(fog.GetComponent<Collider>());
                fog.transform.SetParent(parent, false);
                Undo.RegisterCreatedObjectUndo(fog, "Add boundary mist");
            }
            else fog = existing.gameObject;
            fog.transform.position = new Vector3(0, 11, 0);
            fog.transform.rotation = Quaternion.identity;
            fog.transform.localScale = new Vector3(176, 32, 176);
            fog.layer = 2; // Ignore Raycast; no collider, no navigation contribution.
            var renderer = fog.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.allowOcclusionWhenDynamic = false;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Capture("after");
        }

        public static string Capture(string prefix)
        {
            Guard(); Directory.CreateDirectory(Reports);
            var camera = Camera.main;
            var p = camera.transform.position; var r = camera.transform.rotation;
            bool ortho = camera.orthographic; float size = camera.orthographicSize; float fov = camera.fieldOfView;
            try
            {
                camera.orthographic = false; camera.fieldOfView = 60;
                camera.transform.SetPositionAndRotation(new Vector3(0.85f,3.08f,-36.8f), Quaternion.Euler(10,0,0));
                SaveFrame(camera, Reports + "/" + prefix + "-start.png");
                camera.transform.position = new Vector3(-28,3.5f,7);
                camera.transform.LookAt(new Vector3(-54,9,5));
                SaveFrame(camera, Reports + "/" + prefix + "-west-wall.png");
                camera.transform.position = new Vector3(9,3.5f,23);
                camera.transform.LookAt(new Vector3(14,9,56));
                SaveFrame(camera, Reports + "/" + prefix + "-north-wall.png");
                camera.orthographic = true; camera.orthographicSize = 58;
                camera.transform.position = new Vector3(0,102,-76); camera.transform.LookAt(new Vector3(0,0,4));
                SaveFrame(camera, Reports + "/" + prefix + "-overview.png");
            }
            finally
            {
                camera.transform.SetPositionAndRotation(p,r);
                camera.orthographic = ortho; camera.orthographicSize = size; camera.fieldOfView = fov;
            }
            return Reports + "/" + prefix + "-*.png";
        }

        public static string CapturePlay()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            SaveFrame(Camera.main, Reports + "/play-start.png");
            return Reports + "/play-start.png";
        }

        private static void SaveFrame(Camera camera, string path)
        {
            var hdr = RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var image = new Texture2D(1600,900,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = hdr; camera.Render();
                bool oldSrgb = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(hdr,ldr); } finally { GL.sRGBWrite = oldSrgb; }
                RenderTexture.active = ldr; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply();
                File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr); Object.DestroyImmediate(image);
            }
        }

        private static string Contract()
        {
            var scene = SceneManager.GetActiveScene();
            var components = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c.gameObject.name != FogName && (c is Renderer || c is Collider || c is MeshFilter))
                .OrderBy(c => c.GetInstanceID()).Select(c => new { id = c.GetInstanceID(), data = EditorJsonUtility.ToJson(c) }).ToArray();
            var folders = new[] { "Assets/02.Scripts/Stage", "Assets/06.Materials/StageMap/RoR2Study", "Assets/06.Materials/StageMap/Styling", "Assets/05.Models/StageMap/SleepingWoods", "Assets/11.DataTables/StageMap/SleepingWoods", "Assets/Settings" };
            var paths = folders.Where(Directory.Exists).SelectMany(f => Directory.GetFiles(f,"*",SearchOption.AllDirectories))
                .Concat(new[] { AssetRoot + "/C_NightSky.mat", AssetRoot + "/C_DarkFantasy_Profile.asset" }).Where(File.Exists).OrderBy(p => p).ToArray();
            var files = new SortedDictionary<string,string>();
            using(var hash = SHA256.Create()) foreach(var path in paths) files[path.Replace('\\','/')] = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
            var sun = RenderSettings.sun;
            var environment = new { fog = RenderSettings.fogColor.ToString(), RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, sun.intensity, color = sun.color.ToString(), sky = AssetDatabase.GetAssetPath(RenderSettings.skybox) };
            return Newtonsoft.Json.JsonConvert.SerializeObject(new { components,files,environment });
        }

        public static string Validate()
        {
            Guard();
            var fog = GameObject.Find("StageMap_SleepingWoods_C/08_Atmosphere/" + FogName);
            var shader = Shader.Find("Team05/StageMap/BoundaryMist");
            var report = new {
                scene = ScenePath,
                existingSceneMaterialsGeometryStyleAndAtmosphereUnchanged = Contract() == File.ReadAllText(Temporary + "/baseline.json"),
                fogPresent = fog != null,
                noFogCollider = fog != null && fog.GetComponentsInChildren<Collider>().Length == 0,
                fogRendererCount = fog == null ? 0 : fog.GetComponentsInChildren<Renderer>().Length,
                renderQueue = fog.GetComponent<Renderer>().sharedMaterial.renderQueue,
                imageComparison = CompareImages(),
                shaderErrors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray(),
                saved = !SceneManager.GetActiveScene().isDirty
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Reports + "/validation.json",json); return json;
        }

        private static object CompareImages()
        {
            var before = new Texture2D(2,2); var after = new Texture2D(2,2);
            try
            {
                before.LoadImage(File.ReadAllBytes(Reports + "/before-start.png"));
                after.LoadImage(File.ReadAllBytes(Reports + "/after-start.png"));
                var a = before.GetPixels32(); var b = after.GetPixels32();
                float Difference(int x0,int y0,int x1,int y1)
                {
                    double sum=0; int count=0;
                    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
                    {
                        int i=y*before.width+x;
                        sum+=Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b); count+=3;
                    }
                    return (float)(sum/(count*255.0));
                }
                // Texture coordinates start at the bottom: foreground ground vs distant boundary.
                float foreground=Difference(500,0,1100,230);
                float boundary=Difference(100,470,1500,730);
                return new { foregroundMeanRgbDifference=foreground,boundaryMeanRgbDifference=boundary,foregroundPreserved=foreground<0.03f,boundaryChanged=boundary>0.025f };
            }
            finally { Object.DestroyImmediate(before); Object.DestroyImmediate(after); }
        }
    }
}
