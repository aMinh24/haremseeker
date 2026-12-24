using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    /// <summary>
    /// Local offline implementation of all 85+ RuneSeeker RPC methods.
    /// Category A: real state persisted via OfflineStorageRepository + Resources/Jsons configs.
    /// Category B: safe offline stub responses recorded via OfflineNetworkGuard.RecordStubbed.
    /// Category C: online-only actions disabled offline and recorded via OfflineNetworkGuard.RecordBlocked.
    /// </summary>
    public sealed partial class OfflineRpcRouter
    {
        private readonly OfflineStorageRepository _storage;
        private readonly OfflineAuthProvider _auth;
        private readonly OfflineNetworkGuard _guard;
        private readonly Func<double> _randomDouble;
        private readonly object _lock = new object();

        public OfflineStorageRepository Storage => _storage;
        public OfflineAuthProvider Auth => _auth;
        public OfflineNetworkGuard Guard => _guard;
        public bool SuppressDirectDomainNotifications { get; set; } = false;

        public OfflineRpcRouter(
            OfflineStorageRepository storage,
            OfflineAuthProvider auth = null,
            OfflineNetworkGuard guard = null,
            Func<double> randomDouble = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _auth = auth ?? new OfflineAuthProvider(_storage);
            _guard = guard ?? OfflineNetworkGuard.Default;
            var rng = new Random();
            _randomDouble = randomDouble ?? (() => rng.NextDouble());
        }

        private void NotifyDomain(string domain, string reason)
        {
            if (SuppressDirectDomainNotifications)
            {
                return;
            }

            try
            {
                HaremSeeker.Core.State.GameStateManager.Instance?.NotifyDomainChanged(domain, reason);
            }
            catch
            {
                // State notifications must never break an RPC call.
            }
        }

        #region Shared Helpers

        private static List<RpcResource> FilterResources(List<RpcResource> all, string category, string itemSets)
        {
            var cat = (category ?? string.Empty).Trim().ToLowerInvariant();
            IEnumerable<RpcResource> query = all.Where(r => r != null);

            if (!string.IsNullOrEmpty(cat))
            {
                if (cat == "buildingonmap")
                {
                    query = query.Where(r => string.Equals(r.Category, "building", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(r.Slot));
                }
                else
                {
                    query = query.Where(r => string.Equals(r.Category, cat, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (!string.IsNullOrEmpty(itemSets))
            {
                var setTokens = itemSets.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (setTokens.Count > 0)
                {
                    query = query.Where(r => r.ItemSets != null && r.ItemSets.Any(s => setTokens.Contains(s)));
                }
            }

            var result = new List<RpcResource>();
            foreach (var r in query)
            {
                result.Add(CloneResource(r));
            }
            return result;
        }

        private static int GetResourceCount(OfflineBackendState state, string resourceId)
        {
            if (string.IsNullOrEmpty(resourceId)) return 0;
            var res = state.Resources.FirstOrDefault(r => string.Equals(r.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase));
            return OfflineStorageRepository.ClampNonNegative(res?.Count ?? 0);
        }

        private static void AddResource(OfflineBackendState state, string resourceId, int amount, string category = "resource")
        {
            if (string.IsNullOrEmpty(resourceId) || amount <= 0) return;
            var res = state.Resources.FirstOrDefault(r => string.Equals(r.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase));
            if (res == null)
            {
                state.NextSequenceId++;
                res = new RpcResource
                {
                    Id = $"{category}-{state.NextSequenceId}",
                    ResourceId = resourceId,
                    Name = resourceId,
                    Category = category,
                    Count = 0,
                    Star = 1,
                    Rarity = 1,
                    Properties = "{}",
                    StartTime = DateTime.UtcNow.ToString("O"),
                    UpdateTime = DateTime.UtcNow.ToString("O")
                };
                state.Resources.Add(res);
            }
            res.Count = OfflineStorageRepository.ClampNonNegative(res.Count + amount);
            res.UpdateTime = DateTime.UtcNow.ToString("O");
        }

        private static bool TrySpendResource(OfflineBackendState state, string resourceId, int amount)
        {
            if (amount <= 0) return true;
            var res = state.Resources.FirstOrDefault(r => string.Equals(r.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase));
            if (res == null || res.Count < amount) return false;
            res.Count = OfflineStorageRepository.ClampNonNegative(res.Count - amount);
            res.UpdateTime = DateTime.UtcNow.ToString("O");
            if (string.Equals(resourceId, "R-01", StringComparison.OrdinalIgnoreCase))
            {
                state.DailyGoldSpent = OfflineStorageRepository.ClampNonNegative(state.DailyGoldSpent + amount);
                state.TotalGoldSpent = OfflineStorageRepository.ClampNonNegative(state.TotalGoldSpent + amount);
            }
            return true;
        }

        private static string LookupUnitName(string unitResourceId)
        {
            var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/Units");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var units = JObject.Parse(raw)["unit"] as JArray;
                    var match = units?.FirstOrDefault(u => string.Equals(u["id"]?.ToString(), unitResourceId, StringComparison.OrdinalIgnoreCase));
                    var name = match?["name"]?.ToString();
                    if (!string.IsNullOrEmpty(name)) return name;
                }
                catch { /* Fallback below */ }
            }
            return unitResourceId;
        }

        internal static RpcResource CloneResource(RpcResource src)
        {
            if (src == null) return null;

            Dictionary<string, RpcResourceOnTask> clonedResources = null;
            if (src.Resources != null)
            {
                clonedResources = new Dictionary<string, RpcResourceOnTask>(src.Resources.Count, src.Resources.Comparer);
                foreach (var kv in src.Resources)
                {
                    var task = kv.Value;
                    clonedResources[kv.Key] = task == null ? null : new RpcResourceOnTask
                    {
                        Stat = task.Stat,
                        SubStat = task.SubStat,
                        StartTime = task.StartTime,
                        EndTime = task.EndTime,
                        Position = task.Position,
                        Quantity = task.Quantity,
                        QuantityUsed = task.QuantityUsed
                    };
                }
            }

            return new RpcResource
            {
                Id = src.Id,
                Name = src.Name,
                Description = src.Description,
                Properties = src.Properties,
                ResourceId = src.ResourceId,
                Rarity = src.Rarity,
                Slot = src.Slot,
                Category = src.Category,
                ItemSets = src.ItemSets != null ? new List<string>(src.ItemSets) : null,
                Units = src.Units != null ? new List<string>(src.Units) : null,
                Resources = clonedResources,
                PendingResources = src.PendingResources != null
                    ? new Dictionary<string, int>(src.PendingResources, src.PendingResources.Comparer)
                    : null,
                Count = src.Count,
                SubCount = src.SubCount,
                Dp = src.Dp,
                Star = src.Star,
                Cp = src.Cp,
                StartTime = src.StartTime,
                UpdateTime = src.UpdateTime,
                PendingFailResources = src.PendingFailResources != null
                    ? new Dictionary<string, int>(src.PendingFailResources, src.PendingFailResources.Comparer)
                    : null
            };
        }

        internal static RpcCastle CloneCastle(RpcCastle src)
        {
            if (src == null) return null;
            return new RpcCastle
            {
                Level = src.Level,
                HeroLevel = src.HeroLevel,
                Locations = src.Locations != null ? new List<string>(src.Locations) : null,
                Slots = src.Slots != null ? new List<string>(src.Slots) : null
            };
        }

        private static T CloneJson<T>(T value)
        {
            if (value == null) return default;
            return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value));
        }

        #endregion
    }
}
