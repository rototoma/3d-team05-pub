using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Editor
{
    public static class StageVfxStylePreview
    {
        [MenuItem("Tools/Team05/VFX Style Comparison")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play를 중지하세요.");
            var source = Selection.activeGameObject;
            if (source == null) source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/09.VisualEffects/Orb/Prefabs/LightOrb_Gold.prefab");
            if (source == null) throw new InvalidOperationException("비교할 VFX 루트를 선택하세요.");
            Create(source);
        }

        public static string Create(GameObject source)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || source == null) throw new ArgumentException("Edit Mode에서 VFX 루트를 지정하세요.");
            const string folder = "Assets/01.Scenes/LookDevelopment";
            StageStyleConverter.EnsureFolder(folder);
            string safeName = new string(source.name.Where(c => char.IsLetterOrDigit(c) || c == '_').Take(50).ToArray());
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/VfxGraphicComparison_" + safeName + ".unity");
            string output = "Assets/06.Materials/VFX/Styling/Generated/" + Path.GetFileNameWithoutExtension(path);
            var previous = SceneManager.GetActiveScene();
            var selected = Selection.objects;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var center = new Vector3(10000, 0, 10000);
                var original = Object.Instantiate(source);
                original.name = "Original - " + source.name;
                var styled = Object.Instantiate(source);
                styled.name = "VFX Styled - " + source.name;
                // Keep comparison timing and random choices identical without touching the source.
                Prepare(original);
                Prepare(styled);
                Simulate(original);
                Simulate(styled);
                var bounds = GetBounds(original);
                float size = Mathf.Max(0.4f, bounds.extents.magnitude);
                var offset = bounds.center - original.transform.position;
                original.transform.position = center + new Vector3(-size * 1.3f, 0, 0) - offset;
                styled.transform.position = center + new Vector3(size * 1.3f, 0, 0) - offset;
                var preset = StageStyleConverter.EnsureDefaultPresets().First(p => p.IsVfx);
                var result = StageStyleConverter.Apply(new[] { styled }, preset, output);
                if (result.Errors.Count > 0 || result.ChangedSlots == 0) throw new InvalidOperationException(result + "\n" + string.Join("\n", result.Errors));
                var camera = new GameObject("Comparison Camera", typeof(Camera)).GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.025f, 0.03f, 0.045f);
                camera.orthographic = true;
                camera.orthographicSize = size * 1.5f;
                camera.scene = scene;
                camera.transform.position = center + new Vector3(0, 10, -14);
                camera.transform.LookAt(center);
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100;
                var light = new GameObject("Comparison Light", typeof(Light)).GetComponent<Light>();
                light.type = LightType.Point;
                light.range = 30;
                light.intensity = 50;
                light.transform.position = center + new Vector3(0, 6, -4);
                EditorSceneManager.SaveScene(scene, path);
                Simulate(original);
                Simulate(styled);
                Selection.activeGameObject = styled;
                if (SceneView.lastActiveSceneView != null)
                {
                    SceneView.lastActiveSceneView.LookAt(center, camera.transform.rotation, size * 3);
                }
                EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(path));
                return path;
            }
            catch
            {
                EditorSceneManager.CloseScene(scene, true);
                Selection.objects = selected;
                throw;
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }

        private static Bounds GetBounds(GameObject root)
        {
            var bounds = new Bounds(root.transform.position, Vector3.zero);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void Prepare(GameObject root)
        {
            // Comparison is visual only; gameplay scripts must not destroy or move the copies in Play.
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour != null) behaviour.enabled = false;
            }
            uint seed = 1234;
            foreach (var particle in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particle.useAutoRandomSeed = false;
                particle.randomSeed = seed++;
                var main = particle.main;
                main.loop = true;
                main.playOnAwake = true;
                main.stopAction = ParticleSystemStopAction.None;
            }
        }

        private static void Simulate(GameObject root)
        {
            foreach (var particle in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                particle.Simulate(0.12f, false, true, true);
                particle.Pause(false);
            }
        }
    }
}
