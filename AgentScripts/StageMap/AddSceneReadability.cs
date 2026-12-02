using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class AddSceneReadability
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Map = "StageMap_SleepingWoods_C";
        private const string AssetsRoot = "Assets/06.Materials/StageMap/ReadabilityLighting";
        private const string Reports = "Docs/StageMap/Builds/ReadabilityLighting";
        private const string Temporary = "Temp/StageMap/ReadabilityLighting";
        private const string GroupPath = Map + "/08_Atmosphere/ReadabilityLighting";
        private static readonly Vector4[] Plateaus = {
            new Vector4(-25,8,8,2.2f), new Vector4(25,14,7,2.4f), new Vector4(-23,-22,7,2),
            new Vector4(22,-24,8,2.5f), new Vector4(-25,31,6.5f,4.5f)
        };
        private static readonly Vector3[] Phases = {new Vector3(0.4f,1.9f,3.1f),new Vector3(2.2f,0.7f,5),new Vector3(4.1f,2.6f,1.2f),new Vector3(1.3f,4.4f,0.3f),new Vector3(5.3f,3.3f,2.4f)};
        // Plateau index, outgoing direction, run, destination plateau (-1 = ground).
        private static readonly Vector4[] Ramps = {
            new Vector4(0,-45,11,-1),new Vector4(0,160,9,-1),new Vector4(1,180,10,-1),new Vector4(1,-45,10,-1),
            new Vector4(2,0,10,-1),new Vector4(2,90,11,-1),new Vector4(3,135,11,-1),new Vector4(3,0,11,-1),new Vector4(4,-90,8.5f,0)
        };

        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Expected C scene.");
        }
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value,out var color); return color; }
        private static MeshRenderer Ground() => GameObject.Find(Map + "/01_Terrain_and_Ramps").GetComponentsInChildren<MeshRenderer>().Single(r=>r.name.Contains("ContinuousGround"));
        private static Light Fill() => GameObject.Find(Map + "/08_Atmosphere/Atmosphere_ReadabilityFill").GetComponent<Light>();
        private static string Hierarchy(Transform t) => t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;

        public static string Prepare()
        {
            Guard(); Directory.CreateDirectory(Reports); Directory.CreateDirectory(Temporary);
            if (File.Exists(Temporary+"/baseline.json")) throw new IOException("Baseline already exists; do not overwrite.");
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),Temporary+"/C-before-readability-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true)) throw new IOException("Backup failed.");
            File.WriteAllText(Temporary+"/baseline.json",Contract());
            var files=new SortedDictionary<string,string>();
            using(var hash=SHA256.Create())
            {
                foreach(string folder in new[]{"Assets/02.Scripts","Assets/06.Materials/StageMap","Assets/05.Models/StageMap","Assets/11.DataTables/StageMap","Assets/Settings"})
                foreach(string path in Directory.GetFiles(folder,"*",SearchOption.AllDirectories))
                    files[path.Replace('\\','/')]=BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
            }
            File.WriteAllText(Temporary+"/files.json",Newtonsoft.Json.JsonConvert.SerializeObject(files));
            var fill=Fill();
            File.WriteAllText(Reports+"/before-settings.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{fill.intensity,color=fill.color.ToString("R"),rotation=fill.transform.eulerAngles.ToString("R"),ground=AssetDatabase.GetAssetPath(Ground().sharedMaterial)}));
            return Capture("before");
        }

        public static string Apply()
        {
            Guard();
            if(!File.Exists(Temporary+"/baseline.json"))throw new IOException("Prepare first.");
            if(GameObject.Find(GroupPath)!=null)throw new IOException("Readability group already exists.");
            if(!AssetDatabase.IsValidFolder(AssetsRoot))AssetDatabase.CreateFolder("Assets/06.Materials/StageMap","ReadabilityLighting");
            BuildEdgeMask(); BuildGroundShader();
            var material=new Material(Ground().sharedMaterial){name="C_TerrainReadability"};
            material.shader=Shader.Find("Team05/StageMap/TerrainReadability");
            material.SetTexture("_TerrainEdgeMask",AssetDatabase.LoadAssetAtPath<Texture2D>(AssetsRoot+"/C_TerrainEdgeMask.png"));
            material.SetVector("_TerrainMaskRect",new Vector4(-48,-48,96,96));
            material.SetColor("_TerrainEdgeColor",Hex("83B2B5"));
            material.SetFloat("_TerrainEdgeStrength",0.09f); material.SetFloat("_SlopeContrast",0.2f);material.SetFloat("_RaisedSurfaceLift",0.018f);
            AssetDatabase.CreateAsset(material,AssetsRoot+"/C_TerrainReadability.mat");
            Undo.RecordObject(Ground(),"C terrain edge readability"); Ground().sharedMaterial=material;
            var fill=Fill(); Undo.RecordObject(fill,"C broad form fill");Undo.RecordObject(fill.transform,"C broad form fill angle");
            fill.color=Hex("B4CCD2");fill.intensity=0.48f;fill.transform.rotation=Quaternion.Euler(35,145,0);
            var group=new GameObject("ReadabilityLighting");group.transform.SetParent(GameObject.Find(Map+"/08_Atmosphere").transform,false);
            Undo.RegisterCreatedObjectUndo(group,"C readability lights");
            var rim=new GameObject("Canopy_Rim");rim.transform.SetParent(group.transform,false);rim.transform.rotation=Quaternion.Euler(22,55,0);
            var light=rim.AddComponent<Light>();light.type=LightType.Directional;light.color=Hex("86B8C3");light.intensity=0.2f;light.shadows=LightShadows.None;
            Spot(group.transform,"Rock_WestFill",new Vector3(-17,8,-2),new Vector3(-14,1,6),Hex("B5D0D6"),12,24,110);
            Spot(group.transform,"Rock_EastFill",new Vector3(12,9,-15),new Vector3(14,1,-2),Hex("99C6CB"),10,23,110);
            Spot(group.transform,"Tree_LandmarkFill",new Vector3(12,13,22),new Vector3(9,7,39),Hex("A0C9CC"),18,32,105);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Review();
        }

        private static void Spot(Transform parent,string name,Vector3 position,Vector3 target,Color color,float intensity,float range,float angle)
        {
            var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.position=position;obj.transform.LookAt(target);
            var light=obj.AddComponent<Light>();light.type=LightType.Spot;light.color=color;light.intensity=intensity;light.range=range;
            light.spotAngle=angle;light.innerSpotAngle=angle*0.65f;light.shadows=LightShadows.None;
        }

        private static float Smooth(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
        private static Vector2 Center(Vector4 p)=>new Vector2(p.x,p.y);
        private static Vector2 Direction(Vector4 r)=>new Vector2(Mathf.Cos(r.y*Mathf.Deg2Rad),Mathf.Sin(r.y*Mathf.Deg2Rad));
        private static float RampDistance(Vector4 ramp,Vector2 p)
        {
            var plateau=Plateaus[(int)ramp.x];var dir=Direction(ramp);var a=Center(plateau)+dir*plateau.z;
            return Vector2.Distance(p,a+dir*Mathf.Clamp(Vector2.Dot(p-a,dir),-2,ramp.z));
        }

        private static void BuildEdgeMask()
        {
            // Matches BuildSleepingWoodsC's five plateau outlines and nine 7 m wide ramps.
            var anchors=GameObject.Find(Map+"/07_Layout_Anchors").transform;
            for(int i=0;i<Plateaus.Length;i++)
            {
                string id=i==4?"H1":"P"+(i+1);
                var anchor=anchors.Cast<Transform>().First(t=>t.name.StartsWith(id+"_Top_"));
                if(Vector2.Distance(new Vector2(anchor.position.x,anchor.position.z),Center(Plateaus[i]))>0.05f)throw new IOException("C layout moved; regenerate mask data first: "+id);
            }
            const int size=512;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,false,true);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                var point=new Vector2((x+0.5f)/size*96-48,(y+0.5f)/size*96-48);
                float ridge=0,rampSides=0,raised=0;
                for(int i=0;i<Plateaus.Length;i++)
                {
                    var plateau=Plateaus[i];var delta=point-Center(plateau);float angle=Mathf.Atan2(delta.y,delta.x);var phase=Phases[i];
                    float radius=plateau.z*(1+0.06f*(0.6f*Mathf.Sin(2*angle+phase.x)+0.3f*Mathf.Sin(3*angle+phase.y)+0.1f*Mathf.Sin(5*angle+phase.z)));
                    float edge=delta.magnitude-radius;
                    float band=1-Smooth(0.18f,0.65f,Mathf.Abs(edge+0.25f));
                    foreach(var ramp in Ramps.Where(r=>(int)r.x==i||(int)r.w==i))band*=Smooth(3.35f,4.1f,RampDistance(ramp,point));
                    ridge=Mathf.Max(ridge,band);raised=Mathf.Max(raised,1-Smooth(0.2f,0.9f,edge));
                }
                foreach(var ramp in Ramps)
                {
                    var plateau=Plateaus[(int)ramp.x];var direction=Direction(ramp);var delta=point-(Center(plateau)+direction*plateau.z);
                    float along=Vector2.Dot(delta,direction),across=Mathf.Abs(direction.x*delta.y-direction.y*delta.x);
                    float length=Smooth(-2.5f,-0.5f,along)*(1-Smooth(ramp.z-0.8f,ramp.z+0.8f,along));
                    rampSides=Mathf.Max(rampSides,(1-Smooth(0.12f,0.5f,Mathf.Abs(across-3.15f)))*length);
                    raised=Mathf.Max(raised,(1-Smooth(3.5f,4,across))*length);
                }
                pixels[y*size+x]=new Color(ridge,rampSides,raised);
            }
            texture.SetPixels(pixels);texture.Apply();string path=AssetsRoot+"/C_TerrainEdgeMask.png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
            importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }

        private static void BuildGroundShader()
        {
            string source=File.ReadAllText("Assets/06.Materials/StageMap/BioluminescentForest/FungalGround.shader");
            string[] markers={"Shader \"Team05/StageMap/FungalGround\"","        _Cutoff(","        TEXTURE2D(_BaseMap);","            half _Cutoff;","                color += _EmissionColor.rgb;"};
            foreach(string marker in markers)if(!source.Contains(marker))throw new IOException("Ground shader changed: "+marker);
            source=source.Replace(markers[0],"Shader \"Team05/StageMap/TerrainReadability\"");
            source=source.Replace(markers[1],@"        _TerrainEdgeMask(""C Terrain Edge Mask (Linear RGB)"", 2D) = ""black"" {}
        _TerrainMaskRect(""World XZ Mask Origin / Size"", Vector) = (-48,-48,96,96)
        _TerrainEdgeColor(""Terrain Edge Moss Color"", Color) = (0.51,0.70,0.71,1)
        _TerrainEdgeStrength(""Terrain Edge Accent"", Range(0,0.3)) = 0.09
        _SlopeContrast(""Steep Slope Contrast"", Range(0,0.5)) = 0.2
        _RaisedSurfaceLift(""Raised Surface Lift"", Range(0,0.1)) = 0.018
"+markers[1]);
            source=source.Replace(markers[2],"        TEXTURE2D(_TerrainEdgeMask); SAMPLER(sampler_TerrainEdgeMask);\n"+markers[2]);
            source=source.Replace(markers[3],"            float4 _TerrainMaskRect;\n            half4 _TerrainEdgeColor;\n            half _TerrainEdgeStrength, _SlopeContrast, _RaisedSurfaceLift;\n"+markers[3]);
            source=source.Replace(markers[4],@"                half3 terrain = SAMPLE_TEXTURE2D(_TerrainEdgeMask, sampler_TerrainEdgeMask, (input.positionWS.xz - _TerrainMaskRect.xy) / _TerrainMaskRect.zw).rgb;
                half topFacing = smoothstep(0.65, 0.97, normal.y);
                half steepFacing = 1 - smoothstep(0.45, 0.85, normal.y);
                color *= 1 - terrain.b * steepFacing * _SlopeContrast;
                color += _TerrainEdgeColor.rgb * _TerrainEdgeStrength * max(terrain.r * 0.65, terrain.g) * lerp(0.5, 1.0, topFacing);
                color += _TerrainEdgeColor.rgb * _RaisedSurfaceLift * terrain.b * topFacing;
"+markers[4]);
            string path=AssetsRoot+"/TerrainReadability.shader";File.WriteAllText(path,source);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }

        private static string Contract()
        {
            var fill=Fill();var ground=Ground();
            var components=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true))
                .Where(c=>c is Transform||c is MeshFilter||c is Collider||c is Renderer||c is Light||c is Volume)
                .Where(c=>c!=ground&&c!=fill&&c!=fill.transform&&!(c is ParticleSystemRenderer)&&!Hierarchy(c.transform).StartsWith(GroupPath))
                .OrderBy(c=>c.GetInstanceID()).Select(c=>new{id=c.GetInstanceID(),data=c is Transform t
                    ?Newtonsoft.Json.JsonConvert.SerializeObject(new{t.name,position=t.localPosition.ToString("R"),rotation=t.localRotation.ToString("R"),scale=t.localScale.ToString("R"),parent=t.parent==null?0:t.parent.GetInstanceID(),t.gameObject.activeSelf})
                    :EditorJsonUtility.ToJson(c)}).ToArray();
            var environment=new{sky=AssetDatabase.GetAssetPath(RenderSettings.skybox),RenderSettings.fog,fogMode=RenderSettings.fogMode.ToString(),fogColor=RenderSettings.fogColor.ToString("R"),RenderSettings.fogStartDistance,RenderSettings.fogEndDistance,ambientSky=RenderSettings.ambientSkyColor.ToString("R"),ambientEquator=RenderSettings.ambientEquatorColor.ToString("R"),ambientGround=RenderSettings.ambientGroundColor.ToString("R")};
            return Newtonsoft.Json.JsonConvert.SerializeObject(new{components,environment});
        }

        public static string FixAdditionalLighting()
        {
            Guard();
            string original=File.ReadAllText("Assets/06.Materials/StageMap/RoR2Study/StageStylized.shader");
            string env=WithClusteredLights(original).Replace("Shader \"Team05/StageMap/StylizedRamp\"","Shader \"Team05/StageMap/ReadabilityStylized\"");
            string environmentPath=AssetsRoot+"/ReadabilityStylized.shader";
            File.WriteAllText(environmentPath,env);AssetDatabase.ImportAsset(environmentPath,ImportAssetOptions.ForceSynchronousImport);
            string groundPath=AssetsRoot+"/TerrainReadability.shader";
            File.WriteAllText(groundPath,WithClusteredLights(File.ReadAllText(groundPath)));AssetDatabase.ImportAsset(groundPath,ImportAssetOptions.ForceSynchronousImport);
            var shader=Shader.Find("Team05/StageMap/ReadabilityStylized");
            var materials=new Dictionary<Material,Material>();var renderers=new List<int>();int slots=0;
            foreach(var renderer in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)))
            {
                string path=Hierarchy(renderer.transform);
                if(path.Contains("09_MapPreview_Player")||renderer.transform.root.name=="Capsule")continue;
                var assigned=renderer.sharedMaterials;bool changed=false;
                for(int i=0;i<assigned.Length;i++)
                {
                    var source=assigned[i];if(source==null||source.shader.name!="Team05/StageMap/StylizedRamp")continue;
                    if(!materials.TryGetValue(source,out var copy))
                    {
                        string sourceGuid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
                        string name=new string(source.name.Take(28).Select(c=>char.IsLetterOrDigit(c)||c=='_'?c:'_').ToArray());
                        copy=new Material(source){name="C_Readable_"+name,shader=shader};
                        AssetDatabase.CreateAsset(copy,AssetsRoot+"/"+copy.name+"_"+sourceGuid.Substring(0,8)+".mat");materials.Add(source,copy);
                    }
                    assigned[i]=copy;changed=true;slots++;
                }
                if(changed)
                {
                    renderers.Add(renderer.GetInstanceID());Undo.RecordObject(renderer,"C clustered light response");renderer.sharedMaterials=assigned;
                    if(PrefabUtility.IsPartOfPrefabInstance(renderer))PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }
            File.WriteAllText(Temporary+"/renderer-changes.json",Newtonsoft.Json.JsonConvert.SerializeObject(renderers));
            File.WriteAllText(Reports+"/lighting-fix.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{convertedSlots=slots,clonedMaterials=materials.Count,reason="URP clustered additional directional and punctual light loop support",commonShaderUnchanged=true},Newtonsoft.Json.Formatting.Indented));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Review();
        }

        private static string WithClusteredLights(string source)
        {
            if(source.Contains("// C clustered light support"))return source;
            const string pragma="            #pragma multi_compile _ _ADDITIONAL_LIGHTS";
            if(!source.Contains(pragma))throw new IOException("Additional light variant marker missing.");
            source=source.Replace(pragma,pragma+"\n            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP");
            int start=source.IndexOf("                #if defined(_ADDITIONAL_LIGHTS)",StringComparison.Ordinal);
            if(start<0)throw new IOException("Additional light loop marker missing.");
            int end=source.IndexOf("                #endif",start,StringComparison.Ordinal)+"                #endif".Length;
            if(start<0||end<start)throw new IOException("Additional light loop marker missing.");
            string loop=@"                // C clustered light support: URP's official directional + LIGHT_LOOP_BEGIN path.
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint lightIndex = 0u; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                        {
                            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                            Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1));
                            half ndotl = saturate(dot(normal, light.direction));
                            half lit = lerp(ndotl, smoothstep(0.1,0.6,ndotl), 0.35);
                            color += albedo * light.color * lit * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                        }
                    #endif
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1));
                        half ndotl = saturate(dot(normal, light.direction));
                        half lit = lerp(ndotl, smoothstep(0.1,0.6,ndotl), 0.35);
                        color += albedo * light.color * lit * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                    LIGHT_LOOP_END
                #endif";
            return source.Substring(0,start)+loop+source.Substring(end);
        }

        public static string DiagnoseChanges()
        {
            var before=JObject.Parse(File.ReadAllText(Temporary+"/baseline.json"));var after=JObject.Parse(Contract());var rows=new List<object>();
            foreach(var row in before["components"])
            {
                int id=(int)row["id"];var current=after["components"].FirstOrDefault(c=>(int)c["id"]==id);
                if(current==null||JToken.DeepEquals(row,current))continue;
                var a=JObject.Parse((string)row["data"]);var b=JObject.Parse((string)current["data"]);
                var fields=a.Properties().Where(p=>!JToken.DeepEquals(p.Value,b[p.Name])).Select(p=>new{p.Name,before=p.Value.ToString().Substring(0,Math.Min(160,p.Value.ToString().Length)),after=b[p.Name]?.ToString().Substring(0,Math.Min(160,b[p.Name].ToString().Length))}).ToArray();
                var obj=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).FirstOrDefault(c=>c.GetInstanceID()==id);
                rows.Add(new{id,type=obj?.GetType().Name,path=obj==null?null:Hierarchy(obj.transform),fields});
                if(rows.Count>=6)break;
            }
            return Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented);
        }

        public static string Tune()
        {
            Guard();var fill=Fill();fill.intensity=0.7f;fill.color=Hex("C0D0D5");fill.transform.rotation=Quaternion.Euler(30,300,0);
            var root=GameObject.Find(GroupPath).transform;
            root.Find("Canopy_Rim").GetComponent<Light>().intensity=0.3f;
            root.Find("Rock_WestFill").GetComponent<Light>().intensity=20;
            root.Find("Rock_EastFill").GetComponent<Light>().intensity=18;
            root.Find("Tree_LandmarkFill").GetComponent<Light>().intensity=26;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return Review();
        }

        public static string VerifyLightResponse()
        {
            Guard();var fill=Fill();var group=GameObject.Find(GroupPath);
            var camera=Camera.main;var position=camera.transform.position;var rotation=camera.transform.rotation;
            bool ortho=camera.orthographic;float fov=camera.fieldOfView;var color=fill.color;float intensity=fill.intensity;var fillRotation=fill.transform.rotation;
            try
            {
                camera.orthographic=false;camera.fieldOfView=60;camera.transform.position=new Vector3(-7,3,0);camera.transform.LookAt(new Vector3(-14,1,6));
                SaveFrame(camera,Reports+"/light-response-on.png");
                group.SetActive(false);fill.color=Hex("6E9EA9");fill.intensity=0.1f;fill.transform.rotation=Quaternion.Euler(64,145,0);
                SaveFrame(camera,Reports+"/light-response-control.png");
            }
            finally
            {
                group.SetActive(true);fill.color=color;fill.intensity=intensity;fill.transform.rotation=fillRotation;
                camera.transform.SetPositionAndRotation(position,rotation);camera.orthographic=ortho;camera.fieldOfView=fov;
            }
            double Mean(string path)
            {
                var image=new Texture2D(2,2);image.LoadImage(File.ReadAllBytes(path));
                try
                {
                    double sum=0;int count=0;
                    for(int y=370;y<500;y++)for(int x=740;x<850;x++)
                    {
                        var c=image.GetPixel(x,y);sum+=c.r*0.2126+c.g*0.7152+c.b*0.0722;count++;
                    }
                    return sum/count;
                }
                finally{Object.DestroyImmediate(image);}
            }
            double on=Mean(Reports+"/light-response-on.png"),control=Mean(Reports+"/light-response-control.png");
            var report=new{sameShadersMaterialsAndCamera=true,changedOnlyAddedLightsAndExistingFill=true,rockFaceSrgbLuminanceWithLights=on,rockFaceSrgbLuminanceControl=control,brightened=on>control,ratio=on/Math.Max(control,0.00001)};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Reports+"/light-response.json",json);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return json;
        }

        public static string Review(){Capture("after");EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return Validate();}
        public static string Validate()
        {
            Guard();var material=Ground().sharedMaterial;
            var before=JObject.Parse(File.ReadAllText(Temporary+"/baseline.json"));var after=JObject.Parse(Contract());
            var allowed=File.Exists(Temporary+"/renderer-changes.json")?JArray.Parse(File.ReadAllText(Temporary+"/renderer-changes.json")).Values<int>().ToHashSet():new HashSet<int>();
            var componentFailures=new List<int>();
            foreach(var row in before["components"])
            {
                int id=(int)row["id"];var current=after["components"].FirstOrDefault(c=>(int)c["id"]==id);
                if(current==null){componentFailures.Add(id);continue;}
                if(allowed.Contains(id))
                {
                    var a=JObject.Parse((string)row["data"]);var b=JObject.Parse((string)current["data"]);
                    foreach(var property in a.Descendants().OfType<JProperty>().Where(p=>p.Name=="m_Materials").ToArray())property.Remove();
                    foreach(var property in b.Descendants().OfType<JProperty>().Where(p=>p.Name=="m_Materials").ToArray())property.Remove();
                    if(!JToken.DeepEquals(a,b))componentFailures.Add(id);
                }
                else if(!JToken.DeepEquals(row,current))componentFailures.Add(id);
            }
            var hashes=JObject.Parse(File.ReadAllText(Temporary+"/files.json"));var changed=new List<string>();
            using(var hash=SHA256.Create())foreach(var file in hashes.Properties())
            {
                if(!File.Exists(file.Name)||BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(file.Name)))!=(string)file.Value)changed.Add(file.Name);
            }
            var lights=GameObject.Find(GroupPath).GetComponentsInChildren<Light>();
            var shaders=AssetDatabase.FindAssets("t:Shader",new[]{AssetsRoot}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Shader>);
            var report=new{scene=ScenePath,existingGeometryCharacterMaterialsOtherLightsFogAndSkyUnchanged=componentFailures.Count==0&&JToken.DeepEquals(before["environment"],after["environment"]),componentFailures,allowedEnvironmentMaterialBindingChanges=allowed.Count,changedExistingAssetFiles=changed,
                addedLights=lights.Select(l=>new{l.name,type=l.type.ToString(),l.intensity,l.range,shadows=l.shadows.ToString()}).ToArray(),fillIntensity=Fill().intensity,
                groundMaterial=AssetDatabase.GetAssetPath(material),newColliders=GameObject.Find(GroupPath).GetComponentsInChildren<Collider>().Length,
                shaderErrors=shaders.SelectMany(ShaderUtil.GetShaderMessages).Where(m=>m.severity.ToString()=="Error").Select(m=>m.message).ToArray(),saved=!SceneManager.GetActiveScene().isDirty};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Reports+"/validation.json",json);return json;
        }
        public static string CapturePlay(){if(!Application.isPlaying)throw new InvalidOperationException("Play only");SaveFrame(Camera.main,Reports+"/play.png");return Reports+"/play.png";}

        private static string Capture(string prefix)
        {
            Guard();var camera=Camera.main;var position=camera.transform.position;var rotation=camera.transform.rotation;
            bool ortho=camera.orthographic;float fov=camera.fieldOfView,size=camera.orthographicSize;
            try
            {
                camera.orthographic=false;camera.fieldOfView=60;
                camera.transform.SetPositionAndRotation(new Vector3(0.85f,3.08f,-36.8f),Quaternion.Euler(10,0,0));SaveFrame(camera,Reports+"/"+prefix+"-start.png");
                camera.transform.position=new Vector3(-24,3.5f,-15);camera.transform.LookAt(new Vector3(-37,12,26));SaveFrame(camera,Reports+"/"+prefix+"-forest.png");
                camera.transform.position=new Vector3(-7,3,0);camera.transform.LookAt(new Vector3(-14,1,6));SaveFrame(camera,Reports+"/"+prefix+"-rocks.png");
                camera.transform.position=new Vector3(4,7,-27);camera.transform.LookAt(new Vector3(18,1.5f,-18));SaveFrame(camera,Reports+"/"+prefix+"-ramp.png");
                camera.orthographic=true;camera.orthographicSize=53;camera.transform.position=new Vector3(0,102,-76);camera.transform.LookAt(new Vector3(0,0,4));SaveFrame(camera,Reports+"/"+prefix+"-overview.png");
            }
            finally{camera.transform.SetPositionAndRotation(position,rotation);camera.orthographic=ortho;camera.fieldOfView=fov;camera.orthographicSize=size;}
            return Reports+"/"+prefix+"-*.png";
        }
        private static void SaveFrame(Camera camera,string path)
        {
            var hdr=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);
            var ldr=RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var target=camera.targetTexture;var active=RenderTexture.active;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
            try{camera.targetTexture=hdr;camera.Render();bool srgb=GL.sRGBWrite;try{GL.sRGBWrite=true;Graphics.Blit(hdr,ldr);}finally{GL.sRGBWrite=srgb;}RenderTexture.active=ldr;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(hdr);RenderTexture.ReleaseTemporary(ldr);Object.DestroyImmediate(image);}
        }
    }
}
