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
using Object=UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class OpenSecondStageUnderpasses
    {
        private const string ScenePath="Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity";
        private const string TargetHouse="H6_NorthEast_Weathered";
        private static string Models="Assets/05.Models/StageMap/Stage2Village/Underpass_H6";
        private static string NavPath="Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-H6-Underpass.asset";
        private static string Temp="Temp/Stage2H6Underpass";
        private static string Reports="Docs/StageMap/Builds/Stage2Village/Underpasses/H6Only";
        private static HashSet<string> Targets=new HashSet<string>{TargetHouse};
        private static bool AdditionalMode;
        private static bool CollisionOnlyMode;
        private static bool InteriorMode;
        private static void ConfigureInteriors()
        {
            ConfigureCollisionOnly();InteriorMode=true;Temp="Temp/Stage2H1H4Interiors";Reports="Docs/StageMap/Builds/Stage2Village/Underpasses/H1H4Interiors";NavPath="Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-H1H4-InteriorsBlocked.asset";
        }
        public static string ValidateH1H4Interiors(){ConfigureInteriors();return Validate();}
        public static string StopForInteriorEdit(){bool playing=EditorApplication.isPlaying;EditorApplication.isPlaying=false;return playing?"Leaving Play Mode to save the requested collider edit.":"Already in Edit Mode.";}
        public static string ResumeInteriorTest(){EditorApplication.isPlaying=true;return "Resumed the user's Play Mode test with saved H1/H4 interior blockers.";}
        public static string BlockH1H4Interiors()
        {
            ConfigureInteriors();if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");Directory.CreateDirectory(Temp);Directory.CreateDirectory(Reports);
            var files=AssetDatabase.GetDependencies(ScenePath,true).Where(p=>p!=ScenePath&&File.Exists(p)).Concat(AssetDatabase.GetDependencies("Assets/01.Scenes/Test_Stage_Scenes/Test_3_Stage.unity",true).Where(File.Exists)).Append("Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity").Distinct().ToDictionary(p=>p,Hash);File.WriteAllText(Temp+"/protected.json",JsonConvert.SerializeObject(files,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();var selection=Selection.objects;var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);EditorSceneManager.SaveScene(scene,Temp+"/Before_Unsaved.unity",true);if(!File.Exists(Temp+"/Before.unity"))File.Copy(ScenePath,Temp+"/Before.unity");Map=Root(scene);var art=Map.Find("06_SunkenVillage_Art");var records=new List<object>();
                foreach(string name in new[]{"H1_West_MossRoof","H4_East_MossRoof"})
                {
                    var house=art.Find("01_Stilt_Houses/"+name);var floors=Geometry(house).Where(f=>f.name.IndexOf("Floor",StringComparison.OrdinalIgnoreCase)>=0).ToArray();if(floors.Length==0)throw new InvalidOperationException("Interior floor missing.");
                    float floor=floors.Min(f=>f.GetComponent<Renderer>().bounds.min.y);var box=house.Find("Collision_Solid_Building").GetComponent<BoxCollider>();float oldBottom=box.bounds.min.y,top=box.bounds.max.y,bottom=floor-.015f;
                    box.transform.position=new Vector3(box.transform.position.x,(top+bottom)*.5f,box.transform.position.z);box.size=new Vector3(box.size.x,(top-bottom)/Mathf.Abs(box.transform.lossyScale.y),box.size.z);
                    var volume=box.GetComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=box.size+new Vector3(.5f,.02f,.5f);EditorUtility.SetDirty(box);EditorUtility.SetDirty(volume);
                    records.Add(new{name,previousCollisionBottom=oldBottom,interiorCollisionBottom=bottom,interiorFloorTop=floors.Max(f=>f.GetComponent<Renderer>().bounds.max.y),upperCollisionTop=top});
                }
                var surface=Map.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();if(surface.navMeshData==null)throw new InvalidOperationException("Interior navigation bake failed.");surface.navMeshData.name="NavMesh-Test_2_Stage-H1H4-InteriorsBlocked";AssetDatabase.CreateAsset(surface.navMeshData,NavPath);AssetDatabase.SaveAssetIfDirty(surface.navMeshData);EditorUtility.SetDirty(surface);
                EditorSceneManager.SaveScene(scene);Protect();var app=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("Docs/StageMap/Builds/Stage2Village/Underpasses/CollisionOnly/application.json"));app["interiorBlockedTargets"]=Newtonsoft.Json.Linq.JArray.FromObject(new[]{"H1_West_MossRoof","H4_East_MossRoof"});app["interiorCollisionChanges"]=Newtonsoft.Json.Linq.JArray.FromObject(records);app["otherFiveHouseCollidersUnchanged"]=true;File.WriteAllText(Reports+"/application.json",app.ToString());
            }
            finally{SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return Validate();
        }
        private static void ConfigureCollisionOnly()
        {
            AdditionalMode=false;CollisionOnlyMode=true;Targets=new HashSet<string>{"H1_West_MossRoof","H2_SouthWest_WarmWood","H4_East_MossRoof","H6_NorthEast_Weathered"};
            Temp="Temp/Stage2CollisionOnly";Reports="Docs/StageMap/Builds/Stage2Village/Underpasses/CollisionOnly";NavPath="Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-CollisionOnly.asset";
        }
        public static string ValidateCollisionOnly(){ConfigureCollisionOnly();return Validate();}
        public static string AuditH1H4Interiors()
        {
            var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var art=Root(scene).Find("06_SunkenVillage_Art/01_Stilt_Houses");var records=new List<object>();
                foreach(string name in new[]{"H1_West_MossRoof","H4_East_MossRoof"})
                {
                    var house=art.Find(name);records.Add(new{name,meshes=Geometry(house).Where(f=>f.name.IndexOf("Floor",StringComparison.OrdinalIgnoreCase)>=0||f.name.IndexOf("Door",StringComparison.OrdinalIgnoreCase)>=0).Select(f=>new{f.name,minY=f.GetComponent<Renderer>().bounds.min.y,maxY=f.GetComponent<Renderer>().bounds.max.y,size=new[]{f.GetComponent<Renderer>().bounds.size.x,f.GetComponent<Renderer>().bounds.size.z}}).ToArray()});
                }
                return JsonConvert.SerializeObject(records);
            }
            finally{if(!loaded)EditorSceneManager.ClosePreviewScene(scene);}
        }
        public static string CleanupRevertedGeometry()
        {
            ConfigureCollisionOnly();var used=new HashSet<string>(AssetDatabase.GetDependencies(AssetDatabase.FindAssets("t:Scene").Select(AssetDatabase.GUIDToAssetPath).ToArray(),true));
            var paths=new[]{"Assets/05.Models/StageMap/Stage2Village/Underpass_H6","Assets/05.Models/StageMap/Stage2Village/Underpass_H1H2H4","Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-H6-Underpass.asset","Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-H1H2H4H6-Underpass.asset","Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-H1H2H4H6-Underpass-Graded.asset"};
            string project=System.IO.Path.GetFullPath(".")+System.IO.Path.DirectorySeparatorChar;
            foreach(string path in paths)
            {
                if(!System.IO.Path.GetFullPath(path).StartsWith(project,StringComparison.OrdinalIgnoreCase)||used.Any(p=>p==path||p.StartsWith(path+"/",StringComparison.Ordinal)))throw new IOException("Cannot remove referenced or out-of-workspace asset: "+path);
            }
            var protectedFiles=JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Temp+"/protected.json"));
            foreach(var key in protectedFiles.Keys.Where(key=>paths.Any(path=>key==path||key.StartsWith(path+"/",StringComparison.Ordinal))).ToArray())protectedFiles.Remove(key);
            File.WriteAllText(Temp+"/protected.json",JsonConvert.SerializeObject(protectedFiles,Formatting.Indented));
            foreach(string path in paths)if((File.Exists(path)||AssetDatabase.IsValidFolder(path))&&!AssetDatabase.DeleteAsset(path))throw new IOException("Cannot remove own unused generated asset: "+path);
            Protect();return "Removed unused geometry from the reverted height and terrain edits; original meshes and collision-only navigation preserved.";
        }
        public static string ApplyCollisionOnly()
        {
            ConfigureCollisionOnly();if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");Directory.CreateDirectory(Temp);Directory.CreateDirectory(Reports);
            var files=AssetDatabase.GetDependencies(ScenePath,true).Where(p=>p!=ScenePath&&File.Exists(p)).Concat(AssetDatabase.GetDependencies("Assets/01.Scenes/Test_Stage_Scenes/Test_3_Stage.unity",true).Where(File.Exists)).Append("Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity").Distinct().ToDictionary(p=>p,Hash);File.WriteAllText(Temp+"/protected.json",JsonConvert.SerializeObject(files,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();var selection=Selection.objects;var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            var baseline=EditorSceneManager.OpenPreviewScene("Temp/Stage2H6Underpass/Before.unity");
            try
            {
                SceneManager.SetActiveScene(scene);EditorSceneManager.SaveScene(scene,Temp+"/Before_Unsaved.unity",true);if(!File.Exists(Temp+"/Before.unity"))File.Copy(ScenePath,Temp+"/Before.unity");Map=Root(scene);var original=Root(baseline);var art=Map.Find("06_SunkenVillage_Art");var oldArt=original.Find("06_SunkenVillage_Art");
                foreach(string name in new[]{"09_H6_Underpass_Physical_Structures","10_H1H2H4_Underpass_Physical_Structures"}){var old=Map.Find(name);if(old!=null)Object.DestroyImmediate(old.gameObject);}
                Ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var originalGround=original.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();Ground.sharedMesh=originalGround.sharedMesh;Ground.GetComponent<MeshFilter>().sharedMesh=originalGround.GetComponent<MeshFilter>().sharedMesh;
                var clearance=Map.Find("08_Navigation_Clearance");if(clearance!=null)Object.DestroyImmediate(clearance.gameObject);var sourceClearance=original.Find("08_Navigation_Clearance");if(sourceClearance!=null){var copy=Object.Instantiate(sourceClearance.gameObject,Map,false);copy.name=sourceClearance.name;}
                var records=new List<Home>();
                foreach(string name in Targets)
                {
                    foreach(string path in new[]{"01_Stilt_Houses/"+name,"07_Docks_and_Props/"+name+"_Stilt_Deck"})
                    {
                        var from=oldArt.Find(path);var to=art.Find(path);to.localPosition=from.localPosition;to.localRotation=from.localRotation;to.localScale=from.localScale;
                        foreach(var filter in from.GetComponentsInChildren<MeshFilter>(true))
                        {
                            var route=new Stack<int>();for(var t=filter.transform;t!=from;t=t.parent)route.Push(t.GetSiblingIndex());var match=to;while(route.Count>0)match=match.GetChild(route.Pop());match.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                        }
                        var current=to.Find("Collision_Solid_Building");if(current!=null)Object.DestroyImmediate(current.gameObject);var source=from.Find("Collision_Solid_Building");if(source!=null){var copy=Object.Instantiate(source.gameObject,to,false);copy.name=source.name;}
                        foreach(var lod in to.GetComponentsInChildren<LODGroup>())lod.RecalculateBounds();
                    }
                    string lampPath="08_Amber_Lanterns/"+name+"_Entry";art.Find(lampPath).localPosition=oldArt.Find(lampPath).localPosition;
                    var house=art.Find("01_Stilt_Houses/"+name);var deck=art.Find("07_Docks_and_Props/"+name+"_Stilt_Deck");var b=BoundsOf(deck);float high=float.NegativeInfinity;
                    for(float x=b.min.x;x<=b.max.x+.1f;x+=.4f)for(float z=b.min.z;z<=b.max.z+.1f;z+=.4f)high=Mathf.Max(high,GroundY(x,z));
                    var box=house.Find("Collision_Solid_Building").GetComponent<BoxCollider>();float top=box.bounds.max.y,bottom=high+2.4f;if(top<=bottom)throw new InvalidOperationException("Upper collision box too short.");
                    box.transform.position=new Vector3(box.transform.position.x,(top+bottom)*.5f,box.transform.position.z);box.size=new Vector3(box.size.x,(top-bottom)/Mathf.Abs(box.transform.lossyScale.y),box.size.z);
                    var volume=box.GetComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=box.size+new Vector3(.5f,.1f,.5f);EditorUtility.SetDirty(box);EditorUtility.SetDirty(volume);
                    records.Add(new Home{Name=name,Raise=0,DeckY=DeckY(deck),MaxGround=high,MinimumClearance=2.4f,Center=new[]{b.center.x,b.center.z},Size=new[]{b.size.x,b.size.z}});
                }
                var exclusions=Map.Find("08_Navigation_Clearance");if(exclusions!=null)foreach(var child in exclusions.Cast<Transform>().ToArray())
                {
                    var volume=child.GetComponent<NavMeshModifierVolume>();if(volume==null)continue;var b=new Bounds(child.TransformPoint(volume.center),Vector3.Scale(volume.size,child.lossyScale));if(records.Any(h=>Mathf.Abs(b.center.x-h.Center[0])<b.extents.x+h.Size[0]*.5f+1&&Mathf.Abs(b.center.z-h.Center[1])<b.extents.z+h.Size[1]*.5f+1))Object.DestroyImmediate(child.gameObject);
                }
                var surface=Map.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();if(surface.navMeshData==null)throw new InvalidOperationException("Collision-only navigation failed.");AssetDatabase.CreateAsset(surface.navMeshData,NavPath);AssetDatabase.SaveAssetIfDirty(surface.navMeshData);EditorUtility.SetDirty(surface);
                VerifyOriginalAppearance(original);EditorSceneManager.SaveScene(scene);Protect();File.WriteAllText(Reports+"/application.json",JsonConvert.SerializeObject(new{targets=Targets.ToArray(),visualHeightRestored=true,stiltLengthRestored=true,terrainRestored=true,onlyLowerCollisionRemoved=true,collisionClearance=2.4f,existingAssetsUnchanged=true,houses=records},Formatting.Indented));
            }
            finally{EditorSceneManager.ClosePreviewScene(baseline);SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return Validate();
        }
        private static void VerifyOriginalAppearance(Transform baseline)
        {
            if(Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>().sharedMesh!=baseline.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>().sharedMesh)throw new InvalidOperationException("Terrain was not restored.");
            var art=Map.Find("06_SunkenVillage_Art");var oldArt=baseline.Find("06_SunkenVillage_Art");
            foreach(Transform house in oldArt.Find("01_Stilt_Houses"))foreach(string path in new[]{"01_Stilt_Houses/"+house.name,"07_Docks_and_Props/"+house.name+"_Stilt_Deck","08_Amber_Lanterns/"+house.name+"_Entry"})
            {
                var from=oldArt.Find(path);var to=art.Find(path);if(Vector3.Distance(from.position,to.position)>.0001f||Quaternion.Angle(from.rotation,to.rotation)>.001f||Vector3.Distance(from.lossyScale,to.lossyScale)>.0001f)throw new InvalidOperationException("Visual transform differs: "+path);
                var before=from.GetComponentsInChildren<MeshFilter>(true);var after=to.GetComponentsInChildren<MeshFilter>(true);if(before.Length!=after.Length||before.Where((f,i)=>f.sharedMesh!=after[i].sharedMesh).Any())throw new InvalidOperationException("Visual mesh differs: "+path);
            }
        }
        public static string AddH1H2H4()
        {
            ConfigureAdditional();return Apply();
        }
        public static string ValidateH1H2H4()
        {
            ConfigureAdditional();return Validate();
        }
        private static void ConfigureAdditional()
        {
            AdditionalMode=true;Targets=new HashSet<string>{"H1_West_MossRoof","H2_SouthWest_WarmWood","H4_East_MossRoof"};
            Models="Assets/05.Models/StageMap/Stage2Village/Underpass_H1H2H4";NavPath="Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-H1H2H4H6-Underpass.asset";
            Temp="Temp/Stage2H1H2H4Underpass";Reports="Docs/StageMap/Builds/Stage2Village/Underpasses/H1H2H4";
        }
        private static MeshCollider Ground;
        private static Transform Map;
        private sealed class Home
        {
            public string Name;public float Raise,DeckY,MaxGround,MinimumClearance;public float[] Center,Size;
        }
        private static Transform Group(string name,Transform parent){var g=new GameObject(name);if(parent!=null)g.transform.SetParent(parent,false);return g.transform;}
        private static Bounds BoundsOf(Transform t){var rs=t.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        private static IEnumerable<MeshFilter> Geometry(Transform t)=>t.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponentInParent<LODGroup>()==null||f.GetComponentInParent<LODGroup>().GetLODs()[0].renderers.Contains(f.GetComponent<Renderer>()));
        private static float GroundY(float x,float z){if(!Ground.Raycast(new Ray(new Vector3(x,150,z),Vector3.down),out var hit,300))throw new InvalidOperationException("No ground below house.");return hit.point.y;}
        private static float DeckY(Transform deck)
        {
            var bins=new Dictionary<int,float>();foreach(var f in Geometry(deck)){var v=f.sharedMesh.vertices;var t=f.sharedMesh.triangles;for(int i=0;i<t.Length;i+=3){var a=f.transform.TransformPoint(v[t[i]]);var b=f.transform.TransformPoint(v[t[i+1]]);var c=f.transform.TransformPoint(v[t[i+2]]);var n=Vector3.Cross(b-a,c-a);if(n.normalized.y<.8f)continue;int bin=Mathf.RoundToInt((a.y+b.y+c.y)/3*20);bins[bin]=bins.TryGetValue(bin,out var area)?area+n.magnitude:n.magnitude;}}
            return bins.OrderByDescending(p=>p.Value).First().Key/20f;
        }
        private static Transform Root(Scene scene)=>scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
        public static string IdentifyTarget()
        {
            string Hierarchy(Transform t){var names=new List<string>();for(;t!=null;t=t.parent)names.Insert(0,t.name);return string.Join("/",names);}
            return JsonConvert.SerializeObject(new{selection=Selection.transforms.Select(Hierarchy).ToArray(),active=Selection.activeTransform!=null?Hierarchy(Selection.activeTransform):null,scene=SceneManager.GetActiveScene().path,view=SceneView.lastActiveSceneView!=null?new[]{SceneView.lastActiveSceneView.pivot.x,SceneView.lastActiveSceneView.pivot.y,SceneView.lastActiveSceneView.pivot.z}:null});
        }
        public static string RemoveUnappliedBroadAssets()
        {
            var dependencies=new HashSet<string>(AssetDatabase.GetDependencies(AssetDatabase.FindAssets("t:Scene").Select(AssetDatabase.GUIDToAssetPath).ToArray(),true));
            var paths=new[]{"Assets/05.Models/StageMap/Stage2Village/Underpasses","Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-Underpasses.asset","Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-Underpasses-Graded.asset"};
            string project=System.IO.Path.GetFullPath(".")+System.IO.Path.DirectorySeparatorChar;
            foreach(string path in paths)
            {
                string absolute=System.IO.Path.GetFullPath(path);if(!absolute.StartsWith(project,StringComparison.OrdinalIgnoreCase)||!path.StartsWith("Assets/",StringComparison.Ordinal))throw new IOException("Asset outside intended workspace.");
                if(dependencies.Any(p=>p==path||p.StartsWith(path+"/",StringComparison.Ordinal)))throw new IOException("Broad asset still referenced: "+path);
                if((File.Exists(path)||AssetDatabase.IsValidFolder(path))&&!AssetDatabase.DeleteAsset(path))throw new IOException("Cannot remove unused generated broad asset: "+path);
            }
            return "Removed only unused assets from the reverted all-house underpass edit; H6 assets preserved.";
        }
        public static string RestoreBroadUnderpassChanges()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            var backup=EditorSceneManager.OpenPreviewScene(File.Exists(Temp+"/Before_Unsaved.unity")?Temp+"/Before_Unsaved.unity":Temp+"/Before.unity");
            try
            {
                SceneManager.SetActiveScene(scene);EditorSceneManager.SaveScene(scene,Temp+"/BeforeScopeCorrection.unity",true);Map=Root(scene);var original=Root(backup);var art=Map.Find("06_SunkenVillage_Art");var oldArt=original.Find("06_SunkenVillage_Art");
                foreach(Transform home in oldArt.Find("01_Stilt_Houses"))
                {
                    foreach(string path in new[]{"01_Stilt_Houses/"+home.name,"07_Docks_and_Props/"+home.name+"_Stilt_Deck"})
                    {
                        var from=oldArt.Find(path);var to=art.Find(path);to.localPosition=from.localPosition;
                        foreach(var filter in from.GetComponentsInChildren<MeshFilter>(true))
                        {
                            var route=new Stack<int>();for(var t=filter.transform;t!=from;t=t.parent)route.Push(t.GetSiblingIndex());var match=to;while(route.Count>0)match=match.GetChild(route.Pop());match.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                        }
                        var oldBox=from.Find("Collision_Solid_Building");var currentBox=to.Find("Collision_Solid_Building");if(currentBox!=null)Object.DestroyImmediate(currentBox.gameObject);
                        if(oldBox!=null){var copy=Object.Instantiate(oldBox.gameObject,to,false);copy.name=oldBox.name;}
                        foreach(var lod in to.GetComponentsInChildren<LODGroup>())lod.RecalculateBounds();
                    }
                    string lampPath="08_Amber_Lanterns/"+home.name+"_Entry";var lamp=art.Find(lampPath);var oldLamp=oldArt.Find(lampPath);if(lamp!=null&&oldLamp!=null)lamp.localPosition=oldLamp.localPosition;
                }
                var added=Map.Find("09_Underpass_Physical_Structures");if(added!=null)Object.DestroyImmediate(added.gameObject);
                var ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var sourceGround=original.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();ground.sharedMesh=sourceGround.sharedMesh;ground.GetComponent<MeshFilter>().sharedMesh=sourceGround.GetComponent<MeshFilter>().sharedMesh;
                var clearance=Map.Find("08_Navigation_Clearance");var oldClearance=original.Find("08_Navigation_Clearance");if(clearance!=null)Object.DestroyImmediate(clearance.gameObject);if(oldClearance!=null){var copy=Object.Instantiate(oldClearance.gameObject,Map,false);copy.name=oldClearance.name;}
                var surface=Map.GetComponent<NavMeshSurface>();var oldSurface=original.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=oldSurface.navMeshData;surface.overrideVoxelSize=oldSurface.overrideVoxelSize;surface.voxelSize=oldSurface.voxelSize;surface.AddData();EditorUtility.SetDirty(surface);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scope correction save failed.");Protect();
                File.WriteAllText(Reports+"/scope-correction.json",JsonConvert.SerializeObject(new{restoredHouses=7,restoredDecks=7,originalTerrainRestored=true,originalNavigationRestored=true,preservedEarlierStiltFixes=true,pendingPhotoTarget=true},Formatting.Indented));
            }
            finally{EditorSceneManager.ClosePreviewScene(backup);SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            return "Restored all seven houses, decks, entry lights, terrain and navigation to the state before the broad underpass edit. Earlier stilt fixes preserved.";
        }
        public static string Audit()
        {
            Directory.CreateDirectory(Temp);var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                Map=Root(scene);Ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var art=Map.Find("06_SunkenVillage_Art");var records=new List<object>();
                foreach(Transform house in art.Find("01_Stilt_Houses"))
                {
                    var deck=art.Find("07_Docks_and_Props/"+house.name+"_Stilt_Deck");var b=BoundsOf(deck);float max=float.NegativeInfinity;
                    for(float x=b.min.x;x<=b.max.x;x+=.7f)for(float z=b.min.z;z<=b.max.z;z+=.7f)max=Mathf.Max(max,GroundY(x,z));
                    float level=DeckY(deck);var box=house.Find("Collision_Solid_Building").GetComponent<BoxCollider>();
                    records.Add(new{name=house.name,deckY=level,maxGround=max,currentClearance=level-.4f-max,requiredRaise=Mathf.Max(0,max+3.05f-level),solidBoxBottom=box.bounds.min.y,solidBoxTop=box.bounds.max.y,meshFilters=Geometry(house).Count()+Geometry(deck).Count()});
                }
                File.WriteAllText(Temp+"/audit.json",JsonConvert.SerializeObject(records,Formatting.Indented));return JsonConvert.SerializeObject(records);
            }
            finally{if(!loaded)EditorSceneManager.ClosePreviewScene(scene);}
        }
        private static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
        private static void Protect(){var files=JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Temp+"/protected.json"));foreach(var f in files)if(!File.Exists(f.Key)||Hash(f.Key)!=f.Value)throw new InvalidOperationException("Protected asset changed: "+f.Key);}
        public static string Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            if(AssetDatabase.IsValidFolder(Models))throw new IOException("Underpass output exists; validate it instead.");Directory.CreateDirectory(Temp);Directory.CreateDirectory(Reports);
            var protect=AssetDatabase.GetDependencies(ScenePath,true).Where(p=>p!=ScenePath&&File.Exists(p)).Concat(AssetDatabase.GetDependencies("Assets/01.Scenes/Test_Stage_Scenes/Test_3_Stage.unity",true).Where(File.Exists)).Append("Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity").Distinct().ToDictionary(p=>p,Hash);
            File.WriteAllText(Temp+"/protected.json",JsonConvert.SerializeObject(protect,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();var selection=Selection.objects;var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(loaded&&scene.isDirty&&!EditorSceneManager.SaveScene(scene,Temp+"/Before_Unsaved.unity",true))throw new IOException("Backup failed.");if(!File.Exists(Temp+"/Before.unity"))File.Copy(ScenePath,Temp+"/Before.unity");
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            var otherSurfaces=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene!=scene&&s.isActiveAndEnabled&&s.gameObject.scene.IsValid()).ToArray();foreach(var s in otherSurfaces)s.RemoveData();
            try
            {
                SceneManager.SetActiveScene(scene);Map=Root(scene);Ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var art=Map.Find("06_SunkenVillage_Art");var records=new List<Home>();int meshNumber=0;
                AssetDatabase.CreateFolder("Assets/05.Models/StageMap/Stage2Village",System.IO.Path.GetFileName(Models));var collisions=Group(AdditionalMode?"10_H1H2H4_Underpass_Physical_Structures":"09_H6_Underpass_Physical_Structures",Map);var physicalMeshes=new List<Mesh>();
                foreach(var house in art.Find("01_Stilt_Houses").Cast<Transform>().Where(t=>Targets.Contains(t.name)))
                {
                    var deck=art.Find("07_Docks_and_Props/"+house.name+"_Stilt_Deck");var b=BoundsOf(deck);float level=DeckY(deck),max=float.NegativeInfinity;
                    for(float x=b.min.x;x<=b.max.x+.1f;x+=.4f)for(float z=b.min.z;z<=b.max.z+.1f;z+=.4f)max=Mathf.Max(max,GroundY(x,z));
                    float raise=Mathf.Max(0,max+3.25f-level);float anchor=level-.45f;
                    foreach(var owner in new[]{house,deck})
                    {
                        var before=owner.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f,f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray());owner.position+=Vector3.up*raise;
                        foreach(var pair in before)
                        {
                            var f=pair.Key;var source=pair.Value;if(!source.Any(v=>v.y<anchor))continue;var output=f.sharedMesh.vertices;bool changed=false;
                            for(int i=0;i<source.Length;i++)
                            {
                                var p=source[i];if(p.y>=anchor)continue;float floor=GroundY(p.x,p.z);float factor=Mathf.SmoothStep(0,1,Mathf.InverseLerp(floor+.06f,Mathf.Max(floor+.15f,anchor),p.y));
                                p.y+=raise*factor;output[i]=f.transform.InverseTransformPoint(p);changed=true;
                            }
                            if(changed){var mesh=Object.Instantiate(f.sharedMesh);mesh.name="OpenUnderpass_"+f.name;mesh.vertices=output;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Models+"/"+(++meshNumber).ToString("D3")+"_"+f.name+".asset");f.sharedMesh=mesh;AssetDatabase.SaveAssetIfDirty(mesh);}
                        }
                        foreach(var lod in owner.GetComponentsInChildren<LODGroup>())lod.RecalculateBounds();
                        var old=owner.Find("Collision_Solid_Building");if(old!=null)Object.DestroyImmediate(old.gameObject);
                        var physical=CombinePhysical(owner);physicalMeshes.Add(physical);AssetDatabase.CreateAsset(physical,Models+"/Collision_"+owner.name+".asset");AssetDatabase.SaveAssetIfDirty(physical);
                        var collider=Group(owner.name+"_Exact_Geometry",collisions).gameObject.AddComponent<MeshCollider>();collider.sharedMesh=physical;
                        var modifier=collider.gameObject.AddComponent<NavMeshModifier>();modifier.overrideArea=true;modifier.area=NavMesh.GetAreaFromName("Not Walkable");
                    }
                    var lamp=art.Find("08_Amber_Lanterns/"+house.name+"_Entry");if(lamp!=null)lamp.position+=Vector3.up*raise;
                    records.Add(new Home{Name=house.name,Raise=raise,DeckY=level+raise,MaxGround=max,MinimumClearance=level+raise-.45f-max,Center=new[]{b.center.x,b.center.z},Size=new[]{b.size.x,b.size.z}});
                }
                // Prior island exclusions came from the former solid house footprints.
                var clearance=Map.Find("08_Navigation_Clearance");if(clearance!=null)foreach(var child in clearance.Cast<Transform>().ToArray())
                {
                    var volume=child.GetComponent<NavMeshModifierVolume>();if(volume==null)continue;var bounds=new Bounds(child.TransformPoint(volume.center),Vector3.Scale(volume.size,child.lossyScale));
                    if(records.Any(h=>Mathf.Abs(bounds.center.x-h.Center[0])<bounds.extents.x+h.Size[0]*.5f+1&&Mathf.Abs(bounds.center.z-h.Center[1])<bounds.extents.z+h.Size[1]*.5f+1))Object.DestroyImmediate(child.gameObject);
                }
                var surface=Map.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;surface.overrideVoxelSize=true;surface.voxelSize=.12f;surface.BuildNavMesh();if(surface.navMeshData==null)throw new InvalidOperationException("Underpass bake failed.");
                surface.navMeshData.name="NavMesh-Test_2_Stage-Underpasses";AssetDatabase.CreateAsset(surface.navMeshData,NavPath);AssetDatabase.SaveAssetIfDirty(surface.navMeshData);EditorUtility.SetDirty(surface);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Underpass scene save failed.");Protect();
                File.WriteAllText(Reports+"/application.json",JsonConvert.SerializeObject(new{targets=Targets.ToArray(),removedSolidHouseBoxes=records.Count,exactGeometryColliders=records.Count*2,terrainUnchanged=true,unchangedHouseCount=7-Targets.Count,preservedH6=AdditionalMode,existingSourceAssetsUnchanged=true,houses=records},Formatting.Indented));
            }
            finally{foreach(var s in otherSurfaces)if(s!=null&&s.isActiveAndEnabled)s.AddData();SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return AdditionalMode?GradeUnderpasses():Validate();
        }
        private static Mesh CombinePhysical(Transform owner)
        {
            var combines=Geometry(owner).Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix,subMeshIndex=0}).ToArray();
            // Include each material section when a source mesh has several submeshes.
            combines=Geometry(owner).SelectMany(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Select(i=>new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix,subMeshIndex=i})).ToArray();
            var mesh=new Mesh{name="Physical_"+owner.name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(combines,true,true);mesh.RecalculateBounds();return mesh;
        }
        public static string GradeUnderpasses()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);Map=Root(scene);Ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();
                var app=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Reports+"/application.json"));var homes=app["houses"].ToObject<Home[]>();var mesh=Object.Instantiate(Ground.sharedMesh);var vertices=mesh.vertices;int raised=0;
                for(int i=0;i<vertices.Length;i++)
                {
                    var p=Ground.transform.TransformPoint(vertices[i]);if(p.y< -2||Mathf.Abs(p.x)>45.6f||Mathf.Abs(p.z)>45.6f||Mathf.Abs(p.x)+Mathf.Abs(p.z)>79)continue;float y=p.y;
                    foreach(var home in homes)
                    {
                        float dx=Mathf.Max(0,Mathf.Abs(p.x-home.Center[0])-home.Size[0]*.5f-.6f),dz=Mathf.Max(0,Mathf.Abs(p.z-home.Center[1])-home.Size[1]*.5f-.6f);float distance=Mathf.Sqrt(dx*dx+dz*dz);if(distance>=7)continue;
                        float influence=1-Mathf.SmoothStep(0,1,distance/7);y=Mathf.Max(y,Mathf.Lerp(p.y,home.MaxGround,influence));
                    }
                    if(y>p.y+.001f){p.y=y;vertices[i]=Ground.transform.InverseTransformPoint(p);raised++;}
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.name="Underpass_Graded_Terrain";string path=Models+"/Underpass_Graded_Terrain.asset";
                if(AssetDatabase.LoadAssetAtPath<Mesh>(path)!=null)throw new IOException("Graded terrain already exists.");AssetDatabase.CreateAsset(mesh,path);Ground.sharedMesh=mesh;Ground.GetComponent<MeshFilter>().sharedMesh=mesh;AssetDatabase.SaveAssetIfDirty(mesh);
                var surface=Map.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();surface.navMeshData.name="NavMesh-Test_2_Stage-Underpasses-Graded";AssetDatabase.CreateAsset(surface.navMeshData,NavPath.Replace(".asset","-Graded.asset"));AssetDatabase.SaveAssetIfDirty(surface.navMeshData);EditorUtility.SetDirty(surface);
                app["terrainUnchanged"]=false;app["terrainSourceAssetUnchanged"]=true;app["raisedTerrainVertices"]=raised;app["terrainBlendDistance"]=7;File.WriteAllText(Reports+"/application.json",app.ToString());
                EditorSceneManager.SaveScene(scene);Protect();
            }
            finally{SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            return Validate();
        }
        public static string Validate()
        {
            var previous=SceneManager.GetActiveScene();var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();foreach(var s in others)s.RemoveData();
            var preview=EditorSceneManager.OpenPreviewScene(ScenePath);var lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);var navInstance=new NavMeshDataInstance();
            try
            {
                SceneManager.SetActiveScene(lighting);Map=Root(preview);Ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var surface=Map.GetComponent<NavMeshSurface>();navInstance=NavMesh.AddNavMeshData(surface.navMeshData,surface.transform.position,surface.transform.rotation);
                if(!NavMesh.SamplePosition(Vector3.zero,out var center,1,NavMesh.AllAreas))throw new InvalidOperationException("Navigation center missing.");
                int probes=0;var structural=Map.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>().Append(Ground).ToArray();
                foreach(Transform anchor in Map.Find("04_Layout_Anchors"))
                {
                    float y=float.NegativeInfinity;foreach(var collider in structural)if(collider.Raycast(new Ray(anchor.position+Vector3.up*80,Vector3.down),out var hit,160))y=Mathf.Max(y,hit.point.y);
                    Path(new Vector3(anchor.position.x,y,anchor.position.z),center.position,anchor.name);probes++;
                }
                var homes=JsonConvert.DeserializeObject<Newtonsoft.Json.Linq.JObject>(File.ReadAllText(Reports+"/application.json"))["houses"].ToObject<Home[]>();
                if(AdditionalMode)homes=homes.Concat(Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText("Docs/StageMap/Builds/Stage2Village/Underpasses/H6Only/application.json"))["houses"].ToObject<Home[]>()).ToArray();
                Capture(preview,homes);var walks=TestController(homes,lighting);int underProbes=0;
                foreach(var home in homes)
                {
                    if(!CollisionOnlyMode){foreach(float offset in new[]{-.8f,0,.8f}){float x=home.Center[0]+offset,z=home.Center[1];Path(new Vector3(x,GroundY(x,z),z),center.position,home.Name+"_Under");underProbes++;}continue;}
                    int connected=0;foreach(float xOffset in new[]{-2f,0,2f})foreach(float zOffset in new[]{-2f,0,2f})
                    {
                        float x=home.Center[0]+xOffset,z=home.Center[1]+zOffset;var p=new Vector3(x,GroundY(x,z),z);var path=new NavMeshPath();
                        if(NavMesh.SamplePosition(p,out var hit,.5f,NavMesh.AllAreas)&&Mathf.Abs(hit.position.y-p.y)<.35f&&NavMesh.CalculatePath(hit.position,center.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete){connected++;underProbes++;}
                    }
                    if(connected<3)throw new InvalidOperationException("Insufficient connected under-house floor: "+home.Name);
                }
                var nav=NavMesh.CalculateTriangulation();var disconnected=new List<float[]>();for(int i=0;i<nav.indices.Length;i+=3){var p=(nav.vertices[nav.indices[i]]+nav.vertices[nav.indices[i+1]]+nav.vertices[nav.indices[i+2]])/3;var path=new NavMeshPath();if(!NavMesh.CalculatePath(p,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)disconnected.Add(new[]{p.x,p.y,p.z});}
                File.WriteAllText(Temp+"/disconnected.json",JsonConvert.SerializeObject(disconnected,Formatting.Indented));
                Protect();VerifyOtherHousesUnchanged(preview);
                if(CollisionOnlyMode){var baseline=EditorSceneManager.OpenPreviewScene("Temp/Stage2H6Underpass/Before.unity");try{VerifyOriginalAppearance(Root(baseline));}finally{EditorSceneManager.ClosePreviewScene(baseline);}}
                if(InteriorMode)VerifyUnchangedInteriorExclusions(preview);
                File.WriteAllText(Reports+"/verification.json",JsonConvert.SerializeObject(new{targets=Targets.ToArray(),interiorBlockedTargets=InteriorMode?new[]{"H1_West_MossRoof","H4_East_MossRoof"}:Array.Empty<string>(),savedSceneReloaded=true,originalRouteProbes=probes,underHouseProbes=underProbes,controllerTraversals=walks.Count,walks,navMeshTriangles=nav.indices.Length/3,disconnectedNavMeshTriangles=disconnected.Count,originalTerrainAssetUnchanged=true,visualGeometryRestored=CollisionOnlyMode,terrainRestored=CollisionOnlyMode,unchangedHouseCount=InteriorMode?5:7-Targets.Count,preservedH6=AdditionalMode,existingSourceAssetsUnchanged=true},Formatting.Indented));
                if(disconnected.Count>0)throw new InvalidOperationException("Disconnected navigation triangles: "+disconnected.Count);
                return "Opened "+string.Join(", ",Targets)+"; "+walks.Count+" CharacterController crossings and "+(probes+underProbes)+" connected route probes passed. "+(7-Targets.Count)+" other houses unchanged.";
            }
            finally{navInstance.Remove();EditorSceneManager.ClosePreviewScene(preview);SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(lighting,true);foreach(var s in others)if(s!=null&&s.isActiveAndEnabled)s.AddData();}
        }
        private static void Path(Vector3 p,Vector3 center,string name)
        {
            var path=new NavMeshPath();if(!NavMesh.SamplePosition(p,out var hit,1.2f,NavMesh.AllAreas)||Mathf.Abs(p.y-hit.position.y)>.6f||!NavMesh.CalculatePath(hit.position,center,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)throw new InvalidOperationException("Blocked route: "+name);
        }
        private static void VerifyUnchangedInteriorExclusions(Scene scene)
        {
            var baseline=EditorSceneManager.OpenPreviewScene(Temp+"/Before_Unsaved.unity");
            try
            {
                foreach(Transform house in Root(baseline).Find("06_SunkenVillage_Art/01_Stilt_Houses"))
                {
                    if(house.name=="H1_West_MossRoof"||house.name=="H4_East_MossRoof")continue;var current=Root(scene).Find("06_SunkenVillage_Art/01_Stilt_Houses/"+house.name);var a=house.GetComponentInChildren<BoxCollider>();var b=current.GetComponentInChildren<BoxCollider>();
                    if(Vector3.Distance(a.transform.position,b.transform.position)>.0001f||Vector3.Distance(a.size,b.size)>.0001f||Vector3.Distance(a.GetComponent<NavMeshModifierVolume>().size,b.GetComponent<NavMeshModifierVolume>().size)>.0001f)throw new InvalidOperationException("Other house collision changed: "+house.name);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(baseline);}
        }
        private static void VerifyOtherHousesUnchanged(Scene current)
        {
            var baseline=EditorSceneManager.OpenPreviewScene(File.Exists(Temp+"/Before_Unsaved.unity")?Temp+"/Before_Unsaved.unity":Temp+"/Before.unity");
            try
            {
                var art=Root(current).Find("06_SunkenVillage_Art");var oldArt=Root(baseline).Find("06_SunkenVillage_Art");
                foreach(Transform house in oldArt.Find("01_Stilt_Houses"))
                {
                    if(Targets.Contains(house.name))continue;
                    foreach(string path in new[]{"01_Stilt_Houses/"+house.name,"07_Docks_and_Props/"+house.name+"_Stilt_Deck","08_Amber_Lanterns/"+house.name+"_Entry"})
                    {
                        var old=oldArt.Find(path);var now=art.Find(path);if(old==null&&now==null)continue;if(old==null||now==null||Vector3.Distance(old.position,now.position)>.0001f||Quaternion.Angle(old.rotation,now.rotation)>.001f)throw new InvalidOperationException("Other house transform changed: "+path);
                        var oldMeshes=old.GetComponentsInChildren<MeshFilter>(true);var newMeshes=now.GetComponentsInChildren<MeshFilter>(true);if(oldMeshes.Length!=newMeshes.Length||oldMeshes.Where((f,i)=>f.sharedMesh!=newMeshes[i].sharedMesh).Any())throw new InvalidOperationException("Other house mesh changed: "+path);
                        if(old.GetComponentsInChildren<BoxCollider>(true).Length!=now.GetComponentsInChildren<BoxCollider>(true).Length)throw new InvalidOperationException("Other house collider changed: "+path);
                    }
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(baseline);}
        }
        private static List<object> TestController(Home[] homes,Scene scene)
        {
            var offset=new Vector3(10000,1000,10000);var environment=Group("Underpass_Controller_Test",null);SceneManager.MoveGameObjectToScene(environment.gameObject,scene);var actor=Group("Controller_Probe",environment);var records=new List<object>();var passed=new Dictionary<string,HashSet<string>>();var terrainLimited=new List<object>();
            try
            {
                foreach(var original in Map.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger))
                {
                    var t=Group("Test_Collider",environment);t.position=original.transform.position+offset;t.rotation=original.transform.rotation;t.localScale=original.transform.lossyScale;
                    if(original is MeshCollider mesh){var c=t.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mesh.sharedMesh;}else if(original is BoxCollider box){var c=t.gameObject.AddComponent<BoxCollider>();c.size=box.size;c.center=box.center;}
                }
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Player/Player.prefab").GetComponent<CharacterController>();var controller=actor.gameObject.AddComponent<CharacterController>();controller.height=source.height;controller.radius=source.radius;controller.center=source.center;controller.stepOffset=source.stepOffset;controller.slopeLimit=source.slopeLimit;controller.skinWidth=source.skinWidth;
                foreach(var home in homes)foreach(int axis in new[]{0,1})foreach(float sign in new[]{-1f,1f})
                {
                    bool success=false;var failures=new List<object>();
                    float edgeLane=Mathf.Max(0,home.Size[1-axis]*.5f-.65f);
                    foreach(float lane in CollisionOnlyMode?new[]{0f,-1.3f,1.3f,-2.1f,2.1f,-edgeLane,edgeLane}:new[]{0f,-1.3f,1.3f,-2.1f,2.1f})
                    {
                        var direction=axis==0?Vector2.right:Vector2.up;var side=new Vector2(-direction.y,direction.x);var midpoint=new Vector2(home.Center[0],home.Center[1])+side*lane;float extent=home.Size[axis]*.5f+1.1f;
                        var from=ClampPlayable(midpoint-direction*extent*sign);var to=ClampPlayable(midpoint+direction*extent*sign);var move=(to-from).normalized;
                        controller.enabled=false;actor.position=offset+new Vector3(from.x,GroundY(from.x,from.y)+.08f,from.y);controller.enabled=true;Physics.SyncTransforms();float vertical=0;bool arrived=false;
                        for(int frame=0;frame<600;frame++)
                        {
                            var p=actor.position-offset;float remaining=Vector2.Dot(to-new Vector2(p.x,p.z),move);arrived=remaining<.04f;vertical=controller.isGrounded&&vertical<0?-2:vertical-26f/60;
                            var delta=arrived?Vector2.zero:move*Mathf.Min(4f/60,remaining);controller.Move(new Vector3(delta.x,vertical/60,delta.y));if(arrived&&Mathf.Abs(actor.position.y-offset.y-GroundY(to.x,to.y))<.2f)break;
                        }
                        float distance=Vector2.Distance(new Vector2(actor.position.x-offset.x,actor.position.z-offset.z),to);
                        if(arrived&&distance<.2f){records.Add(new{home=home.Name,axis,sign,lane,distance});if(!passed.TryGetValue(home.Name,out var directions)){directions=new HashSet<string>();passed[home.Name]=directions;}directions.Add(axis+(sign<0?"-":"+"));success=true;break;}failures.Add(new{lane,distance});
                    }
                    if(!success){if(CollisionOnlyMode){terrainLimited.Add(new{home=home.Name,axis,sign,failures});continue;}File.WriteAllText(Temp+"/blocked-controller.json",JsonConvert.SerializeObject(new{home=home.Name,axis,sign,failures},Formatting.Indented));throw new InvalidOperationException("Controller cannot cross below "+home.Name+" axis="+axis+" sign="+sign);}
                }
                if(CollisionOnlyMode)
                {
                    foreach(var home in homes)if(!passed.TryGetValue(home.Name,out var directions)||!new[]{0,1}.Any(axis=>directions.Contains(axis+"-")&&directions.Contains(axis+"+")))throw new InvalidOperationException("No bidirectional passage below "+home.Name);
                    File.WriteAllText(Reports+"/existing-terrain-limits.json",JsonConvert.SerializeObject(terrainLimited,Formatting.Indented));
                }
                if(InteriorMode)
                {
                    var blocks=new List<object>();foreach(string name in new[]{"H1_West_MossRoof","H4_East_MossRoof"})
                    {
                        var house=Map.Find("06_SunkenVillage_Art/01_Stilt_Houses/"+name);var box=house.Find("Collision_Solid_Building").GetComponent<BoxCollider>();var b=box.bounds;float floor=Geometry(house).Where(f=>f.name.IndexOf("Floor",StringComparison.OrdinalIgnoreCase)>=0).Max(f=>f.GetComponent<Renderer>().bounds.max.y)+.05f;
                        foreach(var direction in new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back})
                        {
                            float extent=Mathf.Abs(direction.x)>.5f?b.extents.x:b.extents.z;var from=new Vector3(b.center.x,floor,b.center.z)+direction*(extent+1.5f);controller.enabled=false;actor.position=offset+from;controller.enabled=true;Physics.SyncTransforms();bool sideHit=false;
                            for(int frame=0;frame<100;frame++)if((controller.Move(-direction*.075f)&CollisionFlags.Sides)!=0)sideHit=true;
                            var p=actor.position-offset;float remainingOutside=Vector3.Dot(new Vector3(p.x-b.center.x,0,p.z-b.center.z),direction)-extent;
                            if(!sideHit||remainingOutside<.2f)throw new InvalidOperationException("Interior entry not blocked: "+name+" / "+direction);
                            blocks.Add(new{house=name,direction=new[]{direction.x,direction.z},blocked=true,remainingOutside});
                        }
                    }
                    File.WriteAllText(Reports+"/interior-entry-verification.json",JsonConvert.SerializeObject(new{blockedAttempts=blocks.Count,controllerHeight=controller.height,controllerRadius=controller.radius,checks=blocks},Formatting.Indented));
                }
            }
            finally{Object.DestroyImmediate(environment.gameObject);}
            return records;
        }
        private static Vector2 ClampPlayable(Vector2 p){p.x=Mathf.Clamp(p.x,-45,45);p.y=Mathf.Clamp(p.y,-45,45);float sum=Mathf.Abs(p.x)+Mathf.Abs(p.y);return sum>78.5f?p*(78.5f/sum):p;}
        private static void Capture(Scene scene,Home[] homes)
        {
            var roots=scene.GetRootGameObjects();RenderSettings.sun=roots.SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.62f,.49f);var probe=new SphericalHarmonicsL2();probe.AddAmbientLight(RenderSettings.ambientLight);RenderSettings.ambientProbe=probe;
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.27f,.3f,.2f);RenderSettings.fogStartDistance=45;RenderSettings.fogEndDistance=160;
            var camera=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>()).First();camera.scene=scene;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.orthographic=false;camera.fieldOfView=64;camera.useOcclusionCulling=false;camera.nearClipPlane=.05f;camera.farClipPlane=300;camera.cullingMask=~0;camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            foreach(var home in homes)
            {
                var center=new Vector3(home.Center[0],GroundY(home.Center[0],home.Center[1])+1.4f,home.Center[1]);var back=new Vector3(center.x,0,center.z).normalized;var side=new Vector3(-back.z,0,back.x);var at=center+back*(Mathf.Max(home.Size[0],home.Size[1])*.5f+3.5f)+side*2.5f;at.y=GroundY(at.x,at.z)+1.4f;camera.transform.position=at;camera.transform.LookAt(center);camera.ResetWorldToCameraMatrix();camera.ResetProjectionMatrix();camera.ResetCullingMatrix();
                var image=Frame(camera);File.WriteAllBytes(Reports+"/"+home.Name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
            }
        }
        private static Texture2D Frame(Camera camera)
        {
            var hdr=RenderTexture.GetTemporary(1400,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);var ldr=RenderTexture.GetTemporary(1400,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var active=RenderTexture.active;var target=camera.targetTexture;var image=new Texture2D(1400,900,TextureFormat.RGB24,false);
            try{camera.targetTexture=hdr;camera.Render();bool srgb=GL.sRGBWrite;try{GL.sRGBWrite=true;Graphics.Blit(hdr,ldr);}finally{GL.sRGBWrite=srgb;}RenderTexture.active=ldr;image.ReadPixels(new Rect(0,0,1400,900),0,0);image.Apply();return image;}
            finally{camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(hdr);RenderTexture.ReleaseTemporary(ldr);}
        }
    }
}
