using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BanhCuoi100Tang.UI.EditorTools
{
    /// <summary>
    /// Công cụ Editor dựng toàn bộ tài nguyên UI cho Bánh Cưới 100 Tầng:
    /// - Import TMP Essential Resources & cấu hình TMP_Settings (ẩn ký tự thiếu/emoji).
    /// - Tạo Dynamic TMP_FontAsset tiếng Việt cho Be Vietnam Pro (Bold/ExtraBold/SemiBold) và Baloo 2 (Bold/ExtraBold).
    /// - Import toàn bộ Icons (23), Sprites (12), Popups (7) sang Sprite.
    /// - Dựng prefab hoàn chỉnh Assets/_Game/Resources/UI/UIRoot.prefab cho khung vuông 1080x1080.
    /// </summary>
    public static class UISetupBuilder
    {
        const string FontsDir = "Assets/_Game/UI/Fonts";
        const string IconsDir = "Assets/_Game/UI/Icons";
        const string SpritesDir = "Assets/_Game/UI/Sprites";
        const string PopupsDir = "Assets/_Game/UI/Popups";
        const string PrefabDir = "Assets/_Game/Resources/UI";
        const string PrefabPath = PrefabDir + "/UIRoot.prefab";

        const string VietnamesePrebakeChars =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊị" +
            "ỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ" +
            "·–—•×…✓✕▼▲";

        static readonly string[] EffectIconIds =
        {
            "pha_ruoi", "pha_ca_phe", "pha_banh_flan", "pha_chuot",
            "pha_mat_dien", "pha_quat_tran", "pha_meo_hoang_thuong", "pha_sau_rieng",
            "pha_tru_tang", "pha_dap_de", "pha_ngau_nhien",
            "giup_ho_reo", "giup_laser", "giup_cot_tre", "giup_kem_dinh",
            "giup_long_ban", "giup_noi_banh", "giup_tho_phu", "giup_phao_banh",
            "giup_cong_tang", "giup_sua_de", "giup_them_mang", "giup_ngau_nhien"
        };

        static readonly string[] PopupIds =
        {
            "bep", "ting", "rop", "bich", "toang", "vo_de", "cuu_kip"
        };

        struct BuiltFonts
        {
            public TMP_FontAsset BodyBold;
            public TMP_FontAsset BodyExtraBold;
            public TMP_FontAsset TitleBaloo;
            public Material TitleOutlineMat;
            public Material BodyExtraBoldOutlineMat;
        }

        [MenuItem("Banh Cuoi 100 Tang/UI/Setup UI (Fonts + UIRoot Prefab)")]
        public static void Build() => BuildAll();

        public static void BuildAll()
        {
            Debug.Log("[UISetupBuilder] Bắt đầu dựng hệ thống UI Bánh Cưới 100 Tầng...");

            EnsureDirectory(FontsDir);
            EnsureDirectory(SpritesDir);
            EnsureDirectory(PrefabDir);

            EnsureTmpEssentialResources();
            BuiltFonts fonts = BuildFonts();
            ConfigureTmpSettings(fonts.BodyBold);

            ConfigureTextureFolderAsSprites(IconsDir);
            ConfigureTextureFolderAsSprites(SpritesDir);
            ConfigureTextureFolderAsSprites(PopupsDir);

            BuildUIRootPrefab(fonts);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[UISetupBuilder] Hoàn tất! Prefab: {PrefabPath}");
        }

        static void EnsureDirectory(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        static void EnsureTmpEssentialResources()
        {
            string[] existing = AssetDatabase.FindAssets("t:TMP_Settings");
            bool hasShader = Shader.Find("TextMeshPro/Mobile/Distance Field") != null
                          || Shader.Find("TextMeshPro/Distance Field") != null;
            if (existing != null && existing.Length > 0 && hasShader) return;

            string cacheRoot = Path.GetFullPath("Library/PackageCache");
            if (Directory.Exists(cacheRoot))
            {
                foreach (string dir in Directory.GetDirectories(cacheRoot, "com.unity.ugui*"))
                {
                    string candidate = Path.Combine(dir, "Package Resources", "TMP Essential Resources.unitypackage");
                    if (File.Exists(candidate))
                    {
                        AssetDatabase.ImportPackage(candidate, false);
                        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                        break;
                    }
                }
            }
        }

        static BuiltFonts BuildFonts()
        {
            var built = new BuiltFonts
            {
                BodyBold = BuildOrLoadTmpFont(FontsDir + "/BeVietnamPro-Bold.ttf", FontsDir + "/BeVietnamPro-Bold SDF.asset"),
                BodyExtraBold = BuildOrLoadTmpFont(FontsDir + "/BeVietnamPro-ExtraBold.ttf", FontsDir + "/BeVietnamPro-ExtraBold SDF.asset"),
                TitleBaloo = BuildOrLoadTmpFont(FontsDir + "/Baloo2-ExtraBold.ttf", FontsDir + "/Baloo2-ExtraBold SDF.asset")
            };

            if (built.TitleBaloo == null) built.TitleBaloo = built.BodyExtraBold ?? built.BodyBold;
            if (built.BodyExtraBold == null) built.BodyExtraBold = built.BodyBold;

            if (built.TitleBaloo != null && built.TitleBaloo.material != null)
            {
                string matPath = FontsDir + "/Baloo2-ExtraBold SDF - Outline.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(built.TitleBaloo.material);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetFloat("_OutlineWidth", 0.24f);
                mat.SetColor("_OutlineColor", new Color32(0x28, 0x12, 0x24, 0xFF));
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor("_UnderlayColor", new Color(0.10f, 0.04f, 0.08f, 0.72f));
                mat.SetFloat("_UnderlayOffsetX", 0f);
                mat.SetFloat("_UnderlayOffsetY", -0.6f);
                mat.SetFloat("_UnderlayDilate", 0.15f);
                mat.SetFloat("_UnderlaySoftness", 0.2f);
                EditorUtility.SetDirty(mat);
                built.TitleOutlineMat = mat;
            }

            if (built.BodyExtraBold != null && built.BodyExtraBold.material != null)
            {
                string matPath = FontsDir + "/BeVietnamPro-ExtraBold SDF - Outline.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(built.BodyExtraBold.material);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetFloat("_OutlineWidth", 0.22f);
                mat.SetColor("_OutlineColor", new Color32(0x20, 0x0E, 0x1E, 0xFF));
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor("_UnderlayColor", new Color(0.08f, 0.03f, 0.06f, 0.72f));
                mat.SetFloat("_UnderlayOffsetX", 0f);
                mat.SetFloat("_UnderlayOffsetY", -0.5f);
                mat.SetFloat("_UnderlayDilate", 0.12f);
                mat.SetFloat("_UnderlaySoftness", 0.18f);
                EditorUtility.SetDirty(mat);
                built.BodyExtraBoldOutlineMat = mat;
            }

            return built;
        }

        static TMP_FontAsset BuildOrLoadTmpFont(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogWarning($"[UISetupBuilder] Không tìm thấy font TTF: {ttfPath}");
                return null;
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                font,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null) return null;

            fontAsset.TryAddCharacters(VietnamesePrebakeChars, out _);
            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = Path.GetFileNameWithoutExtension(assetPath) + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = Path.GetFileNameWithoutExtension(assetPath) + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        static void ConfigureTmpSettings(TMP_FontAsset defaultFont)
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_Settings");
            if (guids == null || guids.Length == 0) return;

            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(AssetDatabase.GUIDToAssetPath(guids[0]));
            if (settings == null) return;

            var so = new SerializedObject(settings);
            if (defaultFont != null)
            {
                var prop = so.FindProperty("m_defaultFontAsset");
                if (prop != null) prop.objectReferenceValue = defaultFont;
            }
            // Không hiện ô vuông cho ký tự lạ / emoji thiếu glyph
            var missingChar = so.FindProperty("m_missingGlyphCharacter");
            if (missingChar != null) missingChar.intValue = 32; // Space
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        static void ConfigureTextureFolderAsSprites(string folderPath)
        {
            if (!Directory.Exists(Path.GetFullPath(folderPath))) return;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (dirty) importer.SaveAndReimport();
            }
        }

        static Sprite LoadSprite(string assetPath) => AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

        static SpriteLookupEntry[] BuildIconEntries()
        {
            var list = new List<SpriteLookupEntry>(EffectIconIds.Length);
            foreach (string id in EffectIconIds)
            {
                list.Add(new SpriteLookupEntry
                {
                    key = id,
                    sprite = LoadSprite($"{IconsDir}/icon_{id}.png")
                });
            }
            return list.ToArray();
        }

        static SpriteLookupEntry[] BuildPopupEntries()
        {
            var list = new List<SpriteLookupEntry>(PopupIds.Length);
            foreach (string id in PopupIds)
            {
                list.Add(new SpriteLookupEntry
                {
                    key = id,
                    sprite = LoadSprite($"{PopupsDir}/pop_{id}.png")
                });
            }
            return list.ToArray();
        }

        static void BuildUIRootPrefab(BuiltFonts fonts)
        {
            var root = new GameObject("UIRoot");
            var controller = root.AddComponent<UIRootController>();

            // EventSystem với InputSystemUIInputModule
            var esGo = new GameObject("EventSystem");
            esGo.transform.SetParent(root.transform, false);
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Canvas 1080x1080 Screen Space - Camera
            var canvasGo = new GameObject("MainCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var rootGroup = canvasGo.AddComponent<CanvasGroup>();

            controller.mainCanvas = canvas;
            controller.rootGroup = rootGroup;

            var iconEntries = BuildIconEntries();
            var popupEntries = BuildPopupEntries();

            controller.topHudView = BuildTopHud(canvasGo.transform, fonts);
            controller.sideNotificationFeedView = BuildSideFeeds(canvasGo.transform, fonts, iconEntries);
            controller.queueAndLeaderboardView = BuildBottomBar(canvasGo.transform, fonts, iconEntries);
            controller.popTextPoolView = BuildPopTextPool(canvasGo.transform, (RectTransform)canvasGo.transform, fonts, popupEntries);
            controller.endScreenView = BuildEndScreen(canvasGo.transform, fonts);
            controller.settingsMenuView = BuildSettingsMenu(canvasGo.transform, fonts);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        static TopHudView BuildTopHud(Transform parent, BuiltFonts fonts)
        {
            var go = CreateRect("TopHud", parent, new Vector2(0f, 0.87f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var view = go.AddComponent<TopHudView>();

            // Ô Win góc trên trái (chữ nằm gọn trong rãnh đỏ đậm bên phải chiếc cúp)
            var winBox = CreatePanel("WinBox", go.transform, new Vector2(0f, 0.42f), new Vector2(0.46f, 0.96f),
                new Vector2(16f, 0f), new Vector2(-8f, -6f), LoadSprite($"{SpritesDir}/hud_win_frame.png"), UIStyleHelper.PanelDark);
            view.winBoxRect = winBox;
            var winLblGo = CreateRect("WinLabel", winBox, new Vector2(0.24f, 0.20f), new Vector2(0.94f, 0.76f), Vector2.zero, Vector2.zero);
            view.winLabel = CreateTextOn(winLblGo, "WIN 0 / 10", fonts.TitleBaloo, 34, TextAlignmentOptions.Center, UIStyleHelper.GoldAccent, fonts.TitleOutlineMat);
            view.winLabel.textWrappingMode = TextWrappingModes.NoWrap;
            view.winLabel.enableAutoSizing = true;
            view.winLabel.fontSizeMin = 22f;
            view.winLabel.fontSizeMax = 34f;

            // Ô tiến độ tầng góc trên phải (chữ có viền đậm rõ nét trên nền kem sáng, nằm gọn dưới lớp kem chảy)
            var floorBox = CreatePanel("FloorBox", go.transform, new Vector2(0.54f, 0.42f), new Vector2(1f, 0.96f),
                new Vector2(8f, 0f), new Vector2(-16f, -6f), LoadSprite($"{SpritesDir}/hud_floor_frame.png"), UIStyleHelper.PanelDark);
            view.floorBoxRect = floorBox;
            var floorLblGo = CreateRect("FloorLabel", floorBox, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.74f), Vector2.zero, Vector2.zero);
            view.floorLabel = CreateTextOn(floorLblGo, "Tầng 0 / 100", fonts.TitleBaloo, 32, TextAlignmentOptions.Center, new Color32(0x5B, 0x1A, 0x2B, 0xFF), null);
            view.floorLabel.textWrappingMode = TextWrappingModes.NoWrap;
            view.floorLabel.enableAutoSizing = true;
            view.floorLabel.fontSizeMin = 22f;
            view.floorLabel.fontSizeMax = 32f;

            // Badge tên chặng (pill tối bán trong suốt canh giữa ngay dưới TopHud, không đè lên FloorBox hay BaseHpContainer)
            var stageBadge = CreatePanel("StageBadge", go.transform, new Vector2(0.34f, -0.24f), new Vector2(0.66f, -0.02f),
                Vector2.zero, Vector2.zero, null, new Color32(0x14, 0x0E, 0x20, 0xCC));
            view.stageBadgeBg = stageBadge.GetComponent<Image>();
            var stageGo = CreateRect("StageLabel", stageBadge, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.96f), Vector2.zero, Vector2.zero);
            view.stageLabel = CreateTextOn(stageGo, "Tiệm Bánh Bông Lan", fonts.BodyBold, 18, TextAlignmentOptions.Center, UIStyleHelper.CandyVanilla, null);
            view.stageLabel.textWrappingMode = TextWrappingModes.NoWrap;
            view.stageLabel.enableAutoSizing = true;
            view.stageLabel.fontSizeMin = 14f;
            view.stageLabel.fontSizeMax = 18f;

            // Hàng 3–5 slot mạng kem trong pill tối gọn ngay dưới WinBox
            var livesRow = new GameObject("LivesRow", typeof(RectTransform));
            livesRow.transform.SetParent(go.transform, false);
            var livesRt = (RectTransform)livesRow.transform;
            livesRt.anchorMin = new Vector2(0.02f, 0.05f);
            livesRt.anchorMax = new Vector2(0.02f, 0.40f);
            livesRt.pivot = new Vector2(0f, 0.5f);
            livesRt.offsetMin = Vector2.zero;
            livesRt.offsetMax = Vector2.zero;

            var livesBg = livesRow.AddComponent<Image>();
            livesBg.color = new Color32(0x16, 0x10, 0x24, 0xBA);
            livesBg.raycastTarget = false;
            view.livesPillRect = livesRt;
            view.livesPillBg = livesBg;

            var hlg = livesRow.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 4, 4);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = livesRow.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            view.lifeFullSprite = LoadSprite($"{SpritesDir}/icon_life_cream.png");
            view.lifeEmptySprite = LoadSprite($"{SpritesDir}/icon_life_empty.png");
            view.lifeIcons = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var li = CreateRect($"Life_{i}", livesRow.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(36f, 36f));
                var le = li.AddComponent<LayoutElement>();
                le.minWidth = 36f;
                le.minHeight = 36f;
                le.preferredWidth = 36f;
                le.preferredHeight = 36f;
                var img = li.AddComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.sprite = view.lifeFullSprite;
                view.lifeIcons[i] = img;
            }

            // Thanh HP Đế Đặt Bánh (Fill lồng gọn trong Mask bo tròn nằm chặt bên trong viền vàng của base_hp_frame)
            var hpFrame = CreatePanel("BaseHpContainer", go.transform, new Vector2(0.42f, 0.06f), new Vector2(0.985f, 0.39f),
                Vector2.zero, Vector2.zero, LoadSprite($"{SpritesDir}/base_hp_frame.png"), UIStyleHelper.PanelDark);
            view.baseHpContainer = hpFrame;

            var fillMaskGo = CreateRect("FillMask", hpFrame, new Vector2(0.150f, 0.285f), new Vector2(0.940f, 0.725f), Vector2.zero, Vector2.zero);
            var fillMaskImg = fillMaskGo.AddComponent<Image>();
            fillMaskImg.color = Color.white;
            fillMaskImg.raycastTarget = false;
            var fillMask = fillMaskGo.AddComponent<Mask>();
            fillMask.showMaskGraphic = false;
            view.baseHpFillMask = fillMaskImg;

            var fillGo = CreateRect("Fill", fillMaskGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.color = UIStyleHelper.HpHigh;
            fillImg.raycastTarget = false;
            view.baseHpFill = fillImg;

            var hpLblGo = CreateRect("HpLabel", hpFrame, new Vector2(0.15f, 0.16f), new Vector2(0.94f, 0.84f), Vector2.zero, Vector2.zero);
            view.baseHpLabel = CreateTextOn(hpLblGo, "Đế bánh 100/100", fonts.BodyExtraBold, 20, TextAlignmentOptions.Center, UIStyleHelper.TextPrimary, fonts.BodyExtraBoldOutlineMat);
            view.baseHpLabel.textWrappingMode = TextWrappingModes.NoWrap;
            view.baseHpLabel.enableAutoSizing = true;
            view.baseHpLabel.fontSizeMin = 15f;
            view.baseHpLabel.fontSizeMax = 20f;

            return view;
        }

        static SideNotificationFeedView BuildSideFeeds(Transform parent, BuiltFonts fonts, SpriteLookupEntry[] icons)
        {
            var go = CreateRect("SideNotifications", parent, new Vector2(0f, 0.15f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);
            var view = go.AddComponent<SideNotificationFeedView>();
            view.helpCardSprite = LoadSprite($"{SpritesDir}/card_help_left.png");
            view.sabotageCardSprite = LoadSprite($"{SpritesDir}/card_sabotage_right.png");
            view.effectIcons = icons;
            view.cardSpacingY = 116f;

            var leftCol = CreateRect("HelpColumnLeft", go.transform, new Vector2(0f, 0.20f), new Vector2(0.38f, 0.96f), new Vector2(20f, 0f), Vector2.zero);
            var rightCol = CreateRect("SabotageColumnRight", go.transform, new Vector2(0.62f, 0.20f), new Vector2(1f, 0.96f), Vector2.zero, new Vector2(-20f, 0f));

            view.helpSlots = new SideNotificationFeedView.CardSlot[SideNotificationFeedView.MaxCardsPerSide];
            view.sabotageSlots = new SideNotificationFeedView.CardSlot[SideNotificationFeedView.MaxCardsPerSide];

            for (int i = 0; i < SideNotificationFeedView.MaxCardsPerSide; i++)
            {
                view.helpSlots[i] = BuildNotificationCard($"HelpCard_{i}", leftCol.transform, true, view.helpCardSprite, fonts);
                view.sabotageSlots[i] = BuildNotificationCard($"SabotageCard_{i}", rightCol.transform, false, view.sabotageCardSprite, fonts);
            }

            return view;
        }

        static SideNotificationFeedView.CardSlot BuildNotificationCard(string name, Transform parent, bool isHelp, Sprite cardSprite, BuiltFonts fonts)
        {
            var slot = new SideNotificationFeedView.CardSlot();
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(isHelp ? 0f : 1f, 1f);
            rt.anchorMax = new Vector2(isHelp ? 0f : 1f, 1f);
            rt.pivot = new Vector2(isHelp ? 0f : 1f, 1f);
            rt.sizeDelta = new Vector2(360f, 111f); // đúng tỉ lệ 520x160 của sprite thẻ

            slot.root = rt;
            slot.group = go.AddComponent<CanvasGroup>();
            slot.background = go.AddComponent<Image>();
            slot.background.sprite = cardSprite;
            slot.background.raycastTarget = false;

            float iconX = isHelp ? 52f : -52f;
            var iconGo = new GameObject("EffectIcon", typeof(RectTransform));
            iconGo.transform.SetParent(rt, false);
            var irt = (RectTransform)iconGo.transform;
            irt.anchorMin = new Vector2(isHelp ? 0f : 1f, 0.5f);
            irt.anchorMax = new Vector2(isHelp ? 0f : 1f, 0.5f);
            irt.anchoredPosition = new Vector2(iconX, 0f);
            irt.sizeDelta = new Vector2(62f, 62f);
            slot.effectIcon = iconGo.AddComponent<Image>();
            slot.effectIcon.preserveAspect = true;
            slot.effectIcon.raycastTarget = false;

            slot.avatarImage = AvatarCache.BuildWidget(rt, "Avatar", 34f, UIStyleHelper.GoldAccent, out slot.avatarRoot);
            var art = (RectTransform)slot.avatarRoot.transform;
            art.anchorMin = new Vector2(isHelp ? 0f : 1f, 0f);
            art.anchorMax = new Vector2(isHelp ? 0f : 1f, 0f);
            art.anchoredPosition = new Vector2(isHelp ? 20f : -20f, 20f);

            // Rãnh chữ của sprite: help x 0.26..0.95, sabotage x 0.05..0.74; cao y 0.20..0.80 (chừa viền vàng)
            Vector2 textMin = isHelp ? new Vector2(0.28f, 0.20f) : new Vector2(0.07f, 0.20f);
            Vector2 textMax = isHelp ? new Vector2(0.94f, 0.80f) : new Vector2(0.73f, 0.80f);
            var textBox = CreateRect("Texts", rt, textMin, textMax, Vector2.zero, Vector2.zero);
            TextAlignmentOptions align = isHelp ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;

            var uGo = CreateRect("User", textBox.transform, new Vector2(0f, 0.60f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            slot.userNameText = CreateTextOn(uGo, "Khách làng", fonts.BodyExtraBold, 17, align, UIStyleHelper.TextPrimary, null);
            FitOneLine(slot.userNameText, 12f, 17f);

            var eGo = CreateRect("Effect", textBox.transform, new Vector2(0f, 0.32f), new Vector2(1f, 0.62f), Vector2.zero, Vector2.zero);
            slot.effectTitleText = CreateTextOn(eGo, "Hiệu ứng", fonts.BodyBold, 14, align, UIStyleHelper.CandyVanilla, null);
            FitOneLine(slot.effectTitleText, 11f, 14f);

            var dGo = CreateRect("Delta", textBox.transform, new Vector2(0f, 0f), new Vector2(1f, 0.34f), Vector2.zero, Vector2.zero);
            slot.deltaText = CreateTextOn(dGo, "+10 TẦNG", fonts.TitleBaloo, 18, align, UIStyleHelper.GoldAccent, null);
            FitOneLine(slot.deltaText, 12f, 18f);

            go.SetActive(false);
            return slot;
        }

        static void FitOneLine(TMP_Text t, float min, float max)
        {
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.enableAutoSizing = true;
            t.fontSizeMin = min;
            t.fontSizeMax = max;
        }

        static QueueAndLeaderboardView BuildBottomBar(Transform parent, BuiltFonts fonts, SpriteLookupEntry[] icons)
        {
            var go = CreateRect("BottomBar", parent, new Vector2(0f, 0f), new Vector2(1f, 0.13f), Vector2.zero, Vector2.zero);
            var view = go.AddComponent<QueueAndLeaderboardView>();
            view.effectIcons = icons;

            // Thanh hàng đợi var vô tận (queue_bar_frame.png có lề trong suốt ~7.8% mỗi bên và ngọn lửa tới x=0.155)
            var qBar = CreatePanel("QueueBar", go.transform, new Vector2(-0.055f, 0.41f), new Vector2(1.055f, 0.99f),
                Vector2.zero, Vector2.zero, LoadSprite($"{SpritesDir}/queue_bar_frame.png"), UIStyleHelper.PanelDark);

            var countGo = CreateRect("QueueCount", qBar, new Vector2(0.168f, 0.17f), new Vector2(0.39f, 0.67f), Vector2.zero, Vector2.zero);
            view.queueCountText = CreateTextOn(countGo, "Hàng đợi: 0", fonts.TitleBaloo, 24, TextAlignmentOptions.MidlineLeft, UIStyleHelper.CandyVanilla, fonts.TitleOutlineMat);
            view.queueCountText.textWrappingMode = TextWrappingModes.NoWrap;
            view.queueCountText.enableAutoSizing = true;
            view.queueCountText.fontSizeMin = 18f;
            view.queueCountText.fontSizeMax = 24f;

            var iconsRow = CreateRect("PreviewIcons", qBar, new Vector2(0.395f, 0.19f), new Vector2(0.89f, 0.65f), Vector2.zero, Vector2.zero);
            var hlg = iconsRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            view.previewSlots = new QueueAndLeaderboardView.QueueSlot[8];
            for (int i = 0; i < 8; i++)
            {
                var slotGo = CreateRect($"Q_{i}", iconsRow.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(40f, 40f));
                var border = slotGo.AddComponent<Image>();
                border.color = UIStyleHelper.HelpGreen;
                border.raycastTarget = false;

                var innerGo = CreateRect("Inner", slotGo.transform, new Vector2(0.09f, 0.09f), new Vector2(0.91f, 0.91f), Vector2.zero, Vector2.zero);
                var innerImg = innerGo.AddComponent<Image>();
                innerImg.color = new Color32(0x1B, 0x10, 0x2B, 0xFF);
                innerImg.raycastTarget = false;

                var iconGo = CreateRect("Icon", slotGo.transform, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), Vector2.zero, Vector2.zero);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                slotGo.SetActive(false);
                view.previewSlots[i] = new QueueAndLeaderboardView.QueueSlot { root = slotGo, border = border, icon = iconImg };
            }

            // Dải Top Phá / Top Giúp gọn dưới cùng
            var lbBar = CreatePanel("LeaderboardBar", go.transform, new Vector2(0.02f, 0.04f), new Vector2(0.832f, 0.38f),
                Vector2.zero, Vector2.zero, null, UIStyleHelper.PanelDeep);
            view.leaderboardBg = lbBar.GetComponent<Image>();

            var tpGo = CreateRect("TopPha", lbBar, new Vector2(0.02f, 0f), new Vector2(0.49f, 1f), Vector2.zero, Vector2.zero);
            view.topPhaText = CreateTextOn(tpGo, "Top Phá: Chưa có", fonts.BodyBold, 18, TextAlignmentOptions.MidlineLeft, UIStyleHelper.SabotageOrange, null);
            view.topPhaText.textWrappingMode = TextWrappingModes.NoWrap;
            view.topPhaText.overflowMode = TextOverflowModes.Ellipsis;
            view.topPhaText.enableAutoSizing = true;
            view.topPhaText.fontSizeMin = 14f;
            view.topPhaText.fontSizeMax = 18f;

            var tgGo = CreateRect("TopGiup", lbBar, new Vector2(0.51f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero);
            view.topGiupText = CreateTextOn(tgGo, "Top Giúp: Chưa có", fonts.BodyBold, 18, TextAlignmentOptions.MidlineRight, UIStyleHelper.HelpGreen, null);
            view.topGiupText.textWrappingMode = TextWrappingModes.NoWrap;
            view.topGiupText.overflowMode = TextOverflowModes.Ellipsis;
            view.topGiupText.enableAutoSizing = true;
            view.topGiupText.fontSizeMin = 14f;
            view.topGiupText.fontSizeMax = 18f;

            // Pill trạng thái kết nối góc dưới phải (nền tối rõ nét, chữ 1 dòng không gãy)
            var stBox = CreatePanel("ConnStatus", go.transform, new Vector2(0.84f, 0.04f), new Vector2(0.985f, 0.38f),
                Vector2.zero, Vector2.zero, null, UIStyleHelper.PanelDeep);
            view.connStatusBg = stBox.GetComponent<Image>();

            var dotGo = CreateRect("Dot", stBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -6f), new Vector2(22f, 6f));
            view.statusDot = dotGo.AddComponent<Image>();
            view.statusDot.color = UIStyleHelper.StatusDemo;
            view.statusDot.raycastTarget = false;

            var lblGo = CreateRect("Label", stBox, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 0f), new Vector2(-8f, 0f));
            view.statusLabel = CreateTextOn(lblGo, "demo", fonts.BodyBold, 15, TextAlignmentOptions.MidlineLeft, new Color32(0xEB, 0xE6, 0xF5, 0xFF), null);
            view.statusLabel.textWrappingMode = TextWrappingModes.NoWrap;
            view.statusLabel.enableAutoSizing = true;
            view.statusLabel.fontSizeMin = 12f;
            view.statusLabel.fontSizeMax = 15f;

            return view;
        }

        static PopTextPoolView BuildPopTextPool(Transform parent, RectTransform canvasRect, BuiltFonts fonts, SpriteLookupEntry[] popups)
        {
            var go = CreateRect("PopTextPool", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var view = go.AddComponent<PopTextPoolView>();
            view.canvasRect = canvasRect;
            view.popupSprites = popups;
            view.slots = new PopTextPoolView.PopSlot[PopTextPoolView.PoolSize];

            for (int i = 0; i < PopTextPoolView.PoolSize; i++)
            {
                var pGo = new GameObject($"Pop_{i}", typeof(RectTransform));
                pGo.transform.SetParent(go.transform, false);
                var rt = (RectTransform)pGo.transform;
                rt.sizeDelta = new Vector2(280f, 140f);
                var cg = pGo.AddComponent<CanvasGroup>();

                var imgGo = CreateRect("Sticker", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var img = imgGo.AddComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;

                var txt = CreateText("Fallback", rt, "BẸP!", fonts.TitleBaloo, 46, TextAlignmentOptions.Center, UIStyleHelper.GoldAccent, fonts.TitleOutlineMat);

                pGo.SetActive(false);
                view.slots[i] = new PopTextPoolView.PopSlot
                {
                    root = rt,
                    group = cg,
                    stickerImage = img,
                    fallbackLabel = txt
                };
            }

            return view;
        }

        static EndScreenView BuildEndScreen(Transform parent, BuiltFonts fonts)
        {
            // View nằm trên holder luôn active; panel con mới là phần bật/tắt (tránh tự tắt chính view => mất đăng ký sự kiện)
            var holder = CreateRect("EndScreen", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var go = CreateRect("Panel", holder.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.58f);

            var view = holder.AddComponent<EndScreenView>();
            view.panelRoot = go;
            view.winBannerSprite = LoadSprite($"{SpritesDir}/banner_win.png");
            view.loseBannerSprite = LoadSprite($"{SpritesDir}/banner_lose.png");

            var bannerRt = CreatePanel("Banner", go.transform, new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.80f),
                Vector2.zero, Vector2.zero, view.winBannerSprite, UIStyleHelper.PanelDeep);
            view.bannerImage = bannerRt.GetComponent<Image>();

            var titleGo = CreateRect("Title", bannerRt, new Vector2(0.18f, 0.52f), new Vector2(0.84f, 0.86f), Vector2.zero, Vector2.zero);
            view.titleText = CreateTextOn(titleGo, "THẮNG VÁN! +1 WIN", fonts.TitleBaloo, 42, TextAlignmentOptions.Center, UIStyleHelper.GoldAccent, fonts.TitleOutlineMat);
            FitOneLine(view.titleText, 24f, 42f);

            var reasonGo = CreateRect("Reason", bannerRt, new Vector2(0.19f, 0.27f), new Vector2(0.77f, 0.52f), Vector2.zero, Vector2.zero);
            view.reasonText = CreateTextOn(reasonGo, string.Empty, fonts.BodyBold, 20, TextAlignmentOptions.Center, UIStyleHelper.TextPrimary, null);
            view.reasonText.enableAutoSizing = true;
            view.reasonText.fontSizeMin = 15f;
            view.reasonText.fontSizeMax = 20f;

            var winDeltaGo = CreateRect("WinDelta", bannerRt, new Vector2(0.20f, 0.08f), new Vector2(0.74f, 0.27f), Vector2.zero, Vector2.zero);
            view.winDeltaText = CreateTextOn(winDeltaGo, "WIN 1 / 10", fonts.TitleBaloo, 28, TextAlignmentOptions.Center, UIStyleHelper.CandyVanilla, fonts.TitleOutlineMat);
            FitOneLine(view.winDeltaText, 20f, 28f);

            var queueNoticeGo = CreateRect("QueueNotice", go.transform, new Vector2(0.10f, 0.40f), new Vector2(0.90f, 0.48f), Vector2.zero, Vector2.zero);
            view.queueCarryNoticeText = CreateTextOn(queueNoticeGo, string.Empty, fonts.BodyBold, 22, TextAlignmentOptions.Center, UIStyleHelper.GoldAccent, null);

            // Nút bấm TIẾP TỤC bắt buộc
            Sprite btnSp = LoadSprite($"{SpritesDir}/btn_continue.png");
            view.continueButton = CreateButton("ContinueButton", go.transform, new Vector2(0.28f, 0.26f), new Vector2(0.72f, 0.38f),
                "TIẾP TỤC", fonts.TitleBaloo, 36, btnSp, UIStyleHelper.HelpGreen);

            // Panel tổng kết buổi live khi chạm targetWins
            var summaryGo = CreatePanel("SessionSummary", go.transform, new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.46f),
                Vector2.zero, Vector2.zero, null, UIStyleHelper.PanelDeep);
            view.sessionSummaryRoot = summaryGo.gameObject;

            var topPhaGo = CreateRect("Top5Pha", summaryGo, new Vector2(0.04f, 0.30f), new Vector2(0.48f, 0.94f), Vector2.zero, Vector2.zero);
            view.sessionTopPhaText = CreateTextOn(topPhaGo, "TOP 5 PHÁ", fonts.BodyBold, 20, TextAlignmentOptions.TopLeft, UIStyleHelper.SabotageOrange, null);

            var topGiupGo = CreateRect("Top5Giup", summaryGo, new Vector2(0.52f, 0.30f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);
            view.sessionTopGiupText = CreateTextOn(topGiupGo, "TOP 5 GIÚP", fonts.BodyBold, 20, TextAlignmentOptions.TopLeft, UIStyleHelper.HelpGreen, null);

            view.continueEndlessButton = CreateButton("ContinueEndlessBtn", summaryGo, new Vector2(0.06f, 0.06f), new Vector2(0.48f, 0.24f),
                "CHƠI TIẾP (VÔ HẠN)", fonts.BodyExtraBold, 22, btnSp, UIStyleHelper.HelpGreen);
            view.resetWinsButton = CreateButton("ResetWinsBtn", summaryGo, new Vector2(0.52f, 0.06f), new Vector2(0.94f, 0.24f),
                "RESET WIN VỀ 0", fonts.BodyExtraBold, 22, null, UIStyleHelper.SabotageRed);

            summaryGo.gameObject.SetActive(false);
            go.SetActive(false);
            return view;
        }

        static SettingsMenuView BuildSettingsMenu(Transform parent, BuiltFonts fonts)
        {
            var holder = CreateRect("SettingsMenuF10", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var go = CreateRect("Panel", holder.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);

            var view = holder.AddComponent<SettingsMenuView>();
            view.panelRoot = go;

            var card = CreatePanel("Panel", go.transform, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.92f),
                Vector2.zero, Vector2.zero, null, UIStyleHelper.PanelDeep);

            var header = CreateRect("Header", card, new Vector2(0.04f, 0.91f), new Vector2(0.96f, 0.98f), Vector2.zero, Vector2.zero);
            CreateTextOn(header, "CÀI ĐẶT BÁNH CƯỚI 100 TẦNG (F10)", fonts.TitleBaloo, 28, TextAlignmentOptions.Center, UIStyleHelper.GoldAccent, null);

            view.goalFloorsInput = CreateLabeledInput(card, "Số tầng để thắng (goalFloors)", "100", 0.83f, fonts);
            view.targetWinsInput = CreateLabeledInput(card, "Mục tiêu số Win (0 = vô hạn)", "10", 0.76f, fonts);
            view.baseMaxHpInput = CreateLabeledInput(card, "HP Đế Đặt Bánh (baseMaxHp)", "100", 0.69f, fonts);
            view.overflowDmgInput = CreateLabeledInput(card, "Sát thương mỗi tầng phá dư", "10", 0.62f, fonts);
            view.livesPerRoundInput = CreateLabeledInput(card, "Số mạng kem / ván (1–5)", "3", 0.55f, fonts);
            view.queueIntervalInput = CreateLabeledInput(card, "Giãn cách hàng đợi (giây)", "1.0", 0.48f, fonts);

            // Kích thước cửa sổ
            var wsLbl = CreateRect("WindowSizeLabel", card, new Vector2(0.05f, 0.40f), new Vector2(0.55f, 0.46f), Vector2.zero, Vector2.zero);
            view.windowSizeLabel = CreateTextOn(wsLbl, "Cửa sổ vuông: 1080×1080", fonts.BodyBold, 19, TextAlignmentOptions.Left, UIStyleHelper.TextPrimary, null);
            view.win720Button = CreateButton("Win720", card, new Vector2(0.56f, 0.405f), new Vector2(0.68f, 0.455f), "720", fonts.BodyBold, 18, null, UIStyleHelper.CandyChoco);
            view.win1080Button = CreateButton("Win1080", card, new Vector2(0.70f, 0.405f), new Vector2(0.82f, 0.455f), "1080", fonts.BodyBold, 18, null, UIStyleHelper.HelpGreen);
            view.win1440Button = CreateButton("Win1440", card, new Vector2(0.84f, 0.405f), new Vector2(0.96f, 0.455f), "1440", fonts.BodyBold, 18, null, UIStyleHelper.CandyChoco);

            // Âm lượng & TTS
            view.musicSlider = CreateLabeledSlider(card, "Nhạc nền", 0.33f, fonts);
            view.sfxSlider = CreateLabeledSlider(card, "Âm hiệu ứng (SFX)", 0.27f, fonts);
            view.ttsToggle = CreateLabeledToggle(card, "Bật giọng loa làng TTS (bậc 5+)", 0.21f, fonts);

            // Nút thao tác nhanh cho streamer
            view.addWinButton = CreateButton("BtnAddWin", card, new Vector2(0.05f, 0.13f), new Vector2(0.26f, 0.19f), "+1 WIN", fonts.BodyExtraBold, 19, null, UIStyleHelper.HelpGreen);
            view.subWinButton = CreateButton("BtnSubWin", card, new Vector2(0.28f, 0.13f), new Vector2(0.49f, 0.19f), "-1 WIN", fonts.BodyExtraBold, 19, null, UIStyleHelper.SabotageRed);
            view.resetWinsButton = CreateButton("BtnResetWin", card, new Vector2(0.51f, 0.13f), new Vector2(0.72f, 0.19f), "RESET WIN", fonts.BodyExtraBold, 18, null, UIStyleHelper.SabotageOrange);
            view.clearQueueButton = CreateButton("BtnClearQ", card, new Vector2(0.74f, 0.13f), new Vector2(0.95f, 0.19f), "XÓA HÀNG ĐỢI", fonts.BodyExtraBold, 16, null, UIStyleHelper.CandyChoco);

            var fbGo = CreateRect("Feedback", card, new Vector2(0.05f, 0.085f), new Vector2(0.95f, 0.125f), Vector2.zero, Vector2.zero);
            view.feedbackText = CreateTextOn(fbGo, string.Empty, fonts.BodyBold, 17, TextAlignmentOptions.Center, UIStyleHelper.GoldAccent, null);

            view.saveButton = CreateButton("SaveBtn", card, new Vector2(0.18f, 0.02f), new Vector2(0.48f, 0.08f), "LƯU CÀI ĐẶT", fonts.BodyExtraBold, 22, null, UIStyleHelper.HelpGreen);
            view.closeButton = CreateButton("CloseBtn", card, new Vector2(0.52f, 0.02f), new Vector2(0.82f, 0.08f), "ĐÓNG", fonts.BodyExtraBold, 22, null, UIStyleHelper.PanelDark);

            go.SetActive(false);
            return view;
        }

        #region UI Primitive Helpers

        static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return go;
        }

        static RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Sprite sprite, Color fallbackColor)
        {
            var go = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = sprite != null ? Color.white : fallbackColor;
            img.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        static TMP_Text CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size, TextAlignmentOptions align, Color color, Material mat)
        {
            var go = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return CreateTextOn(go, text, font, size, align, color, mat);
        }

        static TMP_Text CreateTextOn(GameObject go, string text, TMP_FontAsset font, float size, TextAlignmentOptions align, Color color, Material mat)
        {
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            if (mat != null) tmp.fontSharedMaterial = mat;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        static Button CreateButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, string label, TMP_FontAsset font, float fontSize, Sprite sprite, Color color)
        {
            var go = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = sprite != null ? Color.white : color;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            CreateText("Label", go.transform, label, font, fontSize, TextAlignmentOptions.Center, UIStyleHelper.TextPrimary, null);
            return btn;
        }

        static TMP_InputField CreateLabeledInput(Transform parent, string label, string defaultVal, float yMin, BuiltFonts fonts)
        {
            var row = CreateRect("Row_" + label, parent, new Vector2(0.05f, yMin), new Vector2(0.95f, yMin + 0.055f), Vector2.zero, Vector2.zero);
            var lblGo = CreateRect("Label", row.transform, new Vector2(0f, 0f), new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero);
            CreateTextOn(lblGo, label, fonts.BodyBold, 19, TextAlignmentOptions.Left, UIStyleHelper.TextPrimary, null);

            var fieldGo = CreateRect("Input", row.transform, new Vector2(0.70f, 0.06f), new Vector2(1f, 0.94f), Vector2.zero, Vector2.zero);
            var bg = fieldGo.AddComponent<Image>();
            bg.color = new Color(0.18f, 0.14f, 0.25f, 1f);

            var textArea = CreateRect("TextArea", fieldGo.transform, new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.95f), Vector2.zero, Vector2.zero);
            var textComp = CreateTextOn(CreateRect("Text", textArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), defaultVal, fonts.BodyExtraBold, 20, TextAlignmentOptions.Center, UIStyleHelper.GoldAccent, null);

            var input = fieldGo.AddComponent<TMP_InputField>();
            input.textViewport = (RectTransform)textArea.transform;
            input.textComponent = textComp;
            input.text = defaultVal;
            return input;
        }

        static Slider CreateLabeledSlider(Transform parent, string label, float yMin, BuiltFonts fonts)
        {
            var row = CreateRect("Slider_" + label, parent, new Vector2(0.05f, yMin), new Vector2(0.95f, yMin + 0.05f), Vector2.zero, Vector2.zero);
            var lblGo = CreateRect("Label", row.transform, new Vector2(0f, 0f), new Vector2(0.38f, 1f), Vector2.zero, Vector2.zero);
            CreateTextOn(lblGo, label, fonts.BodyBold, 19, TextAlignmentOptions.Left, UIStyleHelper.TextPrimary, null);

            var sliderGo = CreateRect("Slider", row.transform, new Vector2(0.40f, 0.15f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);
            var bg = CreatePanel("Bg", sliderGo.transform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero, null, new Color(0.22f, 0.18f, 0.3f, 1f));
            var fillArea = CreateRect("FillArea", sliderGo.transform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, UIStyleHelper.HelpGreen);
            var handleArea = CreateRect("HandleArea", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = CreatePanel("Handle", handleArea.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(22f, 22f), null, UIStyleHelper.GoldAccent);

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        static Toggle CreateLabeledToggle(Transform parent, string label, float yMin, BuiltFonts fonts)
        {
            var row = CreateRect("Toggle_" + label, parent, new Vector2(0.05f, yMin), new Vector2(0.95f, yMin + 0.05f), Vector2.zero, Vector2.zero);
            var box = CreatePanel("Box", row.transform, new Vector2(0f, 0.12f), new Vector2(0.055f, 0.88f), Vector2.zero, Vector2.zero, null, new Color(0.22f, 0.18f, 0.3f, 1f));
            var check = CreatePanel("Check", box, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), Vector2.zero, Vector2.zero, null, UIStyleHelper.HelpGreen);
            var lblGo = CreateRect("Label", row.transform, new Vector2(0.08f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            CreateTextOn(lblGo, label, fonts.BodyBold, 19, TextAlignmentOptions.Left, UIStyleHelper.TextPrimary, null);

            var toggle = row.AddComponent<Toggle>();
            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = true;
            return toggle;
        }

        #endregion
    }
}
