using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Game.TowerMode
{
    public class TowerController : GameModeController
    {
        public PlayerTowerModeData PlayerData;

        public async Task<bool> SummarizeMatch(bool isVictory, PlayerTowerModeData opponentData)
        {
            if (!isVictory) return true;
            try
            {
                // return await base.SummarizeMatch(isVictory, isValidMatch, force);
                var hasLowerRank = PlayerData.rank > opponentData.rank;
                if (isVictory && hasLowerRank) {
                    await ServerController.Instance.Rpc.UpdateTowerClimb(
                        Common.gameConfig.Session, 
                        opponentData.id
                    );
                }
                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }
        
        public async Task<List<PlayerTowerModeData>> GetClosestTowerPlayers()
        {
            var rsList = new List<PlayerTowerModeData>();
            try {
                var surroundingUsersData = await ServerController.Instance.Rpc.ListTowerClimbAroundUser(Common.gameConfig.Session);
                if (surroundingUsersData.OwnerData != null) {
                    var myTowerData = PlayerTowerModeData.FromRPCTowerClimb(surroundingUsersData.OwnerData);
                    if (myTowerData != null) PlayerData.rank = myTowerData.rank;
                }
                
                // Get id
                var playerIds = new List<string>();
                var towerDataByPlayerIds = new Dictionary<string, PlayerTowerModeData>();
                foreach(var player in surroundingUsersData.Data)
                {
                    var playerTowerData = PlayerTowerModeData.FromRPCTowerClimb(player);
                    if (playerTowerData == null) continue;
                    towerDataByPlayerIds.Add(playerTowerData.id, playerTowerData);
                    playerIds.Add(playerTowerData.id);
                }

                // Get users by ids
                var rs = await ServerController.Instance.Client.GetUsersAsync(
                    Common.gameConfig.Session, 
                    playerIds);
                

                var players = new List<PlayerTowerModeData>();
                foreach(var player in surroundingUsersData.Data) {
                    if (GameConfig.IsMe(player.UserId)) {
                        players.Add(PlayerData);
                        continue;
                    }

                    var user = rs.Users.FirstOrDefault(item => item.Id == player.UserId);
                    if (user == null) continue;

                    var towerData = Common.GetValueOrDefault(towerDataByPlayerIds, player.UserId);
                    if (towerData == null) continue;

                    var infoData = UserInfoData.FromIApiUser(user);
                    towerData.avatarGame = infoData.avatarGame; 
                    towerData.id = infoData.id;
                    towerData.name = infoData.name;
                    players.Add(towerData);
                }
                
                rsList.AddRange(players);
            }catch(Exception e)
            {
                Logger.Exception(e);
            }

            return rsList;
        }

        public override async Task<bool> GetPlayerData()
        {
            try
            {
                var storageData = await GQLController.Instance.LoadStorage(storageCollection, storageKey, Common.gameConfig.Owner.id);
                if (storageData == null) {
                    GetDefaultData();
                    await SavePlayerData(true);
                }
                else
                {
                    PlayerData = PlayerTowerModeData.FromJson(storageData.data);
                    PlayerData.name = Common.gameConfig.Owner.name;
                    PlayerData.avatarGame = Common.gameConfig.Owner.avatarGame;
                    PlayerData.id = Common.gameConfig.Owner.id;
                }
                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                PlayerData = null;
                return false;
            }
        }
        
        private void GetDefaultData()
        {
            var randomUnits =
                Common.GetSampleFromList(Common.gameConfig.AccountUnits, 3);
            PlayerData = PlayerTowerModeData.FromUserInfoData(Common.gameConfig.Owner);
            SaveUnits(randomUnits);
        }
        
        private int GetUnitPower(UnitConfig config) {
            var stat = config.unitInfo.liveStat2(config);
            var atk = stat["atk"];
            var hp = stat["hp"];
            var spd= stat["spd"];
            var eql= stat["eql"];
            // Unit.CP=(ATK*0.37)+(HP*0.08)+(SPD*0.41)+(EQL*1)
            return Common.round((atk*0.37f)+(hp*0.08f)+(spd*0.41f)+eql);
        }

        public override async Task<bool> Init()
        {
            ControllerName = "TowerController";
            storageCollection = "tower";
            storageKey = "data";
            
            await GetPlayerData();
            return await base.Init();
        }

        public void SaveUnits(List<UnitConfig> units)
        {
            PlayerData.unitIds = units.Select(x=>x.unitInfo.id).ToList();
            PlayerData.unitResourceIds = units.Select(x=>x.resource.Id).ToList();
            var power = 0;
            units.ForEach(config => {
                power += GetUnitPower(config);
            });
            PlayerData.power = power;
        }

        public async Task<bool> SavePlayerData(List<UnitConfig> units)
        {
            try
            {
                SaveUnits(units);
                await SavePlayerData();
                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }
        
        public async Task<bool> SavePlayerData(bool isFirstSave = false)
        {
            try
            {
                if (isFirstSave)
                {
                    await ServerController.Instance.Rpc.RegisterTowerClimb(Common.gameConfig.Session, PlayerData);
                }
                else
                {
                    await ServerController.Instance.Rpc.StoreDataTowerClimb(Common.gameConfig.Session, PlayerData);
                }
                await base.SavePlayerData(JsonConvert.SerializeObject(PlayerData));
                return true;
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                return false;
            }
        }

        public override async Task CleanUp()
        {
            PlayerData = null;
        }
    }
}