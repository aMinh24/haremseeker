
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

        public string GetCurrentNodeId()
        {
            if (_interactingCellPos == null) return string.Empty;
            var cellData = CurrentMap?.cells?.GetValueOrDefault(_interactingCellPos);
            if (!string.IsNullOrEmpty(cellData?.engageData?.nodeId)) return cellData.engageData.nodeId;
            if (!string.IsNullOrEmpty(cellData?.eventData?.nodeId)) return cellData.eventData.nodeId;
            return $"{PlayerData?.currentMapPos}_{_interactingCellPos}";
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
                            rs = ServerController.Instance?.RpcClient != null &&
                                 await ServerController.Instance.RpcClient.UseLightFuel(Common.gameConfig.Session);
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

        private string GetDifficulty(int level = -1)
        {
            if (level == -1) level = CurrentMap?.level ?? 1;
            if (level == 1) return "easy";
            if (level == 2) return "normal";
            return "hard";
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
    }
}
