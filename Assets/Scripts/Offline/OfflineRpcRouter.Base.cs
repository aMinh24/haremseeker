using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    public sealed partial class OfflineRpcRouter
    {
        #region Category A — Base & Resources

        public Task<RpcCastle> GetCastle(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                state.Castle.HeroLevel = state.Hero.Level;
                return Task.FromResult(CloneCastle(state.Castle));
            }
        }

        public Task<IEnumerable<RpcResource>> ListGameResource(ISession session, string category, string itemSets = "")
        {
            var cat = (category ?? string.Empty).Trim().ToLowerInvariant();
            var list = new List<RpcResource>();
            var now = DateTime.UtcNow.ToString("O");

            if (cat == "building")
            {
                var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/Buildings");
                if (!string.IsNullOrEmpty(raw))
                {
                    try
                    {
                        var arr = JObject.Parse(raw)["buildings"] as JArray;
                        if (arr != null)
                        {
                            foreach (var b in arr)
                            {
                                var normalizedId = OfflineStorageRepository.NormalizeBuildingResourceId(b["id"]?.ToString());
                                if (string.IsNullOrEmpty(normalizedId)) continue;
                                list.Add(new RpcResource
                                {
                                    Id = normalizedId,
                                    ResourceId = normalizedId,
                                    Name = b["name"]?.ToString() ?? string.Empty,
                                    Description = b["desc"]?.ToString() ?? string.Empty,
                                    Category = "building",
                                    Properties = b.ToString(Formatting.None),
                                    Count = 1,
                                    Star = 1,
                                    StartTime = now,
                                    UpdateTime = now
                                });
                            }
                        }
                    }
                    catch { /* Fallback to state below */ }
                }

                var canonicalBuildingIds = new[]
                {
                    "BD-01", "BD-02", "BD-06", "BD-07", "BD-08", "BD-10", "BD-11", "BD-14", "BD-15"
                };
                foreach (var canonicalId in canonicalBuildingIds)
                {
                    if (!list.Any(b => b != null && string.Equals(b.Id, canonicalId, StringComparison.OrdinalIgnoreCase)))
                    {
                        var template = OfflineStorageRepository.CreateBuildingInstance(canonicalId, canonicalId, string.Empty, now);
                        template.Id = canonicalId;
                        list.Add(template);
                    }
                }
            }

            if (list.Count == 0)
            {
                lock (_lock)
                {
                    var state = _storage.LoadOrCreateState();
                    list = FilterResources(state.Resources, cat, itemSets);
                }

                // Game catalog RPC returns template IDs (e.g. R-01, R-29) rather than instance IDs (res-r01, res-r29),
                // which BuildingProduct.FromProductRecipe() and Common.GetResourceName() match against item.Id.
                if (cat == "resource" || cat == "blueprint")
                {
                    foreach (var item in list)
                    {
                        if (!string.IsNullOrEmpty(item.ResourceId))
                        {
                            item.Id = item.ResourceId;
                        }
                    }

                    if (cat == "resource")
                    {
                        var catalogEggs = new[]
                        {
                            ("R-29", "Hero Egg"),
                            ("R-35", "Fire Egg"),
                            ("R-36", "Earth Egg"),
                            ("R-37", "Water Egg"),
                            ("R-38", "Wind Egg")
                        };
                        foreach (var egg in catalogEggs)
                        {
                            if (list.Any(x => string.Equals(x.Id, egg.Item1, StringComparison.OrdinalIgnoreCase))) continue;
                            list.Add(new RpcResource
                            {
                                Id = egg.Item1,
                                ResourceId = egg.Item1,
                                Name = egg.Item2,
                                Category = "resource",
                                Properties = "{}",
                                Count = 1,
                                Star = 1,
                                Rarity = 1,
                                StartTime = now,
                                UpdateTime = now
                            });
                        }
                    }
                }
            }

            return Task.FromResult<IEnumerable<RpcResource>>(list);
        }

        public Task<IEnumerable<RpcResource>> ListResource(ISession session, string category = "", string itemSets = "")
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (MaterializeCompletedProductionTasks(state, _randomDouble))
                {
                    _storage.SaveState(state);
                }
                var result = FilterResources(state.Resources, category, itemSets);
                return Task.FromResult<IEnumerable<RpcResource>>(result);
            }
        }

        public Task<IEnumerable<RpcResource>> ListResourceOnMap(ISession session, IEnumerable<string> userResourceIds = null)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (MaterializeCompletedProductionTasks(state, _randomDouble))
                {
                    _storage.SaveState(state);
                }
                var filterIds = userResourceIds?.Where(x => !string.IsNullOrEmpty(x)).ToHashSet(StringComparer.OrdinalIgnoreCase);

                IEnumerable<RpcResource> query = state.Resources.Where(r =>
                    r != null &&
                    string.Equals(r.Category, "building", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(r.Slot));

                if (filterIds != null && filterIds.Count > 0)
                {
                    query = state.Resources.Where(r => r != null && filterIds.Contains(r.Id));
                }

                var result = new List<RpcResource>();
                foreach (var r in query)
                {
                    result.Add(CloneResource(r));
                }
                return Task.FromResult<IEnumerable<RpcResource>>(result);
            }
        }

        public Task<IEnumerable<RpcResourceShard>> ListResourceShard(ISession session, string category)
        {
            var cat = (category ?? string.Empty).Trim().ToLowerInvariant();
            var list = new List<RpcResourceShard>();

            if (cat == "gear")
            {
                var slots = new[] { "weapon", "armor", "ring", "talisman" };
                var mainStats = new[] { "ATK", "HP", "SPD", "RF" };

                // Prefer full gear catalog (E-01..E-61) from Resources/Jsons/Units.json
                var unitsRaw = OfflineStorageRepository.TryLoadResourceText("Jsons/Units");
                if (!string.IsNullOrEmpty(unitsRaw))
                {
                    try
                    {
                        var gears = JObject.Parse(unitsRaw)["gears"] as JArray;
                        if (gears != null)
                        {
                            for (int i = 0; i < gears.Count; i++)
                            {
                                var g = gears[i];
                                var id = g["id"]?.ToString();
                                if (string.IsNullOrEmpty(id)) continue;
                                var levels = g["levels"]?.ToObject<int[]>() ?? new[] { 1, 2, 3, 4, 5 };
                                var maxLevel = g["max_level"]?.Value<int>() ?? levels.Length;
                                var props = new
                                {
                                    id,
                                    name = g["name"]?.ToString() ?? id,
                                    slot = g["slot"]?.ToString() ?? slots[i % slots.Length],
                                    mainstat = g["mainstat"]?.ToString() ?? mainStats[i % mainStats.Length],
                                    levels,
                                    max_level = maxLevel
                                };
                                list.Add(new RpcResourceShard
                                {
                                    Id = id,
                                    Category = "gear",
                                    Properties = JsonConvert.SerializeObject(props)
                                });
                            }
                        }
                    }
                    catch { /* Fallback to Gears.json below */ }
                }

                if (list.Count == 0)
                {
                    var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/Gears");
                    if (!string.IsNullOrEmpty(raw))
                    {
                        try
                        {
                            var gears = JObject.Parse(raw)["gears"] as JArray;
                            if (gears != null)
                            {
                                for (int i = 0; i < gears.Count; i++)
                                {
                                    var g = gears[i];
                                    var id = g["id"]?.ToString() ?? $"E-0{i + 1}";
                                    var props = new
                                    {
                                        id,
                                        name = g["name"]?.ToString() ?? id,
                                        slot = slots[i % slots.Length],
                                        mainstat = mainStats[i % mainStats.Length],
                                        levels = new[] { 1, 2, 3, 4, 5 },
                                        max_level = 5
                                    };
                                    list.Add(new RpcResourceShard
                                    {
                                        Id = id,
                                        Category = "gear",
                                        Properties = JsonConvert.SerializeObject(props)
                                    });
                                }
                            }
                        }
                        catch { /* Return empty or fallback */ }
                    }
                }

                if (list.Count == 0)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var id = $"E-0{i + 1}";
                        list.Add(new RpcResourceShard
                        {
                            Id = id,
                            Category = "gear",
                            Properties = JsonConvert.SerializeObject(new
                            {
                                id,
                                name = $"Gear {id}",
                                slot = slots[i],
                                mainstat = mainStats[i],
                                levels = new[] { 1, 2, 3, 4, 5 },
                                max_level = 5
                            })
                        });
                    }
                }
            }

            return Task.FromResult<IEnumerable<RpcResourceShard>>(list);
        }

        public Task<int> CountUserResource(ISession session, string resourceId)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult(GetResourceCount(state, resourceId));
            }
        }

        public Task<bool> AddResourceToMap(ISession session, string userResourceId, string slot, string property)
        {
            if (string.IsNullOrEmpty(userResourceId)) return Task.FromResult(false);
            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var target = state.Resources.FirstOrDefault(r => r.Id == userResourceId || r.ResourceId == userResourceId);
                if (target == null) return Task.FromResult(false);
                target.Slot = slot ?? string.Empty;
                if (!string.IsNullOrEmpty(property)) target.Properties = property;
                target.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "AddResourceToMap");
            return Task.FromResult(true);
        }

        public Task<bool> DeleteResourceToMap(ISession session, string userResourceId, string slot)
        {
            if (string.IsNullOrEmpty(userResourceId)) return Task.FromResult(false);
            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var target = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (target == null) return Task.FromResult(false);
                target.Slot = string.Empty;
                target.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "DeleteResourceToMap");
            return Task.FromResult(true);
        }

        public Task<bool> CollectResources(ISession session, string userResourceId, int position = 0)
        {
            bool collectedAny;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var materialized = MaterializeCompletedProductionTasks(state, _randomDouble);
                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building == null) return Task.FromResult(false);

                building.PendingResources ??= new Dictionary<string, int>();
                building.Resources ??= new Dictionary<string, RpcResourceOnTask>();
                collectedAny = false;
                var claimedPositions = new HashSet<int>();
                if (building.PendingResources.Count > 0)
                {
                    var keysToCollect = position > 0
                        ? building.PendingResources.Keys.Where(k => k.EndsWith($".{position}", StringComparison.Ordinal) || !k.Contains(".")).ToList()
                        : building.PendingResources.Keys.ToList();

                    foreach (var key in keysToCollect)
                    {
                        var value = Math.Max(0, building.PendingResources[key]);
                        var parts = key.Split('.');
                        var baseId = parts[0];
                        if (parts.Length > 1 && int.TryParse(parts[parts.Length - 1], out var keyPos))
                        {
                            claimedPositions.Add(keyPos);
                        }
                        if (baseId.StartsWith("U-", StringComparison.OrdinalIgnoreCase))
                        {
                            var unitCount = Math.Max(1, value);
                            for (int i = 0; i < unitCount; i++)
                            {
                                AddUnitResource(state, baseId);
                            }
                            state.DailyEggsClaimed = OfflineStorageRepository.ClampNonNegative(state.DailyEggsClaimed + unitCount);
                            state.TotalEggsClaimed = OfflineStorageRepository.ClampNonNegative(state.TotalEggsClaimed + unitCount);
                        }
                        else if (value > 0)
                        {
                            AddResource(state, baseId, value);
                            TrackResourceEarnedForQuests(state, baseId, value);
                        }
                        building.PendingResources.Remove(key);
                        collectedAny = true;
                    }
                }

                // Cleanly remove finished slot tasks for claimed position(s)
                if (collectedAny)
                {
                    var nowUtc = DateTime.UtcNow;
                    var taskKeysToRemove = new List<string>();
                    foreach (var kv in building.Resources)
                    {
                        var task = kv.Value;
                        if (task == null) continue;
                        var matchesPos = position > 0
                            ? task.Position == position || kv.Key.EndsWith($".{position}", StringComparison.Ordinal)
                            : claimedPositions.Contains(task.Position) || (TryParseUtc(task.EndTime, out var endUtc) && endUtc <= nowUtc);
                        if (matchesPos)
                        {
                            taskKeysToRemove.Add(kv.Key);
                        }
                    }
                    foreach (var tk in taskKeysToRemove)
                    {
                        building.Resources.Remove(tk);
                    }
                    state.DailyResourcesCollected = OfflineStorageRepository.ClampNonNegative(state.DailyResourcesCollected + 1);
                }

                if (!collectedAny && building.PendingResources.Count == 0 && !string.Equals(building.ResourceId, "BD-08", StringComparison.OrdinalIgnoreCase))
                {
                    // Collect baseline yield for completed job / idle mine
                    AddResource(state, "R-01", 100);
                    state.DailyResourcesCollected = OfflineStorageRepository.ClampNonNegative(state.DailyResourcesCollected + 1);
                    collectedAny = true;
                }

                if (collectedAny || materialized)
                {
                    if (collectedAny)
                    {
                        building.UpdateTime = DateTime.UtcNow.ToString("O");
                    }
                    _storage.SaveState(state);
                }
            }
            if (collectedAny) NotifyDomain("base", "CollectResources");
            return Task.FromResult(collectedAny);
        }

        public Task<bool> AddUnitToMap(ISession session, string userResourceId, string slot, string property, string unit)
        {
            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building == null) return Task.FromResult(false);

                var units = building.Units?.ToList() ?? new List<string>();
                if (!string.IsNullOrEmpty(unit) && !units.Contains(unit)) units.Add(unit);
                building.Units = units;
                building.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "AddUnitToMap");
            return Task.FromResult(true);
        }

        public Task<bool> DeleteUnitToMap(ISession session, string userResourceId, string slot, string property, string unit)
        {
            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building == null) return Task.FromResult(false);

                var units = building.Units?.ToList() ?? new List<string>();
                units.RemoveAll(u => u == unit);
                building.Units = units;
                building.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "DeleteUnitToMap");
            return Task.FromResult(true);
        }

        public Task<bool> StartProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position, bool useInstant = false)
        {
            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building == null) return Task.FromResult(false);

                var qty = Math.Max(1, quantity);
                var now = DateTime.UtcNow;
                var durationSec = ResolveRecipeDurationSeconds(building, property, 300);
                var end = useInstant ? now : now.AddSeconds((long)durationSec * qty);
                var key = BuildTaskKey(property, position);

                // Validate & deduct recipe inputs (never drop below 0)
                if (!TryConsumeProduceInputs(state, building, property, qty))
                {
                    return Task.FromResult(false);
                }

                building.Resources ??= new Dictionary<string, RpcResourceOnTask>();
                building.Resources[key] = new RpcResourceOnTask
                {
                    Stat = 1,
                    SubStat = 0,
                    Position = position,
                    Quantity = qty,
                    QuantityUsed = 0,
                    StartTime = now.ToString("O"),
                    EndTime = end.ToString("O")
                };

                if (useInstant && !string.IsNullOrEmpty(property))
                {
                    building.PendingResources ??= new Dictionary<string, int>();
                    var pendingKey = IsUnitEggKey(property)
                        ? $"{RollUnitIdForEgg(property, _randomDouble)}.{position}"
                        : key;
                    building.PendingResources[pendingKey] = (building.PendingResources.TryGetValue(pendingKey, out var cur) ? cur : 0) + qty;
                }

                building.UpdateTime = now.ToString("O");
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "StartProduceToMap");
            return Task.FromResult(true);
        }

        public Task<bool> StopProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position)
        {
            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building == null) return Task.FromResult(false);

                building.Resources ??= new Dictionary<string, RpcResourceOnTask>();
                var key = BuildTaskKey(property, position);
                building.Resources.Remove(key);
                if (!string.IsNullOrEmpty(property)) building.Resources.Remove(property);
                building.Resources.Remove($"pos_{position}");
                if (position > 0)
                {
                    var matchingPosKeys = building.Resources
                        .Where(kv => kv.Value != null && kv.Value.Position == position)
                        .Select(kv => kv.Key)
                        .ToList();
                    foreach (var mk in matchingPosKeys)
                    {
                        building.Resources.Remove(mk);
                    }
                }
                building.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "StopProduceToMap");
            return Task.FromResult(true);
        }

        public Task<bool> SkipProduceJob(ISession session, string userResourceId, string slot, string property, int quantity, int position, string resourceIdRequire, int amountRequire)
        {
            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (!string.IsNullOrEmpty(resourceIdRequire) && amountRequire > 0)
                {
                    if (!TrySpendResource(state, resourceIdRequire, amountRequire))
                    {
                        return Task.FromResult(false);
                    }
                }

                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building != null)
                {
                    var now = DateTime.UtcNow.ToString("O");
                    var taskKey = BuildTaskKey(property, position);
                    building.Resources ??= new Dictionary<string, RpcResourceOnTask>();
                    var existingKey = FindTaskKey(building.Resources, property, position);
                    if (existingKey != null && building.Resources.TryGetValue(existingKey, out var task))
                    {
                        task.EndTime = now;
                    }
                    if (!string.IsNullOrEmpty(property) && quantity > 0)
                    {
                        building.PendingResources ??= new Dictionary<string, int>();
                        var alreadyPendingUnit = IsUnitEggKey(property) &&
                            building.PendingResources.Keys.Any(k => k.EndsWith($".{position}", StringComparison.Ordinal) && k.StartsWith("U-", StringComparison.OrdinalIgnoreCase));
                        if (!alreadyPendingUnit)
                        {
                            var pendingKey = IsUnitEggKey(property)
                                ? $"{RollUnitIdForEgg(property, _randomDouble)}.{position}"
                                : taskKey;
                            building.PendingResources[pendingKey] = (building.PendingResources.TryGetValue(pendingKey, out var cur) ? cur : 0) + quantity;
                        }
                    }
                    building.UpdateTime = now;
                }

                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "SkipProduceJob");
            return Task.FromResult(true);
        }

        public Task<bool> MergeBuilding(ISession session, string srcUserResourceId, string destUserResourceId)
        {
            if (string.IsNullOrEmpty(srcUserResourceId) || string.IsNullOrEmpty(destUserResourceId) || srcUserResourceId == destUserResourceId)
            {
                return Task.FromResult(false);
            }

            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var src = state.Resources.FirstOrDefault(r => r.Id == srcUserResourceId);
                var dest = state.Resources.FirstOrDefault(r => r.Id == destUserResourceId);
                if (src == null || dest == null) return Task.FromResult(false);

                dest.Star = Math.Max(dest.Star, src.Star) + 1;
                dest.Rarity = Math.Max(dest.Rarity, src.Rarity) + 1;
                dest.UpdateTime = DateTime.UtcNow.ToString("O");
                state.Resources.Remove(src);
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "MergeBuilding");
            return Task.FromResult(true);
        }

        public Task<bool> ExchangeResource(ISession session, int quantityCrystal, string resourceId, int quantityExchange)
        {
            if (quantityCrystal < 0 || quantityExchange < 0 || string.IsNullOrEmpty(resourceId))
            {
                return Task.FromResult(false);
            }

            bool mutated;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (!TrySpendResource(state, "R-02", quantityCrystal))
                {
                    return Task.FromResult(false);
                }
                AddResource(state, resourceId, quantityExchange);
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("base", "ExchangeResource");
            return Task.FromResult(true);
        }

        #endregion

        #region Base & Production Helpers

        private static string BuildTaskKey(string property, int position)
        {
            if (string.IsNullOrEmpty(property)) return $"pos_{position}";
            return property.Contains(".") ? property : $"{property}.{position}";
        }

        private static string FindTaskKey(Dictionary<string, RpcResourceOnTask> tasks, string property, int position)
        {
            if (tasks == null) return null;
            var dotted = BuildTaskKey(property, position);
            if (tasks.ContainsKey(dotted)) return dotted;
            if (!string.IsNullOrEmpty(property) && tasks.ContainsKey(property)) return property;
            var posKey = $"pos_{position}";
            if (tasks.ContainsKey(posKey)) return posKey;
            return null;
        }

        private static bool IsUnitEggKey(string property)
        {
            return !string.IsNullOrEmpty(property) &&
                   property.StartsWith("UNIT-", StringComparison.OrdinalIgnoreCase);
        }

        private static string MapUnitEggToResourceId(string unitEggId)
        {
            switch ((unitEggId ?? string.Empty).ToUpperInvariant())
            {
                case "UNIT-1": return "R-36";
                case "UNIT-2": return "R-37";
                case "UNIT-3": return "R-35";
                case "UNIT-4": return "R-38";
                default: return "R-29";
            }
        }

        private static Dictionary<int, List<string>> _cachedUnitPoolsByElement;

        private static Dictionary<int, List<string>> GetUnitPoolsByElement()
        {
            if (_cachedUnitPoolsByElement != null && _cachedUnitPoolsByElement.Count > 0)
            {
                return _cachedUnitPoolsByElement;
            }

            var pools = new Dictionary<int, List<string>>();
            var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/Units");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var units = JObject.Parse(raw)["unit"] as JArray;
                    if (units != null)
                    {
                        foreach (var u in units)
                        {
                            var id = u["id"]?.ToString();
                            if (string.IsNullOrEmpty(id) || !id.StartsWith("U-", StringComparison.OrdinalIgnoreCase)) continue;
                            var elem = u["element"]?.Value<int>() ?? 0;
                            if (elem < 1 || elem > 4) continue;
                            if (!pools.TryGetValue(elem, out var list))
                            {
                                list = new List<string>();
                                pools[elem] = list;
                            }
                            if (!list.Contains(id, StringComparer.OrdinalIgnoreCase))
                            {
                                list.Add(id);
                            }
                        }
                    }
                }
                catch { /* Fallback below */ }
            }

            if (pools.Count == 0)
            {
                pools[1] = new List<string> { "U-02", "U-05", "U-06", "U-19" }; // Earth (UNIT-1 / R-36)
                pools[2] = new List<string> { "U-03", "U-07", "U-14" };         // Water (UNIT-2 / R-37)
                pools[3] = new List<string> { "U-12", "U-17" };                 // Fire  (UNIT-3 / R-35)
                pools[4] = new List<string> { "U-01", "U-11", "U-18" };         // Wind  (UNIT-4 / R-38)
            }
            else
            {
                foreach (var list in pools.Values)
                {
                    list.Sort(StringComparer.OrdinalIgnoreCase);
                }
                _cachedUnitPoolsByElement = pools;
            }

            return pools;
        }

        private static string RollUnitIdForEgg(string unitEggId, Func<double> rng)
        {
            var poolsByElement = GetUnitPoolsByElement();
            List<string> pool;
            switch ((unitEggId ?? string.Empty).ToUpperInvariant())
            {
                case "UNIT-1":
                    poolsByElement.TryGetValue(1, out pool); // Earth / Terra
                    break;
                case "UNIT-2":
                    poolsByElement.TryGetValue(2, out pool); // Water / Aqua
                    break;
                case "UNIT-3":
                    poolsByElement.TryGetValue(3, out pool); // Fire / Ignis
                    break;
                case "UNIT-4":
                    poolsByElement.TryGetValue(4, out pool); // Wind / Aer
                    break;
                default:
                    pool = poolsByElement.Values.SelectMany(p => p).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
                    break;
            }

            if (pool == null || pool.Count == 0)
            {
                pool = new List<string> { "U-01", "U-02", "U-03", "U-05", "U-06", "U-07", "U-11", "U-12", "U-14", "U-17", "U-18", "U-19" };
            }

            var roll = rng != null ? Math.Max(0.0, Math.Min(0.999999, rng())) : 0.0;
            var idx = (int)(roll * pool.Count) % pool.Count;
            return pool[idx];
        }

        private static bool TryParseUtc(string iso, out DateTime utc)
        {
            utc = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(iso)) return false;
            return DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out utc);
        }

        private static bool MaterializeCompletedProductionTasks(OfflineBackendState state, Func<double> rng)
        {
            if (state?.Resources == null) return false;
            var nowUtc = DateTime.UtcNow;
            var dirty = false;

            foreach (var building in state.Resources)
            {
                if (building == null || !string.Equals(building.Category, "building", StringComparison.OrdinalIgnoreCase)) continue;
                if (building.Resources == null || building.Resources.Count == 0) continue;

                building.PendingResources ??= new Dictionary<string, int>();

                foreach (var kv in building.Resources)
                {
                    var task = kv.Value;
                    if (task == null || !TryParseUtc(task.EndTime, out var endUtc) || endUtc > nowUtc) continue;

                    var baseProp = kv.Key.Split('.')[0];
                    if (string.IsNullOrEmpty(baseProp) || baseProp.StartsWith("pos_", StringComparison.OrdinalIgnoreCase)) continue;

                    var hasPendingForSlot = building.PendingResources.Keys.Any(pk =>
                        pk.EndsWith($".{task.Position}", StringComparison.Ordinal) ||
                        string.Equals(pk, kv.Key, StringComparison.OrdinalIgnoreCase));
                    if (hasPendingForSlot) continue;

                    var qty = Math.Max(1, task.Quantity);
                    var pendingKey = IsUnitEggKey(baseProp)
                        ? $"{RollUnitIdForEgg(baseProp, rng)}.{task.Position}"
                        : BuildTaskKey(baseProp, task.Position);
                    building.PendingResources[pendingKey] = (building.PendingResources.TryGetValue(pendingKey, out var cur) ? cur : 0) + qty;
                    building.UpdateTime = nowUtc.ToString("O");
                    dirty = true;
                }
            }

            return dirty;
        }

        private static void TrackResourceEarnedForQuests(OfflineBackendState state, string resourceId, int amount)
        {
            if (state == null || amount <= 0) return;
            switch ((resourceId ?? string.Empty).ToUpperInvariant())
            {
                case "R-03": state.DailyWoodEarned = OfflineStorageRepository.ClampNonNegative(state.DailyWoodEarned + amount); break;
                case "R-04": state.DailyWaterEarned = OfflineStorageRepository.ClampNonNegative(state.DailyWaterEarned + amount); break;
                case "R-05": state.DailyCoalEarned = OfflineStorageRepository.ClampNonNegative(state.DailyCoalEarned + amount); break;
                case "R-06": state.DailyStoneEarned = OfflineStorageRepository.ClampNonNegative(state.DailyStoneEarned + amount); break;
            }
        }

        private static void AddUnitResource(OfflineBackendState state, string unitResourceId)
        {
            state.NextSequenceId++;
            var now = DateTime.UtcNow.ToString("O");
            state.Resources.Add(new RpcResource
            {
                Id = $"unit-{state.NextSequenceId}",
                ResourceId = unitResourceId,
                Name = LookupUnitName(unitResourceId),
                Category = "unit",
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

        internal static int ResolveRecipeDurationSeconds(RpcResource building, string property, int fallbackSeconds = 300)
        {
            if (building == null || string.IsNullOrEmpty(property) || string.IsNullOrEmpty(building.Properties))
            {
                return fallbackSeconds;
            }

            var raw = building.Properties.Trim();
            if (!raw.StartsWith("{", StringComparison.Ordinal)) return fallbackSeconds;

            try
            {
                var durationExpr = JObject.Parse(raw)["product_recipes"]?[property]?["input"]?["default"]?["duration"]?.ToString();
                if (string.IsNullOrWhiteSpace(durationExpr)) return fallbackSeconds;

                var total = 1L;
                var parsedAny = false;
                var parts = durationExpr.Split('*');
                for (int i = 0; i < parts.Length; i++)
                {
                    var token = parts[i].Trim().ToLowerInvariant();
                    if (string.IsNullOrEmpty(token)) continue;
                    if (token == "hour" || token == "hours")
                    {
                        total *= 3600;
                        parsedAny = true;
                    }
                    else if (token == "minute" || token == "minutes")
                    {
                        total *= 60;
                        parsedAny = true;
                    }
                    else if (token == "second" || token == "seconds")
                    {
                        total *= 1;
                        parsedAny = true;
                    }
                    else if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var num))
                    {
                        total *= num;
                        parsedAny = true;
                    }
                }

                if (!parsedAny) return fallbackSeconds;
                if (total <= 0) return 0;
                return (int)Math.Min(int.MaxValue, Math.Max(1L, total));
            }
            catch
            {
                return fallbackSeconds;
            }
        }

        private static bool TryConsumeProduceInputs(OfflineBackendState state, RpcResource building, string property, int qty)
        {
            if (string.IsNullOrEmpty(property) || qty <= 0) return true;
            var costs = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(building?.Properties))
            {
                try
                {
                    var reqs = JObject.Parse(building.Properties)["product_recipes"]?[property]?["input"]?["default"]?["resources"] as JArray;
                    if (reqs != null)
                    {
                        foreach (var r in reqs)
                        {
                            var rid = r["id"]?.ToString();
                            var amount = r["quantity"]?.Value<int>() ?? 0;
                            if (!string.IsNullOrEmpty(rid) && amount > 0)
                            {
                                costs[rid] = (costs.TryGetValue(rid, out var prev) ? prev : 0) + amount * qty;
                            }
                        }
                    }
                }
                catch { /* Ignore malformed recipe JSON */ }
            }

            if (IsUnitEggKey(property))
            {
                var eggId = MapUnitEggToResourceId(property);
                if (!costs.ContainsKey(eggId))
                {
                    costs[eggId] = qty;
                }
            }

            // Validate ALL costs before spending any resource (atomic non-negative guard)
            foreach (var kv in costs)
            {
                if (GetResourceCount(state, kv.Key) < kv.Value)
                {
                    return false;
                }
            }

            foreach (var kv in costs)
            {
                TrySpendResource(state, kv.Key, kv.Value);
            }
            return true;
        }

        #endregion
    }
}
