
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
        public async Task<bool> SummarizeMatch(
            bool isVictory,
            Dictionary<string, float> remainingUnitHps,
            List<string> enemyIds,
            string bossId,
            bool shouldSave = true, 
            bool shouldHeal = true,
            bool shouldCountStat = true)
        {
            var reviveRs = await ProcessPotion(RougelikePotions.Rebirth, UsageType.OnTrigger, true, false);
            if (reviveRs.result && !isVictory)
            {
                foreach(var unitId in remainingUnitHps.Keys.ToList())
                {
                    remainingUnitHps[unitId] = reviveRs.data.ToFloat();
                }
            }
            
            // Save remaining hps
            foreach(var unitId in remainingUnitHps.Keys.ToList())
            {
                if (!PlayerData.selectedUnitIds.Contains(unitId)) continue;
                if (!PlayerData.unitHps.ContainsKey(unitId)) continue;
                PlayerData.unitHps[unitId] = remainingUnitHps[unitId];
            }

            if (!isVictory)
            {
                // Story nodes
                // Reset variable to prevent re-activate modal
                await ProceedStoryAction(shouldSave: false);
                if (await TryEndRun(false)) return false;
                
                if (shouldSave) await SavePlayerData();
                return false;
            }
            
            if (_interactingCellPos == null) return false;
            if (shouldCountStat)
            {
                await ProcessRelic(RougelikeRelics.RobesOfTruth, UsageType.OnTrigger);
                await ProcessRelic(RougelikeRelics.GobletOfProsperity, UsageType.OnTrigger); 
                var bossCount = string.IsNullOrEmpty(bossId) ? 0 : 1;
                PlayerData.leaderboardData.totalEnemiesDefeated += (enemyIds?.Count ?? 0) + bossCount;
                PlayerData.leaderboardData.totalBossDefeated += bossCount;
                PlayerData.leaderboardData.totalBattleWon += 1;
            }
            if (shouldHeal) HealAfterMatch();

            // Story nodes
            // Prevent leaving node to re-activate modal
            if (IsInStory)
            {
                Logger.Info($"Continue story {JsonConvert.SerializeObject(_storyOption)} | {_storyActionIndex}");
                await ProceedStoryAction(_storyOption, _storyActionIndex + 1, shouldSave);
                return true;
            }
            
            
            // Enemy/Boss nodes
            await Enlighten(_interactingCellPos, shouldSave: false, shouldValidate: false);
            if (await TryEndRun(true))
            {
                return true;
            }
            await LeaveNode(false);
            if (shouldSave) await SavePlayerData();

            return true;
        }

        public void HealAfterMatch()
        {
            // Hồi phục 20% MaxHP cho các Unit đã xuất trận.
            // (DEPRECATED) Hồi phục 40% MaxHP cho các Unit không xuất trận.
            // Unit không tham đấu được hồi phục 30% MaxHP (thay vì 40%)
            foreach (var id in PlayerData.unitHps.Keys.ToList())
            {
                if (PlayerData.selectedUnitIds.Contains(id))
                {
                    Heal(id, 0.2f, ActionItemType.None);
                }
                else Heal(id, 0.3f, ActionItemType.None);
            }
        }

        public List<string> GetIngameBuffs()
        {
            var rs = new List<string>();
            rs.AddRange(PlayerData.applyingRelics.Keys);
            rs.AddRange(PlayerData.applyingPotions.Keys);
            return rs;
        }

        public List<string> GetIngameDebuffs()
        {
            var rs = new List<string>();
            rs.AddRange(PlayerData.applyingRelics.Keys);
            rs.AddRange(PlayerData.applyingTraps);
            return rs;
        }

        public async Task<UnitInitData> GetUnitAdjustedInitInfo(
            UnitInitData originInitData, 
            bool isEnemy = false, 
            bool isBoss = false,
            bool isBossFight =false)
        {
            var newInitInfo = originInitData;
            // TEST ONLY
            if (isEnemy)
            {
                newInitInfo.maxHpMultipler = 1f;
                newInitInfo.spdMultiplier = 1f;
                newInitInfo.atkMultiplier = 1f;
            }
            
            foreach (var id in PlayerData.applyingRelics.Keys.ToList())
            {
                var data = Common.RougelikeItemsData.Relics.FirstOrDefault(r => id == r.id);
                if (data == null) continue;
                
                switch (id)
                {
                    case RougelikeRelics.BoxingGloves:
                    {
                        if (isEnemy) break;
                        Logger.Info(data.id);

                        newInitInfo.atkMultiplier += data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.Skateboard:
                    {
                        if (isEnemy) break;
                        Logger.Info(data.id);

                        newInitInfo.spdMultiplier += data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.RobesOfTruth:
                    {
                        // +(pA)% MaxHP cho tất cả Unit đồng minh sau mỗi trận đấu
                        if (isEnemy) break;
                        Logger.Info(data.id);
                        
                        newInitInfo.maxHpMultipler += (PlayerData.stackCounters.GetValueOrDefault(id)?.count ?? 0) * data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.CrownOfEvil:
                    {
                        // -(pA)% MaxHP của tất cả Enemy thường trong trận đấu Boss.
                        if (!isEnemy) break;
                        if (!isBossFight) break;
                        if (isBoss) break;

                        Logger.Info(data.id);

                        newInitInfo.currentHpPercentage -= data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.Apple:
                    {
                        if (isEnemy) break;
                        Logger.Info(data.id);

                        // +(pA)% MaxHP của tất cả Unit
                        newInitInfo.maxHpMultipler += data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.Cheesecake:
                    {
                        if (isEnemy) break;
                        Logger.Info(data.id);


                        // +(pA)% MaxHP của tất cả Unit
                        newInitInfo.maxHpMultipler += data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.GoldenLeaf:
                    {
                        if (isEnemy) break;
                        Logger.Info(data.id);

                        // +(pA)% MaxHP của tất cả Unit
                        newInitInfo.maxHpMultipler += data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.Pizza:
                    {
                        if (isEnemy) break;
                        Logger.Info(data.id);

                        // +(pA)% MaxHP của tất cả Unit
                        // Sửa logic: Cộng (pA)%ATK của tất cả Unit (thay vì MaxHP như trước)
                        newInitInfo.atkMultiplier += data.pA / 100f;
                        break;
                    }
                    case RougelikeRelics.CageOfSouls:
                    {
                        // Tất cả Unit đối thủ trong (pA) trận đấu tiếp theo đều có HP = 1
                        if (!isEnemy) break;
                        Logger.Info(data.id);

                        newInitInfo.customHp = 1;
                        break;
                    }
                }
            }
            foreach (var potionId in PlayerData.applyingPotions.Keys.ToList())
            {
                var data = Common.RougelikeItemsData.Potions.FirstOrDefault(r => potionId == r.id);
                if (data == null) continue;

                switch (potionId)
                {
                    case RougelikePotions.FruitJuice:
                    {
                        // Tăng *(pA)*% MaxHP
                        if (isEnemy) break;
                        newInitInfo.maxHpMultipler += data.pA / 100f * PlayerData.applyingPotions[potionId].multiplier;
                        break;
                    }
                }
            }
            return newInitInfo;
        }

        public async Task<List<UnitInitData>> GetUnitsInitInfo(bool selectedOnly = true)
        {
            var rs = new List<UnitInitData>();
            var list = PlayerData.unitSpecs;
            if (selectedOnly) list = list.FindAll(u => PlayerData.selectedUnitIds.Contains(u.id));
            foreach (var unitSpec in list)
            {
                var initData = new UnitInitData()
                {
                    id = unitSpec.id,
                    customSpec = unitSpec,
                    currentHpPercentage = PlayerData?.unitHps.GetValueOrDefault(unitSpec.id) ?? 1f,
                    
                };
                rs.Add(await GetUnitAdjustedInitInfo(initData));
            }

            return rs;
        }

        private async Task<bool> TryEndRun(bool isVictory, bool force = false, bool shouldGetReward = true)
        {
            var rs = force;
            if (!force)
            {
                switch (isVictory)
                {
                    case false when AllUnitDead:
                        rs = true;
                        break;
                    case true:
                    {
                        var cellData = _interactingCellPos != null ? CurrentMap?.cells?.GetValueOrDefault(_interactingCellPos) : null;
                        rs = cellData?.engageData?.nodeId?.StartsWith(GameConfig.Roguelike.END_RUN_KEY) ?? false;
                        break;
                    }
                }
            }

            if (RunEnded && !force) return true;
            RunEnded = rs;
            Logger.ConditionalInfo("Run ended?", isTrue: RunEnded);
            if (RunEnded)
            {
                if (PlayerData != null) PlayerData.endedAt = DateTime.Now;
                await SavePlayerData();
                await SubmitToLeaderboard();
                if (shouldGetReward) await GetRunAwards();
                UnityThread.executeInUpdate(() => {
                    OnRunEnded?.Invoke();
                });
            }
            return RunEnded;
        }

        public async Task<bool> ForceEnd()
        {
            return await TryEndRun(true, true);
        }

        public List<UnitInitData> GetStoryEnemiesInitData(StoryEnemyType type)
        {
            var multiplierByType = new Dictionary<StoryEnemyType, float>()
            {
                { StoryEnemyType.Easy , 0.5f},
                { StoryEnemyType.Normal, 0.5f},
                { StoryEnemyType.Hard , 0.5f}
            };
            // Get 3 random enemies
            var enemyIds = GameStorage.GetEnemyIdByDifficulty(GetDifficulty(CurrentMap.level),
                Common.gameConfig.Units
                    .Where(u => u.unitInfo.isBoss)
                    .Select(u => u.unitInfo.id).ToList());
            var multiplier = multiplierByType.GetValueOrDefault(type);
            const int MAX_GENERATED_COUNT = 3;
            var enemies = Common.GetSampleFromList(enemyIds, MAX_GENERATED_COUNT, true)
                .Select(id => Common.gameConfig.Units.First(u => u.unitInfo.id == id));
            return enemies.Select(e => new UnitInitData()
            {
                id = e.unitInfo.id,
                config = e,
                atkMultiplier = multiplier,
                spdMultiplier = multiplier,
                maxHpMultipler = multiplier
            }).ToList();
        }

        public async Task<List<UnitInitData>> GetBattleEnemies(
            bool shouldGenerate = true, 
            MapCellData cellData = null, 
            bool shouldSave = true,
            int level = -1)
        {
            var rs = new List<UnitInitData>();
            cellData ??= CurrentMap.cells.GetValueOrDefault(_interactingCellPos);
            if (!new List<MapEngageCellType>() { MapEngageCellType.Boss , MapEngageCellType.Enemy}
                .Contains(cellData.engageData?.type ?? MapEngageCellType.Loot)) return null;

            // Return previous relics
            if (cellData.engageData.generatedUnits != null)
            {
                rs = cellData.engageData.generatedUnits;
            }
            else if (shouldGenerate)
            {
                Logger.Info("Generating enemies");
                var atkMultiplier = 0.5f;
                var spdMultiplier = 0.5f;
                var maxHpMultiplier = 0.5f;
                // Generate enemies
                var enemyIds = GameStorage.GetEnemyIdByDifficulty(GetDifficulty(level),
                    Common.gameConfig.Units
                        .Where(u => u.unitInfo.isBoss)
                        .Select(u => u.unitInfo.id).ToList());
                const int MAX_GENERATED_COUNT = 3;
                rs = Common.GetSampleFromList(enemyIds
                    .Select(id => new UnitInitData()
                    {
                        id = id,
                        atkMultiplier = atkMultiplier,
                        spdMultiplier = spdMultiplier,
                        maxHpMultipler = maxHpMultiplier,
                    }).ToList(), MAX_GENERATED_COUNT, true) ;
                cellData.engageData.generatedUnits= rs;
                if (shouldSave) await SavePlayerData();
            }
            else
            {
                return null;
            }

            Logger.Info(JsonConvert.SerializeObject(rs));
            return rs;
        }

        public List<string> GetDeadUnitIds()
        {
            return PlayerData.unitHps.Keys.Where(id => PlayerData.unitHps[id] <= 0).ToList();
        }

        public async Task<List<IngameStatusFxInitData>> GetQueueStatusFxInitData(
            bool shouldClearQueue = true
            )
        {
            var rs = Common.gameConfig.Rougelike.PlayerData.queueingIngameFxs.Values.ToList();
            // Clean up queue
            if (shouldClearQueue) Common.gameConfig.Rougelike.PlayerData.queueingIngameFxs.Clear();
            foreach (var relicId in PlayerData.applyingRelics.Keys.ToList())
            {
                var processRelicRs = await ProcessRelic(relicId);
                if (!processRelicRs.result) continue;
                if (processRelicRs.data is List<IngameStatusFxInitData> list)
                {
                    rs.AddRange(list);
                }
            }
            return rs;
        }

        public void DamageMany(List<string> unitIds, float percentage, ActionItemType damageItemType)
        {
            foreach (var id in unitIds)
            {
                Damage(id, percentage, damageItemType);
            }
        }
        
        public void DamageAll(float percentage, ActionItemType damageItemType)
        {
            foreach (var id in PlayerData.unitHps.Keys.ToList())
            {
                Damage(id, percentage, damageItemType);
            }
        }

        private void Damage(string unitId,  float percentage, ActionItemType damageItemType)
        {
            if (!PlayerData.unitHps.ContainsKey(unitId)) return;
            PlayerData.unitHps[unitId] = Math.Clamp(PlayerData.unitHps[unitId] - percentage, 0, 1);
        }


        private void HealMany(List<string> unitIds, float percentage, ActionItemType healedItemType)
        {
            foreach (var id in unitIds)
            {
                Heal(id, percentage, healedItemType);
            }
        }
        
        public void HealAll(float percentage, ActionItemType healedItemType)
        {
            foreach (var id in PlayerData.unitHps.Keys.ToList())
            {
                Heal(id, percentage, healedItemType);
            }
        }

        private void Heal(string unitId,  float percentage, ActionItemType healedItemType)
        {
            if (!PlayerData.unitHps.ContainsKey(unitId)) return;
            
            // Prevent healing hp on dead units
            if (PlayerData.unitHps[unitId] == 0) return;

            Logger.Info($"Healing {percentage * 100}% HP for {unitId}");
            PlayerData.unitHps[unitId] = Math.Min(1, PlayerData.unitHps[unitId] + percentage);
        }

        private async Task AddIngameStatusFxToQueue(IngameStatusFxInitData statusFxInitData, bool shouldSave = true)
        {
            if (!PlayerData.queueingIngameFxs.ContainsKey(statusFxInitData.statusFx))
            {
                PlayerData.queueingIngameFxs.Add(statusFxInitData.statusFx, statusFxInitData);
                
            }
            else
            {
                PlayerData.queueingIngameFxs[statusFxInitData.statusFx].turn += statusFxInitData.turn;
                PlayerData.queueingIngameFxs[statusFxInitData.statusFx].value += statusFxInitData.value;
            }

            if (shouldSave) await SavePlayerData();
        }
    }
}
