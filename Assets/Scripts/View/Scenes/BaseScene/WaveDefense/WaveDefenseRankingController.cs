using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Game.WaveDefense;
using Newtonsoft.Json;
using UnityEngine;
using Game.WaveDefense.Entities;

public class WaveDefenseRankingController : MonoBehaviour
{
       public GameObject Loader;
       public GameObject list;
       public GameObject tilePrefab;
       public UserRankTileWD myRankInfo;
       private PlayerWaveDefenseData _myData;
       private int _myRank = -1;
       private bool _hasMyDataInLeaderboard= false;

       private async void Start()
       {
            _myData = new PlayerWaveDefenseData {
                id = Common.gameConfig.Owner.id,
                name = Common.gameConfig.Owner.name
            };
           Loader.SetActive(true);
           await GetUserRanks();
           if (_myData != null) {
                myRankInfo.RenderData(_myData,true ,_myRank);
           }
           Loader.SetActive(false);
       }
       private async Task GetUserRanks()
        {
            try
            {
                    var MAX_PLAYER = 100;
                    var result = await ServerController.Instance.Client.ListLeaderboardRecordsAsync(
                        Common.gameConfig.Session, 
                        leaderboardId: Leaderboards.WaveDefenseMode, 
                        expiry: null, 
                        limit: MAX_PLAYER
                    );

                    var dataByUserIDs = new Dictionary<string, PlayerWaveDefenseData>();
                    foreach(var item in result.Records)
                    {
                        Logger.Info(JsonConvert.SerializeObject(item));
                        var playerData = JsonConvert.DeserializeObject<PlayerWaveDefenseData>(item.Metadata);
                        var score = int.Parse(item.Score ?? "0");
                        
                        if (score < 1) continue;
                        playerData.maxWaveReached = score;
                        playerData.id = item.OwnerId;
                        playerData.name = item.Username;
                        dataByUserIDs.Add(item.OwnerId, playerData);
                    }

                    // Get user data by ids
                    var users = await ServerController.Instance.Client.GetUsersAsync(
                        Common.gameConfig.Session,
                        dataByUserIDs.Keys.ToArray()
                    );

                    // Map current user data
                    foreach(var item in users.Users) {
                        var challengerData = Common.GetValueOrDefault(dataByUserIDs, item.Id);
                        if (challengerData == null) continue;
                        challengerData.name = item.Username;
                    }

                    foreach(var item in result.Records) {
                        var playerData = Common.GetValueOrDefault(dataByUserIDs, item.OwnerId);
                        if (playerData == null)return;

                        var isMe = item.OwnerId == Common.gameConfig.Owner.id;
                        if (isMe) {
                            // Render my tile
                            _myData = playerData;
                            _myRank = int.Parse(item.Rank); 
                            _hasMyDataInLeaderboard = true;
                        }

                        // Render to list
                        var tileGO = Instantiate(tilePrefab, list.transform);
                        tileGO.SetActive(true);
                        var controller = tileGO.GetComponent<UserRankTileWD>();
                        controller.RenderData(playerData, isMe, int.Parse(item.Rank));
                    }

                    if (_hasMyDataInLeaderboard &&  result.OwnerRecords.Any()) {
                        var myData = result.OwnerRecords.First();
                        var playerData = JsonConvert.DeserializeObject<PlayerWaveDefenseData>(myData.Metadata);
                        playerData.id = myData.OwnerId;
                        playerData.name = Common.gameConfig.Owner.name;

                        _myData = playerData;
                        _myRank = int.Parse(myData.Rank);
                    }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Logger.Exception(e);
            }
        }
}