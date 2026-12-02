using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Team05.CombatHud.Authoring
{
    // Run via Unity Pipeline (ONLY when no other tool is using the Unity Editor):
    // unity command run_script --file AgentScripts/UI/BuildAugmentSelectRedesign.cs --entry Team05.CombatHud.Authoring.BuildAugmentSelectRedesign.Run --timeout_ms 60000
    public static class BuildAugmentSelectRedesign
    {
        private const string ScenePath = "Assets/01.Scenes/CombatHUD_Redesign.unity";
        private const string CardArtDir = "Assets/04.Images/UI/CombatHUD_Redesign/AugmentCards";
        private const string HudSpriteDir = "Assets/04.Images/UI/CombatHUD_Redesign/Sprites";
        private const string TwoToneIconDir = "Assets/04.Images/HUD/Augment/TwoTone";
        private const string PrefabDir = "Assets/03.Prefabs/UI/CombatHUD_Redesign";
        private const string PrefabPath = PrefabDir + "/AugmentationSelect_Canvas.prefab";
        private const string RenderDir = "Docs/UI/CombatHUD_Redesign";
        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        private static readonly Color32 ScrimColor = new Color32(14, 17, 24, 198);
        private static readonly Color32 HeaderGoldLine = new Color32(216, 192, 128, 255);
        private static readonly Color32 TextWhite = new Color32(255, 255, 255, 255);
        private static readonly Color32 TextIvory = new Color32(242, 237, 226, 255);
        private static readonly Color32 HotkeyMuted = new Color32(196, 202, 214, 255);

        private struct CardSpec
        {
            public string GoName;
            public string AttrLabel;
            public string IconFile;
            public string Title;
            public string Description;
            public int CurrentStack;
            public int MaxStack;
            public string Hotkey;
            public Color32 CardBg;
            public Color32 BorderColor;
            public Color32 IconBack;
            public Color32 StackBg;
            public Color32 AttrBg;
            public Color32 AttrText;
        }

        private static readonly CardSpec[] Cards =
        {
            new CardSpec
            {
                GoName = "Card_Light",
                AttrLabel = "빛",
                IconFile = "HUD_TwoTone_AugIcon_BeamWidth.png",
                Title = "방사 형태 변형",
                Description = "우클릭 광선 폭 <color=#F2D27A><b>+60% → +120%</b></color>",
                CurrentStack = 1,
                MaxStack = 2,
                Hotkey = "1",
                CardBg = new Color32(34, 31, 24, 255),
                BorderColor = new Color32(216, 192, 128, 255),
                IconBack = new Color32(23, 20, 15, 255),
                StackBg = new Color32(25, 22, 16, 255),
                AttrBg = new Color32(62, 51, 30, 255),
                AttrText = new Color32(248, 240, 192, 255),
            },
            new CardSpec
            {
                GoName = "Card_Dark",
                AttrLabel = "어둠",
                IconFile = "HUD_TwoTone_AugIcon_ShadowAfterimage.png",
                Title = "그림자 잔상",
                Description = "돌진이 끝나고 <color=#C5A9FF><b>0.4초</b></color> 뒤 잔상이 같은 경로로 다시 돌진해 기본 돌진 피해의 <color=#C5A9FF><b>75%</b></color>를 줍니다.",
                CurrentStack = 0,
                MaxStack = 1,
                Hotkey = "2",
                CardBg = new Color32(30, 27, 46, 255),
                BorderColor = new Color32(156, 127, 224, 255),
                IconBack = new Color32(20, 17, 32, 255),
                StackBg = new Color32(21, 18, 36, 255),
                AttrBg = new Color32(56, 40, 92, 255),
                AttrText = new Color32(232, 216, 248, 255),
            },
            new CardSpec
            {
                GoName = "Card_Common",
                AttrLabel = "공통",
                IconFile = "HUD_TwoTone_AugIcon_Dusk.png",
                Title = "황혼",
                Description = "빛에서 어둠으로 전환하면 어둠의 검 <color=#DCE4EE><b>3자루</b></color>가 <color=#DCE4EE><b>5초</b></color>간 주위를 돌며, 명중할 때마다 공격력의 <color=#DCE4EE><b>45%</b></color>만큼 어둠 피해를 주고 빛 스택이 있는 적에게 빛 폭발을 일으킵니다.",
                CurrentStack = 0,
                MaxStack = 1,
                Hotkey = "3",
                CardBg = new Color32(29, 38, 47, 255),
                BorderColor = new Color32(184, 192, 200, 255),
                IconBack = new Color32(20, 27, 34, 255),
                StackBg = new Color32(21, 28, 36, 255),
                AttrBg = new Color32(45, 57, 74, 255),
                AttrText = new Color32(248, 248, 248, 255),
            },
        };

        private static Sprite _solid;
        private static Sprite _chamferBar;
        private static Sprite _cardBackground;
        private static Sprite _cardBorder;
        private static Sprite _cardDivider;
        private static Sprite _iconBackSprite;
        private static Sprite _iconFrameSprite;
        private static TMP_FontAsset _koreanFont;
        private static TMP_FontAsset _latinFont;

        public static async Task<string> Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Stop Play Mode before building AugmentationSelect UI.");
            }

            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(RenderDir);

            // Ensure separated white layer sprites are imported as crisp uncompressed UI Sprites
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureCardSpriteImporter(CardArtDir + "/CardBackground.png");
            ConfigureCardSpriteImporter(CardArtDir + "/CardBorder.png");
            ConfigureCardSpriteImporter(CardArtDir + "/CardDivider.png");
            ConfigureCardSpriteImporter(CardArtDir + "/IconBack.png");
            ConfigureCardSpriteImporter(CardArtDir + "/IconFrame.png");

            LoadSharedResources();

            // Open or locate CombatHUD_Redesign.unity
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            SceneManager.SetActiveScene(scene);

            // Remove any previous AugmentationSelect root in this scene so script is idempotent
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "AugmentationSelect")
                {
                    Object.DestroyImmediate(root);
                }
            }

            var augCanvas = CreateCanvas("AugmentationSelect", 10);
            SceneManager.MoveGameObjectToScene(augCanvas.gameObject, scene);

            BuildAugmentationPanel(augCanvas.transform);

            PrefabUtility.SaveAsPrefabAssetAndConnect(augCanvas.gameObject, PrefabPath, InteractionMode.AutomatedAction);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException("Failed to save scene: " + ScenePath);
            }

            var hudGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "CombatHUD");
            var hudCanvas = hudGo != null ? hudGo.GetComponent<Canvas>() : null;
            await RenderCompositePreview(hudCanvas, augCanvas, 1920, 1080,
                RenderDir + "/CombatHUD_With_AugmentSelect_1920x1080.png");
            await RenderCompositePreview(null, augCanvas, 1920, 1080,
                RenderDir + "/AugmentSelect_Redesign_1920x1080.png");

            Selection.activeGameObject = augCanvas.gameObject;
            AssetDatabase.SaveAssets();
            return "OK: Updated AugmentationSelect (unified Dark border + separated layers + IconFrame + stack counter) in " + ScenePath;
        }

        private static void BuildAugmentationPanel(Transform canvasRoot)
        {
            var panelImg = CreateImage("AugmentationPanel", canvasRoot, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _solid, ScrimColor);
            panelImg.raycastTarget = true;

            var panel = panelImg.gameObject.AddComponent<UI_AugmentationPanel>();

            var header = CreateRect("Header", panelImg.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(780f, 126f));

            CreateText("Title", header, "증강 선택",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(560f, 54f),
                44f, TextWhite, TextAlignmentOptions.Center, _koreanFont, FontStyles.Bold);

            CreateImage("Divider", header, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(520f, 2f), _solid, HeaderGoldLine);

            CreateText("Subtitle", header, "레벨 업 — 세 가지 중 하나를 선택하십시오",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -82f), new Vector2(720f, 36f),
                21f, TextIvory, TextAlignmentOptions.Center, _koreanFont, FontStyles.Normal);

            var cardRow = CreateRect("CardRow", panelImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(1416f, 620f));
            var layout = cardRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 48f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var uiCards = new UI_Augmentation[Cards.Length];
            for (int i = 0; i < Cards.Length; i++)
            {
                uiCards[i] = BuildCard(cardRow, Cards[i]);
            }

            var panelSo = new SerializedObject(panel);
            SetObjectArray(panelSo.FindProperty("_cards"), uiCards);
            panelSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UI_Augmentation BuildCard(Transform cardRow, CardSpec spec)
        {
            var cardRect = CreateRect(spec.GoName, cardRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 620f));

            cardRect.gameObject.AddComponent<CanvasGroup>();
            var button = cardRect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var aug = cardRect.gameObject.AddComponent<UI_Augmentation>();
            var cardFx = cardRect.gameObject.AddComponent<UI_AugmentCardFX>();

            // LAYER 1: Separated CardBackground (chamfered solid silhouette — independently tintable & used by FX_Dim/Flash)
            var cardBg = CreateImage("CardBackground", cardRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _cardBackground, spec.CardBg);
            cardBg.raycastTarget = true;
            button.targetGraphic = cardBg;

            // LAYER 2: Separated CardBorder (unified Dark-style outer border ONLY — independently tintable & hover-brightened)
            var cardBorder = CreateImage("CardBorder", cardRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _cardBorder, spec.BorderColor);

            // LAYER 3: Separated CardDivider (independent horizontal divider + hollow center diamond)
            CreateImage("CardDivider", cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(360f, 24f), _cardDivider, spec.BorderColor);

            // LAYER 3: IconArea (upper half above divider: IconBack + IconFrame + Icon + bottom-right StackBadge)
            var iconArea = CreateRect("IconArea", cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 137f), new Vector2(348f, 266f));

            var iconBack = CreateImage("IconBack", iconArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(256f, 256f), _iconBackSprite, spec.IconBack);

            CreateImage("IconFrame", iconArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(256f, 256f), _iconFrameSprite, spec.BorderColor);

            var iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TwoToneIconDir + "/" + spec.IconFile);
            if (iconSprite == null)
            {
                throw new InvalidOperationException("Missing TwoTone icon sprite: " + TwoToneIconDir + "/" + spec.IconFile);
            }

            var iconImg = CreateImage("Icon", iconArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176f, 176f), iconSprite, Color.white);
            iconImg.preserveAspect = true;

            // Stack Counter at bottom-right of IconArea ("현재 스택 수 / 최대 스택 수"; hidden when MaxStack <= 1)
            var stackOutline = CreateImage("StackBadge", iconArea, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-2f, 4f), new Vector2(72f, 30f), _solid, spec.BorderColor);
            var stackFill = CreateImage("Fill", stackOutline.transform, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-3f, -3f), _solid, spec.StackBg);
            var stackText = CreateText("StackText", stackFill.transform, $"{spec.CurrentStack} / {spec.MaxStack}",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                16f, spec.AttrText, TextAlignmentOptions.Center, _latinFont, FontStyles.Bold);
            stackOutline.gameObject.SetActive(spec.MaxStack > 1);

            // Attribute Badge directly ABOVE Title (빛 / 어둠 / 공통)
            var attrBadge = CreateImage("AttributeBadge", cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -58f), new Vector2(104f, 36f), _chamferBar, spec.AttrBg, true);
            CreateText("AttributeText", attrBadge.transform, spec.AttrLabel,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                22f, spec.AttrText, TextAlignmentOptions.Center, _koreanFont, FontStyles.Bold);

            // Title
            var titleText = CreateText("Title", cardRect, spec.Title,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -108f), new Vector2(368f, 42f),
                29f, TextWhite, TextAlignmentOptions.Center, _koreanFont, FontStyles.Bold);

            // Enlarged Korean Description (generous space now that bottom trapezoid is removed)
            var descText = CreateText("Description", cardRect, spec.Description,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -206f), new Vector2(368f, 144f),
                20.5f, TextIvory, TextAlignmentOptions.Top, _koreanFont, FontStyles.Normal);
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.overflowMode = TextOverflowModes.Ellipsis;
            descText.lineSpacing = 8f;
            descText.enableAutoSizing = true;
            descText.fontSizeMax = 20.5f;
            descText.fontSizeMin = 17f;

            // Clean bold hotkey label directly beneath card (1 / 2 / 3)
            CreateText("Hotkey", cardRect, spec.Hotkey,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0f, -16f), new Vector2(48f, 28f),
                20f, HotkeyMuted, TextAlignmentOptions.Center, _latinFont, FontStyles.Bold);

            // Wire UI_Augmentation
            var augSo = new SerializedObject(aug);
            augSo.FindProperty("_button").objectReferenceValue = button;
            augSo.FindProperty("_image").objectReferenceValue = iconImg;
            augSo.FindProperty("_nameText").objectReferenceValue = titleText;
            augSo.FindProperty("_descriptionText").objectReferenceValue = descText;
            augSo.FindProperty("_background").objectReferenceValue = cardBg;
            augSo.FindProperty("_iconBack").objectReferenceValue = iconBack;
            augSo.FindProperty("_maxStackText").objectReferenceValue = stackText;
            augSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire UI_AugmentCardFX across the separated layers (Background / Border / IconBack / Icon / Name)
            var fxSo = new SerializedObject(cardFx);
            fxSo.FindProperty("_background").objectReferenceValue = cardBg;
            fxSo.FindProperty("_frame").objectReferenceValue = cardBorder;
            fxSo.FindProperty("_iconBack").objectReferenceValue = iconBack;
            fxSo.FindProperty("_icon").objectReferenceValue = iconImg;
            fxSo.FindProperty("_nameText").objectReferenceValue = titleText;
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            return aug;
        }

        private static void ConfigureCardSpriteImporter(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("TextureImporter not found for: " + assetPath);
            }

            bool dirty = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !importer.alphaIsTransparency
                || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.npotScale != TextureImporterNPOTScale.None;

            if (dirty)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static void LoadSharedResources()
        {
            _solid = AssetDatabase.LoadAssetAtPath<Sprite>(HudSpriteDir + "/Solid.png");
            _chamferBar = AssetDatabase.LoadAssetAtPath<Sprite>(HudSpriteDir + "/ChamferBar.png");
            _cardBackground = AssetDatabase.LoadAssetAtPath<Sprite>(CardArtDir + "/CardBackground.png");
            _cardBorder = AssetDatabase.LoadAssetAtPath<Sprite>(CardArtDir + "/CardBorder.png");
            _cardDivider = AssetDatabase.LoadAssetAtPath<Sprite>(CardArtDir + "/CardDivider.png");
            _iconBackSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardArtDir + "/IconBack.png");
            _iconFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardArtDir + "/IconFrame.png");

            if (_solid == null || _chamferBar == null)
            {
                throw new InvalidOperationException("Shared HUD sprites not found in " + HudSpriteDir);
            }
            if (_cardBackground == null || _cardBorder == null || _cardDivider == null || _iconBackSprite == null || _iconFrameSprite == null)
            {
                throw new InvalidOperationException("Separated card layer sprites not found in " + CardArtDir);
            }

            _koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/08.Fonts/RIDIBatang SDF.asset");
            if (_koreanFont == null)
            {
                _koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/04.Images/UI/LumenHUD/Fonts/LumenHUD_Korean.asset");
            }
            _latinFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (_koreanFont == null || _latinFont == null)
            {
                throw new InvalidOperationException("Required TMP font assets not found.");
            }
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

        private static async Task RenderCompositePreview(Canvas hudCanvas, Canvas augCanvas, int width, int height, string outputPath)
        {
            var preview = EditorSceneManager.NewPreviewScene();
            var camObj = EditorUtility.CreateGameObjectWithHideFlags(
                "AugmentSelect_OffscreenCamera", HideFlags.HideAndDontSave, typeof(Camera));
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
                float scale = Mathf.Sqrt(width / 1920f * height / 1080f);

                if (hudCanvas != null)
                {
                    InstantiateForCamera(hudCanvas, preview, camera, 20f, scale, 0);
                }
                if (augCanvas != null)
                {
                    InstantiateForCamera(augCanvas, preview, camera, 10f, scale, 10);
                }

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

        private static void InstantiateForCamera(Canvas source, Scene preview, Camera cam, float planeDistance, float scale, int sortingOrder)
        {
            var copy = Object.Instantiate(source.gameObject);
            SceneManager.MoveGameObjectToScene(copy, preview);
            var c = copy.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = planeDistance;
            c.sortingOrder = sortingOrder;
            copy.GetComponent<CanvasScaler>().enabled = false;
            c.scaleFactor = scale;
        }
    }
}
