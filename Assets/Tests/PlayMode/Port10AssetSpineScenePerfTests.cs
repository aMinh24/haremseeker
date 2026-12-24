using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace HaremSeeker.PlayModeTests
{
    [TestFixture]
    public sealed class Port10AssetSpineScenePerfTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";
        private const string Game01SceneName = "Game01";

        private const int CaptureWidth = 1920;
        private const int CaptureHeight = 1080;
        private const float MaxPinkPixelRatio = 0.0005f;
        private const float MinNonBlackRatio = 0.2f;

        private const string ScreenshotDir = "Logs/QA/OPT-W4/screenshots";
        private const string ReportPath = "Logs/QA/OPT-W4/perf_benchmark.json";

        private static readonly string[] RealSaveFilesToBackup =
        {
            "offline_state.json",
            "private_storage.json",
            "public_storage.json",
            "action_history.json",
            "campaign_data.json",
            "roguelike_state.json",
            "tower_state.json",
            "wave_state.json"
        };

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        private static Dictionary<string, byte[]> BackupRealSaveFiles(Type storageType)
        {
            if (storageType == null) return null;
            object defaultStorage = PlayModeTestHarness.GetStaticMemberValue(storageType, "Default");
            string realSaveDir = defaultStorage != null
                ? PlayModeTestHarness.GetMemberValue(defaultStorage, "BaseDirectory")?.ToString()
                : null;
            if (string.IsNullOrEmpty(realSaveDir)) return null;

            var backup = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < RealSaveFilesToBackup.Length; i++)
            {
                string fullPath = Path.Combine(realSaveDir, RealSaveFilesToBackup[i]);
                backup[fullPath] = File.Exists(fullPath) ? File.ReadAllBytes(fullPath) : null;
            }
            return backup;
        }

        private static void RestoreFiles(Dictionary<string, byte[]> backup)
        {
            if (backup == null) return;
            foreach (var kv in backup)
            {
                try
                {
                    if (kv.Value == null)
                    {
                        if (File.Exists(kv.Key)) File.Delete(kv.Key);
                    }
                    else
                    {
                        string parent = Path.GetDirectoryName(kv.Key);
                        if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
                        File.WriteAllBytes(kv.Key, kv.Value);
                    }
                }
                catch
                {
                    // Best-effort restore.
                }
            }
        }

        private static int ReadModalCacheCount()
        {
            Type mainType = PlayModeTestHarness.FindType("MainScreenControllers");
            if (mainType == null) return 0;
            FieldInfo field = mainType.GetField("_modalCache", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return (field?.GetValue(null) as IDictionary)?.Count ?? 0;
        }

        private static object BuildCampaignLoadSceneData(Type commonType)
        {
            Type loadDataType = PlayModeTestHarness.FindType("RSLoadSceneData");
            Type initGameDataType = PlayModeTestHarness.FindType("Game.RSInitGameData");
            Type campaignDataType = PlayModeTestHarness.FindType("Game.RSInitCampaignData");
            Type campaignModeTypeEnum = PlayModeTestHarness.FindType("Game.RSInitCampaignModeType");
            Type gameModeEnum = PlayModeTestHarness.FindType("Game.GameMode");
            Type mapEnum = PlayModeTestHarness.FindType("Game.InGameMap");
            Type unitConfigType = PlayModeTestHarness.FindType("UnitConfig");
            Type cardConfigType = PlayModeTestHarness.FindType("CardConfig");

            object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
            object campaignCtrl = PlayModeTestHarness.GetMemberValue(gameConfig, "Campaign");
            var catalogUnits = (PlayModeTestHarness.GetMemberValue(gameConfig, "Units") as IEnumerable)?.Cast<object>().Where(u => u != null).ToList()
                               ?? new List<object>();
            var accountUnits = (PlayModeTestHarness.TryGetMemberValue(gameConfig, "AccountUnits", out object accU) && accU is IEnumerable ae)
                ? ae.Cast<object>().Where(u => u != null).ToList()
                : new List<object>();
            IList accountCards = PlayModeTestHarness.TryGetMemberValue(gameConfig, "AccountCards", out object accC) ? accC as IList : null;

            object campaignCatalog = PlayModeTestHarness.GetStaticMemberValue(commonType, "campaignData");
            var maps = (PlayModeTestHarness.GetMemberValue(campaignCatalog, "mapsV2") as IEnumerable)?.Cast<object>().Where(m => m != null).ToList()
                       ?? new List<object>();
            object firstMap = maps[0];
            PlayModeTestHarness.InvokeMethod(campaignCtrl, "GetMap", PlayModeTestHarness.GetMemberValue(firstMap, "id")?.ToString());
            var stages = (PlayModeTestHarness.GetMemberValue(firstMap, "stages") as IEnumerable)?.Cast<object>().Where(s => s != null).ToList()
                         ?? new List<object>();
            object firstStage = stages[0];

            IList MakeUnitList(IEnumerable<object> sources)
            {
                var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(unitConfigType));
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var src in sources)
                {
                    if (list.Count >= 2) break;
                    var info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                    var id = info != null ? PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() : null;
                    if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                    var clone = Activator.CreateInstance(unitConfigType, info);
                    int cardCount = 0;
                    if (accountCards != null)
                    {
                        foreach (var c in accountCards)
                        {
                            if (cardCount >= 2) break;
                            var ci = c != null ? PlayModeTestHarness.GetMemberValue(c, "cardInfo") : null;
                            if (ci == null) continue;
                            PlayModeTestHarness.InvokeMethod(clone, "addCard", Activator.CreateInstance(cardConfigType, ci));
                            cardCount++;
                        }
                    }
                    if (cardCount < 2)
                    {
                        var gen = PlayModeTestHarness.InvokeStaticMethod(commonType, "genCardList", "PORT10", 2 - cardCount) as IEnumerable;
                        if (gen != null)
                        {
                            foreach (var ci in gen)
                            {
                                if (ci == null) continue;
                                PlayModeTestHarness.InvokeMethod(clone, "addCard", Activator.CreateInstance(cardConfigType, ci));
                            }
                        }
                    }
                    list.Add(clone);
                }
                return list;
            }

            var myUnits = MakeUnitList(accountUnits.Concat(catalogUnits));
            var enemyUnits = MakeUnitList(catalogUnits.Skip(2).Concat(catalogUnits));

            Type campaignStageModeEnum = PlayModeTestHarness.FindType("CampaignStageMode");
            Type campaignStageInfoType = PlayModeTestHarness.FindType("CampaignStageInfo");
            object easyModeKey = Enum.Parse(campaignStageModeEnum, "Easy");
            object modeCards = null;
            float powerMultiplier = 1f;
            if (PlayModeTestHarness.TryGetMemberValue(firstStage, "mode", out object modeDictObj) && modeDictObj is IDictionary modeDict && modeDict.Contains(easyModeKey))
            {
                object stageModeData = modeDict[easyModeKey];
                if (stageModeData != null)
                {
                    if (PlayModeTestHarness.TryGetMemberValue(stageModeData, "powerMultiplier", out object pmObj) && pmObj != null)
                    {
                        powerMultiplier = Convert.ToSingle(pmObj);
                    }
                    if (PlayModeTestHarness.TryGetMemberValue(stageModeData, "cards", out object cardsObj))
                    {
                        modeCards = cardsObj;
                    }
                }
            }

            PlayModeTestHarness.SetMemberValue(campaignCtrl, "Units", myUnits);
            PlayModeTestHarness.SetMemberValue(campaignCtrl, "Enemies", enemyUnits);
            PlayModeTestHarness.SetMemberValue(campaignCtrl, "Boss", null);
            PlayModeTestHarness.SetMemberValue(campaignCtrl, "PlayingStage", Activator.CreateInstance(campaignStageInfoType, firstStage));
            object playerData = PlayModeTestHarness.GetMemberValue(campaignCtrl, "PlayerData");
            if (playerData != null)
            {
                PlayModeTestHarness.SetMemberValue(playerData, "currentPlayingMode", easyModeKey);
            }

            var campaignInit = Activator.CreateInstance(campaignDataType);
            PlayModeTestHarness.SetMemberValue(campaignInit, "myUnits", myUnits);
            PlayModeTestHarness.SetMemberValue(campaignInit, "enemyUnits", enemyUnits);
            PlayModeTestHarness.SetMemberValue(campaignInit, "increasedPower", powerMultiplier);
            PlayModeTestHarness.SetMemberValue(campaignInit, "cards", modeCards);
            PlayModeTestHarness.SetMemberValue(campaignInit, "type", Enum.Parse(campaignModeTypeEnum, "Easy"));

            var initGameData = Activator.CreateInstance(initGameDataType);
            PlayModeTestHarness.SetMemberValue(initGameData, "gameMode", Enum.Parse(gameModeEnum, "Campaign"));
            PlayModeTestHarness.SetMemberValue(initGameData, "map", Enum.Parse(mapEnum, "Earth1"));
            PlayModeTestHarness.SetMemberValue(initGameData, "campaignStageData", campaignInit);

            var loadData = Activator.CreateInstance(loadDataType);
            PlayModeTestHarness.SetMemberValue(loadData, "initGameData", initGameData);
            return loadData;
        }

        private static int AuditAndCapture(string label, string relativePath)
        {
            int pinkCount = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> diags);
            Assert.AreEqual(0, pinkCount, $"Pink materials detected on {label}:\n{string.Join("\n", diags.Take(20))}");

            var fullPath = PlayModeTestHarness.ResolveProjectRelativePath(relativePath);
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var stats = PlayModeTestHarness.CaptureActiveScenePng(fullPath, CaptureWidth, CaptureHeight);
            Debug.Log($"[PORT-10] {label} capture: {stats}");
            Assert.IsTrue(stats.success, $"Screenshot failed for {label}: {stats.error}");
            Assert.LessOrEqual(stats.pinkPixelRatio, MaxPinkPixelRatio, $"Pink pixels in {label}: {stats.pinkPixelRatio:P4}");
            Assert.Greater(stats.nonBlackRatio, MinNonBlackRatio, $"Frame too dark for {label}: {stats.nonBlackRatio:P2}");
            Assert.IsFalse(stats.isSolidColor, $"Frame is solid color for {label}");
            return pinkCount;
        }

        private static string Fmt(double value) => value.ToString("0.000", CultureInfo.InvariantCulture);

        [UnityTest]
        public IEnumerator Port10_01_LazyModal_VictoryPrewarm_ReturnAndSpineLruLifecycle()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type gqlType = PlayModeTestHarness.FindType("GQLController");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type assetServiceType = PlayModeTestHarness.FindType("HaremSeeker.Core.Assets.AssetService");
            Type gameScenesEnum = PlayModeTestHarness.FindType("GameScenes");
            Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
            Assert.IsNotNull(commonType);
            Assert.IsNotNull(gqlType);
            Assert.IsNotNull(assetServiceType);
            Assert.IsNotNull(gameScenesEnum);

            Dictionary<string, byte[]> backup = null;
            using (var logs = new LogCaptureScope())
            {
                try
                {
                    backup = BackupRealSaveFiles(storageType);

                    // 1. Enter BaseScene
                    object gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
                    if (gqlInstance == null)
                    {
                        var splashOp = SceneManager.LoadSceneAsync(SplashSceneName, LoadSceneMode.Single);
                        while (!splashOp.isDone) yield return null;
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () => SceneManager.GetActiveScene().name == BaseSceneName &&
                                  PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance") != null,
                            30f,
                            "SplashScene to boot into BaseScene");
                        yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: true);
                        gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
                    }
                    else if (SceneManager.GetActiveScene().name != BaseSceneName)
                    {
                        var baseOp = SceneManager.LoadSceneAsync(BaseSceneName, LoadSceneMode.Single);
                        while (!baseOp.isDone) yield return null;
                        yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    }

                    bool authOk = false;
                    yield return PlayModeTestHarness.AwaitTask(
                        PlayModeTestHarness.InvokeMethod(gqlInstance, "InitAuth", new object[] { null }),
                        15f,
                        r => authOk = r is bool b && b);
                    Assert.IsTrue(authOk);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);

                    Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsNotNull(mainCtrl, "MainScreenControllers missing on BaseScene.");

                    int modalCacheAtBoot = ReadModalCacheCount();
                    AuditAndCapture("BaseScene", $"{ScreenshotDir}/base_scene.png");

                    // 2. Lazy-open GameSettings modal on demand & screenshot
                    int modalCacheBeforeOpen = ReadModalCacheCount();
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameSettingsModal");
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => ReadModalCacheCount() > modalCacheBeforeOpen ||
                              PlayModeTestHarness.GetMemberValue(mainCtrl, "generalSettingModal") != null,
                        15f,
                        "Lazy GeneralSetting modal load");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.4f);

                    int modalCacheAfterOpen = ReadModalCacheCount();
                    Assert.GreaterOrEqual(modalCacheAfterOpen, 1, "Expected lazy modal open to populate _modalCache.");
                    AuditAndCapture("LazyModal_Settings", $"{ScreenshotDir}/lazy_modal.png");

                    // Close modal
                    Type modalCtrlType = PlayModeTestHarness.FindType("ModalController");
                    object modalCtrl = modalCtrlType != null ? PlayModeTestHarness.GetStaticMemberValue(modalCtrlType, "Instance") : null;
                    if (modalCtrl != null)
                    {
                        PlayModeTestHarness.InvokeMethod(modalCtrl, "CloseModal", new object[] { null, null, false });
                    }
                    yield return null;

                    // 3. Load Game01 Campaign battle
                    object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildCampaignLoadSceneData(commonType));

                    var toBattleSw = Stopwatch.StartNew();
                    var battleOp = SceneManager.LoadSceneAsync(Game01SceneName, LoadSceneMode.Single);
                    while (!battleOp.isDone) yield return null;

                    Component game01 = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            game01 = PlayModeTestHarness.FindComponentByTypeName("Game.Game01", includeInactive: true);
                            if (game01 == null) return false;
                            var initVal = PlayModeTestHarness.GetMemberValue(game01, "IsInitAll");
                            return initVal is bool b && b;
                        },
                        45f,
                        "Game01.IsInitAll");
                    toBattleSw.Stop();
                    double battleLoadMs = toBattleSw.Elapsed.TotalMilliseconds;

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(10f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
                    AuditAndCapture("BattleScene", $"{ScreenshotDir}/battle_scene.png");

                    // 4. Trigger Victory using pre-warmed GameEndScene & measure frame time
                    PlayModeTestHarness.InvokeMethod(game01, "PrewarmGameEndScene");
                    yield return null;
                    yield return null;

                    var prewarmedField = game01.GetType().GetField("_prewarmedGameEndScene", BindingFlags.Instance | BindingFlags.NonPublic);
                    bool wasPrewarmed = prewarmedField?.GetValue(game01) is UnityEngine.Object po && po != null;

                    string winString = "win";

                    var victorySw = Stopwatch.StartNew();
                    var endRoutine = PlayModeTestHarness.InvokeMethod(game01, "ShowEnding", winString) as IEnumerator;
                    Assert.IsNotNull(endRoutine, "Game01.ShowEnding did not return IEnumerator.");
                    ((MonoBehaviour)game01).StartCoroutine(endRoutine);

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var activeEnd = PlayModeTestHarness.GetMemberValue(game01, "ActiveGameEndScene") as Component;
                            return activeEnd != null && activeEnd.gameObject.activeInHierarchy;
                        },
                        15f,
                        "ActiveGameEndScene activation");
                    victorySw.Stop();
                    double victoryActivateMs = victorySw.Elapsed.TotalMilliseconds;

                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
                    AuditAndCapture("VictoryScreen", $"{ScreenshotDir}/victory_screen.png");

                    // 5. Return to BaseScene via Common.LoadScene & measure exact return latency
                    var returnSw = Stopwatch.StartNew();
                    var baseSceneValue = Enum.Parse(gameScenesEnum, BaseSceneName);
                    PlayModeTestHarness.InvokeStaticMethod(
                        commonType,
                        "LoadScene",
                        baseSceneValue, null, true, null, false, false, true, null, null, null);

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => SceneManager.GetActiveScene().name == BaseSceneName &&
                              PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true) != null,
                        25f,
                        "Return to BaseScene");
                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(10f, requireIsGameLoaded: false);
                    returnSw.Stop();
                    double returnTotalMs = returnSw.Elapsed.TotalMilliseconds;
                    double sceneLoaderLastMs = Convert.ToDouble(PlayModeTestHarness.GetMemberValue(sceneLoader, "LastSceneLoadDurationMs"));

                    // 6. Inspect AssetService diagnostics & verify Spine LRU eviction leaves 0 leaks
                    object assetService = PlayModeTestHarness.GetStaticMemberValue(assetServiceType, "Instance");
                    int maxWarmSpines = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "MaxWarmSpines"));
                    int activeHandlesBefore = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "ActiveAssetHandleCount"));
                    int activeInstancesBefore = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "ActiveInstanceCount"));
                    int warmSpinesBefore = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "WarmSpineCount"));
                    int totalLoads = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "TotalLoads"));
                    int cacheHits = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "CacheHits"));
                    int dedupHits = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "InFlightDedupHits"));
                    int leakedBefore = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "LeakedHandleCount"));

                    Assert.LessOrEqual(warmSpinesBefore, maxWarmSpines, "WarmSpineCount exceeded MaxWarmSpines budget.");

                    PlayModeTestHarness.InvokeMethod(assetService, "EvictWarmSpines", 0);
                    int warmSpinesAfterEvict = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "WarmSpineCount"));
                    Assert.AreEqual(0, warmSpinesAfterEvict, "EvictWarmSpines(0) must clear all warm Spine handles.");
                    Assert.AreEqual(0, leakedBefore, $"Expected 0 leaked AssetService handles, got {leakedBefore}.");

                    int blockedNet = 0;
                    if (guardType != null)
                    {
                        var guard = PlayModeTestHarness.GetStaticMemberValue(guardType, "Default");
                        if (guard != null) blockedNet = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard, "BlockedCount"));
                    }

                    // 7. Write JSON benchmark report
                    var sb = new StringBuilder();
                    sb.AppendLine("{");
                    sb.Append("  \"unityVersion\": \"").Append(Application.unityVersion).AppendLine("\",");
                    sb.Append("  \"modalCacheAtBoot\": ").Append(modalCacheAtBoot).AppendLine(",");
                    sb.Append("  \"modalCacheAfterLazyOpen\": ").Append(modalCacheAfterOpen).AppendLine(",");
                    sb.Append("  \"battleLoadMs\": ").Append(Fmt(battleLoadMs)).AppendLine(",");
                    sb.Append("  \"gameEndScenePrewarmed\": ").Append(wasPrewarmed ? "true" : "false").AppendLine(",");
                    sb.Append("  \"victoryActivateMs\": ").Append(Fmt(victoryActivateMs)).AppendLine(",");
                    sb.Append("  \"returnToBaseTotalMs\": ").Append(Fmt(returnTotalMs)).AppendLine(",");
                    sb.Append("  \"sceneLoaderLastLoadMs\": ").Append(Fmt(sceneLoaderLastMs)).AppendLine(",");
                    sb.Append("  \"assetService\": {");
                    sb.Append("\"activeHandles\": ").Append(activeHandlesBefore)
                      .Append(", \"activeInstances\": ").Append(activeInstancesBefore)
                      .Append(", \"warmSpinesBeforeEvict\": ").Append(warmSpinesBefore)
                      .Append(", \"warmSpinesAfterEvict\": ").Append(warmSpinesAfterEvict)
                      .Append(", \"maxWarmSpines\": ").Append(maxWarmSpines)
                      .Append(", \"totalLoads\": ").Append(totalLoads)
                      .Append(", \"cacheHits\": ").Append(cacheHits)
                      .Append(", \"inFlightDedupHits\": ").Append(dedupHits)
                      .Append(", \"leakedHandles\": ").Append(leakedBefore)
                      .AppendLine("},");
                    sb.Append("  \"blockedNetworkCount\": ").Append(blockedNet).AppendLine(",");
                    sb.Append("  \"networkIssues\": ").Append(logs.NetworkIssueCount).AppendLine(",");
                    sb.Append("  \"exceptions\": ").Append(logs.ExceptionCount).AppendLine(",");
                    sb.Append("  \"errors\": ").AppendLine(logs.ErrorCount.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("}");

                    var fullReportPath = PlayModeTestHarness.ResolveProjectRelativePath(ReportPath);
                    var reportDir = Path.GetDirectoryName(fullReportPath);
                    if (!string.IsNullOrEmpty(reportDir) && !Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir);
                    File.WriteAllText(fullReportPath, sb.ToString(), new UTF8Encoding(false));

                    Debug.Log($"[PORT-10] Benchmark written to {fullReportPath}: " +
                              $"battleLoad={Fmt(battleLoadMs)}ms, prewarmed={wasPrewarmed}, " +
                              $"victoryActivate={Fmt(victoryActivateMs)}ms, returnTotal={Fmt(returnTotalMs)}ms, " +
                              $"sceneLoaderLast={Fmt(sceneLoaderLastMs)}ms, warmSpines={warmSpinesBefore}->{warmSpinesAfterEvict}, leaks={leakedBefore}");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Network issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Exceptions:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Errors:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    RestoreFiles(backup);
                }
            }
        }

        private static int CountEnabledAudioListeners()
        {
            var listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int count = 0;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] != null && listeners[i].enabled) count++;
            }
            return count;
        }

        private static int CountEnabledEventSystems()
        {
            var systems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int count = 0;
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] != null && systems[i].enabled) count++;
            }
            return count;
        }

        private static int ReadBlurringCameraStackCount(Type modalCtrlType)
        {
            object modalCtrl = modalCtrlType != null ? PlayModeTestHarness.GetStaticMemberValue(modalCtrlType, "Instance") : null;
            Camera blurringCam = modalCtrl != null ? PlayModeTestHarness.GetMemberValue(modalCtrl, "BlurringCamera") as Camera : null;
            if (blurringCam == null) return 0;

            Type urpCamDataType = PlayModeTestHarness.FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            if (urpCamDataType == null) return 0;

            Component camData = blurringCam.GetComponent(urpCamDataType);
            if (camData == null) return 0;

            var stack = PlayModeTestHarness.GetMemberValue(camData, "cameraStack") as IList;
            return stack?.Count ?? 0;
        }

        [UnityTest]
        public IEnumerator Port10_02_AdditiveRoundTrip_BaseToGame01VictoryAndResume()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type gqlType = PlayModeTestHarness.FindType("GQLController");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type assetServiceType = PlayModeTestHarness.FindType("HaremSeeker.Core.Assets.AssetService");
            Type gameScenesEnum = PlayModeTestHarness.FindType("GameScenes");
            Type baseSceneHostType = PlayModeTestHarness.FindType("BaseSceneHost");
            Type modalCtrlType = PlayModeTestHarness.FindType("ModalController");
            Assert.IsNotNull(commonType);
            Assert.IsNotNull(gqlType);
            Assert.IsNotNull(assetServiceType);
            Assert.IsNotNull(gameScenesEnum);
            Assert.IsNotNull(baseSceneHostType);

            Dictionary<string, byte[]> backup = null;
            using (var logs = new LogCaptureScope())
            {
                try
                {
                    backup = BackupRealSaveFiles(storageType);

                    // 1. Ensure BaseScene is loaded & live
                    object gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
                    if (gqlInstance == null)
                    {
                        var splashOp = SceneManager.LoadSceneAsync(SplashSceneName, LoadSceneMode.Single);
                        while (!splashOp.isDone) yield return null;
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () => SceneManager.GetActiveScene().name == BaseSceneName &&
                                  PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance") != null,
                            30f,
                            "SplashScene to boot into BaseScene");
                        yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: true);
                        gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
                    }
                    else if (SceneManager.GetActiveScene().name != BaseSceneName)
                    {
                        var baseOp = SceneManager.LoadSceneAsync(BaseSceneName, LoadSceneMode.Single);
                        while (!baseOp.isDone) yield return null;
                        yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    }

                    bool authOk = false;
                    yield return PlayModeTestHarness.AwaitTask(
                        PlayModeTestHarness.InvokeMethod(gqlInstance, "InitAuth", new object[] { null }),
                        15f,
                        r => authOk = r is bool b && b);
                    Assert.IsTrue(authOk);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);

                    Component mainCtrlBefore = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsNotNull(mainCtrlBefore, "MainScreenControllers missing on BaseScene.");
                    Assert.IsTrue((bool)PlayModeTestHarness.InvokeStaticMethod(baseSceneHostType, "IsBaseSceneLoaded"), "BaseScene must be loaded.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetStaticMemberValue(baseSceneHostType, "IsSuspended"), "BaseScene must not start suspended.");
                    Assert.AreEqual(1, CountEnabledAudioListeners(), "Expected exactly 1 enabled AudioListener in BaseScene.");
                    Assert.AreEqual(1, CountEnabledEventSystems(), "Expected exactly 1 enabled EventSystem in BaseScene.");
                    int cameraStackCountBefore = ReadBlurringCameraStackCount(modalCtrlType);

                    // 2. Transition BaseScene -> Game01 via Common.LoadScene (Additive)
                    var game01SceneValue = Enum.Parse(gameScenesEnum, Game01SceneName);
                    var loadData = BuildCampaignLoadSceneData(commonType);
                    PlayModeTestHarness.InvokeStaticMethod(
                        commonType,
                        "LoadScene",
                        game01SceneValue, loadData, true, null, false, false, true, null, null, null);

                    Component game01 = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            if (SceneManager.GetActiveScene().name != Game01SceneName) return false;
                            game01 = PlayModeTestHarness.FindComponentByTypeName("Game.Game01", includeInactive: true);
                            if (game01 == null) return false;
                            var initVal = PlayModeTestHarness.GetMemberValue(game01, "IsInitAll");
                            return initVal is bool b && b;
                        },
                        45f,
                        "Additive Game01.IsInitAll");

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(10f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);

                    Assert.IsTrue((bool)PlayModeTestHarness.InvokeStaticMethod(baseSceneHostType, "IsBaseSceneLoaded"), "BaseScene must remain loaded during Game01.");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetStaticMemberValue(baseSceneHostType, "IsSuspended"), "BaseSceneHost.IsSuspended must be true during Game01.");
                    Assert.AreEqual(1, CountEnabledAudioListeners(), "Expected exactly 1 enabled AudioListener in Game01.");
                    Assert.AreEqual(1, CountEnabledEventSystems(), "Expected exactly 1 enabled EventSystem in Game01.");

                    // 3. Trigger Victory ending
                    PlayModeTestHarness.InvokeMethod(game01, "PrewarmGameEndScene");
                    yield return null;
                    yield return null;

                    var endRoutine = PlayModeTestHarness.InvokeMethod(game01, "ShowEnding", "win") as IEnumerator;
                    Assert.IsNotNull(endRoutine, "Game01.ShowEnding did not return IEnumerator.");
                    ((MonoBehaviour)game01).StartCoroutine(endRoutine);

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            var activeEnd = PlayModeTestHarness.GetMemberValue(game01, "ActiveGameEndScene") as Component;
                            return activeEnd != null && activeEnd.gameObject.activeInHierarchy;
                        },
                        15f,
                        "ActiveGameEndScene activation (additive)");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
                    AuditAndCapture("Additive_VictoryScreen", $"{ScreenshotDir}/additive_victory_screen.png");

                    // 4. Return to BaseScene via Common.LoadScene (even with default forceRestartScene = true)
                    object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
                    var baseSceneValue = Enum.Parse(gameScenesEnum, BaseSceneName);
                    var returnSw = Stopwatch.StartNew();
                    PlayModeTestHarness.InvokeStaticMethod(
                        commonType,
                        "LoadScene",
                        baseSceneValue, null, true, null, false, false, true, null, null, null);

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => SceneManager.GetActiveScene().name == BaseSceneName &&
                              !(bool)PlayModeTestHarness.GetStaticMemberValue(baseSceneHostType, "IsSuspended") &&
                              PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true) != null,
                        15f,
                        "Additive resume back to BaseScene");
                    returnSw.Stop();
                    double returnToBaseTotalMs = returnSw.Elapsed.TotalMilliseconds;
                    double sceneLoaderLastMs = Convert.ToDouble(PlayModeTestHarness.GetMemberValue(sceneLoader, "LastSceneLoadDurationMs"));

                    // Let deferred Destroy of stale ModalViewingCamera settle before auditing counts.
                    yield return null;
                    yield return null;

                    Component mainCtrlAfter = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsTrue(ReferenceEquals(mainCtrlBefore, mainCtrlAfter), "BaseScene was rebuilt instead of resumed additively!");
                    Assert.IsTrue((bool)PlayModeTestHarness.InvokeStaticMethod(baseSceneHostType, "IsBaseSceneLoaded"), "BaseScene must remain loaded after return.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetStaticMemberValue(baseSceneHostType, "IsSuspended"), "BaseSceneHost.IsSuspended must be false after return.");
                    Assert.IsFalse(SceneManager.GetSceneByName(Game01SceneName).isLoaded, "Game01 overlay scene must be unloaded after return.");
                    Assert.IsNull(PlayModeTestHarness.GetStaticMemberValue(baseSceneHostType, "ActiveOverlayScene"), "ActiveOverlayScene must be null after return.");
                    Assert.AreEqual(1, CountEnabledAudioListeners(), "Expected exactly 1 enabled AudioListener after returning to BaseScene.");
                    Assert.AreEqual(1, CountEnabledEventSystems(), "Expected exactly 1 enabled EventSystem after returning to BaseScene.");

                    int cameraStackCountAfter = ReadBlurringCameraStackCount(modalCtrlType);
                    Assert.LessOrEqual(cameraStackCountAfter, cameraStackCountBefore, $"Modal blurring cameraStack grew ({cameraStackCountBefore} -> {cameraStackCountAfter}).");

                    object assetService = PlayModeTestHarness.GetStaticMemberValue(assetServiceType, "Instance");
                    int leakedHandles = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(assetService, "LeakedHandleCount"));
                    Assert.AreEqual(0, leakedHandles, $"Expected 0 leaked AssetService handles after additive round-trip, got {leakedHandles}.");

                    AuditAndCapture("Additive_BaseResumed", $"{ScreenshotDir}/additive_base_resumed.png");
                    Debug.Log($"[PORT-10] Additive round-trip returnToBaseTotalMs={Fmt(returnToBaseTotalMs)}ms, " +
                              $"sceneLoaderLastMs={Fmt(sceneLoaderLastMs)}ms, " +
                              $"cameraStack={cameraStackCountBefore}->{cameraStackCountAfter}, leaks={leakedHandles}");

                    Assert.Less(returnToBaseTotalMs, 100.0, $"Expected additive return to BaseScene < 100ms, got {Fmt(returnToBaseTotalMs)}ms.");
                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Network issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Exceptions:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Errors:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    RestoreFiles(backup);
                }
            }
        }
    }
}
