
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

                // var data1 = await ServerController.Instance?.RpcClient.GetRoguelikeMap(Common.gameConfig.Session, "");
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
            if (_dataId == null || ServerController.Instance?.RpcClient == null) return false;
            
            try
            {
                PlayerData.version = PLAYER_DATA_VERSION;
                await ServerController.Instance.RpcClient.UpdateRoguelikeMap(Common.gameConfig.Session, _dataId,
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
            if (ServerController.Instance?.RpcClient == null) return false;
            var data = await ServerController.Instance.RpcClient.GetRoguelikeMap(
                Common.gameConfig.Session, 
                shouldGetRecent ? LATEST_INPUT_ID : NEW_INPUT_ID);
            if (shouldGetRecent && string.IsNullOrEmpty(data?.MetaData))
            {
                // Get a new one if player's latest map not found
                data = await ServerController.Instance.RpcClient.GetRoguelikeMap(Common.gameConfig.Session, NEW_INPUT_ID);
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
    }
}
