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
    public sealed class Port03BasePlayModeTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";
        private const string CaptureBootPath = "Logs/QA/PORT-03/1/agent/basescene_boot.png";
        private const string CaptureAfterActionPath = "Logs/QA/PORT-03/1/agent/base_building_after_action.png";
        private const float MaxPinkPixelRatio = 0.0005f;

        private static readonly string[] ForbiddenOnlineScenes =
        {
            "Login",
            "Register",
            "RecoverPassword"
        };

        private static readonly string[] HiddenOnlineFields =
        {
            "PredictionBtn",
            "predictionBtn",
            "FriendBtn",
            "chatBtn",
            "MarketBtn",
            "ChartBtn",
            "SkeleBuildingLeaderBoard"
        };

        private static readonly string[] BlockedOpenerMethods =
        {
            "OpenFriendListModal",
            "OpenGameLeaderBoardModal",
            "OpenMarketPlayModal",
            "GoToPrediction",
            "GoToBettingHouse",
            "GoToGeneralLeaderboard",
            "GoToArenaMode",
            "GoAccountSetting"
        };

        private static IEnumerator LoadAndWaitForBaseScene(List<string> loadedScenes = null)
        {
            void OnSceneLoaded(Scene scene, LoadSceneMode mode)
            {
                loadedScenes?.Add(scene.name);
            }

            if (loadedScenes != null)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
            }

            try
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(SplashSceneName, LoadSceneMode.Single);
                Assert.IsNotNull(loadOp, $"Failed to start loading '{SplashSceneName}'. Verify EditorBuildSettings index 0.");
                while (!loadOp.isDone)
                {
                    yield return null;
                }

                yield return PlayModeTestHarness.WaitUntilOrTimeout(
                    () => SceneManager.GetActiveScene().name == BaseSceneName,
                    25f,
                    $"active scene to become '{BaseSceneName}' after booting '{SplashSceneName}'");

                // Wait for GameLoading black screen fade-out and let BaseScene layouts settle.
                yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: true);
                yield return PlayModeTestHarness.WaitSecondsRealtime(0.6f);
            }
            finally
            {
                if (loadedScenes != null)
                {
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                }
            }
        }

        private static bool IsObjectInactive(object memberValue)
        {
            if (memberValue == null)
            {
                return true;
            }

            if (memberValue is GameObject go)
            {
                return go == null || !go.activeInHierarchy;
            }

            if (memberValue is Component comp)
            {
                return comp == null || !comp.gameObject.activeInHierarchy;
            }

            return false;
        }

        private static object FindResourceById(IEnumerable resources, string id)
        {
            if (resources == null)
            {
                return null;
            }

            foreach (object item in resources)
            {
                if (item == null)
                {
                    continue;
                }

                object itemId = PlayModeTestHarness.GetMemberValue(item, "Id");
                if (string.Equals(itemId?.ToString(), id, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return null;
        }

        private static IEnumerator InvokeRpcAndCapture(object router, string methodName, object[] args, Action<object> onResult)
        {
            object task = PlayModeTestHarness.InvokeMethod(router, methodName, args);
            yield return PlayModeTestHarness.AwaitTask(task, 5f, onResult);
        }

        [UnityTest]
        public IEnumerator Port03_01_SplashBootsDirectlyToBaseSceneOffline()
        {
            var loadedScenes = new List<string>();
            using (var logs = new LogCaptureScope())
            {
                yield return LoadAndWaitForBaseScene(loadedScenes);

                Assert.AreEqual(BaseSceneName, SceneManager.GetActiveScene().name,
                    "Expected SplashScene to transition directly into BaseScene.");

                for (int i = 0; i < ForbiddenOnlineScenes.Length; i++)
                {
                    string forbidden = ForbiddenOnlineScenes[i];
                    Assert.IsFalse(
                        loadedScenes.Any(s => string.Equals(s, forbidden, StringComparison.OrdinalIgnoreCase)),
                        $"Forbidden online scene '{forbidden}' was loaded during offline boot. Loaded: [{string.Join(", ", loadedScenes)}]");
                }

                Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                Assert.IsNotNull(mainCtrl, "Expected MainScreenControllers to be present in BaseScene.");

                int pinkMaterialCount = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> matDiagnostics);
                Assert.AreEqual(0, pinkMaterialCount,
                    $"Expected 0 broken/pink materials in BaseScene.\n{string.Join("\n", matDiagnostics.Take(25))}");

                CaptureStats capture = PlayModeTestHarness.CaptureActiveScenePng(CaptureBootPath, 1920, 1080);
                Debug.Log($"[PORT-03] Boot capture: {capture}");
                Assert.IsTrue(capture.success, $"PNG capture failed: {capture.error}");
                Assert.AreEqual(1920, capture.width);
                Assert.AreEqual(1080, capture.height);
                Assert.LessOrEqual(capture.pinkPixelRatio, MaxPinkPixelRatio,
                    $"Detected {capture.pinkPixelCount} pink pixels ({capture.pinkPixelRatio:P4}) in {CaptureBootPath}");
                Assert.Greater(capture.nonBlackRatio, 0.2f, $"Expected non-black BaseScene frame, got {capture.nonBlackRatio:P2}");

                Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions during boot:\n{logs.FormatFailures()}");
                Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors during boot:\n{logs.FormatFailures()}");
            }
        }

        [UnityTest]
        public IEnumerator Port03_02_BaseSceneHidesAndBlocksOnlineButtons()
        {
            using (var logs = new LogCaptureScope())
            {
                if (SceneManager.GetActiveScene().name != BaseSceneName)
                {
                    yield return LoadAndWaitForBaseScene();
                }
                else
                {
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
                }

                Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                Assert.IsNotNull(mainCtrl, "MainScreenControllers not found on BaseScene.");

                for (int i = 0; i < HiddenOnlineFields.Length; i++)
                {
                    string fieldName = HiddenOnlineFields[i];
                    Assert.IsTrue(
                        PlayModeTestHarness.TryGetMemberValue(mainCtrl, fieldName, out object value),
                        $"Expected field/property '{fieldName}' on MainScreenControllers.");
                    Assert.IsTrue(
                        IsObjectInactive(value),
                        $"Online HUD object '{fieldName}' must be hidden/inactive offline on BaseScene.");
                }

                Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
                Assert.IsNotNull(guardType, "OfflineNetworkGuard type not found.");
                object guard = PlayModeTestHarness.GetStaticMemberValue(guardType, "Default");
                Assert.IsNotNull(guard, "OfflineNetworkGuard.Default was null.");

                int blockedBefore = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard, "BlockedCount"));

                for (int i = 0; i < BlockedOpenerMethods.Length; i++)
                {
                    string methodName = BlockedOpenerMethods[i];
                    int prevCount = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard, "BlockedCount"));
                    PlayModeTestHarness.InvokeMethod(mainCtrl, methodName);
                    yield return null;

                    int afterCount = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard, "BlockedCount"));
                    Assert.Greater(afterCount, prevCount,
                        $"Calling '{methodName}' must increment OfflineNetworkGuard.Default.BlockedCount.");
                    Assert.AreEqual(BaseSceneName, SceneManager.GetActiveScene().name,
                        $"Calling blocked opener '{methodName}' must keep active scene on '{BaseSceneName}'.");
                }

                int blockedAfter = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard, "BlockedCount"));
                Assert.GreaterOrEqual(blockedAfter - blockedBefore, BlockedOpenerMethods.Length,
                    "Expected every blocked modal opener to record at least one guard entry.");

                // Verify GameModeModal Arena entry is also hidden/disabled when opened.
                if (PlayModeTestHarness.TryGetMemberValue(mainCtrl, "GameModeModal", out object gameModeModalObj) &&
                    gameModeModalObj is GameObject gameModeModal &&
                    gameModeModal != null)
                {
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameModeModal");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.2f);

                    Component gameModeCtrl = PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: true);
                    if (gameModeCtrl != null && PlayModeTestHarness.TryGetMemberValue(gameModeCtrl, "ArenaBtn", out object arenaBtnObj))
                    {
                        Assert.IsTrue(IsObjectInactive(arenaBtnObj),
                            "GameModeModalController.ArenaBtn must be hidden/inactive offline.");
                    }

                    // Close modal so BaseScene stays clean for subsequent capture tests.
                    Type modalType = PlayModeTestHarness.FindType("ModalController");
                    if (modalType != null)
                    {
                        object modalInstance = PlayModeTestHarness.GetStaticMemberValue(modalType, "Instance");
                        if (modalInstance != null)
                        {
                            PlayModeTestHarness.InvokeMethod(modalInstance, "CloseModal", new object[] { null, null, false });
                            yield return PlayModeTestHarness.WaitSecondsRealtime(0.3f);
                        }
                    }
                }

                Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in blocked-button test:\n{logs.FormatFailures()}");
                Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in blocked-button test:\n{logs.FormatFailures()}");
            }
        }

        [UnityTest]
        public IEnumerator Port03_03_BaseBuildingCivicProductionArtworkPersistAcrossRestart()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port03_PlayMode_" + Guid.NewGuid().ToString("N"));
            using (var logs = new LogCaptureScope())
            {
                try
                {
                    if (SceneManager.GetActiveScene().name != BaseSceneName)
                    {
                        yield return LoadAndWaitForBaseScene();
                    }

                    // Smoke-check live BaseScene wiring (read-only).
                    Type serverType = PlayModeTestHarness.FindType("ServerController");
                    Assert.IsNotNull(serverType, "Expected ServerController type to exist.");
                    object serverCtrl = PlayModeTestHarness.GetStaticMemberValue(serverType, "Instance");
                    Assert.IsNotNull(serverCtrl, "Expected ServerController.Instance to be initialized.");
                    object liveRpc = PlayModeTestHarness.GetMemberValue(serverCtrl, "RpcClient");
                    Assert.IsNotNull(liveRpc, "Expected ServerController.Instance.RpcClient to be initialized.");

                    Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
                    Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
                    Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
                    Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");
                    Assert.IsNotNull(storageType, "OfflineStorageRepository not found.");
                    Assert.IsNotNull(authType, "OfflineAuthProvider not found.");
                    Assert.IsNotNull(guardType, "OfflineNetworkGuard not found.");
                    Assert.IsNotNull(routerType, "OfflineRpcRouter not found.");

                    // Session 1 on isolated temp directory.
                    object storage1 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth1 = Activator.CreateInstance(authType, new object[] { storage1 });
                    object guard1 = Activator.CreateInstance(guardType);
                    object router1 = Activator.CreateInstance(routerType, new object[] { storage1, auth1, guard1, null });
                    object session1 = PlayModeTestHarness.InvokeMethod(auth1, "GetSession");
                    Assert.IsNotNull(session1, "OfflineAuthProvider.GetSession() returned null.");

                    object castle = null;
                    yield return InvokeRpcAndCapture(router1, "GetCastle", new[] { session1 }, r => castle = r);
                    Assert.IsNotNull(castle, "GetCastle returned null.");

                    object gameBuildings = null;
                    yield return InvokeRpcAndCapture(router1, "ListGameResource", new[] { session1, "building", "" }, r => gameBuildings = r);
                    Assert.IsNotNull(gameBuildings, "ListGameResource('building') returned null.");
                    Assert.Greater((gameBuildings as IEnumerable).Cast<object>().Count(), 0,
                        "Expected building catalog from ListGameResource('building').");

                    object onMap = null;
                    yield return InvokeRpcAndCapture(router1, "ListResourceOnMap", new object[] { session1, null }, r => onMap = r);
                    var freshOnMapList = (onMap as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.AreEqual(1, freshOnMapList.Count, "Fresh save must place only CivicCentre (bld-000 / BD-14) on map.");
                    Assert.IsNotNull(FindResourceById(freshOnMapList, "bld-000"), "Expected seeded CivicCentre bld-000 (BD-14) on map.");
                    var freshSlots = (PlayModeTestHarness.GetMemberValue(castle, "Slots") as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.AreEqual(0, freshSlots.Count, "Fresh save must unlock 0 buildable slots.");

                    // Seed buildings locally into isolated tempDir for production/artwork/merge/restart assertions.
                    object seedState = PlayModeTestHarness.InvokeMethod(storage1, "LoadOrCreateState");
                    IList seedResources = PlayModeTestHarness.GetMemberValue(seedState, "Resources") as IList;
                    object seedCastle = PlayModeTestHarness.GetMemberValue(seedState, "Castle");
                    IList seedSlots = PlayModeTestHarness.GetMemberValue(seedCastle, "Slots") as IList;
                    Assert.IsNotNull(seedResources, "seedState.Resources was null.");
                    Assert.IsNotNull(seedSlots, "seedState.Castle.Slots was null.");
                    string seedNow = DateTime.UtcNow.ToString("O");
                    seedResources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", "bld-002", "BD-02", "-2,1", seedNow));
                    seedResources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", "bld-007", "BD-10", "0,-1", seedNow));
                    seedResources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", "bld-008", "BD-11", "2,-1", seedNow));
                    seedResources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", "bld-009", "BD-02", string.Empty, seedNow));
                    seedResources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", "bld-010", "BD-02", string.Empty, seedNow));
                    foreach (string s in new[] { "-2,1", "0,-1", "2,-1" })
                    {
                        if (!seedSlots.Contains(s)) seedSlots.Add(s);
                    }
                    PlayModeTestHarness.InvokeMethod(storage1, "SaveState", seedState);

                    yield return InvokeRpcAndCapture(router1, "ListResourceOnMap", new object[] { session1, null }, r => onMap = r);
                    Assert.IsNotNull(FindResourceById(onMap as IEnumerable, "bld-000"), "Expected seeded CivicCentre bld-000 (BD-14) on map.");
                    Assert.IsNotNull(FindResourceById(onMap as IEnumerable, "bld-002"), "Expected locally seeded Gold Mine bld-002 (BD-02) on map.");
                    Assert.IsNotNull(FindResourceById(onMap as IEnumerable, "bld-007"), "Expected locally seeded Produce building bld-007 (BD-10) on map.");
                    Assert.IsNotNull(FindResourceById(onMap as IEnumerable, "bld-008"), "Expected locally seeded ArtworkConstruction bld-008 (BD-11) on map.");

                    // Record baseline resources.
                    int r02Before = 0;
                    int r11Before = 0;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new[] { session1, "R-02" }, r => r02Before = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new[] { session1, "R-11" }, r => r11Before = Convert.ToInt32(r));
                    Assert.GreaterOrEqual(r02Before, 10, "Expected starter R-02 >= 10 for SkipProduceJob test.");

                    // Place & remove unplaced building bld-009.
                    bool placed = false;
                    yield return InvokeRpcAndCapture(router1, "AddResourceToMap", new[] { session1, "bld-009", "-6,0", "R-01" }, r => placed = (bool)r);
                    Assert.IsTrue(placed, "AddResourceToMap(bld-009, '-6,0', 'R-01') should succeed.");

                    yield return InvokeRpcAndCapture(router1, "ListResourceOnMap", new object[] { session1, null }, r => onMap = r);
                    object bld009Placed = FindResourceById(onMap as IEnumerable, "bld-009");
                    Assert.IsNotNull(bld009Placed, "bld-009 should appear in ListResourceOnMap after AddResourceToMap.");
                    Assert.AreEqual("-6,0", PlayModeTestHarness.GetMemberValue(bld009Placed, "Slot")?.ToString());

                    bool removed = false;
                    yield return InvokeRpcAndCapture(router1, "DeleteResourceToMap", new[] { session1, "bld-009", "-6,0" }, r => removed = (bool)r);
                    Assert.IsTrue(removed, "DeleteResourceToMap(bld-009, '-6,0') should succeed.");

                    // Assign unit to bld-002.
                    bool unitAdded = false;
                    yield return InvokeRpcAndCapture(router1, "AddUnitToMap", new[] { session1, "bld-002", "-2,1", "R-01", "unit-001" }, r => unitAdded = (bool)r);
                    Assert.IsTrue(unitAdded, "AddUnitToMap(bld-002, unit-001) should succeed.");

                    // Production building bld-007: start job, verify insufficient skip clamp, skip affordably, collect.
                    bool started = false;
                    yield return InvokeRpcAndCapture(router1, "StartProduceToMap", new object[] { session1, "bld-007", "0,-1", "R-11", 2, 0, false }, r => started = (bool)r);
                    Assert.IsTrue(started, "StartProduceToMap(bld-007, R-11, qty=2) should succeed.");

                    bool hugeSkip = true;
                    yield return InvokeRpcAndCapture(router1, "SkipProduceJob", new object[] { session1, "bld-007", "0,-1", "R-11", 2, 0, "R-02", 99999999 }, r => hugeSkip = (bool)r);
                    Assert.IsFalse(hugeSkip, "SkipProduceJob must reject unaffordable cost and clamp non-negative.");

                    int r02AfterRejected = -1;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new[] { session1, "R-02" }, r => r02AfterRejected = Convert.ToInt32(r));
                    Assert.AreEqual(r02Before, r02AfterRejected, "Rejected SkipProduceJob must not alter R-02.");

                    bool skipped = false;
                    yield return InvokeRpcAndCapture(router1, "SkipProduceJob", new object[] { session1, "bld-007", "0,-1", "R-11", 2, 0, "R-02", 10 }, r => skipped = (bool)r);
                    Assert.IsTrue(skipped, "Affordable SkipProduceJob(cost=10 R-02) should succeed.");

                    bool collected = false;
                    yield return InvokeRpcAndCapture(router1, "CollectResources", new object[] { session1, "bld-007", 0 }, r => collected = (bool)r);
                    Assert.IsTrue(collected, "CollectResources(bld-007, 0) should succeed.");

                    // Start & stop a job cleanly on bld-007, plus start an ArtworkConstruction job on bld-008.
                    bool startedTemp = false;
                    yield return InvokeRpcAndCapture(router1, "StartProduceToMap", new object[] { session1, "bld-007", "0,-1", "R-11", 1, 1, false }, r => startedTemp = (bool)r);
                    Assert.IsTrue(startedTemp);
                    bool stoppedTemp = false;
                    yield return InvokeRpcAndCapture(router1, "StopProduceToMap", new object[] { session1, "bld-007", "0,-1", "R-11", 1, 1 }, r => stoppedTemp = (bool)r);
                    Assert.IsTrue(stoppedTemp, "StopProduceToMap should succeed.");

                    bool artworkStarted = false;
                    yield return InvokeRpcAndCapture(router1, "StartProduceToMap", new object[] { session1, "bld-008", "2,-1", "R-16", 1, 0, false }, r => artworkStarted = (bool)r);
                    Assert.IsTrue(artworkStarted, "StartProduceToMap on ArtworkConstruction bld-008 (R-16) should succeed.");

                    // BuildingGacha & MergeBuilding (bld-009 + bld-010).
                    object gachaResult = null;
                    yield return InvokeRpcAndCapture(router1, "BuildingGacha", new[] { session1, "R-01" }, r => gachaResult = r);
                    string gachaBuildingId = (gachaResult as IEnumerable)?.Cast<object>().FirstOrDefault()?.ToString();
                    Assert.IsFalse(string.IsNullOrEmpty(gachaBuildingId), "BuildingGacha('R-01') must return a new building ID.");
                    StringAssert.StartsWith("bld-", gachaBuildingId);

                    bool merged = false;
                    yield return InvokeRpcAndCapture(router1, "MergeBuilding", new[] { session1, "bld-009", "bld-010" }, r => merged = (bool)r);
                    Assert.IsTrue(merged, "MergeBuilding('bld-009', 'bld-010') should succeed.");

                    // Simulate full restart: instantiate fresh storage/auth/guard/router over the exact same temp directory.
                    object storage2 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth2 = Activator.CreateInstance(authType, new object[] { storage2 });
                    object guard2 = Activator.CreateInstance(guardType);
                    object router2 = Activator.CreateInstance(routerType, new object[] { storage2, auth2, guard2, null });
                    object session2 = PlayModeTestHarness.InvokeMethod(auth2, "GetSession");

                    object persistedBuildings = null;
                    yield return InvokeRpcAndCapture(router2, "ListResource", new[] { session2, "building", "" }, r => persistedBuildings = r);
                    Assert.IsNull(FindResourceById(persistedBuildings as IEnumerable, "bld-009"),
                        "Merged source building bld-009 must stay removed after restart.");

                    object bld010 = FindResourceById(persistedBuildings as IEnumerable, "bld-010");
                    Assert.IsNotNull(bld010, "Merged destination building bld-010 must persist after restart.");
                    Assert.GreaterOrEqual(Convert.ToInt32(PlayModeTestHarness.GetMemberValue(bld010, "Star")), 2,
                        "MergeBuilding must increment Star and persist it.");
                    Assert.GreaterOrEqual(Convert.ToInt32(PlayModeTestHarness.GetMemberValue(bld010, "Rarity")), 2,
                        "MergeBuilding must increment Rarity and persist it.");

                    object gachaBld = FindResourceById(persistedBuildings as IEnumerable, gachaBuildingId);
                    Assert.IsNotNull(gachaBld, $"Gacha building '{gachaBuildingId}' must persist after restart.");
                    StringAssert.StartsWith("BD-", PlayModeTestHarness.GetMemberValue(gachaBld, "ResourceId")?.ToString() ?? string.Empty);

                    object bld002 = FindResourceById(persistedBuildings as IEnumerable, "bld-002");
                    Assert.IsNotNull(bld002);
                    var bld002Units = (PlayModeTestHarness.GetMemberValue(bld002, "Units") as IEnumerable)?.Cast<object>().Select(x => x?.ToString()).ToList();
                    Assert.IsNotNull(bld002Units);
                    CollectionAssert.Contains(bld002Units, "unit-001", "Assigned unit-001 on bld-002 must persist after restart.");

                    object bld008 = FindResourceById(persistedBuildings as IEnumerable, "bld-008");
                    Assert.IsNotNull(bld008);
                    var bld008Tasks = PlayModeTestHarness.GetMemberValue(bld008, "Resources") as IDictionary;
                    Assert.IsNotNull(bld008Tasks);
                    Assert.IsTrue(bld008Tasks.Contains("R-16.0"), "ArtworkConstruction job R-16.0 on bld-008 must persist after restart.");

                    int r02After = -1;
                    int r11After = -1;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new[] { session2, "R-02" }, r => r02After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new[] { session2, "R-11" }, r => r11After = Convert.ToInt32(r));
                    Assert.AreEqual(r02Before - 10, r02After, "R-02 deduction from SkipProduceJob must persist after restart.");
                    Assert.AreEqual(r11Before + 2, r11After, "R-11 collected output must persist after restart.");

                    object allResources = null;
                    yield return InvokeRpcAndCapture(router2, "ListResource", new[] { session2, "", "" }, r => allResources = r);
                    foreach (object res in (allResources as IEnumerable))
                    {
                        int count = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(res, "Count"));
                        Assert.GreaterOrEqual(count, 0,
                            $"Resource '{PlayModeTestHarness.GetMemberValue(res, "ResourceId")}' must be clamped non-negative.");
                    }

                    // Clean up unit assignment on bld-002 and verify DeleteUnitToMap.
                    bool unitRemoved = false;
                    yield return InvokeRpcAndCapture(router2, "DeleteUnitToMap", new[] { session2, "bld-002", "-2,1", "R-01", "unit-001" }, r => unitRemoved = (bool)r);
                    Assert.IsTrue(unitRemoved, "DeleteUnitToMap(bld-002, unit-001) should succeed.");

                    // Wait for any active loading fade screen to clear before capturing BaseScene visual.
                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: true);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);

                    // Capture BaseScene visual after verification.
                    int pinkMaterialCount = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> matDiagnostics);
                    Assert.AreEqual(0, pinkMaterialCount,
                        $"Expected 0 broken/pink materials on BaseScene.\n{string.Join("\n", matDiagnostics.Take(25))}");

                    CaptureStats capture = PlayModeTestHarness.CaptureActiveScenePng(CaptureAfterActionPath, 1920, 1080);
                    Debug.Log($"[PORT-03] After-action capture: {capture}");
                    Assert.IsTrue(capture.success, $"PNG capture failed: {capture.error}");
                    Assert.AreEqual(1920, capture.width);
                    Assert.AreEqual(1080, capture.height);
                    Assert.LessOrEqual(capture.pinkPixelRatio, MaxPinkPixelRatio,
                        $"Detected {capture.pinkPixelCount} pink pixels ({capture.pinkPixelRatio:P4}) in {CaptureAfterActionPath}");
                    Assert.Greater(capture.nonBlackRatio, 0.2f, $"Expected non-black BaseScene frame, got {capture.nonBlackRatio:P2}");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors:\n{logs.FormatFailures()}");
                }
                finally
                {
                    if (Directory.Exists(tempDir))
                    {
                        try
                        {
                            Directory.Delete(tempDir, true);
                        }
                        catch
                        {
                            // Best-effort cleanup of temp directory.
                        }
                    }
                }
            }
        }
    }
}
