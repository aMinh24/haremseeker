using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HaremSeeker.PlayModeTests
{
    [TestFixture]
    public sealed class Port06CampaignRoguelikePlayModeTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";
        private const string Game01SceneName = "Game01";
        private const string CampaignMapSceneName = "Mobile_CampaignMapScene";
        private const string RoguelikeInitSceneName = "Mobile_RoguelikeInitScene";
        private const string RoguelikeMapSceneName = "Mobile_RoguelikeMapScene";

        private const string CaptureCampaignMapPath = "Logs/QA/PORT-06/1/agent/campaign_map.png";
        private const string CaptureCampaignBattlePath = "Logs/QA/PORT-06/1/agent/campaign_battle.png";
        private const string CaptureRoguelikeInitPath = "Logs/QA/PORT-06/1/agent/roguelike_init.png";
        private const string CaptureRoguelikeMapPath = "Logs/QA/PORT-06/1/agent/roguelike_map.png";
        private const string CaptureRoguelikeBattlePath = "Logs/QA/PORT-06/1/agent/roguelike_battle.png";

        private const float MaxPinkPixelRatio = 0.0005f;
        private const float MinNonBlackRatio = 0.2f;
        private const float BattleFastTimeScale = 3f;

        private static readonly string[] RealSaveFilesToBackup =
        {
            "offline_state.json",
            "campaign_data.json",
            "roguelike_state.json",
            "private_storage.json",
            "public_storage.json"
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

        private static IEnumerator EnsureOfflineAuthAndSingletons()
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

            Assert.IsNotNull(gqlInstance, "GQLController.Instance was null.");
            object authTask = PlayModeTestHarness.InvokeMethod(gqlInstance, "InitAuth", new object[] { null });
            bool authOk = false;
            yield return PlayModeTestHarness.AwaitTask(authTask, 15f, res => authOk = res is bool b && b);
            Assert.IsTrue(authOk, "GQLController.Instance.InitAuth() must succeed offline.");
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
            Debug.Log($"[PORT-06] {label} capture: {capture}");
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

        private static IList CreateTypedList(Type elementType)
        {
            Type listType = typeof(List<>).MakeGenericType(elementType);
            return (IList)Activator.CreateInstance(listType);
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

        private static bool IsOverlayHidden(Component controller, string overlayMemberName)
        {
            if (controller == null)
            {
                return false;
            }

            if (!PlayModeTestHarness.TryGetMemberValue(controller, overlayMemberName, out object overlayObj) ||
                !(overlayObj is Image overlayImg) ||
                overlayImg == null)
            {
                return true;
            }

            return !overlayImg.gameObject.activeInHierarchy || overlayImg.color.a <= 0.05f;
        }

        private static bool IsLoaderHidden(Component controller, string loaderMemberName = "Loader")
        {
            if (controller == null)
            {
                return false;
            }

            if (PlayModeTestHarness.TryGetMemberValue(controller, loaderMemberName, out object loaderObj) &&
                loaderObj is GameObject loaderGo &&
                loaderGo != null)
            {
                return !loaderGo.activeInHierarchy;
            }

            return true;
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
                object generatedCards = PlayModeTestHarness.InvokeStaticMethod(commonType, "genCardList", "PORT06", needed);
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

        private static List<string> CollectSampleCardIds(Type commonType, object gameConfig, int count)
        {
            var ids = new List<string>();
            if (PlayModeTestHarness.TryGetMemberValue(gameConfig, "AccountCards", out object accCardsObj) &&
                accCardsObj is IEnumerable accCards)
            {
                foreach (object card in accCards)
                {
                    if (ids.Count >= count) break;
                    if (card == null) continue;
                    object cardInfo = PlayModeTestHarness.GetMemberValue(card, "cardInfo");
                    string id = cardInfo != null ? PlayModeTestHarness.GetMemberValue(cardInfo, "id")?.ToString() : null;
                    if (!string.IsNullOrEmpty(id))
                    {
                        ids.Add(id);
                    }
                }
            }

            if (ids.Count < count)
            {
                object generatedCards = PlayModeTestHarness.InvokeStaticMethod(commonType, "genCardList", "PORT06", count - ids.Count);
                if (generatedCards is IEnumerable genEnumerable)
                {
                    foreach (object cardInfo in genEnumerable)
                    {
                        if (ids.Count >= count) break;
                        string id = cardInfo != null ? PlayModeTestHarness.GetMemberValue(cardInfo, "id")?.ToString() : null;
                        if (!string.IsNullOrEmpty(id))
                        {
                            ids.Add(id);
                        }
                    }
                }
            }

            return ids;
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

        private static object BuildRoguelikeLoadSceneData(Type commonType)
        {
            Type loadDataType = PlayModeTestHarness.FindType("RSLoadSceneData");
            Type initGameDataType = PlayModeTestHarness.FindType("Game.RSInitGameData");
            Type roguelikeDataType = PlayModeTestHarness.FindType("Game.RSInitRougelikeData");
            Type unitInitDataType = PlayModeTestHarness.FindType("Game.Rougelike.Entities.UnitInitData");
            Type statusFxInitType = PlayModeTestHarness.FindType("Game.Rougelike.Entities.IngameStatusFxInitData");
            Type gameModeEnum = PlayModeTestHarness.FindType("Game.GameMode");
            Type mapEnum = PlayModeTestHarness.FindType("Game.InGameMap");

            Assert.IsNotNull(loadDataType, "RSLoadSceneData type not found.");
            Assert.IsNotNull(initGameDataType, "Game.RSInitGameData type not found.");
            Assert.IsNotNull(roguelikeDataType, "Game.RSInitRougelikeData type not found.");
            Assert.IsNotNull(unitInitDataType, "Game.Rougelike.Entities.UnitInitData type not found.");
            Assert.IsNotNull(statusFxInitType, "Game.Rougelike.Entities.IngameStatusFxInitData type not found.");
            Assert.IsNotNull(gameModeEnum, "Game.GameMode enum not found.");
            Assert.IsNotNull(mapEnum, "Game.InGameMap enum not found.");

            object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
            var catalogUnits = (PlayModeTestHarness.GetMemberValue(gameConfig, "Units") as IEnumerable)?.Cast<object>().Where(u => u != null).ToList()
                               ?? new List<object>();
            Assert.Greater(catalogUnits.Count, 0, "Common.gameConfig.Units is empty.");

            var accountUnits = new List<object>();
            if (PlayModeTestHarness.TryGetMemberValue(gameConfig, "AccountUnits", out object accUnitsObj) && accUnitsObj is IEnumerable accUnitsEnum)
            {
                accountUnits = accUnitsEnum.Cast<object>().Where(u => u != null).ToList();
            }

            IList myUnits = CreateTypedList(unitInitDataType);
            var addedAllies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object src in accountUnits.Concat(catalogUnits))
            {
                if (myUnits.Count >= 3) break;
                object info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                if (info == null) continue;
                string id = PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(id) || id.StartsWith("M-", StringComparison.OrdinalIgnoreCase) || !addedAllies.Add(id)) continue;

                object initUnit = Activator.CreateInstance(unitInitDataType);
                PlayModeTestHarness.SetMemberValue(initUnit, "id", id);
                PlayModeTestHarness.SetMemberValue(initUnit, "config", src);
                PlayModeTestHarness.SetMemberValue(initUnit, "currentHpPercentage", 1f);
                PlayModeTestHarness.SetMemberValue(initUnit, "atkMultiplier", 1f);
                PlayModeTestHarness.SetMemberValue(initUnit, "spdMultiplier", 1f);
                PlayModeTestHarness.SetMemberValue(initUnit, "maxHpMultipler", 1f);
                myUnits.Add(initUnit);
            }

            IList enemyUnits = CreateTypedList(unitInitDataType);
            foreach (object src in catalogUnits)
            {
                if (enemyUnits.Count >= 3) break;
                object info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                if (info == null) continue;
                string id = PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() ?? string.Empty;
                bool isBoss = PlayModeTestHarness.TryGetMemberValue(info, "isBoss", out object bossObj) && bossObj is bool b && b;
                if (!id.StartsWith("M-", StringComparison.OrdinalIgnoreCase) || isBoss) continue;

                object initEnemy = Activator.CreateInstance(unitInitDataType);
                PlayModeTestHarness.SetMemberValue(initEnemy, "id", id);
                PlayModeTestHarness.SetMemberValue(initEnemy, "config", src);
                PlayModeTestHarness.SetMemberValue(initEnemy, "currentHpPercentage", 1f);
                PlayModeTestHarness.SetMemberValue(initEnemy, "atkMultiplier", 1f);
                PlayModeTestHarness.SetMemberValue(initEnemy, "spdMultiplier", 1f);
                PlayModeTestHarness.SetMemberValue(initEnemy, "maxHpMultipler", 1f);
                enemyUnits.Add(initEnemy);
            }

            Assert.Greater(myUnits.Count, 0, "Expected ally units for Roguelike battle.");
            Assert.Greater(enemyUnits.Count, 0, "Expected enemy units for Roguelike battle.");

            List<string> sampleCards = CollectSampleCardIds(commonType, gameConfig, 3);
            Assert.Greater(sampleCards.Count, 0, "Expected rune card IDs for Roguelike battle.");

            object roguelikeInit = Activator.CreateInstance(roguelikeDataType);
            PlayModeTestHarness.SetMemberValue(roguelikeInit, "myUnits", myUnits);
            PlayModeTestHarness.SetMemberValue(roguelikeInit, "enemyUnits", enemyUnits);
            PlayModeTestHarness.SetMemberValue(roguelikeInit, "buffs", new List<string>());
            PlayModeTestHarness.SetMemberValue(roguelikeInit, "debuffs", new List<string>());
            PlayModeTestHarness.SetMemberValue(roguelikeInit, "initStatusFxs", CreateTypedList(statusFxInitType));
            PlayModeTestHarness.SetMemberValue(roguelikeInit, "myRuneIds", new List<string>(sampleCards));
            PlayModeTestHarness.SetMemberValue(roguelikeInit, "enemyRuneIds", new List<string>(sampleCards));

            object initGameData = Activator.CreateInstance(initGameDataType);
            PlayModeTestHarness.SetMemberValue(initGameData, "gameMode", Enum.Parse(gameModeEnum, "RogueLike"));
            PlayModeTestHarness.SetMemberValue(initGameData, "map", Enum.Parse(mapEnum, "Dungeon"));
            PlayModeTestHarness.SetMemberValue(initGameData, "rougelikeData", roguelikeInit);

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
                PlayModeTestHarness.DumpActiveSceneDiagnostics($"PORT-06 {modeLabel} IsInitAll timeout");
                Assert.Fail($"Timed out waiting for Game.Game01.IsInitAll in {modeLabel}. Snapshot={diagSnap}");
            }

            onReady?.Invoke(game01);
        }

        private static IEnumerator LeaveBeforeInitAndPlayOneTurn(Component game01, string modeLabel)
        {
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
                    $"{modeLabel} to leave BeforeInitPhase and enter Turn 1");
            }

            yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
            yield return PlayModeTestHarness.WaitSecondsRealtime(1.0f);

            snap = ReadBattleSnapshot(game01);
            SkipDialogueIfActive(game01, snap);
            Debug.Log($"[PORT-06] {modeLabel} pre-play snapshot: {ReadBattleSnapshotRaw(game01)}");
            Assert.IsTrue(snap.isInitAll, $"Expected IsInitAll == true in {modeLabel}.");
            Assert.Greater(snap.unitCount, 0, $"Expected spawned units in {modeLabel}.");
            Assert.Greater(snap.handCardCount, 0, $"Expected hand cards in {modeLabel}.");

            bool playedAny = false;
            for (int i = 0; i < 2 && !ReadBattleSnapshot(game01).isGameOver; i++)
            {
                bool played = (bool)PlayModeTestHarness.InvokeMethod(game01, "TryPlayFirstValidCardForTest");
                if (!played) break;
                playedAny = true;
                yield return PlayModeTestHarness.WaitSecondsRealtime(0.35f);
            }
            Assert.IsTrue(playedAny, $"Expected TryPlayFirstValidCardForTest() to play at least one card in {modeLabel}.");

            int turnBefore = ReadBattleSnapshot(game01).currentTurn;
            PlayModeTestHarness.InvokeMethod(game01, "TriggerEndTurnForTest");

            Time.timeScale = BattleFastTimeScale;
            yield return PlayModeTestHarness.WaitUntilOrTimeout(
                () =>
                {
                    BattleSnapshot s = ReadBattleSnapshot(game01);
                    SkipDialogueIfActive(game01, s);
                    return s.isGameOver || s.isInActionPhase || s.enemyPlacedCardCount > 0 || s.currentTurn > turnBefore;
                },
                20f,
                $"{modeLabel} action phase / AI response after End Turn",
                _ => { });

            yield return PlayModeTestHarness.WaitUntilOrTimeout(
                () =>
                {
                    BattleSnapshot s = ReadBattleSnapshot(game01);
                    SkipDialogueIfActive(game01, s);
                    return s.isGameOver || (s.currentTurn > turnBefore && s.isReadyForInput);
                },
                60f,
                $"{modeLabel} turn {turnBefore} action phase to finish",
                _ => { });

            Time.timeScale = 1f;
            yield return PlayModeTestHarness.WaitSecondsRealtime(2.0f);
            yield return PlayModeTestHarness.WaitUntilOrTimeout(
                () =>
                {
                    BattleSnapshot s = ReadBattleSnapshot(game01);
                    SkipDialogueIfActive(game01, s);
                    return s.isGameOver || IsGameOverlayClear(game01);
                },
                12f,
                $"{modeLabel} Command/Action Phase banner scrim to fade out",
                _ => { });
            yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
            snap = ReadBattleSnapshot(game01);
            SkipDialogueIfActive(game01, snap);
            Debug.Log($"[PORT-06] {modeLabel} post-turn snapshot: {ReadBattleSnapshotRaw(game01)}");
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

        private static int ReadDictInt(IDictionary dict, string key)
        {
            Assert.IsNotNull(dict, $"Expected dictionary containing '{key}'.");
            Assert.IsTrue(dict.Contains(key), $"Expected key '{key}' in dictionary.");
            return Convert.ToInt32(dict[key]);
        }

        private static float ReadDictFloat(IDictionary dict, string key)
        {
            Assert.IsNotNull(dict, $"Expected dictionary containing '{key}'.");
            Assert.IsTrue(dict.Contains(key), $"Expected key '{key}' in dictionary.");
            return Convert.ToSingle(dict[key]);
        }

        private static List<string> ToStringList(object enumerableObj)
        {
            return (enumerableObj as IEnumerable)?.Cast<object>()
                .Select(x => x?.ToString())
                .Where(s => s != null)
                .ToList() ?? new List<string>();
        }

        [UnityTest]
        public IEnumerator Port06_01_CampaignStageClearSavesToCampaignDataJsonAndNoDuplicateReward()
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

            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port06_Campaign_" + Guid.NewGuid().ToString("N"));
            Dictionary<string, byte[]> realSaveBackup = null;

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    yield return EnsureOfflineAuthAndSingletons();
                    realSaveBackup = BackupRealSaveFiles(storageType);

                    // 1. Load Mobile_CampaignMapScene and capture clean frame.
                    AsyncOperation mapOp = SceneManager.LoadSceneAsync(CampaignMapSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(mapOp, $"Failed to start loading '{CampaignMapSceneName}'.");
                    while (!mapOp.isDone)
                    {
                        yield return null;
                    }

                    Component campaignMapCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            campaignMapCtrl = PlayModeTestHarness.FindComponentByTypeName("Mobile.UI.Mobile_CampaignMapScene", includeInactive: true);
                            if (campaignMapCtrl == null) return false;
                            bool mapLoaded = PlayModeTestHarness.TryGetMemberValue(campaignMapCtrl, "_mapLoaded", out object loadedObj) && loadedObj is bool b && b;
                            return mapLoaded && IsLoaderHidden(campaignMapCtrl);
                        },
                        25f,
                        "Mobile_CampaignMapScene to finish loading stages");

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => IsOverlayHidden(campaignMapCtrl, "_mapOverlay"),
                        10f,
                        "Mobile_CampaignMapScene _mapOverlay fade-out",
                        _ => { });
                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);

                    Assert.IsNotNull(campaignMapCtrl, "Mobile_CampaignMapScene component not found.");
                    AssertScreenCleanAndCapture("CampaignMap", CaptureCampaignMapPath);

                    // 2. Launch real Campaign battle in Game01 (GameMode.Campaign) and capture live frame.
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildCampaignLoadSceneData(commonType));
                    Component game01 = null;
                    yield return LoadGame01AndWaitForInit("Campaign", g => game01 = g);
                    yield return LeaveBeforeInitAndPlayOneTurn(game01, "Campaign");
                    AssertScreenCleanAndCapture("CampaignBattle", CaptureCampaignBattlePath);

                    // 3. Isolated temp-dir Campaign persistence & duplicate first-clear reward protection.
                    object router1 = CreateIsolatedBackend(storageType, authType, guardType, routerType, tempDir, out object storage1, out object session1);

                    int r01Start = 0, r02Start = 0, r11Start = 0;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-01" }, r => r01Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-02" }, r => r02Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-11" }, r => r11Start = Convert.ToInt32(r));

                    // Preview (claim=false) returns expected MS-01 Normal rewards without mutating balances.
                    IDictionary previewRewards = null;
                    yield return InvokeRpcAndCapture(router1, "CampaignReward", new object[] { session1, "map-01", "MS-01", "normal", false }, r => previewRewards = r as IDictionary);
                    Assert.AreEqual(500, ReadDictInt(previewRewards, "R-01"), "MS-01 normal preview R-01 mismatch.");
                    Assert.AreEqual(2, ReadDictInt(previewRewards, "R-02"), "MS-01 normal preview R-02 mismatch.");
                    Assert.AreEqual(2, ReadDictInt(previewRewards, "R-11"), "MS-01 normal preview R-11 mismatch.");

                    int r01AfterPreview = -1;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-01" }, r => r01AfterPreview = Convert.ToInt32(r));
                    Assert.AreEqual(r01Start, r01AfterPreview, "CampaignReward(claim=false) must not credit resources.");

                    // First clear: 3 stars, rank S.
                    object clear1 = null;
                    yield return InvokeRpcAndCapture(router1, "RecordCampaignStageClear", new object[] { session1, "map-01", "MS-01", "normal", 3, "S", true }, r => clear1 = r);
                    Assert.IsNotNull(clear1, "RecordCampaignStageClear returned null.");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(clear1, "FirstClearRewardGranted"), "First clear must grant first-clear reward.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(clear1, "AlreadyClaimed"), "First clear must not report AlreadyClaimed.");
                    Assert.AreEqual(3, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(clear1, "BestStars")), "First clear BestStars must be 3.");
                    Assert.AreEqual("S", PlayModeTestHarness.GetMemberValue(clear1, "BestRank")?.ToString(), "First clear BestRank must be S.");
                    Assert.AreEqual(1, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(clear1, "ClearCount")), "First clear ClearCount must be 1.");
                    IDictionary firstRewards = PlayModeTestHarness.GetMemberValue(clear1, "Rewards") as IDictionary;
                    Assert.AreEqual(500, ReadDictInt(firstRewards, "R-01"));
                    Assert.AreEqual(2, ReadDictInt(firstRewards, "R-02"));
                    Assert.AreEqual(2, ReadDictInt(firstRewards, "R-11"));

                    string campaignJsonPath = Path.Combine(tempDir, "campaign_data.json");
                    Assert.IsTrue(File.Exists(campaignJsonPath), $"Expected persisted file '{campaignJsonPath}'.");
                    string campaignJsonText = File.ReadAllText(campaignJsonPath);
                    StringAssert.Contains("MS-01", campaignJsonText, "campaign_data.json must contain cleared stage MS-01.");
                    StringAssert.Contains("map-01|ms-01|normal", campaignJsonText, "campaign_data.json must record claimed reward key.");

                    // Simulated restart with fresh repository + router over exact same tempDir.
                    object router2 = CreateIsolatedBackend(storageType, authType, guardType, routerType, tempDir, out object storage2, out object session2);

                    object reloadedProgress = null;
                    yield return InvokeRpcAndCapture(router2, "GetCampaignProgress", new object[] { session2 }, r => reloadedProgress = r);
                    Assert.IsNotNull(reloadedProgress, "GetCampaignProgress returned null after restart.");
                    Assert.AreEqual("map-01", PlayModeTestHarness.GetMemberValue(reloadedProgress, "CurrentMapId")?.ToString(),
                        "Campaign CurrentMapId must persist after restart.");

                    IDictionary reloadedStages = PlayModeTestHarness.GetMemberValue(reloadedProgress, "Stages") as IDictionary;
                    Assert.IsNotNull(reloadedStages);
                    Assert.IsTrue(reloadedStages.Contains("MS-01"), "MS-01 must persist in campaign_data.json Stages after restart.");
                    object stageProgress = reloadedStages["MS-01"];
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(stageProgress, "Cleared"));
                    Assert.AreEqual(3, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(stageProgress, "BestStars")));
                    Assert.AreEqual("S", PlayModeTestHarness.GetMemberValue(stageProgress, "BestRank")?.ToString());
                    Assert.AreEqual(1, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(stageProgress, "ClearCount")));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(stageProgress, "FirstClearRewardClaimed"));

                    List<string> reloadedClaims = ToStringList(PlayModeTestHarness.GetMemberValue(reloadedProgress, "ClaimedRewards"));
                    CollectionAssert.Contains(reloadedClaims, "map-01|ms-01|normal", "ClaimedRewards must contain MS-01 normal claim key after restart.");

                    // Repeat clear with lower stars/rank (1 star, rank C) must keep best (3, S) and NOT grant duplicate first-clear reward.
                    object clear2 = null;
                    yield return InvokeRpcAndCapture(router2, "RecordCampaignStageClear", new object[] { session2, "map-01", "MS-01", "normal", 1, "C", true }, r => clear2 = r);
                    Assert.IsNotNull(clear2);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(clear2, "FirstClearRewardGranted"), "Repeat clear must NOT grant first-clear reward again.");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(clear2, "AlreadyClaimed"), "Repeat clear must report AlreadyClaimed == true.");
                    Assert.AreEqual(3, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(clear2, "BestStars")), "Repeat clear must preserve BestStars == 3.");
                    Assert.AreEqual("S", PlayModeTestHarness.GetMemberValue(clear2, "BestRank")?.ToString(), "Repeat clear must preserve BestRank == S.");
                    Assert.AreEqual(2, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(clear2, "ClearCount")), "Repeat clear must increment ClearCount to 2.");
                    IDictionary repeatClearRewards = PlayModeTestHarness.GetMemberValue(clear2, "Rewards") as IDictionary;
                    Assert.AreEqual(0, repeatClearRewards?.Count ?? 0, "Repeat RecordCampaignStageClear must grant 0 duplicate first-clear rewards.");

                    int r01AfterRepeatClear = 0, r02AfterRepeatClear = 0, r11AfterRepeatClear = 0;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-01" }, r => r01AfterRepeatClear = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-02" }, r => r02AfterRepeatClear = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-11" }, r => r11AfterRepeatClear = Convert.ToInt32(r));
                    Assert.AreEqual(r01Start + 500, r01AfterRepeatClear, "R-01 must only be granted once on RecordCampaignStageClear replay.");
                    Assert.AreEqual(r02Start + 2, r02AfterRepeatClear, "R-02 must only be granted once.");
                    Assert.AreEqual(r11Start + 2, r11AfterRepeatClear, "R-11 must only be granted once.");

                    // Repeat CampaignReward(claim=true) grants reduced farming gold only (R-01: 125), never R-02/R-11 again.
                    IDictionary repeatRpcRewards = null;
                    yield return InvokeRpcAndCapture(router2, "CampaignReward", new object[] { session2, "map-01", "MS-01", "normal", true }, r => repeatRpcRewards = r as IDictionary);
                    Assert.IsNotNull(repeatRpcRewards);
                    Assert.AreEqual(125, ReadDictInt(repeatRpcRewards, "R-01"), "Repeat CampaignReward must grant reduced farming gold (125).");
                    Assert.IsFalse(repeatRpcRewards.Contains("R-02"), "Repeat CampaignReward must not grant R-02 again.");
                    Assert.IsFalse(repeatRpcRewards.Contains("R-11"), "Repeat CampaignReward must not grant R-11 again.");

                    // Final restart check via direct OfflineStorageRepository.LoadCampaignData().
                    object storage3 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object loadedData3 = PlayModeTestHarness.InvokeMethod(storage3, "LoadCampaignData");
                    IDictionary stages3 = PlayModeTestHarness.GetMemberValue(loadedData3, "Stages") as IDictionary;
                    Assert.IsNotNull(stages3);
                    Assert.IsTrue(stages3.Contains("MS-01"));
                    Assert.AreEqual(3, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(stages3["MS-01"], "BestStars")));
                    Assert.AreEqual("S", PlayModeTestHarness.GetMemberValue(stages3["MS-01"], "BestRank")?.ToString());

                    int r01Final = 0, r02Final = 0, r11Final = 0;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-01" }, r => r01Final = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-02" }, r => r02Final = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-11" }, r => r11Final = Convert.ToInt32(r));
                    Assert.AreEqual(r01Start + 500 + 125, r01Final, "Final R-01 balance mismatch.");
                    Assert.AreEqual(r02Start + 2, r02Final, "Final R-02 balance mismatch.");
                    Assert.AreEqual(r11Start + 2, r11Final, "Final R-11 balance mismatch.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in Campaign test:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in Campaign test:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    ResetSceneDataBestEffort(sceneLoader);
                    RestoreFiles(realSaveBackup);
                    DeleteTempDirBestEffort(tempDir);
                }
            }
        }

        [UnityTest]
        public IEnumerator Port06_02_RoguelikeFullLoopNodesRelicCampBossSummaryAndRestartSafe()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
            Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
            Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
            Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");
            Type rpcResourceQtyType = PlayModeTestHarness.FindType("HaremSeeker.Contracts.RpcResourceQuantity");

            Assert.IsNotNull(commonType, "Common type not found.");
            Assert.IsNotNull(storageType, "OfflineStorageRepository type not found.");
            Assert.IsNotNull(authType, "OfflineAuthProvider type not found.");
            Assert.IsNotNull(guardType, "OfflineNetworkGuard type not found.");
            Assert.IsNotNull(routerType, "OfflineRpcRouter type not found.");
            Assert.IsNotNull(rpcResourceQtyType, "RpcResourceQuantity type not found.");

            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port06_Roguelike_" + Guid.NewGuid().ToString("N"));
            Dictionary<string, byte[]> realSaveBackup = null;

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    yield return EnsureOfflineAuthAndSingletons();
                    realSaveBackup = BackupRealSaveFiles(storageType);

                    // 1. Load Mobile_RoguelikeInitScene and capture screenshot.
                    AsyncOperation initOp = SceneManager.LoadSceneAsync(RoguelikeInitSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(initOp, $"Failed to start loading '{RoguelikeInitSceneName}'.");
                    while (!initOp.isDone)
                    {
                        yield return null;
                    }

                    Component initCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            initCtrl = PlayModeTestHarness.FindComponentByTypeName("Mobile.UI.Roguelike.Mobile_RoguelikeInitScene", includeInactive: true);
                            return initCtrl != null && IsLoaderHidden(initCtrl);
                        },
                        25f,
                        "Mobile_RoguelikeInitScene to finish loading");

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);
                    Assert.IsNotNull(initCtrl, "Mobile_RoguelikeInitScene component not found.");
                    AssertScreenCleanAndCapture("RoguelikeInit", CaptureRoguelikeInitPath);

                    // 2. Load Mobile_RoguelikeMapScene (loads saved run or demo map offline) and capture screenshot.
                    AsyncOperation mapOp = SceneManager.LoadSceneAsync(RoguelikeMapSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(mapOp, $"Failed to start loading '{RoguelikeMapSceneName}'.");
                    while (!mapOp.isDone)
                    {
                        yield return null;
                    }

                    Component mapCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            mapCtrl = PlayModeTestHarness.FindComponentByTypeName("Game.Rougelike.UI.RougelikeMapSceneController", includeInactive: true);
                            if (mapCtrl == null) return false;
                            bool rendererReady = true;
                            if (PlayModeTestHarness.TryGetMemberValue(mapCtrl, "_mapRenderer", out object rendererObj) && rendererObj != null &&
                                PlayModeTestHarness.TryGetMemberValue(rendererObj, "IsPreloaded", out object preloadedObj) && preloadedObj is bool preloaded)
                            {
                                rendererReady = preloaded;
                            }
                            return rendererReady && IsLoaderHidden(mapCtrl);
                        },
                        30f,
                        "Mobile_RoguelikeMapScene to finish preloading map");

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () => IsOverlayHidden(mapCtrl, "_mapOverlay"),
                        12f,
                        "Mobile_RoguelikeMapScene _mapOverlay fade-out",
                        _ => { });
                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);

                    Assert.IsNotNull(mapCtrl, "RougelikeMapSceneController component not found.");
                    object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
                    object rlCtrl = PlayModeTestHarness.GetMemberValue(gameConfig, "Rougelike");
                    Assert.IsNotNull(rlCtrl, "Common.gameConfig.Rougelike was null.");
                    Assert.IsNotNull(PlayModeTestHarness.GetMemberValue(rlCtrl, "PlayerData"), "Roguelike PlayerData must be initialized on map scene.");
                    Assert.IsNotNull(PlayModeTestHarness.GetMemberValue(rlCtrl, "CurrentMap"), "Roguelike CurrentMap must be initialized on map scene.");
                    AssertScreenCleanAndCapture("RoguelikeMap", CaptureRoguelikeMapPath);

                    // 3. Launch real Game09Rougelike / GameMode.RogueLike battle in Game01 and capture screenshot.
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildRoguelikeLoadSceneData(commonType));
                    Component game01 = null;
                    yield return LoadGame01AndWaitForInit("RogueLike", g => game01 = g);
                    yield return LeaveBeforeInitAndPlayOneTurn(game01, "RogueLike");
                    AssertScreenCleanAndCapture("RoguelikeBattle", CaptureRoguelikeBattlePath);

                    // 4. Isolated temp-dir full Roguelike loop + mid-run restart + boss/summary + replay.
                    object router1 = CreateIsolatedBackend(storageType, authType, guardType, routerType, tempDir, out object storage1, out object session1);

                    int r01Start = 0, r11Start = 0;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-01" }, r => r01Start = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-11" }, r => r11Start = Convert.ToInt32(r));

                    // Start run with seeded unit HPs using SyncRunStateFromMetaData's expected JSON keys.
                    const string startMeta =
                        "{\"current_minimap_pos\":\"0,0\",\"currentNode\":\"start\",\"obol\":120,\"turn_passed\":1," +
                        "\"hp_percentage_by_unit_ids\":{\"U-01\":0.4,\"U-02\":0.5,\"U-03\":0.0}}";
                    object run1Map = null;
                    yield return InvokeRpcAndCapture(router1, "StartRoguelikeRun", new object[] { session1, startMeta, true }, r => run1Map = r);
                    Assert.IsNotNull(run1Map, "StartRoguelikeRun returned null.");
                    string run1Id = PlayModeTestHarness.GetMemberValue(run1Map, "Id")?.ToString();
                    Assert.IsFalse(string.IsNullOrEmpty(run1Id), "StartRoguelikeRun must return a non-empty run ID.");

                    // Advance node via UpdateRoguelikeMap.
                    const string advancedMeta =
                        "{\"current_minimap_pos\":\"0,1\",\"currentNode\":\"node-enemy-1\",\"obol\":170,\"turn_passed\":2," +
                        "\"passed_node_id\":[\"node-enemy-1\"]," +
                        "\"hp_percentage_by_unit_ids\":{\"U-01\":0.4,\"U-02\":0.5,\"U-03\":0.0}}";
                    bool updatedMap = false;
                    yield return InvokeRpcAndCapture(router1, "UpdateRoguelikeMap", new object[] { session1, run1Id, advancedMeta }, r => updatedMap = (bool)r);
                    Assert.IsTrue(updatedMap, "UpdateRoguelikeMap must succeed.");

                    // Claim Relic reward.
                    object relicClaim = null;
                    yield return InvokeRpcAndCapture(router1, "ClaimRoguelikeNodeReward",
                        new object[] { session1, run1Id, "node-relic-1", "relic", "RR-01", 0, null, null },
                        r => relicClaim = r);
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(relicClaim, "Claimed"), "Relic node claim must succeed.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(relicClaim, "AlreadyClaimed"));

                    // Claim Rune reward.
                    object runeClaim = null;
                    yield return InvokeRpcAndCapture(router1, "ClaimRoguelikeNodeReward",
                        new object[] { session1, run1Id, "node-rune-1", "rune", "UC-01|HC-01", 0, null, null },
                        r => runeClaim = r);
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(runeClaim, "Claimed"), "Rune node claim must succeed.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(runeClaim, "AlreadyClaimed"));

                    // Claim Loot reward via node-idempotent overload (mapModifier=1 -> R-01:100, R-11:3).
                    object loot1Obj = null;
                    yield return InvokeRpcAndCapture(router1, "RoguelikeLootReward", new object[] { session1, 1, run1Id, "node-loot-1" }, r => loot1Obj = r);
                    var loot1 = (loot1Obj as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.Greater(loot1.Count, 0, "First idempotent RoguelikeLootReward must grant resources.");

                    // Simulate MID-RUN RESTART with fresh repository & router over the exact same tempDir.
                    object router2 = CreateIsolatedBackend(storageType, authType, guardType, routerType, tempDir, out object storage2, out object session2);

                    object reloadedMap = null;
                    yield return InvokeRpcAndCapture(router2, "GetRoguelikeMap", new object[] { session2, "-1" }, r => reloadedMap = r);
                    Assert.IsNotNull(reloadedMap, "GetRoguelikeMap('-1') returned null after restart.");
                    Assert.AreEqual(run1Id, PlayModeTestHarness.GetMemberValue(reloadedMap, "Id")?.ToString(),
                        "Reloaded run ID must match active run before restart.");

                    object stateSnap = null;
                    yield return InvokeRpcAndCapture(router2, "GetRoguelikeState", new object[] { session2, "-1" }, r => stateSnap = r);
                    Assert.IsNotNull(stateSnap, "GetRoguelikeState('-1') returned null after restart.");
                    Assert.AreEqual(run1Id, PlayModeTestHarness.GetMemberValue(stateSnap, "CurrentId")?.ToString());
                    object activeRun = PlayModeTestHarness.GetMemberValue(stateSnap, "ActiveRun");
                    Assert.IsNotNull(activeRun, "ActiveRun must reload after mid-run restart.");
                    Assert.AreEqual("0,1", PlayModeTestHarness.GetMemberValue(activeRun, "CurrentMapPos")?.ToString());
                    Assert.AreEqual(170, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(activeRun, "Obol")));
                    Assert.AreEqual(2, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(activeRun, "TurnPassed")));
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(activeRun, "Relics")), "RR-01");
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(activeRun, "Runes")), "UC-01|HC-01");
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(activeRun, "PassedNodeIds")), "node-enemy-1");
                    List<string> midRunClaimed = ToStringList(PlayModeTestHarness.GetMemberValue(activeRun, "ClaimedNodeIds"));
                    CollectionAssert.Contains(midRunClaimed, "node-relic-1");
                    CollectionAssert.Contains(midRunClaimed, "node-rune-1");
                    CollectionAssert.Contains(midRunClaimed, "node-loot-1");

                    IDictionary midRunHps = PlayModeTestHarness.GetMemberValue(activeRun, "UnitHps") as IDictionary;
                    Assert.AreEqual(0.4f, ReadDictFloat(midRunHps, "U-01"), 0.001f);
                    Assert.AreEqual(0.5f, ReadDictFloat(midRunHps, "U-02"), 0.001f);
                    Assert.AreEqual(0.0f, ReadDictFloat(midRunHps, "U-03"), 0.001f);

                    // Re-submitting already claimed Relic/Rune/Loot nodes after restart must grant ZERO duplicates.
                    object dupRelic = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, run1Id, "node-relic-1", "relic", "RR-01", 0, null, null },
                        r => dupRelic = r);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(dupRelic, "Claimed"));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(dupRelic, "AlreadyClaimed"));

                    object dupRune = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, run1Id, "node-rune-1", "rune", "UC-01|HC-01", 0, null, null },
                        r => dupRune = r);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(dupRune, "Claimed"));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(dupRune, "AlreadyClaimed"));
                    object dupRuneState = PlayModeTestHarness.GetMemberValue(dupRune, "RunState");
                    Assert.AreEqual(1, ToStringList(PlayModeTestHarness.GetMemberValue(dupRuneState, "Runes")).Count(x => x == "UC-01|HC-01"),
                        "Re-submitting rune node must not duplicate rune entry.");

                    object dupLootObj = null;
                    yield return InvokeRpcAndCapture(router2, "RoguelikeLootReward", new object[] { session2, 1, run1Id, "node-loot-1" }, r => dupLootObj = r);
                    Assert.AreEqual(0, (dupLootObj as IEnumerable)?.Cast<object>().Count() ?? 0,
                        "Re-submitting loot node after restart must return empty rewards.");

                    // Camp heal node (+50% to living units: U-01 0.4->0.9, U-02 0.5->1.0, dead U-03 stays 0.0).
                    object campClaim = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, run1Id, "node-camp-1", "camp", null, 50, null, null },
                        r => campClaim = r);
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(campClaim, "Claimed"), "Camp node claim must succeed.");
                    IDictionary campHps = PlayModeTestHarness.GetMemberValue(PlayModeTestHarness.GetMemberValue(campClaim, "RunState"), "UnitHps") as IDictionary;
                    Assert.AreEqual(0.9f, ReadDictFloat(campHps, "U-01"), 0.001f, "Camp must heal living U-01 from 0.4 -> 0.9.");
                    Assert.AreEqual(1.0f, ReadDictFloat(campHps, "U-02"), 0.001f, "Camp must heal living U-02 from 0.5 -> 1.0.");
                    Assert.AreEqual(0.0f, ReadDictFloat(campHps, "U-03"), 0.001f, "Camp must not revive dead U-03.");

                    object dupCamp = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, run1Id, "node-camp-1", "camp", null, 50, null, null },
                        r => dupCamp = r);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(dupCamp, "Claimed"));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(dupCamp, "AlreadyClaimed"));
                    IDictionary dupCampHps = PlayModeTestHarness.GetMemberValue(PlayModeTestHarness.GetMemberValue(dupCamp, "RunState"), "UnitHps") as IDictionary;
                    Assert.AreEqual(0.9f, ReadDictFloat(dupCampHps, "U-01"), 0.001f, "Re-submitting camp node must not heal again.");

                    // Boss node (grants RR-02 + R-01:200).
                    IList bossResList = CreateTypedList(rpcResourceQtyType);
                    object bossGold = Activator.CreateInstance(rpcResourceQtyType);
                    PlayModeTestHarness.SetMemberValue(bossGold, "Id", "R-01");
                    PlayModeTestHarness.SetMemberValue(bossGold, "Quantity", 200);
                    bossResList.Add(bossGold);

                    object bossClaim = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, run1Id, "node-boss-1", "boss", "RR-02", 0, bossResList, null },
                        r => bossClaim = r);
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(bossClaim, "Claimed"), "Boss node claim must succeed.");
                    object bossRunState = PlayModeTestHarness.GetMemberValue(bossClaim, "RunState");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(bossRunState, "BossDefeated"), "Boss node must mark BossDefeated == true.");
                    CollectionAssert.Contains(ToStringList(PlayModeTestHarness.GetMemberValue(bossRunState, "Relics")), "RR-02");

                    object dupBoss = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, run1Id, "node-boss-1", "boss", "RR-02", 0, bossResList, null },
                        r => dupBoss = r);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(dupBoss, "Claimed"));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(dupBoss, "AlreadyClaimed"));

                    // Summary / End run reward (fuel=3, mult=1.5f).
                    int expectedRunGold = (int)Math.Round(100 * 3 * 1.5f);
                    int expectedRunIron = (int)Math.Round(5 * 3 * 1.5f);
                    object endClaim = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeRunReward",
                        new object[] { session2, run1Id, 3, 1.5f, true },
                        r => endClaim = r);
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(endClaim, "Claimed"), "Run end reward claim must succeed once.");
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(endClaim, "AlreadyClaimed"));
                    object endedState = PlayModeTestHarness.GetMemberValue(endClaim, "RunState");
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(endedState, "Ended"));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(endedState, "Victory"));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(endedState, "EndRewardClaimed"));
                    Assert.AreEqual("completed", PlayModeTestHarness.GetMemberValue(endedState, "Status")?.ToString());

                    // Re-submit both ClaimRoguelikeRunReward and legacy RoguelikeReward -> zero duplicates.
                    object dupEndClaim = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeRunReward",
                        new object[] { session2, run1Id, 3, 1.5f, true },
                        r => dupEndClaim = r);
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(dupEndClaim, "Claimed"));
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(dupEndClaim, "AlreadyClaimed"));

                    object dupLegacyEndObj = null;
                    yield return InvokeRpcAndCapture(router2, "RoguelikeReward",
                        new object[] { session2, 3, 1.5f },
                        r => dupLegacyEndObj = r);
                    Assert.AreEqual(0, (dupLegacyEndObj as IEnumerable)?.Cast<object>().Count() ?? 0,
                        "Re-submitting legacy RoguelikeReward after end reward claim must return empty list.");

                    int r01AfterRun1 = 0, r11AfterRun1 = 0;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-01" }, r => r01AfterRun1 = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-11" }, r => r11AfterRun1 = Convert.ToInt32(r));
                    Assert.AreEqual(r01Start + 100 + 200 + expectedRunGold, r01AfterRun1,
                        "R-01 must match Loot(100) + Boss(200) + RunEnd with zero duplicates.");
                    Assert.AreEqual(r11Start + 3 + expectedRunIron, r11AfterRun1,
                        "R-11 must match Loot(3) + RunEnd with zero duplicates.");

                    PlayModeTestHarness.InvokeMethod(storage2, "FlushPendingWrites");
                    string rlJsonPath = Path.Combine(tempDir, "roguelike_state.json");
                    Assert.IsTrue(File.Exists(rlJsonPath), $"Expected persisted file '{rlJsonPath}'.");
                    string rlJsonText = File.ReadAllText(rlJsonPath);
                    StringAssert.Contains(run1Id, rlJsonText);
                    StringAssert.Contains("RR-01", rlJsonText);
                    StringAssert.Contains("RR-02", rlJsonText);
                    StringAssert.Contains("UC-01|HC-01", rlJsonText);
                    StringAssert.Contains("node-camp-1", rlJsonText);
                    StringAssert.Contains("node-boss-1", rlJsonText);
                    StringAssert.Contains("__run_reward__", rlJsonText);
                    StringAssert.Contains("completed", rlJsonText);

                    // Finish & start fresh replay run cleanly (new ID, clean claimedNodeIds, per-run claim scoping).
                    const string replayMeta =
                        "{\"current_minimap_pos\":\"0,0\",\"currentNode\":\"start\",\"obol\":0,\"turn_passed\":0," +
                        "\"hp_percentage_by_unit_ids\":{\"U-01\":1.0,\"U-02\":1.0,\"U-03\":1.0}}";
                    object run2Map = null;
                    yield return InvokeRpcAndCapture(router2, "StartRoguelikeRun", new object[] { session2, replayMeta, true }, r => run2Map = r);
                    Assert.IsNotNull(run2Map);
                    string run2Id = PlayModeTestHarness.GetMemberValue(run2Map, "Id")?.ToString();
                    Assert.IsFalse(string.IsNullOrEmpty(run2Id));
                    Assert.AreNotEqual(run1Id, run2Id, "Fresh replay run must receive a new run ID.");

                    object run2Relic = null;
                    yield return InvokeRpcAndCapture(router2, "ClaimRoguelikeNodeReward",
                        new object[] { session2, run2Id, "node-relic-1", "relic", "RR-03", 0, null, null },
                        r => run2Relic = r);
                    Assert.IsTrue((bool)PlayModeTestHarness.GetMemberValue(run2Relic, "Claimed"),
                        "Claiming node-relic-1 in fresh replay run must succeed independently of run1.");

                    // Final restart check via direct OfflineStorageRepository.LoadRoguelikeStateSnapshot().
                    object storage3 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object snap3 = PlayModeTestHarness.InvokeMethod(storage3, "LoadRoguelikeStateSnapshot");
                    Assert.AreEqual(run2Id, PlayModeTestHarness.GetMemberValue(snap3, "CurrentId")?.ToString());
                    IDictionary runs3 = PlayModeTestHarness.GetMemberValue(snap3, "Runs") as IDictionary;
                    Assert.IsNotNull(runs3);
                    Assert.IsTrue(runs3.Contains(run1Id) && runs3.Contains(run2Id), "Both completed run1 and active run2 must persist across restart.");
                    Assert.AreEqual("completed", PlayModeTestHarness.GetMemberValue(runs3[run1Id], "Status")?.ToString());
                    Assert.AreEqual("active", PlayModeTestHarness.GetMemberValue(runs3[run2Id], "Status")?.ToString());
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(runs3[run2Id], "Ended"));
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(runs3[run2Id], "EndRewardClaimed"));
                    Assert.IsFalse((bool)PlayModeTestHarness.GetMemberValue(runs3[run2Id], "BossDefeated"));

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in Roguelike test:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in Roguelike test:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    ResetSceneDataBestEffort(sceneLoader);
                    RestoreFiles(realSaveBackup);
                    DeleteTempDirBestEffort(tempDir);
                }
            }
        }
    }
}
