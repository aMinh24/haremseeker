using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HaremSeeker.Editor
{
    public static class UiPrefabAuditAndDecomposeTool
    {
        private const string LazyTabsRootFolder = "Assets/Prefabs/Modals/LazyTabs";
        private const string LazyTabsGroupName = "ModalLazyTabs";
        private const string ModalBaseSceneGroupName = "ModalBaseScene";
        private const string Library2Path = "Assets/NewLibrary/Frame Popup - Library2.prefab";
        private const string GeneralSettingPath = "Assets/Prefabs/Modals/Setting/Modal GeneralSetting (new UI).prefab";
        private const string SharedDropdownMenuPath = "Assets/Prefabs/Modals/LazyTabs/Setting/SharedDropdownMenu.prefab";
        private const string ReportPath = @"D:\RS\HaremSeeker\Docs\08-UI-Modularization-Audit.md";
        private const long MinPrefabSizeBytes = 50L * 1024L;

        private static readonly string[] ScanFolders =
        {
            "Assets/Prefabs/Modals",
            "Assets/NewLibrary",
            "Assets/Prefabs/WaveDefense",
            "Assets/Prefabs/TowerMode",
            "Assets/Prefabs/Profile",
            "Assets/Prefabs/MarketPlaceV2",
            "Assets/Prefabs/BettingHouse",
            "Assets/Scenes/Mobile/LeaderBoard"
        };

        private static readonly Regex DeadSkipNameRegex = new Regex(
            @"(template|item|popup|loader|spinner|notify|dropdown|tooltip|confirm|alert|reward|modal|effect|fx|arena|campaign|tower|daily|weekly|achievements|event|battlepasstier|fallensacramento|body|content|progress|claim|footer|header|tab|button|exit)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex GuidExtractRegex = new Regex(@"guid:\s*([0-9a-f]{32})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SanitizeRegex = new Regex(@"[^a-zA-Z0-9_\-]+", RegexOptions.Compiled);

        private static readonly Type[] InteractiveHandlerInterfaces =
        {
            typeof(IPointerEnterHandler),
            typeof(IPointerExitHandler),
            typeof(IPointerDownHandler),
            typeof(IPointerUpHandler),
            typeof(IPointerClickHandler),
            typeof(IInitializePotentialDragHandler),
            typeof(IBeginDragHandler),
            typeof(IDragHandler),
            typeof(IEndDragHandler),
            typeof(IScrollHandler),
            typeof(ISubmitHandler)
        };

        private sealed class RefEdge
        {
            public Transform targetTf;
            public Component sourceComp;
            public string propPath;
        }

        private sealed class RefGraph
        {
            private readonly Transform _root;
            private readonly List<RefEdge> _edges = new List<RefEdge>();
            public int MissingScripts { get; private set; }

            public RefGraph(GameObject rootGo)
            {
                _root = rootGo.transform;
                Build(rootGo);
            }

            private void Build(GameObject rootGo)
            {
                var allComponents = rootGo.GetComponentsInChildren<Component>(true);
                foreach (var comp in allComponents)
                {
                    if (comp == null)
                    {
                        MissingScripts++;
                        continue;
                    }

                    if (comp is Transform) continue;

                    SerializedObject so;
                    try
                    {
                        so = new SerializedObject(comp);
                    }
                    catch
                    {
                        continue;
                    }

                    var prop = so.GetIterator();
                    bool enterChildren = true;
                    while (prop.Next(enterChildren))
                    {
                        if (prop.propertyType == SerializedPropertyType.String)
                        {
                            enterChildren = false;
                            continue;
                        }

                        if (prop.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            enterChildren = false;
                            var val = prop.objectReferenceValue;
                            if (val == null) continue;

                            string propName = prop.name;
                            if (propName == "m_GameObject" ||
                                propName == "m_Script" ||
                                propName == "m_PrefabInstance" ||
                                propName == "m_PrefabAsset" ||
                                propName == "m_CorrespondingSourceObject" ||
                                propName == "m_Father" ||
                                propName == "m_Children")
                            {
                                continue;
                            }

                            if (EditorUtility.IsPersistent(val)) continue;

                            Transform targetTf = ResolveTransform(val);
                            if (targetTf == null) continue;
                            if (targetTf != _root && !targetTf.IsChildOf(_root)) continue;
                            if (targetTf == comp.transform) continue;

                            _edges.Add(new RefEdge
                            {
                                targetTf = targetTf,
                                sourceComp = comp,
                                propPath = prop.propertyPath
                            });
                            continue;
                        }

                        enterChildren = true;
                    }
                }

                // Scan Animator clips for path-targeted curves
                var animators = rootGo.GetComponentsInChildren<Animator>(true);
                foreach (var anim in animators)
                {
                    if (anim == null || anim.runtimeAnimatorController == null) continue;
                    var clips = anim.runtimeAnimatorController.animationClips;
                    if (clips == null) continue;
                    AddClipBindings(anim, anim.transform, clips);
                }

                // Scan legacy Animation components
                var legacyAnims = rootGo.GetComponentsInChildren<Animation>(true);
                foreach (var anim in legacyAnims)
                {
                    if (anim == null) continue;
                    var clips = AnimationUtility.GetAnimationClips(anim.gameObject);
                    if (clips == null) continue;
                    AddClipBindings(anim, anim.transform, clips);
                }
            }

            private void AddClipBindings(Component owner, Transform baseTf, AnimationClip[] clips)
            {
                var seenClips = new HashSet<AnimationClip>();
                foreach (var clip in clips)
                {
                    if (clip == null || !seenClips.Add(clip)) continue;
                    var floatBindings = AnimationUtility.GetCurveBindings(clip);
                    foreach (var b in floatBindings)
                    {
                        AddBindingPath(owner, baseTf, clip.name, b.path);
                    }
                    var objBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                    foreach (var b in objBindings)
                    {
                        AddBindingPath(owner, baseTf, clip.name, b.path);
                    }
                }
            }

            private void AddBindingPath(Component owner, Transform baseTf, string clipName, string relPath)
            {
                if (string.IsNullOrEmpty(relPath)) return;
                var tf = baseTf.Find(relPath);
                if (tf == null) return;
                _edges.Add(new RefEdge
                {
                    targetTf = tf,
                    sourceComp = owner,
                    propPath = $"anim:{clipName}:{relPath}"
                });
            }

            public List<RefEdge> GetExternalRefs(Transform candidate, params Component[] allowedSources)
            {
                var hits = new List<RefEdge>();
                foreach (var edge in _edges)
                {
                    if (edge.sourceComp == null || edge.targetTf == null) continue;
                    if (edge.targetTf != candidate && !edge.targetTf.IsChildOf(candidate)) continue;
                    if (edge.sourceComp.transform == candidate || edge.sourceComp.transform.IsChildOf(candidate)) continue;

                    bool allowed = false;
                    if (allowedSources != null)
                    {
                        for (int i = 0; i < allowedSources.Length; i++)
                        {
                            if (allowedSources[i] == edge.sourceComp)
                            {
                                allowed = true;
                                break;
                            }
                        }
                    }
                    if (allowed) continue;

                    hits.Add(edge);
                }
                return hits;
            }

            public bool HasExternalRefs(Transform candidate, out string detail, params Component[] allowedSources)
            {
                var hits = GetExternalRefs(candidate, allowedSources);
                if (hits.Count == 0)
                {
                    detail = null;
                    return false;
                }

                var edge = hits[0];
                detail = $"{edge.sourceComp.GetType().Name} on '{GetRelPath(_root, edge.sourceComp.transform)}' (.{edge.propPath}) -> '{GetRelPath(_root, edge.targetTf)}'";
                return true;
            }

            public int CountOutboundExternalRefs(Transform candidate, out string sample)
            {
                int count = 0;
                sample = null;
                foreach (var edge in _edges)
                {
                    if (edge.sourceComp == null || edge.targetTf == null) continue;
                    bool srcInside = edge.sourceComp.transform == candidate || edge.sourceComp.transform.IsChildOf(candidate);
                    if (!srcInside) continue;
                    bool dstInside = edge.targetTf == candidate || edge.targetTf.IsChildOf(candidate);
                    if (dstInside) continue;

                    count++;
                    if (sample == null)
                    {
                        sample = $"{edge.sourceComp.GetType().Name} on '{GetRelPath(_root, edge.sourceComp.transform)}' (.{edge.propPath}) -> '{GetRelPath(_root, edge.targetTf)}'";
                    }
                }
                return count;
            }

            private static Transform ResolveTransform(UnityEngine.Object obj)
            {
                if (obj is GameObject go) return go.transform;
                if (obj is Component comp) return comp.transform;
                return null;
            }
        }

        private sealed class PrefabAuditRow
        {
            public string path;
            public bool inModalBaseScene;
            public bool isNestedInOtherPrefab;
            public long beforeBytes;
            public long afterBytes;
            public int beforeGoCount;
            public int afterGoCount;
            public int beforeMissingScripts;
            public int afterMissingScripts;
            public int tabsExtracted;
            public int dropdownsConverted;
            public int deadGosRemoved;
            public int raycastsDisabled;
            public bool modified;
            public bool savedOk;
            public string notes = string.Empty;
        }

        private sealed class ExtractedSubPrefabRow
        {
            public string sourceModal;
            public string rule;
            public string subPrefabPath;
            public string guid;
            public int goCount;
            public long bytes;
            public string outboundNote;
        }

        private sealed class SkippedRow
        {
            public string modalPath;
            public string rule;
            public string targetName;
            public int goCount;
            public string reason;
        }

        private sealed class DeadRemovedRow
        {
            public string modalPath;
            public string relPath;
            public int goCount;
        }

        [MenuItem("Tools/HaremSeeker/Audit & Decompose UI Prefabs")]
        public static void RunAll()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.LogError("[UI-DECOMPOSE] AddressableAssetSettingsDefaultObject.Settings is null!");
                return;
            }

            EnsureAssetFolder(LazyTabsRootFolder);
            EnsureAssetFolder(Path.GetDirectoryName(SharedDropdownMenuPath)?.Replace('\\', '/'));

            var lazyGroup = GetOrCreatePackSeparatelyGroup(settings, LazyTabsGroupName);
            var modalBaseScenePaths = GetGroupAssetPaths(settings, ModalBaseSceneGroupName);
            var nestedPrefabGuids = BuildNestedPrefabGuidIndex();
            var targetPrefabs = CollectTargetPrefabs(modalBaseScenePaths);

            var rows = new List<PrefabAuditRow>();
            var extracted = new List<ExtractedSubPrefabRow>();
            var skipped = new List<SkippedRow>();
            var deadRemoved = new List<DeadRemovedRow>();
            var warnings = new List<string>();
            var errors = new List<string>();
            var modifiedPaths = new List<string>();

            // Pass 1: Target UI/modal prefabs (Rule D runs BEFORE Rules A/B/C so dead subtrees are stripped prior to extraction!)
            foreach (var prefabPath in targetPrefabs)
            {
                ProcessPrefab(
                    prefabPath,
                    isExistingLazyTab: false,
                    settings,
                    lazyGroup,
                    modalBaseScenePaths,
                    nestedPrefabGuids,
                    rows,
                    extracted,
                    skipped,
                    deadRemoved,
                    warnings,
                    errors,
                    modifiedPaths);
            }

            // Pass 2: Also clean already-extracted sub-prefabs under LazyTabs/ (excluding SharedDropdownMenu.prefab) with Rule D + Rule E
            // (e.g., removes the legacy 73-GO inactive Scroll View if already extracted in a prior run).
            var existingLazyPaths = CollectExistingLazyTabPrefabs();
            foreach (var lazyPath in existingLazyPaths)
            {
                ProcessPrefab(
                    lazyPath,
                    isExistingLazyTab: true,
                    settings,
                    lazyGroup,
                    modalBaseScenePaths,
                    nestedPrefabGuids,
                    rows,
                    extracted,
                    skipped,
                    deadRemoved,
                    warnings,
                    errors,
                    modifiedPaths);
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Rule F: Re-open every modified prefab and verify missing scripts & Addressables GUIDs
            int verifiedMissingScriptsTotal = 0;
            int brokenAddressableGuids = 0;

            foreach (var row in rows.Where(r => r.modified && r.savedOk))
            {
                string fullPath = Path.GetFullPath(row.path);
                if (File.Exists(fullPath))
                {
                    row.afterBytes = new FileInfo(fullPath).Length;
                }

                GameObject verifyRoot = null;
                try
                {
                    verifyRoot = PrefabUtility.LoadPrefabContents(row.path);
                    if (verifyRoot != null)
                    {
                        row.afterGoCount = CountTransforms(verifyRoot.transform);
                        row.afterMissingScripts = CountMissingScripts(verifyRoot);
                        verifiedMissingScriptsTotal += row.afterMissingScripts;
                        if (row.afterMissingScripts > row.beforeMissingScripts)
                        {
                            errors.Add($"NEW missing scripts introduced in {row.path}: {row.beforeMissingScripts} -> {row.afterMissingScripts}");
                        }
                    }
                }
                finally
                {
                    if (verifyRoot != null) PrefabUtility.UnloadPrefabContents(verifyRoot);
                }
            }

            foreach (var e in extracted)
            {
                string full = Path.GetFullPath(e.subPrefabPath);
                if (File.Exists(full)) e.bytes = new FileInfo(full).Length;
            }

            var lazyEntries = new List<AddressableAssetEntry>(lazyGroup.entries);
            foreach (var entry in lazyEntries)
            {
                if (entry == null) continue;
                string p = AssetDatabase.GUIDToAssetPath(entry.guid);
                if (string.IsNullOrEmpty(p) || !File.Exists(Path.GetFullPath(p)))
                {
                    brokenAddressableGuids++;
                    errors.Add($"Broken ModalLazyTabs GUID={entry.guid} addr={entry.address} resolved='{p}'");
                }
            }

            WriteMarkdownReport(rows, extracted, skipped, deadRemoved, lazyEntries, warnings, errors, verifiedMissingScriptsTotal, brokenAddressableGuids);

            int totalBeforeGos = rows.Sum(r => r.beforeGoCount);
            int totalAfterGos = rows.Sum(r => r.afterGoCount);
            int totalTabs = rows.Sum(r => r.tabsExtracted);
            int totalDd = rows.Sum(r => r.dropdownsConverted);
            int totalDead = rows.Sum(r => r.deadGosRemoved);
            int totalRc = rows.Sum(r => r.raycastsDisabled);
            float mbBefore = rows.Sum(r => r.beforeBytes) / (1024f * 1024f);
            float mbAfter = rows.Sum(r => r.afterBytes) / (1024f * 1024f);

            Debug.Log(
                $"[UI-DECOMPOSE] Done. Prefabs={rows.Count}, Modified={modifiedPaths.Count}, " +
                $"ExtractedTabs={totalTabs}, ConvertedDropdowns={totalDd}, DeadGOsRemoved={totalDead}, " +
                $"RaycastsDisabled={totalRc}, GOs={totalBeforeGos}->{totalAfterGos}, " +
                $"Size={mbBefore:F2}->{mbAfter:F2}MB, ModalLazyTabs={lazyEntries.Count}, " +
                $"MissingScripts(modified)={verifiedMissingScriptsTotal}, BrokenGuids={brokenAddressableGuids}, " +
                $"Warnings={warnings.Count}, Errors={errors.Count}. Report: {ReportPath}");
        }

        private static void ProcessPrefab(
            string prefabPath,
            bool isExistingLazyTab,
            AddressableAssetSettings settings,
            AddressableAssetGroup lazyGroup,
            HashSet<string> modalBaseScenePaths,
            HashSet<string> nestedPrefabGuids,
            List<PrefabAuditRow> rows,
            List<ExtractedSubPrefabRow> extracted,
            List<SkippedRow> skipped,
            List<DeadRemovedRow> deadRemoved,
            List<string> warnings,
            List<string> errors,
            List<string> modifiedPaths)
        {
            string fullPath = Path.GetFullPath(prefabPath);
            if (!File.Exists(fullPath))
            {
                errors.Add($"Missing on disk: {prefabPath}");
                return;
            }

            string prefabGuid = AssetDatabase.AssetPathToGUID(prefabPath);
            bool isNested = !string.IsNullOrEmpty(prefabGuid) && nestedPrefabGuids.Contains(prefabGuid);

            var row = new PrefabAuditRow
            {
                path = prefabPath,
                inModalBaseScene = modalBaseScenePaths.Contains(prefabPath),
                isNestedInOtherPrefab = isNested,
                beforeBytes = new FileInfo(fullPath).Length,
                afterBytes = new FileInfo(fullPath).Length
            };

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(prefabPath);
                if (root == null)
                {
                    errors.Add($"LoadPrefabContents returned null: {prefabPath}");
                    rows.Add(row);
                    return;
                }

                row.beforeGoCount = CountTransforms(root.transform);
                row.afterGoCount = row.beforeGoCount;
                row.beforeMissingScripts = CountMissingScripts(root);
                row.afterMissingScripts = row.beforeMissingScripts;

                // Skip mutating/saving prefabs that have pre-existing missing scripts (Unity refuses SaveAsPrefabAsset on them).
                if (row.beforeMissingScripts > 0)
                {
                    row.savedOk = true;
                    row.notes = $"skipped-save ({row.beforeMissingScripts} pre-existing missing script(s))";
                    string warn = $"[UI-DECOMPOSE] Skipping save for prefab with {row.beforeMissingScripts} pre-existing missing script(s): {prefabPath}";
                    warnings.Add(warn);
                    Debug.LogWarning(warn);
                    rows.Add(row);
                    return;
                }

                // Rule D FIRST: Safe dead [INACTIVE] subtree cleanup BEFORE extracting tabs so dead subtrees aren't copied into LazyTabs!
                if (!isNested)
                {
                    ApplyRuleDDeadInactiveCleanup(root, prefabPath, row, deadRemoved);
                }
                else
                {
                    row.notes = "RuleD skipped (nested inside another prefab)";
                }

                if (!isExistingLazyTab)
                {
                    // Rule A: Library2 modular TabController2 pages
                    if (string.Equals(prefabPath, Library2Path, StringComparison.OrdinalIgnoreCase))
                    {
                        ApplyRuleALibrary2(root, prefabPath, settings, lazyGroup, row, extracted, skipped, errors);
                    }

                    // Rule B: GeneralSetting dynamic DropdownSetting -> SharedDropdownMenu.prefab
                    if (string.Equals(prefabPath, GeneralSettingPath, StringComparison.OrdinalIgnoreCase))
                    {
                        ApplyRuleBGeneralSetting(root, prefabPath, row, extracted, skipped, errors);
                    }

                    // Rule C: Generic reference-safe HeaderController tab decomposition
                    ApplyRuleCHeaderControllerTabs(root, prefabPath, settings, lazyGroup, row, extracted, skipped, errors);
                }

                // Rule E: Safe raycastTarget cleanup
                ApplyRuleERaycastCleanup(root, row);

                row.afterGoCount = CountTransforms(root.transform);
                row.modified = row.tabsExtracted > 0 ||
                               row.dropdownsConverted > 0 ||
                               row.deadGosRemoved > 0 ||
                               row.raycastsDisabled > 0;

                if (row.modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool saved);
                    row.savedOk = saved;
                    if (saved)
                    {
                        modifiedPaths.Add(prefabPath);
                    }
                    else
                    {
                        // Preserve actual disk size & GO count on failed save instead of showing 0 KB.
                        row.afterBytes = row.beforeBytes;
                        row.afterGoCount = row.beforeGoCount;
                        row.afterMissingScripts = row.beforeMissingScripts;
                        row.notes = "SaveAsPrefabAsset returned false";
                        errors.Add($"SaveAsPrefabAsset returned false: {prefabPath}");
                    }
                }
                else
                {
                    row.savedOk = true;
                    row.afterBytes = row.beforeBytes;
                    row.afterMissingScripts = row.beforeMissingScripts;
                }
            }
            catch (Exception ex)
            {
                row.afterBytes = row.beforeBytes;
                row.afterGoCount = row.beforeGoCount;
                errors.Add($"{prefabPath}: {ex.Message}");
                Debug.LogError($"[UI-DECOMPOSE] Error processing {prefabPath}: {ex}");
            }
            finally
            {
                if (root != null)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            rows.Add(row);
        }

        private static HashSet<string> BuildNestedPrefabGuidIndex()
        {
            var nested = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string assetsFull = Path.GetFullPath(Application.dataPath);
            string projectRoot = Directory.GetParent(assetsFull)?.FullName ?? Path.GetFullPath(".");

            var allPrefabs = Directory.GetFiles(assetsFull, "*.prefab", SearchOption.AllDirectories);
            foreach (var fullFile in allPrefabs)
            {
                string relPath = ToAssetPath(fullFile, projectRoot);
                string ownGuid = AssetDatabase.AssetPathToGUID(relPath);
                string text;
                try
                {
                    text = File.ReadAllText(fullFile);
                }
                catch
                {
                    continue;
                }

                // Only record GUIDs that correspond to OTHER prefab assets (cheap lookup via PrefabInstance blocks isn't necessary
                // because GUID uniqueness means any foreign GUID appearing inside a .prefab YAML IS a dependency/nested ref!).
                foreach (System.Text.RegularExpressions.Match m in GuidExtractRegex.Matches(text))
                {
                    string g = m.Groups[1].Value;
                    if (string.IsNullOrEmpty(g)) continue;
                    if (!string.IsNullOrEmpty(ownGuid) && string.Equals(g, ownGuid, StringComparison.OrdinalIgnoreCase)) continue;
                    nested.Add(g);
                }
            }

            // Filter down to GUIDs that actually resolve to .prefab files so the set stays compact and exact.
            var prefabGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in nested)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (!string.IsNullOrEmpty(p) && p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    prefabGuids.Add(g);
                }
            }

            return prefabGuids;
        }

        private static void ApplyRuleALibrary2(
            GameObject root,
            string prefabPath,
            AddressableAssetSettings settings,
            AddressableAssetGroup lazyGroup,
            PrefabAuditRow row,
            List<ExtractedSubPrefabRow> extracted,
            List<SkippedRow> skipped,
            List<string> errors)
        {
            var tc2 = root.GetComponentInChildren<TabController2>(true);
            if (tc2 == null)
            {
                errors.Add($"[RuleA] TabController2 not found on {prefabPath}");
                return;
            }

            var so = new SerializedObject(tc2);
            var pagesProp = so.FindProperty("_pages");
            var pageRefsProp = so.FindProperty("_pageRefs");
            var pageContainerProp = so.FindProperty("_pageContainer");

            if (pagesProp == null || !pagesProp.isArray)
            {
                errors.Add($"[RuleA] _pages array missing on {prefabPath}");
                return;
            }
            if (pageRefsProp == null || !pageRefsProp.isArray)
            {
                errors.Add($"[RuleA] _pageRefs array missing on TabController2 on {prefabPath}");
                return;
            }

            string outDir = $"{LazyTabsRootFolder}/Library";
            EnsureAssetFolder(outDir);

            var refGraph = new RefGraph(root);
            int count = pagesProp.arraySize;
            if (pageRefsProp.arraySize < count) pageRefsProp.arraySize = count;

            var pageParents = new HashSet<Transform>();
            var toDestroy = new List<GameObject>();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < count; i++)
            {
                var pageGo = pagesProp.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                string existingRefGuid = pageRefsProp.GetArrayElementAtIndex(i).FindPropertyRelative("m_AssetGUID")?.stringValue;

                if (pageGo == null)
                {
                    if (!string.IsNullOrEmpty(existingRefGuid))
                    {
                        // Idempotent: already extracted on a previous run.
                        continue;
                    }
                    skipped.Add(new SkippedRow
                    {
                        modalPath = prefabPath,
                        rule = "RuleA",
                        targetName = $"_pages[{i}]",
                        goCount = 0,
                        reason = "null reference and no existing _pageRefs GUID"
                    });
                    continue;
                }

                // If the ONLY inbound ref into this page is a Button.onClick calling CloseModal() on a component inside the page,
                // rewire it to tc2.CloseModal() if TabController2 exposes a public parameterless CloseModal() method.
                var extRefs = refGraph.GetExternalRefs(pageGo.transform, tc2);
                if (extRefs.Count > 0)
                {
                    bool rewired = TryRewireCloseModalRefsToHost(extRefs, tc2);
                    if (rewired)
                    {
                        refGraph = new RefGraph(root);
                        extRefs = refGraph.GetExternalRefs(pageGo.transform, tc2);
                    }
                }

                if (extRefs.Count > 0)
                {
                    var edge = extRefs[0];
                    skipped.Add(new SkippedRow
                    {
                        modalPath = prefabPath,
                        rule = "RuleA",
                        targetName = pageGo.name,
                        goCount = CountTransforms(pageGo.transform),
                        reason = $"inbound external ref: {edge.sourceComp.GetType().Name} on '{GetRelPath(root.transform, edge.sourceComp.transform)}' (.{edge.propPath}) -> '{GetRelPath(root.transform, edge.targetTf)}'"
                    });
                    continue;
                }

                int outCount = refGraph.CountOutboundExternalRefs(pageGo.transform, out string outboundSample);
                string sanitized = SanitizeFileName(pageGo.name);
                if (!usedNames.Add(sanitized))
                {
                    sanitized = $"{sanitized}_{i}";
                    usedNames.Add(sanitized);
                }

                string subPath = $"{outDir}/LibraryTab_{sanitized}.prefab";
                int goCount = CountTransforms(pageGo.transform);

                if (!SaveSubtreeAsPrefab(pageGo, subPath, out string saveErr))
                {
                    errors.Add($"[RuleA] Failed saving {subPath}: {saveErr}");
                    continue;
                }

                string guid = RegisterAddressable(settings, lazyGroup, subPath);
                if (string.IsNullOrEmpty(guid))
                {
                    errors.Add($"[RuleA] Empty GUID for {subPath}");
                    continue;
                }

                var refElem = pageRefsProp.GetArrayElementAtIndex(i);
                var guidProp = refElem.FindPropertyRelative("m_AssetGUID");
                if (guidProp != null) guidProp.stringValue = guid;

                pagesProp.GetArrayElementAtIndex(i).objectReferenceValue = null;
                if (pageGo.transform.parent != null) pageParents.Add(pageGo.transform.parent);
                toDestroy.Add(pageGo);

                row.tabsExtracted++;
                extracted.Add(new ExtractedSubPrefabRow
                {
                    sourceModal = prefabPath,
                    rule = "RuleA (Library2)",
                    subPrefabPath = subPath,
                    guid = guid,
                    goCount = goCount,
                    outboundNote = outCount > 0 ? $"{outCount} outbound ({outboundSample})" : "none"
                });
            }

            if (pageContainerProp != null && pageContainerProp.objectReferenceValue == null)
            {
                pageContainerProp.objectReferenceValue = pageParents.Count > 0 ? pageParents.First() : tc2.transform;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tc2);

            foreach (var go in toDestroy)
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static bool TryRewireCloseModalRefsToHost(List<RefEdge> extRefs, MonoBehaviour host)
        {
            if (host == null || extRefs.Count == 0) return false;
            MethodInfo closeMethod = host.GetType().GetMethod(
                "CloseModal",
                BindingFlags.Instance | BindingFlags.Public,
                null,
                Type.EmptyTypes,
                null);
            if (closeMethod == null) return false;

            foreach (var edge in extRefs)
            {
                if (!(edge.sourceComp is Button btn)) return false;
                if (!edge.propPath.StartsWith("m_OnClick.m_PersistentCalls.m_Calls.", StringComparison.Ordinal)) return false;

                var btnSo = new SerializedObject(btn);
                var callsProp = btnSo.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                if (callsProp == null || !callsProp.isArray) return false;

                bool matchedTarget = false;
                for (int c = 0; c < callsProp.arraySize; c++)
                {
                    var call = callsProp.GetArrayElementAtIndex(c);
                    var methodProp = call.FindPropertyRelative("m_MethodName");
                    var targetProp = call.FindPropertyRelative("m_Target");
                    if (methodProp == null || targetProp == null) continue;
                    if (!string.Equals(methodProp.stringValue, "CloseModal", StringComparison.Ordinal)) return false;
                    matchedTarget = true;
                }
                if (!matchedTarget) return false;
            }

            // All external refs are strictly Button.onClick -> CloseModal(); safe to rewire to host.CloseModal().
            string asmQual = $"{host.GetType().FullName}, {host.GetType().Assembly.GetName().Name}";
            foreach (var edge in extRefs)
            {
                var btn = (Button)edge.sourceComp;
                var btnSo = new SerializedObject(btn);
                var callsProp = btnSo.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                for (int c = 0; c < callsProp.arraySize; c++)
                {
                    var call = callsProp.GetArrayElementAtIndex(c);
                    var methodProp = call.FindPropertyRelative("m_MethodName");
                    if (methodProp == null || !string.Equals(methodProp.stringValue, "CloseModal", StringComparison.Ordinal)) continue;
                    var targetProp = call.FindPropertyRelative("m_Target");
                    var typeProp = call.FindPropertyRelative("m_TargetAssemblyTypeName");
                    if (targetProp != null) targetProp.objectReferenceValue = host;
                    if (typeProp != null && !string.IsNullOrEmpty(asmQual)) typeProp.stringValue = asmQual;
                }
                btnSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(btn);
            }

            return true;
        }

        private static void ApplyRuleBGeneralSetting(
            GameObject root,
            string prefabPath,
            PrefabAuditRow row,
            List<ExtractedSubPrefabRow> extracted,
            List<SkippedRow> skipped,
            List<string> errors)
        {
            var dropdowns = root.GetComponentsInChildren<DropdownSetting>(true);
            if (dropdowns.Length == 0)
            {
                errors.Add($"[RuleB] No DropdownSetting components found on {prefabPath}");
                return;
            }

            var refGraph = new RefGraph(root);
            GameObject sharedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDropdownMenuPath);

            if (sharedPrefab == null)
            {
                foreach (var dd in dropdowns)
                {
                    var so = new SerializedObject(dd);
                    var menuGo = so.FindProperty("dropdownMenu")?.objectReferenceValue as GameObject;
                    var listTf = so.FindProperty("dropdownListTrans")?.objectReferenceValue as Transform;
                    var templateGo = so.FindProperty("dropdownItemTemplate")?.objectReferenceValue as GameObject;
                    if (menuGo == null) continue;

                    if (SaveDropdownMenuPrefab(menuGo, listTf, templateGo, SharedDropdownMenuPath, out string saveErr))
                    {
                        sharedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDropdownMenuPath);
                        extracted.Add(new ExtractedSubPrefabRow
                        {
                            sourceModal = prefabPath,
                            rule = "RuleB (SharedDropdownMenu)",
                            subPrefabPath = SharedDropdownMenuPath,
                            guid = AssetDatabase.AssetPathToGUID(SharedDropdownMenuPath),
                            goCount = CountTransforms(menuGo.transform),
                            outboundNote = "direct prefab ref"
                        });
                        break;
                    }
                    else
                    {
                        errors.Add($"[RuleB] Failed saving {SharedDropdownMenuPath}: {saveErr}");
                    }
                }
            }

            if (sharedPrefab == null)
            {
                errors.Add($"[RuleB] SharedDropdownMenu.prefab unavailable on {prefabPath}");
                return;
            }

            var menusToDestroy = new List<GameObject>();
            var standaloneTemplatesToDestroy = new HashSet<GameObject>();

            foreach (var dd in dropdowns)
            {
                var so = new SerializedObject(dd);
                var prefabProp = so.FindProperty("dropdownMenuPrefab");
                var parentProp = so.FindProperty("dropdownMenuParent");
                var menuProp = so.FindProperty("dropdownMenu");
                var listProp = so.FindProperty("dropdownListTrans");
                var templateProp = so.FindProperty("dropdownItemTemplate");

                if (prefabProp == null || parentProp == null)
                {
                    errors.Add($"[RuleB] dropdownMenuPrefab/dropdownMenuParent missing on DropdownSetting '{dd.name}'");
                    continue;
                }

                var menuGo = menuProp?.objectReferenceValue as GameObject;
                if (menuGo == null)
                {
                    // Idempotent: already converted. Ensure prefab ref is intact.
                    if (prefabProp.objectReferenceValue == null)
                    {
                        prefabProp.objectReferenceValue = sharedPrefab;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(dd);
                    }
                    continue;
                }

                if (refGraph.HasExternalRefs(menuGo.transform, out string inbound, dd))
                {
                    skipped.Add(new SkippedRow
                    {
                        modalPath = prefabPath,
                        rule = "RuleB",
                        targetName = GetRelPath(root.transform, menuGo.transform),
                        goCount = CountTransforms(menuGo.transform),
                        reason = $"inbound external ref: {inbound}"
                    });
                    continue;
                }

                var templateGo = templateProp?.objectReferenceValue as GameObject;
                Transform menuParent = menuGo.transform.parent != null ? menuGo.transform.parent : dd.transform;

                prefabProp.objectReferenceValue = sharedPrefab;
                parentProp.objectReferenceValue = menuParent;
                menuProp.objectReferenceValue = null;
                if (listProp != null) listProp.objectReferenceValue = null;
                if (templateProp != null)
                {
                    if (templateGo != null && (templateGo == menuGo || templateGo.transform.IsChildOf(menuGo.transform)))
                    {
                        templateProp.objectReferenceValue = null;
                    }
                    else if (templateGo != null && !refGraph.HasExternalRefs(templateGo.transform, out _, dropdowns))
                    {
                        templateProp.objectReferenceValue = null;
                        standaloneTemplatesToDestroy.Add(templateGo);
                    }
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(dd);
                menusToDestroy.Add(menuGo);
                row.dropdownsConverted++;
            }

            foreach (var go in menusToDestroy)
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
            foreach (var tmpl in standaloneTemplatesToDestroy)
            {
                if (tmpl != null) UnityEngine.Object.DestroyImmediate(tmpl);
            }
        }

        private static bool SaveDropdownMenuPrefab(
            GameObject menuGo,
            Transform listTf,
            GameObject templateGo,
            string outPath,
            out string error)
        {
            EnsureAssetFolder(Path.GetDirectoryName(outPath)?.Replace('\\', '/'));
            GameObject tempCopy = null;
            try
            {
                tempCopy = UnityEngine.Object.Instantiate(menuGo);
                tempCopy.name = Path.GetFileNameWithoutExtension(outPath);
                tempCopy.SetActive(true);

                if (PrefabUtility.IsPartOfPrefabInstance(tempCopy))
                {
                    PrefabUtility.UnpackPrefabInstance(tempCopy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }

                bool templateInside = templateGo != null && (templateGo == menuGo || templateGo.transform.IsChildOf(menuGo.transform));
                if (templateInside)
                {
                    string relTemplatePath = GetRelPath(menuGo.transform, templateGo.transform);
                    var copyTemplate = tempCopy.transform.Find(relTemplatePath);
                    if (copyTemplate != null)
                    {
                        copyTemplate.gameObject.SetActive(false);
                    }
                }
                else if (templateGo != null)
                {
                    Transform targetParent = tempCopy.transform;
                    if (listTf != null && listTf.IsChildOf(menuGo.transform))
                    {
                        string relListPath = GetRelPath(menuGo.transform, listTf);
                        var found = tempCopy.transform.Find(relListPath);
                        if (found != null) targetParent = found;
                    }
                    else
                    {
                        var foundContent = FindChildByNameRecursive(tempCopy.transform, "Content");
                        if (foundContent != null) targetParent = foundContent;
                    }

                    var tmplCopy = UnityEngine.Object.Instantiate(templateGo, targetParent, false);
                    tmplCopy.name = templateGo.name;
                    tmplCopy.SetActive(false);
                }

                var saved = PrefabUtility.SaveAsPrefabAsset(tempCopy, outPath, out bool ok);
                error = ok && saved != null ? null : "SaveAsPrefabAsset returned false";
                return ok && saved != null;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (tempCopy != null) UnityEngine.Object.DestroyImmediate(tempCopy);
            }
        }

        private static void ApplyRuleCHeaderControllerTabs(
            GameObject root,
            string prefabPath,
            AddressableAssetSettings settings,
            AddressableAssetGroup lazyGroup,
            PrefabAuditRow row,
            List<ExtractedSubPrefabRow> extracted,
            List<SkippedRow> skipped,
            List<string> errors)
        {
            var controllers = root.GetComponentsInChildren<HeaderController>(true);
            if (controllers.Length == 0) return;

            string modalSanitized = SanitizeFileName(Path.GetFileNameWithoutExtension(prefabPath));
            var usedOutPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var hc in controllers)
            {
                if (hc == null) continue;
                var so = new SerializedObject(hc);
                var tabsProp = so.FindProperty("tabs");
                var lazyParentProp = so.FindProperty("LazyContentParent");
                if (tabsProp == null || !tabsProp.isArray || tabsProp.arraySize < 2) continue;

                var refGraph = new RefGraph(root);
                var toDestroy = new List<GameObject>();
                var seenTabGos = new HashSet<GameObject>();
                bool hcChanged = false;

                for (int i = 0; i < tabsProp.arraySize; i++)
                {
                    var elem = tabsProp.GetArrayElementAtIndex(i);
                    var contentTabProp = elem.FindPropertyRelative("ContentTab");
                    var contentTabRefProp = elem.FindPropertyRelative("ContentTabRef");
                    if (contentTabProp == null) continue;

                    if (contentTabRefProp == null)
                    {
                        errors.Add($"[RuleC] ButtonTab.ContentTabRef missing on {prefabPath}");
                        break;
                    }

                    var tabGo = contentTabProp.objectReferenceValue as GameObject;
                    if (tabGo == null) continue;
                    if (!seenTabGos.Add(tabGo)) continue;

                    int goCount = CountTransforms(tabGo.transform);
                    if (goCount < 15)
                    {
                        skipped.Add(new SkippedRow
                        {
                            modalPath = prefabPath,
                            rule = "RuleC",
                            targetName = $"tabs[{i}]:{tabGo.name}",
                            goCount = goCount,
                            reason = "< 15 GameObjects"
                        });
                        continue;
                    }

                    if (tabGo == root || hc.transform == tabGo.transform || hc.transform.IsChildOf(tabGo.transform))
                    {
                        skipped.Add(new SkippedRow
                        {
                            modalPath = prefabPath,
                            rule = "RuleC",
                            targetName = $"tabs[{i}]:{tabGo.name}",
                            goCount = goCount,
                            reason = "contains HeaderController or is modal root"
                        });
                        continue;
                    }

                    // Strict nested-prefab guard: Unity refuses saving any GO that is part of a nested prefab instance.
                    if (PrefabUtility.IsPartOfPrefabInstance(tabGo))
                    {
                        skipped.Add(new SkippedRow
                        {
                            modalPath = prefabPath,
                            rule = "RuleC",
                            targetName = $"tabs[{i}]:{tabGo.name}",
                            goCount = goCount,
                            reason = "part of nested prefab instance"
                        });
                        continue;
                    }

                    if (refGraph.HasExternalRefs(tabGo.transform, out string inbound, hc))
                    {
                        skipped.Add(new SkippedRow
                        {
                            modalPath = prefabPath,
                            rule = "RuleC",
                            targetName = $"tabs[{i}]:{tabGo.name}",
                            goCount = goCount,
                            reason = $"inbound external ref: {inbound}"
                        });
                        continue;
                    }

                    int outCount = refGraph.CountOutboundExternalRefs(tabGo.transform, out string outboundSample);
                    if (outCount > 0)
                    {
                        skipped.Add(new SkippedRow
                        {
                            modalPath = prefabPath,
                            rule = "RuleC",
                            targetName = $"tabs[{i}]:{tabGo.name}",
                            goCount = goCount,
                            reason = $"{outCount} outbound external ref(s): {outboundSample}"
                        });
                        continue;
                    }

                    string outDir = $"{LazyTabsRootFolder}/{modalSanitized}";
                    EnsureAssetFolder(outDir);
                    string tabSanitized = SanitizeFileName(tabGo.name);
                    string outPath = $"{outDir}/Tab_{i}_{tabSanitized}.prefab";
                    int suffix = 1;
                    while (!usedOutPaths.Add(outPath))
                    {
                        outPath = $"{outDir}/Tab_{i}_{tabSanitized}_{suffix++}.prefab";
                    }

                    if (!SaveSubtreeAsPrefab(tabGo, outPath, out string saveErr))
                    {
                        errors.Add($"[RuleC] Failed saving {outPath}: {saveErr}");
                        continue;
                    }

                    string guid = RegisterAddressable(settings, lazyGroup, outPath);
                    if (string.IsNullOrEmpty(guid))
                    {
                        errors.Add($"[RuleC] Empty GUID for {outPath}");
                        continue;
                    }

                    var guidProp = contentTabRefProp.FindPropertyRelative("m_AssetGUID");
                    if (guidProp != null) guidProp.stringValue = guid;
                    if (lazyParentProp != null && lazyParentProp.objectReferenceValue == null && tabGo.transform.parent != null)
                    {
                        lazyParentProp.objectReferenceValue = tabGo.transform.parent;
                    }
                    contentTabProp.objectReferenceValue = null;
                    toDestroy.Add(tabGo);
                    hcChanged = true;
                    row.tabsExtracted++;

                    extracted.Add(new ExtractedSubPrefabRow
                    {
                        sourceModal = prefabPath,
                        rule = "RuleC (HeaderController)",
                        subPrefabPath = outPath,
                        guid = guid,
                        goCount = goCount,
                        outboundNote = "none"
                    });
                }

                if (hcChanged)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(hc);
                    foreach (var go in toDestroy)
                    {
                        if (go != null) UnityEngine.Object.DestroyImmediate(go);
                    }
                }
            }
        }

        private static void ApplyRuleDDeadInactiveCleanup(
            GameObject root,
            string prefabPath,
            PrefabAuditRow row,
            List<DeadRemovedRow> deadRemoved)
        {
            bool isCivicCentre = prefabPath.IndexOf("CivicCentre", StringComparison.OrdinalIgnoreCase) >= 0;
            var refGraph = new RefGraph(root);
            var toDestroy = new List<(GameObject go, string relPath, int count)>();
            CollectDeadSubtreesTopDown(root.transform, root.transform, isCivicCentre, refGraph, toDestroy);

            foreach (var item in toDestroy)
            {
                if (item.go == null) continue;
                UnityEngine.Object.DestroyImmediate(item.go);
                row.deadGosRemoved += item.count;
                deadRemoved.Add(new DeadRemovedRow
                {
                    modalPath = prefabPath,
                    relPath = item.relPath,
                    goCount = item.count
                });
            }
        }

        private static void CollectDeadSubtreesTopDown(
            Transform node,
            Transform root,
            bool isCivicCentre,
            RefGraph refGraph,
            List<(GameObject go, string relPath, int count)> toDestroy)
        {
            for (int i = 0; i < node.childCount; i++)
            {
                var child = node.GetChild(i);
                var go = child.gameObject;

                if (!go.activeSelf)
                {
                    int goCount = CountTransforms(child);
                    bool isExplicitDeprecated = string.Equals(go.name.Trim(), "DEPRECATED", StringComparison.OrdinalIgnoreCase);
                    bool isCivicDeadScrollView = isCivicCentre &&
                                                 string.Equals(go.name.Trim(), "Scroll View", StringComparison.OrdinalIgnoreCase) &&
                                                 goCount >= 50;

                    if (goCount >= 5 &&
                        (isExplicitDeprecated || isCivicDeadScrollView) &&
                        !HasDropdownAncestor(child) &&
                        !refGraph.HasExternalRefs(child, out _))
                    {
                        toDestroy.Add((go, GetRelPath(root, child), goCount));
                    }
                    else if (goCount >= 5 &&
                             !DeadSkipNameRegex.IsMatch(go.name) &&
                             !HasDropdownAncestor(child) &&
                             !refGraph.HasExternalRefs(child, out _))
                    {
                        // Conservative safety rule: only remove verified DEPRECATED or CivicCentre legacy Scroll View.
                        // Other unreferenced inactive subtrees are intentionally preserved to avoid breaking dynamic/cross-prefab lookups.
                    }
                    continue;
                }

                CollectDeadSubtreesTopDown(child, root, isCivicCentre, refGraph, toDestroy);
            }
        }

        private static bool HasDropdownAncestor(Transform tf)
        {
            var cur = tf.parent;
            int depth = 0;
            while (cur != null && depth < 3)
            {
                if (cur.GetComponent<Dropdown>() != null ||
                    cur.GetComponent<TMP_Dropdown>() != null ||
                    cur.GetComponent<DropdownSetting>() != null)
                {
                    return true;
                }
                cur = cur.parent;
                depth++;
            }
            return false;
        }

        private static readonly Regex FullStretchBlockerRegex = new Regex(
            @"(bg|overlay|backdrop|dim|blocker|mask|black)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static bool IsFullStretchBlocker(Graphic g)
        {
            if (g == null || !(g.transform is RectTransform rt)) return false;
            return rt.anchorMin == Vector2.zero &&
                   rt.anchorMax == Vector2.one &&
                   FullStretchBlockerRegex.IsMatch(g.gameObject.name);
        }

        private static void ApplyRuleERaycastCleanup(GameObject root, PrefabAuditRow row)
        {
            var protectedGraphics = new HashSet<Graphic>();

            foreach (var sel in root.GetComponentsInChildren<Selectable>(true))
            {
                if (sel == null) continue;
                if (sel.targetGraphic != null)
                {
                    protectedGraphics.Add(sel.targetGraphic);
                }
                else
                {
                    // Buttons/Selectables with null targetGraphic depend on raycastable graphics on self or children.
                    foreach (var img in sel.GetComponentsInChildren<Image>(true))
                    {
                        if (img != null) protectedGraphics.Add(img);
                    }
                }
            }

            foreach (var mask in root.GetComponentsInChildren<Mask>(true))
            {
                if (mask == null) continue;
                var g = mask.GetComponent<Graphic>();
                if (g != null) protectedGraphics.Add(g);
            }

            foreach (var rectMask in root.GetComponentsInChildren<RectMask2D>(true))
            {
                if (rectMask == null) continue;
                var g = rectMask.GetComponent<Graphic>();
                if (g != null) protectedGraphics.Add(g);
            }

            foreach (var sr in root.GetComponentsInChildren<ScrollRect>(true))
            {
                if (sr == null) continue;
                var g = sr.GetComponent<Graphic>();
                if (g != null) protectedGraphics.Add(g);
                if (sr.viewport != null)
                {
                    var vg = sr.viewport.GetComponent<Graphic>();
                    if (vg != null) protectedGraphics.Add(vg);
                }
            }

            var graphics = root.GetComponentsInChildren<Graphic>(true);
            foreach (var g in graphics)
            {
                if (g == null || !g.raycastTarget) continue;
                if (!(g is Image) && !(g is TMP_Text)) continue;
                if (protectedGraphics.Contains(g)) continue;
                if (IsFullStretchBlocker(g)) continue;
                if (IsProtectedByInteractiveHierarchy(g.transform, root.transform)) continue;

                g.raycastTarget = false;
                EditorUtility.SetDirty(g);
                row.raycastsDisabled++;
            }
        }

        [MenuItem("Tools/HaremSeeker/Repair Button Raycasts")]
        public static void RepairButtonRaycasts()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var modalBaseScenePaths = settings != null
                ? GetGroupAssetPaths(settings, ModalBaseSceneGroupName)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var allPaths = new HashSet<string>(CollectTargetPrefabs(modalBaseScenePaths), StringComparer.OrdinalIgnoreCase);
            allPaths.Add("Assets/Prefabs/GameModeModal.prefab");
            foreach (var lp in CollectExistingLazyTabPrefabs()) allPaths.Add(lp);
            if (File.Exists(Path.GetFullPath(SharedDropdownMenuPath))) allPaths.Add(SharedDropdownMenuPath);

            int scanned = 0;
            int modified = 0;
            int restoredGraphics = 0;
            int skippedMissing = 0;

            foreach (var path in allPaths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(Path.GetFullPath(path))) continue;
                scanned++;
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    if (root == null) continue;
                    if (CountMissingScripts(root) > 0)
                    {
                        skippedMissing++;
                        continue;
                    }

                    int fixedHere = 0;

                    // 1. Restore raycastTarget = true on every Selectable.targetGraphic and on Buttons with null targetGraphic.
                    foreach (var sel in root.GetComponentsInChildren<Selectable>(true))
                    {
                        if (sel == null) continue;
                        if (sel.targetGraphic != null)
                        {
                            if (!sel.targetGraphic.raycastTarget)
                            {
                                sel.targetGraphic.raycastTarget = true;
                                EditorUtility.SetDirty(sel.targetGraphic);
                                fixedHere++;
                            }
                        }
                        else if (sel is Button)
                        {
                            var ownImg = sel.GetComponent<Image>();
                            if (ownImg != null && !ownImg.raycastTarget)
                            {
                                ownImg.raycastTarget = true;
                                EditorUtility.SetDirty(ownImg);
                                fixedHere++;
                            }
                            for (int c = 0; c < sel.transform.childCount; c++)
                            {
                                var child = sel.transform.GetChild(c);
                                var childImg = child.GetComponent<Image>();
                                if (childImg != null && !childImg.raycastTarget)
                                {
                                    childImg.raycastTarget = true;
                                    EditorUtility.SetDirty(childImg);
                                    fixedHere++;
                                }
                            }
                        }
                    }

                    // 2. Restore raycastTarget = true on GameModeModal.prefab's full-screen BG Image so clicks never leak to BaseScene.
                    if (string.Equals(path.Replace('\\', '/'), "Assets/Prefabs/GameModeModal.prefab", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var img in root.GetComponentsInChildren<Image>(true))
                        {
                            if (img != null && string.Equals(img.gameObject.name, "BG", StringComparison.OrdinalIgnoreCase) && !img.raycastTarget)
                            {
                                img.raycastTarget = true;
                                EditorUtility.SetDirty(img);
                                fixedHere++;
                            }
                        }
                    }

                    if (fixedHere > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                        if (saved)
                        {
                            modified++;
                            restoredGraphics += fixedHere;
                            Debug.Log($"[REPAIR-RAYCAST] {path}: restored {fixedHere} graphic(s)");
                        }
                        else
                        {
                            Debug.LogWarning($"[REPAIR-RAYCAST] Failed to save {path}");
                        }
                    }
                }
                finally
                {
                    if (root != null) PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[REPAIR-RAYCAST] Done. Scanned={scanned}, Modified={modified}, RestoredGraphics={restoredGraphics}, SkippedMissingScripts={skippedMissing}");
        }

        private static bool IsProtectedByInteractiveHierarchy(Transform tf, Transform root)
        {
            var cur = tf;
            while (cur != null)
            {
                if (HasInteractiveComponent(cur.gameObject)) return true;
                if (cur == root || cur.GetComponent<Canvas>() != null) break;
                cur = cur.parent;
            }
            return false;
        }

        private static bool HasInteractiveComponent(GameObject go)
        {
            if (go.GetComponent<Selectable>() != null ||
                go.GetComponent<EventTrigger>() != null ||
                go.GetComponent<ModalBackdrop>() != null ||
                go.GetComponent<ClickOutsideDetector>() != null ||
                go.GetComponent<ButtonBehavior>() != null ||
                go.GetComponent<TabItemController>() != null ||
                go.GetComponent<ScrollRect>() != null ||
                go.GetComponent<TMP_InputField>() != null)
            {
                return true;
            }

            var behaviours = go.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                var b = behaviours[i];
                if (b == null) continue;
                var t = b.GetType();
                for (int j = 0; j < InteractiveHandlerInterfaces.Length; j++)
                {
                    if (InteractiveHandlerInterfaces[j].IsAssignableFrom(t)) return true;
                }
            }

            return false;
        }

        private static bool SaveSubtreeAsPrefab(GameObject subtreeGo, string outPath, out string error)
        {
            EnsureAssetFolder(Path.GetDirectoryName(outPath)?.Replace('\\', '/'));
            bool wasActive = subtreeGo.activeSelf;
            GameObject tempCopy = null;
            try
            {
                subtreeGo.SetActive(true);
                var saved = PrefabUtility.SaveAsPrefabAsset(subtreeGo, outPath, out bool ok);
                if (ok && saved != null)
                {
                    error = null;
                    return true;
                }

                tempCopy = UnityEngine.Object.Instantiate(subtreeGo);
                tempCopy.name = Path.GetFileNameWithoutExtension(outPath);
                tempCopy.SetActive(true);
                if (PrefabUtility.IsPartOfPrefabInstance(tempCopy))
                {
                    PrefabUtility.UnpackPrefabInstance(tempCopy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }

                saved = PrefabUtility.SaveAsPrefabAsset(tempCopy, outPath, out ok);
                error = ok && saved != null ? null : "SaveAsPrefabAsset fallback returned false";
                return ok && saved != null;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                subtreeGo.SetActive(wasActive);
                if (tempCopy != null) UnityEngine.Object.DestroyImmediate(tempCopy);
            }
        }

        private static AddressableAssetGroup GetOrCreatePackSeparatelyGroup(AddressableAssetSettings settings, string groupName)
        {
            var group = settings.FindGroup(groupName);
            if (group == null)
            {
                group = settings.CreateGroup(
                    groupName,
                    false,
                    false,
                    true,
                    null,
                    typeof(BundledAssetGroupSchema),
                    typeof(ContentUpdateGroupSchema));
            }

            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (schema == null) schema = group.AddSchema<BundledAssetGroupSchema>();
            if (schema.BundleMode != BundledAssetGroupSchema.BundlePackingMode.PackSeparately)
            {
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
                EditorUtility.SetDirty(schema);
                EditorUtility.SetDirty(group);
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaModified, group, true, true);
            }
            return group;
        }

        private static string RegisterAddressable(AddressableAssetSettings settings, AddressableAssetGroup group, string assetPath)
        {
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid))
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                guid = AssetDatabase.AssetPathToGUID(assetPath);
            }
            if (string.IsNullOrEmpty(guid)) return null;

            var entry = settings.CreateOrMoveEntry(guid, group, false, false);
            if (entry == null) return null;
            entry.SetAddress(assetPath, false);
            EditorUtility.SetDirty(group);
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true, true);
            return guid;
        }

        private static HashSet<string> GetGroupAssetPaths(AddressableAssetSettings settings, string groupName)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var group = settings.FindGroup(groupName);
            if (group == null) return result;
            foreach (var entry in group.entries)
            {
                if (entry == null) continue;
                string p = AssetDatabase.GUIDToAssetPath(entry.guid);
                if (!string.IsNullOrEmpty(p)) result.Add(p.Replace('\\', '/'));
            }
            return result;
        }

        private static List<string> CollectTargetPrefabs(HashSet<string> modalBaseScenePaths)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();

            foreach (var p in modalBaseScenePaths)
            {
                if (p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) && seen.Add(p))
                {
                    list.Add(p);
                }
            }

            var validFolders = ScanFolders.Where(AssetDatabase.IsValidFolder).ToArray();
            if (validFolders.Length > 0)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", validFolders))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid)?.Replace('\\', '/');
                    if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                    if (path.StartsWith(LazyTabsRootFolder, StringComparison.OrdinalIgnoreCase)) continue;

                    string full = Path.GetFullPath(path);
                    if (!File.Exists(full)) continue;
                    if (new FileInfo(full).Length < MinPrefabSizeBytes) continue;

                    if (seen.Add(path)) list.Add(path);
                }
            }

            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        private static List<string> CollectExistingLazyTabPrefabs()
        {
            var list = new List<string>();
            if (!AssetDatabase.IsValidFolder(LazyTabsRootFolder)) return list;

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { LazyTabsRootFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid)?.Replace('\\', '/');
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(path, SharedDropdownMenuPath, StringComparison.OrdinalIgnoreCase)) continue;
                list.Add(path);
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        private static void WriteMarkdownReport(
            List<PrefabAuditRow> rows,
            List<ExtractedSubPrefabRow> extracted,
            List<SkippedRow> skipped,
            List<DeadRemovedRow> deadRemoved,
            List<AddressableAssetEntry> lazyEntries,
            List<string> warnings,
            List<string> errors,
            int verifiedMissingScriptsTotal,
            int brokenAddressableGuids)
        {
            string dir = Path.GetDirectoryName(ReportPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var sb = new StringBuilder();
            long totalBeforeBytes = rows.Sum(r => r.beforeBytes);
            long totalAfterBytes = rows.Sum(r => r.afterBytes);
            int totalBeforeGos = rows.Sum(r => r.beforeGoCount);
            int totalAfterGos = rows.Sum(r => r.afterGoCount);

            sb.AppendLine("# 08 — UI Prefab Modularization Audit");
            sb.AppendLine();
            sb.AppendLine($"- Generated: `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`");
            sb.AppendLine($"- Unity: `{Application.unityVersion}`");
            sb.AppendLine($"- Target Prefabs Audited: **{rows.Count}** (modified: **{rows.Count(r => r.modified && r.savedOk)}**)");
            sb.AppendLine($"- Total Inline Prefab Size: **{totalBeforeBytes / (1024f * 1024f):F2} MB -> {totalAfterBytes / (1024f * 1024f):F2} MB**");
            sb.AppendLine($"- Total Inline GameObjects: **{totalBeforeGos:N0} -> {totalAfterGos:N0}** (`{totalAfterGos - totalBeforeGos:+#;-#;0}`)");
            sb.AppendLine($"- Extracted Sub-Prefabs: **{extracted.Count}** (`ModalLazyTabs` group entries: **{lazyEntries.Count}**, `PackSeparately`)");
            sb.AppendLine($"- Dropdowns Converted to Dynamic Prefab: **{rows.Sum(r => r.dropdownsConverted)}**");
            sb.AppendLine($"- Dead Inactive GameObjects Removed: **{rows.Sum(r => r.deadGosRemoved):N0}** ({deadRemoved.Count} subtrees)");
            sb.AppendLine($"- Unnecessary `raycastTarget`s Disabled: **{rows.Sum(r => r.raycastsDisabled):N0}**");
            sb.AppendLine($"- Missing Scripts (modified prefabs re-open check): **{verifiedMissingScriptsTotal}**");
            sb.AppendLine($"- Broken `ModalLazyTabs` Addressable GUIDs: **{brokenAddressableGuids}**");
            sb.AppendLine($"- Warnings: **{warnings.Count}**");
            sb.AppendLine($"- Errors: **{errors.Count}**");
            sb.AppendLine();

            if (warnings.Count > 0)
            {
                sb.AppendLine("## Warnings (Skipped Saves With Pre-Existing Missing Scripts)");
                sb.AppendLine();
                foreach (var w in warnings) sb.AppendLine($"- `{w}`");
                sb.AppendLine();
            }

            if (errors.Count > 0)
            {
                sb.AppendLine("## Errors");
                sb.AppendLine();
                foreach (var err in errors) sb.AppendLine($"- `{err}`");
                sb.AppendLine();
            }

            sb.AppendLine("## Before / After Summary Table");
            sb.AppendLine();
            sb.AppendLine("| Prefab | BaseScene | Nested | Size KB (Before→After) | GOs (Before→After) | Tabs Ext. | DD Conv. | Dead GOs | Raycasts Off | Missing (B→A) | Notes |");
            sb.AppendLine("| --- | :---: | :---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: | --- |");
            foreach (var r in rows.OrderByDescending(x => x.beforeBytes))
            {
                sb.AppendLine(
                    $"| `{r.path}` | {(r.inModalBaseScene ? "Yes" : "No")} | {(r.isNestedInOtherPrefab ? "Yes" : "No")} | " +
                    $"{r.beforeBytes / 1024f:F0} → {r.afterBytes / 1024f:F0} | " +
                    $"{r.beforeGoCount} → {r.afterGoCount} | " +
                    $"{r.tabsExtracted} | {r.dropdownsConverted} | {r.deadGosRemoved} | {r.raycastsDisabled} | " +
                    $"{r.beforeMissingScripts} → {r.afterMissingScripts} | {EscapePipe(r.notes)} |");
            }
            sb.AppendLine();

            sb.AppendLine("## Extracted Sub-Prefabs");
            sb.AppendLine();
            if (extracted.Count == 0)
            {
                sb.AppendLine("_None extracted on this run._");
            }
            else
            {
                sb.AppendLine("| Rule | Source Modal | Extracted Prefab | GOs | Size KB | GUID | Outbound Refs |");
                sb.AppendLine("| --- | --- | --- | ---: | ---: | --- | --- |");
                foreach (var e in extracted)
                {
                    sb.AppendLine($"| {e.rule} | `{e.sourceModal}` | `{e.subPrefabPath}` | {e.goCount} | {e.bytes / 1024f:F1} | `{e.guid}` | {EscapePipe(e.outboundNote)} |");
                }
            }
            sb.AppendLine();

            sb.AppendLine("## Dead Inactive Subtrees Removed (Rule D)");
            sb.AppendLine();
            if (deadRemoved.Count == 0)
            {
                sb.AppendLine("_None removed on this run._");
            }
            else
            {
                sb.AppendLine("| Prefab | Subtree Path | GOs Removed |");
                sb.AppendLine("| --- | --- | ---: |");
                foreach (var d in deadRemoved.OrderByDescending(x => x.goCount))
                {
                    sb.AppendLine($"| `{d.modalPath}` | `{d.relPath}` | {d.goCount} |");
                }
            }
            sb.AppendLine();

            sb.AppendLine("## Skipped Extraction Candidates (with Reason)");
            sb.AppendLine();
            if (skipped.Count == 0)
            {
                sb.AppendLine("_None skipped._");
            }
            else
            {
                sb.AppendLine("| Rule | Prefab | Target | GOs | Reason |");
                sb.AppendLine("| --- | --- | --- | ---: | --- |");
                foreach (var s in skipped.OrderByDescending(x => x.goCount))
                {
                    sb.AppendLine($"| {s.rule} | `{s.modalPath}` | `{s.targetName}` | {s.goCount} | {EscapePipe(s.reason)} |");
                }
            }
            sb.AppendLine();

            sb.AppendLine("## Addressables `ModalLazyTabs` Inventory");
            sb.AppendLine();
            if (lazyEntries.Count == 0)
            {
                sb.AppendLine("_Empty._");
            }
            else
            {
                sb.AppendLine("| Address | GUID | Exists | Size KB |");
                sb.AppendLine("| --- | --- | :---: | ---: |");
                foreach (var entry in lazyEntries.OrderBy(e => e?.address ?? string.Empty))
                {
                    if (entry == null) continue;
                    string resolved = AssetDatabase.GUIDToAssetPath(entry.guid);
                    string full = string.IsNullOrEmpty(resolved) ? null : Path.GetFullPath(resolved);
                    bool exists = full != null && File.Exists(full);
                    float kb = exists ? new FileInfo(full).Length / 1024f : 0f;
                    sb.AppendLine($"| `{entry.address}` | `{entry.guid}` | {(exists ? "Yes" : "NO")} | {kb:F1} |");
                }
            }

            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        }

        private static int CountTransforms(Transform tf)
        {
            return tf.GetComponentsInChildren<Transform>(true).Length;
        }

        private static int CountMissingScripts(GameObject root)
        {
            int missing = 0;
            var comps = root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) missing++;
            }
            return missing;
        }

        private static Transform FindChildByNameRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (string.Equals(c.name, name, StringComparison.OrdinalIgnoreCase)) return c;
                var nested = FindChildByNameRecursive(c, name);
                if (nested != null) return nested;
            }
            return null;
        }

        private static string GetRelPath(Transform root, Transform node)
        {
            if (node == null) return "<null>";
            if (node == root) return node.name;
            var stack = new Stack<string>();
            var cur = node;
            while (cur != null && cur != root)
            {
                stack.Push(cur.name);
                cur = cur.parent;
            }
            return string.Join("/", stack);
        }

        private static string SanitizeFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Unnamed";
            string s = SanitizeRegex.Replace(raw.Trim(), "_").Trim('_');
            return string.IsNullOrEmpty(s) ? "Unnamed" : s;
        }

        private static string EscapePipe(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }

        private static string ToAssetPath(string fullPath, string projectRoot)
        {
            string normFull = fullPath.Replace('\\', '/');
            string normRoot = projectRoot.Replace('\\', '/').TrimEnd('/') + "/";
            if (normFull.StartsWith(normRoot, StringComparison.OrdinalIgnoreCase))
            {
                return normFull.Substring(normRoot.Length);
            }
            return normFull;
        }

        private static void EnsureAssetFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath)) return;
            string norm = folderPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(norm)) return;

            string[] parts = norm.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
