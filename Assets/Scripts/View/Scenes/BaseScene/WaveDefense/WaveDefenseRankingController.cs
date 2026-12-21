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
            if (Common.gameConfig?.Owner == null) return;
            _myData = new PlayerWaveDefenseData {
                id = Common.gameConfig.Owner.id,
                name = Common.gameConfig.Owner.name
            };
           if (Loader != null) Loader.SetActive(true);
           await GetUserRanks();
           if (_myData != null && myRankInfo != null) {
                myRankInfo.RenderData(_myData,true ,_myRank);
           }
           if (Loader != null) Loader.SetActive(false);
       }
       private async Task GetUserRanks()
        {
            try
            {
                    if (ServerController.Instance?.Client == null || Common.gameConfig?.Session == null) return;
                    var MAX_PLAYER = 100;
                    var result = await ServerController.Instance.Client.ListLeaderboardRecordsAsync(
                        Common.gameConfig.Session, 
                        leaderboardId: Leaderboards.WaveDefenseMode, 
                        expiry: null, 
                        limit: MAX_PLAYER
                    );
                    if (result?.Records == null) return;

                    var dataByUserIDs = new Dictionary<string, PlayerWaveDefenseData>();
                    foreach(var item in result.Records)
                    {
                        if (item == null || string.IsNullOrEmpty(item.OwnerId)) continue;
                        Logger.Info(JsonConvert.SerializeObject(item));
                        var playerData = !string.IsNullOrEmpty(item.Metadata)
                            ? JsonConvert.DeserializeObject<PlayerWaveDefenseData>(item.Metadata)
                            : new PlayerWaveDefenseData();
                        if (playerData == null) playerData = new PlayerWaveDefenseData();
                        int.TryParse(item.Score ?? "0", out var score);
                        
                        if (score < 1) continue;
                        if (dataByUserIDs.ContainsKey(item.OwnerId)) continue;
                        playerData.maxWaveReached = score;
                        playerData.id = item.OwnerId;
                        playerData.name = item.Username;
                        dataByUserIDs.Add(item.OwnerId, playerData);
                    }

                    // Get user data by ids
                    if (dataByUserIDs.Count > 0)
                    {
                        var users = await ServerController.Instance.Client.GetUsersAsync(
                            Common.gameConfig.Session,
                            dataByUserIDs.Keys.ToArray()
                        );

                        // Map current user data
                        if (users?.Users != null)
                        {
                            foreach (var item in users.Users)
                            {
                                var challengerData = Common.GetValueOrDefault(dataByUserIDs, item.Id);
                                if (challengerData == null) continue;
                                challengerData.name = item.Username;
                            }
                        }
                    }

                    foreach(var item in result.Records) {
                        if (item == null || string.IsNullOrEmpty(item.OwnerId)) continue;
                        var playerData = Common.GetValueOrDefault(dataByUserIDs, item.OwnerId);
                        if (playerData == null) continue;

                        int.TryParse(item.Rank, out var rankNo);
                        var isMe = item.OwnerId == Common.gameConfig.Owner.id;
                        if (isMe) {
                            // Render my tile
                            _myData = playerData;
                            _myRank = rankNo; 
                            _hasMyDataInLeaderboard = true;
                        }

                        if (tilePrefab == null || list == null) continue;
                        // Render to list
                        var tileGO = Instantiate(tilePrefab, list.transform);
                        tileGO.SetActive(true);
                        var controller = tileGO.GetComponent<UserRankTileWD>();
                        controller?.RenderData(playerData, isMe, rankNo);
                    }

                    if (_hasMyDataInLeaderboard && result.OwnerRecords != null && result.OwnerRecords.Any()) {
                        var myData = result.OwnerRecords.First();
                        var playerData = !string.IsNullOrEmpty(myData.Metadata)
                            ? JsonConvert.DeserializeObject<PlayerWaveDefenseData>(myData.Metadata)
                            : new PlayerWaveDefenseData();
                        if (playerData != null)
                        {
                            playerData.id = myData.OwnerId;
                            playerData.name = Common.gameConfig.Owner.name;
                            _myData = playerData;
                            int.TryParse(myData.Rank, out _myRank);
                        }
                    }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Logger.Exception(e);
            }
        }
}