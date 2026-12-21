using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaremSeeker.Core.State
{
    /// <summary>
    /// Centralized pure-C# coordinator for game flow transitions, domain invalidation notifications,
    /// and strictly read-only snapshots of persisted offline state.
    /// </summary>
    public sealed class GameStateManager
    {
        private const string GoldResourceId = "R-01";
        private const string CrystalResourceId = "R-02";
        private const string KeyResourceId = "R-31";

        private static readonly Lazy<GameStateManager> _instance =
            new Lazy<GameStateManager>(() => new GameStateManager());

        public static GameStateManager Instance => _instance.Value;

        private readonly object _lock = new object();
        private readonly Dictionary<string, int> _domainChangeCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private GameStateSnapshot _lastSnapshot;
        private DateTime? _lastDomainEventUtc;

        public GameFlowStateMachine Flow { get; }

        public GameStateSnapshot LastSnapshot
        {
            get
            {
                lock (_lock)
                {
                    return _lastSnapshot;
                }
            }
        }

        public DateTime? LastDomainEventUtc
        {
            get
            {
                lock (_lock)
                {
                    return _lastDomainEventUtc;
                }
            }
        }

        public IReadOnlyDictionary<string, int> DomainChangeCounts
        {
            get
            {
                lock (_lock)
                {
                    return new ReadOnlyDictionary<string, int>(
                        new Dictionary<string, int>(_domainChangeCounts, StringComparer.OrdinalIgnoreCase));
                }
            }
        }

        public event Action<GameFlowTransition> OnFlowChanged;
        public event Action<string, string> OnDomainChanged;
        public event Action<GameStateSnapshot> OnSnapshotCaptured;

        public GameStateManager()
        {
            Flow = new GameFlowStateMachine();
            Flow.OnPhaseChanged += HandleFlowPhaseChanged;
        }

        public void NotifyDomainChanged(string domain, string reason = null)
        {
            var normalizedDomain = string.IsNullOrWhiteSpace(domain) ? "unknown" : domain.Trim();
            var normalizedReason = reason ?? string.Empty;
            Action<string, string> handler;

            lock (_lock)
            {
                _domainChangeCounts.TryGetValue(normalizedDomain, out var count);
                _domainChangeCounts[normalizedDomain] = count + 1;
                _lastDomainEventUtc = DateTime.UtcNow;
                handler = OnDomainChanged;
            }

            handler?.Invoke(normalizedDomain, normalizedReason);
        }

        /// <summary>
        /// Reads offline_state.json, campaign_data.json, and roguelike_state.json strictly read-only
        /// without creating, healing, backing up, or mutating any file on disk.
        /// </summary>
        public GameStateSnapshot CaptureSnapshot(OfflineStorageRepository repo)
        {
            if (repo == null)
            {
                throw new ArgumentNullException(nameof(repo));
            }

            var backendState = TryReadBackendState(repo);
            var economy = BuildEconomySlice(backendState);
            var roster = BuildRosterSlice(backendState);
            var baseSlice = BuildBaseSlice(backendState);
            var modes = BuildModesSlice(backendState);
            var campaign = ReadCampaignSlice(repo);
            var roguelike = ReadRoguelikeSlice(repo);

            var snapshot = new GameStateSnapshot(
                DateTime.UtcNow,
                economy,
                roster,
                baseSlice,
                campaign,
                roguelike,
                modes);

            Action<GameStateSnapshot> handler;
            lock (_lock)
            {
                _lastSnapshot = snapshot;
                handler = OnSnapshotCaptured;
            }

            handler?.Invoke(snapshot);
            return snapshot;
        }

        public void ResetForTest()
        {
            Flow.Reset();
            lock (_lock)
            {
                _domainChangeCounts.Clear();
                _lastDomainEventUtc = null;
                _lastSnapshot = null;
            }
        }

        private void HandleFlowPhaseChanged(GameFlowTransition transition)
        {
            OnFlowChanged?.Invoke(transition);
        }

        private static string TryReadFileText(OfflineStorageRepository repo, string collection, string key)
        {
            var fileName = repo.ResolveFileName(collection, key);
            if (string.IsNullOrEmpty(fileName))
            {
                return null;
            }

            var fullPath = repo.GetFullPath(fileName);
            try
            {
                if (!File.Exists(fullPath))
                {
                    return null;
                }

                var raw = File.ReadAllText(fullPath, Encoding.UTF8);
                return string.IsNullOrWhiteSpace(raw) ? null : raw;
            }
            catch
            {
                return null;
            }
        }

        private static OfflineBackendState TryReadBackendState(OfflineStorageRepository repo)
        {
            var raw = TryReadFileText(repo, "offline", "state");
            if (raw == null)
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<OfflineBackendState>(raw);
            }
            catch
            {
                return null;
            }
        }

        private static EconomyStateSlice BuildEconomySlice(OfflineBackendState state)
        {
            if (state == null || state.Resources == null)
            {
                return EconomyStateSlice.Empty;
            }

            int gold = 0;
            int crystal = 0;
            int keyCount = 0;
            int totalEntries = 0;

            foreach (var resource in state.Resources)
            {
                if (resource == null)
                {
                    continue;
                }

                totalEntries++;
                var count = Math.Max(0, resource.Count);
                if (string.Equals(resource.ResourceId, GoldResourceId, StringComparison.OrdinalIgnoreCase))
                {
                    gold += count;
                }
                else if (string.Equals(resource.ResourceId, CrystalResourceId, StringComparison.OrdinalIgnoreCase))
                {
                    crystal += count;
                }
                else if (string.Equals(resource.ResourceId, KeyResourceId, StringComparison.OrdinalIgnoreCase))
                {
                    keyCount += count;
                }
            }

            return new EconomyStateSlice(gold, crystal, keyCount, totalEntries);
        }

        private static RosterStateSlice BuildRosterSlice(OfflineBackendState state)
        {
            if (state == null)
            {
                return RosterStateSlice.Empty;
            }

            int unitCount = 0;
            int cardCount = 0;
            if (state.Resources != null)
            {
                foreach (var resource in state.Resources)
                {
                    if (resource == null)
                    {
                        continue;
                    }

                    if (string.Equals(resource.Category, "unit", StringComparison.OrdinalIgnoreCase))
                    {
                        unitCount++;
                    }
                    else if (string.Equals(resource.Category, "card", StringComparison.OrdinalIgnoreCase))
                    {
                        cardCount++;
                    }
                }
            }

            int gearCount = 0;
            if (state.GearLevels != null)
            {
                foreach (var gear in state.GearLevels)
                {
                    if (gear != null)
                    {
                        gearCount++;
                    }
                }
            }

            int deckAssignedCount = 0;
            if (state.UnitCards != null)
            {
                foreach (var pair in state.UnitCards)
                {
                    if (pair.Value == null)
                    {
                        continue;
                    }

                    foreach (var cardId in pair.Value)
                    {
                        if (!string.IsNullOrEmpty(cardId))
                        {
                            deckAssignedCount++;
                        }
                    }
                }
            }

            return new RosterStateSlice(unitCount, gearCount, cardCount, deckAssignedCount);
        }

        private static BaseStateSlice BuildBaseSlice(OfflineBackendState state)
        {
            if (state == null)
            {
                return BaseStateSlice.Empty;
            }

            int buildingCount = 0;
            int placedBuildingCount = 0;
            if (state.Resources != null)
            {
                foreach (var resource in state.Resources)
                {
                    if (resource == null)
                    {
                        continue;
                    }

                    if (!string.Equals(resource.Category, "building", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    buildingCount++;
                    if (!string.IsNullOrWhiteSpace(resource.Slot))
                    {
                        placedBuildingCount++;
                    }
                }
            }

            int civicCentreLevel = state.Castle != null ? Math.Max(0, state.Castle.Level) : 0;
            return new BaseStateSlice(buildingCount, placedBuildingCount, civicCentreLevel);
        }

        private static ModesStateSlice BuildModesSlice(OfflineBackendState state)
        {
            if (state == null)
            {
                return ModesStateSlice.Empty;
            }

            int maxWave = Math.Max(0, state.MaxWaveDefense);
            int tickets = Math.Max(0, state.WaveDefenseTickets);
            string ownerUserId = !string.IsNullOrEmpty(state.Profile?.UserId)
                ? state.Profile.UserId
                : OfflineAuthProvider.DefaultUserId;

            int towerEntryCount = 0;
            int towerOwnerRank = 0;
            if (state.TowerEntries != null)
            {
                foreach (var entry in state.TowerEntries)
                {
                    if (entry == null)
                    {
                        continue;
                    }

                    towerEntryCount++;
                    if (string.Equals(entry.UserId, ownerUserId, StringComparison.OrdinalIgnoreCase))
                    {
                        towerOwnerRank = (int)Math.Max(0L, entry.Rank);
                    }
                }
            }

            return new ModesStateSlice(maxWave, tickets, towerOwnerRank, towerEntryCount);
        }

        private static CampaignStateSlice ReadCampaignSlice(OfflineStorageRepository repo)
        {
            var raw = TryReadFileText(repo, "campaign", "data");
            if (raw == null)
            {
                return CampaignStateSlice.Empty;
            }

            try
            {
                var obj = JObject.Parse(raw);
                var currentMapId = obj["currentMapId"]?.ToString() ?? string.Empty;
                var currentStageIndex = obj["currentStageIndex"]?.Type == JTokenType.Integer
                    ? obj["currentStageIndex"].Value<int>()
                    : -1;

                var claimedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (obj["claimedRewards"] is JArray claimedArr)
                {
                    foreach (var token in claimedArr)
                    {
                        var key = token?.ToString();
                        if (!string.IsNullOrEmpty(key))
                        {
                            claimedSet.Add(key);
                        }
                    }
                }

                int clearedStageCount = 0;
                int totalStars = 0;
                if (obj["stages"] is JObject stagesObj)
                {
                    foreach (var prop in stagesObj.Properties())
                    {
                        if (string.IsNullOrEmpty(prop.Name) || prop.Value == null)
                        {
                            continue;
                        }

                        if (prop.Value is JObject stageObj)
                        {
                            var rawStars = stageObj["bestStars"]?.Type == JTokenType.Integer
                                ? stageObj["bestStars"].Value<int>()
                                : 0;
                            var stars = Math.Max(0, Math.Min(3, rawStars));
                            var cleared = (stageObj["cleared"]?.Type == JTokenType.Boolean && stageObj["cleared"].Value<bool>())
                                || stars > 0;
                            if (cleared)
                            {
                                clearedStageCount++;
                            }

                            totalStars += stars;
                        }
                        else if (prop.Value.Type == JTokenType.Integer)
                        {
                            var stars = Math.Max(0, Math.Min(3, prop.Value.Value<int>()));
                            if (stars > 0)
                            {
                                clearedStageCount++;
                            }

                            totalStars += stars;
                        }
                    }
                }

                return new CampaignStateSlice(
                    currentMapId,
                    currentStageIndex,
                    clearedStageCount,
                    totalStars,
                    claimedSet.Count);
            }
            catch
            {
                return CampaignStateSlice.Empty;
            }
        }

        private static RoguelikeStateSlice ReadRoguelikeSlice(OfflineStorageRepository repo)
        {
            var raw = TryReadFileText(repo, "roguelike", "state");
            if (raw == null)
            {
                return RoguelikeStateSlice.Empty;
            }

            try
            {
                var data = JsonConvert.DeserializeObject<OfflineRoguelikeStateSnapshot>(raw);
                if (data == null)
                {
                    return RoguelikeStateSlice.Empty;
                }

                var currentId = data.CurrentId ?? string.Empty;
                var activeRun = data.ActiveRun;
                if (activeRun == null && !string.IsNullOrEmpty(currentId) && data.Runs != null)
                {
                    data.Runs.TryGetValue(currentId, out activeRun);
                }

                var activeRunId = !string.IsNullOrEmpty(activeRun?.RunId)
                    ? activeRun.RunId
                    : currentId;
                var status = activeRun?.Status ?? string.Empty;
                var bossDefeated = activeRun?.BossDefeated ?? false;
                var ended = activeRun?.Ended ?? false;
                var victory = activeRun?.Victory ?? false;
                var relicsCount = activeRun?.Relics?.Count ?? 0;
                var runesCount = activeRun?.Runes?.Count ?? 0;

                int claimedNodeCount;
                if (activeRun?.ClaimedNodeIds != null && activeRun.ClaimedNodeIds.Count > 0)
                {
                    claimedNodeCount = activeRun.ClaimedNodeIds.Count;
                }
                else if (data.ClaimedNodeIds != null && data.ClaimedNodeIds.Count > 0)
                {
                    claimedNodeCount = data.ClaimedNodeIds.Count;
                }
                else
                {
                    claimedNodeCount = data.ClaimedNodeKeys?.Count ?? 0;
                }

                var totalRuns = data.Runs?.Count ?? 0;
                return new RoguelikeStateSlice(
                    activeRunId,
                    status,
                    bossDefeated,
                    ended,
                    victory,
                    relicsCount,
                    runesCount,
                    claimedNodeCount,
                    totalRuns);
            }
            catch
            {
                return RoguelikeStateSlice.Empty;
            }
        }
    }
}
