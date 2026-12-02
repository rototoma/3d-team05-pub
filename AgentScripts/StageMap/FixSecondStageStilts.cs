using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
    public static class FixSecondStageStilts
    {
        private const string ScenePath="Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity";
        private const string Output="Assets/05.Models/StageMap/Stage2Village/StiltExtensions";
        private const string Temp="Temp/Stage2Stilts";
        private const string Reports="Docs/StageMap/Builds/Stage2Village/StiltExtensions";
        private static bool RepairRemaining;
        public static string GroundRemaining(){RepairRemaining=true;Apply();return CompleteReportAndValidate();}
        private sealed class Post
        {
            public MeshFilter Filter;public int[] Indices;public Bounds Bounds;public int Material;
        }
        private sealed class Check
        {
            public string Owner,Filter;[JsonIgnore] public Vector3 Center;public float Before,After,Bottom,Anchor;public int LodMeshes;
            public float[] Point {get=>new[]{Center.x,Center.y,Center.z};set=>Center=new Vector3(value[0],value[1],value[2]);}
        }
        public static string Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            if(AssetDatabase.IsValidFolder(Output)&&!RepairRemaining)throw new IOException("Stilt extensions already exist; use Validate instead of applying twice.");
            Directory.CreateDirectory(Temp);Directory.CreateDirectory(Reports);var previous=SceneManager.GetActiveScene();var selection=Selection.objects;
            var protectedFiles=RepairRemaining?JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Temp+"/protected.json")):AssetDatabase.GetDependencies(ScenePath,true).Where(p=>p!=ScenePath&&File.Exists(p)).Concat(new[]{"Assets/01.Scenes/Test_Stage_Scenes/Test_3_Stage.unity","Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity"}).Distinct().ToDictionary(p=>p,Hash);
            if(!RepairRemaining)File.WriteAllText(Temp+"/protected.json",JsonConvert.SerializeObject(protectedFiles,Formatting.Indented));
            var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(loaded&&scene.isDirty&&!EditorSceneManager.SaveScene(scene,Temp+(RepairRemaining?"/Before_Repair_Unsaved.unity":"/Before_Unsaved.unity"),true))throw new IOException("Pending scene backup failed.");
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            if(!File.Exists(Temp+"/Before.unity"))File.Copy(ScenePath,Temp+"/Before.unity");
            try
            {
                SceneManager.SetActiveScene(scene);if(!AssetDatabase.IsValidFolder(Output))AssetDatabase.CreateFolder("Assets/05.Models/StageMap/Stage2Village","StiltExtensions");
                var root=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var art=root.Find("06_SunkenVillage_Art");var ground=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();
                var houses=art.Find("01_Stilt_Houses").Cast<Transform>().ToArray();var decks=art.Find("07_Docks_and_Props").Cast<Transform>().Where(t=>t.name.EndsWith("_Stilt_Deck",StringComparison.Ordinal)).ToArray();
                var changed=new Dictionary<MeshFilter,Vector3[]>();var originals=new Dictionary<MeshFilter,Vector3[]>();var checks=new List<Check>();var fixedOwners=new HashSet<string>();
                foreach(var owner in houses.Concat(decks))
                {
                    bool deck=owner.name.EndsWith("_Stilt_Deck",StringComparison.Ordinal);var posts=Posts(owner).Where(p=>deck||p.Filter.name.Contains("EA_Bld_Prop_Pin_")).ToArray();
                    foreach(var post in posts)
                    {
                        var b=post.Bounds;float groundCenter=GroundY(ground,b.center.x,b.center.z),gap=FootGap(post,ground);if(gap<=.04f)continue;
                        float low=groundCenter;foreach(float x in new[]{b.min.x,b.max.x})foreach(float z in new[]{b.min.z,b.max.z})low=Mathf.Min(low,GroundY(ground,x,z));
                        float target=low-.2f,extension=b.min.y-target,anchor=b.min.y+Mathf.Min(.7f,b.size.y*.4f);
                        var lod=post.Filter.GetComponentInParent<LODGroup>();var filters=lod!=null?lod.GetLODs().SelectMany(l=>l.renderers).Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f!=null).Distinct().ToArray():new[]{post.Filter};
                        foreach(var filter in filters)
                        {
                            if(!changed.ContainsKey(filter)){originals[filter]=filter.sharedMesh.vertices;changed[filter]=(Vector3[])originals[filter].Clone();}
                            var source=originals[filter];var output=changed[filter];var exact=filter==post.Filter?new HashSet<int>(post.Indices):null;
                            for(int i=0;i<source.Length;i++)
                            {
                                if(exact!=null&&!exact.Contains(i))continue;var p=filter.transform.TransformPoint(source[i]);
                                if(p.y>=anchor||p.x<b.min.x-.07f||p.x>b.max.x+.07f||p.z<b.min.z-.07f||p.z>b.max.z+.07f)continue;
                                float factor=Mathf.Clamp01((anchor-p.y)/(anchor-b.min.y));p.y-=extension*factor;var candidate=filter.transform.InverseTransformPoint(p);
                                if(filter.transform.TransformPoint(candidate).y<filter.transform.TransformPoint(output[i]).y)output[i]=candidate;
                            }
                        }
                        checks.Add(new Check{Owner=owner.name,Filter=post.Filter.name,Center=b.center,Before=gap,Bottom=target,Anchor=anchor,LodMeshes=filters.Length});fixedOwners.Add(owner.name);
                    }
                }
                int meshIndex=0;float maximumUpperChange=0,maximumXZChange=0;
                foreach(var entry in changed)
                {
                    var filter=entry.Key;var original=originals[filter];var mesh=Object.Instantiate(filter.sharedMesh);mesh.name="Grounded_"+filter.name;
                    for(int i=0;i<original.Length;i++)
                    {
                        var a=filter.transform.TransformPoint(original[i]);var b=filter.transform.TransformPoint(entry.Value[i]);maximumXZChange=Mathf.Max(maximumXZChange,Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z)));
                        if(a.y>=checks.Where(c=>c.Owner==OwnerOf(filter,houses,decks)).Select(c=>c.Anchor).DefaultIfEmpty(float.MaxValue).Max())maximumUpperChange=Mathf.Max(maximumUpperChange,Vector3.Distance(a,b));
                    }
                    mesh.vertices=entry.Value;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Output+"/"+(RepairRemaining?"Extra_":"")+(++meshIndex).ToString("D3")+"_"+filter.name+".asset");filter.sharedMesh=mesh;EditorUtility.SetDirty(filter);
                }
                if(maximumUpperChange>.001f||maximumXZChange>.001f)throw new InvalidOperationException("Upper structure or horizontal alignment changed.");
                foreach(var owner in houses.Concat(decks))foreach(var lod in owner.GetComponentsInChildren<LODGroup>(true))lod.RecalculateBounds();
                foreach(var check in checks)
                {
                    var owner=houses.Concat(decks).Single(t=>t.name==check.Owner);var post=Posts(owner).Where(p=>p.Filter.name==check.Filter).OrderBy(p=>Vector2.Distance(new Vector2(p.Bounds.center.x,p.Bounds.center.z),new Vector2(check.Center.x,check.Center.z))).First();
                    check.After=FootGap(post,ground);if(check.After>-.05f)throw new InvalidOperationException("Support remains above ground: "+check.Owner);
                }
                foreach(var filter in changed.Keys)AssetDatabase.SaveAssetIfDirty(filter.sharedMesh);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Grounded house scene save failed.");CheckProtected(protectedFiles);
                File.WriteAllText(Reports+"/application.json",JsonConvert.SerializeObject(new{housesInspected=houses.Length,foundationsInspected=decks.Length,ownersCorrected=fixedOwners.Count,supportsExtended=checks.Count,meshes=changed.Count,
                    maximumOriginalGap=checks.Max(c=>c.Before),maximumRemainingGap=checks.Max(c=>c.After),maximumUpperChange,maximumXZChange,terrainAndNavigationUnchanged=true,originalPrefabsAndMaterialsUnchanged=true,checks},Formatting.Indented));
            }
            finally{SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return Validate();
        }
        private static string OwnerOf(MeshFilter filter,Transform[] houses,Transform[] decks)=>houses.Concat(decks).First(t=>filter.transform.IsChildOf(t)).name;
        private static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
        private static void CheckProtected(Dictionary<string,string> files){foreach(var p in files)if(!File.Exists(p.Key)||Hash(p.Key)!=p.Value)throw new InvalidOperationException("Protected asset changed: "+p.Key);}
        public static string CompleteReportAndValidate()
        {
            var before=EditorSceneManager.OpenPreviewScene(File.Exists(Temp+"/Before_Unsaved.unity")?Temp+"/Before_Unsaved.unity":Temp+"/Before.unity");var after=EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var oldRoot=before.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var root=after.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
                var oldGround=oldRoot.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var ground=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();
                var oldArt=oldRoot.Find("06_SunkenVillage_Art");var owners=oldArt.Find("01_Stilt_Houses").Cast<Transform>().Concat(oldArt.Find("07_Docks_and_Props").Cast<Transform>().Where(t=>t.name.EndsWith("_Stilt_Deck",StringComparison.Ordinal))).ToArray();
                var checks=new List<Check>();float maxUpper=0,maxXZ=0;
                foreach(var owner in owners)
                {
                    var newOwner=Corresponding(owner,oldRoot,root);var newPosts=Posts(newOwner).ToArray();
                    foreach(var post in Posts(owner).Where(p=>owner.name.EndsWith("_Stilt_Deck",StringComparison.Ordinal)||p.Filter.name.Contains("EA_Bld_Prop_Pin_")))
                    {
                        float gap=FootGap(post,oldGround);if(gap<=.04f)continue;
                        var changed=newPosts.Where(p=>p.Filter.name==post.Filter.name).OrderBy(p=>Vector2.Distance(new Vector2(p.Bounds.center.x,p.Bounds.center.z),new Vector2(post.Bounds.center.x,post.Bounds.center.z))).First();
                        float remaining=FootGap(changed,ground);if(remaining>-.05f)throw new InvalidOperationException("Ungrounded saved post: "+owner.name+" gap="+remaining);
                        checks.Add(new Check{Owner=owner.name,Filter=post.Filter.name,Center=post.Bounds.center,Before=gap,After=remaining,Bottom=changed.Bounds.min.y,Anchor=post.Bounds.min.y+Mathf.Min(.7f,post.Bounds.size.y*.4f),LodMeshes=post.Filter.GetComponentInParent<LODGroup>()?.GetLODs().Length??1});
                    }
                    float anchor=checks.Where(c=>c.Owner==owner.name).Select(c=>c.Anchor).DefaultIfEmpty(float.MinValue).Max();
                    foreach(var filter in owner.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var target=Corresponding(filter.transform,oldRoot,root).GetComponent<MeshFilter>();var sourceVertices=filter.sharedMesh.vertices;var output=target.sharedMesh.vertices;if(sourceVertices.Length!=output.Length)throw new InvalidOperationException("Mesh topology changed.");
                        for(int i=0;i<output.Length;i++)
                        {
                            var a=filter.transform.TransformPoint(sourceVertices[i]);var b=target.transform.TransformPoint(output[i]);maxXZ=Mathf.Max(maxXZ,Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z)));if(a.y>=anchor)maxUpper=Mathf.Max(maxUpper,Vector3.Distance(a,b));
                        }
                    }
                }
                if(maxUpper>.001f||maxXZ>.001f)throw new InvalidOperationException("Unintended upper or horizontal change: upper="+maxUpper+", horizontal="+maxXZ);
                CheckProtected(JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Temp+"/protected.json")));
                File.WriteAllText(Reports+"/application.json",JsonConvert.SerializeObject(new{housesInspected=7,foundationsInspected=7,ownersCorrected=checks.Select(c=>c.Owner).Distinct().Count(),supportsExtended=checks.Count,meshes=AssetDatabase.FindAssets("t:Mesh",new[]{Output}).Length,
                    maximumOriginalGap=checks.Max(c=>c.Before),maximumRemainingGap=checks.Max(c=>c.After),maximumUpperChange=maxUpper,maximumXZChange=maxXZ,terrainAndNavigationUnchanged=true,originalPrefabsAndMaterialsUnchanged=true,checks},Formatting.Indented));
            }
            finally{EditorSceneManager.ClosePreviewScene(before);EditorSceneManager.ClosePreviewScene(after);}
            return Validate();
        }
        private static Transform Corresponding(Transform from,Transform oldRoot,Transform newRoot)
        {
            var indices=new Stack<int>();for(var current=from;current!=oldRoot;current=current.parent)indices.Push(current.GetSiblingIndex());var result=newRoot;while(indices.Count>0)result=result.GetChild(indices.Pop());return result;
        }
        public static string Validate()
        {
            var previous=SceneManager.GetActiveScene();var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();foreach(var s in others)s.RemoveData();
            var preview=EditorSceneManager.OpenPreviewScene(ScenePath);var lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);var navInstance=new NavMeshDataInstance();
            try
            {
                SceneManager.SetActiveScene(lighting);var roots=preview.GetRootGameObjects();var root=roots.Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var ground=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();
                var surface=root.GetComponent<NavMeshSurface>();navInstance=NavMesh.AddNavMeshData(surface.navMeshData,surface.transform.position,surface.transform.rotation);
                if(!NavMesh.SamplePosition(Vector3.zero,out var center,1,NavMesh.AllAreas))throw new InvalidOperationException("Navigation center missing.");
                var structural=root.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>().Append(ground).ToArray();int probes=0;
                foreach(Transform anchor in root.Find("04_Layout_Anchors"))
                {
                    float y=float.NegativeInfinity;foreach(var collider in structural)if(collider.Raycast(new Ray(anchor.position+Vector3.up*80,Vector3.down),out var hit,160))y=Mathf.Max(y,hit.point.y);
                    var p=new Vector3(anchor.position.x,y,anchor.position.z);var path=new NavMeshPath();if(float.IsNegativeInfinity(y)||!NavMesh.SamplePosition(p,out var point,1.2f,NavMesh.AllAreas)||Mathf.Abs(point.position.y-y)>.55f||!NavMesh.CalculatePath(point.position,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)throw new InvalidOperationException("Blocked path: "+anchor.name);probes++;
                }
                var nav=NavMesh.CalculateTriangulation();int disconnected=0;for(int i=0;i<nav.indices.Length;i+=3){var p=(nav.vertices[nav.indices[i]]+nav.vertices[nav.indices[i+1]]+nav.vertices[nav.indices[i+2]])/3;var path=new NavMeshPath();if(!NavMesh.CalculatePath(p,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)disconnected++;}
                if(disconnected!=0)throw new InvalidOperationException("Disconnected navigation.");
                var checks=JsonConvert.DeserializeObject<Newtonsoft.Json.Linq.JObject>(File.ReadAllText(Reports+"/application.json"))["checks"].ToObject<Check[]>();int contacts=0;
                foreach(var check in checks)
                {
                    var owner=root.GetComponentsInChildren<Transform>(true).First(t=>t.name==check.Owner);var post=Posts(owner).Where(p=>p.Filter.name==check.Filter).OrderBy(p=>Vector2.Distance(new Vector2(p.Bounds.center.x,p.Bounds.center.z),new Vector2(check.Center.x,check.Center.z))).First();
                    float gap=FootGap(post,ground);if(gap>-.05f)throw new InvalidOperationException("Saved support does not reach soil: "+check.Owner);contacts++;
                }
                int missing=root.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));if(missing!=0)throw new InvalidOperationException("Missing script.");
                CheckProtected(JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Temp+"/protected.json")));
                Capture(preview,roots,root,ground);
                File.WriteAllText(Reports+"/verification.json",JsonConvert.SerializeObject(new{savedSceneReloaded=true,groundedSupports=contacts,connectedProbes=probes,navMeshTriangles=nav.indices.Length/3,disconnectedNavMeshTriangles=disconnected,missingScripts=missing,terrainNavigationAndSharedAssetsUnchanged=true,thirdMapUnchanged=true},Formatting.Indented));
                return "Grounded "+contacts+" supports; "+probes+" connected route probes. Original prefabs, terrain, navigation and third map unchanged.";
            }
            finally{navInstance.Remove();EditorSceneManager.ClosePreviewScene(preview);SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(lighting,true);foreach(var s in others)if(s!=null&&s.isActiveAndEnabled)s.AddData();}
        }
        private static void Capture(Scene preview,GameObject[] roots,Transform root,MeshCollider ground)
        {
            RenderSettings.sun=roots.SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.62f,.49f);
            var probe=new SphericalHarmonicsL2();probe.AddAmbientLight(new Color(.65f,.62f,.49f));RenderSettings.ambientProbe=probe;RenderSettings.fog=true;RenderSettings.fogColor=new Color(.27f,.3f,.20f);RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=45;RenderSettings.fogEndDistance=160;
            var camera=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>()).First();camera.scene=preview;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.orthographic=false;camera.fieldOfView=61;camera.useOcclusionCulling=false;camera.nearClipPlane=.05f;camera.farClipPlane=250;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            foreach(Transform house in root.Find("06_SunkenVillage_Art/01_Stilt_Houses"))
            {
                var b=RenderBounds(house);var back=new Vector3(b.center.x,0,b.center.z).normalized;var side=new Vector3(-back.z,0,back.x);var at=b.center+back*(Mathf.Max(b.extents.x,b.extents.z)+4)+side*3;
                at.y=GroundY(ground,at.x,at.z)+1.3f;camera.transform.position=at;camera.transform.LookAt(new Vector3(b.center.x,GroundY(ground,b.center.x,b.center.z)+1.4f,b.center.z));camera.ResetWorldToCameraMatrix();camera.ResetProjectionMatrix();camera.ResetCullingMatrix();
                var texture=Frame(camera);File.WriteAllBytes(Reports+"/"+house.name+".png",texture.EncodeToPNG());Object.DestroyImmediate(texture);
            }
        }
        private static Texture2D Frame(Camera camera)
        {
            var hdr=RenderTexture.GetTemporary(1400,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);var ldr=RenderTexture.GetTemporary(1400,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var active=RenderTexture.active;var target=camera.targetTexture;var image=new Texture2D(1400,900,TextureFormat.RGB24,false);
            try{camera.targetTexture=hdr;camera.Render();bool srgb=GL.sRGBWrite;try{GL.sRGBWrite=true;Graphics.Blit(hdr,ldr);}finally{GL.sRGBWrite=srgb;}RenderTexture.active=ldr;image.ReadPixels(new Rect(0,0,1400,900),0,0);image.Apply();return image;}
            finally{camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(hdr);RenderTexture.ReleaseTemporary(ldr);}
        }
        private static IEnumerable<Post> Posts(Transform house)
        {
            foreach(var filter in house.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.Contains("LOD0")||!f.transform.parent.GetComponentsInChildren<LODGroup>(true).Any()&&!f.name.Contains("LOD")))
            {
                if(filter.GetComponentInParent<LODGroup>()!=null&&!filter.name.Contains("LOD0"))continue;
                var mesh=filter.sharedMesh;if(mesh==null)continue;var vertices=mesh.vertices;var indices=mesh.triangles;var parents=Enumerable.Range(0,vertices.Length).ToArray();
                int Find(int i){while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}return i;}
                void Join(int a,int b){a=Find(a);b=Find(b);if(a!=b)parents[b]=a;}
                var weld=new Dictionary<string,int>();for(int i=0;i<vertices.Length;i++){var p=vertices[i];string k=Mathf.RoundToInt(p.x*10000)+","+Mathf.RoundToInt(p.y*10000)+","+Mathf.RoundToInt(p.z*10000);if(weld.TryGetValue(k,out int old))Join(i,old);else weld[k]=i;}
                for(int i=0;i<indices.Length;i+=3){Join(indices[i],indices[i+1]);Join(indices[i],indices[i+2]);}
                var all=vertices.Select((p,i)=>new{p=filter.transform.TransformPoint(p),i}).GroupBy(p=>Find(p.i));
                foreach(var component in all)
                {
                    var b=new Bounds(component.First().p,Vector3.zero);foreach(var item in component)b.Encapsulate(item.p);
                    if(b.size.y<.55f||b.size.x>.95f||b.size.z>.95f||b.size.y<Mathf.Max(b.size.x,b.size.z)*1.4f)continue;
                    var houseBounds=RenderBounds(house);if(b.min.y>houseBounds.max.y-Mathf.Min(1f,houseBounds.size.y*.25f))continue;
                    int root=component.Key;var selected=new List<int>();int material=0;
                    for(int sub=0;sub<mesh.subMeshCount;sub++){var tris=mesh.GetTriangles(sub);for(int i=0;i<tris.Length;i+=3)if(Find(tris[i])==root){selected.AddRange(new[]{tris[i],tris[i+1],tris[i+2]});material=sub;}}
                    yield return new Post{Filter=filter,Indices=selected.ToArray(),Bounds=b,Material=material};
                }
            }
        }
        private static Bounds RenderBounds(Transform t)
        {
            var renderers=t.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)&&!r.name.StartsWith("Extended_",StringComparison.Ordinal)).ToArray();var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);return b;
        }
        public static string Audit()
        {
            Directory.CreateDirectory(Temp);var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var root=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var houses=root.Find("06_SunkenVillage_Art/01_Stilt_Houses");var ground=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();
                var records=new List<object>();foreach(Transform house in houses)
                {
                    var posts=Posts(house).ToArray();records.Add(new{house=house.name,posts=posts.Select(p=>new{filter=p.Filter.name,min=V(p.Bounds.min),max=V(p.Bounds.max),size=V(p.Bounds.size),gap=p.Bounds.min.y-GroundY(ground,p.Bounds.center.x,p.Bounds.center.z),triangles=p.Indices.Length/3}).ToArray()});
                }
                var decks=root.Find("06_SunkenVillage_Art/07_Docks_and_Props").Cast<Transform>().Where(t=>t.name.EndsWith("_Stilt_Deck",StringComparison.Ordinal)).ToArray();
                File.WriteAllText(Temp+"/decks.json",JsonConvert.SerializeObject(decks.Select(t=>new{name=t.name,filters=t.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.Contains("LOD0")).Select(f=>new{f.name,bounds=V(f.GetComponent<Renderer>().bounds.size),min=V(f.GetComponent<Renderer>().bounds.min)}),posts=Posts(t).Select(p=>new{p.Filter.name,gap=p.Bounds.min.y-GroundY(ground,p.Bounds.center.x,p.Bounds.center.z),size=V(p.Bounds.size)})}),Formatting.Indented));
                File.WriteAllText(Temp+"/audit.json",JsonConvert.SerializeObject(records,Formatting.Indented));return "Audited seven houses and "+decks.Length+" foundations; see audit.json and decks.json.";
            }
            finally{if(!loaded)EditorSceneManager.ClosePreviewScene(scene);}
        }
        private static float GroundY(MeshCollider ground,float x,float z)
        {
            if(!ground.Raycast(new Ray(new Vector3(x,150,z),Vector3.down),out var hit,300))throw new InvalidOperationException("No ground below support.");return hit.point.y;
        }
        private static float FootGap(Post post,MeshCollider ground)
        {
            var vertices=post.Filter.sharedMesh.vertices;return post.Indices.Distinct().Select(i=>post.Filter.transform.TransformPoint(vertices[i])).Where(p=>p.y<=post.Bounds.min.y+.035f).Max(p=>p.y-GroundY(ground,p.x,p.z));
        }
        private static object V(Vector3 v)=>new{x=v.x,y=v.y,z=v.z};
    }
}
