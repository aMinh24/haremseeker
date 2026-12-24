using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    public sealed partial class OfflineRpcRouter
    {
        private const int MaxDevResourceCount = 999999999;
        private const int MaxDevTicketCount = 9999;

        private static readonly Dictionary<string, string> DevResourceNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["R-01"] = "Gold",
            ["R-02"] = "Crystal",
            ["R-03"] = "Wood",
            ["R-04"] = "Water",
            ["R-05"] = "Coal",
            ["R-06"] = "Stone",
            ["R-11"] = "Smithing Iron",
            ["R-16"] = "Fire Frame",
            ["R-17"] = "Water Frame",
            ["R-18"] = "Wind Frame",
            ["R-19"] = "Earth Frame",
            ["R-20"] = "Weapon Blueprint",
            ["R-21"] = "Armor Blueprint",
            ["R-22"] = "Ring Blueprint",
            ["R-23"] = "Talisman Blueprint",
            ["R-29"] = "Hero Egg",
            ["R-30"] = "Blacksmith Hammer",
            ["R-31"] = "Rune Ticket",
            ["R-33"] = "WaveDefenseTicket",
            ["R-35"] = "Fire Egg",
            ["R-36"] = "Earth Egg",
            ["R-37"] = "Water Egg",
            ["R-38"] = "Wind Egg",
            ["R-41"] = "Battle Pass XP",
            ["BP|E-01"] = "Psychic Medal Blueprint",
            ["BP|E-02"] = "Dragon Armor Blueprint",
            ["BP|E-03"] = "Ring of Death Blueprint",
            ["BP|E-04"] = "Prince's Axe Blueprint"
        };

        public Task<bool> DevGrantResources(
            ISession session,
            IDictionary<string, int> grants,
            int addHeroXp = 0,
            int addWaveTickets = 0,
            int addLightFuel = 0)
        {
            bool baseMutated = false;
            bool waveMutated = false;

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var now = DateTime.UtcNow.ToString("O");

                if (grants != null)
                {
                    foreach (var kv in grants)
                    {
                        if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value <= 0) continue;

                        var resourceId = kv.Key.Trim();
                        var category = resourceId.StartsWith("BP|", StringComparison.OrdinalIgnoreCase)
                            ? "blueprint"
                            : "resource";
                        var res = AddDevResourceClamped(state, resourceId, kv.Value, category, now);

                        if (string.Equals(resourceId, "R-33", StringComparison.OrdinalIgnoreCase))
                        {
                            state.WaveDefenseTickets = Math.Min(MaxDevTicketCount, Math.Max(state.WaveDefenseTickets, res.Count));
                            waveMutated = true;
                        }

                        baseMutated = true;
                    }
                }

                if (addWaveTickets > 0)
                {
                    state.WaveDefenseTickets = (int)Math.Min(MaxDevTicketCount, (long)state.WaveDefenseTickets + addWaveTickets);
                    AddDevResourceClamped(state, "R-33", addWaveTickets, "resource", now);
                    baseMutated = true;
                    waveMutated = true;
                }

                if (addLightFuel > 0)
                {
                    state.LightFuelTickets = (int)Math.Min(MaxDevTicketCount, (long)state.LightFuelTickets + addLightFuel);
                    waveMutated = true;
                }

                if (addHeroXp > 0)
                {
                    long nextXpSum = (long)state.Hero.Xp + addHeroXp;
                    int clampedXp = (int)Math.Min(MaxDevResourceCount, Math.Max(0L, nextXpSum));
                    state.Hero.Xp = clampedXp;
                    while (state.Hero.Xp >= Math.Max(1, state.Hero.NextXp))
                    {
                        state.Hero.Xp -= Math.Max(1, state.Hero.NextXp);
                        state.Hero.Level++;
                        state.Hero.NextXp = state.Hero.Level * 100;
                    }
                    state.Castle.HeroLevel = state.Hero.Level;
                    baseMutated = true;
                }

                if (baseMutated || waveMutated)
                {
                    _storage.SaveState(state);
                }
            }

            if (baseMutated) NotifyDomain("base", "DevGrantResources");
            if (waveMutated) NotifyDomain("wavedefense", "DevGrantResources");

            return Task.FromResult(baseMutated || waveMutated);
        }

        public Task<bool> DevGrantFullPack(ISession session)
        {
            var grants = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["R-01"] = 100000,
                ["R-02"] = 10000,
                ["R-03"] = 50000,
                ["R-04"] = 50000,
                ["R-05"] = 50000,
                ["R-06"] = 50000,
                ["R-11"] = 5000,
                ["R-30"] = 50,
                ["R-16"] = 20,
                ["R-17"] = 20,
                ["R-18"] = 20,
                ["R-19"] = 20,
                ["R-20"] = 50,
                ["R-21"] = 50,
                ["R-22"] = 50,
                ["R-23"] = 50,
                ["BP|E-01"] = 10,
                ["BP|E-02"] = 10,
                ["BP|E-03"] = 10,
                ["BP|E-04"] = 10,
                ["R-29"] = 20,
                ["R-35"] = 10,
                ["R-36"] = 10,
                ["R-37"] = 10,
                ["R-38"] = 10,
                ["R-31"] = 50,
                ["R-41"] = 1000
            };

            return DevGrantResources(session, grants, addHeroXp: 500, addWaveTickets: 10, addLightFuel: 10);
        }

        public Dictionary<string, int> DevGetResourceSnapshot(
            out int heroLevel,
            out int heroXp,
            out int heroNextXp,
            out int waveTickets,
            out int lightFuel)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                heroLevel = state.Hero?.Level ?? 1;
                heroXp = state.Hero?.Xp ?? 0;
                heroNextXp = state.Hero?.NextXp ?? 100;
                waveTickets = state.WaveDefenseTickets;
                lightFuel = state.LightFuelTickets;

                var snapshot = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                if (state.Resources != null)
                {
                    foreach (var r in state.Resources)
                    {
                        if (r == null || string.IsNullOrEmpty(r.ResourceId)) continue;
                        if (snapshot.TryGetValue(r.ResourceId, out var existing))
                        {
                            snapshot[r.ResourceId] = (int)Math.Min(MaxDevResourceCount, (long)existing + Math.Max(0, r.Count));
                        }
                        else
                        {
                            snapshot[r.ResourceId] = OfflineStorageRepository.ClampNonNegative(r.Count);
                        }
                    }
                }
                return snapshot;
            }
        }

        private static RpcResource AddDevResourceClamped(
            OfflineBackendState state,
            string resourceId,
            int amount,
            string category,
            string nowIso)
        {
            var res = state.Resources.FirstOrDefault(r =>
                r != null && string.Equals(r.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase));

            if (res == null)
            {
                state.NextSequenceId++;
                DevResourceNames.TryGetValue(resourceId, out var friendlyName);
                res = new RpcResource
                {
                    Id = $"{category}-{state.NextSequenceId}",
                    ResourceId = resourceId,
                    Name = string.IsNullOrEmpty(friendlyName) ? resourceId : friendlyName,
                    Category = category,
                    Count = 0,
                    Star = 1,
                    Rarity = 1,
                    Properties = "{}",
                    StartTime = nowIso,
                    UpdateTime = nowIso
                };
                state.Resources.Add(res);
            }

            long current = Math.Max(0L, res.Count);
            res.Count = (int)Math.Min(MaxDevResourceCount, current + amount);
            res.UpdateTime = nowIso;
            return res;
        }
    }
}
