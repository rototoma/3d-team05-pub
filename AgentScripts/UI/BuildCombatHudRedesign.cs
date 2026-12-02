using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Team05.CombatHud.Authoring
{
    // Run via Unity Pipeline:
    // unity command run_script --file AgentScripts/UI/BuildCombatHudRedesign.cs --entry Team05.CombatHud.Authoring.BuildCombatHudRedesign.Run --timeout_ms 60000
    public static class BuildCombatHudRedesign
    {
        private const string ScenePath = "Assets/01.Scenes/CombatHUD_Redesign.unity";
        private const string ArtRoot = "Assets/04.Images/UI/CombatHUD_Redesign";
        private const string SpriteDir = ArtRoot + "/Sprites";
        private const string PrefabDir = "Assets/03.Prefabs/UI/CombatHUD_Redesign";
        private const string PrefabPath = PrefabDir + "/CombatHUD_Canvas.prefab";
        private const string RenderDir = "Docs/UI/CombatHUD_Redesign";
        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // 흰색 투톤 아이콘 (아이콘 스튜디오 최종 저장본)
        private const string SkillIconDir = "Assets/04.Images/HUD/Skill/TwoTone/HUD_TwoTone_Skill_";
        private const string EnemyIconPath = "Assets/04.Images/HUD/Enemy/TwoTone/HUD_TwoTone_Enemy.png";

        // 다이아 슬롯(118) 안 스킬 아이콘 칸
        private const float SkillIconSize = 66f;
        private const float SkillIconY = 12f;

        // SHIFT(모드 전환) 띠: 80px 아이콘(그림 높이 약 52px)이 틀 안에 들어가는 크기
        private const float ModeBarHeight = 64f;
        private const float ModeWellWidth = 74f;
        private const float ModeKeyWidth = 150f;
        private const float ModeIconSize = 80f;

        // Strict solid color palette — NO gradients, NO pale/pastel washes, NO borders.
        private static readonly Color32 TrackDeep = new Color32(18, 22, 32, 232);
        private static readonly Color32 SlotDeep = new Color32(20, 25, 36, 234);
        private static readonly Color32 StripWellDeep = new Color32(14, 18, 26, 242);
        private static readonly Color32 StripBodySlate = new Color32(28, 34, 48, 228);

        private static readonly Color32 ExpFillGreen = new Color32(40, 167, 69, 255);
        private static readonly Color32 ExpTrailGold = new Color32(224, 163, 26, 255);

        private static readonly Color32 HpFillCrimson = new Color32(168, 72, 78, 255);
        private static readonly Color32 HpTrailAmber = new Color32(194, 144, 72, 255);
        private static readonly Color32 HpHealGreen = new Color32(40, 167, 69, 255);

        private static readonly Color32 ModeLightGold = new Color32(229, 169, 28, 255);
        private static readonly Color32 ModeDarkAmethyst = new Color32(125, 66, 229, 255);

        private static readonly Color32 TextWhite = new Color32(255, 255, 255, 255);
        private static readonly Color32 TextIvory = new Color32(242, 237, 226, 255);
        private static readonly Color32 KeycapFill = new Color32(239, 236, 228, 255);
        private static readonly Color32 KeycapText = new Color32(20, 25, 36, 255);
        private static readonly Color32 CooldownShade = new Color32(10, 13, 20, 210);
        private static readonly Color32 FailRed = new Color32(214, 40, 40, 255);

        private static Sprite _solid;
        private static Sprite _chamferBar;
        private static Sprite _skewLeft;
        private static Sprite _skewRight;
        private static Sprite _roundedDiamond;
        private static Sprite _pill;
        private static Sprite _crosshairSprite;
        private static Sprite _emptyIconPlaceholder;
        private static Sprite _iconLightBasic;
        private static Sprite _iconDarkBasic;
        private static Sprite _iconLightStrong;
        private static Sprite _iconDarkStrong;
        private static Sprite _iconLightUltimate;
        private static Sprite _iconDarkUltimate;
        private static Sprite _iconDodge;
        private static Sprite _iconModeSwitch;
        private static Sprite _iconEnemy;
        private static TMP_FontAsset _koreanFont;
        private static TMP_FontAsset _latinFont;

        public static async Task<string> Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Stop Play Mode before building CombatHUD_Redesign.");
            }

            // Preserve any other currently open scenes without modifying their dirty state.
            var otherScenes = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(i => SceneManager.GetSceneAt(i))
                .Where(s => s.path != ScenePath && !string.IsNullOrEmpty(s.path))
                .ToArray();
            var dirtyBefore = otherScenes.Select(s => s.isDirty).ToArray();

            Directory.CreateDirectory(SpriteDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(RenderDir);

            GenerateSolidSprites();
            LoadFonts();
            LoadIconSprites();

            Scene scene;
            if (otherScenes.Length == 0)
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            else
            {
                // Close any stray untitled scenes first so Unity allows additive NewScene.
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    var s = SceneManager.GetSceneAt(i);
                    if (string.IsNullOrEmpty(s.path) && SceneManager.sceneCount > 1)
                    {
                        EditorSceneManager.CloseScene(s, true);
                    }
                }

                var oldTarget = SceneManager.GetSceneByPath(ScenePath);
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                if (oldTarget.IsValid() && oldTarget.isLoaded)
                {
                    EditorSceneManager.CloseScene(oldTarget, true);
                }
            }

            // Preview camera (solid neutral background, no backdrop image)
            var camGo = new GameObject("Main Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(34, 40, 48, 255);
            cam.cullingMask = 0;
            cam.orthographic = true;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;

            // Gameplay HUD Canvas (saved as reusable prefab)
            var hudCanvas = CreateCanvas("CombatHUD", 0);
            var uiManagerGo = new GameObject("@UIManager", typeof(UIManager));
            var uiManager = uiManagerGo.GetComponent<UIManager>();

            // 1. PlayerStatusPanel (Top full-width EXP bar + Top-Left HP bar with centered text)
            var playerStatus = BuildPlayerStatus(hudCanvas.transform);

            // 2. RemainingEnemiesPanel (Top-Right 1-row inline: [Empty Icon Well] + 남은 적 수 + 20)
            var remainingMonster = BuildRemainingEnemies(hudCanvas.transform);

            // 3. Crosshair + Twin Mana Arcs (Center)
            var manaGauge = BuildCrosshairAndMana(hudCanvas.transform);

            // 4. ActionBar (Bottom-Right 4-Diamond Cross + Southeast 45° 2-Charge + Left-Bottom SHIFT bar)
            var actionBar = BuildActionBar(hudCanvas.transform);

            // Wire UIManager references
            var uiSo = new SerializedObject(uiManager);
            uiSo.FindProperty("_playerStatus").objectReferenceValue = playerStatus;
            uiSo.FindProperty("_actionBar").objectReferenceValue = actionBar;
            uiSo.FindProperty("_remainingMonster").objectReferenceValue = remainingMonster;
            uiSo.FindProperty("_manaGauge").objectReferenceValue = manaGauge;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            // EventSystem (Input System UI module matching project scenes)
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // Save reusable CombatHUD prefab
            PrefabUtility.SaveAsPrefabAssetAndConnect(hudCanvas.gameObject, PrefabPath, InteractionMode.AutomatedAction);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException("Failed to save scene: " + ScenePath);
            }

            // Ensure originally open other scenes were not dirtied
            for (int i = 0; i < otherScenes.Length; i++)
            {
                if (otherScenes[i].IsValid() && otherScenes[i].isDirty != dirtyBefore[i])
                {
                    throw new InvalidOperationException("Original scene dirty state changed: " + otherScenes[i].path);
                }
            }

            // Render isolated 1920x1080 preview PNG (UI only, no backdrop) for visual inspection
            await RenderPreview(hudCanvas, 1920, 1080, RenderDir + "/CombatHUD_Redesign_1920x1080.png");

            Selection.activeGameObject = hudCanvas.gameObject;
            AssetDatabase.SaveAssets();
            return "OK: Built " + ScenePath + " and " + PrefabPath;
        }

        private static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            canvas.planeDistance = 100f;
            canvas.sortingOrder = sortingOrder;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            scaler.scaleFactor = 1f;
            scaler.dynamicPixelsPerUnit = 1f;
            return canvas;
        }

        // 1. Top Full-Width EXP Bar + Top-Left HP Bar (No borders, Solid colors only)
        private static UI_PlayerStatus BuildPlayerStatus(Transform hudRoot)
        {
            // Stretch across full HUD so ExperienceTrack can anchor top-stretch and HealthTrack top-left.
            var root = CreateRect("PlayerStatusPanel", hudRoot, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var status = root.gameObject.AddComponent<UI_PlayerStatus>();

            // Top Full-Width EXP Bar (y=0, full width 1920, height 12px)
            var expTrack = CreateImage("ExperienceTrack", root, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 12f), _solid, TrackDeep);
            var expTrail = CreateFilledImage("ExperienceTrail", expTrack.transform, _solid, ExpTrailGold, 0.68f);
            var expFill = CreateFilledImage("ExperienceFill", expTrack.transform, _solid, ExpFillGreen, 0.68f);

            var expTrailBar = expTrack.gameObject.AddComponent<UI_TrailBar>();
            var expSo = new SerializedObject(expTrailBar);
            expSo.FindProperty("_fill").objectReferenceValue = expFill;
            expSo.FindProperty("_trail").objectReferenceValue = expTrail;
            expSo.FindProperty("_decreaseColor").colorValue = ExpTrailGold;
            expSo.FindProperty("_increaseColor").colorValue = ExpTrailGold;
            expSo.FindProperty("_wrapOnDecrease").boolValue = true;
            expSo.ApplyModifiedPropertiesWithoutUndo();

            // Top-Left HP Bar (x=52, y=-52, 560x36, chamfered ends via Mask, zero border)
            var hpTrack = CreateImage("HealthTrack", root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(52f, -52f), new Vector2(560f, 36f), _chamferBar, TrackDeep, true);
            var hpMask = hpTrack.gameObject.AddComponent<Mask>();
            hpMask.showMaskGraphic = true;

            var hpTrail = CreateFilledImage("HealthTrail", hpTrack.transform, _solid, HpTrailAmber, 0.89f);
            var hpFill = CreateFilledImage("HealthFill", hpTrack.transform, _solid, HpFillCrimson, 0.76f);

            var hpValue = CreateText("HealthValue", hpTrack.transform, "760 / 1,000",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                25f, TextWhite, TextAlignmentOptions.Center, _latinFont, FontStyles.Bold);

            var hpTrailBar = hpTrack.gameObject.AddComponent<UI_TrailBar>();
            var hpSo = new SerializedObject(hpTrailBar);
            hpSo.FindProperty("_fill").objectReferenceValue = hpFill;
            hpSo.FindProperty("_trail").objectReferenceValue = hpTrail;
            hpSo.FindProperty("_decreaseColor").colorValue = HpTrailAmber;
            hpSo.FindProperty("_increaseColor").colorValue = HpHealGreen;
            hpSo.FindProperty("_wrapOnDecrease").boolValue = false;
            hpSo.ApplyModifiedPropertiesWithoutUndo();

            // Clean text-only Level label directly above the left edge of the HP bar (no box/border)
            var levelText = CreateText("Level", root, "Lv: 12",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(58f, -20f), new Vector2(140f, 26f),
                20f, TextIvory, TextAlignmentOptions.BottomLeft, _latinFont, FontStyles.Bold);

            var statusSo = new SerializedObject(status);
            statusSo.FindProperty("_level").objectReferenceValue = levelText;
            statusSo.FindProperty("_healthText").objectReferenceValue = hpValue;
            statusSo.FindProperty("_healthTrailBar").objectReferenceValue = hpTrailBar;
            statusSo.FindProperty("_expTrailBar").objectReferenceValue = expTrailBar;
            statusSo.ApplyModifiedPropertiesWithoutUndo();

            return status;
        }

        // 2. Top-Right 1-Row Inline Remaining Enemies Strip ([Empty Icon Well] + 남은 적 수 + 20)
        private static UI_RemainingMonster BuildRemainingEnemies(Transform hudRoot)
        {
            var root = CreateRect("RemainingEnemiesPanel", hudRoot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-48f, -50f), new Vector2(300f, 46f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var controller = root.gameObject.AddComponent<UI_RemainingMonster>();
            var fx = root.gameObject.AddComponent<UI_RemainingMonsterFX>();

            // Left Icon Well (56x46, deeper solid slate, angled left edge)
            var iconWell = CreateImage("IconWell", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), Vector2.zero, new Vector2(56f, 46f), _skewLeft, StripWellDeep, true);

            // 몬스터 아이콘 (흰색 투톤)
            var enemyIcon = CreateImage("EnemyIcon", iconWell.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(2f, 0f), new Vector2(34f, 34f), _iconEnemy, Color.white);
            enemyIcon.preserveAspect = true;

            // Right Body Strip (244x46, solid slate, angled right edge)
            var body = CreateImage("InfoStrip", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(244f, 46f), _skewRight, StripBodySlate, true);

            CreateText("Title", body.transform, "남은 적 수",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(18f, 0f), new Vector2(124f, 34f),
                20f, TextIvory, TextAlignmentOptions.MidlineLeft, _koreanFont, FontStyles.Normal);

            var countText = CreateText("RemainingCount", body.transform, "20",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-24f, 0f), new Vector2(96f, 38f),
                28f, TextWhite, TextAlignmentOptions.MidlineRight, _latinFont, FontStyles.Bold);

            var fxSo = new SerializedObject(fx);
            fxSo.FindProperty("_group").objectReferenceValue = group;
            fxSo.FindProperty("_count").objectReferenceValue = countText;
            fxSo.FindProperty("_icon").objectReferenceValue = enemyIcon.rectTransform;
            fxSo.FindProperty("_nearClearCountColor").colorValue = ModeLightGold;
            fxSo.FindProperty("_clearColor").colorValue = ExpFillGreen;
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("_remainingText").objectReferenceValue = countText;
            ctrlSo.FindProperty("_fx").objectReferenceValue = fx;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        // 3. Center Crosshair + Twin Mana Arcs (Solid colors, zero glow gradient)
        private static UI_CrosshairManaGauge BuildCrosshairAndMana(Transform hudRoot)
        {
            var crosshair = CreateImage("Crosshair", hudRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f), _crosshairSprite, ModeLightGold);

            var manaRect = CreateRect("CrosshairManaGauge", hudRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var gauge = manaRect.gameObject.AddComponent<UI_CrosshairManaGauge>();

            var so = new SerializedObject(gauge);
            so.FindProperty("_crosshair").objectReferenceValue = crosshair.rectTransform;
            so.FindProperty("_radius").floatValue = 46f;
            so.FindProperty("_thickness").floatValue = 4.5f;
            so.FindProperty("_glowAlpha").floatValue = 0f;
            so.FindProperty("_lightColor").colorValue = ModeLightGold;
            so.FindProperty("_darkColor").colorValue = ModeDarkAmethyst;
            so.FindProperty("_trackColor").colorValue = TrackDeep;
            so.FindProperty("_spentColor").colorValue = TextWhite;
            so.FindProperty("_tickColor").colorValue = TextIvory;
            so.FindProperty("_sealTickColor").colorValue = ModeDarkAmethyst;
            so.FindProperty("_failColor").colorValue = FailRed;
            so.FindProperty("_lightCrosshairColor").colorValue = ModeLightGold;
            so.FindProperty("_darkCrosshairColor").colorValue = ModeDarkAmethyst;
            so.ApplyModifiedPropertiesWithoutUndo();

            return gauge;
        }

        // 4. Bottom-Right Borderless 4-Diamond Cross + Left-Bottom Horizontal SHIFT Bar
        private static UI_ActionBar BuildActionBar(Transform hudRoot)
        {
            // Anchor bottom-right, cluster center matches ForestStage & wireframe proportions.
            var root = CreateRect("ActionBar", hudRoot, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-52f, 34f), new Vector2(496f, 306f));
            var actionBar = root.gameObject.AddComponent<UI_ActionBar>();
            var barFx = root.gameObject.AddComponent<UI_ActionBarFX>();

            // Cluster center inside 496x306 box (origin bottom-left of box -> right side for diamonds)
            var center = new Vector2(336f, 152f);
            const float step = 74f;

            // 시작 모드가 빛이므로 슬롯에는 빛 아이콘을 넣어 둔다 (모드 전환 때 UI_ActionBar가 바꿈)
            var primary = BuildDiamondSkillSlot("Primary", root, center + new Vector2(-step, 0f), "M1", false, _iconLightBasic);
            var secondary = BuildDiamondSkillSlot("Secondary", root, center + new Vector2(0f, step), "M2", false, _iconLightStrong);
            var skillQ = BuildDiamondSkillSlot("SkillQ", root, center + new Vector2(step, 0f), "Q", false, _iconLightUltimate);
            var dodge = BuildDiamondSkillSlot("Dodge", root, center + new Vector2(0f, -step), "SPACE", true, _iconDodge);

            // Bottom-Left Horizontal ModeSwitch Bar ([Icon Well] + SHIFT, zero border, no pip)
            // 세로 가운데(y=49)를 유지한 채 아이콘이 들어가도록 높이를 키운다
            var modeRoot = CreateRect("ModeSwitch", root, Vector2.zero, Vector2.zero,
                new Vector2(0f, 0f), new Vector2(0f, 49f - ModeBarHeight * 0.5f),
                new Vector2(ModeWellWidth + ModeKeyWidth, ModeBarHeight));

            var modeIconWell = CreateImage("IconWell", modeRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), Vector2.zero, new Vector2(ModeWellWidth, ModeBarHeight), _skewLeft, StripWellDeep, true);

            // 모드 전환 아이콘. UI_ActionBarFX가 이 RectTransform을 돌리고 배율을 1로 되돌리므로 크기는 sizeDelta로 정한다
            var modeIcon = CreateImage("Icon", modeIconWell.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(3f, 0f), new Vector2(ModeIconSize, ModeIconSize), _iconModeSwitch, Color.white);
            modeIcon.preserveAspect = true;

            var modeKeyZone = CreateImage("KeyZone", modeRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(ModeWellWidth, 0f), new Vector2(ModeKeyWidth, ModeBarHeight), _skewRight, StripBodySlate, true);
            CreateText("Key", modeKeyZone.transform, "SHIFT",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-3f, 0f), Vector2.zero,
                22f, TextWhite, TextAlignmentOptions.Center, _latinFont, FontStyles.Bold);

            // Wire UI_ActionBarFX
            var fxSo = new SerializedObject(barFx);
            fxSo.FindProperty("_lightColor").colorValue = ModeLightGold;
            fxSo.FindProperty("_darkColor").colorValue = ModeDarkAmethyst;
            fxSo.FindProperty("_modeIcon").objectReferenceValue = modeIcon.rectTransform;
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire UI_ActionBar
            var barSo = new SerializedObject(actionBar);
            barSo.FindProperty("_firstSlot").objectReferenceValue = primary;
            barSo.FindProperty("_secondarySlot").objectReferenceValue = secondary;
            barSo.FindProperty("_skillQSlot").objectReferenceValue = skillQ;
            barSo.FindProperty("_dodgeSlot").objectReferenceValue = dodge;
            barSo.FindProperty("_fx").objectReferenceValue = barFx;
            barSo.FindProperty("_dodgeStartMaxCharges").intValue = 2;
            barSo.FindProperty("_firstLightIcon").objectReferenceValue = _iconLightBasic;
            barSo.FindProperty("_firstDarkIcon").objectReferenceValue = _iconDarkBasic;
            barSo.FindProperty("_secondaryLightIcon").objectReferenceValue = _iconLightStrong;
            barSo.FindProperty("_secondaryDarkIcon").objectReferenceValue = _iconDarkStrong;
            barSo.FindProperty("_skillQLightIcon").objectReferenceValue = _iconLightUltimate;
            barSo.FindProperty("_skillQDarkIcon").objectReferenceValue = _iconDarkUltimate;
            barSo.ApplyModifiedPropertiesWithoutUndo();

            return actionBar;
        }

        private static UI_ChargeSkillSlot BuildDiamondSkillSlot(string name, Transform parent, Vector2 position,
            string keyLabel, bool showCharges, Sprite iconSprite)
        {
            const float diamondSize = 118f;
            var slotRect = CreateRect(name, parent, Vector2.zero, Vector2.zero,
                new Vector2(0.5f, 0.5f), position, new Vector2(diamondSize, diamondSize));

            var slot = slotRect.gameObject.AddComponent<UI_ChargeSkillSlot>();
            var fx = slotRect.gameObject.AddComponent<UI_SkillSlotFX>();

            // Solid borderless rounded diamond backing
            var back = CreateImage("DiamondBack", slotRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diamondSize, diamondSize), _roundedDiamond, SlotDeep);

            // 스킬 아이콘 (흰색 투톤, Color.white, preserveAspect = true). 아래 키 글자와 겹치지 않게 살짝 위
            var icon = CreateImage("Icon", slotRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, SkillIconY), new Vector2(SkillIconSize, SkillIconSize), iconSprite, Color.white);
            icon.preserveAspect = true;

            // Radial cooldown overlay clipped cleanly by RoundedDiamond sprite
            var cooldownOverlay = CreateImage("CooldownOverlay", slotRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diamondSize, diamondSize), _roundedDiamond, CooldownShade);
            cooldownOverlay.type = Image.Type.Filled;
            cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
            cooldownOverlay.fillClockwise = true;
            cooldownOverlay.fillAmount = 0f;
            cooldownOverlay.enabled = false;

            // Flash image (solid white/red press & deny feedback)
            var flash = CreateImage("Flash", slotRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diamondSize, diamondSize), _roundedDiamond, new Color(1f, 1f, 1f, 0f));

            // Cooldown seconds text
            var cdText = CreateText("CooldownSeconds", slotRect, "0.0",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 8f), new Vector2(84f, 36f),
                24f, TextWhite, TextAlignmentOptions.Center, _latinFont, FontStyles.Bold);
            cdText.enabled = false;

            // Key text only (no KeyTag pill shape) — bold, slightly larger, cleanly inside lower diamond
            float keyFontSize = keyLabel.Length >= 5 ? 15.5f : 17f;
            CreateText("Key", slotRect, keyLabel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -26f), new Vector2(76f, 24f),
                keyFontSize, TextWhite, TextAlignmentOptions.Center, _latinFont, FontStyles.Bold);

            // Southeast 45° 2-Charge Bars (for Dodge; cleanly separated outside southeast edge)
            var chargesRoot = CreateRect("SoutheastCharges", slotRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(40f, -34f), new Vector2(56f, 8f));
            chargesRoot.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var chargeCells = new RectTransform[2];
            var chargeReady = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var cell = CreateRect("Charge_" + (i + 1), chargesRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -14.5f : 14.5f, 0f), new Vector2(24f, 7f));
                CreateImage("Empty", cell, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero, _pill, StripWellDeep, true);
                var ready = CreateImage("Ready", cell, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero, _pill, ModeLightGold, false);
                ready.type = Image.Type.Filled;
                ready.fillMethod = Image.FillMethod.Horizontal;
                ready.fillOrigin = (int)Image.OriginHorizontal.Left;
                ready.fillAmount = 1f;
                chargeCells[i] = cell;
                chargeReady[i] = ready;
            }
            chargesRoot.gameObject.SetActive(showCharges);

            // Wire UI_SkillSlotFX (solid colors, no border frame)
            var fxSo = new SerializedObject(fx);
            fxSo.FindProperty("_body").objectReferenceValue = slotRect;
            fxSo.FindProperty("_icon").objectReferenceValue = icon.rectTransform;
            fxSo.FindProperty("_back").objectReferenceValue = back;
            fxSo.FindProperty("_flash").objectReferenceValue = flash;
            fxSo.FindProperty("_lightBackTint").colorValue = SlotDeep;
            fxSo.FindProperty("_darkBackTint").colorValue = new Color32(28, 22, 44, 236);
            fxSo.FindProperty("_darkChargeColor").colorValue = ModeDarkAmethyst;
            SetObjectArray(fxSo.FindProperty("_chargeCells"), chargeCells);
            SetObjectArray(fxSo.FindProperty("_chargeReady"), chargeReady);
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire UI_ChargeSkillSlot
            var slotSo = new SerializedObject(slot);
            slotSo.FindProperty("_icon").objectReferenceValue = icon;
            slotSo.FindProperty("_cooldownOverlay").objectReferenceValue = cooldownOverlay;
            slotSo.FindProperty("_cooldownSeconds").objectReferenceValue = cdText;
            slotSo.FindProperty("_fx").objectReferenceValue = fx;
            slotSo.FindProperty("_chargeRoot").objectReferenceValue = chargesRoot.gameObject;
            SetObjectArray(slotSo.FindProperty("_chargeGauges"), chargeReady);
            slotSo.ApplyModifiedPropertiesWithoutUndo();

            return slot;
        }

        private static void SetObjectArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta, Sprite sprite, Color color, bool sliced = false)
        {
            var rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        private static Image CreateFilledImage(string name, Transform parent, Sprite sprite, Color color, float fillAmount)
        {
            var img = CreateImage(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, sprite, color);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = fillAmount;
            return img;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string value,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta,
            float fontSize, Color color, TextAlignmentOptions alignment, TMP_FontAsset font, FontStyles style)
        {
            var rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = value;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void LoadFonts()
        {
            _koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/08.Fonts/RIDIBatang SDF.asset");
            if (_koreanFont == null)
            {
                _koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/04.Images/UI/LumenHUD/Fonts/LumenHUD_Korean.asset");
            }
            _latinFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (_koreanFont == null || _latinFont == null)
            {
                throw new InvalidOperationException("Required TMP font assets not found in project.");
            }
        }

        private static void LoadIconSprites()
        {
            _iconLightBasic = LoadSprite(SkillIconDir + "Light_Basic.png");
            _iconDarkBasic = LoadSprite(SkillIconDir + "Dark_Basic.png");
            _iconLightStrong = LoadSprite(SkillIconDir + "Light_Strong.png");
            _iconDarkStrong = LoadSprite(SkillIconDir + "Dark_Strong.png");
            _iconLightUltimate = LoadSprite(SkillIconDir + "Light_Ultimate.png");
            _iconDarkUltimate = LoadSprite(SkillIconDir + "Dark_Ultimate.png");
            _iconDodge = LoadSprite(SkillIconDir + "Dodge.png");
            _iconModeSwitch = LoadSprite(SkillIconDir + "ModeSwitch.png");
            _iconEnemy = LoadSprite(EnemyIconPath);
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("Required icon sprite not found: " + path);
            }

            return sprite;
        }

        private static void GenerateSolidSprites()
        {
            // 1. Pure Solid White (8x8)
            _solid = WriteSprite("Solid", 8, 8, Vector4.zero, (x, y) => Color.white);

            // 2. ChamferBar (64x36, 8px 45° chamfer on both left & right ends, 9-sliced)
            _chamferBar = WriteSprite("ChamferBar", 64, 36, new Vector4(10, 4, 10, 4), (x, y) =>
            {
                float dy = Mathf.Abs((y + 0.5f) - 18f);
                float cut = Mathf.Max(0f, dy - 10f);
                float dLeft = (x + 0.5f) - cut;
                float dRight = (64f - (x + 0.5f)) - cut;
                float a = Mathf.Clamp01(Mathf.Min(dLeft, dRight));
                return new Color(1f, 1f, 1f, a);
            });

            // 3. SkewStripLeft (64x46, angled left edge 8px, straight right edge)
            _skewLeft = WriteSprite("SkewStripLeft", 64, 46, new Vector4(12, 4, 4, 4), (x, y) =>
            {
                float t = (y + 0.5f) / 46f;
                float edgeX = t * 8f;
                float a = Mathf.Clamp01((x + 0.5f) - edgeX);
                return new Color(1f, 1f, 1f, a);
            });

            // 4. SkewStripRight (64x46, straight left edge, angled right edge 8px)
            _skewRight = WriteSprite("SkewStripRight", 64, 46, new Vector4(4, 4, 12, 4), (x, y) =>
            {
                float t = (y + 0.5f) / 46f;
                float edgeX = 64f - (1f - t) * 8f;
                float a = Mathf.Clamp01(edgeX - (x + 0.5f));
                return new Color(1f, 1f, 1f, a);
            });

            // 5. RoundedDiamond (256x256, 45° rotated rounded square, pure solid white, zero border)
            _roundedDiamond = WriteSprite("RoundedDiamond", 256, 256, Vector4.zero, (x, y) =>
            {
                float cx = (x + 0.5f) - 128f;
                float cy = (y + 0.5f) - 128f;
                const float invSqrt2 = 0.70710678f;
                float rx = Mathf.Abs((cx + cy) * invSqrt2);
                float ry = Mathf.Abs((-cx + cy) * invSqrt2);
                const float half = 84f;
                const float rad = 18f;
                float qx = Mathf.Max(rx - (half - rad), 0f);
                float qy = Mathf.Max(ry - (half - rad), 0f);
                float dist = Mathf.Sqrt(qx * qx + qy * qy) - rad;
                float a = Mathf.Clamp01(0.5f - dist);
                return new Color(1f, 1f, 1f, a);
            });

            // 6. Pill (64x32, solid stadium capsule, 9-sliced)
            _pill = WriteSprite("Pill", 64, 32, new Vector4(16, 4, 16, 4), (x, y) =>
            {
                float px = (x + 0.5f) - 32f;
                float py = (y + 0.5f) - 16f;
                float qx = Mathf.Max(Mathf.Abs(px) - 16f, 0f);
                float dist = Mathf.Sqrt(qx * qx + py * py) - 15.2f;
                float a = Mathf.Clamp01(0.5f - dist);
                return new Color(1f, 1f, 1f, a);
            });

            // 7. Crosshair (64x64, crisp 4-tick + center diamond)
            _crosshairSprite = WriteSprite("Crosshair", 64, 64, Vector4.zero, (x, y) =>
            {
                float cx = (x + 0.5f) - 32f;
                float cy = (y + 0.5f) - 32f;
                bool vTick = Mathf.Abs(cx) <= 1.2f && Mathf.Abs(cy) >= 7f && Mathf.Abs(cy) <= 16f;
                bool hTick = Mathf.Abs(cy) <= 1.2f && Mathf.Abs(cx) >= 7f && Mathf.Abs(cx) <= 16f;
                bool centerDot = Mathf.Abs(cx) + Mathf.Abs(cy) <= 2.4f;
                return (vTick || hTick || centerDot) ? Color.white : Color.clear;
            });

            // 8. Empty transparent icon placeholder (64x64) so Icon Images keep Color.white for 1-click swap
            _emptyIconPlaceholder = WriteSprite("IconPlaceholder_Empty", 64, 64, Vector4.zero, (x, y) => Color.clear);
        }

        private static Sprite WriteSprite(string name, int width, int height, Vector4 border, Func<int, int, Color> pixel)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = pixel(x, y);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            var path = SpriteDir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Failed to import sprite: " + path);
            return sprite;
        }

        private static async Task RenderPreview(Canvas originalHud, int width, int height, string outputPath)
        {
            var preview = EditorSceneManager.NewPreviewScene();
            var camObj = EditorUtility.CreateGameObjectWithHideFlags(
                "CombatHUD_OffscreenCamera", HideFlags.HideAndDontSave, typeof(Camera));
            SceneManager.MoveGameObjectToScene(camObj, preview);
            var camera = camObj.GetComponent<Camera>();
            camera.enabled = false;
            camera.scene = preview;
            camera.orthographic = true;
            camera.orthographicSize = height / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(34, 40, 48, 255);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            camera.cullingMask = 1 << 5;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevActive = RenderTexture.active;
            try
            {
                camera.targetTexture = rt;
                var copy = Object.Instantiate(originalHud.gameObject, camObj.transform, false);
                copy.transform.SetParent(null, false);
                var c = copy.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = camera;
                c.planeDistance = 10f;
                copy.GetComponent<CanvasScaler>().enabled = false;
                c.scaleFactor = Mathf.Sqrt(width / 1920f * height / 1080f);

                Canvas.ForceUpdateCanvases();
                await Task.Yield();
                Canvas.ForceUpdateCanvases();
                camera.Render();

                RenderTexture.active = rt;
                var img = new Texture2D(width, height, TextureFormat.RGBA32, false);
                img.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                img.Apply();
                File.WriteAllBytes(outputPath, img.EncodeToPNG());
                Object.DestroyImmediate(img);
            }
            finally
            {
                RenderTexture.active = prevActive;
                camera.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }
    }
}
