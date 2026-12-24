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
        #region Category A — Roguelike

        public Task<RpcRoguelike> GetRoguelikeMap(ISession session, string roguelikeId)
        {
            RpcRoguelike createdClone;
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
                createdClone = CloneJson(created);
            }
            NotifyDomain("roguelike", "GetRoguelikeMap");
            return Task.FromResult(createdClone);
        }

        public Task<RpcRoguelike> StartRoguelikeRun(ISession session, string initialMetadataJson = null, bool forceNew = true)
        {
            RpcRoguelike createdClone;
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
                createdClone = CloneJson(created);
            }
            NotifyDomain("roguelike", "StartRoguelikeRun");
            return Task.FromResult(createdClone);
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
            }
            NotifyDomain("roguelike", "UpdateRoguelikeMap");
            return Task.FromResult(true);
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

            bool claimed;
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
                claimed = true;
            }
            if (claimed) NotifyDomain("roguelike", "ClaimRoguelikeNodeReward");
            return Task.FromResult(result);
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
            OfflineRoguelikeClaimResult result;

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
                    result = new OfflineRoguelikeClaimResult
                    {
                        Claimed = false,
                        AlreadyClaimed = true,
                        RunId = runId,
                        NodeId = runRewardNode,
                        RewardType = "run_end",
                        ClaimedNodeIds = new List<string>(run.ClaimedNodeIds),
                        RunState = CloneJson(run)
                    };
                }
                else
                {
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

                    result = new OfflineRoguelikeClaimResult
                    {
                        Claimed = true,
                        AlreadyClaimed = false,
                        RunId = runId,
                        NodeId = runRewardNode,
                        RewardType = "run_end",
                        GrantedResources = rewards,
                        ClaimedNodeIds = new List<string>(run.ClaimedNodeIds),
                        RunState = CloneJson(run)
                    };
                }
            }
            NotifyDomain("roguelike", "ClaimRoguelikeRunReward");
            return Task.FromResult(result);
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
            NotifyDomain("roguelike", "RoguelikeLootReward");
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
            NotifyDomain("roguelike", "RoguelikeReward");
            return Task.FromResult(rewards);
        }

        #endregion

        #region Roguelike Helpers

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

        #endregion
    }
}
