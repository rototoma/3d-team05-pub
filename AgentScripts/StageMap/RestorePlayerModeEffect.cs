using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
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
    public static class RestorePlayerModeEffect
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string Reports = "Docs/StageMap/Builds/TeamPlayer/ModeSwitch";
        private const string Temporary = "Temp/StageMap/TeamPlayer/ModeSwitch";

        private static PlayerModeController Mode() => GameObject.Find("Player").GetComponent<PlayerModeController>();
        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("C scene in Edit Mode only.");
        }

        public static string Apply()
        {
            Guard(); Directory.CreateDirectory(Temporary); Directory.CreateDirectory(Reports);
            if (Camera.main.GetComponent<ModeCameraEffect>() != null) throw new IOException("Mode effect already attached; inspect before changing.");
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Temporary + "/C-before-mode-effect-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true)) throw new IOException("Backup failed.");
            File.WriteAllText(Temporary + "/source-script-hash.txt", SourceHash());
            var existingVolumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            var camera = Camera.main;
            var effect = Undo.AddComponent<ModeCameraEffect>(camera.gameObject);
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("_playerMode").objectReferenceValue = Mode();
            serialized.ApplyModifiedProperties();
            var volume = camera.GetComponent<Volume>();
            Undo.RecordObject(volume, "C mode effect volume priority");
            volume.priority = existingVolumes.Length == 0 ? 10 : existingVolumes.Max(v => v.priority) + 10;
            volume.weight = 1; volume.isGlobal = true;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return Validate();
        }

        private static string SourceHash()
        {
            using (var hash = SHA256.Create())
                return string.Join("\n",new[] {"Assets/02.Scripts/Player/PlayerModeController.cs","Assets/02.Scripts/Camera/ModeCameraEffect.cs"}.Select(p => p + ":" + BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p)))));
        }

        public static string Validate()
        {
            Guard(); var effect = Camera.main.GetComponent<ModeCameraEffect>(); var volume = effect.GetComponent<Volume>();
            var target = new SerializedObject(effect).FindProperty("_playerMode").objectReferenceValue;
            var report = new { scene = ScenePath, modeEffectAttached = effect != null && effect.enabled,
                targetAssigned = target == Mode(), volume.priority, volume.weight, volume.isGlobal,
                aboveStageVolume = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).Where(v => v != volume).All(v => v.priority < volume.priority),
                originalTeamScriptsUnchanged = SourceHash() == File.ReadAllText(Temporary + "/source-script-hash.txt"), saved = !SceneManager.GetActiveScene().isDirty };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented); File.WriteAllText(Reports + "/validation.json",json); return json;
        }

        public static string InspectPlay()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            var mode = Mode(); var volume = Camera.main.GetComponent<Volume>(); var profile = volume.sharedProfile;
            profile.TryGet<ColorAdjustments>(out var colors); profile.TryGet<Bloom>(out var bloom); profile.TryGet<Vignette>(out var vignette);
            var action = typeof(PlayerModeController).GetField("_switchAction",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(mode) as InputAction;
            var report = new { mode = mode.CurrentMode.ToString(), actionEnabled = action.enabled,
                shiftBinding = action.bindings.Select(b => b.effectivePath).ToArray(), resolvedControls = action.controls.Select(c => c.path).ToArray(),
                exposure = colors.postExposure.value, contrast = colors.contrast.value, saturation = colors.saturation.value,
                colorFilter = colors.colorFilter.value.ToString("R"), bloom = bloom.intensity.value, vignette = vignette.intensity.value,
                timeScale = Time.timeScale, volume.priority, volume.weight };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Reports + "/play-" + mode.CurrentMode.ToString().ToLowerInvariant() + ".json",json);
            SaveFrame(Camera.main, Reports + "/play-" + mode.CurrentMode.ToString().ToLowerInvariant() + ".png");
            return json;
        }

        public static async Task<string> VerifyShift()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            bool previousBackground = Application.runInBackground;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousBackgroundInput = InputSystem.settings.backgroundBehavior;
            Application.runInBackground = true;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var previous = Keyboard.current; var keyboard = InputSystem.AddDevice<Keyboard>("C_ModeSwitchVerification");
            var checks = new System.Collections.Generic.List<object>(); bool passed = true;
            try
            {
                await Task.Delay(120);
                foreach (var key in new[] { Key.LeftShift, Key.RightShift })
                {
                    var before = Mode().CurrentMode;
                    int frameBefore = Time.frameCount;
                    // Let Unity's next normal Input System update deliver the key to the real component.
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    await Task.Delay(100);
                    bool keySeen = keyboard[key].isPressed;
                    bool shiftSeen = keyboard.shiftKey.isPressed;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Task.Delay(450);
                    var after = Mode().CurrentMode;
                    var profile = Camera.main.GetComponent<Volume>().sharedProfile;
                    profile.TryGet<ColorAdjustments>(out var colors);
                    bool switched = before != after;
                    bool lookMatches = Mathf.Abs(colors.postExposure.value - (after == PlayerMode.Dark ? -1.3f : 0.6f)) < 0.01f;
                    bool timeRestored = Mathf.Approximately(Time.timeScale, 1);
                    checks.Add(new { key = key.ToString(), before = before.ToString(), after = after.ToString(), switched, lookMatches, timeRestored, keySeen, shiftSeen, framesElapsed = Time.frameCount - frameBefore });
                    passed &= switched && lookMatches && timeRestored;
                    InspectPlay();
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (previous != null && previous.added) previous.MakeCurrent();
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                InputSystem.settings.backgroundBehavior = previousBackgroundInput;
                Application.runInBackground = previousBackground;
            }
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(new { testedRealQueuedKeyboardEvents = true, passed, checks, temporaryKeyboardRemoved = !InputSystem.devices.Any(d => d.name == "C_ModeSwitchVerification") }, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Reports + "/shift-verification.json",json); return json;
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
