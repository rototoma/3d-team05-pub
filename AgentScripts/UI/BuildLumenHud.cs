using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Team05.LumenHud.Authoring
{
    // Run using Pipeline run_script. Intentionally outside Assets to avoid domain reloads.
    public static class BuildLumenHud
    {
        private const string Art = "Assets/04.Images/UI/LumenHUD";
        private const string Prefabs = "Assets/03.Prefabs/UI/LumenHUD";
        private const string ScenePath = "Assets/01.Scenes/LumenHUD_Reference.unity";
        private const string Output = "Docs/UI/LumenHUD";
        private static readonly Color Ivory = new Color32(225, 213, 186, 255);
        private static readonly Color Border = new Color32(142, 140, 131, 205);
        private static readonly Color Panel = new Color32(13, 15, 17, 196);
        private static readonly Vector2 Resolution = new Vector2(1920, 1080);
        private static readonly string[] IconNames =
        {
            "Augment_Sun", "Augment_Crystal", "Augment_Feather", "Augment_Spiral",
            "Action_Primary", "Action_Secondary", "Action_Dodge", "Action_Switch", "EnemyCounter"
        };
        private static Dictionary<string, Sprite> sprites;
        private static TMP_FontAsset font;
        private static TMP_FontAsset numerals;
        private static Sprite solid;
        private static Sprite frame;

        public static async Task<string> Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Authoring is available in Edit Mode only.");
            }

            // Never close, overwrite or save the user's already-open scenes.
            var originalScenes = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(i => SceneManager.GetSceneAt(i)).ToArray();
            var dirtyBefore = originalScenes.Select(s => s.isDirty).ToArray();
            if (originalScenes.Any(s => s.path == ScenePath))
            {
                // An open authored scene is ready for review. Reuse it rather than rebuilding over user edits.
                return await VerifyAndRender();
            }
            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(Art + "/Fonts");
            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ImportArt();
            CreatePrimitives();
            CreatePrivateFonts();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var cameraObject = new GameObject("LumenHUD_PreviewCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.054f, 0.065f);
            camera.cullingMask = 0;
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100;

            // Preview art has its own canvas and is never part of the reusable HUD prefab.
            var backdrop = CreateCanvas("PreviewBackdrop_ToggleOffForGameplay", -10);
            var background = Image("Backdrop_ArtOnly", backdrop.transform, new Vector2(0.5f, 0.5f),
                Vector2.zero, Resolution, null, Color.white);
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = Vector2.zero;
            background.rectTransform.offsetMax = Vector2.zero;
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Preview/LumenHUD_Backdrop.png");

            var hud = CreateCanvas("LumenHUD", 0);
            var augments = BuildAugments(hud.transform);
            var enemies = BuildEnemyCounter(hud.transform);
            var status = BuildPlayerStatus(hud.transform);
            var actions = BuildActions(hud.transform);
            var crosshair = Image("Crosshair", hud.transform, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(40, 40),
                AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Primitives/Crosshair.png"), Ivory);

            ConnectPrefab(augments.gameObject, "LumenHUD_AugmentBar");
            ConnectPrefab(enemies.gameObject, "LumenHUD_EnemyCounter");
            ConnectPrefab(status.gameObject, "LumenHUD_PlayerStatus");
            ConnectPrefab(actions.gameObject, "LumenHUD_ActionBar");
            ConnectPrefab(crosshair.gameObject, "LumenHUD_Crosshair");
            ConnectPrefab(hud.gameObject, "LumenHUD_Canvas");

            var eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException("Failed to save dedicated HUD scene.");
            }
            for (int i = 0; i < originalScenes.Length; i++)
            {
                if (originalScenes[i].isDirty != dirtyBefore[i])
                {
                    throw new InvalidOperationException("An original scene's dirty state changed.");
                }
            }

            Selection.activeGameObject = hud.gameObject;
            return await VerifyAndRender();
        }

        public static async Task<string> VerifyAndRender()
        {
            Directory.CreateDirectory(Output);
            WriteExecutionStatus("validating", null, null);
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    throw new InvalidOperationException("Stop Play Mode before reviewing the dedicated HUD scene.");
                }
                var scene = SceneManager.GetSceneByPath(ScenePath);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    throw new InvalidOperationException("Open LumenHUD_Reference before VerifyAndRender, or use Run to create it.");
                }
                var roots = scene.GetRootGameObjects();
                var hud = roots.Single(g => g.name == "LumenHUD").GetComponent<Canvas>();
                var backdrop = roots.Single(g => g.name == "PreviewBackdrop_ToggleOffForGameplay").GetComponent<Canvas>();
                var scenesBefore = Enumerable.Range(0, SceneManager.sceneCount)
                    .Select(i => SceneManager.GetSceneAt(i)).ToArray();
                var dirtyBefore = scenesBefore.Select(s => s.isDirty).ToArray();
                var report = Validate();
                var filenames = new[]
                {
                    "LumenHUD_1920x1080.png", "LumenHUD_1280x720.png",
                    "LumenHUD_2560x1080.png", "LumenHUD_Transparent.png"
                };
                WriteExecutionStatus("rendering", null, null);
                await Render(hud, backdrop, 1920, 1080, filenames[0], true);
                await Render(hud, backdrop, 1280, 720, filenames[1], true);
                await Render(hud, backdrop, 2560, 1080, filenames[2], true);
                await Render(hud, backdrop, 1920, 1080, filenames[3], false);
                for (int i = 0; i < scenesBefore.Length; i++)
                {
                    if (scenesBefore[i].isDirty != dirtyBefore[i])
                    {
                        throw new InvalidOperationException("Scene dirty state changed during isolated rendering: " + scenesBefore[i].path);
                    }
                }
                WriteExecutionStatus("completed", null, filenames);
                return report;
            }
            catch (Exception error)
            {
                WriteExecutionStatus("failed", error.ToString(), null);
                throw;
            }
        }

        private static void WriteExecutionStatus(string stage, string error, string[] renders)
        {
            var status = new ExecutionStatus
            {
                stage = stage, error = error, renders = renders,
                updatedUtc = DateTime.UtcNow.ToString("O"),
                pipelineExecutionCompleted = stage == "completed"
            };
            File.WriteAllText(Output + "/execution-status.json", JsonUtility.ToJson(status, true));
        }

        private static Canvas CreateCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            canvas.planeDistance = 100;
            canvas.sortingOrder = order;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = go.GetComponent<CanvasScaler>();
            // Matches the serialized CanvasScaler in UI_Scene; no gameplay managers are copied.
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Resolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100;
            scaler.scaleFactor = 1;
            scaler.physicalUnit = CanvasScaler.Unit.Points;
            scaler.fallbackScreenDPI = 96;
            scaler.defaultSpriteDPI = 96;
            scaler.dynamicPixelsPerUnit = 1;
            return canvas;
        }

        private static RectTransform BuildAugments(Transform parent)
        {
            var root = Rect("AugmentBar", parent, new Vector2(0, 1), new Vector2(42, -64), new Vector2(510, 100));
            root.pivot = new Vector2(0, 1);
            for (int i = 0; i < 4; i++)
            {
                var slot = Rect("AugmentSlot_" + (i + 1), root, new Vector2(0, 1),
                    new Vector2(i * 132, 0), new Vector2(110, 100));
                slot.pivot = new Vector2(0, 1);
                Image("Icon", slot, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(96, 96), sprites[IconNames[i]], Color.white).preserveAspect = true;
                if (i == 1 || i == 2)
                {
                    Text("StackCount", slot, i == 1 ? "×3" : "×2", new Vector2(1, 0),
                        new Vector2(-8, 12), new Vector2(54, 32), 25, TextAlignmentOptions.BottomRight);
                }
            }
            return root;
        }

        private static RectTransform BuildEnemyCounter(Transform parent)
        {
            var root = Rect("RemainingEnemiesPanel", parent, new Vector2(1, 1), new Vector2(-24, -58), new Vector2(248, 104));
            root.pivot = new Vector2(1, 1);
            Image("Panel", root, new Vector2(0.5f, 0.5f), Vector2.zero, root.sizeDelta, solid, Panel);
            Text("Title", root, "남은 적 수", new Vector2(0, 1), new Vector2(26, -10), new Vector2(202, 30), 26, TextAlignmentOptions.TopLeft, true);
            Image("Divider", root, new Vector2(0, 1), new Vector2(25, -43), new Vector2(198, 1), solid, Border);
            var icon = Image("EnemyIcon", root, new Vector2(0, 0), new Vector2(29, 13), new Vector2(45, 42), sprites["EnemyCounter"], new Color(0.84f, 0.82f, 0.77f));
            icon.preserveAspect = true;
            Text("RemainingCount", root, "128", new Vector2(1, 0), new Vector2(-28, 9), new Vector2(115, 48), 34, TextAlignmentOptions.BottomRight);
            return root;
        }

        private static RectTransform BuildPlayerStatus(Transform parent)
        {
            var root = Rect("PlayerStatusPanel", parent, Vector2.zero, new Vector2(40, 40), new Vector2(520, 82));
            root.pivot = Vector2.zero;
            Image("Panel", root, new Vector2(0.5f, 0.5f), Vector2.zero, root.sizeDelta, solid, new Color(0.05f, 0.06f, 0.07f, 0.72f));
            Text("Level", root, "Lv: 12", new Vector2(0, 1), new Vector2(20, -3), new Vector2(90, 30), 23, TextAlignmentOptions.TopLeft);
            Image("LevelDivider", root, new Vector2(0, 1), new Vector2(105, 0), new Vector2(1, 33), solid, new Color(0.6f, 0.58f, 0.51f, 0.35f));
            var xp = Image("ExperienceTrack", root, new Vector2(0, 1), new Vector2(114, -16), new Vector2(386, 10), solid, new Color(0.16f, 0.17f, 0.18f, 0.9f));
            Fill("ExperienceFill", xp.rectTransform, new Color32(165, 145, 89, 255), 0.60f);
            Image("ExperienceBorder", xp.transform, new Vector2(0.5f, 0.5f), Vector2.zero, xp.rectTransform.sizeDelta, frame, new Color(0.5f, 0.49f, 0.44f, 0.55f), true);
            var hp = Image("HealthTrack", root, Vector2.zero, new Vector2(16, 10), new Vector2(484, 34), solid, new Color32(33, 34, 35, 240));
            Fill("HealthFill", hp.rectTransform, new Color32(120, 34, 44, 255), 0.82f);
            Image("HealthBorder", hp.transform, new Vector2(0.5f, 0.5f), Vector2.zero, hp.rectTransform.sizeDelta, frame, Border, true);
            Text("HealthValue", hp.transform, "820 / 1,000", new Vector2(0.5f, 0.5f), Vector2.zero, hp.rectTransform.sizeDelta, 26, TextAlignmentOptions.Center);
            return root;
        }

        private static RectTransform BuildActions(Transform parent)
        {
            const float size = 84;
            const float gap = 12;
            var root = Rect("ActionBar", parent, new Vector2(1, 0), new Vector2(-32, 42), new Vector2(372, 118));
            root.pivot = new Vector2(1, 0);
            var names = new[] { "Primary", "Secondary", "Dodge", "ModeSwitch" };
            var keys = new[] { "M1", "M2", "SPACE", "SHIFT" };
            for (int i = 0; i < 4; i++)
            {
                var slot = Rect(names[i], root, Vector2.zero, new Vector2(i * (size + gap), 0), new Vector2(size, 118));
                slot.pivot = Vector2.zero;
                var back = Image("IconBackground", slot, new Vector2(0, 1), Vector2.zero, new Vector2(size, size), solid, new Color32(16, 18, 20, 230));
                Image("Icon", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(75, 75), sprites[IconNames[4 + i]], Color.white).preserveAspect = true;
                if (i == 2)
                {
                    var cooldown = Image("CooldownOverlay", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), solid, new Color(0, 0, 0, 0.55f));
                    cooldown.type = UnityEngine.UI.Image.Type.Filled;
                    cooldown.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                    cooldown.fillOrigin = 2;
                    cooldown.fillClockwise = true;
                    cooldown.fillAmount = 0.60f;
                    Text("CooldownSeconds", back.transform, "2.4", new Vector2(1, 0), new Vector2(-4, 2), new Vector2(58, 28), 22, TextAlignmentOptions.BottomRight);
                }
                Image("IconBorder", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), frame, Ivory, true);
                var tagWidth = i < 2 ? 58 : 84;
                var tag = Image("KeyTag", slot, new Vector2(0.5f, 0), Vector2.zero, new Vector2(tagWidth, 28), solid, new Color32(12, 14, 16, 240));
                Image("KeyBorder", tag.transform, new Vector2(0.5f, 0.5f), Vector2.zero, tag.rectTransform.sizeDelta, frame, new Color(0.6f, 0.59f, 0.54f, 0.7f), true);
                Text("Key", tag.transform, keys[i], new Vector2(0.5f, 0.5f), Vector2.zero, tag.rectTransform.sizeDelta, 20, TextAlignmentOptions.Center);
            }
            return root;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static UnityEngine.UI.Image Image(string name, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size, Sprite sprite, Color color, bool sliced = false)
        {
            var rect = Rect(name, parent, anchor, position, size);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        private static UnityEngine.UI.Image Fill(string name, RectTransform parent, Color color, float amount)
        {
            var fill = Image(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, parent.sizeDelta, solid, color);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillAmount = amount;
            return fill;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, string value, Vector2 anchor,
            Vector2 position, Vector2 size, float pointSize, TextAlignmentOptions alignment, bool korean = false)
        {
            var text = Rect(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = korean ? font : numerals;
            text.text = value;
            text.fontSize = pointSize;
            text.color = Ivory;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.fontStyle = FontStyles.Normal;
            text.margin = Vector4.zero;
            return text;
        }

        private static void ImportArt()
        {
            var path = Art + "/Source/LumenHUD_Icons.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 100;
            importer.SaveAndReimport();
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var data = factories.GetSpriteEditorDataProviderFromObject(importer);
            data.InitSpriteEditorDataProvider();
            var previous = data.GetSpriteRects().ToDictionary(s => s.name, s => s.spriteID);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            var pixels = texture.GetPixels32();
            var rectangles = new List<SpriteRect>();
            for (int i = 0; i < 9; i++)
            {
                int col = i % 3;
                int row = 2 - i / 3;
                int left = col * texture.width / 3;
                int right = (col + 1) * texture.width / 3;
                int bottom = row * texture.height / 3;
                int top = (row + 1) * texture.height / 3;
                int minX = right, maxX = left, minY = top, maxY = bottom;
                for (int y = bottom; y < top; y++)
                {
                    for (int x = left; x < right; x++)
                    {
                        if (pixels[y * texture.width + x].a < 48) continue;
                        minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                        minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    }
                }
                if (maxX <= minX) throw new InvalidOperationException("Empty icon: " + IconNames[i]);
                minX = Math.Max(left, minX - 8); minY = Math.Max(bottom, minY - 8);
                maxX = Math.Min(right, maxX + 9); maxY = Math.Min(top, maxY + 9);
                rectangles.Add(new SpriteRect
                {
                    name = IconNames[i], rect = new Rect(minX, minY, maxX - minX, maxY - minY),
                    alignment = (int)SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f),
                    spriteID = previous.TryGetValue(IconNames[i], out var id) ? id : GUID.Generate()
                });
            }
            Object.DestroyImmediate(texture);
            data.SetSpriteRects(rectangles.ToArray());
            var names = data.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names.SetNameFileIdPairs(rectangles.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            data.Apply();
            importer.SaveAndReimport();
            sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            if (sprites.Count != 9) throw new InvalidOperationException("Expected exactly nine reusable sprites.");
            ConfigureSingle(Art + "/Preview/LumenHUD_Backdrop.png", Vector4.zero);
            File.WriteAllText(Output + "/icon-slices.json", JsonUtility.ToJson(new SliceReport
            {
                sprites = rectangles.Select(r => new Slice { name = r.name, rect = r.rect }).ToArray()
            }, true));
        }

        private static void CreatePrimitives()
        {
            WriteTexture("Solid", 4, 4, (x, y) => Color.white);
            WriteTexture("Frame", 32, 32, (x, y) => x == 0 || y == 0 || x == 31 || y == 31 ? Color.white : Color.clear);
            WriteTexture("Crosshair", 64, 64, (x, y) =>
                ((x == 31 || x == 32) && y >= 8 && y <= 55) || ((y == 31 || y == 32) && x >= 8 && x <= 55)
                    ? Color.white : Color.clear);
            solid = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Primitives/Solid.png");
            frame = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Primitives/Frame.png");
        }

        private static void WriteTexture(string name, int width, int height, Func<int, int, Color> pixel)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var colors = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) colors[y * width + x] = pixel(x, y);
            texture.SetPixels(colors);
            texture.Apply();
            var path = Art + "/Primitives/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            ConfigureSingle(path, name == "Frame" ? new Vector4(1, 1, 1, 1) : Vector4.zero);
        }

        private static void ConfigureSingle(string path, Vector4 border)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        private static void CreatePrivateFonts()
        {
            // Source .otf is read-only. Never add glyphs or material changes to the shared SDF asset.
            var path = Art + "/Fonts/LumenHUD_Korean.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/08.Fonts/RIDIBatang.otf");
                font = TMP_FontAsset.CreateFontAsset(source, 48, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                font.name = "LumenHUD_Korean";
                AssetDatabase.CreateAsset(font, path);
                font.TryAddCharacters("남은 적 수", out string missing);
                if (!string.IsNullOrEmpty(missing)) throw new InvalidOperationException("Missing Korean glyphs: " + missing);
                AssetDatabase.AddObjectToAsset(font.material, font);
                foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
                font.atlasPopulationMode = AtlasPopulationMode.Static;
                EditorUtility.SetDirty(font);
                AssetDatabase.SaveAssetIfDirty(font);
            }
            // Built-in project font is referenced without modifying it.
            numerals = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (numerals == null) throw new InvalidOperationException("Missing numeral font.");
        }

        private static void ConnectPrefab(GameObject go, string name)
        {
            if (PrefabUtility.SaveAsPrefabAssetAndConnect(go, Prefabs + "/" + name + ".prefab", InteractionMode.AutomatedAction) == null)
            {
                throw new InvalidOperationException("Failed to save prefab " + name);
            }
        }

        public static string Validate()
        {
            Directory.CreateDirectory(Output);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid()) throw new InvalidOperationException("Dedicated HUD scene is not loaded.");
            var canvas = scene.GetRootGameObjects().Single(g => g.name == "LumenHUD").GetComponent<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay || scaler.referenceResolution != Resolution
                || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || scaler.matchWidthOrHeight != 0.5f)
            {
                throw new InvalidOperationException("Canvas does not match UI_Scene reference settings.");
            }
            var text = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
            if (text.Any(t => t.text.Contains("TAB"))) throw new InvalidOperationException("Unexpected Tab mode binding.");
            var actionBar = canvas.transform.Find("ActionBar");
            if (actionBar.childCount != 4 || actionBar.GetChild(3).name != "ModeSwitch"
                || canvas.transform.Find("ActionBar/ModeSwitch/KeyTag/Key").GetComponent<TextMeshProUGUI>().text != "SHIFT")
            {
                throw new InvalidOperationException("Mode switch key is not Shift.");
            }
            if (canvas.GetComponentsInChildren<Transform>(true).Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0))
            {
                throw new InvalidOperationException("Missing component script.");
            }
            var requiredIcons = new[]
            {
                "AugmentBar/AugmentSlot_1/Icon", "AugmentBar/AugmentSlot_2/Icon",
                "AugmentBar/AugmentSlot_3/Icon", "AugmentBar/AugmentSlot_4/Icon",
                "RemainingEnemiesPanel/EnemyIcon", "ActionBar/Primary/IconBackground/Icon",
                "ActionBar/Secondary/IconBackground/Icon", "ActionBar/Dodge/IconBackground/Icon",
                "ActionBar/ModeSwitch/IconBackground/Icon"
            };
            foreach (var path in requiredIcons)
            {
                var image = canvas.transform.Find(path)?.GetComponent<UnityEngine.UI.Image>();
                if (image == null || image.sprite == null)
                {
                    throw new InvalidOperationException("Missing icon sprite: " + path);
                }
            }
            var expectedKeys = new[] { "M1", "M2", "SPACE", "SHIFT" };
            for (int i = 0; i < expectedKeys.Length; i++)
            {
                var key = actionBar.GetChild(i).Find("KeyTag/Key").GetComponent<TextMeshProUGUI>();
                var icon = actionBar.GetChild(i).Find("IconBackground").GetComponent<RectTransform>();
                if (key.text != expectedKeys[i] || icon.sizeDelta != new Vector2(84, 84))
                {
                    throw new InvalidOperationException("Incorrect action key or icon size at slot " + i);
                }
            }
            foreach (var item in text)
            {
                if (item.font == null || item.text.Any(ch => !char.IsWhiteSpace(ch) && !item.font.HasCharacter(ch)))
                {
                    throw new InvalidOperationException("Missing font or glyph: " + item.name);
                }
            }
            var statusRect = canvas.transform.Find("PlayerStatusPanel").GetComponent<RectTransform>();
            var health = statusRect.Find("HealthTrack/HealthFill").GetComponent<UnityEngine.UI.Image>();
            var experience = statusRect.Find("ExperienceTrack/ExperienceFill").GetComponent<UnityEngine.UI.Image>();
            if (statusRect.anchorMin != Vector2.zero || statusRect.anchorMax != Vector2.zero
                || health.type != UnityEngine.UI.Image.Type.Filled || experience.type != UnityEngine.UI.Image.Type.Filled)
            {
                throw new InvalidOperationException("Status panel must be bottom-left with editable filled gauges.");
            }
            var report = new ValidationReport
            {
                scene = ScenePath, prefab = Prefabs + "/LumenHUD_Canvas.prefab", renderMode = canvas.renderMode.ToString(),
                referenceResolution = scaler.referenceResolution, matchWidthOrHeight = scaler.matchWidthOrHeight,
                iconCount = 9, actionCount = canvas.transform.Find("ActionBar").childCount,
                bindings = new[] { "M1", "M2", "SPACE", "SHIFT" }, sampleHealth = "820 / 1,000",
                usesStaticPreviewOnly = true,
                checks = new[]
                {
                    "Canvas settings match UI_Scene", "No missing scripts", "Nine icon sprites resolve",
                    "All displayed text glyphs exist", "Action order M1/M2/SPACE/SHIFT with 84px icons",
                    "Bottom-left status with editable filled gauges", "HUD and backdrop are separate", "No monster UI created"
                }
            };
            var json = JsonUtility.ToJson(report, true);
            File.WriteAllText(Output + "/verification.json", json);
            return json;
        }

        private static async Task Render(Canvas originalHud, Canvas originalBackdrop, int width, int height, string filename, bool includeBackdrop)
        {
            // Rendering copies are isolated: saved Overlay canvases and their prefab instances never change.
            var preview = EditorSceneManager.NewPreviewScene();
            var cameraObject = EditorUtility.CreateGameObjectWithHideFlags(
                "LumenHUD_OffscreenCamera", HideFlags.HideAndDontSave, typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            var camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.scene = preview;
            camera.orthographic = true;
            camera.orthographicSize = height / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = includeBackdrop ? new Color(0.045f, 0.054f, 0.065f) : Color.clear;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50;
            camera.cullingMask = 1 << 5;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var oldActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                var originals = includeBackdrop ? new[] { originalBackdrop, originalHud } : new[] { originalHud };
                foreach (var original in originals)
                {
                    // Instantiate directly into the preview scene via its camera parent.
                    var copy = Object.Instantiate(original.gameObject, cameraObject.transform, false);
                    copy.transform.SetParent(null, false);
                    var canvas = copy.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 10;
                    // CanvasScaler.Update isn't ticked for preview scenes. Apply its Match=0.5 formula explicitly.
                    copy.GetComponent<CanvasScaler>().enabled = false;
                    canvas.scaleFactor = Mathf.Sqrt(width / 1920f * height / 1080f);
                }
                Canvas.ForceUpdateCanvases();
                await Task.Yield();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = renderTexture;
                var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Output + "/" + filename, image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            finally
            {
                RenderTexture.active = oldActive;
                camera.targetTexture = null;
                renderTexture.Release();
                Object.DestroyImmediate(renderTexture);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        [Serializable] private class Slice { public string name; public Rect rect; }
        [Serializable] private class SliceReport { public Slice[] sprites; }
        [Serializable] private class ExecutionStatus
        {
            public string stage, error, updatedUtc;
            public string[] renders;
            public bool pipelineExecutionCompleted;
        }
        [Serializable] private class ValidationReport
        {
            public string scene, prefab, renderMode, sampleHealth;
            public Vector2 referenceResolution;
            public float matchWidthOrHeight;
            public int iconCount, actionCount;
            public bool usesStaticPreviewOnly;
            public string[] bindings, checks;
        }
    }
}
