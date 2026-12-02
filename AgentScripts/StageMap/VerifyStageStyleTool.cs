using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Team05.StageMap.Editor;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    public static class VerifyStageStyleTool
    {
        private const string Scratch = "Assets/06.Materials/StageMap/StylingVerificationScratch";

        public static string Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Edit Mode only.");
            if (AssetDatabase.IsValidFolder(Scratch)) throw new IOException("Inspect existing scratch folder before testing.");
            var active = SceneManager.GetActiveScene();
            bool wasDirty = active.isDirty;
            var selected = Selection.objects;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var checks = new List<string>();
            var errors = new List<string>();
            var cleanup = new List<Object>();
            void Check(string name, bool pass)
            {
                if (!pass) throw new InvalidOperationException("FAIL: " + name);
                checks.Add(name);
            }
            Material Mat(string name, string shaderName = "Universal Render Pipeline/Lit")
            {
                var m = new Material(Shader.Find(shaderName)) { name = name };
                AssetDatabase.CreateAsset(m, Scratch + "/" + name + ".mat");
                cleanup.Add(m);
                return m;
            }
            GameObject Cube(string name, Material m)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
                cleanup.Add(go);
                return go;
            }
            try
            {
                StageStyleConverter.EnsureFolder(Scratch);
                var presets = StageStyleConverter.EnsureDefaultPresets();
                var environment = presets[1];
                Check("six persistent presets", presets.Length == 6 && presets.All(EditorUtility.IsPersistent));
                Check("reject path traversal", !StageStyleConverter.IsValidOutputFolder("Assets/../Other") && !StageStyleConverter.IsValidOutputFolder("Packages/Generated"));
                Check("output category required and boss isolated from stage map",
                    StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Unspecified, "", "") == ""
                    && StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Boss, "Titan", "") == "Assets/06.Materials/Monster/Boss/Styling/Generated/Titan"
                    && StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.StageMap, "Forest", "") == "Assets/06.Materials/StageMap/Styling/Generated/Forest"
                    && StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Player, "", "") == "Assets/06.Materials/Player/Styling/Generated"
                    && StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Monster, "", "") == "Assets/06.Materials/Monster/Styling/Generated"
                    && StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Common, "", "") == StageStyleConverter.DefaultOutputFolder);
                Check("custom folder and nested group validation",
                    StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Custom, "ignored", Scratch + "/Custom") == Scratch + "/Custom"
                    && !StageStyleConverter.IsValidOutputFolder(StageStyleConverter.GetOutputFolder(StageStyleOutputCategory.Boss, "../Player", ""))
                    && !StageStyleConverter.IsValidOutputFolder("Assets/Generated./Boss")
                    && !StageStyleConverter.IsValidOutputFolder("Assets/Generated /Boss"));
                var texture = new Texture2D(2, 2);
                texture.SetPixels(new[] { Color.red, Color.green, Color.blue, Color.white }); texture.Apply();
                AssetDatabase.CreateAsset(texture, Scratch + "/Texture.asset");
                var source = Mat("Source");
                source.SetTexture("_BaseMap", texture);
                source.SetTextureScale("_BaseMap", new Vector2(2, 3));
                source.SetTextureOffset("_BaseMap", new Vector2(0.2f, 0.3f));
                source.SetColor("_BaseColor", new Color(0.7f, 0.5f, 0.3f, 1));
                UnityEditor.BaseShaderGUI.SetMaterialKeywords(source);
                EditorUtility.SetDirty(source); AssetDatabase.SaveAssetIfDirty(source);
                string originalJson = EditorJsonUtility.ToJson(source);
                string originalFile = File.ReadAllText(AssetDatabase.GetAssetPath(source));
                var transparent = Mat("Transparent"); transparent.SetFloat("_Surface", 1); transparent.renderQueue = 3000;
                var root = Cube("Root", source);
                var child = new GameObject("Skin", typeof(SkinnedMeshRenderer)); cleanup.Add(child);
                child.transform.SetParent(root.transform); child.GetComponent<Renderer>().sharedMaterial = source;
                var renderer = root.GetComponent<Renderer>();
                renderer.sharedMaterials = new[] { source, source, transparent };
                var originalMesh = root.GetComponent<MeshFilter>().sharedMesh;
                string originalCollider = EditorJsonUtility.ToJson(root.GetComponent<Collider>());
                string output = Scratch + "/Generated";
                var plan = StageStyleConverter.Analyze(new[] { root, child }, true, false);
                Check("deduplicate overlapping selection and preserve transparent slot", plan.Count(r => r.CanApply) == 3 && plan.Count == 4);
                var applied = StageStyleConverter.Apply(new[] { root, child }, environment, output);
                var styled = renderer.sharedMaterials[0]; cleanup.Add(styled);
                Check("one converted material shared across renderers and slots", applied.CreatedMaterials == 1 && applied.ChangedSlots == 3 && applied.Errors.Count == 0 && renderer.sharedMaterials[1] == styled && child.GetComponent<Renderer>().sharedMaterial == styled);
                if (EditorJsonUtility.ToJson(source) != originalJson)
                {
                    Directory.CreateDirectory("Temp/StageMap/StyleTool");
                    File.WriteAllText("Temp/StageMap/StyleTool/source-before.json", originalJson);
                    File.WriteAllText("Temp/StageMap/StyleTool/source-after.json", EditorJsonUtility.ToJson(source));
                }
                Check("source texture untouched", styled.GetTexture("_BaseMap") == texture);
                Check("source material untouched", EditorJsonUtility.ToJson(source) == originalJson);
                Check("source material file untouched", File.ReadAllText(AssetDatabase.GetAssetPath(source)) == originalFile);
                Check("preserve color and UV transforms", styled.GetColor("_BaseColor") == source.GetColor("_BaseColor") && styled.GetTextureScale("_BaseMap") == new Vector2(2, 3) && styled.GetTextureOffset("_BaseMap") == new Vector2(0.2f, 0.3f));
                Check("preserve mesh collider and skipped material", root.GetComponent<MeshFilter>().sharedMesh == originalMesh && EditorJsonUtility.ToJson(root.GetComponent<Collider>()) == originalCollider && renderer.sharedMaterials[2] == transparent);
                Undo.FlushUndoRecordObjects(); Undo.PerformUndo();
                Check("Undo restores every converted slot", renderer.sharedMaterials[0] == source && renderer.sharedMaterials[1] == source && child.GetComponent<Renderer>().sharedMaterial == source);
                Undo.PerformRedo();
                Check("Redo restores converted assignments", renderer.sharedMaterials[0] == styled && child.GetComponent<Renderer>().sharedMaterial == styled);
                string styledPath = AssetDatabase.GetAssetPath(styled);
                AssetDatabase.ImportAsset(styledPath, ImportAssetOptions.ForceSynchronousImport);
                var repeated = StageStyleConverter.Apply(new[] { root }, environment, output);
                Check("reimported cache reused without duplicate assets", repeated.CreatedMaterials == 0 && repeated.ChangedSlots == 0 && repeated.ReusedMaterials == 1);
                string renameError = AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(source), "RenamedSource");
                if (!string.IsNullOrEmpty(renameError)) throw new IOException(renameError);
                var renamed = StageStyleConverter.Apply(new[] { root }, environment, output);
                Check("source rename retains GUID-based cache identity", renamed.CreatedMaterials == 0 && renderer.sharedMaterials[0] == styled);
                string materialGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(styled));
                string materialBeforeMove = File.ReadAllText(AssetDatabase.GetAssetPath(styled));
                string sourceBeforeMove = File.ReadAllText(AssetDatabase.GetAssetPath(source));
                string referencePrefabPath = Scratch + "/MaterialReference.prefab";
                var referencePrefab = PrefabUtility.SaveAsPrefabAsset(root, referencePrefabPath);
                string referenceScenePath = Scratch + "/MaterialReference.unity";
                if (!EditorSceneManager.SaveScene(scene, Scratch + "/Working.unity")) throw new IOException("Failed to save working test scene.");
                var referenceScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    PrefabUtility.InstantiatePrefab(referencePrefab, referenceScene);
                    if (!EditorSceneManager.SaveScene(referenceScene, referenceScenePath)) throw new IOException("Failed to save reference test scene.");
                }
                finally
                {
                    EditorSceneManager.CloseScene(referenceScene, true);
                    SceneManager.SetActiveScene(scene);
                }
                string prefabBeforeMove = File.ReadAllText(referencePrefabPath);
                string sceneBeforeMove = File.ReadAllText(referenceScenePath);
                string moveOutput = Scratch + "/Organized/Boss";
                int moved = StageStyleConverter.MoveGeneratedMaterials(new[] { root, child }, moveOutput);
                Check("move deduplicates shared materials and preserves GUID slots and settings", moved == 1
                    && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(styled)) == materialGuid
                    && File.ReadAllText(AssetDatabase.GetAssetPath(styled)) == materialBeforeMove
                    && renderer.sharedMaterials[0] == styled && child.GetComponent<Renderer>().sharedMaterial == styled
                    && AssetDatabase.GetAssetPath(styled).StartsWith(moveOutput + "/")
                    && File.ReadAllText(AssetDatabase.GetAssetPath(source)) == sourceBeforeMove);
                referenceScene = EditorSceneManager.OpenScene(referenceScenePath, OpenSceneMode.Additive);
                try
                {
                    var reloadedRenderer = referenceScene.GetRootGameObjects().Single().GetComponent<Renderer>();
                    var prefabRenderer = AssetDatabase.LoadAssetAtPath<GameObject>(referencePrefabPath).GetComponent<Renderer>();
                    Check("saved scene and prefab reload retain moved material without rewriting their files",
                        reloadedRenderer.sharedMaterials[0] == styled && prefabRenderer.sharedMaterials[0] == styled
                        && File.ReadAllText(referenceScenePath) == sceneBeforeMove
                        && File.ReadAllText(referencePrefabPath) == prefabBeforeMove);
                }
                finally
                {
                    EditorSceneManager.CloseScene(referenceScene, true);
                    SceneManager.SetActiveScene(scene);
                }
                var originalOnly = Cube("OriginalOnly", source);
                Check("repeat organization is a no-op and original material skipped",
                    StageStyleConverter.MoveGeneratedMaterials(new[] { root, child }, moveOutput) == 0
                    && StageStyleConverter.GetGeneratedMaterials(new[] { originalOnly }).Length == 0);
                var movedCache = StageStyleConverter.Apply(new[] { root }, environment, moveOutput);
                Check("moved cache reused with conversion metadata intact", movedCache.CreatedMaterials == 0 && renderer.sharedMaterials[0] == styled);
                var parentFolderObject = Cube("ParentFolder", source);
                var parentResult = StageStyleConverter.Apply(new[] { parentFolderObject }, environment, Scratch + "/Organized");
                Check("parent folder never reuses another category subfolder cache", parentResult.CreatedMaterials == 1
                    && parentFolderObject.GetComponent<Renderer>().sharedMaterial != styled);
                string collisionOutput = Scratch + "/Collision";
                StageStyleConverter.EnsureFolder(collisionOutput);
                string blockerPath = collisionOutput + "/" + Path.GetFileName(AssetDatabase.GetAssetPath(styled));
                AssetDatabase.CreateAsset(new Material(source), blockerPath);
                bool collisionBlocked = false;
                try { StageStyleConverter.MoveGeneratedMaterials(new[] { root }, collisionOutput); }
                catch (IOException) { collisionBlocked = true; }
                Check("organization refuses collisions without changing source asset", collisionBlocked
                    && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(styled)) == materialGuid
                    && AssetDatabase.GetAssetPath(styled).StartsWith(moveOutput + "/"));
                StageStyleConverter.MoveGeneratedMaterials(new[] { root }, output);
                styled.SetFloat("_RimStrength", 0.42f); EditorUtility.SetDirty(styled); AssetDatabase.SaveAssetIfDirty(styled);
                StageStyleConverter.Apply(new[] { root }, environment, output);
                Check("ordinary reuse preserves manual material edits", Mathf.Approximately(styled.GetFloat("_RimStrength"), 0.42f));
                StageStyleConverter.Apply(new[] { root }, environment, output, true, false, true);
                Check("explicit refresh reapplies preset", Mathf.Approximately(styled.GetFloat("_RimStrength"), 0.065f));
                Undo.FlushUndoRecordObjects(); Undo.PerformUndo();
                Check("Undo restores shared material settings after refresh", Mathf.Approximately(styled.GetFloat("_RimStrength"), 0.42f));
                Undo.PerformRedo();
                var character = StageStyleConverter.Apply(new[] { root }, presets[2], output);
                var characterMat = renderer.sharedMaterials[0]; cleanup.Add(characterMat);
                Check("switch preset uses original texture and separate cached material", character.CreatedMaterials == 1 && characterMat != styled && characterMat.GetTexture("_BaseMap") == texture && characterMat.GetFloat("_RimStrength") > styled.GetFloat("_RimStrength"));
                var palettes = StageStyleConverter.EnsureDefaultPalettes();
                Check("four optional palette assets", palettes.Length == 4 && palettes.All(EditorUtility.IsPersistent));
                var colorObject = Cube("ColorPolicy", source);
                string colorOutput = Scratch + "/ColorCases";
                bool allNeutral = true;
                foreach (var rolePreset in presets.Where(p => !p.IsVfx))
                {
                    StageStyleConverter.Apply(new[] { colorObject }, rolePreset, colorOutput);
                    var m = colorObject.GetComponent<Renderer>().sharedMaterial; cleanup.Add(m);
                    var shadow = m.GetColor("_ShadowColor"); var light = m.GetColor("_LightColor");
                    allNeutral &= m.GetColor("_StyleTint") == Color.white && m.GetFloat("_StyleSaturation") == 1 && m.GetFloat("_TextureWeight") == 1
                        && Mathf.Approximately(shadow.r, shadow.g) && Mathf.Approximately(shadow.g, shadow.b)
                        && Mathf.Approximately(light.r, light.g) && Mathf.Approximately(light.g, light.b)
                        && m.GetColor("_RimColor") == Color.white && m.GetColor("_BaseColor") == source.GetColor("_BaseColor") && m.GetTexture("_BaseMap") == texture;
                }
                Check("every surface role without palette preserves base color texture and hue", allNeutral);
                StageStyleConverter.Apply(new[] { colorObject }, environment, colorOutput);
                var unthemed = colorObject.GetComponent<Renderer>().sharedMaterial;
                StageStyleConverter.Apply(new[] { colorObject }, environment, colorOutput, palette: palettes[0]);
                var forest = colorObject.GetComponent<Renderer>().sharedMaterial; cleanup.Add(forest);
                Check("optional palette has distinct cache and colored lighting", forest != unthemed && forest.GetColor("_ShadowColor").r != forest.GetColor("_ShadowColor").b);
                StageStyleConverter.Apply(new[] { colorObject }, environment, colorOutput);
                Check("removing palette returns to original-color cache", colorObject.GetComponent<Renderer>().sharedMaterial == unthemed);
                StageStyleConverter.Apply(new[] { colorObject }, presets[2], colorOutput, palette: palettes[0]);
                var protectedCharacter = colorObject.GetComponent<Renderer>().sharedMaterial;
                StageStyleConverter.Apply(new[] { colorObject }, presets[2], colorOutput, palette: palettes[3]);
                Check("character ignores all palettes and reuses color-preserving cache", protectedCharacter == colorObject.GetComponent<Renderer>().sharedMaterial && protectedCharacter.GetColor("_StyleTint") == Color.white && protectedCharacter.GetFloat("_StyleSaturation") == 1 && protectedCharacter.GetTexture("_BaseMap") == texture);
                var characterPbr = Mat("CharacterPbr"); characterPbr.SetTexture("_BumpMap", texture);
                var characterPbrObject = Cube("CharacterPbr", characterPbr);
                var characterPbrResult = StageStyleConverter.Apply(new[] { characterPbrObject }, presets[2], colorOutput, simplifyPbr: true, palette: palettes[0]);
                Check("character advanced maps never silently discarded", characterPbrResult.ChangedSlots == 0 && characterPbrObject.GetComponent<Renderer>().sharedMaterial == characterPbr);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string originalGuid, out long originalId);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(environment, out string envGuid, out long envId);
                var legacyColorCache = Mat("LegacyColorCache", StageStyleConverter.ShaderName);
                legacyColorCache.SetColor("_StyleTint", Color.cyan);
                var legacyImporter = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(legacyColorCache));
                legacyImporter.userData = Newtonsoft.Json.JsonConvert.SerializeObject(new { kind = "Team05.StageStyle.v1", sourceGuid = originalGuid, sourceLocalId = originalId, presetGuid = envGuid });
                AssetDatabase.WriteImportSettingsIfDirty(AssetDatabase.GetAssetPath(legacyColorCache));
                var legacyCachedObject = Cube("LegacyCachedObject", legacyColorCache);
                StageStyleConverter.Apply(new[] { legacyCachedObject }, environment, colorOutput);
                Check("old colored cache not reused or modified by new default", legacyCachedObject.GetComponent<Renderer>().sharedMaterial == unthemed && legacyColorCache.GetColor("_StyleTint") == Color.cyan);
                var custom = Mat("Special", "Universal Render Pipeline/Particles/Unlit");
                var special = Cube("Special", custom);
                Check("custom effect shader kept for review", !StageStyleConverter.Analyze(new[] { special }, true, false)[0].CanApply && StageStyleConverter.Apply(new[] { special }, environment, output).ChangedSlots == 0);
                var particle = new GameObject("Particles", typeof(ParticleSystem)); cleanup.Add(particle);
                particle.GetComponent<Renderer>().sharedMaterial = source;
                Check("particle renderer skipped even with ordinary material", StageStyleConverter.Analyze(new[] { particle }, true, false).All(r => !r.CanApply));
                var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", Color.red);
                special.GetComponent<Renderer>().sharedMaterial = source; special.GetComponent<Renderer>().SetPropertyBlock(block);
                Check("property-block driven renderer kept for review", !StageStyleConverter.Analyze(new[] { special }, true, false)[0].CanApply);
                var pbr = Mat("NormalMapped"); pbr.SetTexture("_BumpMap", texture);
                var advanced = Cube("Pbr", pbr);
                Check("advanced maps require explicit simplification", !StageStyleConverter.Analyze(new[] { advanced }, true, false)[0].CanApply && StageStyleConverter.Analyze(new[] { advanced }, true, true)[0].CanApply);
                var legacy = Mat("Legacy", "Standard"); legacy.SetTexture("_MainTex", texture); legacy.SetColor("_Color", Color.cyan); legacy.SetTextureScale("_MainTex", new Vector2(3, 4));
                var legacyObject = Cube("Legacy", legacy); StageStyleConverter.Apply(new[] { legacyObject }, environment, output);
                var legacyStyled = legacyObject.GetComponent<Renderer>().sharedMaterial; cleanup.Add(legacyStyled);
                Check("legacy color texture and UV mapping supported", legacyStyled.shader.name == StageStyleConverter.ShaderName && legacyStyled.GetTexture("_BaseMap") == texture && legacyStyled.GetColor("_BaseColor") == Color.cyan && legacyStyled.GetTextureScale("_BaseMap") == new Vector2(3, 4));
                var cutout = Mat("Cutout"); cutout.EnableKeyword("_ALPHATEST_ON"); cutout.SetFloat("_AlphaClip", 1); cutout.SetFloat("_Cutoff", 0.37f); cutout.SetFloat("_Cull", 0);
                var leaf = Cube("Leaf", cutout); StageStyleConverter.Apply(new[] { leaf }, presets[4], output);
                var leafMat = leaf.GetComponent<Renderer>().sharedMaterial; cleanup.Add(leafMat);
                Check("alpha clip cutoff cull and queue preserved", leafMat.IsKeywordEnabled("_ALPHATEST_ON") && Mathf.Approximately(leafMat.GetFloat("_Cutoff"), 0.37f) && leafMat.GetFloat("_Cull") == 0 && leafMat.renderQueue == 2450);
                var defaultCube = Cube("Default", null);
                Check("Unity default primitive material recognized", StageStyleConverter.Analyze(new[] { defaultCube }, true, false)[0].CanApply);
                var defaultApply = StageStyleConverter.Apply(new[] { defaultCube }, environment, output);
                Check("Unity default primitive converts and can change preset", defaultApply.ChangedSlots == 1 && StageStyleConverter.Apply(new[] { defaultCube }, presets[2], output).Errors.Count == 0 && StageStyleConverter.Analyze(new[] { defaultCube }, true, false)[0].CanApply);
                var originalPrefabRoot = Cube("PrefabRoot", source);
                string prefabPath = Scratch + "/Original.prefab";
                var originalPrefab = PrefabUtility.SaveAsPrefabAsset(originalPrefabRoot, prefabPath);
                string prefabBefore = File.ReadAllText(prefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(originalPrefab, scene); cleanup.Add(instance);
                StageStyleConverter.Apply(new[] { instance }, environment, output);
                var variant = StageStyleConverter.SaveStyledPrefab(instance, Scratch + "/StyledVariant.prefab");
                Check("real prefab Variant created without editing original", PrefabUtility.GetPrefabAssetType(variant) == PrefabAssetType.Variant && File.ReadAllText(prefabPath) == prefabBefore);
                var variantInstance = (GameObject)PrefabUtility.InstantiatePrefab(variant, scene); cleanup.Add(variantInstance);
                Check("Variant instantiation retains style override", variantInstance.GetComponent<Renderer>().sharedMaterial == styled);
                Check("project prefab selection never edited", StageStyleConverter.Analyze(new[] { originalPrefab }, true, false).Count == 0);
                bool blocked = false;
                try { StageStyleConverter.SaveStyledPrefab(instance, prefabPath); } catch (ArgumentException) { blocked = true; }
                Check("existing prefab overwrite blocked", blocked && File.ReadAllText(prefabPath) == prefabBefore);
                var standalone = StageStyleConverter.SaveStyledPrefab(leaf, Scratch + "/Standalone.prefab");
                Check("non-prefab object saved as regular prefab", PrefabUtility.GetPrefabAssetType(standalone) == PrefabAssetType.Regular);
                StageStyleConverter.Apply(new[] { root }, presets[3], output);
                var glow = renderer.sharedMaterials[0]; cleanup.Add(glow);
                Color beforeRefresh = glow.GetColor("_EmissionColor");
                StageStyleConverter.Apply(new[] { root }, presets[3], output, true, false, true);
                StageStyleConverter.Apply(new[] { root }, presets[3], output, true, false, true);
                Check("refresh starts from original without accumulating emission", renderer.sharedMaterials[0].GetColor("_EmissionColor") == beforeRefresh);
                var orphanSource = Mat("Orphan"); var orphan = Cube("Orphan", orphanSource);
                StageStyleConverter.Apply(new[] { orphan }, environment, output);
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(orphanSource));
                Check("deleted original reported instead of converting converted texture", !StageStyleConverter.Analyze(new[] { orphan }, true, false)[0].CanApply);
                Check("style shader compiles without errors", !ShaderUtil.ShaderHasError(Shader.Find(StageStyleConverter.ShaderName)));
            }
            catch (Exception ex) { errors.Add(ex.ToString()); }
            finally
            {
                foreach (var obj in cleanup.Where(o => o != null)) Undo.ClearUndo(obj);
                EditorSceneManager.CloseScene(scene, true);
                if (active.IsValid()) SceneManager.SetActiveScene(active);
                Selection.objects = selected;
                if (AssetDatabase.IsValidFolder(Scratch)) AssetDatabase.DeleteAsset(Scratch);
            }
            if (active.isDirty != wasDirty) errors.Add("Original scene dirty state changed.");
            var report = new { passed = checks.Count, checks, errors, originalScene = active.path, originalSceneDirtyStatePreserved = active.isDirty == wasDirty, scratchRemoved = !AssetDatabase.IsValidFolder(Scratch) };
            Directory.CreateDirectory("Docs/StageMap/Builds/StyleTool");
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText("Docs/StageMap/Builds/StyleTool/verification.json", json);
            return json;
        }
    }
}
