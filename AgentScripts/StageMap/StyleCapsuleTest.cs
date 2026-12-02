using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class StyleCapsuleTest
    {
        public static string Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Apply in Edit Mode.");
            var selected = Selection.activeGameObject;
            if (selected == null || selected.name != "Capsule")
                throw new InvalidOperationException("Select the new Capsule first.");
            var scene = selected.scene;
            if (scene.path != "Assets/01.Scenes/Test_Stage_Scenes/Test_Stage_Map_C.unity")
                throw new InvalidOperationException("Expected the C scene.");
            var renderer = selected.GetComponent<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterials.Length != 1)
                throw new InvalidOperationException("Expected one MeshRenderer material.");
            var source = renderer.sharedMaterial;
            var shader = Shader.Find("Team05/StageMap/StylizedRamp");
            if (source == null || shader == null || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Material or compiled style shader unavailable.");
            Directory.CreateDirectory("Temp/StageMap/RoR2Study");
            var backup = "Temp/StageMap/RoR2Study/C-before-capsule-shader-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backup, true))
                throw new IOException("Could not preserve unsaved scene changes.");

            var mesh = selected.GetComponent<MeshFilter>().sharedMesh;
            var collider = selected.GetComponent<Collider>();
            string colliderBefore = EditorJsonUtility.ToJson(collider);
            var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/06.Materials/StageMap/RoR2Study/C_Gimmick_Stone.mat");
            var material = palette != null ? new Material(palette) : new Material(shader);
            material.shader = shader;
            material.name = "Capsule_Stylized_Test";
            var baseColor = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white;
            var baseMap = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : null;
            material.SetColor("_BaseColor", baseColor);
            material.SetTexture("_BaseMap", baseMap);
            if (source.HasProperty("_BaseMap"))
            {
                material.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap"));
                material.SetTextureOffset("_BaseMap", source.GetTextureOffset("_BaseMap"));
            }
            material.SetColor("_EmissionColor", Color.black);
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/06.Materials/StageMap/RoR2Study/Capsule_Stylized_Test.mat");
            AssetDatabase.CreateAsset(material, path);
            Undo.RecordObject(renderer, "Apply style shader to Capsule");
            renderer.sharedMaterial = material;
            if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            SceneView.RepaintAll();
            return Newtonsoft.Json.JsonConvert.SerializeObject(new {
                target = selected.name, material = path, shader = material.shader.name,
                sourceColorPreserved = material.GetColor("_BaseColor") == baseColor,
                sourceTexturePreserved = material.GetTexture("_BaseMap") == baseMap,
                meshUnchanged = mesh == selected.GetComponent<MeshFilter>().sharedMesh,
                colliderUnchanged = colliderBefore == EditorJsonUtility.ToJson(collider),
                shaderErrors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity.ToString() == "Error").Select(m => m.message).ToArray(),
                backup
            });
        }
    }
}
