using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaremSeeker.Offline
{
    /// <summary>
    /// Local offline implementation of all 85+ RuneSeeker RPC methods.
    /// Category A: real state persisted via OfflineStorageRepository + Resources/Jsons configs.
    /// Category B: safe offline stub responses recorded via OfflineNetworkGuard.RecordStubbed.
    /// Category C: online-only actions disabled offline and recorded via OfflineNetworkGuard.RecordBlocked.
    /// </summary>
    public sealed class OfflineRpcRouter
    {
        private readonly OfflineStorageRepository _storage;
        private readonly OfflineAuthProvider _auth;
        private readonly OfflineNetworkGuard _guard;
        private readonly Func<double> _randomDouble;
        private readonly object _lock = new object();

        public OfflineStorageRepository Storage => _storage;
        public OfflineAuthProvider Auth => _auth;
        public OfflineNetworkGuard Guard => _guard;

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

        #region Category A — Base & Resources

        public Task<RpcCastle> GetCastle(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                state.Castle.HeroLevel = state.Hero.Level;
                return Task.FromResult(CloneJson(state.Castle));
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
                                list.Add(new RpcResource
                                {
                                    Id = b["id"]?.ToString() ?? string.Empty,
                                    ResourceId = b["id"]?.ToString() ?? string.Empty,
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
                var result = FilterResources(state.Resources, category, itemSets);
                return Task.FromResult<IEnumerable<RpcResource>>(result);
            }
        }

        public Task<IEnumerable<RpcResource>> ListResourceOnMap(ISession session, IEnumerable<string> userResourceIds = null)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var filterIds = userResourceIds?.Where(x => !string.IsNullOrEmpty(x)).ToHashSet(StringComparer.OrdinalIgnoreCase);

                IEnumerable<RpcResource> query = state.Resources.Where(r =>
                    r != null &&
                    string.Equals(r.Category, "building", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(r.Slot));

                if (filterIds != null && filterIds.Count > 0)
                {
                    query = state.Resources.Where(r => r != null && filterIds.Contains(r.Id));
                }

                return Task.FromResult<IEnumerable<RpcResource>>(CloneJson(query.ToList()));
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
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var target = state.Resources.FirstOrDefault(r => r.Id == userResourceId || r.ResourceId == userResourceId);
                if (target == null) return Task.FromResult(false);
                target.Slot = slot ?? string.Empty;
                if (!string.IsNullOrEmpty(property)) target.Properties = property;
                target.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<bool> DeleteResourceToMap(ISession session, string userResourceId, string slot)
        {
            if (string.IsNullOrEmpty(userResourceId)) return Task.FromResult(false);
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var target = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (target == null) return Task.FromResult(false);
                target.Slot = string.Empty;
                target.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<bool> CollectResources(ISession session, string userResourceId, int position = 0)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building == null) return Task.FromResult(false);

                building.PendingResources ??= new Dictionary<string, int>();
                var collectedAny = false;
                if (building.PendingResources.Count > 0)
                {
                    var keysToCollect = position > 0
                        ? building.PendingResources.Keys.Where(k => k.EndsWith($".{position}", StringComparison.Ordinal) || !k.Contains(".")).ToList()
                        : building.PendingResources.Keys.ToList();

                    foreach (var key in keysToCollect)
                    {
                        var value = Math.Max(0, building.PendingResources[key]);
                        var baseId = key.Split('.')[0];
                        if (baseId.StartsWith("U-", StringComparison.OrdinalIgnoreCase))
                        {
                            var unitCount = Math.Max(1, value);
                            for (int i = 0; i < unitCount; i++)
                            {
                                AddUnitResource(state, baseId);
                            }
                        }
                        else if (value > 0)
                        {
                            AddResource(state, baseId, value);
                        }
                        building.PendingResources.Remove(key);
                        collectedAny = true;
                    }
                }

                if (!collectedAny && building.PendingResources.Count == 0 && !string.Equals(building.ResourceId, "BD-08", StringComparison.OrdinalIgnoreCase))
                {
                    // Collect baseline yield for completed job / idle mine
                    AddResource(state, "R-01", 100);
                    collectedAny = true;
                }

                building.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                return Task.FromResult(collectedAny);
            }
        }

        public Task<bool> AddUnitToMap(ISession session, string userResourceId, string slot, string property, string unit)
        {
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
                return Task.FromResult(true);
            }
        }

        public Task<bool> DeleteUnitToMap(ISession session, string userResourceId, string slot, string property, string unit)
        {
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
                return Task.FromResult(true);
            }
        }

        public Task<bool> AddResourceToUnit(ISession session, string unitResourceId, string cardResourceId)
        {
            if (string.IsNullOrEmpty(unitResourceId) || string.IsNullOrEmpty(cardResourceId))
            {
                return Task.FromResult(false);
            }
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                // Ensure card is only equipped on one unit
                foreach (var kv in state.UnitCards)
                {
                    kv.Value.RemoveAll(c => c == cardResourceId);
                }
                if (!state.UnitCards.TryGetValue(unitResourceId, out var list))
                {
                    list = new List<string>();
                    state.UnitCards[unitResourceId] = list;
                }
                if (!list.Contains(cardResourceId)) list.Add(cardResourceId);
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<bool> DeleteResourceToUnit(ISession session, string unitResourceId, string cardResourceId)
        {
            if (string.IsNullOrEmpty(unitResourceId) || string.IsNullOrEmpty(cardResourceId))
            {
                return Task.FromResult(false);
            }
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (state.UnitCards.TryGetValue(unitResourceId, out var list))
                {
                    list.RemoveAll(c => c == cardResourceId);
                    _storage.SaveState(state);
                }
                return Task.FromResult(true);
            }
        }

        public Task<Dictionary<string, RpcCards>> ListResourceOnUnit(ISession session, string[] unitResourceIds)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var result = new Dictionary<string, RpcCards>();
                var ids = unitResourceIds ?? state.UnitCards.Keys.ToArray();

                foreach (var unitId in ids)
                {
                    if (string.IsNullOrEmpty(unitId)) continue;
                    var cardIds = state.UnitCards.TryGetValue(unitId, out var equipped) ? equipped : new List<string>();
                    var cards = state.Resources.Where(r => r != null && cardIds.Contains(r.Id)).ToList();
                    result[unitId] = new RpcCards { Cards = CloneJson(cards) };
                }

                return Task.FromResult(result);
            }
        }

        public Task<bool> StartProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position, bool useInstant = false)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var building = state.Resources.FirstOrDefault(r => r.Id == userResourceId);
                if (building == null) return Task.FromResult(false);

                var qty = Math.Max(1, quantity);
                var now = DateTime.UtcNow;
                var end = useInstant ? now : now.AddMinutes(5 * qty);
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
                return Task.FromResult(true);
            }
        }

        public Task<bool> StopProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position)
        {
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
                building.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<bool> SkipProduceJob(ISession session, string userResourceId, string slot, string property, int quantity, int position, string resourceIdRequire, int amountRequire)
        {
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
                        var pendingKey = IsUnitEggKey(property)
                            ? $"{RollUnitIdForEgg(property, _randomDouble)}.{position}"
                            : taskKey;
                        building.PendingResources[pendingKey] = (building.PendingResources.TryGetValue(pendingKey, out var cur) ? cur : 0) + quantity;
                    }
                    building.UpdateTime = now;
                }

                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<bool> MergeBuilding(ISession session, string srcUserResourceId, string destUserResourceId)
        {
            if (string.IsNullOrEmpty(srcUserResourceId) || string.IsNullOrEmpty(destUserResourceId) || srcUserResourceId == destUserResourceId)
            {
                return Task.FromResult(false);
            }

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
                return Task.FromResult(true);
            }
        }

        public Task<bool> ExchangeResource(ISession session, int quantityCrystal, string resourceId, int quantityExchange)
        {
            if (quantityCrystal < 0 || quantityExchange < 0 || string.IsNullOrEmpty(resourceId))
            {
                return Task.FromResult(false);
            }

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (!TrySpendResource(state, "R-02", quantityCrystal))
                {
                    return Task.FromResult(false);
                }
                AddResource(state, resourceId, quantityExchange);
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        #endregion

        #region Category A — Hero, Deck, Gear, Gacha

        public Task<RpcHero> GetHero(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult(CloneJson(state.Hero));
            }
        }

        public Task<int> UpgradeUnitLevel(ISession session, string userResourceId)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var unit = state.Resources.FirstOrDefault(r => r.Id == userResourceId && string.Equals(r.Category, "unit", StringComparison.OrdinalIgnoreCase));
                if (unit == null) return Task.FromResult(0);

                var goldCost = 200 * Math.Max(1, unit.Star);
                if (!TrySpendResource(state, "R-01", goldCost))
                {
                    return Task.FromResult(unit.Star);
                }

                unit.Star = Math.Min(10, Math.Max(1, unit.Star) + 1);
                unit.UpdateTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                return Task.FromResult(unit.Star);
            }
        }

        public Task<RpcResourceOnTask> EstimateStat(ISession session, string userResourceId, string property, IEnumerable<string> units)
        {
            var unitCount = units?.Count() ?? 0;
            var now = DateTime.UtcNow;
            var stat = 100 + unitCount * 25;
            return Task.FromResult(new RpcResourceOnTask
            {
                Stat = stat,
                SubStat = unitCount * 5,
                Position = 0,
                Quantity = 1,
                QuantityUsed = 0,
                StartTime = now.ToString("O"),
                EndTime = now.AddMinutes(30).ToString("O")
            });
        }

        public Task<Dictionary<int, RpcGearUpgrade>> GetGearConfig(ISession session)
        {
            var result = new Dictionary<int, RpcGearUpgrade>();
            var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/GearUpgrade");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var arr = JArray.Parse(raw);
                    foreach (var item in arr)
                    {
                        var level = item["level"]?.Value<int>() ?? 0;
                        if (level <= 0) continue;
                        var rateDouble = item["success_rate"]?.Value<double>() ?? 1.0;
                        result[level] = new RpcGearUpgrade
                        {
                            Blueprint = item["blueprint"]?.Value<int>() ?? 0,
                            Rate = (int)Math.Round(rateDouble * 100.0),
                            Resources = new List<RpcResourceQuantity>
                            {
                                new RpcResourceQuantity { Id = "R-01", Quantity = item["R-01"]?.Value<int>() ?? 0 },
                                new RpcResourceQuantity { Id = "R-11", Quantity = item["R-11"]?.Value<int>() ?? 0 }
                            }
                        };
                    }
                }
                catch { /* Fallback below */ }
            }

            if (result.Count == 0)
            {
                result[1] = new RpcGearUpgrade
                {
                    Blueprint = 0,
                    Rate = 100,
                    Resources = new List<RpcResourceQuantity>
                    {
                        new RpcResourceQuantity { Id = "R-01", Quantity = 300 },
                        new RpcResourceQuantity { Id = "R-11", Quantity = 10 }
                    }
                };
            }

            return Task.FromResult(result);
        }

        public Task<IEnumerable<RpcGearLevel>> ListGearLevel(ISession session, string opponentId)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult<IEnumerable<RpcGearLevel>>(CloneJson(state.GearLevels));
            }
        }

        public async Task<int> UpgradeGearLevel(ISession session, string userResourceId, string gearId)
        {
            var config = await GetGearConfig(session);

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var entry = state.GearLevels.FirstOrDefault(g => g.Id == userResourceId && g.GearId == gearId);
                if (entry == null)
                {
                    entry = new RpcGearLevel { Id = userResourceId, GearId = gearId, Level = 0, UpgradeTime = DateTime.UtcNow.ToString("O") };
                    state.GearLevels.Add(entry);
                }

                var nextLevel = entry.Level + 1;
                if (!config.TryGetValue(nextLevel, out var upgradeCfg))
                {
                    return entry.Level;
                }

                // Check all resource requirements (including blueprint when > 0) before spending
                foreach (var req in upgradeCfg.Resources ?? Enumerable.Empty<RpcResourceQuantity>())
                {
                    if (req.Quantity > 0 && GetResourceCount(state, req.Id) < req.Quantity)
                    {
                        return entry.Level;
                    }
                }

                string blueprintToSpend = null;
                if (upgradeCfg.Blueprint > 0)
                {
                    var specificBp = $"BP|{gearId}";
                    var universalBp = GetUniversalBlueprintIdForGear(gearId);
                    if (GetResourceCount(state, specificBp) >= upgradeCfg.Blueprint)
                    {
                        blueprintToSpend = specificBp;
                    }
                    else if (!string.IsNullOrEmpty(universalBp) && GetResourceCount(state, universalBp) >= upgradeCfg.Blueprint)
                    {
                        blueprintToSpend = universalBp;
                    }
                    else
                    {
                        return entry.Level;
                    }
                }

                foreach (var req in upgradeCfg.Resources ?? Enumerable.Empty<RpcResourceQuantity>())
                {
                    if (req.Quantity > 0) TrySpendResource(state, req.Id, req.Quantity);
                }
                if (!string.IsNullOrEmpty(blueprintToSpend) && upgradeCfg.Blueprint > 0)
                {
                    TrySpendResource(state, blueprintToSpend, upgradeCfg.Blueprint);
                }

                var roll = _randomDouble() * 100.0;
                if (roll < upgradeCfg.Rate)
                {
                    entry.Level = nextLevel;
                }
                entry.UpgradeTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                return entry.Level;
            }
        }

        public Task<IEnumerable<string>> CardGacha(ISession session, int quantity = 1)
        {
            var count = Math.Max(1, quantity);
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (!TrySpendResource(state, "R-31", count))
                {
                    throw new ApiResponseException(400, "Quantity balance fail.", 3);
                }

                var drawn = new List<string>();
                var now = DateTime.UtcNow.ToString("O");
                for (int i = 0; i < count; i++)
                {
                    var uc = $"UC-{((int)(_randomDouble() * 10) + 1):00}";
                    var hc = $"HC-{((int)(_randomDouble() * 10) + 1):00}";
                    var cardKey = $"{uc}|{hc}";
                    state.NextSequenceId++;
                    state.Resources.Add(new RpcResource
                    {
                        Id = $"card-{state.NextSequenceId}",
                        ResourceId = cardKey,
                        Name = cardKey,
                        Category = "card",
                        Count = 1,
                        Star = 1,
                        Rarity = 1,
                        Properties = "{}",
                        StartTime = now,
                        UpdateTime = now
                    });
                    drawn.Add(cardKey);
                }

                _storage.SaveState(state);
                return Task.FromResult<IEnumerable<string>>(drawn);
            }
        }

        public Task<IEnumerable<string>> BlueprintGacha(ISession session, int quantity = 1)
        {
            var count = Math.Max(1, quantity);
            var pool = new[] { "BP|E-01", "BP|E-02", "BP|E-03", "BP|E-04" };
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var drawn = new List<string>();
                for (int i = 0; i < count; i++)
                {
                    var bpId = pool[(int)(_randomDouble() * pool.Length) % pool.Length];
                    AddResource(state, bpId, 1, "blueprint");
                    drawn.Add(bpId);
                }
                _storage.SaveState(state);
                return Task.FromResult<IEnumerable<string>>(drawn);
            }
        }

        public Task<IEnumerable<string>> BuildingGacha(ISession session, string resourceId)
        {
            var pool = new[]
            {
                ("BD-02", "Gold Mine", "R-01", "mining"),
                ("BD-03", "Wealth Flow", "R-04", "mining"),
                ("BD-04", "Crystal Quarry", "R-02", "mining"),
                ("BD-05", "Stone Mine", "R-06", "mining"),
                ("BD-06", "Lumber Mill", "R-03", "mining"),
                ("BD-10", "Steel Manufacture", "R-11", "produce")
            };
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (!string.IsNullOrEmpty(resourceId))
                {
                    var costItem = state.Resources.FirstOrDefault(r => r.ResourceId == resourceId && string.Equals(r.Category, "resource", StringComparison.OrdinalIgnoreCase));
                    if (costItem != null && costItem.Count > 0)
                    {
                        costItem.Count = OfflineStorageRepository.ClampNonNegative(costItem.Count - 1);
                    }
                }

                var pick = pool[(int)(_randomDouble() * pool.Length) % pool.Length];
                state.NextSequenceId++;
                var newId = $"bld-{state.NextSequenceId}";
                var now = DateTime.UtcNow.ToString("O");
                var itemSets = pick.Item4 == "produce"
                    ? new List<string> { "produce", "feature" }
                    : new List<string> { pick.Item4 };
                state.Resources.Add(new RpcResource
                {
                    Id = newId,
                    ResourceId = pick.Item1,
                    Name = pick.Item2,
                    Category = "building",
                    Count = 1,
                    Star = 1,
                    Rarity = 1,
                    Properties = OfflineStorageRepository.BuildSimpleRecipeProperties(pick.Item3, pick.Item4 == "produce" ? 99 : 1000),
                    Units = new List<string>(),
                    ItemSets = itemSets,
                    Resources = new Dictionary<string, RpcResourceOnTask>(),
                    PendingResources = new Dictionary<string, int>(),
                    PendingFailResources = new Dictionary<string, int>(),
                    StartTime = now,
                    UpdateTime = now
                });

                _storage.SaveState(state);
                return Task.FromResult<IEnumerable<string>>(new[] { newId });
            }
        }

        public Task<bool> SellRune(ISession session, string[] userResourceIds, int quantity = 0)
        {
            if (userResourceIds == null || userResourceIds.Length == 0) return Task.FromResult(false);
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var sold = 0;
                foreach (var id in userResourceIds)
                {
                    var idx = state.Resources.FindIndex(r => r.Id == id && string.Equals(r.Category, "card", StringComparison.OrdinalIgnoreCase));
                    if (idx < 0) continue;
                    state.Resources.RemoveAt(idx);
                    foreach (var kv in state.UnitCards)
                    {
                        kv.Value.RemoveAll(c => c == id);
                    }
                    sold++;
                }

                if (sold > 0)
                {
                    AddResource(state, "R-01", sold * 100);
                    _storage.SaveState(state);
                }
                return Task.FromResult(sold > 0);
            }
        }

        #endregion

        #region Category A — Modes, Matches, Rewards, Progression

        public Task<RpcIds> GetIdsRandom(ISession session, int count)
        {
            var safeCount = Math.Max(0, count);
            var ids = new List<string>(safeCount);
            for (int i = 0; i < safeCount; i++) ids.Add(Guid.NewGuid().ToString());
            return Task.FromResult(new RpcIds { ids = ids });
        }

        public Task<bool> CreateRsMatchPlayed(ISession session, RsMatch rsMatch)
        {
            if (rsMatch == null) return Task.FromResult(false);
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (string.IsNullOrEmpty(rsMatch.MatchId)) rsMatch.MatchId = Guid.NewGuid().ToString();
                if (string.IsNullOrEmpty(rsMatch.UserId)) rsMatch.UserId = _auth.GetSession().UserId;
                if (string.IsNullOrEmpty(rsMatch.CreateTime)) rsMatch.CreateTime = DateTime.UtcNow.ToString("O");
                state.MatchHistory.Insert(0, rsMatch);
                if (state.MatchHistory.Count > 100) state.MatchHistory.RemoveRange(100, state.MatchHistory.Count - 100);
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<IEnumerable<RsMatch>> ListRsMatchPlayed(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult<IEnumerable<RsMatch>>(CloneJson(state.MatchHistory));
            }
        }

        public Task<IEnumerable<RsMatch>> ListMatchHistory(ISession session, string gameMode)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var list = string.IsNullOrEmpty(gameMode)
                    ? state.MatchHistory
                    : state.MatchHistory.Where(m => string.Equals(m.GameMode, gameMode, StringComparison.OrdinalIgnoreCase)).ToList();
                return Task.FromResult<IEnumerable<RsMatch>>(CloneJson(list));
            }
        }

        public Task<IEnumerable<string>> ListRecentRsMatchPlayed(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult<IEnumerable<string>>(state.MatchHistory.Take(20).Select(m => m.MatchId).ToList());
            }
        }

        public Task<List<RpcResourceQuantity>> MatchReward(ISession session, string matchId)
        {
            var rewards = new List<RpcResourceQuantity>();
            if (string.IsNullOrEmpty(matchId)) return Task.FromResult(rewards);

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (state.ClaimedMatchRewards.Contains(matchId))
                {
                    return Task.FromResult(rewards);
                }

                state.ClaimedMatchRewards.Add(matchId);
                rewards.Add(new RpcResourceQuantity { Id = "R-01", Quantity = 150 });
                rewards.Add(new RpcResourceQuantity { Id = "R-11", Quantity = 5 });
                AddResource(state, "R-01", 150);
                AddResource(state, "R-11", 5);
                _storage.SaveState(state);
                return Task.FromResult(rewards);
            }
        }

        public Task<RpcAccountStats> GetAccountStats(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult(new RpcAccountStats
                {
                    TotalRune = state.Resources.Count(r => string.Equals(r.Category, "card", StringComparison.OrdinalIgnoreCase)),
                    TotalUnit = state.Resources.Count(r => string.Equals(r.Category, "unit", StringComparison.OrdinalIgnoreCase)),
                    TotalBuilding = state.Resources.Count(r => string.Equals(r.Category, "building", StringComparison.OrdinalIgnoreCase)),
                    TotalDaysUp = Math.Max(1, state.TotalDaysUp),
                    TotalMatchComplete = state.MatchHistory.Count,
                    RankInTower = state.TowerEntries.Count > 0 ? 1 : 0,
                    RankInArena = 0,
                    MaxFuelRoguelike = state.MaxFuelRoguelike,
                    MaxWaveDefense = state.MaxWaveDefense,
                    TotalStageComplete = state.ClaimedCampaignRewards.Count,
                    TopUnits = state.Resources
                        .Where(r => string.Equals(r.Category, "unit", StringComparison.OrdinalIgnoreCase))
                        .Take(3)
                        .Select(u => new RpcTopUnit { ResourceId = u.ResourceId, TotalMatch = state.MatchHistory.Count })
                        .ToList()
                });
            }
        }

        public Task<MatchStats> GetMatchStats(ISession session)
        {
            return Task.FromResult(new MatchStats { PvpCounter = 0 });
        }

        public Task<bool> UpdateXp(ISession session, string action, Dictionary<string, object> metadata)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var gain = 25;
                if (metadata != null && metadata.TryGetValue("xp", out var xpObj) && int.TryParse(xpObj?.ToString(), out var customXp) && customXp > 0)
                {
                    gain = customXp;
                }

                state.Hero.Xp += gain;
                while (state.Hero.Xp >= Math.Max(1, state.Hero.NextXp))
                {
                    state.Hero.Xp -= Math.Max(1, state.Hero.NextXp);
                    state.Hero.Level++;
                    state.Hero.NextXp = state.Hero.Level * 100;
                }
                state.Castle.HeroLevel = state.Hero.Level;
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<RpcRoguelike> GetRoguelikeMap(ISession session, string roguelikeId)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                SyncRoguelikeFromMirrorIfMissing(state);

                if (roguelikeId == "-1" && !string.IsNullOrEmpty(state.CurrentRoguelikeId) && state.RoguelikeMaps.TryGetValue(state.CurrentRoguelikeId, out var latest))
                {
                    EnsureRoguelikeRunEntry(state, latest);
                    return Task.FromResult(CloneJson(latest));
                }

                if (!string.IsNullOrEmpty(roguelikeId) && roguelikeId != "-1" && state.RoguelikeMaps.TryGetValue(roguelikeId, out var existing))
                {
                    EnsureRoguelikeRunEntry(state, existing);
                    return Task.FromResult(CloneJson(existing));
                }

                var created = CreateFreshRoguelikeMapAndRun(state, null);
                _storage.SaveState(state);
                return Task.FromResult(CloneJson(created));
            }
        }

        public Task<RpcRoguelike> StartRoguelikeRun(ISession session, string initialMetadataJson = null, bool forceNew = true)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                SyncRoguelikeFromMirrorIfMissing(state);

                if (!forceNew && !string.IsNullOrEmpty(state.CurrentRoguelikeId) &&
                    state.RoguelikeMaps.TryGetValue(state.CurrentRoguelikeId, out var existingMap) &&
                    state.RoguelikeRuns.TryGetValue(state.CurrentRoguelikeId, out var existingRun) &&
                    !existingRun.Ended)
                {
                    return Task.FromResult(CloneJson(existingMap));
                }

                var created = CreateFreshRoguelikeMapAndRun(state, initialMetadataJson);
                _storage.SaveState(state);
                return Task.FromResult(CloneJson(created));
            }
        }

        public Task<OfflineRoguelikeStateSnapshot> GetRoguelikeState(ISession session, string roguelikeId = "-1")
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                SyncRoguelikeFromMirrorIfMissing(state);
                var targetId = string.IsNullOrEmpty(roguelikeId) || roguelikeId == "-1"
                    ? state.CurrentRoguelikeId
                    : roguelikeId;
                OfflineRoguelikeRunState activeRun = null;
                if (!string.IsNullOrEmpty(targetId))
                {
                    if (state.RoguelikeMaps.TryGetValue(targetId, out var mapObj))
                    {
                        activeRun = EnsureRoguelikeRunEntry(state, mapObj);
                    }
                    else
                    {
                        state.RoguelikeRuns.TryGetValue(targetId, out activeRun);
                    }
                }
                return Task.FromResult(CloneJson(new OfflineRoguelikeStateSnapshot
                {
                    CurrentId = targetId ?? string.Empty,
                    ActiveRun = activeRun,
                    ClaimedNodeIds = activeRun?.ClaimedNodeIds != null ? new List<string>(activeRun.ClaimedNodeIds) : new List<string>(),
                    ClaimedNodeKeys = new List<string>(state.ClaimedRoguelikeNodes),
                    Maps = state.RoguelikeMaps,
                    Runs = state.RoguelikeRuns
                }));
            }
        }

        public Task<bool> UpdateRoguelikeMap(ISession session, string roguelikeId, string metaData)
        {
            if (string.IsNullOrEmpty(roguelikeId)) return Task.FromResult(false);
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                SyncRoguelikeFromMirrorIfMissing(state);
                if (!state.RoguelikeMaps.TryGetValue(roguelikeId, out var map))
                {
                    map = new RpcRoguelike { Id = roguelikeId, MapData = "{}" };
                    state.RoguelikeMaps[roguelikeId] = map;
                }
                map.MetaData = metaData ?? "{}";
                state.CurrentRoguelikeId = roguelikeId;
                var run = EnsureRoguelikeRunEntry(state, map);
                SyncRunStateFromMetaData(state, run, map.MetaData);
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<OfflineRoguelikeClaimResult> ClaimRoguelikeNodeReward(
            ISession session,
            string roguelikeId,
            string nodeId,
            string rewardType,
            string rewardId = null,
            int amount = 0,
            List<RpcResourceQuantity> resourceRewards = null,
            string updatedMetaData = null)
        {
            var result = new OfflineRoguelikeClaimResult
            {
                RunId = roguelikeId ?? string.Empty,
                NodeId = nodeId ?? string.Empty,
                RewardType = rewardType ?? string.Empty,
                RewardId = rewardId ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(nodeId))
            {
                return Task.FromResult(result);
            }

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                SyncRoguelikeFromMirrorIfMissing(state);
                var runId = string.IsNullOrWhiteSpace(roguelikeId) ? state.CurrentRoguelikeId : roguelikeId;
                if (string.IsNullOrWhiteSpace(runId))
                {
                    var created = CreateFreshRoguelikeMapAndRun(state, updatedMetaData);
                    runId = created.Id;
                }
                if (!state.RoguelikeMaps.TryGetValue(runId, out var map))
                {
                    map = new RpcRoguelike { Id = runId, MapData = LoadDefaultRoguelikeMapJson(), MetaData = updatedMetaData ?? "{}" };
                    state.RoguelikeMaps[runId] = map;
                }

                var run = EnsureRoguelikeRunEntry(state, map);
                var claimKey = BuildRoguelikeNodeClaimKey(runId, nodeId);
                result.RunId = runId;

                if (state.ClaimedRoguelikeNodes.Contains(claimKey) ||
                    run.ClaimedNodeIds.Contains(nodeId, StringComparer.OrdinalIgnoreCase))
                {
                    result.Claimed = false;
                    result.AlreadyClaimed = true;
                    result.ClaimedNodeIds = new List<string>(run.ClaimedNodeIds);
                    result.RunState = CloneJson(run);
                    return Task.FromResult(result);
                }

                state.ClaimedRoguelikeNodes.Add(claimKey);
                AddUniqueString(run.ClaimedNodeIds, nodeId);
                AddUniqueString(run.PassedNodeIds, nodeId);
                run.CurrentNodeId = nodeId;
                run.UpdatedAt = DateTime.UtcNow.ToString("O");

                var normalizedType = (rewardType ?? string.Empty).Trim().ToLowerInvariant();
                switch (normalizedType)
                {
                    case "relic":
                        if (!string.IsNullOrEmpty(rewardId)) AddUniqueString(run.Relics, rewardId);
                        break;
                    case "rune":
                        if (!string.IsNullOrEmpty(rewardId)) run.Runes.Add(rewardId);
                        break;
                    case "potion":
                        if (!string.IsNullOrEmpty(rewardId)) run.Potions.Add(rewardId);
                        break;
                    case "obol":
                        run.Obol = OfflineStorageRepository.ClampNonNegative(run.Obol + Math.Max(0, amount));
                        break;
                    case "camp":
                    case "bonfire":
                    case "heal":
                        var healRatio = amount > 0 ? amount / 100f : 0.5f;
                        var unitKeys = run.UnitHps.Keys.ToList();
                        foreach (var uk in unitKeys)
                        {
                            if (run.UnitHps[uk] > 0f)
                            {
                                run.UnitHps[uk] = Math.Min(1f, run.UnitHps[uk] + healRatio);
                            }
                        }
                        break;
                    case "boss":
                        run.BossDefeated = true;
                        if (!string.IsNullOrEmpty(rewardId)) AddUniqueString(run.Relics, rewardId);
                        break;
                }

                if (resourceRewards != null)
                {
                    foreach (var r in resourceRewards)
                    {
                        if (r == null || string.IsNullOrEmpty(r.Id) || r.Quantity <= 0) continue;
                        AddResource(state, r.Id, r.Quantity);
                        result.GrantedResources.Add(new RpcResourceQuantity { Id = r.Id, Quantity = r.Quantity });
                    }
                }

                if (!string.IsNullOrEmpty(updatedMetaData))
                {
                    map.MetaData = updatedMetaData;
                    run.MetaData = updatedMetaData;
                    SyncRunStateFromMetaData(state, run, updatedMetaData);
                }

                state.CurrentRoguelikeId = runId;
                _storage.SaveState(state);

                result.Claimed = true;
                result.AlreadyClaimed = false;
                result.ClaimedNodeIds = new List<string>(run.ClaimedNodeIds);
                result.RunState = CloneJson(run);
                return Task.FromResult(result);
            }
        }

        public Task<OfflineRoguelikeClaimResult> ClaimRoguelikeRunReward(
            ISession session,
            string roguelikeId,
            int lightFuel,
            float mapModifier,
            bool isVictory = true)
        {
            var fuel = Math.Max(0, lightFuel);
            var mult = Math.Max(1f, mapModifier);
            var gold = (int)Math.Round(100 * Math.Max(1, fuel) * mult);
            var iron = (int)Math.Round(5 * Math.Max(1, fuel) * mult);

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                SyncRoguelikeFromMirrorIfMissing(state);
                var runId = string.IsNullOrWhiteSpace(roguelikeId) ? state.CurrentRoguelikeId : roguelikeId;
                if (string.IsNullOrWhiteSpace(runId))
                {
                    var created = CreateFreshRoguelikeMapAndRun(state, null);
                    runId = created.Id;
                }
                if (!state.RoguelikeMaps.TryGetValue(runId, out var map))
                {
                    map = new RpcRoguelike { Id = runId, MapData = LoadDefaultRoguelikeMapJson(), MetaData = "{}" };
                    state.RoguelikeMaps[runId] = map;
                }

                var run = EnsureRoguelikeRunEntry(state, map);
                const string runRewardNode = "__run_reward__";
                var claimKey = BuildRoguelikeNodeClaimKey(runId, runRewardNode);
                var now = DateTime.UtcNow.ToString("O");

                run.Ended = true;
                run.Victory = isVictory;
                run.BossDefeated = run.BossDefeated || isVictory;
                run.Status = isVictory ? "completed" : "defeated";
                if (string.IsNullOrEmpty(run.EndedAt)) run.EndedAt = now;
                run.UpdatedAt = now;

                if (state.ClaimedRoguelikeNodes.Contains(claimKey) || run.EndRewardClaimed)
                {
                    _storage.SaveState(state);
                    return Task.FromResult(new OfflineRoguelikeClaimResult
                    {
                        Claimed = false,
                        AlreadyClaimed = true,
                        RunId = runId,
                        NodeId = runRewardNode,
                        RewardType = "run_end",
                        ClaimedNodeIds = new List<string>(run.ClaimedNodeIds),
                        RunState = CloneJson(run)
                    });
                }

                var rewards = new List<RpcResourceQuantity>
                {
                    new RpcResourceQuantity { Id = "R-01", Quantity = gold },
                    new RpcResourceQuantity { Id = "R-11", Quantity = iron }
                };

                state.ClaimedRoguelikeNodes.Add(claimKey);
                AddUniqueString(run.ClaimedNodeIds, runRewardNode);
                run.EndRewardClaimed = true;
                if (fuel > state.MaxFuelRoguelike) state.MaxFuelRoguelike = fuel;
                foreach (var r in rewards) AddResource(state, r.Id, r.Quantity);

                state.CurrentRoguelikeId = runId;
                _storage.SaveState(state);

                return Task.FromResult(new OfflineRoguelikeClaimResult
                {
                    Claimed = true,
                    AlreadyClaimed = false,
                    RunId = runId,
                    NodeId = runRewardNode,
                    RewardType = "run_end",
                    GrantedResources = rewards,
                    ClaimedNodeIds = new List<string>(run.ClaimedNodeIds),
                    RunState = CloneJson(run)
                });
            }
        }

        public Task<List<RpcResourceQuantity>> RoguelikeLootReward(ISession session, int mapModifier)
        {
            var scale = Math.Max(1, mapModifier);
            var rewards = new List<RpcResourceQuantity>
            {
                new RpcResourceQuantity { Id = "R-01", Quantity = 100 * scale },
                new RpcResourceQuantity { Id = "R-11", Quantity = 3 * scale }
            };
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                foreach (var r in rewards) AddResource(state, r.Id, r.Quantity);
                _storage.SaveState(state);
            }
            return Task.FromResult(rewards);
        }

        public async Task<List<RpcResourceQuantity>> RoguelikeLootReward(ISession session, int mapModifier, string roguelikeId, string nodeId)
        {
            var scale = Math.Max(1, mapModifier);
            var planned = new List<RpcResourceQuantity>
            {
                new RpcResourceQuantity { Id = "R-01", Quantity = 100 * scale },
                new RpcResourceQuantity { Id = "R-11", Quantity = 3 * scale }
            };
            var res = await ClaimRoguelikeNodeReward(session, roguelikeId, nodeId, "loot", null, 0, planned, null);
            return res.Claimed ? res.GrantedResources : new List<RpcResourceQuantity>();
        }

        public Task<List<RpcResourceQuantity>> RoguelikeReward(ISession session, int lightFuel, float mapModifier)
        {
            var fuel = Math.Max(0, lightFuel);
            var mult = Math.Max(1f, mapModifier);
            var gold = (int)Math.Round(100 * Math.Max(1, fuel) * mult);
            var iron = (int)Math.Round(5 * Math.Max(1, fuel) * mult);
            var rewards = new List<RpcResourceQuantity>
            {
                new RpcResourceQuantity { Id = "R-01", Quantity = gold },
                new RpcResourceQuantity { Id = "R-11", Quantity = iron }
            };
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                SyncRoguelikeFromMirrorIfMissing(state);
                if (!string.IsNullOrEmpty(state.CurrentRoguelikeId))
                {
                    var claimKey = BuildRoguelikeNodeClaimKey(state.CurrentRoguelikeId, "__run_reward__");
                    if (state.ClaimedRoguelikeNodes.Contains(claimKey))
                    {
                        return Task.FromResult(new List<RpcResourceQuantity>());
                    }

                    state.ClaimedRoguelikeNodes.Add(claimKey);
                    if (state.RoguelikeMaps.TryGetValue(state.CurrentRoguelikeId, out var map))
                    {
                        var run = EnsureRoguelikeRunEntry(state, map);
                        AddUniqueString(run.ClaimedNodeIds, "__run_reward__");
                        run.EndRewardClaimed = true;
                        run.Ended = true;
                        if (string.IsNullOrEmpty(run.EndedAt)) run.EndedAt = DateTime.UtcNow.ToString("O");
                        run.UpdatedAt = DateTime.UtcNow.ToString("O");
                        if (string.Equals(run.Status, "active", StringComparison.OrdinalIgnoreCase))
                        {
                            run.Status = "completed";
                        }
                    }
                }
                if (fuel > state.MaxFuelRoguelike) state.MaxFuelRoguelike = fuel;
                foreach (var r in rewards) AddResource(state, r.Id, r.Quantity);
                _storage.SaveState(state);
            }
            return Task.FromResult(rewards);
        }

        public Task<OfflineCampaignData> GetCampaignProgress(ISession session)
        {
            lock (_lock)
            {
                var data = _storage.LoadCampaignData();
                var state = _storage.LoadOrCreateState();
                foreach (var key in state.ClaimedCampaignRewards)
                {
                    if (!string.IsNullOrEmpty(key) && !data.ClaimedRewards.Contains(key, StringComparer.OrdinalIgnoreCase))
                    {
                        data.ClaimedRewards.Add(key);
                    }
                }
                return Task.FromResult(CloneJson(data));
            }
        }

        public Task<OfflineCampaignClearResult> RecordCampaignStageClear(
            ISession session,
            string campaignId,
            string stageId,
            string mode,
            int stars,
            string rank = null,
            bool claimFirstClearReward = true)
        {
            var safeMapId = campaignId ?? string.Empty;
            var safeStageId = stageId ?? string.Empty;
            var normalizedMode = string.IsNullOrWhiteSpace(mode) ? "easy" : mode.Trim().ToLowerInvariant();
            var clampedStars = Math.Max(0, Math.Min(3, stars));
            var normalizedRank = NormalizeCampaignRank(rank, clampedStars);
            var result = new OfflineCampaignClearResult
            {
                CampaignId = safeMapId,
                StageId = safeStageId,
                Mode = normalizedMode,
                BestStars = clampedStars,
                BestRank = normalizedRank
            };

            if (string.IsNullOrEmpty(safeStageId))
            {
                return Task.FromResult(result);
            }

            var claimKey = BuildCampaignClaimKey(safeMapId, safeStageId, normalizedMode);
            var now = DateTime.UtcNow.ToString("O");

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var campaignData = _storage.LoadCampaignData();
                var alreadyClaimed = state.ClaimedCampaignRewards.Contains(claimKey) ||
                                     campaignData.ClaimedRewards.Contains(claimKey, StringComparer.OrdinalIgnoreCase);

                var stageProgress = GetOrCreateCampaignStage(campaignData, safeMapId, safeStageId);
                stageProgress.Cleared = true;
                stageProgress.BestStars = Math.Max(stageProgress.BestStars, clampedStars);
                stageProgress.BestRank = PickBestCampaignRank(stageProgress.BestRank, normalizedRank);
                stageProgress.ClearCount++;
                stageProgress.CompletedAt = now;

                if (!stageProgress.Modes.TryGetValue(normalizedMode, out var modeProgress) || modeProgress == null)
                {
                    modeProgress = new OfflineCampaignModeProgress { Mode = normalizedMode };
                    stageProgress.Modes[normalizedMode] = modeProgress;
                }
                modeProgress.Cleared = true;
                modeProgress.BestStars = Math.Max(modeProgress.BestStars, clampedStars);
                modeProgress.BestRank = PickBestCampaignRank(modeProgress.BestRank, normalizedRank);
                modeProgress.ClearCount++;
                modeProgress.CompletedAt = now;

                if (claimFirstClearReward && !alreadyClaimed)
                {
                    var rewards = LookupCampaignStageReward(safeStageId, normalizedMode);
                    state.ClaimedCampaignRewards.Add(claimKey);
                    if (!campaignData.ClaimedRewards.Contains(claimKey, StringComparer.OrdinalIgnoreCase))
                    {
                        campaignData.ClaimedRewards.Add(claimKey);
                    }
                    stageProgress.FirstClearRewardClaimed = true;
                    modeProgress.FirstClearRewardClaimed = true;
                    foreach (var kv in rewards)
                    {
                        AddResource(state, kv.Key, Math.Max(0, kv.Value));
                    }
                    result.FirstClearRewardGranted = true;
                    result.AlreadyClaimed = false;
                    result.Rewards = rewards;
                }
                else
                {
                    if (alreadyClaimed)
                    {
                        state.ClaimedCampaignRewards.Add(claimKey);
                        if (!campaignData.ClaimedRewards.Contains(claimKey, StringComparer.OrdinalIgnoreCase))
                        {
                            campaignData.ClaimedRewards.Add(claimKey);
                        }
                        stageProgress.FirstClearRewardClaimed = true;
                        modeProgress.FirstClearRewardClaimed = true;
                    }
                    result.FirstClearRewardGranted = false;
                    result.AlreadyClaimed = alreadyClaimed;
                    result.Rewards = new Dictionary<string, int>();
                }

                result.BestStars = modeProgress.BestStars;
                result.BestRank = modeProgress.BestRank;
                result.ClearCount = modeProgress.ClearCount;

                if (!string.IsNullOrEmpty(safeMapId)) campaignData.CurrentMapId = safeMapId;
                _storage.SaveState(state);
                _storage.SaveCampaignData(campaignData);
                return Task.FromResult(result);
            }
        }

        public Task<Dictionary<string, int>> CampaignReward(ISession session, string campaignId, string stageId, string mode, bool claim = true)
        {
            var rewards = LookupCampaignStageReward(stageId, mode);
            if (!claim || string.IsNullOrEmpty(stageId))
            {
                return Task.FromResult(rewards);
            }

            var safeMapId = campaignId ?? string.Empty;
            var normalizedMode = string.IsNullOrWhiteSpace(mode) ? "easy" : mode.Trim().ToLowerInvariant();
            var claimKey = BuildCampaignClaimKey(safeMapId, stageId, normalizedMode);
            var now = DateTime.UtcNow.ToString("O");

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var campaignData = _storage.LoadCampaignData();
                var alreadyClaimed = state.ClaimedCampaignRewards.Contains(claimKey) ||
                                     campaignData.ClaimedRewards.Contains(claimKey, StringComparer.OrdinalIgnoreCase);

                var stageProgress = GetOrCreateCampaignStage(campaignData, safeMapId, stageId);
                stageProgress.Cleared = true;
                stageProgress.ClearCount++;
                stageProgress.CompletedAt = now;
                stageProgress.FirstClearRewardClaimed = true;

                if (!stageProgress.Modes.TryGetValue(normalizedMode, out var modeProgress) || modeProgress == null)
                {
                    modeProgress = new OfflineCampaignModeProgress { Mode = normalizedMode };
                    stageProgress.Modes[normalizedMode] = modeProgress;
                }
                modeProgress.Cleared = true;
                modeProgress.ClearCount++;
                modeProgress.CompletedAt = now;
                modeProgress.FirstClearRewardClaimed = true;

                if (alreadyClaimed)
                {
                    // Repeat clear grants reduced farming gold only, preventing duplicate first-clear reward exploit
                    var repeat = new Dictionary<string, int> { ["R-01"] = Math.Max(50, rewards.TryGetValue("R-01", out var g) ? g / 4 : 50) };
                    AddResource(state, "R-01", repeat["R-01"]);
                    state.ClaimedCampaignRewards.Add(claimKey);
                    if (!campaignData.ClaimedRewards.Contains(claimKey, StringComparer.OrdinalIgnoreCase))
                    {
                        campaignData.ClaimedRewards.Add(claimKey);
                    }
                    _storage.SaveState(state);
                    _storage.SaveCampaignData(campaignData);
                    return Task.FromResult(repeat);
                }

                state.ClaimedCampaignRewards.Add(claimKey);
                if (!campaignData.ClaimedRewards.Contains(claimKey, StringComparer.OrdinalIgnoreCase))
                {
                    campaignData.ClaimedRewards.Add(claimKey);
                }
                foreach (var kv in rewards)
                {
                    AddResource(state, kv.Key, Math.Max(0, kv.Value));
                }
                _storage.SaveState(state);
                _storage.SaveCampaignData(campaignData);
                return Task.FromResult(rewards);
            }
        }

        public Task<Tuple<RpcWaveDefense, RpcWaveDefense>> GetWaveDefenseDaily(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                EnsureDailyTicketsReset(state);
                var goodDesc = "Ignis allied Heroes gain 30% ATK.";
                var badDesc = "Enemies gain 15% ATK.";

                var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/WaveDefenseBuffDebuff");
                if (!string.IsNullOrEmpty(raw))
                {
                    try
                    {
                        var en = JObject.Parse(raw)["en"] as JObject;
                        if (en != null)
                        {
                            goodDesc = en[state.ActiveWaveGoodId]?.ToString() ?? goodDesc;
                            badDesc = en[state.ActiveWaveBadId]?.ToString() ?? badDesc;
                        }
                    }
                    catch { /* Use fallback descriptions */ }
                }

                return Task.FromResult(Tuple.Create(
                    new RpcWaveDefense { Id = state.ActiveWaveGoodId, Type = "good", Description = goodDesc },
                    new RpcWaveDefense { Id = state.ActiveWaveBadId, Type = "bad", Description = badDesc }
                ));
            }
        }

        public Task<bool> UseWaveDefense(ISession session, string waveType = "wave_defense")
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                EnsureDailyTicketsReset(state);
                if (string.Equals(waveType, "light_fuel", StringComparison.OrdinalIgnoreCase))
                {
                    if (state.LightFuelTickets <= 0) return Task.FromResult(false);
                    state.LightFuelTickets = OfflineStorageRepository.ClampNonNegative(state.LightFuelTickets - 1);
                }
                else
                {
                    if (state.WaveDefenseTickets <= 0) return Task.FromResult(false);
                    state.WaveDefenseTickets = OfflineStorageRepository.ClampNonNegative(state.WaveDefenseTickets - 1);
                }
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<Dictionary<string, int>> WaveDefenseReward(ISession session, int totalWave)
        {
            var waves = Math.Max(0, totalWave);
            var rewards = new Dictionary<string, int>
            {
                ["R-01"] = waves * 120,
                ["R-11"] = waves * 4,
                ["R-02"] = waves >= 5 ? waves * 2 : 0
            };
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (waves > state.MaxWaveDefense) state.MaxWaveDefense = waves;
                foreach (var kv in rewards)
                {
                    if (kv.Value > 0) AddResource(state, kv.Key, kv.Value);
                }
                _storage.SaveState(state);
            }
            return Task.FromResult(rewards);
        }

        public Task<IEnumerable<string>> WaveDefenseTicket(ISession session, string waveType = "wave_defense")
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                EnsureDailyTicketsReset(state);
                var count = string.Equals(waveType, "light_fuel", StringComparison.OrdinalIgnoreCase)
                    ? state.LightFuelTickets
                    : state.WaveDefenseTickets;
                var tickets = Enumerable.Range(1, count).Select(i => $"{waveType}-{i}").ToList();
                return Task.FromResult<IEnumerable<string>>(tickets);
            }
        }

        public Task<bool> UseLightFuel(ISession session) => UseWaveDefense(session, "light_fuel");
        public Task<IEnumerable<string>> LightFuelTicket(ISession session) => WaveDefenseTicket(session, "light_fuel");

        public Task<RpcResponseClimb> ListTowerClimb(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var userId = _auth.GetSession().UserId;
                var owner = state.TowerEntries.FirstOrDefault(e => e.UserId == userId)
                            ?? new RpcTowerClimb { UserId = userId, Rank = Math.Max(1, state.TowerEntries.Count + 1), Metadata = state.TowerOwnerMetadata };
                var ordered = state.TowerEntries.OrderBy(e => e.Rank).ToArray();
                return Task.FromResult(new RpcResponseClimb
                {
                    OwnerData = CloneJson(owner),
                    Data = CloneJson(ordered)
                });
            }
        }

        public Task<RpcResponseClimb> ListTowerClimbAroundUser(ISession session) => ListTowerClimb(session);

        public Task<bool> RegisterTowerClimb(ISession session, object payload = null)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var userId = _auth.GetSession().UserId;
                var meta = payload != null ? JsonConvert.SerializeObject(payload) : state.TowerOwnerMetadata;
                if (string.IsNullOrEmpty(meta)) meta = "{}";
                state.TowerOwnerMetadata = meta;
                var existing = state.TowerEntries.FirstOrDefault(e => e.UserId == userId);
                if (existing == null)
                {
                    var nextRank = state.TowerEntries.Count > 0 ? state.TowerEntries.Max(e => e.Rank) + 1 : 1;
                    state.TowerEntries.Add(new RpcTowerClimb { UserId = userId, Rank = nextRank, Metadata = meta });
                }
                else
                {
                    existing.Metadata = meta;
                }
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<bool> StoreDataTowerClimb(ISession session, object payload = null) => RegisterTowerClimb(session, payload);

        public Task<bool> UpdateTowerClimb(ISession session, string opponentId)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var userId = _auth.GetSession().UserId;
                var owner = state.TowerEntries.FirstOrDefault(e => e.UserId == userId);
                if (owner == null)
                {
                    var nextRank = state.TowerEntries.Count > 0 ? state.TowerEntries.Max(e => e.Rank) + 1 : 1;
                    owner = new RpcTowerClimb { UserId = userId, Rank = nextRank, Metadata = state.TowerOwnerMetadata };
                    state.TowerEntries.Add(owner);
                }

                if (!string.IsNullOrEmpty(opponentId))
                {
                    var opponent = state.TowerEntries.FirstOrDefault(e => string.Equals(e.UserId, opponentId, StringComparison.OrdinalIgnoreCase));
                    if (opponent != null && owner.Rank > opponent.Rank)
                    {
                        var oldOwnerRank = owner.Rank;
                        owner.Rank = opponent.Rank;
                        opponent.Rank = oldOwnerRank;
                        owner.Metadata = SyncMetadataRank(owner.Metadata, owner.Rank);
                        opponent.Metadata = SyncMetadataRank(opponent.Metadata, opponent.Rank);
                        state.TowerOwnerMetadata = owner.Metadata;
                    }
                }

                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        #endregion

        #region Category B — Safe Offline Stubs

        public Task<bool> DataLog(ISession session, object payload)
        {
            _guard.RecordStubbed("DataLog");
            return Task.FromResult(true);
        }

        public Task<string> GetParameter(string key)
        {
            _guard.RecordStubbed($"GetParameter:{key}");
            switch (key)
            {
                case "game_config":
                    return Task.FromResult(JsonConvert.SerializeObject(new
                    {
                        debug_mode = false,
                        debug_users = Array.Empty<string>(),
                        drag_merge_delay = 0.25f,
                        unit_info = true
                    }));
                case "unit_level_upgrade_resource":
                    return Task.FromResult(JsonConvert.SerializeObject(new
                    {
                        unit_level_upgrade_resource = Array.Empty<object>()
                    }));
                default:
                    return Task.FromResult(string.Empty);
            }
        }

        public Task<IEnumerable<RpcParameter>> GetParameters()
        {
            _guard.RecordStubbed("GetParameters");
            return Task.FromResult<IEnumerable<RpcParameter>>(Array.Empty<RpcParameter>());
        }

        public Task<RpcServerInfo> GetServerInfo()
        {
            _guard.RecordStubbed("GetServerInfo");
            return Task.FromResult(new RpcServerInfo
            {
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });
        }

        public Task<IEnumerable<RpcUserInfo>> GetUsersInfo(ISession session, string[] ids)
        {
            _guard.RecordStubbed("GetUsersInfo");
            var account = _auth.GetAccount();
            var list = new List<RpcUserInfo>();
            if (ids == null || ids.Contains(account.User.Id))
            {
                list.Add(new RpcUserInfo
                {
                    Id = account.User.Id,
                    UserName = account.User.Username,
                    DisplayName = account.User.DisplayName,
                    AvatarUrl = account.User.AvatarUrl,
                    AvatarFrameUrl = account.User.AvatarFrameUrl,
                    Level = _storage.LoadOrCreateState().Hero.Level
                });
            }
            if (ids != null)
            {
                foreach (var id in ids)
                {
                    var bot = OfflineAuthProvider.FindTowerBot(id);
                    if (bot == null) continue;
                    list.Add(new RpcUserInfo
                    {
                        Id = bot.UserId,
                        UserName = bot.Username,
                        DisplayName = bot.DisplayName,
                        AvatarUrl = bot.AvatarUrl,
                        AvatarFrameUrl = bot.AvatarFrame.ToString(),
                        Level = bot.Level
                    });
                }
            }
            return Task.FromResult<IEnumerable<RpcUserInfo>>(list);
        }

        public Task<RpcAccountInfo> GetAccountInfo(ISession session)
        {
            _guard.RecordStubbed("GetAccountInfo");
            var account = _auth.GetAccount();
            var hero = _storage.LoadOrCreateState().Hero;
            return Task.FromResult(new RpcAccountInfo
            {
                Id = account.User.Id,
                UserName = account.User.Username,
                DisplayName = account.User.DisplayName,
                AvatarUrl = account.User.AvatarUrl,
                AvatarFrameUrl = account.User.AvatarFrameUrl,
                Level = hero.Level,
                Xp = hero.Xp
            });
        }

        public Task<IEnumerable<RpcDailyReward>> ListDailyReward(ISession session)
        {
            _guard.RecordStubbed("ListDailyReward");
            return Task.FromResult<IEnumerable<RpcDailyReward>>(Array.Empty<RpcDailyReward>());
        }

        public Task<bool> ClaimDailyReward(ISession session)
        {
            _guard.RecordStubbed("ClaimDailyReward");
            return Task.FromResult(false);
        }

        public Task<Dictionary<string, RpcAchievements>> ListAchievement(ISession session, string achievementId = "", string category = "")
        {
            _guard.RecordStubbed("ListAchievement");
            return Task.FromResult(new Dictionary<string, RpcAchievements>());
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimAchievement(ISession session, string achievementId)
        {
            _guard.RecordStubbed("ClaimAchievement");
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(Array.Empty<RpcClaimAchievement>());
        }

        public Task<Dictionary<string, RpcAchievements>> ListHeroLevelAchievement(ISession session)
        {
            _guard.RecordStubbed("ListHeroLevelAchievement");
            return Task.FromResult(new Dictionary<string, RpcAchievements>());
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimHeroLevelAchievement(ISession session, string heroLevelId)
        {
            _guard.RecordStubbed("ClaimHeroLevelAchievement");
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(Array.Empty<RpcClaimAchievement>());
        }

        #endregion

        #region Category C — Offline Disabled

        public Task<bool> UpdateAccount(ISession session, string json)
        {
            _guard.RecordBlocked("UpdateAccount");
            return Task.FromResult(false);
        }

        public Task<bool> UpdateWallet(ISession session, Dictionary<string, long> changeSet, Dictionary<string, object> metadata)
        {
            _guard.RecordBlocked("UpdateWallet");
            return Task.FromResult(false);
        }

        public Task<bool> ChangePassword(ISession session, string currentPassword, string password)
        {
            _guard.RecordBlocked("ChangePassword");
            return Task.FromResult(false);
        }

        public Task<bool> DeleteAccount(ISession session)
        {
            _guard.RecordBlocked("DeleteAccount");
            return Task.FromResult(false);
        }

        public Task<bool> SendOtp(string email)
        {
            _guard.RecordBlocked("SendOtp");
            return Task.FromResult(false);
        }

        public Task<bool> SendOtpLink(string email)
        {
            _guard.RecordBlocked("SendOtpLink");
            return Task.FromResult(false);
        }

        public Task<bool> SendResetOtp(string email)
        {
            _guard.RecordBlocked("SendResetOtp");
            return Task.FromResult(false);
        }

        public Task<bool> VerifyResetOtp(string email, string otp, string password)
        {
            _guard.RecordBlocked("VerifyResetOtp");
            return Task.FromResult(false);
        }

        public Task<bool> UpdateAccountInfo(ISession session, string displayName, string avatarUrl, string avatarFrameUrl)
        {
            _guard.RecordBlocked("UpdateAccountInfo");
            return Task.FromResult(false);
        }

        public Task<RpcMatch> CreateMatch(ISession session, object payload)
        {
            _guard.RecordBlocked("CreateMatch");
            return Task.FromResult<RpcMatch>(null);
        }

        public Task<bool> ChallengeMatch(ISession session, string matchId, string receiverId, string password = null)
        {
            _guard.RecordBlocked("ChallengeMatch");
            return Task.FromResult(false);
        }

        public Task<bool> CancelChallengeMatch(ISession session, string matchId, string receiverId)
        {
            _guard.RecordBlocked("CancelChallengeMatch");
            return Task.FromResult(false);
        }

        public Task<bool> AddChallenge(ISession session, string achievementId)
        {
            _guard.RecordBlocked("AddChallenge");
            return Task.FromResult(false);
        }

        public Task<bool> DeleteChallenge(ISession session, string achievementId)
        {
            _guard.RecordBlocked("DeleteChallenge");
            return Task.FromResult(false);
        }

        public Task ClaimArenaReward(ISession session, string indexReward)
        {
            _guard.RecordBlocked("ClaimArenaReward");
            return Task.CompletedTask;
        }

        public Task<object> GetOpponentData(ISession session, string userId)
        {
            _guard.RecordBlocked("GetOpponentData");
            return Task.FromResult<object>(null);
        }

        public Task<RpcResponseOpponentData> GetOpponentData2(ISession session, string userId)
        {
            var bot = OfflineAuthProvider.FindTowerBot(userId);
            if (bot != null)
            {
                return Task.FromResult(BuildTowerBotOpponentData(bot));
            }

            _guard.RecordBlocked("GetOpponentData2");
            return Task.FromResult(new RpcResponseOpponentData
            {
                Units = Array.Empty<RpcResource>(),
                Cards = Array.Empty<RpcResource>(),
                UnitCards = Array.Empty<RpcResourceUnitCard>(),
                GearLevels = Array.Empty<RpcGearLevel>()
            });
        }

        public Task<IEnumerable<string>> ListChannelByMode(ISession session, string roomName, int mode = 4)
        {
            _guard.RecordBlocked("ListChannelByMode");
            return Task.FromResult<IEnumerable<string>>(Array.Empty<string>());
        }

        public Task<IEnumerable<RpcMatch>> ListMatch(ISession session, string query)
        {
            _guard.RecordBlocked("ListMatch");
            return Task.FromResult<IEnumerable<RpcMatch>>(Array.Empty<RpcMatch>());
        }

        public Task<IEnumerable<string>> ListUserBySearch(ISession session, string kw)
        {
            _guard.RecordBlocked("ListUserBySearch");
            return Task.FromResult<IEnumerable<string>>(Array.Empty<string>());
        }

        public Task<IEnumerable<RpcLeaderboard>> ListLeaderBoard(ISession session)
        {
            _guard.RecordBlocked("ListLeaderBoard");
            return Task.FromResult<IEnumerable<RpcLeaderboard>>(Array.Empty<RpcLeaderboard>());
        }

        public Task<bool> UnBlockFriend(ISession session, string userId)
        {
            _guard.RecordBlocked("UnBlockFriend");
            return Task.FromResult(false);
        }

        public Task<bool> ReportAbuse(ISession session, string content)
        {
            _guard.RecordBlocked("ReportAbuse");
            return Task.FromResult(false);
        }

        public Task<RpcResponseBetOpponentData> GetBetOpponentData(ISession session, string bettingMatchId)
        {
            _guard.RecordBlocked("GetBetOpponentData");
            return Task.FromResult(new RpcResponseBetOpponentData());
        }

        public Task<Tuple<BettingMatch, BettingPlace>> GetBettingMatch(ISession session)
        {
            _guard.RecordBlocked("GetBettingMatch");
            return Task.FromResult(Tuple.Create<BettingMatch, BettingPlace>(null, null));
        }

        public Task<bool> PlaceBettingMatch(ISession session, string bettingMatchId, string betUserId)
        {
            _guard.RecordBlocked("PlaceBettingMatch");
            return Task.FromResult(false);
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimBettingMatch(ISession session)
        {
            _guard.RecordBlocked("ClaimBettingMatch");
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(Array.Empty<RpcClaimAchievement>());
        }

        public Task<IEnumerable<BattlePass>> GetBattlePasses(ISession session)
        {
            _guard.RecordBlocked("GetBattlePasses");
            return Task.FromResult<IEnumerable<BattlePass>>(Array.Empty<BattlePass>());
        }

        public Task<bool> BuyBattlePassLevel(ISession session, string battlePassId, int numLevel)
        {
            _guard.RecordBlocked("BuyBattlePassLevel");
            return Task.FromResult(false);
        }

        public Task<bool> UnlockBattlePassPremium(ISession session, string battlePassId, bool isPremiumPlus)
        {
            _guard.RecordBlocked("UnlockBattlePassPremium");
            return Task.FromResult(false);
        }

        public Task<bool> BuyItemIAP(ISession session, string store, string productId, string transactionId, string metaData)
        {
            _guard.RecordBlocked("BuyItemIAP", "IAP disabled offline");
            return Task.FromResult(false);
        }

        public Task<IEnumerable<string>> TestApi(ISession session, string resourceId)
        {
            _guard.RecordBlocked("TestApi");
            return Task.FromResult<IEnumerable<string>>(Array.Empty<string>());
        }

        #endregion

        #region Helpers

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

            return CloneJson(query.ToList());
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
            return true;
        }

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

        private static string RollUnitIdForEgg(string unitEggId, Func<double> rng)
        {
            string[] pool;
            switch ((unitEggId ?? string.Empty).ToUpperInvariant())
            {
                case "UNIT-1": pool = new[] { "U-02", "U-05", "U-06", "U-19" }; break; // Earth
                case "UNIT-2": pool = new[] { "U-03", "U-07", "U-14" }; break;         // Water
                case "UNIT-3": pool = new[] { "U-12", "U-17" }; break;                 // Fire
                case "UNIT-4": pool = new[] { "U-01", "U-11", "U-18" }; break;         // Wind
                default:
                    pool = new[] { "U-01", "U-02", "U-03", "U-05", "U-06", "U-07", "U-11", "U-12", "U-14", "U-17", "U-18", "U-19" };
                    break;
            }
            var roll = rng != null ? Math.Max(0.0, Math.Min(0.999999, rng())) : 0.0;
            var idx = (int)(roll * pool.Length) % pool.Length;
            return pool[idx];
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

        private static string GetUniversalBlueprintIdForGear(string gearId)
        {
            string slot = null;
            var unitsRaw = OfflineStorageRepository.TryLoadResourceText("Jsons/Units");
            if (!string.IsNullOrEmpty(unitsRaw))
            {
                try
                {
                    var gears = JObject.Parse(unitsRaw)["gears"] as JArray;
                    var match = gears?.FirstOrDefault(g => string.Equals(g["id"]?.ToString(), gearId, StringComparison.OrdinalIgnoreCase));
                    slot = match?["slot"]?.ToString()?.Trim().ToLowerInvariant();
                }
                catch { /* Fallback below */ }
            }

            switch (slot)
            {
                case "weapon": return "R-20";
                case "armor": return "R-21";
                case "ring": return "R-22";
                case "talisman": return "R-23";
                default: return "R-20";
            }
        }

        private static void EnsureDailyTicketsReset(OfflineBackendState state)
        {
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (state.LastTicketResetDate != today)
            {
                state.LastTicketResetDate = today;
                state.ActiveWaveDate = today;
                state.WaveDefenseTickets = Math.Max(3, state.WaveDefenseTickets);
                state.LightFuelTickets = Math.Max(3, state.LightFuelTickets);
                state.TotalDaysUp++;
            }
        }

        private static Dictionary<string, int> LookupCampaignStageReward(string stageId, string mode)
        {
            var rewards = new Dictionary<string, int> { ["R-01"] = 250, ["R-02"] = 1, ["R-11"] = 1 };
            var mult = (mode ?? "easy").ToLowerInvariant() switch
            {
                "normal" => 2,
                "hard" => 3,
                _ => 1
            };

            var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/Campaigns");
            if (!string.IsNullOrEmpty(raw) && !string.IsNullOrEmpty(stageId))
            {
                try
                {
                    var stages = JObject.Parse(raw)["campaigns"] as JArray;
                    var stage = stages?.FirstOrDefault(s => string.Equals(s["id"]?.ToString(), stageId, StringComparison.OrdinalIgnoreCase));
                    if (stage != null)
                    {
                        rewards["R-01"] = Math.Max(1, (stage["gold"]?.Value<int>() ?? 250) * mult);
                        var crystalId = stage["crystalId"]?.ToString();
                        var crystalDrop = (stage["crystalDrop"]?.Value<int>() ?? 1) * mult;
                        if (!string.IsNullOrEmpty(crystalId)) rewards[crystalId] = crystalDrop;
                        var ironId = stage["ironId"]?.ToString();
                        var ironDrop = (stage["ironDrop"]?.Value<int>() ?? 1) * mult;
                        if (!string.IsNullOrEmpty(ironId)) rewards[ironId] = ironDrop;
                    }
                }
                catch { /* Keep defaults */ }
            }
            return rewards;
        }

        private static string SyncMetadataRank(string metadataJson, long rank)
        {
            if (string.IsNullOrWhiteSpace(metadataJson))
            {
                return JsonConvert.SerializeObject(new { rank });
            }
            try
            {
                var obj = JObject.Parse(metadataJson);
                obj["rank"] = rank;
                return obj.ToString(Formatting.None);
            }
            catch
            {
                return metadataJson;
            }
        }

        private static RpcResponseOpponentData BuildTowerBotOpponentData(OfflineAuthProvider.TowerBotProfile bot)
        {
            var now = DateTime.UtcNow.ToString("O");
            var units = new List<RpcResource>();
            var cards = new List<RpcResource>();
            var unitCards = new List<RpcResourceUnitCard>();
            var gearLevels = new List<RpcGearLevel>();
            var cardPool = new[] { "UC-01|HC-01", "UC-02|HC-02", "UC-03|HC-03" };

            for (int i = 0; i < bot.UnitResourceIds.Length; i++)
            {
                var unitResId = bot.UnitResourceIds[i];
                var unitInstId = (bot.UnitInstanceIds != null && i < bot.UnitInstanceIds.Length)
                    ? bot.UnitInstanceIds[i]
                    : $"{bot.UserId}-u{i + 1}";
                var cardKey = cardPool[i % cardPool.Length];
                var cardInstId = $"{bot.UserId}-c{i + 1}";

                units.Add(new RpcResource
                {
                    Id = unitInstId,
                    ResourceId = unitResId,
                    Name = LookupUnitName(unitResId),
                    Category = "unit",
                    Count = 1,
                    Star = Math.Max(1, Math.Min(5, 5 - bot.Rank + 1)),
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

                cards.Add(new RpcResource
                {
                    Id = cardInstId,
                    ResourceId = cardKey,
                    Name = cardKey,
                    Category = "card",
                    Count = 1,
                    Star = 1,
                    Rarity = 1,
                    Properties = "{}",
                    StartTime = now,
                    UpdateTime = now
                });

                unitCards.Add(new RpcResourceUnitCard
                {
                    Id = cardInstId,
                    ResourceId = cardKey,
                    UnitResourceId = unitInstId
                });
            }

            return new RpcResponseOpponentData
            {
                Units = units,
                Cards = cards,
                UnitCards = unitCards,
                GearLevels = gearLevels
            };
        }

        private static string BuildCampaignClaimKey(string campaignId, string stageId, string mode)
        {
            return $"{campaignId ?? string.Empty}|{stageId ?? string.Empty}|{(mode ?? "easy").Trim()}".ToLowerInvariant();
        }

        private static OfflineCampaignStageProgress GetOrCreateCampaignStage(OfflineCampaignData data, string mapId, string stageId)
        {
            data.Stages ??= new Dictionary<string, OfflineCampaignStageProgress>(StringComparer.OrdinalIgnoreCase);
            if (!data.Stages.TryGetValue(stageId, out var stage) || stage == null)
            {
                stage = new OfflineCampaignStageProgress
                {
                    StageId = stageId,
                    MapId = mapId ?? string.Empty,
                    Modes = new Dictionary<string, OfflineCampaignModeProgress>(StringComparer.OrdinalIgnoreCase)
                };
                data.Stages[stageId] = stage;
            }
            else
            {
                stage.StageId = string.IsNullOrEmpty(stage.StageId) ? stageId : stage.StageId;
                if (!string.IsNullOrEmpty(mapId) && string.IsNullOrEmpty(stage.MapId)) stage.MapId = mapId;
                stage.Modes ??= new Dictionary<string, OfflineCampaignModeProgress>(StringComparer.OrdinalIgnoreCase);
            }
            return stage;
        }

        private static string NormalizeCampaignRank(string rank, int stars)
        {
            if (!string.IsNullOrWhiteSpace(rank))
            {
                return rank.Trim().ToUpperInvariant();
            }
            if (stars >= 3) return "S";
            if (stars == 2) return "A";
            if (stars == 1) return "B";
            return "D";
        }

        private static int GetCampaignRankPriority(string rank)
        {
            switch ((rank ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "S": return 5;
                case "A": return 4;
                case "B": return 3;
                case "C": return 2;
                case "D": return 1;
                case "F": return 0;
                default: return -1;
            }
        }

        private static string PickBestCampaignRank(string existingRank, string candidateRank)
        {
            if (string.IsNullOrWhiteSpace(candidateRank)) return existingRank ?? string.Empty;
            if (string.IsNullOrWhiteSpace(existingRank)) return candidateRank.Trim().ToUpperInvariant();
            return GetCampaignRankPriority(candidateRank) >= GetCampaignRankPriority(existingRank)
                ? candidateRank.Trim().ToUpperInvariant()
                : existingRank.Trim().ToUpperInvariant();
        }

        private static string BuildRoguelikeNodeClaimKey(string roguelikeId, string nodeId)
        {
            return $"{roguelikeId ?? string.Empty}|{nodeId ?? string.Empty}".ToLowerInvariant();
        }

        private static string LoadDefaultRoguelikeMapJson()
        {
            return OfflineStorageRepository.TryLoadResourceText("Jsons/DemoRougelikeMapData2")
                   ?? OfflineStorageRepository.TryLoadResourceText("Jsons/DemoRougelikeMapData")
                   ?? "{}";
        }

        private static void AddUniqueString(List<string> list, string value)
        {
            if (list == null || string.IsNullOrEmpty(value)) return;
            if (!list.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(value);
            }
        }

        private static RpcRoguelike CreateFreshRoguelikeMapAndRun(OfflineBackendState state, string initialMetadataJson)
        {
            var mapData = LoadDefaultRoguelikeMapJson();
            var newId = Guid.NewGuid().ToString("N");
            var safeMeta = string.IsNullOrWhiteSpace(initialMetadataJson) ? "{}" : initialMetadataJson;
            var created = new RpcRoguelike
            {
                Id = newId,
                MapData = mapData,
                MetaData = safeMeta
            };
            state.CurrentRoguelikeId = newId;
            state.RoguelikeMaps[newId] = created;

            var run = new OfflineRoguelikeRunState
            {
                RunId = newId,
                Status = "active",
                CurrentMapPos = "0,0",
                LightFuel = state.LightFuelTickets,
                StartedAt = DateTime.UtcNow.ToString("O"),
                UpdatedAt = DateTime.UtcNow.ToString("O"),
                MapData = mapData,
                MetaData = safeMeta
            };
            SyncRunStateFromMetaData(state, run, safeMeta);
            state.RoguelikeRuns[newId] = run;
            return created;
        }

        private static OfflineRoguelikeRunState EnsureRoguelikeRunEntry(OfflineBackendState state, RpcRoguelike map)
        {
            state.RoguelikeRuns ??= new Dictionary<string, OfflineRoguelikeRunState>();
            if (!state.RoguelikeRuns.TryGetValue(map.Id, out var run) || run == null)
            {
                run = new OfflineRoguelikeRunState
                {
                    RunId = map.Id,
                    Status = "active",
                    StartedAt = DateTime.UtcNow.ToString("O"),
                    UpdatedAt = DateTime.UtcNow.ToString("O"),
                    MapData = map.MapData ?? "{}",
                    MetaData = map.MetaData ?? "{}"
                };
                SyncRunStateFromMetaData(state, run, map.MetaData);
                state.RoguelikeRuns[map.Id] = run;
            }
            else
            {
                if (!string.IsNullOrEmpty(map.MapData)) run.MapData = map.MapData;
                if (!string.IsNullOrEmpty(map.MetaData)) run.MetaData = map.MetaData;
                run.UnitHps ??= new Dictionary<string, float>();
                run.Relics ??= new List<string>();
                run.Runes ??= new List<string>();
                run.Potions ??= new List<string>();
                run.PassedNodeIds ??= new List<string>();
                run.ClaimedNodeIds ??= new List<string>();
            }
            return run;
        }

        private void SyncRoguelikeFromMirrorIfMissing(OfflineBackendState state)
        {
            var mirror = _storage.LoadRoguelikeStateSnapshot();
            if (mirror == null) return;
            if (string.IsNullOrEmpty(state.CurrentRoguelikeId) && !string.IsNullOrEmpty(mirror.CurrentId))
            {
                state.CurrentRoguelikeId = mirror.CurrentId;
            }
            if (mirror.Maps != null)
            {
                foreach (var kv in mirror.Maps)
                {
                    if (!state.RoguelikeMaps.ContainsKey(kv.Key) && kv.Value != null)
                    {
                        state.RoguelikeMaps[kv.Key] = kv.Value;
                    }
                }
            }
            if (mirror.Runs != null)
            {
                foreach (var kv in mirror.Runs)
                {
                    if (!state.RoguelikeRuns.ContainsKey(kv.Key) && kv.Value != null)
                    {
                        state.RoguelikeRuns[kv.Key] = kv.Value;
                    }
                }
            }
            if (mirror.ClaimedNodeKeys != null)
            {
                foreach (var key in mirror.ClaimedNodeKeys)
                {
                    if (!string.IsNullOrEmpty(key)) state.ClaimedRoguelikeNodes.Add(key);
                }
            }
        }

        private static void SyncRunStateFromMetaData(OfflineBackendState state, OfflineRoguelikeRunState run, string metaData)
        {
            if (run == null || string.IsNullOrWhiteSpace(metaData)) return;
            run.MetaData = metaData;
            run.UpdatedAt = DateTime.UtcNow.ToString("O");

            try
            {
                var obj = JObject.Parse(metaData);
                var mapPos = obj["current_minimap_pos"]?.ToString() ?? obj["currentMapPos"]?.ToString();
                if (!string.IsNullOrEmpty(mapPos)) run.CurrentMapPos = mapPos;

                var nodePos = obj["currentNode"]?.ToString() ?? obj["currentNodeId"]?.ToString();
                if (!string.IsNullOrEmpty(nodePos)) run.CurrentNodeId = nodePos;

                if (obj["obol"] != null && int.TryParse(obj["obol"].ToString(), out var obol))
                {
                    run.Obol = OfflineStorageRepository.ClampNonNegative(obol);
                }
                if (obj["turn_passed"] != null && int.TryParse(obj["turn_passed"].ToString(), out var turns))
                {
                    run.TurnPassed = OfflineStorageRepository.ClampNonNegative(turns);
                }
                if (obj["hp_percentage_by_unit_ids"] is JObject hpObj)
                {
                    run.UnitHps.Clear();
                    foreach (var p in hpObj.Properties())
                    {
                        if (float.TryParse(p.Value?.ToString(), out var hp))
                        {
                            run.UnitHps[p.Name] = Math.Max(0f, Math.Min(1f, hp));
                        }
                    }
                }
                if (obj["passed_node_id"] is JArray passedArr)
                {
                    foreach (var t in passedArr)
                    {
                        AddUniqueString(run.PassedNodeIds, t?.ToString());
                    }
                }
                if (obj["applying_relics"] is JObject relicObj)
                {
                    foreach (var p in relicObj.Properties())
                    {
                        AddUniqueString(run.Relics, p.Name);
                    }
                }
                if (obj["owned_potions"] is JArray potionArr)
                {
                    run.Potions.Clear();
                    foreach (var t in potionArr)
                    {
                        var pid = t?.ToString();
                        if (!string.IsNullOrEmpty(pid)) run.Potions.Add(pid);
                    }
                }
                if (obj["runes"] is JArray runeArr)
                {
                    run.Runes.Clear();
                    foreach (var t in runeArr)
                    {
                        var rid = t is JObject ro ? ro["id"]?.ToString() : t?.ToString();
                        if (!string.IsNullOrEmpty(rid)) run.Runes.Add(rid);
                    }
                }
                if (obj["ended_at"] != null && obj["ended_at"].Type != JTokenType.Null && !string.IsNullOrEmpty(obj["ended_at"].ToString()))
                {
                    run.Ended = true;
                    run.EndedAt = obj["ended_at"].ToString();
                    if (string.Equals(run.Status, "active", StringComparison.OrdinalIgnoreCase))
                    {
                        run.Status = "completed";
                    }
                }
                if (obj["leaderboard_data"]?["total_boss_defeated"] != null &&
                    int.TryParse(obj["leaderboard_data"]["total_boss_defeated"].ToString(), out var bossDefeated) &&
                    bossDefeated > 0)
                {
                    run.BossDefeated = true;
                }
                if (run.ClaimedNodeIds != null)
                {
                    foreach (var nid in run.ClaimedNodeIds)
                    {
                        state.ClaimedRoguelikeNodes.Add(BuildRoguelikeNodeClaimKey(run.RunId, nid));
                    }
                }
            }
            catch
            {
                // Preserve raw MetaData string even when callers pass partial/custom JSON
            }
        }

        private static T CloneJson<T>(T value)
        {
            if (value == null) return default;
            return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value));
        }

        #endregion
    }
}
