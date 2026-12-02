using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class ConfigureReadableDarkMode
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Temporary = "Temp/StageMap/ReadableDarkMode";
        private const string Reports = "Docs/StageMap/Builds/TeamPlayer/ReadableDarkMode";
        private static ModeCameraEffect Effect() => Camera.main.GetComponent<ModeCameraEffect>();
        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("C scene in Edit Mode only.");
        }

        public static string Prepare()
        {
            Guard(); Directory.CreateDirectory(Temporary); Directory.CreateDirectory(Reports);
            if (File.Exists(Temporary+"/baseline.json")) throw new IOException("Baseline already exists.");
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),Temporary+"/C-before-readable-dark-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true)) throw new IOException("Scene copy failed.");
            File.WriteAllText(Temporary+"/baseline.json",Contract());
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            File.WriteAllText(Reports+"/before-looks.json", "{\"light\":"+JsonUtility.ToJson(typeof(ModeCameraEffect).GetField("_lightLook",flags).GetValue(Effect()))+",\"dark\":"+JsonUtility.ToJson(typeof(ModeCameraEffect).GetField("_darkLook",flags).GetValue(Effect()))+"}");
            using(var hash=SHA256.Create())
            {
                var files=Directory.GetFiles("Assets/01.Scenes","*.unity",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).Where(p=>p!=ScenePath)
                    .Concat(new[]{"Assets/02.Scripts/Player/PlayerModeController.cs"})
                    .ToDictionary(p=>p,p=>BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p))));
                File.WriteAllText(Temporary+"/files.json",Newtonsoft.Json.JsonConvert.SerializeObject(files));
            }
            return "Saved C scene copy and original looks; ready for serialized per-scene parameters.";
        }

        public static string Apply()
        {
            Guard(); if(!File.Exists(Temporary+"/baseline.json"))throw new IOException("Prepare first.");
            var effect=Effect(); Undo.RecordObject(effect,"C readable dark mode");
            var serialized=new SerializedObject(effect);var light=serialized.FindProperty("_lightLook");var dark=serialized.FindProperty("_darkLook");
            if(light==null||dark==null)throw new InvalidOperationException("Wait for the serialized-look script to compile.");
            dark.FindPropertyRelative("postExposure").floatValue=light.FindPropertyRelative("postExposure").floatValue;
            dark.FindPropertyRelative("contrast").floatValue=light.FindPropertyRelative("contrast").floatValue;
            dark.FindPropertyRelative("saturation").floatValue=0;
            dark.FindPropertyRelative("colorFilter").colorValue=Color.white;
            dark.FindPropertyRelative("vignetteIntensity").floatValue=light.FindPropertyRelative("vignetteIntensity").floatValue;
            dark.FindPropertyRelative("bloomIntensity").floatValue=0.75f;
            dark.FindPropertyRelative("bloomTint").colorValue=new Color(0.82f,0.83f,1);
            var mode=Object.FindObjectsByType<PlayerModeController>(FindObjectsSortMode.None).Single(m=>m.gameObject.scene.path==ScenePath);
            serialized.FindProperty("_playerMode").objectReferenceValue=mode;
            serialized.ApplyModifiedProperties();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Validate();
        }

        private static string Contract()
        {
            var effect=Effect();
            var rows=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true))
                .Where(c=>c!=null&&c!=effect&&!(c is ParticleSystem)&&!(c is ParticleSystemRenderer))
                .OrderBy(c=>c.GetInstanceID()).Select(c=>new{id=c.GetInstanceID(),data=EditorJsonUtility.ToJson(c)}).ToArray();
            return Newtonsoft.Json.JsonConvert.SerializeObject(rows);
        }

        public static string Validate()
        {
            Guard(); var serialized=new SerializedObject(Effect());var light=serialized.FindProperty("_lightLook");var dark=serialized.FindProperty("_darkLook");
            var changed=new List<string>();var hashes=JObject.Parse(File.ReadAllText(Temporary+"/files.json"));
            using(var hash=SHA256.Create())foreach(var file in hashes.Properties())if(BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(file.Name)))!=(string)file.Value)changed.Add(file.Name);
            var report=new{scene=ScenePath,onlyModeEffectComponentChanged=Contract()==File.ReadAllText(Temporary+"/baseline.json"),changedOtherSceneAndInputFiles=changed,
                lightExposure=light.FindPropertyRelative("postExposure").floatValue,darkExposure=dark.FindPropertyRelative("postExposure").floatValue,
                darkColorFilter=dark.FindPropertyRelative("colorFilter").colorValue.ToString(),darkVignette=dark.FindPropertyRelative("vignetteIntensity").floatValue,
                targetAssigned=serialized.FindProperty("_playerMode").objectReferenceValue!=null,saved=!SceneManager.GetActiveScene().isDirty};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Reports+"/validation.json",json);return json;
        }

        public static async Task<string> VerifyPlay()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play only.");
            var mode=Object.FindObjectsByType<PlayerModeController>(FindObjectsSortMode.None).Single(m=>m.gameObject.scene.path==ScenePath);
            bool runBackground=Application.runInBackground;var editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;var background=InputSystem.settings.backgroundBehavior;var previous=Keyboard.current;
            Application.runInBackground=true;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>("ReadableDarkModeCheck");var checks=new List<object>();bool passed=true;
            try
            {
                await Task.Delay(150);SaveModeFrame(mode.CurrentMode);
                foreach(var key in new[]{Key.LeftShift,Key.RightShift})
                {
                    var before=mode.CurrentMode;InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));await Task.Delay(100);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(450);
                    var profile=Camera.main.GetComponent<Volume>().sharedProfile;profile.TryGet<ColorAdjustments>(out var colors);profile.TryGet<Vignette>(out var vignette);
                    var filter=colors.colorFilter.value;
                    bool switched=before!=mode.CurrentMode;bool visible=Mathf.Abs(colors.postExposure.value-0.6f)<0.01f&&Mathf.Min(filter.r,filter.g,filter.b)>0.85f&&vignette.intensity.value<=0.15f;
                    passed&=switched&&visible&&Mathf.Approximately(Time.timeScale,1);
                    checks.Add(new{key=key.ToString(),mode=mode.CurrentMode.ToString(),switched,exposure=colors.postExposure.value,filter=colors.colorFilter.value.ToString(),vignette=vignette.intensity.value,timeScale=Time.timeScale});
                    SaveModeFrame(mode.CurrentMode);
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);if(previous!=null&&previous.added)previous.MakeCurrent();InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;InputSystem.settings.backgroundBehavior=background;Application.runInBackground=runBackground;
            }
            double Mean(string name)
            {
                var image=new Texture2D(2,2);image.LoadImage(File.ReadAllBytes(Reports+"/"+name+".png"));
                try{double sum=0;int count=0;for(int y=100;y<500;y+=4)for(int x=160;x<1440;x+=4){var c=image.GetPixel(x,y);sum+=c.r*0.2126+c.g*0.7152+c.b*0.0722;count++;}return sum/count;}finally{Object.DestroyImmediate(image);}
            }
            double lightMean=Mean("light"),darkMean=Mean("dark");
            var report=new{passed,checks,lightGroundSrgbMean=lightMean,darkGroundSrgbMean=darkMean,darkToLightRatio=darkMean/lightMean,sceneGroundNotBlackened=darkMean>=lightMean*0.9};
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Reports+"/play-verification.json",json);return json;
        }

        private static void SaveModeFrame(PlayerMode mode)
        {
            var camera=Camera.main;var hdr=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);var ldr=RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var target=camera.targetTexture;var active=RenderTexture.active;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
            try{camera.targetTexture=hdr;camera.Render();bool srgb=GL.sRGBWrite;try{GL.sRGBWrite=true;Graphics.Blit(hdr,ldr);}finally{GL.sRGBWrite=srgb;}RenderTexture.active=ldr;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(Reports+"/"+mode.ToString().ToLowerInvariant()+".png",image.EncodeToPNG());}
            finally{camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(hdr);RenderTexture.ReleaseTemporary(ldr);Object.DestroyImmediate(image);}
        }
    }
}
