using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class UiPrefabModularizationTests
    {
        private const string Library2PrefabPath = "Assets/NewLibrary/Frame Popup - Library2.prefab";
        private const string GeneralSettingPrefabPath = "Assets/Prefabs/Modals/Setting/Modal GeneralSetting (new UI).prefab";
        private const string CivicCentrePrefabPath = "Assets/Prefabs/Modals/BaseBuildingSystem/CivicCentre/CivicCentreModal(Mobile).prefab";
        private const string LazyTabsRootDir = "Assets/Prefabs/Modals/LazyTabs";

        private static string AssetGroupsDir => Path.Combine(Application.dataPath, "AddressableAssetsData", "AssetGroups");
        private static string ModalBaseSceneGroupPath => Path.Combine(AssetGroupsDir, "ModalBaseScene.asset");
        private static string ModalLazyTabsGroupPath => Path.Combine(AssetGroupsDir, "ModalLazyTabs.asset");
        private static string ModalLazyTabsSchemaPath => Path.Combine(AssetGroupsDir, "Schemas", "ModalLazyTabs_BundledAssetGroupSchema.asset");

        private static void InspectPrefab(string assetPath, out int gameObjectCount, out int missingScriptCount, Action<GameObject> extraCheck = null)
        {
            Assert.IsTrue(File.Exists(Path.GetFullPath(assetPath)), $"Prefab missing on disk: {assetPath}");
            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(assetPath);
                Assert.IsNotNull(root, $"Failed to load prefab contents: {assetPath}");

                var transforms = root.GetComponentsInChildren<Transform>(true);
                gameObjectCount = transforms.Length;

                missingScriptCount = 0;
                for (var i = 0; i < transforms.Length; i++)
                {
                    var comps = transforms[i].GetComponents<Component>();
                    for (var j = 0; j < comps.Length; j++)
                    {
                        if (comps[j] == null)
                        {
                            missingScriptCount++;
                        }
                    }
                }

                extraCheck?.Invoke(root);
            }
            finally
            {
                if (root != null)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static List<(string Guid, string Address)> ReadAddressablesGroupEntries(string groupAssetPath)
        {
            Assert.IsTrue(File.Exists(groupAssetPath), $"Expected Addressables group asset: {groupAssetPath}");
            var text = File.ReadAllText(groupAssetPath);
            var results = new List<(string Guid, string Address)>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var entryMatches = Regex.Matches(
                text,
                @"-\s*m_GUID:\s*([0-9a-f]{32})\s*(?:\r?\n\s+m_Address:\s*([^\r\n]+))?",
                RegexOptions.IgnoreCase);

            foreach (System.Text.RegularExpressions.Match match in entryMatches)
            {
                var guid = match.Groups[1].Value.Trim();
                var address = match.Groups[2].Success ? match.Groups[2].Value.Trim() : string.Empty;
                Assert.IsTrue(seen.Add(guid), $"Duplicate m_GUID '{guid}' found in {Path.GetFileName(groupAssetPath)}.");
                results.Add((guid, address));
            }

            return results;
        }

        [Test]
        public void Library2_IsModularized_With7LazyAddressablePages()
        {
            var resolvedPaths = new List<string>();
            InspectPrefab(Library2PrefabPath, out var goCount, out var missingCount, root =>
            {
                var tabCtrl = root.GetComponentInChildren<TabController2>(true);
                Assert.IsNotNull(tabCtrl, "TabController2 component missing in Frame Popup - Library2.prefab.");

                var so = new SerializedObject(tabCtrl);
                var pageRefsProp = so.FindProperty("_pageRefs");
                Assert.IsNotNull(pageRefsProp, "TabController2._pageRefs serialized property is missing.");
                Assert.AreEqual(7, pageRefsProp.arraySize, "Expected exactly 7 lazy page AssetReferences in TabController2._pageRefs.");

                for (var i = 0; i < pageRefsProp.arraySize; i++)
                {
                    var elem = pageRefsProp.GetArrayElementAtIndex(i);
                    var guidProp = elem.FindPropertyRelative("m_AssetGUID");
                    Assert.IsNotNull(guidProp, $"_pageRefs[{i}] missing m_AssetGUID sub-property.");
                    var guid = guidProp.stringValue;
                    Assert.IsFalse(string.IsNullOrEmpty(guid), $"_pageRefs[{i}] has an empty m_AssetGUID.");

                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    Assert.IsFalse(string.IsNullOrEmpty(path), $"_pageRefs[{i}] GUID '{guid}' did not resolve to an asset path.");
                    Assert.IsTrue(File.Exists(Path.GetFullPath(path)), $"_pageRefs[{i}] target prefab missing on disk: {path}");
                    resolvedPaths.Add(path);
                }
            });

            Assert.LessOrEqual(goCount, 75, $"Expected Library2 inline GO count <= 75 after modularization, got {goCount}.");
            Assert.AreEqual(0, missingCount, $"Library2 prefab contains {missingCount} missing script(s).");

            foreach (var p in resolvedPaths)
            {
                InspectPrefab(p, out var subGoCount, out var subMissing);
                Assert.Greater(subGoCount, 0, $"Library lazy tab prefab is empty: {p}");
                Assert.AreEqual(0, subMissing, $"Library lazy tab prefab has {subMissing} missing script(s): {p}");
            }
        }

        [Test]
        public void GeneralSetting_UsesDynamicDropdownMenuPrefab()
        {
            InspectPrefab(GeneralSettingPrefabPath, out var goCount, out var missingCount, root =>
            {
                var dropdowns = root.GetComponentsInChildren<DropdownSetting>(true);
                Assert.AreEqual(4, dropdowns.Length, "Expected 4 DropdownSetting components in Modal GeneralSetting (new UI).prefab.");

                for (var i = 0; i < dropdowns.Length; i++)
                {
                    var ds = dropdowns[i];
                    Assert.IsNotNull(ds.dropdownMenuPrefab, $"DropdownSetting '{ds.gameObject.name}' must assign dropdownMenuPrefab.");
                    Assert.IsNull(ds.dropdownMenu, $"DropdownSetting '{ds.gameObject.name}' must clear inline dropdownMenu.");

                    var prefabPath = AssetDatabase.GetAssetPath(ds.dropdownMenuPrefab);
                    Assert.IsFalse(string.IsNullOrEmpty(prefabPath), $"dropdownMenuPrefab on '{ds.gameObject.name}' has no asset path.");
                    Assert.IsTrue(File.Exists(Path.GetFullPath(prefabPath)), $"dropdownMenuPrefab missing on disk: {prefabPath}");
                }
            });

            Assert.LessOrEqual(goCount, 90, $"Expected GeneralSetting inline GO count <= 90 after dynamic dropdowns, got {goCount}.");
            Assert.AreEqual(0, missingCount, $"GeneralSetting prefab contains {missingCount} missing script(s).");
        }

        [Test]
        public void CivicCentre_HasNoLegacyDeadScrollView_AndZeroMissingScripts()
        {
            var prefabsToCheck = new List<string> { CivicCentrePrefabPath };
            if (AssetDatabase.IsValidFolder(LazyTabsRootDir))
            {
                var guids = AssetDatabase.FindAssets("t:Prefab", new[] { LazyTabsRootDir });
                for (var i = 0; i < guids.Length; i++)
                {
                    var p = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (p.IndexOf("CivicCentre", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        prefabsToCheck.Add(p);
                    }
                }
            }

            foreach (var prefabPath in prefabsToCheck)
            {
                InspectPrefab(prefabPath, out _, out var missingCount, root =>
                {
                    var allTransforms = root.GetComponentsInChildren<Transform>(true);
                    foreach (var t in allTransforms)
                    {
                        if (t == root.transform || t.gameObject.activeSelf)
                        {
                            continue;
                        }

                        if (!string.Equals(t.name, "Scroll View", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var subtreeCount = t.GetComponentsInChildren<Transform>(true).Length;
                        Assert.Less(
                            subtreeCount,
                            50,
                            $"Legacy inactive 'Scroll View' ({subtreeCount} GOs) still present in {prefabPath}.");
                    }
                });

                Assert.AreEqual(0, missingCount, $"{prefabPath} contains {missingCount} missing script(s).");
            }
        }

        [Test]
        public void AllModalBaseSceneAndLazyTabs_HaveZeroMissingScripts_AndValidAddresses()
        {
            Assert.IsTrue(File.Exists(ModalLazyTabsSchemaPath), $"Expected schema asset: {ModalLazyTabsSchemaPath}");
            var lazySchemaText = File.ReadAllText(ModalLazyTabsSchemaPath);
            StringAssert.Contains("m_BundleMode: 1", lazySchemaText,
                "ModalLazyTabs_BundledAssetGroupSchema must use PackSeparately (m_BundleMode: 1).");

            var baseEntries = ReadAddressablesGroupEntries(ModalBaseSceneGroupPath);
            var lazyEntries = ReadAddressablesGroupEntries(ModalLazyTabsGroupPath);

            Assert.Greater(baseEntries.Count, 0, "ModalBaseScene group must not be empty.");
            Assert.GreaterOrEqual(lazyEntries.Count, 7, "ModalLazyTabs group must contain at least the 7 lazy Library pages.");

            var combined = new List<(string Group, string Guid, string Address)>(baseEntries.Count + lazyEntries.Count);
            foreach (var e in baseEntries) combined.Add(("ModalBaseScene", e.Guid, e.Address));
            foreach (var e in lazyEntries) combined.Add(("ModalLazyTabs", e.Guid, e.Address));

            const string marketplacePrefabPath = "Assets/Prefabs/MarketPlaceV2/Frame Popup MarketPlace.prefab";

            foreach (var (groupName, guid, _) in combined)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                Assert.IsFalse(string.IsNullOrEmpty(path), $"[{groupName}] GUID '{guid}' does not resolve to an asset path.");
                Assert.IsTrue(File.Exists(Path.GetFullPath(path)), $"[{groupName}] Asset missing on disk: {path}");

                if (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    InspectPrefab(path, out var goCount, out var missingCount);
                    Assert.Greater(goCount, 0, $"[{groupName}] Prefab is empty: {path}");

                    var normalizedPath = path.Replace('\\', '/');
                    if (groupName == "ModalBaseScene" &&
                        string.Equals(normalizedPath, marketplacePrefabPath, StringComparison.OrdinalIgnoreCase))
                    {
                        Assert.LessOrEqual(missingCount, 5,
                            $"[{groupName}] Offline-disabled '{path}' expected <= 5 pre-existing missing script(s), got {missingCount}.");
                    }
                    else
                    {
                        Assert.AreEqual(0, missingCount, $"[{groupName}] Prefab has {missingCount} missing script(s): {path}");
                    }
                }
            }
        }

        [Test]
        public void ModalController_DefaultsBlurOff_AndFastMotion()
        {
            Assert.IsFalse(ModalController.EnableModalBlur, "ModalController.EnableModalBlur must default to false.");
            Assert.LessOrEqual(ModalController.ModalAnimationDuration, 0.25f,
                $"Expected ModalAnimationDuration <= 0.25f, got {ModalController.ModalAnimationDuration}.");
            Assert.LessOrEqual(ModalController.ModalCloseDuration, 0.20f,
                $"Expected ModalCloseDuration <= 0.20f, got {ModalController.ModalCloseDuration}.");
        }

        [Test]
        public void AllModalPrefabs_HaveZeroBrokenButtonRaycasts()
        {
            var baseEntries = ReadAddressablesGroupEntries(ModalBaseSceneGroupPath);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in baseEntries)
            {
                var p = AssetDatabase.GUIDToAssetPath(e.Guid);
                if (!string.IsNullOrEmpty(p) && p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    paths.Add(p.Replace('\\', '/'));
                }
            }
            paths.Add("Assets/Prefabs/GameModeModal.prefab");
            paths.Add("Assets/Prefabs/Modals/Mobile_CampaignStageModal.prefab");
            paths.Add("Assets/Prefabs/Modals/AddFriendModal.prefab");
            paths.Add("Assets/Prefabs/Modals/BaseBuildingSystem/CivicCentre/LandInformation.prefab");

            var broken = new List<string>();
            foreach (var path in paths)
            {
                if (!File.Exists(Path.GetFullPath(path))) continue;
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    if (root == null) continue;

                    // Skip prefabs with pre-existing missing scripts that Unity cannot save (e.g. offline-disabled MarketPlace).
                    var hasMissing = false;
                    foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                    {
                        foreach (var comp in tf.GetComponents<Component>())
                        {
                            if (comp == null) { hasMissing = true; break; }
                        }
                        if (hasMissing) break;
                    }
                    if (hasMissing) continue;

                    foreach (var btn in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    {
                        if (btn == null) continue;
                        if (btn.targetGraphic != null)
                        {
                            if (!btn.targetGraphic.raycastTarget)
                            {
                                broken.Add($"{path} :: Button '{btn.name}' targetGraphic '{btn.targetGraphic.name}' has raycastTarget=false");
                            }
                        }
                        else
                        {
                            var anyRc = false;
                            var ownImg = btn.GetComponent<UnityEngine.UI.Image>();
                            if (ownImg != null && ownImg.raycastTarget) anyRc = true;
                            for (var c = 0; !anyRc && c < btn.transform.childCount; c++)
                            {
                                var childImg = btn.transform.GetChild(c).GetComponent<UnityEngine.UI.Image>();
                                if (childImg != null && childImg.raycastTarget) anyRc = true;
                            }
                            if (!anyRc && (ownImg != null || btn.GetComponentsInChildren<UnityEngine.UI.Image>(true).Length > 0))
                            {
                                broken.Add($"{path} :: Button '{btn.name}' has null targetGraphic and no raycastTarget=true Image");
                            }
                        }
                    }

                    if (string.Equals(path, "Assets/Prefabs/GameModeModal.prefab", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var img in root.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                        {
                            if (img != null && string.Equals(img.gameObject.name, "BG", StringComparison.OrdinalIgnoreCase))
                            {
                                Assert.IsTrue(img.raycastTarget, "GameModeModal.prefab BG Image must keep raycastTarget=true.");
                            }
                        }
                    }
                }
                finally
                {
                    if (root != null) PrefabUtility.UnloadPrefabContents(root);
                }
            }

            Assert.AreEqual(0, broken.Count, $"Broken button raycasts found:\n{string.Join("\n", broken)}");
        }

        [Test]
        public void BaseSceneMainBuildingTextures_AreHighRes()
        {
            var checks = new[]
            {
                ("Assets/Spines/Building/CivicCenter/Level1/Nha Chinh lv1.png", 4096),
                ("Assets/Spines/Building/CivicCenter/Level2/Nha Chinh Lv2.png", 4096),
                ("Assets/Spines/Building/CivicCenter/Level3/Nha chinh Lv3.png", 2048),
            };

            foreach (var (path, minMaxSize) in checks)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"TextureImporter missing for: {path}");
                Assert.GreaterOrEqual(importer.maxTextureSize, minMaxSize,
                    $"{path} default maxTextureSize={importer.maxTextureSize} < {minMaxSize}");
                var standalone = importer.GetPlatformTextureSettings("Standalone");
                if (standalone.overridden)
                {
                    Assert.GreaterOrEqual(standalone.maxTextureSize, minMaxSize,
                        $"{path} Standalone maxTextureSize={standalone.maxTextureSize} < {minMaxSize}");
                }
            }
        }
    }
}
