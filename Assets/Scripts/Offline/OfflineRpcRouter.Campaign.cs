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
        #region Category A — Campaign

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
            }
            NotifyDomain("campaign", "RecordCampaignStageClear");
            return Task.FromResult(result);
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
            Dictionary<string, int> resultRewards;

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
                    resultRewards = repeat;
                }
                else
                {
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
                    resultRewards = rewards;
                }
            }
            NotifyDomain("campaign", "CampaignReward");
            return Task.FromResult(resultRewards);
        }

        #endregion

        #region Campaign Helpers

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

        #endregion
    }
}
