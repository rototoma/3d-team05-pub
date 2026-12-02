using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class IntegrateTeamPlayer
    {
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity";
        private const string DummyPath = "StageMap_SleepingWoods_C/09_MapPreview_Player";
        private const string Temporary = "Temp/StageMap/TeamPlayer";
        private const string Reports = "Docs/StageMap/Builds/TeamPlayer";

        private static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            if (SceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Expected C scene.");
        }

        private static GameObject Player() => SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == "Player");
        private static PlayerManager Manager() => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PlayerManager>(true)).Single();
        private static StageMapThirdPersonCamera CameraRig() => Camera.main.GetComponent<StageMapThirdPersonCamera>();
        private static void SetReference(Object target, string field, Object value)
        {
            Undo.RecordObject(target, "C team player connection");
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedProperties();
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        public static string Prepare()
        {
            Guard(); Directory.CreateDirectory(Temporary); Directory.CreateDirectory(Reports);
            if (File.Exists(Temporary + "/baseline.json")) throw new IOException("Baseline exists; inspect before replacing.");
            if (GameObject.Find(DummyPath) == null) throw new InvalidOperationException("Expected old moving dummy.");
            var player = Player(); var animator = player.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman || animator.runtimeAnimatorController == null) throw new InvalidOperationException("Team player needs its humanoid Animator.");
            foreach (var type in new[] { typeof(PlayerMovement), typeof(PlayerDodge), typeof(PlayerController), typeof(PlayerAim), typeof(PlayerModeController), typeof(PlayerStatus), typeof(CharacterController) })
            {
                if (player.GetComponent(type) == null) throw new InvalidOperationException("Player component missing: " + type.Name);
            }
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Temporary + "/C-before-team-player-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true)) throw new IOException("Scene copy failed.");
            File.WriteAllText(Temporary + "/baseline.json", Contract());
            var files = new SortedDictionary<string,string>();
            using (var hash = SHA256.Create())
            {
                foreach (string folder in new[] { "Assets/02.Scripts", "Assets/03.Prefabs/Player", "Assets/05.Models/Player", "Assets/07.Animations/Player", "Assets/11.DataTables", "Assets/06.Materials/StageMap", "Assets/05.Models/StageMap", "Assets/Settings" }.Where(Directory.Exists))
                foreach (string path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                    files[path.Replace('\\','/')] = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
            }
            File.WriteAllText(Temporary + "/files.json", Newtonsoft.Json.JsonConvert.SerializeObject(files));
            return "Backed up the current unsaved C scene, including the imported Player and @PlayerManager.";
        }

        public static string Apply()
        {
            Guard(); if (!File.Exists(Temporary + "/baseline.json")) throw new IOException("Prepare first.");
            var player = Player(); var dummy = GameObject.Find(DummyPath);
            if (dummy == null) throw new IOException("Moving dummy already removed; inspect scene first.");
            Vector3 spawn = dummy.transform.position; Quaternion facing = dummy.transform.rotation;
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("C replace moving dummy with team player");
            try
            {
                Undo.RecordObject(player.transform, "C player spawn"); player.transform.SetPositionAndRotation(spawn, facing);
                SetReference(CameraRig(), "_target", player.transform);
                SetReference(Manager(), "_player", player.transform);
                Undo.DestroyObjectImmediate(dummy);
            }
            finally { Undo.CollapseUndoOperations(group); }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Selection.activeGameObject = player;
            return Validate();
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
        private static string Contract()
        {
            var player = Player(); var rig = CameraRig(); var manager = Manager();
            var components = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .Where(c => c != null && !PathOf(c.transform).StartsWith(DummyPath))
                .Where(c => c != player.transform && c != rig && c != manager && !(c is ParticleSystem) && !(c is ParticleSystemRenderer))
                .OrderBy(c => c.GetInstanceID()).Select(c => new { id = c.GetInstanceID(), data = c is Transform t
                    ? Newtonsoft.Json.JsonConvert.SerializeObject(new { t.name, position = t.localPosition.ToString("R"), rotation = t.localRotation.ToString("R"), scale = t.localScale.ToString("R"), parent = t.parent == null ? 0 : t.parent.GetInstanceID(), t.gameObject.activeSelf })
                    : EditorJsonUtility.ToJson(c) }).ToArray();
            return Newtonsoft.Json.JsonConvert.SerializeObject(components);
        }

        public static string Validate()
        {
            Guard(); var player = Player(); var animator = player.GetComponent<Animator>();
            var hashes = JObject.Parse(File.ReadAllText(Temporary + "/files.json")); var changed = new List<string>();
            using (var hash = SHA256.Create()) foreach (var file in hashes.Properties())
            {
                if (!File.Exists(file.Name) || BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(file.Name))) != (string)file.Value) changed.Add(file.Name);
            }
            var cameraTarget = new SerializedObject(CameraRig()).FindProperty("_target").objectReferenceValue;
            var report = new {
                scene = ScenePath, movingDummyRemoved = GameObject.Find(DummyPath) == null,
                activePreviewRigs = Object.FindObjectsByType<StageMapPreviewRig>(FindObjectsSortMode.None).Count(r => r.gameObject.scene.path == ScenePath),
                player = player.name, playerPosition = player.transform.position.ToString("R"), player.tag,
                playerControllerEnabled = player.GetComponent<PlayerController>().enabled, teamMovementEnabled = player.GetComponent<PlayerMovement>().enabled,
                humanoidAnimator = animator.avatar != null && animator.avatar.isHuman, animatorController = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController),
                cameraTargetAssigned = cameraTarget == player.transform, managerTargetAssigned = Manager().Player == player.transform,
                existingWorldAndPlayerComponentsUnchanged = Contract() == File.ReadAllText(Temporary + "/baseline.json"), changedExistingAssetFiles = changed,
                materialTestCubeAndCapsuleRetained = GameObject.Find("Cube") != null && GameObject.Find("Capsule") != null,
                saved = !SceneManager.GetActiveScene().isDirty
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented); File.WriteAllText(Reports + "/validation.json",json); return json;
        }

        public static string InspectPlay()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            var player = Player(); var animator = player.GetComponent<Animator>(); var cc = player.GetComponent<CharacterController>();
            var report = new {
                player = player.name, position = player.transform.position.ToString("R"), cc.isGrounded, cc.enabled,
                moveSpeed = player.GetComponent<PlayerStatus>().MoveSpeed, attackPower = player.GetComponent<PlayerStatus>().AttackPower,
                moveInput = player.GetComponent<PlayerMovement>().MoveInput.ToString(), animationSpeed = animator.GetFloat("Speed"),
                animator.isHuman, animator.isInitialized,
                rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand) != null, leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand) != null,
                managerReady = PlayerManager.Instance != null && PlayerManager.Instance.Player == player.transform,
                aimUsesMainCamera = player.GetComponent<PlayerAim>().CameraTransform == Camera.main.transform,
                activeCameraControllers = Camera.main.GetComponents<MonoBehaviour>().Count(c => (c is StageMapThirdPersonCamera || c is CameraController) && c.enabled),
                cameraDistance = Vector3.Distance(Camera.main.transform.position, player.transform.position),
                activeMovingPreviewRigs = Object.FindObjectsByType<StageMapPreviewRig>(FindObjectsSortMode.None).Length,
                rendererMaterials = player.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.sharedMaterials).Distinct().Select(m => new { m.name, shader = m.shader.name, path = AssetDatabase.GetAssetPath(m) }).ToArray()
            };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented); File.WriteAllText(Reports + "/play-inspection.json",json); return json;
        }

        public static string CapturePlay()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode only.");
            var camera = Camera.main; string path = Reports + "/play-team-player.png";
            var hdr = RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);
            var ldr = RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var target = camera.targetTexture; var active = RenderTexture.active; var image = new Texture2D(1600,900,TextureFormat.RGB24,false);
            try { camera.targetTexture = hdr; camera.Render(); bool srgb = GL.sRGBWrite; try { GL.sRGBWrite = true; Graphics.Blit(hdr,ldr); } finally { GL.sRGBWrite = srgb; } RenderTexture.active = ldr; image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply(); File.WriteAllBytes(path,image.EncodeToPNG()); }
            finally { camera.targetTexture = target; RenderTexture.active = active; RenderTexture.ReleaseTemporary(hdr); RenderTexture.ReleaseTemporary(ldr); Object.DestroyImmediate(image); }
            return path;
        }
    }
}
