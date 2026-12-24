using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HaremSeeker.Contracts
{
    /// <summary>
    /// Complete backend-agnostic RPC contract matching every public method on RpcClient.
    /// </summary>
    public interface IRpcClient
    {
        Action<Exception> ErrorHandler { get; set; }

        Task<bool> UpdateAccount(ISession session, string json);
        Task<RpcIds> GetIdsRandom(ISession session, int count);
        Task<object> GetOpponentData(ISession session, string userId);
        Task<bool> SendOtp(string email);
        Task<bool> SendOtpLink(string email);
        Task<bool> SendResetOtp(string email);
        Task<bool> VerifyResetOtp(string email, string otp, string password);
        Task<bool> DeleteAccount(ISession session);
        Task<bool> ChallengeMatch(ISession session, string matchId, string receiverId, string password = null);
        Task<bool> CancelChallengeMatch(ISession session, string matchId, string receiverId);
        Task<string> GetParameter(string key);
        Task<IEnumerable<RpcParameter>> GetParameters();
        Task<RpcServerInfo> GetServerInfo();
        Task<RpcAccountInfo> GetAccountInfo(ISession session);
        Task<RpcAccountStats> GetAccountStats(ISession session);
        Task<IEnumerable<RpcUserInfo>> GetUsersInfo(ISession session, string[] ids);
        Task<bool> UpdateAccountInfo(ISession session, string displayName, string avatarUrl, string avatarFrameUrl);
        Task<bool> ChangePassword(ISession session, string currentPassword, string password);
        Task<IEnumerable<RpcLeaderboard>> ListLeaderBoard(ISession session);
        Task<bool> DataLog(ISession session, object payload);
        Task<bool> RegisterTowerClimb(ISession session, object payload = null);
        Task<bool> StoreDataTowerClimb(ISession session, object payload = null);
        Task<bool> UpdateTowerClimb(ISession session, string opponentId);
        Task<RpcResponseClimb> ListTowerClimb(ISession session);
        Task<RpcResponseClimb> ListTowerClimbAroundUser(ISession session);
        Task<bool> ClaimDailyReward(ISession session);
        Task<IEnumerable<RpcDailyReward>> ListDailyReward(ISession session);
        Task<bool> UpdateWallet(ISession session, Dictionary<string, long> changeSet, Dictionary<string, object> metadata);
        Task<bool> UpdateXp(ISession session, string action, Dictionary<string, object> metadata);
        Task<IEnumerable<string>> ListUserBySearch(ISession session, string kw);
        Task<IEnumerable<string>> ListChannelByMode(ISession session, string roomName, int mode = 4);
        Task<bool> CreateRsMatchPlayed(ISession session, RsMatch rsMatch);
        Task<IEnumerable<RsMatch>> ListRsMatchPlayed(ISession session);
        Task<IEnumerable<RsMatch>> ListMatchHistory(ISession session, string gameMode);
        Task<IEnumerable<string>> ListRecentRsMatchPlayed(ISession session);
        Task<RpcMatch> CreateMatch(ISession session, object payload);
        Task<IEnumerable<RpcMatch>> ListMatch(ISession session, string query);
        Task<IEnumerable<RpcResource>> ListGameResource(ISession session, string category, string itemSets = "");
        Task<IEnumerable<RpcResourceShard>> ListResourceShard(ISession session, string category);
        Task<IEnumerable<RpcResource>> ListResource(ISession session, string category = "", string itemSets = "");
        Task<IEnumerable<RpcResource>> ListResourceOnMap(ISession session, IEnumerable<string> userResourceIds = null);
        Task<bool> AddResourceToMap(ISession session, string userResourceId, string slot, string property);
        Task<bool> DeleteResourceToMap(ISession session, string userResourceId, string slot);
        Task<bool> CollectResources(ISession session, string userResourceId, int position = 0);
        Task<bool> SellRune(ISession session, string[] userResourceIds, int quantity = 0);
        Task<RpcCastle> GetCastle(ISession session);
        Task<RpcHero> GetHero(ISession session);
        Task<bool> AddUnitToMap(ISession session, string userResourceId, string slot, string property, string unit);
        Task<bool> DeleteUnitToMap(ISession session, string userResourceId, string slot, string property, string unit);
        Task<RpcResourceOnTask> EstimateStat(ISession session, string userResourceId, string property, IEnumerable<string> units);
        Task<int> CountUserResource(ISession session, string resourceId);
        Task<bool> StartProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position, bool useInstant = false);
        Task<bool> StopProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position);
        Task<IEnumerable<string>> CardGacha(ISession session, int quantity = 1);
        Task<IEnumerable<string>> BlueprintGacha(ISession session, int quantity = 1);
        Task<IEnumerable<string>> BuildingGacha(ISession session, string resourceId);
        Task<bool> MergeBuilding(ISession session, string srcUserResourceId, string destUserResourceId);
        Task<int> UpgradeUnitLevel(ISession session, string userResourceId);
        Task<int> UpgradeGearLevel(ISession session, string userResourceId, string gearId);
        Task<IEnumerable<RpcGearLevel>> ListGearLevel(ISession session, string opponentId);
        Task<Dictionary<string, RpcCards>> ListResourceOnUnit(ISession session, string[] unitResourceIds);
        Task<bool> AddResourceToUnit(ISession session, string unitResourceId, string cardResourceId);
        Task<bool> DeleteResourceToUnit(ISession session, string unitResourceId, string cardResourceId);
        Task<Tuple<RpcWaveDefense, RpcWaveDefense>> GetWaveDefenseDaily(ISession session);
        Task<Dictionary<string, int>> WaveDefenseReward(ISession session, int totalWave);
        Task<bool> UseWaveDefense(ISession session, string waveType = "wave_defense");
        Task<IEnumerable<string>> WaveDefenseTicket(ISession session, string waveType = "wave_defense");
        Task<bool> UseLightFuel(ISession session);
        Task<IEnumerable<string>> LightFuelTicket(ISession session);
        Task<Dictionary<string, RpcAchievements>> ListAchievement(ISession session, string achievementId = "", string category = "");
        Task<IEnumerable<RpcClaimAchievement>> ClaimAchievement(ISession session, string achievementId);
        Task<Dictionary<int, RpcGearUpgrade>> GetGearConfig(ISession session);
        Task<bool> AddChallenge(ISession session, string achievementId);
        Task<bool> DeleteChallenge(ISession session, string achievementId);
        Task<RpcRoguelike> GetRoguelikeMap(ISession session, string roguelikeId);
        Task<bool> UpdateRoguelikeMap(ISession session, string roguelikeId, string metaData);
        Task<List<RpcResourceQuantity>> RoguelikeLootReward(ISession session, int mapModifier);
        Task<List<RpcResourceQuantity>> RoguelikeReward(ISession session, int lightFuel, float mapModifier);
        Task<OfflineRoguelikeClaimResult> ClaimRoguelikeNodeReward(ISession session, string roguelikeId, string nodeId, string rewardType, string rewardId = null, int amount = 0, List<RpcResourceQuantity> resourceRewards = null, string updatedMetaData = null);
        Task<OfflineRoguelikeClaimResult> ClaimRoguelikeRunReward(ISession session, string roguelikeId, int lightFuel, float mapModifier, bool isVictory = true);
        Task<Dictionary<string, int>> CampaignReward(ISession session, string campaignId, string stageId, string mode, bool claim = true);
        Task<OfflineCampaignClearResult> RecordCampaignStageClear(ISession session, string campaignId, string stageId, string mode, int stars, string rank = null, bool claimFirstClearReward = true);
        Task<bool> MarkTutorialMissionCompleted(ISession session, string missionId);
        Task<List<RpcResourceQuantity>> MatchReward(ISession session, string matchId);
        Task<IEnumerable<BattlePass>> GetBattlePasses(ISession session);
        Task<MatchStats> GetMatchStats(ISession session);
        Task ClaimArenaReward(ISession session, string indexReward);
        Task<bool> UnlockBattlePassPremium(ISession session, string battlePassId, bool isPremiumPlus);
        Task<bool> BuyBattlePassLevel(ISession session, string battlePassId, int numLevel);
        Task<Dictionary<string, RpcAchievements>> ListHeroLevelAchievement(ISession session);
        Task<IEnumerable<RpcClaimAchievement>> ClaimHeroLevelAchievement(ISession session, string heroLevelId);
        Task<RpcResponseOpponentData> GetOpponentData2(ISession session, string userId);
        Task<RpcResponseBetOpponentData> GetBetOpponentData(ISession session, string bettingMatchId);
        Task<Tuple<BettingMatch, BettingPlace>> GetBettingMatch(ISession session);
        Task<bool> PlaceBettingMatch(ISession session, string bettingMatchId, string betUserId);
        Task<IEnumerable<RpcClaimAchievement>> ClaimBettingMatch(ISession session);
        Task<bool> UnBlockFriend(ISession session, string userId);
        Task<bool> ReportAbuse(ISession session, string content);
        Task<IEnumerable<string>> TestApi(ISession session, string resourceId);
        Task<bool> SkipProduceJob(ISession session, string userResourceId, string slot, string property, int quantity, int position, string resourceIdRequire, int amountRequire);
        Task<bool> BuyItemIAP(ISession session, string store, string productId, string transactionId, string metaData);
        Task<bool> ExchangeResource(ISession session, int quantityCrystal, string resourceId, int quantityExchange);
        Task<bool> DevGrantResources(ISession session, IDictionary<string, int> grants, int addHeroXp = 0, int addWaveTickets = 0, int addLightFuel = 0);
        Task<bool> DevGrantFullPack(ISession session);
        Dictionary<string, int> DevGetResourceSnapshot(out int heroLevel, out int heroXp, out int heroNextXp, out int waveTickets, out int lightFuel);
    }
}
