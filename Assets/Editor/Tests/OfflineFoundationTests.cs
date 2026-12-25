using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using HaremSeeker.Contracts;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class OfflineFoundationTests
    {
        private const int AsyncTimeoutMs = 5000;

        private string _tempDir;
        private OfflineStorageRepository _storage;
        private OfflineAuthProvider _auth;
        private OfflineNetworkGuard _guard;
        private OfflineRpcRouter _router;
        private ISession _session;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_OfflineTests_" + Guid.NewGuid().ToString("N"));
            _storage = new OfflineStorageRepository(_tempDir);
            _auth = new OfflineAuthProvider(_storage);
            _guard = new OfflineNetworkGuard();
            _router = new OfflineRpcRouter(_storage, _auth, _guard, () => 0.0);
            _session = _auth.GetSession();
        }

        [TearDown]
        public void TearDown()
        {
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

        #region Helpers

        private static T AwaitWithTimeout<T>(Task<T> task, int timeoutMs = AsyncTimeoutMs)
        {
            Assert.IsNotNull(task, "Async RPC task must not be null.");
            var completed = Task.WhenAny(task, Task.Delay(timeoutMs)).GetAwaiter().GetResult();
            if (!ReferenceEquals(completed, task))
            {
                Assert.Fail($"Async operation timed out after {timeoutMs} ms.");
            }
            return task.GetAwaiter().GetResult();
        }

        private void SetResourceCount(string resourceId, int count)
        {
            var state = _storage.LoadOrCreateState();
            var entry = state.Resources.FirstOrDefault(r =>
                string.Equals(r.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase));
            Assert.IsNotNull(entry, $"Expected seeded resource '{resourceId}' in offline state.");
            entry.Count = count;
            _storage.SaveState(state);
        }

        private int GetResourceCount(string resourceId)
        {
            return AwaitWithTimeout(_router.CountUserResource(_session, resourceId));
        }

        #endregion

        #region OfflineStorageRepository Tests

        [Test]
        public void Storage_UsesIsolatedTempDirectoryNotPersistentDataPath()
        {
            var normalizedBase = Path.GetFullPath(_storage.BaseDirectory);
            var normalizedTemp = Path.GetFullPath(Path.GetTempPath());
            StringAssert.StartsWith(normalizedTemp, normalizedBase);
            Assert.AreNotEqual(
                Path.GetFullPath(Path.Combine(Application.persistentDataPath, "OfflineSave")),
                normalizedBase);
        }

        [Test]
        public void Storage_RoundTrip_AllRequiredCollectionsAndKeys()
        {
            var cases = new[]
            {
                new { Collection = "private", Key = "storage", FileName = "private_storage.json", Json = "{\"heroLevel\":5,\"clientId\":\"test-private\"}" },
                new { Collection = "public", Key = "storage", FileName = "public_storage.json", Json = "{\"displayName\":\"Seeker\",\"publicFlag\":true}" },
                new { Collection = "campaign", Key = "data", FileName = "campaign_data.json", Json = "{\"stages\":{\"MS-01\":3}}" },
                new { Collection = "roguelike", Key = "state", FileName = "roguelike_state.json", Json = "{\"currentId\":\"rl-test\",\"maps\":{}}" },
                new { Collection = "tower", Key = "state", FileName = "tower_state.json", Json = "{\"ownerMetadata\":\"{}\",\"entries\":[{\"rank\":1}]}" },
                new { Collection = "wave", Key = "state", FileName = "wave_state.json", Json = "{\"maxWaveDefense\":9}" },
                new { Collection = "wavedefense", Key = "state", FileName = "wave_state.json", Json = "{\"maxWaveDefense\":12}" }
            };

            foreach (var c in cases)
            {
                Assert.AreEqual(c.FileName, _storage.ResolveFileName(c.Collection, c.Key),
                    $"Unexpected filename mapping for {c.Collection}/{c.Key}.");

                var written = _storage.WriteStorage(c.Collection, c.Key, c.Json);
                Assert.IsNotNull(written);
                Assert.AreEqual(c.Collection, written.Collection);
                Assert.AreEqual(c.Key, written.Key);
                Assert.IsNotEmpty(written.Version);
                Assert.IsTrue(_storage.Exists(c.Collection, c.Key));
                Assert.IsTrue(File.Exists(_storage.GetFullPath(c.FileName)));

                var read = _storage.ReadStorage(c.Collection, c.Key);
                Assert.IsNotNull(read);
                Assert.AreEqual(c.Json, read.Value);
                Assert.AreEqual(written.Version, read.Version);
            }
        }

        [Test]
        public void Storage_ArenaData_DisabledAndRecordedInNetworkGuard()
        {
            OfflineNetworkGuard.Default.Reset();
            try
            {
                Assert.IsNull(_storage.ResolveFileName("arena", "data"));
                Assert.IsFalse(_storage.Exists("arena", "data"));

                var read = _storage.ReadStorage("arena", "data");
                Assert.IsNull(read);

                var written = _storage.WriteStorage("arena", "data", "{\"rank\":1}");
                Assert.IsNotNull(written);
                Assert.AreEqual("disabled", written.Version);
                Assert.AreEqual("{}", written.Value);

                Assert.GreaterOrEqual(OfflineNetworkGuard.Default.BlockedCount, 2);
                Assert.IsTrue(OfflineNetworkGuard.Default.BlockedCalls.ContainsKey("Storage.Read:arena/data"));
                Assert.IsTrue(OfflineNetworkGuard.Default.BlockedCalls.ContainsKey("Storage.Write:arena/data"));
            }
            finally
            {
                OfflineNetworkGuard.Default.Reset();
            }
        }

        [Test]
        public void Storage_RestartPersistence_NewRepositoryInstanceReadsSavedDataAndState()
        {
            const string campaignPayload = "{\"stages\":{\"MS-01\":3,\"MS-02\":2}}";
            const string privatePayload = "{\"languageCode\":\"en\",\"heroLevel\":7}";
            _storage.WriteStorage("campaign", "data", campaignPayload);
            _storage.WriteStorage("private", "storage", privatePayload);

            var state = _storage.LoadOrCreateState();
            state.Hero.Level = 9;
            state.Hero.Xp = 42;
            state.MaxWaveDefense = 11;
            state.CurrentRoguelikeId = "rl-restart-01";
            state.TowerOwnerMetadata = "{\"floor\":5}";
            _storage.SaveState(state);

            // Simulate application restart with a fresh repository pointing to the same temp directory
            var restartedRepo = new OfflineStorageRepository(_tempDir);
            Assert.AreEqual(campaignPayload, restartedRepo.ReadStorage("campaign", "data").Value);
            Assert.AreEqual(privatePayload, restartedRepo.ReadStorage("private", "storage").Value);

            var reloadedState = restartedRepo.LoadOrCreateState();
            Assert.AreEqual(9, reloadedState.Hero.Level);
            Assert.AreEqual(42, reloadedState.Hero.Xp);
            Assert.AreEqual(11, reloadedState.MaxWaveDefense);
            Assert.AreEqual("rl-restart-01", reloadedState.CurrentRoguelikeId);
            Assert.AreEqual("{\"floor\":5}", reloadedState.TowerOwnerMetadata);
        }

        [Test]
        public void Storage_VersionTracking_DeterministicChangesOnUpdateAndRestoresOnRead()
        {
            var firstWrite = _storage.WriteStorage("campaign", "data", "{\"v\":1}");
            Assert.IsNotEmpty(firstWrite.Version);
            Assert.AreEqual(firstWrite.Version, _storage.GetCachedVersion("campaign", "data"));

            var sameWrite = _storage.WriteStorage("campaign", "data", "{\"v\":1}");
            Assert.AreEqual(firstWrite.Version, sameWrite.Version);

            var updatedWrite = _storage.WriteStorage("campaign", "data", "{\"v\":2}");
            Assert.AreNotEqual(firstWrite.Version, updatedWrite.Version);
            Assert.AreEqual(updatedWrite.Version, _storage.GetCachedVersion("campaign", "data"));

            var freshRepo = new OfflineStorageRepository(_tempDir);
            Assert.IsNull(freshRepo.GetCachedVersion("campaign", "data"));
            var read = freshRepo.ReadStorage("campaign", "data");
            Assert.AreEqual(updatedWrite.Version, read.Version);
            Assert.AreEqual(updatedWrite.Version, freshRepo.GetCachedVersion("campaign", "data"));
        }

        [Test]
        public void Storage_CorruptJsonRecovery_ReturnsSafeDefaultsWithoutThrowing()
        {
            var privatePath = _storage.GetFullPath("private_storage.json");
            var campaignPath = _storage.GetFullPath("campaign_data.json");
            var statePath = _storage.GetFullPath("offline_state.json");

            File.WriteAllText(privatePath, "{not valid json!!!");
            File.WriteAllText(campaignPath, "   ");
            File.WriteAllText(statePath, "[broken-state");

            OfflineStorageRecord privateRec = null;
            OfflineStorageRecord campaignRec = null;
            OfflineBackendState recoveredState = null;

            Assert.DoesNotThrow(() => privateRec = _storage.ReadStorage("private", "storage"));
            Assert.DoesNotThrow(() => campaignRec = _storage.ReadStorage("campaign", "data"));
            Assert.DoesNotThrow(() => recoveredState = _storage.LoadOrCreateState());

            Assert.IsNotNull(privateRec);
            Assert.DoesNotThrow(() => JObject.Parse(privateRec.Value));
            Assert.IsTrue(File.Exists(privatePath + ".corrupt"));

            Assert.IsNotNull(campaignRec);
            Assert.DoesNotThrow(() => JToken.Parse(campaignRec.Value));
            Assert.IsTrue(File.Exists(campaignPath + ".corrupt"));

            Assert.IsNotNull(recoveredState);
            Assert.IsNotNull(recoveredState.Hero);
            Assert.GreaterOrEqual(recoveredState.Hero.Level, 1);
            Assert.IsNotEmpty(recoveredState.Resources);
            Assert.IsTrue(File.Exists(statePath + ".corrupt"));

            // Healed files on disk should now parse cleanly
            Assert.DoesNotThrow(() => JToken.Parse(File.ReadAllText(privatePath)));
            Assert.DoesNotThrow(() => JToken.Parse(File.ReadAllText(campaignPath)));
            Assert.DoesNotThrow(() => JToken.Parse(File.ReadAllText(statePath)));
        }

        [Test]
        public void Storage_WriteInvalidJson_ThrowsAndPreservesExistingValidFile()
        {
            const string validJson = "{\"ok\":true}";
            _storage.WriteStorage("campaign", "data", validJson);

            Assert.Catch<Exception>(() => _storage.WriteStorage("campaign", "data", "{invalid"));

            Assert.AreEqual(validJson, _storage.ReadStorage("campaign", "data").Value);
        }

        #endregion

        #region OfflineAuthProvider Tests

        [Test]
        public void Auth_DeterministicLocalProfileAndNonExpiringSession()
        {
            var session1 = _auth.GetSession();
            var session2 = new OfflineAuthProvider(new OfflineStorageRepository(_tempDir)).GetSession();

            Assert.IsNotNull(session1);
            Assert.AreEqual(OfflineAuthProvider.DefaultUserId, session1.UserId);
            Assert.AreEqual(OfflineAuthProvider.DefaultUsername, session1.Username);
            Assert.AreEqual(session1.UserId, session2.UserId);
            Assert.AreEqual(session1.Username, session2.Username);
            Assert.AreEqual(session1.AuthToken, session2.AuthToken);
            Assert.IsNotEmpty(session1.AuthToken);
            Assert.IsNotEmpty(session1.RefreshToken);

            var farFuture = DateTime.UtcNow.AddYears(50);
            Assert.IsFalse(session1.IsExpired);
            Assert.IsFalse(session1.IsRefreshExpired);
            Assert.IsFalse(session1.HasExpired(farFuture));
            Assert.IsFalse(session1.HasRefreshExpired(farFuture));
            Assert.Greater(session1.ExpireTime, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Assert.AreEqual(session1.UserId, _auth.CurrentSession.UserId);
        }

        [Test]
        public void Auth_GetAccountAndGetUser_ReturnsLocalPlayerOnlyAndPersistsUpdates()
        {
            var account = _auth.GetAccount();
            Assert.IsNotNull(account);
            Assert.IsNotNull(account.User);
            Assert.AreEqual(OfflineAuthProvider.DefaultUserId, account.User.Id);
            Assert.AreEqual(OfflineAuthProvider.DefaultUsername, account.User.Username);
            Assert.AreEqual(OfflineAuthProvider.DefaultDisplayName, account.User.DisplayName);
            Assert.AreEqual(OfflineAuthProvider.DefaultEmail, account.Email);

            var localUser = _auth.GetUser(OfflineAuthProvider.DefaultUserId);
            Assert.IsNotNull(localUser);
            Assert.AreEqual(OfflineAuthProvider.DefaultUserId, localUser.Id);
            Assert.IsNull(_auth.GetUser("unknown-remote-user"));
            Assert.IsNull(_auth.GetUser(string.Empty));

            _auth.UpdateAccount(username: "LocalHero", displayName: "Local Hero", avatarUrl: "3", avatarFrameUrl: "2", langTag: "vi");

            var restartedAuth = new OfflineAuthProvider(new OfflineStorageRepository(_tempDir));
            var updatedAccount = restartedAuth.GetAccount();
            Assert.AreEqual("LocalHero", updatedAccount.User.Username);
            Assert.AreEqual("Local Hero", updatedAccount.User.DisplayName);
            Assert.AreEqual("3", updatedAccount.User.AvatarUrl);
            Assert.AreEqual("2", updatedAccount.User.AvatarFrameUrl);
            Assert.AreEqual("vi", updatedAccount.User.LangTag);
            Assert.AreEqual("LocalHero", restartedAuth.GetSession().Username);
        }

        #endregion

        #region OfflineRpcRouter — Category A Tests

        [Test]
        public void Rpc_CategoryA_GetCastle_ReturnsValidLocalCastle()
        {
            var castle = AwaitWithTimeout(_router.GetCastle(_session));
            Assert.IsNotNull(castle);
            Assert.GreaterOrEqual(castle.Level, 1);
            Assert.GreaterOrEqual(castle.HeroLevel, 1);
            Assert.IsNotNull(castle.Locations);
            Assert.IsNotNull(castle.Slots);
            Assert.IsNotEmpty(castle.Locations.ToList());
            Assert.AreEqual(0, castle.Slots.Count(), "Fresh save must start with 0 unlocked buildable slots.");
        }

        [Test]
        public void Rpc_CategoryA_CollectResources_AddsPendingAndBaselineYield()
        {
            var state = _storage.LoadOrCreateState();
            var slots = state.Castle.Slots?.ToList() ?? new List<string>();
            if (!slots.Contains("-2,1")) slots.Add("-2,1");
            state.Castle.Slots = slots;
            state.Resources.Add(OfflineStorageRepository.CreateBuildingInstance("bld-002", "BD-02", "-2,1", DateTime.UtcNow.ToString("O")));
            _storage.SaveState(state);

            var goldBefore = GetResourceCount("R-01");

            // Instant production puts 250 R-01 into pending resources on bld-002
            var started = AwaitWithTimeout(_router.StartProduceToMap(_session, "bld-002", "-2,1", "R-01", 250, 0, true));
            Assert.IsTrue(started);

            var collectedPending = AwaitWithTimeout(_router.CollectResources(_session, "bld-002", 0));
            Assert.IsTrue(collectedPending);
            Assert.AreEqual(goldBefore + 250, GetResourceCount("R-01"));

            // Collecting again with empty pending yields baseline +100 R-01
            var collectedBaseline = AwaitWithTimeout(_router.CollectResources(_session, "bld-002", 0));
            Assert.IsTrue(collectedBaseline);
            Assert.AreEqual(goldBefore + 350, GetResourceCount("R-01"));

            // Unknown building ID returns false without mutating gold
            Assert.IsFalse(AwaitWithTimeout(_router.CollectResources(_session, "missing-bld", 0)));
            Assert.AreEqual(goldBefore + 350, GetResourceCount("R-01"));
        }

        [Test]
        public void Rpc_CategoryA_ListGameResourceAndListResource_ReturnSeededItems()
        {
            var gameBuildings = AwaitWithTimeout(_router.ListGameResource(_session, "building")).ToList();
            Assert.IsNotEmpty(gameBuildings);
            Assert.IsTrue(gameBuildings.All(b => string.Equals(b.Category, "building", StringComparison.OrdinalIgnoreCase)));

            var resources = AwaitWithTimeout(_router.ListResource(_session, "resource")).ToList();
            Assert.IsNotEmpty(resources);
            Assert.IsTrue(resources.Any(r => r.ResourceId == "R-01"));
            Assert.IsTrue(resources.Any(r => r.ResourceId == "R-02"));
            Assert.IsTrue(resources.Any(r => r.ResourceId == "R-31"));

            var units = AwaitWithTimeout(_router.ListResource(_session, "unit")).ToList();
            Assert.GreaterOrEqual(units.Count, 3);

            var all = AwaitWithTimeout(_router.ListResource(_session, "")).ToList();
            Assert.Greater(all.Count, resources.Count);
        }

        [Test]
        public void Rpc_CategoryA_CardGacha_DrawsCardsAndClampsInsufficientBalance()
        {
            var ticketsBefore = GetResourceCount("R-31");
            var cardsBefore = AwaitWithTimeout(_router.ListResource(_session, "card")).Count();

            var drawn = AwaitWithTimeout(_router.CardGacha(_session, 2)).ToList();
            Assert.AreEqual(2, drawn.Count);
            Assert.AreEqual("UC-01|HC-01", drawn[0]);
            Assert.AreEqual(ticketsBefore - 2, GetResourceCount("R-31"));
            Assert.AreEqual(cardsBefore + 2, AwaitWithTimeout(_router.ListResource(_session, "card")).Count());

            // Non-negative clamping: insufficient tickets must throw and leave balance untouched
            SetResourceCount("R-31", 1);
            var ex = Assert.Throws<ApiResponseException>(() => AwaitWithTimeout(_router.CardGacha(_session, 5)));
            Assert.AreEqual(400, ex.StatusCode);
            Assert.AreEqual(1, GetResourceCount("R-31"));
        }

        [Test]
        public void Rpc_CategoryA_BlueprintGacha_AddsBlueprintsAndPersists()
        {
            var bpBefore = GetResourceCount("BP|E-01");
            var drawn = AwaitWithTimeout(_router.BlueprintGacha(_session, 2)).ToList();

            Assert.AreEqual(2, drawn.Count);
            Assert.AreEqual("BP|E-01", drawn[0]);
            Assert.AreEqual(bpBefore + 2, GetResourceCount("BP|E-01"));
        }

        [Test]
        public void Rpc_CategoryA_BuildingGacha_AddsBuildingAndClampsZeroCostResource()
        {
            var goldBefore = GetResourceCount("R-01");
            var buildingsBefore = AwaitWithTimeout(_router.ListResource(_session, "building")).Count();

            var drawn = AwaitWithTimeout(_router.BuildingGacha(_session, "R-01")).ToList();
            Assert.AreEqual(1, drawn.Count);
            Assert.IsNotEmpty(drawn[0]);
            Assert.AreEqual(goldBefore - 1, GetResourceCount("R-01"));
            Assert.AreEqual(buildingsBefore + 1, AwaitWithTimeout(_router.ListResource(_session, "building")).Count());

            // Cost resource at 0 must never go negative
            SetResourceCount("R-01", 0);
            var zeroCostDrawn = AwaitWithTimeout(_router.BuildingGacha(_session, "R-01")).ToList();
            Assert.AreEqual(1, zeroCostDrawn.Count);
            Assert.AreEqual(0, GetResourceCount("R-01"));
        }

        [Test]
        public void Rpc_CategoryA_UpgradeUnitLevel_SpendsGoldAndClampsWhenInsufficient()
        {
            var goldBefore = GetResourceCount("R-01");

            // Starter unit-001 starts at star 1; cost to star 2 is 200 * 1 = 200 gold
            var newStar = AwaitWithTimeout(_router.UpgradeUnitLevel(_session, "unit-001"));
            Assert.AreEqual(2, newStar);
            Assert.AreEqual(goldBefore - 200, GetResourceCount("R-01"));

            // Next upgrade costs 400 gold; with only 50 gold it must refuse and clamp at 50
            SetResourceCount("R-01", 50);
            var unchangedStar = AwaitWithTimeout(_router.UpgradeUnitLevel(_session, "unit-001"));
            Assert.AreEqual(2, unchangedStar);
            Assert.AreEqual(50, GetResourceCount("R-01"));
        }

        [Test]
        public void Rpc_CategoryA_UpgradeGearLevel_UsesConfigAndClampsWhenInsufficient()
        {
            var config = AwaitWithTimeout(_router.GetGearConfig(_session));
            Assert.IsNotNull(config);
            Assert.IsTrue(config.ContainsKey(1), "Gear config must include level 1.");
            Assert.IsTrue(config.ContainsKey(2), "Gear config must include level 2 from GearUpgrade.json.");

            var goldBefore = GetResourceCount("R-01");
            var ironBefore = GetResourceCount("R-11");
            var lvl2Req = config[2].Resources;
            var expectedGoldCost = lvl2Req.First(r => r.Id == "R-01").Quantity;
            var expectedIronCost = lvl2Req.First(r => r.Id == "R-11").Quantity;

            // Seeded unit-001/E-01 starts at level 1; deterministic RNG (0.0) always succeeds
            var upgradedLevel = AwaitWithTimeout(_router.UpgradeGearLevel(_session, "unit-001", "E-01"));
            Assert.AreEqual(2, upgradedLevel);
            Assert.AreEqual(goldBefore - expectedGoldCost, GetResourceCount("R-01"));
            Assert.AreEqual(ironBefore - expectedIronCost, GetResourceCount("R-11"));

            // Insufficient resources must keep level unchanged and never go negative
            SetResourceCount("R-01", 50);
            SetResourceCount("R-11", 5);
            var unchangedLevel = AwaitWithTimeout(_router.UpgradeGearLevel(_session, "unit-001", "E-01"));
            Assert.AreEqual(2, unchangedLevel);
            Assert.AreEqual(50, GetResourceCount("R-01"));
            Assert.AreEqual(5, GetResourceCount("R-11"));
        }

        [Test]
        public void Rpc_CategoryA_SellRune_RemovesCardGrantsGoldAndPreventsDoubleSell()
        {
            var goldBefore = GetResourceCount("R-01");
            var cardsBefore = AwaitWithTimeout(_router.ListResource(_session, "card")).Count();

            Assert.IsFalse(AwaitWithTimeout(_router.SellRune(_session, Array.Empty<string>())));

            var sold = AwaitWithTimeout(_router.SellRune(_session, new[] { "card-001" }));
            Assert.IsTrue(sold);
            Assert.AreEqual(goldBefore + 100, GetResourceCount("R-01"));
            Assert.AreEqual(cardsBefore - 1, AwaitWithTimeout(_router.ListResource(_session, "card")).Count());

            // Equipped card should also have been detached from unit-001
            var unitCards = AwaitWithTimeout(_router.ListResourceOnUnit(_session, new[] { "unit-001" }));
            Assert.IsTrue(unitCards.ContainsKey("unit-001"));
            Assert.IsFalse(unitCards["unit-001"].Cards.Any(c => c.Id == "card-001"));

            // Selling same card ID again must return false with no duplicate gold
            Assert.IsFalse(AwaitWithTimeout(_router.SellRune(_session, new[] { "card-001" })));
            Assert.AreEqual(goldBefore + 100, GetResourceCount("R-01"));
        }

        [Test]
        public void Rpc_CategoryA_MatchReward_GrantsOnceAndPreventsDuplicateClaim()
        {
            var goldBefore = GetResourceCount("R-01");
            var ironBefore = GetResourceCount("R-11");

            var first = AwaitWithTimeout(_router.MatchReward(_session, "match-local-001"));
            Assert.IsNotEmpty(first);
            Assert.AreEqual(goldBefore + 150, GetResourceCount("R-01"));
            Assert.AreEqual(ironBefore + 5, GetResourceCount("R-11"));

            var duplicate = AwaitWithTimeout(_router.MatchReward(_session, "match-local-001"));
            Assert.IsEmpty(duplicate);
            Assert.AreEqual(goldBefore + 150, GetResourceCount("R-01"));
            Assert.AreEqual(ironBefore + 5, GetResourceCount("R-11"));
        }

        [Test]
        public void Rpc_CategoryA_CampaignReward_FirstClearAndRepeatProtection()
        {
            var goldBefore = GetResourceCount("R-01");
            var crystalBefore = GetResourceCount("R-02");
            var ironBefore = GetResourceCount("R-11");

            // Preview only (claim = false) must not mutate resources
            var preview = AwaitWithTimeout(_router.CampaignReward(_session, "camp-1", "MS-01", "normal", claim: false));
            Assert.AreEqual(500, preview["R-01"]);
            Assert.AreEqual(2, preview["R-02"]);
            Assert.AreEqual(2, preview["R-11"]);
            Assert.AreEqual(goldBefore, GetResourceCount("R-01"));

            // First clear claims full rewards
            var first = AwaitWithTimeout(_router.CampaignReward(_session, "camp-1", "MS-01", "normal", claim: true));
            Assert.AreEqual(500, first["R-01"]);
            Assert.AreEqual(goldBefore + 500, GetResourceCount("R-01"));
            Assert.AreEqual(crystalBefore + 2, GetResourceCount("R-02"));
            Assert.AreEqual(ironBefore + 2, GetResourceCount("R-11"));

            // Repeat clear grants reduced gold only (no duplicate crystal/iron first-clear reward)
            var repeat = AwaitWithTimeout(_router.CampaignReward(_session, "camp-1", "MS-01", "normal", claim: true));
            Assert.IsTrue(repeat.ContainsKey("R-01"));
            Assert.IsFalse(repeat.ContainsKey("R-02"));
            Assert.IsFalse(repeat.ContainsKey("R-11"));
            Assert.AreEqual(125, repeat["R-01"]);
            Assert.AreEqual(goldBefore + 625, GetResourceCount("R-01"));
            Assert.AreEqual(crystalBefore + 2, GetResourceCount("R-02"));
            Assert.AreEqual(ironBefore + 2, GetResourceCount("R-11"));
        }

        [Test]
        public void Rpc_CategoryA_UpdateAndGetRoguelikeMap_PersistsAcrossRestart()
        {
            const string roguelikeId = "rl-run-42";
            const string metadata = "{\"currentNode\":3,\"hp\":88}";

            var updated = AwaitWithTimeout(_router.UpdateRoguelikeMap(_session, roguelikeId, metadata));
            Assert.IsTrue(updated);
            Assert.IsTrue(File.Exists(_storage.GetFullPath("roguelike_state.json")));

            var restartedRouter = new OfflineRpcRouter(new OfflineStorageRepository(_tempDir), guard: new OfflineNetworkGuard());
            var byId = AwaitWithTimeout(restartedRouter.GetRoguelikeMap(_session, roguelikeId));
            Assert.IsNotNull(byId);
            Assert.AreEqual(roguelikeId, byId.Id);
            Assert.AreEqual(metadata, byId.MetaData);

            var latest = AwaitWithTimeout(restartedRouter.GetRoguelikeMap(_session, "-1"));
            Assert.IsNotNull(latest);
            Assert.AreEqual(roguelikeId, latest.Id);
            Assert.AreEqual(metadata, latest.MetaData);
        }

        [Test]
        public void Rpc_CategoryA_WaveDefense_DailyUseClampsTicketsAndRewardPersists()
        {
            var daily = AwaitWithTimeout(_router.GetWaveDefenseDaily(_session));
            Assert.IsNotNull(daily);
            Assert.IsNotNull(daily.Item1);
            Assert.IsNotNull(daily.Item2);
            Assert.IsNotEmpty(daily.Item1.Id);
            Assert.IsNotEmpty(daily.Item1.Description);
            Assert.AreEqual("good", daily.Item1.Type);
            Assert.AreEqual("bad", daily.Item2.Type);

            // Starts with 3 tickets; consuming 4th must fail cleanly and remain at 0
            Assert.IsTrue(AwaitWithTimeout(_router.UseWaveDefense(_session)));
            Assert.IsTrue(AwaitWithTimeout(_router.UseWaveDefense(_session)));
            Assert.IsTrue(AwaitWithTimeout(_router.UseWaveDefense(_session)));
            Assert.IsFalse(AwaitWithTimeout(_router.UseWaveDefense(_session)));
            Assert.AreEqual(0, _storage.LoadOrCreateState().WaveDefenseTickets);

            var goldBefore = GetResourceCount("R-01");
            var ironBefore = GetResourceCount("R-11");
            var crystalBefore = GetResourceCount("R-02");

            var rewards = AwaitWithTimeout(_router.WaveDefenseReward(_session, 6));
            Assert.AreEqual(720, rewards["R-01"]);
            Assert.AreEqual(24, rewards["R-11"]);
            Assert.AreEqual(12, rewards["R-02"]);
            Assert.AreEqual(goldBefore + 720, GetResourceCount("R-01"));
            Assert.AreEqual(ironBefore + 24, GetResourceCount("R-11"));
            Assert.AreEqual(crystalBefore + 12, GetResourceCount("R-02"));
            Assert.AreEqual(6, _storage.LoadOrCreateState().MaxWaveDefense);
        }

        [Test]
        public void Rpc_CategoryA_TowerClimb_RegisterUpdateAndListPersistsAcrossRestart()
        {
            var payload = new { floor = 7, deck = new[] { "U-01", "U-02" } };
            Assert.IsTrue(AwaitWithTimeout(_router.RegisterTowerClimb(_session, payload)));
            Assert.IsTrue(AwaitWithTimeout(_router.UpdateTowerClimb(_session, "opponent-none")));
            Assert.IsTrue(File.Exists(_storage.GetFullPath("tower_state.json")));

            var restartedRouter = new OfflineRpcRouter(new OfflineStorageRepository(_tempDir), guard: new OfflineNetworkGuard());
            var tower = AwaitWithTimeout(restartedRouter.ListTowerClimb(_session));
            Assert.IsNotNull(tower);
            Assert.IsNotNull(tower.OwnerData);
            Assert.AreEqual(OfflineAuthProvider.DefaultUserId, tower.OwnerData.UserId);
            StringAssert.Contains("\"floor\":7", tower.OwnerData.Metadata);
            Assert.IsNotNull(tower.Data);
            Assert.IsTrue(tower.Data.Any(e => e.UserId == OfflineAuthProvider.DefaultUserId));
        }

        #endregion

        #region OfflineRpcRouter — Category B & C + Guard Tests

        [Test]
        public void Rpc_CategoryB_SafeStubs_ReturnValidResponsesAndRecordInGuard()
        {
            var serverInfo = AwaitWithTimeout(_router.GetServerInfo());
            Assert.IsNotNull(serverInfo);
            Assert.Greater(serverInfo.Timestamp, 0L);

            var paramJson = AwaitWithTimeout(_router.GetParameter("game_config"));
            Assert.IsNotEmpty(paramJson);
            var paramObj = JObject.Parse(paramJson);
            Assert.IsFalse(paramObj["firebase_enabled"]?.Value<bool>() ?? false);
            Assert.IsFalse(paramObj["debug_mode"]?.Value<bool>() ?? true);

            var dailyRewards = AwaitWithTimeout(_router.ListDailyReward(_session));
            Assert.IsNotNull(dailyRewards);
            Assert.IsEmpty(dailyRewards.ToList()); // Unclaimed on fresh save; claim flow tested in LocalServicesFullTests.

            var achievements = AwaitWithTimeout(_router.ListAchievement(_session));
            Assert.IsNotNull(achievements);
            Assert.IsNotEmpty(achievements);

            Assert.AreEqual(2, _guard.StubbedCount);
            Assert.AreEqual(0, _guard.BlockedCount);
            Assert.IsTrue(_guard.StubbedCalls.ContainsKey("GetServerInfo"));
            Assert.IsTrue(_guard.StubbedCalls.ContainsKey("GetParameter:game_config"));
        }

        [Test]
        public void Rpc_CategoryC_DisabledOnlineRpcs_FailCleanlyAndRecordInGuard()
        {
            Assert.IsNull(AwaitWithTimeout(_router.CreateMatch(_session, new { mode = "pvp" })));
            Assert.IsFalse(AwaitWithTimeout(_router.ChallengeMatch(_session, "m-1", "opp-1")));
            Assert.IsFalse(AwaitWithTimeout(_router.SendOtp("user@example.com")));
            Assert.IsFalse(AwaitWithTimeout(_router.PlaceBettingMatch(_session, "bet-1", "u-1")));
            Assert.IsFalse(AwaitWithTimeout(_router.BuyItemIAP(_session, "google", "iap-1", "tx-1", "{}")));
            Assert.IsFalse(AwaitWithTimeout(_router.ReportAbuse(_session, "spam")));

            Assert.AreEqual(6, _guard.BlockedCount);
            Assert.AreEqual(0, _guard.StubbedCount);
            Assert.IsTrue(_guard.BlockedCalls.ContainsKey("CreateMatch"));
            Assert.IsTrue(_guard.BlockedCalls.ContainsKey("ChallengeMatch"));
            Assert.IsTrue(_guard.BlockedCalls.ContainsKey("SendOtp"));
            Assert.IsTrue(_guard.BlockedCalls.ContainsKey("PlaceBettingMatch"));
            Assert.IsTrue(_guard.BlockedCalls.ContainsKey("BuyItemIAP"));
            Assert.IsTrue(_guard.BlockedCalls.ContainsKey("ReportAbuse"));
        }

        [Test]
        public void NetworkGuard_Reset_ClearsCountersAndCallLog()
        {
            _guard.RecordBlocked("TestBlocked", "offline");
            _guard.RecordStubbed("TestStubbed", "stub");
            Assert.AreEqual(1, _guard.BlockedCount);
            Assert.AreEqual(1, _guard.StubbedCount);
            Assert.AreEqual(2, _guard.CallLog.Count);

            _guard.Reset();
            Assert.AreEqual(0, _guard.BlockedCount);
            Assert.AreEqual(0, _guard.StubbedCount);
            Assert.IsEmpty(_guard.CallLog);
            Assert.IsEmpty(_guard.BlockedCalls);
            Assert.IsEmpty(_guard.StubbedCalls);
        }

        #endregion

        #region Static Repo Guard Tests

        [Test]
        public void StaticRepoGuard_ScriptsContainZeroForbiddenSdksOrServerUrls()
        {
            var scriptsDir = Path.Combine(Application.dataPath, "Scripts");
            Assert.IsTrue(Directory.Exists(scriptsDir), $"Scripts directory not found: {scriptsDir}");

            var csFiles = Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories);
            Assert.Greater(csFiles.Length, 0, "Expected at least one .cs file in Assets/Scripts.");

            var forbiddenPatterns = new[]
            {
                "using Nakama;",
                "UnityEngine.Purchasing",
                "using Firebase",
                "using Sentry",
                "Tenjin",
                "server-dev.runeseeker.com",
                "rs-hcm.runeseeker.com"
            };

            var violations = new List<string>();
            foreach (var file in csFiles)
            {
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    foreach (var pattern in forbiddenPatterns)
                    {
                        if (line.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            violations.Add($"{file}:{i + 1} matches '{pattern}' -> {line.Trim()}");
                        }
                    }
                }
            }

            Assert.IsEmpty(
                violations,
                $"Found {violations.Count} forbidden SDK/server reference(s) in Assets/Scripts:\n" +
                string.Join("\n", violations.Take(50)));
        }

        #endregion
    }
}
