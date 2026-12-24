using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HaremSeeker.PlayModeTests
{
    [TestFixture]
    public sealed class Port04MetaPlayModeTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";
        private const string CardDeskSceneName = "CardDesk";
        private const string HatchingEggSceneName = "HatchingEggUI";

        private const string CaptureCardDeskPath = "Logs/QA/PORT-04/1/agent/carddesk.png";
        private const string CaptureInventoryPath = "Logs/QA/PORT-04/1/agent/inventory.png";
        private const string CaptureBrokkForgePath = "Logs/QA/PORT-04/1/agent/brokkforge.png";
        private const string CaptureHatchingEggPath = "Logs/QA/PORT-04/1/agent/hatching_egg.png";

        private const float MaxPinkPixelRatio = 0.0005f;
        private const float MinNonBlackRatio = 0.2f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        private static IEnumerator EnsureOfflineAuthAndSingletons(bool stayOnBaseScene)
        {
            Type gqlType = PlayModeTestHarness.FindType("GQLController");
            Assert.IsNotNull(gqlType, "GQLController type not found.");
            object gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");

            if (gqlInstance == null)
            {
                AsyncOperation splashOp = SceneManager.LoadSceneAsync(SplashSceneName, LoadSceneMode.Single);
                Assert.IsNotNull(splashOp, $"Failed to load '{SplashSceneName}' to bootstrap offline singletons.");
                while (!splashOp.isDone)
                {
                    yield return null;
                }

                yield return PlayModeTestHarness.WaitUntilOrTimeout(
                    () => SceneManager.GetActiveScene().name == BaseSceneName &&
                          PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance") != null,
                    25f,
                    $"SplashScene to bootstrap GQLController.Instance and enter '{BaseSceneName}'");

                yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: true);
                yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
                gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
            }
            else if (stayOnBaseScene && SceneManager.GetActiveScene().name != BaseSceneName)
            {
                AsyncOperation baseOp = SceneManager.LoadSceneAsync(BaseSceneName, LoadSceneMode.Single);
                Assert.IsNotNull(baseOp, $"Failed to load '{BaseSceneName}'.");
                while (!baseOp.isDone)
                {
                    yield return null;
                }

                yield return PlayModeTestHarness.WaitUntilOrTimeout(
                    () => PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true) != null,
                    20f,
                    "MainScreenControllers to appear on BaseScene");

                yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
            }

            Assert.IsNotNull(gqlInstance, "GQLController.Instance was null.");
            object authTask = PlayModeTestHarness.InvokeMethod(gqlInstance, "InitAuth", new object[] { null });
            bool authOk = false;
            yield return PlayModeTestHarness.AwaitTask(authTask, 15f, res => authOk = res is bool b && b);
            Assert.IsTrue(authOk, "GQLController.Instance.InitAuth() must succeed offline.");
        }

        private static void SeedBuildingInStorage(Type storageType, object storage, string id, string resourceId, string slot)
        {
            object state = PlayModeTestHarness.InvokeMethod(storage, "LoadOrCreateState");
            IList resources = PlayModeTestHarness.GetMemberValue(state, "Resources") as IList;
            Assert.IsNotNull(resources, "state.Resources was null.");
            for (int i = resources.Count - 1; i >= 0; i--)
            {
                if (string.Equals(PlayModeTestHarness.GetMemberValue(resources[i], "Id")?.ToString(), id, StringComparison.OrdinalIgnoreCase))
                {
                    resources.RemoveAt(i);
                }
            }
            resources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", id, resourceId, slot ?? string.Empty, DateTime.UtcNow.ToString("O")));
            if (!string.IsNullOrEmpty(slot))
            {
                object castle = PlayModeTestHarness.GetMemberValue(state, "Castle");
                IList slots = PlayModeTestHarness.GetMemberValue(castle, "Slots") as IList;
                if (slots != null && !slots.Contains(slot)) slots.Add(slot);
            }
            PlayModeTestHarness.InvokeMethod(storage, "SaveState", state);
        }

        private static Dictionary<object, object> SnapshotBuildingsOnMap()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            object gameConfig = commonType != null ? PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig") : null;
            object gameStorage = gameConfig != null ? PlayModeTestHarness.GetMemberValue(gameConfig, "GameStorage") : null;
            IDictionary buildingsOnMap = gameStorage != null ? PlayModeTestHarness.GetMemberValue(gameStorage, "BuildingsOnMap") as IDictionary : null;
            if (buildingsOnMap == null) return null;
            var snapshot = new Dictionary<object, object>(buildingsOnMap.Count);
            foreach (DictionaryEntry entry in buildingsOnMap)
            {
                snapshot[entry.Key] = entry.Value;
            }
            return snapshot;
        }

        private static void RestoreBuildingsOnMap(Dictionary<object, object> snapshot)
        {
            if (snapshot == null) return;
            Type commonType = PlayModeTestHarness.FindType("Common");
            object gameConfig = commonType != null ? PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig") : null;
            object gameStorage = gameConfig != null ? PlayModeTestHarness.GetMemberValue(gameConfig, "GameStorage") : null;
            IDictionary buildingsOnMap = gameStorage != null ? PlayModeTestHarness.GetMemberValue(gameStorage, "BuildingsOnMap") as IDictionary : null;
            if (buildingsOnMap == null) return;
            buildingsOnMap.Clear();
            foreach (var kv in snapshot)
            {
                buildingsOnMap[kv.Key] = kv.Value;
            }
        }

        private static IEnumerator ReloadBuildingsOnMapFromStorage()
        {
            Type gameStorageType = PlayModeTestHarness.FindType("GameStorage");
            Type resCatType = PlayModeTestHarness.FindType("ResourceCategories");
            Assert.IsNotNull(gameStorageType, "GameStorage type not found.");
            Assert.IsNotNull(resCatType, "ResourceCategories type not found.");
            object buildingOnMapCat = Enum.Parse(resCatType, "BuildingOnMap");
            object reloadTask = PlayModeTestHarness.InvokeStaticMethod(gameStorageType, "ReloadResourceByCategory", buildingOnMapCat);
            bool reloadOk = false;
            yield return PlayModeTestHarness.AwaitTask(reloadTask, 10f, res => reloadOk = res is bool b && b);
            Assert.IsTrue(reloadOk, "GameStorage.ReloadResourceByCategory(BuildingOnMap) must succeed after seeding bld-006.");
        }

        private static IEnumerator InvokeRpcAndCapture(object router, string methodName, object[] args, Action<object> onResult)
        {
            object task = PlayModeTestHarness.InvokeMethod(router, methodName, args);
            yield return PlayModeTestHarness.AwaitTask(task, 5f, onResult);
        }

        private static void AssertScreenCleanAndCapture(string label, string outputPath)
        {
            int pinkMaterialCount = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> matDiagnostics);
            Assert.AreEqual(0, pinkMaterialCount,
                $"Expected 0 broken/pink materials on {label}.\n{string.Join("\n", matDiagnostics.Take(25))}");

            Time.timeScale = 1f;
            CaptureStats capture = PlayModeTestHarness.CaptureActiveScenePng(outputPath, 1920, 1080);
            Debug.Log($"[PORT-04] {label} capture: {capture}");
            Assert.IsTrue(capture.success, $"PNG capture failed for {label}: {capture.error}");
            Assert.AreEqual(1920, capture.width, $"Expected 1920 width for {label}.");
            Assert.AreEqual(1080, capture.height, $"Expected 1080 height for {label}.");
            Assert.LessOrEqual(capture.pinkPixelRatio, MaxPinkPixelRatio,
                $"Detected {capture.pinkPixelCount} pink pixels ({capture.pinkPixelRatio:P4}) in {outputPath}");
            Assert.Greater(capture.nonBlackRatio, MinNonBlackRatio,
                $"Expected non-black {label} frame, got {capture.nonBlackRatio:P2}");
            Assert.IsFalse(capture.isSolidColor,
                $"Expected varied {label} frame, got solid color ({capture.sampledDistinctColors} distinct colors).");
        }

        private static void CloseActiveModalIfAny()
        {
            Type modalType = PlayModeTestHarness.FindType("ModalController");
            if (modalType == null)
            {
                return;
            }

            object modalInstance = PlayModeTestHarness.GetStaticMemberValue(modalType, "Instance");
            if (modalInstance != null)
            {
                PlayModeTestHarness.InvokeMethod(modalInstance, "CloseModal", new object[] { null, null, false });
            }
        }

        private static object FindResourceById(IEnumerable resources, string id)
        {
            if (resources == null)
            {
                return null;
            }

            foreach (object item in resources)
            {
                if (item == null) continue;
                object itemId = PlayModeTestHarness.GetMemberValue(item, "Id");
                if (string.Equals(itemId?.ToString(), id, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return null;
        }

        private static int CountResourcesByResourceId(IEnumerable resources, string resourceId)
        {
            if (resources == null)
            {
                return 0;
            }

            int total = 0;
            foreach (object item in resources)
            {
                if (item == null) continue;
                string rid = PlayModeTestHarness.GetMemberValue(item, "ResourceId")?.ToString();
                if (string.Equals(rid, resourceId, StringComparison.OrdinalIgnoreCase))
                {
                    total += Convert.ToInt32(PlayModeTestHarness.GetMemberValue(item, "Count"));
                }
            }

            return total;
        }

        private static void AssertAllResourcesNonNegative(IEnumerable resources, string context)
        {
            Assert.IsNotNull(resources, $"ListResource returned null ({context}).");
            foreach (object res in resources)
            {
                if (res == null) continue;
                int count = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(res, "Count"));
                string rid = PlayModeTestHarness.GetMemberValue(res, "ResourceId")?.ToString() ?? "<null>";
                Assert.GreaterOrEqual(count, 0, $"Resource '{rid}' went negative ({count}) during {context}.");
            }
        }

        private static void DeleteTempDirBestEffort(string path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            {
                try
                {
                    Directory.Delete(path, true);
                }
                catch
                {
                    // Best-effort cleanup of temp directory.
                }
            }
        }

        private static Dictionary<string, byte[]> BackupFiles(string dir, string[] fileNames)
        {
            var backup = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < fileNames.Length; i++)
            {
                string fullPath = Path.Combine(dir, fileNames[i]);
                backup[fullPath] = File.Exists(fullPath) ? File.ReadAllBytes(fullPath) : null;
            }
            return backup;
        }

        private static void RestoreFiles(Dictionary<string, byte[]> backup)
        {
            if (backup == null)
            {
                return;
            }

            foreach (var kv in backup)
            {
                try
                {
                    if (kv.Value == null)
                    {
                        if (File.Exists(kv.Key))
                        {
                            File.Delete(kv.Key);
                        }
                    }
                    else
                    {
                        string parent = Path.GetDirectoryName(kv.Key);
                        if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                        {
                            Directory.CreateDirectory(parent);
                        }
                        File.WriteAllBytes(kv.Key, kv.Value);
                    }
                }
                catch
                {
                    // Best-effort restore of real save files.
                }
            }
        }

        [UnityTest]
        public IEnumerator Port04_01_CardDeskBrowseEditSavePersistsAcrossRestart()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port04_CardDesk_" + Guid.NewGuid().ToString("N"));
            Dictionary<string, byte[]> realSaveBackup = null;

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    yield return EnsureOfflineAuthAndSingletons(stayOnBaseScene: false);

                    Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
                    Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
                    Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
                    Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");
                    Assert.IsNotNull(storageType, "OfflineStorageRepository not found.");
                    Assert.IsNotNull(authType, "OfflineAuthProvider not found.");
                    Assert.IsNotNull(guardType, "OfflineNetworkGuard not found.");
                    Assert.IsNotNull(routerType, "OfflineRpcRouter not found.");

                    object defaultStorage = PlayModeTestHarness.GetStaticMemberValue(storageType, "Default");
                    Assert.IsNotNull(defaultStorage, "OfflineStorageRepository.Default was null.");
                    string realSaveDir = PlayModeTestHarness.GetMemberValue(defaultStorage, "BaseDirectory")?.ToString();
                    Assert.IsFalse(string.IsNullOrEmpty(realSaveDir), "OfflineStorageRepository.Default.BaseDirectory was empty.");
                    realSaveBackup = BackupFiles(realSaveDir, new[] { "offline_state.json", "private_storage.json", "public_storage.json" });

                    // 1. Load CardDesk and wait for hero slots & loader to finish.
                    AsyncOperation loadOp = SceneManager.LoadSceneAsync(CardDeskSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(loadOp, $"Failed to start loading '{CardDeskSceneName}'.");
                    while (!loadOp.isDone)
                    {
                        yield return null;
                    }

                    Component cardDesk = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            cardDesk = PlayModeTestHarness.FindComponentByTypeName("CardDesk", includeInactive: true);
                            if (cardDesk == null) return false;

                            bool loaderHidden = true;
                            if (PlayModeTestHarness.TryGetMemberValue(cardDesk, "Loader", out object loaderObj) && loaderObj is GameObject loaderGo && loaderGo != null)
                            {
                                loaderHidden = !loaderGo.activeInHierarchy;
                            }

                            int slotCount = 0;
                            if (PlayModeTestHarness.TryGetMemberValue(cardDesk, "heroSlotGroups", out object hsg) && hsg != null &&
                                PlayModeTestHarness.TryGetMemberValue(hsg, "heroSlots", out object slotsObj) && slotsObj is ICollection slots)
                            {
                                slotCount = slots.Count;
                            }

                            return loaderHidden && slotCount > 0;
                        },
                        25f,
                        "CardDesk to finish loading hero slots");

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);

                    Assert.IsNotNull(cardDesk, "CardDesk component not found.");

                    // 2. Verify units & runes data are loaded and rendered.
                    object heroSlotGroups = PlayModeTestHarness.GetMemberValue(cardDesk, "heroSlotGroups");
                    Assert.IsNotNull(heroSlotGroups, "CardDesk.heroSlotGroups was null.");
                    IList heroSlots = PlayModeTestHarness.GetMemberValue(heroSlotGroups, "heroSlots") as IList;
                    Assert.IsNotNull(heroSlots, "CardDesk.heroSlotGroups.heroSlots was null.");
                    Assert.Greater(heroSlots.Count, 0, "Expected at least one rendered hero slot in CardDesk.");

                    Type commonType = PlayModeTestHarness.FindType("Common");
                    object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
                    IList accountCards = PlayModeTestHarness.GetMemberValue(gameConfig, "AccountCards") as IList;
                    IList deskCards = PlayModeTestHarness.GetMemberValue(cardDesk, "cards") as IList;
                    int totalCards = Math.Max(accountCards?.Count ?? 0, deskCards?.Count ?? 0);
                    Assert.Greater(totalCards, 0, "Expected starter rune cards available in CardDesk.");

                    // 3. Visual & shader verification on CardDesk.
                    AssertScreenCleanAndCapture("CardDesk", CaptureCardDeskPath);

                    // 4. Verify CardDesk.ValidateCards deduplicates cards across units.
                    var duplicateDeck = new Dictionary<string, List<string>>
                    {
                        ["unit-001"] = new List<string> { "card-001", "card-002" },
                        ["unit-002"] = new List<string> { "card-002", "card-003" }
                    };
                    var validated = PlayModeTestHarness.InvokeMethod(cardDesk, "ValidateCards", duplicateDeck) as Dictionary<string, List<string>>;
                    Assert.IsNotNull(validated, "CardDesk.ValidateCards returned null.");
                    int card002Count = validated.Values.Sum(list => list.Count(c => c == "card-002"));
                    Assert.LessOrEqual(card002Count, 1, "ValidateCards must prevent the same card from being equipped on multiple units.");

                    // 5. Save real CardDesk configuration via UI controller and verify disk reload via fresh repository.
                    object saveTask = PlayModeTestHarness.InvokeMethod(cardDesk, "SaveConfig");
                    bool saveOk = false;
                    yield return PlayModeTestHarness.AwaitTask(saveTask, 10f, res => saveOk = res is bool b && b);
                    Assert.IsTrue(saveOk, "CardDesk.SaveConfig() must succeed offline.");

                    object reloadedRealStorage = Activator.CreateInstance(storageType, new object[] { realSaveDir });
                    object reloadedRealAuth = Activator.CreateInstance(authType, new object[] { reloadedRealStorage });
                    object reloadedRealGuard = Activator.CreateInstance(guardType);
                    object reloadedRealRouter = Activator.CreateInstance(routerType, new object[] { reloadedRealStorage, reloadedRealAuth, reloadedRealGuard, null });
                    object reloadedRealSession = PlayModeTestHarness.InvokeMethod(reloadedRealAuth, "GetSession");
                    object realDeck = null;
                    yield return InvokeRpcAndCapture(reloadedRealRouter, "ListResourceOnUnit", new object[] { reloadedRealSession, new[] { "unit-001", "unit-002", "unit-003" } }, r => realDeck = r);
                    Assert.IsNotNull(realDeck, "Reloaded real deck from OfflineStorageRepository must not be null.");

                    // 6. Isolated temp-dir deck edit -> save -> simulated restart round-trip.
                    object storage1 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth1 = Activator.CreateInstance(authType, new object[] { storage1 });
                    object guard1 = Activator.CreateInstance(guardType);
                    Func<double> deterministicRng = () => 0.0;
                    object router1 = Activator.CreateInstance(routerType, new object[] { storage1, auth1, guard1, deterministicRng });
                    object session1 = PlayModeTestHarness.InvokeMethod(auth1, "GetSession");

                    bool movedCard = false;
                    yield return InvokeRpcAndCapture(router1, "AddResourceToUnit", new object[] { session1, "unit-001", "card-004" }, r => movedCard = (bool)r);
                    Assert.IsTrue(movedCard, "AddResourceToUnit(unit-001, card-004) must succeed.");

                    bool removedCard = false;
                    yield return InvokeRpcAndCapture(router1, "DeleteResourceToUnit", new object[] { session1, "unit-001", "card-001" }, r => removedCard = (bool)r);
                    Assert.IsTrue(removedCard, "DeleteResourceToUnit(unit-001, card-001) must succeed.");

                    // Fresh repository & router over the exact same temp directory.
                    object storage2 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth2 = Activator.CreateInstance(authType, new object[] { storage2 });
                    object guard2 = Activator.CreateInstance(guardType);
                    object router2 = Activator.CreateInstance(routerType, new object[] { storage2, auth2, guard2, deterministicRng });
                    object session2 = PlayModeTestHarness.InvokeMethod(auth2, "GetSession");

                    object persistedDeckObj = null;
                    yield return InvokeRpcAndCapture(router2, "ListResourceOnUnit", new object[] { session2, new[] { "unit-001", "unit-002", "unit-003" } }, r => persistedDeckObj = r);
                    IDictionary persistedDeck = persistedDeckObj as IDictionary;
                    Assert.IsNotNull(persistedDeck, "Persisted deck dictionary was null.");
                    Assert.IsTrue(persistedDeck.Contains("unit-001"), "Expected unit-001 entry in persisted deck.");

                    var unit1Cards = (PlayModeTestHarness.GetMemberValue(persistedDeck["unit-001"], "Cards") as IEnumerable)?
                        .Cast<object>()
                        .Select(c => PlayModeTestHarness.GetMemberValue(c, "Id")?.ToString())
                        .ToList();
                    Assert.IsNotNull(unit1Cards, "Expected unit-001 Cards list.");
                    CollectionAssert.Contains(unit1Cards, "card-004", "Added card-004 must persist on unit-001 after restart.");
                    CollectionAssert.DoesNotContain(unit1Cards, "card-001", "Removed card-001 must stay unequipped after restart.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in CardDesk test:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in CardDesk test:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    RestoreFiles(realSaveBackup);
                    DeleteTempDirBestEffort(tempDir);
                }
            }
        }

        [UnityTest]
        public IEnumerator Port04_02_InventoryBrokkForgeHatchingEggPersistAndNoNegative()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port04_Meta_" + Guid.NewGuid().ToString("N"));
            string clampTempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port04_Clamp_" + Guid.NewGuid().ToString("N"));
            Dictionary<string, byte[]> realSaveBackup = null;
            Dictionary<object, object> buildingsOnMapBackup = null;
            object defaultStorageForCleanup = null;

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    // 1. BaseScene -> Inventory modal (real Addressable modal behind InventoryUI wrapper).
                    yield return EnsureOfflineAuthAndSingletons(stayOnBaseScene: true);

                    Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsNotNull(mainCtrl, "MainScreenControllers not found on BaseScene.");

                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenInventoryModel");
                    Component invCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            invCtrl = PlayModeTestHarness.FindComponentByTypeName("InventoryInformation", includeInactive: false);
                            if (invCtrl == null) return false;
                            object resTable = PlayModeTestHarness.GetMemberValue(invCtrl, "tableResourceBodyTrans");
                            return resTable != null;
                        },
                        15f,
                        "InventoryInformation modal to open and populate");

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            CanvasGroup cg = invCtrl.GetComponentInParent<CanvasGroup>();
                            return cg == null || cg.alpha >= 0.99f;
                        },
                        5f,
                        "Inventory modal CanvasGroup fade-in",
                        _ => { });
                    yield return PlayModeTestHarness.WaitSecondsRealtime(1.0f);
                    AssertScreenCleanAndCapture("InventoryUI", CaptureInventoryPath);

                    CloseActiveModalIfAny();
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);

                    // 2. BaseScene -> BrokkrForge modal (real Addressable modal behind BrokkForgeUI wrapper).
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenBrokkForgeModal");
                    Component forgeCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            forgeCtrl = PlayModeTestHarness.FindComponentByTypeName("Game.Modals.BrokkrForge.BrokkrForgeController", includeInactive: false);
                            if (forgeCtrl == null) return false;
                            IList items = PlayModeTestHarness.GetMemberValue(forgeCtrl, "_unitEquipItems") as IList;
                            return items != null && items.Count > 0;
                        },
                        15f,
                        "BrokkrForgeController modal to open and render units");

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            CanvasGroup cg = forgeCtrl.GetComponentInParent<CanvasGroup>();
                            return cg == null || cg.alpha >= 0.99f;
                        },
                        5f,
                        "BrokkrForge modal CanvasGroup fade-in",
                        _ => { });
                    yield return PlayModeTestHarness.WaitSecondsRealtime(1.0f);
                    AssertScreenCleanAndCapture("BrokkForgeUI", CaptureBrokkForgePath);

                    CloseActiveModalIfAny();
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);

                    // 3. Load standalone HatchingEggUI scene and verify auto-bind of BD-08 (bld-006).
                    Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
                    Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
                    Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
                    Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");
                    Assert.IsNotNull(storageType, "OfflineStorageRepository not found.");
                    Assert.IsNotNull(authType, "OfflineAuthProvider not found.");
                    Assert.IsNotNull(guardType, "OfflineNetworkGuard not found.");
                    Assert.IsNotNull(routerType, "OfflineRpcRouter not found.");

                    defaultStorageForCleanup = PlayModeTestHarness.GetStaticMemberValue(storageType, "Default");
                    Assert.IsNotNull(defaultStorageForCleanup, "OfflineStorageRepository.Default was null.");
                    string realSaveDir = PlayModeTestHarness.GetMemberValue(defaultStorageForCleanup, "BaseDirectory")?.ToString();
                    realSaveBackup = BackupFiles(realSaveDir, new[] { "offline_state.json", "private_storage.json", "public_storage.json" });
                    buildingsOnMapBackup = SnapshotBuildingsOnMap();
                    SeedBuildingInStorage(storageType, defaultStorageForCleanup, "bld-006", "BD-08", "-2,-1");
                    PlayModeTestHarness.InvokeMethod(defaultStorageForCleanup, "FlushPendingWrites");
                    yield return ReloadBuildingsOnMapFromStorage();

                    AsyncOperation eggOp = SceneManager.LoadSceneAsync(HatchingEggSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(eggOp, $"Failed to start loading '{HatchingEggSceneName}'.");
                    while (!eggOp.isDone)
                    {
                        yield return null;
                    }

                    Component eggCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            eggCtrl = PlayModeTestHarness.FindComponentByTypeName("HachingEggController", includeInactive: false);
                            if (eggCtrl == null) return false;
                            object producing = PlayModeTestHarness.GetMemberValue(eggCtrl, "producingSection");
                            if (producing == null) return false;
                            string bldId = PlayModeTestHarness.GetMemberValue(producing, "BuildingInstanceId")?.ToString();
                            return !string.IsNullOrEmpty(bldId);
                        },
                        20f,
                        "HachingEggController to load and auto-bind BD-08");

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.6f);
                    AssertScreenCleanAndCapture("HatchingEggUI", CaptureHatchingEggPath);

                    // 4. Exercise real OfflineRpcRouter flows on isolated temp directory (deterministic RNG).
                    Func<double> deterministicRng = () => 0.0;
                    object storage1 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    SeedBuildingInStorage(storageType, storage1, "bld-006", "BD-08", "-2,-1");
                    object auth1 = Activator.CreateInstance(authType, new object[] { storage1 });
                    object guard1 = Activator.CreateInstance(guardType);
                    object router1 = Activator.CreateInstance(routerType, new object[] { storage1, auth1, guard1, deterministicRng });
                    object session1 = PlayModeTestHarness.InvokeMethod(auth1, "GetSession");

                    // Catalog & gear shards (61 gears E-01..E-61).
                    object gameBuildings = null;
                    yield return InvokeRpcAndCapture(router1, "ListGameResource", new object[] { session1, "building", "" }, r => gameBuildings = r);
                    Assert.Greater((gameBuildings as IEnumerable)?.Cast<object>().Count() ?? 0, 0, "ListGameResource('building') must return catalog.");

                    object gearShardsObj = null;
                    yield return InvokeRpcAndCapture(router1, "ListResourceShard", new object[] { session1, "gear" }, r => gearShardsObj = r);
                    var gearShards = (gearShardsObj as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.GreaterOrEqual(gearShards.Count, 61, $"Expected full 61-gear catalog from ListResourceShard('gear'), got {gearShards.Count}.");
                    Assert.IsTrue(gearShards.Any(g => string.Equals(PlayModeTestHarness.GetMemberValue(g, "Id")?.ToString(), "E-01", StringComparison.OrdinalIgnoreCase)),
                        "Expected E-01 in ListResourceShard('gear').");

                    object gearConfigObj = null;
                    yield return InvokeRpcAndCapture(router1, "GetGearConfig", new object[] { session1 }, r => gearConfigObj = r);
                    IDictionary gearConfig = gearConfigObj as IDictionary;
                    Assert.IsNotNull(gearConfig, "GetGearConfig returned null.");
                    Assert.IsTrue(gearConfig.Contains(1) && gearConfig.Contains(2), "Expected levels 1 and 2 in GetGearConfig.");

                    // Baseline balances.
                    int r01Start = 0, r02Start = 0, r11Start = 0, r29Start = 0, r31Start = 0;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-01" }, r => r01Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-02" }, r => r02Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-11" }, r => r11Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-29" }, r => r29Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-31" }, r => r31Start = Convert.ToInt32(r));

                    object unitsBeforeObj = null;
                    yield return InvokeRpcAndCapture(router1, "ListResource", new object[] { session1, "unit", "" }, r => unitsBeforeObj = r);
                    int unitCountBefore = (unitsBeforeObj as IEnumerable)?.Cast<object>().Count() ?? 0;

                    object cardsBeforeObj = null;
                    yield return InvokeRpcAndCapture(router1, "ListResource", new object[] { session1, "card", "" }, r => cardsBeforeObj = r);
                    int cardCountBefore = (cardsBeforeObj as IEnumerable)?.Cast<object>().Count() ?? 0;

                    // UpgradeGearLevel: unit-001 E-01 (1 -> 2, costs 1000 R-01 + 20 R-11, guaranteed with rng=0.0).
                    int upgradedGearLevel = 0;
                    yield return InvokeRpcAndCapture(router1, "UpgradeGearLevel", new object[] { session1, "unit-001", "E-01" }, r => upgradedGearLevel = Convert.ToInt32(r));
                    Assert.AreEqual(2, upgradedGearLevel, "UpgradeGearLevel(unit-001, E-01) should reach level 2 with deterministic rng=0.0.");

                    // BlueprintGacha (2 blueprints, rng=0.0 -> BP|E-01 x2).
                    object bpDrawnObj = null;
                    yield return InvokeRpcAndCapture(router1, "BlueprintGacha", new object[] { session1, 2 }, r => bpDrawnObj = r);
                    var bpDrawn = (bpDrawnObj as IEnumerable)?.Cast<object>().Select(x => x?.ToString()).ToList() ?? new List<string>();
                    Assert.AreEqual(2, bpDrawn.Count, "BlueprintGacha(2) must return 2 blueprint IDs.");

                    int bpE01Start = 5; // Seeded starter count in OfflineStorageRepository.
                    int bpE01AfterGacha = 0;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "BP|E-01" }, r => bpE01AfterGacha = Convert.ToInt32(r));
                    Assert.AreEqual(bpE01Start + bpDrawn.Count(id => id == "BP|E-01"), bpE01AfterGacha,
                        "BlueprintGacha must credit drawn blueprints.");

                    // CardGacha (2 cards, costs 2 R-31).
                    object cardDrawnObj = null;
                    yield return InvokeRpcAndCapture(router1, "CardGacha", new object[] { session1, 2 }, r => cardDrawnObj = r);
                    var cardDrawn = (cardDrawnObj as IEnumerable)?.Cast<object>().Select(x => x?.ToString()).ToList() ?? new List<string>();
                    Assert.AreEqual(2, cardDrawn.Count, "CardGacha(2) must return 2 drawn card keys.");

                    // SellRune (sell card-005 -> +100 R-01).
                    bool soldRune = false;
                    yield return InvokeRpcAndCapture(router1, "SellRune", new object[] { session1, new[] { "card-005" }, 0 }, r => soldRune = (bool)r);
                    Assert.IsTrue(soldRune, "SellRune(['card-005']) should succeed.");

                    // UpgradeUnitLevel (unit-001 Star 1 -> 2, costs 200 R-01).
                    int newUnitStar = 0;
                    yield return InvokeRpcAndCapture(router1, "UpgradeUnitLevel", new object[] { session1, "unit-001" }, r => newUnitStar = Convert.ToInt32(r));
                    Assert.AreEqual(2, newUnitStar, "UpgradeUnitLevel(unit-001) should advance Star 1 -> 2.");

                    // Egg production -> insufficient skip clamp -> affordable skip -> collect (bld-006 / BD-08 / R-29, costs 50 R-01).
                    bool eggProdStarted = false;
                    yield return InvokeRpcAndCapture(router1, "StartProduceToMap", new object[] { session1, "bld-006", "-2,-1", "R-29", 1, 0, false }, r => eggProdStarted = (bool)r);
                    Assert.IsTrue(eggProdStarted, "StartProduceToMap(bld-006, R-29) should succeed.");

                    bool eggSkipHuge = true;
                    yield return InvokeRpcAndCapture(router1, "SkipProduceJob", new object[] { session1, "bld-006", "-2,-1", "R-29", 1, 0, "R-02", 99999999 }, r => eggSkipHuge = (bool)r);
                    Assert.IsFalse(eggSkipHuge, "SkipProduceJob must reject unaffordable R-02 cost.");

                    int r02AfterHuge = -1;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-02" }, r => r02AfterHuge = Convert.ToInt32(r));
                    Assert.AreEqual(r02Start, r02AfterHuge, "Rejected SkipProduceJob must leave R-02 unchanged.");

                    bool eggSkipped = false;
                    yield return InvokeRpcAndCapture(router1, "SkipProduceJob", new object[] { session1, "bld-006", "-2,-1", "R-29", 1, 0, "R-02", 10 }, r => eggSkipped = (bool)r);
                    Assert.IsTrue(eggSkipped, "Affordable SkipProduceJob(bld-006, R-29, 10 R-02) should succeed.");

                    bool eggCollected = false;
                    yield return InvokeRpcAndCapture(router1, "CollectResources", new object[] { session1, "bld-006", 0 }, r => eggCollected = (bool)r);
                    Assert.IsTrue(eggCollected, "CollectResources(bld-006, 0) for R-29 egg should succeed.");

                    // Egg hatch -> skip -> collect real unit (bld-006 / UNIT-0, costs 1 R-29 + 100 R-01).
                    bool hatchStarted = false;
                    yield return InvokeRpcAndCapture(router1, "StartProduceToMap", new object[] { session1, "bld-006", "-2,-1", "UNIT-0", 1, 1, false }, r => hatchStarted = (bool)r);
                    Assert.IsTrue(hatchStarted, "StartProduceToMap(bld-006, UNIT-0) should succeed.");

                    bool hatchSkipped = false;
                    yield return InvokeRpcAndCapture(router1, "SkipProduceJob", new object[] { session1, "bld-006", "-2,-1", "UNIT-0", 1, 1, "R-02", 10 }, r => hatchSkipped = (bool)r);
                    Assert.IsTrue(hatchSkipped, "SkipProduceJob(bld-006, UNIT-0, 10 R-02) should succeed.");

                    bool hatchCollected = false;
                    yield return InvokeRpcAndCapture(router1, "CollectResources", new object[] { session1, "bld-006", 1 }, r => hatchCollected = (bool)r);
                    Assert.IsTrue(hatchCollected, "CollectResources(bld-006, 1) for hatched unit should succeed.");

                    // 5. Simulate full restart: reload fresh OfflineStorageRepository(tempDir) and verify all persistence.
                    object storage2 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth2 = Activator.CreateInstance(authType, new object[] { storage2 });
                    object guard2 = Activator.CreateInstance(guardType);
                    object router2 = Activator.CreateInstance(routerType, new object[] { storage2, auth2, guard2, deterministicRng });
                    object session2 = PlayModeTestHarness.InvokeMethod(auth2, "GetSession");

                    object persistedGearsObj = null;
                    yield return InvokeRpcAndCapture(router2, "ListGearLevel", new object[] { session2, "" }, r => persistedGearsObj = r);
                    object unit1Gear = (persistedGearsObj as IEnumerable)?.Cast<object>().FirstOrDefault(g =>
                        string.Equals(PlayModeTestHarness.GetMemberValue(g, "Id")?.ToString(), "unit-001", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(PlayModeTestHarness.GetMemberValue(g, "GearId")?.ToString(), "E-01", StringComparison.OrdinalIgnoreCase));
                    Assert.IsNotNull(unit1Gear, "Expected unit-001 E-01 gear record after restart.");
                    Assert.AreEqual(2, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(unit1Gear, "Level")),
                        "Upgraded gear level 2 must persist after restart.");

                    object unitsAfterObj = null;
                    yield return InvokeRpcAndCapture(router2, "ListResource", new object[] { session2, "unit", "" }, r => unitsAfterObj = r);
                    var unitsAfter = (unitsAfterObj as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.AreEqual(unitCountBefore + 1, unitsAfter.Count, "Hatched unit from UNIT-0 must persist after restart.");
                    object unit1After = FindResourceById(unitsAfter, "unit-001");
                    Assert.IsNotNull(unit1After);
                    Assert.AreEqual(2, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(unit1After, "Star")),
                        "Upgraded unit-001 Star=2 must persist after restart.");

                    object cardsAfterObj = null;
                    yield return InvokeRpcAndCapture(router2, "ListResource", new object[] { session2, "card", "" }, r => cardsAfterObj = r);
                    var cardsAfter = (cardsAfterObj as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.AreEqual(cardCountBefore + 2 - 1, cardsAfter.Count, "CardGacha(+2) and SellRune(-1) must persist after restart.");
                    Assert.IsNull(FindResourceById(cardsAfter, "card-005"), "Sold card-005 must remain removed after restart.");

                    int r01After = 0, r02After = 0, r11After = 0, r29After = 0, r31After = 0, bpE01After = 0;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-01" }, r => r01After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-02" }, r => r02After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-11" }, r => r11After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-29" }, r => r29After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-31" }, r => r31After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "BP|E-01" }, r => bpE01After = Convert.ToInt32(r));

                    // R-01: -1000 (gear) +100 (sell rune) -200 (unit star) -50 (produce egg) -100 (hatch egg) = -1250
                    Assert.AreEqual(r01Start - 1250, r01After, "R-01 balance mismatch after restart.");
                    // R-02: -10 (skip egg prod) -10 (skip hatch) = -20
                    Assert.AreEqual(r02Start - 20, r02After, "R-02 balance mismatch after restart.");
                    // R-11: -20 (gear lv2)
                    Assert.AreEqual(r11Start - 20, r11After, "R-11 balance mismatch after restart.");
                    // R-29: +1 (produced) -1 (hatched) = 0
                    Assert.AreEqual(r29Start, r29After, "R-29 egg balance mismatch after restart.");
                    // R-31: -2 (CardGacha)
                    Assert.AreEqual(r31Start - 2, r31After, "R-31 rune ticket balance mismatch after restart.");
                    Assert.AreEqual(bpE01AfterGacha, bpE01After, "BP|E-01 balance must persist after restart.");

                    object allResObj = null;
                    yield return InvokeRpcAndCapture(router2, "ListResource", new object[] { session2, "", "" }, r => allResObj = r);
                    AssertAllResourcesNonNegative(allResObj as IEnumerable, "Port04_02 post-restart");

                    // 6. Dedicated insufficient-cost non-negative clamp verification on isolated clampTempDir.
                    object cStorage = Activator.CreateInstance(storageType, new object[] { clampTempDir });
                    SeedBuildingInStorage(storageType, cStorage, "bld-006", "BD-08", "-2,-1");
                    object cState = PlayModeTestHarness.InvokeMethod(cStorage, "LoadOrCreateState");
                    var cResources = PlayModeTestHarness.GetMemberValue(cState, "Resources") as IEnumerable;
                    Assert.IsNotNull(cResources, "clamp state Resources was null.");
                    foreach (object res in cResources)
                    {
                        string rid = PlayModeTestHarness.GetMemberValue(res, "ResourceId")?.ToString();
                        if (rid == "R-01") PlayModeTestHarness.SetMemberValue(res, "Count", 100);
                        else if (rid == "R-11") PlayModeTestHarness.SetMemberValue(res, "Count", 0);
                        else if (rid == "R-31") PlayModeTestHarness.SetMemberValue(res, "Count", 0);
                        else if (rid == "R-29") PlayModeTestHarness.SetMemberValue(res, "Count", 0);
                        else if (rid == "BP|E-01") PlayModeTestHarness.SetMemberValue(res, "Count", 0);
                        else if (rid == "R-20" || rid == "R-21" || rid == "R-22" || rid == "R-23") PlayModeTestHarness.SetMemberValue(res, "Count", 0);
                    }
                    PlayModeTestHarness.InvokeMethod(cStorage, "SaveState", cState);

                    object cAuth = Activator.CreateInstance(authType, new object[] { cStorage });
                    object cGuard = Activator.CreateInstance(guardType);
                    object cRouter = Activator.CreateInstance(routerType, new object[] { cStorage, cAuth, cGuard, deterministicRng });
                    object cSession = PlayModeTestHarness.InvokeMethod(cAuth, "GetSession");

                    int clampedGearLv = -1;
                    yield return InvokeRpcAndCapture(cRouter, "UpgradeGearLevel", new object[] { cSession, "unit-001", "E-01" }, r => clampedGearLv = Convert.ToInt32(r));
                    Assert.AreEqual(1, clampedGearLv, "UpgradeGearLevel must not advance when R-01/R-11 are insufficient.");

                    int clampedUnitStar = -1;
                    yield return InvokeRpcAndCapture(cRouter, "UpgradeUnitLevel", new object[] { cSession, "unit-001" }, r => clampedUnitStar = Convert.ToInt32(r));
                    Assert.AreEqual(1, clampedUnitStar, "UpgradeUnitLevel must not advance when R-01 < 200.");

                    bool clampedHatch = true;
                    yield return InvokeRpcAndCapture(cRouter, "StartProduceToMap", new object[] { cSession, "bld-006", "-2,-1", "UNIT-0", 1, 1, false }, r => clampedHatch = (bool)r);
                    Assert.IsFalse(clampedHatch, "StartProduceToMap(UNIT-0) must reject when R-29 == 0.");

                    Exception cardGachaEx = null;
                    object cardGachaFailTask = null;
                    try
                    {
                        cardGachaFailTask = PlayModeTestHarness.InvokeMethod(cRouter, "CardGacha", new object[] { cSession, 1 });
                    }
                    catch (Exception ex)
                    {
                        cardGachaEx = ex;
                    }
                    if (cardGachaEx == null && cardGachaFailTask != null)
                    {
                        yield return PlayModeTestHarness.AwaitTask(cardGachaFailTask, 5f, _ => { }, ex => cardGachaEx = ex);
                    }
                    Assert.IsNotNull(cardGachaEx, "CardGacha must fail when R-31 == 0.");

                    object cResObj = null;
                    yield return InvokeRpcAndCapture(cRouter, "ListResource", new object[] { cSession, "", "" }, r => cResObj = r);
                    var cResList = (cResObj as IEnumerable)?.Cast<object>().ToList();
                    AssertAllResourcesNonNegative(cResList, "insufficient-cost clamp test");
                    Assert.AreEqual(100, CountResourcesByResourceId(cResList, "R-01"), "R-01 must remain 100 after rejected upgrades.");
                    Assert.AreEqual(0, CountResourcesByResourceId(cResList, "R-11"), "R-11 must remain 0 after rejected gear upgrade.");
                    Assert.AreEqual(0, CountResourcesByResourceId(cResList, "R-31"), "R-31 must remain 0 after rejected CardGacha.");
                    Assert.AreEqual(0, CountResourcesByResourceId(cResList, "R-29"), "R-29 must remain 0 after rejected UNIT-0 hatch.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in Port04_02:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in Port04_02:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    if (defaultStorageForCleanup != null)
                    {
                        PlayModeTestHarness.InvokeMethod(defaultStorageForCleanup, "FlushPendingWrites");
                    }
                    if (realSaveBackup != null)
                    {
                        RestoreFiles(realSaveBackup);
                        RestoreBuildingsOnMap(buildingsOnMapBackup);
                    }
                    DeleteTempDirBestEffort(tempDir);
                    DeleteTempDirBestEffort(clampTempDir);
                }
            }
        }
    }
}
