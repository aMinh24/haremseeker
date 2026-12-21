using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Constants;
using Newtonsoft.Json;

public class CampaignController: GameModeController
{
    #region Variables

    public PlayerCampaignModeData PlayerData = new PlayerCampaignModeData();
    public List<UnitConfig> Units = new List<UnitConfig>();
    public List<UnitConfig> Enemies = new List<UnitConfig>();
    public UnitConfig Boss = null;
    public CampaignMapV2 CurrentMap;
    public CampaignStageInfo PlayingStage = null;
    public List<CampaignStageInfo> PlayedStages = new List<CampaignStageInfo>();

    public static string CurrentMapId
    {
        get
        {
            // Default map id
            if (Common.campaignData.mapsV2.FindIndex(i => i.id ==Common.gameConfig.Campaign.PlayerData?.currentMapId) <
                0)
            {
                Common.gameConfig.Campaign.PlayerData.currentMapId = Common.campaignData.mapsV2.First().id;
                Common.gameConfig.Campaign.PlayerData.currentStageIndex = -1;
            }
            return Common.gameConfig.Campaign.PlayerData.currentMapId;
        }
    }
    #endregion

    #region Default Methods

    public override async Task<bool> Init()
    {
        ControllerName = "CampaignController";
        LeaderboardName = Leaderboards.CampaignMode;
        storageKey = "data";
        storageCollection = "campaign";
        
        await GetPlayerData();
        Logger.Info("Player data", JsonConvert.SerializeObject(PlayerData));
        
        return await base.Init();;
    }
    
    public async Task<bool> SavePlayerData()
    {
      
        var unitIds = new List<string>();
        var unitResourceIds = new List<string>();
        Units.ForEach(item =>
        {
            unitIds.Add(item.unitInfo.id);
            if (item.resource == null) return;
            unitResourceIds.Add(item.resource.Id);
        });
        PlayerData.unitIds = unitIds;
        PlayerData.unitResourceIds = unitResourceIds;
        return await base.SavePlayerData(JsonConvert.SerializeObject(PlayerData));
    }

    public async Task<bool> SummarizeMatch(bool isVictory, CampaignRank? rank = null)
    {
        try
        {
            // No submit if not won
            if (!isVictory) return false;
            // Or win without rank/specific stage
            if (rank == null || PlayingStage == null)
            {
                GetDefaultData();
                return false;
            }
        
            var currentPlayedStage = PlayingStage;
            var playedDataByMode = Common.GetValueOrDefault(currentPlayedStage.playedData.dataByMode, PlayerData.currentPlayingMode);

            // If current played stage 
            // - not have rank -> savable
            // - has higher rank than last played -> savable
            // Otherwise keep last played rank
            if (playedDataByMode == null)
            {
                currentPlayedStage.playedData.dataByMode.Add(PlayerData.currentPlayingMode, new CampaignStageModeSubmitableData
                {
                    rank = rank.Value
                });
            }
            else if ((int)playedDataByMode.rank < (int)rank)
            {
                currentPlayedStage.playedData.dataByMode[PlayerData.currentPlayingMode].rank = rank.Value;
            }
            currentPlayedStage.playedData.dataByMode[PlayerData.currentPlayingMode].completedAt = DateTime.Now;
        
            await SaveStage(currentPlayedStage);
            if (isVictory) GoToNextStageIfAvailable();
            await SavePlayerData();
            await SubmitToLeaderboard();

            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    public override async Task<bool> GetPlayerData()
    {
        try
        {
            var storageData = await GQLController.Instance.LoadStorage(storageCollection, storageKey, Common.gameConfig.Owner.id);
            if (storageData == null) {
                GetDefaultData();
                await SavePlayerData();
            }
            else
            {
                PlayerData = storageData.data.ToObject<PlayerCampaignModeData>();
                Units = GameStorage.GetGameUnits(Common.gameConfig.Campaign.PlayerData.unitResourceIds);
            }
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            GetDefaultData();
        }

        return true;
    }

    public async Task ValidatePlayerData()
    {
        var playerMapIndex = Common.campaignData.mapsV2.FindIndex(item => item.id == PlayerData.currentMapId);
        if (playerMapIndex < 0)
        {
            GetDefaultData();
            await SavePlayerData();
            return;
        }

        var currentMapIndex =  Common.campaignData.mapsV2.FindIndex(item => item.id == CurrentMap.id);
        if (currentMapIndex <= playerMapIndex) return;

        await GetLastPlayedData();
        await SavePlayerData();

    }

    public override async Task CleanUp()
    {
        Enemies.Clear();
        PlayingStage = null;
    }
    
    private async Task<bool> SubmitToLeaderboard() {
        // calc score by number of played stages
        var scoreObj = await CountCampaignTotalPlayedStages();
        if (scoreObj == null) return false;
        
        var score = scoreObj.Values.Sum();
        return await base.SubmitToLeaderboard(
            score, 
            0, 
            JsonConvert.SerializeObject(
            new PlayerCampaignModeRankingData
            {
                unitIds = PlayerData.unitIds,
                winCount = score,
                easyWinCount = scoreObj.ElementAtOrDefault(0).Value,
                normalWinCount = scoreObj.ElementAtOrDefault(1).Value,
                hardWinCount = scoreObj.ElementAtOrDefault(2).Value,
            }));
    }

    #endregion

    #region Methods

    public async Task<bool> SavePlayerRecentMap()
    {
        // Only save map that has higher order than current map
        var mapOrder = Common.campaignData.mapsV2.FindIndex(i => i.id == CurrentMap.id);
        var currentMapOrder = Common.campaignData.mapsV2.FindIndex(i => i.id == PlayerData.currentMapId);
        if (mapOrder > currentMapOrder) {
            PlayerData.currentMapId = CurrentMap.id;
        }
        return await SavePlayerData();
    }

    private void GetDefaultData()
    {
        Units = new List<UnitConfig>();
        PlayerData = new PlayerCampaignModeData()
        {
            currentMapId = Common.campaignData.mapsV2.First().id,
            currentStageIndex = -1
        };
    }

    private async Task<bool> GetLastPlayedData()
    {
        var lastPlayedStage = PlayedStages.LastOrDefault();
        if (lastPlayedStage == null) return false;

        Logger.Info("GetLastPlayedData", JsonConvert.SerializeObject(lastPlayedStage));
        var index = CurrentMap.stages.FindIndex(s => s.id == lastPlayedStage.id);
        if (index < 0) return false;
        
        PlayerData.currentStageIndex = index;
        PlayerData.currentMapId = CurrentMap.id;
        Logger.ValidInfo("GetLastPlayedData -> OK", JsonConvert.SerializeObject(PlayerData));
        await SavePlayerData();
        return true;
    }

    public async Task<Dictionary<RewardType, List<string>>> GetRewards(CampaignRank rank)
    {
        var modeByCampaignMode = new Dictionary<CampaignStageMode, string>()
        {
            { CampaignStageMode.Easy, "easy" },
            { CampaignStageMode.Normal, "normal" },
            { CampaignStageMode.Hard, "hard" },
        };
        
        // var campaignModeData = PlayingStage.mode[PlayerData.currentPlayingMode];
        // var playedDataByMode = Common.GetValueOrDefault(PlayingStage.playedData.dataByMode, PlayerData.currentPlayingMode);
        // var rewards = CalcCampaignStageReward(campaignModeData, rank, playedDataByMode?.rank);
        //  Generate special reward (units, runes)
        // Get showable reward by type

        var showableRewards = new Dictionary<RewardType, List<string>>();
        try
        {
            var rs = await ServerController.Instance?.Rpc.CampaignReward(
                Common.gameConfig.Session,
                CurrentMap.id,
                PlayingStage.id, modeByCampaignMode[PlayerData.currentPlayingMode]);
            Logger.Info(JsonConvert.SerializeObject(rs));

            showableRewards.Add(RewardType.Resource, rs.Keys.ToList());
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        // if (rewards == null) return showableRewards;
        
        // foreach(var item in rewards){
        //     var type = GameStorage.GetRewardTypeByResourceId(item.Id);
        //     if (!showableRewards.ContainsKey(type)) {
        //         showableRewards.Add(type, new List<string>());
        //     };
        //     switch(type) {
        //         case RewardType.Unit:
        //             showableRewards[type].Add(GameStorage.UnlockRandomUnit());
        //             break;
        //         case RewardType.Rune:
        //             showableRewards[type].Add(GameStorage.UnlockRandomCard());
        //             break; 
        //         default:
        //             showableRewards[type].Add(item.Id);
        //             break;
        //     }
        // }

        return showableRewards;
    }

    private async Task<bool> SaveStage(CampaignStageInfo stageData)
    {
        try
        {
            var savedData = JsonConvert.SerializeObject(stageData.playedData);
            var stageIndex = PlayedStages.FindIndex(item => item.id == stageData.id);
            if (stageIndex > -1)
            {
                PlayedStages.RemoveAt(stageIndex);
            }

            PlayedStages.Add(stageData);
            GQLController.Instance.SaveStorage(
                storageCollection,
                $"stage/{CurrentMap.id}/{stageData.id}",
                savedData.ToString(), false);
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    private async Task<Dictionary<string,int>> CountCampaignTotalPlayedStages()
    {
        var totalCounter = new Dictionary<string, int>();
        var modesCount = new List<int>(){0,0,0};
        var stageIds = new List<string>();
        
        Common.campaignData.mapsV2.ForEach(mapData => {
            mapData.stages.ForEach(stageData =>
            {
                stageIds.Add($"stage/{mapData.id}/{stageData.id}");
            });
        });

        try {
            // TODO: Get all played stage on each map
            var storageDatas = await GQLController.Instance.LoadStorages(
                storageCollection, stageIds, Common.gameConfig.Owner.id);
            if (storageDatas == null) return null;
            var arrayOfModes = Enum.GetNames(typeof(CampaignStageMode));

            storageDatas.ForEach(item =>
            {
                if (item == null) return;
                var data = item.data.ToObject<CampaignStageSubmitableData>();
                var modeObj = data.dataByMode; 

                // TODO: Count all played mode on each stage


                foreach(var mode in modeObj)
                {
                    switch (mode.Key)
                    {
                        case CampaignStageMode.Easy:
                            modesCount[0] += 1;
                            break;
                        case CampaignStageMode.Normal:
                            modesCount[1] += 1;
                            break;
                        case CampaignStageMode.Hard:
                            modesCount[2] += 1;
                            break;
                    }
                }
                
            });
            for (var index = 0; index < arrayOfModes.Length; index++)
            {
                totalCounter.Add(arrayOfModes[index],modesCount[index]);
            }

            return totalCounter;
                
        }catch(Exception e) {
            Logger.Exception(e);
            return null;
        }

    }

    
    private List<Reward> CalcCampaignStageReward(CampaignStageModeData stageData, CampaignRank rank, CampaignRank? prevRank = null)
    {
            var receivedRewards = new List<Reward>();

            // Reward by rank from lowest to highest
            var REWARD_RANKS = new Dictionary<CampaignRank, List<RewardWithDropRate>>
            {
                [CampaignRank.D] = Common.GetValueOrDefault(stageData.rewardsByRank, CampaignRank.D),
                [CampaignRank.C] = Common.GetValueOrDefault(stageData.rewardsByRank, CampaignRank.C),
                [CampaignRank.B] = Common.GetValueOrDefault(stageData.rewardsByRank, CampaignRank.B),
                [CampaignRank.A] = Common.GetValueOrDefault(stageData.rewardsByRank, CampaignRank.A),
                [CampaignRank.S] = Common.GetValueOrDefault(stageData.rewardsByRank, CampaignRank.S)
            };

            // Receive stage reward on 1st win
            if (prevRank == null)
            {
                stageData.rewards.ForEach(item =>
                {
                    Common.gameConfig.GameStorage.EarnResource(item.Id, item.Quantity);
                    // Prevent duplicate reward, only add to prev one
                    var rewardIndex = receivedRewards.FindIndex(prevReward => prevReward.Id == item.Id);
                    if (rewardIndex > -1)
                    {
                        receivedRewards[rewardIndex].Quantity += item.Quantity;
                    }
                    else
                    {
                        receivedRewards.Add(item);
                    }
                });

            }

            // Receive stage rewards by ranks on 1st rank achieved
            var rankList = REWARD_RANKS.Keys.ToList();
            // Prevent getting reward if prev rank is higher than current
            var hasHigherRank = prevRank != null && (int)rank >= (int)prevRank;
            if (hasHigherRank) return null;

            var rewardRankIndex = rankList.FindIndex(item => item == rank);
            if (rewardRankIndex > -1 && stageData.rewardsByRank != null)
            {
                for (var index = 0; index < REWARD_RANKS.Count; index++)
                {
                    if (REWARD_RANKS[rankList[index]] == null) continue;

                    var hasReceivedBefore = prevRank != null && rankList[index] <= prevRank;
                    if (hasReceivedBefore) continue;
                    // If reward rank is higher than looping rank => break
                    // If reward rank is less or equals looping rank => receive that reward
                    if (index <= rewardRankIndex)
                    {
                        REWARD_RANKS[rankList[index]].ForEach((item) =>
                        {
                            var canReceiveResource = Common.HasPossibility(item.dropRate);
                            if (!canReceiveResource) return;
                            // Common.gameConfig.GameStorage.SetResource(item.id, (prev) => prev + item.quantity);
                            Common.gameConfig.GameStorage.EarnResource(item.Id, item.Quantity);

                            var rewardIndex = receivedRewards.FindIndex(prevReward => prevReward.Id == item.Id);
                            if (rewardIndex > -1)
                            {
                                receivedRewards[rewardIndex].Quantity += item.Quantity;
                            }
                            else
                            {
                                receivedRewards.Add(item);
                            }
                        });
                    }
                    else
                    {
                        break;
                    }
                }
            }
            return receivedRewards;
    }
    public async Task<List<CampaignStageInfo>> GetPlayedStages()
    {
        var user = Common.gameConfig.Owner;
        PlayedStages = new List<CampaignStageInfo>();
        var stageIds = new List<string>();
        CurrentMap.stages.ForEach(item =>
        {
            stageIds.Add($"stage/{CurrentMap.id}/{item.id}");
        });

        try
        {
            // Get played stage data
            var storageDatas = await GQLController.Instance.LoadStorages("campaign", stageIds, user.id);
            if (storageDatas == null) return null;

            storageDatas.ForEach(item =>
                {
                    // Logger.Info(message: json.ToString());
                    if (item == null) return;
                    var data = item.data.ToObject<CampaignStageSubmitableData>();

                    // var id = (string)json.GetValue("id");
                    // var rank = int.Parse(json.GetValue("rank").ToString());
                    // var isPassedBefore = (bool)json.GetValue("isPassedBefore");

                    // Merge data to create stage info
                    var stage = CurrentMap.stages.FirstOrDefault(item => item.id == data.id);
                    if (stage == null) return;

                    // Logger.Info(JsonConvert.SerializeObject(stage));
                    var playedStage = new CampaignStageInfo(stage);

                    playedStage.playedData = data;
                    PlayedStages.Add(playedStage);
                });
            await ValidatePlayerData();
            return PlayedStages;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return null;
        }
    }
    public CampaignMapV2 GetMap(string mapId)
    {
        CurrentMap = Common.campaignData.mapsV2.FirstOrDefault(item => item.id == mapId);
        return CurrentMap;
    }
    
    public void GoToNextStageIfAvailable() {
        // Get current stage index by id
        var playingStageIndex = CurrentMap.stages.FindIndex(item => item.id == PlayingStage.id);
        // Move to next stage if 
        // - current stage is already current & 
        // - current map is already current
        var isAtCurrentStage = playingStageIndex >= PlayerData.currentStageIndex;
        var isAtCurrentMap = PlayerData.currentMapId == CurrentMap.id;
        var isAtLastStageOfMap = playingStageIndex >= CurrentMap.stages.Count -1;
        var nextStageIndex = playingStageIndex;

        Logger.Info("GotoNextStageIfAvailabel/playerData", JsonConvert.SerializeObject(PlayerData));
        Logger.Info("GoToNextStageIfAvailable/CurrentMapId", CurrentMap.id);
        Logger.Info("GoToNextStageIfAvailable/isAtLastStageOfMap", isAtLastStageOfMap.ToString());

        if (!(isAtCurrentStage && isAtCurrentMap)) return;
        if (isAtLastStageOfMap) {
            // Go to next map and reset position to first stage
            PlayerData.currentMapId = Common.campaignData.mapsV2.SkipWhile(map => map.id != PlayerData.currentMapId).Skip(1).FirstOrDefault()?.id;
            nextStageIndex = -1;
            // Fallback
            if (PlayerData.currentMapId == null) {
                PlayerData.currentMapId = CurrentMap.id;
                nextStageIndex = PlayerData.currentStageIndex;
            }
        }else {
            nextStageIndex = playingStageIndex;
        }

        PlayerData.currentStageIndex = nextStageIndex;
    }

    #endregion
}