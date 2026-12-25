using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HaremSeeker.Editor
{
    /// <summary>
    /// Safely replaces 100%-verified wasteful single-loop decorative Spine objects
    /// with standalone extracted Sprites + SimpleSpriteMotion, preserving GameObject
    /// identities and skipping any target that has a direct C# SkeletonAnimation/SkeletonGraphic
    /// reference or missing sprite region.
    /// </summary>
    public static class SimpleSpineReplacementTool
    {
        private const string ReportRelativePath = "Logs/QA/VERIFY-PULL/spine_replace_report.txt";
        private const string OutputSpriteFolder = "Assets/Images/Common/ReplacedSpines";

        private const string BaseScenePath = "Assets/Scenes/BaseScene/BaseScene.unity";
        private const string BuildingTooltipPrefabPath = "Assets/Prefabs/BaseBuildingSystem/BuildingTooltip.prefab";
        private const string NotifierPrefabPath = "Assets/Prefabs/BaseBuildingSystem/Notifier.prefab";
        private const string HeroDeskPrefabPath = "Assets/Prefabs/BattleDesk/HeroDesk.prefab";
        private const string HeroSlotItemPrefabPath = "Assets/Prefabs/BattleDesk/HeroSlotItem.prefab";

        private const string NoteQuestSdaPath = "Assets/Effect VFX/NoteQuest/NoteQuest_SkeletonData.asset";
        private const string NoteQuestPngPath = "Assets/Effect VFX/NoteQuest/NoteQuest.png";
        private const string NoteQuestOutPath = OutputSpriteFolder + "/NoteQuest_Icon.png";

        private const string BanhRangSdaPath = "Assets/Spines/Building/Common/Gear/BanhRang_SkeletonData.asset";
        private const string BanhRangPngPath = "Assets/Spines/Building/Common/Gear/BanhRang.png";
        private const string BanhRangGear1OutPath = OutputSpriteFolder + "/BanhRang_Gear1.png";
        private const string BanhRangGear2OutPath = OutputSpriteFolder + "/BanhRang_Gear2.png";

        private const string LevelUpArrowSdaPath = "Assets/Spines/Building/Common/LevelUpArrow/Nang cap_SkeletonData.asset";
        private const string LevelUpArrowPngPath = "Assets/Spines/Building/Common/LevelUpArrow/Nang cap.png";
        private const string LevelUpArrowOutPath = OutputSpriteFolder + "/LevelUpArrow.png";

        private static readonly string[] DocumentedSkippedItems =
        {
            "BaseScene.unity | DanLang-* (36x SkeletonAnimation) | SKIPPED: NPCWalkController.cs calls GetComponent<SkeletonAnimation>() and tweens anim.Skeleton.A.",
            "BaseScene.unity | selected_tiles/{Back,Base,Front} (3x SkeletonAnimation) | SKIPPED: SelectedSlotHighLight.cs holds typed SkeletonAnimation references.",
            "BaseScene.unity | Spine GameObject (Block) (3x SkeletonAnimation) | SKIPPED: GameFeature.cs plays 'idle' and 'break' animations.",
            "BaseScene.unity | SkeleBuildingLeaderBoard (1x unassigned SkeletonAnimation, SD=NONE) | SKIPPED: Referenced by MainScreenControllers.cs.",
            "BuildingTooltip.prefab | Spine GameObject (Chuong) | SKIPPED: BuildingTooltip.cs:43 calls TryGetComponent<SkeletonAnimation> to set sortingOrder.",
            "CardDeskModal(M2).prefab | Spine GameObject (MuiTen) (2x) | SKIPPED: CardDesk.cs and CardDeskNavigationIndicator.cs hold typed SkeletonAnimation fields.",
            "UnitCircle.prefab | EffectChooseHero | SKIPPED: Game02Drag.cs:269 calls circleLight.GetComponent<SkeletonAnimation>().unscaledTime = true.",
            "BuildingConfig.json | CivicCenter/Trees/* (4x dynamic Addressable Spine) | SKIPPED: Loaded dynamically via BuildingSlotController -> SpineAnimator; requires JSON/C# refactor + artist static tree export.",
            "Tab Version 2.prefab / Frame Popup MarketPlace.prefab / Frame Popup - Library.prefab / ModalCurrentMissonTutorial.prefab | NoteQuest | SKIPPED: Contains script references requiring manual verification before replacement.",
            "Assets/Spines/Terrain/EffectSang & EffectSang3x3 & CaiDe & CaiDe3x3 | SKIPPED: Loaded/referenced via GameResources.cs / BattleCell.cs SpineAnimator pipeline.",
            "Assets/Spines/Building/XayNha/Light_SkeletonData.asset (4.30 MB) | SKIPPED: Used by construction VFX prefabs (XayNha-MoDat, ModalMissonReward); needs artist static light glow export.",
            "Assets/Spines/Effect/Effect Character-Card/Effect Explode/vien & Effect Particle Card/particular & Spark | SKIPPED: Referenced by GameResources.cs / BattleSpirit.prefab / BattleUnit.prefab."
        };

        [MenuItem("Tools/HaremSeeker/Replace Wasteful Spines")]
        public static void RunFromMenu()
        {
            ReplaceWastefulSpinesBatch();
        }

        public static void ReplaceWastefulSpinesBatch()
        {
            var report = new StringBuilder();
            report.AppendLine("=== HaremSeeker SimpleSpineReplacementTool Report ===");
            report.AppendLine($"TimestampUTC: {DateTime.UtcNow:O}");
            report.AppendLine($"UnityVersion: {Application.unityVersion}");
            report.AppendLine();

            int replacedCount = 0;
            int alreadyReplacedCount = 0;
            int skippedCount = 0;
            int errorCount = 0;

            try
            {
                EnsureFolderExists(OutputSpriteFolder);

                // Extract standalone sprites from PMA Spine atlas sheets (never modifying source PNG pixels or .meta)
                var noteQuestSprite = ExtractAndImportSprite(
                    NoteQuestPngPath, NoteQuestOutPath,
                    x: 124, yFromTop: 2, width: 120, height: 120,
                    unpremultiplyAlpha: true, pixelsPerUnit: 100f, maxTextureSize: 256, report);

                var gear1Sprite = ExtractAndImportSprite(
                    BanhRangPngPath, BanhRangGear1OutPath,
                    x: 2, yFromTop: 44, width: 60, height: 60,
                    unpremultiplyAlpha: true, pixelsPerUnit: 100f, maxTextureSize: 128, report);

                var gear2Sprite = ExtractAndImportSprite(
                    BanhRangPngPath, BanhRangGear2OutPath,
                    x: 2, yFromTop: 2, width: 40, height: 40,
                    unpremultiplyAlpha: true, pixelsPerUnit: 100f, maxTextureSize: 128, report);

                var levelUpArrowSprite = ExtractAndImportSprite(
                    LevelUpArrowPngPath, LevelUpArrowOutPath,
                    x: 2, yFromTop: 2, width: 101, height: 178,
                    unpremultiplyAlpha: true, pixelsPerUnit: 30f, maxTextureSize: 256, report);

                report.AppendLine();
                report.AppendLine("--- Replacement Operations ---");

                // 1. BaseScene.unity: 3x SkeletonGraphic (NoteQuest)
                ReplaceNoteQuestInScene(
                    BaseScenePath, noteQuestSprite, report,
                    ref replacedCount, ref alreadyReplacedCount, ref skippedCount, ref errorCount);

                // 2. Notifier.prefab: SkeletonGraphic (NoteQuest)
                ReplaceNoteQuestInPrefab(
                    NotifierPrefabPath, noteQuestSprite, report,
                    ref replacedCount, ref alreadyReplacedCount, ref skippedCount, ref errorCount);

                // 3. BuildingTooltip.prefab: SkeletonGraphic (BanhRang)
                ReplaceBanhRangInPrefab(
                    BuildingTooltipPrefabPath, gear1Sprite, gear2Sprite, report,
                    ref replacedCount, ref alreadyReplacedCount, ref skippedCount, ref errorCount);

                // 4. HeroDesk.prefab & HeroSlotItem.prefab: Spine GameObject (Nang cap)
                ReplaceLevelUpArrowInPrefab(
                    HeroDeskPrefabPath, levelUpArrowSprite, report,
                    ref replacedCount, ref alreadyReplacedCount, ref skippedCount, ref errorCount);

                ReplaceLevelUpArrowInPrefab(
                    HeroSlotItemPrefabPath, levelUpArrowSprite, report,
                    ref replacedCount, ref alreadyReplacedCount, ref skippedCount, ref errorCount);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (Exception ex)
            {
                errorCount++;
                report.AppendLine($"[ERROR] Unhandled batch exception: {ex}");
                Debug.LogException(ex);
            }

            report.AppendLine();
            report.AppendLine("--- Documented Skipped Candidates (Unsafe / Dynamic / Needs C# or Artist Work) ---");
            foreach (var item in DocumentedSkippedItems)
            {
                report.AppendLine($"[SKIP] {item}");
                skippedCount++;
            }

            report.AppendLine();
            report.AppendLine($"=== SUMMARY: replaced={replacedCount}, alreadyReplaced={alreadyReplacedCount}, skipped={skippedCount}, errors={errorCount} ===");

            var reportFullPath = Path.GetFullPath(ReportRelativePath);
            var reportDir = Path.GetDirectoryName(reportFullPath);
            if (!string.IsNullOrEmpty(reportDir))
            {
                Directory.CreateDirectory(reportDir);
            }
            File.WriteAllText(reportFullPath, report.ToString(), new UTF8Encoding(false));

            Debug.Log(
                $"[SimpleSpineReplacementTool] Done. replaced={replacedCount}, alreadyReplaced={alreadyReplacedCount}, " +
                $"skipped={skippedCount}, errors={errorCount}. Report: {reportFullPath}");
        }

        private static Sprite ExtractAndImportSprite(
            string sourceAssetPath,
            string destAssetPath,
            int x,
            int yFromTop,
            int width,
            int height,
            bool unpremultiplyAlpha,
            float pixelsPerUnit,
            int maxTextureSize,
            StringBuilder report)
        {
            var srcFull = Path.GetFullPath(sourceAssetPath);
            if (!File.Exists(srcFull))
            {
                report.AppendLine($"[WARN] Missing source atlas PNG: {sourceAssetPath}");
                return null;
            }

            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(destAssetPath);
            var destFull = Path.GetFullPath(destAssetPath);
            if (existing != null && File.Exists(destFull))
            {
                report.AppendLine($"[SPRITE] Reusing existing sprite: {destAssetPath}");
                return existing;
            }

            var srcBytes = File.ReadAllBytes(srcFull);
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!srcTex.LoadImage(srcBytes, false))
                {
                    report.AppendLine($"[ERROR] Failed to decode source PNG: {sourceAssetPath}");
                    return null;
                }

                var yBottom = srcTex.height - yFromTop - height;
                if (x < 0 || yBottom < 0 || x + width > srcTex.width || yBottom + height > srcTex.height)
                {
                    report.AppendLine($"[ERROR] Crop out of bounds for {sourceAssetPath} ({srcTex.width}x{srcTex.height}): rect=({x},{yBottom},{width},{height})");
                    return null;
                }

                var srcPixels = srcTex.GetPixels32();
                var dstPixels = new Color32[width * height];
                for (var row = 0; row < height; row++)
                {
                    var srcRowOffset = (yBottom + row) * srcTex.width + x;
                    var dstRowOffset = row * width;
                    for (var col = 0; col < width; col++)
                    {
                        var c = srcPixels[srcRowOffset + col];
                        if (unpremultiplyAlpha)
                        {
                            if (c.a == 0)
                            {
                                c.r = 0;
                                c.g = 0;
                                c.b = 0;
                            }
                            else if (c.a < 255)
                            {
                                var aNorm = c.a / 255f;
                                c.r = (byte)Mathf.Clamp(Mathf.RoundToInt(c.r / aNorm), 0, 255);
                                c.g = (byte)Mathf.Clamp(Mathf.RoundToInt(c.g / aNorm), 0, 255);
                                c.b = (byte)Mathf.Clamp(Mathf.RoundToInt(c.b / aNorm), 0, 255);
                            }
                        }
                        dstPixels[dstRowOffset + col] = c;
                    }
                }

                var dstTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                try
                {
                    dstTex.SetPixels32(dstPixels);
                    dstTex.Apply(false, false);
                    var pngData = dstTex.EncodeToPNG();
                    var destDir = Path.GetDirectoryName(destFull);
                    if (!string.IsNullOrEmpty(destDir))
                    {
                        Directory.CreateDirectory(destDir);
                    }
                    File.WriteAllBytes(destFull, pngData);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(dstTex);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(srcTex);
            }

            AssetDatabase.ImportAsset(destAssetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(destAssetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = maxTextureSize;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(destAssetPath);
            if (sprite != null)
            {
                report.AppendLine($"[SPRITE] Extracted {destAssetPath} ({width}x{height}, PPU={pixelsPerUnit}, maxTex={maxTextureSize}) from {sourceAssetPath}");
            }
            else
            {
                report.AppendLine($"[ERROR] Imported asset did not produce a Sprite: {destAssetPath}");
            }
            return sprite;
        }

        private static void ReplaceNoteQuestInScene(
            string scenePath,
            Sprite sprite,
            StringBuilder report,
            ref int replacedCount,
            ref int alreadyReplacedCount,
            ref int skippedCount,
            ref int errorCount)
        {
            if (sprite == null)
            {
                skippedCount++;
                report.AppendLine($"[SKIP] {scenePath} | NoteQuest | Missing extracted sprite {NoteQuestOutPath}");
                return;
            }

            try
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var allBehaviours = CollectMonoBehaviours(roots);
                var candidates = CollectSkeletonGraphicsBySda(roots, NoteQuestSdaPath);

                if (candidates.Count == 0)
                {
                    alreadyReplacedCount++;
                    report.AppendLine($"[ALREADY_REPLACED] {scenePath} | No NoteQuest SkeletonGraphic remaining.");
                    return;
                }

                var dirty = false;
                foreach (var sg in candidates)
                {
                    var go = sg.gameObject;
                    var path = GetHierarchyPath(go.transform);
                    if (HasDirectComponentReference(allBehaviours, sg, out var holderInfo))
                    {
                        skippedCount++;
                        report.AppendLine($"[SKIP] {scenePath} | {path} | Direct component ref: {holderInfo}");
                        continue;
                    }

                    var origColor = sg.color;
                    UnityEngine.Object.DestroyImmediate(sg, true);

                    var img = go.GetComponent<Image>();
                    if (img == null)
                    {
                        img = go.AddComponent<Image>();
                    }
                    img.sprite = sprite;
                    img.color = origColor;
                    img.raycastTarget = false;
                    img.preserveAspect = true;

                    var motion = go.GetComponent<SimpleSpriteMotion>();
                    if (motion == null)
                    {
                        motion = go.AddComponent<SimpleSpriteMotion>();
                    }
                    ConfigureNoteQuestMotion(motion);

                    dirty = true;
                    replacedCount++;
                    report.AppendLine($"[REPLACED] {scenePath} | {path} | SkeletonGraphic(NoteQuest) -> Image + SimpleSpriteMotion");
                }

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            catch (Exception ex)
            {
                errorCount++;
                report.AppendLine($"[ERROR] {scenePath} | NoteQuest replacement failed: {ex.Message}");
                Debug.LogException(ex);
            }
        }

        private static void ReplaceNoteQuestInPrefab(
            string prefabPath,
            Sprite sprite,
            StringBuilder report,
            ref int replacedCount,
            ref int alreadyReplacedCount,
            ref int skippedCount,
            ref int errorCount)
        {
            if (sprite == null || !File.Exists(Path.GetFullPath(prefabPath)))
            {
                skippedCount++;
                report.AppendLine($"[SKIP] {prefabPath} | NoteQuest | Missing prefab or sprite.");
                return;
            }

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(prefabPath);
                var allBehaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
                var candidates = CollectSkeletonGraphicsBySda(new[] { root }, NoteQuestSdaPath);

                if (candidates.Count == 0)
                {
                    alreadyReplacedCount++;
                    report.AppendLine($"[ALREADY_REPLACED] {prefabPath} | No NoteQuest SkeletonGraphic remaining.");
                    return;
                }

                var dirty = false;
                foreach (var sg in candidates)
                {
                    var go = sg.gameObject;
                    var path = GetHierarchyPath(go.transform);
                    if (HasDirectComponentReference(allBehaviours, sg, out var holderInfo))
                    {
                        skippedCount++;
                        report.AppendLine($"[SKIP] {prefabPath} | {path} | Direct component ref: {holderInfo}");
                        continue;
                    }

                    var origColor = sg.color;
                    UnityEngine.Object.DestroyImmediate(sg, true);

                    var img = go.GetComponent<Image>();
                    if (img == null)
                    {
                        img = go.AddComponent<Image>();
                    }
                    img.sprite = sprite;
                    img.color = origColor;
                    img.raycastTarget = false;
                    img.preserveAspect = true;

                    var motion = go.GetComponent<SimpleSpriteMotion>();
                    if (motion == null)
                    {
                        motion = go.AddComponent<SimpleSpriteMotion>();
                    }
                    ConfigureNoteQuestMotion(motion);

                    dirty = true;
                    replacedCount++;
                    report.AppendLine($"[REPLACED] {prefabPath} | {path} | SkeletonGraphic(NoteQuest) -> Image + SimpleSpriteMotion");
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            catch (Exception ex)
            {
                errorCount++;
                report.AppendLine($"[ERROR] {prefabPath} | NoteQuest replacement failed: {ex.Message}");
                Debug.LogException(ex);
            }
            finally
            {
                if (root != null)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void ReplaceBanhRangInPrefab(
            string prefabPath,
            Sprite gear1Sprite,
            Sprite gear2Sprite,
            StringBuilder report,
            ref int replacedCount,
            ref int alreadyReplacedCount,
            ref int skippedCount,
            ref int errorCount)
        {
            if (gear1Sprite == null || gear2Sprite == null || !File.Exists(Path.GetFullPath(prefabPath)))
            {
                skippedCount++;
                report.AppendLine($"[SKIP] {prefabPath} | BanhRang | Missing prefab or extracted gear sprites.");
                return;
            }

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(prefabPath);
                var allBehaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
                var candidates = CollectSkeletonGraphicsBySda(new[] { root }, BanhRangSdaPath);

                if (candidates.Count == 0)
                {
                    alreadyReplacedCount++;
                    report.AppendLine($"[ALREADY_REPLACED] {prefabPath} | No BanhRang SkeletonGraphic remaining.");
                    return;
                }

                var dirty = false;
                foreach (var sg in candidates)
                {
                    var go = sg.gameObject;
                    var path = GetHierarchyPath(go.transform);
                    if (HasDirectComponentReference(allBehaviours, sg, out var holderInfo))
                    {
                        skippedCount++;
                        report.AppendLine($"[SKIP] {prefabPath} | {path} | Direct component ref: {holderInfo}");
                        continue;
                    }

                    var origColor = sg.color;
                    UnityEngine.Object.DestroyImmediate(sg, true);

                    // Keep parent RectTransform container intact for BuildingTooltip.gearIcon.SetActive(...)
                    // Original BanhRang.json: bone "1" (60x60) at (12.83,-9.12) rotating -90 deg/s;
                    // bone "2" (40x40 * 1.1018 ~= 44x44) at (-20.78,16.95) rotating +45 deg/s.
                    EnsureSpinningGearChild(go.transform, "Gear1", gear1Sprite, new Vector2(12.83f, -9.12f), new Vector2(60f, 60f), -90f, origColor);
                    EnsureSpinningGearChild(go.transform, "Gear2", gear2Sprite, new Vector2(-20.78f, 16.95f), new Vector2(44f, 44f), 45f, origColor);

                    dirty = true;
                    replacedCount++;
                    report.AppendLine($"[REPLACED] {prefabPath} | {path} | SkeletonGraphic(BanhRang) -> 2x Image + SimpleSpriteMotion(spin)");
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            catch (Exception ex)
            {
                errorCount++;
                report.AppendLine($"[ERROR] {prefabPath} | BanhRang replacement failed: {ex.Message}");
                Debug.LogException(ex);
            }
            finally
            {
                if (root != null)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void ReplaceLevelUpArrowInPrefab(
            string prefabPath,
            Sprite arrowSprite,
            StringBuilder report,
            ref int replacedCount,
            ref int alreadyReplacedCount,
            ref int skippedCount,
            ref int errorCount)
        {
            if (arrowSprite == null || !File.Exists(Path.GetFullPath(prefabPath)))
            {
                skippedCount++;
                report.AppendLine($"[SKIP] {prefabPath} | Nang cap | Missing prefab or extracted sprite.");
                return;
            }

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(prefabPath);
                var allBehaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
                var candidates = CollectSkeletonAnimationsBySda(new[] { root }, LevelUpArrowSdaPath);

                if (candidates.Count == 0)
                {
                    alreadyReplacedCount++;
                    report.AppendLine($"[ALREADY_REPLACED] {prefabPath} | No Nang cap SkeletonAnimation remaining.");
                    return;
                }

                var dirty = false;
                foreach (var sa in candidates)
                {
                    var go = sa.gameObject;
                    var path = GetHierarchyPath(go.transform);
                    if (HasDirectComponentReference(allBehaviours, sa, out var holderInfo))
                    {
                        skippedCount++;
                        report.AppendLine($"[SKIP] {prefabPath} | {path} | Direct component ref: {holderInfo}");
                        continue;
                    }

                    var mr = go.GetComponent<MeshRenderer>();
                    var mf = go.GetComponent<MeshFilter>();
                    var sortingLayerId = mr != null ? mr.sortingLayerID : 0;
                    var sortingOrder = mr != null ? mr.sortingOrder : 0;

                    // Destroy SkeletonAnimation first due to RequireComponent(MeshFilter, MeshRenderer)
                    UnityEngine.Object.DestroyImmediate(sa, true);
                    if (mr != null)
                    {
                        UnityEngine.Object.DestroyImmediate(mr, true);
                    }
                    if (mf != null)
                    {
                        UnityEngine.Object.DestroyImmediate(mf, true);
                    }

                    var sr = go.GetComponent<SpriteRenderer>();
                    if (sr == null)
                    {
                        sr = go.AddComponent<SpriteRenderer>();
                    }
                    sr.sprite = arrowSprite;
                    sr.sortingLayerID = sortingLayerId;
                    sr.sortingOrder = sortingOrder;
                    sr.color = Color.white;

                    var motion = go.GetComponent<SimpleSpriteMotion>();
                    if (motion == null)
                    {
                        motion = go.AddComponent<SimpleSpriteMotion>();
                    }
                    // Original Nang cap.json: bone "Group 7" (scale 0.5, Spine scale 0.01) bobs 187.7 * 0.5 * 0.01 = 0.9385 units over 1.333s
                    motion.useUnscaledTime = false;
                    motion.randomizePhase = false;
                    motion.phaseOffset = 0f;
                    motion.enableSway = false;
                    motion.enableBob = true;
                    motion.bobAmplitude = 0.47f;
                    motion.bobSpeed = 4.71f;
                    motion.enablePulse = false;
                    motion.enableAlphaBlink = false;
                    motion.enableSpin = false;

                    dirty = true;
                    replacedCount++;
                    report.AppendLine($"[REPLACED] {prefabPath} | {path} | SkeletonAnimation(Nang cap) -> SpriteRenderer + SimpleSpriteMotion(bob)");
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            catch (Exception ex)
            {
                errorCount++;
                report.AppendLine($"[ERROR] {prefabPath} | Nang cap replacement failed: {ex.Message}");
                Debug.LogException(ex);
            }
            finally
            {
                if (root != null)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void ConfigureNoteQuestMotion(SimpleSpriteMotion motion)
        {
            motion.useUnscaledTime = false;
            motion.randomizePhase = true;
            motion.enableSway = false;
            motion.enableBob = true;
            motion.bobAmplitude = 3f;
            motion.bobSpeed = 3.2f;
            motion.enablePulse = true;
            motion.pulseScale = 0.08f;
            motion.pulseSpeed = 3.9f;
            motion.enableAlphaBlink = false;
            motion.enableSpin = false;
        }

        private static void EnsureSpinningGearChild(
            Transform parent,
            string childName,
            Sprite sprite,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            float spinDegPerSec,
            Color color)
        {
            var existing = parent.Find(childName);
            GameObject childGo;
            if (existing != null)
            {
                childGo = existing.gameObject;
            }
            else
            {
                childGo = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(SimpleSpriteMotion));
                childGo.layer = parent.gameObject.layer;
                childGo.transform.SetParent(parent, false);
            }

            var rt = childGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;

            var img = childGo.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;

            var motion = childGo.GetComponent<SimpleSpriteMotion>();
            motion.useUnscaledTime = false;
            motion.randomizePhase = false;
            motion.phaseOffset = 0f;
            motion.enableSway = false;
            motion.enableBob = false;
            motion.enablePulse = false;
            motion.enableAlphaBlink = false;
            motion.enableSpin = true;
            motion.spinSpeed = spinDegPerSec;
        }

        private static List<MonoBehaviour> CollectMonoBehaviours(GameObject[] roots)
        {
            var list = new List<MonoBehaviour>(256);
            foreach (var r in roots)
            {
                if (r != null)
                {
                    list.AddRange(r.GetComponentsInChildren<MonoBehaviour>(true));
                }
            }
            return list;
        }

        private static List<SkeletonGraphic> CollectSkeletonGraphicsBySda(GameObject[] roots, string targetSdaPath)
        {
            var result = new List<SkeletonGraphic>();
            foreach (var r in roots)
            {
                if (r == null) continue;
                var graphics = r.GetComponentsInChildren<SkeletonGraphic>(true);
                foreach (var sg in graphics)
                {
                    if (sg == null || sg.skeletonDataAsset == null) continue;
                    var sdaPath = AssetDatabase.GetAssetPath(sg.skeletonDataAsset);
                    if (string.Equals(sdaPath, targetSdaPath, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(sg);
                    }
                }
            }
            return result;
        }

        private static List<SkeletonAnimation> CollectSkeletonAnimationsBySda(GameObject[] roots, string targetSdaPath)
        {
            var result = new List<SkeletonAnimation>();
            foreach (var r in roots)
            {
                if (r == null) continue;
                var anims = r.GetComponentsInChildren<SkeletonAnimation>(true);
                foreach (var sa in anims)
                {
                    if (sa == null || sa.skeletonDataAsset == null) continue;
                    var sdaPath = AssetDatabase.GetAssetPath(sa.skeletonDataAsset);
                    if (string.Equals(sdaPath, targetSdaPath, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(sa);
                    }
                }
            }
            return result;
        }

        private static bool HasDirectComponentReference(
            IEnumerable<MonoBehaviour> behaviours,
            Component target,
            out string holderInfo)
        {
            holderInfo = null;
            if (target == null) return false;

            foreach (var mb in behaviours)
            {
                if (mb == null || mb == target) continue;
                // Ignore Spine's own internal companion scripts on the same GameObject if any
                SerializedObject so;
                try
                {
                    so = new SerializedObject(mb);
                }
                catch
                {
                    continue;
                }

                var prop = so.GetIterator();
                var enterChildren = true;
                while (prop.NextVisible(enterChildren))
                {
                    enterChildren = true;
                    if (prop.name == "m_Script")
                    {
                        continue;
                    }

                    if (prop.propertyType == SerializedPropertyType.ObjectReference &&
                        prop.objectReferenceValue == target)
                    {
                        holderInfo = $"{mb.GetType().Name}.{prop.propertyPath} on {GetHierarchyPath(mb.transform)}";
                        return true;
                    }
                }
            }
            return false;
        }

        private static string GetHierarchyPath(Transform t)
        {
            if (t == null) return string.Empty;
            var stack = new Stack<string>();
            var cur = t;
            while (cur != null)
            {
                stack.Push(cur.name);
                cur = cur.parent;
            }
            return string.Join("/", stack.ToArray());
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            var parts = folderPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
