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

        public Action<Exception> ErrorHandler
        {
            get => handleErrorAction == null ? null : e => handleErrorAction(e);
            set => handleErrorAction = value == null ? null : new RpcClientErrorDelegate(value);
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
        {
            Router = router ?? new OfflineRpcRouter(OfflineStorageRepository.Default);
        }

        public Task<bool> UpdateAccount(ISession session, string json) => Router.UpdateAccount(session, json);
        public Task<RpcIds> GetIdsRandom(ISession session, int count) => Router.GetIdsRandom(session, count);
        public Task<object> GetOpponentData(ISession session, string userId) => Router.GetOpponentData(session, userId);
        public Task<bool> SendOtp(string email) => Router.SendOtp(email);
        public Task<bool> SendOtpLink(string email) => Router.SendOtpLink(email);
        public Task<bool> SendResetOtp(string email) => Router.SendResetOtp(email);
        public Task<bool> VerifyResetOtp(string email, string otp, string password) => Router.VerifyResetOtp(email, otp, password);
        public Task<bool> DeleteAccount(ISession session) => Router.DeleteAccount(session);
        public Task<bool> ChallengeMatch(ISession session, string matchId, string receiverId, string password = null) => Router.ChallengeMatch(session, matchId, receiverId, password);
        public Task<bool> CancelChallengeMatch(ISession session, string matchId, string receiverId) => Router.CancelChallengeMatch(session, matchId, receiverId);
        public Task<string> GetParameter(string key) => Router.GetParameter(key);
        public Task<IEnumerable<RpcParameter>> GetParameters() => Router.GetParameters();
        public Task<RpcServerInfo> GetServerInfo() => Router.GetServerInfo();
        public Task<RpcAccountInfo> GetAccountInfo(ISession session) => Router.GetAccountInfo(session);
        public Task<RpcAccountStats> GetAccountStats(ISession session) => Router.GetAccountStats(session);
        public Task<IEnumerable<RpcUserInfo>> GetUsersInfo(ISession session, string[] ids) => Router.GetUsersInfo(session, ids);
        public Task<bool> UpdateAccountInfo(ISession session, string displayName, string avatarUrl, string avatarFrameUrl) => Router.UpdateAccountInfo(session, displayName, avatarUrl, avatarFrameUrl);
        public Task<bool> ChangePassword(ISession session, string currentPassword, string password) => Router.ChangePassword(session, currentPassword, password);
        public Task<IEnumerable<RpcLeaderboard>> ListLeaderBoard(ISession session) => Router.ListLeaderBoard(session);
        public Task<bool> DataLog(ISession session, object payload) => Router.DataLog(session, payload);
        public Task<bool> RegisterTowerClimb(ISession session, object payload = null) => Router.RegisterTowerClimb(session, payload);
        public Task<bool> StoreDataTowerClimb(ISession session, object payload = null) => Router.StoreDataTowerClimb(session, payload);
        public Task<bool> UpdateTowerClimb(ISession session, string opponentId) => Router.UpdateTowerClimb(session, opponentId);
        public Task<RpcResponseClimb> ListTowerClimb(ISession session) => Router.ListTowerClimb(session);
        public Task<RpcResponseClimb> ListTowerClimbAroundUser(ISession session) => Router.ListTowerClimbAroundUser(session);
        public Task<bool> ClaimDailyReward(ISession session) => Router.ClaimDailyReward(session);
        public Task<IEnumerable<RpcDailyReward>> ListDailyReward(ISession session) => Router.ListDailyReward(session);
        public Task<bool> UpdateWallet(ISession session, Dictionary<string, long> changeSet, Dictionary<string, object> metadata) => Router.UpdateWallet(session, changeSet, metadata);
        public Task<bool> UpdateXp(ISession session, string action, Dictionary<string, object> metadata) => Router.UpdateXp(session, action, metadata);
        public Task<IEnumerable<string>> ListUserBySearch(ISession session, string kw) => Router.ListUserBySearch(session, kw);
        public Task<IEnumerable<string>> ListChannelByMode(ISession session, string roomName, int mode = 4) => Router.ListChannelByMode(session, roomName, mode);
        public Task<bool> CreateRsMatchPlayed(ISession session, RsMatch rsMatch) => Router.CreateRsMatchPlayed(session, rsMatch);
        public Task<IEnumerable<RsMatch>> ListRsMatchPlayed(ISession session) => Router.ListRsMatchPlayed(session);
        public Task<IEnumerable<RsMatch>> ListMatchHistory(ISession session, string gameMode) => Router.ListMatchHistory(session, gameMode);
        public Task<IEnumerable<string>> ListRecentRsMatchPlayed(ISession session) => Router.ListRecentRsMatchPlayed(session);
        public Task<RpcMatch> CreateMatch(ISession session, object payload) => Router.CreateMatch(session, payload);
        public Task<IEnumerable<RpcMatch>> ListMatch(ISession session, string query) => Router.ListMatch(session, query);
        public Task<IEnumerable<RpcResource>> ListGameResource(ISession session, string category, string itemSets = "") => Router.ListGameResource(session, category, itemSets);
        public Task<IEnumerable<RpcResourceShard>> ListResourceShard(ISession session, string category) => Router.ListResourceShard(session, category);
        public Task<IEnumerable<RpcResource>> ListResource(ISession session, string category = "", string itemSets = "") => Router.ListResource(session, category, itemSets);
        public Task<IEnumerable<RpcResource>> ListResourceOnMap(ISession session, IEnumerable<string> userResourceIds = null) => Router.ListResourceOnMap(session, userResourceIds);
        public Task<bool> AddResourceToMap(ISession session, string userResourceId, string slot, string property) => Router.AddResourceToMap(session, userResourceId, slot, property);
        public Task<bool> DeleteResourceToMap(ISession session, string userResourceId, string slot) => Router.DeleteResourceToMap(session, userResourceId, slot);
        public Task<bool> CollectResources(ISession session, string userResourceId, int position = 0) => Router.CollectResources(session, userResourceId, position);
        public Task<bool> SellRune(ISession session, string[] userResourceIds, int quantity = 0) => Router.SellRune(session, userResourceIds, quantity);
        public Task<RpcCastle> GetCastle(ISession session) => Router.GetCastle(session);
        public Task<RpcHero> GetHero(ISession session) => Router.GetHero(session);
        public Task<bool> AddUnitToMap(ISession session, string userResourceId, string slot, string property, string unit) => Router.AddUnitToMap(session, userResourceId, slot, property, unit);
        public Task<bool> DeleteUnitToMap(ISession session, string userResourceId, string slot, string property, string unit) => Router.DeleteUnitToMap(session, userResourceId, slot, property, unit);
        public Task<RpcResourceOnTask> EstimateStat(ISession session, string userResourceId, string property, IEnumerable<string> units) => Router.EstimateStat(session, userResourceId, property, units);
        public Task<int> CountUserResource(ISession session, string resourceId) => Router.CountUserResource(session, resourceId);
        public Task<bool> StartProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position, bool useInstant = false) => Router.StartProduceToMap(session, userResourceId, slot, property, quantity, position, useInstant);
        public Task<bool> StopProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position) => Router.StopProduceToMap(session, userResourceId, slot, property, quantity, position);
        public Task<IEnumerable<string>> CardGacha(ISession session, int quantity = 1) => Router.CardGacha(session, quantity);
        public Task<IEnumerable<string>> BlueprintGacha(ISession session, int quantity = 1) => Router.BlueprintGacha(session, quantity);
        public Task<IEnumerable<string>> BuildingGacha(ISession session, string resourceId) => Router.BuildingGacha(session, resourceId);
        public Task<bool> MergeBuilding(ISession session, string srcUserResourceId, string destUserResourceId) => Router.MergeBuilding(session, srcUserResourceId, destUserResourceId);
        public Task<int> UpgradeUnitLevel(ISession session, string userResourceId) => Router.UpgradeUnitLevel(session, userResourceId);
        public Task<int> UpgradeGearLevel(ISession session, string userResourceId, string gearId) => Router.UpgradeGearLevel(session, userResourceId, gearId);
        public Task<IEnumerable<RpcGearLevel>> ListGearLevel(ISession session, string opponentId) => Router.ListGearLevel(session, opponentId);
        public Task<Dictionary<string, RpcCards>> ListResourceOnUnit(ISession session, string[] unitResourceIds) => Router.ListResourceOnUnit(session, unitResourceIds);
        public Task<bool> AddResourceToUnit(ISession session, string unitResourceId, string cardResourceId) => Router.AddResourceToUnit(session, unitResourceId, cardResourceId);
        public Task<bool> DeleteResourceToUnit(ISession session, string unitResourceId, string cardResourceId) => Router.DeleteResourceToUnit(session, unitResourceId, cardResourceId);
        public Task<Tuple<RpcWaveDefense, RpcWaveDefense>> GetWaveDefenseDaily(ISession session) => Router.GetWaveDefenseDaily(session);
        public Task<Dictionary<string, int>> WaveDefenseReward(ISession session, int totalWave) => Router.WaveDefenseReward(session, totalWave);
        public Task<bool> UseWaveDefense(ISession session, string waveType = "wave_defense") => Router.UseWaveDefense(session, waveType);
        public Task<IEnumerable<string>> WaveDefenseTicket(ISession session, string waveType = "wave_defense") => Router.WaveDefenseTicket(session, waveType);
        public Task<bool> UseLightFuel(ISession session) => Router.UseLightFuel(session);
        public Task<IEnumerable<string>> LightFuelTicket(ISession session) => Router.LightFuelTicket(session);
        public Task<Dictionary<string, RpcAchievements>> ListAchievement(ISession session, string achievementId = "", string category = "") => Router.ListAchievement(session, achievementId, category);
        public Task<IEnumerable<RpcClaimAchievement>> ClaimAchievement(ISession session, string achievementId) => Router.ClaimAchievement(session, achievementId);
        public Task<Dictionary<int, RpcGearUpgrade>> GetGearConfig(ISession session) => Router.GetGearConfig(session);
        public Task<bool> AddChallenge(ISession session, string achievementId) => Router.AddChallenge(session, achievementId);
        public Task<bool> DeleteChallenge(ISession session, string achievementId) => Router.DeleteChallenge(session, achievementId);
        public Task<RpcRoguelike> GetRoguelikeMap(ISession session, string roguelikeId) => Router.GetRoguelikeMap(session, roguelikeId);
        public Task<bool> UpdateRoguelikeMap(ISession session, string roguelikeId, string metaData) => Router.UpdateRoguelikeMap(session, roguelikeId, metaData);
        public Task<List<RpcResourceQuantity>> RoguelikeLootReward(ISession session, int mapModifier) => Router.RoguelikeLootReward(session, mapModifier);
        public Task<List<RpcResourceQuantity>> RoguelikeReward(ISession session, int lightFuel, float mapModifier) => Router.RoguelikeReward(session, lightFuel, mapModifier);
        public Task<Dictionary<string, int>> CampaignReward(ISession session, string campaignId, string stageId, string mode, bool claim = true) => Router.CampaignReward(session, campaignId, stageId, mode, claim);
        public Task<List<RpcResourceQuantity>> MatchReward(ISession session, string matchId) => Router.MatchReward(session, matchId);
        public Task<IEnumerable<BattlePass>> GetBattlePasses(ISession session) => Router.GetBattlePasses(session);
        public Task<MatchStats> GetMatchStats(ISession session) => Router.GetMatchStats(session);
        public Task ClaimArenaReward(ISession session, string indexReward) => Router.ClaimArenaReward(session, indexReward);
        public Task<bool> UnlockBattlePassPremium(ISession session, string battlePassId, bool isPremiumPlus) => Router.UnlockBattlePassPremium(session, battlePassId, isPremiumPlus);
        public Task<bool> BuyBattlePassLevel(ISession session, string battlePassId, int numLevel) => Router.BuyBattlePassLevel(session, battlePassId, numLevel);
        public Task<Dictionary<string, RpcAchievements>> ListHeroLevelAchievement(ISession session) => Router.ListHeroLevelAchievement(session);
        public Task<IEnumerable<RpcClaimAchievement>> ClaimHeroLevelAchievement(ISession session, string heroLevelId) => Router.ClaimHeroLevelAchievement(session, heroLevelId);
        public Task<RpcResponseOpponentData> GetOpponentData2(ISession session, string userId) => Router.GetOpponentData2(session, userId);
        public Task<RpcResponseBetOpponentData> GetBetOpponentData(ISession session, string bettingMatchId) => Router.GetBetOpponentData(session, bettingMatchId);
        public Task<Tuple<BettingMatch, BettingPlace>> GetBettingMatch(ISession session) => Router.GetBettingMatch(session);
        public Task<bool> PlaceBettingMatch(ISession session, string bettingMatchId, string betUserId) => Router.PlaceBettingMatch(session, bettingMatchId, betUserId);
        public Task<IEnumerable<RpcClaimAchievement>> ClaimBettingMatch(ISession session) => Router.ClaimBettingMatch(session);
        public Task<bool> UnBlockFriend(ISession session, string userId) => Router.UnBlockFriend(session, userId);
        public Task<bool> ReportAbuse(ISession session, string content) => Router.ReportAbuse(session, content);
        public Task<IEnumerable<string>> TestApi(ISession session, string resourceId) => Router.TestApi(session, resourceId);
        public Task<bool> SkipProduceJob(ISession session, string userResourceId, string slot, string property, int quantity, int position, string resourceIdRequire, int amountRequire) => Router.SkipProduceJob(session, userResourceId, slot, property, quantity, position, resourceIdRequire, amountRequire);
        public Task<bool> BuyItemIAP(ISession session, string store, string productId, string transactionId, string metaData) => Router.BuyItemIAP(session, store, productId, transactionId, metaData);
        public Task<bool> ExchangeResource(ISession session, int quantityCrystal, string resourceId, int quantityExchange) => Router.ExchangeResource(session, quantityCrystal, resourceId, quantityExchange);
        public Task<bool> DevGrantResources(ISession session, IDictionary<string, int> grants, int addHeroXp = 0, int addWaveTickets = 0, int addLightFuel = 0) => Router.DevGrantResources(session, grants, addHeroXp, addWaveTickets, addLightFuel);
        public Task<bool> DevGrantFullPack(ISession session) => Router.DevGrantFullPack(session);
    }
}
