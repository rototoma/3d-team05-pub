using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Team05.StageMap.Editor;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class ApplyCOriginalColorStyle
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Output = "Assets/06.Materials/StageMap/Styling/C_OriginalColors";
        private const string Reports = "Docs/StageMap/Builds/COriginalColorStyle";
        private const string Temporary = "Temp/StageMap/COriginalColorStyle";

        private static void Guard()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("C scene Edit Mode only.");
        }
        private static GameObject[] SceneRoots() => SceneManager.GetActiveScene().GetRootGameObjects();
        private static string Hierarchy(Transform t) => t.parent == null ? t.name : Hierarchy(t.parent) + "/" + t.name;
        private static int Role(StageStyleSlot row)
        {
            string hierarchy = Hierarchy(row.Renderer.transform);
            if (hierarchy.Contains("09_MapPreview_Player") || hierarchy.Split('/')[0] == "Capsule") return 2;
            if (hierarchy.Contains("ContinuousGround_")) return 0;
            if (row.Source.name.Contains("Gimmick_Gold")) return 3;
            if (hierarchy.Contains("03_Forest/") || hierarchy.Contains("Landmark_AncientTree")) return 4;
            return 1;
        }
        private static string MapProperty(Material source) => source.HasProperty("_BaseMap") ? "_BaseMap" : source.HasProperty("_MainTex") ? "_MainTex" : null;
        private static Color BaseColor(Material source) => source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;

        public static string Prepare()
        {
            Guard(); Directory.CreateDirectory(Reports); Directory.CreateDirectory(Temporary);
            if (File.Exists(Temporary + "/baseline.json")) throw new IOException("Inspect existing baseline first.");
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Temporary + "/C-before-original-color-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true)) throw new IOException("Scene copy failed.");
            File.WriteAllText(Temporary + "/baseline.json", Contract());
            var rows = StageStyleConverter.Analyze(SceneRoots(), true, true).Where(r => r.CanApply).ToArray();
            var inputs = rows.Select(row => {
                var color = BaseColor(row.Source); string map = MapProperty(row.Source);
                var scale = map == null ? Vector2.one : row.Source.GetTextureScale(map);
                var offset = map == null ? Vector2.zero : row.Source.GetTextureOffset(map);
                return new {
                    id = GlobalObjectId.GetGlobalObjectIdSlow(row.Renderer).ToString(), slot = row.Index, role = Role(row),
                    source = AssetDatabase.GetAssetPath(row.Source), color = new[] { color.r,color.g,color.b,color.a },
                    texture = map == null ? "" : AssetDatabase.GetAssetPath(row.Source.GetTexture(map)),
                    scale = new[] { scale.x,scale.y }, offset = new[] { offset.x,offset.y }
                };
            }).ToArray();
            File.WriteAllText(Temporary + "/inputs.json", Newtonsoft.Json.JsonConvert.SerializeObject(inputs));
            return Capture("before");
        }

        public static string Apply()
        {
            Guard();
            if (!File.Exists(Temporary + "/baseline.json")) throw new IOException("Prepare first.");
            var presets = StageStyleConverter.EnsureDefaultPresets();
            var rows = StageStyleConverter.Analyze(SceneRoots(), true, true);
            var results = new List<object>();
            // The service groups descendants; apply broad environment first, specific roles afterwards.
            foreach (int role in new[] { 0,1,4,3,2 })
            {
                var roots = rows.Where(r => r.CanApply && Role(r) == role).Select(r => r.Renderer.gameObject).Distinct().ToArray();
                var result = StageStyleConverter.Apply(roots, presets[role], Output, true, role != 2, false, null);
                results.Add(new { role = presets[role].name, result.ChangedSlots, result.CreatedMaterials, result.ReusedMaterials, result.SkippedSlots, errors = result.Errors });
                if (result.Errors.Count > 0) throw new InvalidOperationException(string.Join(";", result.Errors));
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            var report = new { results, untouchedSpecialSlots = rows.Where(r => !r.CanApply).Select(r => new { path = Hierarchy(r.Renderer.transform), r.Message }).ToArray() };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Reports + "/application.json",json);
            return json;
        }

        private static string Contract()
        {
            var components = SceneRoots().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c is Transform || c is Collider || c is MeshFilter || c is Light || c is UnityEngine.Rendering.Volume)
                .OrderBy(c => c.GetInstanceID()).Select(c => new { id=c.GetInstanceID(), json=EditorJsonUtility.ToJson(c) }).ToArray();
            var paths = Directory.GetFiles("Assets/06.Materials","*",SearchOption.AllDirectories)
                .Where(p => !p.Replace('\\','/').StartsWith(Output+"/") && (p.EndsWith(".mat") || p.EndsWith(".shader") || p.EndsWith(".png") || p.Contains("DarkFantasy_Profile")))
                .Concat(Directory.GetFiles("Assets/11.DataTables/StageMap/SleepingWoods","*",SearchOption.AllDirectories))
                .Concat(Directory.GetFiles("Assets/Settings","*",SearchOption.AllDirectories)).OrderBy(p => p);
            var files = new SortedDictionary<string,string>();
            using(var hash=SHA256.Create())foreach(var p in paths)files[p.Replace('\\','/')]=BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p)));
            var environment = new { RenderSettings.fog,RenderSettings.fogStartDistance,RenderSettings.fogEndDistance,color=RenderSettings.fogColor.ToString(),sky=AssetDatabase.GetAssetPath(RenderSettings.skybox),ambient=RenderSettings.ambientSkyColor.ToString() };
            return Newtonsoft.Json.JsonConvert.SerializeObject(new{components,files,environment});
        }

        public static string Validate()
        {
            Guard();
            var input = Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(Temporary + "/inputs.json"));
            var failures = new List<string>(); var materials = new HashSet<Material>();
            foreach(var row in input)
            {
                GlobalObjectId.TryParse((string)row["id"],out var id);
                var renderer = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Renderer;
                if(renderer == null) { failures.Add("Missing renderer: "+row["id"]); continue; }
                var material = renderer.sharedMaterials[(int)row["slot"]]; materials.Add(material);
                var color=material.GetColor("_BaseColor"); var expected=row["color"].Values<float>().ToArray();
                if(new Vector4(color.r,color.g,color.b,color.a)!=new Vector4(expected[0],expected[1],expected[2],expected[3]))failures.Add(renderer.name+": base color changed");
                if(AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap"))!=(string)row["texture"])failures.Add(renderer.name+": texture changed");
                var scale=material.GetTextureScale("_BaseMap");var offset=material.GetTextureOffset("_BaseMap");
                if(scale!=new Vector2((float)row["scale"][0],(float)row["scale"][1])||offset!=new Vector2((float)row["offset"][0],(float)row["offset"][1]))failures.Add(renderer.name+": UV changed");
                var shadow=material.GetColor("_ShadowColor");var light=material.GetColor("_LightColor");
                if(material.GetColor("_StyleTint")!=Color.white||material.GetFloat("_StyleSaturation")!=1||material.GetFloat("_TextureWeight")!=1||shadow.r!=shadow.g||shadow.g!=shadow.b||light.r!=light.g||light.g!=light.b||material.GetColor("_RimColor")!=Color.white)failures.Add(renderer.name+": unexpected color theme");
            }
            var errors=materials.Select(m=>m.shader).Distinct().SelectMany(ShaderUtil.GetShaderMessages).Where(m=>m.severity.ToString()=="Error").Select(m=>m.message).ToArray();
            var report=new{scene=ScenePath,checkedSlots=input.Count,convertedMaterialCount=materials.Count,sourceColorTextureAndUvFailures=failures,geometryLightingFogNavigationAndExistingAssetsUnchanged=Contract()==File.ReadAllText(Temporary+"/baseline.json"),shaderErrors=errors,saved=!SceneManager.GetActiveScene().isDirty};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Reports+"/validation.json",json);return json;
        }

        public static string Capture(string prefix)
        {
            Guard(); Directory.CreateDirectory(Reports); var camera=Camera.main;
            var p=camera.transform.position;var r=camera.transform.rotation;bool ortho=camera.orthographic;float fov=camera.fieldOfView,size=camera.orthographicSize;
            try
            {
                camera.orthographic=false;camera.fieldOfView=60;camera.transform.SetPositionAndRotation(new Vector3(0.85f,3.08f,-36.8f),Quaternion.Euler(10,0,0));SaveFrame(camera,Reports+"/"+prefix+"-start.png");
                camera.transform.position=new Vector3(-28,3.5f,7);camera.transform.LookAt(new Vector3(-54,9,5));SaveFrame(camera,Reports+"/"+prefix+"-west.png");
                var capsule=GameObject.Find("Capsule");
                if(capsule!=null){var b=capsule.GetComponent<Renderer>().bounds;camera.transform.position=b.center+new Vector3(3,1.4f,-6);camera.transform.LookAt(b.center);SaveFrame(camera,Reports+"/"+prefix+"-capsule.png");}
                camera.orthographic=true;camera.orthographicSize=58;camera.transform.position=new Vector3(0,102,-76);camera.transform.LookAt(new Vector3(0,0,4));SaveFrame(camera,Reports+"/"+prefix+"-overview.png");
            }
            finally{camera.transform.SetPositionAndRotation(p,r);camera.orthographic=ortho;camera.fieldOfView=fov;camera.orthographicSize=size;}
            return Reports+"/"+prefix+"-*.png";
        }
        public static string CapturePlay()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play Mode only.");
            SaveFrame(Camera.main,Reports+"/play-start.png");return Reports+"/play-start.png";
        }
        private static void SaveFrame(Camera camera,string path)
        {
            var hdr=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);var ldr=RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var target=camera.targetTexture;var active=RenderTexture.active;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
            try{camera.targetTexture=hdr;camera.Render();bool srgb=GL.sRGBWrite;try{GL.sRGBWrite=true;Graphics.Blit(hdr,ldr);}finally{GL.sRGBWrite=srgb;}RenderTexture.active=ldr;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(hdr);RenderTexture.ReleaseTemporary(ldr);Object.DestroyImmediate(image);}
        }
    }
}
