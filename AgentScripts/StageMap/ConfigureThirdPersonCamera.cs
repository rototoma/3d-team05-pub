using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Team05.StageMap.Tools
{
    public static class ConfigureThirdPersonCamera
    {
        public static string Run()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().path != "Assets/01.Scenes/Test_Stage_Map.unity")
                throw new InvalidOperationException("Configure the Test_Stage_Map scene in Edit Mode.");
            var player = GameObject.Find("StageMap_SleepingWoods_A/09_MapPreview_Player");
            var camera = Camera.main;
            if (player == null || camera == null)
                throw new InvalidOperationException("The map preview player and Main Camera are required.");
            var type = typeof(Team05.StageMap.StageMapThirdPersonCamera);
            var component = camera.GetComponent(type);
            if (component == null)
                component = Undo.AddComponent(camera.gameObject, type);
            var serialized = new SerializedObject(component);
            serialized.FindProperty("_target").objectReferenceValue = player.transform;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return "Third-person camera attached to Main Camera and bound to " + player.name;
        }
    }
}
