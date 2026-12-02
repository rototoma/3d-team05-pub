using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Team05.StageMap.Editor
{
    public sealed class StageStyleWindow : EditorWindow
    {
        [SerializeField] private StageStylePreset _preset;
        [SerializeField] private StageStylePalette _palette;
        [SerializeField] private string _outputFolder = StageStyleConverter.DefaultOutputFolder;
        [SerializeField] private StageStyleOutputCategory _outputCategory;
        [SerializeField] private string _outputSubfolder = "";
        [SerializeField] private bool _includeInactive = true;
        [SerializeField] private bool _simplifyPbr;
        [SerializeField] private bool _refreshExisting;
        private List<StageStyleSlot> _rows = new List<StageStyleSlot>();
        private Vector2 _scroll;
        private string _result;
        private bool _resultIsError;
        private int _generatedCount;
        private string OutputPreferenceKey => "Team05.StageStyle.Output." + Application.dataPath;

        [MenuItem("Tools/Team05/Stage Style")]
        public static void Open()
        {
            var window = GetWindow<StageStyleWindow>("Stage Style");
            window.minSize = new Vector2(540, 700);
            var presets = StageStyleConverter.EnsureDefaultPresets();
            if (window._preset == null) window._preset = presets[1];
            window.RefreshPreview();
            window.Show();
        }

        private void OnEnable()
        {
            if (EditorPrefs.HasKey(OutputPreferenceKey + ".Category"))
            {
                int category = EditorPrefs.GetInt(OutputPreferenceKey + ".Category");
                _outputCategory = Enum.IsDefined(typeof(StageStyleOutputCategory), category) ? (StageStyleOutputCategory)category : StageStyleOutputCategory.Unspecified;
                _outputSubfolder = EditorPrefs.GetString(OutputPreferenceKey + ".Subfolder", "");
                _outputFolder = EditorPrefs.GetString(OutputPreferenceKey + ".Custom", StageStyleConverter.DefaultOutputFolder);
            }
            else if (_outputCategory == StageStyleOutputCategory.Unspecified && !string.IsNullOrEmpty(_outputFolder)
                && _outputFolder != "Assets/06.Materials/StageMap/Styling/Generated" && _outputFolder != StageStyleConverter.DefaultOutputFolder)
            {
                _outputCategory = StageStyleOutputCategory.Custom;
            }
            Selection.selectionChanged += OnSelectionChanged;
            Undo.undoRedoPerformed += OnSelectionChanged;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            Undo.undoRedoPerformed -= OnSelectionChanged;
        }

        private void OnSelectionChanged()
        {
            RefreshPreview();
            Repaint();
        }

        private void RefreshPreview()
        {
            bool character = _preset != null && _preset.PreserveCharacterColors;
            bool vfx = _preset != null && _preset.IsVfx;
            _rows = StageStyleConverter.Analyze(Selection.gameObjects, _includeInactive, _simplifyPbr && !character && !vfx, vfx);
            _generatedCount = StageStyleConverter.GetGeneratedMaterials(Selection.gameObjects, _includeInactive).Length;
            if (character)
            {
                foreach (var row in _rows.Where(r => !r.CanApply && r.Message.StartsWith("노멀·")))
                    row.Message = "캐릭터 원본 보존: 지원하지 않는 세부 맵이 있어 원본 유지";
            }
        }

        private string DrawOutputFolder()
        {
            EditorGUI.BeginChangeCheck();
            string[] categories = { "저장 분류를 선택하세요", "보스", "몬스터", "플레이어", "스테이지·맵", "공용", "직접 지정", "VFX" };
            var previousCategory = _outputCategory;
            _outputCategory = (StageStyleOutputCategory)EditorGUILayout.Popup("재질 저장 분류", (int)_outputCategory, categories);
            if (_outputCategory != previousCategory) _outputSubfolder = "";
            if (_outputCategory == StageStyleOutputCategory.Custom)
            {
                _outputFolder = EditorGUILayout.TextField("재질 출력 폴더", _outputFolder);
            }
            else if (_outputCategory != StageStyleOutputCategory.Unspecified)
            {
                _outputSubfolder = EditorGUILayout.TextField(new GUIContent("세부 폴더 (선택)", "예: Boss_Titan 또는 Forest. 비워 두면 분류별 Generated 폴더를 사용합니다."), _outputSubfolder);
            }
            bool changed = EditorGUI.EndChangeCheck();
            string outputFolder = StageStyleConverter.GetOutputFolder(_outputCategory, _outputSubfolder, _outputFolder);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("폴더 직접 선택"))
                {
                    string selected = EditorUtility.OpenFolderPanel("생성 재질 출력 폴더", Application.dataPath, "");
                    if (!string.IsNullOrEmpty(selected))
                    {
                        string relative = FileUtil.GetProjectRelativePath(selected.Replace('\\', '/'));
                        if (StageStyleConverter.IsValidOutputFolder(relative))
                        {
                            _outputCategory = StageStyleOutputCategory.Custom;
                            _outputFolder = outputFolder = relative;
                            changed = true;
                        }
                        else
                        {
                            _result = "현재 프로젝트의 Assets 하위 폴더를 선택하세요.";
                            _resultIsError = true;
                        }
                    }
                }
                using (new EditorGUI.DisabledScope(!AssetDatabase.IsValidFolder(outputFolder)))
                {
                    if (GUILayout.Button("출력 폴더 위치 찾기")) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(outputFolder));
                }
            }
            if (changed)
            {
                EditorPrefs.SetInt(OutputPreferenceKey + ".Category", (int)_outputCategory);
                EditorPrefs.SetString(OutputPreferenceKey + ".Subfolder", _outputSubfolder);
                EditorPrefs.SetString(OutputPreferenceKey + ".Custom", _outputFolder);
            }
            EditorGUILayout.HelpBox(string.IsNullOrEmpty(outputFolder) ? "재질 저장 분류를 먼저 선택하세요." : "생성 / 정리 위치: " + outputFolder, MessageType.Info);
            return outputFolder;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("선택 오브젝트 스타일 적용", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Hierarchy에서 오브젝트를 선택하세요. VFX 프리셋은 지원하는 이펙트를 단계 명암과 선명한 윤곽의 전용 셰이더로 변환합니다. 원본 재질과 프리팹은 보존합니다.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            _preset = (StageStylePreset)EditorGUILayout.ObjectField("표현 프리셋", _preset, typeof(StageStylePreset), false);
            bool character = _preset != null && _preset.PreserveCharacterColors;
            bool vfx = _preset != null && _preset.IsVfx;
            using (new EditorGUI.DisabledScope(character || vfx))
            {
                var displayed = character || vfx ? null : _palette;
                var palette = (StageStylePalette)EditorGUILayout.ObjectField("색 테마 (선택)", displayed, typeof(StageStylePalette), false);
                if (!character && !vfx) _palette = palette;
            }
            _includeInactive = EditorGUILayout.Toggle("비활성 자식 포함", _includeInactive);
            using (new EditorGUI.DisabledScope(character || vfx))
            {
                bool simplify = EditorGUILayout.Toggle(new GUIContent("PBR 세부 표현 단순화", "노멀·금속·반사·발광맵을 생략하고 기본 색/텍스처로 변환합니다. 캐릭터와 VFX는 생략하지 않습니다."), _simplifyPbr && !character && !vfx);
                if (!character && !vfx) _simplifyPbr = simplify;
            }
            _refreshExisting = EditorGUILayout.Toggle(new GUIContent("기존 변환 재질 갱신", "기존 변환 재질의 수동 수정을 원본+프리셋 값으로 교체합니다. 해당 재질을 공유하는 다른 오브젝트에도 반영됩니다."), _refreshExisting);
            if (EditorGUI.EndChangeCheck()) RefreshPreview();
            string outputFolder = DrawOutputFolder();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("기본 프리셋 선택"))
                {
                    var menu = new GenericMenu();
                    var presets = StageStyleConverter.EnsureDefaultPresets();
                    string[] labels = { "지면", "배경 소품", "캐릭터·적", "수정·상호작용", "식생·컷아웃", "VFX" };
                    for (int i = 0; i < presets.Length; i++)
                    {
                        var preset = presets[i];
                        menu.AddItem(new GUIContent(labels[i]), _preset == preset, () => { _preset = preset; RefreshPreview(); Repaint(); });
                    }
                    menu.ShowAsContext();
                }
                using (new EditorGUI.DisabledScope(_preset == null))
                {
                    if (GUILayout.Button("프리셋 위치 찾기")) EditorGUIUtility.PingObject(_preset);
                }
                if (GUILayout.Button("목록 새로고침")) RefreshPreview();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(character || vfx))
                {
                    if (GUILayout.Button("색 테마 선택"))
                    {
                        var menu = new GenericMenu();
                        menu.AddItem(new GUIContent("없음 — 원본 색 유지"), _palette == null, () => { _palette = null; Repaint(); });
                        string[] labels = { "숲", "늪", "묘지", "다크 판타지" };
                        var palettes = StageStyleConverter.EnsureDefaultPalettes();
                        for (int i = 0; i < palettes.Length; i++)
                        {
                            var palette = palettes[i];
                            menu.AddItem(new GUIContent(labels[i]), _palette == palette, () => { _palette = palette; Repaint(); });
                        }
                        menu.ShowAsContext();
                    }
                    using (new EditorGUI.DisabledScope(_palette == null))
                        if (GUILayout.Button("색 테마 위치 찾기")) EditorGUIUtility.PingObject(_palette);
                }
            }
            EditorGUILayout.HelpBox(vfx
                ? "VFX: 단계 명암·선명한 윤곽·약한 잔광을 적용합니다. LightOrb는 핵·다각형 링·회전 광선을 재구성합니다. 프리셋 Inspector에서 Style Strength / Bands / Edge Threshold / Glow를 조정하세요. 미지원 셰이더는 건너뜁니다."
                : character
                ? "캐릭터: 원본 기본 색·텍스처·UV를 유지합니다. 색 테마와 맵 단순화는 적용하지 않습니다. 씬의 조명·후처리 영향은 받습니다."
                : _palette == null ? "색 테마 없음: 색조·채도를 덧입히지 않고 명암 밝기와 가장자리 강도만 조정합니다."
                : "선택한 테마의 그림자·밝은 면·가장자리 색을 적용합니다. 씬 조명과 안개는 바꾸지 않습니다.", MessageType.Info);
            if (_simplifyPbr && !character && !vfx) EditorGUILayout.HelpBox("PBR 단순화가 켜져 있습니다. 원본의 노멀·금속·발광맵 표현은 변환 재질에 포함되지 않습니다.", MessageType.Warning);
            if (_refreshExisting) EditorGUILayout.HelpBox("갱신 시 공유 중인 변환 재질도 변경됩니다. Ctrl+Z로 되돌릴 수 있습니다.", MessageType.Warning);
            if (!string.IsNullOrEmpty(outputFolder) && !StageStyleConverter.IsValidOutputFolder(outputFolder)) EditorGUILayout.HelpBox("출력 폴더는 Assets 아래 경로로 지정하세요. 빈 폴더명·상위 경로(..)·끝 공백/마침표는 사용할 수 없습니다.", MessageType.Error);
            if (Selection.gameObjects.Any(EditorUtility.IsPersistent)) EditorGUILayout.HelpBox("Project의 원본 프리팹은 수정하지 않습니다. Hierarchy에 배치한 인스턴스를 선택하세요.", MessageType.Warning);

            int eligible = _rows.Count(r => r.CanApply);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"선택 {Selection.gameObjects.Length}개 · 변환 가능 {eligible}슬롯 · 검토/건너뜀 {_rows.Count - eligible}슬롯");
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var row in _rows)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField($"{row.Renderer.name} / {(row.IsParticleTrail ? "파티클 트레일" : "슬롯 " + row.Index)}", EditorStyles.boldLabel);
                    using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField(row.Current, typeof(Material), false);
                    if (row.Current != null) EditorGUILayout.LabelField(AssetDatabase.GetAssetPath(row.Current), EditorStyles.wordWrappedMiniLabel);
                    EditorGUILayout.LabelField(row.Message, EditorStyles.wordWrappedLabel);
                }
            }
            if (_rows.Count == 0) EditorGUILayout.LabelField("씬의 메시 오브젝트 또는 VFX 프리셋으로 파티클·트레일·라인을 선택하세요.", EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();

            using (new EditorGUI.DisabledScope(eligible == 0 || _preset == null || !StageStyleConverter.IsValidOutputFolder(outputFolder) || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("선택 오브젝트에 스타일 적용", GUILayout.Height(32)))
                {
                    try
                    {
                        var result = StageStyleConverter.Apply(Selection.gameObjects, _preset, outputFolder, _includeInactive, _simplifyPbr, _refreshExisting, _palette);
                        _result = result + (result.Errors.Count == 0 ? "" : "\n" + string.Join("\n", result.Errors));
                        _resultIsError = result.Errors.Count > 0;
                        RefreshPreview();
                    }
                    catch (Exception ex) { _result = ex.Message; _resultIsError = true; }
                }
            }
            int generatedCount = _generatedCount;
            if (generatedCount > 0)
            {
                EditorGUILayout.HelpBox("기존 생성 재질 정리: 선택 오브젝트가 사용하는 생성 재질 파일을 위 폴더로 이동합니다. 원본 재질은 제외하며, 공유하는 다른 씬·프리팹도 같은 재질 참조를 유지합니다. 파일 이동은 Ctrl+Z 대상이 아닙니다.", MessageType.Info);
            }
            using (new EditorGUI.DisabledScope(generatedCount == 0 || !StageStyleConverter.IsValidOutputFolder(outputFolder) || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button($"기존 생성 재질 {generatedCount}개를 출력 폴더로 정리"))
                {
                    try
                    {
                        int moved = StageStyleConverter.MoveGeneratedMaterials(Selection.gameObjects, outputFolder, _includeInactive);
                        _result = $"재질 {moved}개 이동: {outputFolder}";
                        _resultIsError = false;
                        RefreshPreview();
                    }
                    catch (Exception ex) { _result = ex.Message; _resultIsError = true; }
                }
            }
            using (new EditorGUI.DisabledScope(Selection.gameObjects.Length != 1 || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("선택 루트를 프리팹 / Variant로 저장"))
                {
                    var root = Selection.activeGameObject;
                    string path = EditorUtility.SaveFilePanelInProject("스타일 프리팹 저장", root.name + "_Styled", "prefab", "새 경로에 저장하세요. 원본 프리팹은 보존됩니다.");
                    if (!string.IsNullOrEmpty(path))
                    {
                        try
                        {
                            var saved = StageStyleConverter.SaveStyledPrefab(root, path);
                            _result = $"{PrefabUtility.GetPrefabAssetType(saved)} 저장: {path}";
                            _resultIsError = false;
                            EditorGUIUtility.PingObject(saved);
                        }
                        catch (Exception ex) { _result = ex.Message; _resultIsError = true; }
                    }
                }
            }
            if (!string.IsNullOrEmpty(_result)) EditorGUILayout.HelpBox(_result, _resultIsError ? MessageType.Error : MessageType.Info);
            EditorGUILayout.LabelField("Ctrl+Z: 재질 연결 복귀 · 생성한 재질 에셋은 재사용을 위해 유지 · 씬 저장은 직접 진행", EditorStyles.wordWrappedMiniLabel);
        }
    }
}
