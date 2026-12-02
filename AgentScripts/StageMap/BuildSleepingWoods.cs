using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class BuildSleepingWoods
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Map.unity";
        private const string RootName = "StageMap_SleepingWoods_A";
        private const string DataRoot = "Assets/11.DataTables/StageMap/SleepingWoods";
        private const string MaterialRoot = "Assets/06.Materials/StageMap/SleepingWoods";
        private const string ModelRoot = "Assets/05.Models/StageMap/SleepingWoods";
        private const string Pack = "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/";
        private const string ReportRoot = "Docs/StageMap/Builds";
        private static readonly Dictionary<Material, Material> MaterialCopies = new Dictionary<Material, Material>();
        private static readonly Vector2[] Boundary = { new Vector2(-34,-46),new Vector2(34,-46),new Vector2(46,-34),new Vector2(46,34),new Vector2(34,46),new Vector2(-34,46),new Vector2(-46,34),new Vector2(-46,-34) };
        private sealed class Terrace
        {
            public string Id; public Vector2 Center; public float Height; public float Run; public Vector2[] Directions;
            public Terrace(string id,float x,float z,float height,float run,params Vector2[] dirs) { Id=id;Center=new Vector2(x,z);Height=height;Run=run;Directions=dirs; }
        }
        private static readonly Terrace[] Terraces = {
            new Terrace("P1",-27,27,2.5f,10,Vector2.right,Vector2.up),
            new Terrace("P2",27,27,2.5f,10,Vector2.left,Vector2.up),
            new Terrace("P3",-32,0,2,8,Vector2.right,Vector2.up),
            new Terrace("P4",32,0,2,8,Vector2.left,Vector2.up),
            new Terrace("P5",-26,-27,2,8,Vector2.right,Vector2.down),
            new Terrace("P6",26,-27,2,8,Vector2.left,Vector2.down)
        };
        private static readonly Vector2[] Route = { new Vector2(-12,-18),new Vector2(0,-20),new Vector2(12,-18),new Vector2(13,0),new Vector2(13,10),new Vector2(0,12),new Vector2(-13,10),new Vector2(-13,0) };
        private static readonly Vector2[] Rocks = { new Vector2(-38,28),new Vector2(-39,-15),new Vector2(-39,-34),new Vector2(39,27),new Vector2(40,-16),new Vector2(39,-34),new Vector2(-8,39),new Vector2(16,39),new Vector2(-10,-40),new Vector2(10,-40) };

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before building.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("The active scene must be " + ScenePath);
            if (GameObject.Find(RootName) != null) throw new InvalidOperationException("Map already exists. Inspect it before rebuilding.");
            Directory.CreateDirectory(ReportRoot);
            Directory.CreateDirectory("Temp/StageMap");
            var backup = "Temp/StageMap/Test_Stage_Map-before-build-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Could not preserve the current scene before building.");
            EnsureFolder(MaterialRoot); EnsureFolder(DataRoot); EnsureFolder(ModelRoot);
            var group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Build Sleeping Woods A");
            var root = new GameObject(RootName); Undo.RegisterCreatedObjectUndo(root, "Create Sleeping Woods");
            var terrainGroup = Group(root.transform, "01_Terrain_and_Ramps");
            var boundaryGroup = Group(root.transform, "02_Boundary_Cliffs");
            var treesGroup = Group(root.transform, "03_Forest");
            var rocksGroup = Group(root.transform, "04_Rocks_and_Ground_Dressing");
            var bridgeGroup = Group(root.transform, "05_Bridges");
            var landmarks = Group(root.transform, "06_Landmark_and_Gimmick_Visuals");
            var markers = Group(root.transform, "07_Layout_Anchors");
            var lighting = Group(root.transform, "08_Atmosphere");
            var mesh = BuildGroundMesh();
            var ground = new GameObject("ContinuousGround_92m_PlayBoundary"); ground.transform.SetParent(terrainGroup,false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial = GroundMaterial();
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            BuildBoundary(boundaryGroup);
            var rng = new System.Random(505);
            var treePaths = AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"Prefabs/Env/Tree"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!p.Contains("09d")).ToArray();
            var cliffPaths = AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"Prefabs/Env/Clif"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var rockPaths = AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"Prefabs/Env/Rock"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!p.Contains("Sand")).ToArray();
            var bushes = AssetDatabase.FindAssets("t:Prefab",new[]{Pack+"Prefabs/Env/Bush"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!p.Contains("Dried")).ToArray();
            for (int edge=0;edge<Boundary.Length;edge++)
            {
                var a=Boundary[edge]; var b=Boundary[(edge+1)%Boundary.Length]; var dir=(b-a).normalized; var outward=new Vector2(dir.y,-dir.x);
                int count=Mathf.CeilToInt(Vector2.Distance(a,b)/13f);
                for(int i=0;i<count;i++)
                {
                    var p=Vector2.Lerp(a,b,(i+0.5f)/count)+outward*8f;
                    var holder=Place(cliffPaths[(i+edge)%cliffPaths.Length],boundaryGroup,"BoundaryCliff_"+edge+"_"+i,new Vector3(p.x,Height(p.x,p.y)-3.5f,p.y),new Vector3(18f+(float)rng.NextDouble()*4f,9f+(float)rng.NextDouble()*3f,13f),Mathf.Atan2(dir.x,dir.y)*Mathf.Rad2Deg);
                    holder.isStatic=true;
                }
            }
            for(int i=0;i<100;i++)
            {
                float angle=i*Mathf.PI*2f/100f; float ring=53f+(float)rng.NextDouble()*13f;
                var p=new Vector2(Mathf.Sin(angle)*ring,Mathf.Cos(angle)*ring);
                if (BoundaryDistance(p)<2f) { var n=p.normalized;p+=n*(3f-BoundaryDistance(p)); }
                float h=9f+(float)rng.NextDouble()*8f;
                PlaceUniform(treePaths[i%treePaths.Length],treesGroup,"OuterTree_"+i,new Vector3(p.x,Height(p.x,p.y)-0.25f,p.y),h,(float)rng.NextDouble()*360f);
            }
            foreach(var terrace in Terraces)
            {
                var anchor=Group(markers,terrace.Id+"_Top_"+terrace.Height+"m");anchor.position=new Vector3(terrace.Center.x,terrace.Height,terrace.Center.y);
                foreach(var dir in terrace.Directions)
                {
                    var ramp=Group(markers,terrace.Id+"_Ramp_"+DirectionName(dir)+"_6m");
                    var p=terrace.Center+dir*(6f+terrace.Run/2f);ramp.position=new Vector3(p.x,terrace.Height/2f,p.y);
                }
                // Visual rock shoulders stay on non-ramp faces; the continuous ground supplies collision.
                var directions=new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left};
                foreach(var dir in directions)
                {
                    if(terrace.Directions.Any(d=>Vector2.Dot(d,dir)>0.9f)) continue;
                    for(int j=-1;j<=1;j++)
                    {
                        var tangent=new Vector2(-dir.y,dir.x);var p=terrace.Center+dir*5.7f+tangent*j*3.7f;
                        Place(rockPaths[(j+1)%rockPaths.Length],rocksGroup,terrace.Id+"_StoneShoulder_"+DirectionName(dir)+j,new Vector3(p.x,-0.25f,p.y),new Vector3(4.3f,terrace.Height+0.15f,2.3f),Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                    }
                }
            }
            for(int i=0;i<Rocks.Length;i++)
            {
                var p=Rocks[i]; var instance=Place(rockPaths[i%rockPaths.Length],rocksGroup,"RockObstacle_"+(i+1).ToString("00"),new Vector3(p.x,Height(p.x,p.y)-0.15f,p.y),new Vector3(3.5f,2.1f+(i%3)*0.45f,3.2f),i*47f);
                var collider=instance.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,1.1f,0);collider.radius=1.65f;collider.height=2.6f;
            }
            var scatter=new List<Vector2>();
            for(int attempt=0;attempt<600 && scatter.Count<100;attempt++)
            {
                var p=new Vector2((float)rng.NextDouble()*86f-43f,(float)rng.NextDouble()*86f-43f);
                if(Protected(p,2f) || IsRamp(p,1.5f) || RouteDistance(p)<5.8f || Height(p.x,p.y)>0.2f || BoundaryDistance(p)>-2f)continue;
                if(scatter.Any(v=>Vector2.Distance(v,p)<4f))continue;
                scatter.Add(p);
                var pos=new Vector3(p.x,Height(p.x,p.y)-0.15f,p.y);
                if(scatter.Count%4==0) Place(rockPaths[scatter.Count%rockPaths.Length],rocksGroup,"SmallRock_"+scatter.Count,pos,new Vector3(1.0f,0.6f,0.8f),scatter.Count*73f);
                else PlaceUniform(bushes[scatter.Count%bushes.Length],rocksGroup,"Understory_"+scatter.Count,pos,0.5f+(float)rng.NextDouble()*0.65f,scatter.Count*73f);
            }
            // A few inner edge trees frame the level without filling the central fighting lanes.
            var innerTrees=new[]{new Vector2(-41,20),new Vector2(41,20),new Vector2(-41,-22),new Vector2(41,-22),new Vector2(-17,42),new Vector2(19,42),new Vector2(-36,38),new Vector2(36,38)};
            for(int i=0;i<innerTrees.Length;i++){var p=innerTrees[i];PlaceUniform(treePaths[(i*3)%treePaths.Length],treesGroup,"InnerEdgeTree_"+i,new Vector3(p.x,Height(p.x,p.y),p.y),7f+(i%3),i*63f);}
            var landmark=PlaceUniform(Pack+"Prefabs/Env/Tree/EA01_Env_OldTree_06_PRE.prefab",landmarks,"Landmark_AncientTree",new Vector3(0,0,37),18f,12f);
            var trunk=landmark.AddComponent<CapsuleCollider>();trunk.center=new Vector3(0,5,0);trunk.radius=2.2f;trunk.height=10f;
            BuildBridges(bridgeGroup);
            BuildGimmicks(landmarks);
            AddAnchor(markers,"PlayerStart",new Vector3(0,0.08f,-30));
            AddAnchor(markers,"PortalSpawn_AfterWave3",Vector3.zero);
            AddAnchor(markers,"GuardianCombat_ClearRadius10",new Vector3(0,0,22));
            ConfigureAtmosphere(lighting);
            ConfigureCamera();
            var surface=root.AddComponent<NavMeshSurface>();surface.agentTypeID=0;surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize=true;surface.voxelSize=0.18f;surface.BuildNavMesh();
            if(surface.navMeshData==null)throw new InvalidOperationException("NavMesh bake returned no data.");
            AssetDatabase.CreateAsset(surface.navMeshData,DataRoot+"/NavMesh-SleepingWoods-A.asset");
            AddPreview(root.transform);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,ScenePath);
            Undo.CollapseUndoOperations(group);
            var validation=Validate();
            return Newtonsoft.Json.JsonConvert.SerializeObject(new{success=true,scene=ScenePath,root=RootName,backup,terraces=6,ramps=12,bridges=2,sourcePrefabInstances=root.GetComponentsInChildren<Transform>(true).Count(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)),validation});
        }

        private static Transform Group(Transform parent,string name){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        private static void EnsureFolder(string path){if(AssetDatabase.IsValidFolder(path))return;var parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
        private static string DirectionName(Vector2 d){return d.x>0?"East":d.x<0?"West":d.y>0?"North":"South";}
        private static void AddAnchor(Transform parent,string name,Vector3 position){var t=Group(parent,name);t.position=position;}
        private static float BoundaryDistance(Vector2 p){return Mathf.Max(Mathf.Abs(p.x)-46,Mathf.Abs(p.y)-46,(Mathf.Abs(p.x)+Mathf.Abs(p.y)-80)/1.41421356f);}
        private static bool Protected(Vector2 p,float pad){return p.magnitude<8+pad || Vector2.Distance(p,new Vector2(0,-30))<6+pad || Vector2.Distance(p,new Vector2(0,22))<10+pad || Vector2.Distance(p,new Vector2(-37,13))<5+pad;}
        private static bool IsRamp(Vector2 p,float pad){foreach(var t in Terraces)foreach(var d in t.Directions){var delta=p-t.Center;float along=Vector2.Dot(delta,d)-6;float across=Mathf.Abs(Vector2.Dot(delta,new Vector2(-d.y,d.x)));if(along>-pad&&along<t.Run+pad&&across<3+pad)return true;}return false;}
        private static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));}
        private static float RouteDistance(Vector2 p){float dist=999;for(int i=0;i<Route.Length;i++)dist=Mathf.Min(dist,SegmentDistance(p,Route[i],Route[(i+1)%Route.Length]));return dist;}
        private static float SmoothRange(float min,float max,float value){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(min,max,value));}

        private static float Height(float x,float z)
        {
            var p=new Vector2(x,z);float height=0;
            foreach(var t in Terraces)
            {
                var q=new Vector2(Mathf.Abs(x-t.Center.x)-5.2f,Mathf.Abs(z-t.Center.y)-5.2f);
                float sd=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-0.8f;
                height=Mathf.Max(height,t.Height*(1-Mathf.Clamp01(sd/0.8f)));
                foreach(var d in t.Directions)
                {
                    var delta=p-t.Center;float along=Vector2.Dot(delta,d)-6;float across=Mathf.Abs(Vector2.Dot(delta,new Vector2(-d.y,d.x)));
                    if(along>=0&&along<=t.Run&&across<3.75f)height=Mathf.Max(height,t.Height*(1-along/t.Run)*(1-Mathf.Clamp01((across-3)/0.75f)));
                }
            }
            foreach(float bx in new[]{-13f,13f})
            {
                float dx=Mathf.Abs(x-bx);float dz=Mathf.Abs(z+8);
                if(dx<3.5f&&dz<3.8f)height-=0.55f*Mathf.Clamp01((3.5f-dx)*2f)*Mathf.Clamp01((3.8f-dz)*1.2f);
            }
            float outside=BoundaryDistance(p);
            if(outside>0)height=Mathf.Max(height,Mathf.SmoothStep(0,1,Mathf.Clamp01(outside/9f))*(6f+Mathf.PerlinNoise(x*0.055f+20,z*0.055f+10)*6f));
            return height;
        }

        private static Mesh BuildGroundMesh()
        {
            const int n=353;const float half=88;var vertices=new Vector3[n*n];var uv=new Vector2[n*n];var triangles=new int[(n-1)*(n-1)*6];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){int i=z*n+x;float px=-half+x*0.5f;float pz=-half+z*0.5f;vertices[i]=new Vector3(px,Height(px,pz),pz);uv[i]=new Vector2(x/(float)(n-1),z/(float)(n-1));}
            int k=0;for(int z=0;z<n-1;z++)for(int x=0;x<n-1;x++){int i=z*n+x;triangles[k++]=i;triangles[k++]=i+n;triangles[k++]=i+1;triangles[k++]=i+1;triangles[k++]=i+n;triangles[k++]=i+n+1;}
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(ModelRoot+"/SleepingWoods-Ground.asset");bool fresh=mesh==null;if(fresh)mesh=new Mesh();else mesh.Clear();mesh.name="SleepingWoods_ContinuousTerrain";mesh.indexFormat=IndexFormat.UInt32;mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();if(fresh)AssetDatabase.CreateAsset(mesh,ModelRoot+"/SleepingWoods-Ground.asset");else EditorUtility.SetDirty(mesh);return mesh;
        }

        private static Material GroundMaterial()
        {
            const int n=1024;var tex=new Texture2D(n,n,TextureFormat.RGB24,true);var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float wx=x/(float)(n-1)*176-88;float wz=y/(float)(n-1)*176-88;var p=new Vector2(wx,wz);float noise=Mathf.PerlinNoise(wx*0.15f+15,wz*0.15f+20);float micro=Mathf.PerlinNoise(wx*1.5f+45,wz*1.5f+35);
                var grass=Color.Lerp(new Color(0.25f,0.34f,0.20f),new Color(0.44f,0.47f,0.29f),noise);grass*=0.91f+micro*0.15f;
                float distance=RouteDistance(p);float path=1-SmoothRange(2.4f,5.4f,distance);
                float portalPath=(1-SmoothRange(5.5f,8.7f,p.magnitude))*0.65f;
                float startPath=1-SmoothRange(3,6,Vector2.Distance(p,new Vector2(0,-30)));
                path=Mathf.Max(path,portalPath,startPath);
                if(IsRamp(p,0))path=Mathf.Max(path,0.55f);
                var earth=Color.Lerp(new Color(0.35f,0.30f,0.21f),new Color(0.48f,0.41f,0.29f),noise);
                var color=Color.Lerp(grass,earth,path*0.67f);if(BoundaryDistance(p)>0)color=Color.Lerp(color,new Color(0.24f,0.30f,0.23f),0.45f);pixels[y*n+x]=color;
            }
            tex.SetPixels(pixels);tex.Apply();var pathTex=MaterialRoot+"/SleepingWoods-Ground-Albedo.png";File.WriteAllBytes(pathTex,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(pathTex,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(pathTex);importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.SaveAndReimport();
            var mat=AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot+"/SleepingWoods-Ground.mat");bool fresh=mat==null;if(fresh)mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="SleepingWoods_Ground"};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(pathTex));mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Smoothness",0.04f);if(fresh)AssetDatabase.CreateAsset(mat,MaterialRoot+"/SleepingWoods-Ground.mat");else EditorUtility.SetDirty(mat);return mat;
        }

        private static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>(true);var b=new Bounds(go.transform.position,Vector3.zero);if(rs.Length>0){b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);}return b;}
        private static GameObject Place(string path,Transform parent,string name,Vector3 position,Vector3 size,float yaw)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null)throw new IOException("Missing prefab: "+path);
            var holder=new GameObject(name);holder.transform.SetParent(parent,false);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(holder.transform,false);go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;
            var b=BoundsOf(go);go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(size.x/Mathf.Max(b.size.x,0.01f),size.y/Mathf.Max(b.size.y,0.01f),size.z/Mathf.Max(b.size.z,0.01f)));
            b=BoundsOf(go);go.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
            foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
            foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;for(int i=0;i<materials.Length;i++){var original=materials[i];if(original==null)continue;if(!MaterialCopies.TryGetValue(original,out var copy)){var copyName="Stage_"+original.name;var dest=MaterialRoot+"/"+copyName.Replace('/','_')+".mat";copy=AssetDatabase.LoadAssetAtPath<Material>(dest);if(copy==null){copy=new Material(original){name=copyName};if(copy.HasProperty("_BaseColor"))copy.SetColor("_BaseColor",copy.GetColor("_BaseColor")*new Color(0.90f,0.94f,0.88f,1));copy.enableInstancing=true;AssetDatabase.CreateAsset(copy,dest);}MaterialCopies.Add(original,copy);}materials[i]=copy;}renderer.sharedMaterials=materials;renderer.shadowCastingMode=ShadowCastingMode.On;
            }
            holder.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));return holder;
        }
        private static GameObject PlaceUniform(string path,Transform parent,string name,Vector3 position,float height,float yaw){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);var b=BoundsOf(prefab);float scale=height/b.size.y;return Place(path,parent,name,position,b.size*scale,yaw);}
        private static Material SimpleMaterial(string name,Color color,bool emissive=false)
        {
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",0.12f);
            if(emissive){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*2.5f);}AssetDatabase.CreateAsset(material,MaterialRoot+"/"+name+".mat");return material;
        }
        private static GameObject Primitive(PrimitiveType type,string name,Transform parent,Vector3 position,Vector3 scale,Material material,bool collision=false){var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;if(!collision)Object.DestroyImmediate(go.GetComponent<Collider>());return go;}

        private static void BuildBoundary(Transform parent)
        {
            for(int i=0;i<Boundary.Length;i++){var a=Boundary[i];var b=Boundary[(i+1)%Boundary.Length];var mid=(a+b)*0.5f;var go=new GameObject("PlayBoundary_"+i);go.transform.SetParent(parent,false);go.transform.position=new Vector3(mid.x,5,mid.y);var d=b-a;go.transform.rotation=Quaternion.LookRotation(new Vector3(d.x,0,d.y));var box=go.AddComponent<BoxCollider>();box.size=new Vector3(0.5f,12f,d.magnitude+0.4f);}
        }
        private static void BuildBridges(Transform parent)
        {
            foreach(float x in new[]{-13f,13f})
            {
                var bridge=Place(Pack+"Prefabs/Props/Bridge/EA01_Env_Bridge_03_PRE.prefab",parent,x<0?"WestWoodBridge_6x8m":"EastWoodBridge_6x8m",new Vector3(x,-0.28f,-8),new Vector3(8,0.7f,6),90);
                var collision=new GameObject("SmoothWalkDeck");collision.transform.SetParent(bridge.transform,false);var box=collision.AddComponent<BoxCollider>();box.center=new Vector3(0,-0.05f,0);box.size=new Vector3(6,0.12f,8);
                collision.transform.position=new Vector3(x,0,-8);
            }
        }
        private static void BuildGimmicks(Transform parent)
        {
            var stone=SimpleMaterial("Gimmick_Stone",new Color(0.30f,0.34f,0.29f));var gold=SimpleMaterial("Gimmick_Gold",new Color(0.85f,0.61f,0.17f),true);
            var points=new[]{new Vector2(-10,16),new Vector2(21,-13),new Vector2(-21,-13)};
            var crystalMesh=new Mesh{name="LightCrystal_Octahedron"};crystalMesh.vertices=new[]{Vector3.up,Vector3.down,Vector3.right,Vector3.forward,Vector3.left,Vector3.back};crystalMesh.triangles=new[]{0,3,2,0,4,3,0,5,4,0,2,5,1,2,3,1,3,4,1,4,5,1,5,2};crystalMesh.RecalculateNormals();AssetDatabase.CreateAsset(crystalMesh,ModelRoot+"/LightCrystal.asset");
            for(int i=0;i<points.Length;i++){var p=points[i];var group=Group(parent,"LightCrystal_"+(i+1)+"_VisualOnly");Primitive(PrimitiveType.Cylinder,"StoneBase",group,new Vector3(p.x,0.15f,p.y),new Vector3(1.3f,0.15f,1.3f),stone);for(int j=0;j<3;j++){var go=new GameObject("Crystal_"+j);go.transform.SetParent(group,false);go.transform.position=new Vector3(p.x+(j-1)*0.35f,0.8f,p.y+Mathf.Abs(j-1)*0.15f);go.transform.rotation=Quaternion.Euler(0,j*65,(j-1)*18);go.transform.localScale=new Vector3(0.25f,0.6f-(j%2)*0.12f,0.25f);go.AddComponent<MeshFilter>().sharedMesh=crystalMesh;go.AddComponent<MeshRenderer>().sharedMaterial=gold;}}
            var altars=new[]{new Vector2(-10,-17),new Vector2(10,33)};
            for(int i=0;i<altars.Length;i++){var p=altars[i];var group=Group(parent,"HealingAltar_"+(i+1)+"_VisualOnly");Primitive(PrimitiveType.Cylinder,"Footing",group,new Vector3(p.x,0.15f,p.y),new Vector3(1.8f,0.15f,1.8f),stone);Primitive(PrimitiveType.Cube,"StandingStone",group,new Vector3(p.x,0.8f,p.y),new Vector3(0.65f,1.3f,0.55f),stone);Primitive(PrimitiveType.Sphere,"WarmCore",group,new Vector3(p.x,1.1f,p.y-0.35f),Vector3.one*0.28f,gold);}
            var mist=Group(parent,"DarkMist_VisualOnly");mist.position=new Vector3(-37,0.4f,13);var ps=mist.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.duration=12;main.loop=true;main.startLifetime=10;main.startSpeed=0.13f;main.startSize=4;main.startColor=new Color(0.24f,0.16f,0.33f,0.075f);main.maxParticles=80;main.simulationSpace=ParticleSystemSimulationSpace.World;var emission=ps.emission;emission.rateOverTime=5;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=4;shape.rotation=new Vector3(90,0,0);
            var pm=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="DarkMist_Particles"};pm.SetFloat("_Surface",1);pm.SetFloat("_Blend",0);pm.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);pm.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);pm.SetFloat("_ZWrite",0);pm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");pm.renderQueue=3000;AssetDatabase.CreateAsset(pm,MaterialRoot+"/DarkMist.mat");ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=pm;ps.Simulate(8,true,true);ps.Play();
        }
        private static void ConfigureAtmosphere(Transform parent)
        {
            var sun=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);if(sun!=null){Undo.RecordObject(sun,"Stage sunlight");sun.transform.rotation=Quaternion.Euler(48,-30,0);sun.color=new Color(0.87f,0.94f,0.85f);sun.intensity=1.45f;sun.shadows=LightShadows.Soft;RenderSettings.sun=sun;}
            var skySource=AssetDatabase.LoadAssetAtPath<Material>(Pack+"Sky/Sunless_BlueSky_01.mat");if(skySource!=null){var sky=new Material(skySource){name="SleepingWoods_TwilightSky"};if(sky.HasProperty("_Tint"))sky.SetColor("_Tint",new Color(0.37f,0.48f,0.48f));AssetDatabase.CreateAsset(sky,MaterialRoot+"/TwilightSky.mat");RenderSettings.skybox=sky;}
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(0.40f,0.52f,0.51f);RenderSettings.ambientEquatorColor=new Color(0.29f,0.36f,0.29f);RenderSettings.ambientGroundColor=new Color(0.18f,0.23f,0.17f);RenderSettings.ambientIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(0.24f,0.36f,0.36f);RenderSettings.fogStartDistance=65;RenderSettings.fogEndDistance=180;
            var go=Group(parent,"StageLocal_GlobalVolume");var volume=go.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=10;var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            var colors=profile.Add<ColorAdjustments>(true);colors.saturation.Override(-12);colors.contrast.Override(-4);colors.postExposure.Override(0.35f);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(0.18f);bloom.threshold.Override(1.15f);var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
            AssetDatabase.CreateAsset(profile,DataRoot+"/SleepingWoods-VolumeProfile.asset");foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);volume.sharedProfile=profile;
        }
        private static void ConfigureCamera()
        {
            var camera=Camera.main;if(camera==null)throw new InvalidOperationException("Main Camera is required.");Undo.RecordObject(camera,"Stage overview");Undo.RecordObject(camera.transform,"Stage overview");camera.transform.position=new Vector3(0,105,-70);camera.transform.LookAt(new Vector3(0,0,4));camera.orthographic=true;camera.orthographicSize=58;camera.nearClipPlane=0.3f;camera.farClipPlane=350;camera.allowHDR=true;camera.clearFlags=CameraClearFlags.Skybox;
            var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;data.antialiasingQuality=AntialiasingQuality.High;
            var view=SceneView.lastActiveSceneView;if(view!=null)view.LookAt(new Vector3(0,0,4),camera.transform.rotation,75,false,true);
        }
        private static void AddPreview(Transform root)
        {
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Team05.StageMap.StageMapPreviewRig")).FirstOrDefault(t=>t!=null);if(type==null)throw new InvalidOperationException("StageMapPreviewRig must compile before building.");
            var group=Group(root,"09_MapPreview_Player");group.position=new Vector3(0,0.1f,-30);group.gameObject.layer=2;var controller=group.gameObject.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=0.35f;controller.center=new Vector3(0,0.9f,0);controller.slopeLimit=40;controller.stepOffset=0.3f;
            var material=SimpleMaterial("Preview_Player_Charcoal",new Color(0.18f,0.23f,0.25f));Primitive(PrimitiveType.Capsule,"PreviewBody_1.8m",group,group.position+Vector3.up*0.9f,new Vector3(0.55f,0.9f,0.55f),material);foreach(var t in group.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
            var rig=group.gameObject.AddComponent(type);var serialized=new SerializedObject(rig);serialized.FindProperty("_previewCamera").objectReferenceValue=Camera.main;serialized.ApplyModifiedPropertiesWithoutUndo();
            var cameraType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Team05.StageMap.StageMapThirdPersonCamera")).FirstOrDefault(t=>t!=null);
            if(cameraType==null)throw new InvalidOperationException("StageMapThirdPersonCamera must compile before building.");
            var cameraRig=Camera.main.GetComponent(cameraType)??Camera.main.gameObject.AddComponent(cameraType);var cameraSettings=new SerializedObject(cameraRig);cameraSettings.FindProperty("_target").objectReferenceValue=group;cameraSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        public static string Polish()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Polish in Edit Mode only.");
            var root=GameObject.Find(RootName);if(root==null)throw new InvalidOperationException("Map not found.");
            var forest=root.transform.Find("03_Forest");
            foreach(var child in forest.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            var names=new[]{"EA01_Env_Tree_02a_PRE","EA01_Env_Tree_04a_PRE","EA01_Env_Tree_06d_PRE","EA01_Env_Tree_11a_PRE","EA01_Env_Tree_03a_PRE"};
            var rng=new System.Random(505);
            for(int edge=0;edge<Boundary.Length;edge++)
            {
                var a=Boundary[edge];var b=Boundary[(edge+1)%Boundary.Length];var d=(b-a).normalized;var outward=new Vector2(d.y,-d.x);int count=Mathf.CeilToInt(Vector2.Distance(a,b)/5.5f);
                for(int i=0;i<count;i++)
                {
                    var p=Vector2.Lerp(a,b,(i+0.4f)/count)+outward*(10.5f+(float)rng.NextDouble()*6f);
                    PlaceUniform(Pack+"Prefabs/Env/Tree/"+names[(i+edge)%names.Length]+".prefab",forest,"OuterCanopy_"+edge+"_"+i,new Vector3(p.x,Height(p.x,p.y)-0.2f,p.y),10f+(float)rng.NextDouble()*4f,(float)rng.NextDouble()*360f);
                }
            }
            var positions=new[]{new Vector2(-41,20),new Vector2(41,20),new Vector2(-41,-22),new Vector2(41,-22),new Vector2(-17,42),new Vector2(19,42)};
            for(int i=0;i<positions.Length;i++){var p=positions[i];PlaceUniform(Pack+"Prefabs/Env/Tree/"+names[i%names.Length]+".prefab",forest,"InnerEdgeTree_"+i,new Vector3(p.x,Height(p.x,p.y),p.y),7.5f,i*67f);}
            var crownPath=Pack+"Prefabs/Env/TreeCrown/EA01_Env_TreeCrown_04_PRE.prefab";
            Place(crownPath,forest,"Landmark_Canopy",new Vector3(0,13.2f,37),new Vector3(20,8,16),15);
            for(int i=0;i<10;i++)
            {
                float angle=i*Mathf.PI*2/10;var p=new Vector2(Mathf.Sin(angle)*61,Mathf.Cos(angle)*61);
                Place(crownPath,forest,"Backdrop_Canopy_"+i,new Vector3(p.x,Height(p.x,p.y)+8,p.y),new Vector3(13,6,12),i*37);
            }
            foreach(Transform cliff in root.transform.Find("02_Boundary_Cliffs"))
                if(cliff.name.StartsWith("BoundaryCliff_"))cliff.localScale=new Vector3(1,0.72f,1);
            var mesh=BuildGroundMesh();var ground=root.transform.Find("01_Terrain_and_Ramps/ContinuousGround_92m_PlayBoundary");ground.GetComponent<MeshFilter>().sharedMesh=mesh;ground.GetComponent<MeshCollider>().sharedMesh=null;ground.GetComponent<MeshCollider>().sharedMesh=mesh;ground.GetComponent<Renderer>().sharedMaterial=GroundMaterial();
            var sun=RenderSettings.sun;sun.intensity=1.7f;sun.color=new Color(0.83f,0.94f,0.91f);sun.transform.rotation=Quaternion.Euler(56,-30,0);
            RenderSettings.ambientSkyColor=new Color(0.50f,0.65f,0.62f);RenderSettings.ambientEquatorColor=new Color(0.38f,0.48f,0.40f);RenderSettings.ambientGroundColor=new Color(0.24f,0.31f,0.23f);
            RenderSettings.fogColor=new Color(0.36f,0.48f,0.46f);RenderSettings.fogStartDistance=130;RenderSettings.fogEndDistance=260;
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(DataRoot+"/SleepingWoods-VolumeProfile.asset");if(profile.TryGet<ColorAdjustments>(out var colors)){colors.postExposure.Override(0.65f);colors.saturation.Override(-18);EditorUtility.SetDirty(colors);}
            var mistMaterial=AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot+"/DarkMist.mat");
            var soft=new Texture2D(64,64,TextureFormat.RGBA32,true);var pixels=new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float dx=(x-31.5f)/31.5f;float dy=(y-31.5f)/31.5f;float radius=Mathf.Sqrt(dx*dx+dy*dy);pixels[y*64+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-radius),2));}
            soft.SetPixels(pixels);soft.Apply();var softPath=MaterialRoot+"/DarkMist-SoftDisc.png";File.WriteAllBytes(softPath,soft.EncodeToPNG());Object.DestroyImmediate(soft);AssetDatabase.ImportAsset(softPath,ImportAssetOptions.ForceSynchronousImport);mistMaterial.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(softPath));EditorUtility.SetDirty(mistMaterial);
            var camera=Camera.main;camera.transform.position=new Vector3(0,102,-76);camera.transform.LookAt(new Vector3(0,0,4));camera.orthographicSize=58;
            var view=SceneView.lastActiveSceneView;if(view!=null)view.LookAt(new Vector3(0,0,4),camera.transform.rotation,75,false,true);
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return "Polished forest density, exposure, extended background terrain; gameplay heights unchanged. "+Validate();
        }

        public static string Capture()
        {
            var camera=Camera.main;var rt=RenderTexture.GetTemporary(1600,1100,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var previous=camera.targetTexture;var active=RenderTexture.active;
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var texture=new Texture2D(1600,1100,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1600,1100),0,0);texture.Apply();var file=ReportRoot+(Application.isPlaying?"/sleeping-woods-walk-preview.png":"/sleeping-woods-overview.png");File.WriteAllBytes(file,texture.EncodeToPNG());Object.DestroyImmediate(texture);return file;}
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
        }

        public static string CheckWalking()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Run walking checks in Play Mode.");
            var player=GameObject.Find(RootName+"/09_MapPreview_Player");var controller=player.GetComponent<CharacterController>();var rig=player.GetComponents<MonoBehaviour>().First(m=>m.GetType().Name=="StageMapPreviewRig");rig.enabled=false;
            var rows=new List<object>();int failed=0;
            try
            {
                foreach(var t in Terraces)foreach(var dir in t.Directions)
                {
                    var start=t.Center+dir*(6+t.Run+0.7f);var end=t.Center+dir*4.2f;controller.enabled=false;player.transform.position=new Vector3(start.x,0.1f,start.y);controller.enabled=true;Physics.SyncTransforms();
                    var direction=new Vector3(end.x-start.x,0,end.y-start.y).normalized;int steps=Mathf.CeilToInt(Vector2.Distance(start,end)/0.1f);
                    for(int i=0;i<steps;i++){controller.Move(direction*0.1f+Vector3.down*0.04f);Physics.SyncTransforms();}
                    var target=new Vector3(end.x,t.Height,end.y);bool climbed=Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),end)<0.5f&&player.transform.position.y>t.Height-0.2f;
                    for(int i=0;i<steps;i++){controller.Move(-direction*0.1f+Vector3.down*0.1f);Physics.SyncTransforms();}
                    bool descended=Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),start)<0.6f&&player.transform.position.y<0.5f;if(!climbed||!descended)failed++;
                    rows.Add(new{id=t.Id,direction=DirectionName(dir),climbed,descended});
                }
                foreach(float x in new[]{-13f,13f})
                {
                    controller.enabled=false;player.transform.position=new Vector3(x,0.12f,-13.5f);controller.enabled=true;Physics.SyncTransforms();
                    float lowest=999;for(int i=0;i<110;i++){controller.Move(new Vector3(0,-0.04f,0.1f));Physics.SyncTransforms();lowest=Mathf.Min(lowest,player.transform.position.y);}
                    bool crossed=player.transform.position.z>-3.2f&&lowest>-0.2f;if(!crossed)failed++;rows.Add(new{bridge=x<0?"West":"East",crossed,lowestY=lowest});
                }
                for(int i=0;i<Boundary.Length;i++)
                {
                    var a=Boundary[i];var b=Boundary[(i+1)%Boundary.Length];var tangent=(b-a).normalized;var normal=new Vector2(tangent.y,-tangent.x);var start=(a+b)*0.5f-normal*2;
                    controller.enabled=false;player.transform.position=new Vector3(start.x,0.1f,start.y);controller.enabled=true;Physics.SyncTransforms();
                    for(int j=0;j<65;j++){controller.Move(new Vector3(normal.x*0.1f,-0.04f,normal.y*0.1f));Physics.SyncTransforms();}
                    float distance=BoundaryDistance(new Vector2(player.transform.position.x,player.transform.position.z));bool blocked=distance<0;if(!blocked)failed++;rows.Add(new{boundary=i,blocked,distance});
                }
                var checks=new{ramps=12,bridges=2,boundarySegments=8,failed,results=rows};var json=Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(ReportRoot+"/sleeping-woods-walking-checks.json",json);return json;
            }
            finally{rig.GetType().GetMethod("ResetPreview").Invoke(rig,null);rig.enabled=true;}
        }

        public static string FinalAudit()
        {
            var root=GameObject.Find(RootName);if(root==null)throw new InvalidOperationException("Map not found.");int disabledHelpers=0;
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if(renderer.sharedMaterials.Any(m=>m!=null&&m.name.IndexOf("ColliderMat",StringComparison.OrdinalIgnoreCase)>=0)){renderer.enabled=false;disabledHelpers++;}
            }
            Physics.SyncTransforms();
            var portal=Physics.OverlapSphere(new Vector3(0,0.9f,0),7.8f).Where(c=>!(c is MeshCollider)&&!(c is CharacterController)).Select(c=>c.name).ToArray();
            var start=Physics.OverlapSphere(new Vector3(0,0.9f,-30),5.8f).Where(c=>!(c is MeshCollider)&&!(c is CharacterController)).Select(c=>c.name).ToArray();
            if(!Application.isPlaying){EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
            return Newtonsoft.Json.JsonConvert.SerializeObject(new{disabledHelpers,portalObstructions=portal,startObstructions=start});
        }

        public static string Validate()
        {
            var root=GameObject.Find(RootName);if(root==null)throw new InvalidOperationException("Map not found.");var path=new NavMeshPath();var rows=new List<object>();int failed=0;
            foreach(var t in Terraces)foreach(var dir in t.Directions)
            {
                var foot=t.Center+dir*(6+t.Run+0.7f);var top=t.Center-dir*1f;var mid=t.Center+dir*(6+t.Run*0.5f);
                bool footFound=NavMesh.SamplePosition(new Vector3(foot.x,0.1f,foot.y),out var f,1.2f,NavMesh.AllAreas);
                bool topFound=NavMesh.SamplePosition(new Vector3(top.x,t.Height+0.1f,top.y),out var h,1f,NavMesh.AllAreas);
                bool midFound=NavMesh.SamplePosition(new Vector3(mid.x,t.Height*0.5f+0.1f,mid.y),out var m,0.6f,NavMesh.AllAreas);
                bool complete=footFound&&topFound&&midFound&&NavMesh.CalculatePath(f.position,m.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete&&NavMesh.CalculatePath(m.position,h.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                bool toCenter=topFound&&NavMesh.CalculatePath(h.position,Vector3.zero,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                if(!complete||!toCenter)failed++;rows.Add(new{id=t.Id,direction=DirectionName(dir),footFound,topFound,midFound,complete,toCenter});
            }
            var shaders=root.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader).Distinct().Select(s=>new{name=s.name,supported=s.isSupported}).ToArray();
            var report=new{scene=SceneManager.GetActiveScene().path,playMode=Application.isPlaying,checkedRamps=12,failedPaths=failed,paths=rows,shaders,roots=root.transform.childCount,meshTriangles=root.GetComponentsInChildren<MeshFilter>().Where(m=>m.sharedMesh!=null).Sum(m=>(long)m.sharedMesh.triangles.Length/3),boundarySegments=8};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);Directory.CreateDirectory(ReportRoot);File.WriteAllText(ReportRoot+"/sleeping-woods-validation.json",json);return json;
        }
    }
}
