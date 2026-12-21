using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HaremSeeker.Offline
{
    public sealed partial class OfflineRpcRouter
    {
        #region Category A — Modes, Matches, Rewards, Progression

        public Task<RpcIds> GetIdsRandom(ISession session, int count)
        {
            var safeCount = Math.Max(0, count);
            var ids = new List<string>(safeCount);
            for (int i = 0; i < safeCount; i++) ids.Add(Guid.NewGuid().ToString());
            return Task.FromResult(new RpcIds { ids = ids });
        }

        public Task<bool> CreateRsMatchPlayed(ISession session, RsMatch rsMatch)
        {
            if (rsMatch == null) return Task.FromResult(false);
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (string.IsNullOrEmpty(rsMatch.MatchId)) rsMatch.MatchId = Guid.NewGuid().ToString();
                if (string.IsNullOrEmpty(rsMatch.UserId)) rsMatch.UserId = _auth.GetSession().UserId;
                if (string.IsNullOrEmpty(rsMatch.CreateTime)) rsMatch.CreateTime = DateTime.UtcNow.ToString("O");
                state.MatchHistory.Insert(0, rsMatch);
                if (state.MatchHistory.Count > 100) state.MatchHistory.RemoveRange(100, state.MatchHistory.Count - 100);
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<IEnumerable<RsMatch>> ListRsMatchPlayed(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult<IEnumerable<RsMatch>>(CloneJson(state.MatchHistory));
            }
        }

        public Task<IEnumerable<RsMatch>> ListMatchHistory(ISession session, string gameMode)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var list = string.IsNullOrEmpty(gameMode)
                    ? state.MatchHistory
                    : state.MatchHistory.Where(m => string.Equals(m.GameMode, gameMode, StringComparison.OrdinalIgnoreCase)).ToList();
                return Task.FromResult<IEnumerable<RsMatch>>(CloneJson(list));
            }
        }

        public Task<IEnumerable<string>> ListRecentRsMatchPlayed(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult<IEnumerable<string>>(state.MatchHistory.Take(20).Select(m => m.MatchId).ToList());
            }
        }

        public Task<List<RpcResourceQuantity>> MatchReward(ISession session, string matchId)
        {
            var rewards = new List<RpcResourceQuantity>();
            if (string.IsNullOrEmpty(matchId)) return Task.FromResult(rewards);

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (state.ClaimedMatchRewards.Contains(matchId))
                {
                    return Task.FromResult(rewards);
                }

                state.ClaimedMatchRewards.Add(matchId);
                rewards.Add(new RpcResourceQuantity { Id = "R-01", Quantity = 150 });
                rewards.Add(new RpcResourceQuantity { Id = "R-11", Quantity = 5 });
                AddResource(state, "R-01", 150);
                AddResource(state, "R-11", 5);
                _storage.SaveState(state);
                return Task.FromResult(rewards);
            }
        }

        public Task<RpcAccountStats> GetAccountStats(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult(new RpcAccountStats
                {
                    TotalRune = state.Resources.Count(r => string.Equals(r.Category, "card", StringComparison.OrdinalIgnoreCase)),
                    TotalUnit = state.Resources.Count(r => string.Equals(r.Category, "unit", StringComparison.OrdinalIgnoreCase)),
                    TotalBuilding = state.Resources.Count(r => string.Equals(r.Category, "building", StringComparison.OrdinalIgnoreCase)),
                    TotalDaysUp = Math.Max(1, state.TotalDaysUp),
                    TotalMatchComplete = state.MatchHistory.Count,
                    RankInTower = state.TowerEntries.Count > 0 ? 1 : 0,
                    RankInArena = 0,
                    MaxFuelRoguelike = state.MaxFuelRoguelike,
                    MaxWaveDefense = state.MaxWaveDefense,
                    TotalStageComplete = state.ClaimedCampaignRewards.Count,
                    TopUnits = state.Resources
                        .Where(r => string.Equals(r.Category, "unit", StringComparison.OrdinalIgnoreCase))
                        .Take(3)
                        .Select(u => new RpcTopUnit { ResourceId = u.ResourceId, TotalMatch = state.MatchHistory.Count })
                        .ToList()
                });
            }
        }

        public Task<MatchStats> GetMatchStats(ISession session)
        {
            return Task.FromResult(new MatchStats { PvpCounter = 0 });
        }

        public Task<bool> UpdateXp(ISession session, string action, Dictionary<string, object> metadata)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var gain = 25;
                if (metadata != null && metadata.TryGetValue("xp", out var xpObj) && int.TryParse(xpObj?.ToString(), out var customXp) && customXp > 0)
                {
                    gain = customXp;
                }

                state.Hero.Xp += gain;
                while (state.Hero.Xp >= Math.Max(1, state.Hero.NextXp))
                {
                    state.Hero.Xp -= Math.Max(1, state.Hero.NextXp);
                    state.Hero.Level++;
                    state.Hero.NextXp = state.Hero.Level * 100;
                }
                state.Castle.HeroLevel = state.Hero.Level;
                _storage.SaveState(state);
                return Task.FromResult(true);
            }
        }

        public Task<Tuple<RpcWaveDefense, RpcWaveDefense>> GetWaveDefenseDaily(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                EnsureDailyTicketsReset(state);
                var goodDesc = "Ignis allied Heroes gain 30% ATK.";
                var badDesc = "Enemies gain 15% ATK.";

                var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/WaveDefenseBuffDebuff");
                if (!string.IsNullOrEmpty(raw))
                {
                    try
                    {
                        var en = JObject.Parse(raw)["en"] as JObject;
                        if (en != null)
                        {
                            goodDesc = en[state.ActiveWaveGoodId]?.ToString() ?? goodDesc;
                            badDesc = en[state.ActiveWaveBadId]?.ToString() ?? badDesc;
                        }
                    }
                    catch { /* Use fallback descriptions */ }
                }

                return Task.FromResult(Tuple.Create(
                    new RpcWaveDefense { Id = state.ActiveWaveGoodId, Type = "good", Description = goodDesc },
                    new RpcWaveDefense { Id = state.ActiveWaveBadId, Type = "bad", Description = badDesc }
                ));
            }
        }

        public Task<bool> UseWaveDefense(ISession session, string waveType = "wave_defense")
        {
            bool used;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                EnsureDailyTicketsReset(state);
                if (string.Equals(waveType, "light_fuel", StringComparison.OrdinalIgnoreCase))
                {
                    if (state.LightFuelTickets <= 0) return Task.FromResult(false);
                    state.LightFuelTickets = OfflineStorageRepository.ClampNonNegative(state.LightFuelTickets - 1);
                }
                else
                {
                    if (state.WaveDefenseTickets <= 0) return Task.FromResult(false);
                    state.WaveDefenseTickets = OfflineStorageRepository.ClampNonNegative(state.WaveDefenseTickets - 1);
                }
                _storage.SaveState(state);
                used = true;
            }
            if (used) NotifyDomain("wavedefense", "UseWaveDefense");
            return Task.FromResult(true);
        }

        public Task<Dictionary<string, int>> WaveDefenseReward(ISession session, int totalWave)
        {
            var waves = Math.Max(0, totalWave);
            var rewards = new Dictionary<string, int>
            {
                ["R-01"] = waves * 120,
                ["R-11"] = waves * 4,
                ["R-02"] = waves >= 5 ? waves * 2 : 0
            };
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (waves > state.MaxWaveDefense) state.MaxWaveDefense = waves;
                foreach (var kv in rewards)
                {
                    if (kv.Value > 0) AddResource(state, kv.Key, kv.Value);
                }
                _storage.SaveState(state);
            }
            NotifyDomain("wavedefense", "WaveDefenseReward");
            return Task.FromResult(rewards);
        }

        public Task<IEnumerable<string>> WaveDefenseTicket(ISession session, string waveType = "wave_defense")
        {
            List<string> tickets;
            bool ticketReset;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var prevReset = state.LastTicketResetDate;
                EnsureDailyTicketsReset(state);
                ticketReset = state.LastTicketResetDate != prevReset;
                var count = string.Equals(waveType, "light_fuel", StringComparison.OrdinalIgnoreCase)
                    ? state.LightFuelTickets
                    : state.WaveDefenseTickets;
                tickets = Enumerable.Range(1, count).Select(i => $"{waveType}-{i}").ToList();
            }
            if (ticketReset) NotifyDomain("wavedefense", "WaveDefenseTicket");
            return Task.FromResult<IEnumerable<string>>(tickets);
        }

        public Task<bool> UseLightFuel(ISession session) => UseWaveDefense(session, "light_fuel");
        public Task<IEnumerable<string>> LightFuelTicket(ISession session) => WaveDefenseTicket(session, "light_fuel");

        public Task<RpcResponseClimb> ListTowerClimb(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var userId = _auth.GetSession().UserId;
                var owner = state.TowerEntries.FirstOrDefault(e => e.UserId == userId)
                            ?? new RpcTowerClimb { UserId = userId, Rank = Math.Max(1, state.TowerEntries.Count + 1), Metadata = state.TowerOwnerMetadata };
                var ordered = state.TowerEntries.OrderBy(e => e.Rank).ToArray();
                return Task.FromResult(new RpcResponseClimb
                {
                    OwnerData = CloneJson(owner),
                    Data = CloneJson(ordered)
                });
            }
        }

        public Task<RpcResponseClimb> ListTowerClimbAroundUser(ISession session) => ListTowerClimb(session);

        public Task<bool> RegisterTowerClimb(ISession session, object payload = null)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var userId = _auth.GetSession().UserId;
                var meta = payload != null ? JsonConvert.SerializeObject(payload) : state.TowerOwnerMetadata;
                if (string.IsNullOrEmpty(meta)) meta = "{}";
                state.TowerOwnerMetadata = meta;
                var existing = state.TowerEntries.FirstOrDefault(e => e.UserId == userId);
                if (existing == null)
                {
                    var nextRank = state.TowerEntries.Count > 0 ? state.TowerEntries.Max(e => e.Rank) + 1 : 1;
                    state.TowerEntries.Add(new RpcTowerClimb { UserId = userId, Rank = nextRank, Metadata = meta });
                }
                else
                {
                    existing.Metadata = meta;
                }
                _storage.SaveState(state);
            }
            NotifyDomain("tower", "RegisterTowerClimb");
            return Task.FromResult(true);
        }

        public Task<bool> StoreDataTowerClimb(ISession session, object payload = null) => RegisterTowerClimb(session, payload);

        public Task<bool> UpdateTowerClimb(ISession session, string opponentId)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var userId = _auth.GetSession().UserId;
                var owner = state.TowerEntries.FirstOrDefault(e => e.UserId == userId);
                if (owner == null)
                {
                    var nextRank = state.TowerEntries.Count > 0 ? state.TowerEntries.Max(e => e.Rank) + 1 : 1;
                    owner = new RpcTowerClimb { UserId = userId, Rank = nextRank, Metadata = state.TowerOwnerMetadata };
                    state.TowerEntries.Add(owner);
                }

                if (!string.IsNullOrEmpty(opponentId))
                {
                    var opponent = state.TowerEntries.FirstOrDefault(e => string.Equals(e.UserId, opponentId, StringComparison.OrdinalIgnoreCase));
                    if (opponent != null && owner.Rank > opponent.Rank)
                    {
                        var oldOwnerRank = owner.Rank;
                        owner.Rank = opponent.Rank;
                        opponent.Rank = oldOwnerRank;
                        owner.Metadata = SyncMetadataRank(owner.Metadata, owner.Rank);
                        opponent.Metadata = SyncMetadataRank(opponent.Metadata, opponent.Rank);
                        state.TowerOwnerMetadata = owner.Metadata;
                    }
                }

                _storage.SaveState(state);
            }
            NotifyDomain("tower", "UpdateTowerClimb");
            return Task.FromResult(true);
        }

        #endregion

        #region Category B — Safe Offline Stubs

        public Task<bool> DataLog(ISession session, object payload)
        {
            _guard.RecordStubbed("DataLog");
            return Task.FromResult(true);
        }

        public Task<string> GetParameter(string key)
        {
            _guard.RecordStubbed($"GetParameter:{key}");
            switch (key)
            {
                case "game_config":
                    return Task.FromResult(JsonConvert.SerializeObject(new
                    {
                        debug_mode = false,
                        debug_users = Array.Empty<string>(),
                        drag_merge_delay = 0.25f,
                        unit_info = true
                    }));
                case "unit_level_upgrade_resource":
                    return Task.FromResult(JsonConvert.SerializeObject(new
                    {
                        unit_level_upgrade_resource = Array.Empty<object>()
                    }));
                default:
                    return Task.FromResult(string.Empty);
            }
        }

        public Task<IEnumerable<RpcParameter>> GetParameters()
        {
            _guard.RecordStubbed("GetParameters");
            return Task.FromResult<IEnumerable<RpcParameter>>(Array.Empty<RpcParameter>());
        }

        public Task<RpcServerInfo> GetServerInfo()
        {
            _guard.RecordStubbed("GetServerInfo");
            return Task.FromResult(new RpcServerInfo
            {
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });
        }

        public Task<IEnumerable<RpcUserInfo>> GetUsersInfo(ISession session, string[] ids)
        {
            _guard.RecordStubbed("GetUsersInfo");
            var account = _auth.GetAccount();
            var list = new List<RpcUserInfo>();
            if (ids == null || ids.Contains(account.User.Id))
            {
                list.Add(new RpcUserInfo
                {
                    Id = account.User.Id,
                    UserName = account.User.Username,
                    DisplayName = account.User.DisplayName,
                    AvatarUrl = account.User.AvatarUrl,
                    AvatarFrameUrl = account.User.AvatarFrameUrl,
                    Level = _storage.LoadOrCreateState().Hero.Level
                });
            }
            if (ids != null)
            {
                foreach (var id in ids)
                {
                    var bot = OfflineAuthProvider.FindTowerBot(id);
                    if (bot == null) continue;
                    list.Add(new RpcUserInfo
                    {
                        Id = bot.UserId,
                        UserName = bot.Username,
                        DisplayName = bot.DisplayName,
                        AvatarUrl = bot.AvatarUrl,
                        AvatarFrameUrl = bot.AvatarFrame.ToString(),
                        Level = bot.Level
                    });
                }
            }
            return Task.FromResult<IEnumerable<RpcUserInfo>>(list);
        }

        public Task<RpcAccountInfo> GetAccountInfo(ISession session)
        {
            _guard.RecordStubbed("GetAccountInfo");
            var account = _auth.GetAccount();
            var hero = _storage.LoadOrCreateState().Hero;
            return Task.FromResult(new RpcAccountInfo
            {
                Id = account.User.Id,
                UserName = account.User.Username,
                DisplayName = account.User.DisplayName,
                AvatarUrl = account.User.AvatarUrl,
                AvatarFrameUrl = account.User.AvatarFrameUrl,
                Level = hero.Level,
                Xp = hero.Xp
            });
        }

        public Task<IEnumerable<RpcDailyReward>> ListDailyReward(ISession session)
        {
            _guard.RecordStubbed("ListDailyReward");
            return Task.FromResult<IEnumerable<RpcDailyReward>>(Array.Empty<RpcDailyReward>());
        }

        public Task<bool> ClaimDailyReward(ISession session)
        {
            _guard.RecordStubbed("ClaimDailyReward");
            return Task.FromResult(false);
        }

        public Task<Dictionary<string, RpcAchievements>> ListAchievement(ISession session, string achievementId = "", string category = "")
        {
            _guard.RecordStubbed("ListAchievement");
            return Task.FromResult(new Dictionary<string, RpcAchievements>());
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimAchievement(ISession session, string achievementId)
        {
            _guard.RecordStubbed("ClaimAchievement");
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(Array.Empty<RpcClaimAchievement>());
        }

        public Task<Dictionary<string, RpcAchievements>> ListHeroLevelAchievement(ISession session)
        {
            _guard.RecordStubbed("ListHeroLevelAchievement");
            return Task.FromResult(new Dictionary<string, RpcAchievements>());
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimHeroLevelAchievement(ISession session, string heroLevelId)
        {
            _guard.RecordStubbed("ClaimHeroLevelAchievement");
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(Array.Empty<RpcClaimAchievement>());
        }

        #endregion

        #region Category C — Offline Disabled

        public Task<bool> UpdateAccount(ISession session, string json)
        {
            _guard.RecordBlocked("UpdateAccount");
            return Task.FromResult(false);
        }

        public Task<bool> UpdateWallet(ISession session, Dictionary<string, long> changeSet, Dictionary<string, object> metadata)
        {
            _guard.RecordBlocked("UpdateWallet");
            return Task.FromResult(false);
        }

        public Task<bool> ChangePassword(ISession session, string currentPassword, string password)
        {
            _guard.RecordBlocked("ChangePassword");
            return Task.FromResult(false);
        }

        public Task<bool> DeleteAccount(ISession session)
        {
            _guard.RecordBlocked("DeleteAccount");
            return Task.FromResult(false);
        }

        public Task<bool> SendOtp(string email)
        {
            _guard.RecordBlocked("SendOtp");
            return Task.FromResult(false);
        }

        public Task<bool> SendOtpLink(string email)
        {
            _guard.RecordBlocked("SendOtpLink");
            return Task.FromResult(false);
        }

        public Task<bool> SendResetOtp(string email)
        {
            _guard.RecordBlocked("SendResetOtp");
            return Task.FromResult(false);
        }

        public Task<bool> VerifyResetOtp(string email, string otp, string password)
        {
            _guard.RecordBlocked("VerifyResetOtp");
            return Task.FromResult(false);
        }

        public Task<bool> UpdateAccountInfo(ISession session, string displayName, string avatarUrl, string avatarFrameUrl)
        {
            _guard.RecordBlocked("UpdateAccountInfo");
            return Task.FromResult(false);
        }

        public Task<RpcMatch> CreateMatch(ISession session, object payload)
        {
            _guard.RecordBlocked("CreateMatch");
            return Task.FromResult<RpcMatch>(null);
        }

        public Task<bool> ChallengeMatch(ISession session, string matchId, string receiverId, string password = null)
        {
            _guard.RecordBlocked("ChallengeMatch");
            return Task.FromResult(false);
        }

        public Task<bool> CancelChallengeMatch(ISession session, string matchId, string receiverId)
        {
            _guard.RecordBlocked("CancelChallengeMatch");
            return Task.FromResult(false);
        }

        public Task<bool> AddChallenge(ISession session, string achievementId)
        {
            _guard.RecordBlocked("AddChallenge");
            return Task.FromResult(false);
        }

        public Task<bool> DeleteChallenge(ISession session, string achievementId)
        {
            _guard.RecordBlocked("DeleteChallenge");
            return Task.FromResult(false);
        }

        public Task ClaimArenaReward(ISession session, string indexReward)
        {
            _guard.RecordBlocked("ClaimArenaReward");
            return Task.CompletedTask;
        }

        public Task<object> GetOpponentData(ISession session, string userId)
        {
            _guard.RecordBlocked("GetOpponentData");
            return Task.FromResult<object>(null);
        }

        public Task<RpcResponseOpponentData> GetOpponentData2(ISession session, string userId)
        {
            var bot = OfflineAuthProvider.FindTowerBot(userId);
            if (bot != null)
            {
                return Task.FromResult(BuildTowerBotOpponentData(bot));
            }

            _guard.RecordBlocked("GetOpponentData2");
            return Task.FromResult(new RpcResponseOpponentData
            {
                Units = Array.Empty<RpcResource>(),
                Cards = Array.Empty<RpcResource>(),
                UnitCards = Array.Empty<RpcResourceUnitCard>(),
                GearLevels = Array.Empty<RpcGearLevel>()
            });
        }

        public Task<IEnumerable<string>> ListChannelByMode(ISession session, string roomName, int mode = 4)
        {
            _guard.RecordBlocked("ListChannelByMode");
            return Task.FromResult<IEnumerable<string>>(Array.Empty<string>());
        }

        public Task<IEnumerable<RpcMatch>> ListMatch(ISession session, string query)
        {
            _guard.RecordBlocked("ListMatch");
            return Task.FromResult<IEnumerable<RpcMatch>>(Array.Empty<RpcMatch>());
        }

        public Task<IEnumerable<string>> ListUserBySearch(ISession session, string kw)
        {
            _guard.RecordBlocked("ListUserBySearch");
            return Task.FromResult<IEnumerable<string>>(Array.Empty<string>());
        }

        public Task<IEnumerable<RpcLeaderboard>> ListLeaderBoard(ISession session)
        {
            _guard.RecordBlocked("ListLeaderBoard");
            return Task.FromResult<IEnumerable<RpcLeaderboard>>(Array.Empty<RpcLeaderboard>());
        }

        public Task<bool> UnBlockFriend(ISession session, string userId)
        {
            _guard.RecordBlocked("UnBlockFriend");
            return Task.FromResult(false);
        }

        public Task<bool> ReportAbuse(ISession session, string content)
        {
            _guard.RecordBlocked("ReportAbuse");
            return Task.FromResult(false);
        }

        public Task<RpcResponseBetOpponentData> GetBetOpponentData(ISession session, string bettingMatchId)
        {
            _guard.RecordBlocked("GetBetOpponentData");
            return Task.FromResult(new RpcResponseBetOpponentData());
        }

        public Task<Tuple<BettingMatch, BettingPlace>> GetBettingMatch(ISession session)
        {
            _guard.RecordBlocked("GetBettingMatch");
            return Task.FromResult(Tuple.Create<BettingMatch, BettingPlace>(null, null));
        }

        public Task<bool> PlaceBettingMatch(ISession session, string bettingMatchId, string betUserId)
        {
            _guard.RecordBlocked("PlaceBettingMatch");
            return Task.FromResult(false);
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimBettingMatch(ISession session)
        {
            _guard.RecordBlocked("ClaimBettingMatch");
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(Array.Empty<RpcClaimAchievement>());
        }

        public Task<IEnumerable<BattlePass>> GetBattlePasses(ISession session)
        {
            _guard.RecordBlocked("GetBattlePasses");
            return Task.FromResult<IEnumerable<BattlePass>>(Array.Empty<BattlePass>());
        }

        public Task<bool> BuyBattlePassLevel(ISession session, string battlePassId, int numLevel)
        {
            _guard.RecordBlocked("BuyBattlePassLevel");
            return Task.FromResult(false);
        }

        public Task<bool> UnlockBattlePassPremium(ISession session, string battlePassId, bool isPremiumPlus)
        {
            _guard.RecordBlocked("UnlockBattlePassPremium");
            return Task.FromResult(false);
        }

        public Task<bool> BuyItemIAP(ISession session, string store, string productId, string transactionId, string metaData)
        {
            _guard.RecordBlocked("BuyItemIAP", "IAP disabled offline");
            return Task.FromResult(false);
        }

        public Task<IEnumerable<string>> TestApi(ISession session, string resourceId)
        {
            _guard.RecordBlocked("TestApi");
            return Task.FromResult<IEnumerable<string>>(Array.Empty<string>());
        }

        #endregion

        #region Modes & Tower Helpers

        private static void EnsureDailyTicketsReset(OfflineBackendState state)
        {
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (state.LastTicketResetDate != today)
            {
                state.LastTicketResetDate = today;
                state.ActiveWaveDate = today;
                state.WaveDefenseTickets = Math.Max(3, state.WaveDefenseTickets);
                state.LightFuelTickets = Math.Max(3, state.LightFuelTickets);
                state.TotalDaysUp++;
            }
        }

        private static string SyncMetadataRank(string metadataJson, long rank)
        {
            if (string.IsNullOrWhiteSpace(metadataJson))
            {
                return JsonConvert.SerializeObject(new { rank });
            }
            try
            {
                var obj = JObject.Parse(metadataJson);
                obj["rank"] = rank;
                return obj.ToString(Formatting.None);
            }
            catch
            {
                return metadataJson;
            }
        }

        private static RpcResponseOpponentData BuildTowerBotOpponentData(OfflineAuthProvider.TowerBotProfile bot)
        {
            var now = DateTime.UtcNow.ToString("O");
            var units = new List<RpcResource>();
            var cards = new List<RpcResource>();
            var unitCards = new List<RpcResourceUnitCard>();
            var gearLevels = new List<RpcGearLevel>();
            var cardPool = new[] { "UC-01|HC-01", "UC-02|HC-02", "UC-03|HC-03" };

            for (int i = 0; i < bot.UnitResourceIds.Length; i++)
            {
                var unitResId = bot.UnitResourceIds[i];
                var unitInstId = (bot.UnitInstanceIds != null && i < bot.UnitInstanceIds.Length)
                    ? bot.UnitInstanceIds[i]
                    : $"{bot.UserId}-u{i + 1}";
                var cardKey = cardPool[i % cardPool.Length];
                var cardInstId = $"{bot.UserId}-c{i + 1}";

                units.Add(new RpcResource
                {
                    Id = unitInstId,
                    ResourceId = unitResId,
                    Name = LookupUnitName(unitResId),
                    Category = "unit",
                    Count = 1,
                    Star = Math.Max(1, Math.Min(5, 5 - bot.Rank + 1)),
                    Rarity = 1,
                    Properties = "{}",
                    Units = new List<string>(),
                    ItemSets = new List<string>(),
                    Resources = new Dictionary<string, RpcResourceOnTask>(),
                    PendingResources = new Dictionary<string, int>(),
                    PendingFailResources = new Dictionary<string, int>(),
                    StartTime = now,
                    UpdateTime = now
                });

                cards.Add(new RpcResource
                {
                    Id = cardInstId,
                    ResourceId = cardKey,
                    Name = cardKey,
                    Category = "card",
                    Count = 1,
                    Star = 1,
                    Rarity = 1,
                    Properties = "{}",
                    StartTime = now,
                    UpdateTime = now
                });

                unitCards.Add(new RpcResourceUnitCard
                {
                    Id = cardInstId,
                    ResourceId = cardKey,
                    UnitResourceId = unitInstId
                });
            }

            return new RpcResponseOpponentData
            {
                Units = units,
                Cards = cards,
                UnitCards = unitCards,
                GearLevels = gearLevels
            };
        }

        #endregion
    }
}
