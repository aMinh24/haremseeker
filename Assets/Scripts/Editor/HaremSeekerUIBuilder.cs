#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using HaremSeeker.UI;
using HaremSeeker.View3D;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace HaremSeeker.EditorTools
{
    /// <summary>
    /// Idempotent builder creating Assets/Prefabs/UI/DualCardView.prefab and Assets/Scenes/HaremSeeker_Main.unity.
    /// </summary>
    public static class HaremSeekerUIBuilder
    {
        private const string ArtRoot = "Assets/Art/UI";
        private const string PrefabDir = "Assets/Prefabs/UI";
        private const string CardPrefabPath = "Assets/Prefabs/UI/DualCardView.prefab";
        private const string ScenePath = "Assets/Scenes/HaremSeeker_Main.unity";

        private static TMPro.TMP_FontAsset _defaultFont;
        private static Dictionary<string, Sprite> _sprites;

        [MenuItem("HaremSeeker/Build All UI & Scene")]
        public static void BuildAll()
        {
            EnsureTmpEssentials();
            ReimportArtSprites();
            _sprites = LoadAllSprites();
            _defaultFont = LoadTmpFont();

            if (!Directory.Exists(PrefabDir)) Directory.CreateDirectory(PrefabDir);
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            GameObject cardPrefab = BuildDualCardPrefab();
            BuildMainScene(cardPrefab);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HaremSeekerUIBuilder] BuildAll complete! Loaded {_sprites.Count} UI sprites. Scene saved to {ScenePath}.");
        }

        private static void EnsureTmpEssentials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }
        }

        private static void ReimportArtSprites()
        {
            if (!AssetDatabase.IsValidFolder(ArtRoot)) return;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!path.EndsWith(".png")) continue;
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                bool needsSave = false;
                if (path.EndsWith("bg_battle_sky_v01.png"))
                {
                    if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.wrapMode != TextureWrapMode.Clamp)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.maxTextureSize = 2048;
                        ti.mipmapEnabled = false;
                        needsSave = true;
                    }
                }
                else if (path.Contains("/Cards/UH/") || path.Contains("/Cards/TH/") ||
                         path.EndsWith("hud_hp_fill_ally.png") || path.EndsWith("hud_hp_fill_enemy.png") ||
                         path.EndsWith("btn_end_turn_hex_normal.png") || path.EndsWith("btn_end_turn_hex_pressed.png") || path.EndsWith("btn_end_turn_hex_disabled.png") ||
                         path.EndsWith("orb_energy_bg.png") || path.EndsWith("drop_card_cost.png") || path.EndsWith("badge_block_shield.png"))
                {
                    if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.wrapMode != TextureWrapMode.Clamp || ti.mipmapEnabled)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.mipmapEnabled = false;
                        ti.maxTextureSize = 1024;
                        needsSave = true;
                    }
                }
                else if (path.EndsWith("hud_hp_frame_ally.png") || path.EndsWith("hud_hp_frame_enemy.png"))
                {
                    Vector4 targetBorder = new Vector4(72f, 26f, 72f, 26f);
                    if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.spriteBorder != targetBorder || ti.wrapMode != TextureWrapMode.Clamp)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.mipmapEnabled = false;
                        ti.spriteBorder = targetBorder;
                        ti.maxTextureSize = 1024;
                        needsSave = true;
                    }
                }
                else if (path.EndsWith("pill_intent_bg.png"))
                {
                    Vector4 targetBorder = new Vector4(64f, 24f, 64f, 24f);
                    if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.spriteBorder != targetBorder || ti.wrapMode != TextureWrapMode.Clamp)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.mipmapEnabled = false;
                        ti.spriteBorder = targetBorder;
                        ti.maxTextureSize = 1024;
                        needsSave = true;
                    }
                }

                if (needsSave) ti.SaveAndReimport();
            }
            AssetDatabase.Refresh();
        }

        private static Dictionary<string, Sprite> LoadAllSprites()
        {
            var dict = new Dictionary<string, Sprite>(System.StringComparer.OrdinalIgnoreCase);
            if (!AssetDatabase.IsValidFolder(ArtRoot)) return dict;
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtRoot });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                {
                    string key = Path.GetFileNameWithoutExtension(path);
                    dict[key] = sp;
                }
            }
            return dict;
        }

        private static Sprite S(string key)
        {
            if (_sprites != null && _sprites.TryGetValue(key, out Sprite sp)) return sp;
            return null;
        }

        private static TMPro.TMP_FontAsset LoadTmpFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) font = TMPro.TMP_Settings.defaultFontAsset;
            return font;
        }

        // ------------------------------------------------------------------
        // PREFAB: DualCardView.prefab
        // ------------------------------------------------------------------
        private static GameObject BuildDualCardPrefab()
        {
            GameObject root = new GameObject("DualCardView", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(DualCardView));
            RectTransform rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(210, 310);

            var hitImg = root.GetComponent<UnityEngine.UI.Image>();
            hitImg.color = new Color(1, 1, 1, 0.004f); // raycast target
            hitImg.raycastTarget = true;

            var btn = root.GetComponent<UnityEngine.UI.Button>();
            btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            btn.targetGraphic = hitImg;

            // Selection glow behind frame (crisp 9-slice cyan highlight)
            var glow = CreateImg("SelectionGlow", root.transform, S("selection_glow_cyan"), new Color(0.32f, 0.94f, 1f, 0.95f), false, true);
            Stretch(glow.rectTransform, -10, -10, -10, -10);
            glow.pixelsPerUnitMultiplier = 2.4f;
            glow.gameObject.SetActive(false);

            // Ornate painterly star frame
            var frame = CreateImg("Frame", root.transform, S("card_frame_2star"), Color.white, false, false);
            Stretch(frame.rectTransform, 0, 0, 0, 0);

            // ART-04 full-bleed Unit Half illustration inside upper window (cleanly inset inside frame border & above divider)
            var uhMaskGo = new GameObject("UhArtMask", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            uhMaskGo.transform.SetParent(root.transform, false);
            SetAnchorBand((RectTransform)uhMaskGo.transform, 0.085f, 0.418f, 0.915f, 0.875f);
            var uhIcon = CreateImg("UhIcon", uhMaskGo.transform, S("uh_01") ?? S("ico_uh_01"), Color.white, false);
            Stretch(uhIcon.rectTransform, 0, 0, 0, 0);
            var uhFitter = uhIcon.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            uhFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            uhFitter.aspectRatio = 1.5f;

            // ART-04 full-bleed Terrain Half illustration inside lower window
            var thMaskGo = new GameObject("ThArtMask", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            thMaskGo.transform.SetParent(root.transform, false);
            SetAnchorBand((RectTransform)thMaskGo.transform, 0.085f, 0.068f, 0.915f, 0.348f);
            var thIcon = CreateImg("ThIcon", thMaskGo.transform, S("th_01") ?? S("ico_hex_earth"), Color.white, false);
            Stretch(thIcon.rectTransform, 0, 0, 0, 0);
            var thFitter = thIcon.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            thFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            thFitter.aspectRatio = 1.5f;

            // Sleek dark title band along top edge of upper bay so title reads clean
            var titleScrim = CreateImg("TitleScrim", uhMaskGo.transform, null, new Color(0.03f, 0.07f, 0.14f, 0.72f), false);
            SetAnchorBand(titleScrim.rectTransform, 0f, 0.775f, 1f, 1f);

            var title = CreateTMP("TitleText", root.transform, "Card Title", 15, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(title.rectTransform, 0.25f, 0.785f, 0.81f, 0.868f);
            title.outlineWidth = 0.24f;
            title.outlineColor = new Color32(4, 10, 22, 255);
            title.enableAutoSizing = true;
            title.fontSizeMin = 9;
            title.fontSizeMax = 15;
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

            // Optional detail labels (shown in UI-05 Inspector & tap detail modal; hidden on compact hand cards!)
            var uhLabel = CreateTMP("UhLabel", root.transform, "Guard", 14, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(uhLabel.rectTransform, 0.10f, 0.495f, 0.90f, 0.565f);
            uhLabel.outlineWidth = 0.22f; uhLabel.outlineColor = new Color32(4, 10, 22, 255);
            uhLabel.enableAutoSizing = true; uhLabel.fontSizeMin = 10; uhLabel.fontSizeMax = 15;
            var uhDesc = CreateTMP("UhDesc", root.transform, "+10 Block", 12, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(uhDesc.rectTransform, 0.10f, 0.425f, 0.90f, 0.495f);
            uhDesc.outlineWidth = 0.22f; uhDesc.outlineColor = new Color32(4, 10, 22, 255);
            uhDesc.enableAutoSizing = true; uhDesc.fontSizeMin = 9; uhDesc.fontSizeMax = 13;
            uhDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;

            var thLabel = CreateTMP("ThLabel", root.transform, "Earth Hex", 13, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(thLabel.rectTransform, 0.10f, 0.135f, 0.90f, 0.195f);
            thLabel.outlineWidth = 0.22f; thLabel.outlineColor = new Color32(4, 10, 22, 255);
            thLabel.enableAutoSizing = true; thLabel.fontSizeMin = 10; thLabel.fontSizeMax = 14;
            var thDesc = CreateTMP("ThDesc", root.transform, "Set Earth tile", 11, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetAnchorBand(thDesc.rectTransform, 0.10f, 0.072f, 0.90f, 0.135f);
            thDesc.outlineWidth = 0.22f; thDesc.outlineColor = new Color32(4, 10, 22, 255);
            thDesc.enableAutoSizing = true; thDesc.fontSizeMin = 9; thDesc.fontSizeMax = 12;
            thDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;

            // ART-05 Energy cost teardrop top-left
            var orb = CreateImg("EnergyOrb", root.transform, S("drop_card_cost") ?? S("ico_energy"), Color.white, false);
            orb.preserveAspect = true;
            SetRect(orb.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(20, -28), new Vector2(54, 66));
            var energyTxt = CreateTMP("EnergyText", orb.transform, "1", 26, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            energyTxt.outlineWidth = 0.28f;
            energyTxt.outlineColor = new Color32(6, 18, 38, 255);
            SetRect(energyTxt.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), Vector2.zero);

            // Element gem top-right
            var elem = CreateImg("ElementGem", root.transform, S("ico_elem_water"), Color.white, false);
            elem.preserveAspect = true;
            SetRect(elem.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-20, -24), new Vector2(40, 40));

            var view = root.GetComponent<DualCardView>();
            view.WireRefs(rt, root.GetComponent<CanvasGroup>(), btn, glow, frame, orb, energyTxt, elem, title,
                uhIcon, uhLabel, uhDesc, thIcon, thLabel, thDesc, titleScrim);

            FitAllSlicedImages(root.transform, new Vector2(210, 310));
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        // ------------------------------------------------------------------
        // SCENE: HaremSeeker_Main.unity
        // ------------------------------------------------------------------
        private static void BuildMainScene(GameObject cardPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.96f, 0.88f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.eulerAngles = new Vector3(48f, -32f, 0f);
            RenderSettings.ambientLight = new Color(0.50f, 0.58f, 0.72f);

            // Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.66f, 0.92f);
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 120f;
            cam.fieldOfView = 42f;
            camGo.transform.position = new Vector3(0f, 3.6f, -8.8f);
            camGo.transform.LookAt(new Vector3(0f, 1.3f, 0.6f));

            // Dedicated camera-space backdrop canvas for UI-08 Battle sky (renders behind 3D arena, never covers 3D or affects other screens)
            var battleSkyGo = new GameObject("UIRoot_BattleSkyCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            var battleSkyCanvas = battleSkyGo.GetComponent<Canvas>();
            battleSkyCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            battleSkyCanvas.worldCamera = cam;
            battleSkyCanvas.planeDistance = 95f;
            battleSkyCanvas.sortingOrder = -100;
            var bsScaler = battleSkyGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            bsScaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            bsScaler.referenceResolution = new Vector2(UIPalette.RefWidth, UIPalette.RefHeight);
            bsScaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            bsScaler.matchWidthOrHeight = 0.5f;
            var battleSkyImg = CreateImg("BattleSkyBG", battleSkyGo.transform, S("bg_battle_sky_v01"), Color.white, false);
            Stretch(battleSkyImg.rectTransform, 0, 0, 0, 0);
            var bsFitter = battleSkyImg.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            bsFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            bsFitter.aspectRatio = 1080f / 1920f;
            battleSkyGo.SetActive(false);

            // EventSystem (Input System ONLY!)
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // 3D Backdrop Rig
            var rigGo = new GameObject("3D_BackdropRoot", typeof(GrayboxBackdropRig));
            var rig = rigGo.GetComponent<GrayboxBackdropRig>();
            rig.SetCamera(cam);
            rig.SetBattleSkyBackdrop(battleSkyGo);
            rig.RebuildInEditor();

            // Main Canvas (1080x1920, Match 0.5)
            var mainCanvasGo = CreateCanvas("UIRoot_MainCanvas", 0);
            var mainSafe = CreateSafeArea(mainCanvasGo.transform);

            // Overlay Canvas (SortOrder 100)
            var ovCanvasGo = CreateCanvas("UIRoot_OverlayCanvas", 100);
            var ovSafe = CreateSafeArea(ovCanvasGo.transform);

            // Master Controller + Atlas
            var ctrlGo = new GameObject("UIController", typeof(UIAtlasRefs), typeof(UINavigationController));
            var atlas = ctrlGo.GetComponent<UIAtlasRefs>();
            var entries = new List<NamedSprite>();
            foreach (var kv in _sprites) entries.Add(new NamedSprite { key = kv.Key, sprite = kv.Value });
            atlas.SetEntries(entries);

            // Build all screens
            var s01 = BuildUI01_Title(mainSafe);
            var s02 = BuildUI02_Lobby(mainSafe);
            var s03 = BuildUI03_Squad(mainSafe);
            var s04 = BuildUI04_HeroDetail(mainSafe);
            var s05 = BuildUI05_Deck(mainSafe, cardPrefab);
            var s06 = BuildUI06_SkyMap(mainSafe);
            var s08 = BuildUI08_Battle(mainSafe, cardPrefab);

            // Shared Bottom Dock
            var dock = BuildBottomDock(mainSafe, out var dockBtns, out var dockPills);

            // Overlay Modals
            var m07 = BuildUI07_NodeModal(ovSafe, cardPrefab);
            var m09 = BuildUI09_ResultModal(ovSafe);
            var m10 = BuildUI10_Overlays(ovSafe);

            // Wire Master Router
            var nav = ctrlGo.GetComponent<UINavigationController>();
            nav.WireRefs(atlas, rig, dock, dockBtns, dockPills, s01, s02, s03, s04, s05, s06, s08, m07, m09, m10);

            // Default initial visibility: UI-01 active, others hidden cleanly
            s01.gameObject.SetActive(true);
            s02.gameObject.SetActive(false);
            s03.gameObject.SetActive(false);
            s04.gameObject.SetActive(false);
            s05.gameObject.SetActive(false);
            s06.gameObject.SetActive(false);
            s08.gameObject.SetActive(false);
            dock.SetActive(false);
            m07.gameObject.SetActive(false);
            m09.gameObject.SetActive(false);

            FitAllSlicedImages(mainSafe, new Vector2(UIPalette.RefWidth, UIPalette.RefHeight));
            FitAllSlicedImages(ovSafe, new Vector2(UIPalette.RefWidth, UIPalette.RefHeight));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        // ------------------------------------------------------------------
        // SCREEN BUILDERS
        // ------------------------------------------------------------------
        private static TitleScreenController BuildUI01_Title(Transform parent)
        {
            var root = CreateScreenRoot("UI01_Title", parent, out var cg);

            // Shift background slightly further downward (~70.4% spire tip height) so the title lockup enjoys
            // both clean top breathing room (~4.2%) above the crest wings AND clear sky gap above the tower spire.
            var bgViewport = new GameObject("SkyBGViewport", typeof(RectTransform));
            bgViewport.transform.SetParent(root, false);
            var bgViewportRt = (RectTransform)bgViewport.transform;
            SetAnchorBand(bgViewportRt, 0f, -0.115f, 1f, 0.995f);

            var bg = CreateImg("SkyBG", bgViewportRt, S("bg_title_portrait") ?? S("bg_sky_portrait"), Color.white, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);
            var bgFitter = bg.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            bgFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = 1080f / 1920f;

            // Subtle atmospheric tint keeping the central Resonance Tower bright and clear
            var scrim = CreateImg("SoftTint", root, null, new Color(0.03f, 0.08f, 0.18f, 0.05f), false);
            Stretch(scrim.rectTransform, 0, 0, 0, 0);

            // Smooth Bayer-dithered bottom vignette sprite behind CTA, loading bar, 100%, and status pill.
            var bottomFade = CreateImg("BottomFade", root, S("ui_bottom_fade"), Color.white, false);
            bottomFade.preserveAspect = false;
            SetAnchorBand(bottomFade.rectTransform, 0f, 0f, 1f, 0.37f);

            // Floating upper-sky title lockup (y = 0.728..0.958): top breathing room above crest, spire clear below.
            var headerGo = new GameObject("TitleHeader", typeof(RectTransform));
            headerGo.transform.SetParent(root, false);
            var headerRt = (RectTransform)headerGo.transform;
            SetAnchorBand(headerRt, 0.03f, 0.728f, 0.97f, 0.958f);

            var wingCrest = CreateImg("CrestEmblem", headerRt, S("crest_title_winged") ?? S("crest_victory") ?? S("ico_tower"), Color.white, false);
            wingCrest.preserveAspect = true;
            SetAnchorBand(wingCrest.rectTransform, 0.07f, 0.320f, 0.93f, 1.00f);

            var title = CreateTMP("TitleText", headerRt, "HAREMSEEKER", 104, Color.white, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            title.enableAutoSizing = true;
            title.fontSizeMin = 48;
            title.fontSizeMax = 104;
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            title.characterSpacing = 3.0f;
            title.enableVertexGradient = true;
            title.colorGradient = new TMPro.VertexGradient(
                new Color32(255, 246, 206, 255),
                new Color32(255, 246, 206, 255),
                new Color32(214, 158, 58, 255),
                new Color32(214, 158, 58, 255));
            title.outlineWidth = 0.30f;
            title.outlineColor = new Color32(6, 14, 28, 255);
            SetAnchorBand(title.rectTransform, 0.01f, 0.085f, 0.99f, 0.325f);

            var sub = CreateTMP("SubTitle", headerRt, "SHATTERED HEX SKIES", 29, new Color32(246, 251, 255, 255), TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            sub.enableAutoSizing = true;
            sub.fontSizeMin = 18;
            sub.fontSizeMax = 30;
            sub.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            sub.characterSpacing = 7.0f;
            sub.outlineWidth = 0.40f;
            sub.outlineColor = new Color32(4, 10, 24, 255);
            SetAnchorBand(sub.rectTransform, 0.05f, 0.00f, 0.95f, 0.095f);

            // Elevated dark-navy 4-diamond CTA button using approved ART-02 Normal & Pressed SpriteSwap textures
            var ctaNormal = S("btn_title_cta_normal") ?? S("btn_navy_bevel");
            var ctaPressed = S("btn_title_cta_pressed") ?? ctaNormal;
            var startBtn = CreateStyledButton("TapToStartButton", root, ctaNormal, "TAP TO START", 42, UIPalette.GoldLight, true);
            startBtn.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 1.65f;
            startBtn.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
            startBtn.spriteState = new UnityEngine.UI.SpriteState
            {
                highlightedSprite = ctaNormal,
                pressedSprite = ctaPressed,
                selectedSprite = ctaNormal
            };
            SetRect((RectTransform)startBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 224), new Vector2(636, 128));
            var prompt = startBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            prompt.color = UIPalette.GoldLight;
            prompt.characterSpacing = 3.5f;
            prompt.outlineWidth = 0.22f;
            prompt.outlineColor = new Color32(4, 10, 22, 255);
            prompt.fontSizeMin = 26;
            prompt.fontSizeMax = 44;

            // Slim glowing cyan->gold gradient progress track + crisp high-contrast percentage readout
            var barRowGo = new GameObject("LoadBarRow", typeof(RectTransform));
            barRowGo.transform.SetParent(root, false);
            var barRowRt = (RectTransform)barRowGo.transform;
            SetRect(barRowRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 128), new Vector2(746, 40));

            var barBg = CreateImg("LoadBarBg", barRowRt, S("bar_track_slim") ?? S("bar_bg"), Color.white, false, true);
            barBg.pixelsPerUnitMultiplier = 2.0f;
            SetRect(barBg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(632, 28));
            var barFill = CreateImg("LoadBarFill", barBg.transform, S("bar_fill_title_gradient") ?? S("bar_fill_block") ?? S("bar_fill_energy"), Color.white, false);
            barFill.type = UnityEngine.UI.Image.Type.Filled;
            barFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            barFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            barFill.fillAmount = 1f;
            Stretch(barFill.rectTransform, 10, 6, 10, 6);

            var percent = CreateTMP("LoadPercent", barRowRt, "100%", 27, new Color32(255, 249, 222, 255), TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            percent.enableAutoSizing = true;
            percent.fontSizeMin = 19;
            percent.fontSizeMax = 28;
            percent.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            percent.outlineWidth = 0.42f;
            percent.outlineColor = new Color32(4, 10, 24, 255);
            SetRect(percent.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(102, 40));

            // Sleek dark-navy status pill anchored cleanly above bottom safe area
            var statusPill = CreateImg("StatusPill", root, S("pill_status_dark") ?? S("btn_navy_bevel"), Color.white, false, true);
            statusPill.pixelsPerUnitMultiplier = 1.85f;
            SetRect(statusPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(452, 56));
            var status = CreateTMP("LoadStatus", statusPill.transform, "READY  •  v0.1 DEMO", 22, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            status.enableAutoSizing = true;
            status.fontSizeMin = 16;
            status.fontSizeMax = 24;
            status.characterSpacing = 1.5f;
            status.outlineWidth = 0.18f;
            status.outlineColor = new Color32(4, 10, 22, 255);
            Stretch(status.rectTransform, 24, 4, 24, 4);

            var ctrl = root.gameObject.AddComponent<TitleScreenController>();
            ctrl.WireRefs(cg, wingCrest.rectTransform, barFill, status, startBtn, prompt, percent, title, sub, bottomFade);
            return ctrl;
        }

        private static LobbyScreenController BuildUI02_Lobby(Transform parent)
        {
            var root = CreateScreenRoot("UI02_Lobby", parent, out var cg);

            // Top bar ONLY (center is completely transparent to show live 3D Lobby Diorama!)
            var topBar = CreateImg("TopBar", root, S("panel_top_bar"), Color.white, false, true);
            SetRect(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(-36, 122));

            var avatar = CreateImg("Avatar", topBar.transform, S("avatar_commander"), Color.white, false);
            SetRect(avatar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(88, 88));

            var cmdName = CreateTMP("CommanderName", topBar.transform, "COMMANDER", 26, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(cmdName.rectTransform, new Vector2(0, 0.5f), new Vector2(0.6f, 0.5f), new Vector2(0, 0.5f), new Vector2(124, 18), new Vector2(0, 36));
            var progTxt = CreateTMP("ProgressText", topBar.transform, "Floor 2/5  •  Deck 12 Cards", 20, UIPalette.CyanLight, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            SetRect(progTxt.rectTransform, new Vector2(0, 0.5f), new Vector2(0.7f, 0.5f), new Vector2(0, 0.5f), new Vector2(124, -18), new Vector2(0, 32));

            var perfBtn = CreateIconCircle("PerfButton", topBar.transform, S("ico_perf"));
            SetRect((RectTransform)perfBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(74, 74));

            var setBtn = CreateIconCircle("SettingsButton", topBar.transform, S("ico_settings"));
            SetRect((RectTransform)setBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(74, 74));

            // Optional floating toast label inside crisp pill backing
            var toastPill = CreateImg("ToastPill", root, S("pill_status_dark"), Color.white, false, true);
            SetRect(toastPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 444), new Vector2(680, 50));
            toastPill.gameObject.SetActive(false);
            var toast = CreateTMP("ToastText", toastPill.transform, "", 22, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(toast.rectTransform, 24, 4, 24, 4);

            // Thumb zone CTA cluster above bottom dock
            var playBtn = CreateHexButton("PlayButton", root, "PLAY");
            SetRect((RectTransform)playBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 215), new Vector2(215, 215));

            var pvpBtn = CreateStyledButton("AsyncPvpButton", root, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "ASYNC PVP", 22, UIPalette.CyanLight, true);
            SetRect((RectTransform)pvpBtn.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(36, 240), new Vector2(308, 86));
            var pvpIco = CreateImg("PvpIco", pvpBtn.transform, S("ico_pvp"), Color.white, false);
            SetRect(pvpIco.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(42, 42));
            pvpBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().rectTransform.offsetMin = new Vector2(68, 4);

            var quickBtn = CreateStyledButton("Quick3v3Button", root, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "QUICK 3V3", 22, UIPalette.GoldLight, true);
            SetRect((RectTransform)quickBtn.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 240), new Vector2(308, 86));
            var qIco = CreateImg("QuickIco", quickBtn.transform, S("ico_play"), Color.white, false);
            SetRect(qIco.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(34, 34));
            quickBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>().rectTransform.offsetMax = new Vector2(-60, -4);

            var ctrl = root.gameObject.AddComponent<LobbyScreenController>();
            ctrl.WireRefs(cg, playBtn, pvpBtn, quickBtn, perfBtn, setBtn, progTxt, toast);
            return ctrl;
        }

        private static SquadScreenController BuildUI03_Squad(Transform parent)
        {
            var root = CreateScreenRoot("UI03_Squad", parent, out var cg);
            var bg = CreateImg("BG", root, S("bg_sky_portrait"), Color.white, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);
            var bgTint = CreateImg("BgTint", root, null, new Color(0.06f, 0.12f, 0.25f, 0.56f), false);
            Stretch(bgTint.rectTransform, 0, 0, 0, 0);

            // Header
            BuildSubHeader(root, "SQUAD FORMATION  •  10-HEX", out var backBtn);

            // Top Preview Card
            var prev = CreateImg("PreviewPanel", root, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(prev.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -146), new Vector2(-64, 220));
            var pPort = CreateImg("PreviewPortrait", prev.transform, S("hero_01"), Color.white, false);
            SetRect(pPort.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(156, 156));
            var pName = CreateTMP("PreviewName", prev.transform, "Aurelia  •  Vanguard  (EARTH)", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(pName.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(214, 42), new Vector2(-248, 44));
            var pStats = CreateTMP("PreviewStats", prev.transform, "HP 140   ATK 24   SPD 18   BLK 32", 21, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            SetRect(pStats.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(214, -6), new Vector2(-248, 40));

            var presetA = CreateStyledButton("PresetABtn", prev.transform, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "TEAM A", 20, UIPalette.NavyDeep, true);
            SetRect((RectTransform)presetA.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(214, 20), new Vector2(184, 54));
            var presetB = CreateStyledButton("PresetBBtn", prev.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "TEAM B", 20, UIPalette.CyanLight, true);
            SetRect((RectTransform)presetB.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(410, 20), new Vector2(184, 54));

            // Middle Interactive 10-Hex (3-2-3-2) Formation Grid (safe stretch -64 for 9:16 & 9:20)
            var gridPanel = CreateImg("FormationGridPanel", root, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(gridPanel.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(-64, 740));
            var frontTag = CreateTMP("FrontTag", gridPanel.transform, "▲  ENEMY SIDE (FRONT ROW)  ▲", 20, UIPalette.DangerSoft, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(frontTag.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(-80, 32));

            var hexBtns = new UnityEngine.UI.Button[10];
            var hexPorts = new UnityEngine.UI.Image[10];
            var hexRims = new UnityEngine.UI.Image[10];
            var hexLabels = new TMPro.TextMeshProUGUI[10];
            int[] rowCounts = { 3, 2, 3, 2 };
            string[] rowElems = { "ico_hex_earth", "ico_hex_water", "ico_hex_wind", "ico_hex_fire", "ico_hex_earth",
                                  "ico_hex_water", "ico_hex_neutral", "ico_hex_wind", "ico_hex_neutral", "ico_hex_fire" };
            int idx = 0;
            for (int r = 0; r < rowCounts.Length; r++)
            {
                int count = rowCounts[r];
                float y = 204f - r * 144f;
                for (int c = 0; c < count; c++)
                {
                    float x = (c - (count - 1) * 0.5f) * 218f;
                    var hGo = new GameObject($"HexSlot_{idx}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                    hGo.transform.SetParent(gridPanel.transform, false);
                    var hRt = (RectTransform)hGo.transform;
                    SetRect(hRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(162, 146));
                    var rimImg = hGo.GetComponent<UnityEngine.UI.Image>();
                    rimImg.sprite = S(rowElems[idx]);
                    rimImg.color = Color.white;
                    rimImg.raycastTarget = true;

                    var port = CreateImg("HeroToken", hGo.transform, S("hero_01"), Color.white, false);
                    SetRect(port.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(86, 86));
                    port.gameObject.SetActive(false);

                    var lblBg = CreateImg("LabelPill", hGo.transform, S("pill_status_dark"), new Color(1f, 1f, 1f, 0.92f), false, true);
                    SetRect(lblBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(138, 28));
                    var lbl = CreateTMP("Label", lblBg.transform, $"H{idx + 1}", 17, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                    lbl.enableAutoSizing = true; lbl.fontSizeMin = 12; lbl.fontSizeMax = 18;
                    Stretch(lbl.rectTransform, 14, 2, 14, 2);

                    hexBtns[idx] = hGo.GetComponent<UnityEngine.UI.Button>();
                    hexPorts[idx] = port;
                    hexRims[idx] = rimImg;
                    hexLabels[idx] = lbl;
                    idx++;
                }
            }

            // Bottom 6 Hero Portrait Strip (safe margin inside -64 stretch frame at both 9:16 & 9:20)
            var stripBg = CreateImg("HeroStrip", root, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(stripBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 290), new Vector2(-64, 200));
            var stripBtns = new UnityEngine.UI.Button[6];
            var stripHis = new UnityEngine.UI.Image[6];
            for (int i = 0; i < 6; i++)
            {
                var h = DemoUIDataCatalog.Heroes[i];
                float x = (i - 2.5f) * 136f;
                var slot = new GameObject($"HeroStrip_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                slot.transform.SetParent(stripBg.transform, false);
                SetRect((RectTransform)slot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 12), new Vector2(118, 118));
                var hitImg = slot.GetComponent<UnityEngine.UI.Image>();
                hitImg.color = new Color(1, 1, 1, 0.004f);
                hitImg.raycastTarget = true;

                var port = CreateImg("Portrait", slot.transform, S(h.portraitKey), Color.white, false);
                Stretch(port.rectTransform, 0, 0, 0, 0);

                // Textured 9-slice cyan/gold selection glow rim
                var hi = CreateImg("Highlight", slot.transform, S("selection_glow_cyan"), UIPalette.GoldLight, false, true);
                Stretch(hi.rectTransform, -9, -9, -9, -9);
                hi.gameObject.SetActive(i == 0);

                var capBg = CreateImg("CapBg", slot.transform, S("pill_status_dark"), Color.white, false, true);
                SetRect(capBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(8, 30));
                var nm = CreateTMP("Name", capBg.transform, h.name, 15, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(nm.rectTransform, 14, 0, 14, 0);

                stripBtns[i] = slot.GetComponent<UnityEngine.UI.Button>();
                stripHis[i] = hi;
            }

            // Confirm CTA
            var confirmBtn = CreateStyledButton("ConfirmButton", root, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "CONFIRM SQUAD", 26, UIPalette.NavyDeep, true);
            SetRect((RectTransform)confirmBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 180), new Vector2(440, 84));

            var ctrl = root.gameObject.AddComponent<SquadScreenController>();
            ctrl.WireRefs(cg, pPort, pName, pStats, presetA, presetB, backBtn, confirmBtn,
                hexBtns, hexPorts, hexRims, hexLabels, stripBtns, stripHis);
            return ctrl;
        }

        private static HeroDetailScreenController BuildUI04_HeroDetail(Transform parent)
        {
            var root = CreateScreenRoot("UI04_HeroDetail", parent, out var cg);
            var bg = CreateImg("BG", root, S("bg_sky_portrait"), Color.white, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);
            var bgTint = CreateImg("BgTint", root, null, new Color(0.06f, 0.12f, 0.25f, 0.56f), false);
            Stretch(bgTint.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "HERO ARCHIVE", out var backBtn);

            // Showcase Card
            var topCard = CreateImg("ShowcasePanel", root, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(topCard.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -148), new Vector2(-64, 490));

            var port = CreateImg("ShowcasePortrait", topCard.transform, S("hero_01"), Color.white, false);
            SetRect(port.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 18), new Vector2(310, 310));
            var elem = CreateImg("ElementGem", port.transform, S("ico_elem_earth"), Color.white, false);
            SetRect(elem.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(12, 12), new Vector2(56, 56));

            var nm = CreateTMP("NameTitle", topCard.transform, "Aurelia  •  Vanguard", 34, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(nm.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(382, -52), new Vector2(-410, 48));
            var stars = CreateTMP("StarsText", topCard.transform, "EARTH  •  3-STAR  VANGUARD", 20, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(stars.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(382, -100), new Vector2(-410, 30));

            // 4 Animated Stat Bars
            var hpF = CreateStatBar(topCard.transform, "HP", "bar_fill_hp", -158, out var hpV);
            var atkF = CreateStatBar(topCard.transform, "ATK", "bar_fill_enemy", -218, out var atkV);
            var spdF = CreateStatBar(topCard.transform, "SPD", "bar_fill_energy", -278, out var spdV);
            var blkF = CreateStatBar(topCard.transform, "BLK", "bar_fill_block", -338, out var blkV);

            var lore = CreateTMP("LoreText", topCard.transform, "Iron-willed paladin guarding the shattered sky bridges.", 20, UIPalette.Muted, TMPro.FontStyles.Italic, TMPro.TextAlignmentOptions.Center);
            SetRect(lore.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(-48, 46));

            // Middle 3 Clickable Skill Buttons (tighter vertical rhythm!)
            var pBtn = CreateSkillCard(root, "SkillPassive", S("ico_skill_passive"), "PASSIVE", -240f, 120f);
            var stBtn = CreateSkillCard(root, "SkillStar", S("ico_skill_star"), "STAR DIAL", 0f, 120f);
            var suBtn = CreateSkillCard(root, "SkillSun", S("ico_skill_sun"), "SUN DIAL", 240f, 120f);

            var skPanel = CreateImg("SkillDetailPanel", root, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(skPanel.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -108), new Vector2(-64, 210));
            var skHead = CreateTMP("SkillHead", skPanel.transform, "PASSIVE  •  Bastion Oath", 26, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(skHead.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(44, -34), new Vector2(-88, 38));
            var skDesc = CreateTMP("SkillDesc", skPanel.transform, "Start battle with +8 Block on Earth tiles.", 24, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            SetRect(skDesc.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(44, -24), new Vector2(-88, -86));

            var pulseBtn = CreateStyledButton("TestPulseButton", root, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "TEST PULSE FX", 24, UIPalette.NavyDeep, true);
            SetRect((RectTransform)pulseBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 420), new Vector2(380, 80));

            // Bottom 6 Hero switcher strip (safe margin inside -64 stretch frame at 9:16 & 9:20)
            var stripBg = CreateImg("HeroSwitcher", root, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(stripBg.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 185), new Vector2(-64, 190));
            var swBtns = new UnityEngine.UI.Button[6];
            var swHis = new UnityEngine.UI.Image[6];
            for (int i = 0; i < 6; i++)
            {
                var h = DemoUIDataCatalog.Heroes[i];
                float x = (i - 2.5f) * 136f;
                var slot = new GameObject($"Switch_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                slot.transform.SetParent(stripBg.transform, false);
                SetRect((RectTransform)slot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(118, 118));
                var hitImg = slot.GetComponent<UnityEngine.UI.Image>();
                hitImg.color = new Color(1, 1, 1, 0.004f);
                hitImg.raycastTarget = true;

                var portImg = CreateImg("Portrait", slot.transform, S(h.portraitKey), Color.white, false);
                Stretch(portImg.rectTransform, 0, 0, 0, 0);

                var hi = CreateImg("Hi", slot.transform, S("selection_glow_cyan"), UIPalette.GoldLight, false, true);
                Stretch(hi.rectTransform, -10, -10, -10, -10);
                hi.gameObject.SetActive(i == 0);

                swBtns[i] = slot.GetComponent<UnityEngine.UI.Button>();
                swHis[i] = hi;
            }

            var ctrl = root.gameObject.AddComponent<HeroDetailScreenController>();
            ctrl.WireRefs(cg, port, elem, nm, stars, hpF, atkF, spdF, blkF, hpV, atkV, spdV, blkV,
                lore, pBtn, stBtn, suBtn, skHead, skDesc, pulseBtn, backBtn, swBtns, swHis);
            return ctrl;
        }

        private static DeckScreenController BuildUI05_Deck(Transform parent, GameObject cardPrefab)
        {
            var root = CreateScreenRoot("UI05_Deck", parent, out var cg);
            var bg = CreateImg("BG", root, S("bg_sky_portrait"), Color.white, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);
            var bgTint = CreateImg("BgTint", root, null, new Color(0.06f, 0.12f, 0.25f, 0.62f), false);
            Stretch(bgTint.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "DECK & DUAL-CARD LIBRARY", out var backBtn);

            // Top Card Inspector (safe margin -64 for 9:16 & 9:20, compact inner corners + generous text padding!)
            var inspPanel = CreateImg("InspectorPanel", root, S("panel_navy_gold_frame"), Color.white, false, true);
            inspPanel.pixelsPerUnitMultiplier = 3.0f;
            SetRect(inspPanel.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -148), new Vector2(-64, 390));

            var inspGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, inspPanel.transform);
            inspGo.name = "InspectorDualCard";
            SetRect((RectTransform)inspGo.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(196, 294));
            var inspCard = inspGo.GetComponent<DualCardView>();

            var inspTitle = CreateTMP("InspectorTitle", inspPanel.transform, "Bastion Step  •  1E  •  1-Star", 25, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            inspTitle.enableAutoSizing = true; inspTitle.fontSizeMin = 17; inspTitle.fontSizeMax = 25;
            SetRect(inspTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(262, -32), new Vector2(-302, 38));

            var uhBox = CreateImg("UhBox", inspPanel.transform, S("panel_navy_gold_frame"), Color.white, false, true);
            uhBox.pixelsPerUnitMultiplier = 5.4f;
            SetRect(uhBox.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(262, -92), new Vector2(-304, 118));
            var uhT = CreateTMP("UhTitle", uhBox.transform, "UNIT HALF  —  Guard Stance", 21, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            uhT.enableAutoSizing = true; uhT.fontSizeMin = 14; uhT.fontSizeMax = 21;
            SetRect(uhT.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(42, -18), new Vector2(-84, 30));
            var uhD = CreateTMP("UhDesc", uhBox.transform, "+10 Block to ally.", 19, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            SetRect(uhD.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(42, -16), new Vector2(-84, -56));

            var thBox = CreateImg("ThBox", inspPanel.transform, S("panel_navy_gold_frame"), Color.white, false, true);
            thBox.pixelsPerUnitMultiplier = 5.4f;
            SetRect(thBox.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(262, 34), new Vector2(-304, 118));
            var thT = CreateTMP("ThTitle", thBox.transform, "TERRAIN HALF  —  Earth Hex", 21, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            thT.enableAutoSizing = true; thT.fontSizeMin = 14; thT.fontSizeMax = 21;
            SetRect(thT.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(42, -18), new Vector2(-84, 30));
            var thD = CreateTMP("ThDesc", thBox.transform, "Set Earth tile (+25% Block).", 19, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            SetRect(thD.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(42, -16), new Vector2(-84, -56));

            // Responsive Safe-Area Filter Row (never clips on 9:20 ~966px OR 9:16 1080px!)
            var filterRowGo = new GameObject("FilterRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            filterRowGo.transform.SetParent(root, false);
            var filterRowRt = (RectTransform)filterRowGo.transform;
            SetRect(filterRowRt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -562), new Vector2(-64, 56));
            var flg = filterRowGo.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            flg.spacing = 6f;
            flg.childAlignment = TextAnchor.MiddleCenter;
            flg.childControlWidth = true;
            flg.childForceExpandWidth = true;
            flg.childControlHeight = true;
            flg.childForceExpandHeight = true;

            string[] fNames = { "ALL", "1S", "2S", "3S", "EARTH", "FIRE", "WTR/WND" };
            var fBtns = new UnityEngine.UI.Button[7];
            for (int i = 0; i < 7; i++)
            {
                var fb = CreateStyledButton($"Filter_{i}", filterRowGo.transform, i == 0 ? (S("btn_gold_cta_normal") ?? S("btn_gold_bevel")) : (S("btn_navy_gold_normal") ?? S("btn_navy_bevel")),
                    fNames[i], 17, i == 0 ? UIPalette.NavyDeep : UIPalette.Ivory, true);
                fb.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 2.6f;
                var fLbl = fb.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                fLbl.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                fLbl.fontSizeMin = 9; fLbl.fontSizeMax = 17;
                Stretch(fLbl.rectTransform, 14, 4, 14, 4);
                fBtns[i] = fb;
            }

            // Ornate backing behind ScrollView (inset Viewport & shrink cellSize cleanly so corners never touch cards!)
            var scrollFrame = CreateImg("CardScrollFrame", root, S("panel_navy_gold_frame"), new Color(0.90f, 0.94f, 1f, 0.92f), false, true);
            scrollFrame.pixelsPerUnitMultiplier = 3.2f;
            var sfRt = scrollFrame.rectTransform;
            sfRt.anchorMin = new Vector2(0, 0); sfRt.anchorMax = new Vector2(1, 1);
            sfRt.offsetMin = new Vector2(32, 168); sfRt.offsetMax = new Vector2(-32, -636);

            // ScrollRect with RectMask2D on transparent Viewport, GridLayoutGroup + ContentSizeFitter on Content ONLY!
            var scrollGo = new GameObject("CardScrollView", typeof(RectTransform), typeof(UnityEngine.UI.ScrollRect));
            scrollGo.transform.SetParent(root, false);
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.anchorMin = new Vector2(0, 0);
            scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.offsetMin = new Vector2(56, 198);
            scrollRt.offsetMax = new Vector2(-56, -664);

            var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.RectMask2D));
            vpGo.transform.SetParent(scrollGo.transform, false);
            Stretch((RectTransform)vpGo.transform, 0, 0, 0, 0);
            vpGo.GetComponent<UnityEngine.UI.Image>().color = new Color(1f, 1f, 1f, 0.004f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            contentGo.transform.SetParent(vpGo.transform, false);
            var contentRt = (RectTransform)contentGo.transform;
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var grid = contentGo.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(246, 369);
            grid.spacing = new Vector2(18, 18);
            grid.padding = new RectOffset(14, 14, 16, 22);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;

            var fitter = contentGo.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<UnityEngine.UI.ScrollRect>();
            sr.viewport = (RectTransform)vpGo.transform;
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = UnityEngine.UI.ScrollRect.MovementType.Elastic;

            var pooled = new List<DualCardView>();
            for (int i = 0; i < 12; i++)
            {
                var cGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, contentGo.transform);
                cGo.name = $"CardItem_{i + 1:00}";
                pooled.Add(cGo.GetComponent<DualCardView>());
            }

            var ctrl = root.gameObject.AddComponent<DeckScreenController>();
            ctrl.WireRefs(cg, inspCard, inspTitle, uhT, uhD, thT, thD, contentRt, backBtn, fBtns, pooled);
            return ctrl;
        }

        private static SkyMapScreenController BuildUI06_SkyMap(Transform parent)
        {
            var root = CreateScreenRoot("UI06_SkyMap", parent, out var cg);
            var bg = CreateImg("SkyBG", root, S("bg_sky_portrait"), Color.white, false);
            Stretch(bg.rectTransform, 0, 0, 0, 0);
            var tint = CreateImg("Tint", root, null, new Color(0.05f, 0.11f, 0.24f, 0.38f), false);
            Stretch(tint.rectTransform, 0, 0, 0, 0);

            BuildSubHeader(root, "ROGUELIKE SKY RUN  •  5 NODES", out var backBtn);

            // Top status bar: 3 Hero HP + 4 Power Slots + Deck Button
            var statusBar = CreateImg("RunStatusBar", root, S("panel_top_bar"), Color.white, false, true);
            SetRect(statusBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(-42, 130));

            var hpFills = new UnityEngine.UI.Image[3];
            string[] hpKeys = { "hero_01", "hero_03", "hero_05" };
            for (int i = 0; i < 3; i++)
            {
                var p = CreateImg($"HpPort_{i}", statusBar.transform, S(hpKeys[i]), Color.white, false);
                SetRect(p.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24 + i * 112, 12), new Vector2(68, 68));
                var bBg = CreateImg($"HpBg_{i}", statusBar.transform, S("bar_track_slim") ?? S("bar_bg"), Color.white, false, true);
                SetRect(bBg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18 + i * 112, -36), new Vector2(82, 18));
                var f = CreateImg($"HpFill_{i}", bBg.transform, S("bar_fill_hp"), Color.white, false);
                f.type = UnityEngine.UI.Image.Type.Filled;
                f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                f.fillAmount = 0.9f;
                Stretch(f.rectTransform, 4, 3, 4, 3);
                hpFills[i] = f;
            }

            var pwrLabels = new TMPro.TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = CreateImg($"PwrSlot_{i}", statusBar.transform, S("panel_navy_gold_frame"), i < 2 ? Color.white : new Color(0.66f, 0.72f, 0.84f, 0.92f), false, true);
                SetRect(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110 + i * 92, 0), new Vector2(84, 66));
                if (i >= 2)
                {
                    var empLock = CreateImg("LockMark", slot.transform, S("ico_lock"), new Color(1f, 1f, 1f, 0.35f), false);
                    empLock.preserveAspect = true;
                    SetRect(empLock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(22, 22));
                }
                var lbl = CreateTMP("Lbl", slot.transform, i < 2 ? "CORE" : "EMPTY", 13, i < 2 ? UIPalette.CyanLight : UIPalette.Muted, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                lbl.enableAutoSizing = true; lbl.fontSizeMin = 9; lbl.fontSizeMax = 13;
                Stretch(lbl.rectTransform, 8, 4, 8, 4);
                pwrLabels[i] = lbl;
            }

            var deckBtn = CreateStyledButton("DeckButton", statusBar.transform, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "DECK 12", 19, UIPalette.NavyDeep, true);
            SetRect((RectTransform)deckBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(214, 74));
            var deckTxt = deckBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            // 5 Ascending Floating Islands (Bottom to Top) + Tiled ART-02 Glowing Path Connectors!
            var nodeDefs = DemoUIDataCatalog.CreateDefaultMapNodes();
            var nBtns = new UnityEngine.UI.Button[5];
            var nRings = new UnityEngine.UI.Image[5];
            var nTitles = new TMPro.TextMeshProUGUI[5];
            var nSubs = new TMPro.TextMeshProUGUI[5];
            var nGlows = new UnityEngine.UI.Image[5];
            var nLocks = new UnityEngine.UI.Image[5];
            Vector2[] nodePos = {
                new Vector2(-220, -610),
                new Vector2(210, -340),
                new Vector2(-180, -60),
                new Vector2(200, 210),
                new Vector2(0, 490)
            };

            for (int i = 0; i < 4; i++)
            {
                Vector2 a = nodePos[i];
                Vector2 b = nodePos[i + 1];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 diff = b - a;
                float len = diff.magnitude;
                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                Sprite pathSp = i == 0 ? S("map_path_solid_green") : S("map_path_dashed_cyan");
                var line = CreateImg($"PathLine_{i}", root, pathSp, Color.white, false, false);
                line.type = UnityEngine.UI.Image.Type.Tiled;
                line.pixelsPerUnitMultiplier = 2.6f;
                SetRect(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), mid, new Vector2(len, 24));
                line.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            }

            for (int i = 0; i < 5; i++)
            {
                var n = nodeDefs[i];
                var nGo = new GameObject($"MapNode_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                nGo.transform.SetParent(root, false);
                SetRect((RectTransform)nGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), nodePos[i], new Vector2(400, 182));
                var bgImg = nGo.GetComponent<UnityEngine.UI.Image>();
                bgImg.sprite = S("panel_navy_gold_frame");
                bgImg.type = UnityEngine.UI.Image.Type.Sliced;
                bgImg.raycastTarget = true;

                var nodeGlow = CreateImg("SelectionGlow", nGo.transform, S("selection_glow_cyan"), UIPalette.Cyan, false, true);
                Stretch(nodeGlow.rectTransform, -10, -10, -10, -10);
                nodeGlow.gameObject.SetActive(n.isCurrent);

                var ico = CreateImg("NodeIcon", nGo.transform, S(n.iconKey), Color.white, false);
                ico.preserveAspect = true;
                SetRect(ico.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(82, 82));

                var nt = CreateTMP("Title", nGo.transform, n.title, 23, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
                SetRect(nt.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(124, 20), new Vector2(-156, 38));
                nt.enableAutoSizing = true; nt.fontSizeMin = 16; nt.fontSizeMax = 23;

                var subPill = CreateImg("SubPill", nGo.transform, S("pill_status_dark"), Color.white, false, true);
                SetRect(subPill.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(122, -24), new Vector2(-156, 36));
                var ns = CreateTMP("Subtitle", subPill.transform, n.subtitle, 17, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                Stretch(ns.rectTransform, 14, 2, 14, 2);

                var lockBadge = CreateImg("LockBadge", nGo.transform, S("ico_lock"), new Color(1f, 0.9f, 0.65f, 0.9f), false);
                lockBadge.preserveAspect = true;
                SetRect(lockBadge.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -16), new Vector2(30, 30));
                lockBadge.gameObject.SetActive(!n.cleared && !n.isCurrent);

                nBtns[i] = nGo.GetComponent<UnityEngine.UI.Button>();
                nRings[i] = bgImg;
                nTitles[i] = nt;
                nSubs[i] = ns;
                nGlows[i] = nodeGlow;
                nLocks[i] = lockBadge;
            }

            var ctrl = root.gameObject.AddComponent<SkyMapScreenController>();
            ctrl.WireRefs(cg, backBtn, deckBtn, deckTxt, nBtns, nRings, nTitles, nSubs, hpFills, pwrLabels, nGlows, nLocks);
            return ctrl;
        }

        private static BattleHudController BuildUI08_Battle(Transform parent, GameObject cardPrefab)
        {
            var root = CreateScreenRoot("UI08_Battle", parent, out var cg);

            // Top Battle Status Bar (panel_top_bar 9-slice, crisp hierarchy)
            var topBar = CreateImg("BattleTopBar", root, S("panel_top_bar"), Color.white, false, true);
            topBar.pixelsPerUnitMultiplier = 1.0f;
            SetRect(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-16, 102));

            var turnPill = CreateTMP("TurnPill", topBar.transform, "TURN 1  •  PLAYER", 23, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(turnPill.rectTransform, new Vector2(0, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0, 0.5f), new Vector2(38, 16), new Vector2(0, 34));
            var towerTxt = CreateTMP("TowerCountdown", topBar.transform, "TOWER: 3", 19, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(towerTxt.rectTransform, new Vector2(0, 0.5f), new Vector2(0.52f, 0.5f), new Vector2(0, 0.5f), new Vector2(38, -18), new Vector2(0, 28));

            var spdBtn = CreateStyledButton("SpeedButton", topBar.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "x1", 19, UIPalette.GoldLight, true);
            SetRect((RectTransform)spdBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-316, 0), new Vector2(88, 56));
            var spdLbl = spdBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var csBtn = CreateStyledButton("CutsceneButton", topBar.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "FX ON", 17, UIPalette.CyanLight, true);
            SetRect((RectTransform)csBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-190, 0), new Vector2(118, 56));
            var csLbl = csBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var perfBtn = CreateIconCircle("PerfButton", topBar.transform, S("ico_perf"));
            SetRect((RectTransform)perfBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-106, 0), new Vector2(64, 64));
            var setBtn = CreateIconCircle("SettingsButton", topBar.transform, S("ico_settings"));
            SetRect((RectTransform)setBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(64, 64));

            // Compact Floating Enemy Intent + ART-05 HP Bars (projected above each Enemy head in LateUpdate!)
            var eRoots = new GameObject[3];
            var eRects = new RectTransform[3];
            var eHighs = new UnityEngine.UI.Image[3];
            var eFills = new UnityEngine.UI.Image[3];
            var eHpTxts = new TMPro.TextMeshProUGUI[3];
            var eIntTxts = new TMPro.TextMeshProUGUI[3];
            var eIntIcons = new UnityEngine.UI.Image[3];
            var eBlkRoots = new GameObject[3];
            var eBlkTxts = new TMPro.TextMeshProUGUI[3];
            var eStatTxts = new TMPro.TextMeshProUGUI[3];
            string[] eNames = { "GOLEM", "KNIGHT", "WISP" };
            for (int i = 0; i < 3; i++)
            {
                var container = new GameObject($"EnemyBadge_{i}", typeof(RectTransform));
                container.transform.SetParent(root, false);
                var cRt = (RectTransform)container.transform;
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 260f, 520f), new Vector2(198, 84));

                var hi = CreateImg("Highlight", container.transform, S("selection_glow_cyan"), new Color(0.32f, 0.94f, 1f, 0.85f), false, true);
                Stretch(hi.rectTransform, -8, -8, -8, -8);
                hi.pixelsPerUnitMultiplier = 2.4f;
                hi.gameObject.SetActive(false);

                // Intent pill on top
                var intentPill = CreateImg("IntentPill", container.transform, S("pill_intent_bg"), Color.white, false, true);
                intentPill.pixelsPerUnitMultiplier = 1.9f;
                SetRect(intentPill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(168, 38));
                var intIco = CreateImg("IntentIcon", intentPill.transform, S("ico_intent_atk"), Color.white, false);
                intIco.preserveAspect = true;
                SetRect(intIco.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(24, 24));
                var intTxt = CreateTMP("IntentTxt", intentPill.transform, "ATK 8", 16, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                intTxt.outlineWidth = 0.24f; intTxt.outlineColor = new Color32(4, 10, 22, 255);
                SetRect(intTxt.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(10, 0), new Vector2(-40, 0));

                // ART-05 HP Frame Backplate -> Dark Inner Backing -> Rich HpFill -> Center High-Contrast Strip -> TMP -> BlockShield
                var hpFrame = CreateImg("HpFrame", container.transform, S("hud_hp_frame_enemy"), Color.white, false, true);
                hpFrame.pixelsPerUnitMultiplier = 2.0f;
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(200, 42));
                var hpInnerBg = CreateImg("HpInnerBg", hpFrame.transform, null, new Color(0.02f, 0.04f, 0.09f, 0.94f), false);
                Stretch(hpInnerBg.rectTransform, 30, 9, 30, 9);
                var hpFill = CreateImg("HpFill", hpFrame.transform, S("hud_hp_fill_enemy"), new Color(0.84f, 0.26f, 0.28f, 1f), false);
                hpFill.type = UnityEngine.UI.Image.Type.Filled;
                hpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpFill.fillAmount = 1f;
                Stretch(hpFill.rectTransform, 32, 11, 32, 11);
                var hpReadStrip = CreateImg("HpReadStrip", hpFrame.transform, S("pill_status_dark"), new Color(0.02f, 0.05f, 0.11f, 0.78f), false, true);
                SetRect(hpReadStrip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 24));
                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "68/68", 19, new Color(1f, 0.99f, 0.96f, 1f), TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.34f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 14; hpTxt.fontSizeMax = 19;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 34, 2, 30, 2);

                // Block Shield Badge
                var blkShield = CreateImg("BlockShield", hpFrame.transform, S("badge_block_shield"), Color.white, false);
                blkShield.preserveAspect = true;
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(2, 0), new Vector2(36, 36));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "0", 15, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                blkTxt.outlineWidth = 0.28f; blkTxt.outlineColor = new Color32(4, 10, 22, 255);
                Stretch(blkTxt.rectTransform, 0, 0, 0, 0);
                blkShield.gameObject.SetActive(false);

                var statTxt = CreateTMP("StatusTxt", container.transform, "", 13, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                statTxt.outlineWidth = 0.24f; statTxt.outlineColor = new Color32(4, 10, 22, 255);
                SetRect(statTxt.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -18), new Vector2(0, 22));

                eRoots[i] = container;
                eRects[i] = cRt;
                eHighs[i] = hi;
                eFills[i] = hpFill;
                eHpTxts[i] = hpTxt;
                eIntTxts[i] = intTxt;
                eIntIcons[i] = intIco;
                eBlkRoots[i] = blkShield.gameObject;
                eBlkTxts[i] = blkTxt;
                eStatTxts[i] = statTxt;
            }

            // Compact Floating Ally ART-05 HP + Block Bars (projected neatly under each Hero hex in LateUpdate!)
            var aRects = new RectTransform[3];
            var aBtns = new UnityEngine.UI.Button[3];
            var aHighs = new UnityEngine.UI.Image[3];
            var aHpFills = new UnityEngine.UI.Image[3];
            var aHpTxts = new TMPro.TextMeshProUGUI[3];
            var aBlkRoots = new GameObject[3];
            var aBlkTxts = new TMPro.TextMeshProUGUI[3];
            var aStatTxts = new TMPro.TextMeshProUGUI[3];
            string[] aNames = { "AURELIA", "IGNIS", "SYLPHA" };
            for (int i = 0; i < 3; i++)
            {
                var container = new GameObject($"AllyBadge_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                container.transform.SetParent(root, false);
                var cRt = (RectTransform)container.transform;
                SetRect(cRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 260f, -450f), new Vector2(198, 44));
                var hit = container.GetComponent<UnityEngine.UI.Image>();
                hit.color = new Color(1, 1, 1, 0.004f);
                hit.raycastTarget = true;

                var hi = CreateImg("Highlight", container.transform, S("selection_glow_cyan"), new Color(0.32f, 0.94f, 1f, 0.85f), false, true);
                Stretch(hi.rectTransform, -8, -6, -8, -6);
                hi.pixelsPerUnitMultiplier = 2.4f;
                hi.gameObject.SetActive(false);

                var hpFrame = CreateImg("HpFrame", container.transform, S("hud_hp_frame_ally"), Color.white, false, true);
                hpFrame.pixelsPerUnitMultiplier = 2.0f;
                SetRect(hpFrame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 42));
                var hpInnerBg = CreateImg("HpInnerBg", hpFrame.transform, null, new Color(0.02f, 0.04f, 0.09f, 0.94f), false);
                Stretch(hpInnerBg.rectTransform, 30, 9, 30, 9);
                var hpF = CreateImg("HpFill", hpFrame.transform, S("hud_hp_fill_ally"), new Color(0.28f, 0.72f, 0.44f, 1f), false);
                hpF.type = UnityEngine.UI.Image.Type.Filled;
                hpF.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                hpF.fillAmount = 1f;
                Stretch(hpF.rectTransform, 32, 11, 32, 11);
                var hpReadStrip = CreateImg("HpReadStrip", hpFrame.transform, S("pill_status_dark"), new Color(0.02f, 0.05f, 0.11f, 0.78f), false, true);
                SetRect(hpReadStrip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 24));
                var hpTxt = CreateTMP("HpTxt", hpFrame.transform, "140/140", 19, new Color(1f, 0.99f, 0.96f, 1f), TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                hpTxt.outlineWidth = 0.34f; hpTxt.outlineColor = new Color32(4, 10, 22, 255);
                hpTxt.enableAutoSizing = true; hpTxt.fontSizeMin = 14; hpTxt.fontSizeMax = 19;
                hpTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                Stretch(hpTxt.rectTransform, 34, 2, 30, 2);

                var blkShield = CreateImg("BlockShield", hpFrame.transform, S("badge_block_shield"), Color.white, false);
                blkShield.preserveAspect = true;
                SetRect(blkShield.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(2, 0), new Vector2(36, 36));
                var blkTxt = CreateTMP("BlockTxt", blkShield.transform, "8", 15, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                blkTxt.outlineWidth = 0.28f; blkTxt.outlineColor = new Color32(4, 10, 22, 255);
                Stretch(blkTxt.rectTransform, 0, 0, 0, 0);

                var st = CreateTMP("AllyStat", container.transform, "", 13, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                st.outlineWidth = 0.24f; st.outlineColor = new Color32(4, 10, 22, 255);
                SetRect(st.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -18), new Vector2(0, 22));

                aRects[i] = cRt;
                aBtns[i] = container.GetComponent<UnityEngine.UI.Button>();
                aHighs[i] = hi;
                aHpFills[i] = hpF;
                aHpTxts[i] = hpTxt;
                aBlkRoots[i] = blkShield.gameObject;
                aBlkTxts[i] = blkTxt;
                aStatTxts[i] = st;
            }

            // Transient Toast Log (hidden by default so Concept 05 sky stays 100% uncluttered!)
            var logPill = CreateImg("LogPill", root, S("pill_status_dark"), new Color(0.08f, 0.14f, 0.26f, 0.90f), false, true);
            SetRect(logPill.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 326), new Vector2(680, 42));
            var logGrp = logPill.gameObject.AddComponent<CanvasGroup>();
            logGrp.alpha = 0f;
            var logTxt = CreateTMP("CombatLog", logPill.transform, "", 18, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            logTxt.enableAutoSizing = true; logTxt.fontSizeMin = 13; logTxt.fontSizeMax = 19;
            Stretch(logTxt.rectTransform, 24, 2, 24, 2);
            logPill.gameObject.SetActive(false);

            // Drag Target Preview Pill (appears cleanly while dragging a card)
            var dragPrev = CreateImg("DragPreviewPill", root, null, new Color(0.08f, 0.22f, 0.34f, 0.94f), false);
            SetRect(dragPrev.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 376), new Vector2(720, 48));
            var dragPrevTxt = CreateTMP("DragPreviewText", dragPrev.transform, "", 19, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            dragPrevTxt.enableAutoSizing = true; dragPrevTxt.fontSizeMin = 13; dragPrevTxt.fontSizeMax = 20;
            Stretch(dragPrevTxt.rectTransform, 20, 2, 20, 2);
            dragPrev.gameObject.SetActive(false);

            // Lightweight Gradient Bottom Zone (Concept 05: NO heavy boxy frame around the hand!)
            var handDock = CreateImg("BottomBattleDock", root, S("ui_bottom_fade"), new Color(0.04f, 0.08f, 0.16f, 0.82f), false, false);
            SetRect(handDock.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(16, 400));

            // Pre-Battle Deploy Bar (floats neatly over bottom fade until READY is pressed)
            var deployBar = CreateImg("DeployBar", handDock.transform, S("pill_status_dark"), new Color(0.08f, 0.14f, 0.28f, 0.92f), true, true);
            SetRect(deployBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(540, 152));
            var depHint = CreateTMP("DeployHint", deployBar.transform, "DEPLOY HERO  •  Tap Ally hex or READY", 19, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            depHint.enableAutoSizing = true; depHint.fontSizeMin = 14; depHint.fontSizeMax = 20;
            SetRect(depHint.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-32, 40));
            var readyBtn = CreateStyledButton("ReadyButton", deployBar.transform, S("btn_gold_cta_normal"), "READY", 24, UIPalette.NavyDeep, true);
            SetRect((RectTransform)readyBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(72, 18), new Vector2(220, 68));
            var resetDepBtn = CreateStyledButton("ResetDeployButton", deployBar.transform, S("btn_navy_gold_normal"), "RESET", 18, UIPalette.Ivory, true);
            SetRect((RectTransform)resetDepBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 22), new Vector2(150, 58));

            // 4 Fanned Interactive Dual-Cards (centered, larger ART-04 art + touch zone, lifted cleanly into free vertical space)
            var handCards = new DualCardView[4];
            for (int i = 0; i < 4; i++)
            {
                var cGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, handDock.transform);
                cGo.name = $"HandCard_{i}";
                SetRect((RectTransform)cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 144f, 36f), new Vector2(164, 250));
                handCards[i] = cGo.GetComponent<DualCardView>();
            }

            // LEFT COLUMN: Enlarged ART-05 Energy Orb + Crisp Frosted Draw Pile Button (icon + count on light slate pill)
            var energyOrb = CreateImg("EnergyOrb", handDock.transform, S("orb_energy_bg") ?? S("ico_energy"), Color.white, false);
            energyOrb.preserveAspect = true;
            SetRect(energyOrb.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 98), new Vector2(118, 118));
            var energyTxt = CreateTMP("EnergyText", energyOrb.transform, "3/3", 32, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            energyTxt.outlineWidth = 0.28f; energyTxt.outlineColor = new Color32(4, 12, 26, 255);
            Stretch(energyTxt.rectTransform, 0, 0, 0, 0);

            var deckPill = CreateImg("DeckCounter", handDock.transform, S("panel_glass_navy"), new Color(0.24f, 0.39f, 0.64f, 0.92f), true, true);
            deckPill.pixelsPerUnitMultiplier = 2.0f;
            SetRect(deckPill.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 18), new Vector2(142, 60));
            var deckBtn = deckPill.gameObject.AddComponent<UnityEngine.UI.Button>();
            deckBtn.targetGraphic = deckPill;
            var deckIco = CreateImg("DeckIcon", deckPill.transform, S("ico_deck"), Color.white, false);
            deckIco.preserveAspect = true;
            SetRect(deckIco.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(36, 36));
            var deckLbl = CreateTMP("DeckLbl", deckPill.transform, "DRAW", 13, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(deckLbl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.75f, 1), new Vector2(0, 0.5f), new Vector2(54, -2), Vector2.zero);
            var deckCnt = CreateTMP("DeckCount", deckPill.transform, "8", 24, new Color(1f, 0.99f, 0.95f, 1f), TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(deckCnt.rectTransform, new Vector2(0.45f, 0), new Vector2(1, 0.72f), new Vector2(1, 0.5f), new Vector2(-14, 2), Vector2.zero);

            // RIGHT COLUMN: Enlarged ART-05 Hex END TURN + Crisp Frosted Discard Pile Button
            var endBtnGo = new GameObject("EndTurnButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            endBtnGo.transform.SetParent(handDock.transform, false);
            var endImg = endBtnGo.GetComponent<UnityEngine.UI.Image>();
            endImg.sprite = S("btn_end_turn_hex_normal") ?? S("btn_hex_primary");
            endImg.preserveAspect = true;
            endImg.raycastTarget = true;
            SetRect((RectTransform)endBtnGo.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-10, 98), new Vector2(120, 120));
            var endBtn = endBtnGo.GetComponent<UnityEngine.UI.Button>();
            if (S("btn_end_turn_hex_pressed") != null)
            {
                endBtn.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
                endBtn.spriteState = new UnityEngine.UI.SpriteState
                {
                    highlightedSprite = endImg.sprite,
                    pressedSprite = S("btn_end_turn_hex_pressed"),
                    disabledSprite = S("btn_end_turn_hex_disabled")
                };
            }
            var endLbl = CreateTMP("Label", endBtnGo.transform, "END\nTURN", 23, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            endLbl.outlineWidth = 0.28f; endLbl.outlineColor = new Color32(4, 12, 28, 255);
            Stretch(endLbl.rectTransform, 14, 14, 14, 14);

            var discPill = CreateImg("DiscardCounter", handDock.transform, S("panel_glass_navy"), new Color(0.24f, 0.39f, 0.64f, 0.92f), true, true);
            discPill.pixelsPerUnitMultiplier = 2.0f;
            SetRect(discPill.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 18), new Vector2(142, 60));
            var discBtn = discPill.gameObject.AddComponent<UnityEngine.UI.Button>();
            discBtn.targetGraphic = discPill;
            var discIco = CreateImg("DiscIcon", discPill.transform, S("card_back") ?? S("ico_deck"), UIPalette.GoldLight, false);
            discIco.preserveAspect = true;
            SetRect(discIco.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(30, 40));
            var discLbl = CreateTMP("DiscLbl", discPill.transform, "DISC", 13, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(discLbl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.75f, 1), new Vector2(0, 0.5f), new Vector2(52, -2), Vector2.zero);
            var discCnt = CreateTMP("DiscCount", discPill.transform, "0", 24, new Color(1f, 0.99f, 0.95f, 1f), TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(discCnt.rectTransform, new Vector2(0.45f, 0), new Vector2(1, 0.72f), new Vector2(1, 0.5f), new Vector2(-14, 2), Vector2.zero);

            // PILE VIEWER MODAL (Draw Pile / Discard Pile browser - clean art + cost + title; tap to inspect full details)
            var pileRoot = new GameObject("PileViewerModal", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pileRoot.transform.SetParent(root, false);
            Stretch((RectTransform)pileRoot.transform, 0, 0, 0, 0);
            var pileScrim = pileRoot.GetComponent<UnityEngine.UI.Image>();
            pileScrim.color = new Color(0.02f, 0.05f, 0.10f, 0.86f);
            pileScrim.raycastTarget = true;

            var pileBox = CreateImg("PileBox", pileRoot.transform, S("panel_glass_navy"), new Color(0.07f, 0.13f, 0.24f, 0.96f), true, true);
            pileBox.pixelsPerUnitMultiplier = 2.0f;
            SetRect(pileBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 1220));
            var pileTitle = CreateTMP("PileTitle", pileBox.transform, "DRAW PILE (8)", 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(pileTitle.rectTransform, new Vector2(0, 1), new Vector2(0.78f, 1), new Vector2(0, 1), new Vector2(36, -24), new Vector2(0, 46));
            var pileCloseGo = new GameObject("CloseButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            pileCloseGo.transform.SetParent(pileBox.transform, false);
            var pileCloseImg = pileCloseGo.GetComponent<UnityEngine.UI.Image>();
            pileCloseImg.sprite = S("btn_circle_glass");
            pileCloseImg.preserveAspect = true;
            pileCloseImg.raycastTarget = true;
            SetRect((RectTransform)pileCloseGo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -18), new Vector2(60, 60));
            var pileCloseLbl = CreateTMP("CloseLbl", pileCloseGo.transform, "X", 28, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(pileCloseLbl.rectTransform, 0, 0, 0, 0);
            var pileClose = pileCloseGo.GetComponent<UnityEngine.UI.Button>();
            pileClose.targetGraphic = pileCloseImg;
            var pileEmpty = CreateTMP("EmptyLabel", pileBox.transform, "No cards in this pile.", 24, UIPalette.Muted, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetRect(pileEmpty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 48));
            pileEmpty.gameObject.SetActive(false);

            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Mask), typeof(UnityEngine.UI.ScrollRect));
            scrollGo.transform.SetParent(pileBox.transform, false);
            Stretch((RectTransform)scrollGo.transform, 24, 24, 24, 88);
            scrollGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, 0.02f);
            scrollGo.GetComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;

            var gridGo = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            gridGo.transform.SetParent(scrollGo.transform, false);
            var gridRt = (RectTransform)gridGo.transform;
            gridRt.anchorMin = new Vector2(0, 1); gridRt.anchorMax = new Vector2(1, 1); gridRt.pivot = new Vector2(0.5f, 1);
            gridRt.anchoredPosition = Vector2.zero; gridRt.sizeDelta = new Vector2(0, 960);
            var glg = gridGo.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            glg.cellSize = new Vector2(226, 332);
            glg.spacing = new Vector2(20, 20);
            glg.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.padding = new RectOffset(14, 14, 12, 20);
            gridGo.GetComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var sr = scrollGo.GetComponent<UnityEngine.UI.ScrollRect>();
            sr.content = gridRt;
            sr.horizontal = false;

            var pilePool = new DualCardView[12];
            for (int i = 0; i < 12; i++)
            {
                var pc = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, gridRt);
                pc.name = $"PileCard_{i}";
                pilePool[i] = pc.GetComponent<DualCardView>();
            }
            pileRoot.SetActive(false);

            // CARD DETAIL POPUP (Built AFTER PileViewerModal so tapping a card in Hand OR PileViewer shows full ART-04 card + legible dark effect boxes on top!)
            var detRoot = new GameObject("CardDetailModal", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            detRoot.transform.SetParent(root, false);
            Stretch((RectTransform)detRoot.transform, 0, 0, 0, 0);
            var detScrim = detRoot.GetComponent<UnityEngine.UI.Image>();
            detScrim.color = new Color(0.02f, 0.05f, 0.10f, 0.84f);
            detScrim.raycastTarget = true;
            var detClose = detRoot.GetComponent<UnityEngine.UI.Button>();

            var detBox = CreateImg("DetailBox", detRoot.transform, S("panel_glass_navy"), new Color(0.06f, 0.11f, 0.22f, 0.96f), false, true);
            detBox.pixelsPerUnitMultiplier = 1.8f;
            SetRect(detBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 1080));

            var detCardGo = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, detBox.transform);
            detCardGo.name = "DetailCard";
            SetRect((RectTransform)detCardGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 224), new Vector2(360, 526));
            var detCardView = detCardGo.GetComponent<DualCardView>();

            var uhBox = CreateImg("UnitEffectBox", detBox.transform, S("panel_glass_navy"), new Color(0.04f, 0.09f, 0.19f, 0.95f), false, true);
            uhBox.pixelsPerUnitMultiplier = 2.0f;
            SetRect(uhBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -134), new Vector2(704, 152));
            var detUhName = CreateTMP("UnitHalfTitle", uhBox.transform, "UNIT HALF  •  Guard", 25, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(detUhName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-48, 36));
            var detUhDesc = CreateTMP("UnitHalfDesc", uhBox.transform, "Grant +10 Block and Reflect.", 23, new Color(0.98f, 0.98f, 0.95f, 1f), TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            detUhDesc.enableAutoSizing = true; detUhDesc.fontSizeMin = 17; detUhDesc.fontSizeMax = 24;
            detUhDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Stretch(detUhDesc.rectTransform, 24, 14, 24, 54);

            var thBox = CreateImg("TerrainEffectBox", detBox.transform, S("panel_glass_navy"), new Color(0.04f, 0.09f, 0.19f, 0.95f), false, true);
            thBox.pixelsPerUnitMultiplier = 2.0f;
            SetRect(thBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -304), new Vector2(704, 152));
            var detThName = CreateTMP("TerrainHalfTitle", thBox.transform, "TERRAIN HALF  •  Seal Hex", 25, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(detThName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-48, 36));
            var detThDesc = CreateTMP("TerrainHalfDesc", thBox.transform, "Lock an empty tile, blocking cast and movement.", 23, new Color(0.98f, 0.98f, 0.95f, 1f), TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.TopLeft);
            detThDesc.enableAutoSizing = true; detThDesc.fontSizeMin = 17; detThDesc.fontSizeMax = 24;
            detThDesc.textWrappingMode = TMPro.TextWrappingModes.Normal;
            Stretch(detThDesc.rectTransform, 24, 14, 24, 54);

            var detHint = CreateTMP("CloseHint", detBox.transform, "Tap anywhere to close", 22, UIPalette.CyanLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(detHint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(460, 40));
            detRoot.SetActive(false);

            var ctrl = root.gameObject.AddComponent<BattleHudController>();
            ctrl.WireRefs(cg, turnPill, towerTxt, logTxt, spdBtn, spdLbl, csBtn, csLbl, perfBtn, setBtn, endBtn,
                deployBar.gameObject, depHint, readyBtn, resetDepBtn,
                energyTxt, energyOrb, deckBtn, deckCnt, discBtn, discCnt,
                handDock.rectTransform, dragPrev.gameObject, dragPrevTxt, dragPrev, handCards,
                eRoots, eRects, eHighs, eFills, eHpTxts, eIntTxts, eIntIcons, eBlkRoots, eBlkTxts, eStatTxts,
                aRects, aBtns, aHighs, aHpFills, aHpTxts, aBlkRoots, aBlkTxts, aStatTxts,
                pileRoot, pileTitle, pileEmpty, pileClose, gridRt, pilePool,
                detRoot, detCardView, detClose, logGrp,
                detUhName, detUhDesc, detThName, detThDesc);
            return ctrl;
        }

        private static GameObject BuildBottomDock(Transform parent, out UnityEngine.UI.Button[] btns, out UnityEngine.UI.Image[] pills)
        {
            var dock = CreateImg("BottomDock", parent, S("panel_bottom_dock"), Color.white, false, true);
            SetRect(dock.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-24, 146));
            string[] labels = { "HOME", "SQUAD", "DECK", "HEROES" };
            string[] icons = { "ico_home", "ico_squad", "ico_deck", "ico_heroes" };
            btns = new UnityEngine.UI.Button[4];
            pills = new UnityEngine.UI.Image[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 240f;
                var go = new GameObject($"Tab_{labels[i]}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                go.transform.SetParent(dock.transform, false);
                SetRect((RectTransform)go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 4), new Vector2(198, 118));
                var hit = go.GetComponent<UnityEngine.UI.Image>();
                hit.color = new Color(1, 1, 1, 0.004f);
                hit.raycastTarget = true;

                var pill = CreateImg("ActivePill", go.transform, S("btn_tab_active"), Color.white, false, false);
                Stretch(pill.rectTransform, 0, 0, 0, 0);
                pill.gameObject.SetActive(i == 0);

                var ico = CreateImg("Icon", go.transform, S(icons[i]), Color.white, false);
                SetRect(ico.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(58, 58));

                var lbl = CreateTMP("Label", go.transform, labels[i], 19, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
                SetRect(lbl.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(0, 28));

                btns[i] = go.GetComponent<UnityEngine.UI.Button>();
                pills[i] = pill;
            }
            return dock.gameObject;
        }

        private static NodeModalController BuildUI07_NodeModal(Transform parent, GameObject cardPrefab)
        {
            var root = CreateScreenRoot("UI07_NodeModal", parent, out var cg);
            var scrim = CreateImg("Scrim", root, S("panel_modal_scrim"), Color.white, true);
            Stretch(scrim.rectTransform, 0, 0, 0, 0);

            var box = CreateImg("ModalBox", root, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940, 740));

            var title = CreateTMP("Title", box.transform, "CHOOSE 1 REWARD CARD", 34, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(-60, 48));
            var sub = CreateTMP("Subtitle", box.transform, "Add a Dual-Purpose Card to your Sky Run deck", 22, UIPalette.CyanLight, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetRect(sub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -88), new Vector2(-60, 36));

            // Reward mode (3 cards)
            var rGo = new GameObject("RewardContainer", typeof(RectTransform));
            rGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)rGo.transform, 24, 128, 24, 130);
            var rCards = new DualCardView[3];
            for (int i = 0; i < 3; i++)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, rGo.transform);
                c.name = $"RewardCard_{i}";
                SetRect((RectTransform)c.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 265f, 0), new Vector2(240, 360));
                rCards[i] = c.GetComponent<DualCardView>();
            }

            // Camp mode
            var cGo = new GameObject("CampContainer", typeof(RectTransform));
            cGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)cGo.transform, 40, 150, 40, 160);
            var healBtn = CreateStyledButton("CampHealBtn", cGo.transform, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "REST  (+30% HP)", 26, UIPalette.NavyDeep, true);
            SetRect((RectTransform)healBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(560, 108));
            var remBtn = CreateStyledButton("CampRemoveBtn", cGo.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "TRIM DECK  (-1 CARD)", 26, UIPalette.CyanLight, true);
            SetRect((RectTransform)remBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(560, 108));
            cGo.SetActive(false);

            // Intro mode
            var iGo = new GameObject("IntroContainer", typeof(RectTransform));
            iGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)iGo.transform, 40, 150, 40, 160);
            var iDesc = CreateTMP("IntroDesc", iGo.transform, "Ghost Squad Match Locked!\n20-Hex Arena  •  Stand-on-Tile Resonance  •  3 Energy / Turn", 26, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            SetRect(iDesc.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 56), new Vector2(-40, 140));
            var iStart = CreateStyledButton("IntroStartBtn", iGo.transform, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "ENTER ARENA", 28, UIPalette.NavyDeep, true);
            SetRect((RectTransform)iStart.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -82), new Vector2(420, 92));
            iGo.SetActive(false);

            var closeBtn = CreateStyledButton("CloseButton", box.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "CLOSE", 22, UIPalette.Ivory, true);
            SetRect((RectTransform)closeBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(260, 68));

            var ctrl = root.gameObject.AddComponent<NodeModalController>();
            ctrl.WireRefs(cg, box.rectTransform, title, sub, rGo, rCards, cGo, healBtn, remBtn, iGo, iStart, closeBtn);
            return ctrl;
        }

        private static ResultModalController BuildUI09_ResultModal(Transform parent)
        {
            var root = CreateScreenRoot("UI09_ResultModal", parent, out var cg);
            var scrim = CreateImg("Scrim", root, S("panel_modal_scrim"), Color.white, true);
            Stretch(scrim.rectTransform, 0, 0, 0, 0);

            // Lightweight ART-10 v02 style modal (panel_glass_navy, compact crest clearly separated above title, large CTA, lighter secondary actions)
            var box = CreateImg("ResultBox", root, S("panel_glass_navy"), new Color(0.05f, 0.10f, 0.21f, 0.95f), false, true);
            box.pixelsPerUnitMultiplier = 1.6f;
            SetRect(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -18), new Vector2(800, 740));

            var vCrest = CreateImg("VictoryCrest", box.transform, S("crest_victory"), Color.white, false);
            vCrest.preserveAspect = true;
            SetRect(vCrest.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(260, 162));

            var banner = CreateTMP("BannerText", box.transform, "VICTORY", 72, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            banner.outlineWidth = 0.26f; banner.outlineColor = new Color32(6, 12, 26, 255);
            banner.enableAutoSizing = true; banner.fontSizeMin = 50; banner.fontSizeMax = 72;
            SetRect(banner.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -88), new Vector2(-56, 92));

            var stats = CreateTMP("StatsText", box.transform, "Turns: 9  •  Cards: 27\nDamage: 225  •  Heal: 3\nAurelia 140/140  •  Ignis 98/98  •  Sylpha 104/104", 27, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Center);
            stats.enableAutoSizing = true; stats.fontSizeMin = 20; stats.fontSizeMax = 28;
            stats.lineSpacing = 12f;
            SetRect(stats.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 42), new Vector2(-64, 196));

            var contBtn = CreateStyledButton("ContinueButton", box.transform, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "CONTINUE MAP", 32, UIPalette.NavyDeep, true);
            SetRect((RectTransform)contBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(480, 94));

            var remBtn = CreateStyledButton("RematchButton", box.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "REMATCH", 22, new Color(0.80f, 0.90f, 1f, 0.92f), true);
            SetRect((RectTransform)remBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-138, 86), new Vector2(246, 70));

            var lobBtn = CreateStyledButton("LobbyButton", box.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "LOBBY", 22, new Color(0.80f, 0.86f, 0.95f, 0.90f), true);
            SetRect((RectTransform)lobBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(138, 86), new Vector2(246, 70));

            var ctrl = root.gameObject.AddComponent<ResultModalController>();
            ctrl.WireRefs(cg, box.rectTransform, banner, stats, contBtn, remBtn, lobBtn);
            return ctrl;
        }

        private static OverlayController BuildUI10_Overlays(Transform parent)
        {
            var host = new GameObject("UI10_Overlays", typeof(RectTransform), typeof(OverlayController));
            host.transform.SetParent(parent, false);
            Stretch((RectTransform)host.transform, 0, 0, 0, 0);

            // Live Perf HUD — textured pill strip positioned cleanly below Enemy Intent row
            var perfRoot = CreateImg("PerfHudPill", host.transform, S("pill_status_dark"), Color.white, false, true);
            SetRect(perfRoot.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -242), new Vector2(-64, 50));
            var fpsTxt = CreateTMP("FpsText", perfRoot.transform, "60 FPS  (16.6 ms)", 19, UIPalette.HpGreen, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(fpsTxt.rectTransform, new Vector2(0, 0), new Vector2(0.32f, 1), new Vector2(0, 0.5f), new Vector2(68, 0), new Vector2(0, 0));
            var metTxt = CreateTMP("MetricsText", perfRoot.transform, "Main: 0.0ms | DC: 0 SP: 0 | GC: 0.0 KB/f | Tweens: 0", 17, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Right);
            SetRect(metTxt.rectTransform, new Vector2(0.28f, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-68, 0), new Vector2(0, 0));
            var tel = perfRoot.gameObject.AddComponent<PerfHudTelemetry>();
            tel.BindLabels(fpsTxt, metTxt);
            perfRoot.gameObject.SetActive(false);

            // Settings Modal (textured scrim, ornate navy-gold frame, sleek tracks & SpriteSwap buttons!)
            var sRoot = CreateScreenRoot("SettingsModal", host.transform, out var sCg);
            var sScrim = CreateImg("Scrim", sRoot, S("panel_modal_scrim"), Color.white, true);
            Stretch(sScrim.rectTransform, 0, 0, 0, 0);
            var sBox = CreateImg("SettingsBox", sRoot, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(sBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840, 820));
            var sGear = CreateImg("GearCrest", sBox.transform, S("ico_settings"), Color.white, false);
            sGear.preserveAspect = true;
            SetRect(sGear.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(104, 104));
            var sTitle = CreateTMP("Title", sBox.transform, "SETTINGS & PAUSE", 34, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(sTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(-40, 48));

            var bgm = CreateSliderRow(sBox.transform, "BGM VOLUME", -156f);
            var sfx = CreateSliderRow(sBox.transform, "SFX VOLUME", -246f);
            var fpsTgl = CreateToggleRow(sBox.transform, "60 FPS TARGET", -340f, true);
            var csTgl = CreateToggleRow(sBox.transform, "CUTSCENE FX", -418f, true);

            var qBtn = CreateStyledButton("QualityBtn", sBox.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "QUALITY: MEDIUM", 22, UIPalette.CyanLight, true);
            SetRect((RectTransform)qBtn.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -496), new Vector2(460, 68));
            var qLbl = qBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            var tutBtn = CreateStyledButton("TutorialBtn", sBox.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "QUICK TUTORIAL", 22, UIPalette.GoldLight, true);
            SetRect((RectTransform)tutBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 128), new Vector2(270, 68));
            var lobBtn = CreateStyledButton("LobbyBtn", sBox.transform, S("btn_navy_gold_normal") ?? S("btn_navy_bevel"), "MAIN LOBBY", 22, UIPalette.Ivory, true);
            SetRect((RectTransform)lobBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(150, 128), new Vector2(270, 68));
            var sClose = CreateStyledButton("CloseBtn", sBox.transform, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "RESUME", 26, UIPalette.NavyDeep, true);
            SetRect((RectTransform)sClose.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(360, 74));
            sRoot.gameObject.SetActive(false);

            // Quick Tutorial Modal
            var tRoot = CreateScreenRoot("TutorialModal", host.transform, out var tCg);
            var tScrim = CreateImg("Scrim", tRoot, S("panel_modal_scrim"), Color.white, true);
            Stretch(tScrim.rectTransform, 0, 0, 0, 0);
            var tBox = CreateImg("TutorialBox", tRoot, S("panel_navy_gold_frame"), Color.white, false, true);
            SetRect(tBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 560));
            var tTitle = CreateTMP("Title", tBox.transform, "2-TURN QUICK GUIDE", 34, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(tTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(-40, 48));
            var tBody = CreateTMP("Body", tBox.transform,
                "1. Check Enemy INTENT badges before spending Energy.\n\n" +
                "2. Tap Dual-Cards (3 Energy/turn): Unit Half acts instantly;\n   Terrain Half paints matching hexes for Resonance!\n\n" +
                "3. Tap END TURN to resolve enemies & ENV_TOWER countdown.",
                24, UIPalette.Ivory, TMPro.FontStyles.Normal, TMPro.TextAlignmentOptions.Left);
            Stretch(tBody.rectTransform, 54, 130, 54, 110);
            var tClose = CreateStyledButton("TutCloseBtn", tBox.transform, S("btn_gold_cta_normal") ?? S("btn_gold_bevel"), "GOT IT", 26, UIPalette.NavyDeep, true);
            SetRect((RectTransform)tClose.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(300, 74));
            tRoot.gameObject.SetActive(false);

            var ctrl = host.GetComponent<OverlayController>();
            ctrl.WireRefs(sCg, sBox.rectTransform, bgm, sfx, fpsTgl, csTgl, qBtn, qLbl, sClose, tutBtn, lobBtn,
                perfRoot.gameObject, tel, tCg, tBox.rectTransform, tClose);
            return ctrl;
        }

        // ------------------------------------------------------------------
        // HELPERS
        // ------------------------------------------------------------------
        private static GameObject CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UIPalette.RefWidth, UIPalette.RefHeight);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static Transform CreateSafeArea(Transform canvas)
        {
            var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            go.transform.SetParent(canvas, false);
            Stretch((RectTransform)go.transform, 0, 0, 0, 0);
            return go.transform;
        }

        private static RectTransform CreateScreenRoot(string name, Transform parent, out CanvasGroup cg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Stretch(rt, 0, 0, 0, 0);
            cg = go.GetComponent<CanvasGroup>();
            return rt;
        }

        private static void BuildSubHeader(Transform root, string titleText, out UnityEngine.UI.Button backBtn)
        {
            var bar = CreateImg("HeaderBar", root, S("panel_top_bar"), Color.white, false, true);
            SetRect(bar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-36, 112));
            backBtn = CreateIconCircle("BackButton", bar.transform, S("ico_back"));
            SetRect((RectTransform)backBtn.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(72, 72));
            var t = CreateTMP("HeaderTitle", bar.transform, titleText, 30, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            Stretch(t.rectTransform, 108, 0, 108, 0);
        }

        private static UnityEngine.UI.Image CreateStatBar(Transform parent, string label, string fillKey, float yOffset, out TMPro.TextMeshProUGUI valText)
        {
            var lbl = CreateTMP($"{label}Lbl", parent, label, 20, UIPalette.Muted, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(382, yOffset), new Vector2(70, 32));
            var bg = CreateImg($"{label}Bg", parent, S("bar_track_slim") ?? S("bar_bg"), Color.white, false, true);
            SetRect(bg.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(452, yOffset), new Vector2(-564, 30));
            var fill = CreateImg($"{label}Fill", bg.transform, S(fillKey), Color.white, false);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillAmount = 0.7f;
            Stretch(fill.rectTransform, 6, 5, 6, 5);
            valText = CreateTMP($"{label}Val", parent, "100", 20, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Right);
            SetRect(valText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-34, yOffset), new Vector2(68, 32));
            return fill;
        }

        private static UnityEngine.UI.Button CreateSkillCard(Transform parent, string name, Sprite icon, string label, float x, float y)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);
            SetRect((RectTransform)go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(198, 178));
            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = S("panel_navy_gold_frame");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.raycastTarget = true;
            var ic = CreateImg("Icon", go.transform, icon, Color.white, false);
            SetRect(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(92, 92));
            var tx = CreateTMP("Label", go.transform, label, 20, UIPalette.GoldLight, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            SetRect(tx.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(-12, 30));
            return go.GetComponent<UnityEngine.UI.Button>();
        }

        private static UnityEngine.UI.Slider CreateSliderRow(Transform parent, string label, float yOffset)
        {
            var lbl = CreateTMP($"{label}_Lbl", parent, label, 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(56, yOffset), new Vector2(0, 38));
            var sGo = new GameObject($"{label}_Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            sGo.transform.SetParent(parent, false);
            SetRect((RectTransform)sGo.transform, new Vector2(0.45f, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-28, yOffset), new Vector2(-56, 36));
            var bg = CreateImg("Background", sGo.transform, S("bar_track_slim") ?? S("bar_bg"), Color.white, false, true);
            Stretch(bg.rectTransform, 0, 4, 0, 4);
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sGo.transform, false);
            Stretch((RectTransform)fillArea.transform, 8, 8, 8, 8);
            var fill = CreateImg("Fill", fillArea.transform, S("bar_fill_title_gradient") ?? S("bar_fill_block"), Color.white, false, false);
            Stretch(fill.rectTransform, 0, 0, 0, 0);
            var hArea = new GameObject("HandleArea", typeof(RectTransform));
            hArea.transform.SetParent(sGo.transform, false);
            Stretch((RectTransform)hArea.transform, 18, 0, 18, 0);
            var handle = CreateImg("Handle", hArea.transform, S("slider_knob") ?? S("btn_circle_glass"), Color.white, true);
            handle.preserveAspect = true;
            handle.rectTransform.anchorMin = new Vector2(0, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0, 0.5f);
            handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(52, 52);
            var sl = sGo.GetComponent<UnityEngine.UI.Slider>();
            sl.fillRect = fill.rectTransform;
            sl.handleRect = handle.rectTransform;
            sl.targetGraphic = handle;
            sl.value = 0.75f;
            return sl;
        }

        private static UnityEngine.UI.Toggle CreateToggleRow(Transform parent, string label, float yOffset, bool defaultOn)
        {
            var lbl = CreateTMP($"{label}_Lbl", parent, label, 24, UIPalette.Ivory, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0, 1), new Vector2(0.7f, 1), new Vector2(0, 0.5f), new Vector2(56, yOffset), new Vector2(0, 38));
            var tGo = new GameObject($"{label}_Toggle", typeof(RectTransform), typeof(UnityEngine.UI.Toggle));
            tGo.transform.SetParent(parent, false);
            SetRect((RectTransform)tGo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-56, yOffset), new Vector2(64, 64));
            var bg = CreateImg("Background", tGo.transform, S("btn_circle_glass"), Color.white, true);
            Stretch(bg.rectTransform, 0, 0, 0, 0);
            var chk = CreateImg("Checkmark", bg.transform, S("ico_check"), Color.white, false);
            Stretch(chk.rectTransform, 8, 8, 8, 8);
            var tg = tGo.GetComponent<UnityEngine.UI.Toggle>();
            tg.targetGraphic = bg;
            tg.graphic = chk;
            tg.isOn = defaultOn;
            return tg;
        }

        private static UnityEngine.UI.Button CreateIconCircle(string name, Transform parent, Sprite icon)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = S("btn_circle_glass");
            bg.preserveAspect = true;
            bg.raycastTarget = true;
            var ic = CreateImg("Icon", go.transform, icon, Color.white, false);
            ic.preserveAspect = true;
            Stretch(ic.rectTransform, 14, 14, 14, 14);
            return go.GetComponent<UnityEngine.UI.Button>();
        }

        private static UnityEngine.UI.Button CreateHexButton(string name, Transform parent, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = S("btn_hex_primary");
            bg.preserveAspect = true;
            bg.raycastTarget = true;
            var tx = CreateTMP("Label", go.transform, label, 30, Color.white, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            tx.outlineWidth = 0.22f;
            tx.outlineColor = new Color32(8, 20, 42, 255);
            Stretch(tx.rectTransform, 16, 16, 16, 16);
            return go.GetComponent<UnityEngine.UI.Button>();
        }

        private static UnityEngine.UI.Button CreateStyledButton(string name, Transform parent, Sprite sprite, string label, float fontSize, Color textColor, bool sliced)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = sprite;
            bg.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            if (sliced) bg.pixelsPerUnitMultiplier = 1.65f;
            bg.raycastTarget = true;

            var btn = go.GetComponent<UnityEngine.UI.Button>();
            if (sprite != null && sprite.name.EndsWith("_normal"))
            {
                string pressedKey = sprite.name.Substring(0, sprite.name.Length - "_normal".Length) + "_pressed";
                Sprite pressedSp = S(pressedKey);
                if (pressedSp != null)
                {
                    btn.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
                    btn.spriteState = new UnityEngine.UI.SpriteState
                    {
                        highlightedSprite = sprite,
                        pressedSprite = pressedSp,
                        selectedSprite = sprite
                    };
                }
            }

            // Ensure dark navy on cyan/gold bevel buttons reads razor-sharp & clears side diamonds
            Color finalColor = textColor == UIPalette.NavyDeep ? new Color(0.01f, 0.03f, 0.09f, 1f) : textColor;
            var tx = CreateTMP("Label", go.transform, label, fontSize, finalColor, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center);
            tx.color = finalColor;
            tx.enableAutoSizing = true; tx.fontSizeMin = 11; tx.fontSizeMax = fontSize;
            Stretch(tx.rectTransform, 40, 6, 40, 6);
            return btn;
        }

        private static void FitAllSlicedImages(Transform root, Vector2 rootSize)
        {
            if (root == null) return;
            FitSlicedRecursive(root, rootSize);
        }

        private static void FitSlicedRecursive(Transform t, Vector2 parentSize)
        {
            var rt = t as RectTransform;
            Vector2 mySize = parentSize;
            if (rt != null)
            {
                mySize = new Vector2(
                    Mathf.Max(16f, (rt.anchorMax.x - rt.anchorMin.x) * parentSize.x + rt.sizeDelta.x),
                    Mathf.Max(16f, (rt.anchorMax.y - rt.anchorMin.y) * parentSize.y + rt.sizeDelta.y));
                if (t.parent != null && t.parent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>() != null)
                    mySize.x = Mathf.Max(110f, parentSize.x / Mathf.Max(1, t.parent.childCount));
                var img = t.GetComponent<UnityEngine.UI.Image>();
                if (img != null && img.type == UnityEngine.UI.Image.Type.Sliced && img.sprite != null)
                {
                    Vector4 b = img.sprite.border;
                    float hBorders = b.x + b.z;
                    float vBorders = b.y + b.w;
                    float minPpuH = hBorders > 1f ? hBorders / (mySize.x * 0.70f) : 1f;
                    float minPpuV = vBorders > 1f ? vBorders / (mySize.y * 0.70f) : 1f;
                    float frameMin = img.sprite.name == "panel_navy_gold_frame" ? 2.8f : 1.0f;
                    img.pixelsPerUnitMultiplier = Mathf.Max(frameMin, img.pixelsPerUnitMultiplier, minPpuH, minPpuV);
                    if (t.GetComponent<UnityEngine.UI.Button>() != null)
                    {
                        var lbl = t.Find("Label")?.GetComponent<TMPro.TextMeshProUGUI>();
                        if (lbl != null)
                        {
                            float hPad = Mathf.Clamp(mySize.x * 0.135f, 12f, 38f);
                            lbl.rectTransform.offsetMin = new Vector2(hPad, 6f);
                            lbl.rectTransform.offsetMax = new Vector2(-hPad, -6f);
                        }
                    }
                }
            }
            for (int i = 0; i < t.childCount; i++)
                FitSlicedRecursive(t.GetChild(i), mySize);
        }

        private static void SetAnchorBand(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static UnityEngine.UI.Image CreateImg(string name, Transform parent, Sprite sprite, Color color, bool raycast, bool sliced = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced && sprite != null) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        private static TMPro.TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, Color color, TMPro.FontStyles style, TMPro.TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TMPro.TextMeshProUGUI>();
            if (_defaultFont != null) tmp.font = _defaultFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }
    }
}
#endif
