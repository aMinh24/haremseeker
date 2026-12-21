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
    public sealed class Port07ModesPlayModeTests
    {
        private const string SplashSceneName = "SplashScene";
        private const string BaseSceneName = "BaseScene";
        private const string Game01SceneName = "Game01";
        private const string WaveDefenseInitSceneName = "Mobile_WaveDefenseInitScene";
        private const string TowerModeInitSceneName = "Mobile_TowerModeInitScene";

        private const string CaptureWaveInitPath = "Logs/QA/PORT-07/1/agent/wavedefense_init.png";
        private const string CaptureWaveBattlePath = "Logs/QA/PORT-07/1/agent/wavedefense_battle.png";
        private const string CaptureTowerInitPath = "Logs/QA/PORT-07/1/agent/tower_init.png";
        private const string CaptureTowerBattlePath = "Logs/QA/PORT-07/1/agent/tower_battle.png";
        private const string CaptureTutorialBattlePath = "Logs/QA/PORT-07/1/agent/tutorial_battle.png";

        private const float MaxPinkPixelRatio = 0.0005f;
        private const float MinNonBlackRatio = 0.2f;
        private const float BattleFastTimeScale = 3f;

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
            Debug.Log($"[PORT-07] {label} capture: {capture}");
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
                object generatedCards = PlayModeTestHarness.InvokeStaticMethod(commonType, "genCardList", "PORT07", needed);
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

        private static object BuildWaveDefenseLoadSceneData()
        {
            Type game01Type = PlayModeTestHarness.FindType("Game.Game01");
            Type loadDataType = PlayModeTestHarness.FindType("RSLoadSceneData");
            Type initGameDataType = PlayModeTestHarness.FindType("Game.RSInitGameData");
            Type waveDataType = PlayModeTestHarness.FindType("Game.RSInitWaveDefenseData");
            Type gameModeEnum = PlayModeTestHarness.FindType("Game.GameMode");
            Type mapEnum = PlayModeTestHarness.FindType("Game.InGameMap");

            Assert.IsNotNull(game01Type, "Game.Game01 type not found.");
            Assert.IsNotNull(loadDataType, "RSLoadSceneData type not found.");
            Assert.IsNotNull(initGameDataType, "Game.RSInitGameData type not found.");
            Assert.IsNotNull(waveDataType, "Game.RSInitWaveDefenseData type not found.");
            Assert.IsNotNull(gameModeEnum, "Game.GameMode enum not found.");
            Assert.IsNotNull(mapEnum, "Game.InGameMap enum not found.");

            object demoUnits = PlayModeTestHarness.InvokeStaticMethod(game01Type, "GetWaveDefenseDemoUnits");
            Assert.IsNotNull(demoUnits, "Game01.GetWaveDefenseDemoUnits() returned null.");

            object waveData = Activator.CreateInstance(waveDataType);
            PlayModeTestHarness.SetMemberValue(waveData, "myUnits", demoUnits);
            PlayModeTestHarness.SetMemberValue(waveData, "buffs", new List<string> { "G-01" });
            PlayModeTestHarness.SetMemberValue(waveData, "debuffs", new List<string> { "B-01" });

            object initGameData = Activator.CreateInstance(initGameDataType);
            PlayModeTestHarness.SetMemberValue(initGameData, "gameMode", Enum.Parse(gameModeEnum, "WaveDefense"));
            PlayModeTestHarness.SetMemberValue(initGameData, "map", Enum.Parse(mapEnum, "Earth1"));
            PlayModeTestHarness.SetMemberValue(initGameData, "waveDefenseData", waveData);

            object loadData = Activator.CreateInstance(loadDataType);
            PlayModeTestHarness.SetMemberValue(loadData, "initGameData", initGameData);
            return loadData;
        }

        private static object BuildTowerLoadSceneData(object myTowerData, object enemyTowerData)
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type loadDataType = PlayModeTestHarness.FindType("RSLoadSceneData");
            Type initGameDataType = PlayModeTestHarness.FindType("Game.RSInitGameData");
            Type towerDataType = PlayModeTestHarness.FindType("Game.RSInitGameDataTower");
            Type gameModeEnum = PlayModeTestHarness.FindType("Game.GameMode");
            Type mapEnum = PlayModeTestHarness.FindType("Game.InGameMap");
            Type unitConfigType = PlayModeTestHarness.FindType("UnitConfig");
            Type cardConfigType = PlayModeTestHarness.FindType("CardConfig");

            Assert.IsNotNull(commonType, "Common type not found.");
            Assert.IsNotNull(loadDataType, "RSLoadSceneData type not found.");
            Assert.IsNotNull(initGameDataType, "Game.RSInitGameData type not found.");
            Assert.IsNotNull(towerDataType, "Game.RSInitGameDataTower type not found.");
            Assert.IsNotNull(gameModeEnum, "Game.GameMode enum not found.");
            Assert.IsNotNull(mapEnum, "Game.InGameMap enum not found.");
            Assert.IsNotNull(unitConfigType, "UnitConfig type not found.");
            Assert.IsNotNull(cardConfigType, "CardConfig type not found.");

            object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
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
            var enemyAdded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (enemyTowerData != null && PlayModeTestHarness.TryGetMemberValue(enemyTowerData, "unitResourceIds", out object enemyIdsObj) && enemyIdsObj is IEnumerable enemyIds)
            {
                foreach (object ridObj in enemyIds)
                {
                    if (enemyUnits.Count >= 3) break;
                    string rid = ridObj?.ToString();
                    if (string.IsNullOrEmpty(rid)) continue;
                    object src = catalogUnits.FirstOrDefault(u =>
                    {
                        object info = PlayModeTestHarness.GetMemberValue(u, "unitInfo");
                        string uid = info != null ? PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() : string.Empty;
                        return string.Equals(uid, rid, StringComparison.OrdinalIgnoreCase);
                    });
                    if (src != null && enemyAdded.Add(rid))
                    {
                        enemyUnits.Add(CloneUnitConfigWithCards(src, unitConfigType, cardConfigType, commonType, accountCards, minCardCount: 1));
                    }
                }
            }

            foreach (object src in catalogUnits)
            {
                if (enemyUnits.Count >= 3) break;
                object info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                if (info == null) continue;
                string id = PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(id) || !enemyAdded.Add(id)) continue;
                enemyUnits.Add(CloneUnitConfigWithCards(src, unitConfigType, cardConfigType, commonType, accountCards, minCardCount: 1));
            }

            Assert.Greater(myUnits.Count, 0, "Expected ally units for Tower battle.");
            Assert.Greater(enemyUnits.Count, 0, "Expected enemy units for Tower battle.");

            object towerData = Activator.CreateInstance(towerDataType);
            PlayModeTestHarness.SetMemberValue(towerData, "myUnits", myUnits);
            PlayModeTestHarness.SetMemberValue(towerData, "enemyUnits", enemyUnits);
            PlayModeTestHarness.SetMemberValue(towerData, "myTowerData", myTowerData);
            PlayModeTestHarness.SetMemberValue(towerData, "enemyTowerData", enemyTowerData);
            PlayModeTestHarness.SetMemberValue(towerData, "enemyCards", new List<string> { "UC-01|HC-01", "UC-02|HC-02" });

            object initGameData = Activator.CreateInstance(initGameDataType);
            PlayModeTestHarness.SetMemberValue(initGameData, "gameMode", Enum.Parse(gameModeEnum, "Tower"));
            PlayModeTestHarness.SetMemberValue(initGameData, "map", Enum.Parse(mapEnum, "Earth1"));
            PlayModeTestHarness.SetMemberValue(initGameData, "towerData", towerData);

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

            Assert.IsNotNull(loadDataType, "RSLoadSceneData type not found.");
            Assert.IsNotNull(initGameDataType, "Game.RSInitGameData type not found.");
            Assert.IsNotNull(gameModeEnum, "Game.GameMode enum not found.");
            Assert.IsNotNull(mapEnum, "Game.InGameMap enum not found.");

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
                PlayModeTestHarness.DumpActiveSceneDiagnostics($"PORT-07 {modeLabel} IsInitAll timeout");
                Assert.Fail($"Timed out waiting for Game.Game01.IsInitAll in {modeLabel}. Snapshot={diagSnap}");
            }

            onReady?.Invoke(game01);
        }

        private static IEnumerator LeaveBeforeInitAndPlayOneTurn(Component game01, string modeLabel)
        {
            BattleSnapshot snap = ReadBattleSnapshot(game01);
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
            Debug.Log($"[PORT-07] {modeLabel} pre-play snapshot: {ReadBattleSnapshotRaw(game01)}");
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

            // Wait past the Action Phase transition banner into Turn+1 input (or gameOver) so capture shows the live battlefield cleanly.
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
            yield return PlayModeTestHarness.WaitSecondsRealtime(1.5f);
            Debug.Log($"[PORT-07] {modeLabel} post-turn snapshot: {ReadBattleSnapshotRaw(game01)}");
        }

        [UnityTest]
        public IEnumerator Port07_01_WaveDefenseInitAndLocalWaveBattle()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Assert.IsNotNull(commonType, "Common type not found.");
            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port07_Wave_" + Guid.NewGuid().ToString("N"));
            using (var logs = new LogCaptureScope())
            {
                try
                {
                    yield return EnsureOfflineAuthAndSingletons();

                    // 1. Load Mobile_WaveDefenseInitScene and capture screenshot.
                    AsyncOperation initOp = SceneManager.LoadSceneAsync(WaveDefenseInitSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(initOp, $"Failed to start loading '{WaveDefenseInitSceneName}'.");
                    while (!initOp.isDone)
                    {
                        yield return null;
                    }

                    Component waveInitCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            waveInitCtrl = PlayModeTestHarness.FindComponentByTypeName("Mobile.UI.Mobile_WaveDefenseInitScene", includeInactive: true);
                            if (waveInitCtrl == null) return false;

                            if (PlayModeTestHarness.TryGetMemberValue(waveInitCtrl, "Loader", out object loaderObj) && loaderObj is GameObject loaderGo && loaderGo != null)
                            {
                                return !loaderGo.activeInHierarchy;
                            }
                            return true;
                        },
                        20f,
                        "Mobile_WaveDefenseInitScene to finish loading");

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);
                    Assert.IsNotNull(waveInitCtrl, "Mobile_WaveDefenseInitScene component not found.");
                    AssertScreenCleanAndCapture("WaveDefenseInit", CaptureWaveInitPath);

                    // 2. Launch Game01 in GameMode.WaveDefense (Game08WaveDefend).
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildWaveDefenseLoadSceneData());
                    Component game01 = null;
                    yield return LoadGame01AndWaitForInit("WaveDefense", g => game01 = g);
                    yield return LeaveBeforeInitAndPlayOneTurn(game01, "WaveDefense");
                    AssertScreenCleanAndCapture("WaveDefenseBattle", CaptureWaveBattlePath);

                    // 3. Verify Wave Defense ticket/reward/max-wave persistence via fresh OfflineStorageRepository.
                    Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
                    Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
                    Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
                    Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");

                    object storage1 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth1 = Activator.CreateInstance(authType, new object[] { storage1 });
                    object guard1 = Activator.CreateInstance(guardType);
                    object router1 = Activator.CreateInstance(routerType, new object[] { storage1, auth1, guard1, null });
                    object session1 = PlayModeTestHarness.InvokeMethod(auth1, "GetSession");

                    int r01Before = 0, r02Before = 0, r11Before = 0;
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-01" }, r => r01Before = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-02" }, r => r02Before = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router1, "CountUserResource", new object[] { session1, "R-11" }, r => r11Before = Convert.ToInt32(r));

                    object dailyTuple = null;
                    yield return InvokeRpcAndCapture(router1, "GetWaveDefenseDaily", new object[] { session1 }, r => dailyTuple = r);
                    Assert.IsNotNull(dailyTuple, "GetWaveDefenseDaily returned null.");
                    object goodBuff = PlayModeTestHarness.GetMemberValue(dailyTuple, "Item1");
                    object badBuff = PlayModeTestHarness.GetMemberValue(dailyTuple, "Item2");
                    Assert.IsNotNull(goodBuff, "Daily good buff was null.");
                    Assert.IsNotNull(badBuff, "Daily bad debuff was null.");

                    object ticketsBeforeObj = null;
                    yield return InvokeRpcAndCapture(router1, "WaveDefenseTicket", new object[] { session1, "wave_defense" }, r => ticketsBeforeObj = r);
                    int ticketsBefore = (ticketsBeforeObj as IEnumerable)?.Cast<object>().Count() ?? 0;
                    Assert.GreaterOrEqual(ticketsBefore, 1, "Expected seeded Wave Defense tickets >= 1.");

                    bool spentTicket = false;
                    yield return InvokeRpcAndCapture(router1, "UseWaveDefense", new object[] { session1, "wave_defense" }, r => spentTicket = (bool)r);
                    Assert.IsTrue(spentTicket, "UseWaveDefense('wave_defense') must succeed.");

                    object rewardObj = null;
                    yield return InvokeRpcAndCapture(router1, "WaveDefenseReward", new object[] { session1, 5 }, r => rewardObj = r);
                    Assert.IsNotNull(rewardObj, "WaveDefenseReward(5) returned null.");

                    // Simulated restart reload.
                    object storage2 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth2 = Activator.CreateInstance(authType, new object[] { storage2 });
                    object guard2 = Activator.CreateInstance(guardType);
                    object router2 = Activator.CreateInstance(routerType, new object[] { storage2, auth2, guard2, null });
                    object session2 = PlayModeTestHarness.InvokeMethod(auth2, "GetSession");

                    object ticketsAfterObj = null;
                    yield return InvokeRpcAndCapture(router2, "WaveDefenseTicket", new object[] { session2, "wave_defense" }, r => ticketsAfterObj = r);
                    int ticketsAfter = (ticketsAfterObj as IEnumerable)?.Cast<object>().Count() ?? 0;
                    Assert.AreEqual(ticketsBefore - 1, ticketsAfter, "Spent Wave Defense ticket must persist after restart.");

                    object state2 = PlayModeTestHarness.InvokeMethod(storage2, "LoadOrCreateState");
                    int maxWave = Convert.ToInt32(PlayModeTestHarness.GetMemberValue(state2, "MaxWaveDefense"));
                    Assert.AreEqual(5, maxWave, "MaxWaveDefense=5 must persist after restart.");

                    int r01After = 0, r02After = 0, r11After = 0;
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-01" }, r => r01After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-02" }, r => r02After = Convert.ToInt32(r));
                    yield return InvokeRpcAndCapture(router2, "CountUserResource", new object[] { session2, "R-11" }, r => r11After = Convert.ToInt32(r));
                    Assert.AreEqual(r01Before + 600, r01After, "WaveDefense R-01 reward must persist after restart.");
                    Assert.AreEqual(r11Before + 20, r11After, "WaveDefense R-11 reward must persist after restart.");
                    Assert.AreEqual(r02Before + 10, r02After, "WaveDefense R-02 reward must persist after restart.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in WaveDefense test:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in WaveDefense test:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    try
                    {
                        PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", null);
                    }
                    catch
                    {
                        // Best-effort cleanup of SceneData.
                    }
                    DeleteTempDirBestEffort(tempDir);
                }
            }
        }

        [UnityTest]
        public IEnumerator Port07_02_TowerModeInitAndFloorClimb()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Assert.IsNotNull(commonType, "Common type not found.");
            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            string tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_Port07_Tower_" + Guid.NewGuid().ToString("N"));
            using (var logs = new LogCaptureScope())
            {
                try
                {
                    yield return EnsureOfflineAuthAndSingletons();

                    // 1. Load Mobile_TowerModeInitScene and verify seeded offline tower ladder.
                    AsyncOperation initOp = SceneManager.LoadSceneAsync(TowerModeInitSceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(initOp, $"Failed to start loading '{TowerModeInitSceneName}'.");
                    while (!initOp.isDone)
                    {
                        yield return null;
                    }

                    Component towerCtrl = null;
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            towerCtrl = PlayModeTestHarness.FindComponentByTypeName("DreamFuel.View.Mobile_TowerModeScene.Mobile_TowerModeScene", includeInactive: true);
                            if (towerCtrl == null) return false;

                            bool loaderHidden = true;
                            if (PlayModeTestHarness.TryGetMemberValue(towerCtrl, "Loader", out object loaderObj) && loaderObj is GameObject loaderGo && loaderGo != null)
                            {
                                loaderHidden = !loaderGo.activeInHierarchy;
                            }

                            bool listLoaderHidden = true;
                            if (PlayModeTestHarness.TryGetMemberValue(towerCtrl, "ListLoader", out object listLoaderObj) && listLoaderObj is GameObject listLoaderGo && listLoaderGo != null)
                            {
                                listLoaderHidden = !listLoaderGo.activeInHierarchy;
                            }

                            return loaderHidden && listLoaderHidden;
                        },
                        25f,
                        "Mobile_TowerModeInitScene to finish loading seeded floors");

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);
                    Assert.IsNotNull(towerCtrl, "Mobile_TowerModeScene component not found.");
                    AssertScreenCleanAndCapture("TowerInit", CaptureTowerInitPath);

                    object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
                    object towerMgr = PlayModeTestHarness.GetMemberValue(gameConfig, "Tower");
                    Assert.IsNotNull(towerMgr, "Common.gameConfig.Tower was null.");

                    object playerData = PlayModeTestHarness.GetMemberValue(towerMgr, "PlayerData");
                    if (playerData == null)
                    {
                        object getPlayerTask = PlayModeTestHarness.InvokeMethod(towerMgr, "GetPlayerData");
                        yield return PlayModeTestHarness.AwaitTask(getPlayerTask, 10f);
                        playerData = PlayModeTestHarness.GetMemberValue(towerMgr, "PlayerData");
                    }
                    Assert.IsNotNull(playerData, "Tower.PlayerData must be initialized offline.");

                    object closestObj = null;
                    object closestTask = PlayModeTestHarness.InvokeMethod(towerMgr, "GetClosestTowerPlayers");
                    yield return PlayModeTestHarness.AwaitTask(closestTask, 10f, r => closestObj = r);
                    var closestOpponents = (closestObj as IEnumerable)?.Cast<object>().Where(o => o != null).ToList() ?? new List<object>();
                    Assert.GreaterOrEqual(closestOpponents.Count, 1, "Expected seeded offline Tower opponent floors.");

                    object opponent = closestOpponents.Last();

                    // 2. Launch Game01 in GameMode.Tower (Game06Tower).
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildTowerLoadSceneData(playerData, opponent));
                    Component game01 = null;
                    yield return LoadGame01AndWaitForInit("Tower", g => game01 = g);
                    yield return LeaveBeforeInitAndPlayOneTurn(game01, "Tower");
                    AssertScreenCleanAndCapture("TowerBattle", CaptureTowerBattlePath);

                    // 3. Verify Tower bot opponent data + rank-swap climb persistence across fresh OfflineStorageRepository.
                    Type storageType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineStorageRepository");
                    Type authType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineAuthProvider");
                    Type guardType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineNetworkGuard");
                    Type routerType = PlayModeTestHarness.FindType("HaremSeeker.Offline.OfflineRpcRouter");

                    object storage1 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth1 = Activator.CreateInstance(authType, new object[] { storage1 });
                    object guard1 = Activator.CreateInstance(guardType);
                    object router1 = Activator.CreateInstance(routerType, new object[] { storage1, auth1, guard1, null });
                    object session1 = PlayModeTestHarness.InvokeMethod(auth1, "GetSession");

                    object ladderBefore = null;
                    yield return InvokeRpcAndCapture(router1, "ListTowerClimb", new object[] { session1 }, r => ladderBefore = r);
                    Assert.IsNotNull(ladderBefore, "ListTowerClimb returned null.");
                    object ownerBefore = PlayModeTestHarness.GetMemberValue(ladderBefore, "OwnerData");
                    var entriesBefore = (PlayModeTestHarness.GetMemberValue(ladderBefore, "Data") as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.GreaterOrEqual(entriesBefore.Count, 5, "Expected 4 seeded Tower bots + owner (5 entries).");
                    Assert.AreEqual(5L, Convert.ToInt64(PlayModeTestHarness.GetMemberValue(ownerBefore, "Rank")),
                        "Expected seeded owner rank == 5.");

                    object botData = null;
                    yield return InvokeRpcAndCapture(router1, "GetOpponentData2", new object[] { session1, "tower-bot-004" }, r => botData = r);
                    Assert.IsNotNull(botData, "GetOpponentData2('tower-bot-004') returned null.");
                    var botUnits = (PlayModeTestHarness.GetMemberValue(botData, "Units") as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.Greater(botUnits.Count, 0, "Seeded Tower bot 'tower-bot-004' must return real Units.");
                    Assert.AreEqual(0, Convert.ToInt32(PlayModeTestHarness.GetMemberValue(guard1, "BlockedCount")),
                        "GetOpponentData2 for seeded Tower bot must not trigger OfflineNetworkGuard.RecordBlocked.");

                    bool climbed = false;
                    yield return InvokeRpcAndCapture(router1, "UpdateTowerClimb", new object[] { session1, "tower-bot-004" }, r => climbed = (bool)r);
                    Assert.IsTrue(climbed, "UpdateTowerClimb('tower-bot-004') must succeed.");

                    // Simulated restart reload.
                    object storage2 = Activator.CreateInstance(storageType, new object[] { tempDir });
                    object auth2 = Activator.CreateInstance(authType, new object[] { storage2 });
                    object guard2 = Activator.CreateInstance(guardType);
                    object router2 = Activator.CreateInstance(routerType, new object[] { storage2, auth2, guard2, null });
                    object session2 = PlayModeTestHarness.InvokeMethod(auth2, "GetSession");

                    object ladderAfter = null;
                    yield return InvokeRpcAndCapture(router2, "ListTowerClimb", new object[] { session2 }, r => ladderAfter = r);
                    object ownerAfter = PlayModeTestHarness.GetMemberValue(ladderAfter, "OwnerData");
                    var entriesAfter = (PlayModeTestHarness.GetMemberValue(ladderAfter, "Data") as IEnumerable)?.Cast<object>().ToList() ?? new List<object>();
                    Assert.AreEqual(4L, Convert.ToInt64(PlayModeTestHarness.GetMemberValue(ownerAfter, "Rank")),
                        "Owner rank swap (5 -> 4) must persist after restart.");

                    object botAfter = entriesAfter.FirstOrDefault(e =>
                        string.Equals(PlayModeTestHarness.GetMemberValue(e, "UserId")?.ToString(), "tower-bot-004", StringComparison.OrdinalIgnoreCase));
                    Assert.IsNotNull(botAfter, "tower-bot-004 must remain in ladder after restart.");
                    Assert.AreEqual(5L, Convert.ToInt64(PlayModeTestHarness.GetMemberValue(botAfter, "Rank")),
                        "Bot rank swap (4 -> 5) must persist after restart.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in Tower test:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in Tower test:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    try
                    {
                        PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", null);
                    }
                    catch
                    {
                        // Best-effort cleanup of SceneData.
                    }
                    DeleteTempDirBestEffort(tempDir);
                }
            }
        }

        [UnityTest]
        public IEnumerator Port07_03_TutorialRunsEndToEndOffline()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Assert.IsNotNull(commonType, "Common type not found.");
            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    yield return EnsureOfflineAuthAndSingletons();

                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", BuildTutorialLoadSceneData());
                    Component game01 = null;
                    yield return LoadGame01AndWaitForInit("Tutorial", g => game01 = g);

                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(15f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(1.0f);

                    TutorialSnapshot startSnap = ReadTutorialSnapshot(game01);
                    Debug.Log($"[PORT-07] Tutorial start snapshot: {ReadTutorialSnapshotRaw(game01)}");
                    Assert.IsTrue(startSnap.isInitAll, "Tutorial Game01 must finish IsInitAll.");
                    Assert.Greater(startSnap.unitCount, 0, "Tutorial must spawn units.");

                    // Dismiss initial "Skip Tutorial?" confirm modal so tutorial_battle.png captures the live battle board.
                    PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
                    PlayModeTestHarness.InvokeMethod(game01, "AdvanceTutorialStepForTest");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.8f);
                    PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.2f);

                    startSnap = ReadTutorialSnapshot(game01);
                    Debug.Log($"[PORT-07] Tutorial live-board snapshot: {ReadTutorialSnapshotRaw(game01)}");
                    AssertScreenCleanAndCapture("TutorialBattle", CaptureTutorialBattlePath);

                    // Drive tutorial steps cleanly via AdvanceTutorialStepForTest() / SkipActiveDialogueForTest().
                    int maxStepSeen = startSnap.stepIndex;
                    bool completed = startSnap.isTutorialCompleted;
                    float deadline = Time.realtimeSinceStartup + 60f;
                    int safetyIterations = 0;

                    while (Time.realtimeSinceStartup < deadline && safetyIterations < 60 && !completed)
                    {
                        safetyIterations++;
                        PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
                        bool advanced = (bool)PlayModeTestHarness.InvokeMethod(game01, "AdvanceTutorialStepForTest");

                        yield return null;
                        yield return PlayModeTestHarness.WaitSecondsRealtime(0.08f);

                        TutorialSnapshot snap = ReadTutorialSnapshot(game01);
                        if (snap.stepIndex > maxStepSeen)
                        {
                            maxStepSeen = snap.stepIndex;
                        }

                        if (snap.isTutorialCompleted || !advanced)
                        {
                            completed = snap.isTutorialCompleted;
                            break;
                        }
                    }

                    TutorialSnapshot finalSnap = ReadTutorialSnapshot(game01);
                    Debug.Log($"[PORT-07] Tutorial final snapshot (iters={safetyIterations}, maxStep={maxStepSeen}): {ReadTutorialSnapshotRaw(game01)}");

                    Assert.IsTrue(finalSnap.hasBattleGuide, "Expected BattleGuide component in Tutorial mode.");
                    Assert.IsTrue(finalSnap.isTutorialCompleted,
                        $"Expected Tutorial to progress to completion without hang. Last snapshot: {ReadTutorialSnapshotRaw(game01)}");
                    Assert.GreaterOrEqual(maxStepSeen, 31, $"Expected tutorial stepIndex to reach >= 31, max seen was {maxStepSeen}.");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions in Tutorial test:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors in Tutorial test:\n{logs.FormatFailures()}");
                }
                finally
                {
                    Time.timeScale = 1f;
                    try
                    {
                        PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", null);
                    }
                    catch
                    {
                        // Best-effort cleanup of SceneData.
                    }
                }
            }
        }
    }
}
