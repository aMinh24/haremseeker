using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;

public class CampaignRankingSectionController : MonoBehaviour
{
        public GameObject Loader;
        public GameObject list;
        public GameObject tilePrefab;
        public UserCampaignRankTile myRankInfo;
        private PlayerCampaignModeRankingData _myRankingData;
        private int _myRank = -1;
        private bool _hasMyDataInLeaderboard = false;

       private async void Start()
       {
           try
           {
               _myRankingData = new PlayerCampaignModeRankingData
               {
                   id = Common.gameConfig.Owner.id,
                   name = Common.gameConfig.Owner.name,
                   unitIds = Common.gameConfig.Campaign.PlayerData.unitIds
               };
               Logger.Info("Common.gameConfig.Owner.id", Common.gameConfig.Owner.id.ToString());

               
               Loader.SetActive(true);
               await GetUserRanks();
               if (_myRankingData != null)
               {
                   myRankInfo.RenderData(_myRankingData,Common.gameConfig.Owner.name, true, _myRank);
               }

               Loader.SetActive(false);
           }
           catch (Exception e)
           {
              Debug.LogError(e.Message);
           }
       }
       private async Task GetUserRanks()
        {
            // Get first 50 top players
            try
            {
                    var MAX_PLAYER = 50;
                    var result = await ServerController.Instance.Client.ListLeaderboardRecordsAsync(
                        Common.gameConfig.Session, 
                        leaderboardId: Leaderboards.CampaignMode, 
                        expiry: null, 
                         limit: MAX_PLAYER
                    );
                    
                    Logger.Info("GetUserRanks", result.ToString());

                    var dataByUserIDs = new Dictionary<string, PlayerCampaignModeRankingData>();
                    foreach(var item in result.Records) {
                        var rankingData = JsonConvert.DeserializeObject<PlayerCampaignModeRankingData>(item.Metadata);
                        rankingData.id = item.OwnerId;
                        rankingData.name = item.Username;

                        dataByUserIDs.Add(item.OwnerId, rankingData);
                    }

                    // Get user data by ids
                    var users = await ServerController.Instance.Client.GetUsersAsync(
                        Common.gameConfig.Session,
                        dataByUserIDs.Keys.ToArray()
                    );

                   
                    foreach(var item in result.Records) {
                        var rankingData = Common.GetValueOrDefault(dataByUserIDs, item.OwnerId);
                        if (rankingData == null)return;

                        var isMe = item.OwnerId == Common.gameConfig.Owner.id;
                        if (isMe) {
                            // Render my tile
                            _myRankingData = rankingData;
                            _hasMyDataInLeaderboard = true;
                            _myRank = int.Parse(item.Rank); 
                        }

                        // Render to list
                        var tileGO = Instantiate(tilePrefab, list.transform);
                        tileGO.SetActive(true);
                        var controller = tileGO.GetComponent<UserCampaignRankTile>();
                        string displayName = await ConvertIDtoDisplayName(rankingData.id);
                        controller.RenderData(rankingData,displayName, isMe, int.Parse(item.Rank));
                    }

                    if (!_hasMyDataInLeaderboard && result.OwnerRecords.Any()) {
                        var myData = result.OwnerRecords.First();
                        var playerRankingData = JsonConvert.DeserializeObject<PlayerCampaignModeRankingData>(myData.Metadata);
                        playerRankingData.id = myData.OwnerId;
                        playerRankingData.name = Common.gameConfig.Owner.id;

                        _myRankingData = playerRankingData;
                        _myRank = int.Parse(myData.Rank);
                    }
            }
            catch (Exception e)
            {
                Logger.Error("Error", e.Message);
            }
        }
        private async Task<string> ConvertIDtoDisplayName(string userID)
        {
            var usersRs = await GetPlayerInfo(userID);

            if (usersRs != null)
            {
                var PlayerInfo = usersRs.First();
                return PlayerInfo.DisplayName;
            }
            return "Unknown";
        }
        public async Task<List<RpcUserInfo>> GetPlayerInfo(string userId)
        {
            try
            {
                var rs = await ServerController.Instance.RpcClient.GetUsersInfo(Common.gameConfig.Session, new []{userId}
                );
                return rs?.ToList();
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }

            return null;
        }
}