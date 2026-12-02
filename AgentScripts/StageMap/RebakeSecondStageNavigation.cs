using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class RebakeSecondStageNavigation
    {
        private const string ScenePath="Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity";
        private const string Temp="Temp/Stage2NavigationRepair";
        private const string Reports="Docs/StageMap/Builds/Stage2Village/NavigationRepair";
        private const string Models="Assets/05.Models/StageMap/Stage2Village/NavigationRepair";
        private const string NavPath="Assets/11.DataTables/StageMap/Stage2Village/NavMesh-Test_2_Stage-Grounded.asset";
        private static object V(Vector3 p)=>new[]{p.x,p.y,p.z};
        private static string PathOf(Transform t){var names=new List<string>();for(;t!=null;t=t.parent)names.Insert(0,t.name);return string.Join("/",names);}
        public static string AuditRuntime()
        {
            Directory.CreateDirectory(Temp);var controllers=Resources.FindObjectsOfTypeAll<CharacterController>().Where(c=>c.gameObject.scene.IsValid()&&c.gameObject.activeInHierarchy).ToArray();
            var data=new{playing=EditorApplication.isPlaying,activeScene=SceneManager.GetActiveScene().path,surfaces=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()).Select(s=>new{path=PathOf(s.transform),scene=s.gameObject.scene.path,s.enabled,active=s.gameObject.activeInHierarchy,data=AssetDatabase.GetAssetPath(s.navMeshData),position=V(s.transform.position),s.voxelSize,s.overrideVoxelSize,s.useGeometry,s.collectObjects}).ToArray(),
                players=controllers.Select(c=>new{path=PathOf(c.transform),position=V(c.transform.position),boundsMin=V(c.bounds.min),center=V(c.center),c.height,c.radius,c.isGrounded,components=c.GetComponents<Component>().Select(x=>x.GetType().Name).ToArray(),
                    floorHits=Physics.RaycastAll(new Ray(c.transform.position+Vector3.up*.4f,Vector3.down),30,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(c.transform)).OrderBy(h=>h.distance).Take(6).Select(h=>new{path=PathOf(h.collider.transform),point=V(h.point),type=h.collider.GetType().Name}).ToArray(),
                    agents=c.GetComponentsInChildren<NavMeshAgent>().Select(a=>new{a.name,a.baseOffset,a.updatePosition,a.enabled,onMesh=a.isActiveAndEnabled&&a.isOnNavMesh}).ToArray()}).ToArray()};
            string json=JsonConvert.SerializeObject(data,Formatting.Indented);File.WriteAllText(Temp+"/runtime.json",json);return json;
        }
        public static string AuditSurface()
        {
            Directory.CreateDirectory(Temp);var previous=SceneManager.GetActiveScene();var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();foreach(var s in others)s.RemoveData();
            var scene=EditorSceneManager.OpenPreviewScene(ScenePath);var navInstance=new NavMeshDataInstance();
            try
            {
                var root=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var ground=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var bridges=root.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>();var source=new[]{ground}.Concat(bridges).ToArray();var surface=root.GetComponent<NavMeshSurface>();navInstance=NavMesh.AddNavMeshData(surface.navMeshData,surface.transform.position,surface.transform.rotation);
                var nav=NavMesh.CalculateTriangulation();var errors=new List<object>();float max=0;int samples=0;
                for(int i=0;i<nav.indices.Length;i+=3)foreach(var weights in new[]{new Vector3(1f/3,1f/3,1f/3),new Vector3(.6f,.2f,.2f),new Vector3(.2f,.6f,.2f),new Vector3(.2f,.2f,.6f)})
                {
                    var p=nav.vertices[nav.indices[i]]*weights.x+nav.vertices[nav.indices[i+1]]*weights.y+nav.vertices[nav.indices[i+2]]*weights.z;float y=float.NegativeInfinity;string name="";
                    foreach(var collider in source)if(collider.Raycast(new Ray(new Vector3(p.x,p.y+.25f,p.z),Vector3.down),out var hit,30)&&hit.point.y>y){y=hit.point.y;name=collider.name;}
                    float gap=p.y-y;max=Mathf.Max(max,gap);samples++;if(gap>.18f||gap<-.12f||float.IsNegativeInfinity(y))errors.Add(new{position=V(p),gap,support=name});
                }
                var bridgeReports=new List<object>();foreach(var bridge in bridges)
                {
                    var skin=root.Find("06_SunkenVillage_Art/03_Wooden_Bridge_Skins").Cast<Transform>().OrderBy(t=>Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(bridge.transform.position.x,bridge.transform.position.z))).First();
                    var filters=skin.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponentInParent<LODGroup>()==null||f.GetComponentInParent<LODGroup>().GetLODs()[0].renderers.Contains(f.GetComponent<Renderer>())).ToArray();
                    bridgeReports.Add(new{bridge=bridge.name,position=V(bridge.transform.position),collisionBoundsMin=V(bridge.bounds.min),collisionBoundsMax=V(bridge.bounds.max),skin=skin.name,meshes=filters.Select(f=>new{f.name,position=V(f.transform.position),min=V(f.GetComponent<Renderer>().bounds.min),max=V(f.GetComponent<Renderer>().bounds.max)}).ToArray()});
                }
                string json=JsonConvert.SerializeObject(new{triangles=nav.indices.Length/3,samples,maximumNavigationGap=max,badSamples=errors.Count,examples=errors.Take(20),bridges=bridgeReports},Formatting.Indented);File.WriteAllText(Temp+"/surface-audit.json",json);return json;
            }
            finally{navInstance.Remove();EditorSceneManager.ClosePreviewScene(scene);foreach(var s in others)if(s!=null&&s.isActiveAndEnabled)s.AddData();SceneManager.SetActiveScene(previous);}
        }
        private static IEnumerable<MeshFilter> Geometry(Transform t)=>t.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponentInParent<LODGroup>()==null||f.GetComponentInParent<LODGroup>().GetLODs()[0].renderers.Contains(f.GetComponent<Renderer>()));
        private static (float height,List<Vector3> points) Deck(Transform skin)
        {
            var faces=new List<(Vector3 a,Vector3 b,Vector3 c,float area,float y)>();foreach(var f in Geometry(skin))
            {
                var v=f.sharedMesh.vertices;var t=f.sharedMesh.triangles;for(int i=0;i<t.Length;i+=3){var a=f.transform.TransformPoint(v[t[i]]);var b=f.transform.TransformPoint(v[t[i+1]]);var c=f.transform.TransformPoint(v[t[i+2]]);var n=Vector3.Cross(b-a,c-a);if(n.normalized.y<.8f)continue;faces.Add((a,b,c,n.magnitude,(a.y+b.y+c.y)/3));}
            }
            var bin=faces.GroupBy(f=>Mathf.RoundToInt(f.y*40)).OrderByDescending(g=>g.Sum(f=>f.area)).First();float height=bin.Sum(f=>f.y*f.area)/bin.Sum(f=>f.area);return (height,faces.Where(f=>Mathf.Abs(f.y-height)<.07f).SelectMany(f=>new[]{f.a,f.b,f.c}).ToList());
        }
        public static string AuditDecks()
        {
            var scene=EditorSceneManager.OpenPreviewScene(ScenePath);try
            {
                var root=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var ground=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var bridges=root.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>();var records=new List<object>();
                foreach(var bridge in bridges)
                {
                    var skin=root.Find("06_SunkenVillage_Art/03_Wooden_Bridge_Skins").GetChild(Array.IndexOf(bridges,bridge));var deck=Deck(skin);var lines=new List<object>();
                    for(float x=bridge.bounds.min.x+.5f;x<bridge.bounds.max.x;x+=1){float z=bridge.bounds.center.z;var ray=new Ray(new Vector3(x,50,z),Vector3.down);ground.Raycast(ray,out var g,100);bridge.Raycast(ray,out var b,100);lines.Add(new{x,z,visibleDeck=deck.height,ground=g.point.y,hiddenCollision=b.point.y,gapAboveDeck=b.point.y-deck.height});}
                    records.Add(new{bridge=bridge.name,deckHeight=deck.height,deckMinX=deck.points.Min(p=>p.x),deckMaxX=deck.points.Max(p=>p.x),deckMinZ=deck.points.Min(p=>p.z),deckMaxZ=deck.points.Max(p=>p.z),lines});
                }
                string json=JsonConvert.SerializeObject(new{settingsProperties=typeof(NavMeshBuildSettings).GetProperties().Select(p=>p.Name).ToArray(),records},Formatting.Indented);File.WriteAllText(Temp+"/deck-audit.json",json);return json;
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        private static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
        private static void Protect(){var files=JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Temp+"/protected.json"));foreach(var f in files)if(!File.Exists(f.Key)||Hash(f.Key)!=f.Value)throw new InvalidOperationException("Protected source changed: "+f.Key);}
        public static string Repair()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");if(AssetDatabase.IsValidFolder(Models))throw new IOException("Repair already applied; validate instead.");Directory.CreateDirectory(Temp);Directory.CreateDirectory(Reports);
            var files=AssetDatabase.GetDependencies(ScenePath,true).Where(p=>p!=ScenePath&&File.Exists(p)).Concat(AssetDatabase.GetDependencies("Assets/01.Scenes/Test_Stage_Scenes/Test_3_Stage.unity",true).Where(File.Exists)).Append("Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity").Distinct().ToDictionary(p=>p,Hash);File.WriteAllText(Temp+"/protected.json",JsonConvert.SerializeObject(files,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();var selection=Selection.objects;var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            var otherSurfaces=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()&&s.gameObject.scene!=scene&&s.isActiveAndEnabled).ToArray();foreach(var s in otherSurfaces)s.RemoveData();
            try
            {
                SceneManager.SetActiveScene(scene);EditorSceneManager.SaveScene(scene,Temp+"/Before_Unsaved.unity",true);if(!File.Exists(Temp+"/Before.unity"))File.Copy(ScenePath,Temp+"/Before.unity");
                var root=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;AssetDatabase.CreateFolder("Assets/05.Models/StageMap/Stage2Village","NavigationRepair");var bridges=root.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>();var records=new List<object>();
                for(int i=0;i<bridges.Length;i++)
                {
                    var bridge=bridges[i];var skin=root.Find("06_SunkenVillage_Art/03_Wooden_Bridge_Skins").GetChild(i);var deck=Deck(skin);var mesh=DeckCollider(bridge.transform,deck.height,deck.points);mesh.name="B"+(i+1)+"_Visible_Deck_Collision";AssetDatabase.CreateAsset(mesh,Models+"/"+mesh.name+".asset");AssetDatabase.SaveAssetIfDirty(mesh);bridge.sharedMesh=mesh;bridge.GetComponent<MeshFilter>().sharedMesh=mesh;EditorUtility.SetDirty(bridge);
                    records.Add(new{bridge=bridge.name,skin=skin.name,visibleDeckHeight=deck.height,collisionHeight=deck.height,hiddenRampsRemoved=true});
                }
                var surface=root.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.collectObjects=CollectObjects.Children;surface.overrideVoxelSize=true;surface.voxelSize=.04f;surface.buildHeightMesh=true;surface.overrideTileSize=true;surface.tileSize=64;BuildForPlayer(surface);if(surface.navMeshData==null)throw new InvalidOperationException("Navigation bake failed.");surface.navMeshData.name="NavMesh-Test_2_Stage-Grounded";AssetDatabase.CreateAsset(surface.navMeshData,NavPath);AssetDatabase.SaveAssetIfDirty(surface.navMeshData);EditorUtility.SetDirty(surface);
                EditorSceneManager.SaveScene(scene);Protect();File.WriteAllText(Reports+"/application.json",JsonConvert.SerializeObject(new{bridgeCorrections=records,voxelSize=.04f,tileSize=64,agentClimb=.35f,buildHeightMesh=true,terrainUnchanged=true,hutGeometryAndCollidersUnchanged=true,sharedSourceAssetsUnchanged=true},Formatting.Indented));
            }
            finally{foreach(var s in otherSurfaces)if(s!=null&&s.isActiveAndEnabled)s.AddData();SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return Validate();
        }
        public static string RefineBake()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);var root=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var surface=root.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=null;surface.overrideVoxelSize=true;surface.voxelSize=.04f;surface.overrideTileSize=true;surface.tileSize=64;surface.buildHeightMesh=true;BuildForPlayer(surface);var data=surface.navMeshData;surface.RemoveData();
                if(!AssetDatabase.DeleteAsset(NavPath))throw new IOException("Cannot replace this repair's own navigation asset.");data.name="NavMesh-Test_2_Stage-Grounded";AssetDatabase.CreateAsset(data,NavPath);surface.navMeshData=data;surface.AddData();AssetDatabase.SaveAssetIfDirty(data);EditorUtility.SetDirty(surface);EditorSceneManager.SaveScene(scene);Protect();
            }
            finally{SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            return Validate();
        }
        private static void BuildForPlayer(NavMeshSurface surface)
        {
            // Reuse this installed package's source collection and modifier handling,
            // then constrain climb locally without changing shared agent settings.
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;var sources=(List<NavMeshBuildSource>)typeof(NavMeshSurface).GetMethod("CollectSources",flags).Invoke(surface,null);
            var bounds=(Bounds)typeof(NavMeshSurface).GetMethod("CalculateWorldBounds",flags).Invoke(surface,new object[]{sources});var settings=surface.GetBuildSettings();settings.agentClimb=.35f;
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,surface.transform.position,surface.transform.rotation);if(data==null)throw new InvalidOperationException("Player-compatible bake failed.");surface.navMeshData=data;surface.AddData();
        }
        private static Mesh DeckCollider(Transform transform,float height,List<Vector3> points)
        {
            var p=points.Select(v=>new Vector2(v.x,v.z)).GroupBy(v=>new Vector2Int(Mathf.RoundToInt(v.x*1000),Mathf.RoundToInt(v.y*1000))).Select(g=>g.First()).OrderBy(v=>v.x).ThenBy(v=>v.y).ToArray();var hull=new List<Vector2>();
            float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
            foreach(var v in p){while(hull.Count>=2&&Cross(hull[hull.Count-2],hull[hull.Count-1],v)<=0)hull.RemoveAt(hull.Count-1);hull.Add(v);}int first=hull.Count;
            for(int i=p.Length-2;i>=0;i--){while(hull.Count>first&&Cross(hull[hull.Count-2],hull[hull.Count-1],p[i])<=0)hull.RemoveAt(hull.Count-1);hull.Add(p[i]);}hull.RemoveAt(hull.Count-1);
            var vertices=new List<Vector3>();foreach(float y in new[]{height,height-.14f})foreach(var v in hull)vertices.Add(transform.InverseTransformPoint(new Vector3(v.x,y,v.y)));var triangles=new List<int>();int n=hull.Count;
            for(int i=1;i<n-1;i++){triangles.AddRange(new[]{0,i+1,i,n,n+i,n+i+1});}
            for(int i=0;i<n;i++){int j=(i+1)%n;triangles.AddRange(new[]{i,j,n+i,j,n+j,n+i});}
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        public static string Validate()
        {
            var previous=SceneManager.GetActiveScene();var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();foreach(var s in others)s.RemoveData();var scene=EditorSceneManager.OpenPreviewScene(ScenePath);var lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);var navInstance=new NavMeshDataInstance();
            try
            {
                SceneManager.SetActiveScene(lighting);var root=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;var ground=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();var bridges=root.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>();var source=new[]{ground}.Concat(bridges).ToArray();var surface=root.GetComponent<NavMeshSurface>();navInstance=NavMesh.AddNavMeshData(surface.navMeshData,surface.transform.position,surface.transform.rotation);
                float Support(Vector3 p){float y=float.NegativeInfinity;foreach(var collider in source)if(collider.Raycast(new Ray(new Vector3(p.x,100,p.z),Vector3.down),out var hit,200))y=Mathf.Max(y,hit.point.y);return y;}
                if(!NavMesh.SamplePosition(Vector3.zero,out var center,1,NavMesh.AllAreas))throw new InvalidOperationException("No central navigation.");int routeProbes=0;
                foreach(Transform anchor in root.Find("04_Layout_Anchors")){var p=new Vector3(anchor.position.x,Support(anchor.position),anchor.position.z);var path=new NavMeshPath();if(!NavMesh.SamplePosition(p,out var hit,1.2f,NavMesh.AllAreas)||Mathf.Abs(hit.position.y-p.y)>.2f||!NavMesh.CalculatePath(hit.position,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)throw new InvalidOperationException("Blocked route: "+anchor.name);routeProbes++;}
                var nav=NavMesh.CalculateTriangulation();int samples=0,unsupported=0,disconnected=0;float maximumHeightGap=0,maximumCoarseGap=0;var problems=new List<object>();
                for(int i=0;i<nav.indices.Length;i+=3)
                {
                    var midpoint=(nav.vertices[nav.indices[i]]+nav.vertices[nav.indices[i+1]]+nav.vertices[nav.indices[i+2]])/3;var path=new NavMeshPath();if(!NavMesh.CalculatePath(midpoint,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)disconnected++;
                    foreach(var weights in new[]{new Vector3(1f/3,1f/3,1f/3),new Vector3(.6f,.2f,.2f),new Vector3(.2f,.6f,.2f),new Vector3(.2f,.2f,.6f)})
                    {
                        var p=nav.vertices[nav.indices[i]]*weights.x+nav.vertices[nav.indices[i+1]]*weights.y+nav.vertices[nav.indices[i+2]]*weights.z;float y=Support(p);maximumCoarseGap=Mathf.Max(maximumCoarseGap,Mathf.Abs(p.y-y));
                        if(!NavMesh.SamplePosition(new Vector3(p.x,y,p.z),out var hit,2,NavMesh.AllAreas)||Vector2.Distance(new Vector2(hit.position.x,hit.position.z),new Vector2(p.x,p.z))>.04f){unsupported++;continue;}
                        float actualSupport=Support(hit.position);float gap=Mathf.Abs(hit.position.y-actualSupport);maximumHeightGap=Mathf.Max(maximumHeightGap,gap);samples++;if(gap>.12f)problems.Add(new{position=V(p),sampledPosition=V(hit.position),support=actualSupport,navigation=hit.position.y,gap});
                    }
                }
                File.WriteAllText(Temp+"/height-problems.json",JsonConvert.SerializeObject(new{maximumHeightGap,maximumCoarseGap,unsupported,disconnected,problems=problems.Take(30)},Formatting.Indented));
                var walks=TestBridgeControllers(root,bridges,lighting,Support);Protect();VerifyUnchangedScene(root);
                File.WriteAllText(Reports+"/verification.json",JsonConvert.SerializeObject(new{savedSceneReloaded=true,buildHeightMesh=surface.buildHeightMesh,voxelSize=surface.voxelSize,triangles=nav.indices.Length/3,routeProbes,samples,maximumHeightGap,maximumCoarseGap,unsupported,disconnected,bridgeControllerWalks=walks,visualSceneUnchanged=true},Formatting.Indented));
                if(problems.Count>0||unsupported>0||disconnected>0)throw new InvalidOperationException("Grounding verification failed: gaps="+problems.Count+" unsupported="+unsupported+" disconnected="+disconnected+" max="+maximumHeightGap);
                return "Rebaked navigation with height detail; "+samples+" support samples, max height gap "+maximumHeightGap+"m; bridge controller tests passed.";
            }
            finally{navInstance.Remove();EditorSceneManager.ClosePreviewScene(scene);SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(lighting,true);foreach(var s in others)if(s!=null&&s.isActiveAndEnabled)s.AddData();}
        }
        private static object TestBridgeControllers(Transform root,MeshCollider[] bridges,Scene scene,Func<Vector3,float> support)
        {
            var environment=new GameObject("Grounded_Bridge_Test");SceneManager.MoveGameObjectToScene(environment,scene);var offset=new Vector3(10000,1000,10000);var records=new List<object>();
            try
            {
                foreach(var original in root.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger))
                {
                    var go=new GameObject("Test_Collider");go.transform.SetParent(environment.transform,false);go.transform.position=original.transform.position+offset;go.transform.rotation=original.transform.rotation;go.transform.localScale=original.transform.lossyScale;
                    if(original is MeshCollider mesh)go.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;else if(original is BoxCollider box){var c=go.AddComponent<BoxCollider>();c.center=box.center;c.size=box.size;}
                }
                var actor=new GameObject("Player_Controller_Test");actor.transform.SetParent(environment.transform,false);var controller=actor.AddComponent<CharacterController>();var originalController=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Player/Player.prefab").GetComponent<CharacterController>();
                controller.height=originalController.height;controller.radius=originalController.radius;controller.center=originalController.center;controller.stepOffset=originalController.stepOffset;controller.slopeLimit=originalController.slopeLimit;controller.skinWidth=originalController.skinWidth;
                for(int index=0;index<bridges.Length;index++)
                {
                    var bridge=bridges[index];var deck=Deck(root.Find("06_SunkenVillage_Art/03_Wooden_Bridge_Skins").GetChild(index));var b=bridge.bounds;
                    foreach(float lane in new[]{-1.8f,0,1.8f})foreach(float sign in new[]{-1f,1f})
                    {
                        float z=b.center.z+lane,bestStart=0,bestEnd=0,segmentStart=float.NaN;
                        for(float x=b.min.x+.3f;x<=b.max.x-.3f;x+=.15f)
                        {
                            bool flat=Mathf.Abs(support(new Vector3(x,0,z))-deck.height)<.04f;
                            if(flat&&float.IsNaN(segmentStart))segmentStart=x;if((!flat||x>b.max.x-.46f)&&!float.IsNaN(segmentStart)){float segmentEnd=x-.15f;if(segmentEnd-segmentStart>bestEnd-bestStart){bestStart=segmentStart;bestEnd=segmentEnd;}segmentStart=float.NaN;}
                        }
                        if(bestEnd-bestStart<2)throw new InvalidOperationException("No flat bridge inspection segment.");float start=sign>0?bestStart+.35f:bestEnd-.35f,end=sign>0?bestEnd-.35f:bestStart+.35f;var from=new Vector3(start,0,z);from.y=support(from)+.08f;
                        controller.enabled=false;actor.transform.position=offset+from;controller.enabled=true;Physics.SyncTransforms();float vertical=0,maxGap=0;int flatFrames=0;bool arrived=false;
                        for(int frame=0;frame<600;frame++)
                        {
                            float remaining=(end-(actor.transform.position.x-offset.x))*sign;arrived=remaining<.03f;vertical=controller.isGrounded&&vertical<0?-2:vertical-26f/60;controller.Move(new Vector3(arrived?0:sign*Mathf.Min(4f/60,remaining),vertical/60,0));
                            var p=actor.transform.position-offset;if(controller.isGrounded&&p.x>b.min.x+.7f&&p.x<b.max.x-.7f)
                            {
                                float maximum=0;foreach(float x in new[]{-.4f,0,.4f})foreach(float zz in new[]{-.4f,0,.4f})maximum=Mathf.Max(maximum,support(p+new Vector3(x,0,zz)));
                                if(maximum<=deck.height+.04f){flatFrames++;maxGap=Mathf.Max(maxGap,p.y-deck.height);}
                            }
                            if(arrived)break;
                        }
                        if(!arrived||maxGap>.12f||flatFrames<10)throw new InvalidOperationException("Bridge grounding failed: "+bridge.name+" lane="+lane+" sign="+sign+" arrived="+arrived+" gap="+maxGap+" flatFrames="+flatFrames);
                        records.Add(new{bridge=bridge.name,lane,sign,flatFrames,maximumGroundedFootGap=maxGap});
                    }
                    foreach(float sign in new[]{-1f,1f})
                    {
                        var a=new Vector3(sign>0?b.min.x-.4f:b.max.x+.4f,0,b.center.z);var target=new Vector3(sign>0?b.max.x+.4f:b.min.x-.4f,0,b.center.z);a.y=support(a);target.y=support(target);
                        if(!NavMesh.SamplePosition(a,out var startHit,1,NavMesh.AllAreas)||!NavMesh.SamplePosition(target,out var endHit,1,NavMesh.AllAreas))throw new InvalidOperationException("Bridge shore navigation absent.");
                        var path=new NavMeshPath();if(!NavMesh.CalculatePath(startHit.position,endHit.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)throw new InvalidOperationException("Bridge shore path disconnected.");
                        controller.enabled=false;actor.transform.position=offset+new Vector3(startHit.position.x,support(startHit.position)+.08f,startHit.position.z);controller.enabled=true;Physics.SyncTransforms();float vertical=0;int corner=1;
                        for(int frame=0;frame<1400&&corner<path.corners.Length;frame++)
                        {
                            var p=actor.transform.position-offset;var delta=new Vector2(path.corners[corner].x-p.x,path.corners[corner].z-p.z);if(delta.magnitude<.15f){corner++;continue;}vertical=controller.isGrounded&&vertical<0?-2:vertical-26f/60;delta=delta.normalized*Mathf.Min(4f/60,delta.magnitude);controller.Move(new Vector3(delta.x,vertical/60,delta.y));
                        }
                        if(corner<path.corners.Length)throw new InvalidOperationException("Controller cannot follow bridge shore path: "+bridge.name+" sign="+sign+" corner="+corner+" at="+(actor.transform.position-offset));
                    }
                }
            }
            finally{Object.DestroyImmediate(environment);}
            return new{flatDeckCrossings=records.Count,shoreToShoreCrossings=6,records};
        }
        private static void VerifyUnchangedScene(Transform root)
        {
            var backup=EditorSceneManager.OpenPreviewScene(Temp+"/Before_Unsaved.unity");
            try
            {
                var before=backup.GetRootGameObjects().Single(g=>g.name==root.name).transform;
                Transform Match(Transform t){var indices=new Stack<int>();for(;t!=before;t=t.parent)indices.Push(t.GetSiblingIndex());var match=root;while(indices.Count>0)match=match.GetChild(indices.Pop());return match;}
                foreach(var t in before.GetComponentsInChildren<Transform>(true))
                {
                    var match=Match(t);if(Vector3.Distance(t.position,match.position)>.0001f||Quaternion.Angle(t.rotation,match.rotation)>.001f||Vector3.Distance(t.lossyScale,match.lossyScale)>.0001f)throw new InvalidOperationException("Scene geometry transform changed: "+PathOf(t));
                    bool structural=t.IsChildOf(before.Find("02_Structural_Bridges"));var filter=t.GetComponent<MeshFilter>();if(!structural&&filter!=null&&filter.sharedMesh!=match.GetComponent<MeshFilter>().sharedMesh)throw new InvalidOperationException("Visual mesh changed: "+PathOf(t));
                    var box=t.GetComponent<BoxCollider>();if(box!=null){var other=match.GetComponent<BoxCollider>();if(Vector3.Distance(box.size,other.size)>.0001f||Vector3.Distance(box.center,other.center)>.0001f)throw new InvalidOperationException("Object blocker changed.");}
                }
                if(before.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>().sharedMesh!=root.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>().sharedMesh)throw new InvalidOperationException("Terrain collision mesh changed.");
            }
            finally{EditorSceneManager.ClosePreviewScene(backup);}
        }
    }
}
