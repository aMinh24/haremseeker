using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    public sealed partial class OfflineStorageRepository
    {
        public static readonly string[] CanonicalLevel1Slots =
        {
            "-4,1", "-2,-1", "-2,1", "0,1", "2,1", "-4,-1", "0,-1", "2,-1"
        };

        public void SeedDefaultsIfMissing()
        {
            lock (_lock)
            {
                Directory.CreateDirectory(BaseDirectory);

                EnsureFile(PrivateStorageFile, BuildDefaultPrivateStorageJson);
                EnsureFile(PublicStorageFile, () => JsonConvert.SerializeObject(new { unitLiveStats = Array.Empty<object>() }, Formatting.Indented));
                EnsureFile(ActionHistoryFile, () => "{}");
                EnsureFile(CampaignDataFile, () => JsonConvert.SerializeObject(new { stages = new object() }, Formatting.Indented));
                EnsureFile(RoguelikeStateFile, () => JsonConvert.SerializeObject(new { currentId = "", maps = new object() }, Formatting.Indented));
                EnsureFile(TowerStateFile, () => JsonConvert.SerializeObject(new { ownerMetadata = BuildDefaultOwnerTowerMetadata(), entries = BuildSeededTowerEntries() }, Formatting.Indented));
                EnsureFile(WaveStateFile, () => JsonConvert.SerializeObject(new
                {
                    waveDefenseTickets = 3,
                    lightFuelTickets = 3,
                    maxWaveDefense = 0,
                    goodBuffId = "G-01",
                    badBuffId = "B-01",
                    date = DateTime.UtcNow.ToString("yyyy-MM-dd")
                }, Formatting.Indented));
                EnsureFile(BackendStateFile, () => JsonConvert.SerializeObject(CreateDefaultBackendState(), Formatting.Indented));
            }
        }

        private string BuildDefaultPrivateStorageJson()
        {
            var userProgressRaw = TryLoadResourceText("Jsons/UserProgress");
            int unlockedIndex = 4;
            if (!string.IsNullOrEmpty(userProgressRaw))
            {
                try
                {
                    var obj = JObject.Parse(userProgressRaw);
                    var modes = obj["userProgress"]?["gameModeProgress"] as JArray;
                    if (modes != null && modes.Count > 0) unlockedIndex = modes.Count;
                }
                catch
                {
                    // Use default unlockedIndex = 4
                }
            }

            var defaultPrivate = new JObject
            {
                ["languageCode"] = "en",
                ["clientId"] = "offline-client-001",
                ["equipments"] = new JArray(),
                ["cards"] = new JArray(),
                ["syncCardToServer"] = true,
                ["heroLevel"] = 1,
                ["gameGuideState"] = 8,
                ["gameModeUnlockedIndex"] = unlockedIndex,
                ["tutorialArenaCompleted"] = true,
                ["tutorialTowerCompleted"] = true,
                ["tutorialWaveDefenseCompleted"] = true,
                ["tutorialRougeLikeCompleted"] = true,
                ["isGuideView"] = new JObject
                {
                    ["1"] = true,
                    ["2"] = true,
                    ["3"] = true,
                    ["4"] = true,
                    ["5"] = true
                },
                ["currentIndexRewardArena"] = new JObject
                {
                    ["1"] = false,
                    ["2"] = false,
                    ["3"] = false,
                    ["4"] = false,
                    ["5"] = false
                }
            };
            return defaultPrivate.ToString(Formatting.Indented);
        }

        private OfflineBackendState CreateDefaultBackendState()
        {
            var now = DateTime.UtcNow.ToString("O");
            var state = new OfflineBackendState
            {
                Profile = new OfflineProfileState(),
                Hero = new RpcHero { Level = 1, Xp = 0, NextXp = 100 },
                Castle = CreateDefaultCastleFromJson(),
                LastTicketResetDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                ActiveWaveDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                WaveDefenseTickets = 3,
                LightFuelTickets = 3
            };

            // Starter resources (Gold, Crystal, Wood, Water, Coal, Stone, Iron, Blueprints, Rune tickets)
            AddStarterResource(state, "res-r01", "R-01", "Gold", "resource", 50000, now);
            AddStarterResource(state, "res-r02", "R-02", "Crystal", "resource", 5000, now);
            AddStarterResource(state, "res-r03", "R-03", "Wood", "resource", 10000, now);
            AddStarterResource(state, "res-r04", "R-04", "Water", "resource", 10000, now);
            AddStarterResource(state, "res-r05", "R-05", "Coal", "resource", 10000, now);
            AddStarterResource(state, "res-r06", "R-06", "Stone", "resource", 10000, now);
            AddStarterResource(state, "res-r11", "R-11", "Smithing Iron", "resource", 1000, now);
            AddStarterResource(state, "res-r20", "R-20", "Weapon Blueprint", "resource", 20, now);
            AddStarterResource(state, "res-r21", "R-21", "Armor Blueprint", "resource", 20, now);
            AddStarterResource(state, "res-r22", "R-22", "Ring Blueprint", "resource", 20, now);
            AddStarterResource(state, "res-r23", "R-23", "Talisman Blueprint", "resource", 20, now);
            AddStarterResource(state, "res-r29", "R-29", "Hero Egg", "resource", 10, now);
            AddStarterResource(state, "res-r31", "R-31", "Rune Ticket", "resource", 20, now);
            AddStarterResource(state, "res-r33", "R-33", "WaveDefenseTicket", "resource", 3, now);

            // Starter frames & production items for ArtworkConstruction / ProductionBuilding
            AddStarterResource(state, "res-r16", "R-16", "Fire Frame", "resource", 2, now);
            AddStarterResource(state, "res-r17", "R-17", "Water Frame", "resource", 2, now);
            AddStarterResource(state, "res-r18", "R-18", "Wind Frame", "resource", 2, now);
            AddStarterResource(state, "res-r19", "R-19", "Earth Frame", "resource", 2, now);
            AddStarterResource(state, "res-r30", "R-30", "Blacksmith Hammer", "resource", 5, now);

            // Starter blueprints
            AddStarterResource(state, "bp-e01", "BP|E-01", "Psychic Medal Blueprint", "blueprint", 5, now);
            AddStarterResource(state, "bp-e02", "BP|E-02", "Dragon Armor Blueprint", "blueprint", 5, now);
            AddStarterResource(state, "bp-e03", "BP|E-03", "Ring of Death Blueprint", "blueprint", 5, now);
            AddStarterResource(state, "bp-e04", "BP|E-04", "Prince's Axe Blueprint", "blueprint", 5, now);

            // Starter heroes matching Units.json
            AddStarterUnit(state, "unit-001", "U-01", "Griffin Defender", 1, now);
            AddStarterUnit(state, "unit-002", "U-02", "Vanguard Centaur", 1, now);
            AddStarterUnit(state, "unit-003", "U-03", "Elven Magus", 1, now);

            // Starter rune cards matching Cards.json (format: UC-xx|HC-xx)
            AddStarterCard(state, "card-001", "UC-01|HC-01", "Def Up I", now);
            AddStarterCard(state, "card-002", "UC-02|HC-02", "Rot Curse", now);
            AddStarterCard(state, "card-003", "UC-03|HC-03", "Double Tap", now);
            AddStarterCard(state, "card-004", "UC-04|HC-04", "Devour", now);
            AddStarterCard(state, "card-005", "UC-05|HC-05", "Star Dial", now);

            state.UnitCards["unit-001"] = new List<string> { "card-001" };
            state.UnitCards["unit-002"] = new List<string> { "card-002" };
            state.UnitCards["unit-003"] = new List<string> { "card-003" };

            // Fresh save starts with ONLY Civic Centre (BD-14) on "0,0" and 0 buildable slots unlocked.
            // Tutorial rewards (NV1..NV9) unlock buildable slots, buildings, and features progressively.
            state.Resources.Add(CreateBuildingInstance("bld-000", "BD-14", "0,0", now));

            // Starter gear levels
            state.GearLevels.Add(new RpcGearLevel { Id = "unit-001", GearId = "E-01", Level = 1, UpgradeTime = now });
            state.GearLevels.Add(new RpcGearLevel { Id = "unit-002", GearId = "E-02", Level = 1, UpgradeTime = now });

            // Seed offline Tower Climb ladder (ranks 1..4 bots + owner rank 5)
            state.TowerOwnerMetadata = BuildDefaultOwnerTowerMetadata();
            state.TowerEntries = BuildSeededTowerEntries();

            // Seed offline Battle Pass Season 1
            state.BattlePasses = new List<BattlePass> { CreateDefaultBattlePass() };

            // Ensure R-41 (Battle Pass XP) exists starting at 0
            AddStarterResource(state, "res-r41", "R-41", "Battle Pass XP", "resource", 0, now);

            return state;
        }

        internal static BattlePass CreateDefaultBattlePass()
        {
            var props = new JObject
            {
                ["max_level"] = 30,
                ["buy_level"] = new JArray
                {
                    new JObject { ["Id"] = "R-02", ["Quantity"] = 100 }
                },
                ["unlock_premium"] = new JArray
                {
                    new JObject { ["Id"] = "R-02", ["Quantity"] = 500 }
                },
                ["unlock_premium_plus"] = new JArray
                {
                    new JObject { ["Id"] = "R-02", ["Quantity"] = 1000 }
                },
                ["unlock_premium_plus_reward"] = new JArray
                {
                    new JObject { ["Id"] = "level", ["Quantity"] = 10 }
                }
            };

            return new BattlePass
            {
                Id = "bp-season-1",
                Name = "Season 1",
                Description = "Offline Single-Player Battle Pass Season 1",
                Level = 1,
                IsPremiumPlus = false,
                PremiumTime = DateTime.MinValue.ToString("O"),
                Properties = props.ToString(Formatting.None)
            };
        }

        private static string BuildDefaultOwnerTowerMetadata()
        {
            return JsonConvert.SerializeObject(new
            {
                id = OfflineAuthProvider.DefaultUserId,
                name = OfflineAuthProvider.DefaultDisplayName,
                avatarGame = OfflineAuthProvider.DefaultAvatarUrl,
                power = 1200,
                rank = 5,
                unitIds = new[] { "unit-001", "unit-002", "unit-003" },
                unitResourceIds = new[] { "U-01", "U-02", "U-03" }
            });
        }

        private static List<RpcTowerClimb> BuildSeededTowerEntries()
        {
            var entries = new List<RpcTowerClimb>();
            foreach (var bot in OfflineAuthProvider.SeededTowerBots)
            {
                var meta = JsonConvert.SerializeObject(new
                {
                    id = bot.UserId,
                    name = bot.DisplayName,
                    avatarGame = bot.AvatarUrl,
                    power = bot.Power,
                    rank = bot.Rank,
                    unitIds = bot.UnitInstanceIds,
                    unitResourceIds = bot.UnitResourceIds
                });
                entries.Add(new RpcTowerClimb
                {
                    UserId = bot.UserId,
                    Rank = bot.Rank,
                    Metadata = meta
                });
            }
            entries.Add(new RpcTowerClimb
            {
                UserId = OfflineAuthProvider.DefaultUserId,
                Rank = 5,
                Metadata = BuildDefaultOwnerTowerMetadata()
            });
            return entries;
        }

        private static RpcCastle CreateDefaultCastleFromJson()
        {
            var castle = new RpcCastle
            {
                Level = 1,
                HeroLevel = 1,
                Locations = new List<string> { "-1,0", "-2,0", "0,0", "-1,-1" },
                Slots = new List<string>()
            };

            var raw = TryLoadResourceText("Jsons/MainBaseBuilding");
            if (string.IsNullOrEmpty(raw)) return castle;

            try
            {
                var obj = JObject.Parse(raw);
                var level1 = obj["data"]?[0];
                if (level1 != null)
                {
                    castle.Level = level1["level"]?.Value<int>() ?? 1;
                    castle.HeroLevel = Math.Max(1, level1["hero_level"]?.Value<int>() ?? 1);
                    var locs = level1["locations"]?.ToObject<List<string>>();
                    if (locs != null && locs.Count > 0) castle.Locations = locs;
                }
            }
            catch
            {
                // Keep defaults
            }

            // Fresh saves unlock 0 buildable slots; tutorial/MSLT rewards unlock CanonicalLevel1Slots.
            castle.Slots = new List<string>();
            return castle;
        }

        private static void AddStarterResource(OfflineBackendState state, string id, string resourceId, string name, string category, int count, string now)
        {
            state.Resources.Add(new RpcResource
            {
                Id = id,
                ResourceId = resourceId,
                Name = name,
                Category = category,
                Count = ClampNonNegative(count),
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

        private static void AddStarterUnit(OfflineBackendState state, string id, string resourceId, string name, int star, string now)
        {
            state.Resources.Add(new RpcResource
            {
                Id = id,
                ResourceId = resourceId,
                Name = name,
                Category = "unit",
                Count = 1,
                Star = star,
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

        private static void AddStarterCard(OfflineBackendState state, string id, string resourceId, string name, string now)
        {
            state.Resources.Add(new RpcResource
            {
                Id = id,
                ResourceId = resourceId,
                Name = name,
                Category = "card",
                Count = 1,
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

        internal static string NormalizeBuildingResourceId(string resourceId)
        {
            var trimmed = (resourceId ?? string.Empty).Trim().ToUpperInvariant();
            if (trimmed.StartsWith("B-", StringComparison.Ordinal))
            {
                return "BD-" + trimmed.Substring(2);
            }
            return trimmed;
        }

        public static string BuildFallenSacramentoProperties()
        {
            return BuildSimpleRecipeProperties("R-31", 10);
        }

        public static RpcResource CreateBuildingInstance(string id, string resourceId, string slot, string now)
        {
            var normalizedId = NormalizeBuildingResourceId(resourceId);
            var timestamp = string.IsNullOrEmpty(now) ? DateTime.UtcNow.ToString("O") : now;
            string name;
            List<string> itemSets;
            string propertiesJson;

            switch (normalizedId)
            {
                case "BD-01":
                    name = "Coal Mine";
                    itemSets = new List<string> { "mining" };
                    propertiesJson = BuildSimpleRecipeProperties("R-05", 1000);
                    break;
                case "BD-02":
                    name = "Gold Mine";
                    itemSets = new List<string> { "mining" };
                    propertiesJson = BuildSimpleRecipeProperties("R-01", 2000);
                    break;
                case "BD-03":
                    name = "Wealth Flow";
                    itemSets = new List<string> { "mining" };
                    propertiesJson = BuildSimpleRecipeProperties("R-04", 1000);
                    break;
                case "BD-04":
                    name = "Crystal Quarry";
                    itemSets = new List<string> { "mining" };
                    propertiesJson = BuildSimpleRecipeProperties("R-02", 500);
                    break;
                case "BD-05":
                    name = "Stone Mine";
                    itemSets = new List<string> { "mining" };
                    propertiesJson = BuildSimpleRecipeProperties("R-06", 1000);
                    break;
                case "BD-06":
                    name = "Lumber Mill";
                    itemSets = new List<string> { "mining" };
                    propertiesJson = BuildSimpleRecipeProperties("R-03", 1000);
                    break;
                case "BD-07":
                    name = "Overgeared Blacksmith";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = BuildSimpleRecipeProperties("R-01", 1000);
                    break;
                case "BD-08":
                    name = "Sacrificial Altar";
                    itemSets = new List<string> { "produce", "feature" };
                    propertiesJson = BuildSacrificialAltarProperties();
                    break;
                case "BD-09":
                    name = "Refined Workshop";
                    itemSets = new List<string> { "produce", "feature" };
                    propertiesJson = BuildSimpleRecipeProperties("R-12", 99, "R-05", 10, "R-01", 10);
                    break;
                case "BD-10":
                    name = "Steel Manufacture";
                    itemSets = new List<string> { "produce", "feature" };
                    propertiesJson = BuildSimpleRecipeProperties("R-11", 99, "R-05", 10, "R-01", 10);
                    break;
                case "BD-11":
                    name = "Artwork Construction";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = BuildArtworkConstructionProperties();
                    break;
                case "BD-12":
                    name = "Warfare Barrack";
                    itemSets = new List<string> { "produce", "feature" };
                    propertiesJson = BuildSimpleRecipeProperties("R-07", 99, "R-03", 10, "R-01", 10);
                    break;
                case "BD-13":
                    name = "Arena of Glory";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = "{}";
                    break;
                case "BD-14":
                    name = "Civic Centre";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = BuildSimpleRecipeProperties("R-01", 5000);
                    break;
                case "BD-15":
                    name = "Fallen Sacramento";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = BuildFallenSacramentoProperties();
                    break;
                case "BD-16":
                    name = "Marketplace";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = "{}";
                    break;
                case "BD-17":
                    name = "Magus Sanctuary";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = "{}";
                    break;
                case "BD-18":
                    name = "Luckyloot Chamber";
                    itemSets = new List<string> { "feature" };
                    propertiesJson = "{}";
                    break;
                default:
                    name = normalizedId;
                    itemSets = new List<string> { "feature" };
                    propertiesJson = BuildSimpleRecipeProperties("R-01", 1000);
                    break;
            }

            return new RpcResource
            {
                Id = id,
                ResourceId = normalizedId,
                Name = name,
                Category = "building",
                Slot = slot ?? string.Empty,
                Count = 1,
                Star = 1,
                Rarity = 1,
                Properties = propertiesJson,
                Units = new List<string>(),
                ItemSets = itemSets,
                Resources = new Dictionary<string, RpcResourceOnTask>(),
                PendingResources = new Dictionary<string, int>(),
                PendingFailResources = new Dictionary<string, int>(),
                StartTime = timestamp,
                UpdateTime = timestamp
            };
        }

        private static void AddStarterBuilding(
            OfflineBackendState state,
            string id,
            string resourceId,
            string name,
            string slot,
            string now,
            List<string> itemSets = null,
            string propertiesJson = null)
        {
            state.Resources.Add(new RpcResource
            {
                Id = id,
                ResourceId = resourceId,
                Name = name,
                Category = "building",
                Slot = slot,
                Count = 1,
                Star = 1,
                Rarity = 1,
                Properties = string.IsNullOrEmpty(propertiesJson) ? BuildSimpleRecipeProperties("R-01", 1000) : propertiesJson,
                Units = new List<string>(),
                ItemSets = itemSets ?? new List<string> { "mining" },
                Resources = new Dictionary<string, RpcResourceOnTask>(),
                PendingResources = new Dictionary<string, int>(),
                PendingFailResources = new Dictionary<string, int>(),
                StartTime = now,
                UpdateTime = now
            });
        }

        internal static string BuildSimpleRecipeProperties(
            string outputResourceId,
            int maxCapacity,
            string inputRes1Id = null,
            int inputRes1Qty = 0,
            string inputRes2Id = null,
            int inputRes2Qty = 0)
        {
            var inputs = new JArray();
            if (!string.IsNullOrEmpty(inputRes1Id) && inputRes1Qty > 0)
            {
                inputs.Add(new JObject { ["id"] = inputRes1Id, ["quantity"] = inputRes1Qty });
            }
            if (!string.IsNullOrEmpty(inputRes2Id) && inputRes2Qty > 0)
            {
                inputs.Add(new JObject { ["id"] = inputRes2Id, ["quantity"] = inputRes2Qty });
            }

            var props = new JObject
            {
                ["max_capacity"] = maxCapacity,
                ["product_recipes"] = new JObject
                {
                    [outputResourceId] = new JObject
                    {
                        ["output"] = new JArray { outputResourceId },
                        ["max_capacity"] = maxCapacity,
                        ["input"] = new JObject
                        {
                            ["default"] = new JObject
                            {
                                ["duration"] = "300*second",
                                ["resources"] = inputs,
                                ["max_capacity"] = maxCapacity,
                                ["success_rate"] = 100
                            }
                        }
                    }
                }
            };
            return props.ToString(Formatting.None);
        }

        internal static string BuildSacrificialAltarProperties()
        {
            var recipes = new JObject();
            var eggIds = new[] { "R-29", "R-35", "R-36", "R-37", "R-38" };
            foreach (var eggId in eggIds)
            {
                recipes[eggId] = new JObject
                {
                    ["output"] = new JArray { eggId },
                    ["max_capacity"] = 4,
                    ["input"] = new JObject
                    {
                        ["default"] = new JObject
                        {
                            ["duration"] = "300*second",
                            ["resources"] = new JArray
                            {
                                new JObject { ["id"] = "R-01", ["quantity"] = 50 }
                            },
                            ["max_capacity"] = 4,
                            ["success_rate"] = 100
                        }
                    }
                };
            }

            var unitEggMap = new[]
            {
                ("UNIT-0", "R-29"),
                ("UNIT-1", "R-36"),
                ("UNIT-2", "R-37"),
                ("UNIT-3", "R-35"),
                ("UNIT-4", "R-38")
            };
            foreach (var pair in unitEggMap)
            {
                recipes[pair.Item1] = new JObject
                {
                    ["output"] = new JArray { pair.Item1 },
                    ["max_capacity"] = 4,
                    ["input"] = new JObject
                    {
                        ["default"] = new JObject
                        {
                            ["duration"] = "300*second",
                            ["resources"] = new JArray
                            {
                                new JObject { ["id"] = pair.Item2, ["quantity"] = 1 },
                                new JObject { ["id"] = "R-01", ["quantity"] = 100 }
                            },
                            ["max_capacity"] = 4,
                            ["success_rate"] = 100
                        }
                    }
                };
            }

            return new JObject
            {
                ["max_capacity"] = 4,
                ["product_recipes"] = recipes
            }.ToString(Formatting.None);
        }

        internal static string BuildArtworkConstructionProperties()
        {
            var gachaRecipes = new JObject();
            var productRecipes = new JObject();
            var frameKeys = new[] { "R-16", "R-17", "R-18", "R-19" };

            gachaRecipes["NO-FRAME"] = new JObject
            {
                ["output"] = new JArray { "BD-02" },
                ["max_capacity"] = 1,
                ["input"] = new JObject
                {
                    ["default"] = new JObject
                    {
                        ["duration"] = "0*second",
                        ["resources"] = new JArray
                        {
                            new JObject { ["id"] = "R-01", ["quantity"] = 100 }
                        }
                    }
                }
            };

            foreach (var frame in frameKeys)
            {
                gachaRecipes[frame] = new JObject
                {
                    ["output"] = new JArray { "BD-02" },
                    ["max_capacity"] = 1,
                    ["input"] = new JObject
                    {
                        ["default"] = new JObject
                        {
                            ["duration"] = "0*second",
                            ["resources"] = new JArray
                            {
                                new JObject { ["id"] = frame, ["quantity"] = 1 },
                                new JObject { ["id"] = "R-01", ["quantity"] = 50 }
                            }
                        }
                    }
                };

                productRecipes[frame] = new JObject
                {
                    ["output"] = new JArray { frame },
                    ["max_capacity"] = 1,
                    ["input"] = new JObject
                    {
                        ["default"] = new JObject
                        {
                            ["duration"] = "300*second",
                            ["resources"] = new JArray
                            {
                                new JObject { ["id"] = "R-01", ["quantity"] = 100 }
                            }
                        }
                    }
                };
            }

            return new JObject
            {
                ["gacha_recipes"] = gachaRecipes,
                ["product_recipes"] = productRecipes
            }.ToString(Formatting.None);
        }

        private static void NormalizeState(OfflineBackendState state)
        {
            state.Profile ??= new OfflineProfileState();
            state.Hero ??= new RpcHero { Level = 1, Xp = 0, NextXp = 100 };
            state.Castle ??= new RpcCastle { Level = 1, HeroLevel = 1, Locations = new List<string>(), Slots = new List<string>() };
            state.Resources ??= new List<RpcResource>();
            state.GearLevels ??= new List<RpcGearLevel>();
            state.UnitCards ??= new Dictionary<string, List<string>>();
            state.MatchHistory ??= new List<RsMatch>();
            state.ClaimedMatchRewards ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            state.ClaimedCampaignRewards ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            state.ClaimedRoguelikeNodes ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            state.RoguelikeMaps ??= new Dictionary<string, RpcRoguelike>();
            state.RoguelikeRuns ??= new Dictionary<string, OfflineRoguelikeRunState>();
            state.TowerEntries ??= new List<RpcTowerClimb>();
            state.WaveDefenseTickets = ClampNonNegative(state.WaveDefenseTickets);
            state.LightFuelTickets = ClampNonNegative(state.LightFuelTickets);

            foreach (var r in state.Resources)
            {
                if (r == null) continue;
                r.Count = ClampNonNegative(r.Count);
                r.SubCount = ClampNonNegative(r.SubCount);
                r.Units ??= new List<string>();
                r.ItemSets ??= new List<string>();
                r.Resources ??= new Dictionary<string, RpcResourceOnTask>();
                r.PendingResources ??= new Dictionary<string, int>();
                r.PendingFailResources ??= new Dictionary<string, int>();
                var pendingKeys = new List<string>(r.PendingResources.Keys);
                foreach (var pk in pendingKeys)
                {
                    r.PendingResources[pk] = ClampNonNegative(r.PendingResources[pk]);
                }

                if (string.Equals(r.ResourceId, "BD-08", StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrEmpty(r.Properties) || !r.Properties.Contains("\"UNIT-0\"")))
                {
                    r.Properties = BuildSacrificialAltarProperties();
                }

                if (string.Equals(r.ResourceId, "BD-15", StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrEmpty(r.Properties) || !r.Properties.Contains("\"product_recipes\"")))
                {
                    r.Properties = BuildFallenSacramentoProperties();
                }
            }

            // Ensure R-33 (WaveDefenseTicket) exists when upgrading older saves
            if (!state.Resources.Exists(r => r != null && string.Equals(r.ResourceId, "R-33", StringComparison.OrdinalIgnoreCase)))
            {
                var now = DateTime.UtcNow.ToString("O");
                AddStarterResource(state, "res-r33", "R-33", "WaveDefenseTicket", "resource", Math.Max(0, state.WaveDefenseTickets), now);
            }

            // Ensure offline Tower Climb bots exist when upgrading older saves
            if (state.TowerEntries.Count == 0)
            {
                var preservedOwnerMeta = !string.IsNullOrEmpty(state.TowerOwnerMetadata) && state.TowerOwnerMetadata != "{}"
                    ? state.TowerOwnerMetadata
                    : BuildDefaultOwnerTowerMetadata();
                state.TowerOwnerMetadata = preservedOwnerMeta;
                state.TowerEntries = BuildSeededTowerEntries();
                var ownerEntry = state.TowerEntries.Find(e => string.Equals(e.UserId, OfflineAuthProvider.DefaultUserId, StringComparison.OrdinalIgnoreCase));
                if (ownerEntry != null) ownerEntry.Metadata = preservedOwnerMeta;
            }

            // Normalize local progression collections for older saves
            state.DailyRewardClaims ??= new List<RpcDailyReward>();
            state.LastDailyClaimDate ??= string.Empty;
            state.DailyLoginStreak = ClampNonNegative(state.DailyLoginStreak);
            state.AchievementProgress = state.AchievementProgress != null
                ? new Dictionary<string, int>(state.AchievementProgress, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            state.ClaimedAchievements = state.ClaimedAchievements != null
                ? new Dictionary<string, string>(state.ClaimedAchievements, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            state.ActiveChallenges = state.ActiveChallenges != null
                ? new HashSet<string>(state.ActiveChallenges, StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            state.ClaimedHeroLevels = state.ClaimedHeroLevels != null
                ? new Dictionary<string, string>(state.ClaimedHeroLevels, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            state.BattlePasses ??= new List<BattlePass>();
            if (state.BattlePasses.Count == 0)
            {
                state.BattlePasses.Add(CreateDefaultBattlePass());
            }
            else
            {
                foreach (var bp in state.BattlePasses)
                {
                    if (bp == null) continue;
                    bp.Level = Math.Max(1, bp.Level);
                    if (string.IsNullOrEmpty(bp.PremiumTime) || !DateTime.TryParse(bp.PremiumTime, out _))
                    {
                        bp.PremiumTime = DateTime.MinValue.ToString("O");
                    }
                    if (string.IsNullOrEmpty(bp.Properties))
                    {
                        bp.Properties = CreateDefaultBattlePass().Properties;
                    }
                }
            }
            if (!state.Resources.Exists(r => r != null && string.Equals(r.ResourceId, "R-41", StringComparison.OrdinalIgnoreCase)))
            {
                AddStarterResource(state, "res-r41", "R-41", "Battle Pass XP", "resource", 0, DateTime.UtcNow.ToString("O"));
            }
            state.DailyResourcesCollected = ClampNonNegative(state.DailyResourcesCollected);
            state.DailyEggsClaimed = ClampNonNegative(state.DailyEggsClaimed);
            state.TotalEggsClaimed = ClampNonNegative(state.TotalEggsClaimed);
            state.DailyGoldSpent = ClampNonNegative(state.DailyGoldSpent);
            state.TotalGoldSpent = ClampNonNegative(state.TotalGoldSpent);
            state.DailyGearUpgraded = ClampNonNegative(state.DailyGearUpgraded);
            state.TotalGearUpgraded = ClampNonNegative(state.TotalGearUpgraded);
            state.TotalRunesAcquired = ClampNonNegative(state.TotalRunesAcquired);
            state.DailyCoalEarned = ClampNonNegative(state.DailyCoalEarned);
            state.DailyWaterEarned = ClampNonNegative(state.DailyWaterEarned);
            state.DailyStoneEarned = ClampNonNegative(state.DailyStoneEarned);
            state.DailyWoodEarned = ClampNonNegative(state.DailyWoodEarned);
        }
    }
}
