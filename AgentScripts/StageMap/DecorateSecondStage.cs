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
    public static class DecorateSecondStage
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_2_Stage.unity";
        private const string CScene = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Art = "Assets/06.Materials/StageMap/Stage2Village";
        private const string Models = "Assets/05.Models/StageMap/Stage2Village";
        private const string Prefabs = "Assets/03.Prefabs/Stage/Stage2Village";
        private const string Data = "Assets/11.DataTables/StageMap/Stage2Village";
        private const string Reports = "Docs/StageMap/Builds/Stage2Village";
        private const string Temp = "Temp/Stage2Art";
        private const string Architecture = "Assets/EmaceArt/SwampArch_2025/Prefabs/";
        private const string Nature = "Assets/EmaceArt/Swamp_Nature/Prefabs/";
        private const string Lantern = "Assets/EmaceArt/Necropoly/Prefabs/Exterior/Lantern/EA_Exterior_Lantern_Solid_01a_PRE.prefab";
        private static readonly string[] HouseSources = { Architecture + "Bld_Hut/EA_BLD_House_01a_PRE.prefab", Architecture + "Bld_Hut/EA_BLD_House_02a_PRE.prefab", Architecture + "Bld_Hut/EA_BLD_House_03a_PRE.prefab" };
        private static readonly string[] TreeSources = { Nature + "Trees/EA_Swamp_tree5_Moss_01a_PRE.prefab", Nature + "Trees/EA_Swamp_tree10_Moss_01a_PRE.prefab", Nature + "Trees/EA_Swamp_tree8a_PRE.prefab" };
        private static readonly string[] GrassSources = { Nature + "Grass/EA_Swamp_Grass_03a_PRE.prefab", Nature + "Grass/EA_Swamp_Grass_03c_PRE.prefab", Nature + "Grass/EA_Swamp_Grass_Dead_03b_PRE.prefab" };
        private static readonly string[] LeafSources = { Nature + "Bushes/EA_Swamp_Leaf_01a_PRE.prefab", Nature + "Bushes/EA_Swamp_Leaf_01c_PRE.prefab" };
        private static readonly string[] RootSources = { Nature + "Roots/EA_Swamp_Root_Mud_01a_PRE.prefab", Nature + "Roots/EA_Swamp_Root_Moss_01a_PRE.prefab" };
        private static readonly string[] TowerSources = { Architecture + "Bld_Tower/EA_WatchTower_Merge_01a_PRE.prefab", Architecture + "Bld_Tower/EA_WatchTower_Ruin_01a_PRE.prefab" };
        private static readonly string[] BridgeSources = { Architecture + "Bridge/EA_Bld_Wood_MarshBridge_01a_PRE.prefab", Architecture + "Bridge/EA_Bld_Wood_MarshBridge_01b_PRE.prefab" };
        private static readonly Dictionary<string, Material> Copies = new Dictionary<string, Material>();
        private static readonly List<GameObject> Buildings = new List<GameObject>();
        private static readonly List<object> Placements = new List<object>();
        private static readonly Vector2[] WestWater = { new Vector2(-18, -13), new Vector2(-18, 6), new Vector2(-14, 23), new Vector2(-20, 42) };
        private static readonly Vector2[] EastWater = { new Vector2(18, -39), new Vector2(18, -12), new Vector2(17, 5), new Vector2(23, 26), new Vector2(18, 42) };
        private static MeshCollider Ground;
        private static Transform Map;
        private static Transform Anchors;

        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            if (Directory.Exists(Art) || Directory.Exists(Models) || Directory.Exists(Prefabs) || Directory.Exists(Data))
                throw new IOException("Village output already exists. Inspect it rather than replacing it.");
            Directory.CreateDirectory(Temp); Directory.CreateDirectory(Reports);
            if(!File.Exists(Temp+"/before-decoration.unity"))File.Copy(ScenePath,Temp+"/before-decoration.unity",false);
            else if(Hash(ScenePath)!=Hash(Temp+"/before-decoration.unity")&&(!File.Exists(Temp+"/retry-baseline.hash")||File.ReadAllText(Temp+"/retry-baseline.hash")!=Hash(ScenePath)))
                throw new IOException("Scene changed since the original decoration backup.");
            var protectedFiles = ProtectedFiles();
            File.WriteAllText(Temp + "/protected-files.json", JsonConvert.SerializeObject(protectedFiles, Formatting.Indented));
            var previous = SceneManager.GetActiveScene(); bool previousDirty = previous.isDirty;
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool alreadyLoaded=scene.IsValid()&&scene.isLoaded;
            if(!alreadyLoaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                Map = scene.GetRootGameObjects().Single(g => g.name == "Stage2_SunkenVillage_Blockout").transform;
                Ground = Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();
                Anchors = Map.Find("04_Layout_Anchors");
                EnsureFolder(Art); EnsureFolder(Models); EnsureFolder(Prefabs); EnsureFolder(Data);
                var artRoot = Group("06_SunkenVillage_Art", Map);
                var houses = Group("01_Stilt_Houses", artRoot);
                var towers = Group("02_Watchtowers", artRoot);
                var bridges = Group("03_Wooden_Bridge_Skins", artRoot);
                var wetland = Group("04_Shallow_Water", artRoot); Ignore(wetland);
                var plants = Group("05_Wetland_Vegetation", artRoot); Ignore(plants);
                var skyline = Group("06_Outer_Mangroves", artRoot); Ignore(skyline);
                var details = Group("07_Docks_and_Props", artRoot); Ignore(details);
                var lamps = Group("08_Amber_Lanterns", artRoot); Ignore(lamps);
                ApplyTerrain(); MakeWater(wetland);
                var variants = HouseSources.Select((source, index) => MakeHouseVariant(source, index, scene)).ToArray();
                var homeData = new[]
                {
                    new Home("H1_West_MossRoof", -35, 10, 90, 0, new Vector3(6.4f,5.8f,10)),
                    new Home("H2_SouthWest_WarmWood", -34,-25,82,1,new Vector3(8.0f,5.8f,9.5f)),
                    new Home("H3_SouthEast_Weathered",34,-26,-88,2,new Vector3(6.4f,6.0f,10)),
                    new Home("H4_East_MossRoof",36,9,-95,0,new Vector3(6.4f,5.8f,10)),
                    new Home("H5_NorthWest_Dock",-29,30,140,1,new Vector3(8,5.6f,9.5f)),
                    new Home("H6_NorthEast_Weathered",30,35,-145,2,new Vector3(6.4f,6,10)),
                    new Home("H7_South_Entry_Hut",-18,-39,8,0,new Vector3(6.2f,5.6f,9.5f))
                };
                foreach (var home in homeData)
                {
                    var house = Place(variants[home.Variant], houses, home.Name, new Vector2(home.X,home.Z), home.Size, home.Yaw, .75f);
                    KeepProbesClear(house); AddBuildingCollision(house); Buildings.Add(house);
                    AddFoundation(house, details);
                    var b = BoundsOf(house); var towards = new Vector3(-b.center.x,0,-b.center.z).normalized;
                    AddLantern(lamps, house.name + "_Entry", b.center + towards * (Mathf.Min(b.extents.x,b.extents.z)+.3f), GroundHeight(b.center.x,b.center.z)+1.8f, true);
                }
                var tower1 = Place(TowerSources[0], towers, "T1_NorthHigh_Landmark", new Vector2(-12.8f,33.5f), new Vector3(4.9f,15.5f,4.9f), 0, 0);
                KeepProbesClear(tower1); AddBuildingCollision(tower1); Buildings.Add(tower1);
                var tower2 = Place(TowerSources[1], towers, "T2_East_Ruined_Watchtower", new Vector2(36,24), new Vector3(6.5f,11,7), -80, .1f);
                KeepProbesClear(tower2); AddBuildingCollision(tower2); Buildings.Add(tower2);
                for (int i=0;i<3;i++)
                {
                    var structural = Map.Find("02_Structural_Bridges").GetChild(i);
                    structural.GetComponent<MeshRenderer>().enabled = false;
                    var center = structural.position;
                    var skin = Instantiate(BridgeSources[i%2], bridges, "B"+(i+1)+"_Reclaimed_Wooden_Bridge");
                    Fit(skin,new Vector3(8,3.1f,18),90);AlignDeck(skin,.38f);
                    var skinBounds=BoundsOf(skin);skin.transform.position+=new Vector3(center.x-skinBounds.center.x,0,center.z-skinBounds.center.z);
                    Ignore(skin.transform);
                    for(int side=-1;side<=1;side+=2)
                        AddLantern(lamps,"B"+(i+1)+"_Lantern_"+side,new Vector3(center.x+side*6.8f,0,center.z+3.35f),GroundHeight(center.x+side*6.8f,center.z+3.35f)+1.6f,true);
                }
                DecorateNature(plants,skyline,details);
                ApplyAtmosphere(scene);
                var surface=Map.GetComponent<NavMeshSurface>(); surface.RemoveData(); surface.navMeshData=null; surface.BuildNavMesh();
                if(surface.navMeshData==null)throw new InvalidOperationException("Village NavMesh bake failed.");
                surface.navMeshData.name="NavMesh-Test_2_Stage-Village";
                AssetDatabase.CreateAsset(surface.navMeshData,Data+"/NavMesh-Test_2_Stage-Village.asset");
                EditorUtility.SetDirty(surface); AssetDatabase.SaveAssets();
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Decorated scene save failed.");
                File.WriteAllText(Reports+"/placements.json",JsonConvert.SerializeObject(Placements,Formatting.Indented));
                CheckProtected(protectedFiles);
                File.WriteAllText(Reports+"/application.json",JsonConvert.SerializeObject(new{scene=ScenePath,backup=Temp+"/before-decoration.unity",houses=7,towers=2,houseVariants=3,
                    originalTerrainMeshUnchanged=true,originalBridgeCollidersUnchanged=true,sharedSourceAssetsUnchanged=true,previousSceneDirtyBefore=previousDirty,previousSceneDirtyAfter=previous.isDirty},Formatting.Indented));
            }
            finally
            {
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
                if(!alreadyLoaded)EditorSceneManager.CloseScene(scene,true);
            }
            return ValidateAndCapture();
        }

        private sealed class Home
        {
            public string Name; public float X,Z,Yaw; public int Variant; public Vector3 Size;
            public Home(string name,float x,float z,float yaw,int variant,Vector3 size){Name=name;X=x;Z=z;Yaw=yaw;Variant=variant;Size=size;}
        }
        private static Transform Group(string name,Transform parent)
        {
            var obj=new GameObject(name);if(parent!=null)obj.transform.SetParent(parent,false);return obj.transform;
        }
        private static void Ignore(Transform group)
        {
            var modifier=group.gameObject.GetComponent<NavMeshModifier>()??group.gameObject.AddComponent<NavMeshModifier>();modifier.ignoreFromBuild=true;
        }
        private static GameObject Instantiate(string path,Transform parent,string name)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path)??throw new IOException("Missing prefab "+path);
            var holder=Group(name,parent);var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);obj.transform.SetParent(holder,false);
            foreach(var collider in obj.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
            foreach(var light in obj.GetComponentsInChildren<Light>(true))Object.DestroyImmediate(light);
            foreach(var renderer in obj.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>CopyMaterial(m,path.Contains("Swamp_Nature")?"Nature":"Wood")).ToArray();
            Placements.Add(new{name,source=path});return holder.gameObject;
        }
        private static GameObject Place(string path,Transform parent,string name,Vector2 position,Vector3 size,float yaw,float raise)
        {
            var holder=Instantiate(path,parent,name);Fit(holder,size,yaw);
            var b=BoundsOf(holder);holder.transform.position+=new Vector3(position.x-b.center.x,GroundHeight(position.x,position.y)+raise-b.min.y,position.y-b.center.z);return holder;
        }
        private static void Fit(GameObject holder,Vector3 size,float yaw)
        {
            var child=holder.transform.GetChild(0);var source=BoundsOf(child.gameObject);child.localScale=Vector3.Scale(child.localScale,new Vector3(size.x/source.size.x,size.y/source.size.y,size.z/source.size.z));
            holder.transform.rotation=Quaternion.Euler(0,yaw,0);
        }
        private static float GroundHeight(float x,float z)
        {
            if(!Ground.Raycast(new Ray(new Vector3(x,100,z),Vector3.down),out var hit,200))throw new InvalidOperationException("No terrain below "+x+","+z);return hit.point.y;
        }
        private static void KeepProbesClear(GameObject building)
        {
            for(int attempt=0;attempt<18;attempt++)
            {
                var b=BoundsOf(building);b.Expand(new Vector3(1.6f,0,1.6f));
                bool blocked=Anchors.Cast<Transform>().Any(t=>t.position.x>=b.min.x&&t.position.x<=b.max.x&&t.position.z>=b.min.z&&t.position.z<=b.max.z);
                if(!blocked)return;
                var direction=new Vector3(b.center.x,0,b.center.z).normalized;
                building.transform.position+=direction*.45f;
            }
            throw new InvalidOperationException("Building would block a reserved route: "+building.name);
        }
        private static void AddBuildingCollision(GameObject building)
        {
            var b=BoundsOf(building);float low=GroundHeight(b.center.x,b.center.z);
            for(int i=0;i<4;i++)low=Mathf.Min(low,GroundHeight(b.center.x+b.extents.x*.75f*((i&1)==0?-1:1),b.center.z+b.extents.z*.75f*((i&2)==0?-1:1)));
            low-=.15f;
            var collision=Group("Collision_Solid_Building",building.transform);
            collision.rotation=Quaternion.identity;collision.position=new Vector3(b.center.x,(b.max.y+low)*.5f,b.center.z);
            var box=collision.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(b.size.x*.86f,b.max.y-low,b.size.z*.86f);
            var modifier=collision.gameObject.AddComponent<NavMeshModifier>();modifier.overrideArea=true;modifier.area=NavMesh.GetAreaFromName("Not Walkable");
            var volume=collision.gameObject.AddComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=box.size+new Vector3(.5f,1,.5f);volume.area=NavMesh.GetAreaFromName("Not Walkable");
        }
        private static string MakeHouseVariant(string source,int index,Scene scene)
        {
            string path=Prefabs+"/House_"+new[]{"MossRoof","WarmTimber","Stormworn"}[index]+".prefab";
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source),scene);
            try
            {
                foreach(var collider in obj.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
                foreach(var renderer in obj.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>CopyMaterial(m,"House"+index)).ToArray();
                PrefabUtility.SaveAsPrefabAsset(obj,path);return path;
            }
            finally{Object.DestroyImmediate(obj);}
        }
        private static Material CopyMaterial(Material source,string palette)
        {
            if(source==null)return null;
            if(AssetDatabase.GetAssetPath(source).StartsWith(Art+"/",StringComparison.Ordinal))return source;
            string key=source.GetInstanceID()+"_"+palette;if(Copies.TryGetValue(key,out var existing))return existing;
            var copy=new Material(source){name=source.name+"_S2_"+palette};
            Color tint=palette=="Nature"?new Color(.72f,.78f,.57f):palette=="House0"?new Color(.87f,.94f,.74f):palette=="House1"?new Color(1,.85f,.66f):palette=="House2"?new Color(.74f,.80f,.73f):new Color(.91f,.86f,.73f);
            if(copy.HasProperty("_BaseColor"))copy.SetColor("_BaseColor",copy.GetColor("_BaseColor")*tint);
            copy.enableInstancing=true;AssetDatabase.CreateAsset(copy,Art+"/"+copy.name.Replace('/','_')+".mat");Copies[key]=copy;return copy;
        }
        private static void AddFoundation(GameObject house,Transform parent)
        {
            var b=BoundsOf(house);var foundation=Instantiate(BridgeSources[1],parent,house.name+"_Stilt_Deck");
            Fit(foundation,new Vector3(b.size.x+1.2f,1.4f,b.size.z+1.2f),0);AlignDeck(foundation,b.min.y-.03f);
            var floorBounds=BoundsOf(foundation);foundation.transform.position+=new Vector3(b.center.x-floorBounds.center.x,0,b.center.z-floorBounds.center.z);Ignore(foundation.transform);
        }
        private static void AlignDeck(GameObject obj,float worldHeight)
        {
            var bins=new Dictionary<int,float>();
            foreach(var filter in obj.GetComponentsInChildren<MeshFilter>(true))
            {
                var v=filter.sharedMesh.vertices;var t=filter.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=filter.transform.TransformPoint(v[t[i]]);var b=filter.transform.TransformPoint(v[t[i+1]]);var c=filter.transform.TransformPoint(v[t[i+2]]);
                    var normal=Vector3.Cross(b-a,c-a);if(normal.y<=0||normal.normalized.y<.8f)continue;
                    int bin=Mathf.RoundToInt((a.y+b.y+c.y)/3*20);bins.TryGetValue(bin,out float area);bins[bin]=area+normal.magnitude;
                }
            }
            if(bins.Count==0)throw new InvalidOperationException("No deck surface: "+obj.name);
            float deck=bins.OrderByDescending(p=>p.Value).First().Key/20f;obj.transform.position+=Vector3.up*(worldHeight-deck);
        }
        private static void AddLantern(Transform parent,string name,Vector3 position,float y,bool pointLight)
        {
            var lamp=Place(Lantern,parent,name,new Vector2(position.x,position.z),new Vector3(.42f,2.25f,.42f),0,0);
            var b=BoundsOf(lamp);lamp.transform.position+=Vector3.up*(y-b.max.y);
            var glow=Group("Amber_Glass",lamp.transform);glow.position=new Vector3(b.center.x,y-.23f,b.center.z);
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.name="Warm_Glass_Glow";sphere.transform.SetParent(glow,false);sphere.transform.localScale=new Vector3(.16f,.22f,.16f);
            Object.DestroyImmediate(sphere.GetComponent<Collider>());
            var emission=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Amber_Glass.mat");
            if(emission==null)
            {
                emission=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Amber_Glass"};emission.SetColor("_BaseColor",new Color(1,.45f,.08f));
                emission.EnableKeyword("_EMISSION");emission.SetColor("_EmissionColor",new Color(3,1.0f,.12f));AssetDatabase.CreateAsset(emission,Art+"/Amber_Glass.mat");
            }
            sphere.GetComponent<MeshRenderer>().sharedMaterial=emission;
            if(pointLight)
            {
                var light=glow.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.48f,.14f);light.intensity=2.8f;light.range=7.5f;light.shadows=LightShadows.None;
            }
        }
        private static void ApplyTerrain()
        {
            var shader=Shader.Find("Team05/Stage2Village/SwampTerrain")??throw new InvalidOperationException("Import the village terrain shader first.");
            if(ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Village terrain shader has errors.");
            var material=new Material(shader){name="Village_Mud_And_Moss"};
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/EmaceArt/SwampArch_2025/Textures/Swamp.png"));
            AssetDatabase.CreateAsset(material,Art+"/Village_Mud_And_Moss.mat");
            Ground.GetComponent<MeshRenderer>().sharedMaterials=Enumerable.Repeat(material,Ground.sharedMesh.subMeshCount).ToArray();
        }

        private static void MakeWater(Transform parent)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();var source=Ground.sharedMesh;var positions=source.vertices;var indices=source.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=Ground.transform.TransformPoint(positions[indices[i]]);var b=Ground.transform.TransformPoint(positions[indices[i+1]]);var c=Ground.transform.TransformPoint(positions[indices[i+2]]);
                if(Vector3.Cross(b-a,c-a).y<=0)continue;
                var centroid=(a+b+c)/3;var wetPoint=new Vector2(centroid.x,centroid.z);
                if(WaterDistance(wetPoint)>5.8f||wetPoint.magnitude<13||Vector2.Distance(wetPoint,new Vector2(0,-30))<7.5f)continue;
                var polygon=new List<Vector3>{a,b,c};var clipped=new List<Vector3>();
                for(int j=0;j<polygon.Count;j++)
                {
                    var p=polygon[j];var q=polygon[(j+1)%polygon.Count];bool pin=p.y<=.015f,qin=q.y<=.015f;
                    if(pin)clipped.Add(p);
                    if(pin!=qin)clipped.Add(Vector3.Lerp(p,q,(.015f-p.y)/(q.y-p.y)));
                }
                if(clipped.Count<3)continue;
                int first=vertices.Count;foreach(var p in clipped)vertices.Add(new Vector3(p.x,.035f,p.z));
                for(int j=1;j<clipped.Count-1;j++)triangles.AddRange(new[]{first,first+j,first+j+1});
            }
            if(vertices.Count==0)throw new InvalidOperationException("No shallow channel to dress with water.");
            var mesh=new Mesh{name="Village_Shallow_Water",indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);
            mesh.SetUVs(0,vertices.Select(p=>new Vector2(p.x,p.z)).ToList());mesh.RecalculateNormals();mesh.RecalculateBounds();
            var savedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Models+"/Village_Shallow_Water.asset");
            if(savedMesh==null)AssetDatabase.CreateAsset(mesh,Models+"/Village_Shallow_Water.asset");
            else{EditorUtility.CopySerialized(mesh,savedMesh);Object.DestroyImmediate(mesh);mesh=savedMesh;EditorUtility.SetDirty(mesh);}
            var water=parent.Find("Walkable_Shallow_Swamp_Water")?.gameObject??Group("Walkable_Shallow_Swamp_Water",parent).gameObject;
            (water.GetComponent<MeshFilter>()??water.AddComponent<MeshFilter>()).sharedMesh=mesh;
            var sourceMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/EmaceArt/SwampArch_2025/Shaders/EmaceArt_SwampWater_Experimental.mat");
            var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Village_Olive_Swamp_Water.mat")??new Material(sourceMaterial){name="Village_Olive_Swamp_Water"};
            material.SetColor("_SwampShallowColor",new Color(.34f,.40f,.22f,.85f));material.SetColor("_SwampDeepColor",new Color(.13f,.18f,.095f,1));
            material.SetColor("_SwampTurbidColor",new Color(.18f,.21f,.10f));material.SetColor("_SwampFoamColor",new Color(.33f,.36f,.17f));
            material.SetFloat("_SwampTurbidity",.78f);material.SetFloat("_SwampOpacity",.68f);material.SetFloat("_SwampScumStr",.20f);
            material.SetFloat("_SwampAlgaeStr",.18f);material.SetFloat("_WaveHeight",.006f);material.SetFloat("_WaveSpeed",.3f);
            material.SetFloat("_FoamDepth",.06f);material.SetFloat("_CausticsStr",0);material.SetFloat("_RippleStr",.045f);material.SetFloat("_DepthFade",.45f);
            if(!EditorUtility.IsPersistent(material))AssetDatabase.CreateAsset(material,Art+"/Village_Olive_Swamp_Water.mat");else EditorUtility.SetDirty(material);
            (water.GetComponent<MeshRenderer>()??water.AddComponent<MeshRenderer>()).sharedMaterial=material;
        }
        private static void DecorateNature(Transform plants,Transform skyline,Transform details)
        {
            var random=new System.Random(41729);
            float Range(float a,float b)=>a+(b-a)*(float)random.NextDouble();
            for(int i=0;i<34;i++)
            {
                float angle=(i*360f/34+Range(-3,3))*Mathf.Deg2Rad;var d=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float radius=Mathf.Min(46/Mathf.Max(.001f,Mathf.Abs(d.x)),46/Mathf.Max(.001f,Mathf.Abs(d.y)),80/(Mathf.Abs(d.x)+Mathf.Abs(d.y)))+Range(3.5f,6.2f);
                var p=d*radius;int type=i%3;var size=type==1?new Vector3(12,4.5f,11):new Vector3(Range(7,11),Range(13,18),Range(9,14));
                Place(TreeSources[type],skyline,"Mangrove_Backdrop_"+i,p,size,Range(0,360),-.1f);
            }
            bool Clear(Vector2 p,float margin)
            {
                if(p.magnitude<14+margin||Vector2.Distance(p,new Vector2(0,-30))<8+margin)return false;
                if(Mathf.Abs(p.x)>43||Mathf.Abs(p.y)>43||Mathf.Abs(p.x)+Mathf.Abs(p.y)>74)return false;
                if(Anchors.Cast<Transform>().Any(t=>Vector2.Distance(p,new Vector2(t.position.x,t.position.z))<1.9f+margin))return false;
                if(Buildings.Any(g=>{var b=BoundsOf(g);return p.x>b.min.x-margin&&p.x<b.max.x+margin&&p.y>b.min.z-margin&&p.y<b.max.z+margin;}))return false;
                if(Map.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>().Any(c=>p.x>c.bounds.min.x-margin&&p.x<c.bounds.max.x+margin&&p.y>c.bounds.min.z-margin&&p.y<c.bounds.max.z+margin))return false;
                return true;
            }
            for(int i=0;i<75;i++)
            {
                var p=new Vector2(Range(-43,43),Range(-43,43));if(!Clear(p,1.3f))continue;
                float water=WaterDistance(p);if(water>6.5f&&Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.y))<34)continue;
                float h=Range(.6f,1.4f);Place(LeafSources[i%2],plants,"Bank_Fern_"+i,p,new Vector3(h*1.5f,h,h*1.3f),Range(0,360),-.10f);
            }
            for(int i=0;i<190;i++)
            {
                var p=new Vector2(Range(-42,42),Range(-42,42));if(!Clear(p,.5f)||WaterDistance(p)>5.2f)continue;
                for(int j=0;j<4;j++)
                {
                    var q=p+new Vector2(Range(-.55f,.55f),Range(-.55f,.55f));float height=Range(.5f,1.25f);
                    Place(GrassSources[(i+j)%GrassSources.Length],plants,"Reed_Tuft_"+i+"_"+j,q,new Vector3(Range(.25f,.65f),height,Range(.25f,.65f)),Range(0,360),-.03f);
                }
            }
            for(int i=0;i<15;i++)
            {
                var p=new Vector2(Range(-42,42),Range(-42,42));if(!Clear(p,2)||WaterDistance(p)>9)continue;
                Place(RootSources[i%2],plants,"Bank_Root_"+i,p,new Vector3(Range(2.3f,4),Range(.8f,1.8f),Range(3,5)),Range(0,360),-.25f);
            }
            var boats=new[]{new Vector2(-15.5f,21),new Vector2(18.5f,-34)};
            for(int i=0;i<boats.Length;i++)
                Place(Architecture+"Wooden Prop/EA_Prop_Boat_Broken_01a_PRE.prefab",details,"Sunken_Boat_"+i,boats[i],new Vector3(2.5f,.9f,6),i==0?32:-15,-.1f);
            // Larger, low masses anchor the banks without filling combat routes with props.
            var broken=Nature+"Trees/EA_Swamp_BrokenTree_02a_PRE.prefab";
            foreach(var p in new[]{new Vector2(-41,24),new Vector2(41,-25),new Vector2(-31,40),new Vector2(21,40)})
                Place(broken,skyline,"Fallen_Stump_"+skyline.childCount,p,new Vector3(4,3.5f,5),Range(0,360),-.2f);
        }
        private static float WaterDistance(Vector2 p)
        {
            float result=float.PositiveInfinity;
            foreach(var line in new[]{WestWater,EastWater})for(int i=0;i<line.Length-1;i++)
            {
                var segment=line[i+1]-line[i];var nearest=line[i]+segment*Mathf.Clamp01(Vector2.Dot(p-line[i],segment)/segment.sqrMagnitude);
                result=Mathf.Min(result,Vector2.Distance(p,nearest));
            }
            return result;
        }
        private static void ApplyAtmosphere(Scene scene)
        {
            var roots=scene.GetRootGameObjects();var sun=roots.SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);
            sun.color=new Color(.98f,.93f,.80f);sun.intensity=2.1f;sun.transform.rotation=Quaternion.Euler(35,-35,0);sun.shadows=LightShadows.Soft;
            var atmosphere=Group("07_Village_Atmosphere",null);
            var fill=Group("Soft_Overcast_Fill",atmosphere).gameObject.AddComponent<Light>();fill.type=LightType.Directional;fill.color=new Color(.50f,.57f,.44f);fill.intensity=.27f;
            fill.transform.rotation=Quaternion.Euler(55,145,0);fill.shadows=LightShadows.None;
            var sky=new Material(Shader.Find("Skybox/Procedural")){name="Village_Overcast_Olive_Sky"};
            sky.SetColor("_SkyTint",new Color(.43f,.46f,.36f));sky.SetColor("_GroundColor",new Color(.20f,.22f,.16f));sky.SetFloat("_Exposure",.65f);
            AssetDatabase.CreateAsset(sky,Art+"/Village_Overcast_Olive_Sky.mat");SetRenderSettings(sun,sky);
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Village_Atmosphere";
            var color=profile.Add<ColorAdjustments>();color.postExposure.Override(.15f);color.contrast.Override(8);color.saturation.Override(-8);
            var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
            var bloom=profile.Add<Bloom>();bloom.intensity.Override(.3f);bloom.threshold.Override(1.15f);bloom.scatter.Override(.55f);
            var vignette=profile.Add<Vignette>();vignette.intensity.Override(.13f);vignette.smoothness.Override(.65f);
            AssetDatabase.CreateAsset(profile,Art+"/Village_Atmosphere.asset");foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
            var volume=atmosphere.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=100;volume.sharedProfile=profile;
            var camera=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>()).Single();var additional=camera.GetUniversalAdditionalCameraData();
            additional.renderPostProcessing=true;additional.requiresDepthOption=CameraOverrideOption.On;additional.requiresColorOption=CameraOverrideOption.On;
            camera.clearFlags=CameraClearFlags.Skybox;camera.backgroundColor=new Color(.25f,.28f,.21f);
            camera.orthographic=true;camera.orthographicSize=62;camera.transform.position=new Vector3(57,57,-60);camera.transform.LookAt(new Vector3(0,1,3));
        }
        private static void SetRenderSettings(Light sun,Material sky)
        {
            RenderSettings.sun=sun;RenderSettings.skybox=sky;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=new Color(.43f,.45f,.35f);RenderSettings.fogStartDistance=45;RenderSettings.fogEndDistance=160;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.62f,.65f,.52f);
            var probe=new SphericalHarmonicsL2();probe.AddAmbientLight(new Color(.42f,.45f,.35f));RenderSettings.ambientProbe=probe;
            RenderSettings.reflectionIntensity=.25f;
        }
        private static void EnsureFolder(string path)
        {
            string parent=Path.GetDirectoryName(path).Replace('\\','/');if(!AssetDatabase.IsValidFolder(parent))EnsureFolder(parent);
            if(!AssetDatabase.IsValidFolder(path))AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
        private static string Hash(string path)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");
        }
        private static Dictionary<string,string> ProtectedFiles()
        {
            var paths=HouseSources.Concat(TreeSources).Concat(GrassSources).Concat(LeafSources).Concat(RootSources).Concat(TowerSources).Concat(BridgeSources)
                .Concat(new[]{Lantern,Architecture+"Wooden Prop/EA_Prop_Boat_Broken_01a_PRE.prefab",Nature+"Trees/EA_Swamp_BrokenTree_02a_PRE.prefab"}).ToArray();
            var files=AssetDatabase.GetDependencies(paths,true).Where(File.Exists).Concat(new[]{CScene})
                .Concat(Directory.GetFiles("Assets/05.Models/StageMap/Stage2Blockout","*.asset"))
                .Concat(Directory.GetFiles("Assets/11.DataTables/StageMap/Stage2Blockout","*.asset")).Distinct();
            return files.ToDictionary(p=>p,Hash);
        }
        private static void CheckProtected(Dictionary<string,string> baseline)
        {
            foreach(var pair in baseline)if(!File.Exists(pair.Key)||Hash(pair.Key)!=pair.Value)throw new InvalidOperationException("Protected source changed: "+pair.Key);
        }

        public static string Prepare()
        {
            AssetDatabase.ImportAsset("Assets/Shaders/Stage2Village/SwampTerrain.shader",ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
            var shader=Shader.Find("Team05/Stage2Village/SwampTerrain");
            if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Terrain shader failed import.");
            return "Village terrain shader imported successfully.";
        }
        public static string CleanUnappliedOutput()
        {
            if(Hash(ScenePath)!=Hash(Temp+"/before-decoration.unity"))throw new IOException("The scene has changed; cannot clean an unapplied run.");
            string workspace=Path.GetFullPath("Assets")+Path.DirectorySeparatorChar;
            foreach(string path in new[]{Art,Models,Prefabs,Data})
            {
                string full=Path.GetFullPath(path);
                if(!full.StartsWith(workspace,StringComparison.OrdinalIgnoreCase)||Path.GetFileName(full)!="Stage2Village")
                    throw new InvalidOperationException("Unexpected cleanup path.");
                if(AssetDatabase.IsValidFolder(path)&&!AssetDatabase.DeleteAsset(path))throw new IOException("Could not clean own incomplete output: "+path);
            }
            return "Unapplied generated outputs cleaned; original blockout scene and backup preserved.";
        }
        public static string ResetOwnDecorationForRetry()
        {
            var previous=SceneManager.GetActiveScene();
            var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                EditorSceneManager.SaveScene(scene,Temp+"/retry-before-cleanup.unity",true);
                var map=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
                var own=map.Cast<Transform>().Where(t=>t.name=="06_SunkenVillage_Art").ToArray();
                foreach(var group in own)Object.DestroyImmediate(group.gameObject);
                foreach(var root in scene.GetRootGameObjects().Where(g=>g.name=="07_Village_Atmosphere").ToArray())Object.DestroyImmediate(root);
                var names=new[]{"Mud_Base","Island_Tops","Ramp_Approaches","Shallow_Marsh","Boundary_Ridge"};
                map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshRenderer>().sharedMaterials=names.Select(n=>AssetDatabase.LoadAssetAtPath<Material>("Assets/06.Materials/StageMap/Stage2Blockout/Stage2_"+n+".mat")).ToArray();
                foreach(var renderer in map.Find("02_Structural_Bridges").GetComponentsInChildren<MeshRenderer>())renderer.enabled=true;
                var surface=map.GetComponent<NavMeshSurface>();surface.RemoveData();surface.navMeshData=AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/11.DataTables/StageMap/Stage2Blockout/NavMesh-Test_2_Stage.asset");surface.AddData();
                EditorSceneManager.SaveScene(scene);
                File.WriteAllText(Temp+"/retry-baseline.hash",Hash(ScenePath));
                string workspace=Path.GetFullPath("Assets")+Path.DirectorySeparatorChar;
                foreach(string path in new[]{Art,Models,Prefabs,Data})
                {
                    string full=Path.GetFullPath(path);
                    if(!full.StartsWith(workspace,StringComparison.OrdinalIgnoreCase)||Path.GetFileName(full)!="Stage2Village")throw new InvalidOperationException("Unexpected cleanup path.");
                    if(AssetDatabase.IsValidFolder(path)&&!AssetDatabase.DeleteAsset(path))throw new IOException("Could not reset own output: "+path);
                }
                return "Removed "+own.Length+" own decoration groups; retained live base objects and original collision geometry.";
            }
            finally
            {
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
                if(!loaded)EditorSceneManager.CloseScene(scene,true);
            }
        }
        public static string ValidateAndCapture()
        {
            var previous=SceneManager.GetActiveScene();bool previousDirty=previous.isDirty;
            var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();
            foreach(var other in others)other.RemoveData();
            var preview=EditorSceneManager.OpenPreviewScene(ScenePath);
            var lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var navInstance=new NavMeshDataInstance();
            try
            {
                SceneManager.SetActiveScene(lighting);
                var roots=preview.GetRootGameObjects();Map=roots.Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
                Ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();Anchors=Map.Find("04_Layout_Anchors");
                var artRoot=Map.Find("06_SunkenVillage_Art")??throw new InvalidOperationException("Village art missing.");
                var surface=Map.GetComponent<NavMeshSurface>();
                if(AssetDatabase.GetAssetPath(surface.navMeshData)!=Data+"/NavMesh-Test_2_Stage-Village.asset")throw new InvalidOperationException("Wrong navigation data.");
                navInstance=NavMesh.AddNavMeshData(surface.navMeshData,surface.transform.position,surface.transform.rotation);
                if(!NavMesh.SamplePosition(Vector3.zero,out var center,1,NavMesh.AllAreas))throw new InvalidOperationException("Central navigation missing.");
                var probes=new List<object>();
                var structural=Map.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>().Cast<Collider>().Append(Ground).ToArray();
                foreach(Transform anchor in Anchors)
                {
                    float y=float.NegativeInfinity;
                    foreach(var collider in structural)if(collider.Raycast(new Ray(anchor.position+Vector3.up*80,Vector3.down),out var hit,160))y=Mathf.Max(y,hit.point.y);
                    var p=new Vector3(anchor.position.x,y,anchor.position.z);var path=new NavMeshPath();
                    if(float.IsNegativeInfinity(y)||!NavMesh.SamplePosition(p,out var point,1.2f,NavMesh.AllAreas)||Mathf.Abs(point.position.y-y)>.55f
                        ||!NavMesh.CalculatePath(point.position,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)
                        throw new InvalidOperationException("Blocked saved route: "+anchor.name);
                    probes.Add(new{anchor.name,connected=true});
                }
                var buildingColliders=artRoot.GetComponentsInChildren<BoxCollider>(true);
                if(buildingColliders.Length!=9)throw new InvalidOperationException("Expected nine solid building colliders, got "+buildingColliders.Length);
                foreach(var box in buildingColliders)
                {
                    var b=box.bounds;var test=new Vector3(b.center.x,Mathf.Min(b.max.y-.3f,b.min.y+1),b.center.z);
                    if(!box.Raycast(new Ray(test-Vector3.right*(b.extents.x+2),Vector3.right),out _,b.size.x+4))throw new InvalidOperationException("Building collision failed: "+box.name);
                    foreach(var clear in new[]{(Vector2.zero,8f),(new Vector2(0,-30),6f)})
                    {
                        var nearest=new Vector2(Mathf.Clamp(clear.Item1.x,b.min.x,b.max.x),Mathf.Clamp(clear.Item1.y,b.min.z,b.max.z));
                        if(Vector2.Distance(nearest,clear.Item1)<clear.Item2)throw new InvalidOperationException("Building enters reserved clearing.");
                    }
                }
                if(artRoot.Find("04_Shallow_Water").GetComponentsInChildren<Collider>(true).Length!=0)throw new InvalidOperationException("Water must remain walkable.");
                var triangulation=NavMesh.CalculateTriangulation();int disconnected=0;
                for(int i=0;i<triangulation.indices.Length;i+=3)
                {
                    var p=(triangulation.vertices[triangulation.indices[i]]+triangulation.vertices[triangulation.indices[i+1]]+triangulation.vertices[triangulation.indices[i+2]])/3;
                    var path=new NavMeshPath();
                    if(!NavMesh.CalculatePath(p,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)disconnected++;
                }
                if(disconnected!=0)throw new InvalidOperationException("Disconnected navigation islands: "+disconnected);
                int outside=triangulation.vertices.Count(p=>Mathf.Abs(p.x)>46.1f||Mathf.Abs(p.z)>46.1f||Mathf.Abs(p.x)+Mathf.Abs(p.z)>80.1f);
                if(outside!=0)throw new InvalidOperationException("Navigation extends outside playable bounds.");
                var missing=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Count(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0);
                if(missing!=0)throw new InvalidOperationException("Missing script references.");
                var shaders=roots.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader).Distinct().ToArray();
                if(shaders.Any(ShaderUtil.ShaderHasError))throw new InvalidOperationException("An applied material shader has errors.");
                for(int i=0;i<3;i++)
                {
                    string path=Prefabs+"/House_"+new[]{"MossRoof","WarmTimber","Stormworn"}[i]+".prefab";
                    if(PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadAssetAtPath<GameObject>(path))!=PrefabAssetType.Variant)
                        throw new InvalidOperationException("House is not a source-linked Variant: "+path);
                }
                var baseline=JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Temp+"/protected-files.json"));CheckProtected(baseline);
                File.WriteAllText(Reports+"/verification.json",JsonConvert.SerializeObject(new{savedSceneReloaded=true,houses=7,towers=2,variants=3,
                    connectedProbes=probes.Count,probes,navMeshTriangles=triangulation.indices.Length/3,disconnectedNavMeshTriangles=disconnected,outsideNavMeshVertices=outside,
                    solidBuildingColliders=9,waterColliderCount=0,missingScripts=missing,shaderErrors=0,sourceAssetsUnchanged=true,terrainAndStructuralMeshesUnchanged=true,
                    renderers=artRoot.GetComponentsInChildren<Renderer>(true).Length,treeInstances=artRoot.Find("06_Outer_Mangroves").childCount,
                    vegetationInstances=artRoot.Find("05_Wetland_Vegetation").childCount,lanterns=artRoot.Find("08_Amber_Lanterns").childCount,
                    pointLights=artRoot.GetComponentsInChildren<Light>(true).Length},Formatting.Indented));
                CaptureViews(preview,roots);
                if(previous.isDirty!=previousDirty)throw new InvalidOperationException("Previous scene dirty state changed.");
                return "Saved village verified: 7 houses, 2 towers, 3 Variants, "+probes.Count+" connected route probes. "+Reports;
            }
            finally
            {
                navInstance.Remove();EditorSceneManager.ClosePreviewScene(preview);
                SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(lighting,true);
                foreach(var other in others)if(other!=null&&other.isActiveAndEnabled)other.AddData();
            }
        }
        private static void CaptureViews(Scene preview,GameObject[] roots)
        {
            var sun=roots.SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);
            SetRenderSettings(sun,AssetDatabase.LoadAssetAtPath<Material>(Art+"/Village_Overcast_Olive_Sky.mat"));
            var camera=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>()).Single();camera.scene=preview;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;
            var additional=camera.GetUniversalAdditionalCameraData();additional.renderPostProcessing=true;additional.requiresDepthOption=CameraOverrideOption.On;additional.requiresColorOption=CameraOverrideOption.On;
            var views=new[]{
                new View("overview",new Vector3(78,80,-80),new Vector3(0,1,3),true,62),
                new View("top",new Vector3(0,140,0),Vector3.zero,true,62),
                new View("start",new Vector3(1,2.25f,-33),new Vector3(0,2,16),false,60),
                new View("west-bank",new Vector3(-17,3.2f,-3),new Vector3(-35,4.2f,10),false,59),
                new View("east-village",new Vector3(12,3,11),new Vector3(33,6,27),false,58),
                new View("north-lookout",new Vector3(5,7,25),new Vector3(-12.8f,12,33.5f),false,58),
                new View("entry-lantern",new Vector3(-12,2.1f,-30),new Vector3(-18,3.5f,-39),false,57)
            };
            foreach(var view in views)
            {
                // Keep the same lit shader variant while putting review-only aerial fog beyond the map.
                RenderSettings.fog=true;
                RenderSettings.fogStartDistance=view.Orthographic?10000:45;
                RenderSettings.fogEndDistance=view.Orthographic?10001:160;
                camera.orthographic=view.Orthographic;camera.orthographicSize=view.Size;camera.fieldOfView=view.Size;
                camera.transform.position=view.Position;camera.transform.LookAt(view.Look);
                var frame=Frame(camera,1600,1000);File.WriteAllBytes(Reports+"/"+view.Name+".png",frame.EncodeToPNG());Object.DestroyImmediate(frame);
            }
        }
        private sealed class View
        {
            public string Name;public Vector3 Position,Look;public bool Orthographic;public float Size;
            public View(string name,Vector3 position,Vector3 look,bool orthographic,float size){Name=name;Position=position;Look=look;Orthographic=orthographic;Size=size;}
        }
        public static string OpenForReview()
        {
            if(SceneManager.GetActiveScene().isDirty)return "Scene saved; current unsaved scene left open. Open "+ScenePath;
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            Selection.activeGameObject=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout");
            if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(new Vector3(0,1,3),Quaternion.Euler(48,40,0),65);
            return "Opened "+ScenePath;
        }
        public static string TuneAppearance()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);var roots=scene.GetRootGameObjects();Map=roots.Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
                Ground=Map.Find("01_Terrain_and_Ramps").GetComponentInChildren<MeshCollider>();MakeWater(Map.Find("06_SunkenVillage_Art/04_Shallow_Water"));
                var sun=roots.SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);
                sun.color=new Color(.98f,.93f,.80f);sun.intensity=2.1f;
                foreach(var fill in roots.SelectMany(g=>g.GetComponentsInChildren<Light>()).Where(l=>l.name=="Soft_Overcast_Fill"))fill.intensity=.55f;
                SetRenderSettings(sun,AssetDatabase.LoadAssetAtPath<Material>(Art+"/Village_Overcast_Olive_Sky.mat"));
                var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Art+"/Village_Atmosphere.asset");
                if(profile.TryGet<ColorAdjustments>(out var color)){color.postExposure.Override(.65f);color.contrast.Override(4);color.saturation.Override(-4);EditorUtility.SetDirty(color);}
                var camera=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>()).Single();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;
                camera.orthographic=true;camera.orthographicSize=62;camera.transform.position=new Vector3(57,57,-60);camera.transform.LookAt(new Vector3(0,1,3));
                AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
                if(!loaded)EditorSceneManager.CloseScene(scene,true);
            }
            return ValidateAndCapture();
        }
        public static string PolishLayout()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            var checks=new List<object>();
            try
            {
                SceneManager.SetActiveScene(scene);Map=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
                var art=Map.Find("06_SunkenVillage_Art");var structural=Map.Find("02_Structural_Bridges").GetComponentsInChildren<MeshCollider>();
                for(int i=0;i<3;i++)
                {
                    var skin=art.Find("03_Wooden_Bridge_Skins").GetChild(i).gameObject;
                    skin.transform.rotation=Quaternion.identity;skin.transform.GetChild(0).localScale=Vector3.one;
                    Fit(skin,new Vector3(8,3.1f,18),90);AlignDeck(skin,.38f);
                    var b=BoundsOf(skin);var target=structural[i].bounds.center;skin.transform.position+=new Vector3(target.x-b.center.x,0,target.z-b.center.z);
                    b=BoundsOf(skin);
                    if(Mathf.Abs(b.size.x-18)>.02f||Mathf.Abs(b.size.z-8)>.02f)throw new InvalidOperationException("Bridge visual footprint mismatch.");
                    checks.Add(new{name=skin.name,width=b.size.z,length=b.size.x,center=V(b.center),alignedToStructuralCollider=true});
                }
                foreach(Transform foundation in art.Find("07_Docks_and_Props"))
                {
                    if(!foundation.name.EndsWith("_Stilt_Deck",StringComparison.Ordinal))continue;
                    string homeName=foundation.name.Substring(0,foundation.name.Length-"_Stilt_Deck".Length);
                    var home=art.Find("01_Stilt_Houses/"+homeName);if(home==null)continue;
                    var b=BoundsOf(home.gameObject);var floor=BoundsOf(foundation.gameObject);foundation.position+=new Vector3(b.center.x-floor.center.x,0,b.center.z-floor.center.z);
                }
                int removed=0;
                foreach(var plant in art.Find("05_Wetland_Vegetation").Cast<Transform>().ToArray())
                {
                    var b=BoundsOf(plant.gameObject);
                    if(structural.Any(c=>b.min.x<c.bounds.max.x+.2f&&b.max.x>c.bounds.min.x-.2f&&b.min.z<c.bounds.max.z+.2f&&b.max.z>c.bounds.min.z-.2f))
                    {Object.DestroyImmediate(plant.gameObject);removed++;}
                }
                var terrainMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Village_Mud_And_Moss.mat");
                terrainMaterial.SetColor("_MudColor",new Color(.31f,.28f,.21f));terrainMaterial.SetColor("_MossColor",new Color(.39f,.42f,.27f));terrainMaterial.SetColor("_BankColor",new Color(.28f,.265f,.20f));terrainMaterial.SetFloat("_Scale",.032f);EditorUtility.SetDirty(terrainMaterial);
                AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
                File.WriteAllText(Reports+"/layout-polish.json",JsonConvert.SerializeObject(new{bridges=checks,removedBridgePlantOverlaps=removed,bridgePlantOverlapsAfter=0,originalCollidersUnchanged=true},Formatting.Indented));
            }
            finally
            {
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
                if(!loaded)EditorSceneManager.CloseScene(scene,true);
            }
            return ValidateAndCapture();
        }
        public static string RepairNavigation()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            var map=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
            var surface=map.GetComponent<NavMeshSurface>();
            var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s!=surface&&s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();
            foreach(var other in others)other.RemoveData();
            var records=new List<object>();
            try
            {
                SceneManager.SetActiveScene(scene);surface.AddData();
                var exclusions=map.Find("08_Navigation_Clearance")??Group("08_Navigation_Clearance",map);
                foreach(var child in exclusions.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                foreach(var box in map.Find("06_SunkenVillage_Art").GetComponentsInChildren<BoxCollider>())
                {
                    var modifier=box.gameObject.GetComponent<NavMeshModifierVolume>()??box.gameObject.AddComponent<NavMeshModifierVolume>();
                    modifier.center=Vector3.zero;modifier.size=box.size+new Vector3(.5f,1,.5f);modifier.area=NavMesh.GetAreaFromName("Not Walkable");
                }
                var prior=surface.navMeshData;surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();
                if(prior!=null&&!EditorUtility.IsPersistent(prior))Object.DestroyImmediate(prior);
                for(int pass=0;pass<4;pass++)
                {
                    if(!NavMesh.SamplePosition(Vector3.zero,out var center,1,NavMesh.AllAreas))throw new InvalidOperationException("No connected navigation center.");
                    var nav=NavMesh.CalculateTriangulation();var bad=new List<int>();
                    for(int i=0;i<nav.indices.Length;i+=3)
                    {
                        var p=(nav.vertices[nav.indices[i]]+nav.vertices[nav.indices[i+1]]+nav.vertices[nav.indices[i+2]])/3;
                        var path=new NavMeshPath();if(!NavMesh.CalculatePath(p,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)bad.Add(i);
                    }
                    if(bad.Count==0)break;
                    if(pass==3)throw new InvalidOperationException("Navigation clearance did not converge.");
                    var canonical=new Dictionary<Vector3Int,int>();var vertexIds=new int[nav.vertices.Length];
                    for(int i=0;i<nav.vertices.Length;i++)
                    {
                        var p=nav.vertices[i]*100;var key=new Vector3Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),Mathf.RoundToInt(p.z));
                        if(!canonical.TryGetValue(key,out int id)){id=canonical.Count;canonical[key]=id;}vertexIds[i]=id;
                    }
                    var byVertex=new Dictionary<int,List<int>>();
                    foreach(int triangle in bad)for(int k=0;k<3;k++)
                    {
                        int id=vertexIds[nav.indices[triangle+k]];if(!byVertex.TryGetValue(id,out var list)){list=new List<int>();byVertex[id]=list;}list.Add(triangle);
                    }
                    var unseen=new HashSet<int>(bad);
                    while(unseen.Count>0)
                    {
                        int first=unseen.First();unseen.Remove(first);var queue=new Queue<int>();queue.Enqueue(first);
                        var bounds=new Bounds(nav.vertices[nav.indices[first]],Vector3.zero);int count=0;
                        while(queue.Count>0)
                        {
                            int triangle=queue.Dequeue();count++;
                            for(int k=0;k<3;k++)
                            {
                                int v=nav.indices[triangle+k];bounds.Encapsulate(nav.vertices[v]);
                                foreach(int neighbor in byVertex[vertexIds[v]])if(unseen.Remove(neighbor))queue.Enqueue(neighbor);
                            }
                        }
                        bounds.Expand(new Vector3(.65f,1.2f,.65f));
                        var volume=Group("Unreachable_Corner_"+exclusions.childCount,exclusions);volume.position=bounds.center;
                        var modifier=volume.gameObject.AddComponent<NavMeshModifierVolume>();modifier.center=Vector3.zero;modifier.size=bounds.size;modifier.area=NavMesh.GetAreaFromName("Not Walkable");
                        records.Add(new{pass,triangles=count,center=V(bounds.center),size=V(bounds.size)});
                    }
                    var old=surface.navMeshData;surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();
                    if(old!=null&&!EditorUtility.IsPersistent(old))Object.DestroyImmediate(old);
                }
                var finalData=surface.navMeshData;string navAssetPath=Data+"/NavMesh-Test_2_Stage-Village.asset";
                if(AssetDatabase.GetAssetPath(finalData)!=navAssetPath)
                {
                    if(!AssetDatabase.DeleteAsset(navAssetPath))throw new IOException("Cannot replace own village navigation data.");
                    finalData.name="NavMesh-Test_2_Stage-Village";AssetDatabase.CreateAsset(finalData,navAssetPath);
                }
                EditorUtility.SetDirty(surface);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
                File.WriteAllText(Reports+"/navigation-clearance.json",JsonConvert.SerializeObject(records,Formatting.Indented));
            }
            finally
            {
                foreach(var other in others)if(other!=null&&other.isActiveAndEnabled)other.AddData();
                if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
                if(!loaded)EditorSceneManager.CloseScene(scene,true);
            }
            return ValidateAndCapture();
        }
        public static string InspectNavigation()
        {
            var scene=SceneManager.GetSceneByPath(ScenePath);
            if(!scene.IsValid()||!scene.isLoaded)throw new InvalidOperationException("Target scene must be loaded for diagnostics.");
            var map=scene.GetRootGameObjects().Single(g=>g.name=="Stage2_SunkenVillage_Blockout").transform;
            var surface=map.GetComponent<NavMeshSurface>();
            var others=Resources.FindObjectsOfTypeAll<NavMeshSurface>().Where(s=>s!=surface&&s.gameObject.scene.IsValid()&&s.isActiveAndEnabled).ToArray();
            foreach(var other in others)other.RemoveData();
            try
            {
                surface.AddData();NavMesh.SamplePosition(Vector3.zero,out var center,1,NavMesh.AllAreas);
                var nav=NavMesh.CalculateTriangulation();var bad=new List<object>();
                for(int i=0;i<nav.indices.Length;i+=3)
                {
                    var p=(nav.vertices[nav.indices[i]]+nav.vertices[nav.indices[i+1]]+nav.vertices[nav.indices[i+2]])/3;var path=new NavMeshPath();
                    if(!NavMesh.CalculatePath(p,center.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)
                    {
                        bool sampled=NavMesh.SamplePosition(p,out var hit,.2f,NavMesh.AllAreas);
                        bad.Add(new{position=V(p),area=nav.areas[i/3],sampled,nearest=V(hit.position),status=path.status.ToString()});
                    }
                }
                var json=JsonConvert.SerializeObject(new{triangles=nav.indices.Length/3,bad,volumes=map.GetComponentsInChildren<NavMeshModifierVolume>().Length,
                    size=V(surface.navMeshData.sourceBounds.size),center=V(surface.navMeshData.sourceBounds.center)},Formatting.Indented);
                File.WriteAllText(Temp+"/navigation-diagnostic.json",json);return json;
            }
            finally{foreach(var other in others)if(other!=null&&other.isActiveAndEnabled)other.AddData();}
        }

        public static string Audit()
        {
            Directory.CreateDirectory(Temp);
            var paths = HouseSources.Concat(TowerSources).Concat(BridgeSources).Concat(TreeSources).Concat(GrassSources).Concat(LeafSources).Concat(RootSources)
                .Concat(new[] { Lantern, Architecture + "Bld_Floor/EA_Bld_Wood_Floor_01a_PRE.prefab", Architecture + "Wooden Prop/EA_Prop_Boat_Broken_01a_PRE.prefab" }).Distinct().ToArray();
            var records = new List<object>();
            foreach (string path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) throw new IOException("Missing asset: " + path);
                Bounds bounds = BoundsOf(prefab);
                records.Add(new { path, size = V(bounds.size), center = V(bounds.center), colliders = prefab.GetComponentsInChildren<Collider>(true).Length,
                    materials = prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct()
                        .Select(m => new { m.name, shader = m.shader.name, shaderError = ShaderUtil.ShaderHasError(m.shader), texture = AssetDatabase.GetAssetPath(m.mainTexture) }).ToArray() });
            }
            var previous = SceneManager.GetActiveScene();
            var lighting = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(lighting);
            var preview = EditorSceneManager.NewPreviewScene();
            var sheet = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.6f, .6f, .6f);
                var cameraObject = new GameObject("Preview", typeof(Camera)); SceneManager.MoveGameObjectToScene(cameraObject, preview);
                var camera = cameraObject.GetComponent<Camera>(); camera.scene = preview; camera.backgroundColor = new Color(.10f, .13f, .13f);
                camera.clearFlags = CameraClearFlags.SolidColor; camera.farClipPlane = 1000; camera.fieldOfView = 38;
                var lightObject = new GameObject("PreviewSun", typeof(Light)); SceneManager.MoveGameObjectToScene(lightObject, preview);
                var light = lightObject.GetComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.5f;
                light.transform.rotation = Quaternion.Euler(40, -30, 0); RenderSettings.sun = light;
                var selected = HouseSources.Concat(TowerSources).Concat(BridgeSources.Take(1)).Concat(TreeSources).Concat(GrassSources.Take(1)).Concat(new[] { Lantern, Architecture + "Wooden Prop/EA_Prop_Boat_Broken_01a_PRE.prefab" }).Take(12).ToArray();
                for (int i = 0; i < selected.Length; i++)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(selected[i]), preview);
                    var bounds = BoundsOf(instance);
                    camera.transform.position = bounds.center + new Vector3(.8f, .4f, -1).normalized * bounds.extents.magnitude * 3.4f;
                    camera.transform.LookAt(bounds.center);
                    var frame = Frame(camera, 320, 240); sheet.SetPixels((i % 4) * 320, (2 - i / 4) * 240, 320, 240, frame.GetPixels());
                    Object.DestroyImmediate(frame); Object.DestroyImmediate(instance);
                }
                sheet.Apply(); File.WriteAllBytes(Temp + "/asset-sheet.png", sheet.EncodeToPNG());
                File.WriteAllText(Temp + "/asset-sheet-order.json", JsonConvert.SerializeObject(selected, Formatting.Indented));
            }
            finally
            {
                Object.DestroyImmediate(sheet); EditorSceneManager.ClosePreviewScene(preview);
                SceneManager.SetActiveScene(previous); EditorSceneManager.CloseScene(lighting, true);
            }
            var json = JsonConvert.SerializeObject(records, Formatting.Indented); File.WriteAllText(Temp + "/asset-audit.json", json);
            return "Inspected " + paths.Length + " source prefabs. " + Temp + "/asset-audit.json";
        }

        private static object V(Vector3 v) => new { x = v.x, y = v.y, z = v.z };
        private static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("No renderer: " + go.name);
            var result = renderers[0].bounds; foreach (var renderer in renderers.Skip(1)) result.Encapsulate(renderer.bounds); return result;
        }
        private static Texture2D Frame(Camera camera, int width, int height)
        {
            var hdr = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active; var target = camera.targetTexture; var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = hdr; camera.Render(); bool srgb = GL.sRGBWrite;
                try { GL.sRGBWrite = true; Graphics.Blit(hdr, ldr); } finally { GL.sRGBWrite = srgb; }
                RenderTexture.active = ldr; texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply(); return texture;
            }
            finally
            {
                camera.targetTexture = target; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr);
            }
        }
    }
}
