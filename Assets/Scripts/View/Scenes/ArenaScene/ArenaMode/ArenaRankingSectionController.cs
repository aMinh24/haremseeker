using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;

public class ArenaRankingSectionController : MonoBehaviour
{
       public GameObject Loader;
       public GameObject list;
       public GameObject tilePrefab;
       public UserRankTile myRankInfo;
       private Challenger _myChallengerData;
       private int _myRank = -1;
       private bool _hasMyDataInLeaderboard= false;


       private async void Start()
       {
            // _myChallengerData = new Challenger {
            //     id = Common.gameConfig.Owner.id,
            //     name = Common.gameConfig.Owner.name
            // };
           
           Loader.SetActive(true);
           await GetUserRanksV2();
           // if (_myChallengerData != null) {
           //      myRankInfo.RenderData(_myChallengerData,true ,_myRank);
           // }
           Loader.SetActive(false);
       }
       private async Task GetUserRanks()
        {
            try
            {
                    var MAX_PLAYER = 100;
                    var result = await ServerController.Instance.Client.ListLeaderboardRecordsAsync(
                        Common.gameConfig.Session, 
                        leaderboardId: Leaderboards.ArenaMode, 
                        expiry: null, 
                        limit: MAX_PLAYER
                    );
            
                    Logger.Info("GetUserRanks", result.ToString());
            
                    var dataByUserIDs = new Dictionary<string, Challenger>();
                    foreach(var item in result.Records) {
                        var challengerData = JsonConvert.DeserializeObject<Challenger>(item.Metadata);
                        challengerData.id = item.OwnerId;
                        challengerData.name = item.Username;
                            //await ConvertIDtoDisplayName(item.OwnerId);
            
                        dataByUserIDs.Add(item.OwnerId, challengerData);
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
                        var challengerData = Common.GetValueOrDefault(dataByUserIDs, item.OwnerId);
                        if (challengerData == null)return;
                       
                        var isMe = item.OwnerId == Common.gameConfig.Owner.id;
                        if (isMe) {
                            // Render my tile
                            _myChallengerData = challengerData;
                            _myRank = int.Parse(item.Rank); 
                            _hasMyDataInLeaderboard = true;
                        }
            
                        // Render to list
                        var tileGO = Instantiate(tilePrefab, list.transform);
                        tileGO.SetActive(true);
                        var controller = tileGO.GetComponent<UserRankTile>();
                        controller.RenderData(challengerData, isMe, int.Parse(item.Rank));
                    }
            
                    if (_hasMyDataInLeaderboard &&  result.OwnerRecords.Any()) {
                        var myData = result.OwnerRecords.First();
                        var challengerData = JsonConvert.DeserializeObject<Challenger>(myData.Metadata);
                        challengerData.id = myData.OwnerId;
                        challengerData.name = Common.gameConfig.Owner.name;
            
                        _myChallengerData = challengerData;
                        _myRank = int.Parse(myData.Rank);
                    }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Logger.Exception(e);
            }
        }


        private async Task GetUserRanksV2()
        {
            try
            {
                    var MAX_PLAYER = 100;
                    var leaderboardRecords = await ServerController.Instance.Client.ListLeaderboardRecordsAsync(
                        Common.gameConfig.Session,
                        leaderboardId: Leaderboards.ArenaMode,
                        expiry: null,
                        limit: MAX_PLAYER
                    );
                    var userIds = leaderboardRecords.Records.Select(x => x.OwnerId);
                    List<KeyValuePair<string,ArenaRecord>> arenaRecords = new();
                    foreach (var record in leaderboardRecords.Records)
                    {
                        var id = record.OwnerId;
                        var storageData = await GQLController.Instance.LoadStorage("arena", "data", id);
                        arenaRecords.Add(new KeyValuePair<string, ArenaRecord>(
                                record.Username,
                                storageData.data.ToObject<ArenaRecord>()
                                ));
                    }
                    Common.Sorting.QuickSort(arenaRecords, 0, arenaRecords.Count - 1, (a, b) =>
                    {
                        var aScore = a.Value.winCount + a.Value.streakCount;
                        var bScore = b.Value.winCount + b.Value.streakCount;
                        var aSubScore = a.Value.winCount / Mathf.Max(a.Value.lossCount, 1);
                        var bSubScore = b.Value.winCount / Mathf.Max(b.Value.lossCount, 1);
                        if (aScore != bScore) return aScore > bScore;
                        return aSubScore >= bSubScore;
                    });
                    ArenaRecord myRecord = null;
                    var myRank = 0;
                    foreach(var arenaRecord in arenaRecords) {
                        var isMe = arenaRecord.Value.id == Common.gameConfig.Owner.id;
                        var rank = arenaRecords.IndexOf(arenaRecord) + 1;
                        if (isMe)
                        {
                            myRecord = arenaRecord.Value;
                            myRank = rank;
                        }
                        

                        // Render to list
                        var tileGO = Instantiate(tilePrefab, list.transform);
                        tileGO.SetActive(true);
                        var controller = tileGO.GetComponent<UserRankTile>();
                        var username = arenaRecord.Key;
                        var record = arenaRecord.Value;
                        controller.RenderData(username, record.winCount,
                            record.lossCount, record.streakCount,
                            record.arenaUnitIds.Split(','), isMe, rank);
                    }
                    if (myRecord != null) {
                        myRankInfo.RenderData(Common.gameConfig.Owner.name, myRecord.winCount,
                            myRecord.lossCount, myRecord.streakCount,
                            myRecord.arenaUnitIds.Split(','), true, myRank);
                    }
                    else
                    {
                        // try get from storage
                        try
                        {
                            var storageData = await GQLController.Instance.LoadStorage("arena", "data", Common.gameConfig.Owner.id);
                            myRecord = storageData.data.ToObject<ArenaRecord>();
                            myRankInfo.RenderData(Common.gameConfig.Owner.name, myRecord.winCount,
                                myRecord.lossCount, myRecord.streakCount,
                                myRecord.arenaUnitIds.Split(','), true, myRank);
                        }
                        catch (Exception e)
                        {
                            Logger.Exception(e);
                            myRankInfo.RenderData(Common.gameConfig.Owner.name, 0,
                                0, 0,
                                new[]{""}, true, myRank);
                            throw;
                        }
                       
                    }
                    
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Logger.Exception(e);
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