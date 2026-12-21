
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
    public class RougelikeController: GameModeController
    {
        private bool _isTesting = false;
        public bool IsTesting
        {
            get => _isTesting;
            set
            {
                _isTesting = value;
                Logger.ConditionalInfo("Rougelike | Testing mode", _isTesting.ToString(), _isTesting);
            }
        }

        // ONLY CHANGE THIS ON NEW PlayerData Structure
        // This will force users to re-init new PlayerData
        public const string PLAYER_DATA_VERSION = "v5";
        public static bool IsInDebugMode = false;
        private string _dataId = null;
        public PlayerData PlayerData { get; private set; } = null;
        public bool RunEnded = false;
        public List<PotionData> QueuePotionReward = new List<PotionData>();
        public Dictionary<string, int> RunRewardedResources = new Dictionary<string, int>();

        public int TotalMapBossCount
        {
            get
            {
                return _worldMap?.maps?.Values.Count(c => c.hasBoss) ?? 0;
            }
        }

        public MapAssetData CurrentMapAsset
        {
            get
            {
                var themeIdx = CurrentMap?.themeIndex ?? 0;
                if (themeIdx < 0 || themeIdx >= GameConfig.Roguelike.MapIds.Count) themeIdx = 0;
                return Common.RougelikeItemsData?.MapAssetsByIds?.GetValueOrDefault(GameConfig.Roguelike.MapIds[themeIdx]);
            }
        }
        public MapData CurrentMap
        {
            get
            {
                if (_worldMap?.maps == null) return null;
                if (PlayerData?.currentMapPos == null)
                {
                    // Get starting map
                    return _worldMap.maps.Values.FirstOrDefault(m => m.type == MapType.Start);
                }

                return _worldMap.maps.GetValueOrDefault(PlayerData.currentMapPos);
            }
        }
        private WorldMapData _worldMap = null;
        private MapPos _interactingCellPos = null;
        
        
        // Story progress
        private int _storyActionIndex = -1;
        private StoryOptionData _storyOption = null;
        public static bool IsInStory => Common.gameConfig.Rougelike._storyOption != null && Common.gameConfig.Rougelike._storyActionIndex > -1;

        public static bool AllUnitDead
        {
            get
            {
                var hps = Common.gameConfig?.Rougelike?.PlayerData?.unitHps;
                if (hps == null || hps.Count == 0) return false;
                Logger.Info(JsonConvert.SerializeObject(hps));
                return !hps.Values.Any(hp => hp > 0);
            }
        }
        public static bool HasTorch => (Common.gameConfig?.Rougelike?.PlayerData?.lightFuel ?? 0) > 0;
        public static bool HasMaxTorch => (Common.gameConfig?.Rougelike?.PlayerData?.lightFuel ?? 0) >= GameConfig.Roguelike.MAX_TORCH;
        public static bool CanClaimMoreRelics => true;
        public static bool CanClaimMoreRunes => true;
        public static bool CanClaimMorePotions => Common.gameConfig?.Rougelike?.PlayerData != null &&
                                                  Common.gameConfig.Rougelike.PlayerData.ownedPotions.Count < Common.gameConfig.Rougelike.PlayerData.maxPotionSlotCount;
        public static bool HasPreviousSession
        {
            get
            {
                Logger.ConditionalInfo("Has previous session", $"{Common.gameConfig?.Rougelike?.PlayerData != null} | {Common.gameConfig?.Rougelike?.CurrentMap != null}");
                return Common.gameConfig?.Rougelike?.PlayerData != null && Common.gameConfig?.Rougelike?.CurrentMap != null;
            }
        }

        private static bool _isProcessing = false;

        public static bool IsProcessing
        {
            get
            {
                Logger.ConditionalInfo("[ROGUELIKE] Is processing?", isTrue: _isProcessing);
                return _isProcessing;
            }
            set
            {
                Logger.ConditionalInfo("[ROGUELIKE] Setting isProcessing ->", isTrue: value);
                _isProcessing = value;
            }
        }
        public static bool HasEnoughUnitSelected => Common.gameConfig.Rougelike.PlayerData?.unitSpecs?.Count ==
                                                    GameConfig.Roguelike.MAX_UNIT_SELECTION;

        public static WorldMapData WorldMapData => Common.gameConfig.Rougelike._worldMap;
        
        public event Action OnMapProgressChanged;
        public event Action OnPotionChanged;
        public event Action OnResourceChanged;
        public event Action OnRuneChanged;
        public event Action OnRunEnded;
        public event Action OnItemConfirm;

        /// <summary>
        /// [TESTING] Get full rougelike map (minimap, minimap cell map,...) from local json file
        /// </summary>
        /// <returns></returns>
        public MapData GetDemoMiniMapCellData()
        {
            return Common.LoadAdvJson<MapData>($"Jsons/DemoRougelikeMapData", false, true);
        }

        /// <summary>
        ///  [TESTING] Get demo minimap cell map from local json file
        /// </summary>
        /// <returns></returns>
        public WorldMapData GetDemoMap()
        {
            return Common.LoadAdvJson<WorldMapData>($"Jsons/DemoRougelikeMapData2", false, true);
        }

        public async Task<int> GetPotionSlotCount()
        {
            var maxSlot = GameConfig.Roguelike.MAX_POTION;
            maxSlot += (await Common.gameConfig.Rougelike.ProcessRelic(RougelikeRelics.PotionBelt, UsageType.OnTrigger)).data?.ToInt() ?? 0;
            return maxSlot;
        }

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

        public MapPos GetMapFirstEnteredCellPos()
        {
            return CurrentMap.cells.First(cellData =>
            {
                return cellData.Value.isEntered == true;
            }).Key;
        }

        public string GetCellId(MapPos pos)
        {
            // Logger.Info(pos.ToString());
            // Logger.Info(PlayerData.currentMiniMapPos.ToString());
            return $"{PlayerData.currentMapPos.ToString()}_{pos}";
        }

        public bool IsEnlightened(MapPos pos)
        {
            var lightingLevel = CurrentMap.lighting.GetValueOrDefault(pos);
            return lightingLevel != MapCellLightingLevel.None;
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
        /// Calculate map modifier based on current level
        /// </summary>
        /// <returns></returns>
        private float GetMapModifier()
        {
            return (CurrentMap.level * 0.2f) + 1;
        }

        /// <summary>
        /// Validate/Toggle flag if boss appears in any map
        /// </summary>
        public void ValidateMapBosses()
        {
            foreach (var (pos, data) in _worldMap.maps)
            {
                if (data.cells.Any(c =>
                        c.Value.type == MapCellType.EngageNode && c.Value.engageData?.boss != null))
                {
                    data.hasBoss = true;
                }
            }
        }

        public async Task ImportMaps(WorldMapData map, bool shouldGenerate = false)
        {
            _worldMap = map;
            var maps = new Dictionary<MapPos, MapData>();
            
            foreach (var (rawPos, rawMapData) in _worldMap.rawMaps)
            {
                var mapData = await GetMapSanitizedData(rawMapData, shouldGenerate);
                var pos = MapPos.FromString(rawPos);
                maps.Add(pos, mapData);
            }

            _worldMap.maps = maps;
        }

        private async  Task InitMapEntrance()
        {
            var startingNode = CurrentMap.cells.FirstOrDefault(c => c.Value.type == MapCellType.EntranceNode);
            await Enlighten(startingNode.Key, shouldValidate: false);
        }

        public void GetCellObstacleAsset(MapPos pos, MapCellData data, string mapId, MapSize mapSize)
        {
            var mapAssets = Common.RougelikeItemsData.MapAssetsByIds.GetValueOrDefault(mapId);
            if (mapAssets == null) throw new Exception($"No map with id {mapId} found");

            string direction = null;
            if (pos == new MapPos(0, 0)) direction = "tl";
            else if (pos == new MapPos(mapSize.column-1, 0)) direction = "tr";
            else if (pos.y == 0) direction = "t";
            else if (pos == new MapPos(0, mapSize.row-1)) direction = "bl";
            else if (pos == new MapPos(mapSize.column-1, mapSize.row-1)) direction = "br";
            else if (pos.y == mapSize.row-1) direction = "b";
            else if (pos.x == 0) direction = "l";
            else direction = "r";
            
            var mapBlockAssetsByTypes = new Dictionary<MapTerrainCellType, MapBlockAssetData>()
            {
                { MapTerrainCellType.Size1x1 , mapAssets.b1x1},
                { MapTerrainCellType.Size1x2 , mapAssets.b1x2},
                { MapTerrainCellType.Size2x1 , mapAssets.b2x1},
                { MapTerrainCellType.Size2x2 , mapAssets.b2x2},
            };
            switch (data.type)
            {
                case MapCellType.Obstacle:
                {
                    var assetData = mapBlockAssetsByTypes[data.obstacleData.type];
                    if (assetData.customUncommonSpawnRate == 0 || assetData.uncommon?.Count < 1)
                    {
                        data.assetIndex = Common.random.Next(assetData.common.Count);
                    }
                    else if (Common.HasPossibility(assetData.customUncommonSpawnRate*100))
                    {
                        data.assetIndex = Common.random.Next(assetData.uncommon!.Count);
                        data.isUncommonAsset = true;
                    }
                    
                    break;
                }
                case MapCellType.Wall:
                {
                    var assetData = mapAssets.wall;
                    if (assetData.custom?.ContainsKey(direction) ?? false)
                    {
                        data.customAssetType = direction;
                        data.assetIndex = Common.random.Next(assetData.custom[direction].Count);
                        break;
                    }
                    if (assetData.customUncommonSpawnRate == 0 || assetData.uncommon?.Count < 1)
                    {
                        data.assetIndex = Common.random.Next(assetData.common.Count);
                    }
                    else if (Common.HasPossibility(assetData.customUncommonSpawnRate*100))
                    {
                        data.assetIndex = Common.random.Next(assetData.uncommon!.Count);
                        data.isUncommonAsset = true;
                    }

                    break;
                }
                case MapCellType.Path:
                {
                    var assetData = mapAssets.plate;
                    // Plate
                    if (assetData.customUncommonSpawnRate == 0 || assetData.uncommon?.Count < 1)
                    {
                        data.plateAssetIndex = Common.random.Next(assetData.common.Count);
                    }
                    else if (Common.HasPossibility(assetData.customUncommonSpawnRate*100))
                    {
                        data.plateAssetIndex = Common.random.Next(assetData.uncommon!.Count);
                        data.isUncommonPlateAsset = true;
                    }
                    
                    // Particles
                    assetData = mapAssets.particle;
                    if (assetData == null) break;
                    if (assetData.customUncommonSpawnRate == 0 || assetData.uncommon?.Count < 1)
                    {
                        data.assetIndex = Common.random.Next(assetData.common.Count);
                    }
                    else if (Common.HasPossibility(assetData.customUncommonSpawnRate*100))
                    {
                        data.assetIndex = Common.random.Next(assetData.uncommon!.Count);
                        data.isUncommonAsset = true;
                    }

                    break;
                }
            }

            Logger.Info(mapId, JsonConvert.SerializeObject(data));

        }

        public async Task<MapData> GetMapSanitizedData(MapData map, bool shouldGenerate = false)
        {
            var themeId = GameConfig.Roguelike.MapIds[map.themeIndex];
            // var themeId = GameConfig.Roguelike.DEFAULT_MAP_ID;
            map.themeIndex = GameConfig.Roguelike.MapIds.IndexOf(themeId);
            
            var cells = new Dictionary<MapPos, MapCellData>();
            var lighting = new Dictionary<MapPos, MapCellLightingLevel>();
            
            foreach (var (rawPos, cellData) in map.rawCells)
            {
                var pos = MapPos.FromString(rawPos);
                if (pos == null) continue;
                cells.ForceAdd(pos, cellData);

                // Deserialize pos
                if (cellData?.engageData?.rawGateDestinationCellPos != null)
                {
                    cellData.engageData.gateDestinationCellPos =
                        MapPos.FromString(cellData.engageData.rawGateDestinationCellPos);
                    cellData.engageData.rawGateDestinationCellPos = null;
                }
                if (cellData?.engageData?.rawGateDestinationMapPos != null)
                {
                    cellData.engageData.gateDestinationMapPos =
                        MapPos.FromString(cellData.engageData.rawGateDestinationMapPos);
                    cellData.engageData.rawGateDestinationMapPos = null;
                }

                // Get generated data
                if (shouldGenerate)
                {
                    if (new List<MapEngageCellType>() { MapEngageCellType.Boss, MapEngageCellType.Enemy }
                            .Contains(cellData.engageData?.type ?? MapEngageCellType.Loot) 
                        && cellData.engageData.generatedUnits == null) {
                        await GetBattleEnemies(cellData: cellData, shouldSave: false, level: map.level);
                        cellData.engageData.standingUnitId =
                            cellData.engageData.boss?.id ?? cellData.engageData.generatedUnits.First().id;
                    }
                    else
                    {
                        GetCellObstacleAsset(pos, cellData, themeId, map.size);
                        Logger.Info(cellData.assetIndex.ToString());
                    }
                }
            }
            foreach (var (rawPos, lightingLevel) in map.rawLighting)
            {
                var posInArr = rawPos.Split(",");
                if (!int.TryParse(posInArr[0].Trim(), out var parsedX) ||
                    !int.TryParse(posInArr[1].Trim(), out var parsedY)) continue;
                
                var cellPos = new MapPos() { x = parsedX, y = parsedY};
                lighting.ForceAdd(cellPos, lightingLevel);
                if (lightingLevel == MapCellLightingLevel.Full)
                {
                    cells[cellPos].isEntered = true;
                }
            }
            
            map.rawCells = null;
            map.rawLighting = null;
            map.lighting = lighting;
            map.cells = cells;
            
            // Enlighten entrance
            // if (startingCellPos != null)
            // {
            //     await Enlight(startingCellPos, shouldValidate: false);
            // }
            return map;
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

        public string GetCurrentNodeId()
        {
            if (_interactingCellPos == null) return string.Empty;
            var cellData = CurrentMap?.cells?.GetValueOrDefault(_interactingCellPos);
            if (!string.IsNullOrEmpty(cellData?.engageData?.nodeId)) return cellData.engageData.nodeId;
            if (!string.IsNullOrEmpty(cellData?.eventData?.nodeId)) return cellData.eventData.nodeId;
            return $"{PlayerData?.currentMapPos}_{_interactingCellPos}";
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
        
        public override async Task<bool> GetPlayerData()
        {
            
            try
            {
                // var storageData = await GQLController.Instance.LoadStorage(storageCollection, storageKey, Common.gameConfig.Owner.id);
                // Logger.Info("GetPlayerData", JsonConvert.SerializeObject(storageData));
                // if (storageData != null && storageData.data.ToString() != emptyData)
                // {
                //     PlayerData = JsonConvert.DeserializeObject<PlayerData>(storageData.data.ToString());
                //     return true;
                // }

                // var data1 = await ServerController.Instance?.Rpc.GetRoguelikeMap(Common.gameConfig.Session, "");
                // JsonConvert.DeserializeObject<PlayerData>(data1.MetaData);
            
                
                await InitPlayerWorldMap();
                if (PlayerData != null)
                {
                    PlayerData.lightFuel = GameStorage.GetResourceQuantity(Resources.LightFuel);
                }

                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
            PlayerData = null;
            return false;
        }
        
        public async Task<bool> SavePlayerData(bool shouldSaveNull = false)
        {
            if (_isTesting) return true;
            const string emptyData = "{}";

            if (PlayerData == null) return true;
            
            // Guard against null currentMapPos before PlayerData.Serialize accesses currentMapPos.ToString().
            if (!shouldSaveNull && _worldMap is not null)
            {
                if (PlayerData.currentMapPos == null)
                {
                    var startKey = _worldMap.maps?.FirstOrDefault(m => m.Value.type == MapType.Start).Key;
                    PlayerData.currentMapPos = startKey ?? MapPos.Empty;
                }
                PlayerData.Serialize(_worldMap);
            }
            if (_dataId == null || ServerController.Instance?.Rpc == null) return false;
            
            try
            {
                PlayerData.version = PLAYER_DATA_VERSION;
                await ServerController.Instance.Rpc.UpdateRoguelikeMap(Common.gameConfig.Session, _dataId, 
                    !shouldSaveNull
                        ? JsonConvert.SerializeObject(PlayerData)
                        : emptyData);
                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }
        
        public async Task<bool> Init(bool isTesting = false)
        {
            ControllerName = "RougelikeController";
            storageCollection = "rougelike";
            LeaderboardName = Leaderboards.RougelikeMode;
            storageKey = "data";

            await GetPlayerData();
            
            // [TESTING]
            if (isTesting && PlayerData == null)
            {
                PlayerData = new PlayerData()
                {
                    unitSpecs = GameStorage.GetPublicStorage2(new List<string>() {"U-06", "U-67", "U-69", "U-03", "U-12"}).unitLiveStats,
                    lightFuel = 999,
                    unitHps = new Dictionary<string, float>()
                    {
                        {"U-06", 1},
                        {"U-67", 0},
                        {"U-69", 0},
                        {"U-03", 1},
                        {"U-12", 1},
                    }
                };
            }

            return true;
        }

        
        /// <summary>
        /// Get adjacent cells pos based current pos
        /// </summary>
        /// <param name="pos"></param>
        /// <returns></returns>
        private List<MapPos> GetMapAdjacentCells(MapPos pos)
        {
            return new List<MapPos>()
            {
                new() {x = pos.x - 1, y = pos.y},
                new() {x = pos.x + 1, y = pos.y},
                new() {x = pos.x, y = pos.y - 1},
                new() {x = pos.x, y = pos.y + 1},
            };
        }

        private bool CanBeEnlighten(MapPos pos, bool shouldValidateAdjacentCells = true)
        {
            var cellData = CurrentMap.cells.GetValueOrDefault(pos);
            var cellLightingLevel = CurrentMap.lighting.GetValueOrDefault(pos);
            if (IsNonInteractable(cellData)) return true;
            
            var rs = false;
            if (!shouldValidateAdjacentCells) return rs;

            // Validate adjacent cells
            foreach (var adjacentCellPos in GetMapAdjacentCells(pos))
            {
                var adjacentCellData =  CurrentMap.cells.GetValueOrDefault(adjacentCellPos);
                var adjacentCellLightingLevel = CurrentMap.lighting.GetValueOrDefault(adjacentCellPos);
                if (adjacentCellLightingLevel != MapCellLightingLevel.Full) continue;
                if (adjacentCellData is not null && !adjacentCellData.isEntered) continue;
                if (IsNonInteractable(adjacentCellData)) continue;

                rs = true;
                break;
            }

            return rs;
        }

        private bool IsNonInteractable(MapCellData cellData)
        {
            if (cellData == null) return true;
            return new List<MapCellType>()
            {
                MapCellType.Wall,
                MapCellType.Obstacle
            }.Contains(cellData.type);
        }

        public bool CanInteract(MapCellData cellData, bool hideTrap = true)
        {
            if (cellData == null) return false;
            switch (cellData.type)
            {
                case MapCellType.EngageNode when cellData?.engageData?.type == MapEngageCellType.Loot: return true;
                case MapCellType.EngageNode when cellData?.engageData?.type != MapEngageCellType.Trap: return true;
                case MapCellType.EngageNode when cellData?.engageData?.type == MapEngageCellType.Trap: return !hideTrap;
                case MapCellType.EventNode: return true;
            }

            return false;
        }

        public static async Task InitDebugMode()
        {
            IsInDebugMode = await GameStorage.IsInDebugMode();
        }
        
        public async Task<bool> Enlighten(MapPos pos, 
            bool shouldTriggerEvent =true,
            bool shouldValidate = true,
            bool shouldSave = true,
            bool shouldEnlightenAdjacentCells = true,
            bool shouldUseTorch = false)
        {
            if (shouldUseTorch && !HasTorch) return false;
            try
            {
                // Validate cell (if needed)
                if (!CanBeEnlighten(pos) && shouldValidate) return false;

                // Enter/Enlighten current cell
                CurrentMap.lighting.ForceAdd(pos, MapCellLightingLevel.Full, true);
                Enter(pos, force: shouldTriggerEvent, shouldEnterSpecialNode: false);

                if (!shouldEnlightenAdjacentCells) return true;
                foreach (var adjacentCellPos in GetMapAdjacentCells(pos)) 
                {
                    var lightingLevel = CurrentMap.lighting?.GetValueOrDefault(adjacentCellPos);
                    var cellData = CurrentMap.cells?.GetValueOrDefault(adjacentCellPos);
                    
                    if (lightingLevel == MapCellLightingLevel.Full) continue;
                    
                    // Enter/Full-Enlightening any adjacent interactive nodes (engage, event nodes)
                    if (CanInteract(cellData))
                    {
                        await Enlighten(adjacentCellPos, false, false, false, false);
                        continue;
                    }
                    
                    // Half-Enlightening the others
                    CurrentMap.lighting.ForceAdd(adjacentCellPos, cellData is { type: MapCellType.Path or MapCellType.EngageNode } ? MapCellLightingLevel.Half : MapCellLightingLevel.Full, true);
                };
                if (shouldUseTorch)
                {
                    // var rs = _isTesting || IsInDebugMode;
                    var rs = false;
                    if (!rs)
                    {
                        try
                        {
                            rs = ServerController.Instance?.Rpc != null &&
                                 await ServerController.Instance.Rpc.UseLightFuel(Common.gameConfig.Session);
                        }
                        catch (Exception e)
                        {
                            Logger.Exception(e);
                            rs = false;
                        }
                    }
                    if (rs) await AdjustTorchByAmount(-1, false);
                }
                if (shouldSave) await SavePlayerData();
                if (shouldTriggerEvent)
                {
                    UnityThread.executeInUpdate(() =>
                    {
                        OnMapProgressChanged?.Invoke();
                    });
                }

                return true;

            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }
        
        public async Task EnterNode(MapPos pos)
        {
            _interactingCellPos = pos;

            if (!CurrentMap.cells.ContainsKey(_interactingCellPos)) return;

            if (!CanInteract(CurrentMap.cells[_interactingCellPos], false)) return;
            if (CurrentMap.cells[_interactingCellPos].isEnteredBefore) return;
            CurrentMap.cells[_interactingCellPos].isEnteredBefore = true;
            await ProcessRelic(RougelikeRelics.JeweledGrail, UsageType.OnTrigger);
            await SavePlayerData();
        }

        public async Task<bool> LeaveNode(bool shouldSave = true)
        {
            if (_interactingCellPos == null) return false;
            Logger.Info("LeaveNode", _interactingCellPos.ToString());
            Enter(_interactingCellPos, null, true, true);
            _interactingCellPos = null;

            if (shouldSave) await SavePlayerData();
            UnityThread.executeInUpdate(() =>
            {
                OnMapProgressChanged?.Invoke();
            });
            return true;
        }

        public bool CanReEnter(MapPos pos, MapCellData cellData = null)
        {
            cellData ??= CurrentMap.cells.GetValueOrDefault(pos);
            if (cellData == null) return false;
            
            switch (cellData.type)
            {
                // case MapCellType.EventNode:
                // {
                //     return cellData?.eventData?.type != null && new List<MapEventCellType>()
                //     {
                //         MapEventCellType.Story
                //     }.Contains(cellData.eventData.type);
                // }
                case MapCellType.EngageNode:
                {
                    return cellData?.engageData?.type != null && new List<MapEngageCellType>()
                    {
                        MapEngageCellType.Boss, 
                        MapEngageCellType.Gate
                    }.Contains(
                        cellData.engageData.type);
                }
            }

            return false;
        }

        public void Enter(MapPos pos, MapCellData cellData = null, bool force = false, bool shouldEnterSpecialNode = false)
        {

            Logger.Info("Entering" + pos);
            try
            {
                cellData ??= CurrentMap.cells.GetValueOrDefault(pos);
                if (cellData == null) return;
                if (CanInteract(cellData, false) && !force) return;
                Logger.Info("Entering non-interactive cell");
                if (cellData.type == MapCellType.Obstacle && !force) return;
                Logger.Info("Entering non-obstacle cell");
                
                cellData.isEntered = true;
                // prevent re-enter once locked
                if (cellData.canReEnter)
                {
                    cellData.canReEnter = CanReEnter(pos, cellData);
                    Logger.ConditionalInfo("Can re-enter?", isTrue: cellData.canReEnter);
                }

                if (!shouldEnterSpecialNode) return;
                Logger.Info("Enter special node");
                switch (cellData.type)
                {   
                    case MapCellType.EngageNode:
                    {
                        if (!PlayerData.passedNodeIds.Contains(cellData.engageData.nodeId))
                        {
                            PlayerData.passedNodeIds.Add(cellData.engageData.nodeId);
                        }
                        break;
                    }
                    case MapCellType.EventNode:
                    {
                        if (!PlayerData.passedNodeIds.Contains(cellData.eventData.nodeId))
                        {
                            PlayerData.passedNodeIds.Add(cellData.eventData.nodeId);
                        }
                        break;
                    }
                }
                Logger.Info("Passed special node ids", JsonConvert.SerializeObject(PlayerData.passedNodeIds));

            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
        }

        public bool IsEntered(MapPos pos, bool shouldValidateSpecialNode = false, MapCellData cellData = null)
        {
            cellData ??= CurrentMap.cells.GetValueOrDefault(pos);
            if (cellData == null) return false;
            
            var passed = !shouldValidateSpecialNode;
            if (shouldValidateSpecialNode)
            {
                switch (cellData?.type)
                {
                    case MapCellType.EngageNode:
                    {
                        passed = PlayerData.passedNodeIds.Contains(cellData.engageData.nodeId);
                        break;
                    }
                    case MapCellType.EventNode:
                    {
                        passed = PlayerData.passedNodeIds.Contains(cellData.eventData.nodeId);
                        break;
                    }
                    default:
                    {
                        passed = true;
                        break;
                    }
                }
            }

            var rs = passed && cellData.isEntered;
            return rs;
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
        
        public async Task<bool> InitRun(List<UnitConfig> units)
        {
            RunEnded = false;
            _interactingCellPos = null;
            _storyOption = null;
            _storyActionIndex = -1;
            QueuePotionReward?.Clear();
            RunRewardedResources?.Clear();

            var unitHps = new Dictionary<string, float>();
            var safeUnits = units ?? new List<UnitConfig>();
            var unitIds = new List<string>();
            var cardIds = new List<string>();
            foreach (var u in safeUnits)
            {
                if (u?.unitInfo == null || string.IsNullOrEmpty(u.unitInfo.id)) continue;
                unitIds.Add(u.unitInfo.id);
                unitHps[u.unitInfo.id] = 1f;
                if (u.cards != null)
                {
                    cardIds.AddRange(u.cards.Where(c => c?.cardInfo != null).Select(c => c.cardInfo.id));
                }
            }

            await InitPlayer(
                unitHps, 
                GameStorage.GetPublicStorage2(unitIds)?.unitLiveStats ?? new List<UnitLiveStat>(),
                cardIds);
            await InitPlayerWorldMap(false);
            await MoveToMap(false, shouldLog: false);
            
            return await SavePlayerData();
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

        public async Task CleanUp(bool shouldCleanUpEvents = true)
        {
            IsProcessing = true;
            if (shouldCleanUpEvents)
            {
                OnRunEnded = null;
                OnMapProgressChanged = null;
                OnPotionChanged = null;
                OnRuneChanged = null;
                OnResourceChanged = null;
            }

            await ProceedStoryAction(shouldSave: false);
            await SavePlayerData();

            PlayerData = null;
            _interactingCellPos = null;
            _worldMap = null;
            RunEnded = false;
            
            Logger.Info("A4");


            IsProcessing = false;
            base.CleanUp();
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

        public async Task<bool> ForceEnd()
        {
            return await TryEndRun(true, true);
        }

        private void GetPlayerScore()
        {
            
        }

        private async Task<bool> SubmitToLeaderboard()
        {
            if (PlayerData?.leaderboardData == null || ServerController.Instance?.Client == null) return false;
            GetPlayerScore();
            PlayerData.leaderboardData.unitIds.Clear();
            if (PlayerData.unitSpecs != null)
            {
                PlayerData.leaderboardData.unitIds.AddRange(PlayerData.unitSpecs.Select(u => u.id).ToList());
            }
            return await base.SubmitToLeaderboard(
                PlayerData.leaderboardData.score, 
                0, 
                JsonConvert.SerializeObject(PlayerData.leaderboardData));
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

        private string GetDifficulty(int level = -1)
        {
            if (level == -1) level = CurrentMap?.level ?? 1;
            if (level == 1) return "easy";
            if (level == 2) return "normal";
            return "hard";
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

        public bool HasEnoughObol(int amount = 0)
        {
            Logger.ConditionalInfo($"Obol validation", $"Player ({PlayerData.obol}) | Required ({amount})", PlayerData.obol >= amount);
            return PlayerData.obol >= amount;   
        }
        
        /// <summary>
        /// Increase/Decrease obol amount
        /// </summary>
        /// <param name="amount">Increasing/decreasing amount</param>
        /// <returns>Success/Failed</returns>
        public async Task<bool> AdjustObolByAmount(int amount, bool shouldSave = true, bool shouldLog =true)
        {
            Logger.NotificationInfo($"Transacting {amount}");
            // Prevent purchase without having enough resource
            // -1 to prevent checking on claiming resource
            if (!HasEnoughObol(-1 * amount)) return false;

            var prev = PlayerData.obol;
            PlayerData.obol += amount;
            PlayerData.obol = Math.Max(PlayerData.obol, 0);

            if (shouldLog)
            {
                if (amount > 0)
                {
                    PlayerData.leaderboardData.totalObolEarned += amount;
                }
                else
                {
                    PlayerData.leaderboardData.totalObolSpent += Math.Abs(amount);
                }
            }

            if (shouldSave) await SavePlayerData();
            
            UnityThread.executeInUpdate(() =>
            {
                OnResourceChanged?.Invoke();
            });
            Logger.ValidInfo("Transaction complete");
            return true;
        }

        public async Task<bool> AdjustTorchByAmount(int amount, bool shouldSave = true, bool forceSet = false)
        {
            if (!forceSet)
            {
                // Prevent purchase without having enough resource
                // -1 to prevent checking on claiming resource
                if (PlayerData.lightFuel + amount < 0) return false;
                PlayerData.lightFuel += amount;

                if (amount < 0)
                {
                    PlayerData.leaderboardData.totalPathEnlightened += Math.Abs(amount);
                }
            }
            else PlayerData.lightFuel = amount;

            if (shouldSave) await SavePlayerData();
            
            UnityThread.executeInUpdate(() =>
            {
                OnResourceChanged?.Invoke();
            });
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

        public List<string> GetDeadUnitIds()
        {
            return PlayerData.unitHps.Keys.Where(id => PlayerData.unitHps[id] <= 0).ToList();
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

        public Dictionary<string, int> GetAutoIncreasableStacks()
        {
            var rs = new Dictionary<string, int>();
            foreach (var (id, data) in PlayerData.stackCounters)
            {
                if (!data.autoIncreasable) continue;
                rs.Add(id, data.count);
            }

            return rs;
        }

        public int GetGatekeeperBribablePrice()
        {
            return 200 * CurrentMap.level;
        }

        public async Task<bool> ProcessPassingGate(string questId)
        {
            var quest = Common.RougelikeItemsData?.GateQuests?.FirstOrDefault(q => q.id == questId);
            if (quest == null || !CanPassGate(quest)) return false;

            switch (quest.type)
            {
                case GateQuestType.HasPotion:
                {
                    // Mất Potion này sau khi cống nạp.
                    await RemovePotion(quest.var.id, false);
                    break;
                }
            }
            await LeaveNode();
            return true;
        }

        /// <summary>
        /// Get gate quest progressed value
        /// </summary>
        /// <param name="quest"></param>
        /// <returns>a list with 2 element corresponding to the required amount and the progressed amount</returns>
        public List<int> GetGateProgressValue(GateQuestData quest)
        {
            switch (quest.type)
            {
                case GateQuestType.HasEnlightened:
                {
                    	
                    // Khai phá [(var)* MapLevel] ô Đường trong run hiện tại.
                    return new List<int>()
                    {
                        Common.round(quest.var.quantity * CurrentMap.level),
                        PlayerData.leaderboardData.totalPathEnlightened
                    };
                }
                case GateQuestType.HasRelic:
                    // Sở hữu ít nhất [(var)* MapLevel] Relic trong run hiện tại.
                    return new List<int>() {
                        Common.round(quest.var.quantity * CurrentMap.level),
                        PlayerData.leaderboardData.totalRelicOwned
                    };
                case GateQuestType.HasRune:
                    // Sở hữu ít nhất [(var)* MapLevel] Rune trong run hiện tại.
                    return new List<int>()
                    {
                        Common.round(quest.var.quantity * CurrentMap.level),
                        PlayerData.leaderboardData.totalRuneOwned
                    };
                case GateQuestType.HasObolSpent:
                    // Chi ra ít nhất [(var)* MapLevel] @Obol tại Shop Node trong run hiện tại.
                    return new List<int>()
                    {
                        Common.round(quest.var.quantity * CurrentMap.level),
                        PlayerData.leaderboardData.totalObolSpent
                    };
                case GateQuestType.KillEnemies:
                    // Tiêu diệt ít nhất [(var)* MapLevel] Enemy trong run hiện tại.
                    return new List<int>()
                    {
                        Common.round(quest.var.quantity * CurrentMap.level),
                        PlayerData.leaderboardData.totalEnemiesDefeated
                    };
                case GateQuestType.KillMapBoss:
                    return new List<int>()
                    {
                        1, 
                        CurrentMap.cells.Count(c =>c.Value.engageData?.boss != null && c.Value.isEntered)
                    };
                case GateQuestType.HasPotion:
                {
                    return new List<int>()
                    {
                        1, 
                        PlayerData.ownedPotions.Count(id => id == quest.var.id)
                    };
                }
                default:
                    return new List<int>()
                    {
                        0, -1
                    };
            }
        }

        public bool CanPassGate(GateQuestData quest)
        {
            return CanPassGate(GetGateProgressValue(quest));
        }

        public bool CanPassGate(List<int> values)
        {
            if (values.Count != 2) return false;
            return values[0] <= values[1];
        }

        public async Task<bool> MoveToMap(MapPos pos, MapPos entrancePos = null, bool shouldSave = true, bool shouldLog = true)
        {
            Logger.NotificationInfo($"Moving from map at {PlayerData?.currentMapPos?.ToString()} -> map at {pos?.ToString()}");
            Logger.Info($"map entrance pos = {entrancePos?.ToString()}");

            if (pos == null) return false;
            PlayerData.currentMapPos = pos;
            if (!CurrentMap.isEntered)
            {
                CurrentMap.isEntered = true;
                if (shouldLog)
                {
                    PlayerData.leaderboardData.totalFloorPassed += 1;
                    PlayerData.leaderboardData.totalFloorReached += 1;
                }
            }
            
            if (entrancePos != null)
            {
                await Enlighten(
                    entrancePos, 
                    shouldTriggerEvent: true,
                    shouldValidate: false, 
                    shouldSave: false);
                Enter(entrancePos, null, true, true);
            }
            if (shouldSave) await SavePlayerData();
            return true;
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

        public async Task<bool> MoveToMap(bool shouldSave = true, bool shouldLog = true)
        {
            // Init player current mini map pos if not existed
            var entranceMapPos = _worldMap.maps.First(cellMap => cellMap.Value.type == MapType.Start).Key;
            if (PlayerData?.currentMapPos == null)
            {
                await MoveToMap(entranceMapPos, shouldSave: shouldSave, shouldLog: shouldLog);
                await InitMapEntrance();
            }

            return true;
        }

        private async Task InitPlayer(
            Dictionary<string,float> unitHps,  
            List<UnitLiveStat> unitSpecs,
            List<string> runeIds)
        {
            await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
            {
                ResourceCategories.Resource
            });
            
            // var unitsInitData = new List<UnitInitData>();
            // foreach (var unitId in unitIds)
            // {
            //     unitsInitData.Add(new UnitInitData()
            //     {
            //         id = unitId, 
            //     });
            // }
            PlayerData = new PlayerData()
            {
                unitHps = unitHps,
                unitSpecs = unitSpecs,
                // unitsInitData = unitsInitData,
                initRuneIds = runeIds,
                runes = runeIds.Select(id => new RuneData()
                {
                    id=  id
                }).ToList(),
                lightFuel = GameStorage.GetResourceQuantity(Resources.LightFuel)
            };
            PlayerData.leaderboardData.totalRuneOwned += runeIds.Count;
            Logger.Info("Init Player", JsonConvert.SerializeObject(PlayerData));
        }

        /// <summary>
        /// Get player saved data
        /// </summary>
        /// <param name="shouldGetRecent">Get recent saved data. If false, re-generate the map</param>
        /// <returns></returns>
        private async Task<bool> InitPlayerWorldMap(bool shouldGetRecent = true)
        {
            const string EMPTY_METADATA = "{}";
            const string NEW_INPUT_ID = "";
            const string LATEST_INPUT_ID = "-1";
            if (ServerController.Instance?.Rpc == null) return false;
            var data = await ServerController.Instance.Rpc.GetRoguelikeMap(
                Common.gameConfig.Session, 
                shouldGetRecent ? LATEST_INPUT_ID : NEW_INPUT_ID);
            if (shouldGetRecent && string.IsNullOrEmpty(data?.MetaData))
            {
                // Get a new one if player's latest map not found
                data = await ServerController.Instance.Rpc.GetRoguelikeMap(Common.gameConfig.Session, NEW_INPUT_ID);
            }
            if (data == null || string.IsNullOrEmpty(data.MapData)) return false;
                
            _dataId = data.Id;
            var parsedWorldMap = JsonConvert.DeserializeObject<WorldMapData>(data.MapData);
            if (parsedWorldMap?.rawMaps == null) return false;
            await ImportMaps(parsedWorldMap, !shouldGetRecent);
            ValidateMapBosses();
            if (!string.IsNullOrEmpty(data.MetaData) && data.MetaData != EMPTY_METADATA)
            {
                try
                {
                    PlayerData = JsonConvert.DeserializeObject<PlayerData>(data.MetaData);
                    if (PlayerData != null && PlayerData.version == PLAYER_DATA_VERSION)
                    {
                        if (!string.IsNullOrEmpty(PlayerData.hashedMapData))
                        {
                            PlayerData.Deserialize();
                        }
                    }
                    else
                    {
                        PlayerData = null;
                    }
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                    PlayerData = null;
                }
            }

            // Force re-run on ended session
            if (PlayerData?.endedAt != null) PlayerData = null;

            Logger.ConditionalInfo("InitPLayerMap", "Has PlayerData", PlayerData != null);
            if (PlayerData == null) return false;
            if (PlayerData.currentMapPos == null)
            {
                await MoveToMap(true, shouldLog: false);
            }
            if (PlayerData.savedMapData != null)
            {
                _worldMap.Import(PlayerData.savedMapData);
            }
            return true;
        }

        #region Actions

        public async Task<bool> AddStack(string itemId, int amount = 1, bool shouldSave = true, bool shouldAutoIncrease = false)
        {
            if (!PlayerData.stackCounters.ContainsKey(itemId))
            {
                PlayerData.stackCounters.Add(itemId, new StackingData()
                {
                    autoIncreasable = shouldAutoIncrease
                });
            }

            Logger.Info($"Adding stack to {itemId} | {PlayerData.stackCounters[itemId].count} -> {PlayerData.stackCounters[itemId].count + amount}");
            PlayerData.stackCounters[itemId].count += amount;
            return !shouldSave || await SavePlayerData();

        }

        public async Task<bool> SetStack(Dictionary<string, int> gameStackCounter)
        {
            foreach (var (itemId, value) in gameStackCounter)
            {
                if (!PlayerData.stackCounters.ContainsKey(itemId)) continue;

                Logger.Info($"Setting stack of {itemId} | {PlayerData.stackCounters[itemId].count} -> {value}");
                PlayerData.stackCounters[itemId].count = value;
            }

            return true;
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

        #endregion
        
        
    }
}