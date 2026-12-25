using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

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
            Slots = new List<string>()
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

        private static readonly object _instancesLock = new object();
        private static readonly Dictionary<string, object> _fileWriteLocks =
            new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<WeakReference<OfflineStorageRepository>> _instances =
            new List<WeakReference<OfflineStorageRepository>>();
        private static bool _lifecycleHooksRegistered;

        private sealed class PendingStateFlush
        {
            public OfflineBackendState Snapshot;
            public bool WriteRoguelike;
            public bool WriteTower;
            public bool WriteWave;
            public long Sequence;
        }

        private sealed class PendingStorageWrite
        {
            public string FileName;
            public string FullPath;
            public string Collection;
            public string Key;
            public string Content;
            public long Sequence;
        }

        private readonly object _lock = new object();
        private readonly object _flushLock = new object();
        private readonly object _diskWriteLock = new object();
        private readonly Dictionary<string, string> _versions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, PendingStorageWrite> _pendingStorageWrites =
            new Dictionary<string, PendingStorageWrite>(StringComparer.OrdinalIgnoreCase);
        private OfflineBackendState _cachedState;
        private bool _hasCachedState;
        private bool _cachedStateExists;
        private long _cachedStateWriteTicks;
        private long _cachedStateLength;
        private bool _hasUnflushedState;
        private PendingStateFlush _pendingStateFlush;
        private long _stateFlushSequence;
        private long _storageWriteSequence;
        private Task _flushWorkerTask;
        private string _lastRoguelikeSignature;
        private string _lastTowerSignature;
        private string _lastWaveSignature;

        /// <summary>
        /// When true, SaveState and non-backend WriteStorage calls update the in-memory state immediately
        /// and flush JSON atomically on a background thread. Enabled automatically during PlayMode/builds.
        /// </summary>
        public bool EnableAsyncFlush { get; set; }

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
            EnableAsyncFlush = SafeIsApplicationPlaying();
            FlushPendingWritesForDirectory(BaseDirectory);
            Directory.CreateDirectory(BaseDirectory);
            SeedDefaultsIfMissing();
            RegisterInstance(this);
        }

        public static void FlushPendingWritesForDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) return;
            string normalizedTarget;
            try
            {
                normalizedTarget = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return;
            }

            List<OfflineStorageRepository> matching = null;
            lock (_instancesLock)
            {
                for (int i = _instances.Count - 1; i >= 0; i--)
                {
                    if (_instances[i].TryGetTarget(out var inst) && inst != null)
                    {
                        try
                        {
                            var norm = Path.GetFullPath(inst.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                            if (string.Equals(norm, normalizedTarget, StringComparison.OrdinalIgnoreCase))
                            {
                                (matching ??= new List<OfflineStorageRepository>()).Add(inst);
                            }
                        }
                        catch
                        {
                            // Ignore malformed paths.
                        }
                    }
                    else
                    {
                        _instances.RemoveAt(i);
                    }
                }
            }

            if (matching == null) return;
            for (int i = 0; i < matching.Count; i++)
            {
                try
                {
                    matching[i].FlushPendingWrites();
                }
                catch (Exception e)
                {
                    SafeLogWarning($"[OfflineStorageRepository] FlushPendingWritesForDirectory error: {e.Message}");
                }
            }
        }

        private static bool SafeIsApplicationPlaying()
        {
            try
            {
                return Application.isPlaying;
            }
            catch
            {
                return false;
            }
        }

        private static void RegisterInstance(OfflineStorageRepository instance)
        {
            lock (_instancesLock)
            {
                RegisterLifecycleHooksLocked();
                for (int i = _instances.Count - 1; i >= 0; i--)
                {
                    if (!_instances[i].TryGetTarget(out _))
                    {
                        _instances.RemoveAt(i);
                    }
                }
                _instances.Add(new WeakReference<OfflineStorageRepository>(instance));
            }
        }

        private static void RegisterLifecycleHooksLocked()
        {
            if (_lifecycleHooksRegistered) return;
            _lifecycleHooksRegistered = true;

            try
            {
                Application.quitting += FlushAllPendingWrites;
            }
            catch
            {
                // Safe outside Unity runtime
            }

            try
            {
                AppDomain.CurrentDomain.ProcessExit += (_, __) => FlushAllPendingWrites();
            }
            catch
            {
                // Best effort process exit flush
            }

#if UNITY_EDITOR
            try
            {
                EditorApplication.playModeStateChanged += state =>
                {
                    if (state == PlayModeStateChange.ExitingPlayMode)
                    {
                        FlushAllPendingWrites();
                    }
                };
            }
            catch
            {
                // Best effort editor playmode exit flush
            }
#endif
        }

        public static void FlushAllPendingWrites()
        {
            List<OfflineStorageRepository> live;
            lock (_instancesLock)
            {
                live = new List<OfflineStorageRepository>(_instances.Count);
                for (int i = _instances.Count - 1; i >= 0; i--)
                {
                    if (_instances[i].TryGetTarget(out var target))
                    {
                        live.Add(target);
                    }
                    else
                    {
                        _instances.RemoveAt(i);
                    }
                }
            }

            for (int i = 0; i < live.Count; i++)
            {
                try
                {
                    live[i].FlushPendingWrites();
                }
                catch (Exception e)
                {
                    try
                    {
                        Debug.LogWarning($"[OfflineStorageRepository] FlushAllPendingWrites error: {e.Message}");
                    }
                    catch
                    {
                        // Ignore outside Unity runtime
                    }
                }
            }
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
                lock (_flushLock)
                {
                    if (_pendingStorageWrites.TryGetValue(fileName, out var pending))
                    {
                        return new OfflineStorageRecord
                        {
                            Collection = collection ?? string.Empty,
                            Key = key ?? string.Empty,
                            UserId = string.IsNullOrEmpty(userId) ? OfflineAuthProvider.DefaultUserId : userId,
                            Value = pending.Content,
                            Version = $"pending-{pending.Sequence}"
                        };
                    }
                }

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

            var isBackendStateFile = string.Equals(fileName, BackendStateFile, StringComparison.OrdinalIgnoreCase);
            if (isBackendStateFile)
            {
                FlushPendingWrites();
                lock (_lock)
                {
                    lock (_diskWriteLock)
                    {
                        WriteAtomic(GetFullPath(fileName), safeJson);
                    }
                    InvalidateBackendStateCache();
                    _hasUnflushedState = false;
                    _lastRoguelikeSignature = null;
                    _lastTowerSignature = null;
                    _lastWaveSignature = null;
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

            if (EnableAsyncFlush)
            {
                long seq;
                lock (_flushLock)
                {
                    seq = ++_storageWriteSequence;
                    _pendingStorageWrites[fileName] = new PendingStorageWrite
                    {
                        FileName = fileName,
                        FullPath = GetFullPath(fileName),
                        Collection = collection ?? string.Empty,
                        Key = key ?? string.Empty,
                        Content = safeJson,
                        Sequence = seq
                    };
                    EnsureFlushWorkerStarted_Locked();
                }

                var pendingVersion = $"pending-{seq}";
                lock (_lock)
                {
                    _versions[$"{collection}/{key}"] = pendingVersion;
                }

                return new OfflineStorageRecord
                {
                    Collection = collection ?? string.Empty,
                    Key = key ?? string.Empty,
                    UserId = string.IsNullOrEmpty(userId) ? OfflineAuthProvider.DefaultUserId : userId,
                    Value = safeJson,
                    Version = pendingVersion
                };
            }

            lock (_lock)
            {
                lock (_diskWriteLock)
                {
                    WriteAtomic(GetFullPath(fileName), safeJson);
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

            FlushPendingWrites();

            lock (_lock)
            {
                lock (_flushLock)
                {
                    _pendingStorageWrites.Remove(fileName);
                }
                var fullPath = GetFullPath(fileName);
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
                if (string.Equals(fileName, BackendStateFile, StringComparison.OrdinalIgnoreCase))
                {
                    InvalidateBackendStateCache();
                    _hasUnflushedState = false;
                    _lastRoguelikeSignature = null;
                    _lastTowerSignature = null;
                    _lastWaveSignature = null;
                }
                _versions.Remove($"{collection}/{key}");
            }
        }

        public void ResetAllToFreshDefaults()
        {
            FlushPendingWrites();

            lock (_lock)
            {
                lock (_flushLock)
                {
                    _pendingStorageWrites.Clear();
                    _pendingStateFlush = null;
                }

                _versions.Clear();
                InvalidateBackendStateCache();
                _hasUnflushedState = false;
                _lastRoguelikeSignature = null;
                _lastTowerSignature = null;
                _lastWaveSignature = null;

                if (!string.IsNullOrEmpty(BaseDirectory) && Directory.Exists(BaseDirectory))
                {
                    var patterns = new[] { "*.json", "*.tmp", "*.bak" };
                    for (var p = 0; p < patterns.Length; p++)
                    {
                        string[] files;
                        try
                        {
                            files = Directory.GetFiles(BaseDirectory, patterns[p]);
                        }
                        catch
                        {
                            continue;
                        }

                        for (var i = 0; i < files.Length; i++)
                        {
                            try
                            {
                                File.Delete(files[i]);
                            }
                            catch (Exception ex)
                            {
                                SafeLogWarning($"[OfflineStorageRepository] Failed to delete '{files[i]}': {ex.Message}");
                            }
                        }
                    }
                }
            }

            SeedDefaultsIfMissing();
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
                if (_hasCachedState && _cachedState != null && _hasUnflushedState)
                {
                    return CloneBackendState(_cachedState);
                }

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
                                _hasUnflushedState = false;
                                CaptureSliceSignaturesLocked(parsed);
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
                var freshJson = JsonConvert.SerializeObject(fresh, Formatting.None);
                lock (_diskWriteLock)
                {
                    WriteAtomic(fullPath, freshJson);
                }
                _versions["offline/state"] = ComputeVersion(freshJson);
                UpdateCachedBackendState(fresh, fullPath);
                _hasUnflushedState = false;
                CaptureSliceSignaturesLocked(fresh);
                return CloneBackendState(fresh);
            }
        }

        public void SaveState(OfflineBackendState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            lock (_lock)
            {
                NormalizeState(state);

                var hasRoguelikeData = HasRoguelikeData(state);
                var hasTowerData = state.TowerEntries.Count > 0 || !string.IsNullOrEmpty(state.TowerOwnerMetadata);
                var rlSig = ComputeRoguelikeSignature(state);
                var towerSig = ComputeTowerSignature(state);
                var waveSig = ComputeWaveSignature(state);

                var writeRoguelike = hasRoguelikeData &&
                    (!string.Equals(rlSig, _lastRoguelikeSignature, StringComparison.Ordinal) ||
                     !File.Exists(GetFullPath(RoguelikeStateFile)));
                var writeTower = hasTowerData &&
                    (!string.Equals(towerSig, _lastTowerSignature, StringComparison.Ordinal) ||
                     !File.Exists(GetFullPath(TowerStateFile)));
                var writeWave = !string.Equals(waveSig, _lastWaveSignature, StringComparison.Ordinal) ||
                    !File.Exists(GetFullPath(WaveStateFile));

                _lastRoguelikeSignature = rlSig;
                _lastTowerSignature = towerSig;
                _lastWaveSignature = waveSig;

                var cachedClone = CloneBackendState(state);
                var fullPath = GetFullPath(BackendStateFile);

                if (!EnableAsyncFlush)
                {
                    var written = WriteBackendStateToDisk(cachedClone, writeRoguelike, writeTower, writeWave, out var rlJson);
                    if (written != null)
                    {
                        _versions["offline/state"] = ComputeVersion(written);
                    }
                    if (rlJson != null)
                    {
                        _versions["roguelike/state"] = ComputeVersion(rlJson);
                    }
                    UpdateCachedBackendState(cachedClone, fullPath);
                    _hasUnflushedState = false;
                    return;
                }

                _cachedState = cachedClone;
                _hasCachedState = true;
                _hasUnflushedState = true;

                var flushSnapshot = CloneBackendState(cachedClone);
                lock (_flushLock)
                {
                    var seq = ++_stateFlushSequence;
                    if (_pendingStateFlush == null)
                    {
                        _pendingStateFlush = new PendingStateFlush
                        {
                            Snapshot = flushSnapshot,
                            WriteRoguelike = writeRoguelike,
                            WriteTower = writeTower,
                            WriteWave = writeWave,
                            Sequence = seq
                        };
                    }
                    else
                    {
                        _pendingStateFlush.Snapshot = flushSnapshot;
                        _pendingStateFlush.WriteRoguelike |= writeRoguelike;
                        _pendingStateFlush.WriteTower |= writeTower;
                        _pendingStateFlush.WriteWave |= writeWave;
                        _pendingStateFlush.Sequence = seq;
                    }
                    EnsureFlushWorkerStarted_Locked();
                }
            }
        }

        public void FlushPendingWrites()
        {
            Task worker;
            lock (_flushLock)
            {
                worker = _flushWorkerTask;
            }

            if (worker != null && !worker.IsCompleted)
            {
                try
                {
                    worker.GetAwaiter().GetResult();
                }
                catch (Exception e)
                {
                    SafeLogWarning($"[OfflineStorageRepository] Background flush wait warning: {e.Message}");
                }
            }

            FlushWorkerLoop();
        }

        private void EnsureFlushWorkerStarted_Locked()
        {
            if (_flushWorkerTask != null && !_flushWorkerTask.IsCompleted) return;
            _flushWorkerTask = Task.Run(FlushWorkerLoop);
        }

        private void FlushWorkerLoop()
        {
            while (true)
            {
                PendingStateFlush stateJob = null;
                PendingStorageWrite storageJob = null;

                lock (_flushLock)
                {
                    if (_pendingStateFlush != null)
                    {
                        stateJob = _pendingStateFlush;
                        _pendingStateFlush = null;
                    }
                    else if (_pendingStorageWrites.Count > 0)
                    {
                        foreach (var kv in _pendingStorageWrites)
                        {
                            storageJob = kv.Value;
                            break;
                        }
                    }
                    else
                    {
                        return;
                    }
                }

                if (stateJob != null)
                {
                    try
                    {
                        var backendJson = WriteBackendStateToDisk(
                            stateJob.Snapshot,
                            stateJob.WriteRoguelike,
                            stateJob.WriteTower,
                            stateJob.WriteWave,
                            out var rlJson);

                        var fullPath = GetFullPath(BackendStateFile);
                        var backendVersion = backendJson != null ? ComputeVersion(backendJson) : null;
                        var rlVersion = rlJson != null ? ComputeVersion(rlJson) : null;

                        lock (_lock)
                        {
                            if (backendVersion != null) _versions["offline/state"] = backendVersion;
                            if (rlVersion != null) _versions["roguelike/state"] = rlVersion;

                            lock (_flushLock)
                            {
                                if (_pendingStateFlush == null && stateJob.Sequence == _stateFlushSequence)
                                {
                                    RefreshCachedMetaLocked(fullPath);
                                    _hasUnflushedState = false;
                                }
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        SafeLogWarning($"[OfflineStorageRepository] Async SaveState flush failed: {e.Message}");
                    }
                }
                else if (storageJob != null)
                {
                    try
                    {
                        lock (_diskWriteLock)
                        {
                            WriteAtomic(storageJob.FullPath, storageJob.Content);
                        }
                        var version = ComputeVersion(storageJob.Content);
                        lock (_lock)
                        {
                            _versions[$"{storageJob.Collection}/{storageJob.Key}"] = version;
                        }
                    }
                    catch (Exception e)
                    {
                        SafeLogWarning($"[OfflineStorageRepository] Async WriteStorage({storageJob.FileName}) failed: {e.Message}");
                    }
                    finally
                    {
                        lock (_flushLock)
                        {
                            if (_pendingStorageWrites.TryGetValue(storageJob.FileName, out var current) &&
                                current.Sequence == storageJob.Sequence)
                            {
                                _pendingStorageWrites.Remove(storageJob.FileName);
                            }
                        }
                    }
                }
            }
        }

        private string WriteBackendStateToDisk(
            OfflineBackendState state,
            bool writeRoguelike,
            bool writeTower,
            bool writeWave,
            out string rlJsonOut)
        {
            rlJsonOut = null;
            var fullPath = GetFullPath(BackendStateFile);
            var json = JsonConvert.SerializeObject(state, Formatting.None);
            lock (_diskWriteLock)
            {
                WriteAtomic(fullPath, json);

                if (writeRoguelike && HasRoguelikeData(state))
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
                    rlJsonOut = JsonConvert.SerializeObject(snapshot, Formatting.None);
                    WriteAtomic(GetFullPath(RoguelikeStateFile), rlJsonOut);
                }

                if (writeTower && (state.TowerEntries.Count > 0 || !string.IsNullOrEmpty(state.TowerOwnerMetadata)))
                {
                    WriteAtomic(GetFullPath(TowerStateFile), JsonConvert.SerializeObject(new
                    {
                        ownerMetadata = state.TowerOwnerMetadata,
                        entries = state.TowerEntries
                    }, Formatting.None));
                }

                if (writeWave)
                {
                    WriteAtomic(GetFullPath(WaveStateFile), JsonConvert.SerializeObject(new
                    {
                        waveDefenseTickets = state.WaveDefenseTickets,
                        lightFuelTickets = state.LightFuelTickets,
                        maxWaveDefense = state.MaxWaveDefense,
                        goodBuffId = state.ActiveWaveGoodId,
                        badBuffId = state.ActiveWaveBadId,
                        date = state.ActiveWaveDate,
                        resetDate = state.LastTicketResetDate
                    }, Formatting.None));
                }
            }
            return json;
        }

        private void CaptureSliceSignaturesLocked(OfflineBackendState state)
        {
            _lastRoguelikeSignature = ComputeRoguelikeSignature(state);
            _lastTowerSignature = ComputeTowerSignature(state);
            _lastWaveSignature = ComputeWaveSignature(state);
        }

        private static bool HasRoguelikeData(OfflineBackendState state)
        {
            return state.RoguelikeMaps.Count > 0 ||
                   state.RoguelikeRuns.Count > 0 ||
                   state.ClaimedRoguelikeNodes.Count > 0 ||
                   !string.IsNullOrEmpty(state.CurrentRoguelikeId);
        }

        private static string ComputeRoguelikeSignature(OfflineBackendState state)
        {
            long mapMetaLen = 0;
            if (state.RoguelikeMaps != null)
            {
                foreach (var kv in state.RoguelikeMaps)
                {
                    if (kv.Value == null) continue;
                    mapMetaLen += (kv.Value.MetaData?.Length ?? 0) + (kv.Value.MapData?.Length ?? 0);
                }
            }

            string activeSummary = string.Empty;
            if (!string.IsNullOrEmpty(state.CurrentRoguelikeId) &&
                state.RoguelikeRuns != null &&
                state.RoguelikeRuns.TryGetValue(state.CurrentRoguelikeId, out var run) &&
                run != null)
            {
                activeSummary = $"{run.UpdatedAt}|{run.Status}|{run.CurrentNodeId}|{run.ClaimedNodeIds?.Count ?? 0}|{run.Relics?.Count ?? 0}|{run.Runes?.Count ?? 0}|{run.Obol}|{run.LightFuel}|{run.BossDefeated}|{run.Ended}|{run.Victory}|{run.EndRewardClaimed}";
            }

            return $"{state.CurrentRoguelikeId}|{state.RoguelikeMaps?.Count ?? 0}|{state.RoguelikeRuns?.Count ?? 0}|{state.ClaimedRoguelikeNodes?.Count ?? 0}|{mapMetaLen}|{activeSummary}";
        }

        private static string ComputeTowerSignature(OfflineBackendState state)
        {
            long rankSum = 0;
            long metaLen = 0;
            if (state.TowerEntries != null)
            {
                for (int i = 0; i < state.TowerEntries.Count; i++)
                {
                    var e = state.TowerEntries[i];
                    if (e == null) continue;
                    rankSum += e.Rank;
                    metaLen += e.Metadata?.Length ?? 0;
                }
            }
            return $"{state.TowerOwnerMetadata}|{state.TowerEntries?.Count ?? 0}|{rankSum}|{metaLen}";
        }

        private static string ComputeWaveSignature(OfflineBackendState state)
        {
            return $"{state.WaveDefenseTickets}|{state.LightFuelTickets}|{state.MaxWaveDefense}|{state.ActiveWaveGoodId}|{state.ActiveWaveBadId}|{state.ActiveWaveDate}|{state.LastTicketResetDate}";
        }

        private static void SafeLogWarning(string message)
        {
            try
            {
                Debug.LogWarning(message);
            }
            catch
            {
                // Safe outside Unity runtime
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

        private void RefreshCachedMetaLocked(string fullPath)
        {
            GetFileMeta(fullPath, out var exists, out var writeTicks, out var length);
            _cachedStateExists = exists;
            _cachedStateWriteTicks = writeTicks;
            _cachedStateLength = length;
            _hasCachedState = exists && _cachedState != null;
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

        private static object GetFileWriteLock(string fullPath)
        {
            var normalized = Path.GetFullPath(fullPath);
            lock (_fileWriteLocks)
            {
                if (!_fileWriteLocks.TryGetValue(normalized, out var gate))
                {
                    gate = new object();
                    _fileWriteLocks[normalized] = gate;
                }
                return gate;
            }
        }

        private static void WriteAtomic(string fullPath, string content)
        {
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var gate = GetFileWriteLock(fullPath);
            lock (gate)
            {
                var tmpPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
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
                finally
                {
                    if (File.Exists(tmpPath))
                    {
                        try
                        {
                            File.Delete(tmpPath);
                        }
                        catch
                        {
                            // Best-effort temp cleanup.
                        }
                    }
                }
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
