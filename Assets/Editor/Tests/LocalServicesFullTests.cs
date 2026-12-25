using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Core.State;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using HaremSeeker.Contracts;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class LocalServicesFullTests
    {
        private const int AsyncTimeoutMs = 5000;

        private static readonly string[] TutorialMissionIds =
        {
            "NV1", "NV2", "NV3", "NV4", "NV5", "NV6",
            "NV7", "NV8", "NV9", "NV10", "NV11"
        };

        private static readonly string[] ExpectedAchievementCategories =
        {
            "daily",
            "weekly",
            "challenges",
            "achievements",
            "battlepass_daily",
            "battlepass_weekly",
            "battlepass_level",
            "tutorial",
            "events"
        };

        private string _tempDir;
        private OfflineStorageRepository _storage;
        private OfflineAuthProvider _auth;
        private OfflineNetworkGuard _guard;
        private OfflineRpcRouter _router;
        private ISession _session;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_LocalServicesFullTests_" + Guid.NewGuid().ToString("N"));
            _storage = new OfflineStorageRepository(_tempDir);
            _auth = new OfflineAuthProvider(_storage);
            _guard = new OfflineNetworkGuard();
            _router = new OfflineRpcRouter(_storage, _auth, _guard, () => 0.25);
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
                    // Best-effort cleanup of temp directory.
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

        private void SetOrAddResourceCount(string resourceId, string name, int count)
        {
            var state = _storage.LoadOrCreateState();
            var entry = state.Resources.FirstOrDefault(r =>
                r != null && string.Equals(r.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
            {
                var now = DateTime.UtcNow.ToString("O");
                state.Resources.Add(new RpcResource
                {
                    Id = $"res-{resourceId.ToLowerInvariant()}",
                    ResourceId = resourceId,
                    Name = name,
                    Category = "resource",
                    Count = count,
                    Star = 1,
                    Rarity = 1,
                    Properties = "{}",
                    Units = new List<string>(),
                    ItemSets = new List<string>(),
                    Resources = new Dictionary<string, RpcResourceOnTask>(),
                    PendingResources = new Dictionary<string, int>(),
                    PendingFailResources = new Dictionary<string, int>(),
                    StartTime = now,
                    UpdateTime = now
                });
            }
            else
            {
                entry.Count = count;
            }
            _storage.SaveState(state);
        }

        private int GetResourceCount(string resourceId)
        {
            return AwaitWithTimeout(_router.CountUserResource(_session, resourceId));
        }

        private void SeedBuilding(string id, string resourceId, string slot)
        {
            var state = _storage.LoadOrCreateState();
            state.Resources.RemoveAll(r => r != null && string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase));
            state.Resources.Add(OfflineStorageRepository.CreateBuildingInstance(id, resourceId, slot, DateTime.UtcNow.ToString("O")));
            if (!string.IsNullOrEmpty(slot))
            {
                state.Castle ??= new RpcCastle { Level = 1, HeroLevel = state.Hero?.Level ?? 1, Locations = new List<string>(), Slots = new List<string>() };
                var slots = state.Castle.Slots?.ToList() ?? new List<string>();
                if (!slots.Any(s => string.Equals(s, slot, StringComparison.OrdinalIgnoreCase)))
                {
                    slots.Add(slot);
                }
                state.Castle.Slots = slots;
            }
            _storage.SaveState(state);
        }

        private static string LoadJsonText(string resourceName)
        {
            var asset = Resources.Load<TextAsset>($"Jsons/{resourceName}");
            if (asset != null && !string.IsNullOrEmpty(asset.text))
            {
                return asset.text;
            }

            var path = Path.Combine(Application.dataPath, "Resources", "Jsons", $"{resourceName}.json");
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        private static Dictionary<string, int> LoadUnitElementCatalog()
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var raw = LoadJsonText("Units");
            Assert.IsFalse(string.IsNullOrEmpty(raw), "Expected Resources/Jsons/Units.json to be readable.");

            var arr = JObject.Parse(raw)["unit"] as JArray;
            Assert.IsNotNull(arr, "Units.json must contain a 'unit' array.");
            foreach (var u in arr)
            {
                var id = u["id"]?.ToString();
                if (string.IsNullOrEmpty(id) || !id.StartsWith("U-", StringComparison.OrdinalIgnoreCase)) continue;
                map[id] = u["element"]?.Value<int>() ?? 0;
            }

            Assert.IsNotEmpty(map, "Units.json must contain U-xx hero definitions.");
            return map;
        }

        private static void AssertValidRewardsJson(string rewardsJson, string context)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(rewardsJson), $"Rewards JSON must not be empty for {context}.");
            JArray arr = null;
            Assert.DoesNotThrow(() => arr = JArray.Parse(rewardsJson), $"Rewards must be valid JSON array for {context}: {rewardsJson}");
            Assert.IsNotNull(arr);
            Assert.Greater(arr.Count, 0, $"Rewards array must not be empty for {context}.");

            List<Reward> parsed = null;
            Assert.DoesNotThrow(() => parsed = JsonConvert.DeserializeObject<List<Reward>>(rewardsJson),
                $"Rewards must deserialize to List<Reward> for {context}: {rewardsJson}");
            Assert.IsNotNull(parsed);
            Assert.AreEqual(arr.Count, parsed.Count, $"Deserialized reward count mismatch for {context}.");
            foreach (var rw in parsed)
            {
                Assert.IsNotNull(rw);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rw.Id), $"Reward Id must not be empty for {context}.");
                Assert.Greater(rw.Quantity, 0, $"Reward Quantity must be > 0 for {context} ({rw.Id}).");
            }
        }

        #endregion

        #region Egg Hatching Hero Roll (UNIT-0..4)

        [Test]
        public void EggHatching_AllEggTypes_RollRealCatalogHeroCollectAndStopIdempotently()
        {
            SeedBuilding("bld-006", "BD-08", "-2,-1");
            var unitElements = LoadUnitElementCatalog();

            // Seed elemental eggs (starter save already has R-29, R-01, R-02)
            SetOrAddResourceCount("R-36", "Earth Egg", 2);
            SetOrAddResourceCount("R-37", "Water Egg", 2);
            SetOrAddResourceCount("R-35", "Fire Egg", 2);
            SetOrAddResourceCount("R-38", "Wind Egg", 2);
            SetOrAddResourceCount("R-29", "Hero Egg", 10);

            // Matches OfflineRpcRouter.Base.cs & HachingEggController.cs element mapping
            var cases = new[]
            {
                new { EggKey = "UNIT-0", EggResource = "R-29", ExpectedElement = 0, SlotPos = 101 },
                new { EggKey = "UNIT-1", EggResource = "R-36", ExpectedElement = 1, SlotPos = 102 },
                new { EggKey = "UNIT-2", EggResource = "R-37", ExpectedElement = 2, SlotPos = 103 },
                new { EggKey = "UNIT-3", EggResource = "R-35", ExpectedElement = 3, SlotPos = 104 },
                new { EggKey = "UNIT-4", EggResource = "R-38", ExpectedElement = 4, SlotPos = 105 }
            };

            foreach (var tc in cases)
            {
                var unitsBefore = AwaitWithTimeout(_router.ListResource(_session, "unit")).ToList();
                var unitIdsBefore = new HashSet<string>(unitsBefore.Select(u => u.Id), StringComparer.OrdinalIgnoreCase);

                var started = AwaitWithTimeout(_router.StartProduceToMap(_session, "bld-006", "-2,-1", tc.EggKey, 1, tc.SlotPos, false));
                Assert.IsTrue(started, $"StartProduceToMap must succeed for {tc.EggKey} at slot {tc.SlotPos}.");

                var skipped = AwaitWithTimeout(_router.SkipProduceJob(_session, "bld-006", "-2,-1", tc.EggKey, 1, tc.SlotPos, "R-02", 10));
                Assert.IsTrue(skipped, $"SkipProduceJob must succeed for {tc.EggKey} at slot {tc.SlotPos}.");

                // Verify PendingResources contains a real catalog U-xx ID (NOT UNIT-x)
                var altarBeforeCollect = AwaitWithTimeout(_router.ListResourceOnMap(_session, new[] { "bld-006" })).FirstOrDefault();
                Assert.IsNotNull(altarBeforeCollect, "bld-006 must be on map.");
                var slotSuffix = $".{tc.SlotPos}";
                var pendingKey = altarBeforeCollect.PendingResources.Keys.FirstOrDefault(k => k.EndsWith(slotSuffix, StringComparison.Ordinal));
                Assert.IsFalse(string.IsNullOrEmpty(pendingKey), $"Expected pending entry for {tc.EggKey} at slot {tc.SlotPos}.");
                StringAssert.DoesNotStartWith("UNIT-", pendingKey, $"PendingResources must store rolled Hero ID, not raw egg key ({pendingKey}).");

                var rolledHeroId = pendingKey.Split('.')[0];
                StringAssert.StartsWith("U-", rolledHeroId, $"Rolled hero ID must start with 'U-' for {tc.EggKey}, got '{rolledHeroId}'.");
                Assert.IsTrue(unitElements.ContainsKey(rolledHeroId),
                    $"Rolled hero ID '{rolledHeroId}' for {tc.EggKey} must exist in Units.json catalog.");
                if (tc.ExpectedElement > 0)
                {
                    Assert.AreEqual(tc.ExpectedElement, unitElements[rolledHeroId],
                        $"Rolled hero '{rolledHeroId}' element mismatch for {tc.EggKey}.");
                }

                // Collect hatched hero and verify real unit creation + cleanup
                var collected = AwaitWithTimeout(_router.CollectResources(_session, "bld-006", tc.SlotPos));
                Assert.IsTrue(collected, $"CollectResources must succeed for {tc.EggKey} at slot {tc.SlotPos}.");

                var unitsAfter = AwaitWithTimeout(_router.ListResource(_session, "unit")).ToList();
                Assert.AreEqual(unitsBefore.Count + 1, unitsAfter.Count, $"Expected +1 unit after collecting {tc.EggKey}.");
                var newUnit = unitsAfter.FirstOrDefault(u => !unitIdsBefore.Contains(u.Id));
                Assert.IsNotNull(newUnit, $"Expected new unit instance after collecting {tc.EggKey}.");
                Assert.AreEqual("unit", newUnit.Category);
                Assert.AreEqual(rolledHeroId, newUnit.ResourceId);
                Assert.AreEqual(1, newUnit.Count);
                Assert.AreEqual(1, newUnit.Star);

                var altarAfterCollect = AwaitWithTimeout(_router.ListResourceOnMap(_session, new[] { "bld-006" })).FirstOrDefault();
                Assert.IsNotNull(altarAfterCollect);
                Assert.IsFalse(altarAfterCollect.PendingResources.Keys.Any(k => k.EndsWith(slotSuffix, StringComparison.Ordinal)),
                    $"PendingResources entry for slot {tc.SlotPos} must be cleared after CollectResources.");
                Assert.IsFalse(altarAfterCollect.Resources.Any(kv =>
                        kv.Value != null && (kv.Value.Position == tc.SlotPos || kv.Key.EndsWith(slotSuffix, StringComparison.Ordinal))),
                    $"Finished task entry for slot {tc.SlotPos} must be cleared after CollectResources.");

                // Subsequent StopProduceToMap on already-collected slot must safely return true (idempotent)
                var stopAfterCollect = AwaitWithTimeout(_router.StopProduceToMap(_session, "bld-006", "-2,-1", tc.EggKey, 1, tc.SlotPos));
                Assert.IsTrue(stopAfterCollect, $"StopProduceToMap must be idempotent and return true after CollectResources ({tc.EggKey}).");
            }
        }

        [Test]
        public void EggHatching_InstantAndTimerElapsedMaterialization_RollRealHeroId()
        {
            SeedBuilding("bld-006", "BD-08", "-2,-1");
            var unitElements = LoadUnitElementCatalog();

            // Instant path
            var instantStarted = AwaitWithTimeout(_router.StartProduceToMap(_session, "bld-006", "-2,-1", "UNIT-0", 1, 101, true));
            Assert.IsTrue(instantStarted);
            var altarInstant = AwaitWithTimeout(_router.ListResourceOnMap(_session, new[] { "bld-006" })).First();
            var instantPending = altarInstant.PendingResources.Keys.FirstOrDefault(k => k.EndsWith(".101", StringComparison.Ordinal));
            Assert.IsNotNull(instantPending);
            var instantHeroId = instantPending.Split('.')[0];
            Assert.IsTrue(unitElements.ContainsKey(instantHeroId), $"Instant hatch rolled invalid ID '{instantHeroId}'.");
            StringAssert.DoesNotStartWith("UNIT-", instantHeroId);

            // Elapsed timer path
            var timedStarted = AwaitWithTimeout(_router.StartProduceToMap(_session, "bld-006", "-2,-1", "UNIT-0", 1, 102, false));
            Assert.IsTrue(timedStarted);
            var state = _storage.LoadOrCreateState();
            var bld = state.Resources.First(r => r.Id == "bld-006");
            bld.Resources["UNIT-0.102"].EndTime = DateTime.UtcNow.AddMinutes(-5).ToString("O");
            _storage.SaveState(state);

            var altarElapsed = AwaitWithTimeout(_router.ListResourceOnMap(_session, new[] { "bld-006" })).First();
            var elapsedPending = altarElapsed.PendingResources.Keys.FirstOrDefault(k => k.EndsWith(".102", StringComparison.Ordinal));
            Assert.IsNotNull(elapsedPending, "Elapsed egg task must materialize a pending hero on ListResourceOnMap.");
            var elapsedHeroId = elapsedPending.Split('.')[0];
            Assert.IsTrue(unitElements.ContainsKey(elapsedHeroId), $"Elapsed hatch rolled invalid ID '{elapsedHeroId}'.");
            StringAssert.DoesNotStartWith("UNIT-", elapsedHeroId);
        }

        #endregion

        #region Quests, Achievements & Tutorial (NV1..NV11)

        [Test]
        public void Achievements_ContainTutorialNV1ToNV11_ValidDatesRewardsAndClaimIdempotency()
        {
            var all = AwaitWithTimeout(_router.ListAchievement(_session));
            Assert.IsNotNull(all);
            Assert.IsNotEmpty(all);

            foreach (var cat in ExpectedAchievementCategories)
            {
                Assert.IsTrue(all.ContainsKey(cat), $"Missing achievement category '{cat}'.");
                Assert.IsNotNull(all[cat]?.Achievements, $"Category '{cat}' Achievements list must not be null.");
                Assert.IsNotEmpty(all[cat].Achievements, $"Category '{cat}' must contain at least one achievement.");
            }

            var tutorialList = all["tutorial"].Achievements.ToList();
            var tutorialIds = tutorialList.Select(a => a.Id).ToList();
            foreach (var expectedId in TutorialMissionIds)
            {
                CollectionAssert.Contains(tutorialIds, expectedId, $"Tutorial category missing mission '{expectedId}'.");
            }

            foreach (var ach in tutorialList)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(ach.ClaimTime), $"ClaimTime empty for {ach.Id}.");
                Assert.DoesNotThrow(() => DateTime.Parse(ach.ClaimTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    $"ClaimTime must be parseable by DateTime.Parse for {ach.Id}: '{ach.ClaimTime}'.");
                AssertValidRewardsJson(ach.Rewards, $"tutorial/{ach.Id}");
            }

            // Fresh save must NOT auto-complete tutorial missions; all NV1..NV11 start incomplete (0)
            foreach (var ach in tutorialList)
            {
                Assert.AreEqual(0, ach.Values.First().Value, $"Fresh save must not auto-complete tutorial mission '{ach.Id}'.");
            }

            var slotsBefore = AwaitWithTimeout(_router.GetCastle(_session)).Slots.Count();
            var buildingsBefore = AwaitWithTimeout(_router.ListResource(_session, "building")).ToList();
            Assert.AreEqual(0, slotsBefore, "Fresh save must start with 0 unlocked buildable slots.");

            var uncompletedClaim = AwaitWithTimeout(_router.ClaimAchievement(_session, "NV1")).ToList();
            Assert.IsEmpty(uncompletedClaim, "Uncompleted tutorial mission NV1 must not grant rewards.");

            // Completing NV1 marks it eligible; claim grants MSLT-01 (1 unlocked slot) + unplaced BD-15 once
            Assert.IsTrue(AwaitWithTimeout(_router.MarkTutorialMissionCompleted(_session, "NV1")));

            var firstClaim = AwaitWithTimeout(_router.ClaimAchievement(_session, "NV1")).ToList();
            Assert.IsNotEmpty(firstClaim, "Claiming completed tutorial mission NV1 must grant rewards.");
            Assert.IsTrue(firstClaim.Any(r => string.Equals(r.ResourceId, "MSLT-01", StringComparison.OrdinalIgnoreCase)));
            Assert.IsTrue(firstClaim.Any(r => string.Equals(r.ResourceId, "BD-15", StringComparison.OrdinalIgnoreCase)));

            var castleAfterNv1 = AwaitWithTimeout(_router.GetCastle(_session));
            Assert.AreEqual(1, castleAfterNv1.Slots.Count(), "NV1 must unlock 1 buildable slot (MSLT-01).");

            var buildingsAfterNv1 = AwaitWithTimeout(_router.ListResource(_session, "building")).ToList();
            Assert.AreEqual(buildingsBefore.Count + 1, buildingsAfterNv1.Count, "NV1 must grant 1 BD-15 building instance.");
            var bd15 = buildingsAfterNv1.FirstOrDefault(b => string.Equals(b.ResourceId, "BD-15", StringComparison.OrdinalIgnoreCase));
            Assert.IsNotNull(bd15, "Expected granted BD-15 (Fallen Sacramento) building.");
            Assert.AreEqual("building", bd15.Category);
            Assert.IsTrue(string.IsNullOrEmpty(bd15.Slot), "Granted BD-15 must start unplaced.");
            Assert.IsNotNull(bd15.ItemSets);
            CollectionAssert.Contains(bd15.ItemSets, "feature");
            StringAssert.Contains("\"product_recipes\"", bd15.Properties);

            var refreshedNv1 = AwaitWithTimeout(_router.ListAchievement(_session, "NV1", "tutorial"))["tutorial"].Achievements.First();
            Assert.AreNotEqual(DateTime.MinValue.Date, DateTime.Parse(refreshedNv1.ClaimTime).Date,
                "Claimed NV1 ClaimTime must no longer be DateTime.MinValue.");

            var dupClaim = AwaitWithTimeout(_router.ClaimAchievement(_session, "NV1")).ToList();
            Assert.IsEmpty(dupClaim, "Duplicate claim of NV1 must return empty list.");
            Assert.AreEqual(1, AwaitWithTimeout(_router.GetCastle(_session)).Slots.Count(), "Duplicate claim must not unlock another slot.");
            Assert.AreEqual(buildingsAfterNv1.Count, AwaitWithTimeout(_router.ListResource(_session, "building")).Count(),
                "Duplicate claim must not grant another BD-15.");

            // Ineligible tutorial mission (NV9) must be rejected cleanly
            var ineligibleClaim = AwaitWithTimeout(_router.ClaimAchievement(_session, "NV9")).ToList();
            Assert.IsEmpty(ineligibleClaim, "Ineligible mission NV9 must not grant rewards.");
        }

        [Test]
        public void Onboarding_FreshSave_ProgressesNV1ThroughNV9_AndSkipsOnlineMissions()
        {
            var initialCastle = AwaitWithTimeout(_router.GetCastle(_session));
            var initialBuildings = AwaitWithTimeout(_router.ListResource(_session, "building")).ToList();
            var initialOnMap = AwaitWithTimeout(_router.ListResourceOnMap(_session)).ToList();

            Assert.AreEqual(0, initialCastle.Slots.Count(), "Fresh save must unlock 0 buildable slots.");
            Assert.AreEqual(1, initialBuildings.Count, "Fresh save must seed only Civic Centre.");
            Assert.AreEqual(1, initialOnMap.Count, "Fresh save must place only Civic Centre on map.");
            Assert.AreEqual("bld-000", initialOnMap[0].Id);
            Assert.AreEqual("BD-14", initialOnMap[0].ResourceId);

            var grantedIds = new List<string>();
            for (int i = 1; i <= 9; i++)
            {
                var missionId = $"NV{i}";
                Assert.IsTrue(AwaitWithTimeout(_router.MarkTutorialMissionCompleted(_session, missionId)), $"MarkTutorialMissionCompleted({missionId}) failed.");
                var claimed = AwaitWithTimeout(_router.ClaimAchievement(_session, missionId)).ToList();
                Assert.IsNotEmpty(claimed, $"ClaimAchievement({missionId}) must grant rewards.");
                grantedIds.AddRange(claimed.Select(c => c.ResourceId));
            }

            var finalCastle = AwaitWithTimeout(_router.GetCastle(_session));
            Assert.AreEqual(OfflineStorageRepository.CanonicalLevel1Slots.Length, finalCastle.Slots.Count(),
                "All canonical level-1 slots must be unlocked after NV9.");
            foreach (var slot in OfflineStorageRepository.CanonicalLevel1Slots)
            {
                CollectionAssert.Contains(finalCastle.Slots, slot);
            }

            var finalBuildings = AwaitWithTimeout(_router.ListResource(_session, "building")).ToList();
            foreach (var requiredBld in new[] { "BD-14", "BD-15", "BD-08", "BD-02", "BD-11", "BD-06" })
            {
                Assert.IsTrue(finalBuildings.Any(b => string.Equals(b.ResourceId, requiredBld, StringComparison.OrdinalIgnoreCase)),
                    $"Expected building '{requiredBld}' after NV1..NV9.");
            }
            var bd11 = finalBuildings.First(b => string.Equals(b.ResourceId, "BD-11", StringComparison.OrdinalIgnoreCase));
            Assert.AreEqual("2,-1", bd11.Slot, "GFTE-06 must place BD-11 (Artwork Construction) on slot '2,-1'.");

            var features = AwaitWithTimeout(_router.ListResource(_session, "feature")).Select(f => f.ResourceId).ToList();
            foreach (var requiredFeature in new[] { "GFTE-06", "GFTE-07", "GFTE-03", "GFTE-05", "GFTE-04" })
            {
                CollectionAssert.Contains(features, requiredFeature, $"Expected feature '{requiredFeature}' after NV1..NV9.");
            }
            CollectionAssert.DoesNotContain(features, "GFTE-02", "Online Arena feature GFTE-02 must not be granted offline.");
            CollectionAssert.DoesNotContain(features, "GFTE-08", "Online Prediction feature GFTE-08 must not be granted offline.");
            CollectionAssert.DoesNotContain(grantedIds, "GFTE-02");
            CollectionAssert.DoesNotContain(grantedIds, "GFTE-08");

            Assert.IsTrue(dnntung.Tutorial.TutorialController.IsMissionSkippedOffline("NV10"));
            Assert.IsTrue(dnntung.Tutorial.TutorialController.IsMissionSkippedOffline("NV11"));
            Assert.IsFalse(dnntung.Tutorial.TutorialController.IsMissionSkippedOffline("NV9"));
        }

        [Test]
        public void Achievements_DailyLoginQuest_ClaimsOnceAndRejectsDuplicate()
        {
            const string dailyLoginId = "81fca4df-5994-43a4-b82f-edd0ac64db76";
            var daily = AwaitWithTimeout(_router.ListAchievement(_session, dailyLoginId, "daily"));
            Assert.IsTrue(daily.ContainsKey("daily"));
            var quest = daily["daily"].Achievements.FirstOrDefault(a => a.Id == dailyLoginId);
            Assert.IsNotNull(quest, "Expected daily login quest entry.");
            AssertValidRewardsJson(quest.Rewards, "daily/login");

            var goldBefore = GetResourceCount("R-01");
            var first = AwaitWithTimeout(_router.ClaimAchievement(_session, dailyLoginId)).ToList();
            Assert.IsNotEmpty(first, "Daily login quest should be claimable immediately.");
            var goldAfterFirst = GetResourceCount("R-01");
            Assert.GreaterOrEqual(goldAfterFirst, goldBefore);

            var second = AwaitWithTimeout(_router.ClaimAchievement(_session, dailyLoginId)).ToList();
            Assert.IsEmpty(second, "Duplicate daily quest claim must be rejected.");
            Assert.AreEqual(goldAfterFirst, GetResourceCount("R-01"));
        }

        #endregion

        #region Hero Level Rewards (1..30)

        [Test]
        public void HeroLevelAchievements_Returns30Milestones_LevelGatedAndIdempotent()
        {
            var dict = AwaitWithTimeout(_router.ListHeroLevelAchievement(_session));
            Assert.IsNotNull(dict);
            Assert.IsTrue(dict.ContainsKey("hero_level"), "Result must contain 'hero_level' key.");

            var milestones = dict["hero_level"].Achievements.ToList();
            Assert.AreEqual(30, milestones.Count, "Expected exactly 30 hero level milestones (1..30).");
            for (int lv = 1; lv <= 30; lv++)
            {
                var expectedId = lv.ToString(CultureInfo.InvariantCulture);
                var m = milestones.FirstOrDefault(a => a.Id == expectedId);
                Assert.IsNotNull(m, $"Missing hero level milestone '{expectedId}'.");
                Assert.DoesNotThrow(() => DateTime.Parse(m.ClaimTime));
                AssertValidRewardsJson(m.Rewards, $"hero_level/{expectedId}");
            }

            // Starter Hero level is 1: level 2 is gated
            var goldBefore = GetResourceCount("R-01");
            var crystalBefore = GetResourceCount("R-02");
            var ironBefore = GetResourceCount("R-11");

            Assert.IsEmpty(AwaitWithTimeout(_router.ClaimHeroLevelAchievement(_session, "2")).ToList(),
                "Hero level 2 milestone must be rejected while player is level 1.");
            Assert.IsEmpty(AwaitWithTimeout(_router.ClaimHeroLevelAchievement(_session, "LV2")).ToList(),
                "Hero level LV2 milestone must be rejected while player is level 1.");
            Assert.AreEqual(goldBefore, GetResourceCount("R-01"));

            // Level 1 is eligible once
            var lv1Rewards = AwaitWithTimeout(_router.ClaimHeroLevelAchievement(_session, "1")).ToList();
            Assert.IsNotEmpty(lv1Rewards);
            Assert.AreEqual(goldBefore + 500, GetResourceCount("R-01"));
            Assert.AreEqual(crystalBefore + 15, GetResourceCount("R-02"));
            Assert.AreEqual(ironBefore + 2, GetResourceCount("R-11"));

            Assert.IsEmpty(AwaitWithTimeout(_router.ClaimHeroLevelAchievement(_session, "1")).ToList(),
                "Duplicate claim for level 1 must be rejected.");
            Assert.IsEmpty(AwaitWithTimeout(_router.ClaimHeroLevelAchievement(_session, "LV1")).ToList(),
                "Duplicate claim for LV1 must be rejected.");
            Assert.AreEqual(goldBefore + 500, GetResourceCount("R-01"));

            // Advance Hero level to 2 via UpdateXp -> LV2 becomes claimable once
            Assert.IsTrue(AwaitWithTimeout(_router.UpdateXp(_session, "test", new Dictionary<string, object> { ["xp"] = 150 })));
            var lv2Rewards = AwaitWithTimeout(_router.ClaimHeroLevelAchievement(_session, "LV2")).ToList();
            Assert.IsNotEmpty(lv2Rewards, "LV2 milestone must become claimable after reaching level 2.");
            Assert.IsEmpty(AwaitWithTimeout(_router.ClaimHeroLevelAchievement(_session, "2")).ToList(),
                "Duplicate claim for level 2 must be rejected.");
        }

        #endregion

        #region Daily Login Rewards

        [Test]
        public void DailyRewards_LoadsDailyRewardJson_ClaimsOncePerDayAndPersists()
        {
            var rawJson = LoadJsonText("DailyReward");
            Assert.IsFalse(string.IsNullOrEmpty(rawJson), "Expected Resources/Jsons/DailyReward.json to exist.");
            var defs = JObject.Parse(rawJson)["dailyRewards"] as JArray;
            Assert.IsNotNull(defs, "DailyReward.json must contain 'dailyRewards' array.");
            Assert.Greater(defs.Count, 0, "DailyReward.json must contain non-empty daily reward entries.");

            var firstDayRewards = defs[0]["rewards"] as JArray;
            Assert.IsNotNull(firstDayRewards);
            Assert.Greater(firstDayRewards.Count, 0);
            var expectedResId = firstDayRewards[0]["id"]?.ToString();
            var expectedQty = firstDayRewards[0]["quantity"]?.Value<int>() ?? 0;
            Assert.IsFalse(string.IsNullOrEmpty(expectedResId));
            Assert.Greater(expectedQty, 0);

            var beforeList = AwaitWithTimeout(_router.ListDailyReward(_session)).ToList();
            Assert.IsNotNull(beforeList);
            var resBefore = GetResourceCount(expectedResId);

            // First claim grants Day 1 reward from DailyReward.json and records claim in ListDailyReward
            var claimedFirst = AwaitWithTimeout(_router.ClaimDailyReward(_session));
            Assert.IsTrue(claimedFirst, "First ClaimDailyReward of the day must succeed.");
            Assert.AreEqual(resBefore + expectedQty, GetResourceCount(expectedResId),
                $"Expected +{expectedQty} {expectedResId} from DailyReward.json Day 1.");

            var afterList = AwaitWithTimeout(_router.ListDailyReward(_session)).ToList();
            Assert.IsNotEmpty(afterList, "ListDailyReward must return claimed entry after ClaimDailyReward.");
            Assert.AreEqual(beforeList.Count + 1, afterList.Count);
            var todayKey = DateTime.UtcNow.ToString("yyyyMMdd");
            Assert.AreEqual(todayKey, afterList.Last().Day);
            Assert.DoesNotThrow(() => DateTime.Parse(afterList.Last().CreateTime));

            // Second claim on same day must be rejected without duplicate rewards
            var claimedSecond = AwaitWithTimeout(_router.ClaimDailyReward(_session));
            Assert.IsFalse(claimedSecond, "Second ClaimDailyReward on the same day must return false.");
            Assert.AreEqual(resBefore + expectedQty, GetResourceCount(expectedResId),
                "Duplicate ClaimDailyReward must not grant rewards twice.");
            Assert.AreEqual(afterList.Count, AwaitWithTimeout(_router.ListDailyReward(_session)).Count());

            // Persists across fresh repository instance
            var restartedRouter = new OfflineRpcRouter(new OfflineStorageRepository(_tempDir), guard: new OfflineNetworkGuard());
            var persistedList = AwaitWithTimeout(restartedRouter.ListDailyReward(_session)).ToList();
            Assert.AreEqual(afterList.Count, persistedList.Count);
            Assert.AreEqual(todayKey, persistedList.Last().Day);
        }

        #endregion

        #region Offline Battle Pass

        [Test]
        public void BattlePass_UnlockPremiumBuyLevelsAndClampInsufficientCrystal()
        {
            var passes = AwaitWithTimeout(_router.GetBattlePasses(_session)).ToList();
            Assert.IsNotEmpty(passes, "Expected seeded offline Battle Pass season.");
            var bp = passes.First();
            Assert.AreEqual("bp-season-1", bp.Id);
            Assert.AreEqual(1, bp.Level);
            Assert.IsFalse(bp.IsPremiumPlus);

            var crystalStart = GetResourceCount("R-02");
            Assert.GreaterOrEqual(crystalStart, 1000);

            // Unlock standard premium (costs 500 R-02)
            Assert.IsTrue(AwaitWithTimeout(_router.UnlockBattlePassPremium(_session, bp.Id, false)));
            Assert.AreEqual(crystalStart - 500, GetResourceCount("R-02"));
            var bpAfterPrem = AwaitWithTimeout(_router.GetBattlePasses(_session)).First();
            Assert.AreNotEqual(DateTime.MinValue.Date, DateTime.Parse(bpAfterPrem.PremiumTime).Date);

            // Duplicate premium unlock must fail without spending more R-02
            Assert.IsFalse(AwaitWithTimeout(_router.UnlockBattlePassPremium(_session, bp.Id, false)));
            Assert.AreEqual(crystalStart - 500, GetResourceCount("R-02"));

            // Buy 2 levels (costs 2 * 100 = 200 R-02)
            Assert.IsTrue(AwaitWithTimeout(_router.BuyBattlePassLevel(_session, bp.Id, 2)));
            Assert.AreEqual(crystalStart - 700, GetResourceCount("R-02"));
            Assert.AreEqual(3, AwaitWithTimeout(_router.GetBattlePasses(_session)).First().Level);

            // Invalid counts rejected cleanly
            Assert.IsFalse(AwaitWithTimeout(_router.BuyBattlePassLevel(_session, bp.Id, 0)));
            Assert.IsFalse(AwaitWithTimeout(_router.BuyBattlePassLevel(_session, bp.Id, -3)));

            // Clamp/reject when insufficient R-02 (never negative)
            SetOrAddResourceCount("R-02", "Crystal", 50);
            Assert.IsFalse(AwaitWithTimeout(_router.BuyBattlePassLevel(_session, bp.Id, 1)));
            Assert.AreEqual(50, GetResourceCount("R-02"), "R-02 must never go negative on failed BuyBattlePassLevel.");
            Assert.AreEqual(3, AwaitWithTimeout(_router.GetBattlePasses(_session)).First().Level);

            Assert.IsFalse(AwaitWithTimeout(_router.UnlockBattlePassPremium(_session, bp.Id, true)));
            Assert.AreEqual(50, GetResourceCount("R-02"), "R-02 must never go negative on failed UnlockBattlePassPremium.");
            Assert.IsFalse(AwaitWithTimeout(_router.GetBattlePasses(_session)).First().IsPremiumPlus);

            // Level cap clamping: at level 29 buying 5 levels only advances to 30 and charges 100 R-02
            SetOrAddResourceCount("R-02", "Crystal", 1000);
            var st = _storage.LoadOrCreateState();
            st.BattlePasses[0].Level = 29;
            _storage.SaveState(st);

            Assert.IsTrue(AwaitWithTimeout(_router.BuyBattlePassLevel(_session, bp.Id, 5)));
            Assert.AreEqual(30, AwaitWithTimeout(_router.GetBattlePasses(_session)).First().Level);
            Assert.AreEqual(900, GetResourceCount("R-02"), "Buying past max_level=30 must only charge for remaining 1 level.");
            Assert.IsFalse(AwaitWithTimeout(_router.BuyBattlePassLevel(_session, bp.Id, 1)));
        }

        #endregion

        #region Profile Customization

        [Test]
        public void ProfileCustomization_UpdateAccountInfo_PersistsAcrossFreshRepository()
        {
            const string newDisplayName = "AstraSeeker";
            const string newAvatarUrl = "7";
            const string newFrameUrl = "3";

            var ok = AwaitWithTimeout(_router.UpdateAccountInfo(_session, newDisplayName, newAvatarUrl, newFrameUrl));
            Assert.IsTrue(ok);

            var liveInfo = AwaitWithTimeout(_router.GetAccountInfo(_session));
            Assert.AreEqual(newDisplayName, liveInfo.DisplayName);
            Assert.AreEqual(newAvatarUrl, liveInfo.AvatarUrl);
            Assert.AreEqual(newFrameUrl, liveInfo.AvatarFrameUrl);

            // Simulate full restart with fresh repository, auth, and router over same tempDir
            var freshStorage = new OfflineStorageRepository(_tempDir);
            var freshAuth = new OfflineAuthProvider(freshStorage);
            var freshRouter = new OfflineRpcRouter(freshStorage, freshAuth, new OfflineNetworkGuard());
            var freshSession = freshAuth.GetSession();

            var reloadedInfo = AwaitWithTimeout(freshRouter.GetAccountInfo(freshSession));
            Assert.AreEqual(newDisplayName, reloadedInfo.DisplayName);
            Assert.AreEqual(newAvatarUrl, reloadedInfo.AvatarUrl);
            Assert.AreEqual(newFrameUrl, reloadedInfo.AvatarFrameUrl);

            var reloadedState = freshStorage.LoadOrCreateState();
            Assert.AreEqual(newDisplayName, reloadedState.Profile.DisplayName);
            Assert.AreEqual(newAvatarUrl, reloadedState.Profile.AvatarUrl);
            Assert.AreEqual(newFrameUrl, reloadedState.Profile.AvatarFrameUrl);
        }

        #endregion

        #region Safety & Cache Coherence

        [Test]
        public void MyExtensions_ToFormattedItemDescription_NullOrEmptyReturnsEmptyWithoutThrowing()
        {
            string formattedNull = null;
            Assert.DoesNotThrow(() => formattedNull = MyExtensions.ToFormattedItemDescription(null, null));
            Assert.AreEqual(string.Empty, formattedNull);

            string formattedEmpty = null;
            Assert.DoesNotThrow(() => formattedEmpty = MyExtensions.ToFormattedItemDescription(string.Empty, new Dictionary<string, string>()));
            Assert.AreEqual(string.Empty, formattedEmpty);

            (string Text, Dictionary<string, object> Data) tupleResult = default;
            Assert.DoesNotThrow(() => tupleResult = MyExtensions.ToFormattedItemDescription(null, false, null, "en"));
            Assert.AreEqual(string.Empty, tupleResult.Text);
            Assert.IsNotNull(tupleResult.Data);
        }

        [Test]
        public void OfflineStorageRepository_CacheCoherence_AfterSaveStateCloneMutationAndExternalWrite()
        {
            // Warm cache
            var initial = _storage.LoadOrCreateState();
            Assert.AreEqual(1, initial.Hero.Level);

            // 1. After SaveState, subsequent LoadOrCreateState immediately returns updated data
            initial.Hero.Level = 7;
            initial.Profile.DisplayName = "SavedCacheName";
            _storage.SaveState(initial);

            // Mutate caller reference after SaveState -> must NOT leak into cached copy
            initial.Hero.Level = 999;
            var afterSave = _storage.LoadOrCreateState();
            Assert.AreEqual(7, afterSave.Hero.Level, "Cache must reflect SaveState and stay isolated from caller mutations.");
            Assert.AreEqual("SavedCacheName", afterSave.Profile.DisplayName);

            // Mutate returned clone -> next LoadOrCreateState must still return cached value
            afterSave.Hero.Level = 888;
            Assert.AreEqual(7, _storage.LoadOrCreateState().Hero.Level, "Cached state must be clone-isolated on reads.");

            // 2. External file write directly to offline_state.json invalidates cache cleanly
            var statePath = _storage.GetFullPath("offline_state.json");
            var prevWriteUtc = File.GetLastWriteTimeUtc(statePath);
            var jsonObj = JObject.Parse(File.ReadAllText(statePath));
            jsonObj["Hero"]["Level"] = 15;
            jsonObj["Profile"]["DisplayName"] = "ExternalDiskOverride_v2";
            File.WriteAllText(statePath, jsonObj.ToString(Formatting.Indented));
            File.SetLastWriteTimeUtc(statePath, prevWriteUtc.AddSeconds(2));

            var afterExternalFileWrite = _storage.LoadOrCreateState();
            Assert.AreEqual(15, afterExternalFileWrite.Hero.Level, "Cache must invalidate after external file overwrite.");
            Assert.AreEqual("ExternalDiskOverride_v2", afterExternalFileWrite.Profile.DisplayName);

            // 3. WriteStorage targeting offline/state invalidates cache cleanly
            jsonObj["Hero"]["Level"] = 22;
            jsonObj["Profile"]["DisplayName"] = "ViaWriteStorage_v3";
            _storage.WriteStorage("offline", "state", jsonObj.ToString(Formatting.Indented));

            var afterWriteStorage = _storage.LoadOrCreateState();
            Assert.AreEqual(22, afterWriteStorage.Hero.Level, "Cache must invalidate after WriteStorage('offline', 'state').");
            Assert.AreEqual("ViaWriteStorage_v3", afterWriteStorage.Profile.DisplayName);
        }

        [Test]
        public void DevCheat_DevGrantResources_PersistsResourcesBlueprintsXpTicketsAndFiresDomainEvents()
        {
            GameStateManager.Instance.ResetForTest();
            var domains = new List<string>();
            Action<string, string> handler = (domain, _) => domains.Add(domain);
            GameStateManager.Instance.OnDomainChanged += handler;
            try
            {
                var before = _router.DevGetResourceSnapshot(out int lvBefore, out _, out _, out int waveBefore, out int fuelBefore);
                int goldBefore = before["R-01"];
                int bpBefore = before["BP|E-01"];

                var grants = new Dictionary<string, int>
                {
                    ["R-01"] = 50000,
                    ["BP|E-01"] = 7,
                    ["R-99"] = 999999999
                };
                Assert.IsTrue(_router.DevGrantResources(_session, grants, addHeroXp: 350, addWaveTickets: 5, addLightFuel: 4).Result);
                // Overflow clamp check
                Assert.IsTrue(_router.DevGrantResources(_session, new Dictionary<string, int> { ["R-99"] = 500000 }).Result);

                Assert.IsTrue(domains.Contains("base"), "Expected base domain notification.");
                Assert.IsTrue(domains.Contains("wavedefense"), "Expected wavedefense domain notification.");

                var restartedRouter = new OfflineRpcRouter(new OfflineStorageRepository(_tempDir), guard: new OfflineNetworkGuard());
                var after = restartedRouter.DevGetResourceSnapshot(out int lvAfter, out int xpAfter, out _, out int waveAfter, out int fuelAfter);

                Assert.AreEqual(goldBefore + 50000, after["R-01"]);
                Assert.AreEqual(bpBefore + 7, after["BP|E-01"]);
                Assert.AreEqual(999999999, after["R-99"], "Dev cheat must clamp resource count to prevent int overflow.");
                Assert.Greater(lvAfter, lvBefore, "Adding 350 Hero XP from Lv 1 must level up.");
                Assert.AreEqual(waveBefore + 5, waveAfter);
                Assert.AreEqual(waveAfter, after["R-33"], "R-33 resource must stay synced with WaveDefenseTickets.");
                Assert.AreEqual(fuelBefore + 4, fuelAfter);
                Assert.GreaterOrEqual(xpAfter, 0);
            }
            finally
            {
                GameStateManager.Instance.OnDomainChanged -= handler;
                GameStateManager.Instance.ResetForTest();
            }
        }

        [Test]
        public void DevCheat_DevGrantFullPack_GrantsAllCoreResourcesEggsBlueprintsAndTickets()
        {
            var before = _router.DevGetResourceSnapshot(out int lvBefore, out _, out _, out int waveBefore, out int fuelBefore);

            Assert.IsTrue(_router.DevGrantFullPack(_session).Result);

            var after = _router.DevGetResourceSnapshot(out int lvAfter, out _, out _, out int waveAfter, out int fuelAfter);

            string[] expectedIds =
            {
                "R-01", "R-02", "R-03", "R-04", "R-05", "R-06", "R-11", "R-30",
                "R-16", "R-17", "R-18", "R-19",
                "R-20", "R-21", "R-22", "R-23",
                "BP|E-01", "BP|E-02", "BP|E-03", "BP|E-04",
                "R-29", "R-35", "R-36", "R-37", "R-38",
                "R-31", "R-41"
            };
            foreach (var id in expectedIds)
            {
                int b = before.TryGetValue(id, out var bv) ? bv : 0;
                int a = after.TryGetValue(id, out var av) ? av : 0;
                Assert.Greater(a, b, $"Expected Full Pack to increase '{id}'.");
            }

            Assert.Greater(lvAfter, lvBefore);
            Assert.AreEqual(waveBefore + 10, waveAfter);
            Assert.AreEqual(fuelBefore + 10, fuelAfter);
        }

        [Test]
        public void OfflineStorageRepository_AsyncSaveState_CoalescesFlushesAndSkipsUnchangedRoguelikeMirror()
        {
            var asyncDir = Path.Combine(Path.GetTempPath(), "HaremSeekerAsyncSave_" + Guid.NewGuid().ToString("N"));
            try
            {
                var asyncRepo = new OfflineStorageRepository(asyncDir) { EnableAsyncFlush = true };

                var initial = asyncRepo.LoadOrCreateState();
                initial.CurrentRoguelikeId = "rl-async-1";
                initial.RoguelikeMaps["rl-async-1"] = new RpcRoguelike
                {
                    Id = "rl-async-1",
                    MapData = "{\"nodes\":[1,2,3]}",
                    MetaData = "{\"step\":0}"
                };
                initial.RoguelikeRuns["rl-async-1"] = new OfflineRoguelikeRunState
                {
                    RunId = "rl-async-1",
                    Status = "active",
                    CurrentNodeId = "n0",
                    UpdatedAt = "2026-12-23T00:00:00Z"
                };
                asyncRepo.SaveState(initial);
                asyncRepo.FlushPendingWrites();

                var rlPath = asyncRepo.GetFullPath("roguelike_state.json");
                Assert.IsTrue(File.Exists(rlPath), "Expected roguelike_state.json to be written after initial Roguelike save.");
                var oldTimestamp = DateTime.UtcNow.AddSeconds(-10);
                File.SetLastWriteTimeUtc(rlPath, oldTimestamp);
                var expectedRlTicks = File.GetLastWriteTimeUtc(rlPath).Ticks;

                for (int lv = 2; lv <= 6; lv++)
                {
                    var s = asyncRepo.LoadOrCreateState();
                    s.Hero.Level = lv;
                    s.Profile.DisplayName = $"Async_{lv}";
                    asyncRepo.SaveState(s);
                }

                var immediate = asyncRepo.LoadOrCreateState();
                Assert.AreEqual(6, immediate.Hero.Level, "RAM cache must reflect latest async SaveState immediately.");
                Assert.AreEqual("Async_6", immediate.Profile.DisplayName);

                asyncRepo.FlushPendingWrites();

                var restartedRepo = new OfflineStorageRepository(asyncDir);
                var reloaded = restartedRepo.LoadOrCreateState();
                Assert.AreEqual(6, reloaded.Hero.Level, "Disk state must persist latest coalesced async SaveState.");
                Assert.AreEqual("Async_6", reloaded.Profile.DisplayName);
                Assert.AreEqual(expectedRlTicks, File.GetLastWriteTimeUtc(rlPath).Ticks,
                    "roguelike_state.json must not be rewritten when Roguelike slice is unchanged.");
            }
            finally
            {
                if (Directory.Exists(asyncDir))
                {
                    try { Directory.Delete(asyncDir, true); } catch { }
                }
            }
        }

        [Test]
        public void OfflineStorageRepository_AsyncWriteStorage_ReadsPendingAndPersistsOnFlush()
        {
            var asyncDir = Path.Combine(Path.GetTempPath(), "HaremSeekerAsyncWrite_" + Guid.NewGuid().ToString("N"));
            try
            {
                var asyncRepo = new OfflineStorageRepository(asyncDir) { EnableAsyncFlush = true };
                const string payload = "{\"languageCode\":\"vi\",\"asyncTest\":123}";

                var record = asyncRepo.WriteStorage("private", "storage", payload);
                Assert.IsNotNull(record);

                var immediateRead = asyncRepo.ReadStorage("private", "storage");
                Assert.IsNotNull(immediateRead);
                StringAssert.Contains("\"asyncTest\":123", immediateRead.Value);

                asyncRepo.FlushPendingWrites();

                var freshRepo = new OfflineStorageRepository(asyncDir);
                var persisted = freshRepo.ReadStorage("private", "storage");
                Assert.IsNotNull(persisted);
                StringAssert.Contains("\"asyncTest\":123", persisted.Value);
            }
            finally
            {
                if (Directory.Exists(asyncDir))
                {
                    try { Directory.Delete(asyncDir, true); } catch { }
                }
            }
        }

        [Test]
        public void ServerTime_GetServerInfo_ReturnsNanosecondsAndEstimateStatMatchesRecipeDuration()
        {
            SeedBuilding("bld-006", "BD-08", "-2,-1");
            var serverInfo = AwaitWithTimeout(_router.GetServerInfo());
            Assert.IsNotNull(serverInfo);

            // GameConfig.UpdateServerTime divides Timestamp by 1e9 (Go/Nakama UnixNano)
            var epoch = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
            var parsedUtc = epoch.AddSeconds(serverInfo.Timestamp / 1000 / 1000 / 1000);
            var driftSeconds = Math.Abs((DateTime.UtcNow - parsedUtc).TotalSeconds);
            Assert.Less(driftSeconds, 10.0, $"GetServerInfo().Timestamp must be UnixNano matching UtcNow (got {parsedUtc:O}, drift={driftSeconds:F2}s).");

            var estimate = AwaitWithTimeout(_router.EstimateStat(_session, "bld-006", "R-29", Array.Empty<string>()));
            Assert.IsNotNull(estimate);
            var estDuration = (DateTime.Parse(estimate.EndTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind) -
                               DateTime.Parse(estimate.StartTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)).TotalSeconds;
            Assert.That(estDuration, Is.EqualTo(300.0).Within(2.0), "EstimateStat for BD-08 R-29 must match recipe duration (300s).");

            Assert.IsTrue(AwaitWithTimeout(_router.StartProduceToMap(_session, "bld-006", "-2,-1", "R-29", 1, 1, false)));
            var onMap = AwaitWithTimeout(_router.ListResourceOnMap(_session, new[] { "bld-006" })).First();
            Assert.IsTrue(onMap.Resources.ContainsKey("R-29.1"));
            var task = onMap.Resources["R-29.1"];
            var prodDuration = (DateTime.Parse(task.EndTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind) -
                                DateTime.Parse(task.StartTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)).TotalSeconds;
            Assert.That(prodDuration, Is.EqualTo(300.0).Within(2.0), "StartProduceToMap duration for BD-08 R-29 must match recipe duration (300s).");
        }

        #endregion
    }
}
