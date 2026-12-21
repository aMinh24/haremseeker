using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HaremSeeker.PlayModeTests
{
    [TestFixture]
    public sealed class Port05BattlePlayModeTests
    {
        private const string Game01SceneName = "Game01";
        private const string CaptureStartPath = "Logs/QA/PORT-05/1/agent/battle_start.png";
        private const string CaptureActionPath = "Logs/QA/PORT-05/1/agent/battle_action.png";
        private const string CaptureResultPath = "Logs/QA/PORT-05/1/agent/battle_result.png";
        private const int MaxBattleTurns = 20;
        private const float MaxBattleDurationSeconds = 180f;
        private const float PerTurnTimeoutSeconds = 90f;
        private const float BattleFastTimeScale = 3f;
        private const float MaxPinkPixelRatio = 0.0005f;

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

        private static bool SkipDialogueIfActive(Component game01, BattleSnapshot s)
        {
            if (!s.hasActiveDialogue)
            {
                return false;
            }

            object skipped = PlayModeTestHarness.InvokeMethod(game01, "SkipActiveDialogueForTest");
            if (skipped is bool b && b)
            {
                Debug.Log("[PORT-05] Skipped active battle dialogue via SkipActiveDialogueForTest().");
                return true;
            }
            return false;
        }

        private static BattleSnapshot ReadSnapshot(Component game01)
        {
            string json = PlayModeTestHarness.InvokeMethod(game01, "GetBattleSnapshotJson") as string;
            Assert.IsFalse(string.IsNullOrEmpty(json), "Game01.GetBattleSnapshotJson() returned null or empty.");
            return JsonUtility.FromJson<BattleSnapshot>(json);
        }

        private static string ReadSnapshotRaw(Component game01)
        {
            return PlayModeTestHarness.InvokeMethod(game01, "GetBattleSnapshotJson") as string ?? string.Empty;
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
                object generatedCards = PlayModeTestHarness.InvokeStaticMethod(commonType, "genCardList", "PORT05", needed);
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

            Assert.GreaterOrEqual(currentCardCount, 1, "Expected every ally UnitConfig to have at least 1 card.");
            return clone;
        }

        private static object BuildCampaignLoadSceneData()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Type loadDataType = PlayModeTestHarness.FindType("RSLoadSceneData");
            Type initGameDataType = PlayModeTestHarness.FindType("Game.RSInitGameData");
            Type campaignDataType = PlayModeTestHarness.FindType("Game.RSInitCampaignData");
            Type campaignCardDataType = PlayModeTestHarness.FindType("CampaignStageModeDataCard");
            Type gameModeEnum = PlayModeTestHarness.FindType("Game.GameMode");
            Type mapEnum = PlayModeTestHarness.FindType("Game.InGameMap");
            Type campaignModeTypeEnum = PlayModeTestHarness.FindType("Game.RSInitCampaignModeType");
            Type unitConfigType = PlayModeTestHarness.FindType("UnitConfig");
            Type cardConfigType = PlayModeTestHarness.FindType("CardConfig");

            Assert.IsNotNull(commonType, "Common type not found.");
            Assert.IsNotNull(loadDataType, "RSLoadSceneData type not found.");
            Assert.IsNotNull(initGameDataType, "Game.RSInitGameData type not found.");
            Assert.IsNotNull(campaignDataType, "Game.RSInitCampaignData type not found.");
            Assert.IsNotNull(campaignCardDataType, "CampaignStageModeDataCard type not found.");
            Assert.IsNotNull(gameModeEnum, "Game.GameMode enum not found.");
            Assert.IsNotNull(mapEnum, "Game.InGameMap enum not found.");
            Assert.IsNotNull(campaignModeTypeEnum, "Game.RSInitCampaignModeType enum not found.");
            Assert.IsNotNull(unitConfigType, "UnitConfig type not found.");
            Assert.IsNotNull(cardConfigType, "CardConfig type not found.");

            object gameConfig = PlayModeTestHarness.GetStaticMemberValue(commonType, "gameConfig");
            Assert.IsNotNull(gameConfig, "Common.gameConfig was null after InitAuth().");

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
            var addedUnitIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (object src in accountUnits.Concat(catalogUnits))
            {
                if (myUnits.Count >= 3) break;
                object info = PlayModeTestHarness.GetMemberValue(src, "unitInfo");
                if (info == null) continue;
                string id = PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(id) || !addedUnitIds.Add(id)) continue;

                object ally = CloneUnitConfigWithCards(src, unitConfigType, cardConfigType, commonType, accountCards, minCardCount: 3);
                myUnits.Add(ally);
            }
            Assert.AreEqual(3, myUnits.Count, "Expected 3 ally UnitConfigs for Campaign battle setup.");

            object enemySource = catalogUnits.FirstOrDefault(u =>
            {
                object info = PlayModeTestHarness.GetMemberValue(u, "unitInfo");
                string id = info != null ? PlayModeTestHarness.GetMemberValue(info, "id")?.ToString() : string.Empty;
                return string.Equals(id, "U-68", StringComparison.OrdinalIgnoreCase);
            }) ?? catalogUnits.FirstOrDefault(u => PlayModeTestHarness.GetMemberValue(u, "unitInfo") != null);

            Assert.IsNotNull(enemySource, "Could not resolve an enemy UnitConfig (U-68 or fallback).");
            object enemyInfo = PlayModeTestHarness.GetMemberValue(enemySource, "unitInfo");
            object enemyUnit = Activator.CreateInstance(unitConfigType, enemyInfo);
            PlayModeTestHarness.SetMemberValue(enemyUnit, "star", 1);

            IList enemyUnits = CreateTypedList(unitConfigType);
            enemyUnits.Add(enemyUnit);

            object cardsData = Activator.CreateInstance(campaignCardDataType);
            PlayModeTestHarness.SetMemberValue(cardsData, "unitShards", new List<string> { "UC-07", "UC-01" });
            PlayModeTestHarness.SetMemberValue(cardsData, "terrainShards", new List<string> { "HC-64", "HC-65" });

            object campaignData = Activator.CreateInstance(campaignDataType);
            PlayModeTestHarness.SetMemberValue(campaignData, "type", Enum.Parse(campaignModeTypeEnum, "Easy"));
            PlayModeTestHarness.SetMemberValue(campaignData, "increasedPower", 0.25f);
            PlayModeTestHarness.SetMemberValue(campaignData, "myUnits", myUnits);
            PlayModeTestHarness.SetMemberValue(campaignData, "enemyUnits", enemyUnits);
            PlayModeTestHarness.SetMemberValue(campaignData, "cards", cardsData);

            object initGameData = Activator.CreateInstance(initGameDataType);
            PlayModeTestHarness.SetMemberValue(initGameData, "gameMode", Enum.Parse(gameModeEnum, "Campaign"));
            PlayModeTestHarness.SetMemberValue(initGameData, "map", Enum.Parse(mapEnum, "Earth1"));
            PlayModeTestHarness.SetMemberValue(initGameData, "campaignStageData", campaignData);

            object loadData = Activator.CreateInstance(loadDataType);
            PlayModeTestHarness.SetMemberValue(loadData, "initGameData", initGameData);
            return loadData;
        }

        [UnityTest]
        public IEnumerator Port05_01_Game01FullOfflineBattleFlow()
        {
            Type commonType = PlayModeTestHarness.FindType("Common");
            Assert.IsNotNull(commonType, "Common type not found.");
            object sceneLoader = PlayModeTestHarness.GetStaticMemberValue(commonType, "SceneLoader");
            Assert.IsNotNull(sceneLoader, "Common.SceneLoader was null.");

            using (var logs = new LogCaptureScope())
            {
                try
                {
                    // 1. Ensure DontDestroyOnLoad managers exist if test runs standalone, then init offline auth.
                    Type gqlType = PlayModeTestHarness.FindType("GQLController");
                    Assert.IsNotNull(gqlType, "GQLController type not found.");
                    object gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
                    if (gqlInstance == null)
                    {
                        AsyncOperation splashOp = SceneManager.LoadSceneAsync("SplashScene", LoadSceneMode.Single);
                        Assert.IsNotNull(splashOp, "Failed to load SplashScene to bootstrap offline singletons.");
                        while (!splashOp.isDone)
                        {
                            yield return null;
                        }

                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () => SceneManager.GetActiveScene().name == "BaseScene" &&
                                  PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance") != null,
                            25f,
                            "SplashScene to bootstrap GQLController.Instance and enter BaseScene");

                        yield return PlayModeTestHarness.WaitSecondsRealtime(0.5f);
                        gqlInstance = PlayModeTestHarness.GetStaticMemberValue(gqlType, "Instance");
                    }
                    Assert.IsNotNull(gqlInstance, "GQLController.Instance was null.");

                    object authTask = PlayModeTestHarness.InvokeMethod(gqlInstance, "InitAuth", new object[] { null });
                    bool authOk = false;
                    yield return PlayModeTestHarness.AwaitTask(authTask, 15f, res => authOk = res is bool b && b);
                    Assert.IsTrue(authOk, "GQLController.Instance.InitAuth() must succeed offline.");

                    // 2. Configure deterministic Campaign battle load data on SceneLoader.
                    object loadSceneData = BuildCampaignLoadSceneData();
                    PlayModeTestHarness.SetMemberValue(sceneLoader, "SceneData", loadSceneData);
                    Assert.IsNotNull(PlayModeTestHarness.GetStaticMemberValue(commonType, "LoadSceneData"),
                        "Common.LoadSceneData must reflect the assigned RSLoadSceneData.");

                    // 3. Load Game01 and wait up to 45s for IsInitAll.
                    AsyncOperation loadOp = SceneManager.LoadSceneAsync(Game01SceneName, LoadSceneMode.Single);
                    Assert.IsNotNull(loadOp, $"Failed to start loading '{Game01SceneName}'.");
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
                        "Game.Game01.IsInitAll to become true",
                        done => initCompleted = done);

                    if (!initCompleted)
                    {
                        string diagSnap = game01 != null ? ReadSnapshotRaw(game01) : "<Game01 component not found>";
                        string phase = game01 != null && PlayModeTestHarness.TryGetMemberValue(game01, "CurrentPhase", out object pObj) ? pObj?.ToString() : "<unknown>";
                        string state = game01 != null && PlayModeTestHarness.TryGetMemberValue(game01, "GameState", out object sObj) ? sObj?.ToString() : "<unknown>";
                        Debug.LogError($"[PORT-05] IsInitAll timeout after 45s! CurrentPhase={phase}, GameState={state}, Snapshot={diagSnap}");
                        PlayModeTestHarness.DumpActiveSceneDiagnostics("PORT-05 IsInitAll timeout");
                        Assert.Fail($"Timed out after 45.0s waiting for Game.Game01.IsInitAll. Phase={phase}, State={state}, Snapshot={diagSnap}");
                    }

                    // Leave BeforeInitPhase if active and wait for Turn 1 CommandPhase.
                    BattleSnapshot snap = ReadSnapshot(game01);
                    Debug.Log($"[PORT-05] Post-init snapshot: {ReadSnapshotRaw(game01)}");

                    if (snap.currentPhase == "BeforeInitPhase" && !snap.isGameOver)
                    {
                        PlayModeTestHarness.InvokeMethod(game01, "TriggerEndTurnForTest");
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () =>
                            {
                                BattleSnapshot s = ReadSnapshot(game01);
                                return s.isGameOver || (s.isReadyForInput && s.isOpponentReady && s.currentTurn >= 1 && s.currentPhase != "BeforeInitPhase");
                            },
                            20f,
                            "Game01 to leave BeforeInitPhase and enter Turn 1 CommandPhase");
                    }

                    // Allow loading fade and Turn 1 banner/UI animation to finish so capture shows the live battlefield clearly.
                    yield return PlayModeTestHarness.WaitForLoadingFadeOut(10f, requireIsGameLoaded: false);
                    yield return PlayModeTestHarness.WaitSecondsRealtime(1.2f);
                    snap = ReadSnapshot(game01);
                    Debug.Log($"[PORT-05] Battle start snapshot: {ReadSnapshotRaw(game01)}");

                    Assert.IsTrue(snap.isInitAll, "Expected IsInitAll == true.");
                    Assert.Greater(snap.unitCount, 0, "Expected spawned battle units.");
                    Assert.Greater(snap.allyUnits, 0, "Expected alive ally units.");
                    Assert.Greater(snap.enemyUnits, 0, "Expected alive enemy units.");
                    Assert.Greater(snap.handCardCount, 0, "Expected cards in player hand at Turn 1.");

                    int startPinkMats = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> startMatDiags);
                    Assert.AreEqual(0, startPinkMats,
                        $"Expected 0 broken/pink materials at battle start.\n{string.Join("\n", startMatDiags.Take(25))}");

                    CaptureStats startCap = PlayModeTestHarness.CaptureActiveScenePng(CaptureStartPath, 1920, 1080);
                    Debug.Log($"[PORT-05] Battle start capture: {startCap}");
                    Assert.IsTrue(startCap.success, $"Start capture failed: {startCap.error}");
                    Assert.AreEqual(1920, startCap.width);
                    Assert.AreEqual(1080, startCap.height);
                    Assert.LessOrEqual(startCap.pinkPixelRatio, MaxPinkPixelRatio,
                        $"Detected {startCap.pinkPixelCount} pink pixels ({startCap.pinkPixelRatio:P4}) in {CaptureStartPath}");
                    Assert.Greater(startCap.nonBlackRatio, 0.2f, $"Expected non-black battle start frame, got {startCap.nonBlackRatio:P2}");
                    Assert.IsFalse(startCap.isSolidColor, $"Expected varied battle start frame, got solid color ({startCap.sampledDistinctColors} distinct colors).");

                    // 4. Play real card(s) and end turn so Game03CardAI executes.
                    bool playedFirstCard = false;
                    for (int attempt = 0; attempt < 2 && !ReadSnapshot(game01).isGameOver; attempt++)
                    {
                        bool played = (bool)PlayModeTestHarness.InvokeMethod(game01, "TryPlayFirstValidCardForTest");
                        if (!played) break;
                        playedFirstCard = true;
                        yield return PlayModeTestHarness.WaitSecondsRealtime(0.4f);
                    }
                    Assert.IsTrue(playedFirstCard, "TryPlayFirstValidCardForTest() must play at least one real card on Turn 1.");

                    int turnBeforeAction = ReadSnapshot(game01).currentTurn;
                    PlayModeTestHarness.InvokeMethod(game01, "TriggerEndTurnForTest");

                    // Wait for action phase to kick in and run (or finish turn/battle), then capture mid/post-action.
                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            BattleSnapshot s = ReadSnapshot(game01);
                            return s.isGameOver || s.isInActionPhase || s.enemyPlacedCardCount > 0 || s.currentTurn > turnBeforeAction;
                        },
                        15f,
                        "action phase / AI card placement after End Turn",
                        _ => { });

                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.6f);
                    snap = ReadSnapshot(game01);
                    Debug.Log($"[PORT-05] Battle action snapshot: {ReadSnapshotRaw(game01)}");

                    Time.timeScale = 1f;
                    CaptureStats actionCap = PlayModeTestHarness.CaptureActiveScenePng(CaptureActionPath, 1920, 1080);
                    Debug.Log($"[PORT-05] Battle action capture: {actionCap}");
                    Assert.IsTrue(actionCap.success, $"Action capture failed: {actionCap.error}");
                    Assert.AreEqual(1920, actionCap.width);
                    Assert.AreEqual(1080, actionCap.height);
                    Assert.LessOrEqual(actionCap.pinkPixelRatio, MaxPinkPixelRatio,
                        $"Detected {actionCap.pinkPixelCount} pink pixels ({actionCap.pinkPixelRatio:P4}) in {CaptureActionPath}");
                    Assert.Greater(actionCap.nonBlackRatio, 0.2f, $"Expected non-black battle action frame, got {actionCap.nonBlackRatio:P2}");
                    Assert.IsFalse(actionCap.isSolidColor, $"Expected varied battle action frame, got solid color ({actionCap.sampledDistinctColors} distinct colors).");

                    // Accelerate animations for remaining turn execution; always restored in finally/TearDown.
                    Time.timeScale = BattleFastTimeScale;

                    // Wait for Turn 1 action phase to conclude if still running.
                    if (!ReadSnapshot(game01).isGameOver && !ReadSnapshot(game01).isReadyForInput)
                    {
                        bool turn1Done = false;
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () =>
                            {
                                BattleSnapshot s = ReadSnapshot(game01);
                                SkipDialogueIfActive(game01, s);
                                return s.isGameOver || s.isReadyForInput;
                            },
                            PerTurnTimeoutSeconds,
                            "Turn 1 action phase to finish",
                            done => turn1Done = done);

                        if (!turn1Done)
                        {
                            string diagSnap = ReadSnapshotRaw(game01);
                            Debug.LogError($"[PORT-05] Turn 1 action timeout after {PerTurnTimeoutSeconds:F1}s! Snapshot={diagSnap}");
                            PlayModeTestHarness.DumpActiveSceneDiagnostics("PORT-05 Turn 1 timeout");
                            Assert.Fail($"Timed out after {PerTurnTimeoutSeconds:F1}s waiting for Turn 1 action phase to finish. Snapshot={diagSnap}");
                        }
                    }

                    // 5. Continue playing real turns until natural gameOver (Victory/Defeat).
                    float battleDeadline = Time.realtimeSinceStartup + MaxBattleDurationSeconds;
                    int safetyIterations = 0;
                    while (Time.realtimeSinceStartup < battleDeadline && safetyIterations < MaxBattleTurns)
                    {
                        snap = ReadSnapshot(game01);
                        if (snap.isGameOver)
                        {
                            break;
                        }

                        if (!snap.isReadyForInput)
                        {
                            bool returnedToInput = false;
                            int waitingTurn = snap.currentTurn;
                            yield return PlayModeTestHarness.WaitUntilOrTimeout(
                                () =>
                                {
                                    BattleSnapshot s = ReadSnapshot(game01);
                                    SkipDialogueIfActive(game01, s);
                                    return s.isGameOver || s.isReadyForInput;
                                },
                                PerTurnTimeoutSeconds,
                                $"battle turn {waitingTurn} to return to input",
                                done => returnedToInput = done);

                            if (!returnedToInput)
                            {
                                string diagSnap = ReadSnapshotRaw(game01);
                                Debug.LogError($"[PORT-05] Wait-for-input timeout on turn {waitingTurn}! Snapshot={diagSnap}");
                                PlayModeTestHarness.DumpActiveSceneDiagnostics($"PORT-05 turn {waitingTurn} input timeout");
                                Assert.Fail($"Timed out after {PerTurnTimeoutSeconds:F1}s waiting for battle turn {waitingTurn} to return to input. Snapshot={diagSnap}");
                            }

                            snap = ReadSnapshot(game01);
                            if (snap.isGameOver)
                            {
                                break;
                            }
                        }

                        safetyIterations++;
                        int turnBefore = snap.currentTurn;

                        for (int plays = 0; plays < 5 && !ReadSnapshot(game01).isGameOver; plays++)
                        {
                            bool played = (bool)PlayModeTestHarness.InvokeMethod(game01, "TryPlayFirstValidCardForTest");
                            if (!played) break;
                            yield return PlayModeTestHarness.WaitSecondsRealtime(0.15f);
                        }

                        if (ReadSnapshot(game01).isGameOver)
                        {
                            break;
                        }

                        PlayModeTestHarness.InvokeMethod(game01, "TriggerEndTurnForTest");

                        // Wait for turn transition away from idle CommandPhase so we don't double-fire End Turn.
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () =>
                            {
                                BattleSnapshot s = ReadSnapshot(game01);
                                return s.isGameOver || !s.isReadyForInput || s.currentTurn != turnBefore;
                            },
                            3f,
                            $"turn {turnBefore} action phase start",
                            _ => { });

                        bool turnDone = false;
                        yield return PlayModeTestHarness.WaitUntilOrTimeout(
                            () =>
                            {
                                BattleSnapshot s = ReadSnapshot(game01);
                                SkipDialogueIfActive(game01, s);
                                return s.isGameOver || s.isReadyForInput;
                            },
                            PerTurnTimeoutSeconds,
                            $"turn {turnBefore} completion",
                            done => turnDone = done);

                        if (!turnDone)
                        {
                            string diagSnap = ReadSnapshotRaw(game01);
                            Debug.LogError($"[PORT-05] Turn {turnBefore} completion timeout after {PerTurnTimeoutSeconds:F1}s! Snapshot={diagSnap}");
                            PlayModeTestHarness.DumpActiveSceneDiagnostics($"PORT-05 turn {turnBefore} timeout");
                            Assert.Fail($"Timed out after {PerTurnTimeoutSeconds:F1}s waiting for turn {turnBefore} completion. Snapshot={diagSnap}");
                        }
                    }

                    Time.timeScale = 1f;
                    snap = ReadSnapshot(game01);
                    Debug.Log($"[PORT-05] Pre-result snapshot (iterations={safetyIterations}): {ReadSnapshotRaw(game01)}");
                    Assert.IsTrue(snap.isGameOver,
                        $"Expected battle to reach isGameOver naturally within {MaxBattleTurns} turns / {MaxBattleDurationSeconds}s. Last snapshot: {ReadSnapshotRaw(game01)}");

                    yield return PlayModeTestHarness.WaitUntilOrTimeout(
                        () =>
                        {
                            BattleSnapshot s = ReadSnapshot(game01);
                            SkipDialogueIfActive(game01, s);
                            return s.gameEndBoxVisible;
                        },
                        15f,
                        "GameEndScene victory/defeat box to appear");

                    yield return PlayModeTestHarness.WaitSecondsRealtime(0.6f);
                    snap = ReadSnapshot(game01);
                    Debug.Log($"[PORT-05] Final snapshot: {ReadSnapshotRaw(game01)}");

                    Assert.IsTrue(snap.gameEndActive, $"Expected gameEndActive == true. Snapshot: {ReadSnapshotRaw(game01)}");
                    Assert.IsTrue(snap.gameEndBoxVisible, $"Expected gameEndBoxVisible == true. Snapshot: {ReadSnapshotRaw(game01)}");
                    Assert.IsTrue(snap.usedCardCount > 0 || snap.enemyPlacedCardCount > 0 || snap.currentTurn > 1,
                        "Expected real card/turn progression during battle.");

                    int endPinkMats = PlayModeTestHarness.CountPinkMaterialsInLoadedScenes(out List<string> endMatDiags);
                    Assert.AreEqual(0, endPinkMats,
                        $"Expected 0 broken/pink materials at battle end.\n{string.Join("\n", endMatDiags.Take(25))}");

                    CaptureStats resultCap = PlayModeTestHarness.CaptureActiveScenePng(CaptureResultPath, 1920, 1080);
                    Debug.Log($"[PORT-05] Battle result capture: {resultCap}");
                    Assert.IsTrue(resultCap.success, $"Result capture failed: {resultCap.error}");
                    Assert.AreEqual(1920, resultCap.width);
                    Assert.AreEqual(1080, resultCap.height);
                    Assert.LessOrEqual(resultCap.pinkPixelRatio, MaxPinkPixelRatio,
                        $"Detected {resultCap.pinkPixelCount} pink pixels ({resultCap.pinkPixelRatio:P4}) in {CaptureResultPath}");
                    Assert.Greater(resultCap.nonBlackRatio, 0.2f, $"Expected non-black battle result frame, got {resultCap.nonBlackRatio:P2}");
                    Assert.IsFalse(resultCap.isSolidColor, $"Expected varied battle result frame, got solid color ({resultCap.sampledDistinctColors} distinct colors).");

                    Assert.AreEqual(0, logs.NetworkIssueCount, $"Unexpected network/socket issues:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ExceptionCount, $"Unexpected exceptions during battle:\n{logs.FormatFailures()}");
                    Assert.AreEqual(0, logs.ErrorCount, $"Unexpected errors during battle:\n{logs.FormatFailures()}");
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
