using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

public class TowerRankingSectionController : MonoBehaviour
{
        public GameObject Loader;
        public GameObject list;
        public GameObject tilePrefab;
        public UserTowerModeRankTile myRankInfo;
        private PlayerTowerModeData _myRankingData;
        private bool _hasMyDataInLeaderboard = false;

       private async void Start()
       {
            _myRankingData= new PlayerTowerModeData {
                id = Common.gameConfig.Owner.id,
                name = Common.gameConfig.Owner.name,
            };
           Loader.SetActive(true);
           await GetUserRanks();

           if (_myRankingData.rank > 0) {
                myRankInfo.RenderData(_myRankingData, true, _myRankingData.rank);
           }
           Loader.SetActive(false);
       }

       private void RenderTile(PlayerTowerModeData playerRankingData, bool isMe) {
            // Render to list
            var tileGO = Instantiate(tilePrefab, list.transform);
            tileGO.SetActive(true);
            var controller = tileGO.GetComponent<UserTowerModeRankTile>();
            controller.RenderData(playerRankingData, isMe, playerRankingData.rank);
       }
       private async Task GetUserRanks()
        {
            //Get first 100 top players
            try
            {
                var result = await ServerController.Instance.Rpc.ListTowerClimb(
                    Common.gameConfig.Session
                );
            
                // Get id
                var playerIds = new List<string>();
                var towerDataByPlayerIds = new Dictionary<string, PlayerTowerModeData>();
                foreach(var player in result.Data) {
                    var playerTowerData = PlayerTowerModeData.FromRPCTowerClimb(player);
                    if (playerTowerData != null)
                    {
                        towerDataByPlayerIds.Add(player.UserId, playerTowerData); 
                        playerIds.Add(player.UserId);    
                    }
                    
                    
                }
            
                // Get users by ids
                var rs = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.Session, playerIds.ToArray());
                
                PlayerTowerModeData me = null;
                if (result.OwnerData != null && !string.IsNullOrEmpty(result.OwnerData.UserId)) {
                    me = PlayerTowerModeData.FromRPCTowerClimb(result.OwnerData);
                    me.avatarGame = Common.gameConfig.Owner.avatarGame;
                    me.name = Common.gameConfig.Owner.name; //show display name
                    _myRankingData = me;
                }
                var players = new List<PlayerTowerModeData>();
                foreach(var player in result.Data) {
                    print(" result.Data  player"+ JsonConvert.SerializeObject( player));

                    if (string.IsNullOrEmpty(player.UserId)) continue;
                    if (player.UserId == Common.gameConfig.Owner.id) {

                        players.Add(me);
                        continue;
                        // continue;
                    }
                    
                    var user = rs.Users.FirstOrDefault(item => item.Id == player.UserId);
                    if (user == null)
                    {
                        players.Add(new PlayerTowerModeData()
                        {
                            id = player.UserId,
                            name = "?",
                        });
                        continue;
                    }
                    
                    Logger.Info(JsonConvert.SerializeObject(user));
            
                    var playerInfoData = UserInfoData.FromIApiUser(user);
                    var playerTowerData = towerDataByPlayerIds[player.UserId];
                    playerTowerData.avatarGame = playerInfoData.avatarGame; 
                    playerTowerData.id = playerInfoData.id;
                    playerTowerData.name = playerInfoData.name;
                    players.Add(playerTowerData);
                }
                
                foreach(var item in players) {
                    var isMe = item.id == Common.gameConfig.Owner.id;
                    RenderTile(item, isMe);
                }
            
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Logger.Exception(e);
            }
            
        }
}