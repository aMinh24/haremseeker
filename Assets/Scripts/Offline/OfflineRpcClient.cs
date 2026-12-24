using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    /// <summary>
    /// Drop-in replacement for the legacy remote RpcClient preserving exact method signatures
    /// and delegating directly to OfflineRpcRouter with zero network traffic.
    /// </summary>
    public class RpcClient : IRpcClient
    {
        public delegate void RpcClientErrorDelegate(Exception e);
        public RpcClientErrorDelegate handleErrorAction;

        private readonly IRpcClient _delegate;

        public Action<Exception> ErrorHandler
        {
            get => _delegate != null
                ? _delegate.ErrorHandler
                : (handleErrorAction == null ? null : e => handleErrorAction(e));
            set
            {
                handleErrorAction = value == null ? null : new RpcClientErrorDelegate(value);
                if (_delegate != null)
                {
                    _delegate.ErrorHandler = value;
                }
            }
        }

        public OfflineRpcRouter Router { get; }

        public RpcClient(IClient client)
        {
            if (client is Client offlineClient)
            {
                Router = offlineClient.Router;
            }
            else
            {
                Router = new OfflineRpcRouter(OfflineStorageRepository.Default);
            }
        }

        public RpcClient(IClient client, OfflineRpcRouter router)
            : this(client, router, null)
        {
        }

        public RpcClient(IClient client, OfflineRpcRouter router, IRpcClient proxyDelegate)
        {
            Router = router ?? new OfflineRpcRouter(OfflineStorageRepository.Default);
            _delegate = proxyDelegate;
        }

        public Task<bool> UpdateAccount(ISession session, string json) => _delegate != null ? _delegate.UpdateAccount(session, json) : Router.UpdateAccount(session, json);
        public Task<RpcIds> GetIdsRandom(ISession session, int count) => _delegate != null ? _delegate.GetIdsRandom(session, count) : Router.GetIdsRandom(session, count);
        public Task<object> GetOpponentData(ISession session, string userId) => _delegate != null ? _delegate.GetOpponentData(session, userId) : Router.GetOpponentData(session, userId);
        public Task<bool> SendOtp(string email) => _delegate != null ? _delegate.SendOtp(email) : Router.SendOtp(email);
        public Task<bool> SendOtpLink(string email) => _delegate != null ? _delegate.SendOtpLink(email) : Router.SendOtpLink(email);
        public Task<bool> SendResetOtp(string email) => _delegate != null ? _delegate.SendResetOtp(email) : Router.SendResetOtp(email);
        public Task<bool> VerifyResetOtp(string email, string otp, string password) => _delegate != null ? _delegate.VerifyResetOtp(email, otp, password) : Router.VerifyResetOtp(email, otp, password);
        public Task<bool> DeleteAccount(ISession session) => _delegate != null ? _delegate.DeleteAccount(session) : Router.DeleteAccount(session);
        public Task<bool> ChallengeMatch(ISession session, string matchId, string receiverId, string password = null) => _delegate != null ? _delegate.ChallengeMatch(session, matchId, receiverId, password) : Router.ChallengeMatch(session, matchId, receiverId, password);
        public Task<bool> CancelChallengeMatch(ISession session, string matchId, string receiverId) => _delegate != null ? _delegate.CancelChallengeMatch(session, matchId, receiverId) : Router.CancelChallengeMatch(session, matchId, receiverId);
        public Task<string> GetParameter(string key) => _delegate != null ? _delegate.GetParameter(key) : Router.GetParameter(key);
        public Task<IEnumerable<RpcParameter>> GetParameters() => _delegate != null ? _delegate.GetParameters() : Router.GetParameters();
        public Task<RpcServerInfo> GetServerInfo() => _delegate != null ? _delegate.GetServerInfo() : Router.GetServerInfo();
        public Task<RpcAccountInfo> GetAccountInfo(ISession session) => _delegate != null ? _delegate.GetAccountInfo(session) : Router.GetAccountInfo(session);
        public Task<RpcAccountStats> GetAccountStats(ISession session) => _delegate != null ? _delegate.GetAccountStats(session) : Router.GetAccountStats(session);
        public Task<IEnumerable<RpcUserInfo>> GetUsersInfo(ISession session, string[] ids) => _delegate != null ? _delegate.GetUsersInfo(session, ids) : Router.GetUsersInfo(session, ids);
        public Task<bool> UpdateAccountInfo(ISession session, string displayName, string avatarUrl, string avatarFrameUrl) => _delegate != null ? _delegate.UpdateAccountInfo(session, displayName, avatarUrl, avatarFrameUrl) : Router.UpdateAccountInfo(session, displayName, avatarUrl, avatarFrameUrl);
        public Task<bool> ChangePassword(ISession session, string currentPassword, string password) => _delegate != null ? _delegate.ChangePassword(session, currentPassword, password) : Router.ChangePassword(session, currentPassword, password);
        public Task<IEnumerable<RpcLeaderboard>> ListLeaderBoard(ISession session) => _delegate != null ? _delegate.ListLeaderBoard(session) : Router.ListLeaderBoard(session);
        public Task<bool> DataLog(ISession session, object payload) => _delegate != null ? _delegate.DataLog(session, payload) : Router.DataLog(session, payload);
        public Task<bool> RegisterTowerClimb(ISession session, object payload = null) => _delegate != null ? _delegate.RegisterTowerClimb(session, payload) : Router.RegisterTowerClimb(session, payload);
        public Task<bool> StoreDataTowerClimb(ISession session, object payload = null) => _delegate != null ? _delegate.StoreDataTowerClimb(session, payload) : Router.StoreDataTowerClimb(session, payload);
        public Task<bool> UpdateTowerClimb(ISession session, string opponentId) => _delegate != null ? _delegate.UpdateTowerClimb(session, opponentId) : Router.UpdateTowerClimb(session, opponentId);
        public Task<RpcResponseClimb> ListTowerClimb(ISession session) => _delegate != null ? _delegate.ListTowerClimb(session) : Router.ListTowerClimb(session);
        public Task<RpcResponseClimb> ListTowerClimbAroundUser(ISession session) => _delegate != null ? _delegate.ListTowerClimbAroundUser(session) : Router.ListTowerClimbAroundUser(session);
        public Task<bool> ClaimDailyReward(ISession session) => _delegate != null ? _delegate.ClaimDailyReward(session) : Router.ClaimDailyReward(session);
        public Task<IEnumerable<RpcDailyReward>> ListDailyReward(ISession session) => _delegate != null ? _delegate.ListDailyReward(session) : Router.ListDailyReward(session);
        public Task<bool> UpdateWallet(ISession session, Dictionary<string, long> changeSet, Dictionary<string, object> metadata) => _delegate != null ? _delegate.UpdateWallet(session, changeSet, metadata) : Router.UpdateWallet(session, changeSet, metadata);
        public Task<bool> UpdateXp(ISession session, string action, Dictionary<string, object> metadata) => _delegate != null ? _delegate.UpdateXp(session, action, metadata) : Router.UpdateXp(session, action, metadata);
        public Task<IEnumerable<string>> ListUserBySearch(ISession session, string kw) => _delegate != null ? _delegate.ListUserBySearch(session, kw) : Router.ListUserBySearch(session, kw);
        public Task<IEnumerable<string>> ListChannelByMode(ISession session, string roomName, int mode = 4) => _delegate != null ? _delegate.ListChannelByMode(session, roomName, mode) : Router.ListChannelByMode(session, roomName, mode);
        public Task<bool> CreateRsMatchPlayed(ISession session, RsMatch rsMatch) => _delegate != null ? _delegate.CreateRsMatchPlayed(session, rsMatch) : Router.CreateRsMatchPlayed(session, rsMatch);
        public Task<IEnumerable<RsMatch>> ListRsMatchPlayed(ISession session) => _delegate != null ? _delegate.ListRsMatchPlayed(session) : Router.ListRsMatchPlayed(session);
        public Task<IEnumerable<RsMatch>> ListMatchHistory(ISession session, string gameMode) => _delegate != null ? _delegate.ListMatchHistory(session, gameMode) : Router.ListMatchHistory(session, gameMode);
        public Task<IEnumerable<string>> ListRecentRsMatchPlayed(ISession session) => _delegate != null ? _delegate.ListRecentRsMatchPlayed(session) : Router.ListRecentRsMatchPlayed(session);
        public Task<RpcMatch> CreateMatch(ISession session, object payload) => _delegate != null ? _delegate.CreateMatch(session, payload) : Router.CreateMatch(session, payload);
        public Task<IEnumerable<RpcMatch>> ListMatch(ISession session, string query) => _delegate != null ? _delegate.ListMatch(session, query) : Router.ListMatch(session, query);
        public Task<IEnumerable<RpcResource>> ListGameResource(ISession session, string category, string itemSets = "") => _delegate != null ? _delegate.ListGameResource(session, category, itemSets) : Router.ListGameResource(session, category, itemSets);
        public Task<IEnumerable<RpcResourceShard>> ListResourceShard(ISession session, string category) => _delegate != null ? _delegate.ListResourceShard(session, category) : Router.ListResourceShard(session, category);
        public Task<IEnumerable<RpcResource>> ListResource(ISession session, string category = "", string itemSets = "") => _delegate != null ? _delegate.ListResource(session, category, itemSets) : Router.ListResource(session, category, itemSets);
        public Task<IEnumerable<RpcResource>> ListResourceOnMap(ISession session, IEnumerable<string> userResourceIds = null) => _delegate != null ? _delegate.ListResourceOnMap(session, userResourceIds) : Router.ListResourceOnMap(session, userResourceIds);
        public Task<bool> AddResourceToMap(ISession session, string userResourceId, string slot, string property) => _delegate != null ? _delegate.AddResourceToMap(session, userResourceId, slot, property) : Router.AddResourceToMap(session, userResourceId, slot, property);
        public Task<bool> DeleteResourceToMap(ISession session, string userResourceId, string slot) => _delegate != null ? _delegate.DeleteResourceToMap(session, userResourceId, slot) : Router.DeleteResourceToMap(session, userResourceId, slot);
        public Task<bool> CollectResources(ISession session, string userResourceId, int position = 0) => _delegate != null ? _delegate.CollectResources(session, userResourceId, position) : Router.CollectResources(session, userResourceId, position);
        public Task<bool> SellRune(ISession session, string[] userResourceIds, int quantity = 0) => _delegate != null ? _delegate.SellRune(session, userResourceIds, quantity) : Router.SellRune(session, userResourceIds, quantity);
        public Task<RpcCastle> GetCastle(ISession session) => _delegate != null ? _delegate.GetCastle(session) : Router.GetCastle(session);
        public Task<RpcHero> GetHero(ISession session) => _delegate != null ? _delegate.GetHero(session) : Router.GetHero(session);
        public Task<bool> AddUnitToMap(ISession session, string userResourceId, string slot, string property, string unit) => _delegate != null ? _delegate.AddUnitToMap(session, userResourceId, slot, property, unit) : Router.AddUnitToMap(session, userResourceId, slot, property, unit);
        public Task<bool> DeleteUnitToMap(ISession session, string userResourceId, string slot, string property, string unit) => _delegate != null ? _delegate.DeleteUnitToMap(session, userResourceId, slot, property, unit) : Router.DeleteUnitToMap(session, userResourceId, slot, property, unit);
        public Task<RpcResourceOnTask> EstimateStat(ISession session, string userResourceId, string property, IEnumerable<string> units) => _delegate != null ? _delegate.EstimateStat(session, userResourceId, property, units) : Router.EstimateStat(session, userResourceId, property, units);
        public Task<int> CountUserResource(ISession session, string resourceId) => _delegate != null ? _delegate.CountUserResource(session, resourceId) : Router.CountUserResource(session, resourceId);
        public Task<bool> StartProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position, bool useInstant = false) => _delegate != null ? _delegate.StartProduceToMap(session, userResourceId, slot, property, quantity, position, useInstant) : Router.StartProduceToMap(session, userResourceId, slot, property, quantity, position, useInstant);
        public Task<bool> StopProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position) => _delegate != null ? _delegate.StopProduceToMap(session, userResourceId, slot, property, quantity, position) : Router.StopProduceToMap(session, userResourceId, slot, property, quantity, position);
        public Task<IEnumerable<string>> CardGacha(ISession session, int quantity = 1) => _delegate != null ? _delegate.CardGacha(session, quantity) : Router.CardGacha(session, quantity);
        public Task<IEnumerable<string>> BlueprintGacha(ISession session, int quantity = 1) => _delegate != null ? _delegate.BlueprintGacha(session, quantity) : Router.BlueprintGacha(session, quantity);
        public Task<IEnumerable<string>> BuildingGacha(ISession session, string resourceId) => _delegate != null ? _delegate.BuildingGacha(session, resourceId) : Router.BuildingGacha(session, resourceId);
        public Task<bool> MergeBuilding(ISession session, string srcUserResourceId, string destUserResourceId) => _delegate != null ? _delegate.MergeBuilding(session, srcUserResourceId, destUserResourceId) : Router.MergeBuilding(session, srcUserResourceId, destUserResourceId);
        public Task<int> UpgradeUnitLevel(ISession session, string userResourceId) => _delegate != null ? _delegate.UpgradeUnitLevel(session, userResourceId) : Router.UpgradeUnitLevel(session, userResourceId);
        public Task<int> UpgradeGearLevel(ISession session, string userResourceId, string gearId) => _delegate != null ? _delegate.UpgradeGearLevel(session, userResourceId, gearId) : Router.UpgradeGearLevel(session, userResourceId, gearId);
        public Task<IEnumerable<RpcGearLevel>> ListGearLevel(ISession session, string opponentId) => _delegate != null ? _delegate.ListGearLevel(session, opponentId) : Router.ListGearLevel(session, opponentId);
        public Task<Dictionary<string, RpcCards>> ListResourceOnUnit(ISession session, string[] unitResourceIds) => _delegate != null ? _delegate.ListResourceOnUnit(session, unitResourceIds) : Router.ListResourceOnUnit(session, unitResourceIds);
        public Task<bool> AddResourceToUnit(ISession session, string unitResourceId, string cardResourceId) => _delegate != null ? _delegate.AddResourceToUnit(session, unitResourceId, cardResourceId) : Router.AddResourceToUnit(session, unitResourceId, cardResourceId);
        public Task<bool> DeleteResourceToUnit(ISession session, string unitResourceId, string cardResourceId) => _delegate != null ? _delegate.DeleteResourceToUnit(session, unitResourceId, cardResourceId) : Router.DeleteResourceToUnit(session, unitResourceId, cardResourceId);
        public Task<Tuple<RpcWaveDefense, RpcWaveDefense>> GetWaveDefenseDaily(ISession session) => _delegate != null ? _delegate.GetWaveDefenseDaily(session) : Router.GetWaveDefenseDaily(session);
        public Task<Dictionary<string, int>> WaveDefenseReward(ISession session, int totalWave) => _delegate != null ? _delegate.WaveDefenseReward(session, totalWave) : Router.WaveDefenseReward(session, totalWave);
        public Task<bool> UseWaveDefense(ISession session, string waveType = "wave_defense") => _delegate != null ? _delegate.UseWaveDefense(session, waveType) : Router.UseWaveDefense(session, waveType);
        public Task<IEnumerable<string>> WaveDefenseTicket(ISession session, string waveType = "wave_defense") => _delegate != null ? _delegate.WaveDefenseTicket(session, waveType) : Router.WaveDefenseTicket(session, waveType);
        public Task<bool> UseLightFuel(ISession session) => _delegate != null ? _delegate.UseLightFuel(session) : Router.UseLightFuel(session);
        public Task<IEnumerable<string>> LightFuelTicket(ISession session) => _delegate != null ? _delegate.LightFuelTicket(session) : Router.LightFuelTicket(session);
        public Task<Dictionary<string, RpcAchievements>> ListAchievement(ISession session, string achievementId = "", string category = "") => _delegate != null ? _delegate.ListAchievement(session, achievementId, category) : Router.ListAchievement(session, achievementId, category);
        public Task<IEnumerable<RpcClaimAchievement>> ClaimAchievement(ISession session, string achievementId) => _delegate != null ? _delegate.ClaimAchievement(session, achievementId) : Router.ClaimAchievement(session, achievementId);
        public Task<Dictionary<int, RpcGearUpgrade>> GetGearConfig(ISession session) => _delegate != null ? _delegate.GetGearConfig(session) : Router.GetGearConfig(session);
        public Task<bool> AddChallenge(ISession session, string achievementId) => _delegate != null ? _delegate.AddChallenge(session, achievementId) : Router.AddChallenge(session, achievementId);
        public Task<bool> DeleteChallenge(ISession session, string achievementId) => _delegate != null ? _delegate.DeleteChallenge(session, achievementId) : Router.DeleteChallenge(session, achievementId);
        public Task<RpcRoguelike> GetRoguelikeMap(ISession session, string roguelikeId) => _delegate != null ? _delegate.GetRoguelikeMap(session, roguelikeId) : Router.GetRoguelikeMap(session, roguelikeId);
        public Task<bool> UpdateRoguelikeMap(ISession session, string roguelikeId, string metaData) => _delegate != null ? _delegate.UpdateRoguelikeMap(session, roguelikeId, metaData) : Router.UpdateRoguelikeMap(session, roguelikeId, metaData);
        public Task<List<RpcResourceQuantity>> RoguelikeLootReward(ISession session, int mapModifier) => _delegate != null ? _delegate.RoguelikeLootReward(session, mapModifier) : Router.RoguelikeLootReward(session, mapModifier);
        public Task<List<RpcResourceQuantity>> RoguelikeReward(ISession session, int lightFuel, float mapModifier) => _delegate != null ? _delegate.RoguelikeReward(session, lightFuel, mapModifier) : Router.RoguelikeReward(session, lightFuel, mapModifier);
        public Task<OfflineRoguelikeClaimResult> ClaimRoguelikeNodeReward(ISession session, string roguelikeId, string nodeId, string rewardType, string rewardId = null, int amount = 0, List<RpcResourceQuantity> resourceRewards = null, string updatedMetaData = null) => _delegate != null ? _delegate.ClaimRoguelikeNodeReward(session, roguelikeId, nodeId, rewardType, rewardId, amount, resourceRewards, updatedMetaData) : Router.ClaimRoguelikeNodeReward(session, roguelikeId, nodeId, rewardType, rewardId, amount, resourceRewards, updatedMetaData);
        public Task<OfflineRoguelikeClaimResult> ClaimRoguelikeRunReward(ISession session, string roguelikeId, int lightFuel, float mapModifier, bool isVictory = true) => _delegate != null ? _delegate.ClaimRoguelikeRunReward(session, roguelikeId, lightFuel, mapModifier, isVictory) : Router.ClaimRoguelikeRunReward(session, roguelikeId, lightFuel, mapModifier, isVictory);
        public Task<Dictionary<string, int>> CampaignReward(ISession session, string campaignId, string stageId, string mode, bool claim = true) => _delegate != null ? _delegate.CampaignReward(session, campaignId, stageId, mode, claim) : Router.CampaignReward(session, campaignId, stageId, mode, claim);
        public Task<OfflineCampaignClearResult> RecordCampaignStageClear(ISession session, string campaignId, string stageId, string mode, int stars, string rank = null, bool claimFirstClearReward = true) => _delegate != null ? _delegate.RecordCampaignStageClear(session, campaignId, stageId, mode, stars, rank, claimFirstClearReward) : Router.RecordCampaignStageClear(session, campaignId, stageId, mode, stars, rank, claimFirstClearReward);
        public Task<bool> MarkTutorialMissionCompleted(ISession session, string missionId) => _delegate != null ? _delegate.MarkTutorialMissionCompleted(session, missionId) : Router.MarkTutorialMissionCompleted(session, missionId);
        public Task<List<RpcResourceQuantity>> MatchReward(ISession session, string matchId) => _delegate != null ? _delegate.MatchReward(session, matchId) : Router.MatchReward(session, matchId);
        public Task<IEnumerable<BattlePass>> GetBattlePasses(ISession session) => _delegate != null ? _delegate.GetBattlePasses(session) : Router.GetBattlePasses(session);
        public Task<MatchStats> GetMatchStats(ISession session) => _delegate != null ? _delegate.GetMatchStats(session) : Router.GetMatchStats(session);
        public Task ClaimArenaReward(ISession session, string indexReward) => _delegate != null ? _delegate.ClaimArenaReward(session, indexReward) : Router.ClaimArenaReward(session, indexReward);
        public Task<bool> UnlockBattlePassPremium(ISession session, string battlePassId, bool isPremiumPlus) => _delegate != null ? _delegate.UnlockBattlePassPremium(session, battlePassId, isPremiumPlus) : Router.UnlockBattlePassPremium(session, battlePassId, isPremiumPlus);
        public Task<bool> BuyBattlePassLevel(ISession session, string battlePassId, int numLevel) => _delegate != null ? _delegate.BuyBattlePassLevel(session, battlePassId, numLevel) : Router.BuyBattlePassLevel(session, battlePassId, numLevel);
        public Task<Dictionary<string, RpcAchievements>> ListHeroLevelAchievement(ISession session) => _delegate != null ? _delegate.ListHeroLevelAchievement(session) : Router.ListHeroLevelAchievement(session);
        public Task<IEnumerable<RpcClaimAchievement>> ClaimHeroLevelAchievement(ISession session, string heroLevelId) => _delegate != null ? _delegate.ClaimHeroLevelAchievement(session, heroLevelId) : Router.ClaimHeroLevelAchievement(session, heroLevelId);
        public Task<RpcResponseOpponentData> GetOpponentData2(ISession session, string userId) => _delegate != null ? _delegate.GetOpponentData2(session, userId) : Router.GetOpponentData2(session, userId);
        public Task<RpcResponseBetOpponentData> GetBetOpponentData(ISession session, string bettingMatchId) => _delegate != null ? _delegate.GetBetOpponentData(session, bettingMatchId) : Router.GetBetOpponentData(session, bettingMatchId);
        public Task<Tuple<BettingMatch, BettingPlace>> GetBettingMatch(ISession session) => _delegate != null ? _delegate.GetBettingMatch(session) : Router.GetBettingMatch(session);
        public Task<bool> PlaceBettingMatch(ISession session, string bettingMatchId, string betUserId) => _delegate != null ? _delegate.PlaceBettingMatch(session, bettingMatchId, betUserId) : Router.PlaceBettingMatch(session, bettingMatchId, betUserId);
        public Task<IEnumerable<RpcClaimAchievement>> ClaimBettingMatch(ISession session) => _delegate != null ? _delegate.ClaimBettingMatch(session) : Router.ClaimBettingMatch(session);
        public Task<bool> UnBlockFriend(ISession session, string userId) => _delegate != null ? _delegate.UnBlockFriend(session, userId) : Router.UnBlockFriend(session, userId);
        public Task<bool> ReportAbuse(ISession session, string content) => _delegate != null ? _delegate.ReportAbuse(session, content) : Router.ReportAbuse(session, content);
        public Task<IEnumerable<string>> TestApi(ISession session, string resourceId) => _delegate != null ? _delegate.TestApi(session, resourceId) : Router.TestApi(session, resourceId);
        public Task<bool> SkipProduceJob(ISession session, string userResourceId, string slot, string property, int quantity, int position, string resourceIdRequire, int amountRequire) => _delegate != null ? _delegate.SkipProduceJob(session, userResourceId, slot, property, quantity, position, resourceIdRequire, amountRequire) : Router.SkipProduceJob(session, userResourceId, slot, property, quantity, position, resourceIdRequire, amountRequire);
        public Task<bool> BuyItemIAP(ISession session, string store, string productId, string transactionId, string metaData) => _delegate != null ? _delegate.BuyItemIAP(session, store, productId, transactionId, metaData) : Router.BuyItemIAP(session, store, productId, transactionId, metaData);
        public Task<bool> ExchangeResource(ISession session, int quantityCrystal, string resourceId, int quantityExchange) => _delegate != null ? _delegate.ExchangeResource(session, quantityCrystal, resourceId, quantityExchange) : Router.ExchangeResource(session, quantityCrystal, resourceId, quantityExchange);
        public Task<bool> DevGrantResources(ISession session, IDictionary<string, int> grants, int addHeroXp = 0, int addWaveTickets = 0, int addLightFuel = 0) => _delegate != null ? _delegate.DevGrantResources(session, grants, addHeroXp, addWaveTickets, addLightFuel) : Router.DevGrantResources(session, grants, addHeroXp, addWaveTickets, addLightFuel);
        public Task<bool> DevGrantFullPack(ISession session) => _delegate != null ? _delegate.DevGrantFullPack(session) : Router.DevGrantFullPack(session);
        public Dictionary<string, int> DevGetResourceSnapshot(out int heroLevel, out int heroXp, out int heroNextXp, out int waveTickets, out int lightFuel) => _delegate != null ? _delegate.DevGetResourceSnapshot(out heroLevel, out heroXp, out heroNextXp, out waveTickets, out lightFuel) : Router.DevGetResourceSnapshot(out heroLevel, out heroXp, out heroNextXp, out waveTickets, out lightFuel);
    }
}
