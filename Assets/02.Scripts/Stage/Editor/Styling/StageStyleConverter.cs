using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Editor
{
    public enum StageStyleOutputCategory
    {
        Unspecified, Boss, Monster, Player, StageMap, Common, Custom, Vfx
    }

    public sealed class StageStyleSlot
    {
        public Renderer Renderer;
        public int Index;
        public Material Current;
        public Material Source;
        public bool CanApply;
        public string Message;
        public bool IsParticleTrail;
    }

    public sealed class StageStyleResult
    {
        public int ChangedSlots;
        public int CreatedMaterials;
        public int ReusedMaterials;
        public int SkippedSlots;
        public readonly List<string> Errors = new List<string>();

        public override string ToString()
        {
            return $"슬롯 {ChangedSlots}개 적용 / 재질 {CreatedMaterials}개 생성·{ReusedMaterials}개 재사용 / {SkippedSlots}개 건너뜀 / 오류 {Errors.Count}개";
        }
    }

    public static class StageStyleConverter
    {
        public const string ShaderName = "Team05/StageMap/StylizedRamp";
        public const string PresetFolder = "Assets/06.Materials/StageMap/Styling/Presets";
        public const string DefaultOutputFolder = "Assets/06.Materials/CommonMT/Styling/Generated";
        public const string PaletteFolder = "Assets/06.Materials/StageMap/Styling/ColorThemes";
        private const int ColorPolicyVersion = 2;
        private const string StampKind = "Team05.StageStyle.v1";
        private static readonly string[] KnownShaders =
        {
            "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit",
            "Universal Render Pipeline/Unlit", "Standard", "Standard (Specular setup)",
            "Unlit/Color", "Unlit/Texture", "Unlit/Transparent Cutout", "Legacy Shaders/Diffuse", ShaderName
        };
        private static readonly string[] AdvancedMaps =
        {
            "_BumpMap", "_NormalMap", "_MetallicGlossMap", "_SpecGlossMap", "_OcclusionMap",
            "_ParallaxMap", "_DetailAlbedoMap", "_DetailNormalMap", "_EmissionMap"
        };

        [Serializable]
        private sealed class ConversionStamp
        {
            public string kind = StampKind;
            public string sourceGuid;
            public long sourceLocalId;
            public string presetGuid;
            public string paletteGuid;
            public int colorPolicyVersion;
            public bool vfx;
            public int vfxStyleVersion;
        }

        public static StageStylePreset[] EnsureDefaultPresets()
        {
            EnsureFolder(PresetFolder);
            var names = new[] { "Ground", "Environment", "Character", "Interactable", "Foliage", "Vfx" };
            var presets = new StageStylePreset[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = PresetFolder + "/" + names[i] + ".asset";
                var preset = AssetDatabase.LoadAssetAtPath<StageStylePreset>(path);
                if (preset == null)
                {
                    if (File.Exists(path)) throw new IOException("다른 파일이 존재합니다: " + path);
                    preset = ScriptableObject.CreateInstance<StageStylePreset>();
                    preset.name = names[i];
                    preset.ConfigureDefault(i);
                    AssetDatabase.CreateAsset(preset, path);
                    AssetDatabase.SaveAssetIfDirty(preset);
                }
                else if (preset.ColorPolicyVersion < ColorPolicyVersion)
                {
                    preset.UpgradeColorPolicy(i);
                    EditorUtility.SetDirty(preset);
                    AssetDatabase.SaveAssetIfDirty(preset);
                }
                presets[i] = preset;
            }
            return presets;
        }

        public static StageStylePalette[] EnsureDefaultPalettes()
        {
            EnsureFolder(PaletteFolder);
            var names = new[] { "Forest", "Swamp", "Graveyard", "DarkFantasy" };
            var palettes = new StageStylePalette[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = PaletteFolder + "/" + names[i] + ".asset";
                var palette = AssetDatabase.LoadAssetAtPath<StageStylePalette>(path);
                if (palette == null)
                {
                    if (File.Exists(path)) throw new IOException("다른 파일이 존재합니다: " + path);
                    palette = ScriptableObject.CreateInstance<StageStylePalette>();
                    palette.name = names[i];
                    palette.ConfigureDefault(i);
                    AssetDatabase.CreateAsset(palette, path);
                    AssetDatabase.SaveAssetIfDirty(palette);
                }
                palettes[i] = palette;
            }
            return palettes;
        }

        public static bool IsValidOutputFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) || path.Contains('\\')) return false;
            return path.Split('/').All(s => s.Length > 0 && s != "." && s != ".." && !s.EndsWith(".") && s == s.Trim()
                && s.IndexOfAny(Path.GetInvalidFileNameChars()) < 0);
        }

        public static string GetOutputFolder(StageStyleOutputCategory category, string subfolder, string customFolder)
        {
            if (category == StageStyleOutputCategory.Custom) return customFolder ?? "";
            string root;
            switch (category)
            {
                case StageStyleOutputCategory.Boss: root = "Assets/06.Materials/Monster/Boss/Styling/Generated"; break;
                case StageStyleOutputCategory.Monster: root = "Assets/06.Materials/Monster/Styling/Generated"; break;
                case StageStyleOutputCategory.Player: root = "Assets/06.Materials/Player/Styling/Generated"; break;
                case StageStyleOutputCategory.StageMap: root = "Assets/06.Materials/StageMap/Styling/Generated"; break;
                case StageStyleOutputCategory.Common: root = DefaultOutputFolder; break;
                case StageStyleOutputCategory.Vfx: root = "Assets/06.Materials/VFX/Styling/Generated"; break;
                default: return "";
            }
            return string.IsNullOrEmpty(subfolder) ? root : root + "/" + subfolder;
        }

        public static Material[] GetGeneratedMaterials(GameObject[] roots, bool includeInactive = true)
        {
            return Analyze(roots, includeInactive, true, true)
                .Select(r => r.Current).Where(m => m != null && ReadStamp(m) != null).Distinct().ToArray();
        }

        // Move the asset and its meta together; scenes/prefabs retain the same material GUID.
        public static int MoveGeneratedMaterials(GameObject[] roots, string outputFolder, bool includeInactive = true)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play를 중지하세요.");
            if (!IsValidOutputFolder(outputFolder)) throw new ArgumentException("출력 폴더는 Assets 아래여야 합니다.");
            var moves = new List<KeyValuePair<string, string>>();
            var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var material in GetGeneratedMaterials(roots, includeInactive))
            {
                string source = AssetDatabase.GetAssetPath(material);
                if (!source.StartsWith("Assets/", StringComparison.Ordinal) || !source.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    throw new IOException("Assets의 독립 생성 재질만 이동할 수 있습니다: " + source);
                }
                string destination = outputFolder + "/" + Path.GetFileName(source);
                if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase)) continue;
                if (!destinations.Add(destination) || File.Exists(destination) || File.Exists(destination + ".meta")
                    || AssetDatabase.LoadMainAssetAtPath(destination) != null)
                {
                    throw new IOException("같은 이름의 에셋이 있어 이동을 중단합니다. 다른 폴더를 선택하세요: " + destination);
                }
                moves.Add(new KeyValuePair<string, string>(source, destination));
            }
            if (moves.Count == 0) return 0;
            EnsureFolder(outputFolder);
            var completed = new List<KeyValuePair<string, string>>();
            try
            {
                foreach (var move in moves)
                {
                    string error = AssetDatabase.MoveAsset(move.Key, move.Value);
                    if (!string.IsNullOrEmpty(error)) throw new IOException(error);
                    completed.Add(move);
                }
            }
            catch (Exception ex)
            {
                var errors = new List<string> { ex.Message };
                foreach (var move in completed.AsEnumerable().Reverse())
                {
                    string error = AssetDatabase.MoveAsset(move.Value, move.Key);
                    if (!string.IsNullOrEmpty(error)) errors.Add("이동 복구 실패: " + error);
                }
                throw new IOException(string.Join("\n", errors), ex);
            }
            return completed.Count;
        }

        public static void EnsureFolder(string path)
        {
            if (!IsValidOutputFolder(path)) throw new ArgumentException("Assets 아래의 폴더 경로를 지정하세요.");
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            if (parent != "Assets") EnsureFolder(parent);
            if (File.Exists(path)) throw new IOException("폴더 대신 파일이 존재합니다: " + path);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path))))
                throw new IOException("폴더 생성 실패: " + path);
        }

        public static List<StageStyleSlot> Analyze(GameObject[] roots, bool includeInactive, bool simplifyPbr, bool vfx = false)
        {
            var renderers = new HashSet<Renderer>();
            foreach (var root in roots.Where(r => r != null && !EditorUtility.IsPersistent(r) && r.scene.IsValid()))
            {
                // Prefab Mode edits the source prefab. Only normal scene instances are supported.
                if (PrefabStageUtility.GetPrefabStage(root) != null) continue;
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(includeInactive)) renderers.Add(renderer);
            }
            var rows = new List<StageStyleSlot>();
            foreach (var renderer in renderers.OrderBy(r => r.GetInstanceID()))
            {
                var materials = renderer.sharedMaterials;
                var particle = renderer as ParticleSystemRenderer;
                for (int i = 0; i < materials.Length; i++)
                {
                    // Unity exposes the particle trail as sharedMaterials[1].
                    var row = new StageStyleSlot { Renderer = renderer, Index = i, Current = materials[i], IsParticleTrail = particle != null && i == 1 };
                    rows.Add(row);
                    if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)
                        && !(vfx && (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)))
                    {
                        row.Message = "파티클·트레일·스프라이트 등은 별도 검토";
                        continue;
                    }
                    if (row.Current == null) { row.Message = "재질 없음"; continue; }
                    if (!vfx && renderer.HasPropertyBlock()) { row.Message = "MaterialPropertyBlock 사용: 별도 검토"; continue; }
                    row.Source = ResolveOriginal(row.Current);
                    if (row.Source == null) { row.Message = "원본 재질을 찾을 수 없음"; continue; }
                    var source = row.Source;
                    if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long localId) || string.IsNullOrEmpty(guid))
                    {
                        row.Message = "저장되지 않은 재질: 먼저 재질 에셋으로 저장";
                        continue;
                    }
                    if (vfx)
                    {
                        if (source.shader == null || !source.shader.isSupported || ShaderUtil.ShaderHasError(source.shader))
                        {
                            row.Message = "VFX 셰이더 오류 또는 미지원: 원본 유지";
                            continue;
                        }
                        string targetName = StageVfxStyleShaders.GetTargetName(source.shader);
                        if (targetName == null)
                        {
                            row.Message = "VFX 스타일 셰이더 미지원: 원본 유지 (" + source.shader.name + ")";
                            continue;
                        }
                        var targetShader = Shader.Find(targetName);
                        if (targetShader == null || !targetShader.isSupported || ShaderUtil.ShaderHasError(targetShader))
                        {
                            row.Message = "VFX 스타일 셰이더 오류 또는 누락: 원본 유지";
                            continue;
                        }
                        if (renderer.HasPropertyBlock())
                        {
                            // Particle/line renderers also use internal blocks. Only a tint override conflicts.
                            var block = new MaterialPropertyBlock();
                            renderer.GetPropertyBlock(block);
                            bool overridesColor = HasVfxStyleOverride(block, source.shader);
                            renderer.GetPropertyBlock(block, i);
                            if (overridesColor || HasVfxStyleOverride(block, source.shader))
                            {
                                row.Message = "VFX 기본 색 MaterialPropertyBlock 사용: 원본 유지";
                                continue;
                            }
                        }
                        row.CanApply = true;
                        row.Message = "VFX 스타일 적용 가능 — 단계 명암·선명한 윤곽 / " + targetName;
                        continue;
                    }
                    if (source.shader == null || !KnownShaders.Contains(source.shader.name))
                    {
                        row.Message = "커스텀·바람·물·특수 셰이더: 원본 유지";
                        continue;
                    }
                    if (source.renderQueue >= (int)RenderQueue.Transparent || ReadFloat(source, "_Surface", 0) > 0.5f || ReadFloat(source, "_Mode", 0) >= 2)
                    {
                        row.Message = "투명·굴절 재질: 원본 유지";
                        continue;
                    }
                    bool advanced = AdvancedMaps.Any(p => source.HasProperty(p) && source.GetTexture(p) != null)
                        || ReadFloat(source, "_Metallic", 0) > 0.01f || ReadFloat(source, "_ClearCoatMask", 0) > 0.01f;
                    if (advanced && !simplifyPbr)
                    {
                        row.Message = "노멀·금속·발광맵 등 사용: PBR 단순화 선택 시 변환";
                        continue;
                    }
                    row.CanApply = true;
                    row.Message = advanced ? "변환 가능 — PBR 세부 표현 생략" : (IsCutout(source) ? "변환 가능 — 알파 컷아웃 유지" : "변환 가능");
                }
            }
            return rows;
        }

        private static bool HasVfxStyleOverride(MaterialPropertyBlock block, Shader source)
        {
            if (block.HasProperty("_VfxStyleStrength")) return true;
            for (int i = 0; i < source.GetPropertyCount(); i++)
            {
                if (source.GetPropertyType(i) == ShaderPropertyType.Color && block.HasProperty(source.GetPropertyName(i))) return true;
            }
            return false;
        }

        private static ConversionStamp ReadStamp(Material material)
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(material));
            if (importer == null || string.IsNullOrEmpty(importer.userData)) return null;
            try
            {
                var stamp = JsonUtility.FromJson<ConversionStamp>(importer.userData);
                return stamp != null && stamp.kind == StampKind && !string.IsNullOrEmpty(stamp.sourceGuid) ? stamp : null;
            }
            catch (ArgumentException) { return null; }
        }

        private static Material ResolveOriginal(Material material)
        {
            var stamp = ReadStamp(material);
            if (stamp == null) return material;
            string path = AssetDatabase.GUIDToAssetPath(stamp.sourceGuid);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().FirstOrDefault(m =>
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long id) && guid == stamp.sourceGuid && id == stamp.sourceLocalId);
        }

        public static StageStyleResult Apply(GameObject[] roots, StageStylePreset preset, string outputFolder,
            bool includeInactive = true, bool simplifyPbr = false, bool refreshExisting = false, StageStylePalette palette = null)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play를 중지하세요.");
            if (preset == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(preset, out string presetGuid, out long presetId))
                throw new ArgumentException("저장된 스타일 프리셋을 선택하세요.");
            if (!IsValidOutputFolder(outputFolder)) throw new ArgumentException("출력 폴더는 Assets 아래여야 합니다.");
            var shader = Shader.Find(ShaderName);
            if (!preset.IsVfx && (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader)))
                throw new InvalidOperationException("스타일 셰이더를 사용할 수 없습니다.");
            // Character palettes and lossy map simplification are intentionally ignored.
            if (preset.PreserveCharacterColors || preset.IsVfx) palette = null;
            string paletteGuid = "";
            if (palette != null && !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(palette, out paletteGuid, out long paletteId))
                throw new ArgumentException("저장된 색 테마 에셋을 선택하세요.");
            var rows = Analyze(roots, includeInactive, simplifyPbr && !preset.PreserveCharacterColors, preset.IsVfx);
            var result = new StageStyleResult { SkippedSlots = rows.Count(r => !r.CanApply) };
            if (!rows.Any(r => r.CanApply)) return result;
            EnsureFolder(outputFolder);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Stage Style");
            var converted = new Dictionary<Material, Material>();
            try
            {
                foreach (var rendererRows in rows.Where(r => r.CanApply).GroupBy(r => r.Renderer))
                {
                    var renderer = rendererRows.Key;
                    var materials = renderer.sharedMaterials;
                    bool changed = false;
                    foreach (var row in rendererRows)
                    {
                        try
                        {
                            if (!converted.TryGetValue(row.Source, out var target))
                            {
                                target = ConvertMaterial(row.Source, preset, presetGuid, palette, paletteGuid, shader, outputFolder, refreshExisting, result);
                                converted.Add(row.Source, target);
                            }
                            if (materials[row.Index] == target) continue;
                            materials[row.Index] = target;
                            result.ChangedSlots++;
                            changed = true;
                        }
                        catch (Exception ex) { result.Errors.Add(renderer.name + ": " + ex.Message); }
                    }
                    if (!changed) continue;
                    Undo.RecordObject(renderer, "Apply Stage Style");
                    renderer.sharedMaterials = materials;
                    if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    EditorSceneManager.MarkSceneDirty(renderer.gameObject.scene);
                }
            }
            finally { Undo.CollapseUndoOperations(group); }
            SceneView.RepaintAll();
            return result;
        }

        private static Material ConvertMaterial(Material source, StageStylePreset preset, string presetGuid, StageStylePalette palette, string paletteGuid, Shader shader,
            string folder, bool refresh, StageStyleResult result)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string sourceGuid, out long sourceId);
            var safeName = new string(source.name.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_').Take(32).ToArray());
            string cacheKey = $"{sourceGuid}:{sourceId}:{presetGuid}:{paletteGuid}:{ColorPolicyVersion}";
            if (preset.IsVfx) cacheKey += ":vfx" + StageVfxStyleShaders.Version;
            string cacheHash;
            using (var hash = SHA256.Create()) cacheHash = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(cacheKey))).Replace("-", "").Substring(0, 32);
            string path = $"{folder}/{safeName}_{cacheHash}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            // The GUID + subasset ID is the identity, even if the source asset was renamed.
            if (material == null && AssetDatabase.IsValidFolder(folder))
            {
                material = AssetDatabase.FindAssets("t:Material", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => string.Equals(Path.GetDirectoryName(p)?.Replace('\\', '/'), folder, StringComparison.OrdinalIgnoreCase))
                    .Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(m =>
                    {
                        var stamp = ReadStamp(m);
                        return stamp != null && stamp.sourceGuid == sourceGuid && stamp.sourceLocalId == sourceId && stamp.presetGuid == presetGuid
                            && (stamp.paletteGuid ?? "") == paletteGuid && stamp.colorPolicyVersion == ColorPolicyVersion && stamp.vfx == preset.IsVfx
                            && (!preset.IsVfx || stamp.vfxStyleVersion == StageVfxStyleShaders.Version);
                    });
                if (material != null) path = AssetDatabase.GetAssetPath(material);
            }
            if (material == null && File.Exists(path)) throw new IOException("출력 경로에 다른 에셋이 존재합니다: " + path);
            bool fresh = material == null;
            if (!fresh)
            {
                var oldStamp = ReadStamp(material);
                if (oldStamp == null || oldStamp.sourceGuid != sourceGuid || oldStamp.sourceLocalId != sourceId || oldStamp.presetGuid != presetGuid
                    || (oldStamp.paletteGuid ?? "") != paletteGuid || oldStamp.colorPolicyVersion != ColorPolicyVersion || oldStamp.vfx != preset.IsVfx
                    || (preset.IsVfx && oldStamp.vfxStyleVersion != StageVfxStyleShaders.Version))
                {
                    throw new IOException("생성 도구 소유의 재질이 아니므로 덮어쓰지 않습니다: " + path);
                }
                result.ReusedMaterials++;
                if (!refresh) return material;
                Undo.RecordObject(material, "Refresh Stage Style Material");
            }
            else
            {
                material = new Material(preset.IsVfx ? source.shader : shader) { name = source.name + "_" + preset.name };
            }

            if (preset.IsVfx)
            {
                material.shader = source.shader;
                material.CopyPropertiesFromMaterial(source);
                material.shader = Shader.Find(StageVfxStyleShaders.GetTargetName(source.shader));
                material.renderQueue = source.renderQueue;
                preset.ApplyToVfx(material);
            }
            else
            {
                material.shader = shader;
                string map = source.HasProperty("_BaseMap") ? "_BaseMap" : source.HasProperty("_MainTex") ? "_MainTex" : null;
                material.SetTexture("_BaseMap", map == null ? null : source.GetTexture(map));
                material.SetTextureScale("_BaseMap", map == null ? Vector2.one : source.GetTextureScale(map));
                material.SetTextureOffset("_BaseMap", map == null ? Vector2.zero : source.GetTextureOffset(map));
                material.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
                material.SetColor("_EmissionColor", source.HasProperty("_EmissionColor") && (source.shader.name == ShaderName || source.IsKeywordEnabled("_EMISSION")) ? source.GetColor("_EmissionColor") : Color.black);
                material.SetFloat("_Cull", ReadFloat(source, "_Cull", 2));
                bool cutout = IsCutout(source);
                material.SetFloat("_Cutoff", ReadFloat(source, "_Cutoff", 0.5f));
                material.SetFloat("_AlphaClip", cutout ? 1 : 0);
                if (cutout) material.EnableKeyword("_ALPHATEST_ON");
                else material.DisableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
                material.renderQueue = cutout ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
                material.enableInstancing = true;
                preset.ApplyTo(material);
                if (palette != null) palette.ApplyTo(material);
            }
            if (fresh)
            {
                AssetDatabase.CreateAsset(material, path);
                var importer = AssetImporter.GetAtPath(path);
                importer.userData = JsonUtility.ToJson(new ConversionStamp { sourceGuid = sourceGuid, sourceLocalId = sourceId, presetGuid = presetGuid, paletteGuid = paletteGuid, colorPolicyVersion = ColorPolicyVersion, vfx = preset.IsVfx, vfxStyleVersion = preset.IsVfx ? StageVfxStyleShaders.Version : 0 });
                AssetDatabase.WriteImportSettingsIfDirty(path);
                result.CreatedMaterials++;
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static float ReadFloat(Material material, string property, float fallback)
        {
            return material.HasProperty(property) ? material.GetFloat(property) : fallback;
        }

        private static bool IsCutout(Material material)
        {
            return material.IsKeywordEnabled("_ALPHATEST_ON") || ReadFloat(material, "_AlphaClip", 0) > 0.5f
                || material.GetTag("RenderType", false) == "TransparentCutout" || Mathf.Approximately(ReadFloat(material, "_Mode", 0), 1);
        }

        public static GameObject SaveStyledPrefab(GameObject root, string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || root == null || EditorUtility.IsPersistent(root)
                || !root.scene.IsValid() || PrefabStageUtility.GetPrefabStage(root) != null)
            {
                throw new ArgumentException("Hierarchy의 씬 오브젝트를 선택하세요.");
            }
            if (PrefabUtility.IsPartOfPrefabInstance(root) && !PrefabUtility.IsAnyPrefabInstanceRoot(root))
                throw new ArgumentException("프리팹 인스턴스의 루트를 선택하세요.");
            string folder = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!IsValidOutputFolder(folder) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) || File.Exists(path))
                throw new ArgumentException("Assets 아래에 새로운 .prefab 경로를 지정하세요. 기존 에셋은 덮어쓰지 않습니다.");
            EnsureFolder(folder);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success || prefab == null) throw new IOException("프리팹 저장 실패: " + path);
            return prefab;
        }
    }
}
