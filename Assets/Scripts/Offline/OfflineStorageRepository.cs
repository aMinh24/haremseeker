using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HaremSeeker.Offline
{
    public sealed class OfflineStorageRecord
    {
        public string Collection { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string UserId { get; set; } = OfflineAuthProvider.DefaultUserId;
        public string Value { get; set; } = "{}";
        public string Version { get; set; } = string.Empty;
    }

    public sealed class OfflineProfileState
    {
        public string UserId { get; set; } = OfflineAuthProvider.DefaultUserId;
        public string Username { get; set; } = OfflineAuthProvider.DefaultUsername;
        public string DisplayName { get; set; } = OfflineAuthProvider.DefaultDisplayName;
        public string Email { get; set; } = OfflineAuthProvider.DefaultEmail;
        public string AvatarUrl { get; set; } = OfflineAuthProvider.DefaultAvatarUrl;
        public int AvatarFrame { get; set; } = OfflineAuthProvider.DefaultAvatarFrame;
        public string LangTag { get; set; } = "en";
    }

    public sealed class OfflineBackendState
    {
        public OfflineProfileState Profile { get; set; } = new OfflineProfileState();
        public RpcHero Hero { get; set; } = new RpcHero { Level = 1, Xp = 0, NextXp = 100 };
        public RpcCastle Castle { get; set; } = new RpcCastle
        {
            Level = 1,
            HeroLevel = 1,
            Locations = new List<string> { "-1,0", "-2,0", "0,0", "-1,-1" },
            Slots = new List<string> { "-4,1", "-2,1", "0,1", "2,1", "-4,-1", "-2,-1", "0,-1", "2,-1" }
        };

        public List<RpcResource> Resources { get; set; } = new List<RpcResource>();
        public List<RpcGearLevel> GearLevels { get; set; } = new List<RpcGearLevel>();
        public Dictionary<string, List<string>> UnitCards { get; set; } = new Dictionary<string, List<string>>();
        public List<RsMatch> MatchHistory { get; set; } = new List<RsMatch>();
        public HashSet<string> ClaimedMatchRewards { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> ClaimedCampaignRewards { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> ClaimedRoguelikeNodes { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public int WaveDefenseTickets { get; set; } = 3;
        public int LightFuelTickets { get; set; } = 3;
        public int MaxWaveDefense { get; set; } = 0;
        public int MaxFuelRoguelike { get; set; } = 0;
        public int TotalDaysUp { get; set; } = 1;
        public int NextSequenceId { get; set; } = 100;
        public string LastTicketResetDate { get; set; } = string.Empty;
        public string CurrentRoguelikeId { get; set; } = string.Empty;
        public Dictionary<string, RpcRoguelike> RoguelikeMaps { get; set; } = new Dictionary<string, RpcRoguelike>();
        public Dictionary<string, OfflineRoguelikeRunState> RoguelikeRuns { get; set; } = new Dictionary<string, OfflineRoguelikeRunState>();
        public List<RpcTowerClimb> TowerEntries { get; set; } = new List<RpcTowerClimb>();
        public string TowerOwnerMetadata { get; set; } = "{}";
        public string ActiveWaveGoodId { get; set; } = "G-01";
        public string ActiveWaveBadId { get; set; } = "B-01";
        public string ActiveWaveDate { get; set; } = string.Empty;
    }

    /// <summary>
    /// Atomic JSON persistence layer under Application.persistentDataPath/OfflineSave/
    /// (or an injected directory for EditMode unit tests).
    /// </summary>
    public sealed class OfflineStorageRepository
    {
        private const string PrivateStorageFile = "private_storage.json";
        private const string PublicStorageFile = "public_storage.json";
        private const string ActionHistoryFile = "action_history.json";
        private const string CampaignDataFile = "campaign_data.json";
        private const string RoguelikeStateFile = "roguelike_state.json";
        private const string TowerStateFile = "tower_state.json";
        private const string WaveStateFile = "wave_state.json";
        private const string BackendStateFile = "offline_state.json";

        private static readonly Lazy<OfflineStorageRepository> _default =
            new Lazy<OfflineStorageRepository>(() => new OfflineStorageRepository());

        public static OfflineStorageRepository Default => _default.Value;

        private readonly object _lock = new object();
        private readonly Dictionary<string, string> _versions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string BaseDirectory { get; }

        public OfflineStorageRepository()
            : this(Path.Combine(Application.persistentDataPath, "OfflineSave"))
        {
        }

        public OfflineStorageRepository(string baseDirectory)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory))
            {
                throw new ArgumentException("Base directory must not be empty.", nameof(baseDirectory));
            }
            BaseDirectory = baseDirectory;
            Directory.CreateDirectory(BaseDirectory);
            SeedDefaultsIfMissing();
        }

        public string ResolveFileName(string collection, string key)
        {
            var col = (collection ?? string.Empty).Trim().ToLowerInvariant();
            var k = (key ?? string.Empty).Trim().ToLowerInvariant();

            if (col == "arena" && k == "data") return null;
            if (col == "private" && k == "storage") return PrivateStorageFile;
            if (col == "public" && k == "storage") return PublicStorageFile;
            if (col == "private" && k == "actionhistory") return ActionHistoryFile;
            if (col == "campaign" && k == "data") return CampaignDataFile;
            if (col == "roguelike" && (k == "state" || k == "data")) return RoguelikeStateFile;
            if (col == "tower" && (k == "state" || k == "data")) return TowerStateFile;
            if ((col == "wavedefense" || col == "wave") && (k == "state" || k == "data")) return WaveStateFile;
            if (col == "offline" && k == "state") return BackendStateFile;

            return $"{SanitizeFilePart(col)}_{SanitizeFilePart(k)}.json";
        }

        public bool Exists(string collection, string key)
        {
            var fileName = ResolveFileName(collection, key);
            if (fileName == null) return false;
            return File.Exists(GetFullPath(fileName));
        }

        public OfflineStorageRecord ReadStorage(string collection, string key, string userId = null)
        {
            var fileName = ResolveFileName(collection, key);
            if (fileName == null)
            {
                OfflineNetworkGuard.Default.RecordBlocked($"Storage.Read:{collection}/{key}", "Arena storage disabled offline");
                return null;
            }

            lock (_lock)
            {
                var fullPath = GetFullPath(fileName);
                if (!File.Exists(fullPath)) return null;

                var json = ReadValidJsonOrRecover(fullPath, fileName);
                if (json == null) return null;

                var version = ComputeVersion(json);
                _versions[$"{collection}/{key}"] = version;

                return new OfflineStorageRecord
                {
                    Collection = collection ?? string.Empty,
                    Key = key ?? string.Empty,
                    UserId = string.IsNullOrEmpty(userId) ? OfflineAuthProvider.DefaultUserId : userId,
                    Value = json,
                    Version = version
                };
            }
        }

        public OfflineStorageRecord WriteStorage(string collection, string key, string json, bool isPublic = false, string userId = null)
        {
            var fileName = ResolveFileName(collection, key);
            var safeJson = string.IsNullOrWhiteSpace(json) ? "{}" : json;

            if (fileName == null)
            {
                OfflineNetworkGuard.Default.RecordBlocked($"Storage.Write:{collection}/{key}", "Arena storage disabled offline");
                return new OfflineStorageRecord
                {
                    Collection = collection ?? string.Empty,
                    Key = key ?? string.Empty,
                    UserId = string.IsNullOrEmpty(userId) ? OfflineAuthProvider.DefaultUserId : userId,
                    Value = "{}",
                    Version = "disabled"
                };
            }

            ValidateJsonOrThrow(safeJson);

            lock (_lock)
            {
                WriteAtomic(GetFullPath(fileName), safeJson);
                var version = ComputeVersion(safeJson);
                _versions[$"{collection}/{key}"] = version;

                return new OfflineStorageRecord
                {
                    Collection = collection ?? string.Empty,
                    Key = key ?? string.Empty,
                    UserId = string.IsNullOrEmpty(userId) ? OfflineAuthProvider.DefaultUserId : userId,
                    Value = safeJson,
                    Version = version
                };
            }
        }

        public void DeleteStorage(string collection, string key)
        {
            var fileName = ResolveFileName(collection, key);
            if (fileName == null) return;

            lock (_lock)
            {
                var fullPath = GetFullPath(fileName);
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
                _versions.Remove($"{collection}/{key}");
            }
        }

        public string GetCachedVersion(string collection, string key)
        {
            lock (_lock)
            {
                return _versions.TryGetValue($"{collection}/{key}", out var v) ? v : null;
            }
        }

        public OfflineBackendState LoadOrCreateState()
        {
            lock (_lock)
            {
                var fullPath = GetFullPath(BackendStateFile);
                if (File.Exists(fullPath))
                {
                    var raw = ReadValidJsonOrRecover(fullPath, BackendStateFile);
                    if (!string.IsNullOrEmpty(raw))
                    {
                        try
                        {
                            var parsed = JsonConvert.DeserializeObject<OfflineBackendState>(raw);
                            if (parsed != null)
                            {
                                NormalizeState(parsed);
                                return parsed;
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.Log($"[OfflineStorageRepository] Recovering corrupt state: {e.Message}");
                            BackupCorruptFile(fullPath);
                        }
                    }
                }

                var fresh = CreateDefaultBackendState();
                WriteAtomic(fullPath, JsonConvert.SerializeObject(fresh, Formatting.Indented));
                return fresh;
            }
        }

        public void SaveState(OfflineBackendState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            NormalizeState(state);

            lock (_lock)
            {
                var json = JsonConvert.SerializeObject(state, Formatting.Indented);
                WriteAtomic(GetFullPath(BackendStateFile), json);
                _versions["offline/state"] = ComputeVersion(json);

                // Mirror key slices to dedicated TECH-04 state files for readability/debugging
                if (state.RoguelikeMaps.Count > 0 || state.RoguelikeRuns.Count > 0 || state.ClaimedRoguelikeNodes.Count > 0 || !string.IsNullOrEmpty(state.CurrentRoguelikeId))
                {
                    OfflineRoguelikeRunState activeRun = null;
                    if (!string.IsNullOrEmpty(state.CurrentRoguelikeId) && state.RoguelikeRuns.TryGetValue(state.CurrentRoguelikeId, out var foundRun))
                    {
                        activeRun = foundRun;
                    }
                    var activeClaimedNodes = activeRun?.ClaimedNodeIds != null
                        ? new List<string>(activeRun.ClaimedNodeIds)
                        : new List<string>();
                    var snapshot = new OfflineRoguelikeStateSnapshot
                    {
                        CurrentId = state.CurrentRoguelikeId ?? string.Empty,
                        ActiveRun = activeRun,
                        ClaimedNodeIds = activeClaimedNodes,
                        ClaimedNodeKeys = new List<string>(state.ClaimedRoguelikeNodes),
                        Maps = state.RoguelikeMaps,
                        Runs = state.RoguelikeRuns
                    };
                    var rlJson = JsonConvert.SerializeObject(snapshot, Formatting.Indented);
                    WriteAtomic(GetFullPath(RoguelikeStateFile), rlJson);
                    _versions["roguelike/state"] = ComputeVersion(rlJson);
                }

                if (state.TowerEntries.Count > 0 || !string.IsNullOrEmpty(state.TowerOwnerMetadata))
                {
                    WriteAtomic(GetFullPath(TowerStateFile), JsonConvert.SerializeObject(new
                    {
                        ownerMetadata = state.TowerOwnerMetadata,
                        entries = state.TowerEntries
                    }, Formatting.Indented));
                }

                WriteAtomic(GetFullPath(WaveStateFile), JsonConvert.SerializeObject(new
                {
                    waveDefenseTickets = state.WaveDefenseTickets,
                    lightFuelTickets = state.LightFuelTickets,
                    maxWaveDefense = state.MaxWaveDefense,
                    goodBuffId = state.ActiveWaveGoodId,
                    badBuffId = state.ActiveWaveBadId,
                    date = state.ActiveWaveDate,
                    resetDate = state.LastTicketResetDate
                }, Formatting.Indented));
            }
        }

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

        public JObject ReadCampaignJsonObject()
        {
            lock (_lock)
            {
                var fullPath = GetFullPath(CampaignDataFile);
                if (!File.Exists(fullPath)) return new JObject();
                var raw = ReadValidJsonOrRecover(fullPath, CampaignDataFile);
                if (string.IsNullOrWhiteSpace(raw)) return new JObject();
                try
                {
                    return JObject.Parse(raw);
                }
                catch
                {
                    return new JObject();
                }
            }
        }

        public void WriteCampaignJsonObject(JObject obj)
        {
            var safeObj = obj ?? new JObject();
            lock (_lock)
            {
                var json = safeObj.ToString(Formatting.Indented);
                WriteAtomic(GetFullPath(CampaignDataFile), json);
                _versions["campaign/data"] = ComputeVersion(json);
            }
        }

        public OfflineCampaignData LoadCampaignData()
        {
            lock (_lock)
            {
                var obj = ReadCampaignJsonObject();
                var data = new OfflineCampaignData
                {
                    CurrentMapId = obj["currentMapId"]?.ToString() ?? string.Empty,
                    CurrentStageIndex = obj["currentStageIndex"]?.Value<int>() ?? -1,
                    Stages = new Dictionary<string, OfflineCampaignStageProgress>(StringComparer.OrdinalIgnoreCase),
                    ClaimedRewards = new List<string>()
                };

                if (obj["claimedRewards"] is JArray claimedArr)
                {
                    foreach (var token in claimedArr)
                    {
                        var key = token?.ToString();
                        if (!string.IsNullOrEmpty(key) && !data.ClaimedRewards.Contains(key, StringComparer.OrdinalIgnoreCase))
                        {
                            data.ClaimedRewards.Add(key);
                        }
                    }
                }

                if (obj["stages"] is JObject stagesObj)
                {
                    foreach (var prop in stagesObj.Properties())
                    {
                        if (string.IsNullOrEmpty(prop.Name)) continue;
                        if (prop.Value is JObject stageObj)
                        {
                            try
                            {
                                var parsed = stageObj.ToObject<OfflineCampaignStageProgress>() ?? new OfflineCampaignStageProgress();
                                parsed.StageId = string.IsNullOrEmpty(parsed.StageId) ? prop.Name : parsed.StageId;
                                parsed.Modes ??= new Dictionary<string, OfflineCampaignModeProgress>(StringComparer.OrdinalIgnoreCase);
                                data.Stages[prop.Name] = parsed;
                            }
                            catch
                            {
                                data.Stages[prop.Name] = new OfflineCampaignStageProgress { StageId = prop.Name };
                            }
                        }
                        else if (prop.Value.Type == JTokenType.Integer)
                        {
                            var stars = Math.Max(0, Math.Min(3, prop.Value.Value<int>()));
                            data.Stages[prop.Name] = new OfflineCampaignStageProgress
                            {
                                StageId = prop.Name,
                                Cleared = stars > 0,
                                BestStars = stars
                            };
                        }
                    }
                }

                return data;
            }
        }

        public void SaveCampaignData(OfflineCampaignData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            lock (_lock)
            {
                // Merge into existing campaign_data.json so PlayerCampaignModeData fields (unitIds, currentPlayingMode, etc.) are preserved.
                var root = ReadCampaignJsonObject();
                if (!string.IsNullOrEmpty(data.CurrentMapId))
                {
                    root["currentMapId"] = data.CurrentMapId;
                }
                if (data.CurrentStageIndex >= -1 && (root["currentStageIndex"] == null || data.CurrentStageIndex >= 0))
                {
                    root["currentStageIndex"] = data.CurrentStageIndex;
                }

                root["stages"] = JObject.FromObject(data.Stages ?? new Dictionary<string, OfflineCampaignStageProgress>(StringComparer.OrdinalIgnoreCase));
                var dedupedClaims = new List<string>();
                if (data.ClaimedRewards != null)
                {
                    foreach (var claim in data.ClaimedRewards)
                    {
                        if (!string.IsNullOrEmpty(claim) && !dedupedClaims.Exists(x => string.Equals(x, claim, StringComparison.OrdinalIgnoreCase)))
                        {
                            dedupedClaims.Add(claim);
                        }
                    }
                }
                root["claimedRewards"] = JArray.FromObject(dedupedClaims);

                WriteCampaignJsonObject(root);
            }
        }

        public OfflineRoguelikeStateSnapshot LoadRoguelikeStateSnapshot()
        {
            lock (_lock)
            {
                var fullPath = GetFullPath(RoguelikeStateFile);
                if (!File.Exists(fullPath))
                {
                    return new OfflineRoguelikeStateSnapshot();
                }

                var raw = ReadValidJsonOrRecover(fullPath, RoguelikeStateFile);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return new OfflineRoguelikeStateSnapshot();
                }

                try
                {
                    var snapshot = JsonConvert.DeserializeObject<OfflineRoguelikeStateSnapshot>(raw) ?? new OfflineRoguelikeStateSnapshot();
                    snapshot.CurrentId ??= string.Empty;
                    snapshot.Maps ??= new Dictionary<string, RpcRoguelike>();
                    snapshot.Runs ??= new Dictionary<string, OfflineRoguelikeRunState>();
                    snapshot.ClaimedNodeIds ??= new List<string>();
                    snapshot.ClaimedNodeKeys ??= new List<string>();
                    if (snapshot.ActiveRun == null && !string.IsNullOrEmpty(snapshot.CurrentId) && snapshot.Runs.TryGetValue(snapshot.CurrentId, out var active))
                    {
                        snapshot.ActiveRun = active;
                    }
                    return snapshot;
                }
                catch
                {
                    return new OfflineRoguelikeStateSnapshot();
                }
            }
        }

        public string GetFullPath(string fileName)
        {
            return Path.Combine(BaseDirectory, fileName);
        }

        public static int ClampNonNegative(int value)
        {
            return value < 0 ? 0 : value;
        }

        private void EnsureFile(string fileName, Func<string> defaultFactory)
        {
            var fullPath = GetFullPath(fileName);
            if (!File.Exists(fullPath))
            {
                WriteAtomic(fullPath, defaultFactory());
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

            // Starter buildings matching BuildingConfig.json (BD-XX) + valid ItemSets & BuildingProperty JSON.
            // Keeps bld-002 on "-2,1" for OfflineFoundationTests compatibility.
            AddStarterBuilding(state, "bld-000", "BD-14", "Civic Centre", "0,0", now, new List<string> { "feature" }, BuildSimpleRecipeProperties("R-01", 5000));
            AddStarterBuilding(state, "bld-001", "BD-01", "Coal Mine", "-4,1", now, new List<string> { "mining" }, BuildSimpleRecipeProperties("R-05", 1000));
            AddStarterBuilding(state, "bld-002", "BD-02", "Gold Mine", "-2,1", now, new List<string> { "mining" }, BuildSimpleRecipeProperties("R-01", 2000));
            AddStarterBuilding(state, "bld-003", "BD-03", "Wealth Flow", "0,1", now, new List<string> { "mining" }, BuildSimpleRecipeProperties("R-04", 1000));
            AddStarterBuilding(state, "bld-004", "BD-05", "Stone Mine", "2,1", now, new List<string> { "mining" }, BuildSimpleRecipeProperties("R-06", 1000));
            AddStarterBuilding(state, "bld-005", "BD-06", "Lumber Mill", "-4,-1", now, new List<string> { "mining" }, BuildSimpleRecipeProperties("R-03", 1000));
            AddStarterBuilding(state, "bld-006", "BD-08", "Sacrificial Altar", "-2,-1", now, new List<string> { "produce", "feature" }, BuildSacrificialAltarProperties());
            AddStarterBuilding(state, "bld-007", "BD-10", "Steel Manufacture", "0,-1", now, new List<string> { "produce", "feature" }, BuildSimpleRecipeProperties("R-11", 99, "R-05", 10, "R-01", 10));
            AddStarterBuilding(state, "bld-008", "BD-11", "Artwork Construction", "2,-1", now, new List<string> { "feature" }, BuildArtworkConstructionProperties());
            // Unplaced duplicates ready for BuildingSelectModal placement & BuildingMergeSection merging
            AddStarterBuilding(state, "bld-009", "BD-02", "Gold Mine", string.Empty, now, new List<string> { "mining" }, BuildSimpleRecipeProperties("R-01", 2000));
            AddStarterBuilding(state, "bld-010", "BD-02", "Gold Mine", string.Empty, now, new List<string> { "mining" }, BuildSimpleRecipeProperties("R-01", 2000));

            // Starter gear levels
            state.GearLevels.Add(new RpcGearLevel { Id = "unit-001", GearId = "E-01", Level = 1, UpgradeTime = now });
            state.GearLevels.Add(new RpcGearLevel { Id = "unit-002", GearId = "E-02", Level = 1, UpgradeTime = now });

            // Seed offline Tower Climb ladder (ranks 1..4 bots + owner rank 5)
            state.TowerOwnerMetadata = BuildDefaultOwnerTowerMetadata();
            state.TowerEntries = BuildSeededTowerEntries();

            return state;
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
                Slots = new List<string> { "-4,1", "-2,1", "0,1", "2,1", "-4,-1", "-2,-1", "0,-1", "2,-1" }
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
                    var slots = level1["slots"]?.ToObject<List<string>>();
                    if (locs != null && locs.Count > 0) castle.Locations = locs;
                    if (slots != null && slots.Count > 0) castle.Slots = slots;
                }
            }
            catch
            {
                // Keep defaults
            }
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
        }

        private string ReadValidJsonOrRecover(string fullPath, string fileName)
        {
            try
            {
                var content = File.ReadAllText(fullPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(content))
                {
                    BackupCorruptFile(fullPath);
                    var fallback = GetFallbackJsonForFile(fileName);
                    if (fallback != null) WriteAtomic(fullPath, fallback);
                    return fallback;
                }
                JToken.Parse(content);
                return content;
            }
            catch (Exception e)
            {
                Debug.Log($"[OfflineStorageRepository] Corrupt JSON detected in {fileName}: {e.Message}");
                BackupCorruptFile(fullPath);
                var fallback = GetFallbackJsonForFile(fileName);
                if (fallback != null) WriteAtomic(fullPath, fallback);
                return fallback;
            }
        }

        private string GetFallbackJsonForFile(string fileName)
        {
            if (fileName == PrivateStorageFile) return BuildDefaultPrivateStorageJson();
            if (fileName == BackendStateFile) return JsonConvert.SerializeObject(CreateDefaultBackendState(), Formatting.Indented);
            return "{}";
        }

        private static void BackupCorruptFile(string fullPath)
        {
            try
            {
                if (!File.Exists(fullPath)) return;
                var backupPath = fullPath + ".corrupt";
                if (File.Exists(backupPath)) File.Delete(backupPath);
                File.Move(fullPath, backupPath);
            }
            catch
            {
                // Best effort backup
            }
        }

        private static void ValidateJsonOrThrow(string json)
        {
            JToken.Parse(json);
        }

        private static void WriteAtomic(string fullPath, string content)
        {
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var tmpPath = fullPath + ".tmp";
            File.WriteAllText(tmpPath, content, new UTF8Encoding(false));

            if (File.Exists(fullPath))
            {
                try
                {
                    File.Replace(tmpPath, fullPath, null);
                }
                catch
                {
                    File.Delete(fullPath);
                    File.Move(tmpPath, fullPath);
                }
            }
            else
            {
                File.Move(tmpPath, fullPath);
            }
        }

        private static string ComputeVersion(string content)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(content ?? string.Empty));
                var sb = new StringBuilder(16);
                for (int i = 0; i < 8; i++)
                {
                    sb.Append(bytes[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static string SanitizeFilePart(string value)
        {
            if (string.IsNullOrEmpty(value)) return "default";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(value.Length);
            foreach (var ch in value)
            {
                sb.Append(Array.IndexOf(invalid, ch) >= 0 ? '_' : ch);
            }
            return sb.ToString();
        }

        internal static string TryLoadResourceText(string resourcePath)
        {
            try
            {
                var asset = Resources.Load<TextAsset>(resourcePath);
                return asset != null ? asset.text : null;
            }
            catch
            {
                // Safe outside Unity runtime (e.g. standalone unit tests)
                return null;
            }
        }
    }
}
