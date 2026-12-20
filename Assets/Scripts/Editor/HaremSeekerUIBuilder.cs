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
    /// Idempotent Raw Clean UI builder creating Assets/Prefabs/UI/DualCardView.prefab and Assets/Scenes/HaremSeeker_Main.unity.
    /// Partial screen builders live under Assets/Scripts/Editor/UIBuilders/.
    /// </summary>
    public static partial class HaremSeekerUIBuilder
    {
        private const string PrefabDir = "Assets/Prefabs/UI";
        private const string CardPrefabPath = "Assets/Prefabs/UI/DualCardView.prefab";
        private const string ScenePath = "Assets/Scenes/HaremSeeker_Main.unity";

        private static TMPro.TMP_FontAsset _defaultFont;

        [MenuItem("HaremSeeker/Build All UI & Scene")]
        public static void BuildAll()
        {
            EnsureTmpEssentials();
            _defaultFont = LoadTmpFont();

            if (!Directory.Exists(PrefabDir)) Directory.CreateDirectory(PrefabDir);
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");

            GameObject cardPrefab = BuildDualCardPrefab();
            BuildMainScene(cardPrefab);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HaremSeekerUIBuilder] Raw Clean UI BuildAll complete! Scene saved to {ScenePath}.");
        }

        private static void EnsureTmpEssentials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }
        }

        private static TMPro.TMP_FontAsset LoadTmpFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) font = TMPro.TMP_Settings.defaultFontAsset;
            return font;
        }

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
            cam.backgroundColor = new Color(0.14f, 0.21f, 0.34f);
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 120f;
            cam.fieldOfView = 42f;
            camGo.transform.position = new Vector3(0f, 3.6f, -8.8f);
            camGo.transform.LookAt(new Vector3(0f, 1.3f, 0.6f));

            // EventSystem (Input System ONLY)
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // 3D Backdrop Rig
            var rigGo = new GameObject("3D_BackdropRoot", typeof(GrayboxBackdropRig));
            var rig = rigGo.GetComponent<GrayboxBackdropRig>();
            rig.SetCamera(cam);
            rig.SetBattleSkyBackdrop(null);
            rig.RebuildInEditor();

            // Main Canvas (1080x1920, Match 0.5)
            var mainCanvasGo = CreateCanvas("UIRoot_MainCanvas", 0);
            var mainSafe = CreateSafeArea(mainCanvasGo.transform);

            // Overlay Canvas (SortOrder 100)
            var ovCanvasGo = CreateCanvas("UIRoot_OverlayCanvas", 100);
            var ovSafe = CreateSafeArea(ovCanvasGo.transform);

            // Master Controller + empty UIAtlasRefs stub (zero legacy Art/UI sprites)
            var ctrlGo = new GameObject("UIController", typeof(UIAtlasRefs), typeof(UINavigationController));
            var atlas = ctrlGo.GetComponent<UIAtlasRefs>();
            atlas.SetEntries(new List<NamedSprite>());

            // Build all screens (Raw Clean UI)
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

            // Default initial visibility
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

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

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
    }
}
#endif
