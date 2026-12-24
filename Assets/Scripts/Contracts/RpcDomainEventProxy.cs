using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HaremSeeker.Core.State;

namespace HaremSeeker.Contracts
{
    /// <summary>
    /// Decorator over any IRpcClient (Offline or Remote) that tracks in-flight mutating RPCs
    /// and emits domain-change notifications once per completed mutation.
    /// </summary>
    public sealed class RpcDomainEventProxy : IRpcClient
    {
        private readonly IRpcClient _inner;
        private readonly Action<string, string> _notifyDomain;
        private readonly ConcurrentDictionary<string, int> _inFlightMutations =
            new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

        private int _inFlightMutationCount;

        public RpcDomainEventProxy(IRpcClient inner, Action<string, string> notifyDomain = null)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _notifyDomain = notifyDomain;
        }

        public Action<Exception> ErrorHandler
        {
            get => _inner.ErrorHandler;
            set => _inner.ErrorHandler = value;
        }

        public int InFlightMutationCount => Math.Max(0, Volatile.Read(ref _inFlightMutationCount));

        public bool IsRpcInFlight(string rpcName)
        {
            if (string.IsNullOrEmpty(rpcName))
            {
                return false;
            }

            return _inFlightMutations.TryGetValue(rpcName, out var count) && count > 0;
        }

        private void BeginMutation(string rpcName)
        {
            _inFlightMutations.AddOrUpdate(rpcName, 1, (_, current) => current + 1);
            Interlocked.Increment(ref _inFlightMutationCount);
        }

        private void EndMutation(string rpcName)
        {
            _inFlightMutations.AddOrUpdate(rpcName, 0, (_, current) => current > 1 ? current - 1 : 0);
            Interlocked.Decrement(ref _inFlightMutationCount);
        }

        private void Notify(string domain, string reason)
        {
            try
            {
                if (_notifyDomain != null)
                {
                    _notifyDomain(domain, reason);
                }
                else
                {
                    GameStateManager.Instance?.NotifyDomainChanged(domain, reason);
                }
            }
            catch
            {
                // State notifications must never break an RPC call.
            }
        }

        private async Task<T> ExecuteMutatingAsync<T>(string rpcName, Func<Task<T>> call, Action<T> onCompleted)
        {
            BeginMutation(rpcName);
            try
            {
                var result = await call();
                onCompleted?.Invoke(result);
                return result;
            }
            finally
            {
                EndMutation(rpcName);
            }
        }

        private static bool HasAny<T>(IEnumerable<T> items)
        {
            if (items == null)
            {
                return false;
            }

            if (items is ICollection<T> collection)
            {
                return collection.Count > 0;
            }

            using (var enumerator = items.GetEnumerator())
            {
                return enumerator.MoveNext();
            }
        }

        public Task<bool> UpdateAccount(ISession session, string json) => _inner.UpdateAccount(session, json);
        public Task<RpcIds> GetIdsRandom(ISession session, int count) => _inner.GetIdsRandom(session, count);
        public Task<object> GetOpponentData(ISession session, string userId) => _inner.GetOpponentData(session, userId);
        public Task<bool> SendOtp(string email) => _inner.SendOtp(email);
        public Task<bool> SendOtpLink(string email) => _inner.SendOtpLink(email);
        public Task<bool> SendResetOtp(string email) => _inner.SendResetOtp(email);
        public Task<bool> VerifyResetOtp(string email, string otp, string password) => _inner.VerifyResetOtp(email, otp, password);
        public Task<bool> DeleteAccount(ISession session) => _inner.DeleteAccount(session);
        public Task<bool> ChallengeMatch(ISession session, string matchId, string receiverId, string password = null) => _inner.ChallengeMatch(session, matchId, receiverId, password);
        public Task<bool> CancelChallengeMatch(ISession session, string matchId, string receiverId) => _inner.CancelChallengeMatch(session, matchId, receiverId);
        public Task<string> GetParameter(string key) => _inner.GetParameter(key);
        public Task<IEnumerable<RpcParameter>> GetParameters() => _inner.GetParameters();
        public Task<RpcServerInfo> GetServerInfo() => _inner.GetServerInfo();
        public Task<RpcAccountInfo> GetAccountInfo(ISession session) => _inner.GetAccountInfo(session);
        public Task<RpcAccountStats> GetAccountStats(ISession session) => _inner.GetAccountStats(session);
        public Task<IEnumerable<RpcUserInfo>> GetUsersInfo(ISession session, string[] ids) => _inner.GetUsersInfo(session, ids);

        public Task<bool> UpdateAccountInfo(ISession session, string displayName, string avatarUrl, string avatarFrameUrl) =>
            ExecuteMutatingAsync(
                nameof(UpdateAccountInfo),
                () => _inner.UpdateAccountInfo(session, displayName, avatarUrl, avatarFrameUrl),
                result => { if (result) Notify("profile", nameof(UpdateAccountInfo)); });

        public Task<bool> ChangePassword(ISession session, string currentPassword, string password) => _inner.ChangePassword(session, currentPassword, password);
        public Task<IEnumerable<RpcLeaderboard>> ListLeaderBoard(ISession session) => _inner.ListLeaderBoard(session);
        public Task<bool> DataLog(ISession session, object payload) => _inner.DataLog(session, payload);

        public Task<bool> RegisterTowerClimb(ISession session, object payload = null) =>
            ExecuteMutatingAsync(
                nameof(RegisterTowerClimb),
                () => _inner.RegisterTowerClimb(session, payload),
                result => { if (result) Notify("tower", nameof(RegisterTowerClimb)); });

        public Task<bool> StoreDataTowerClimb(ISession session, object payload = null) =>
            ExecuteMutatingAsync(
                nameof(StoreDataTowerClimb),
                () => _inner.StoreDataTowerClimb(session, payload),
                result => { if (result) Notify("tower", nameof(RegisterTowerClimb)); });

        public Task<bool> UpdateTowerClimb(ISession session, string opponentId) =>
            ExecuteMutatingAsync(
                nameof(UpdateTowerClimb),
                () => _inner.UpdateTowerClimb(session, opponentId),
                result => { if (result) Notify("tower", nameof(UpdateTowerClimb)); });

        public Task<RpcResponseClimb> ListTowerClimb(ISession session) => _inner.ListTowerClimb(session);
        public Task<RpcResponseClimb> ListTowerClimbAroundUser(ISession session) => _inner.ListTowerClimbAroundUser(session);

        public Task<bool> ClaimDailyReward(ISession session) =>
            ExecuteMutatingAsync(
                nameof(ClaimDailyReward),
                () => _inner.ClaimDailyReward(session),
                result => { if (result) Notify("daily_reward", nameof(ClaimDailyReward)); });

        public Task<IEnumerable<RpcDailyReward>> ListDailyReward(ISession session) => _inner.ListDailyReward(session);
        public Task<bool> UpdateWallet(ISession session, Dictionary<string, long> changeSet, Dictionary<string, object> metadata) => _inner.UpdateWallet(session, changeSet, metadata);
        public Task<bool> UpdateXp(ISession session, string action, Dictionary<string, object> metadata) => _inner.UpdateXp(session, action, metadata);
        public Task<IEnumerable<string>> ListUserBySearch(ISession session, string kw) => _inner.ListUserBySearch(session, kw);
        public Task<IEnumerable<string>> ListChannelByMode(ISession session, string roomName, int mode = 4) => _inner.ListChannelByMode(session, roomName, mode);
        public Task<bool> CreateRsMatchPlayed(ISession session, RsMatch rsMatch) => _inner.CreateRsMatchPlayed(session, rsMatch);
        public Task<IEnumerable<RsMatch>> ListRsMatchPlayed(ISession session) => _inner.ListRsMatchPlayed(session);
        public Task<IEnumerable<RsMatch>> ListMatchHistory(ISession session, string gameMode) => _inner.ListMatchHistory(session, gameMode);
        public Task<IEnumerable<string>> ListRecentRsMatchPlayed(ISession session) => _inner.ListRecentRsMatchPlayed(session);
        public Task<RpcMatch> CreateMatch(ISession session, object payload) => _inner.CreateMatch(session, payload);
        public Task<IEnumerable<RpcMatch>> ListMatch(ISession session, string query) => _inner.ListMatch(session, query);
        public Task<IEnumerable<RpcResource>> ListGameResource(ISession session, string category, string itemSets = "") => _inner.ListGameResource(session, category, itemSets);
        public Task<IEnumerable<RpcResourceShard>> ListResourceShard(ISession session, string category) => _inner.ListResourceShard(session, category);
        public Task<IEnumerable<RpcResource>> ListResource(ISession session, string category = "", string itemSets = "") => _inner.ListResource(session, category, itemSets);
        public Task<IEnumerable<RpcResource>> ListResourceOnMap(ISession session, IEnumerable<string> userResourceIds = null) => _inner.ListResourceOnMap(session, userResourceIds);

        public Task<bool> AddResourceToMap(ISession session, string userResourceId, string slot, string property) =>
            ExecuteMutatingAsync(
                nameof(AddResourceToMap),
                () => _inner.AddResourceToMap(session, userResourceId, slot, property),
                result => { if (result) Notify("base", nameof(AddResourceToMap)); });

        public Task<bool> DeleteResourceToMap(ISession session, string userResourceId, string slot) =>
            ExecuteMutatingAsync(
                nameof(DeleteResourceToMap),
                () => _inner.DeleteResourceToMap(session, userResourceId, slot),
                result => { if (result) Notify("base", nameof(DeleteResourceToMap)); });

        public Task<bool> CollectResources(ISession session, string userResourceId, int position = 0) =>
            ExecuteMutatingAsync(
                nameof(CollectResources),
                () => _inner.CollectResources(session, userResourceId, position),
                result => { if (result) Notify("base", nameof(CollectResources)); });

        public Task<bool> SellRune(ISession session, string[] userResourceIds, int quantity = 0) =>
            ExecuteMutatingAsync(
                nameof(SellRune),
                () => _inner.SellRune(session, userResourceIds, quantity),
                result => { if (result) Notify("roster", nameof(SellRune)); });

        public Task<RpcCastle> GetCastle(ISession session) => _inner.GetCastle(session);
        public Task<RpcHero> GetHero(ISession session) => _inner.GetHero(session);

        public Task<bool> AddUnitToMap(ISession session, string userResourceId, string slot, string property, string unit) =>
            ExecuteMutatingAsync(
                nameof(AddUnitToMap),
                () => _inner.AddUnitToMap(session, userResourceId, slot, property, unit),
                result => { if (result) Notify("base", nameof(AddUnitToMap)); });

        public Task<bool> DeleteUnitToMap(ISession session, string userResourceId, string slot, string property, string unit) =>
            ExecuteMutatingAsync(
                nameof(DeleteUnitToMap),
                () => _inner.DeleteUnitToMap(session, userResourceId, slot, property, unit),
                result => { if (result) Notify("base", nameof(DeleteUnitToMap)); });

        public Task<RpcResourceOnTask> EstimateStat(ISession session, string userResourceId, string property, IEnumerable<string> units) => _inner.EstimateStat(session, userResourceId, property, units);
        public Task<int> CountUserResource(ISession session, string resourceId) => _inner.CountUserResource(session, resourceId);

        public Task<bool> StartProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position, bool useInstant = false) =>
            ExecuteMutatingAsync(
                nameof(StartProduceToMap),
                () => _inner.StartProduceToMap(session, userResourceId, slot, property, quantity, position, useInstant),
                result => { if (result) Notify("base", nameof(StartProduceToMap)); });

        public Task<bool> StopProduceToMap(ISession session, string userResourceId, string slot, string property, int quantity, int position) =>
            ExecuteMutatingAsync(
                nameof(StopProduceToMap),
                () => _inner.StopProduceToMap(session, userResourceId, slot, property, quantity, position),
                result => { if (result) Notify("base", nameof(StopProduceToMap)); });

        public Task<IEnumerable<string>> CardGacha(ISession session, int quantity = 1) =>
            ExecuteMutatingAsync(
                nameof(CardGacha),
                () => _inner.CardGacha(session, quantity),
                _ => Notify("roster", nameof(CardGacha)));

        public Task<IEnumerable<string>> BlueprintGacha(ISession session, int quantity = 1) =>
            ExecuteMutatingAsync(
                nameof(BlueprintGacha),
                () => _inner.BlueprintGacha(session, quantity),
                _ => Notify("roster", nameof(BlueprintGacha)));

        public Task<IEnumerable<string>> BuildingGacha(ISession session, string resourceId) =>
            ExecuteMutatingAsync(
                nameof(BuildingGacha),
                () => _inner.BuildingGacha(session, resourceId),
                _ => Notify("roster", nameof(BuildingGacha)));

        public Task<bool> MergeBuilding(ISession session, string srcUserResourceId, string destUserResourceId) =>
            ExecuteMutatingAsync(
                nameof(MergeBuilding),
                () => _inner.MergeBuilding(session, srcUserResourceId, destUserResourceId),
                result => { if (result) Notify("base", nameof(MergeBuilding)); });

        public Task<int> UpgradeUnitLevel(ISession session, string userResourceId) =>
            ExecuteMutatingAsync(
                nameof(UpgradeUnitLevel),
                () => _inner.UpgradeUnitLevel(session, userResourceId),
                _ => Notify("roster", nameof(UpgradeUnitLevel)));

        public Task<int> UpgradeGearLevel(ISession session, string userResourceId, string gearId) =>
            ExecuteMutatingAsync(
                nameof(UpgradeGearLevel),
                () => _inner.UpgradeGearLevel(session, userResourceId, gearId),
                _ => Notify("roster", nameof(UpgradeGearLevel)));

        public Task<IEnumerable<RpcGearLevel>> ListGearLevel(ISession session, string opponentId) => _inner.ListGearLevel(session, opponentId);
        public Task<Dictionary<string, RpcCards>> ListResourceOnUnit(ISession session, string[] unitResourceIds) => _inner.ListResourceOnUnit(session, unitResourceIds);

        public Task<bool> AddResourceToUnit(ISession session, string unitResourceId, string cardResourceId) =>
            ExecuteMutatingAsync(
                nameof(AddResourceToUnit),
                () => _inner.AddResourceToUnit(session, unitResourceId, cardResourceId),
                result => { if (result) Notify("roster", nameof(AddResourceToUnit)); });

        public Task<bool> DeleteResourceToUnit(ISession session, string unitResourceId, string cardResourceId) =>
            ExecuteMutatingAsync(
                nameof(DeleteResourceToUnit),
                () => _inner.DeleteResourceToUnit(session, unitResourceId, cardResourceId),
                result => { if (result) Notify("roster", nameof(DeleteResourceToUnit)); });

        public Task<Tuple<RpcWaveDefense, RpcWaveDefense>> GetWaveDefenseDaily(ISession session) => _inner.GetWaveDefenseDaily(session);

        public Task<Dictionary<string, int>> WaveDefenseReward(ISession session, int totalWave) =>
            ExecuteMutatingAsync(
                nameof(WaveDefenseReward),
                () => _inner.WaveDefenseReward(session, totalWave),
                _ => Notify("wavedefense", nameof(WaveDefenseReward)));

        public Task<bool> UseWaveDefense(ISession session, string waveType = "wave_defense") =>
            ExecuteMutatingAsync(
                nameof(UseWaveDefense),
                () => _inner.UseWaveDefense(session, waveType),
                result => { if (result) Notify("wavedefense", nameof(UseWaveDefense)); });

        public Task<IEnumerable<string>> WaveDefenseTicket(ISession session, string waveType = "wave_defense") =>
            ExecuteMutatingAsync(
                nameof(WaveDefenseTicket),
                () => _inner.WaveDefenseTicket(session, waveType),
                _ => Notify("wavedefense", nameof(WaveDefenseTicket)));

        public Task<bool> UseLightFuel(ISession session) =>
            ExecuteMutatingAsync(
                nameof(UseLightFuel),
                () => _inner.UseLightFuel(session),
                result => { if (result) Notify("wavedefense", nameof(UseWaveDefense)); });

        public Task<IEnumerable<string>> LightFuelTicket(ISession session) =>
            ExecuteMutatingAsync(
                nameof(LightFuelTicket),
                () => _inner.LightFuelTicket(session),
                _ => Notify("wavedefense", nameof(WaveDefenseTicket)));

        public Task<Dictionary<string, RpcAchievements>> ListAchievement(ISession session, string achievementId = "", string category = "") => _inner.ListAchievement(session, achievementId, category);

        public Task<IEnumerable<RpcClaimAchievement>> ClaimAchievement(ISession session, string achievementId) =>
            ExecuteMutatingAsync(
                nameof(ClaimAchievement),
                () => _inner.ClaimAchievement(session, achievementId),
                result => { if (HasAny(result)) Notify("quest", nameof(ClaimAchievement)); });

        public Task<Dictionary<int, RpcGearUpgrade>> GetGearConfig(ISession session) => _inner.GetGearConfig(session);

        public Task<bool> AddChallenge(ISession session, string achievementId) =>
            ExecuteMutatingAsync(
                nameof(AddChallenge),
                () => _inner.AddChallenge(session, achievementId),
                result => { if (result) Notify("quest", nameof(AddChallenge)); });

        public Task<bool> DeleteChallenge(ISession session, string achievementId) =>
            ExecuteMutatingAsync(
                nameof(DeleteChallenge),
                () => _inner.DeleteChallenge(session, achievementId),
                result => { if (result) Notify("quest", nameof(DeleteChallenge)); });

        public Task<RpcRoguelike> GetRoguelikeMap(ISession session, string roguelikeId) =>
            ExecuteMutatingAsync(
                nameof(GetRoguelikeMap),
                () => _inner.GetRoguelikeMap(session, roguelikeId),
                _ => Notify("roguelike", nameof(GetRoguelikeMap)));

        public Task<bool> UpdateRoguelikeMap(ISession session, string roguelikeId, string metaData) =>
            ExecuteMutatingAsync(
                nameof(UpdateRoguelikeMap),
                () => _inner.UpdateRoguelikeMap(session, roguelikeId, metaData),
                result => { if (result) Notify("roguelike", nameof(UpdateRoguelikeMap)); });

        public Task<List<RpcResourceQuantity>> RoguelikeLootReward(ISession session, int mapModifier) =>
            ExecuteMutatingAsync(
                nameof(RoguelikeLootReward),
                () => _inner.RoguelikeLootReward(session, mapModifier),
                _ => Notify("roguelike", nameof(RoguelikeLootReward)));

        public Task<List<RpcResourceQuantity>> RoguelikeReward(ISession session, int lightFuel, float mapModifier) =>
            ExecuteMutatingAsync(
                nameof(RoguelikeReward),
                () => _inner.RoguelikeReward(session, lightFuel, mapModifier),
                _ => Notify("roguelike", nameof(RoguelikeReward)));

        public Task<OfflineRoguelikeClaimResult> ClaimRoguelikeNodeReward(ISession session, string roguelikeId, string nodeId, string rewardType, string rewardId = null, int amount = 0, List<RpcResourceQuantity> resourceRewards = null, string updatedMetaData = null) =>
            ExecuteMutatingAsync(
                nameof(ClaimRoguelikeNodeReward),
                () => _inner.ClaimRoguelikeNodeReward(session, roguelikeId, nodeId, rewardType, rewardId, amount, resourceRewards, updatedMetaData),
                result => { if (result != null && result.Claimed) Notify("roguelike", nameof(ClaimRoguelikeNodeReward)); });

        public Task<OfflineRoguelikeClaimResult> ClaimRoguelikeRunReward(ISession session, string roguelikeId, int lightFuel, float mapModifier, bool isVictory = true) =>
            ExecuteMutatingAsync(
                nameof(ClaimRoguelikeRunReward),
                () => _inner.ClaimRoguelikeRunReward(session, roguelikeId, lightFuel, mapModifier, isVictory),
                result => { if (result != null) Notify("roguelike", nameof(ClaimRoguelikeRunReward)); });

        public Task<Dictionary<string, int>> CampaignReward(ISession session, string campaignId, string stageId, string mode, bool claim = true) =>
            ExecuteMutatingAsync(
                nameof(CampaignReward),
                () => _inner.CampaignReward(session, campaignId, stageId, mode, claim),
                _ => { if (claim && !string.IsNullOrEmpty(stageId)) Notify("campaign", nameof(CampaignReward)); });

        public Task<OfflineCampaignClearResult> RecordCampaignStageClear(ISession session, string campaignId, string stageId, string mode, int stars, string rank = null, bool claimFirstClearReward = true) =>
            ExecuteMutatingAsync(
                nameof(RecordCampaignStageClear),
                () => _inner.RecordCampaignStageClear(session, campaignId, stageId, mode, stars, rank, claimFirstClearReward),
                result => { if (result != null) Notify("campaign", nameof(RecordCampaignStageClear)); });

        public Task<bool> MarkTutorialMissionCompleted(ISession session, string missionId) =>
            ExecuteMutatingAsync(
                nameof(MarkTutorialMissionCompleted),
                () => _inner.MarkTutorialMissionCompleted(session, missionId),
                result => { if (result) Notify("base", nameof(MarkTutorialMissionCompleted)); });

        public Task<List<RpcResourceQuantity>> MatchReward(ISession session, string matchId) => _inner.MatchReward(session, matchId);
        public Task<IEnumerable<BattlePass>> GetBattlePasses(ISession session) => _inner.GetBattlePasses(session);
        public Task<MatchStats> GetMatchStats(ISession session) => _inner.GetMatchStats(session);
        public Task ClaimArenaReward(ISession session, string indexReward) => _inner.ClaimArenaReward(session, indexReward);

        public Task<bool> UnlockBattlePassPremium(ISession session, string battlePassId, bool isPremiumPlus) =>
            ExecuteMutatingAsync(
                nameof(UnlockBattlePassPremium),
                () => _inner.UnlockBattlePassPremium(session, battlePassId, isPremiumPlus),
                result => { if (result) Notify("battlepass", nameof(UnlockBattlePassPremium)); });

        public Task<bool> BuyBattlePassLevel(ISession session, string battlePassId, int numLevel) =>
            ExecuteMutatingAsync(
                nameof(BuyBattlePassLevel),
                () => _inner.BuyBattlePassLevel(session, battlePassId, numLevel),
                result => { if (result) Notify("battlepass", nameof(BuyBattlePassLevel)); });

        public Task<Dictionary<string, RpcAchievements>> ListHeroLevelAchievement(ISession session) => _inner.ListHeroLevelAchievement(session);

        public Task<IEnumerable<RpcClaimAchievement>> ClaimHeroLevelAchievement(ISession session, string heroLevelId) =>
            ExecuteMutatingAsync(
                nameof(ClaimHeroLevelAchievement),
                () => _inner.ClaimHeroLevelAchievement(session, heroLevelId),
                result => { if (HasAny(result)) Notify("quest", nameof(ClaimHeroLevelAchievement)); });

        public Task<RpcResponseOpponentData> GetOpponentData2(ISession session, string userId) => _inner.GetOpponentData2(session, userId);
        public Task<RpcResponseBetOpponentData> GetBetOpponentData(ISession session, string bettingMatchId) => _inner.GetBetOpponentData(session, bettingMatchId);
        public Task<Tuple<BettingMatch, BettingPlace>> GetBettingMatch(ISession session) => _inner.GetBettingMatch(session);
        public Task<bool> PlaceBettingMatch(ISession session, string bettingMatchId, string betUserId) => _inner.PlaceBettingMatch(session, bettingMatchId, betUserId);
        public Task<IEnumerable<RpcClaimAchievement>> ClaimBettingMatch(ISession session) => _inner.ClaimBettingMatch(session);
        public Task<bool> UnBlockFriend(ISession session, string userId) => _inner.UnBlockFriend(session, userId);
        public Task<bool> ReportAbuse(ISession session, string content) => _inner.ReportAbuse(session, content);
        public Task<IEnumerable<string>> TestApi(ISession session, string resourceId) => _inner.TestApi(session, resourceId);

        public Task<bool> SkipProduceJob(ISession session, string userResourceId, string slot, string property, int quantity, int position, string resourceIdRequire, int amountRequire) =>
            ExecuteMutatingAsync(
                nameof(SkipProduceJob),
                () => _inner.SkipProduceJob(session, userResourceId, slot, property, quantity, position, resourceIdRequire, amountRequire),
                result => { if (result) Notify("base", nameof(SkipProduceJob)); });

        public Task<bool> BuyItemIAP(ISession session, string store, string productId, string transactionId, string metaData) => _inner.BuyItemIAP(session, store, productId, transactionId, metaData);

        public Task<bool> ExchangeResource(ISession session, int quantityCrystal, string resourceId, int quantityExchange) =>
            ExecuteMutatingAsync(
                nameof(ExchangeResource),
                () => _inner.ExchangeResource(session, quantityCrystal, resourceId, quantityExchange),
                result => { if (result) Notify("base", nameof(ExchangeResource)); });

        public Task<bool> DevGrantResources(ISession session, IDictionary<string, int> grants, int addHeroXp = 0, int addWaveTickets = 0, int addLightFuel = 0) =>
            ExecuteMutatingAsync(
                nameof(DevGrantResources),
                () => _inner.DevGrantResources(session, grants, addHeroXp, addWaveTickets, addLightFuel),
                result =>
                {
                    if (!result)
                    {
                        return;
                    }

                    bool hasBaseGrant = addHeroXp > 0 || addWaveTickets > 0;
                    bool waveMutated = addWaveTickets > 0 || addLightFuel > 0;
                    if (grants != null)
                    {
                        foreach (var kv in grants)
                        {
                            if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value <= 0)
                            {
                                continue;
                            }

                            hasBaseGrant = true;
                            if (string.Equals(kv.Key.Trim(), "R-33", StringComparison.OrdinalIgnoreCase))
                            {
                                waveMutated = true;
                            }
                        }
                    }

                    if (hasBaseGrant)
                    {
                        Notify("base", nameof(DevGrantResources));
                    }

                    if (waveMutated)
                    {
                        Notify("wavedefense", nameof(DevGrantResources));
                    }
                });

        public Task<bool> DevGrantFullPack(ISession session) =>
            ExecuteMutatingAsync(
                nameof(DevGrantFullPack),
                () => _inner.DevGrantFullPack(session),
                result =>
                {
                    if (!result)
                    {
                        return;
                    }

                    Notify("base", nameof(DevGrantFullPack));
                    Notify("wavedefense", nameof(DevGrantFullPack));
                });

        public Dictionary<string, int> DevGetResourceSnapshot(out int heroLevel, out int heroXp, out int heroNextXp, out int waveTickets, out int lightFuel) =>
            _inner.DevGetResourceSnapshot(out heroLevel, out heroXp, out heroNextXp, out waveTickets, out lightFuel);
    }
}
