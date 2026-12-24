using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Constants;
using Game.WaveDefense.Entities;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.WaveDefense
{
    public class WaveDefenseController : GameModeController
    {
        public List<WaveDefenseCondition> BuffNDebuff { get; private set; } = null;
        public int TicketCount = 0;
        public static bool HasEnoughTicket => Common.gameConfig.WaveDefense.TicketCount > 0;

        public async Task<bool> SubmitToLeaderboard(int maxWaveReached = 1, int maxTurnReached = 1)
        {
            var owner = Common.gameConfig?.Owner;
            if (owner == null) return false;
            return await base.SubmitToLeaderboard(
                maxWaveReached,
                maxTurnReached,
                JsonConvert.SerializeObject(new PlayerWaveDefenseData()
                {
                    id = owner.id,
                    name = owner.name,
                    avatarGame = owner.avatarGame,
                    maxWaveReached = maxWaveReached
                }));
        }

        public async Task<bool> SpendTicket()
        {
            try
            {
                if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null)
                    return false;

                var consumed = await ServerController.Instance.RpcClient.UseWaveDefense(Common.gameConfig.Session);
                if (!consumed) return false;

                TicketCount = Math.Max(0, TicketCount - 1);
                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                    { ResourceCategories.Resource });

                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }

        public void SetTicket(int quantity)
        {
            TicketCount = Math.Max(0, quantity);
        }


        public virtual async Task<bool> Init()
        {
            this.storageCollection = "waveDefense";
            this.storageKey = "data";
            this.ControllerName = "WaveDefenseController";
            this.LeaderboardName = Leaderboards.WaveDefenseMode;

            return await base.Init();
        }

        public async Task<Dictionary<RewardType, List<string>>> GetRewards(int waveReached)
        {
            waveReached = waveReached > 0 ? waveReached : 0;
            var rewardByType = new Dictionary<RewardType, List<string>>()
            {
                { RewardType.Resource, new List<string>() }
            };

            if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null)
                return rewardByType;

            var rs = await ServerController.Instance.RpcClient.WaveDefenseReward(
                Common.gameConfig.Session, waveReached);
            if (rs == null) return rewardByType;

            Logger.NotificationInfo("Wave defend rewarded!", JsonConvert.SerializeObject(rs));
            foreach (var rewardById in rs)
            {
                if (rewardByType[RewardType.Resource].Contains(rewardById.Key)) continue;
                if (rewardById.Value < 1) continue;
                rewardByType[RewardType.Resource].Add(rewardById.Key);
            }

            return rewardByType;
        }

        public async Task<bool> SummarizeMatch(bool isVictory, int totalWaveCount, int totalTurnCount)
        {
            if (isVictory) await SubmitToLeaderboard(totalWaveCount, totalTurnCount);
            return true;
        }

        public async Task<List<WaveDefenseCondition>> GetBuffDebuff(bool force = false)
        {
            if (BuffNDebuff != null && !force) return BuffNDebuff;
            try
            {
                if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null)
                    throw new InvalidOperationException("Offline RPC client is not initialized.");

                var conditions = await ServerController.Instance.RpcClient.GetWaveDefenseDaily(Common.gameConfig.Session);
                if (conditions?.Item1 != null && conditions?.Item2 != null)
                {
                    var isGoodConditionFirst = string.Equals(conditions.Item1.Type, "GOOD", StringComparison.OrdinalIgnoreCase);
                    if (isGoodConditionFirst)
                    {
                        BuffNDebuff = new List<WaveDefenseCondition>()
                        {
                            new WaveDefenseCondition()
                            {
                                id = conditions.Item1.Id,
                                desc = conditions.Item1.Description
                            },
                            new WaveDefenseCondition()
                            {
                                id = conditions.Item2.Id,
                                desc = conditions.Item2.Description
                            }
                        };
                    }
                    else
                    {
                        BuffNDebuff = new List<WaveDefenseCondition>()
                        {
                            new WaveDefenseCondition()
                            {
                                id = conditions.Item2.Id,
                                desc = conditions.Item2.Description
                            },
                            new WaveDefenseCondition()
                            {
                                id = conditions.Item1.Id,
                                desc = conditions.Item1.Description
                            }
                        };
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                BuffNDebuff = null;
                if (Application.isEditor)
                {
                    BuffNDebuff = new List<WaveDefenseCondition>()
                    {
                        new WaveDefenseCondition() { id = "G-01", desc = "Ignis allied Heroes gain 30% ATK." },
                        new WaveDefenseCondition() { id = "B-01", desc = "Enemies gain 15% ATK." },
                    };
                }
            }

            return BuffNDebuff;
        }
    }
}