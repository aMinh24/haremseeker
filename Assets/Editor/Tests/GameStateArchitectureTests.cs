using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HaremSeeker.Core.State;
using HaremSeeker.Offline;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using HaremSeeker.Contracts;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class GameStateArchitectureTests
    {
        private string _tempDir;
        private OfflineStorageRepository _repo;
        private GameStateManager _manager;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_GameStateTests_" + Guid.NewGuid().ToString("N"));
            _repo = new OfflineStorageRepository(_tempDir);
            _manager = new GameStateManager();
        }

        [TearDown]
        public void TearDown()
        {
            _manager?.ResetForTest();
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                try
                {
                    Directory.Delete(_tempDir, true);
                }
                catch
                {
                    // Best-effort cleanup of temp directory
                }
            }
        }

        #region GameFlowPhaseMapper Tests

        [TestCase("SplashScene", GameFlowPhase.Booting)]
        [TestCase("BaseScene", GameFlowPhase.BaseHub)]
        [TestCase("CardDesk", GameFlowPhase.CardDesk)]
        [TestCase("BrokkForgeUI", GameFlowPhase.BuildingMeta)]
        [TestCase("InventoryUI", GameFlowPhase.BuildingMeta)]
        [TestCase("CivicCentreUI", GameFlowPhase.BuildingMeta)]
        [TestCase("ArtworkConstructionUI", GameFlowPhase.BuildingMeta)]
        [TestCase("ProductionBuildingUI", GameFlowPhase.BuildingMeta)]
        [TestCase("HatchingEggUI", GameFlowPhase.BuildingMeta)]
        [TestCase("Mobile_CampaignMapScene", GameFlowPhase.CampaignMap)]
        [TestCase("Mobile_RoguelikeInitScene", GameFlowPhase.RoguelikeInit)]
        [TestCase("Mobile_RoguelikeMapScene", GameFlowPhase.RoguelikeMap)]
        [TestCase("Mobile_WaveDefenseInitScene", GameFlowPhase.WaveDefenseInit)]
        [TestCase("Mobile_TowerModeInitScene", GameFlowPhase.TowerInit)]
        [TestCase("Game01", GameFlowPhase.Battle)]
        [TestCase("VideoPlayer", GameFlowPhase.Loading)]
        [TestCase("basescene", GameFlowPhase.BaseHub)]
        [TestCase("  Game01  ", GameFlowPhase.Battle)]
        [TestCase("UnknownScene", GameFlowPhase.Uninitialized)]
        [TestCase("Login", GameFlowPhase.Uninitialized)]
        [TestCase("", GameFlowPhase.Uninitialized)]
        [TestCase("   ", GameFlowPhase.Uninitialized)]
        [TestCase(null, GameFlowPhase.Uninitialized)]
        public void PhaseMapper_FromSceneName_MapsAll16EnabledScenesAndUnknownFallback(
            string sceneName,
            GameFlowPhase expectedPhase)
        {
            Assert.AreEqual(expectedPhase, GameFlowPhaseMapper.FromSceneName(sceneName));
        }

        #endregion

        #region GameFlowStateMachine Tests

        [Test]
        public void FlowStateMachine_Transitions_UpdatesStateAndFiresOnPhaseChanged()
        {
            var flow = new GameFlowStateMachine();
            var observed = new List<GameFlowTransition>();
            flow.OnPhaseChanged += observed.Add;

            Assert.AreEqual(GameFlowPhase.Uninitialized, flow.CurrentPhase);
            Assert.AreEqual(GameFlowPhase.Uninitialized, flow.PreviousPhase);
            Assert.AreEqual(string.Empty, flow.CurrentSceneName);
            Assert.AreEqual(string.Empty, flow.ActiveBattleMode);
            Assert.IsEmpty(flow.History);

            var t1 = flow.TransitionToScene("SplashScene");
            var t2 = flow.TransitionToScene("BaseScene");
            var t3 = flow.TransitionToScene("Game01", "campaign");
            var t4 = flow.TransitionTo(GameFlowPhase.Loading);
            var t5 = flow.TransitionTo(GameFlowPhase.BaseHub, "BaseScene");

            Assert.AreEqual(5, observed.Count);
            Assert.AreEqual(5, flow.History.Count);

            Assert.AreEqual(GameFlowPhase.Uninitialized, t1.FromPhase);
            Assert.AreEqual(GameFlowPhase.Booting, t1.ToPhase);
            Assert.AreEqual("SplashScene", t1.SceneName);
            Assert.AreEqual(DateTimeKind.Utc, t1.TimestampUtc.Kind);

            Assert.AreEqual(GameFlowPhase.Booting, t2.FromPhase);
            Assert.AreEqual(GameFlowPhase.BaseHub, t2.ToPhase);
            Assert.AreEqual("BaseScene", t2.SceneName);

            Assert.AreEqual(GameFlowPhase.BaseHub, t3.FromPhase);
            Assert.AreEqual(GameFlowPhase.Battle, t3.ToPhase);
            Assert.AreEqual("Game01", t3.SceneName);
            Assert.AreEqual("campaign", t3.BattleMode);

            Assert.AreEqual(GameFlowPhase.Battle, t4.FromPhase);
            Assert.AreEqual(GameFlowPhase.Loading, t4.ToPhase);
            Assert.AreEqual("Game01", t4.SceneName);
            Assert.AreEqual(string.Empty, t4.BattleMode);

            Assert.AreEqual(GameFlowPhase.Loading, t5.FromPhase);
            Assert.AreEqual(GameFlowPhase.BaseHub, t5.ToPhase);
            Assert.AreEqual(GameFlowPhase.Loading, flow.PreviousPhase);
            Assert.AreEqual(GameFlowPhase.BaseHub, flow.CurrentPhase);
            Assert.AreEqual("BaseScene", flow.CurrentSceneName);
            Assert.AreEqual(string.Empty, flow.ActiveBattleMode);

            for (int i = 0; i < observed.Count; i++)
            {
                Assert.AreEqual(observed[i].ToPhase, flow.History[i].ToPhase);
                Assert.AreEqual(observed[i].SceneName, flow.History[i].SceneName);
                Assert.AreEqual(observed[i].BattleMode, flow.History[i].BattleMode);
            }
        }

        [Test]
        public void FlowStateMachine_History_CapsAt32EntriesAsRingBuffer()
        {
            var flow = new GameFlowStateMachine();
            const int totalTransitions = 40;

            for (int i = 0; i < totalTransitions; i++)
            {
                var scene = (i % 2 == 0) ? "BaseScene" : "Game01";
                flow.TransitionToScene(scene, $"mode-{i}");
            }

            var history = flow.History;
            Assert.AreEqual(GameFlowStateMachine.MaxHistoryCount, history.Count);
            Assert.AreEqual(32, history.Count);
            Assert.AreEqual("mode-8", history[0].BattleMode);
            Assert.AreEqual("mode-9", history[1].BattleMode);
            Assert.AreEqual("mode-39", history[31].BattleMode);
            Assert.AreEqual(GameFlowPhase.Battle, flow.CurrentPhase);
            Assert.AreEqual(GameFlowPhase.BaseHub, flow.PreviousPhase);
        }

        [Test]
        public void FlowStateMachine_Reset_ClearsStateAndHistory()
        {
            var flow = new GameFlowStateMachine();
            flow.TransitionToScene("SplashScene");
            flow.TransitionToScene("Game01", "roguelike");

            flow.Reset();

            Assert.AreEqual(GameFlowPhase.Uninitialized, flow.CurrentPhase);
            Assert.AreEqual(GameFlowPhase.Uninitialized, flow.PreviousPhase);
            Assert.AreEqual(string.Empty, flow.CurrentSceneName);
            Assert.AreEqual(string.Empty, flow.ActiveBattleMode);
            Assert.IsEmpty(flow.History);
        }

        #endregion

        #region GameStateManager Tests

        [Test]
        public void GameStateManager_NotifyDomainChanged_TracksCountersEventsAndForwardsFlow()
        {
            var domainEvents = new List<(string Domain, string Reason)>();
            var flowEvents = new List<GameFlowTransition>();
            _manager.OnDomainChanged += (domain, reason) => domainEvents.Add((domain, reason));
            _manager.OnFlowChanged += flowEvents.Add;

            Assert.IsNull(_manager.LastDomainEventUtc);
            Assert.IsEmpty(_manager.DomainChangeCounts);

            _manager.Flow.TransitionToScene("BaseScene");
            Assert.AreEqual(1, flowEvents.Count);
            Assert.AreEqual(GameFlowPhase.BaseHub, flowEvents[0].ToPhase);

            _manager.NotifyDomainChanged("economy", "collect");
            _manager.NotifyDomainChanged("ECONOMY", "upgrade");
            _manager.NotifyDomainChanged("campaign", "stage-clear");
            _manager.NotifyDomainChanged("   ");

            Assert.IsTrue(_manager.LastDomainEventUtc.HasValue);
            Assert.AreEqual(DateTimeKind.Utc, _manager.LastDomainEventUtc.Value.Kind);
            Assert.AreEqual(2, _manager.DomainChangeCounts["economy"]);
            Assert.AreEqual(1, _manager.DomainChangeCounts["campaign"]);
            Assert.AreEqual(1, _manager.DomainChangeCounts["unknown"]);

            Assert.AreEqual(4, domainEvents.Count);
            Assert.AreEqual(("economy", "collect"), domainEvents[0]);
            Assert.AreEqual(("ECONOMY", "upgrade"), domainEvents[1]);
            Assert.AreEqual(("campaign", "stage-clear"), domainEvents[2]);
            Assert.AreEqual(("unknown", string.Empty), domainEvents[3]);

            _manager.ResetForTest();

            Assert.IsNull(_manager.LastDomainEventUtc);
            Assert.IsNull(_manager.LastSnapshot);
            Assert.IsEmpty(_manager.DomainChangeCounts);
            Assert.AreEqual(GameFlowPhase.Uninitialized, _manager.Flow.CurrentPhase);
        }

        [Test]
        public void GameStateManager_CaptureSnapshot_ReadsSeededStateWithoutWritingToDisk()
        {
            var offlinePath = _repo.GetFullPath("offline_state.json");
            var campaignPath = _repo.GetFullPath("campaign_data.json");
            var roguelikePath = _repo.GetFullPath("roguelike_state.json");

            var offlineBytesBefore = File.ReadAllBytes(offlinePath);
            var campaignBytesBefore = File.ReadAllBytes(campaignPath);
            var roguelikeBytesBefore = File.ReadAllBytes(roguelikePath);
            var offlineWriteBefore = File.GetLastWriteTimeUtc(offlinePath);
            var campaignWriteBefore = File.GetLastWriteTimeUtc(campaignPath);
            var roguelikeWriteBefore = File.GetLastWriteTimeUtc(roguelikePath);

            GameStateSnapshot capturedFromEvent = null;
            _manager.OnSnapshotCaptured += snap => capturedFromEvent = snap;

            var snapshot = _manager.CaptureSnapshot(_repo);

            Assert.IsNotNull(snapshot);
            Assert.AreSame(snapshot, _manager.LastSnapshot);
            Assert.AreSame(snapshot, capturedFromEvent);
            Assert.AreEqual(DateTimeKind.Utc, snapshot.CapturedAtUtc.Kind);

            Assert.AreEqual(50000, snapshot.Economy.Gold);
            Assert.AreEqual(5000, snapshot.Economy.Crystal);
            Assert.AreEqual(20, snapshot.Economy.KeyCount);
            Assert.AreEqual(43, snapshot.Economy.TotalResourceEntries);

            Assert.AreEqual(3, snapshot.Roster.UnitCount);
            Assert.AreEqual(2, snapshot.Roster.GearCount);
            Assert.AreEqual(5, snapshot.Roster.CardCount);
            Assert.AreEqual(3, snapshot.Roster.DeckAssignedCount);

            Assert.AreEqual(11, snapshot.Base.BuildingCount);
            Assert.AreEqual(9, snapshot.Base.PlacedBuildingCount);
            Assert.AreEqual(1, snapshot.Base.CivicCentreLevel);

            Assert.AreEqual(string.Empty, snapshot.Campaign.CurrentMapId);
            Assert.AreEqual(-1, snapshot.Campaign.CurrentStageIndex);
            Assert.AreEqual(0, snapshot.Campaign.ClearedStageCount);
            Assert.AreEqual(0, snapshot.Campaign.TotalStars);
            Assert.AreEqual(0, snapshot.Campaign.ClaimedRewardCount);

            Assert.AreEqual(string.Empty, snapshot.Roguelike.ActiveRunId);
            Assert.AreEqual(string.Empty, snapshot.Roguelike.Status);
            Assert.IsFalse(snapshot.Roguelike.BossDefeated);
            Assert.IsFalse(snapshot.Roguelike.Ended);
            Assert.IsFalse(snapshot.Roguelike.Victory);
            Assert.AreEqual(0, snapshot.Roguelike.RelicsCount);
            Assert.AreEqual(0, snapshot.Roguelike.RunesCount);
            Assert.AreEqual(0, snapshot.Roguelike.ClaimedNodeCount);
            Assert.AreEqual(0, snapshot.Roguelike.TotalRuns);

            Assert.AreEqual(0, snapshot.Modes.WaveDefenseMaxWave);
            Assert.AreEqual(3, snapshot.Modes.WaveDefenseTickets);
            Assert.AreEqual(5, snapshot.Modes.TowerOwnerRank);
            Assert.AreEqual(5, snapshot.Modes.TowerEntryCount);

            // Verify zero writes/mutations occurred
            CollectionAssert.AreEqual(offlineBytesBefore, File.ReadAllBytes(offlinePath));
            CollectionAssert.AreEqual(campaignBytesBefore, File.ReadAllBytes(campaignPath));
            CollectionAssert.AreEqual(roguelikeBytesBefore, File.ReadAllBytes(roguelikePath));
            Assert.AreEqual(offlineWriteBefore, File.GetLastWriteTimeUtc(offlinePath));
            Assert.AreEqual(campaignWriteBefore, File.GetLastWriteTimeUtc(campaignPath));
            Assert.AreEqual(roguelikeWriteBefore, File.GetLastWriteTimeUtc(roguelikePath));
        }

        [Test]
        public void GameStateManager_CaptureSnapshot_ReflectsMutatedOfflineCampaignAndRoguelikeFiles()
        {
            var state = _repo.LoadOrCreateState();
            state.Resources.First(r => r.ResourceId == "R-01").Count = 77777;
            state.Resources.First(r => r.ResourceId == "R-02").Count = 888;
            state.Resources.First(r => r.ResourceId == "R-31").Count = 45;
            state.Resources.Add(new RpcResource { Id = "unit-004", ResourceId = "U-04", Category = "unit", Count = 1 });
            state.Resources.Add(new RpcResource { Id = "card-006", ResourceId = "UC-06|HC-06", Category = "card", Count = 1 });
            state.Resources.Add(new RpcResource { Id = "bld-011", ResourceId = "BD-03", Category = "building", Slot = "4,1", Count = 1 });
            state.GearLevels.Add(new RpcGearLevel { Id = "unit-003", GearId = "E-03", Level = 2 });
            state.UnitCards["unit-001"].Add("card-006");
            state.Castle.Level = 3;
            state.MaxWaveDefense = 14;
            state.WaveDefenseTickets = 1;
            var ownerTower = state.TowerEntries.First(e => e.UserId == OfflineAuthProvider.DefaultUserId);
            ownerTower.Rank = 2;

            state.CurrentRoguelikeId = "rl-run-99";
            var run1 = new OfflineRoguelikeRunState
            {
                RunId = "rl-run-01",
                Status = "defeat",
                Ended = true,
                Victory = false
            };
            var run2 = new OfflineRoguelikeRunState
            {
                RunId = "rl-run-99",
                Status = "completed",
                BossDefeated = true,
                Ended = true,
                Victory = true,
                Relics = new List<string> { "RR-01", "RR-02" },
                Runes = new List<string> { "UC-01|HC-01", "UC-02|HC-02", "UC-03|HC-03" },
                ClaimedNodeIds = new List<string> { "N1", "N2", "N3", "N4" }
            };
            state.RoguelikeRuns[run1.RunId] = run1;
            state.RoguelikeRuns[run2.RunId] = run2;
            _repo.SaveState(state);

            var campaignObj = new JObject
            {
                ["currentMapId"] = "camp-2",
                ["currentStageIndex"] = 4,
                ["stages"] = new JObject
                {
                    ["MS-01"] = new JObject { ["stageId"] = "MS-01", ["cleared"] = true, ["bestStars"] = 3 },
                    ["MS-02"] = new JObject { ["stageId"] = "MS-02", ["cleared"] = true, ["bestStars"] = 2 },
                    ["MS-03"] = new JObject { ["stageId"] = "MS-03", ["cleared"] = false, ["bestStars"] = 0 },
                    ["MS-04"] = 3
                },
                ["claimedRewards"] = new JArray { "camp-2:MS-01:easy", "CAMP-2:MS-01:EASY", "camp-2:MS-02:easy" }
            };
            _repo.WriteCampaignJsonObject(campaignObj);

            var snapshot = _manager.CaptureSnapshot(_repo);

            Assert.AreEqual(77777, snapshot.Economy.Gold);
            Assert.AreEqual(888, snapshot.Economy.Crystal);
            Assert.AreEqual(45, snapshot.Economy.KeyCount);
            Assert.AreEqual(46, snapshot.Economy.TotalResourceEntries);

            Assert.AreEqual(4, snapshot.Roster.UnitCount);
            Assert.AreEqual(3, snapshot.Roster.GearCount);
            Assert.AreEqual(6, snapshot.Roster.CardCount);
            Assert.AreEqual(4, snapshot.Roster.DeckAssignedCount);

            Assert.AreEqual(12, snapshot.Base.BuildingCount);
            Assert.AreEqual(10, snapshot.Base.PlacedBuildingCount);
            Assert.AreEqual(3, snapshot.Base.CivicCentreLevel);

            Assert.AreEqual("camp-2", snapshot.Campaign.CurrentMapId);
            Assert.AreEqual(4, snapshot.Campaign.CurrentStageIndex);
            Assert.AreEqual(3, snapshot.Campaign.ClearedStageCount);
            Assert.AreEqual(8, snapshot.Campaign.TotalStars);
            Assert.AreEqual(2, snapshot.Campaign.ClaimedRewardCount);

            Assert.AreEqual("rl-run-99", snapshot.Roguelike.ActiveRunId);
            Assert.AreEqual("completed", snapshot.Roguelike.Status);
            Assert.IsTrue(snapshot.Roguelike.BossDefeated);
            Assert.IsTrue(snapshot.Roguelike.Ended);
            Assert.IsTrue(snapshot.Roguelike.Victory);
            Assert.AreEqual(2, snapshot.Roguelike.RelicsCount);
            Assert.AreEqual(3, snapshot.Roguelike.RunesCount);
            Assert.AreEqual(4, snapshot.Roguelike.ClaimedNodeCount);
            Assert.AreEqual(2, snapshot.Roguelike.TotalRuns);

            Assert.AreEqual(14, snapshot.Modes.WaveDefenseMaxWave);
            Assert.AreEqual(1, snapshot.Modes.WaveDefenseTickets);
            Assert.AreEqual(2, snapshot.Modes.TowerOwnerRank);
            Assert.AreEqual(5, snapshot.Modes.TowerEntryCount);
        }

        [Test]
        public void GameStateManager_CaptureSnapshot_CorruptOrMissingFiles_ReturnsDefaultsWithoutWritingDisk()
        {
            var offlinePath = _repo.GetFullPath("offline_state.json");
            var campaignPath = _repo.GetFullPath("campaign_data.json");
            var roguelikePath = _repo.GetFullPath("roguelike_state.json");

            File.WriteAllText(offlinePath, "{broken-offline");
            File.WriteAllText(campaignPath, "{broken-campaign");
            File.Delete(roguelikePath);

            GameStateSnapshot snapshot = null;
            Assert.DoesNotThrow(() => snapshot = _manager.CaptureSnapshot(_repo));

            Assert.IsNotNull(snapshot);
            Assert.AreEqual(0, snapshot.Economy.Gold);
            Assert.AreEqual(0, snapshot.Economy.TotalResourceEntries);
            Assert.AreEqual(0, snapshot.Roster.UnitCount);
            Assert.AreEqual(0, snapshot.Base.CivicCentreLevel);
            Assert.AreEqual(0, snapshot.Campaign.ClearedStageCount);
            Assert.AreEqual(-1, snapshot.Campaign.CurrentStageIndex);
            Assert.AreEqual(string.Empty, snapshot.Roguelike.ActiveRunId);
            Assert.AreEqual(0, snapshot.Roguelike.TotalRuns);
            Assert.AreEqual(0, snapshot.Modes.TowerEntryCount);

            Assert.IsFalse(File.Exists(roguelikePath));
            Assert.IsFalse(File.Exists(offlinePath + ".corrupt"));
            Assert.IsFalse(File.Exists(campaignPath + ".corrupt"));
            Assert.AreEqual("{broken-offline", File.ReadAllText(offlinePath));
            Assert.AreEqual("{broken-campaign", File.ReadAllText(campaignPath));
        }

        [Test]
        public void GameStateManager_CaptureSnapshot_NullRepo_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.CaptureSnapshot((OfflineStorageRepository)null));
        }

        #endregion
    }
}
