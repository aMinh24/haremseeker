using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace HaremSeeker.PlayModeTests
{
    [TestFixture]
    public sealed class Port09FullGameplayAndPerfTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";
        private const string CardDeskSceneName = "CardDesk";
        private const string CivicCentreSceneName = "CivicCentreUI";
        private const string HatchingEggSceneName = "HatchingEggUI";
        private const string Game01SceneName = "Game01";

        private const int CaptureWidth = 1920;
        private const int CaptureHeight = 1080;
        private const float MaxPinkPixelRatio = 0.0005f;
        private const float MinNonBlackRatio = 0.2f;

        private const int WarmupFrames = 15;
        private const int BaseSampleFrames = 120;
        private const int BattleSampleFrames = 90;
        private const int CardDeskTransitionCount = 3;

        private const string CaptureQuestAndTutorialPath = "Logs/QA/LOCAL-FULL/1/agent/quest_and_tutorial.png";
        private const string CaptureCivicCentrePath = "Logs/QA/LOCAL-FULL/1/agent/civic_centre.png";
        private const string CaptureHatchingAltarPath = "Logs/QA/LOCAL-FULL/1/agent/hatching_altar.png";
        private const string ReportJsonPath = "Logs/QA/LOCAL-FULL/1/agent/perf_and_e2e_report.json";

        private static readonly string[] TutorialMissionIds =
        {
            "NV1", "NV2", "NV3", "NV4", "NV5", "NV6",
            "NV7", "NV8", "NV9", "NV10", "NV11"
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

        [Serializable]
        private struct BattleSnapshot
        {
            public bool isInitAll;
            public bool isGameOver;
            public int currentTurn;
            public string currentPhase;
            public string gameState;
            public string mode;
            public int unitCount;
            public int allyUnits;
            public int enemyUnits;
            public int handCardCount;
            public int unusedCardCount;
            public int usedCardCount;
            public int enemyHandCardCount;
            public int enemyPlacedCardCount;
            public int actionStepCount;
            public bool isInActionPhase;
            public bool isOpponentReady;
            public bool isReadyForInput;
            public bool gameEndActive;
            public bool gameEndBoxVisible;
            public string gameEndResult;
            public int blockedNetworkCount;
            public bool hasActiveDialogue;
        }

        [Serializable]
        private struct TutorialSnapshot
        {
            public bool isInitAll;
            public string mode;
            public bool hasBattleGuide;
            public int stepIndex;
            public bool isGuideActive;
            public bool isConfirmPending;
            public bool isTutorialCompleted;
            public bool isGameOver;
            public int handCardCount;
            public int unitCount;
            public int blockedNetworkCount;
        }

        private struct ScenePerfMetrics
        {
            public int frames;
            public double avgFrameTimeMs;
            public double p95FrameTimeMs;
            public double avgFps;
            public double minFps;
            public double maxFps;
        }

        #region Shared Helpers

        private static BattleSnapshot ReadBattleSnapshot(Component game01)
        {
            string json = PlayModeTestHarness.InvokeMethod(game01, "GetBattleSnapshotJson") as string;
            Assert.IsFalse(string.IsNullOrEmpty(json), "Game01.GetBattleSnapshotJson() returned null or empty.");
            return JsonUtility.FromJson<BattleSnapshot>(json);
        }

        private static string ReadBattleSnapshotRaw(Component game01)
        {
            return PlayModeTestHarness.InvokeMethod(game01, "GetBattleSnapshotJson") as string ?? string.Empty;
        }

        private static TutorialSnapshot ReadTutorialSnapshot(Component game01)
        {
            string json = PlayModeTestHarness.InvokeMethod(game01, "GetTutorialSnapshotJson") as string;
            Assert.IsFalse(string.IsNullOrEmpty(json), "Game01.GetTutorialSnapshotJson() returned null or empty.");
            return JsonUtility.FromJson<TutorialSnapshot>(json);
        }

        private static string ReadTutorialSnapshotRaw(Component game01)
        {
            return PlayModeTestHarness.InvokeMethod(game01, "GetTutorialSnapshotJson") as string ?? string.Empty;
        }

        private static bool SkipDialogueIfActive(Component game01, BattleSnapshot s)
        {
            if (!s.hasActiveDialogue)
            {
                return false;
            }
            object skipped = PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
            return skipped is bool b && b;
        }

        private static bool IsObjectInactive(object memberValue)
        {
            if (memberValue == null) return true;
            if (memberValue is GameObject go) return go == null || !go.activeInHierarchy;
            if (memberValue is Component comp) return comp == null || !comp.gameObject.activeInHierarchy;
            return false;
        }

        private static bool IsObjectActive(object memberValue)
        {
            if (memberValue is GameObject go) return go != null && go.activeInHierarchy;
            if (memberValue is Component comp) return comp != null && comp.gameObject.activeInHierarchy;
            return false;
        }

        private static IEnumerator EnsureOfflineAuthAndEnterBaseScene()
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
            else if (SceneManager.GetActiveScene().name != BaseSceneName)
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
            else
            {
                yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
            }

            Assert.IsNotNull(gqlInstance, "GQLController.Instance was null.");
            object authTask = PlayModeTestHarness.InvokeMethod(gqlInstance, "InitAuth", new object[] { null });
            bool authOk = false;
            yield return PlayModeTestHarness.AwaitTask(authTask, 15f, res => authOk = res is bool b && b);
            Assert.IsTrue(authOk, "GQLController.Instance.InitAuth() must succeed offline.");
        }

        private static void CloseActiveModalIfAny()
        {
            Type modalType = PlayModeTestHarness.FindType("ModalController");
            if (modalType == null) return;
            object modalInstance = PlayModeTestHarness.GetStaticMemberValue(modalType, "Instance");
            if (modalInstance != null)
            {
                PlayModeTestHarness.InvokeMethod(modalInstance, "CloseModal", new object[] { null, null, false });
            }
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

        private static int AuditAndCaptureScreen(string label, string outputPath)
        {
            int pinkMaterialCount = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> matDiagnostics);
            Assert.AreEqual(0, pinkMaterialCount,
                $"Expected 0 broken/pink materials on {label}.\n{string.Join("\n", matDiagnostics.Take(25))}");

            Time.timeScale = 1f;
            CaptureStats capture = PlayModeTestHarness.CaptureActiveScenePng(outputPath, CaptureWidth, CaptureHeight);
            Debug.Log($"[PORT-09] {label} capture: {capture}");
            Assert.IsTrue(capture.success, $"PNG capture failed for {label}: {capture.error}");
            Assert.AreEqual(CaptureWidth, capture.width, $"Expected {CaptureWidth} width for {label}.");
            Assert.AreEqual(CaptureHeight, capture.height, $"Expected {CaptureHeight} height for {label}.");
            Assert.LessOrEqual(capture.pinkPixelRatio, MaxPinkPixelRatio,
                $"Detected {capture.pinkPixelCount} pink pixels ({capture.pinkPixelRatio:P4}) in {outputPath}");
            Assert.Greater(capture.nonBlackRatio, MinNonBlackRatio,
                $"Expected non-black {label} frame, got {capture.nonBlackRatio:P2}");
            Assert.IsFalse(capture.isSolidColor,
                $"Expected varied {label} frame, got solid color ({capture.sampledDistinctColors} distinct colors).");

            return pinkMaterialCount;
        }

        private static IEnumerator SampleFrameTimes(int warmupFrames, int sampleFrames, Action<ScenePerfMetrics> onComplete)
        {
            Time.timeScale = 1f;

            for (int i = 0; i < warmupFrames; i++)
            {
                yield return null;
            }

            var frameTimesMs = new double[sampleFrames];
            double sumMs = 0.0;

            for (int i = 0; i < sampleFrames; i++)
            {
                yield return null;
                double dt = Math.Max(0.0001, (double)Time.unscaledDeltaTime);
                double ms = dt * 1000.0;
                frameTimesMs[i] = ms;
                sumMs += ms;
            }

            Array.Sort(frameTimesMs);
            int p95Index = Mathf.Clamp((int)Math.Ceiling(0.95 * sampleFrames) - 1, 0, sampleFrames - 1);
            double avgFrameTimeMs = sumMs / sampleFrames;
            double p95FrameTimeMs = frameTimesMs[p95Index];
            double avgFps = 1000.0 / Math.Max(0.0001, avgFrameTimeMs);
            double minFps = 1000.0 / Math.Max(0.0001, frameTimesMs[sampleFrames - 1]);
            double maxFps = 1000.0 / Math.Max(0.0001, frameTimesMs[0]);

            onComplete?.Invoke(new ScenePerfMetrics
            {
                frames = sampleFrames,
                avgFrameTimeMs = avgFrameTimeMs,
                p95FrameTimeMs = p95FrameTimeMs,
                avgFps = avgFps,
                minFps = minFps,
                maxFps = maxFps
            });
        }

        private static object CreateIsolatedBackend(
            Type storageType,
            Type authType,
            Type guardType,
            Type routerType,
            string dir,
            out object storage,
            out object session)
        {
            storage = Activator.CreateInstance(storageType, new object[] { dir });
            object auth = Activator.CreateInstance(authType, new object[] { storage });
            object guard = Activator.CreateInstance(guardType);
            Func<double> deterministicRng = () => 0.25;
            object router = Activator.CreateInstance(routerType, new object[] { storage, auth, guard, deterministicRng });
            session = PlayModeTestHarness.InvokeMethod(auth, "GetSession");
            return router;
        }

        private static object FindResourceById(IEnumerable resources, string id)
        {
            if (resources == null) return null;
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

        private static bool HasVisibleAlertContaining(string needle)
        {
            if (string.IsNullOrEmpty(needle)) return false;

            Type tmpType = PlayModeTestHarness.FindType("TMPro.TMP_Text");
            if (tmpType != null && typeof(Component).IsAssignableFrom(tmpType))
            {
                UnityEngine.Object[] foundTmp = UnityEngine.Object.FindObjectsByType(
                    tmpType, FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < foundTmp.Length; i++)
                {
                    if (foundTmp[i] is Component comp && comp != null &&
                        PlayModeTestHarness.TryGetMemberValue(comp, "text", out object textObj) &&
                        textObj is string text &&
                        text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }

            Text[] uiTexts = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < uiTexts.Length; i++)
            {
                if (uiTexts[i] != null && !string.IsNullOrEmpty(uiTexts[i].text) &&
                    uiTexts[i].text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static IList CreateTypedList(Type elementType)
        {
            return (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType));
        }

        private static object CloneUnitConfigWithCards(
            object sourceUnit,
            Type unitConfigType,
            Type cardConfigType,
            Type commonType,
            IList fallbackAccountCards,
            int minCardCount)
        {
            object unitInfo = PlayModeTestHarness.GetMemberValue(sourceUnit, "unitInfo");
            Assert.IsNotNull(unitInfo, "UnitConfig.unitInfo was null.");

            object clone = Activator.CreateInstance(unitConfigType, unitInfo);
            int star = 1;
            if (PlayModeTestHarness.TryGetMemberValue(sourceUnit, "star", out object starObj) && starObj != null)
            {
                star = Math.Max(1, Convert.ToInt32(starObj));
            }
            PlayModeTestHarness.SetMemberValue(clone, "star", star);

            if (PlayModeTestHarness.TryGetMemberValue(sourceUnit, "resource", out object resourceObj) && resourceObj != null)
            {
                PlayModeTestHarness.SetMemberValue(clone, "resource", resourceObj);
            }

            if (PlayModeTestHarness.TryGetMemberValue(sourceUnit, "cards", out object existingCardsObj) &&
                existingCardsObj is IEnumerable existingCards)
            {
                foreach (object existingCard in existingCards)
                {
                    if (existingCard == null) continue;
                    object cardInfo = PlayModeTestHarness.GetMemberValue(existingCard, "cardInfo");
                    if (cardInfo == null) continue;
                    PlayModeTestHarness.InvokeMethod(clone, "addCard", Activator.CreateInstance(cardConfigType, cardInfo));
                }
            }

            int currentCardCount = (PlayModeTestHarness.GetMemberValue(clone, "cards") as IList)?.Count ?? 0;
            if (currentCardCount < minCardCount && fallbackAccountCards != null)
            {
                foreach (object accCard in fallbackAccountCards)
                {
                    if (currentCardCount >= minCardCount) break;
                    if (accCard == null) continue;
                    object cardInfo = PlayModeTestHarness.GetMemberValue(accCard, "cardInfo");
                    if (cardInfo == null) continue;
                    PlayModeTestHarness.InvokeMethod(clone, "addCard", Activator.CreateInstance(cardConfigType, cardInfo));
                    currentCardCount++;
                }
            }

            if (currentCardCount < minCardCount)
            {
                object generatedCards = PlayModeTestHarness.InvokeStaticMethod(commonType, "genCardList", "PORT09", minCardCount - currentCardCount);
                if (generatedCards is IEnumerable genEnumerable)
                {
                    foreach (object cardInfo in genEnumerable)
                    {
                        if (cardInfo == null) continue;
                        PlayModeTestHarness.InvokeMethod(clone, "addCard", Activator.CreateInstance(cardConfigType, cardInfo));
                        currentCardCount++;
                    }
                }
            }

            return clone;
        }

        private static object BuildCampaignLoadSceneData(Type commonType)
        {
            Type loadDataType = PlayModeTestHarness.FindType("RSLoadSceneData");
            Type initGameDataType = PlayModeTestHarness.FindType("Game.RSInitGameData");
            Type campaignDataType = PlayModeTestHarness.FindType("Game.RSInitCampaignData");
            Type campaignModeTypeEnum = PlayModeTestHarness.FindType("Game.RSInitCampaignModeType");
            Type campaignStageModeEnum = PlayModeTestHarness.FindType("CampaignStageMode");
            Type campaignStageInfoType = PlayModeTestHarness.FindType("CampaignStageInfo");
            Type gameModeEnum = PlayModeTestHarness.FindType("Game.GameMode");
            Type mapEnum = PlayModeTestHarness.FindType("Game.InGameMap");
            Type unitConfigType = PlayModeTestHarness.FindType("UnitConfig");
            Type cardConfigType = PlayModeTestHarness.FindType("CardConfig");

            object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
            object campaignCtrl = PlayModeTestHarness.GetMemberValue(gameConfig, "Campaign");
            var catalogUnits = (PlayModeTestHarness.GetMemberValue(gameConfig, "Units") as IEnumerable)?.Cast<object>().Where(u => u != null).ToList()
                               ?? new List<object>();
            Assert.Greater(catalogUnits.Count, 0, "Common.gameConfig.Units is empty.");

            var accountUnits = new List<object>();
            if (PlayModeTestHarness.TryGetMemberValue(gameConfig, "AccountUnits", out object accUnitsObj) && accUnitsObj is IEnumerable accUnitsEnum)
            {
                accountUnits = accUnitsEnum.Cast<object>().Where(u => u != null).ToList();
            }

            IList accountCards = null;
            if (PlayModeTestHarness.TryGetMemberValue(gameConfig, "AccountCards", out object accCardsObj) && accCardsObj is IList accCardsList)
            {
                accountCards = accCardsList;
            }

            object campaignCatalog = PlayModeTestHarness.GetStaticMemberValue(commonType, "campaignData");
            var maps = (PlayModeTestHarness.GetMemberValue(campaignCatalog, "mapsV2") as IEnumerable)?.Cast<object>().Where(m => m != null).ToList()
                       ?? new List<object>();
            Assert.Greater(maps.Count, 0, "Common.campaignData.mapsV2 is empty.");
            object firstMap = maps[0];
            PlayModeTestHarness.InvokeMethod(campaignCtrl, "GetMap", PlayModeTestHarness.GetMemberValue(firstMap, "id")?.ToString());
            var stages = (PlayModeTestHarness.GetMemberValue(firstMap, "stages") as IEnumerable)?.Cast<object>().Where(s => s != null).ToList()
                         ?? new List<object>();
            Assert.Greater(stages.Count, 0, "First campaign map has no stages.");
            object firstStage = stages[0];

            IList myUnits = CreateTypedList(unitConfigType);
            var addedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object src in accountUnits.Concat(catalogUnits))
            {
                if (myUnits.Count >= 3) break;
                object info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                if (info == null) continue;
                string id = PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(id) || !addedIds.Add(id)) continue;
                myUnits.Add(CloneUnitConfigWithCards(src, unitConfigType, cardConfigType, commonType, accountCards, minCardCount: 2));
            }

            IList enemyUnits = CreateTypedList(unitConfigType);
            if (PlayModeTestHarness.TryGetMemberValue(firstStage, "enemyIds", out object enemyIdsObj) && enemyIdsObj is IEnumerable enemyIds)
            {
                foreach (object eidObj in enemyIds)
                {
                    if (enemyUnits.Count >= 3) break;
                    string eid = eidObj?.ToString();
                    if (string.IsNullOrEmpty(eid)) continue;
                    object src = catalogUnits.FirstOrDefault(u =>
                    {
                        object info = PlayModeTestHarness.GetMemberValue(u, "unitInfo");
                        string uid = info != null ? PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() : string.Empty;
                        return string.Equals(uid, eid, StringComparison.OrdinalIgnoreCase);
                    });
                    if (src != null) enemyUnits.Add(src);
                }
            }

            foreach (object src in catalogUnits)
            {
                if (enemyUnits.Count >= 3) break;
                object info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                if (info == null) continue;
                string id = PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() ?? string.Empty;
                if (id.StartsWith("M-", StringComparison.OrdinalIgnoreCase)) enemyUnits.Add(src);
            }

            object bossUnit = null;
            if (PlayModeTestHarness.TryGetMemberValue(firstStage, "bossId", out object bossIdObj) && bossIdObj != null)
            {
                string bossId = bossIdObj.ToString();
                if (!string.IsNullOrEmpty(bossId))
                {
                    bossUnit = catalogUnits.FirstOrDefault(u =>
                    {
                        object info = PlayModeTestHarness.GetMemberValue(u, "unitInfo");
                        string uid = info != null ? PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() : string.Empty;
                        return string.Equals(uid, bossId, StringComparison.OrdinalIgnoreCase);
                    });
                }
            }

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
            PlayModeTestHarness.SetMemberValue(campaignCtrl, "Boss", bossUnit);
            PlayModeTestHarness.SetMemberValue(campaignCtrl, "PlayingStage", Activator.CreateInstance(campaignStageInfoType, firstStage));
            object playerData = PlayModeTestHarness.GetMemberValue(campaignCtrl, "PlayerData");
            if (playerData != null)
            {
                PlayModeTestHarness.SetMemberValue(playerData, "currentPlayingMode", easyModeKey);
            }

            object campaignInit = Activator.CreateInstance(campaignDataType);
            PlayModeTestHarness.SetMemberValue(campaignInit, "myUnits", myUnits);
            PlayModeTestHarness.SetMemberValue(campaignInit, "enemyUnits", enemyUnits);
            PlayModeTestHarness.SetMemberValue(campaignInit, "increasedPower", powerMultiplier);
            PlayModeTestHarness.SetMemberValue(campaignInit, "cards", modeCards);
            PlayModeTestHarness.SetMemberValue(campaignInit, "type", Enum.Parse(campaignModeTypeEnum, "Easy"));

            int stageMapIndex = 0;
            if (PlayModeTestHarness.TryGetMemberValue(firstStage, "mapIndex", out object mapIdxObj) && mapIdxObj != null)
            {
                stageMapIndex = Convert.ToInt32(mapIdxObj);
            }
            object resolvedMap = Enum.IsDefined(mapEnum, stageMapIndex)
                ? Enum.ToObject(mapEnum, stageMapIndex)
                : Enum.Parse(mapEnum, "Earth1");

            object initGameData = Activator.CreateInstance(initGameDataType);
            PlayModeTestHarness.SetMemberValue(initGameData, "gameMode", Enum.Parse(gameModeEnum, "Campaign"));
            PlayModeTestHarness.SetMemberValue(initGameData, "map", resolvedMap);
            PlayModeTestHarness.SetMemberValue(initGameData, "campaignStageData", campaignInit);

            object loadData = Activator.CreateInstance(loadDataType);
            PlayModeTestHarness.SetMemberValue(loadData, "initGameData", initGameData);
            return loadData;
        }

        private static object BuildTutorialLoadSceneData()
        {
            Type loadDataType = PlayModeTestHarness.FindType("RSLoadSceneData");
            Type initGameDataType = PlayModeTestHarness.FindType("Game.RSInitGameData");
            Type gameModeEnum = PlayModeTestHarness.FindType("Game.GameMode");
            Type mapEnum = PlayModeTestHarness.FindType("Game.InGameMap");

            object initGameData = Activator.CreateInstance(initGameDataType);
            PlayModeTestHarness.SetMemberValue(initGameData, "gameMode", Enum.Parse(gameModeEnum, "Tutorial"));
            PlayModeTestHarness.SetMemberValue(initGameData, "map", Enum.Parse(mapEnum, "Earth1"));

            object loadData = Activator.CreateInstance(loadDataType);
            PlayModeTestHarness.SetMemberValue(loadData, "initGameData", initGameData);
            return loadData;
        }

        private static IEnumerator LoadGame01AndWaitForInit(string modeLabel, Action<Component> onReady)
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(Game01SceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, $"Failed to start loading '{Game01SceneName}' ({modeLabel}).");
            while (!loadOp.isDone)
            {
                yield return null;
            }

            Component game01 = null;
            bool initCompleted = false;
            yield return PlayModeTestHarness.WaitUntilOrTimeout(
                () =>
                {
                    game01 = PlayModeTestHarness.FindComponentByTypeName("Game.Game01", includeInactive: true);
                    if (game01 == null) return false;
                    object initVal = PlayModeTestHarness.GetMemberValue(game01, "IsInitAll");
                    return initVal is bool b && b;
                },
                45f,
                $"Game.Game01.IsInitAll for {modeLabel}",
                done => initCompleted = done);

            if (!initCompleted)
            {
                string diagSnap = game01 != null ? ReadBattleSnapshotRaw(game01) : "<Game01 not found>";
                PlayModeTestHarness.DumpActiveSceneDiagnostics($"PORT-09 {modeLabel} IsInitAll timeout");
                Assert.Fail($"Timed out waiting for Game.Game01.IsInitAll in {modeLabel}. Snapshot={diagSnap}");
            }

            onReady?.Invoke(game01);
        }

        private static bool IsGameOverlayClear(Component game01)
        {
            if (game01 == null || !PlayModeTestHarness.TryGetMemberValue(game01, "GameOverlay", out object overlayObj) || overlayObj == null)
            {
                return true;
            }
            if (PlayModeTestHarness.TryGetMemberValue(overlayObj, "_blackBG", out object blackBgObj) &&
                blackBgObj is Component blackBgComp && blackBgComp != null && blackBgComp.gameObject.activeInHierarchy)
            {
                return false;
            }
            if (PlayModeTestHarness.TryGetMemberValue(overlayObj, "_phaseParticlePrefab", out object particleObj) &&
                particleObj is GameObject particleGo && particleGo != null && particleGo.activeInHierarchy)
            {
                return false;
            }
            if (PlayModeTestHarness.TryGetMemberValue(overlayObj, "_phaseBlurringVolume", out object volObj) &&
                volObj != null &&
                PlayModeTestHarness.TryGetMemberValue(volObj, "weight", out object weightObj) &&
                weightObj != null &&
                Convert.ToSingle(weightObj) > 0.01f)
            {
                return false;
            }
            return true;
        }

        private static int ReadBlockedNetworkCount(Type guardType)
        {
            if (guardType == null) return 0;
            try
            {
                object guard = PlayModeTestHarness.GetStaticMemberValue(guardType, "Default");
                return guard != null ? Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard, "BlockedCount")) : 0;
            }
            catch
            {
                return 0;
            }
        }

        private static int ReadModalCacheCount()
        {
            Type mainCtrlType = PlayModeTestHarness.FindType("MainScreenControllers");
            if (mainCtrlType == null) return 0;
            try
            {
                IDictionary cache = PlayModeTestHarness.GetStaticMemberValue(mainCtrlType, "_modalCache") as IDictionary;
                return cache?.Count ?? 0;
            }
            catch
            {
                return 0;
            }
        }

        private static string FormatJsonNumber(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0.000";
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string EscapeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var sb = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ')
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        private static void AppendScenePerfJson(StringBuilder sb, string fieldName, ScenePerfMetrics m, bool trailingComma)
        {
            sb.Append("  \"").Append(fieldName).AppendLine("\": {");
            sb.Append("    \"frames\": ").Append(m.frames.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("    \"avgFrameTimeMs\": ").Append(FormatJsonNumber(m.avgFrameTimeMs)).AppendLine(",");
            sb.Append("    \"p95FrameTimeMs\": ").Append(FormatJsonNumber(m.p95FrameTimeMs)).AppendLine(",");
            sb.Append("    \"avgFps\": ").Append(FormatJsonNumber(m.avgFps)).AppendLine(",");
            sb.Append("    \"minFps\": ").Append(FormatJsonNumber(m.minFps)).AppendLine(",");
            sb.Append("    \"maxFps\": ").AppendLine(FormatJsonNumber(m.maxFps));
            sb.Append("  }").AppendLine(trailingComma ? "," : string.Empty);
        }

        private static string WritePerfAndE2eReportJson(
            int vSyncCount,
            int targetFrameRate,
            ScenePerfMetrics basePerf,
            ScenePerfMetrics battlePerf,
            double[] transitionTimesMs,
            int modalCacheCountBefore,
            int modalCacheCountAfter,
            int gen2GcDelta,
            int pinkMaterialsBase,
            int pinkMaterialsBattle,
            int blockedNetworkCount,
            int networkIssues,
            int exceptions,
            int errors)
        {
            double avgTransitionMs = (transitionTimesMs != null && transitionTimesMs.Length > 0)
                ? transitionTimesMs.Average()
                : 0.0;

            var sb = new StringBuilder(1024);
            sb.AppendLine("{");
            sb.Append("  \"unityVersion\": \"").Append(EscapeJsonString(Application.unityVersion)).AppendLine("\",");
            sb.Append("  \"resolution\": \"").Append(CaptureWidth).Append('x').Append(CaptureHeight).AppendLine("\",");
            sb.Append("  \"vSyncCount\": ").Append(vSyncCount.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"targetFrameRate\": ").Append(targetFrameRate.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            AppendScenePerfJson(sb, "baseScene", basePerf, trailingComma: true);
            AppendScenePerfJson(sb, "battleScene", battlePerf, trailingComma: true);

            sb.Append("  \"transitionTimesMs\": [");
            if (transitionTimesMs != null)
            {
                for (int i = 0; i < transitionTimesMs.Length; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(FormatJsonNumber(transitionTimesMs[i]));
                }
            }
            sb.AppendLine("],");
            sb.Append("  \"avgTransitionMs\": ").Append(FormatJsonNumber(avgTransitionMs)).AppendLine(",");
            sb.Append("  \"modalCacheCountBefore\": ").Append(modalCacheCountBefore.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"modalCacheCountAfter\": ").Append(modalCacheCountAfter.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"gen2GcDelta\": ").Append(gen2GcDelta.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"pinkMaterialsBase\": ").Append(pinkMaterialsBase.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"pinkMaterialsBattle\": ").Append(pinkMaterialsBattle.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"blockedNetworkCount\": ").Append(blockedNetworkCount.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"networkIssues\": ").Append(networkIssues.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"exceptions\": ").Append(exceptions.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"errors\": ").AppendLine(errors.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("}");

            string fullPath = PlayModeTestHarness.ResolveProjectRelativePath(ReportJsonPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(false));
            return fullPath;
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
                    // Best-effort restore of real save files.
                }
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

        private static void ResetSceneDataBestEffort(object sceneLoader)
        {
            if (sceneLoader == null) return;
            try
            {
                PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", null);
            }
            catch
            {
                // Best-effort cleanup of SceneData.
            }
        }

        #endregion

        [UnityTest]
        public IEnumerator Port09_01_FullTutorialAndQuestFlowOffline()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type resCatEnum = PlayModeTestHarness.FindType("ResourceCategories");
            Type gameStorageType = PlayModeTestHarness.FindType("GameStorage");
            Assert.IsNotNull(commonType, "Common type not found.");
            Assert.IsNotNull(storageType, "OfflineStorageRepository type not found.");
            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            Dictionary<string, byte[]> realSaveBackup = null;
            using (var logs = new LogCaptureScope())
            {
                try
                {
                    realSaveBackup = BackupRealSaveFiles(storageType);
                    yield return EnsureOfflineAuthAndEnterBaseScene();

                    // 1. Verify QuestDictionary contains "tutorial" with NV1..NV11.
                    object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
                    object gameStorage = PlayModeTestHarness.GetMemberValue(gameConfig, "GameStorage");
                    IDictionary questDict = PlayModeTestHarness.GetMemberValue(gameStorage, "QuestDictionary") as IDictionary;
                    if (questDict == null || !questDict.Contains("tutorial"))
                    {
                        if (gameStorageType != null && resCatEnum != null)
                        {
                            object reloadTask = PlayModeTestHarness.InvokeStaticMethod(
                                gameStorageType, "ReloadResourceByCategory", Enum.Parse(resCatEnum, "Quest"));
                            yield return PlayModeTestHarness.AwaitTask(reloadTask, 10f);
                        }
                        questDict = PlayModeTestHarness.GetMemberValue(gameStorage, "QuestDictionary") as IDictionary;
                    }

                    Assert.IsNotNull(questDict, "GameStorage.QuestDictionary was null.");
                    Assert.IsTrue(questDict.Contains("tutorial"), "QuestDictionary must contain 'tutorial' key.");
                    object tutorialGroup = questDict["tutorial"];
                    var tutorialItems = (PlayModeTestHarness.GetMemberValue(tutorialGroup, "Achievements") as IEnumerable)?
                        .Cast<object>()
                        .Where(a => a != null)
                        .ToList() ?? new List<object>();
                    var tutorialIds = tutorialItems.Select(a => PlayModeTestHarness.GetMemberValue(a, "Id")?.ToString()).ToList();
                    foreach (var expectedId in TutorialMissionIds)
                    {
                        CollectionAssert.Contains(tutorialIds, expectedId, $"QuestDictionary['tutorial'] missing '{expectedId}'.");
                    }

                    // 2. Verify single-player QuestBtn & BattlepassBtn visible while online buttons stay hidden.
                    Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsNotNull(mainCtrl, "MainScreenControllers not found on BaseScene.");

                    PlayModeTestHarness.TryGetMemberValue(mainCtrl, "QuestBtn", out object questBtnObj);
                    PlayModeTestHarness.TryGetMemberValue(mainCtrl, "questBtn", out object questNotifyObj);
                    Assert.IsTrue(IsObjectActive(questBtnObj) || IsObjectActive(questNotifyObj),
                        "Single-player QuestBtn must be visible/active offline.");

                    PlayModeTestHarness.TryGetMemberValue(mainCtrl, "BattlepassBtn", out object bpBtnObj);
                    PlayModeTestHarness.TryGetMemberValue(mainCtrl, "battlePassBtn", out object bpNotifyObj);
                    PlayModeTestHarness.TryGetMemberValue(mainCtrl, "objBattlePass", out object bpContainerObj);
                    Assert.IsTrue(IsObjectActive(bpBtnObj) || IsObjectActive(bpNotifyObj) || IsObjectActive(bpContainerObj),
                        "Single-player BattlepassBtn must be visible/active offline.");

                    for (int i = 0; i < HiddenOnlineFields.Length; i++)
                    {
                        string fieldName = HiddenOnlineFields[i];
                        Assert.IsTrue(PlayModeTestHarness.TryGetMemberValue(mainCtrl, fieldName, out object value),
                            $"Expected field '{fieldName}' on MainScreenControllers.");
                        Assert.IsTrue(IsObjectInactive(value),
                            $"Online HUD object '{fieldName}' must remain hidden/inactive offline.");
                    }

                    if (PlayModeTestHarness.TryGetMemberValue(mainCtrl, "GameModeModal", out object gameModeModalObj) &&
                        gameModeModalObj is GameObject gameModeModal && gameModeModal != null)
                    {
                        PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenGameModeModal");
                        yield return PlayModeTestHarness.WaitSecondsRealtime(0.25f);
                        Component gameModeCtrl = PlayModeTestHarness.FindComponentByTypeName("GameModeModalController", includeInactive: true);
                        if (gameModeCtrl != null && PlayModeTestHarness.TryGetMemberValue(gameModeCtrl, "ArenaBtn", out object arenaBtnObj))
                        {
                            Assert.IsTrue(IsObjectInactive(arenaBtnObj),
                                "GameModeModalController.ArenaBtn must stay hidden/inactive offline.");
                        }
                        CloseActiveModalIfAny();
                        yield return PlayModeTestHarness.WaitSecondsRealtime(0.3f);
                    }

                    // 3. Drive TutorialController.Do("NV3_1") out-of-order while on NV1 -> assert 0 Logger.Error/exceptions.
                    object tutorialCtrl = PlayModeTestHarness.GetMemberValue(gameConfig, "Tutorial");
                    Assert.IsNotNull(tutorialCtrl, "Common.gameConfig.Tutorial was null.");
                    object tutorialData = PlayModeTestHarness.GetMemberValue(tutorialCtrl, "Data");
                    if (tutorialData == null)
                    {
                        object initTask = PlayModeTestHarness.InvokeMethod(tutorialCtrl, "Init");
                        yield return PlayModeTestHarness.AwaitTask(initTask, 10f);
                        tutorialData = PlayModeTestHarness.GetMemberValue(tutorialCtrl, "Data");
                    }
                    Assert.IsNotNull(tutorialData, "TutorialController.Data was null.");
                    PlayModeTestHarness.SetMemberValue(tutorialData, "CurrentMissionId", "NV1");

                    PlayModeTestHarness.InvokeMethod(tutorialCtrl, "Do", new object[] { "NV3_1", false });
                    yield return null;
                    Assert.AreEqual("NV1", PlayModeTestHarness.GetMemberValue(tutorialData, "CurrentMissionId")?.ToString(),
                        "Out-of-order TutorialController.Do('NV3_1') must not advance CurrentMissionId away from NV1.");
                    Assert.AreEqual(0, logs.ErrorCount, $"Out-of-order TutorialController.Do must not emit Logger.Error:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Out-of-order TutorialController.Do must not throw:\n{logs.FormatFailures()}");

                    // 4. Open Quest modal and capture quest_and_tutorial.png.
                    PlayModeTestHarness.InvokeMethod(mainCtrl, "OpenQuestModal");
                    Component questModal = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            questModal = PlayModeTestHarness.FindComponentByTypeName("QuestModalController", includeInactive: false);
                            if (questModal == null) return false;
                            if (PlayModeTestHarness.TryGetMemberValue(questModal, "Loader", out object loaderObj) &&
                                loaderObj is GameObject loaderGo && loaderGo != null && loaderGo.activeInHierarchy)
                            {
                                return false;
                            }
                            Component activeQuestCtrl = PlayModeTestHarness.FindComponentByTypeName("QuestController", includeInactive: false);
                            if (activeQuestCtrl != null &&
                                PlayModeTestHarness.TryGetMemberValue(activeQuestCtrl, "Loader", out object qLoaderObj) &&
                                qLoaderObj is GameObject qLoaderGo && qLoaderGo != null && qLoaderGo.activeInHierarchy)
                            {
                                return false;
                            }
                            return true;
                        },
                        15f,
                        "QuestModalController to open and finish loading",
                        _ => { });

                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);
                    AuditAndCaptureScreen("QuestAndTutorial", CaptureQuestAndTutorialPath);
                    CloseActiveModalIfAny();
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.3f);

                    // 5. Exercise Game06Tutorial end-to-end to completion.
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildTutorialLoadSceneData());
                    Component game01 = null;
                    yield return LoadGame01AndWaitForInit("Tutorial", g => game01 = g);
                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.6f);

                    PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
                    PlayModeTestHarness.InvokeMethod(game01, "AdvanceTutorialStepForTest");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.4f);

                    int maxStepSeen = ReadTutorialSnapshot(game01).stepIndex;
                    bool completed = ReadTutorialSnapshot(game01).isTutorialCompleted;
                    float deadline = Time.realtimeSinceStartup + 60f;
                    int safetyIterations = 0;

                    while (Time.realtimeSinceStartup < deadline && safetyIterations < 60 && !completed)
                    {
                        safetyIterations++;
                        PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
                        bool advanced = (bool)PlayModeTestHarness.InvokeMethod(game01, "AdvanceTutorialStepForTest");
                        yield return null;
                        yield return PlayModeTestHarness.WaitSecondsRealtime(0.06f);

                        TutorialSnapshot snap = ReadTutorialSnapshot(game01);
                        if (snap.stepIndex > maxStepSeen) maxStepSeen = snap.stepIndex;
                        if (snap.isTutorialCompleted || !advanced)
                        {
                            completed = snap.isTutorialCompleted;
                            break;
                        }
                    }

                    TutorialSnapshot finalSnap = ReadTutorialSnapshot(game01);
                    Debug.Log($"[PORT-09] Game06Tutorial final (iters={safetyIterations}, maxStep={maxStepSeen}): {ReadTutorialSnapshotRaw(game01)}");
                    Assert.IsTrue(finalSnap.hasBattleGuide, "Expected BattleGuide component in Tutorial mode.");
                    Assert.IsTrue(finalSnap.isTutorialCompleted,
                        $"Expected Game06Tutorial to complete offline. Last snapshot: {ReadTutorialSnapshotRaw(game01)}");
                    Assert.GreaterOrEqual(maxStepSeen, 31, $"Expected stepIndex >= 31, got {maxStepSeen}.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    CloseActiveModalIfAny();
                    ResetSceneDataBestEffort(sceneLoader);
                    RestoreFiles(realSaveBackup);
                }
            }
        }

        [UnityTest]
        public IEnumerator Port09_02_EggHatchToRealHeroAndPostBattleAndCivicCentre()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
            Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
            Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");
            Type gameEndType = PlayModeTestHarness.FindType("Game.GameEndScene");
            Type endRewardsType = PlayModeTestHarness.FindType("EndGameRewards");
            Type rewardTileType = PlayModeTestHarness.FindType("EndGameRewardTile");
            Type rewardTypeEnum = PlayModeTestHarness.FindType("RewardType");
            Type tmpTextType = PlayModeTestHarness.FindType("TMPro.TextMeshProUGUI");

            Assert.IsNotNull(commonType, "Common type not found.");
            Assert.IsNotNull(storageType, "OfflineStorageRepository type not found.");
            Assert.IsNotNull(authType, "OfflineAuthProvider type not found.");
            Assert.IsNotNull(guardType, "OfflineNetworkGuard type not found.");
            Assert.IsNotNull(routerType, "OfflineRpcRouter type not found.");
            Assert.IsNotNull(gameEndType, "Game.GameEndScene type not found.");
            Assert.IsNotNull(endRewardsType, "EndGameRewards type not found.");
            Assert.IsNotNull(rewardTileType, "EndGameRewardTile type not found.");
            Assert.IsNotNull(rewardTypeEnum, "RewardType enum not found.");
            Assert.IsNotNull(tmpTextType, "TMPro.TextMeshProUGUI type not found.");

            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port09_Hatch_" + Guid.NewGuid().ToString("N"));
            Dictionary<string, byte[]> realSaveBackup = null;
            Dictionary<object, object> buildingsOnMapBackup = null;
            GameObject tempEndRoot = null;

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    realSaveBackup = BackupRealSaveFiles(storageType);
                    yield return EnsureOfflineAuthAndEnterBaseScene();

                    // 1. Reproduce GameEndScene.RenderRewards with duplicate R-01 keys -> assert 0 ArgumentException.
                    tempEndRoot = new GameObject("Port09_TempGameEndTest", typeof(RectTransform), typeof(Canvas));
                    GameObject listGo = new GameObject("RewardList", typeof(RectTransform));
                    listGo.transform.SetParent(tempEndRoot.transform, false);
                    Component rewardList = listGo.AddComponent(endRewardsType);
                    PlayModeTestHarness.SetMemberValue(rewardList, "_listRTF", listGo.GetComponent<RectTransform>());

                    GameObject templateGo = new GameObject("TileTemplate", typeof(RectTransform));
                    templateGo.transform.SetParent(tempEndRoot.transform, false);
                    templateGo.SetActive(false);

                    GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(templateGo.transform, false);
                    GameObject qtyGo = new GameObject("Qty", typeof(RectTransform));
                    qtyGo.transform.SetParent(templateGo.transform, false);
                    Component qtyLabel = qtyGo.AddComponent(tmpTextType);

                    Component tileTemplate = templateGo.AddComponent(rewardTileType);
                    PlayModeTestHarness.SetMemberValue(tileTemplate, "_icon", iconGo.GetComponent<Image>());
                    PlayModeTestHarness.SetMemberValue(tileTemplate, "_quantityLabel", qtyLabel);
                    PlayModeTestHarness.SetMemberValue(rewardList, "_tileTemplate", tileTemplate);

                    Component gameEnd = tempEndRoot.AddComponent(gameEndType);
                    PlayModeTestHarness.SetMemberValue(gameEnd, "_rewardList", rewardList);

                    Type rewardDictType = typeof(Dictionary<,>).MakeGenericType(rewardTypeEnum, typeof(List<string>));
                    IDictionary dupRewards = (IDictionary)Activator.CreateInstance(rewardDictType);
                    dupRewards.Add(Enum.Parse(rewardTypeEnum, "Resource"), new List<string> { "R-01", "R-01", "R-11", "R-01" });
                    dupRewards.Add(Enum.Parse(rewardTypeEnum, "Rune"), new List<string> { "card-a", "card-b" });
                    dupRewards.Add(Enum.Parse(rewardTypeEnum, "Unit"), new List<string> { "unit-a" });
                    var qtyDict = new Dictionary<string, int>
                    {
                        ["R-01"] = 650,
                        ["R-11"] = 5
                    };

                    PlayModeTestHarness.InvokeMethod(gameEnd, "RenderRewards", new object[] { dupRewards, qtyDict });
                    yield return null;
                    yield return null;

                    Assert.AreEqual(4, listGo.transform.childCount,
                        "Duplicate R-01 keys must aggregate cleanly into 4 unique reward tiles (R-01, R-11, R-31, R-29).");
                    Assert.IsFalse(logs.Exceptions.Any(e => e.IndexOf("ArgumentException", StringComparison.OrdinalIgnoreCase) >= 0),
                        $"GameEndScene.RenderRewards threw ArgumentException on duplicate R-01:\n{logs.FormatFailures()}");
                    UnityEngine.Object.Destroy(tempEndRoot);
                    tempEndRoot = null;

                    // 2. Open CivicCentreUI (CivicCentreLevel + LandInformation) -> Loader hides, 0 InvalidOperationException / JsonReaderException.
                    AsyncOperation civicOp = SceneManager.LoadSceneAsync(CivicCentreSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(civicOp, $"Failed to start loading '{CivicCentreSceneName}'.");
                    while (!civicOp.isDone)
                    {
                        yield return null;
                    }

                    Component civicCtrl = null;
                    Component civicLevel = null;
                    Component landInfo = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            civicCtrl = PlayModeTestHarness.FindComponentByTypeName("CivicCentreController", includeInactive: true);
                            civicLevel = PlayModeTestHarness.FindComponentByTypeName("CivicCentreLevel", includeInactive: true);
                            landInfo = PlayModeTestHarness.FindComponentByTypeName("LandInformation", includeInactive: true);
                            return civicCtrl != null || civicLevel != null || landInfo != null;
                        },
                        20f,
                        "CivicCentreUI controllers to load");

                    // Ensure LandInformation runs if present and active.
                    if (landInfo != null && landInfo.gameObject.activeInHierarchy)
                    {
                        PlayModeTestHarness.InvokeMethod(landInfo, "RefreshUI");
                        yield return null;
                    }

                    // Ensure CivicCentreLevel Start() executes if it lives on a secondary tab.
                    if (civicLevel != null && !civicLevel.gameObject.activeInHierarchy && civicCtrl != null)
                    {
                        PlayModeTestHarness.TryGetMemberValue(civicCtrl, "tabController", out object tabCtrl);
                        if (tabCtrl != null &&
                            PlayModeTestHarness.TryGetMemberValue(tabCtrl, "tabs", out object tabsObj) &&
                            tabsObj is IList tabsList)
                        {
                            for (int t = 0; t < tabsList.Count; t++)
                            {
                                PlayModeTestHarness.InvokeMethod(civicCtrl, "SelectTab", new object[] { t });
                                yield return null;
                                if (civicLevel.gameObject.activeInHierarchy) break;
                            }
                        }
                    }

                    if (civicLevel != null)
                    {
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () =>
                            {
                                bool loaderHidden = true;
                                if (PlayModeTestHarness.TryGetMemberValue(civicLevel, "Loader", out object loaderObj) &&
                                    loaderObj is GameObject loaderGo && loaderGo != null)
                                {
                                    loaderHidden = !loaderGo.activeInHierarchy;
                                }
                                IDictionary rewardListDict = PlayModeTestHarness.GetMemberValue(civicLevel, "RewardList") as IDictionary;
                                return loaderHidden && rewardListDict != null && rewardListDict.Contains("hero_level");
                            },
                            15f,
                            "CivicCentreLevel to populate RewardList and hide Loader");

                        IDictionary heroLevels = PlayModeTestHarness.GetMemberValue(civicLevel, "RewardList") as IDictionary;
                        var levelItems = (PlayModeTestHarness.GetMemberValue(heroLevels["hero_level"], "Achievements") as IEnumerable)?
                            .Cast<object>().ToList() ?? new List<object>();
                        Assert.AreEqual(30, levelItems.Count, "CivicCentreLevel must load 30 hero_level milestones.");
                    }

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);
                    Assert.IsFalse(logs.Exceptions.Any(e => e.IndexOf("InvalidOperationException", StringComparison.OrdinalIgnoreCase) >= 0),
                        $"CivicCentreUI threw InvalidOperationException:\n{logs.FormatFailures()}");
                    Assert.IsFalse(logs.Exceptions.Any(e => e.IndexOf("JsonReaderException", StringComparison.OrdinalIgnoreCase) >= 0),
                        $"CivicCentreUI threw JsonReaderException:\n{logs.FormatFailures()}");
                    AuditAndCaptureScreen("CivicCentreUI", CaptureCivicCentrePath);

                    // 3. Load HatchingEggUI + verify OfflineRpcRouter real egg hatch (UNIT-0 -> Skip -> Collect -> U-xx Hero).
                    object defaultStorage = PlayModeTestHarness.GetStaticMemberValue(storageType, "Default");
                    Assert.IsNotNull(defaultStorage, "OfflineStorageRepository.Default was null.");
                    buildingsOnMapBackup = SnapshotBuildingsOnMap();
                    SeedBuildingInStorage(storageType, defaultStorage, "bld-006", "BD-08", "-2,-1");
                    PlayModeTestHarness.InvokeMethod(defaultStorage, "FlushPendingWrites");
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
                    Assert.IsFalse(HasVisibleAlertContaining("Unknown Error"),
                        "HatchingEggUI must not display an 'Unknown Error' alert popup.");
                    AuditAndCaptureScreen("HatchingAltar", CaptureHatchingAltarPath);

                    object router = CreateIsolatedBackend(storageType, authType, guardType, routerType, tempDir, out object isolatedStorage, out object session);
                    SeedBuildingInStorage(storageType, isolatedStorage, "bld-006", "BD-08", "-2,-1");
                    object unitsBeforeObj = null;
                    yield return InvokeRpcAndCapture(router, "ListResource", new object[] { session, "unit", "" }, r => unitsBeforeObj = r);
                    var unitsBefore = (unitsBeforeObj as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();

                    bool started = false;
                    yield return InvokeRpcAndCapture(router, "StartProduceToMap", new object[] { session, "bld-006", "-2,-1", "UNIT-0", 1, 101, false }, r => started = (bool)r);
                    Assert.IsTrue(started, "StartProduceToMap(UNIT-0, slot 101) must succeed.");

                    bool skipped = false;
                    yield return InvokeRpcAndCapture(router, "SkipProduceJob", new object[] { session, "bld-006", "-2,-1", "UNIT-0", 1, 101, "R-02", 10 }, r => skipped = (bool)r);
                    Assert.IsTrue(skipped, "SkipProduceJob(UNIT-0, slot 101) must succeed.");

                    object onMapObj = null;
                    yield return InvokeRpcAndCapture(router, "ListResourceOnMap", new object[] { session, new[] { "bld-006" } }, r => onMapObj = r);
                    object bld006 = FindResourceById(onMapObj as IEnumerable, "bld-006");
                    Assert.IsNotNull(bld006, "Expected bld-006 on map.");
                    IDictionary pending = PlayModeTestHarness.GetMemberValue(bld006, "PendingResources") as IDictionary;
                    string pendingKey = pending?.Keys.Cast<object>().Select(k => k?.ToString()).FirstOrDefault(k => k != null && k.EndsWith(".101", StringComparison.Ordinal));
                    Assert.IsFalse(string.IsNullOrEmpty(pendingKey), "Expected pending rolled hero entry for slot 101.");
                    string rolledHeroId = pendingKey.Split('.')[0];
                    StringAssert.StartsWith("U-", rolledHeroId, $"Expected real catalog U-xx hero ID, got '{rolledHeroId}'.");
                    StringAssert.DoesNotStartWith("UNIT-", rolledHeroId, "Pending hero ID must not be raw UNIT-0.");

                    bool collected = false;
                    yield return InvokeRpcAndCapture(router, "CollectResources", new object[] { session, "bld-006", 101 }, r => collected = (bool)r);
                    Assert.IsTrue(collected, "CollectResources(bld-006, 101) must succeed.");

                    object unitsAfterObj = null;
                    yield return InvokeRpcAndCapture(router, "ListResource", new object[] { session, "unit", "" }, r => unitsAfterObj = r);
                    var unitsAfter = (unitsAfterObj as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.AreEqual(unitsBefore.Count + 1, unitsAfter.Count, "CollectResources must add 1 real hero unit.");
                    Assert.IsTrue(unitsAfter.Any(u =>
                        string.Equals(PlayModeTestHarness.GetMemberValue(u, "Category")?.ToString(), "unit", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(PlayModeTestHarness.GetMemberValue(u, "ResourceId")?.ToString(), rolledHeroId, StringComparison.OrdinalIgnoreCase)),
                        $"Expected new unit resource with ResourceId '{rolledHeroId}' in player Resources.");

                    bool stopIdempotent = false;
                    yield return InvokeRpcAndCapture(router, "StopProduceToMap", new object[] { session, "bld-006", "-2,-1", "UNIT-0", 1, 101 }, r => stopIdempotent = (bool)r);
                    Assert.IsTrue(stopIdempotent, "StopProduceToMap after CollectResources must return true safely.");
                    Assert.IsFalse(HasVisibleAlertContaining("Unknown Error"),
                        "HatchingEggUI must not show 'Unknown Error' after egg hatch flow.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors:\n{logs.FormatFailures()}");
                }
                finally
                {
                    if (tempEndRoot != null)
                    {
                        UnityEngine.Object.Destroy(tempEndRoot);
                    }
                    Time.timeScale = 1f;
                    object cleanupDefault = PlayModeTestHarness.GetStaticMemberValue(storageType, "Default");
                    if (cleanupDefault != null) PlayModeTestHarness.InvokeMethod(cleanupDefault, "FlushPendingWrites");
                    RestoreFiles(realSaveBackup);
                    RestoreBuildingsOnMap(buildingsOnMapBackup);
                    DeleteTempDirBestEffort(tempDir);
                }
            }
        }

        [UnityTest]
        public IEnumerator Port09_03_HighFpsAndUiTransitionBenchmark()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
            Assert.IsNotNull(commonType, "Common type not found.");
            Assert.IsNotNull(storageType, "OfflineStorageRepository type not found.");
            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            Dictionary<string, byte[]> realSaveBackup = null;
            ScenePerfMetrics basePerf = default;
            ScenePerfMetrics battlePerf = default;
            var transitionTimesMs = new double[CardDeskTransitionCount];
            int modalCacheBefore = 0;
            int modalCacheAfter = 0;
            int gen2GcDelta = 0;
            int pinkMaterialsBase = 0;
            int pinkMaterialsBattle = 0;
            int recordedVSync = -1;
            int recordedTargetFps = 0;
            bool reportWritten = false;

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    realSaveBackup = BackupRealSaveFiles(storageType);

                    // 1. Boot SplashScene -> BaseScene, verify vSyncCount == 0 & high FPS cap, sample 120 frames (skip 15 warmup).
                    yield return EnsureOfflineAuthAndEnterBaseScene();
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.4f);

                    recordedVSync = QualitySettings.vSyncCount;
                    recordedTargetFps = Application.targetFrameRate;
                    Assert.AreEqual(0, recordedVSync, "Expected QualitySettings.vSyncCount == 0.");
                    Assert.IsTrue(recordedTargetFps == -1 || recordedTargetFps >= 60,
                        $"Expected Application.targetFrameRate uncapped (-1) or >= 60, got {recordedTargetFps}.");

                    yield return SampleFrameTimes(WarmupFrames, BaseSampleFrames, m => basePerf = m);
                    pinkMaterialsBase = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> baseMatDiags);
                    Assert.AreEqual(0, pinkMaterialsBase,
                        $"Expected 0 pink materials on BaseScene.\n{string.Join("\n", baseMatDiags.Take(25))}");

                    // 2. Time 3x BaseScene -> CardDesk -> BaseScene transitions (verify cached modal handles).
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
                    modalCacheBefore = ReadModalCacheCount();
                    int gen2Before = GC.CollectionCount(2);

                    for (int i = 0; i < CardDeskTransitionCount; i++)
                    {
                        var sw = Stopwatch.StartNew();

                        AsyncOperation toCardDeskOp = SceneManager.LoadSceneAsync(CardDeskSceneName, LoadSceneMode.Single);
                        Assert.IsNotNull(toCardDeskOp, $"Failed to load '{CardDeskSceneName}' (iteration {i + 1}).");
                        while (!toCardDeskOp.isDone)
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
                                if (PlayModeTestHarness.TryGetMemberValue(cardDesk, "Loader", out object loaderObj) &&
                                    loaderObj is GameObject loaderGo && loaderGo != null)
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
                            $"CardDesk load iteration {i + 1}");

                        AsyncOperation toBaseOp = SceneManager.LoadSceneAsync(BaseSceneName, LoadSceneMode.Single);
                        Assert.IsNotNull(toBaseOp, $"Failed to reload '{BaseSceneName}' (iteration {i + 1}).");
                        while (!toBaseOp.isDone)
                        {
                            yield return null;
                        }

                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () => PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true) != null,
                            20f,
                            $"BaseScene reload iteration {i + 1}");
                        yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);

                        sw.Stop();
                        transitionTimesMs[i] = sw.Elapsed.TotalMilliseconds;
                        Debug.Log($"[PORT-09] Transition {i + 1}/{CardDeskTransitionCount} BaseScene->CardDesk->BaseScene: {FormatJsonNumber(transitionTimesMs[i])} ms");
                    }

                    gen2GcDelta = GC.CollectionCount(2) - gen2Before;
                    modalCacheAfter = ReadModalCacheCount();
                    Assert.Greater(modalCacheAfter, 0, "Expected MainScreenControllers._modalCache to retain cached modal handles across scene switches.");
                    Assert.GreaterOrEqual(modalCacheAfter, modalCacheBefore,
                        "Expected cached modal handle count not to shrink across BaseScene <-> CardDesk transitions.");

                    // 3. Launch Game01 (Campaign) and sample battle FPS/frame-time (90 frames, skip 15 warmup).
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildCampaignLoadSceneData(commonType));
                    Component game01 = null;
                    yield return LoadGame01AndWaitForInit("Campaign", g => game01 = g);

                    BattleSnapshot snap = ReadBattleSnapshot(game01);
                    SkipDialogueIfActive(game01, snap);
                    if (snap.currentPhase == "BeforeInitPhase" && !snap.isGameOver)
                    {
                        PlayModeTestHarness.InvokeMethod(game01, "TriggerEndTurnForTest");
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () =>
                            {
                                BattleSnapshot s = ReadBattleSnapshot(game01);
                                SkipDialogueIfActive(game01, s);
                                return s.isGameOver || (s.isReadyForInput && s.currentTurn >= 1 && s.currentPhase != "BeforeInitPhase");
                            },
                            25f,
                            "Campaign battle to enter Turn 1");
                    }

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            BattleSnapshot s = ReadBattleSnapshot(game01);
                            SkipDialogueIfActive(game01, s);
                            return s.isGameOver || IsGameOverlayClear(game01);
                        },
                        12f,
                        "Campaign GameOverlay clear",
                        _ => { });
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.4f);

                    yield return SampleFrameTimes(WarmupFrames, BattleSampleFrames, m => battlePerf = m);
                    pinkMaterialsBattle = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> battleMatDiags);
                    Assert.AreEqual(0, pinkMaterialsBattle,
                        $"Expected 0 pink materials on Game01 Battle.\n{string.Join("\n", battleMatDiags.Take(25))}");

                    // 4. Write report JSON & assert 0 pink mats, 0 network errors, 0 exceptions, 0 errors.
                    int blockedCount = ReadBlockedNetworkCount(guardType);
                    string fullReportPath = WritePerfAndE2eReportJson(
                        recordedVSync,
                        recordedTargetFps,
                        basePerf,
                        battlePerf,
                        transitionTimesMs,
                        modalCacheBefore,
                        modalCacheAfter,
                        gen2GcDelta,
                        pinkMaterialsBase,
                        pinkMaterialsBattle,
                        blockedCount,
                        logs.NetworkIssueCount,
                        logs.ExceptionCount,
                        logs.ErrorCount);
                    reportWritten = true;

                    Assert.IsTrue(File.Exists(fullReportPath), $"Expected report file '{fullReportPath}'.");
                    Assert.Greater(new FileInfo(fullReportPath).Length, 0L, "perf_and_e2e_report.json must not be empty.");
                    Debug.Log(
                        $"[PORT-09] Report written to '{fullReportPath}': " +
                        $"Base={FormatJsonNumber(basePerf.avgFps)}fps ({FormatJsonNumber(basePerf.avgFrameTimeMs)}ms), " +
                        $"Battle={FormatJsonNumber(battlePerf.avgFps)}fps ({FormatJsonNumber(battlePerf.avgFrameTimeMs)}ms), " +
                        $"avgTransition={FormatJsonNumber(transitionTimesMs.Average())}ms, " +
                        $"modalCache={modalCacheBefore}->{modalCacheAfter}, gen2GcDelta={gen2GcDelta}.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors:\n{logs.FormatFailures()}");
                }
                finally
                {
                    if (!reportWritten)
                    {
                        try
                        {
                            WritePerfAndE2eReportJson(
                                recordedVSync,
                                recordedTargetFps,
                                basePerf,
                                battlePerf,
                                transitionTimesMs,
                                modalCacheBefore,
                                modalCacheAfter,
                                gen2GcDelta,
                                pinkMaterialsBase,
                                pinkMaterialsBattle,
                                ReadBlockedNetworkCount(guardType),
                                logs.NetworkIssueCount,
                                logs.ExceptionCount,
                                logs.ErrorCount);
                        }
                        catch
                        {
                            // Best-effort diagnostics write on early failure.
                        }
                    }

                    Time.timeScale = 1f;
                    ResetSceneDataBestEffort(sceneLoader);
                    RestoreFiles(realSaveBackup);
                }
            }
        }
    }
}
