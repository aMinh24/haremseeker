using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HaremSeeker.PlayModeTests
{
    [TestFixture]
    public sealed class Port08RegressionAndPerfPlayModeTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";
        private const string Game01SceneName = "Game01";

        private const int CaptureWidth = 1920;
        private const int CaptureHeight = 1080;
        private const float MaxPinkPixelRatio = 0.0005f;
        private const float MinNonBlackRatio = 0.2f;

        private const int WarmupFrames = 10;
        private const int BaseSampleFrames = 90;
        private const int BattleSampleFrames = 60;

        private const string CaptureBaseScenePath = "Logs/QA/PORT-08/1/agent/final_basescene.png";
        private const string CaptureBattleScenePath = "Logs/QA/PORT-08/1/agent/final_battle.png";
        private const string PerfMetricsJsonPath = "Logs/QA/PORT-08/1/agent/perf_metrics.json";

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

        private struct ScenePerfMetrics
        {
            public int frames;
            public double avgFrameTimeMs;
            public double p95FrameTimeMs;
            public double avgFps;
            public double minFps;
            public double maxFps;
        }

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

        private static bool SkipDialogueIfActive(Component game01, BattleSnapshot s)
        {
            if (!s.hasActiveDialogue)
            {
                return false;
            }

            object skipped = PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
            return skipped is bool b && b;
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

            var metrics = new ScenePerfMetrics
            {
                frames = sampleFrames,
                avgFrameTimeMs = avgFrameTimeMs,
                p95FrameTimeMs = p95FrameTimeMs,
                avgFps = avgFps,
                minFps = minFps,
                maxFps = maxFps
            };

            onComplete?.Invoke(metrics);
        }

        private static int AuditAndCaptureScreen(string label, string outputPath)
        {
            int pinkMaterialCount = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> matDiagnostics);
            Assert.AreEqual(0, pinkMaterialCount,
                $"Expected 0 broken/pink materials on {label}.\n{string.Join("\n", matDiagnostics.Take(25))}");

            Time.timeScale = 1f;
            CaptureStats capture = PlayModeTestHarness.CaptureActiveScenePng(outputPath, CaptureWidth, CaptureHeight);
            Debug.Log($"[PORT-08] {label} capture: {capture}");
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

        private static IEnumerator InvokeRpcAndCapture(object router, string methodName, object[] args, Action<object> onResult)
        {
            object task = PlayModeTestHarness.InvokeMethod(router, methodName, args);
            yield return PlayModeTestHarness.AwaitTask(task, 5f, onResult);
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
            object router = Activator.CreateInstance(routerType, new object[] { storage, auth, guard, null });
            session = PlayModeTestHarness.InvokeMethod(auth, "GetSession");
            return router;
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

        private static List<string> ToStringList(object enumerableObj)
        {
            return (enumerableObj as IEnumerable)?.Cast<object>()
                .Select(x => x?.ToString())
                .Where(s => s != null)
                .ToList() ?? new List<string>();
        }

        private static IList CreateTypedList(Type elementType)
        {
            Type listType = typeof(List<>).MakeGenericType(elementType);
            return (IList)Activator.CreateInstance(listType);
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
                    object cardClone = Activator.CreateInstance(cardConfigType, cardInfo);
                    PlayModeTestHarness.InvokeMethod(clone, "addCard", cardClone);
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
                    object cardClone = Activator.CreateInstance(cardConfigType, cardInfo);
                    PlayModeTestHarness.InvokeMethod(clone, "addCard", cardClone);
                    currentCardCount++;
                }
            }

            if (currentCardCount < minCardCount)
            {
                int needed = minCardCount - currentCardCount;
                object generatedCards = PlayModeTestHarness.InvokeStaticMethod(commonType, "genCardList", "PORT08", needed);
                if (generatedCards is IEnumerable genEnumerable)
                {
                    foreach (object cardInfo in genEnumerable)
                    {
                        if (cardInfo == null) continue;
                        object cardClone = Activator.CreateInstance(cardConfigType, cardInfo);
                        PlayModeTestHarness.InvokeMethod(clone, "addCard", cardClone);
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

            Assert.IsNotNull(loadDataType, "RSLoadSceneData type not found.");
            Assert.IsNotNull(initGameDataType, "Game.RSInitGameData type not found.");
            Assert.IsNotNull(campaignDataType, "Game.RSInitCampaignData type not found.");
            Assert.IsNotNull(campaignModeTypeEnum, "Game.RSInitCampaignModeType enum not found.");
            Assert.IsNotNull(campaignStageModeEnum, "CampaignStageMode enum not found.");
            Assert.IsNotNull(campaignStageInfoType, "CampaignStageInfo type not found.");
            Assert.IsNotNull(gameModeEnum, "Game.GameMode enum not found.");
            Assert.IsNotNull(mapEnum, "Game.InGameMap enum not found.");
            Assert.IsNotNull(unitConfigType, "UnitConfig type not found.");
            Assert.IsNotNull(cardConfigType, "CardConfig type not found.");

            object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
            object campaignCtrl = PlayModeTestHarness.GetMemberValue(gameConfig, "Campaign");
            Assert.IsNotNull(campaignCtrl, "Common.gameConfig.Campaign was null.");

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
            string firstMapId = PlayModeTestHarness.GetMemberValue(firstMap, "id")?.ToString();
            PlayModeTestHarness.InvokeMethod(campaignCtrl, "GetMap", firstMapId);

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
                    if (src != null)
                    {
                        enemyUnits.Add(src);
                    }
                }
            }

            foreach (object src in catalogUnits)
            {
                if (enemyUnits.Count >= 3) break;
                object info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                if (info == null) continue;
                string id = PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() ?? string.Empty;
                if (id.StartsWith("M-", StringComparison.OrdinalIgnoreCase))
                {
                    enemyUnits.Add(src);
                }
            }

            Assert.Greater(myUnits.Count, 0, "Expected ally units for Campaign battle.");
            Assert.Greater(enemyUnits.Count, 0, "Expected enemy units for Campaign battle.");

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
                PlayModeTestHarness.DumpActiveSceneDiagnostics($"PORT-08 {modeLabel} IsInitAll timeout");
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
                blackBgObj is Component blackBgComp &&
                blackBgComp != null &&
                blackBgComp.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (PlayModeTestHarness.TryGetMemberValue(overlayObj, "_phaseParticlePrefab", out object particleObj) &&
                particleObj is GameObject particleGo &&
                particleGo != null &&
                particleGo.activeInHierarchy)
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
            if (guardType == null)
            {
                return 0;
            }

            try
            {
                object guard = PlayModeTestHarness.GetStaticMemberValue(guardType, "Default");
                if (guard == null)
                {
                    return 0;
                }
                return Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard, "BlockedCount"));
            }
            catch
            {
                return 0;
            }
        }

        private static string FormatJsonNumber(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return "0.000";
            }
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string EscapeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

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

        private static string WritePerfMetricsJson(
            ScenePerfMetrics basePerf,
            ScenePerfMetrics battlePerf,
            int pinkMaterialsBase,
            int pinkMaterialsBattle,
            int blockedNetworkCount,
            int networkIssues,
            int exceptions,
            int errors)
        {
            var sb = new StringBuilder(512);
            sb.AppendLine("{");
            sb.Append("  \"unityVersion\": \"").Append(EscapeJsonString(Application.unityVersion)).AppendLine("\",");
            sb.Append("  \"resolution\": \"").Append(CaptureWidth).Append('x').Append(CaptureHeight).AppendLine("\",");
            AppendScenePerfJson(sb, "baseScene", basePerf, trailingComma: true);
            AppendScenePerfJson(sb, "battleScene", battlePerf, trailingComma: true);
            sb.Append("  \"pinkMaterialsBase\": ").Append(pinkMaterialsBase.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"pinkMaterialsBattle\": ").Append(pinkMaterialsBattle.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"blockedNetworkCount\": ").Append(blockedNetworkCount.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"networkIssues\": ").Append(networkIssues.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"exceptions\": ").Append(exceptions.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"errors\": ").AppendLine(errors.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("}");

            string fullPath = PlayModeTestHarness.ResolveProjectRelativePath(PerfMetricsJsonPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(false));
            return fullPath;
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

        private static Dictionary<string, byte[]> BackupRealSaveFiles(Type storageType)
        {
            if (storageType == null)
            {
                return null;
            }

            object defaultStorage = PlayModeTestHarness.GetStaticMemberValue(storageType, "Default");
            string realSaveDir = defaultStorage != null
                ? PlayModeTestHarness.GetMemberValue(defaultStorage, "BaseDirectory")?.ToString()
                : null;
            if (string.IsNullOrEmpty(realSaveDir))
            {
                return null;
            }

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

        private static void ResetSceneDataBestEffort(object sceneLoader)
        {
            if (sceneLoader == null)
            {
                return;
            }

            try
            {
                PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", null);
            }
            catch
            {
                // Best-effort cleanup of SceneData.
            }
        }

        [UnityTest]
        public IEnumerator Port08_01_E2EOfflineRegressionAndPerfMetrics()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
            Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
            Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");

            Assert.IsNotNull(commonType, "Common type not found.");
            Assert.IsNotNull(storageType, "OfflineStorageRepository type not found.");
            Assert.IsNotNull(authType, "OfflineAuthProvider type not found.");
            Assert.IsNotNull(guardType, "OfflineNetworkGuard type not found.");
            Assert.IsNotNull(routerType, "OfflineRpcRouter type not found.");

            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port08_E2E_" + Guid.NewGuid().ToString("N"));
            Dictionary<string, byte[]> realSaveBackup = null;

            ScenePerfMetrics basePerf = default;
            ScenePerfMetrics battlePerf = default;
            int pinkMaterialsBase = 0;
            int pinkMaterialsBattle = 0;
            bool metricsWritten = false;

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    // 1. Boot SplashScene -> BaseScene, sample 90 frames (skip 10 warmup), assert 0 pink mats, capture 1920x1080 PNG.
                    yield return EnsureOfflineAuthAndEnterBaseScene();
                    realSaveBackup = BackupRealSaveFiles(storageType);

                    Component mainCtrl = PlayModeTestHarness.FindComponentByTypeName("MainScreenControllers", includeInactive: true);
                    Assert.IsNotNull(mainCtrl, "Expected MainScreenControllers on BaseScene.");

                    yield return SampleFrameTimes(WarmupFrames, BaseSampleFrames, m => basePerf = m);
                    pinkMaterialsBase = AuditAndCaptureScreen("FinalBaseScene", CaptureBaseScenePath);

                    // 2. Save/Restart round-trip across offline_state.json, campaign_data.json, and roguelike_state.json (isolated tempDir).
                    object router1 = CreateIsolatedBackend(storageType, authType, guardType, routerType, tempDir, out object storage1, out object session1);
                    Assert.IsNotNull(storage1, "Isolated OfflineStorageRepository instance was null.");

                    // Seed required buildings locally (fresh save starts with BD-14 only).
                    object seedState = PlayModeTestHarness.InvokeMethod(storage1, "LoadOrCreateState");
                    IList seedResources = PlayModeTestHarness.GetMemberValue(seedState, "Resources") as IList;
                    object seedCastle = PlayModeTestHarness.GetMemberValue(seedState, "Castle");
                    IList seedSlots = PlayModeTestHarness.GetMemberValue(seedCastle, "Slots") as IList;
                    Assert.IsNotNull(seedResources, "seedState.Resources was null.");
                    string seedNow = DateTime.UtcNow.ToString("O");
                    seedResources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", "bld-002", "BD-02", "-2,1", seedNow));
                    seedResources.Add(PlayModeTestHarness.InvokeStaticMethod(storageType, "CreateBuildingInstance", "bld-009", "BD-02", string.Empty, seedNow));
                    if (seedSlots != null && !seedSlots.Contains("-2,1")) seedSlots.Add("-2,1");
                    PlayModeTestHarness.InvokeMethod(storage1, "SaveState", seedState);

                    int r01Start = 0, r02Start = 0, r11Start = 0;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-01" }, r => r01Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-02" }, r => r02Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-11" }, r => r11Start = Convert.ToInt32(r));

                    // Building placement & unit assignment (offline_state.json).
                    bool placedBuilding = false;
                    yield return InvokeRpcAndCapture(router1, "AddResourceToMap", new object[] { session1, "bld-009", "-6,0", "R-01" }, r => placedBuilding = (bool)r);
                    Assert.IsTrue(placedBuilding, "AddResourceToMap(bld-009, '-6,0', 'R-01') must succeed.");

                    bool assignedUnit = false;
                    yield return InvokeRpcAndCapture(router1, "AddUnitToMap", new object[] { session1, "bld-002", "-2,1", "R-01", "unit-001" }, r => assignedUnit = (bool)r);
                    Assert.IsTrue(assignedUnit, "AddUnitToMap(bld-002, unit-001) must succeed.");

                    // Deck edit & resource mutation (offline_state.json).
                    bool addedCard = false;
                    yield return InvokeRpcAndCapture(router1, "AddResourceToUnit", new object[] { session1, "unit-001", "card-004" }, r => addedCard = (bool)r);
                    Assert.IsTrue(addedCard, "AddResourceToUnit(unit-001, card-004) must succeed.");

                    bool removedCard = false;
                    yield return InvokeRpcAndCapture(router1, "DeleteResourceToUnit", new object[] { session1, "unit-001", "card-001" }, r => removedCard = (bool)r);
                    Assert.IsTrue(removedCard, "DeleteResourceToUnit(unit-001, card-001) must succeed.");

                    bool soldRune = false;
                    yield return InvokeRpcAndCapture(router1, "SellRune", new object[] { session1, new[] { "card-005" }, 0 }, r => soldRune = (bool)r);
                    Assert.IsTrue(soldRune, "SellRune(['card-005'], 0) must succeed (+100 R-01).");

                    // Campaign clear (campaign_data.json: +500 R-01, +2 R-02, +2 R-11).
                    object clear1 = null;
                    yield return InvokeRpcAndCapture(router1, "RecordCampaignStageClear", new object[] { session1, "map-01", "MS-01", "normal", 3, "S", true }, r => clear1 = r);
                    Assert.IsNotNull(clear1, "RecordCampaignStageClear returned null.");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(clear1, "FirstClearRewardGranted"), "First clear must grant first-clear reward.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(clear1, "AlreadyClaimed"), "First clear must not report AlreadyClaimed.");

                    // Roguelike run start & node reward (roguelike_state.json).
                    const string startMeta =
                        "{\"current_minimap_pos\":\"0,0\",\"currentNode\":\"start\",\"obol\":120,\"turn_passed\":1," +
                        "\"hp_percentage_by_unit_ids\":{\"U-01\":0.8,\"U-02\":1.0,\"U-03\":1.0}}";
                    object runMap = null;
                    yield return InvokeRpcAndCapture(router1, "StartRoguelikeRun", new object[] { session1, startMeta, true }, r => runMap = r);
                    Assert.IsNotNull(runMap, "StartRoguelikeRun returned null.");
                    string runId = PlayModeTestHarness.GetMemberValue(runMap, "Id")?.ToString();
                    Assert.IsFalse(string.IsNullOrEmpty(runId), "StartRoguelikeRun must return a non-empty run ID.");

                    object relicClaim1 = null;
                    yield return InvokeRpcAndCapture(router1, "ClaimRoguelikeNodeReward",
                        new object[] { session1, runId, "node-relic-1", "relic", "RR-01", 0, null, null },
                        r => relicClaim1 = r);
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(relicClaim1, "Claimed"), "First relic claim must succeed.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(relicClaim1, "AlreadyClaimed"));

                    string offlineStatePath = Path.Combine(tempDir, "offline_state.json");
                    string campaignPath = Path.Combine(tempDir, "campaign_data.json");
                    string roguelikePath = Path.Combine(tempDir, "roguelike_state.json");
                    Assert.IsTrue(File.Exists(offlineStatePath), $"Expected persisted file '{offlineStatePath}'.");
                    Assert.IsTrue(File.Exists(campaignPath), $"Expected persisted file '{campaignPath}'.");
                    Assert.IsTrue(File.Exists(roguelikePath), $"Expected persisted file '{roguelikePath}'.");

                    // Simulate fresh restart over the exact same tempDir.
                    object router2 = CreateIsolatedBackend(storageType, authType, guardType, routerType, tempDir, out object storage2, out object session2);

                    // Verify offline_state.json reload (buildings, units, deck, resources).
                    object reloadedState = PlayModeTestHarness.InvokeMethod(storage2, "LoadOrCreateState");
                    Assert.IsNotNull(reloadedState, "OfflineStorageRepository.LoadOrCreateState() returned null after restart.");

                    object onMapAfter = null;
                    yield return InvokeRpcAndCapture(router2, "ListResourceOnMap", new object[] { session2, null }, r => onMapAfter = r);
                    object bld009After = FindResourceById(onMapAfter as IEnumerable, "bld-009");
                    Assert.IsNotNull(bld009After, "Placed building bld-009 must persist after restart.");
                    Assert.AreEqual("-6,0", PlayModeTestHarness.GetMemberValue(bld009After, "Slot")?.ToString());

                    object bld002After = FindResourceById(onMapAfter as IEnumerable, "bld-002");
                    Assert.IsNotNull(bld002After, "Seeded building bld-002 must persist after restart.");
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(bld002After, "Units")), "unit-001",
                        "Assigned unit-001 on bld-002 must persist after restart.");

                    object persistedDeckObj = null;
                    yield return InvokeRpcAndCapture(router2, "ListResourceOnUnit", new object[] { session2, new[] { "unit-001", "unit-002", "unit-003" } }, r => persistedDeckObj = r);
                    IDictionary persistedDeck = persistedDeckObj as IDictionary;
                    Assert.IsNotNull(persistedDeck, "Persisted deck dictionary was null.");
                    Assert.IsTrue(persistedDeck.Contains("unit-001"), "Expected unit-001 in persisted deck.");
                    List<string> unit1CardIds = ((PlayModeTestHarness.GetMemberValue(persistedDeck["unit-001"], "Cards") as IEnumerable)?
                        .Cast<object>()
                        .Select(c => PlayModeTestHarness.GetMemberValue(c, "Id")?.ToString())
                        .ToList()) ?? new List<string>();
                    CollectionAssert.Contains(unit1CardIds, "card-004", "Added card-004 must persist on unit-001 after restart.");
                    CollectionAssert.DoesNotContain(unit1CardIds, "card-001", "Removed card-001 must stay unequipped after restart.");

                    object cardsAfterObj = null;
                    yield return InvokeRpcAndCapture(router2, "ListResource", new object[] { session2, "card", "" }, r => cardsAfterObj = r);
                    Assert.IsNull(FindResourceById(cardsAfterObj as IEnumerable, "card-005"), "Sold card-005 must remain deleted after restart.");

                    int r01After = 0, r02After = 0, r11After = 0;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-01" }, r => r01After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-02" }, r => r02After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-11" }, r => r11After = Convert.ToInt32(r));
                    Assert.AreEqual(r01Start + 100 + 500, r01After, "R-01 must match SellRune(+100) + Campaign MS-01(+500) after restart.");
                    Assert.AreEqual(r02Start + 2, r02After, "R-02 must match Campaign MS-01(+2) after restart.");
                    Assert.AreEqual(r11Start + 2, r11After, "R-11 must match Campaign MS-01(+2) after restart.");

                    // Verify campaign_data.json reload & zero duplicate reward on replay.
                    object campaignAfter = PlayModeTestHarness.InvokeMethod(storage2, "LoadCampaignData");
                    IDictionary stagesAfter = PlayModeTestHarness.GetMemberValue(campaignAfter, "Stages") as IDictionary;
                    Assert.IsNotNull(stagesAfter, "Campaign Stages dictionary was null after restart.");
                    Assert.IsTrue(stagesAfter.Contains("MS-01"), "MS-01 must persist in campaign_data.json after restart.");
                    object ms01 = stagesAfter["MS-01"];
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(ms01, "Cleared"));
                    Assert.AreEqual(3, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(ms01, "BestStars")));
                    Assert.AreEqual("S", PlayModeTestHarness.GetMemberValue(ms01, "BestRank")?.ToString());
                    Assert.AreEqual(1, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(ms01, "ClearCount")));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(ms01, "FirstClearRewardClaimed"));
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(campaignAfter, "ClaimedRewards")), "map-01|ms-01|normal");

                    object clearReplay = null;
                    yield return InvokeRpcAndCapture(router2, "RecordCampaignStageClear", new object[] { session2, "map-01", "MS-01", "normal", 1, "C", true }, r => clearReplay = r);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(clearReplay, "FirstClearRewardGranted"), "Replay clear must not re-grant first-clear reward.");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(clearReplay, "AlreadyClaimed"), "Replay clear must report AlreadyClaimed == true.");
                    Assert.AreEqual(3, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(clearReplay, "BestStars")));
                    Assert.AreEqual("S", PlayModeTestHarness.GetMemberValue(clearReplay, "BestRank")?.ToString());
                    Assert.AreEqual(2, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(clearReplay, "ClearCount")));
                    Assert.AreEqual(0, (PlayModeTestHarness.GetMemberValue(clearReplay, "Rewards") as IDictionary)?.Count ?? 0);

                    // Verify roguelike_state.json reload & zero duplicate reward on replay.
                    object rlSnapAfter = PlayModeTestHarness.InvokeMethod(storage2, "LoadRoguelikeStateSnapshot");
                    Assert.IsNotNull(rlSnapAfter, "LoadRoguelikeStateSnapshot returned null after restart.");
                    Assert.AreEqual(runId, PlayModeTestHarness.GetMemberValue(rlSnapAfter, "CurrentId")?.ToString());
                    object activeRun = PlayModeTestHarness.GetMemberValue(rlSnapAfter, "ActiveRun");
                    Assert.IsNotNull(activeRun, "ActiveRun must reload from roguelike_state.json after restart.");
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(activeRun, "Relics")), "RR-01");
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(activeRun, "ClaimedNodeIds")), "node-relic-1");

                    object relicReplay = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, runId, "node-relic-1", "relic", "RR-01", 0, null, null },
                        r => relicReplay = r);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(relicReplay, "Claimed"), "Re-submitting claimed roguelike node must return Claimed == false.");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(relicReplay, "AlreadyClaimed"));
                    object replayRunState = PlayModeTestHarness.GetMemberValue(relicReplay, "RunState");
                    Assert.AreEqual(1, ToStringList(PlayModeTestHarness.GetMemberValue(replayRunState, "Relics")).Count(x => x == "RR-01"),
                        "Re-submitting relic node must not duplicate RR-01.");

                    // Final duplicate-free resource verification & non-negative clamp check.
                    int r01Final = 0, r02Final = 0, r11Final = 0;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-01" }, r => r01Final = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-02" }, r => r02Final = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-11" }, r => r11Final = Convert.ToInt32(r));
                    Assert.AreEqual(r01After, r01Final, "Replay calls must not mutate R-01.");
                    Assert.AreEqual(r02After, r02Final, "Replay calls must not mutate R-02.");
                    Assert.AreEqual(r11After, r11Final, "Replay calls must not mutate R-11.");

                    object allResAfter = null;
                    yield return InvokeRpcAndCapture(router2, "ListResource", new object[] { session2, "", "" }, r => allResAfter = r);
                    AssertAllResourcesNonNegative(allResAfter as IEnumerable, "Port08_01 post-restart replay");

                    // 3. Launch real Game01 (GameMode.Campaign), wait for IsInitAll + fadeout + GameOverlay clear, sample 60 frames, capture PNG.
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
                            "Campaign battle to leave BeforeInitPhase and enter Turn 1");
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
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);

                    snap = ReadBattleSnapshot(game01);
                    SkipDialogueIfActive(game01, snap);
                    Assert.IsTrue(snap.isInitAll, "Expected Game01.IsInitAll == true in Campaign battle.");
                    Assert.Greater(snap.unitCount, 0, "Expected spawned units in Campaign battle.");

                    yield return SampleFrameTimes(WarmupFrames, BattleSampleFrames, m => battlePerf = m);
                    pinkMaterialsBattle = AuditAndCaptureScreen("FinalBattle", CaptureBattleScenePath);

                    // 4. Write valid JSON perf metrics & assert zero network/exception/error logs.
                    int blockedCount = ReadBlockedNetworkCount(guardType);
                    string fullMetricsPath = WritePerfMetricsJson(
                        basePerf,
                        battlePerf,
                        pinkMaterialsBase,
                        pinkMaterialsBattle,
                        blockedCount,
                        logs.NetworkIssueCount,
                        logs.ExceptionCount,
                        logs.ErrorCount);
                    metricsWritten = true;

                    Assert.IsTrue(File.Exists(fullMetricsPath), $"Expected perf metrics file '{fullMetricsPath}'.");
                    Assert.Greater(new FileInfo(fullMetricsPath).Length, 0L, "perf_metrics.json must not be empty.");
                    Debug.Log(
                        $"[PORT-08] Perf metrics written to '{fullMetricsPath}': " +
                        $"Base(avg={FormatJsonNumber(basePerf.avgFrameTimeMs)}ms, p95={FormatJsonNumber(basePerf.p95FrameTimeMs)}ms, avgFps={FormatJsonNumber(basePerf.avgFps)}), " +
                        $"Battle(avg={FormatJsonNumber(battlePerf.avgFrameTimeMs)}ms, p95={FormatJsonNumber(battlePerf.p95FrameTimeMs)}ms, avgFps={FormatJsonNumber(battlePerf.avgFps)}), " +
                        $"blocked={blockedCount}.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in PORT-08 E2E test:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in PORT-08 E2E test:\n{logs.FormatFailures()}");
                }
                finally
                {
                    if (!metricsWritten)
                    {
                        try
                        {
                            WritePerfMetricsJson(
                                basePerf,
                                battlePerf,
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
                    DeleteTempDirBestEffort(tempDir);
                }
            }
        }
    }
}
