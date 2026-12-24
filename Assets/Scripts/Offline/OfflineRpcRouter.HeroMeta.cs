using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    public sealed partial class OfflineRpcRouter
    {
        #region Category A — Hero, Deck, Gear, Gacha

        public Task<bool> AddResourceToUnit(ISession session, string unitResourceId, string cardResourceId)
        {
            if (string.IsNullOrEmpty(unitResourceId) || string.IsNullOrEmpty(cardResourceId))
            {
                return Task.FromResult(false);
            }
            bool mutated;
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
                mutated = true;
            }
            if (mutated) NotifyDomain("roster", "AddResourceToUnit");
            return Task.FromResult(true);
        }

        public Task<bool> DeleteResourceToUnit(ISession session, string unitResourceId, string cardResourceId)
        {
            if (string.IsNullOrEmpty(unitResourceId) || string.IsNullOrEmpty(cardResourceId))
            {
                return Task.FromResult(false);
            }
            bool saved = false;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (state.UnitCards.TryGetValue(unitResourceId, out var list))
                {
                    list.RemoveAll(c => c == cardResourceId);
                    _storage.SaveState(state);
                    saved = true;
                }
            }
            if (saved) NotifyDomain("roster", "DeleteResourceToUnit");
            return Task.FromResult(true);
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
            int resultLevel;
            bool mutated = false;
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
                resultLevel = unit.Star;
                mutated = true;
            }
            if (mutated) NotifyDomain("roster", "UpgradeUnitLevel");
            return Task.FromResult(resultLevel);
        }

        public Task<RpcResourceOnTask> EstimateStat(ISession session, string userResourceId, string property, IEnumerable<string> units)
        {
            var unitCount = units?.Count() ?? 0;
            var now = DateTime.UtcNow;
            var stat = 100 + unitCount * 25;
            var durationSec = 300;
            if (!string.IsNullOrEmpty(userResourceId) && !string.IsNullOrEmpty(property))
            {
                lock (_lock)
                {
                    var state = _storage.LoadOrCreateState();
                    var building = state.Resources?.FirstOrDefault(r => r != null && r.Id == userResourceId);
                    durationSec = ResolveRecipeDurationSeconds(building, property, 300);
                }
            }
            return Task.FromResult(new RpcResourceOnTask
            {
                Stat = stat,
                SubStat = unitCount * 5,
                Position = 0,
                Quantity = 1,
                QuantityUsed = 0,
                StartTime = now.ToString("O"),
                EndTime = now.AddSeconds(durationSec).ToString("O")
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
            int resultLevel;
            bool mutated = false;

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
                    state.DailyGearUpgraded = OfflineStorageRepository.ClampNonNegative(state.DailyGearUpgraded + 1);
                    state.TotalGearUpgraded = OfflineStorageRepository.ClampNonNegative(state.TotalGearUpgraded + 1);
                }
                entry.UpgradeTime = DateTime.UtcNow.ToString("O");
                _storage.SaveState(state);
                resultLevel = entry.Level;
                mutated = true;
            }
            if (mutated) NotifyDomain("roster", "UpgradeGearLevel");
            return resultLevel;
        }

        public Task<IEnumerable<string>> CardGacha(ISession session, int quantity = 1)
        {
            var count = Math.Max(1, quantity);
            List<string> drawn;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (!TrySpendResource(state, "R-31", count))
                {
                    throw new ApiResponseException(400, "Quantity balance fail.", 3);
                }

                drawn = new List<string>();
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

                state.TotalRunesAcquired = OfflineStorageRepository.ClampNonNegative(state.TotalRunesAcquired + count);
                _storage.SaveState(state);
            }
            NotifyDomain("roster", "CardGacha");
            return Task.FromResult<IEnumerable<string>>(drawn);
        }

        public Task<IEnumerable<string>> BlueprintGacha(ISession session, int quantity = 1)
        {
            var count = Math.Max(1, quantity);
            var pool = new[] { "BP|E-01", "BP|E-02", "BP|E-03", "BP|E-04" };
            List<string> drawn;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                drawn = new List<string>();
                for (int i = 0; i < count; i++)
                {
                    var bpId = pool[(int)(_randomDouble() * pool.Length) % pool.Length];
                    AddResource(state, bpId, 1, "blueprint");
                    drawn.Add(bpId);
                }
                _storage.SaveState(state);
            }
            NotifyDomain("roster", "BlueprintGacha");
            return Task.FromResult<IEnumerable<string>>(drawn);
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
            string newId;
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
                newId = $"bld-{state.NextSequenceId}";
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
            }
            NotifyDomain("roster", "BuildingGacha");
            return Task.FromResult<IEnumerable<string>>(new[] { newId });
        }

        public Task<bool> SellRune(ISession session, string[] userResourceIds, int quantity = 0)
        {
            if (userResourceIds == null || userResourceIds.Length == 0) return Task.FromResult(false);
            var sold = 0;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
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
            }
            if (sold > 0) NotifyDomain("roster", "SellRune");
            return Task.FromResult(sold > 0);
        }

        #endregion

        #region HeroMeta Helpers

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

        #endregion
    }
}
