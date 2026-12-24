using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HaremSeeker.Core.State;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using HaremSeeker.Contracts;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class OfflineStateIntegrationTests
    {
        private string _tempDir;
        private OfflineStorageRepository _storage;
        private OfflineAuthProvider _auth;
        private OfflineRpcRouter _router;
        private ISession _session;
        private List<(string Domain, string Reason)> _observedEvents;
        private Action<string, string> _domainHandler;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_OfflineStateTests_" + Guid.NewGuid().ToString("N"));
            _storage = new OfflineStorageRepository(_tempDir);
            _auth = new OfflineAuthProvider(_storage);
            _session = _auth.GetSession();
            _router = new OfflineRpcRouter(_storage, _auth, new OfflineNetworkGuard(), () => 0.1);

            GameStateManager.Instance.ResetForTest();
            _observedEvents = new List<(string Domain, string Reason)>();
            _domainHandler = (domain, reason) => _observedEvents.Add((domain, reason));
            GameStateManager.Instance.OnDomainChanged += _domainHandler;
        }

        [TearDown]
        public void TearDown()
        {
            if (_domainHandler != null)
            {
                GameStateManager.Instance.OnDomainChanged -= _domainHandler;
                _domainHandler = null;
            }
            GameStateManager.Instance.ResetForTest();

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

        [Test]
        public void OfflineRpcRouter_AllSixDomains_FireNotificationsAndMatchReadOnlySnapshot()
        {
            // Seed local buildings required by this integration test (fresh save starts with BD-14 only).
            var initState = _storage.LoadOrCreateState();
            var initNow = DateTime.UtcNow.ToString("O");
            initState.Resources.Add(OfflineStorageRepository.CreateBuildingInstance("bld-001", "BD-01", "-4,1", initNow));
            initState.Resources.Add(OfflineStorageRepository.CreateBuildingInstance("bld-009", "BD-02", string.Empty, initNow));
            _storage.SaveState(initState);

            // 1. base
            var placed = _router.AddResourceToMap(_session, "bld-009", "4,1", null).GetAwaiter().GetResult();
            Assert.IsTrue(placed);

            // 2. roster
            var equipped = _router.AddResourceToUnit(_session, "unit-001", "card-004").GetAwaiter().GetResult();
            Assert.IsTrue(equipped);

            // 3. campaign
            var clearRes = _router.RecordCampaignStageClear(_session, "camp-1", "MS-01", "easy", 3, "S", true)
                .GetAwaiter().GetResult();
            Assert.IsTrue(clearRes.FirstClearRewardGranted);

            // 4. roguelike (start run + claim node + verify duplicate claim does not double-grant or double-notify)
            var rlMap = _router.StartRoguelikeRun(_session, "{\"currentNode\":\"n0\",\"obol\":10}", true)
                .GetAwaiter().GetResult();
            Assert.IsFalse(string.IsNullOrEmpty(rlMap?.Id));

            var rlRewards = new List<RpcResourceQuantity>
            {
                new RpcResourceQuantity { Id = "R-01", Quantity = 123 },
                new RpcResourceQuantity { Id = "R-02", Quantity = 7 }
            };
            var firstClaim = _router.ClaimRoguelikeNodeReward(
                _session, rlMap.Id, "n1", "relic", "RR-01", 0, rlRewards, null).GetAwaiter().GetResult();
            Assert.IsTrue(firstClaim.Claimed);
            Assert.IsFalse(firstClaim.AlreadyClaimed);

            var eventsBeforeDup = _observedEvents.Count;
            var dupClaim = _router.ClaimRoguelikeNodeReward(
                _session, rlMap.Id, "n1", "relic", "RR-01", 0, rlRewards, null).GetAwaiter().GetResult();
            Assert.IsFalse(dupClaim.Claimed);
            Assert.IsTrue(dupClaim.AlreadyClaimed);
            Assert.AreEqual(eventsBeforeDup, _observedEvents.Count, "Duplicate node claim must not emit domain event.");

            // 5. wavedefense
            var usedTicket = _router.UseWaveDefense(_session, "wave_defense").GetAwaiter().GetResult();
            Assert.IsTrue(usedTicket);

            // 6. tower
            var towerBefore = _router.ListTowerClimb(_session).GetAwaiter().GetResult();
            var opponent = towerBefore.Data
                .Where(e => e.Rank < towerBefore.OwnerData.Rank)
                .OrderByDescending(e => e.Rank)
                .First();
            var updatedTower = _router.UpdateTowerClimb(_session, opponent.UserId).GetAwaiter().GetResult();
            Assert.IsTrue(updatedTower);

            // Verify all 6 domain events fired with count >= 1
            var counts = GameStateManager.Instance.DomainChangeCounts;
            foreach (var domain in new[] { "base", "roster", "campaign", "roguelike", "wavedefense", "tower" })
            {
                Assert.IsTrue(counts.ContainsKey(domain), $"Missing domain change count for '{domain}'.");
                Assert.GreaterOrEqual(counts[domain], 1, $"Expected at least 1 event for domain '{domain}'.");
            }
            Assert.GreaterOrEqual(counts["roguelike"], 2, "Expected events for StartRoguelikeRun and ClaimRoguelikeNodeReward.");

            // Record disk state before CaptureSnapshot to verify strictly read-only behavior
            var offlinePath = _storage.GetFullPath("offline_state.json");
            var campaignPath = _storage.GetFullPath("campaign_data.json");
            var roguelikePath = _storage.GetFullPath("roguelike_state.json");

            var offlineBytesBefore = File.ReadAllBytes(offlinePath);
            var campaignBytesBefore = File.ReadAllBytes(campaignPath);
            var roguelikeBytesBefore = File.ReadAllBytes(roguelikePath);
            var offlineWriteBefore = File.GetLastWriteTimeUtc(offlinePath);
            var campaignWriteBefore = File.GetLastWriteTimeUtc(campaignPath);
            var roguelikeWriteBefore = File.GetLastWriteTimeUtc(roguelikePath);

            // Parse persisted JSON files independently as source of truth
            var persistedBackend = JsonConvert.DeserializeObject<OfflineBackendState>(File.ReadAllText(offlinePath));
            var persistedCampaign = JObject.Parse(File.ReadAllText(campaignPath));
            var persistedRoguelike = JsonConvert.DeserializeObject<OfflineRoguelikeStateSnapshot>(File.ReadAllText(roguelikePath));

            var snapshot1 = GameStateManager.Instance.CaptureSnapshot(_storage);
            var snapshot2 = GameStateManager.Instance.CaptureSnapshot(_storage);

            int PersistedResourceCount(string resId) =>
                persistedBackend.Resources.Where(r => r != null && r.ResourceId == resId).Sum(r => Math.Max(0, r.Count));

            // Economy slice matches offline_state.json
            Assert.AreEqual(PersistedResourceCount("R-01"), snapshot1.Economy.Gold);
            Assert.AreEqual(PersistedResourceCount("R-02"), snapshot1.Economy.Crystal);
            Assert.AreEqual(PersistedResourceCount("R-31"), snapshot1.Economy.KeyCount);
            Assert.AreEqual(persistedBackend.Resources.Count(r => r != null), snapshot1.Economy.TotalResourceEntries);

            var expectedCampaignGold = clearRes.Rewards.TryGetValue("R-01", out var cg) ? cg : 0;
            Assert.AreEqual(50000 + expectedCampaignGold + 123, snapshot1.Economy.Gold);

            // Roster slice matches offline_state.json
            Assert.AreEqual(persistedBackend.Resources.Count(r => r != null && r.Category == "unit"), snapshot1.Roster.UnitCount);
            Assert.AreEqual(persistedBackend.GearLevels.Count(g => g != null), snapshot1.Roster.GearCount);
            Assert.AreEqual(persistedBackend.Resources.Count(r => r != null && r.Category == "card"), snapshot1.Roster.CardCount);
            Assert.AreEqual(4, snapshot1.Roster.DeckAssignedCount);

            // Base slice matches offline_state.json (bld-000 + seeded bld-001 + placed bld-009)
            Assert.AreEqual(3, snapshot1.Base.BuildingCount);
            Assert.AreEqual(3, snapshot1.Base.PlacedBuildingCount);
            Assert.AreEqual(persistedBackend.Castle.Level, snapshot1.Base.CivicCentreLevel);

            // Campaign slice matches campaign_data.json
            Assert.AreEqual("camp-1", persistedCampaign["currentMapId"]?.ToString());
            Assert.AreEqual("camp-1", snapshot1.Campaign.CurrentMapId);
            Assert.AreEqual(1, snapshot1.Campaign.ClearedStageCount);
            Assert.AreEqual(3, snapshot1.Campaign.TotalStars);
            Assert.AreEqual(((JArray)persistedCampaign["claimedRewards"]).Count, snapshot1.Campaign.ClaimedRewardCount);
            Assert.AreEqual(1, snapshot1.Campaign.ClaimedRewardCount);

            // Roguelike slice matches roguelike_state.json
            Assert.AreEqual(persistedRoguelike.CurrentId, snapshot1.Roguelike.ActiveRunId);
            Assert.AreEqual(rlMap.Id, snapshot1.Roguelike.ActiveRunId);
            Assert.AreEqual("active", snapshot1.Roguelike.Status);
            Assert.IsFalse(snapshot1.Roguelike.Ended);
            Assert.IsFalse(snapshot1.Roguelike.Victory);
            Assert.AreEqual(1, snapshot1.Roguelike.RelicsCount);
            Assert.AreEqual(1, snapshot1.Roguelike.ClaimedNodeCount);
            Assert.AreEqual(persistedRoguelike.Runs.Count, snapshot1.Roguelike.TotalRuns);
            Assert.AreEqual(1, snapshot1.Roguelike.TotalRuns);

            // Modes slice matches offline_state.json
            Assert.AreEqual(persistedBackend.MaxWaveDefense, snapshot1.Modes.WaveDefenseMaxWave);
            Assert.AreEqual(2, snapshot1.Modes.WaveDefenseTickets);
            Assert.AreEqual((int)opponent.Rank, snapshot1.Modes.TowerOwnerRank);
            Assert.AreEqual(persistedBackend.TowerEntries.Count, snapshot1.Modes.TowerEntryCount);

            // CaptureSnapshot must be idempotent and strictly read-only (zero writes / no double-grant)
            Assert.AreEqual(snapshot1.Economy.Gold, snapshot2.Economy.Gold);
            Assert.AreEqual(snapshot1.Economy.Crystal, snapshot2.Economy.Crystal);
            Assert.AreEqual(snapshot1.Roster.DeckAssignedCount, snapshot2.Roster.DeckAssignedCount);
            Assert.AreEqual(snapshot1.Base.PlacedBuildingCount, snapshot2.Base.PlacedBuildingCount);
            Assert.AreEqual(snapshot1.Campaign.ClaimedRewardCount, snapshot2.Campaign.ClaimedRewardCount);
            Assert.AreEqual(snapshot1.Roguelike.ClaimedNodeCount, snapshot2.Roguelike.ClaimedNodeCount);
            Assert.AreEqual(snapshot1.Modes.WaveDefenseTickets, snapshot2.Modes.WaveDefenseTickets);
            Assert.AreEqual(snapshot1.Modes.TowerOwnerRank, snapshot2.Modes.TowerOwnerRank);

            CollectionAssert.AreEqual(offlineBytesBefore, File.ReadAllBytes(offlinePath));
            CollectionAssert.AreEqual(campaignBytesBefore, File.ReadAllBytes(campaignPath));
            CollectionAssert.AreEqual(roguelikeBytesBefore, File.ReadAllBytes(roguelikePath));
            Assert.AreEqual(offlineWriteBefore, File.GetLastWriteTimeUtc(offlinePath));
            Assert.AreEqual(campaignWriteBefore, File.GetLastWriteTimeUtc(campaignPath));
            Assert.AreEqual(roguelikeWriteBefore, File.GetLastWriteTimeUtc(roguelikePath));
        }

        [Test]
        public void OfflineRpcRouter_NonMutatingCalls_DoNotEmitSpuriousDomainEvents()
        {
            var initState = _storage.LoadOrCreateState();
            initState.Resources.Add(OfflineStorageRepository.CreateBuildingInstance("bld-001", "BD-01", "-4,1", DateTime.UtcNow.ToString("O")));
            _storage.SaveState(initState);

            Assert.IsFalse(_router.AddResourceToMap(_session, "missing-bld", "4,1", null).GetAwaiter().GetResult());
            Assert.IsFalse(_router.MergeBuilding(_session, "bld-001", "bld-001").GetAwaiter().GetResult());
            _router.CampaignReward(_session, "camp-1", "MS-01", "easy", claim: false).GetAwaiter().GetResult();

            Assert.IsEmpty(_observedEvents);
            Assert.IsEmpty(GameStateManager.Instance.DomainChangeCounts);

            _router.CampaignReward(_session, "camp-1", "MS-01", "easy", claim: true).GetAwaiter().GetResult();
            Assert.AreEqual(1, GameStateManager.Instance.DomainChangeCounts["campaign"]);
        }
    }
}
