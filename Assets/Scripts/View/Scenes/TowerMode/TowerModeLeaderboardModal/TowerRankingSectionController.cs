using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;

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
                if (ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null) return;
                var result = await ServerController.Instance.RpcClient.ListTowerClimb(
                    Common.gameConfig.Session
                );
                if (result?.Data == null) return;
            
                // Get id
                var playerIds = new List<string>();
                var towerDataByPlayerIds = new Dictionary<string, PlayerTowerModeData>();
                foreach(var player in result.Data) {
                    if (player == null || string.IsNullOrEmpty(player.UserId)) continue;
                    var playerTowerData = PlayerTowerModeData.FromRPCTowerClimb(player);
                    if (playerTowerData != null && !towerDataByPlayerIds.ContainsKey(player.UserId))
                    {
                        towerDataByPlayerIds.Add(player.UserId, playerTowerData); 
                        playerIds.Add(player.UserId);    
                    }
                }
            
                // Get users by ids
                IEnumerable<HaremSeeker.Contracts.IApiUser> resolvedUsers = null;
                if (ServerController.Instance.Client != null && playerIds.Count > 0)
                {
                    var rs = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.Session, playerIds.ToArray());
                    resolvedUsers = rs?.Users;
                }
                
                PlayerTowerModeData me = null;
                if (result.OwnerData != null && !string.IsNullOrEmpty(result.OwnerData.UserId)) {
                    me = PlayerTowerModeData.FromRPCTowerClimb(result.OwnerData);
                    if (me != null)
                    {
                        me.avatarGame = Common.gameConfig.Owner.avatarGame;
                        me.name = Common.gameConfig.Owner.name; //show display name
                        _myRankingData = me;
                    }
                }
                var players = new List<PlayerTowerModeData>();
                foreach(var player in result.Data) {
                    if (player == null || string.IsNullOrEmpty(player.UserId)) continue;
                    if (player.UserId == Common.gameConfig.Owner.id) {
                        if (me != null) players.Add(me);
                        continue;
                    }

                    var playerTowerData = Common.GetValueOrDefault(towerDataByPlayerIds, player.UserId);
                    if (playerTowerData == null) continue;
                    
                    var user = resolvedUsers?.FirstOrDefault(item => item.Id == player.UserId);
                    if (user != null)
                    {
                        var playerInfoData = UserInfoData.FromIApiUser(user);
                        if (playerInfoData != null)
                        {
                            playerTowerData.avatarGame = playerInfoData.avatarGame;
                            playerTowerData.id = playerInfoData.id;
                            playerTowerData.name = playerInfoData.name;
                        }
                    }
                    else if (string.IsNullOrEmpty(playerTowerData.name))
                    {
                        playerTowerData.name = player.UserId;
                    }
                    players.Add(playerTowerData);
                }
                
                foreach(var item in players.OrderBy(p => p.rank)) {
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