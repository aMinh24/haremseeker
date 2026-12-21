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
            return await base.SubmitToLeaderboard(
                maxWaveReached,
                maxTurnReached,
                JsonConvert.SerializeObject(new PlayerWaveDefenseData()
                {
                    id = Common.gameConfig.Owner.id,
                    name = Common.gameConfig.Owner.name,
                    avatarGame = Common.gameConfig.Owner.avatarGame,
                    maxWaveReached = maxWaveReached
                }));
        }

        public async Task<bool> SpendTicket()
        {
            try
            {
                await ServerController.Instance.Rpc.UseWaveDefense(Common.gameConfig.Session);
                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                    { ResourceCategories.Resource });

                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false || Application.isEditor;
            }
        }

        public void SetTicket(int quantity)
        {
            TicketCount = quantity;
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

            var rs = await ServerController.Instance.Rpc.WaveDefenseReward(
                Common.gameConfig.Session, waveReached);
            Logger.NotificationInfo("Wave defend rewarded!", JsonConvert.SerializeObject(rs));
            var rewardByType = new Dictionary<RewardType, List<string>>()
            {
                { RewardType.Resource, new List<string>() }
            };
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
                var conditions = await ServerController.Instance.Rpc.GetWaveDefenseDaily(Common.gameConfig.Session);
                if (conditions != null)
                {
                    BuffNDebuff = new List<WaveDefenseCondition>();
                    BuffNDebuff.Add(new WaveDefenseCondition()
                    {
                        id = conditions.Item1.Id,
                        desc = conditions.Item1.Description
                    });
                    var isGoodConditionFirst = conditions.Item1.Type == "GOOD";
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
                    BuffNDebuff = new List<WaveDefenseCondition>()  {
                        new WaveDefenseCondition() { id = "G-01", desc = "Fire allied Units gain +15 ATK" },
                        new WaveDefenseCondition() { id = "G-06", desc = "Enemies gain +10 Critical" },
                    };
                }
            }

            return BuffNDebuff;
        }
    }
}