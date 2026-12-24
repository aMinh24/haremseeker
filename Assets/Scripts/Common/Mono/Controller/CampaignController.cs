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
            var maps = Common.campaignData?.mapsV2;
            var playerData = Common.gameConfig?.Campaign?.PlayerData;
            if (maps == null || maps.Count == 0 || playerData == null)
            {
                return playerData?.currentMapId ?? string.Empty;
            }
            // Default map id
            if (maps.FindIndex(i => i.id == playerData.currentMapId) < 0)
            {
                playerData.currentMapId = maps.First().id;
                playerData.currentStageIndex = -1;
            }
            return playerData.currentMapId;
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
        PlayerData ??= new PlayerCampaignModeData();
        var unitIds = new List<string>();
        var unitResourceIds = new List<string>();
        if (Units != null)
        {
            Units.ForEach(item =>
            {
                if (item?.unitInfo == null) return;
                unitIds.Add(item.unitInfo.id);
                if (item.resource == null) return;
                unitResourceIds.Add(item.resource.Id);
            });
        }
        PlayerData.unitIds = unitIds;
        PlayerData.unitResourceIds = unitResourceIds;

        // Merge PlayerCampaignModeData into campaign_data.json without wiping stages/claimedRewards.
        var mergedJson = JsonConvert.SerializeObject(PlayerData);
        try
        {
            var storage = HaremSeeker.Offline.OfflineStorageRepository.Default;
            var existing = storage.ReadCampaignJsonObject();
            var playerObj = Newtonsoft.Json.Linq.JObject.Parse(mergedJson);
            foreach (var prop in playerObj.Properties())
            {
                existing[prop.Name] = prop.Value;
            }
            if (existing["stages"] == null) existing["stages"] = new Newtonsoft.Json.Linq.JObject();
            if (existing["claimedRewards"] == null) existing["claimedRewards"] = new Newtonsoft.Json.Linq.JArray();
            mergedJson = existing.ToString(Formatting.Indented);
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        if (GQLController.Instance == null)
        {
            HaremSeeker.Offline.OfflineStorageRepository.Default.WriteStorage(storageCollection, storageKey, mergedJson, true);
            return true;
        }
        return await base.SavePlayerData(mergedJson);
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

            PlayerData ??= new PlayerCampaignModeData();
            PlayingStage.playedData ??= new CampaignStageSubmitableData { id = PlayingStage.id };
            PlayingStage.playedData.dataByMode ??= new Dictionary<CampaignStageMode, CampaignStageModeSubmitableData>();
        
            var currentPlayedStage = PlayingStage;
            var playedDataByMode = Common.GetValueOrDefault(currentPlayedStage.playedData.dataByMode, PlayerData.currentPlayingMode);

            // CampaignRank enum order is S=0, A=1, B=2, C=3, D=4, F=5 (smaller integer = better rank).
            if (playedDataByMode == null)
            {
                currentPlayedStage.playedData.dataByMode.Add(PlayerData.currentPlayingMode, new CampaignStageModeSubmitableData
                {
                    rank = rank.Value
                });
            }
            else if ((int)rank.Value < (int)playedDataByMode.rank)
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
            if (GQLController.Instance == null)
            {
                var localCampaign = HaremSeeker.Offline.OfflineStorageRepository.Default.ReadCampaignJsonObject();
                PlayerData = localCampaign.HasValues ? localCampaign.ToObject<PlayerCampaignModeData>() : null;
                if (PlayerData == null) GetDefaultData();
                return true;
            }
            var storageData = await GQLController.Instance.LoadStorage(storageCollection, storageKey, Common.gameConfig?.Owner?.id);
            if (storageData?.data == null) {
                GetDefaultData();
                await SavePlayerData();
            }
            else
            {
                PlayerData = storageData.data.ToObject<PlayerCampaignModeData>() ?? new PlayerCampaignModeData();
                if (string.IsNullOrEmpty(PlayerData.currentMapId) && Common.campaignData?.mapsV2?.Count > 0)
                {
                    PlayerData.currentMapId = Common.campaignData.mapsV2.First().id;
                }
                Units = PlayerData.unitResourceIds != null
                    ? GameStorage.GetGameUnits(PlayerData.unitResourceIds)
                    : new List<UnitConfig>();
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
        if (ServerController.Instance?.Client == null) return false;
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
                unitIds = PlayerData?.unitIds ?? new List<string>(),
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
            if (ServerController.Instance?.RpcClient == null || CurrentMap == null || PlayingStage == null)
            {
                return showableRewards;
            }
            var modeStr = modeByCampaignMode.TryGetValue(PlayerData.currentPlayingMode, out var m) ? m : "easy";
            var rs = await ServerController.Instance.RpcClient.CampaignReward(
                Common.gameConfig.Session,
                CurrentMap.id,
                PlayingStage.id, modeStr);
            Logger.Info(JsonConvert.SerializeObject(rs));

            if (rs != null && rs.Count > 0)
            {
                showableRewards.Add(RewardType.Resource, rs.Keys.ToList());
            }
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

    private static int RankToStars(CampaignRank rank)
    {
        switch (rank)
        {
            case CampaignRank.S: return 3;
            case CampaignRank.A:
            case CampaignRank.B: return 2;
            case CampaignRank.C:
            case CampaignRank.D: return 1;
            default: return 0;
        }
    }

    private async Task<bool> SaveStage(CampaignStageInfo stageData)
    {
        try
        {
            if (stageData == null || CurrentMap == null) return false;
            stageData.playedData ??= new CampaignStageSubmitableData { id = stageData.id };
            var savedData = JsonConvert.SerializeObject(stageData.playedData);
            var stageIndex = PlayedStages.FindIndex(item => item.id == stageData.id);
            if (stageIndex > -1)
            {
                PlayedStages.RemoveAt(stageIndex);
            }

            PlayedStages.Add(stageData);
            if (GQLController.Instance != null)
            {
                await GQLController.Instance.SaveStorage(
                    storageCollection,
                    $"stage/{CurrentMap.id}/{stageData.id}",
                    savedData, false);
            }

            // Persist consolidated stars/rank/clear status into campaign_data.json without double-claiming rewards.
            var mode = PlayerData?.currentPlayingMode ?? CampaignStageMode.Easy;
            var modeStr = mode.ToString().ToLowerInvariant();
            var modeData = Common.GetValueOrDefault(stageData.playedData.dataByMode, mode);
            var rank = modeData?.rank ?? CampaignRank.D;
            var rpc = ServerController.Instance?.RpcClient;
            if (rpc != null)
            {
                await rpc.RecordCampaignStageClear(
                    Common.gameConfig?.Session,
                    CurrentMap.id,
                    stageData.id,
                    modeStr,
                    RankToStars(rank),
                    rank.ToString(),
                    claimFirstClearReward: false);
            }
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
        PlayedStages = new List<CampaignStageInfo>();
        if (CurrentMap?.stages == null || CurrentMap.stages.Count == 0)
        {
            return PlayedStages;
        }
        var user = Common.gameConfig?.Owner;
        var stageIds = new List<string>();
        CurrentMap.stages.ForEach(item =>
        {
            stageIds.Add($"stage/{CurrentMap.id}/{item.id}");
        });

        try
        {
            // Get played stage data
            if (GQLController.Instance != null && user != null)
            {
                var storageDatas = await GQLController.Instance.LoadStorages("campaign", stageIds, user.id);
                if (storageDatas != null)
                {
                    storageDatas.ForEach(item =>
                    {
                        if (item?.data == null) return;
                        var data = item.data.ToObject<CampaignStageSubmitableData>();
                        if (data == null || string.IsNullOrEmpty(data.id)) return;
                        var stage = CurrentMap.stages.FirstOrDefault(s => s.id == data.id);
                        if (stage == null) return;

                        var playedStage = new CampaignStageInfo(stage);
                        playedStage.playedData = data;
                        PlayedStages.Add(playedStage);
                    });
                }
            }

            // Hydrate any cleared stages recorded directly in campaign_data.json
            var campaignData = HaremSeeker.Offline.OfflineStorageRepository.Default.LoadCampaignData();
            if (campaignData?.Stages != null)
            {
                foreach (var stage in CurrentMap.stages)
                {
                    if (!campaignData.Stages.TryGetValue(stage.id, out var savedStage) || savedStage == null || !savedStage.Cleared)
                    {
                        continue;
                    }
                    if (!string.IsNullOrEmpty(savedStage.MapId) && !string.Equals(savedStage.MapId, CurrentMap.id, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    var existing = PlayedStages.FirstOrDefault(p => p.id == stage.id);
                    if (existing == null)
                    {
                        existing = new CampaignStageInfo(stage);
                        PlayedStages.Add(existing);
                    }
                    existing.playedData ??= new CampaignStageSubmitableData { id = stage.id };
                    existing.playedData.dataByMode ??= new Dictionary<CampaignStageMode, CampaignStageModeSubmitableData>();
                    if (savedStage.Modes != null)
                    {
                        foreach (var kv in savedStage.Modes)
                        {
                            if (!Enum.TryParse<CampaignStageMode>(kv.Key, true, out var modeEnum) || kv.Value == null || !kv.Value.Cleared)
                            {
                                continue;
                            }
                            var parsedRank = Enum.TryParse<CampaignRank>(kv.Value.BestRank, true, out var r) ? r : CampaignRank.D;
                            if (!existing.playedData.dataByMode.TryGetValue(modeEnum, out var modeSubmit) || modeSubmit == null)
                            {
                                existing.playedData.dataByMode[modeEnum] = new CampaignStageModeSubmitableData { rank = parsedRank };
                            }
                            else if ((int)parsedRank < (int)modeSubmit.rank)
                            {
                                modeSubmit.rank = parsedRank;
                            }
                        }
                    }
                }
            }

            await ValidatePlayerData();
            return PlayedStages;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return PlayedStages;
        }
    }
    public CampaignMapV2 GetMap(string mapId)
    {
        CurrentMap = Common.campaignData?.mapsV2?.FirstOrDefault(item => item.id == mapId);
        return CurrentMap;
    }
    
    public void GoToNextStageIfAvailable() {
        if (CurrentMap?.stages == null || PlayingStage == null || PlayerData == null || Common.campaignData?.mapsV2 == null)
        {
            return;
        }
        // Get current stage index by id
        var playingStageIndex = CurrentMap.stages.FindIndex(item => item.id == PlayingStage.id);
        if (playingStageIndex < 0) return;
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