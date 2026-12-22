using System;
using System.Collections.Generic;
using System.IO;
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
        public string AvatarFrameUrl { get; set; } = string.Empty;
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

        // Local single-player progression (Daily Rewards, Quests, Achievements, Challenges, Hero Levels, Battle Pass)
        public List<RpcDailyReward> DailyRewardClaims { get; set; } = new List<RpcDailyReward>();
        public string LastDailyClaimDate { get; set; } = string.Empty;
        public int DailyLoginStreak { get; set; } = 0;
        public Dictionary<string, int> AchievementProgress { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> ClaimedAchievements { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> ActiveChallenges { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> ClaimedHeroLevels { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<BattlePass> BattlePasses { get; set; } = new List<BattlePass>();
        public string LastDailyQuestResetDate { get; set; } = string.Empty;
        public string LastWeeklyQuestResetKey { get; set; } = string.Empty;
        public int DailyResourcesCollected { get; set; } = 0;
        public int DailyEggsClaimed { get; set; } = 0;
        public int TotalEggsClaimed { get; set; } = 0;
        public int DailyGoldSpent { get; set; } = 0;
        public int TotalGoldSpent { get; set; } = 0;
        public int DailyGearUpgraded { get; set; } = 0;
        public int TotalGearUpgraded { get; set; } = 0;
        public int TotalRunesAcquired { get; set; } = 0;
        public int DailyCoalEarned { get; set; } = 0;
        public int DailyWaterEarned { get; set; } = 0;
        public int DailyStoneEarned { get; set; } = 0;
        public int DailyWoodEarned { get; set; } = 0;
    }

    /// <summary>
    /// Atomic JSON persistence layer under Application.persistentDataPath/OfflineSave/
    /// (or an injected directory for EditMode unit tests).
    /// </summary>
    public sealed partial class OfflineStorageRepository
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
        private OfflineBackendState _cachedState;
        private bool _hasCachedState;
        private bool _cachedStateExists;
        private long _cachedStateWriteTicks;
        private long _cachedStateLength;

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
                if (string.Equals(fileName, BackendStateFile, StringComparison.OrdinalIgnoreCase))
                {
                    InvalidateBackendStateCache();
                }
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
                if (string.Equals(fileName, BackendStateFile, StringComparison.OrdinalIgnoreCase))
                {
                    InvalidateBackendStateCache();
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
                GetFileMeta(fullPath, out var exists, out var writeTicks, out var length);

                if (_hasCachedState &&
                    _cachedState != null &&
                    exists &&
                    _cachedStateExists &&
                    _cachedStateWriteTicks == writeTicks &&
                    _cachedStateLength == length)
                {
                    return CloneBackendState(_cachedState);
                }

                if (exists)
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
                                _versions["offline/state"] = ComputeVersion(raw);
                                UpdateCachedBackendState(parsed, fullPath);
                                return CloneBackendState(parsed);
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
                NormalizeState(fresh);
                var freshJson = JsonConvert.SerializeObject(fresh, Formatting.Indented);
                WriteAtomic(fullPath, freshJson);
                _versions["offline/state"] = ComputeVersion(freshJson);
                UpdateCachedBackendState(fresh, fullPath);
                return CloneBackendState(fresh);
            }
        }

        public void SaveState(OfflineBackendState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            lock (_lock)
            {
                NormalizeState(state);
                var fullPath = GetFullPath(BackendStateFile);
                var json = JsonConvert.SerializeObject(state, Formatting.Indented);
                WriteAtomic(fullPath, json);
                _versions["offline/state"] = ComputeVersion(json);
                UpdateCachedBackendState(CloneBackendState(state), fullPath);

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

        public string GetFullPath(string fileName)
        {
            return Path.Combine(BaseDirectory, fileName);
        }

        public static int ClampNonNegative(int value)
        {
            return value < 0 ? 0 : value;
        }

        private static void GetFileMeta(string fullPath, out bool exists, out long writeTicks, out long length)
        {
            var info = new FileInfo(fullPath);
            exists = info.Exists;
            if (exists)
            {
                writeTicks = info.LastWriteTimeUtc.Ticks;
                length = info.Length;
            }
            else
            {
                writeTicks = 0;
                length = 0;
            }
        }

        private void UpdateCachedBackendState(OfflineBackendState stateToCache, string fullPath)
        {
            GetFileMeta(fullPath, out var exists, out var writeTicks, out var length);
            _cachedState = stateToCache;
            _cachedStateExists = exists;
            _cachedStateWriteTicks = writeTicks;
            _cachedStateLength = length;
            _hasCachedState = exists && stateToCache != null;
        }

        private void InvalidateBackendStateCache()
        {
            _cachedState = null;
            _hasCachedState = false;
            _cachedStateExists = false;
            _cachedStateWriteTicks = 0;
            _cachedStateLength = 0;
        }

        private static OfflineBackendState CloneBackendState(OfflineBackendState src)
        {
            if (src == null) return null;

            List<RpcResource> clonedResources = null;
            if (src.Resources != null)
            {
                clonedResources = new List<RpcResource>(src.Resources.Count);
                for (int i = 0; i < src.Resources.Count; i++)
                {
                    clonedResources.Add(OfflineRpcRouter.CloneResource(src.Resources[i]));
                }
            }

            List<RpcGearLevel> clonedGearLevels = null;
            if (src.GearLevels != null)
            {
                clonedGearLevels = new List<RpcGearLevel>(src.GearLevels.Count);
                for (int i = 0; i < src.GearLevels.Count; i++)
                {
                    var g = src.GearLevels[i];
                    clonedGearLevels.Add(g == null ? null : new RpcGearLevel
                    {
                        Id = g.Id,
                        GearId = g.GearId,
                        Level = g.Level,
                        UpgradeTime = g.UpgradeTime
                    });
                }
            }

            Dictionary<string, List<string>> clonedUnitCards = null;
            if (src.UnitCards != null)
            {
                clonedUnitCards = new Dictionary<string, List<string>>(src.UnitCards.Count, src.UnitCards.Comparer);
                foreach (var kv in src.UnitCards)
                {
                    clonedUnitCards[kv.Key] = kv.Value != null ? new List<string>(kv.Value) : null;
                }
            }

            List<RsMatch> clonedMatches = null;
            if (src.MatchHistory != null)
            {
                clonedMatches = new List<RsMatch>(src.MatchHistory.Count);
                for (int i = 0; i < src.MatchHistory.Count; i++)
                {
                    var m = src.MatchHistory[i];
                    clonedMatches.Add(m == null ? null : new RsMatch
                    {
                        UserId = m.UserId,
                        MatchId = m.MatchId,
                        OpponentId = m.OpponentId,
                        StatusCode = m.StatusCode,
                        StatusMsg = m.StatusMsg,
                        GameMode = m.GameMode,
                        Metadata = m.Metadata,
                        CreateTime = m.CreateTime
                    });
                }
            }

            Dictionary<string, RpcRoguelike> clonedMaps = null;
            if (src.RoguelikeMaps != null)
            {
                clonedMaps = new Dictionary<string, RpcRoguelike>(src.RoguelikeMaps.Count, src.RoguelikeMaps.Comparer);
                foreach (var kv in src.RoguelikeMaps)
                {
                    var map = kv.Value;
                    clonedMaps[kv.Key] = map == null ? null : new RpcRoguelike
                    {
                        Id = map.Id,
                        MapData = map.MapData,
                        MetaData = map.MetaData
                    };
                }
            }

            Dictionary<string, OfflineRoguelikeRunState> clonedRuns = null;
            if (src.RoguelikeRuns != null)
            {
                clonedRuns = new Dictionary<string, OfflineRoguelikeRunState>(src.RoguelikeRuns.Count, src.RoguelikeRuns.Comparer);
                foreach (var kv in src.RoguelikeRuns)
                {
                    var run = kv.Value;
                    clonedRuns[kv.Key] = run == null ? null : new OfflineRoguelikeRunState
                    {
                        RunId = run.RunId,
                        Status = run.Status,
                        CurrentMapPos = run.CurrentMapPos,
                        CurrentNodeId = run.CurrentNodeId,
                        UnitHps = run.UnitHps != null ? new Dictionary<string, float>(run.UnitHps, run.UnitHps.Comparer) : null,
                        Relics = run.Relics != null ? new List<string>(run.Relics) : null,
                        Runes = run.Runes != null ? new List<string>(run.Runes) : null,
                        Potions = run.Potions != null ? new List<string>(run.Potions) : null,
                        PassedNodeIds = run.PassedNodeIds != null ? new List<string>(run.PassedNodeIds) : null,
                        ClaimedNodeIds = run.ClaimedNodeIds != null ? new List<string>(run.ClaimedNodeIds) : null,
                        Obol = run.Obol,
                        LightFuel = run.LightFuel,
                        TurnPassed = run.TurnPassed,
                        BossDefeated = run.BossDefeated,
                        Ended = run.Ended,
                        Victory = run.Victory,
                        EndRewardClaimed = run.EndRewardClaimed,
                        StartedAt = run.StartedAt,
                        EndedAt = run.EndedAt,
                        UpdatedAt = run.UpdatedAt,
                        MapData = run.MapData,
                        MetaData = run.MetaData
                    };
                }
            }

            List<RpcTowerClimb> clonedTowerEntries = null;
            if (src.TowerEntries != null)
            {
                clonedTowerEntries = new List<RpcTowerClimb>(src.TowerEntries.Count);
                for (int i = 0; i < src.TowerEntries.Count; i++)
                {
                    var entry = src.TowerEntries[i];
                    clonedTowerEntries.Add(entry == null ? null : new RpcTowerClimb
                    {
                        UserId = entry.UserId,
                        Rank = entry.Rank,
                        Metadata = entry.Metadata
                    });
                }
            }

            List<RpcDailyReward> clonedDailyRewards = null;
            if (src.DailyRewardClaims != null)
            {
                clonedDailyRewards = new List<RpcDailyReward>(src.DailyRewardClaims.Count);
                for (int i = 0; i < src.DailyRewardClaims.Count; i++)
                {
                    var reward = src.DailyRewardClaims[i];
                    clonedDailyRewards.Add(reward == null ? null : new RpcDailyReward
                    {
                        Day = reward.Day,
                        CreateTime = reward.CreateTime
                    });
                }
            }

            List<BattlePass> clonedBattlePasses = null;
            if (src.BattlePasses != null)
            {
                clonedBattlePasses = new List<BattlePass>(src.BattlePasses.Count);
                for (int i = 0; i < src.BattlePasses.Count; i++)
                {
                    var bp = src.BattlePasses[i];
                    clonedBattlePasses.Add(bp == null ? null : new BattlePass
                    {
                        Id = bp.Id,
                        Name = bp.Name,
                        Description = bp.Description,
                        Level = bp.Level,
                        IsPremiumPlus = bp.IsPremiumPlus,
                        PremiumTime = bp.PremiumTime,
                        Properties = bp.Properties
                    });
                }
            }

            return new OfflineBackendState
            {
                Profile = src.Profile == null ? null : new OfflineProfileState
                {
                    UserId = src.Profile.UserId,
                    Username = src.Profile.Username,
                    DisplayName = src.Profile.DisplayName,
                    Email = src.Profile.Email,
                    AvatarUrl = src.Profile.AvatarUrl,
                    AvatarFrame = src.Profile.AvatarFrame,
                    AvatarFrameUrl = src.Profile.AvatarFrameUrl,
                    LangTag = src.Profile.LangTag
                },
                Hero = src.Hero == null ? null : new RpcHero
                {
                    Level = src.Hero.Level,
                    Xp = src.Hero.Xp,
                    NextXp = src.Hero.NextXp
                },
                Castle = OfflineRpcRouter.CloneCastle(src.Castle),
                Resources = clonedResources,
                GearLevels = clonedGearLevels,
                UnitCards = clonedUnitCards,
                MatchHistory = clonedMatches,
                ClaimedMatchRewards = src.ClaimedMatchRewards != null ? new HashSet<string>(src.ClaimedMatchRewards, src.ClaimedMatchRewards.Comparer) : null,
                ClaimedCampaignRewards = src.ClaimedCampaignRewards != null ? new HashSet<string>(src.ClaimedCampaignRewards, src.ClaimedCampaignRewards.Comparer) : null,
                ClaimedRoguelikeNodes = src.ClaimedRoguelikeNodes != null ? new HashSet<string>(src.ClaimedRoguelikeNodes, src.ClaimedRoguelikeNodes.Comparer) : null,
                WaveDefenseTickets = src.WaveDefenseTickets,
                LightFuelTickets = src.LightFuelTickets,
                MaxWaveDefense = src.MaxWaveDefense,
                MaxFuelRoguelike = src.MaxFuelRoguelike,
                TotalDaysUp = src.TotalDaysUp,
                NextSequenceId = src.NextSequenceId,
                LastTicketResetDate = src.LastTicketResetDate,
                CurrentRoguelikeId = src.CurrentRoguelikeId,
                RoguelikeMaps = clonedMaps,
                RoguelikeRuns = clonedRuns,
                TowerEntries = clonedTowerEntries,
                TowerOwnerMetadata = src.TowerOwnerMetadata,
                ActiveWaveGoodId = src.ActiveWaveGoodId,
                ActiveWaveBadId = src.ActiveWaveBadId,
                ActiveWaveDate = src.ActiveWaveDate,
                DailyRewardClaims = clonedDailyRewards,
                LastDailyClaimDate = src.LastDailyClaimDate,
                DailyLoginStreak = src.DailyLoginStreak,
                AchievementProgress = src.AchievementProgress != null ? new Dictionary<string, int>(src.AchievementProgress, src.AchievementProgress.Comparer) : null,
                ClaimedAchievements = src.ClaimedAchievements != null ? new Dictionary<string, string>(src.ClaimedAchievements, src.ClaimedAchievements.Comparer) : null,
                ActiveChallenges = src.ActiveChallenges != null ? new HashSet<string>(src.ActiveChallenges, src.ActiveChallenges.Comparer) : null,
                ClaimedHeroLevels = src.ClaimedHeroLevels != null ? new Dictionary<string, string>(src.ClaimedHeroLevels, src.ClaimedHeroLevels.Comparer) : null,
                BattlePasses = clonedBattlePasses,
                LastDailyQuestResetDate = src.LastDailyQuestResetDate,
                LastWeeklyQuestResetKey = src.LastWeeklyQuestResetKey,
                DailyResourcesCollected = src.DailyResourcesCollected,
                DailyEggsClaimed = src.DailyEggsClaimed,
                TotalEggsClaimed = src.TotalEggsClaimed,
                DailyGoldSpent = src.DailyGoldSpent,
                TotalGoldSpent = src.TotalGoldSpent,
                DailyGearUpgraded = src.DailyGearUpgraded,
                TotalGearUpgraded = src.TotalGearUpgraded,
                TotalRunesAcquired = src.TotalRunesAcquired,
                DailyCoalEarned = src.DailyCoalEarned,
                DailyWaterEarned = src.DailyWaterEarned,
                DailyStoneEarned = src.DailyStoneEarned,
                DailyWoodEarned = src.DailyWoodEarned
            };
        }

        private void EnsureFile(string fileName, Func<string> defaultFactory)
        {
            var fullPath = GetFullPath(fileName);
            if (!File.Exists(fullPath))
            {
                WriteAtomic(fullPath, defaultFactory());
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
