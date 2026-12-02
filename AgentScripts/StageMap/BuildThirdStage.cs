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
    public static class BuildThirdStage
    {
        private const string ScenePath="Assets/01.Scenes/Test_Stage_Scenes/Test_3_Stage.unity";
        private const string Pack="Assets/EmaceArt/Necropoly/Prefabs/";
        private const string Output="Assets/06.Materials/StageMap/Stage3Graveyard";
        private const string Models="Assets/05.Models/StageMap/Stage3Graveyard";
        private const string Data="Assets/11.DataTables/StageMap/Stage3Graveyard";
        private const string Variants="Assets/03.Prefabs/Stage/Stage3Graveyard";
        private const string Reports="Docs/StageMap/Builds/Stage3Graveyard";
        private const string Temp="Temp/Stage3Graveyard";
        private static readonly string[] Statues=Enumerable.Range(0,6).Select(i=>Pack+"Characters/Statue/EA_Characters_Statue_Clean_1"+(char)('a'+i)+"_PRE.prefab").ToArray();
        private const string Wall=Pack+"Arch/Wall_02/EA_Arch_Wall_02_Ruin_01a_PRE.prefab";
        private const string Column=Pack+"Rubbish/Column/EA_Rubbish_Column_01a_PRE.prefab";
        private const string Fence=Pack+"Exterior/Fence/EA_Exterior_Fence_01a_PRE.prefab";
        private const string Grave=Pack+"Grave/Stone/EA_Grave_Stone_Mini_01a_PRE.prefab";
        private const string Stairs=Pack+"Stairs/Clean/EA_Stairs_Clean_Steps_01a_PRE.prefab";
        private const string Tree=Pack+"Environment/Nature/EA_Environment_Nature_Tree_3a_PRE.prefab";
        private const string TreeWide=Pack+"Environment/Nature/EA03_Environment_Nature_Tree_1a_PRE.prefab";
        private const string Rock=Pack+"Environment/Rock/EA_Environment_Rock_01a_PRE.prefab";
        private const string Lantern=Pack+"Exterior/Lantern/EA_Exterior_Lantern_Solid_01a_PRE.prefab";
        private static readonly Dictionary<string,Material> Copies=new Dictionary<string,Material>();
        private static readonly List<object> Placements=new List<object>();
        private static MeshCollider Ground;
        private static Transform Root,Anchors;
        private sealed class Terrace
        {
            public string Name;public Vector2 Center;public float Height;public float[] Ramps;
            public Terrace(string name,float x,float z,float h,params float[] ramps){Name=name;Center=new Vector2(x,z);Height=h;Ramps=ramps;}
        }
        private static readonly Terrace[] Terraces={new Terrace("T1_SouthWest",-26,-20,2,0,90),new Terrace("T2_SouthEast",26,-20,2.25f,180,90),
            new Terrace("T3_NorthWest",-26,23,2.5f,0,-90),new Terrace("T4_NorthEast",26,23,2.8f,180,-90)};

        public static string Prepare()
        {
            AssetDatabase.ImportAsset("Assets/Shaders/Stage3Graveyard/CemeteryGround.shader",ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
            var shader=Shader.Find("Team05/Stage3Graveyard/CemeteryGround");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Cemetery ground shader failed import.");
            return "Cemetery ground shader ready.";
        }
        public static string Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            if(File.Exists(ScenePath)||Directory.Exists(Output)||Directory.Exists(Models)||Directory.Exists(Data)||Directory.Exists(Variants))throw new IOException("Stage 3 output already exists; refusing to overwrite.");
            Directory.CreateDirectory(Temp);Directory.CreateDirectory(Reports);
            var protectedFiles=Protected();File.WriteAllText(Temp+"/protected.json",JsonConvert.SerializeObject(protectedFiles,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();bool previousDirty=previous.isDirty;var selection=Selection.objects;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);Folder(Output);Folder(Models);Folder(Data);Folder(Variants);
                Root=Group("Stage3_Graveyard",null);var terrain=Group("01_Continuous_Terrain",Root);var steps=Group("02_Stair_Skins",Root);Ignore(steps);
                var graveyards=Group("03_Grave_Plots",Root);var ruins=Group("04_Ruined_Walls_and_Columns",Root);var statues=Group("05_Statues",Root);
                var fences=Group("06_Iron_Fences",Root);var backdrop=Group("07_Outer_Backdrop",Root);Ignore(backdrop);var lamps=Group("08_Cold_Lanterns",Root);Ignore(lamps);
                var bounds=Group("09_Playable_Bounds",Root);Anchors=Group("10_Layout_Anchors",Root);var exclusions=Group("11_Navigation_Exclusions",Root);
                var groundMesh=MakeGround();groundMesh.name="Graveyard_Ground";AssetDatabase.CreateAsset(groundMesh,Models+"/Graveyard_Ground.asset");
                var material=new Material(Shader.Find("Team05/Stage3Graveyard/CemeteryGround")){name="Graveyard_Moonlit_Stone"};
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/EmaceArt/Necropoly/Textures/ground_texture.png"));AssetDatabase.CreateAsset(material,Output+"/Graveyard_Moonlit_Stone.mat");
                var ground=Group("Continuous_92m_Graveyard",terrain).gameObject;ground.AddComponent<MeshFilter>().sharedMesh=groundMesh;ground.AddComponent<MeshRenderer>().sharedMaterial=material;Ground=ground.AddComponent<MeshCollider>();Ground.sharedMesh=groundMesh;
                Anchor("PlayerStart_R6",new Vector2(0,-30));Anchor("Portal_Center_R8",Vector2.zero);Anchor("Guardian_Worm_Clear_R12",Vector2.zero);Anchor("Angel_Approach",new Vector2(0,32));
                for(int i=0;i<8;i++)
                {
                    float a=i*45*Mathf.Deg2Rad;var normal=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));float distance=i%2==0?46:80/Mathf.Sqrt(2);
                    var wall=Group("Boundary_"+i,bounds);wall.position=normal*(distance+.5f)+Vector3.up*8;wall.rotation=Quaternion.Euler(0,-i*45,0);
                    wall.gameObject.AddComponent<BoxCollider>().size=new Vector3(1,20,i%2==0?69:19);Ignore(wall);
                    var outside=Group("Outside_NotWalkable_"+i,exclusions);outside.position=normal*(distance-.4f+60)+Vector3.up*24;outside.rotation=wall.rotation;
                    var v=outside.gameObject.AddComponent<NavMeshModifierVolume>();v.center=Vector3.zero;v.size=new Vector3(120,80,280);v.area=NavMesh.GetAreaFromName("Not Walkable");
                }
                var variants=MakeVariants(scene);
                Place(variants[0],statues,"S1_Great_Angel",new Vector2(0,39),new Vector3(4.6f,10.5f,4.6f),180,true);
                var statuePositions=new[]{new Vector2(-33,-26),new Vector2(33,-26),new Vector2(-33,29),new Vector2(33,29)};
                for(int i=0;i<4;i++)Place(i<2?variants[i+1]:Statues[i+1],statues,"S"+(i+2)+"_Terrace_Memorial",statuePositions[i],new Vector3(2.8f,4.4f,2.8f),i%2==0?90:-90,true);
                Place(Statues[5],statues,"S6_West_Watcher",new Vector2(-37,0),new Vector3(2.6f,5.5f,2.6f),90,true);
                int graveCount=0;
                foreach(var terrace in Terraces)
                {
                    Anchor(terrace.Name+"_Center",terrace.Center);
                    foreach(float angle in terrace.Ramps)
                    {
                        var d=Direction(angle);float edge=Mathf.Abs(d.x)>.5f?11:9;
                        for(int k=0;k<=6;k++)Anchor(terrace.Name+"_Ramp"+angle+"_"+k,terrace.Center+d*Mathf.Lerp(edge-1.5f,edge+12,k/6f));
                        MakeStairSkin(steps,terrace,angle);
                    }
                    for(int row=0;row<3;row++)for(int col=0;col<4;col++)
                    {
                        var p=terrace.Center+new Vector2(-6+col*4,-5+row*5);
                        if(statuePositions.Any(s=>Vector2.Distance(s,p)<3.2f))continue;
                        string source=Pack+"Grave/Stone/EA_Grave_Stone_Mini_01"+(char)('a'+graveCount%5)+"_PRE.prefab";
                        Place(source,graveyards,"Grave_"+(++graveCount),p,new Vector3(1.05f,1.45f,.8f),row%2==0?0:5,true);
                    }
                    float faceZ=terrace.Center.y<0?terrace.Center.y+10:terrace.Center.y-10;
                    foreach(float offset in new[]{-11f,-7,7,11})Place(Wall,ruins,"Ruined_Wall_"+ruins.childCount,new Vector2(terrace.Center.x+offset,faceZ),new Vector3(3.5f,1.8f,.9f),terrace.Center.y<0?0:180,true);
                    float outsideX=terrace.Center.x<0?-38:38;
                    foreach(float offset in new[]{-6f,-2,2,6})Place(Fence,fences,"Iron_Side_"+fences.childCount,new Vector2(outsideX,terrace.Center.y+offset),new Vector3(4,1.7f,.3f),90,true);
                    float backZ=terrace.Center.y<0?terrace.Center.y-10:terrace.Center.y+10;
                    foreach(float offset in new[]{-6f,-2,2,6})Place(Fence,fences,"Iron_Back_"+fences.childCount,new Vector2(terrace.Center.x+offset,backZ),new Vector3(4,1.7f,.3f),0,true);
                }
                foreach(var p in new[]{new Vector2(-10,-39),new Vector2(10,-39),new Vector2(-10,37),new Vector2(10,37)})Place(Column,ruins,"Broken_Column_"+ruins.childCount,p,new Vector3(1.5f,4.2f,1.5f),0,true);
                foreach(var p in new[]{new Vector2(0,-40),new Vector2(-40,0),new Vector2(40,0),new Vector2(-14,38),new Vector2(14,38),new Vector2(-40,-31),new Vector2(40,-31),new Vector2(-40,32),new Vector2(40,32)})Anchor("OuterLoop_"+Anchors.childCount,p);
                for(int i=0;i<18;i++)
                {
                    float a=i*20*Mathf.Deg2Rad;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));float r=Mathf.Min(46/Mathf.Max(.001f,Mathf.Abs(d.x)),46/Mathf.Max(.001f,Mathf.Abs(d.y)),80/(Mathf.Abs(d.x)+Mathf.Abs(d.y)))+4;
                    var tree=Place(TreeWide,backdrop,"Cemetery_Tree_"+i,d*r,new Vector3(8+i%3,13+i%4,8+i%3),i*73,false);
                    foreach(var renderer in tree.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>DarkTreeMaterial()).ToArray();
                }
                foreach(var p in new[]{new Vector2(-12,-12),new Vector2(12,-12),new Vector2(-12,13),new Vector2(12,13),new Vector2(-9,-36),new Vector2(9,-36),new Vector2(-7,34),new Vector2(7,34)})MakeLamp(lamps,p);
                SetAtmosphere(scene);
                var surface=Root.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.16f;surface.minRegionArea=2;
                surface.BuildNavMesh();if(surface.navMeshData==null)throw new InvalidOperationException("NavMesh bake failed.");surface.navMeshData.name="NavMesh-Test_3_Stage";AssetDatabase.CreateAsset(surface.navMeshData,Data+"/NavMesh-Test_3_Stage.asset");EditorUtility.SetDirty(surface);
                AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Scene save failed.");
                CheckProtected(protectedFiles);File.WriteAllText(Reports+"/placements.json",JsonConvert.SerializeObject(Placements,Formatting.Indented));
                File.WriteAllText(Reports+"/application.json",JsonConvert.SerializeObject(new{scene=ScenePath,terraces=4,ramps=8,statues=6,ruinedWallsAndColumns=20,graves=graveCount,fenceSegments=32,
                    originalMapsUnchanged=true,sourceAssetsUnchanged=true,previousSceneDirtyBefore=previousDirty,previousSceneDirtyAfter=previous.isDirty},Formatting.Indented));
            }
            finally
            {
                SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;
            }
            return ValidateAndCapture();
        }
        private static Transform Group(string name,Transform parent){var go=new GameObject(name);if(parent!=null)go.transform.SetParent(parent,false);return go.transform;}
        private static void Ignore(Transform t){var modifier=t.gameObject.AddComponent<NavMeshModifier>();modifier.ignoreFromBuild=true;}
        private static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        private static Vector2 Direction(float a)=>new Vector2(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
        private static float Height(Vector2 p,bool includeTerraces=true)
        {
            float h=.08f*(Mathf.PerlinNoise(p.x*.06f+8,p.y*.06f+8)-.5f);
            foreach(var t in includeTerraces?Terraces:Array.Empty<Terrace>())
            {
                var delta=p-t.Center;float d=Mathf.Max(Mathf.Abs(delta.x)/11,Mathf.Abs(delta.y)/9);float part=t.Height*(1-Smooth(.95f,1.22f,d));
                foreach(float angle in t.Ramps)
                {
                    var direction=Direction(angle);float along=Vector2.Dot(delta,direction);float edge=Mathf.Abs(direction.x)>.5f?11:9;
                    if(along<edge-2||along>edge+12)continue;
                    float across=Mathf.Abs(delta.x*direction.y-delta.y*direction.x);part=Mathf.Max(part,t.Height*(1-Smooth(edge-1.5f,edge+12,along))*(1-Smooth(4,5.3f,across)));
                }
                h=Mathf.Max(h,part);
            }
            h*=Smooth(9,12,p.magnitude)*Smooth(6.5f,9,Vector2.Distance(p,new Vector2(0,-30)));
            float outside=Mathf.Max(Mathf.Abs(p.x)-46,Mathf.Abs(p.y)-46,(Mathf.Abs(p.x)+Mathf.Abs(p.y)-80)/Mathf.Sqrt(2));
            return Mathf.Lerp(h,5.5f+Mathf.Sin(p.x*.17f)*Mathf.Cos(p.y*.14f),Smooth(.8f,7,outside));
        }
        private static Mesh MakeGround(bool includeTerraces=true)
        {
            const int n=217;var vertices=new List<Vector3>();var indices=new List<int>();
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){var p=new Vector2(-54+x*.5f,-54+z*.5f);vertices.Add(new Vector3(p.x,Height(p,includeTerraces),p.y));}
            bool Inside(int i)=>Mathf.Abs(vertices[i].x)+Mathf.Abs(vertices[i].z)<=94.001f;
            void Add(int a,int b,int c){if(Inside(a)&&Inside(b)&&Inside(c))indices.AddRange(new[]{a,b,c});}
            for(int z=0;z<n-1;z++)for(int x=0;x<n-1;x++){int a=z*n+x;Add(a,a+n,a+1);Add(a+1,a+n,a+n+1);}
            var edges=new Dictionary<ulong,(int a,int b,int count)>();
            for(int i=0;i<indices.Count;i+=3)for(int k=0;k<3;k++)
            {
                int a=indices[i+k],b=indices[i+(k+1)%3];ulong key=((ulong)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
                edges[key]=edges.TryGetValue(key,out var e)?(e.a,e.b,e.count+1):(a,b,1);
            }
            int bottom=vertices.Count;vertices.Add(new Vector3(0,-4,0));
            foreach(var edge in edges.Values.Where(e=>e.count==1))
            {
                int a=vertices.Count;var va=vertices[edge.a];var vb=vertices[edge.b];vertices.Add(new Vector3(va.x,-4,va.z));vertices.Add(new Vector3(vb.x,-4,vb.z));
                indices.AddRange(new[]{edge.a,edge.b,a+1,edge.a,a+1,a,bottom,a+1,a});
            }
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private static float GroundY(Vector2 p)
        {
            if(!Ground.Raycast(new Ray(new Vector3(p.x,100,p.y),Vector3.down),out var hit,200))throw new InvalidOperationException("No terrain below "+p);return hit.point.y;
        }
        private static void Anchor(string name,Vector2 p){var t=Group(name,Anchors);t.position=new Vector3(p.x,GroundY(p),p.y);}
        private static GameObject Place(string source,Transform parent,string name,Vector2 at,Vector3 size,float yaw,bool solid)
        {
            var wrapper=Group(name,parent);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(source)??throw new IOException(source);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);instance.transform.SetParent(wrapper,false);
            foreach(var collider in instance.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
            foreach(var light in instance.GetComponentsInChildren<Light>(true))Object.DestroyImmediate(light);
            var b=BoundsOf(instance);instance.transform.localScale=Vector3.Scale(instance.transform.localScale,new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z));wrapper.rotation=Quaternion.Euler(0,yaw,0);
            b=BoundsOf(wrapper.gameObject);wrapper.position+=new Vector3(at.x-b.center.x,GroundY(at)-b.min.y,at.y-b.center.z);
            foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>CopyMaterial(m,name.StartsWith("Grave",StringComparison.Ordinal)?"Moss":"Moonstone")).ToArray();
            if(solid)Solid(wrapper.gameObject);Placements.Add(new{name,source,position=V(wrapper.position)});return wrapper.gameObject;
        }
        private static void Solid(GameObject go)
        {
            var b=BoundsOf(go);float low=GroundY(new Vector2(b.center.x,b.center.z))-.15f;var t=Group("Collision_Solid",go.transform);t.rotation=Quaternion.identity;t.position=new Vector3(b.center.x,(low+b.max.y)*.5f,b.center.z);
            var box=t.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(b.size.x*.9f,b.max.y-low,b.size.z*.9f);
            var volume=t.gameObject.AddComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=box.size+new Vector3(.4f,1,.4f);volume.area=NavMesh.GetAreaFromName("Not Walkable");
            var modifier=t.gameObject.AddComponent<NavMeshModifier>();modifier.overrideArea=true;modifier.area=NavMesh.GetAreaFromName("Not Walkable");
        }
        private static Material CopyMaterial(Material source,string palette)
        {
            if(source==null)return null;if(AssetDatabase.GetAssetPath(source).StartsWith(Output+"/",StringComparison.Ordinal))return source;
            string key=source.GetInstanceID()+palette;if(Copies.TryGetValue(key,out var copy))return copy;
            copy=new Material(source){name=source.name+"_S3_"+palette};if(copy.HasProperty("_BaseColor"))copy.SetColor("_BaseColor",copy.GetColor("_BaseColor")*(palette=="Moss"?new Color(.72f,.83f,.78f):new Color(.86f,.94f,1)));
            copy.enableInstancing=true;AssetDatabase.CreateAsset(copy,Output+"/"+copy.name.Replace('/','_')+".mat");Copies[key]=copy;return copy;
        }
        private static string[] MakeVariants(Scene scene)
        {
            var paths=new string[3];for(int i=0;i<3;i++)
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Statues[i]),scene);
                foreach(var collider in instance.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
                foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>CopyMaterial(m,i==1?"Moss":"Moonstone")).ToArray();
                paths[i]=Variants+"/Memorial_"+(i+1)+".prefab";PrefabUtility.SaveAsPrefabAsset(instance,paths[i]);Object.DestroyImmediate(instance);
            }
            return paths;
        }
        private static Material DarkTreeMaterial()
        {
            string path=Output+"/Cypress_Charcoal.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Cypress_Charcoal"};material.SetColor("_BaseColor",new Color(.12f,.16f,.19f));AssetDatabase.CreateAsset(material,path);return material;
        }
        private static void MakeStairSkin(Transform parent,Terrace terrace,float angle)
        {
            var direction=Direction(angle);float edge=Mathf.Abs(direction.x)>.5f?11:9;var upper=terrace.Center+direction*(edge-1.5f);var lower=terrace.Center+direction*(edge+12);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Stairs);float correlation=0;
            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var vertices=filter.sharedMesh.vertices;var b=filter.sharedMesh.bounds;
                foreach(var v in vertices)correlation+=(v.z-b.center.z)*(v.y-b.center.y);
            }
            var high=correlation>=0?-direction:direction;float yaw=Mathf.Atan2(high.x,high.y)*Mathf.Rad2Deg;
            var skin=Place(Stairs,parent,terrace.Name+"_Stairs_"+angle,(upper+lower)*.5f,new Vector3(8,terrace.Height,13.5f),yaw,false);
            var bounds=BoundsOf(skin);skin.transform.position+=Vector3.up*(GroundY(lower)+.025f-bounds.min.y);
        }
        private static void MakeLamp(Transform parent,Vector2 p)
        {
            var fixture=Place(Lantern,parent,"Cold_Lantern_"+parent.childCount,p,new Vector3(.48f,2.5f,.48f),0,false);
            var b=BoundsOf(fixture);var lightGo=Group("Blue_White_Glass",fixture.transform);lightGo.position=new Vector3(b.center.x,b.max.y-.2f,b.center.z);
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.transform.SetParent(lightGo,false);sphere.transform.localScale=new Vector3(.15f,.20f,.15f);Object.DestroyImmediate(sphere.GetComponent<Collider>());
            var material=AssetDatabase.LoadAssetAtPath<Material>(Output+"/Cold_Glass.mat");
            if(material==null)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Cold_Glass"};material.SetColor("_BaseColor",new Color(.55f,.75f,1));material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(1,1.8f,3));AssetDatabase.CreateAsset(material,Output+"/Cold_Glass.mat");
            }
            sphere.GetComponent<MeshRenderer>().sharedMaterial=material;var light=lightGo.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(.6f,.78f,1);light.intensity=2;light.range=6;light.shadows=LightShadows.None;
        }
        private static void SetRenderSettings(Light sun)
        {
            RenderSettings.sun=sun;RenderSettings.skybox=null;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=new Color(.25f,.32f,.41f);RenderSettings.fogStartDistance=35;RenderSettings.fogEndDistance=175;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.58f,.64f,.74f);
            var probe=new SphericalHarmonicsL2();probe.AddAmbientLight(new Color(.40f,.46f,.55f));RenderSettings.ambientProbe=probe;
        }
        private static void SetAtmosphere(Scene scene)
        {
            var atmosphere=Group("Stage3_Moonlight",null);
            var sun=Group("Pale_Moonlight",atmosphere).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(.76f,.86f,1);sun.intensity=1.75f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(40,-35,0);
            var fill=Group("Soft_Fill",atmosphere).gameObject.AddComponent<Light>();fill.type=LightType.Directional;fill.color=new Color(.6f,.67f,.78f);fill.intensity=.45f;fill.transform.rotation=Quaternion.Euler(55,145,0);fill.shadows=LightShadows.None;
            SetRenderSettings(sun);
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Graveyard_Atmosphere";
            var color=profile.Add<ColorAdjustments>();color.postExposure.Override(.35f);color.contrast.Override(7);color.saturation.Override(-12);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom=profile.Add<Bloom>();bloom.intensity.Override(.25f);bloom.threshold.Override(1.2f);
            profile.Add<Vignette>().intensity.Override(.12f);AssetDatabase.CreateAsset(profile,Output+"/Graveyard_Atmosphere.asset");foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
            var volume=atmosphere.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=200;volume.sharedProfile=profile;
            var camera=Group("Main Camera",null).gameObject.AddComponent<Camera>();camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;
            camera.orthographic=true;camera.orthographicSize=62;camera.nearClipPlane=.1f;camera.farClipPlane=400;camera.transform.position=new Vector3(57,57,-60);camera.transform.LookAt(new Vector3(0,1,3));
            var additional=camera.GetUniversalAdditionalCameraData();additional.renderPostProcessing=true;additional.requiresDepthOption=CameraOverrideOption.On;
        }
        private static void Folder(string path)
        {
            string parent=Path.GetDirectoryName(path).Replace('\\','/');if(!AssetDatabase.IsValidFolder(parent))Folder(parent);
            if(!AssetDatabase.IsValidFolder(path))AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
        private static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
        private static Dictionary<string,string> Protected()
        {
            var prefabs=Statues.Concat(new[]{Wall,Column,Fence,Grave,Stairs,Tree,TreeWide,Rock,Lantern}).Concat(Enumerable.Range(0,5).Select(i=>Pack+"Grave/Stone/EA_Grave_Stone_Mini_01"+(char)('a'+i)+"_PRE.prefab")).ToArray();
            var paths=AssetDatabase.GetDependencies(prefabs,true).Where(File.Exists).Concat(new[]{"Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity","Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity"}).Distinct();return paths.ToDictionary(p=>p,Hash);
        }
        private static void CheckProtected(Dictionary<string,string> files){foreach(var pair in files)if(!File.Exists(pair.Key)||Hash(pair.Key)!=pair.Value)throw new InvalidOperationException("Protected source changed: "+pair.Key);}

        public static string ValidateAndCapture()
        {
            var previous=SceneManager.GetActiveScene();bool dirty=previous.isDirty;
            var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();foreach(var s in others)s.RemoveData();
            var preview=EditorSceneManager.OpenPreviewScene(ScenePath);var lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);var navInstance=new NavMeshDataInstance();
            try
            {
                SceneManager.SetActiveScene(lighting);var roots=preview.GetRootGameObjects();Root=roots.Single(g=>g.name=="Stage3_Graveyard").transform;
                Ground=Root.Find("01_Continuous_Terrain").GetComponentInChildren<MeshCollider>();Anchors=Root.Find("10_Layout_Anchors");var surface=Root.GetComponent<NavMeshSurface>();
                navInstance=NavMesh.AddNavMeshData(surface.navMeshData,surface.transform.position,surface.transform.rotation);
                if(!NavMesh.SamplePosition(Vector3.zero,out var center,1,NavMesh.AllAreas))throw new InvalidOperationException("Central navigation missing.");
                var probes=new List<object>();foreach(Transform anchor in Anchors)
                {
                    var path=new NavMeshPath();
                    if(!NavMesh.SamplePosition(anchor.position,out var hit,1.2f,NavMesh.AllAreas)||Mathf.Abs(hit.position.y-anchor.position.y)>.55f||!NavMesh.CalculatePath(hit.position,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)
                        throw new InvalidOperationException("Blocked path: "+anchor.name);
                    probes.Add(new{anchor.name,connected=true});
                }
                int flat=0;foreach(var clear in new[]{(Vector2.zero,8f),(new Vector2(0,-30),6f)})
                {
                    for(int x=-(int)clear.Item2;x<=clear.Item2;x++)for(int z=-(int)clear.Item2;z<=clear.Item2;z++)
                    {
                        var offset=new Vector2(x,z);if(offset.magnitude>clear.Item2)continue;
                        if(Mathf.Abs(GroundY(clear.Item1+offset))>.01f)throw new InvalidOperationException("Reserved clear area not flat.");flat++;
                    }
                }
                var nav=NavMesh.CalculateTriangulation();int disconnected=0;
                for(int i=0;i<nav.indices.Length;i+=3)
                {
                    var p=(nav.vertices[nav.indices[i]]+nav.vertices[nav.indices[i+1]]+nav.vertices[nav.indices[i+2]])/3;var path=new NavMeshPath();
                    if(!NavMesh.CalculatePath(p,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)disconnected++;
                }
                if(disconnected!=0)
                {
                    var islands=new List<object>();for(int i=0;i<nav.indices.Length;i+=3){var p=(nav.vertices[nav.indices[i]]+nav.vertices[nav.indices[i+1]]+nav.vertices[nav.indices[i+2]])/3;var path=new NavMeshPath();if(!NavMesh.CalculatePath(p,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)islands.Add(V(p));}
                    File.WriteAllText(Temp+"/disconnected.json",JsonConvert.SerializeObject(islands,Formatting.Indented));throw new InvalidOperationException("Disconnected navigation triangles: "+disconnected);
                }
                int outside=nav.vertices.Count(p=>Mathf.Abs(p.x)>46.1f||Mathf.Abs(p.z)>46.1f||Mathf.Abs(p.x)+Mathf.Abs(p.z)>80.1f);
                if(outside!=0)throw new InvalidOperationException("NavMesh extends outside playable bounds.");
                var solids=Root.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Collision_Solid").ToArray();
                foreach(var box in solids)
                {
                    var b=box.bounds;var p=b.center;p.y=b.min.y+Mathf.Min(.8f,b.size.y*.5f);
                    if(!box.Raycast(new Ray(p-Vector3.right*(b.extents.x+2),Vector3.right),out _,b.size.x+4))throw new InvalidOperationException("Obstacle collider failed.");
                }
                var missing=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Count(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0);
                var shaders=roots.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader).Distinct().ToArray();
                if(missing!=0||shaders.Any(ShaderUtil.ShaderHasError))throw new InvalidOperationException("Missing script or shader error.");
                if(Ground.sharedMesh!=Ground.GetComponent<MeshFilter>().sharedMesh)throw new InvalidOperationException("Ground render/collision mesh mismatch.");
                CheckProtected(JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(File.Exists(Temp+"/scenery-protected.json")?Temp+"/scenery-protected.json":File.Exists(Temp+"/facade-protected.json")?Temp+"/facade-protected.json":File.Exists(Temp+"/stairs-protected.json")?Temp+"/stairs-protected.json":Temp+"/protected.json")));
                File.WriteAllText(Reports+"/verification.json",JsonConvert.SerializeObject(new{savedSceneReloaded=true,terraces=4,ramps=8,statues=Root.Find("05_Statues").childCount,
                    ruinedWallsAndColumns=Root.Find("04_Ruined_Walls_and_Columns").childCount,graves=Root.Find("03_Grave_Plots").childCount,fenceSegments=Root.Find("06_Iron_Fences").childCount,
                    connectedProbes=probes.Count,probes,flatAreaSamples=flat,navMeshTriangles=nav.indices.Length/3,disconnectedNavMeshTriangles=disconnected,outsideNavMeshVertices=outside,
                    solidObstacles=solids.Length,terrainColliderMatchesMesh=true,missingScripts=missing,shaderErrors=0,originalMapsAndSourceAssetsUnchanged=true},Formatting.Indented));
                if(Root.Find("02_Stair_Skins").childCount==0)ValidateSteppedCollision();
                Capture(preview,roots);
                if(previous.isDirty!=dirty)throw new InvalidOperationException("Previous scene dirty state changed.");
                return "Saved Test_3_Stage verified: 4 terraces, 8 stairs, 6 statues, "+probes.Count+" connected probes.";
            }
            finally
            {
                navInstance.Remove();EditorSceneManager.ClosePreviewScene(preview);SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(lighting,true);
                foreach(var s in others)if(s!=null&&s.isActiveAndEnabled)s.AddData();
            }
        }
        private static void Capture(Scene scene,GameObject[] roots)
        {
            var sun=roots.SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);SetRenderSettings(sun);
            var camera=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>()).Single();camera.scene=scene;
            camera.useOcclusionCulling=false;
            var views=new[]{new View("overview",new Vector3(75,77,-79),new Vector3(0,1,4),true,62),new View("top",new Vector3(0,140,0),Vector3.zero,true,62),
                new View("entrance",new Vector3(0,2.3f,-33),new Vector3(0,4,34),false,62),new View("southwest-terrace",new Vector3(-10,4,-8),new Vector3(-28,4,-22),false,60),
                new View("great-angel",new Vector3(10,3,23),new Vector3(0,6,39),false,57),new View("grave-rows",new Vector3(-26,4,-9),new Vector3(-26,3,-25),false,60),
                new View("facade",new Vector3(-8,3.3f,-37),new Vector3(-25,1.25f,-28),false,58),
                new View("landscape",new Vector3(27,11,-43),new Vector3(0,5,35),false,62),new View("boundary-north",new Vector3(18,3.5f,30),new Vector3(0,8,60),false,64)};
            foreach(var view in views)
            {
                RenderSettings.fogStartDistance=view.Ortho?10000:35;RenderSettings.fogEndDistance=view.Ortho?10001:175;
                camera.orthographic=view.Ortho;camera.orthographicSize=view.Fov;camera.fieldOfView=view.Fov;camera.transform.position=view.Position;camera.transform.LookAt(view.Look);
                camera.ResetWorldToCameraMatrix();camera.ResetProjectionMatrix();camera.ResetCullingMatrix();
                var image=Frame(camera,1600,1000);File.WriteAllBytes(Reports+"/"+view.Name+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
            }
        }
        private sealed class View
        {
            public string Name;public Vector3 Position,Look;public bool Ortho;public float Fov;
            public View(string name,Vector3 position,Vector3 look,bool ortho,float fov){Name=name;Position=position;Look=look;Ortho=ortho;Fov=fov;}
        }
        public static string Polish()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);Root=scene.GetRootGameObjects().Single(g=>g.name=="Stage3_Graveyard").transform;Ground=Root.Find("01_Continuous_Terrain").GetComponentInChildren<MeshCollider>();
                var backdrop=Root.Find("07_Outer_Backdrop");foreach(var child in backdrop.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                for(int i=0;i<18;i++)
                {
                    float a=i*20*Mathf.Deg2Rad;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));float r=Mathf.Min(46/Mathf.Max(.001f,Mathf.Abs(d.x)),46/Mathf.Max(.001f,Mathf.Abs(d.y)),80/(Mathf.Abs(d.x)+Mathf.Abs(d.y)))+4;
                    var tree=Place(TreeWide,backdrop,"Cemetery_Tree_"+i,d*r,new Vector3(8+i%3,13+i%4,8+i%3),i*73,false);
                    foreach(var renderer in tree.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>DarkTreeMaterial()).ToArray();
                }
                foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{Output}))
                {
                    var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(material.name.IndexOf("Metal",StringComparison.OrdinalIgnoreCase)<0)continue;
                    if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",new Color(.13f,.17f,.22f));
                    if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",.4f);if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.25f);EditorUtility.SetDirty(material);
                }
                AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
            }
            finally{if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            return ValidateAndCapture();
        }

        // Dedicated revision of this map only. Preserve the loaded scene and all shared assets.
        public static string ConvertSlopesToStairs()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            var previous=SceneManager.GetActiveScene();bool previousDirty=previous.isDirty;var selection=Selection.objects;
            var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            // Preserve pending edits in the requested map while applying this revision in place.
            if(loaded&&scene.isDirty)
            {
                Directory.CreateDirectory(Temp+"/BeforeStairs");
                if(!EditorSceneManager.SaveScene(scene,Temp+"/BeforeStairs/Loaded_Unsaved.unity",true))throw new IOException("Could not back up pending target scene edits.");
            }
            var protectedFiles=Protected();
            if(!File.Exists(Temp+"/stairs-protected.json"))File.WriteAllText(Temp+"/stairs-protected.json",JsonConvert.SerializeObject(protectedFiles,Formatting.Indented));
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);Root=scene.GetRootGameObjects().Single(g=>g.name=="Stage3_Graveyard").transform;
                Ground=Root.Find("01_Continuous_Terrain").GetComponentInChildren<MeshCollider>();Anchors=Root.Find("10_Layout_Anchors");
                var groups=new[]{"03_Grave_Plots","04_Ruined_Walls_and_Columns","05_Statues","06_Iron_Fences","07_Outer_Backdrop","08_Cold_Lanterns"};
                var placements=groups.SelectMany(name=>Root.Find(name).Cast<Transform>()).Select(t=>
                {
                    var b=BoundsOf(t.gameObject);var at=new Vector2(b.center.x,b.center.z);return (t,at,oldY:GroundY(at));
                }).ToArray();
                string backup=Temp+"/BeforeStairs";Directory.CreateDirectory(backup);
                foreach(string path in new[]{ScenePath,AssetDatabase.GetAssetPath(Ground.sharedMesh),AssetDatabase.GetAssetPath(Root.GetComponent<NavMeshSurface>().navMeshData)})
                {
                    string copy=backup+"/"+Path.GetFileName(path);if(!File.Exists(copy))File.Copy(path,copy);
                }
                var revised=MakeSteppedGround();string steppedPath=Models+"/Graveyard_SteppedGround.asset";var target=AssetDatabase.LoadAssetAtPath<Mesh>(steppedPath);
                if(target==null){target=revised;AssetDatabase.CreateAsset(target,steppedPath);}
                else{target.Clear();target.indexFormat=IndexFormat.UInt32;target.vertices=revised.vertices;target.triangles=revised.triangles;target.RecalculateNormals();target.RecalculateBounds();Object.DestroyImmediate(revised);}
                EditorUtility.SetDirty(target);
                Ground.sharedMesh=null;Ground.sharedMesh=target;Ground.GetComponent<MeshFilter>().sharedMesh=target;
                var skins=Root.Find("02_Stair_Skins");foreach(var child in skins.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                foreach(var placement in placements)
                {
                    placement.t.position+=Vector3.up*(GroundY(placement.at)-placement.oldY);
                    var oldSolid=placement.t.Find("Collision_Solid");if(oldSolid!=null){Object.DestroyImmediate(oldSolid.gameObject);Solid(placement.t.gameObject);}
                }
                foreach(Transform anchor in Anchors){var p=anchor.position;anchor.position=new Vector3(p.x,GroundY(new Vector2(p.x,p.z)),p.z);}
                var exclusions=Root.Find("11_Navigation_Exclusions");var oldFill=exclusions.Find("Solid_Terrain_Interior");if(oldFill!=null)Object.DestroyImmediate(oldFill.gameObject);
                var fill=Group("Solid_Terrain_Interior",exclusions);
                void ExcludeInterior(string name,Vector2 center,Vector2 size,float top)
                {
                    if(top<.5f)return;float ceiling=top-.3f;var t=Group(name,fill);t.position=new Vector3(center.x,(ceiling-.5f)*.5f,center.y);
                    var volume=t.gameObject.AddComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=new Vector3(size.x,ceiling+.5f,size.y);volume.area=NavMesh.GetAreaFromName("Not Walkable");
                }
                foreach(var terrace in Terraces)
                {
                    ExcludeInterior(terrace.Name,terrace.Center,new Vector2(22,18),terrace.Height);
                    foreach(float angle in terrace.Ramps)
                    {
                        var d=Direction(angle);float edge=Mathf.Abs(d.x)>.5f?11:9;int count=Mathf.CeilToInt(terrace.Height/.2f);float depth=10f/count;
                        for(int i=0;i<count;i++)ExcludeInterior(terrace.Name+"_"+angle+"_"+i,terrace.Center+d*(edge+(i+.5f)*depth),Mathf.Abs(d.x)>.5f?new Vector2(depth,8):new Vector2(8,depth),terrace.Height*(count-i)/count);
                    }
                }
                var surface=Root.GetComponent<NavMeshSurface>();var navTarget=surface.navMeshData;surface.RemoveData();surface.navMeshData=null;
                surface.BuildNavMesh();var baked=surface.navMeshData;if(baked==null)throw new InvalidOperationException("Stair NavMesh bake failed.");
                surface.RemoveData();EditorUtility.CopySerialized(baked,navTarget);Object.DestroyImmediate(baked);surface.navMeshData=navTarget;surface.AddData();EditorUtility.SetDirty(navTarget);EditorUtility.SetDirty(surface);
                AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene))throw new IOException("Stair scene save failed.");CheckProtected(protectedFiles);
                File.WriteAllText(Reports+"/stair-application.json",JsonConvert.SerializeObject(new{stairs=8,treadCount=Terraces.Sum(t=>2*Mathf.CeilToInt(t.Height/.2f)),maximumRiser=.2f,stairWidth=8f,stairRun=10f,
                    actualSteppedCollider=true,smoothRampUnderStairs=false,verticalTerraceEdges=true,previousSceneDirtyBefore=previousDirty,previousSceneDirtyAfter=previous.isDirty,originalMapsAndSourceAssetsUnchanged=true},Formatting.Indented));
            }
            finally{SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return ValidateAndCapture();
        }

        private static Mesh MakeSteppedGround()
        {
            var baseMesh=MakeGround(false);var vertices=baseMesh.vertices.ToList();var triangles=baseMesh.triangles.ToList();Object.DestroyImmediate(baseMesh);
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal)
            {
                int k=vertices.Count;vertices.AddRange(new[]{a,b,c,d});
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)>0)triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                else triangles.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});
            }
            foreach(var terrace in Terraces)
            {
                Vector3 P(float x,float y,float z)=>new Vector3(terrace.Center.x+x,y,terrace.Center.y+z);
                float h=terrace.Height,low=-.15f;
                Quad(P(-11,h,-9),P(11,h,-9),P(11,h,9),P(-11,h,9),Vector3.up);
                Quad(P(-11,low,-9),P(11,low,-9),P(11,low,9),P(-11,low,9),Vector3.down);
                Quad(P(-11,low,-9),P(-11,h,-9),P(-11,h,9),P(-11,low,9),Vector3.left);
                Quad(P(11,low,-9),P(11,h,-9),P(11,h,9),P(11,low,9),Vector3.right);
                Quad(P(-11,low,-9),P(-11,h,-9),P(11,h,-9),P(11,low,-9),Vector3.back);
                Quad(P(-11,low,9),P(-11,h,9),P(11,h,9),P(11,low,9),Vector3.forward);
                foreach(float angle in terrace.Ramps)
                {
                    var outward=Direction(angle);var across=new Vector2(-outward.y,outward.x);float edge=Mathf.Abs(outward.x)>.5f?11:9;
                    var normal=new Vector3(outward.x,0,outward.y);var side=new Vector3(across.x,0,across.y);
                    Vector3 S(float along,float y,float width){var p=terrace.Center+outward*(edge+along)+across*width;return new Vector3(p.x,y,p.y);}
                    int count=Mathf.CeilToInt(h/.2f);float depth=10f/count;
                    Quad(S(0,low,-4),S(0,h,-4),S(0,h,4),S(0,low,4),-normal);
                    for(int i=0;i<count;i++)
                    {
                        float a=i*depth,b=(i+1)*depth,top=h*(count-i)/count,next=i==count-1?low:h*(count-i-1)/count;
                        Quad(S(a,top,-4),S(a,top,4),S(b,top,4),S(b,top,-4),Vector3.up);
                        Quad(S(b,next,-4),S(b,top,-4),S(b,top,4),S(b,next,4),normal);
                        Quad(S(a,low,-4),S(a,top,-4),S(b,top,-4),S(b,low,-4),-side);
                        Quad(S(a,low,4),S(a,top,4),S(b,top,4),S(b,low,4),side);
                        Quad(S(a,low,-4),S(a,low,4),S(b,low,4),S(b,low,-4),Vector3.down);
                    }
                }
            }
            var mesh=new Mesh{name="Graveyard_Ground",indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }

        private static void ValidateSteppedCollision()
        {
            int sampledTreads=0;var traversals=new List<object>();
            var test=SceneManager.GetActiveScene();var offset=new Vector3(10000,1000,10000);GameObject floor=null,actor=null;
            try
            {
                floor=new GameObject("Isolated_Map_Collider");SceneManager.MoveGameObjectToScene(floor,test);floor.transform.position=offset;floor.AddComponent<MeshCollider>().sharedMesh=Ground.sharedMesh;
                foreach(var original in Root.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&!c.isTrigger))
                {
                    var copy=Group("Obstacle_Probe",floor.transform);copy.position=original.transform.position+offset;copy.rotation=original.transform.rotation;copy.localScale=original.transform.lossyScale;
                    var box=copy.gameObject.AddComponent<BoxCollider>();box.center=original.center;box.size=original.size;
                }
                actor=new GameObject("Player_Controller_Probe");SceneManager.MoveGameObjectToScene(actor,test);
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Player/Player.prefab").GetComponent<CharacterController>();
                var controller=actor.AddComponent<CharacterController>();controller.height=source.height;controller.radius=source.radius;controller.center=source.center;
                controller.stepOffset=source.stepOffset;controller.slopeLimit=source.slopeLimit;controller.skinWidth=source.skinWidth;controller.minMoveDistance=source.minMoveDistance;
                foreach(var terrace in Terraces)foreach(float angle in terrace.Ramps)
                {
                    var d=Direction(angle);var side=new Vector2(-d.y,d.x);float edge=Mathf.Abs(d.x)>.5f?11:9;int count=Mathf.CeilToInt(terrace.Height/.2f);float depth=10f/count;
                    foreach(float lane in new[]{-2.5f,0,2.5f})
                    {
                        for(int i=0;i<count;i++)
                        {
                            var p=terrace.Center+d*(edge+(i+.5f)*depth)+side*lane;float expected=terrace.Height*(count-i)/count;
                            if(Mathf.Abs(GroundY(p)-expected)>.015f)throw new InvalidOperationException("Tread collision mismatch: "+terrace.Name+" / "+angle+" / "+i);
                            // Two points on a tread must remain level: a smooth ramp fails this check.
                            if(Mathf.Abs(GroundY(p+d*depth*.2f)-GroundY(p-d*depth*.2f))>.005f)throw new InvalidOperationException("Sloped tread found.");sampledTreads++;
                        }
                        foreach(bool ascending in new[]{true,false})
                        {
                            var low=terrace.Center+d*(edge+11.5f)+side*lane;var high=terrace.Center+d*(edge-2)+side*lane;
                            var from=ascending?low:high;var to=ascending?high:low;var motion=(to-from).normalized;
                            controller.enabled=false;actor.transform.position=offset+new Vector3(from.x,GroundY(from)+.08f,from.y);controller.enabled=true;Physics.SyncTransforms();
                            float vertical=0;bool arrived=false;
                            for(int frame=0;frame<420;frame++)
                            {
                                var current=new Vector2(actor.transform.position.x-offset.x,actor.transform.position.z-offset.z);float remaining=Vector2.Dot(to-current,motion);
                                arrived=remaining<=.04f;vertical=controller.isGrounded&&vertical<0?-2:vertical-26f/60;
                                var horizontal=arrived?Vector2.zero:motion*Mathf.Min(4f/60,remaining);
                                controller.Move(new Vector3(horizontal.x,vertical/60,horizontal.y));
                                if(arrived&&frame>30&&Mathf.Abs(actor.transform.position.y-offset.y-GroundY(to))<.15f)break;
                            }
                            float distance=Vector2.Distance(new Vector2(actor.transform.position.x-offset.x,actor.transform.position.z-offset.z),to),error=Mathf.Abs(actor.transform.position.y-offset.y-GroundY(to));
                            if(!arrived||distance>.2f||error>.2f)throw new InvalidOperationException("Controller blocked: "+terrace.Name+" / "+angle+" / "+lane+" / ascent="+ascending+" distance="+distance+" heightError="+error);
                            traversals.Add(new{terrace=terrace.Name,angle,lane,ascending,distance,heightError=error});
                        }
                    }
                }
                File.WriteAllText(Reports+"/stair-verification.json",JsonConvert.SerializeObject(new{actualFlatTreadSamples=sampledTreads,controllerTraversals=traversals.Count,
                    sourceController="Assets/03.Prefabs/Player/Player.prefab",controller.height,controller.radius,controller.stepOffset,controller.slopeLimit,
                    speed=4,gravity=26,noJump=true,spatiallyIsolatedTestGeometry=true,mapObstacleCollidersIncluded=true,traversals},Formatting.Indented));
            }
            finally{if(actor!=null)Object.DestroyImmediate(actor);if(floor!=null)Object.DestroyImmediate(floor);}
        }

        public static string Audit()
        {
            Directory.CreateDirectory(Temp);var records=new List<object>();
            var paths=Statues.Concat(new[]{Wall,Column,Fence,Grave,Stairs,Tree,Rock,Lantern}).ToArray();
            foreach(string path in paths)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path)??throw new IOException("Missing asset "+path);var b=BoundsOf(prefab);
                records.Add(new{path,size=V(b.size),materials=prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().Select(m=>new{m.name,shader=m.shader.name,error=ShaderUtil.ShaderHasError(m.shader)}).ToArray()});
            }
            File.WriteAllText(Temp+"/assets.json",JsonConvert.SerializeObject(records,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();var lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(lighting);
            var preview=EditorSceneManager.NewPreviewScene();var sheet=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
                var probe=new SphericalHarmonicsL2();probe.AddAmbientLight(Color.gray);RenderSettings.ambientProbe=probe;
                var cameraGo=new GameObject("AuditCamera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraGo,preview);var camera=cameraGo.GetComponent<Camera>();camera.scene=preview;
                camera.backgroundColor=new Color(.12f,.15f,.19f);camera.clearFlags=CameraClearFlags.SolidColor;camera.fieldOfView=38;camera.farClipPlane=1000;
                var sunGo=new GameObject("AuditSun",typeof(Light));SceneManager.MoveGameObjectToScene(sunGo,preview);var sun=sunGo.GetComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.transform.rotation=Quaternion.Euler(40,-35,0);RenderSettings.sun=sun;
                for(int i=0;i<12;i++)
                {
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]),preview);var b=BoundsOf(instance);
                    camera.transform.position=b.center+new Vector3(.6f,.3f,-1).normalized*b.extents.magnitude*3.6f;camera.transform.LookAt(b.center);
                    var frame=Frame(camera,320,240);sheet.SetPixels(i%4*320,(2-i/4)*240,320,240,frame.GetPixels());Object.DestroyImmediate(frame);Object.DestroyImmediate(instance);
                }
                sheet.Apply();File.WriteAllBytes(Temp+"/assets.png",sheet.EncodeToPNG());
            }
            finally{Object.DestroyImmediate(sheet);EditorSceneManager.ClosePreviewScene(preview);SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(lighting,true);}
            return "Audited "+paths.Length+" graveyard assets.";
        }

        private static readonly string[] FacadeSources={Pack+"Arch/Wall_01/EA_Arch_Wall_01_Seam_01a_PRE.prefab",Pack+"Arch/Wall_02/EA_Arch_Wall_02_Seam_01a_PRE.prefab",
            Pack+"Arch/Wall_03/EA_Arch_Wall_03_Seam_01a_PRE.prefab",Pack+"Arch/Wall_03/EA_Arch_Wall_03_Seam_02c_PRE.prefab",Pack+"Arch/Wall_03/EA_Arch_Wall_03_Column_01a_PRE.prefab",
            Pack+"Arch/Wall_03/EA_Arch_Wall_03_Gate_01a_PRE.prefab",Pack+"Closer/Door/EA_Closer_Door_Tomb_01a_PRE.prefab",Pack+"Stairs/Clean/EA_Stairs_Clean_Wall_Sup_01a_PRE.prefab"};

        private static readonly string[] SceneryRocks=Enumerable.Range(0,5).Select(i=>Pack+"Environment/Rock/EA_Environment_Rock_01"+(char)('a'+i)+"_PRE.prefab").Concat(new[]{Pack+"Environment/Rock/EA_Environment_Rock_02a_PRE.prefab",Pack+"Environment/Rock/EA_Environment_Rock_02b_PRE.prefab"}).ToArray();
        public static string AuditScenery()
        {
            var records=new List<object>();
            foreach(string path in SceneryRocks)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path)??throw new IOException(path);int open=0;
                foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh=filter.sharedMesh;var edges=new Dictionary<string,int>();var vertices=mesh.vertices;var indices=mesh.triangles;
                    string Key(int i){var v=vertices[i];return Mathf.RoundToInt(v.x*1000)+","+Mathf.RoundToInt(v.y*1000)+","+Mathf.RoundToInt(v.z*1000);}
                    for(int i=0;i<indices.Length;i+=3)for(int j=0;j<3;j++){string a=Key(indices[i+j]),b=Key(indices[i+(j+1)%3]);if(a==b)continue;string k=string.CompareOrdinal(a,b)<0?a+"|"+b:b+"|"+a;edges[k]=edges.TryGetValue(k,out int count)?count+1:1;}
                    open+=edges.Count(e=>e.Value==1);
                }
                records.Add(new{path,openEdges=open,size=V(BoundsOf(prefab).size)});
            }
            File.WriteAllText(Temp+"/scenery-rocks.json",JsonConvert.SerializeObject(records,Formatting.Indented));return JsonConvert.SerializeObject(records);
        }

        public static string EnhanceScenery()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            var protectedFiles=Protected();var sources=FacadeSources.Concat(SceneryRocks.Take(5)).Concat(new[]{TreeWide});
            foreach(string path in AssetDatabase.GetDependencies(sources.ToArray(),true).Where(File.Exists))protectedFiles[path]=Hash(path);
            File.WriteAllText(Temp+"/scenery-protected.json",JsonConvert.SerializeObject(protectedFiles,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();var selection=Selection.objects;var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            Directory.CreateDirectory(Temp+"/BeforeScenery");
            if(loaded&&scene.isDirty&&!EditorSceneManager.SaveScene(scene,Temp+"/BeforeScenery/Loaded_Unsaved.unity",true))throw new IOException("Could not back up pending map edits.");
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);Root=scene.GetRootGameObjects().Single(g=>g.name=="Stage3_Graveyard").transform;Ground=Root.Find("01_Continuous_Terrain").GetComponentInChildren<MeshCollider>();
                if(!File.Exists(Temp+"/BeforeScenery/Test_3_Stage.unity"))File.Copy(ScenePath,Temp+"/BeforeScenery/Test_3_Stage.unity");
                Folder(Output+"/Scenery");var old=Root.Find("14_Boundary_Landscape");if(old!=null)Object.DestroyImmediate(old.gameObject);
                var scenery=Group("14_Boundary_Landscape",Root);Ignore(scenery);var near=Group("01_Ruined_Perimeter",scenery);var far=Group("02_Distant_Silhouettes",scenery);
                var stone=SceneryMaterial("Cold_Rock",new Color(.23f,.28f,.35f));var dark=SceneryMaterial("Far_Rock",new Color(.17f,.22f,.29f));
                void Prop(string source,Transform parent,string name,Vector2 point,float baseY,Vector3 size,float yaw,Material palette=null)
                {
                    FacadeInstance(source,parent,name,new Vector3(point.x,baseY,point.y),size,yaw);
                    if(palette!=null)foreach(var renderer in parent.GetChild(parent.childCount-1).GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>palette).ToArray();
                }
                int walls=0,nearRocks=0,farRocks=0,trees=0,columns=0,gates=0;
                for(int i=0;i<32;i++)
                {
                    float angle=i*360f/32+5;var d=Direction(angle);var p=OctagonPoint(d,49.5f,86.5f);float y=GroundY(p)-.35f;
                    Prop(Wall,near,"Boundary_Ruin_"+(++walls),p,y,new Vector3(6.4f,3.5f+(i%4)*.65f,1.15f),90-angle);
                    if(i%2==0)Prop(FacadeSources[4],near,"Boundary_Pillar_"+(++columns),p+new Vector2(-d.y,d.x)*3,y-.1f,new Vector3(1.5f,5.4f+(i%3)*.7f,1.5f),90-angle);
                }
                for(int i=0;i<38;i++)
                {
                    float angle=i*360f/38+8;var d=Direction(angle);var p=OctagonPoint(d,50.7f,89);float y=GroundY(p)-.6f;
                    Prop(SceneryRocks[i%5],near,"Closed_Boundary_Rock_"+(++nearRocks),p,y,new Vector3(3.5f+i%4,2.2f+i%3,2.8f+i%3),i*137,stone);
                }
                for(int i=0;i<30;i++)
                {
                    float angle=i*12+3;var p=OctagonPoint(Direction(angle),62+(i%3)*3,107+(i%3)*5);
                    Prop(TreeWide,far,"Distant_Dead_Tree_"+(++trees),p,2,new Vector3(9+i%4,17+i%5,9+i%4),i*71,DarkTreeMaterial());
                }
                for(int i=0;i<18;i++)
                {
                    float angle=i*20+9;var p=OctagonPoint(Direction(angle),77+(i%3)*4,133+(i%3)*6);
                    Prop(SceneryRocks[i%5],far,"Closed_Distant_Rock_"+(++farRocks),p,-1,new Vector3(18+i%4*3,13+i%5*2,16+i%4*2),i*61,dark);
                }
                foreach(float angle in new[]{0f,90,180,270})
                {
                    var d=Direction(angle);var p=OctagonPoint(d,59,103);var side=new Vector2(-d.y,d.x);
                    Prop(FacadeSources[5],far,"Lost_Cemetery_Gate_"+(++gates),p,2,new Vector3(10,11,2.5f),90-angle);
                    foreach(float sign in new[]{-1f,1f})Prop(FacadeSources[4],far,"Distant_Obelisk_"+(++columns),p+side*8,1.5f,new Vector3(2.7f,14+(gates%2)*3,2.7f),90-angle);
                }
                var landscape=MakeDistantGround();string landscapePath=Models+"/Graveyard_Backdrop_Ring.asset";var landscapeAsset=AssetDatabase.LoadAssetAtPath<Mesh>(landscapePath);
                if(landscapeAsset==null){landscapeAsset=landscape;AssetDatabase.CreateAsset(landscapeAsset,landscapePath);}
                else{landscapeAsset.Clear();landscapeAsset.vertices=landscape.vertices;landscapeAsset.triangles=landscape.triangles;landscapeAsset.RecalculateNormals();landscapeAsset.RecalculateBounds();Object.DestroyImmediate(landscape);EditorUtility.SetDirty(landscapeAsset);}
                var ring=Group("Closed_Visual_Backdrop_Ground",scenery);ring.gameObject.AddComponent<MeshFilter>().sharedMesh=landscapeAsset;ring.gameObject.AddComponent<MeshRenderer>().sharedMaterial=stone;

                var lamps=Root.Find("08_Cold_Lanterns").Cast<Transform>().ToArray();string baselinePath=Temp+"/scenery-lamp-baseline.json";
                var baseline=File.Exists(baselinePath)?JsonConvert.DeserializeObject<Dictionary<string,float>>(File.ReadAllText(baselinePath)):lamps.ToDictionary(t=>t.name,t=>BoundsOf(t.gameObject).size.y);
                if(!File.Exists(baselinePath))File.WriteAllText(baselinePath,JsonConvert.SerializeObject(baseline,Formatting.Indented));
                var glass=SceneryMaterial("Moonlit_Lamp_Glass",new Color(.45f,.72f,.85f));glass.EnableKeyword("_EMISSION");glass.SetColor("_EmissionColor",new Color(1.2f,2.2f,2.8f));EditorUtility.SetDirty(glass);
                var lampRecords=new List<object>();
                foreach(var lamp in lamps)
                {
                    var before=BoundsOf(lamp.gameObject);float desired=baseline[lamp.name]*3;lamp.localScale*=desired/before.size.y;var after=BoundsOf(lamp.gameObject);
                    lamp.position+=new Vector3(before.center.x-after.center.x,before.min.y-after.min.y,before.center.z-after.center.z);
                    var emitter=lamp.Find("Blue_White_Glass");if(emitter==null)throw new InvalidOperationException("Lamp emitter missing: "+lamp.name);
                    foreach(var renderer in emitter.GetComponentsInChildren<Renderer>().ToArray())Object.DestroyImmediate(renderer.gameObject);
                    var lampModel=lamp.GetComponentsInChildren<MeshFilter>().First(f=>f.name.EndsWith("_LOD0",StringComparison.Ordinal));
                    string glassPath=Models+"/Lantern_Emissive_Glass.asset";var glassMesh=AssetDatabase.LoadAssetAtPath<Mesh>(glassPath);
                    if(glassMesh==null){glassMesh=MakeLampGlassMesh(lampModel);AssetDatabase.CreateAsset(glassMesh,glassPath);}
                    var oldGlass=lampModel.transform.Find("Actual_Glass_Glow");if(oldGlass!=null)Object.DestroyImmediate(oldGlass.gameObject);
                    var glassGo=Group("Actual_Glass_Glow",lampModel.transform);glassGo.gameObject.AddComponent<MeshFilter>().sharedMesh=glassMesh;var glassRenderer=glassGo.gameObject.AddComponent<MeshRenderer>();glassRenderer.sharedMaterial=glass;glassRenderer.shadowCastingMode=ShadowCastingMode.Off;
                    foreach(var light in emitter.GetComponentsInChildren<Light>()){light.color=new Color(.55f,.78f,1);light.intensity=3.2f;light.range=13;light.shadows=LightShadows.None;}
                    float actual=BoundsOf(lamp.gameObject).size.y;if(Mathf.Abs(actual-desired)>.02f)throw new InvalidOperationException("Lamp resize mismatch.");
                    lampRecords.Add(new{lamp.name,originalHeight=baseline[lamp.name],height=actual,scaleFactor=3});
                }
                var atmosphere=scene.GetRootGameObjects().Single(g=>g.name=="Stage3_Moonlight");var sun=atmosphere.GetComponentsInChildren<Light>().Single(l=>l.name=="Pale_Moonlight");
                sun.intensity=1.35f;var fill=atmosphere.GetComponentsInChildren<Light>().Single(l=>l.name=="Soft_Fill");fill.intensity=.32f;SetRenderSettings(sun);
                var profile=atmosphere.GetComponent<Volume>().sharedProfile;
                if(profile.TryGet<Bloom>(out var bloom)){bloom.intensity.Override(.38f);bloom.threshold.Override(1.05f);bloom.scatter.Override(.58f);EditorUtility.SetDirty(bloom);}
                foreach(var camera in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>())){camera.backgroundColor=RenderSettings.fogColor;camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;}
                EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scenery save failed.");CheckProtected(protectedFiles);
                File.WriteAllText(Reports+"/scenery-application.json",JsonConvert.SerializeObject(new{boundaryRuins=walls,boundaryColumns=16,distantObelisks=8,boundaryRocks=nearRocks,distantRocks=farRocks,additionalDeadTrees=trees,distantGates=gates,
                    closedRockVariants=5,unsealedRockVariantsExcluded=2,lamps=lampRecords,fogEnabled=true,fogStart=35,fogEnd=175,glowBloom=.38f,sceneryOutsidePlayableBounds=true,originalMapsAndSourceAssetsUnchanged=true},Formatting.Indented));
            }
            finally{SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return ValidateAndCapture();
        }
        private static Vector2 OctagonPoint(Vector2 direction,float square,float diagonal)
        {
            return direction*Mathf.Min(square/Mathf.Max(.0001f,Mathf.Abs(direction.x)),square/Mathf.Max(.0001f,Mathf.Abs(direction.y)),diagonal/(Mathf.Abs(direction.x)+Mathf.Abs(direction.y)));
        }
        private static Material SceneryMaterial(string name,Color color)
        {
            string path=Output+"/Scenery/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.12f);material.enableInstancing=true;AssetDatabase.CreateAsset(material,path);return material;
        }
        private static Mesh MakeDistantGround()
        {
            const int n=96,rings=5;var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int r=0;r<rings;r++)for(int i=0;i<n;i++)
            {
                float t=r/(float)(rings-1);var d=Direction(i*360f/n);var p=OctagonPoint(d,Mathf.Lerp(50,104,t),Mathf.Lerp(88,180,t));
                float y=r==0?GroundY(p)-.2f:Mathf.Lerp(4,7,t)+Mathf.PerlinNoise(p.x*.05f+4,p.y*.05f+7)*6;vertices.Add(new Vector3(p.x,y,p.y));
            }
            for(int r=0;r<rings-1;r++)for(int i=0;i<n;i++){int a=r*n+i,b=r*n+(i+1)%n;triangles.AddRange(new[]{a,a+n,b,b,a+n,b+n});}
            int innerBottom=vertices.Count;for(int i=0;i<n;i++){var p=vertices[i];vertices.Add(new Vector3(p.x,-16,p.z));}
            int outerBottom=vertices.Count;for(int i=0;i<n;i++){var p=vertices[(rings-1)*n+i];vertices.Add(new Vector3(p.x,-16,p.z));}
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n,a=(rings-1)*n+i,b=(rings-1)*n+j;
                triangles.AddRange(new[]{i,j,innerBottom+i,j,innerBottom+j,innerBottom+i,a,outerBottom+i,b,b,outerBottom+i,outerBottom+j,innerBottom+i,innerBottom+j,outerBottom+i,innerBottom+j,outerBottom+j,outerBottom+i});
            }
            for(int i=0;i<triangles.Count;i+=3){int swap=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=swap;}
            var mesh=new Mesh{name="Graveyard_Backdrop_Ring"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }

        private static Mesh MakeLampGlassMesh(MeshFilter filter)
        {
            var texture=filter.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap") as Texture2D;if(texture==null)throw new InvalidOperationException("Lamp atlas missing.");
            var target=RenderTexture.GetTemporary(texture.width,texture.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var previous=RenderTexture.active;
            var readable=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false,true);
            try
            {
                Graphics.Blit(texture,target);RenderTexture.active=target;readable.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);readable.Apply();
                var source=filter.sharedMesh;var vertices=source.vertices;var uv=source.uv;var normals=source.normals;var indices=source.triangles;var selected=new List<int>();var samples=new List<object>();
                for(int i=0;i<indices.Length;i+=3)
                {
                    int a=indices[i],b=indices[i+1],c=indices[i+2];var center=(vertices[a]+vertices[b]+vertices[c])/3;if(center.y<source.bounds.min.y+source.bounds.size.y*.65f)continue;
                    var at=(uv[a]+uv[b]+uv[c])/3;var color=readable.GetPixelBilinear(at.x,at.y);float high=Mathf.Max(color.r,color.g,color.b),low=Mathf.Min(color.r,color.g,color.b);
                    samples.Add(new{height=center.y,low,high,spread=high-low,uvX=at.x,uvY=at.y});
                    if(low>.3f&&high>.5f&&high-low<.3f)selected.AddRange(new[]{a,b,c});
                }
                if(selected.Count==0){File.WriteAllText(Temp+"/lamp-glass-samples.json",JsonConvert.SerializeObject(samples,Formatting.Indented));File.WriteAllBytes(Temp+"/lamp-atlas.png",readable.EncodeToPNG());throw new InvalidOperationException("No lantern glass faces selected.");}
                for(int i=0;i<vertices.Length;i++)vertices[i]+=normals[i]*.007f;
                var mesh=new Mesh{name="Lantern_Emissive_Glass"};mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=selected.ToArray();mesh.RecalculateBounds();return mesh;
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(readable);}
        }

        public static string DressVerticalWalls()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            var protectedFiles=Protected();foreach(string path in AssetDatabase.GetDependencies(FacadeSources,true).Where(File.Exists))protectedFiles[path]=Hash(path);
            File.WriteAllText(Temp+"/facade-protected.json",JsonConvert.SerializeObject(protectedFiles,Formatting.Indented));
            var previous=SceneManager.GetActiveScene();var selection=Selection.objects;var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            Directory.CreateDirectory(Temp+"/BeforeFacade");
            if(loaded&&scene.isDirty&&!EditorSceneManager.SaveScene(scene,Temp+"/BeforeFacade/Loaded_Unsaved.unity",true))throw new IOException("Could not back up pending map edits.");
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);Root=scene.GetRootGameObjects().Single(g=>g.name=="Stage3_Graveyard").transform;Ground=Root.Find("01_Continuous_Terrain").GetComponentInChildren<MeshCollider>();
                if(!File.Exists(Temp+"/BeforeFacade/Test_3_Stage.unity"))File.Copy(ScenePath,Temp+"/BeforeFacade/Test_3_Stage.unity");
                Folder(Output+"/Facade");Copies.Clear();
                foreach(string name in new[]{"12_Mausoleum_Facades","13_Facade_Collision"}){var old=Root.Find(name);if(old!=null)Object.DestroyImmediate(old.gameObject);}
                var facades=Group("12_Mausoleum_Facades",Root);Ignore(facades);var collisions=Group("13_Facade_Collision",Root);
                var trim=FacadeMaterial("Basalt_Trim",new Color(.25f,.3f,.37f));var recess=FacadeMaterial("Crypt_Shadow",new Color(.035f,.05f,.07f));
                int panels=0,piers=0,gates=0,segments=0,stairPanels=0;var records=new List<object>();
                foreach(var terrace in Terraces)
                {
                    var building=Group(terrace.Name+"_Crypt_Base",facades);
                    foreach(float angle in new[]{0f,90,180,270})
                    {
                        var outward=Direction(angle);var across=new Vector2(-outward.y,outward.x);bool xFace=Mathf.Abs(outward.x)>.5f;float edge=xFace?11:9,half=xFace?9:11;
                        bool stair=terrace.Ramps.Any(r=>Mathf.Abs(Mathf.DeltaAngle(r,angle))<1);var spans=stair?new[]{(-half,-4.6f),(4.6f,half)}:new[]{(-half,half)};
                        float yaw=90-angle;
                        Vector3 At(float along,float height,float projection){var p=terrace.Center+outward*(edge+projection)+across*along;return new Vector3(p.x,height,p.y);}
                        foreach(var span in spans)
                        {
                            var segment=Group("Facade_"+angle+"_"+(++segments),building);float length=span.Item2-span.Item1,center=(span.Item1+span.Item2)*.5f;
                            int count=Mathf.CeilToInt(length/3.5f);float width=length/count;
                            for(int i=0;i<count;i++)
                            {
                                float along=span.Item1+(i+.5f)*width;
                                FacadeInstance(FacadeSources[0],segment,"Masonry_Panel_"+(++panels),At(along,0,.12f),new Vector3(width+.04f,terrace.Height+.12f,.48f),yaw);
                            }
                            FacadeBlock(segment,"Foundation_Course",At(center,.13f,.15f),new Vector3(length,.26f,.78f),yaw,trim);
                            FacadeBlock(segment,"Projecting_Cornice",At(center,terrace.Height+.03f,.12f),new Vector3(length+.1f,.18f,.83f),yaw,trim);
                            int divisions=Mathf.CeilToInt(length/5.5f);
                            for(int i=0;i<=divisions;i++)
                            {
                                float along=Mathf.Lerp(span.Item1+.32f,span.Item2-.32f,(float)i/divisions);
                                FacadeInstance(FacadeSources[4],segment,"Pilaster_"+(++piers),At(along,-.025f,.28f),new Vector3(.85f,terrace.Height+.25f,.8f),yaw);
                            }
                            if(!stair)
                            {
                                foreach(float along in new[]{-half*.47f,half*.47f})
                                {
                                    float doorHeight=terrace.Height-.2f;
                                    FacadeBlock(segment,"Sealed_Crypt_Shadow",At(along,doorHeight*.5f+.06f,.43f),new Vector3(2.3f,doorHeight,.08f),yaw,recess);
                                    FacadeInstance(FacadeSources[5],segment,"Sealed_Crypt_Gate_"+(++gates),At(along,0,.48f),new Vector3(2.7f,terrace.Height+.08f,.6f),yaw);
                                }
                            }
                            // One shallow solid per wall span covers every decorative projection.
                            var block=Group("Collision_Solid",collisions);block.position=At(center,terrace.Height*.5f,.35f);block.rotation=Quaternion.Euler(0,yaw,0);
                            var box=block.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(length,terrace.Height+.6f,1.05f);
                            var volume=block.gameObject.AddComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=box.size+new Vector3(.25f,.4f,.25f);volume.area=NavMesh.GetAreaFromName("Not Walkable");
                            var modifier=block.gameObject.AddComponent<NavMeshModifier>();modifier.overrideArea=true;modifier.area=NavMesh.GetAreaFromName("Not Walkable");
                            records.Add(new{terrace=terrace.Name,angle,spanStart=span.Item1,spanEnd=span.Item2,stairOpening=stair});
                        }
                    }
                    foreach(float angle in terrace.Ramps)
                    {
                        var outward=Direction(angle);var across=new Vector2(-outward.y,outward.x);float edge=Mathf.Abs(outward.x)>.5f?11:9;int count=Mathf.CeilToInt(terrace.Height/.2f);float depth=10f/count;
                        foreach(float side in new[]{-1f,1f})for(int i=0;i<count;i+=2)
                        {
                            int covered=Math.Min(2,count-i);float length=covered*depth,top=terrace.Height*(count-i)/count;var normal=across*side;
                            var p=terrace.Center+outward*(edge+(i+covered*.5f)*depth)+normal*4.15f;float yaw=Mathf.Atan2(normal.x,normal.y)*Mathf.Rad2Deg;
                            var parent=Group("Stair_Side_"+(++stairPanels),building);
                            FacadeInstance(FacadeSources[7],parent,"Dressed_Stone_Side",new Vector3(p.x,0,p.y),new Vector3(length+.025f,top+.025f,.34f),yaw);
                            FacadeBlock(parent,"Stepped_Coping",new Vector3(p.x,top+.035f,p.y),new Vector3(length+.04f,.08f,.5f),yaw,trim);
                            var block=Group("Collision_Solid",collisions);block.position=new Vector3(p.x,top*.5f,p.y);block.rotation=Quaternion.Euler(0,yaw,0);
                            var box=block.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(length,top+.12f,.5f);
                            var modifier=block.gameObject.AddComponent<NavMeshModifier>();modifier.overrideArea=true;modifier.area=NavMesh.GetAreaFromName("Not Walkable");
                            var volume=block.gameObject.AddComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=box.size+new Vector3(.1f,.3f,.1f);volume.area=modifier.area;
                        }
                    }
                }
                var surface=Root.GetComponent<NavMeshSurface>();var navTarget=surface.navMeshData;surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();var baked=surface.navMeshData;
                if(baked==null)throw new InvalidOperationException("Facade NavMesh bake failed.");surface.RemoveData();EditorUtility.CopySerialized(baked,navTarget);Object.DestroyImmediate(baked);surface.navMeshData=navTarget;surface.AddData();EditorUtility.SetDirty(navTarget);EditorUtility.SetDirty(surface);
                AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene))throw new IOException("Facade save failed.");CheckProtected(protectedFiles);
                File.WriteAllText(Reports+"/facade-application.json",JsonConvert.SerializeObject(new{buildings=4,wallSegments=segments,masonryPanels=panels,pilasters=piers,sealedCryptGates=gates,stairSidePanels=stairPanels,
                    stairOpenings=8,stairOpeningWidth=9.2f,originalMapsAndSourceAssetsUnchanged=true,records},Formatting.Indented));
            }
            finally{SceneManager.SetActiveScene(previous);if(!loaded)EditorSceneManager.CloseScene(scene,true);Selection.objects=selection;}
            return ValidateAndCapture();
        }

        private static Material FacadeMaterial(string name,Color color)
        {
            string path=Output+"/Facade/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.15f);material.enableInstancing=true;AssetDatabase.CreateAsset(material,path);return material;
        }
        private static void FacadeBlock(Transform parent,string name,Vector3 center,Vector3 size,float yaw,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.position=center;go.transform.rotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=size;
            Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;
        }
        private static void FacadeInstance(string source,Transform parent,string name,Vector3 baseCenter,Vector3 size,float yaw)
        {
            var wrapper=Group(name,parent);var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source),parent.gameObject.scene);instance.transform.SetParent(wrapper,false);
            foreach(var collider in instance.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
            var bounds=BoundsOf(instance);instance.transform.localScale=Vector3.Scale(instance.transform.localScale,new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z));wrapper.rotation=Quaternion.Euler(0,yaw,0);
            bounds=BoundsOf(wrapper.gameObject);wrapper.position+=new Vector3(baseCenter.x-bounds.center.x,baseCenter.y-bounds.min.y,baseCenter.z-bounds.center.z);
            foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterials=renderer.sharedMaterials.Select(material=>
            {
                if(material==null)return null;string path=Output+"/Facade/"+material.name.Replace('/','_')+"_Crypt.mat";var copy=AssetDatabase.LoadAssetAtPath<Material>(path);if(copy!=null)return copy;
                copy=new Material(material){name=material.name+"_Crypt"};if(copy.HasProperty("_BaseColor"))copy.SetColor("_BaseColor",new Color(.5f,.58f,.67f));copy.enableInstancing=true;AssetDatabase.CreateAsset(copy,path);return copy;
            }).ToArray();
        }

        public static string AuditFacade()
        {
            var previous=SceneManager.GetActiveScene();var lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(lighting);
            var preview=EditorSceneManager.NewPreviewScene();var sheet=new Texture2D(1280,640,TextureFormat.RGB24,false);var records=new List<object>();
            try
            {
                RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;var probe=new SphericalHarmonicsL2();probe.AddAmbientLight(Color.gray);RenderSettings.ambientProbe=probe;
                var cameraGo=new GameObject("AuditCamera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraGo,preview);var camera=cameraGo.GetComponent<Camera>();camera.scene=preview;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.13f,.16f,.19f);camera.fieldOfView=38;camera.farClipPlane=500;
                var sunGo=new GameObject("AuditSun",typeof(Light));SceneManager.MoveGameObjectToScene(sunGo,preview);var sun=sunGo.GetComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.transform.rotation=Quaternion.Euler(45,-30,0);RenderSettings.sun=sun;
                for(int i=0;i<FacadeSources.Length;i++)
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(FacadeSources[i])??throw new IOException(FacadeSources[i]);var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,preview);var b=BoundsOf(instance);
                    camera.transform.position=b.center+new Vector3(.5f,.2f,1).normalized*b.extents.magnitude*3.5f;camera.transform.LookAt(b.center);var frame=Frame(camera,320,320);sheet.SetPixels(i%4*320,(1-i/4)*320,320,320,frame.GetPixels());
                    records.Add(new{path=FacadeSources[i],size=V(b.size)});Object.DestroyImmediate(frame);Object.DestroyImmediate(instance);
                }
                sheet.Apply();File.WriteAllBytes(Temp+"/facade-assets.png",sheet.EncodeToPNG());File.WriteAllText(Temp+"/facade-assets.json",JsonConvert.SerializeObject(records,Formatting.Indented));
            }
            finally{Object.DestroyImmediate(sheet);EditorSceneManager.ClosePreviewScene(preview);SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(lighting,true);}
            return "Audited 8 facade sources.";
        }
        private static Bounds BoundsOf(GameObject go)
        {
            var rs=go.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)).ToArray();if(rs.Length==0)throw new InvalidOperationException("No geometry "+go.name);
            var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
        }
        private static object V(Vector3 v)=>new{x=v.x,y=v.y,z=v.z};
        private static Texture2D Frame(Camera camera,int width,int height)
        {
            var hdr=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);var ldr=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var previous=RenderTexture.active;var target=camera.targetTexture;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=hdr;camera.Render();bool srgb=GL.sRGBWrite;
                try{GL.sRGBWrite=true;Graphics.Blit(hdr,ldr);}finally{GL.sRGBWrite=srgb;}
                RenderTexture.active=ldr;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();return image;
            }
            finally{camera.targetTexture=target;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(hdr);RenderTexture.ReleaseTemporary(ldr);}
        }
    }
}
