
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Newtonsoft.Json;
using UnityEngine;
using Resources = Game.Constants.Resources;

namespace Game.Rougelike
{
    public partial class RougelikeController: GameModeController
    {
        public async Task<int> GetPotionSlotCount()
        {
            var maxSlot = GameConfig.Roguelike.MAX_POTION;
            maxSlot += (await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.PotionBelt, UsageType.OnTrigger)).data?.ToInt() ?? 0;
            return maxSlot;
        }

        public List<CardInfo> GetRunes(int quantity, int minSkull = -1, int maxSkull = -1)
        {
            return Common.genCardList("ROGUELIKE", quantity, minSkull: minSkull, maxSkull: maxSkull);
        }

        /// <summary>
        /// Generate relics
        /// </summary>
        /// <param name="quantity">Number of relics</param>
        /// <param name="rarityRate">Rate for different type of relics (Common/Rare/Epic relics)</param>
        /// <returns></returns>
        public List<RelicData> GetRelics(
            int quantity, 
            Dictionary<float, List<RelicRarity>> rarityRate = null, List<string> excludedIds = null)
        {
            var defaultPool = new List<RelicRarity>() { RelicRarity.Common, RelicRarity.Epic, RelicRarity.Rare };
            rarityRate ??= new Dictionary<float, List<RelicRarity>>()
            {
                { 100,  defaultPool},
            };
            // Get ratity by rate
            // var rate = Common.random.Next(0, 101);
            // Logger.Info("Roll rate", rate.ToString());
            
            // var rarityPool = new List<RelicRarity>();
            // foreach (var rateData in rarityRate)
            // {
            //     // Satisfied if rate is smaller than required rate
            //     if (!(rate <= rateData.Key)) continue;
            //     // Default pool
            //     if (rateData.Value == null || rateData.Value?.Count < 1)
            //     {
            //         rarityPool.AddRange(defaultPool);
            //     }else rarityPool.AddRange(rateData.Value);
            //     break;
            // }
            //
            // Logger.Info(JsonConvert.SerializeObject(rarityPool));

            var rs = new List<RelicData>();
            var collectionByRate = new Dictionary<float, List<RelicData>>();
            var availableItems =
                Common.RougelikeItemsData.Relics.FindAll(r =>
                    r.tag == DataTag.Available && !PlayerData.applyingRelics.ContainsKey(r.id));
            
            // Cache items
            foreach (var (percentage, rarityPool) in rarityRate)
            {
                collectionByRate.Add(percentage, availableItems.FindAll(
                    r =>
                    {
                        var shouldExcluded = excludedIds?.Contains(r.id);
                        if (shouldExcluded ?? false) return false;
                        return r.tag == DataTag.Available
                               && rarityPool.Contains(r.rarity);
                    }));
            }
            
            for (var i = 0; i < quantity; i++)
            {
                var randomValue =  Common.random.Next(0, 101); // Random value between 0 and 100
                Logger.Info("Rate roll", randomValue.ToString());
                foreach (var rate in rarityRate.Where(rate => randomValue <= rate.Key))
                {
                    var item = Common.PickFromList(collectionByRate[rate.Key]);
                    if (item == null) continue;
                    
                    Logger.Info(item.id, item.rarity.ToString());
                    rs.Add(item);
                    
                    // Remove added item
                    foreach (var list in collectionByRate.Values)
                    {
                        list.Remove(item);
                    }
                    break;
                }
            }

            return rs;
        }

        /// <summary>
        /// Generate potions
        /// </summary>
        /// <param name="quantity">Number of potions</param>
        /// <param name="rarityRate">Rate for different type of potions (Common/Rare/Epic potions)</param>
        /// <returns></returns>
        public List<PotionData> GetPotions(
            int quantity, 
            Dictionary<float,  List<PotionRarity>> rarityRate = null, 
            List<string> excludedIds = null)
        {
            var defaultPool = new List<PotionRarity>() { PotionRarity.Common, PotionRarity.Epic, PotionRarity.Rare };
            rarityRate ??= new Dictionary<float, List<PotionRarity>>()
            {
                { 100, defaultPool },
            };
            // // Get ratity by rate
            // var rate = Common.random.Next(0, 101);
            // var rarityPool = new List<PotionRarity>();
            // foreach (var rateData in rarityRate)
            // {
            //     if (!(rate <= rateData.Key)) continue;
            //     // Default pool
            //     if (rateData.Value == null || rateData.Value?.Count < 1)
            //     {
            //         rarityPool.AddRange(defaultPool);
            //     }else rarityPool.AddRange(rateData.Value);
            //     break;
            // }
            //
            // return Common.GetSampleFromList(Common.RougelikeItemsData.Potions
            //         .FindAll(r => r.tag == DataTag.Available && rarityPool.Contains(r.rarity)), 
            //     quantity);
            
            var rs = new List<PotionData>();
            var collectionByRate = new Dictionary<float, List<PotionData>>();
            var availableItems =
                Common.RougelikeItemsData.Potions.FindAll(p =>
                    p.tag == DataTag.Available && !PlayerData.ownedPotions.Contains(p.id) && !PlayerData.applyingPotions.ContainsKey(p.id));
            
            // Cache items
            foreach (var (percentage, rarityPool) in rarityRate)
            {
                collectionByRate.Add(percentage, availableItems.FindAll(p =>
                {
                    var shouldExcluded = excludedIds?.Contains(p.id);
                    if (shouldExcluded ?? false) return false;
                    return p.tag == DataTag.Available && rarityPool.Contains(p.rarity);
                }));
            }
            
            for (var i = 0; i < quantity; i++)
            {
                var randomValue =  Common.random.Next(0, 101); // Random value between 0 and 100
                Logger.Info("Rate roll", randomValue.ToString());
                foreach (var rate in rarityRate.Where(rate => randomValue <= rate.Key))
                {
                    var item = Common.PickFromList(collectionByRate[rate.Key]);
                    if (item == null) continue;
                    Logger.Info(item.id, item.rarity.ToString());
                    rs.Add(item);
                    
                    // Remove added item
                    foreach (var list in collectionByRate.Values)
                    {
                        list.Remove(item);
                    }
                    break;
                }
            }

            return rs;
        }

        public async Task<bool> GetMatchRewards(bool isBossBattle = false)
        {
            // @Obol, theo công thức bên dưới.
            await AdjustObolByAmount(await GetObolReward(isBossBattle), false);
            return true;
        }

        /// <summary>
        /// Calculate obol reward for each match
        /// </summary>
        /// <returns></returns>
        public async Task<int> GetObolReward(bool isBossBattle)
        {
            var additionalPercentage = 0f;
            var rr48 = await ProcessRelic(RougelikeRelics.FourLeftClover, UsageType.OnTrigger);
            if (rr48.result)
            {
                additionalPercentage += rr48.data.ToFloat();
            }

            var totalAmount = 50 + (10 * GetMapModifier());
            if (isBossBattle) totalAmount = 100 + (20 * GetMapModifier());
            return Common.round(totalAmount + (totalAmount * additionalPercentage));
        }

        /// <summary>
        /// Generate loot rewards
        /// </summary>
        /// <returns></returns>
        public async Task<MapEngageLootData> GetLoot(bool shouldGenerate = true)
        {
            var cellData = CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
            if (cellData.engageData?.type != MapEngageCellType.Loot) return null;
            
            // Return previous loot
            if (cellData.engageData.lootData == null || shouldGenerate)
            {
                // Get random loot
                
                var type = RougelikeRewardType.Potions;
                string rewardId = null;
                var quantity = 1;
                switch (type)
                {
                    case RougelikeRewardType.Potions:
                    {
                        rewardId = GetPotions(1).First().id;
                        break;
                    }
                    case RougelikeRewardType.Resources:
                    {
                        rewardId = "R-01";
                        quantity = 0;
                        break;
                    }
                }
                cellData.engageData.lootData = new MapEngageLootData()
                {
                    id = rewardId,
                    quantity = quantity,
                    type = type
                };
                await SavePlayerData();
            }

            return cellData.engageData.lootData;
        }

        public async Task<bool> ClaimResource(string id)
        {
            return true;
        }

        public async Task<bool> ClaimRelic(string id, bool shouldSave = true)
        {
            Logger.Info("Claiming relic = " + id);
            if (!CanClaimMoreRelics) return false;

            var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == id);
            if (relic == null) return false;

            if (PlayerData.applyingRelics.ContainsKey(id)) return false;
            
            PlayerData.applyingRelics.Add(id, new ApplyingData()
            {
                turnLeft =  relic.turn, 
                confirmed = !relic.confirmRequired,
                confirmType =  relic.confirmType
            });
            PlayerData.leaderboardData.totalRelicOwned += 1;
            
            await ProcessRelic(id, UsageType.Onetime);
            if (relic.confirmRequired)
            {
                UnityThread.executeInUpdate(() =>
                {
                    OnItemConfirm?.Invoke();
                });
            }

            return !shouldSave || await SavePlayerData();
        }


        private bool HasRelic(string id)
        {
            return PlayerData.applyingRelics.ContainsKey(id);
        }

        public async Task<bool> ClaimPotion(string id, bool shouldSave = true)
        {
            Logger.Info("Claiming potion = " + id);
            // không bao giờ lấy được Potion nữa (nhấn Claim nhưng ko hiện vào slot)
            if ((await ProcessRelic(RougelikeRelics.InfinityCrown, UsageType.OnTrigger)).result) return true;
            
            if (!CanClaimMorePotions) return false;
            PlayerData.ownedPotions.Add(id);
            PlayerData.leaderboardData.totalPotionOwned += 1;

            if (shouldSave && !await SavePlayerData())
            {
                return false;
            }
            
            UnityThread.executeInUpdate(() =>
            {
                
                OnPotionChanged?.Invoke();
            });
            return true;
        }
        
        public async Task<bool> ClaimRune(string id, bool shouldSave = true)
        {
            Logger.Info("Claiming rune = " + id);

            if (PlayerData.runes.Any(r => r.id == id)) return false;
            PlayerData.runes.Add(new RuneData()
            {
                id = id,
            });
            PlayerData.leaderboardData.totalRuneOwned += 1;
                
            return !shouldSave || await SavePlayerData();
        }

        public bool IsNodeRewardClaimed(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return false;
            if (PlayerData?.passedNodeIds != null && PlayerData.passedNodeIds.Contains(nodeId)) return true;
            if (!string.IsNullOrEmpty(_dataId))
            {
                var snapshot = HaremSeeker.Offline.OfflineStorageRepository.Default.LoadRoguelikeStateSnapshot();
                var key = $"{_dataId}|{nodeId}".ToLowerInvariant();
                if (snapshot?.ClaimedNodeKeys != null && snapshot.ClaimedNodeKeys.Contains(key, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (snapshot?.Runs != null && snapshot.Runs.TryGetValue(_dataId, out var run) &&
                    run?.ClaimedNodeIds != null && run.ClaimedNodeIds.Contains(nodeId, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public async Task<bool> ClaimNodeReward(string nodeId, string rewardType, string rewardId = null, int amount = 0)
        {
            if (string.IsNullOrEmpty(nodeId) || PlayerData == null) return false;
            if (IsNodeRewardClaimed(nodeId)) return false;

            var router = ServerController.Instance?.Rpc?.Router;
            if (router != null && !_isTesting && !string.IsNullOrEmpty(_dataId))
            {
                var res = await router.ClaimRoguelikeNodeReward(
                    Common.gameConfig?.Session,
                    _dataId,
                    nodeId,
                    rewardType,
                    rewardId,
                    amount,
                    null,
                    null);
                if (!res.Claimed) return false;
            }

            if (!PlayerData.passedNodeIds.Contains(nodeId))
            {
                PlayerData.passedNodeIds.Add(nodeId);
            }
            return true;
        }

        public async Task<bool> GetBonfireBuff()
        {
            var nodeId = GetCurrentNodeId();
            if (!string.IsNullOrEmpty(nodeId) && IsNodeRewardClaimed(nodeId))
            {
                return false;
            }
            var multipler = 1f;
            multipler *= (await ProcessRelic(RougelikeRelics.AnarchySword, UsageType.OnTrigger)).data?.ToFloat() ?? 1;
            
            HealAll(GameConfig.Roguelike.BONFIRE_HEAL_AMOUNT  *multipler, ActionItemType.Bonfire);
            await ProcessRelic(RougelikeRelics.LibertyTiara, UsageType.OnTrigger);
            if (!string.IsNullOrEmpty(nodeId))
            {
                await ClaimNodeReward(nodeId, "bonfire", null, (int)Math.Round(GameConfig.Roguelike.BONFIRE_HEAL_AMOUNT * multipler * 100f));
            }
            return true;
        }

        public async Task<bool> ReviveBonfire()
        {
            var nodeId = GetCurrentNodeId();
            if (!string.IsNullOrEmpty(nodeId) && IsNodeRewardClaimed(nodeId))
            {
                return false;
            }
            if (!await AdjustObolByAmount(-1 * GetBonfireRevivePrice(), shouldLog: false))
            {
                return false;
            }

            var multipler = 1f;
            multipler *= (await ProcessRelic(RougelikeRelics.AnarchySword, UsageType.OnTrigger)).data?.ToFloat() ?? 1;
            foreach (var unitId in PlayerData.unitHps.Keys.ToList())
            {
                if (PlayerData.unitHps[unitId] <= 0)
                {
                    PlayerData.unitHps[unitId] = GameConfig.Roguelike.BONFIRE_HEAL_AMOUNT_AFTER_REVIVE * multipler;
                }
            }
            PlayerData.bonfireReviveCount += 1;
            if (!string.IsNullOrEmpty(nodeId))
            {
                await ClaimNodeReward(nodeId, "bonfire", null, (int)Math.Round(GameConfig.Roguelike.BONFIRE_HEAL_AMOUNT_AFTER_REVIVE * multipler * 100f));
            }
            return true;
        }

        public int GetBonfireRevivePrice()
        {
            // 2024/02/27 Sau mỗi lần sử dụng, hoạt động này sẽ tốn chi phí gấp đôi lần trước.
            return GameConfig.Roguelike.BONFIRE_REVIVE_BASE_PRICE * 2.Pow(PlayerData.bonfireReviveCount);
        }

        
        /// <summary>
        /// Generate bonfire relic (for digging action)
        /// </summary>
        /// <returns></returns>
        public async Task<string> GetBonfireRelic()
        {
            //  nhận một Relic ngẫu nhiên với tỷ lệ drop tương đương Rương kho báu.
            return GetRelics(1, new Dictionary<float, List<RelicRarity>>() {
                {66, new List<RelicRarity>() {RelicRarity.Rare}},
                {100, new List<RelicRarity>() {RelicRarity.Epic}},
            }).FirstOrDefault()?.id;
        }

        public async Task<bool> ClaimTrap(string id, bool shouldSave = true)
        {
            Logger.Info("Claiming trap = " + id);
            if (string.IsNullOrEmpty(id) || Common.gameConfig?.Rougelike?.PlayerData == null) return false;
            Common.gameConfig.Rougelike.PlayerData.applyingTraps.Add(id);
            await Common.gameConfig.Rougelike.ProcessTrap(id, false);
            
            return !shouldSave || await SavePlayerData();
        }

        /// <summary>
        /// Generate trap
        /// </summary>
        /// <returns></returns>
        public async Task<string> GetTrap()
        {
            // Get random trap debuff
            var picked = Common.PickFromList(Common.RougelikeItemsData.Traps.FindAll(t => t.tag == DataTag.Available));
            return picked?.id;
        }

        /// <summary>
        /// Generate treasure relic
        /// </summary>
        /// <returns></returns>
        public async Task<List<string>> GetTreasureRelics()
        {
            // Get random treasure relic
            // Common  0%
            // Rare 66%
            // Epic 34%

            var quantity = 1;
            quantity = (await ProcessRelic(RougelikeRelics.LuckyTablet, UsageType.OnTrigger)).data?.ToInt() ?? quantity;
            await UseRelicTurn(RougelikeRelics.LuckyTablet);

            return GetRelics(quantity, new Dictionary<float, List<RelicRarity>>()
            {
                { 66, new List<RelicRarity>() { RelicRarity.Rare } },
                { 100, new List<RelicRarity>() { RelicRarity.Epic } },
            }).Select(r => r.id).ToList();
        }

        public async Task<ReturnSet> ProcessPotion(
            string id,
            UsageType usageType = UsageType.Onetime,
            bool isApplying = false,
            bool shouldSave = true)
        {
            var potion = Common.RougelikeItemsData.Potions.FirstOrDefault(p => p.id == id && p.usageTypes.Contains(usageType));
            return await ProcessPotion(potion, usageType, isApplying, shouldSave);
        }

        private void ApplyPotion(string id, int turn, int multipler = 1) 
        {
            if (PlayerData.applyingPotions.ContainsKey(id) )
            {
                if (PlayerData.applyingPotions[id].turnLeft != -1) PlayerData.applyingPotions[id].turnLeft += turn;
            }
            else
            {
                PlayerData.applyingPotions.Add(id, new ApplyingData()
                {
                    turnLeft =  turn,
                    multiplier = multipler
                });
            }
        }

        public async Task<ReturnSet> ProcessPotion(
            PotionData potion, 
            UsageType usageType = UsageType.Onetime, 
            bool isApplying = false, 
            bool shouldSave = true)
        {
            if (potion == null) return new ReturnSet(false);
            var id = potion.id;
            switch (isApplying)
            {
                case false when !PlayerData.ownedPotions.Contains(id):
                    return new ReturnSet(false);
                case true when !PlayerData.applyingPotions.ContainsKey(id):
                    return new ReturnSet(false);
            }

            var shouldRemoveAfterUse = true;
            if (potion is not { isUsable: true }) return new ReturnSet(false);
            object data = null;
            var multiplier = (await ProcessRelic(RougelikeRelics.AlchemySeal, UsageType.OnTrigger)).data?.ToInt() ?? 1;
            // Sửa logic: Mỗi khi sử dụng một Potion bất kỳ, mọi Unit đồng minh sẽ được hồi phục (pA)% MaxHP.
            await ProcessRelic(RougelikeRelics.AngelicSymbol, UsageType.OnTrigger);
                        
            switch (id)
            {
                case RougelikePotions.Regen:
                {
                    //Trao trạng thái @Regen (pA lượt) cho tất cả Unit đồng minh khi bắt đầu trận đấu tiếp theo.
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Regen,
                        turn = potion.pA * (multiplier),
                        affectedByItemId =  potion.id
                    });
                    break;
                }
                case RougelikePotions.SmokeBomb when usageType == UsageType.Onetime:
                {
                    ApplyPotion(id, multiplier);
                    break;
                }
                case RougelikePotions.SmokeBomb when usageType == UsageType.OnTrigger:
                {
                    shouldRemoveAfterUse = false;
                    //Bỏ qua trận đấu Enemy tiếp theo (và không nhận bất cứ phần thưởng nào cả).
                    //Khi sử dụng Potion, sau đó click vào một trận đấu Enemy trên bản đồ, thì trận đấu Enemy đó sẽ tự động biến mất.
                    var cellData = CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
                    var enemyUnitIds = cellData.engageData.units.Select(u => u.id).ToList();
                    await SummarizeMatch(
                        true, 
                        new Dictionary<string, float>(),
                        new List<string>(), 
                        null, 
                        shouldSave, 
                        shouldHeal: false,
                        shouldCountStat: false);
                    await UsePotionTurn(id);
                    break;
                }
                case RougelikePotions.Rebirth when usageType == UsageType.Onetime:
                {
                    ApplyPotion(id, multiplier);
                    break;
                }
                case RougelikePotions.Rebirth when usageType == UsageType.OnTrigger:
                {
                    // Trong duy nhất trận đấu tiếp theo, nếu thua (cả 3 Unit tham chiến có HP về 0),
                    // người chơi quay trở lại bản đồ (enemy vừa đánh vẫn sẽ còn nguyên),
                    // và các Unit đồng minh đã chết trong trận đấu vừa rồi sẽ được hồi sinh về *(pA)*% MaxHP.
                    // Nếu người chơi sử dụng Potion này, và trong trận đấu tiếp theo người chơi không thua,
                    // thì Potion cũng mất tác dụng và sẽ không kích hoạt ở trận đấu sau đó.
                    await UsePotionTurn(id);
                    data = potion.pA / 100f;
                    shouldRemoveAfterUse = false;
                    break;
                }
                case RougelikePotions.FruitJuice when usageType == UsageType.Onetime:
                {
                    //Tăng *(pA)*% MaxHP và hồi phục một lượng HP tương đương cho tất cả Unit đồng minh.
                    ApplyPotion(id, -1, multiplier);
                    HealAll((potion.pA / 100f) * (multiplier), ActionItemType.Potion);   
                    break;
                }
                case RougelikePotions.FruitJuice when usageType == UsageType.Lifetime:
                {
                    data = potion.pA / 100f * (multiplier); 
                    break;
                }
                case RougelikePotions.EnergyDrink :
                {
                    //Trao trạng thái @Haste (pA lượt) cho tất cả Unit đồng minh khi bắt đầu trận đấu tiếp theo.
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Haste,
                        turn = potion.pA * (multiplier),
                        affectedByItemId =  potion.id
                    });
                    break;
                }
                case RougelikePotions.Ambrosia :
                {
                    //Trao trạng thái @Invincible (pA lượt) cho tất cả Unit đồng minh khi bắt đầu trận đấu tiếp theo.
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Invincible,
                        turn = potion.pA * (multiplier),
                        affectedByItemId =  potion.id

                    });
                    break;
                }
                case RougelikePotions.Attack :
                {
                    //Trao trạng thái @Steel (pA lượt) cho tất cả Unit đồng minh khi bắt đầu trận đấu tiếp theo.
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Steel,
                        turn = potion.pA * (multiplier),
                        affectedByItemId =  potion.id

                    });
                    break;
                }
                case RougelikePotions.RedKey:
                case RougelikePotions.BlueKey:
                case RougelikePotions.YellowKey:
                {
                    //Vật phẩm nhiệm vụ để mở các cánh cổng yêu cầu Chìa khóa.
                    //Không thể sử dụng chủ động mà chỉ có thể bị vứt đi.
                    shouldRemoveAfterUse = false;
                    break;
                }
                case RougelikePotions.Revive:
                {
                    // Hồi sinh toàn bộ Unit đã chết và hồi phục (pA)% MaxHP cho toàn bộ Unit.
                    foreach (var key in PlayerData.unitHps.Keys.ToList())
                    {
                        if (PlayerData.unitHps[key] > 0) continue;
                        PlayerData.unitHps[key] = potion.pA * multiplier/ 100f;
                    }
                    break;
                }
                default:
                {
                    ApplyPotion(id, -1);
                    break;
                }
            }

            if (shouldRemoveAfterUse) PlayerData.ownedPotions.ForceRemove(id);
            if (shouldSave && !await SavePlayerData())
            {
                return new ReturnSet(false);
            }
            UnityThread.executeInUpdate(() =>
            {
                
                OnPotionChanged?.Invoke();
            });
            return new ReturnSet(true, data);
        }

        public async Task<bool> RemoveRelic(string id, bool shouldSave = true)
        {
            PlayerData.applyingRelics.ForceRemove(id);
            PlayerData.stackCounters.ForceRemove(id);
            return !shouldSave || await SavePlayerData();
        }

        public async Task<bool> RemoveRelics()
        {
            foreach (var relicId in PlayerData.applyingRelics.Keys.ToList())
            {
                await RemoveRelic(relicId, false);
            }

            return true;
        }
        
        public async Task<bool> RemoveRelics(List<string> ids)
        {
            foreach (var relicId in ids)
            {
                await RemoveRelic(relicId, false);
            }
            return true;
        }

        public async Task<bool> RemovePotions()
        {
            foreach (var potionId in PlayerData.ownedPotions.ToList())
            {
                await RemovePotion(potionId, false);
            }
            foreach (var potionId in PlayerData.applyingPotions.Keys.ToList())
            {
                await RemoveApplyingPotion(potionId, false);
            }

            return true;

        }

        public async Task<bool> RemovePotion(string id, bool shouldSave = true)
        {
            var index = PlayerData.ownedPotions.IndexOf(id);
            if (index < 0) return false;
            PlayerData.ownedPotions.RemoveAt(index);
            PlayerData.stackCounters.ForceRemove(id);
            if (shouldSave && !await SavePlayerData())
            {
                return false;
            }
            UnityThread.executeInUpdate(() =>
            {
                
                OnPotionChanged?.Invoke();
            });
            return true;
        }
        
        public async Task<bool> RemoveApplyingPotion(string id, bool shouldSave = true)
        {
            PlayerData.applyingPotions.ForceRemove(id);
            PlayerData.stackCounters.ForceRemove(id);
            return !shouldSave || await SavePlayerData();
        }

        public async Task<bool> ConfirmRelic(string id, bool shouldSave =true)
        {
            if (!PlayerData.applyingRelics.ContainsKey(id)) return false;
            PlayerData.applyingRelics[id].confirmed = true;
            return !shouldSave || await SavePlayerData();
        }
        
        public async Task<bool> ConfirmPotion(string id, bool shouldSave =true)
        {
            if (!PlayerData.applyingPotions.ContainsKey(id)) return false;
            PlayerData.applyingPotions[id].confirmed = true;
            return !shouldSave || await SavePlayerData();
        }

        public async Task<bool> DuplicateRune(string id, bool shouldSave = true)
        {
            var index = PlayerData.runes.FindIndex(r => r.id == id);
            if (index < 0) return false;

            const string DUPLICATED_RUNE_PREFIX = "DUPLICATED_";

            PlayerData.runes.Add(new RuneData()
            {
                id = $"{DUPLICATED_RUNE_PREFIX}{DateTime.Now.Millisecond}_{id}"
            });
            
            if (shouldSave && !await SavePlayerData())
            {
                return false;
            }

            UnityThread.executeInUpdate(() =>
            {
                OnRuneChanged?.Invoke();
            });
            return true;
        }

        public async Task<bool> PrioritizeRune(string id, bool shouldSave = true)
        {
            var index = PlayerData.runes.FindIndex(r => r.id == id);
            if (index < 0) return false;

            PlayerData.runes[index].turnShowable = 0;
            
            if (shouldSave && !await SavePlayerData())
            {
                return false;
            }

            UnityThread.executeInUpdate((() =>
            {
                OnRuneChanged?.Invoke();
            }));
            return true;
        }
        
        public async Task<bool> RemoveRuneInShop(string id, bool shouldSave = true)
        {
            var index = PlayerData.runes.FindIndex( r=> r.id == id);
            if (index < 0) return false;
            
            if (!await AdjustObolByAmount(-1 * await Common.gameConfig.Rougelike.GetRemoveRunePrice())) return false;
            PlayerData.runes.RemoveAt(index);
            PlayerData.runeRemovedCount += 1;
            
            if (shouldSave && !await SavePlayerData())
            {
                return false;
            }

            UnityThread.executeInUpdate(() =>
            {
                OnRuneChanged?.Invoke();
            });
            return true;
        }
        
        public async Task<bool> RemoveRuneInBonfire(string id, bool shouldSave = true)
        {
            var index = PlayerData.runes.FindIndex(r => r.id == id);
            if (index < 0) return false;
            
            PlayerData.runes.RemoveAt(index);
            
            if (shouldSave && !await SavePlayerData())
            {
                return false;
            }

            UnityThread.executeInUpdate(() =>
            {
                OnRuneChanged?.Invoke();
            });
            return true;
        }

        public async Task<bool> ProcessTrap(string id, bool shouldSave = true)
        {
            var index = PlayerData.applyingTraps.IndexOf(id);
            if (index < 0) return false;
            var trap = Common.RougelikeItemsData.Traps.FirstOrDefault(t => t.id == id);
            if (trap == null) return false;
            
            switch (id)
            {
                case RougelikeTraps.BearTrap:
                {
                    // Tất cả Unit đồng minh nhận sát thương (var)% MaxHP
                    DamageAll((float)trap.var / 100.0f, ActionItemType.Trap);
                    break;
                }
                case RougelikeTraps.Mud:
                {
                    	
                    // Lượt đầu tiên trong trận đấu tiếp theo, tất cả Unit đồng minh nhận trạng thái Slow (1 lượt)
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Slow,
                        turn = trap.var
                    });
                    break;
                }
                case RougelikeTraps.Snare:
                {
                    	
                    // Lượt đầu tiên trong trận đấu tiếp theo, tất cả Unit đồng minh nhận trạng thái Disarm (1 lượt)
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Disarm,
                        turn = trap.var
                    });
                    break;
                }
                case RougelikeTraps.Bandit:
                {
                    // Mất (var)% số @Obol hiện có.
                    AdjustObolByAmount(-1 * Common.round((float)PlayerData.obol * (float)trap.var / (float)100), shouldLog: false);
                    break;
                }
                case RougelikeTraps.Snakebite:
                {
                    // Lượt đầu tiên trong trận đấu tiếp theo, tất cả Unit đồng minh nhận trạng thái Poison (2 lượt)
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Poison,
                        turn = trap.var
                    });
                    break;
                }
                default: return false;
            }

            PlayerData.applyingTraps.RemoveAt(index);
            return !shouldSave || await SavePlayerData();
        }

        public static PotionData GetPotionData(string id = null)
        {
            return id == null 
                ? null : 
                Common.RougelikeItemsData.Potions.FirstOrDefault(p => p.id == id);
        }

        private async Task GetRunAwards()
        {
            var lightFuelUsed = PlayerData?.leaderboardData?.totalPathEnlightened ?? 0;
            float modifier = PlayerData?.leaderboardData?.totalFloorReached ?? 1;
            if (modifier > 1)
            {
                modifier = 1 + (modifier - 1) * 0.5f;
            }
            RunRewardedResources = new Dictionary<string, int>();
            try
            {
                if (ServerController.Instance?.Rpc == null) return;
                var router = ServerController.Instance.Rpc.Router;
                List<HaremSeeker.Offline.RpcResourceQuantity> rs = null;
                if (router != null && !string.IsNullOrEmpty(_dataId))
                {
                    var claimRes = await router.ClaimRoguelikeRunReward(
                        Common.gameConfig.Session,
                        _dataId,
                        lightFuelUsed,
                        modifier,
                        !AllUnitDead);
                    rs = claimRes?.GrantedResources;
                }
                else
                {
                    rs = await ServerController.Instance.Rpc.RoguelikeReward(
                        Common.gameConfig.Session, 
                        lightFuelUsed,
                        modifier);
                }
                Logger.Info("Received Rewards", JsonConvert.SerializeObject(rs));

                if (rs != null)
                {
                    foreach (var rpcResourceQuantity in rs)
                    {
                        if (rpcResourceQuantity == null || string.IsNullOrEmpty(rpcResourceQuantity.Id)) continue;
                        RunRewardedResources[rpcResourceQuantity.Id] = rpcResourceQuantity.Quantity;
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                RunRewardedResources.Clear();
            }
        }

        /// <summary>
        /// Generate story (with rate)
        /// </summary>
        /// <returns></returns>
        public async Task<MapEventStoryData> GetStory(bool shouldGenerate = true)
        {
            var cellData = CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
            if (cellData.eventData?.type != MapEventCellType.Story) return null;

            if (!string.IsNullOrEmpty(cellData.eventData.storyData?.id))
            {
                var story = Common.RougelikeItemsData.Stories.FirstOrDefault(s => s.id == cellData.eventData.storyData.id);
                cellData.eventData.storyData.data = story;
                shouldGenerate = false;
            }
            if (shouldGenerate)
            {
                // Get random story
                // var story =  Common.PickFromList(
                //     Common.RougelikeItemsData.Stories.FindAll(st => 
                //         st.tag == DataTag.Available));
                var story = Common.RougelikeItemsData.Stories.First(i => i.id == "RS-11");
                cellData.eventData.storyData = new MapEventStoryData()
                {
                    id = story.id,
                    currentSceneId = story.initSceneId,
                    data = story
                };
                await SavePlayerData();
            }

            return cellData.eventData.storyData;
        }

        public async Task<List<ShopItemData<RelicData>>> GetShopRelics(bool shouldGenerate = true)
        {
            var rs = new List<ShopItemData<RelicData>>();
            var cellData = CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
            if (cellData.eventData?.type != MapEventCellType.Shop) return null;

            // Return previous relics
            if (cellData.eventData.shopData?.relicsPriceById != null)
            {
                var shopData = cellData.eventData.shopData.relicsPriceById;
                foreach (var item in shopData)
                {
                    var data = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == item.Key);
                    if (data == null) continue;
                    var price = item.Value;
                    
                    rs.Add(new ShopItemData<RelicData>()
                    {
                        itemData = data,
                        price = price
                    });
                }
            }
            else if (shouldGenerate)
            {
                // Generate relics
                // Relic: Trong shop sẽ không bán Relic độ hiếm Epic nữa, mà chỉ bán Relic độ hiếm Common và Rare.
                var items = GetRelics(GameConfig.Roguelike.MAX_SHOP_RELIC,
                    new Dictionary<float, List<RelicRarity>>()
                    {
                        {100, new List<RelicRarity>() { RelicRarity.Common, RelicRarity.Rare}},
                    });
                foreach (var item in items)
                {
                    var price = GetShopItemPrice(item.rarity);
                    rs.Add(new ShopItemData<RelicData>()
                    {
                        itemData = item,
                        price = price
                    });
                }

                var savedData = new Dictionary<string, int>();
                rs.ForEach(item =>
                {
                    savedData.Add(item.itemData.id, item.price);
                });
                // Init shop data
                cellData.eventData.shopData ??= new MapEventShopData();
                cellData.eventData.shopData.relicsPriceById = savedData;
                await SavePlayerData();
            }
            else
            {
                return null;
            }

            return rs;
        }
        
        public async Task<List<ShopItemData<PotionData>>> GetShopPotions(bool shouldGenerate = true)
        {
            var rs = new List<ShopItemData<PotionData>>();
            var cellData = CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
            if (cellData.eventData?.type != MapEventCellType.Shop) return null;

            // Return previous relics
            if (cellData.eventData.shopData?.potionsPriceById != null)
            {
                var shopData = cellData.eventData.shopData.potionsPriceById;
                foreach (var item in shopData)
                {
                    var data = Common.RougelikeItemsData.Potions.FirstOrDefault(r => r.id == item.Key);
                    if (data == null) continue;
                    var price = item.Value;
                    
                    rs.Add(new ShopItemData<PotionData>()
                    {
                        itemData = data,
                        price = price
                    });
                }
            }
            else if (shouldGenerate)
            {
                // Generate relics
                var items = GetPotions(GameConfig.Roguelike.MAX_SHOP_POTION);
                foreach (var item in items)
                {
                    var price = GetShopItemPrice(item.rarity);
                    rs.Add(new ShopItemData<PotionData>()
                    {
                        itemData = item,
                        price = price
                    });
                }
                
                var savedData = new Dictionary<string, int>();
                rs.ForEach(item =>
                {
                    savedData.Add(item.itemData.id, item.price);
                });
                // Init shop data
                cellData.eventData.shopData ??= new MapEventShopData();
                cellData.eventData.shopData.potionsPriceById = savedData;
                await SavePlayerData();
            }
            else
            {
                return null;
            }

            return rs;
        }

        public async Task<List<ShopItemData<CardInfo>>> GetShopRunes(bool shouldGenerate = true)
        {
            var rs = new List<ShopItemData<CardInfo>>();
            var cellData = CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
            if (cellData.eventData?.type != MapEventCellType.Shop) return null;

            // Return previous relics
            if (cellData.eventData.shopData?.runesPriceById != null)
            {
                var shopData = cellData.eventData.shopData.runesPriceById;
                foreach (var item in shopData)
                {
                    var rune = CardInfo.init(item.Key);
                    var price = item.Value;
                    
                    rs.Add(new ShopItemData<CardInfo>()
                    {
                        itemData = rune,
                        price = price
                    });
                }
            }
            else if (shouldGenerate)
            {
                // Generate relics
                var items = GetRunes(GameConfig.Roguelike.MAX_SHOP_RUNE);
                foreach (var item in items)
                {
                    var price = GetShopItemPrice(item.cardLoad);
                    rs.Add(new ShopItemData<CardInfo>()
                    {
                        itemData = item,
                        price = price
                    });
                }
                
                var savedData = new Dictionary<string, int>();
                rs.ForEach(item =>
                {
                    savedData.Add(item.itemData.id, item.price);
                });
                
                // Init shop data
                cellData.eventData.shopData ??= new MapEventShopData();
                cellData.eventData.shopData.runesPriceById = savedData;
                await SavePlayerData();
            }
            else
            {
                return null;
            }

            return rs;
        }

        private int GetShopItemPrice(RelicRarity rarity = RelicRarity.Common)
        {
            // RelicPrice = RarityPrice * Random(0.75,1.25)
            var randomValue = Common.random.Next(75, 126);
            if (IsInDebugMode) randomValue =  75;
            return Common.round(GameConfig.Roguelike.ShopRelicPriceByRarities[rarity] * (randomValue / 100f));
        }
        
        private int GetShopItemPrice(PotionRarity rarity = PotionRarity.Common)
        {
            // PotionPrice = RarityPrice * Random(0.75,1.25)
            var randomValue = Common.random.Next(75, 126);
            if (IsInDebugMode) randomValue =  75;
            return Common.round(GameConfig.Roguelike.ShopPotionPriceByRarities[rarity] * (randomValue / 100f));
        }
        
        private int GetShopItemPrice(int skullRating = 2)
        {
            // RunePrice = SkullRating * SkullPrice * Random(0.75,1.25)
            var randomValue = Common.random.Next(75, 126);
            if (IsInDebugMode)  randomValue =  75;
            return Common.round(skullRating * GameConfig.Roguelike.SHOP_RUNE_PRICE_PER_SKULL* (randomValue / 100f));
        }

        /// <summary>
        /// Purchase relic at the current shop
        /// (identifying with current interacting pos)
        /// </summary>
        /// <param name="relicId">Purchasing relic id</param>
        /// <returns>Success/Failed</returns>
        public async Task<bool> PurchaseRelic(string relicId)
        {
            var relics = await GetShopRelics(false);
            if (relics == null) return false;
            
            var shopItemData = relics.FirstOrDefault(r => r.itemData.id == relicId);
            if (shopItemData == null) return false;
            
            var finalPrice = await GetShopDiscountPrice(shopItemData.price);

            if (!await AdjustObolByAmount(-1 * finalPrice)) return false;
            await ClaimRelic(shopItemData.itemData.id, false);
            await RemoveRelic(RougelikeRelics.JeweledGrail);
            
            return true;
        }
        
        /// <summary>
        /// Purchase relic at the current shop
        /// (identifying with current interacting pos)
        /// </summary>
        /// <param name="potionId">Purchasing relic id</param>
        /// <returns>Success/Failed</returns>
        public async Task<bool> PurchasePotion(string potionId)
        {
            var potions = await GetShopPotions(false);
            if (potions == null) return false;
            
            var shopItemData = potions.FirstOrDefault(r => r.itemData.id == potionId);
            if (shopItemData == null) return false;
            
            var finalPrice = await GetShopDiscountPrice(shopItemData.price);

            if (!await AdjustObolByAmount(-1 * finalPrice)) return false;
            await ClaimPotion(shopItemData.itemData.id, false);
            await RemoveRelic(RougelikeRelics.JeweledGrail);

            return true;
        }
        
        /// <summary>
        /// Purchase rune at the current shop
        /// (identifying with current interacting pos)
        /// </summary>
        /// <param name="potionId">Purchasing relic id</param>
        /// <returns>Success/Failed</returns>
        public async Task<bool> PurchaseRune(string runeId)
        {
            var runes = await GetShopRunes(false);
            if (runes == null) return false;
            
            var shopItemData = runes.FirstOrDefault(r => r.itemData.id == runeId);
            if (shopItemData == null) return false;

            var finalPrice = await GetShopDiscountPrice(shopItemData.price);

            if (!await AdjustObolByAmount(-1 * finalPrice)) return false;
            await ClaimRune(shopItemData.itemData.id, false);
            await RemoveRelic(RougelikeRelics.JeweledGrail);

            
            return true;
        }

        public async Task<bool> BribeTheGatekeeper()
        {
            if (!await AdjustObolByAmount(-1 * GetGatekeeperBribablePrice(), shouldLog: false))
            {
                return false;
            }

            await LeaveNode();
            return true;
        }

        public async Task<int> GetRemoveRunePrice()
        {
            var rr14 = await ProcessRelic(RougelikeRelics.CupOfSpeels, UsageType.OnTrigger);
            if (rr14.result)
            {
                return rr14.data.ToInt();
            }
            return (1+ PlayerData.runeRemovedCount) * GameConfig.Roguelike.REMOVE_RUNE_BASE_PRICE;
        }

        public async Task<int> GetShopDiscountPrice(int originalPrice)
        {
            var rs = originalPrice;
            var totalDiscountPercentage = await GetShopDiscountPercentage();
           
            var finalPrice = Common.round(rs - rs * totalDiscountPercentage);
            Logger.Info("Total discount percentage", totalDiscountPercentage.ToString());
            Logger.Info("Final price", $"{originalPrice} -> {finalPrice}");

            return finalPrice;
        }

        public async Task<float> GetShopDiscountPercentage()
        {
            var rs = 0f;
            var rr28 = await ProcessRelic(RougelikeRelics.TruthGem, UsageType.OnTrigger);
            if (rr28.result)
            {
                rs += rr28.data.ToFloat();
            }
            
            var rr41 = await ProcessRelic(RougelikeRelics.MembershipCard, UsageType.OnTrigger);
            if (rr41.result)
            {
                rs += rr41.data.ToFloat();
            }

            return rs;
        }

        public int GetGatekeeperBribablePrice()
        {
            return 200 * CurrentMap.level;
        }

        public async Task<bool> ProceedStoryAction(StoryOptionData option = null, int actionIndex = -1, bool shouldSave = true)
        {
            _storyOption = option;
            _storyActionIndex = actionIndex;
            if (_interactingCellPos == null) return false;
            
            var cellData = CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
            if (cellData?.eventData?.storyData == null) return false;

            if (!IsInStory) return false;
            
            var action = option.actions.ElementAtOrDefault(actionIndex);
            Logger.Info("ProceedStoryAction", JsonConvert.SerializeObject(action));

            if (action != null)
            {
                switch (action.type)
                {
                    case StoryOptionType.JumpToScene:
                    {
                        cellData.eventData.storyData.currentSceneId = (string)action.value;
                        break;
                    }
                    case StoryOptionType.Battle:
                    {
                        cellData.eventData.storyData.currentSceneOptionId =option.id;
                        cellData.eventData.storyData.currentSceneOptionStepIndex =actionIndex;
                        break;
                    }
                }
            }
            
            if (shouldSave) await SavePlayerData();
            return true;
        }

        public async Task<ReturnSet> ProcessRelic(
            string id,
            UsageType usageType = UsageType.Lifetime)
        {
            
            var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == id && (r.usageTypes ??  new List<UsageType>() { UsageType.Lifetime }).Contains(usageType));
            if (relic == null) return new ReturnSet(false);
            return await ProcessRelic(relic, usageType);
        }
        
        
        /// <summary>
        /// Process relic on claim
        /// </summary>
        /// <param name="id"></param>
        public async Task<ReturnSet> ProcessRelic(
            RelicData relic, 
            UsageType usageType = UsageType.Lifetime)
        {
            var id = relic.id;
            if (!HasRelic(id)) return new ReturnSet(false);
            Logger.NotificationInfo($"{id} triggered", JsonConvert.SerializeObject(relic));

            object data = null;
            switch (id)
            {
                case RougelikeRelics.PotionBelt when usageType == UsageType.Onetime:
                {
                    // Thêm (pA) slot Potion.
                    PlayerData.maxPotionSlotCount += relic.pA;
                    UnityThread.executeInUpdate(() =>
                    {
                
                        OnPotionChanged?.Invoke();
                    });
                    break;
                }
                case RougelikeRelics.InvincibleGauntlet when usageType == UsageType.Onetime:
                {
                    await AddStack(id, 0, shouldAutoIncrease: true);
                    break;
                }
                case RougelikeRelics.LuckyTablet when usageType == UsageType.OnTrigger:
                {
                    data = relic.pA;
                    break;
                }
                case RougelikeRelics.LuckyCube when usageType == UsageType.OnTrigger:
                {
                    await AddStack(id);
                    data = PlayerData.stackCounters[id].count % relic.pA == 0;
                    break;
                }
                case RougelikeRelics.BenedictionGrail when usageType == UsageType.Onetime:
                {
                    await AddStack(id, 0, shouldAutoIncrease: true);
                    break;
                }
                case RougelikeRelics.TruthGem:
                {
                    // Giảm (pA)% giá @Obol của tất cả mặt hàng trong cửa hàng.
                    data = relic.pA / 100f;
                    break;
                }
                case RougelikeRelics.MembershipCard:
                {
                    // Giảm (pA)% giá @Obol của tất cả mặt hàng trong cửa hàng.
                    data = relic.pA / 100f;
                    break;
                }
                case RougelikeRelics.CupOfSpeels:
                {
                    // Dịch vụ xóa bài ở Cửa hàng luôn có giá (pA) @Obol.
                    data = relic.pA;

                    break;
                }
                case RougelikeRelics.Apple when usageType == UsageType.Onetime:
                {
                    // +(pA)% MaxHP của tất cả Unit (và hồi phục tương đương)
                    HealAll(relic.pA /100f, ActionItemType.Relic);
                    break;
                }
                case RougelikeRelics.Skateboard:
                {
                    // Mỗi Unit bắt đầu mỗi trận đấu với trạng thái @Disarm ((pB) lượt)
                    data = new List<IngameStatusFxInitData>()
                    {
                        new()
                        {
                            statusFx = UnitStatusFXs.Disarm,
                            turn = relic.pB,
                            affectedByItemId = relic.id
                        },
                    };
                    break;
                }
                case RougelikeRelics.VenomHand when usageType == UsageType.OnTrigger:
                {
                    //Mọi Unit đồng minh nhận @Steel ((pA) lượt) vào đầu mỗi trận đấu boss.
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Steel,
                        turn = relic.pA,
                        affectedByItemId =  relic.id,
                    });
                    break;
                }
                case RougelikeRelics.RobesOfTruth when usageType == UsageType.OnTrigger:
                {
                    AddStack(id);
                    break;
                }
                case RougelikeRelics.Cheesecake when usageType == UsageType.Onetime:
                {
                    // +(pA)% MaxHP của tất cả Unit (và hồi phục tương đương)
                    HealAll(relic.pA /100f, ActionItemType.Relic);
                    break;
                }
                case RougelikeRelics.BoxingGloves when usageType == UsageType.Lifetime:
                {
                    data = new List<IngameStatusFxInitData>()
                    {
                        new()
                        {
                            statusFx = UnitStatusFXs.Slow,
                            turn = relic.pB,
                            affectedByItemId =  relic.id

                        },
                    };
                    break;
                }
                case RougelikeRelics.AlchemySeal when usageType == UsageType.OnTrigger:
                {
                    // Hiệu ứng của Potion khi được sử dụng sẽ được áp dụng hai lần.
                    data = 2;
                    break;
                }
                case RougelikeRelics.AzureSphere when usageType == UsageType.OnTrigger:
                {
                    // Nhận (pA) @Obol mỗi khi bước vào node (?)
                    await AdjustObolByAmount(relic.pA, false);
                    break;
                }
                case RougelikeRelics.RustedCoin:
                {
                    // Nhận (pA) @Obol.
                    await AdjustObolByAmount(relic.pA, false);
                    break;
                }
                case RougelikeRelics.GoldenLeaf when usageType == UsageType.Onetime:
                {
                    // +(pA)% MaxHP của tất cả Unit (và hồi phục toàn bộ HP)
                    // Sửa logic: +(pA)% MaxHP của tất cả Unit và hồi phục tương đương (thay vì toàn bộ)
                    HealAll(relic.pA / 100f, ActionItemType.Relic);
                    break;
                }
                case RougelikeRelics.Pizza when usageType == UsageType.Onetime:
                {
                    // +(pA)% MaxHP của tất cả Unit (và hồi phục tương đương)
                    HealAll(relic.pA /100f, ActionItemType.Relic);
                    break;
                }
                case RougelikeRelics.StrongRope when usageType == UsageType.OnTrigger:
                {
                    // Khi bắt đầu trận đấu Miniboss hoặc Boss, hồi phục (pA)% MaxHP của mọi Unit.
                    HealAll(relic.pA / 100f, ActionItemType.Relic);
                    break;
                }
                case RougelikeRelics.SpiritboundSkull when usageType == UsageType.OnTrigger:
                {
                    // Hồi phục (pA)% MaxHP của tất cả Unit khi bắt đầu một trận đấu.
                    HealAll(relic.pA / 100f, ActionItemType.Relic);
                    break;
                }
                case RougelikeRelics.CuriousityBox when usageType == UsageType.Onetime:
                {
                    // Khi nhận Relic này, người chơi lập tức được thưởng (pA) Potion bất kỳ.
                    await ClaimPotion(GetPotions(relic.pA).First().id, false);
                    break;
                }
                case RougelikeRelics.EternityStatutte when usageType == UsageType.OnTrigger:
                {
                    // Hồi phục (pA)% MaxHP của tất cả Unit mỗi khi bước vào node Shop.
                    HealAll(relic.pA/100f, ActionItemType.Relic);
                    break;

                }
                case RougelikeRelics.GobletOfProsperity when usageType == UsageType.OnTrigger:
                {
                    // Luôn luôn có phần thưởng là (pA) Potion ngẫu nhiên cuối mỗi trận đấu.
                    // Tỷ lệ drop Potion theo độ hiếm là 60% Common, 25% Rare, 15% Epic. 
                    QueuePotionReward.AddRange(GetPotions(1, new Dictionary<float, List<PotionRarity>>()
                    {
                        {60, new List<PotionRarity>() { PotionRarity.Common }},
                        {85, new List<PotionRarity>() { PotionRarity.Rare }},
                        {100, new List<PotionRarity>() { PotionRarity.Epic }},
                    }));
                    break;
                }
                case RougelikeRelics.InfinityCrown when usageType == UsageType.Onetime:
                {
                    // Nhận (pA) @Obol. Không thể sử dụng Potion được nữa.
                    await AdjustObolByAmount(999, false);
                    await RemovePotions();
                  
                    break;
                }
                case RougelikeRelics.InfinityCrown when usageType == UsageType.Lifetime:
                {
                    break;
                }
                case RougelikeRelics.DamnationShard when usageType == UsageType.Lifetime:
                {
                    // Tất cả Unit nhận trạng thái @Steel ((pA) lượt) và @Haste ((pA lượt) khi bắt đầu mỗi trận đấu.
                    // Mỗi lượt, người chơi chỉ có thể rút tối đa (pB) lá Rune.
                    data = new List<IngameStatusFxInitData>()
                    {
                        new()
                        {
                            statusFx = UnitStatusFXs.Steel,
                            turn = relic.pA,
                            affectedByItemId =  relic.id

                        },
                        new()
                        {
                            statusFx = UnitStatusFXs.Haste,
                            turn = relic.pA,
                            affectedByItemId =  relic.id

                        }
                    };
                    break;
                }
                case RougelikeRelics.DamnationShard when usageType == UsageType.OnTrigger:
                {
                    data = relic.pB;
                    break;
                }
                case RougelikeRelics.OldGinger:
                {
                    // Tất cả Unit đồng minh nhận (pA) @Immune khi bắt đầu mỗi trận đấu.
                    data = new List<IngameStatusFxInitData>()
                    {
                        new()
                        {
                            statusFx = UnitStatusFXs.Immune,
                            turn = -1,
                            value = relic.pA,
                            affectedByItemId =  relic.id

                        }
                    };
                    break;
                }
                case RougelikeRelics.FourLeftClover:
                {
                    // Tăng (pA)% số @Obol nhận được sau mỗi trận đấu.
                    data = relic.pA / 100f;

                    break;

                }
                case RougelikeRelics.LibertyTiara:
                {
                    // Hồi phục thêm (pA)% MaxHP của Unit khi nghỉ ngơi tại node Lửa trại.
                    HealAll(relic.pA / 100f, ActionItemType.Relic);
                    break;

                }
                case RougelikeRelics.MummifiedHand:
                {
                    data = relic.pA;
                    break;
                }
                case RougelikeRelics.PhilosophersStaff when usageType == UsageType.OnTrigger:
                {
                    data = relic.pA / 100f;
                    break;
                }
                case RougelikeRelics.RunedBox:
                {
                    // Khi bắt đầu mỗi trận đấu, mọi Unit đối thủ sẽ nhận @Disarm ((pA) lượt)
                    data = new List<IngameStatusFxInitData>()
                    {
                        new()
                        {
                            statusFx = UnitStatusFXs.Disarm,
                            turn = relic.pA,
                            applyOnAlly = false,
                            affectedByItemId =  relic.id

                        }
                    };
                    break;
                }
                case RougelikeRelics.SymbolsOfProtection when usageType == UsageType.OnTrigger:
                {
                    // Mỗi khi dừng lại ở trạm nghỉ, trận đấu tiếp theo mỗi Unit sẽ nhận được (pA) @Immune khi bắt đầu trận đấu.
                    AddIngameStatusFxToQueue(new IngameStatusFxInitData()
                    {
                        statusFx = UnitStatusFXs.Immune,
                        turn = -1,
                        value = relic.pA,
                        affectedByItemId =  relic.id
                    });
                    break;
                }
                case RougelikeRelics.AngelicSymbol when usageType == UsageType.OnTrigger:
                {
                    // Mỗi khi sử dụng một Potion bất kỳ lên một Unit đồng minh, Unit đó sẽ được hồi phục (pA)% MaxHP.
                    HealAll(relic.pA / 100f, ActionItemType.Relic);
                    break;
                }
                case RougelikeRelics.SancitifyingLamp when usageType == UsageType.OnTrigger:
                {
                    // Với mỗi (pB) lá bài mà người chơi có trong bộ bài, mọi Unit sẽ được tự động hồi phục (pA)% MaxHP khi bước vào node Lửa trại.
                    var multipler = Common.round(PlayerData.runes.Count * 1f / relic.pB);
                    HealAll(multipler * relic.pA / 100f, ActionItemType.Relic);
                    break;
                    
                }
                case RougelikeRelics.AnarchySword when usageType == UsageType.OnTrigger:
                {
                    // Khi hồi máu ở Bonfire, chỉ nhận được một nửa số %HP nhận được (tức 25% với Unit còn sống và 10% với Unit được hồi sinh) 
                    data = 0.5f;
                    break;
                }
                case RougelikeRelics.AnarchySword when usageType == UsageType.Lifetime:
                {
                    // Tất cả Unit đồng minh nhận (pA) Base Critical.
                    data = new List<IngameStatusFxInitData>()
                    {
                        new()
                        {
                            statusFx = UnitStatusFXs.Critical,
                            turn = -1,
                            value = relic.pA,
                            affectedByItemId =  relic.id
                        }
                    };
                    break;
                }
                case RougelikeRelics.CrackedBiscuit:
                {
                    // Tăng gấp đôi tỷ lệ nhận Relic loại Rare sau các trận đấu thường.
                    break;
                }
                case RougelikeRelics.GoldenShovel when usageType == UsageType.OnTrigger:
                {
                    // Người chơi có thể lựa chọn hoạt động đào Relic tại node Lửa trại để nhận một Relic ngẫu nhiên với tỷ lệ drop tương đương Rương kho báu.
                    break;
                }
                case RougelikeRelics.RecycleBin when usageType == UsageType.OnTrigger:
                {
                    // Người chơi có thể bỏ một lá bài ở ô Lửa trại.
                    break;
                }
                case RougelikeRelics.ParadiseCrown when usageType == UsageType.OnTrigger:
                {
                    // Khi bắt đầu trận đấu, Unit nào có ít hơn (pB)% MaxHP, Unit đó sẽ được hồi phục (pA)% MaxHP.
                    foreach (var unitId in PlayerData.unitHps.Keys.ToList())
                    {
                        if (PlayerData.unitHps[unitId] <= 0) continue;
                        if (PlayerData.unitHps[unitId] >= relic.pB / 100f) continue;
                        Heal(unitId, relic.pA / 100f, ActionItemType.Relic);
                    }
                    break;
                }
                case RougelikeRelics.AthanasiaMirror:
                {
                    // Các trận đấu Enemy thường sẽ không xuất hiện tại các node (?) nữa.
                    break;
                }
                case RougelikeRelics.JeweledGrail:
                {
                    // Nhận (pA) @Obol mỗi khi sang một node mới. Relic sẽ không còn hiệu lực khi người chơi tiêu một khoản tiền bất kỳ đầu tiên tại node Shop.
                    await AdjustObolByAmount(relic.pA, false);
                    break;
                }
            }
            if (
                (relic.usageTypes ??  new List<UsageType>() { UsageType.Lifetime }).SequenceEqual(new List<UsageType>() { UsageType.Onetime })) 
                await RemoveRelic(id, false);
            return new ReturnSet(true, data);
        }
        
        public async Task UseRelicsTurn()
        {
            foreach (var relicId in PlayerData.applyingRelics.Keys.ToList())
            {
                await UseRelicTurn(relicId);
            }
        }

        public async Task UseRelicTurn(string id)
        {
            if (!PlayerData.applyingRelics.ContainsKey(id)) return;
            
            var shouldRemove = false;
            // Prevent removing infinite turn relics
            if (PlayerData.applyingRelics[id].turnLeft > 0)
            {
                PlayerData.applyingRelics[id].turnLeft = Math.Max(0, PlayerData.applyingRelics[id].turnLeft - 1);
            }
            shouldRemove = PlayerData.applyingRelics[id].turnLeft == 0;
            if (shouldRemove)
                await RemoveRelic(id, false);
        }
        
        private async Task UsePotionTurn(string id)
        {
            var shouldRemove = false;
            // Prevent removing infinite turn relics
            if (PlayerData.applyingPotions[id].turnLeft > 0)
            {
                PlayerData.applyingPotions[id].turnLeft = Math.Max(0, PlayerData.applyingPotions[id].turnLeft - 1);
            }
            shouldRemove = PlayerData.applyingPotions[id].turnLeft == 0;
            if (shouldRemove)
                await RemoveApplyingPotion(id, false);
        }

        public async Task<List<CardInfo>> GetAfterMatchRuneRewards(bool isBossBattle = false)
        {
            // Chọn 1 trong 3 thẻ bài Rune được generate ngẫu nhiên,
            // với điều kiện là số đầu lâu tối đa mỗi Rune là 4.
            var runeCount = GameConfig.Roguelike.MAX_CLAIMABLE_RUNE;
            var rr43 = await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.MummifiedHand,
                UsageType.OnTrigger);
            if (rr43.result)
            {
                runeCount += rr43.data.ToInt();
            }

            var runes = Common.gameConfig.Rougelike.GetRunes(
                runeCount,
                maxSkull: isBossBattle
                    // ? GameConfig.MAX_ROUGELIKE_RUNE_SKULL_IN_BOSS_BATTLE_REWARD
                    // : GameConfig.MAX_ROUGELIKE_RUNE_SKULL_IN_BATTLE_REWARD,
                    ? GameConfig.Roguelike.MAX_RUNE_SKULL_IN_BOSS_BATTLE_REWARD
                    : GameConfig.Roguelike.MAX_RUNE_SKULL_IN_BATTLE_REWARD,
                minSkull: isBossBattle
                    // ? GameConfig.MIN_ROUGELIKE_RUNE_SKULL_IN_BOSS_BATTLE_REWARD
                    // : GameConfig.MIN_ROUGELIKE_RUNE_SKULL_IN_BATTLE_REWARD);
                    ? GameConfig.Roguelike.MIN_RUNE_SKULL_IN_BOSS_BATTLE_REWARD
                    : GameConfig.Roguelike.MIN_RUNE_SKULL_IN_BATTLE_REWARD);

            return runes;
        }

        public async Task<List<RelicData>> GetAfterMatchRelicRewards(bool isBossBattle = false)
        {
            // Nếu thưởng Relic: Chọn 1 trong 3 Relic được generate ngẫu nhiên (không trùng với Relic mà người chơi đã sở hữu),
            // với điều kiện là độ hiếm của Relic là Common.
            var rate = new Dictionary<float, List<RelicRarity>>()
            {
                { 100, new List<RelicRarity>() { RelicRarity.Common } },
            };

            if (isBossBattle)
            {
                // Chọn 1 trong 3 Relic được generate ngẫu nhiên từ pool, đảm bảo 100% thuộc độ hiếm Epic.
                rate = new Dictionary<float, List<RelicRarity>>()
                {
                    { 100, new List<RelicRarity>() { RelicRarity.Epic } },
                };
                
            }else if ((await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.CrackedBiscuit, UsageType.OnTrigger)).result)
            {
                // Tăng gấp đôi tỷ lệ nhận Relic loại Rare sau các trận đấu thường.
            }
            
            var relics = GetRelics(GameConfig.Roguelike.MAX_CLAIMABLE_RELIC, rate );
            return relics;
        }
    }
}
