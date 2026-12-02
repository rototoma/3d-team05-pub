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
    public static class RefineBoundaryRoots
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Reports = "Docs/StageMap/Builds/BoundaryRoots";
        private const string Temporary = "Temp/StageMap/BoundaryRoots";
        private const string FogPath = "Assets/06.Materials/StageMap/DarkFantasyAtmosphere/C_BoundaryMist.mat";
        private const string RootPack = "Assets/EmaceArt/Necropoly/Prefabs/Environment/Root/";
        private static readonly Vector2[] Boundary = {
            new Vector2(-34,-46),new Vector2(34,-46),new Vector2(46,-34),new Vector2(46,34),
            new Vector2(34,46),new Vector2(-34,46),new Vector2(-46,34),new Vector2(-46,-34)
        };

        private static Transform Root => GameObject.Find("StageMap_SleepingWoods_C").transform;
        private static Transform Border => Root.Find("02_Boundary_Cliffs");
        private static void Guard()
        {
            if(Application.isPlaying || SceneManager.GetActiveScene().path!=ScenePath) throw new InvalidOperationException("C scene Edit Mode only.");
        }

        public static string Prepare()
        {
            Guard(); Directory.CreateDirectory(Reports); Directory.CreateDirectory(Temporary);
            if(File.Exists(Temporary+"/refinement-baseline.json")) throw new IOException("Inspect existing baseline first.");
            if(!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),Temporary+"/C-before-refinement-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true)) throw new IOException("Scene preservation failed.");
            File.WriteAllText(Temporary+"/refinement-baseline.json",Contract());
            File.WriteAllText(Temporary+"/fog-density.txt",AssetDatabase.LoadAssetAtPath<Material>(FogPath).GetFloat("_Density").ToString("R",System.Globalization.CultureInfo.InvariantCulture));
            return Capture("before");
        }

        public static string Apply()
        {
            Guard();
            if(!File.Exists(Temporary+"/refinement-baseline.json")) throw new IOException("Prepare first.");
            if(Border.Find("BoundaryRoots")!=null) throw new InvalidOperationException("Refinement already applied; inspect before rebuilding.");
            Undo.IncrementCurrentGroup(); int group=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Refine boundary rocks and roots");
            int removed=0;
            var rocks=Border.Cast<Transform>().Where(t=>t.name.StartsWith("BoundaryCliff_")).ToArray();
            foreach(var rock in rocks)
            {
                var fields=rock.name.Split('_'); int edge=int.Parse(fields[1]),index=int.Parse(fields[2]);
                bool keep=edge%2==0 ? index==0||index==2||index==5 : index==((edge==1||edge==5)?0:1);
                if(!keep){Undo.DestroyObjectImmediate(rock.gameObject);removed++;continue;}
                var tangent=(Boundary[(edge+1)%8]-Boundary[edge]).normalized;
                var outward=new Vector2(tangent.y,-tangent.x);
                Undo.RecordObject(rock,"Boundary rock spacing");
                float horizontal=1.02f+((edge+index)%3)*0.035f;
                rock.localScale=new Vector3(horizontal,0.60f+((edge+index)%3)*0.07f,horizontal);
                rock.position+=new Vector3(outward.x,0,outward.y)*2;
                var b=BoundsOf(rock.gameObject);
                float min=OutsideLowerBound(b);
                if(min<1)rock.position+=new Vector3(outward.x,0,outward.y)*(1-min+0.5f);
                var p=rock.position; p.y=GroundHeight(p.x,p.z)-2.8f; rock.position=p;
            }
            var roots=new GameObject("BoundaryRoots"); roots.transform.SetParent(Border,false); Undo.RegisterCreatedObjectUndo(roots,"Boundary roots");
            var created=new List<GameObject>();
            for(int edge=0;edge<8;edge++)
            {
                var a=Boundary[edge]; var b=Boundary[(edge+1)%8]; var tangent=(b-a).normalized; var outward=new Vector2(tangent.y,-tangent.x);
                int count=edge%2==0?2:1;
                for(int i=0;i<count;i++)
                {
                    string prefab=edge%2==1?"EA_Environment_Nature_Root_2c_PRE.prefab":((edge+i)%3==0?"EA_Environment_Nature_Root_1e_PRE.prefab":"EA_Environment_Nature_Root_1c_PRE.prefab");
                    var p=Vector2.Lerp(a,b,(i+0.5f)/count)+outward*(8.5f+(edge%3)*0.6f);
                    var holder=new GameObject($"BoundaryRoot_{edge}_{i}"); holder.transform.SetParent(roots.transform,false); Undo.RegisterCreatedObjectUndo(holder,"Boundary root group");
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RootPack+prefab),SceneManager.GetActiveScene());
                    instance.transform.SetParent(holder.transform,false);
                    foreach(var collider in instance.GetComponentsInChildren<Collider>(true)) Undo.DestroyObjectImmediate(collider);
                    var bounds=BoundsOf(instance);
                    float longest=Mathf.Max(bounds.size.x,bounds.size.z);
                    float width=edge%2==0?17+(edge+i)%3:12.5f;
                    instance.transform.localScale*=width/longest;
                    bounds=BoundsOf(instance);
                    instance.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    holder.transform.SetPositionAndRotation(new Vector3(p.x,GroundHeight(p.x,p.y)-0.9f,p.y),Quaternion.Euler(0,Mathf.Atan2(tangent.x,tangent.y)*Mathf.Rad2Deg+(i==0?5:-7),0));
                    float min=OutsideLowerBound(BoundsOf(instance));
                    if(min<1)holder.transform.position+=new Vector3(outward.x,0,outward.y)*(1-min+0.5f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                    created.Add(instance);
                }
            }
            var preset=AssetDatabase.LoadAssetAtPath<StageStylePreset>(StageStyleConverter.PresetFolder+"/Environment.asset");
            var conversion=StageStyleConverter.Apply(created.ToArray(),preset,"Assets/06.Materials/StageMap/BoundaryRoots/Materials",true,true);
            if(conversion.Errors.Count>0)throw new InvalidOperationException(string.Join(";",conversion.Errors));
            var fog=AssetDatabase.LoadAssetAtPath<Material>(FogPath);
            Undo.RecordObject(fog,"Reduce and move boundary mist");
            float original=float.Parse(File.ReadAllText(Temporary+"/fog-density.txt"),System.Globalization.CultureInfo.InvariantCulture);
            fog.SetFloat("_Density",original*2f/3f);
            fog.SetFloat("_InnerStart",0.8f); fog.SetFloat("_InnerEnd",9);
            EditorUtility.SetDirty(fog); AssetDatabase.SaveAssetIfDirty(fog);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Undo.CollapseUndoOperations(group);
            return Newtonsoft.Json.JsonConvert.SerializeObject(new{rocksBefore=rocks.Length,removed,rocksAfter=rocks.Length-removed,rootGroups=created.Count,materialsCreated=conversion.CreatedMaterials,convertedSlots=conversion.ChangedSlots,density=fog.GetFloat("_Density")});
        }

        private static Bounds BoundsOf(GameObject gameObject)
        {
            var renderers=gameObject.GetComponentsInChildren<Renderer>(true); var b=renderers[0].bounds;
            foreach(var renderer in renderers.Skip(1))b.Encapsulate(renderer.bounds); return b;
        }

        public static string GroundRoots()
        {
            Guard();
            var instances=new List<GameObject>();
            foreach(Transform holder in Border.Find("BoundaryRoots"))
            {
                var fields=holder.name.Split('_');int edge=int.Parse(fields[1]),index=int.Parse(fields[2]);
                var a=Boundary[edge];var b=Boundary[(edge+1)%8];var t=(b-a).normalized;var outward=new Vector2(t.y,-t.x);
                var instance=holder.GetChild(0).gameObject;
                if(edge%2==1)
                {
                    Undo.DestroyObjectImmediate(instance);
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EmaceArt/Swamp_Nature/Prefabs/SwampRoots/EA_Swamp_Root_02c_PRE.prefab");
                    instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,SceneManager.GetActiveScene());
                    instance.transform.SetParent(holder,false);
                    foreach(var collider in instance.GetComponentsInChildren<Collider>(true))Undo.DestroyObjectImmediate(collider);
                    var bounds=BoundsOf(instance);
                    instance.transform.localScale*=9/Mathf.Max(bounds.size.x,bounds.size.z);
                }
                else
                {
                    Undo.RecordObject(instance.transform,"Lay roots against boundary terrain");
                    instance.transform.localRotation=Quaternion.Euler(0,0,index==0?48:-42);
                }
                var box=BoundsOf(instance);
                instance.transform.position+=new Vector3(holder.position.x-box.center.x,0,holder.position.z-box.center.z);
                box=BoundsOf(instance);
                float desiredMin=GroundHeight(holder.position.x,holder.position.z)-box.size.y*(edge%2==1?0.38f:0.48f);
                instance.transform.position+=Vector3.up*(desiredMin-box.min.y);
                float outside=OutsideLowerBound(BoundsOf(instance));
                if(outside<1)holder.position+=new Vector3(outward.x,0,outward.y)*(1-outside+0.5f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                instances.Add(instance);
            }
            var preset=AssetDatabase.LoadAssetAtPath<StageStylePreset>(StageStyleConverter.PresetFolder+"/Environment.asset");
            var converted=StageStyleConverter.Apply(instances.ToArray(),preset,"Assets/06.Materials/StageMap/BoundaryRoots/Materials",true,true);
            if(converted.Errors.Count>0)throw new InvalidOperationException(string.Join(";",converted.Errors));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Capture("after");
        }
        private static float GroundHeight(float x,float z)
        {
            var terrain=Root.Find("01_Terrain_and_Ramps/ContinuousGround_C_92m_PlayBoundary").GetComponent<MeshCollider>();
            if(!terrain.Raycast(new Ray(new Vector3(x,80,z),Vector3.down),out var hit,160))throw new InvalidOperationException("No terrain at placement.");
            return hit.point.y;
        }
        private static float OutsideLowerBound(Bounds b)
        {
            float x=b.min.x<=0&&b.max.x>=0?0:Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x));
            float z=b.min.z<=0&&b.max.z>=0?0:Mathf.Min(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z));
            return Mathf.Max(x-46,z-46,(x+z-80)*0.70710678f);
        }

        private static string Contract()
        {
            var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true));
            var components=all.Where(c=>c is Collider||c is MeshFilter&& !c.transform.IsChildOf(Border) ||c is Renderer&&!c.transform.IsChildOf(Border))
                .OrderBy(c=>c.GetInstanceID()).Select(c=>new{id=c.GetInstanceID(),json=EditorJsonUtility.ToJson(c)}).ToArray();
            var folders=new[]{"Assets/02.Scripts/Stage","Assets/05.Models/StageMap/SleepingWoods","Assets/11.DataTables/StageMap/SleepingWoods","Assets/06.Materials/StageMap/RoR2Study","Assets/06.Materials/StageMap/Styling","Assets/Settings",RootPack,"Assets/EmaceArt/Necropoly/Materials"};
            var paths=folders.SelectMany(f=>Directory.GetFiles(f,"*",SearchOption.AllDirectories)).OrderBy(p=>p);
            var files=new SortedDictionary<string,string>(); using(var hash=SHA256.Create())foreach(var p in paths)files[p.Replace('\\','/')]=BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p)));
            return Newtonsoft.Json.JsonConvert.SerializeObject(new{components,files});
        }

        public static string Capture(string prefix)
        {
            Guard(); Directory.CreateDirectory(Reports); var camera=Camera.main;
            var pos=camera.transform.position;var rot=camera.transform.rotation;bool ortho=camera.orthographic;float fov=camera.fieldOfView,size=camera.orthographicSize;
            try
            {
                camera.orthographic=false;camera.fieldOfView=60;
                camera.transform.SetPositionAndRotation(new Vector3(0.85f,3.08f,-36.8f),Quaternion.Euler(10,0,0));SaveFrame(camera,Reports+"/"+prefix+"-start.png");
                camera.transform.position=new Vector3(-28,3.5f,7);camera.transform.LookAt(new Vector3(-54,9,5));SaveFrame(camera,Reports+"/"+prefix+"-west.png");
                camera.transform.position=new Vector3(9,3.5f,23);camera.transform.LookAt(new Vector3(14,9,56));SaveFrame(camera,Reports+"/"+prefix+"-north.png");
                camera.transform.position=new Vector3(26,4,-24);camera.transform.LookAt(new Vector3(46,9,-47));SaveFrame(camera,Reports+"/"+prefix+"-corner.png");
                camera.orthographic=true;camera.orthographicSize=58;camera.transform.position=new Vector3(0,102,-76);camera.transform.LookAt(new Vector3(0,0,4));SaveFrame(camera,Reports+"/"+prefix+"-overview.png");
            }
            finally{camera.transform.SetPositionAndRotation(pos,rot);camera.orthographic=ortho;camera.fieldOfView=fov;camera.orthographicSize=size;}
            return Reports+"/"+prefix+"-*.png";
        }

        public static string CheckFogExclusion()
        {
            Guard();
            var camera=Camera.main;var pos=camera.transform.position;var rot=camera.transform.rotation;bool ortho=camera.orthographic;float fov=camera.fieldOfView;
            var fog=GameObject.Find("BoundaryFogVolume").GetComponent<Renderer>();bool enabled=fog.enabled;
            try
            {
                camera.orthographic=false;camera.fieldOfView=60;camera.transform.position=new Vector3(43,3,0);camera.transform.LookAt(new Vector3(0,0,0));
                fog.enabled=true;SaveFrame(camera,Reports+"/inside-fog-on.png");
                fog.enabled=false;SaveFrame(camera,Reports+"/inside-fog-off.png");
                var a=new Texture2D(2,2);var b=new Texture2D(2,2);
                try
                {
                    a.LoadImage(File.ReadAllBytes(Reports+"/inside-fog-on.png"));b.LoadImage(File.ReadAllBytes(Reports+"/inside-fog-off.png"));
                    var p=a.GetPixels32();var q=b.GetPixels32();double total=0;int count=0;
                    for(int y=0;y<300;y++)for(int x=600;x<1000;x++)
                    {
                        int i=y*a.width+x;total+=Math.Abs(p[i].r-q[i].r)+Math.Abs(p[i].g-q[i].g)+Math.Abs(p[i].b-q[i].b);count+=3;
                    }
                    double difference=total/(count*255.0);
                    string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{cameraInsidePlayArea=true,playGroundMeanRgbDifference=difference,localFogDoesNotAffectPlayGround=difference<0.001},Newtonsoft.Json.Formatting.Indented);
                    File.WriteAllText(Reports+"/fog-exclusion-check.json",json);return json;
                }
                finally{Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
            }
            finally{fog.enabled=enabled;camera.transform.SetPositionAndRotation(pos,rot);camera.orthographic=ortho;camera.fieldOfView=fov;}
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

        public static string Validate()
        {
            Guard();Physics.SyncTransforms();
            var fog=AssetDatabase.LoadAssetAtPath<Material>(FogPath);
            float original=float.Parse(File.ReadAllText(Temporary+"/fog-density.txt"),System.Globalization.CultureInfo.InvariantCulture);
            var props=Border.Cast<Transform>().Where(t=>t.name.StartsWith("BoundaryCliff_")).Select(t=>t.gameObject)
                .Concat(Border.Find("BoundaryRoots").Cast<Transform>().Select(t=>t.gameObject)).ToArray();
            int blocking=0;
            for(int i=0;i<8;i++)
            {
                var a=Boundary[i];var b=Boundary[(i+1)%8];var d=(b-a).normalized;var n=new Vector2(d.y,-d.x);var m=(a+b)*0.5f;
                if(Physics.RaycastAll(new Vector3(m.x-n.x*2,1,m.y-n.y*2),new Vector3(n.x,0,n.y),4).Any(h=>h.collider.name.StartsWith("PlayBoundary_")))blocking++;
            }
            var shaders=props.SelectMany(p=>p.GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader).Concat(new[]{Shader.Find("Team05/StageMap/BoundaryMist")}).Distinct();
            var report=new{
                protectedScenePhysicsNavigationStyleAndSourceAssetsUnchanged=Contract()==File.ReadAllText(Temporary+"/refinement-baseline.json"),
                rocks=props.Count(p=>p.name.StartsWith("BoundaryCliff_")),roots=props.Count(p=>p.name.StartsWith("BoundaryRoot_")),
                minimumDecorBoundsOutsideMeters=props.Min(p=>OutsideLowerBound(BoundsOf(p))),rootColliders=Border.Find("BoundaryRoots").GetComponentsInChildren<Collider>(true).Length,
                blockedBoundaryFaces=blocking,fogDensity=fog.GetFloat("_Density"),densityIsTwoThirds=Mathf.Abs(fog.GetFloat("_Density")-original*2/3)<0.000001f,
                fogStartsOutsidePlayBoundary=fog.GetFloat("_InnerStart")>=0,
                shaderErrors=shaders.SelectMany(ShaderUtil.GetShaderMessages).Where(m=>m.severity.ToString()=="Error").Select(m=>m.message).ToArray(),saved=!SceneManager.GetActiveScene().isDirty};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Reports+"/validation.json",json);return json;
        }
    }
}
