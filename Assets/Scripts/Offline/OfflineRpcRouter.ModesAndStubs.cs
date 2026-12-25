using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;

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
                // Client GameConfig.UpdateServerTime divides Timestamp by 1e9 (Go/Nakama UnixNano).
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1_000_000L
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
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult<IEnumerable<RpcDailyReward>>(CloneJson(state.DailyRewardClaims ?? new List<RpcDailyReward>()));
            }
        }

        public Task<bool> ClaimDailyReward(ISession session)
        {
            bool claimed = false;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var today = DateTime.UtcNow.ToString("yyyyMMdd");
                if (string.Equals(state.LastDailyClaimDate, today, StringComparison.Ordinal))
                {
                    return Task.FromResult(false);
                }

                var defs = LoadDailyRewardDefs();
                if (defs.Count == 0)
                {
                    return Task.FromResult(false);
                }

                var yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyyMMdd");
                if (string.Equals(state.LastDailyClaimDate, yesterday, StringComparison.Ordinal))
                {
                    state.DailyLoginStreak = (state.DailyLoginStreak % defs.Count) + 1;
                }
                else
                {
                    state.DailyLoginStreak = 1;
                }

                var dayIndex = Math.Max(0, (state.DailyLoginStreak - 1) % defs.Count);
                var nowIso = DateTime.UtcNow.ToString("O");
                state.LastDailyClaimDate = today;
                state.DailyRewardClaims ??= new List<RpcDailyReward>();
                state.DailyRewardClaims.Add(new RpcDailyReward { Day = today, CreateTime = nowIso });

                foreach (var rw in defs[dayIndex])
                {
                    GrantLocalReward(state, rw.ResourceId, rw.Quantity);
                }

                _storage.SaveState(state);
                claimed = true;
            }
            if (claimed) NotifyDomain("daily_reward", "ClaimDailyReward");
            return Task.FromResult(claimed);
        }

        public Task<Dictionary<string, RpcAchievements>> ListAchievement(ISession session, string achievementId = "", string category = "")
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (EnsureQuestPeriodsReset(state))
                {
                    _storage.SaveState(state);
                }

                var all = BuildAllAchievements(state);
                var result = new Dictionary<string, RpcAchievements>(StringComparer.OrdinalIgnoreCase);
                var hasIdFilter = !string.IsNullOrWhiteSpace(achievementId);
                var hasCatFilter = !string.IsNullOrWhiteSpace(category);

                foreach (var kv in all)
                {
                    if (hasCatFilter && !string.Equals(kv.Key, category.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    IEnumerable<RpcAchievement> items = kv.Value;
                    if (hasIdFilter)
                    {
                        items = items.Where(a => string.Equals(a.Id, achievementId.Trim(), StringComparison.OrdinalIgnoreCase));
                    }

                    var list = items.ToList();
                    if (list.Count > 0 || (hasCatFilter && !hasIdFilter))
                    {
                        result[kv.Key] = new RpcAchievements { Achievements = list };
                    }
                }

                return Task.FromResult(result);
            }
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimAchievement(ISession session, string achievementId)
        {
            var granted = new List<RpcClaimAchievement>();
            var notifyBase = false;
            if (string.IsNullOrWhiteSpace(achievementId))
            {
                return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
            }

            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                EnsureQuestPeriodsReset(state);

                var trimmedId = achievementId.Trim();
                if (state.ClaimedAchievements.ContainsKey(trimmedId))
                {
                    return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
                }

                var all = BuildAllAchievements(state);
                RpcAchievement target = null;
                foreach (var kv in all)
                {
                    target = kv.Value.FirstOrDefault(a => string.Equals(a.Id, trimmedId, StringComparison.OrdinalIgnoreCase));
                    if (target != null) break;
                }

                if (target == null)
                {
                    return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
                }

                if (IsAchievementDisabled(target) || !IsAchievementClaimable(target))
                {
                    return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
                }

                state.ClaimedAchievements[target.Id] = DateTime.UtcNow.ToString("O");
                var rewardList = ParseRewardEntriesJson(target.Rewards);
                foreach (var rw in rewardList)
                {
                    if (GrantLocalReward(state, rw.ResourceId, rw.Quantity))
                    {
                        granted.Add(new RpcClaimAchievement { ResourceId = rw.ResourceId, Count = rw.Quantity });
                        var rwUpper = (rw.ResourceId ?? string.Empty).Trim().ToUpperInvariant();
                        if (rwUpper.StartsWith("BD-", StringComparison.Ordinal) ||
                            rwUpper.StartsWith("MSLT", StringComparison.Ordinal) ||
                            rwUpper.StartsWith("GFTE-", StringComparison.Ordinal))
                        {
                            notifyBase = true;
                        }
                    }
                }

                _storage.SaveState(state);
            }

            if (granted.Count > 0)
            {
                NotifyDomain("quest", "ClaimAchievement");
                if (notifyBase) NotifyDomain("base", "ClaimAchievement");
            }
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
        }

        public Task<Dictionary<string, RpcAchievements>> ListHeroLevelAchievement(ISession session)
        {
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var list = BuildHeroLevelAchievements(state);
                return Task.FromResult(new Dictionary<string, RpcAchievements>
                {
                    ["hero_level"] = new RpcAchievements { Achievements = list }
                });
            }
        }

        public Task<IEnumerable<RpcClaimAchievement>> ClaimHeroLevelAchievement(ISession session, string heroLevelId)
        {
            var granted = new List<RpcClaimAchievement>();
            if (string.IsNullOrWhiteSpace(heroLevelId))
            {
                return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
            }

            var normalized = heroLevelId.Trim();
            if (normalized.StartsWith("LV", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(2).Trim();
            }
            if (!int.TryParse(normalized, out var level) || level < 1 || level > 30)
            {
                return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
            }

            var key = level.ToString(CultureInfo.InvariantCulture);
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                if (state.Hero.Level < level || state.ClaimedHeroLevels.ContainsKey(key))
                {
                    return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
                }

                var rewards = BuildHeroLevelRewards(level);
                state.ClaimedHeroLevels[key] = DateTime.UtcNow.ToString("O");
                foreach (var rw in rewards)
                {
                    if (GrantLocalReward(state, rw.ResourceId, rw.Quantity))
                    {
                        granted.Add(new RpcClaimAchievement { ResourceId = rw.ResourceId, Count = rw.Quantity });
                    }
                }

                _storage.SaveState(state);
            }

            if (granted.Count > 0) NotifyDomain("quest", "ClaimHeroLevelAchievement");
            return Task.FromResult<IEnumerable<RpcClaimAchievement>>(granted);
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
            lock (_lock)
            {
                _auth.UpdateAccount(
                    displayName: displayName,
                    avatarUrl: avatarUrl,
                    avatarFrameUrl: avatarFrameUrl);
            }
            NotifyDomain("profile", "UpdateAccountInfo");
            return Task.FromResult(true);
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
            if (string.IsNullOrWhiteSpace(achievementId)) return Task.FromResult(false);
            bool mutated = false;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var trimmed = achievementId.Trim();
                var challenges = BuildCategoryAchievements(state, "challenges");
                var target = challenges.FirstOrDefault(c => string.Equals(c.Id, trimmed, StringComparison.OrdinalIgnoreCase));
                if (target == null || IsAchievementDisabled(target) || state.ClaimedAchievements.ContainsKey(target.Id))
                {
                    return Task.FromResult(false);
                }

                if (state.ActiveChallenges.Contains(target.Id))
                {
                    return Task.FromResult(true);
                }

                var activeUnclaimedCount = state.ActiveChallenges.Count(id => !state.ClaimedAchievements.ContainsKey(id));
                if (activeUnclaimedCount >= 2)
                {
                    return Task.FromResult(false);
                }

                state.ActiveChallenges.Add(target.Id);
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("quest", "AddChallenge");
            return Task.FromResult(mutated);
        }

        public Task<bool> DeleteChallenge(ISession session, string achievementId)
        {
            if (string.IsNullOrWhiteSpace(achievementId)) return Task.FromResult(false);
            bool mutated = false;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var trimmed = achievementId.Trim();
                var activeId = state.ActiveChallenges.FirstOrDefault(id => string.Equals(id, trimmed, StringComparison.OrdinalIgnoreCase));
                if (string.IsNullOrEmpty(activeId))
                {
                    return Task.FromResult(false);
                }

                var challenges = BuildCategoryAchievements(state, "challenges");
                var target = challenges.FirstOrDefault(c => string.Equals(c.Id, activeId, StringComparison.OrdinalIgnoreCase));
                if (target != null && !string.IsNullOrEmpty(target.Properties))
                {
                    try
                    {
                        var abandonCosts = JObject.Parse(target.Properties)["abandon_cost"] as JArray;
                        if (abandonCosts != null)
                        {
                            var costs = new List<(string Id, int Qty)>();
                            foreach (var item in abandonCosts)
                            {
                                var rid = item["resource_id"]?.ToString();
                                var qty = item["quantity"]?.Value<int>() ?? 0;
                                if (!string.IsNullOrEmpty(rid) && qty > 0) costs.Add((rid, qty));
                            }
                            foreach (var c in costs)
                            {
                                if (GetResourceCount(state, c.Id) < c.Qty) return Task.FromResult(false);
                            }
                            foreach (var c in costs)
                            {
                                TrySpendResource(state, c.Id, c.Qty);
                            }
                        }
                    }
                    catch { /* Ignore malformed abandon cost JSON */ }
                }

                state.ActiveChallenges.Remove(activeId);
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("quest", "DeleteChallenge");
            return Task.FromResult(mutated);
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
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                return Task.FromResult<IEnumerable<BattlePass>>(CloneJson(state.BattlePasses));
            }
        }

        public Task<bool> BuyBattlePassLevel(ISession session, string battlePassId, int numLevel)
        {
            if (numLevel <= 0) return Task.FromResult(false);
            bool mutated = false;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var bp = FindBattlePass(state, battlePassId);
                if (bp == null) return Task.FromResult(false);

                var maxLevel = ReadBattlePassMaxLevel(bp);
                if (bp.Level >= maxLevel) return Task.FromResult(false);

                var levelsToBuy = Math.Min(numLevel, maxLevel - bp.Level);
                var costPerLevel = ReadBattlePassCost(bp, "buy_level", 100, out var costResourceId);
                var totalCost = levelsToBuy * costPerLevel;
                if (!TrySpendResource(state, costResourceId, totalCost))
                {
                    return Task.FromResult(false);
                }

                bp.Level += levelsToBuy;
                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("battlepass", "BuyBattlePassLevel");
            return Task.FromResult(mutated);
        }

        public Task<bool> UnlockBattlePassPremium(ISession session, string battlePassId, bool isPremiumPlus)
        {
            bool mutated = false;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                var bp = FindBattlePass(state, battlePassId);
                if (bp == null) return Task.FromResult(false);

                var alreadyPremium = IsBattlePassPremiumUnlocked(bp);
                if (!isPremiumPlus && alreadyPremium) return Task.FromResult(false);
                if (isPremiumPlus && bp.IsPremiumPlus) return Task.FromResult(false);

                var premCost = ReadBattlePassCost(bp, "unlock_premium", 500, out var premResId);
                var plusCost = ReadBattlePassCost(bp, "unlock_premium_plus", 1000, out var plusResId);
                var costResourceId = isPremiumPlus ? plusResId : premResId;
                var requiredCost = isPremiumPlus
                    ? (alreadyPremium ? Math.Max(0, plusCost - premCost) : plusCost)
                    : premCost;

                if (!TrySpendResource(state, costResourceId, requiredCost))
                {
                    return Task.FromResult(false);
                }

                if (!alreadyPremium)
                {
                    bp.PremiumTime = DateTime.UtcNow.ToString("O");
                }
                if (isPremiumPlus)
                {
                    bp.IsPremiumPlus = true;
                    var maxLevel = ReadBattlePassMaxLevel(bp);
                    var bonusLevels = ReadBattlePassBonusLevels(bp);
                    bp.Level = Math.Min(maxLevel, bp.Level + bonusLevels);
                }

                _storage.SaveState(state);
                mutated = true;
            }
            if (mutated) NotifyDomain("battlepass", "UnlockBattlePassPremium");
            return Task.FromResult(mutated);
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

        #region Local Progression Helpers (Daily Rewards, Quests, Hero Levels, Battle Pass)

        private struct LocalRewardEntry
        {
            public string ResourceId;
            public int Quantity;
        }

        private sealed class QuestDef
        {
            public string Id;
            public string Name;
            public string Description;
            public string Category;
            public int Target;
            public string TimeKey = string.Empty;
            public bool IsMeta;
            public bool IsDisabled;
            public string Difficulty = string.Empty;
            public List<LocalRewardEntry> AbandonCost = new List<LocalRewardEntry>();
            public List<LocalRewardEntry> Rewards = new List<LocalRewardEntry>();
        }

        private static readonly HashSet<string> DisabledArenaQuestIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "091f1aff-6ded-4e89-9f9e-0cb3970d9f01", // Daily: Arena Fighter
            "079e6c0c-3e0d-4e1b-8adc-684e342b7d9f", // Weekly: King of the Hill
            "a8d6de1c-e727-4b6f-81b0-0b55adc25a41", // BP Weekly: Arena Warrior
            "16eb832e-6e4b-4e23-9cf6-93767f22a26c", // Challenge: Winner (Arena)
            "efd0bed2-0a7d-4a31-9f3a-68951f3847d6", // Challenge: Champion (Arena)
            "87ee1532-31e4-4495-9c60-cb01c286fb05"  // Challenge: Master (Arena)
        };

        private static readonly HashSet<string> MetaQuestIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "0a08432a-5d64-4092-9c33-254be9818ac8", // Daily Completion
            "689d54c8-2ee5-4828-88f3-89f2b40fad1e", // Weekly Completion
            "3e50be03-e498-4fdd-9829-ebb64744e12c", // BP Daily Completionist
            "6896374e-f981-4c20-87f7-c70261d05b11"  // BP Weekly Perfectionist
        };

        private static readonly Dictionary<string, List<QuestDef>> _cachedQuestDefs =
            new Dictionary<string, List<QuestDef>>(StringComparer.OrdinalIgnoreCase);
        private static List<List<LocalRewardEntry>> _cachedDailyRewardDefs;

        private static List<List<LocalRewardEntry>> LoadDailyRewardDefs()
        {
            if (_cachedDailyRewardDefs != null && _cachedDailyRewardDefs.Count > 0)
            {
                return _cachedDailyRewardDefs;
            }

            var defs = new List<List<LocalRewardEntry>>();
            var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/DailyReward");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var arr = JObject.Parse(raw)["dailyRewards"] as JArray;
                    if (arr != null)
                    {
                        foreach (var item in arr)
                        {
                            var dayRewards = new List<LocalRewardEntry>();
                            var rwArr = item["rewards"] as JArray;
                            if (rwArr != null)
                            {
                                foreach (var rw in rwArr)
                                {
                                    var rid = rw["id"]?.ToString();
                                    var qty = Math.Max(1, rw["quantity"]?.Value<int>() ?? 1);
                                    if (!string.IsNullOrEmpty(rid))
                                    {
                                        dayRewards.Add(new LocalRewardEntry { ResourceId = rid, Quantity = qty });
                                    }
                                }
                            }
                            if (dayRewards.Count > 0) defs.Add(dayRewards);
                        }
                    }
                }
                catch { /* Fallback below */ }
            }

            if (defs.Count == 0)
            {
                defs.Add(new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-11", Quantity = 2 } });
                defs.Add(new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-11", Quantity = 1 } });
                defs.Add(new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-11", Quantity = 1 } });
                defs.Add(new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-01", Quantity = 5000 } });
                defs.Add(new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-11", Quantity = 1 } });
                defs.Add(new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-01", Quantity = 8000 } });
                defs.Add(new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-29", Quantity = 1 } });
            }
            else
            {
                _cachedDailyRewardDefs = defs;
            }

            return defs;
        }

        private static bool EnsureQuestPeriodsReset(OfflineBackendState state)
        {
            var dirty = false;
            var now = DateTime.UtcNow;
            var today = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var cal = CultureInfo.InvariantCulture.Calendar;
            var weekNum = cal.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            var weekKey = $"{now.Year}-W{weekNum:00}";

            if (!string.Equals(state.LastDailyQuestResetDate, today, StringComparison.Ordinal))
            {
                state.LastDailyQuestResetDate = today;
                state.DailyResourcesCollected = 0;
                state.DailyEggsClaimed = 0;
                state.DailyGoldSpent = 0;
                state.DailyGearUpgraded = 0;
                state.DailyCoalEarned = 0;
                state.DailyWaterEarned = 0;
                state.DailyStoneEarned = 0;
                state.DailyWoodEarned = 0;
                RemoveClaimedIdsForCategory(state, "daily");
                RemoveClaimedIdsForCategory(state, "battlepass_daily");
                dirty = true;
            }

            if (!string.Equals(state.LastWeeklyQuestResetKey, weekKey, StringComparison.Ordinal))
            {
                state.LastWeeklyQuestResetKey = weekKey;
                RemoveClaimedIdsForCategory(state, "weekly");
                RemoveClaimedIdsForCategory(state, "battlepass_weekly");
                dirty = true;
            }

            return dirty;
        }

        private static void RemoveClaimedIdsForCategory(OfflineBackendState state, string category)
        {
            var defs = LoadQuestDefsForCategory(category);
            foreach (var d in defs)
            {
                state.ClaimedAchievements.Remove(d.Id);
            }
        }

        private static Dictionary<string, List<RpcAchievement>> BuildAllAchievements(OfflineBackendState state)
        {
            var categories = new[]
            {
                "daily",
                "weekly",
                "challenges",
                "achievements",
                "battlepass_daily",
                "battlepass_weekly",
                "battlepass_level",
                "tutorial",
                "events"
            };

            var result = new Dictionary<string, List<RpcAchievement>>(StringComparer.OrdinalIgnoreCase);
            foreach (var cat in categories)
            {
                result[cat] = BuildCategoryAchievements(state, cat);
            }
            return result;
        }

        private static List<RpcAchievement> BuildCategoryAchievements(OfflineBackendState state, string category)
        {
            if (string.Equals(category, "battlepass_level", StringComparison.OrdinalIgnoreCase))
            {
                return BuildBattlePassLevelAchievements(state);
            }

            var defs = LoadQuestDefsForCategory(category);
            var enabledNonMetaCount = defs.Count(d => !d.IsMeta && !d.IsDisabled);
            var nowIso = DateTime.UtcNow.ToString("O");
            var minIso = DateTime.MinValue.ToString("O");
            var list = new List<RpcAchievement>(defs.Count);

            for (int i = 0; i < defs.Count; i++)
            {
                var def = defs[i];
                var effectiveTarget = def.IsMeta && enabledNonMetaCount > 0
                    ? Math.Min(Math.Max(1, def.Target), enabledNonMetaCount)
                    : Math.Max(1, def.Target);
                var progress = ComputeQuestProgress(state, def);
                var claimTime = state.ClaimedAchievements.TryGetValue(def.Id, out var ct) ? ct : minIso;
                var props = new
                {
                    is_meta = def.IsMeta,
                    is_disabled = def.IsDisabled,
                    difficulty = def.Difficulty ?? string.Empty,
                    abandon_cost = def.AbandonCost.Select(c => new { resource_id = c.ResourceId, quantity = c.Quantity }).ToList()
                };

                list.Add(new RpcAchievement
                {
                    Id = def.Id,
                    Name = def.Name,
                    Description = def.Description,
                    Category = def.Category,
                    Properties = JsonConvert.SerializeObject(props),
                    TimeKey = def.TimeKey ?? string.Empty,
                    Rewards = SerializeRewardEntries(def.Rewards),
                    Values = new List<RpcAchievementValue>
                    {
                        new RpcAchievementValue
                        {
                            Key = def.Id,
                            Value = progress,
                            Target = effectiveTarget
                        }
                    },
                    ClaimTime = claimTime,
                    CreateTime = nowIso,
                    Position = i + 1,
                    Challenging = string.Equals(def.Category, "challenges", StringComparison.OrdinalIgnoreCase) &&
                                  state.ActiveChallenges.Contains(def.Id)
                });
            }

            return list;
        }

        private static List<QuestDef> LoadQuestDefsForCategory(string category)
        {
            var cat = (category ?? string.Empty).Trim().ToLowerInvariant();
            if (_cachedQuestDefs.TryGetValue(cat, out var cached) && cached.Count > 0)
            {
                return cached;
            }

            var defs = new List<QuestDef>();
            switch (cat)
            {
                case "daily":
                    defs = LoadStandardQuestJson("Jsons/Quest_daily", "daily", "daily");
                    break;
                case "weekly":
                    defs = LoadStandardQuestJson("Jsons/Quest_weekly", "weekly", "weekly");
                    break;
                case "challenges":
                    defs = LoadStandardQuestJson("Jsons/Quest_challenges", "challenges", "challenge");
                    break;
                case "achievements":
                    defs = LoadStandardQuestJson("Jsons/Quest_achievements", "achievements", "lifetime");
                    break;
                case "battlepass_daily":
                    defs = LoadBattlePassQuestJson("Jsons/Quest_battlepass_daily", "battlepass_daily", "daily");
                    break;
                case "battlepass_weekly":
                    defs = LoadBattlePassQuestJson("Jsons/Quest_battlepass_weekly", "battlepass_weekly", "weekly");
                    break;
                case "tutorial":
                    defs = LoadTutorialQuestDefs();
                    break;
                case "events":
                    defs.Add(new QuestDef
                    {
                        Id = "offline-event-01",
                        Name = "Seeker's Welcome",
                        Description = "Begin your offline journey across the realm.",
                        Category = "events",
                        Target = 1,
                        TimeKey = "event",
                        Rewards = new List<LocalRewardEntry>
                        {
                            new LocalRewardEntry { ResourceId = "R-01", Quantity = 1000 },
                            new LocalRewardEntry { ResourceId = "R-02", Quantity = 50 }
                        }
                    });
                    break;
            }

            if (defs.Count == 0)
            {
                defs = BuildFallbackQuestDefs(cat);
            }
            else
            {
                _cachedQuestDefs[cat] = defs;
            }

            return defs;
        }

        private static List<QuestDef> LoadStandardQuestJson(string resourcePath, string category, string timeKey)
        {
            var list = new List<QuestDef>();
            var raw = OfflineStorageRepository.TryLoadResourceText(resourcePath);
            if (string.IsNullOrEmpty(raw)) return list;

            try
            {
                var arr = JObject.Parse(raw)["quests"] as JArray;
                if (arr == null) return list;

                foreach (var q in arr)
                {
                    var id = q["id"]?.ToString();
                    if (string.IsNullOrEmpty(id)) continue;

                    var desc = q["description"]?.ToString() ?? string.Empty;
                    var varVal = q["var"]?.Value<int>() ?? 0;
                    var target = varVal > 0 ? varVal : ParseTargetFromDescription(desc);
                    var rewards = ParseHumanRewardLines(q["reward"]?.ToString());
                    var abandon = ParseHumanRewardLines(q["abandon"]?.ToString());
                    var diff = (q["difficulty"]?.ToString() ?? string.Empty).Trim().ToLowerInvariant();

                    list.Add(new QuestDef
                    {
                        Id = id,
                        Name = q["name"]?.ToString() ?? id,
                        Description = desc,
                        Category = category,
                        Target = Math.Max(1, target),
                        TimeKey = timeKey,
                        IsMeta = MetaQuestIds.Contains(id),
                        IsDisabled = DisabledArenaQuestIds.Contains(id),
                        Difficulty = diff,
                        AbandonCost = abandon,
                        Rewards = rewards
                    });
                }
            }
            catch { /* Return partial/fallback */ }

            return list;
        }

        private static List<QuestDef> LoadBattlePassQuestJson(string resourcePath, string category, string timeKey)
        {
            var list = new List<QuestDef>();
            var raw = OfflineStorageRepository.TryLoadResourceText(resourcePath);
            if (string.IsNullOrEmpty(raw)) return list;

            try
            {
                var arr = JObject.Parse(raw)["quests"] as JArray;
                if (arr == null) return list;

                foreach (var q in arr)
                {
                    var id = q["id"]?.ToString();
                    if (string.IsNullOrEmpty(id)) continue;

                    var xpReward = Math.Max(1, q["reward"]?.Value<int>() ?? 85);
                    var target = Math.Max(1, q["var"]?.Value<int>() ?? 1);

                    list.Add(new QuestDef
                    {
                        Id = id,
                        Name = q["name"]?.ToString() ?? id,
                        Description = q["description"]?.ToString() ?? string.Empty,
                        Category = category,
                        Target = target,
                        TimeKey = timeKey,
                        IsMeta = MetaQuestIds.Contains(id),
                        IsDisabled = DisabledArenaQuestIds.Contains(id),
                        Rewards = new List<LocalRewardEntry>
                        {
                            new LocalRewardEntry { ResourceId = "R-41", Quantity = xpReward }
                        }
                    });
                }
            }
            catch { /* Return partial/fallback */ }

            return list;
        }

        private static List<QuestDef> LoadTutorialQuestDefs()
        {
            var rewardTable = new Dictionary<string, List<LocalRewardEntry>>(StringComparer.OrdinalIgnoreCase)
            {
                ["NV1"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "MSLT-01", Quantity = 1 }, new LocalRewardEntry { ResourceId = "BD-15", Quantity = 1 } },
                ["NV2"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "MSLT-02", Quantity = 1 }, new LocalRewardEntry { ResourceId = "BD-08", Quantity = 1 }, new LocalRewardEntry { ResourceId = "R-29", Quantity = 1 } },
                ["NV3"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-29", Quantity = 1 }, new LocalRewardEntry { ResourceId = "R-01", Quantity = 5000 } },
                ["NV4"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "MSLT-03", Quantity = 1 }, new LocalRewardEntry { ResourceId = "BD-02", Quantity = 1 } },
                ["NV5"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "MSLT-04", Quantity = 1 }, new LocalRewardEntry { ResourceId = "GFTE-06", Quantity = 1 } },
                ["NV6"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-11", Quantity = 10 }, new LocalRewardEntry { ResourceId = "BD-06", Quantity = 1 } },
                ["NV7"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-01", Quantity = 2000 }, new LocalRewardEntry { ResourceId = "R-31", Quantity = 3 }, new LocalRewardEntry { ResourceId = "GFTE-07", Quantity = 1 }, new LocalRewardEntry { ResourceId = "GFTE-03", Quantity = 1 } },
                ["NV8"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-02", Quantity = 50 }, new LocalRewardEntry { ResourceId = "R-30", Quantity = 1 } },
                ["NV9"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "GFTE-05", Quantity = 1 }, new LocalRewardEntry { ResourceId = "GFTE-04", Quantity = 1 } },
                ["NV10"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-29", Quantity = 1 }, new LocalRewardEntry { ResourceId = "R-02", Quantity = 100 } },
                ["NV11"] = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-31", Quantity = 5 }, new LocalRewardEntry { ResourceId = "R-02", Quantity = 100 } }
            };

            var list = new List<QuestDef>();
            var raw = OfflineStorageRepository.TryLoadResourceText("Jsons/BaseTutorial");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var missions = JObject.Parse(raw)["mission"] as JArray;
                    if (missions != null)
                    {
                        foreach (var m in missions)
                        {
                            var id = m["id"]?.ToString();
                            if (string.IsNullOrEmpty(id)) continue;
                            var title = m["en"]?["title"]?.ToString() ?? id;
                            var tasks = m["en"]?["tasks"] as JArray;
                            var desc = tasks != null && tasks.Count > 0 ? tasks[0]["content"]?.ToString() ?? title : title;
                            var rewards = rewardTable.TryGetValue(id, out var rw)
                                ? rw
                                : new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-01", Quantity = 500 } };

                            list.Add(new QuestDef
                            {
                                Id = id,
                                Name = title,
                                Description = desc,
                                Category = "tutorial",
                                Target = 1,
                                TimeKey = "tutorial",
                                Rewards = rewards
                            });
                        }
                    }
                }
                catch { /* Fallback below */ }
            }

            if (list.Count == 0)
            {
                foreach (var kv in rewardTable)
                {
                    list.Add(new QuestDef
                    {
                        Id = kv.Key,
                        Name = $"Tutorial {kv.Key}",
                        Description = $"Complete tutorial mission {kv.Key}.",
                        Category = "tutorial",
                        Target = 1,
                        TimeKey = "tutorial",
                        Rewards = kv.Value
                    });
                }
            }

            return list;
        }

        private static List<QuestDef> BuildFallbackQuestDefs(string category)
        {
            var list = new List<QuestDef>();
            switch (category)
            {
                case "daily":
                    list.Add(new QuestDef
                    {
                        Id = "81fca4df-5994-43a4-b82f-edd0ac64db76",
                        Name = "Good Morning",
                        Description = "Login today.",
                        Category = "daily",
                        Target = 1,
                        TimeKey = "daily",
                        Rewards = new List<LocalRewardEntry>
                        {
                            new LocalRewardEntry { ResourceId = "R-01", Quantity = 250 },
                            new LocalRewardEntry { ResourceId = "xp", Quantity = 5 }
                        }
                    });
                    list.Add(new QuestDef
                    {
                        Id = "4649c811-2f54-482b-a189-5959b7f6fefb",
                        Name = "Daily Harvest",
                        Description = "Claim resources (var) time.",
                        Category = "daily",
                        Target = 3,
                        TimeKey = "daily",
                        Rewards = new List<LocalRewardEntry>
                        {
                            new LocalRewardEntry { ResourceId = "R-01", Quantity = 250 },
                            new LocalRewardEntry { ResourceId = "xp", Quantity = 5 }
                        }
                    });
                    list.Add(new QuestDef
                    {
                        Id = "0a08432a-5d64-4092-9c33-254be9818ac8",
                        Name = "Daily Completion",
                        Description = "Complete (var) daily tasks.",
                        Category = "daily",
                        Target = 1,
                        TimeKey = "daily",
                        IsMeta = true,
                        Rewards = new List<LocalRewardEntry>
                        {
                            new LocalRewardEntry { ResourceId = "R-01", Quantity = 1200 },
                            new LocalRewardEntry { ResourceId = "R-02", Quantity = 20 },
                            new LocalRewardEntry { ResourceId = "xp", Quantity = 15 }
                        }
                    });
                    break;
                case "weekly":
                    list.Add(new QuestDef
                    {
                        Id = "aef72908-a861-4dc8-822c-ed5f8feda699",
                        Name = "One of the Locals",
                        Description = "Login on (var) days of the week.",
                        Category = "weekly",
                        Target = 7,
                        TimeKey = "weekly",
                        Rewards = new List<LocalRewardEntry>
                        {
                            new LocalRewardEntry { ResourceId = "R-01", Quantity = 1500 },
                            new LocalRewardEntry { ResourceId = "R-21", Quantity = 1 }
                        }
                    });
                    break;
                case "challenges":
                    list.Add(new QuestDef
                    {
                        Id = "4c28e1a2-1f75-4bf0-8fed-743cfae7bd57",
                        Name = "Survivor",
                        Description = "Survive to at least Wave 3 in Wave Defense.",
                        Category = "challenges",
                        Target = 3,
                        TimeKey = "challenge",
                        Difficulty = "easy",
                        AbandonCost = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-02", Quantity = 5 } },
                        Rewards = new List<LocalRewardEntry>
                        {
                            new LocalRewardEntry { ResourceId = "R-01", Quantity = 1000 },
                            new LocalRewardEntry { ResourceId = "R-11", Quantity = 2 }
                        }
                    });
                    break;
                case "achievements":
                    list.Add(new QuestDef
                    {
                        Id = "f38fac8e-ac03-4c01-a902-22847ad6eb52",
                        Name = "Fighter I",
                        Description = "Win any match.",
                        Category = "achievements",
                        Target = 1,
                        TimeKey = "lifetime",
                        Rewards = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-31", Quantity = 1 } }
                    });
                    list.Add(new QuestDef
                    {
                        Id = "ce3fa46d-10ba-477e-a7c5-50634e843c8d",
                        Name = "Baby Step",
                        Description = "Complete the tutorial.",
                        Category = "achievements",
                        Target = 1,
                        TimeKey = "lifetime",
                        Rewards = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-29", Quantity = 1 } }
                    });
                    break;
                case "battlepass_daily":
                    list.Add(new QuestDef
                    {
                        Id = "2adee3e0-1934-43dc-9456-9f947f67d9c1",
                        Name = "The Witcher",
                        Description = "Defeat (var) Enemies.",
                        Category = "battlepass_daily",
                        Target = 20,
                        TimeKey = "daily",
                        Rewards = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-41", Quantity = 85 } }
                    });
                    break;
                case "battlepass_weekly":
                    list.Add(new QuestDef
                    {
                        Id = "7717d024-d3e4-4ddf-8b63-d73b92aefc8d",
                        Name = "Adventurer",
                        Description = "Play (var) Campaign battles of any difficulty.",
                        Category = "battlepass_weekly",
                        Target = 5,
                        TimeKey = "weekly",
                        Rewards = new List<LocalRewardEntry> { new LocalRewardEntry { ResourceId = "R-41", Quantity = 265 } }
                    });
                    break;
            }
            return list;
        }

        private static List<LocalRewardEntry> ParseHumanRewardLines(string raw)
        {
            var list = new List<LocalRewardEntry>();
            if (string.IsNullOrWhiteSpace(raw)) return list;

            var lines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                var qty = 1;
                var m = Regex.Match(line, @"^(\d+)\s+(.*)$");
                var namePart = line;
                if (m.Success)
                {
                    int.TryParse(m.Groups[1].Value, out qty);
                    namePart = m.Groups[2].Value.Trim();
                }

                var lower = namePart.ToLowerInvariant();
                string rid = null;
                if (lower.Contains("gold")) rid = "R-01";
                else if (lower.Contains("crystal")) rid = "R-02";
                else if (lower.Contains("smithing iron")) rid = "R-11";
                else if (lower.Contains("weapon blueprint")) rid = "R-20";
                else if (lower.Contains("armor blueprint")) rid = "R-21";
                else if (lower.Contains("ring blueprint")) rid = "R-22";
                else if (lower.Contains("talisman blueprint")) rid = "R-23";
                else if (lower.Contains("sacred egg") || lower.Contains("hero egg")) rid = "R-29";
                else if (lower.Contains("blacksmith hammer")) rid = "R-30";
                else if (lower.Contains("rune talisman") || lower.Contains("rune ticket")) rid = "R-31";
                else if (lower.Contains("hero xp")) rid = "xp";
                else if (lower.Contains("task point")) rid = "point";

                if (!string.IsNullOrEmpty(rid) && qty > 0)
                {
                    list.Add(new LocalRewardEntry { ResourceId = rid, Quantity = qty });
                }
            }

            return list;
        }

        private static int ParseTargetFromDescription(string desc)
        {
            if (string.IsNullOrEmpty(desc)) return 1;
            var m = Regex.Match(desc, @"\b(\d+)\b");
            if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n > 0)
            {
                return n;
            }
            return 1;
        }

        public Task<bool> MarkTutorialMissionCompleted(ISession session, string missionId)
        {
            if (string.IsNullOrWhiteSpace(missionId)) return Task.FromResult(false);
            var trimmed = missionId.Trim().ToUpperInvariant();
            bool mutated = false;
            lock (_lock)
            {
                var state = _storage.LoadOrCreateState();
                state.AchievementProgress ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                if (!state.AchievementProgress.TryGetValue(trimmed, out var cur) || cur < 1)
                {
                    state.AchievementProgress[trimmed] = 1;
                    _storage.SaveState(state);
                    mutated = true;
                }
            }
            if (mutated) NotifyDomain("base", "MarkTutorialMissionCompleted");
            return Task.FromResult(true);
        }

        private static bool HasClearedCampaignStage(OfflineBackendState state, string stageId)
        {
            if (state == null || string.IsNullOrEmpty(stageId)) return false;

            if (state.ClaimedCampaignRewards != null &&
                state.ClaimedCampaignRewards.Any(k => !string.IsNullOrEmpty(k) && k.IndexOf(stageId, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }

            if (state.MatchHistory != null &&
                state.MatchHistory.Any(m =>
                    m != null &&
                    m.StatusCode == 1 &&
                    string.Equals(m.GameMode, "campaign", StringComparison.OrdinalIgnoreCase) &&
                    ((!string.IsNullOrEmpty(m.Metadata) && m.Metadata.IndexOf(stageId, StringComparison.OrdinalIgnoreCase) >= 0) ||
                     (!string.IsNullOrEmpty(m.MatchId) && m.MatchId.IndexOf(stageId, StringComparison.OrdinalIgnoreCase) >= 0))))
            {
                return true;
            }

            return false;
        }

        private static int ComputeQuestProgress(OfflineBackendState state, QuestDef def)
        {
            var computed = 0;
            var id = def.Id;
            var descLower = (def.Description ?? string.Empty).ToLowerInvariant();
            var cat = (def.Category ?? string.Empty).ToLowerInvariant();

            if (cat == "tutorial")
            {
                var saved = state.AchievementProgress != null && state.AchievementProgress.TryGetValue(id, out var prog) ? prog : 0;
                switch (id.ToUpperInvariant())
                {
                    case "NV1": computed = HasClearedCampaignStage(state, "MS-01") ? 1 : 0; break;
                    case "NV2":
                        computed = state.TotalRunesAcquired > 0 &&
                                   state.Resources.Any(r =>
                                       r != null &&
                                       string.Equals(r.ResourceId, "BD-15", StringComparison.OrdinalIgnoreCase) &&
                                       !string.IsNullOrEmpty(r.Slot)) ? 1 : 0;
                        break;
                    case "NV3": computed = state.TotalEggsClaimed > 0 ? 1 : 0; break;
                    case "NV4": computed = HasClearedCampaignStage(state, "MS-03") ? 1 : 0; break;
                    case "NV5":
                        computed = state.Resources.Any(r =>
                            r != null &&
                            string.Equals(r.ResourceId, "BD-02", StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrEmpty(r.Slot) &&
                            r.Units != null && r.Units.Any()) ? 1 : 0;
                        break;
                    case "NV6": computed = state.TotalGearUpgraded > 0 ? 1 : 0; break;
                    case "NV7": computed = HasClearedCampaignStage(state, "MS-06") ? 1 : 0; break;
                    case "NV8":
                        computed = state.MatchHistory != null && state.MatchHistory.Any(m =>
                            m != null &&
                            m.StatusCode == 1 &&
                            string.Equals(m.GameMode, "tower", StringComparison.OrdinalIgnoreCase)) ? 1 : 0;
                        break;
                    case "NV9": computed = HasClearedCampaignStage(state, "MS-10") ? 1 : 0; break;
                    case "NV10": computed = HasClearedCampaignStage(state, "MS-13") ? 1 : 0; break;
                    case "NV11": computed = state.MaxWaveDefense > 0 ? 1 : 0; break;
                }
                return Math.Max(saved, computed);
            }
            else if (def.IsMeta)
            {
                var targetCat = cat == "daily" ? "daily"
                    : cat == "weekly" ? "weekly"
                    : cat == "battlepass_daily" ? "battlepass_daily"
                    : "battlepass_weekly";
                var siblings = LoadQuestDefsForCategory(targetCat);
                computed = siblings.Count(s => !s.IsMeta && !s.IsDisabled && state.ClaimedAchievements.ContainsKey(s.Id));
            }
            else if (string.Equals(id, "81fca4df-5994-43a4-b82f-edd0ac64db76", StringComparison.OrdinalIgnoreCase))
            {
                computed = 1; // Daily Login
            }
            else if (descLower.Contains("login"))
            {
                computed = Math.Max(1, state.TotalDaysUp);
            }
            else if (descLower.Contains("complete the tutorial"))
            {
                var tutIds = new[] { "NV1", "NV2", "NV3", "NV4", "NV5", "NV6" };
                computed = tutIds.All(t => state.ClaimedAchievements.ContainsKey(t)) ? 1 : 0;
            }
            else if (descLower.Contains("claim at least") && descLower.Contains("egg"))
            {
                computed = cat == "daily" ? state.DailyEggsClaimed : state.TotalEggsClaimed;
            }
            else if (descLower.Contains("claim resources"))
            {
                computed = state.DailyResourcesCollected;
            }
            else if (descLower.Contains("spend") && (descLower.Contains("gold") || descLower.Contains("<resource: 1>")))
            {
                computed = cat == "daily" ? state.DailyGoldSpent : state.TotalGoldSpent;
            }
            else if (descLower.Contains("wave defense") || descLower.Contains("waves"))
            {
                computed = state.MaxWaveDefense;
            }
            else if (descLower.Contains("earn") && descLower.Contains("<resource: 5>") || descLower.Contains("coal"))
            {
                computed = state.DailyCoalEarned;
            }
            else if (descLower.Contains("earn") && descLower.Contains("<resource: 4>") || descLower.Contains("water"))
            {
                computed = state.DailyWaterEarned;
            }
            else if (descLower.Contains("earn") && descLower.Contains("<resource: 6>") || descLower.Contains("stone"))
            {
                computed = state.DailyStoneEarned;
            }
            else if (descLower.Contains("earn") && descLower.Contains("<resource: 3>") || descLower.Contains("wood"))
            {
                computed = state.DailyWoodEarned;
            }
            else if (descLower.Contains("different heroes"))
            {
                computed = state.Resources
                    .Where(r => string.Equals(r.Category, "unit", StringComparison.OrdinalIgnoreCase))
                    .Select(r => r.ResourceId)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();
            }
            else if (descLower.Contains("recruit a hero"))
            {
                computed = state.TotalEggsClaimed;
            }
            else if (descLower.Contains("new runes"))
            {
                computed = state.TotalRunesAcquired;
            }
            else if (descLower.Contains("upgrade") && descLower.Contains("lv."))
            {
                var m = Regex.Match(descLower, @"lv\.(\d+)");
                var reqLv = m.Success && int.TryParse(m.Groups[1].Value, out var lv) ? lv : 2;
                computed = state.GearLevels.Count(g => g.Level >= reqLv);
            }
            else if (descLower.Contains("upgrade") && (descLower.Contains("gear") || descLower.Contains("equipment")))
            {
                computed = cat == "battlepass_daily" ? state.DailyGearUpgraded : state.TotalGearUpgraded;
            }
            else if (descLower.Contains("campaign"))
            {
                computed = state.ClaimedCampaignRewards.Count;
            }
            else if (descLower.Contains("tower"))
            {
                computed = state.MatchHistory.Count(m => string.Equals(m.GameMode, "Tower", StringComparison.OrdinalIgnoreCase));
            }
            else if (descLower.Contains("match") || descLower.Contains("battles") || descLower.Contains("defeat"))
            {
                computed = state.MatchHistory.Count;
            }
            else if (cat == "events")
            {
                computed = 1;
            }

            if (state.AchievementProgress != null && state.AchievementProgress.TryGetValue(id, out var stored))
            {
                computed = Math.Max(computed, stored);
            }

            return Math.Max(0, computed);
        }

        private static List<RpcAchievement> BuildBattlePassLevelAchievements(OfflineBackendState state)
        {
            var bp = state.BattlePasses.FirstOrDefault() ?? OfflineStorageRepository.CreateDefaultBattlePass();
            var maxLevel = ReadBattlePassMaxLevel(bp);
            var isPremium = IsBattlePassPremiumUnlocked(bp);
            var nowIso = DateTime.UtcNow.ToString("O");
            var minIso = DateTime.MinValue.ToString("O");
            var list = new List<RpcAchievement>(maxLevel * 2);

            for (int lv = 1; lv <= maxLevel; lv++)
            {
                var freeId = $"bp-{lv}-free";
                var freeRewards = new List<LocalRewardEntry>
                {
                    new LocalRewardEntry { ResourceId = "R-01", Quantity = 250 * lv },
                    new LocalRewardEntry { ResourceId = lv % 5 == 0 ? "R-31" : "R-11", Quantity = lv % 5 == 0 ? 1 : 2 }
                };
                list.Add(new RpcAchievement
                {
                    Id = freeId,
                    Name = $"Battle Pass Tier {lv} (Free)",
                    Description = $"Reach Battle Pass Level {lv}.",
                    Category = "battlepass_level",
                    Properties = JsonConvert.SerializeObject(new { Level = lv.ToString(CultureInfo.InvariantCulture), IsPremium = false }),
                    TimeKey = "season",
                    Rewards = SerializeRewardEntries(freeRewards),
                    Values = new List<RpcAchievementValue>
                    {
                        new RpcAchievementValue { Key = "bp_level", Value = bp.Level, Target = lv }
                    },
                    ClaimTime = state.ClaimedAchievements.TryGetValue(freeId, out var fct) ? fct : minIso,
                    CreateTime = nowIso,
                    Position = lv * 2 - 1,
                    Challenging = false
                });

                var premId = $"bp-{lv}-prem";
                var premRewards = new List<LocalRewardEntry>
                {
                    new LocalRewardEntry { ResourceId = "R-02", Quantity = 15 + (lv * 5) },
                    new LocalRewardEntry { ResourceId = lv % 10 == 0 ? "R-29" : (lv % 3 == 0 ? "R-30" : "R-31"), Quantity = 1 }
                };
                list.Add(new RpcAchievement
                {
                    Id = premId,
                    Name = $"Battle Pass Tier {lv} (Premium)",
                    Description = $"Unlock Premium and reach Battle Pass Level {lv}.",
                    Category = "battlepass_level",
                    Properties = JsonConvert.SerializeObject(new { Level = lv.ToString(CultureInfo.InvariantCulture), IsPremium = true }),
                    TimeKey = "season",
                    Rewards = SerializeRewardEntries(premRewards),
                    Values = new List<RpcAchievementValue>
                    {
                        new RpcAchievementValue { Key = "bp_level_prem", Value = isPremium ? bp.Level : 0, Target = lv }
                    },
                    ClaimTime = state.ClaimedAchievements.TryGetValue(premId, out var pct) ? pct : minIso,
                    CreateTime = nowIso,
                    Position = lv * 2,
                    Challenging = false
                });
            }

            return list;
        }

        private static List<RpcAchievement> BuildHeroLevelAchievements(OfflineBackendState state)
        {
            var nowIso = DateTime.UtcNow.ToString("O");
            var minIso = DateTime.MinValue.ToString("O");
            var list = new List<RpcAchievement>(30);

            for (int lv = 1; lv <= 30; lv++)
            {
                var id = lv.ToString(CultureInfo.InvariantCulture);
                var rewards = BuildHeroLevelRewards(lv);
                list.Add(new RpcAchievement
                {
                    Id = id,
                    Name = $"Level {lv}",
                    Description = "[]",
                    Category = "hero_level",
                    Properties = "{}",
                    TimeKey = "lifetime",
                    Rewards = SerializeRewardEntries(rewards),
                    Values = new List<RpcAchievementValue>
                    {
                        new RpcAchievementValue { Key = "hero_level", Value = state.Hero.Level, Target = lv }
                    },
                    ClaimTime = state.ClaimedHeroLevels.TryGetValue(id, out var ct) ? ct : minIso,
                    CreateTime = nowIso,
                    Position = lv,
                    Challenging = false
                });
            }

            return list;
        }

        private static List<LocalRewardEntry> BuildHeroLevelRewards(int level)
        {
            var rewards = new List<LocalRewardEntry>
            {
                new LocalRewardEntry { ResourceId = "R-01", Quantity = level * 500 },
                new LocalRewardEntry { ResourceId = "R-02", Quantity = 10 + (level * 5) },
                new LocalRewardEntry { ResourceId = "R-11", Quantity = 2 + (level / 2) }
            };
            if (level % 5 == 0)
            {
                rewards.Add(new LocalRewardEntry { ResourceId = "R-29", Quantity = 1 });
                rewards.Add(new LocalRewardEntry { ResourceId = "R-31", Quantity = 2 });
            }
            else if (level % 3 == 0)
            {
                rewards.Add(new LocalRewardEntry { ResourceId = "R-30", Quantity = 1 });
            }
            return rewards;
        }

        private static string SerializeRewardEntries(List<LocalRewardEntry> entries)
        {
            var arr = entries.Select(e => new { resource_id = e.ResourceId, quantity = e.Quantity }).ToList();
            return JsonConvert.SerializeObject(arr);
        }

        private static List<LocalRewardEntry> ParseRewardEntriesJson(string json)
        {
            var list = new List<LocalRewardEntry>();
            if (string.IsNullOrWhiteSpace(json)) return list;
            try
            {
                var arr = JArray.Parse(json);
                foreach (var item in arr)
                {
                    var rid = item["resource_id"]?.ToString();
                    var qty = item["quantity"]?.Value<int>() ?? 0;
                    if (!string.IsNullOrEmpty(rid) && qty > 0)
                    {
                        list.Add(new LocalRewardEntry { ResourceId = rid, Quantity = qty });
                    }
                }
            }
            catch { /* Ignore invalid JSON */ }
            return list;
        }

        private static bool GrantLocalReward(OfflineBackendState state, string resourceId, int quantity)
        {
            if (string.IsNullOrEmpty(resourceId) || quantity <= 0) return false;
            if (string.Equals(resourceId, "point", StringComparison.OrdinalIgnoreCase)) return false;

            if (string.Equals(resourceId, "xp", StringComparison.OrdinalIgnoreCase))
            {
                state.Hero.Xp += quantity;
                while (state.Hero.Xp >= Math.Max(1, state.Hero.NextXp))
                {
                    state.Hero.Xp -= Math.Max(1, state.Hero.NextXp);
                    state.Hero.Level++;
                    state.Hero.NextXp = state.Hero.Level * 100;
                }
                state.Castle.HeroLevel = state.Hero.Level;
                return true;
            }

            if (string.Equals(resourceId, "R-41", StringComparison.OrdinalIgnoreCase))
            {
                AddResource(state, "R-41", quantity);
                var bp = state.BattlePasses.FirstOrDefault();
                if (bp != null)
                {
                    var maxLevel = ReadBattlePassMaxLevel(bp);
                    var xpRes = state.Resources.FirstOrDefault(r => string.Equals(r.ResourceId, "R-41", StringComparison.OrdinalIgnoreCase));
                    while (xpRes != null && xpRes.Count >= 1000 && bp.Level < maxLevel)
                    {
                        xpRes.Count -= 1000;
                        bp.Level++;
                    }
                }
                return true;
            }

            var upperId = resourceId.Trim().ToUpperInvariant();
            if (upperId.StartsWith("MSLT", StringComparison.Ordinal))
            {
                state.Castle ??= new RpcCastle { Level = 1, HeroLevel = state.Hero?.Level ?? 1, Locations = new List<string>(), Slots = new List<string>() };
                var slots = state.Castle.Slots?.ToList() ?? new List<string>();
                var unlocked = 0;
                foreach (var slot in OfflineStorageRepository.CanonicalLevel1Slots)
                {
                    if (unlocked >= quantity) break;
                    if (!slots.Any(s => string.Equals(s, slot, StringComparison.OrdinalIgnoreCase)))
                    {
                        slots.Add(slot);
                        unlocked++;
                    }
                }
                state.Castle.Slots = slots;
                return true;
            }

            if (upperId.StartsWith("BD-", StringComparison.Ordinal))
            {
                var normalizedId = OfflineStorageRepository.NormalizeBuildingResourceId(upperId);
                var now = DateTime.UtcNow.ToString("O");
                for (int i = 0; i < quantity; i++)
                {
                    var uniqueId = NextUniqueResourceId(state, "bld");
                    state.Resources.Add(OfflineStorageRepository.CreateBuildingInstance(uniqueId, normalizedId, string.Empty, now));
                }
                return true;
            }

            if (upperId.StartsWith("GFTE-", StringComparison.Ordinal))
            {
                var now = DateTime.UtcNow.ToString("O");
                if (!state.Resources.Any(r =>
                    r != null &&
                    string.Equals(r.Category, "feature", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(r.ResourceId, upperId, StringComparison.OrdinalIgnoreCase)))
                {
                    var uniqueId = NextUniqueResourceId(state, "feat");
                    state.Resources.Add(new RpcResource
                    {
                        Id = uniqueId,
                        ResourceId = upperId,
                        Name = upperId,
                        Category = "feature",
                        Count = 1,
                        Star = 1,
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
                }

                state.Castle ??= new RpcCastle { Level = 1, HeroLevel = state.Hero?.Level ?? 1, Locations = new List<string>(), Slots = new List<string>() };
                var slots = state.Castle.Slots?.ToList() ?? new List<string>();

                if (string.Equals(upperId, "GFTE-06", StringComparison.OrdinalIgnoreCase))
                {
                    if (!slots.Any(s => string.Equals(s, "2,-1", StringComparison.OrdinalIgnoreCase)))
                    {
                        slots.Add("2,-1");
                    }
                    if (!state.Resources.Any(r =>
                        r != null &&
                        string.Equals(r.Category, "building", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(r.ResourceId, "BD-11", StringComparison.OrdinalIgnoreCase)))
                    {
                        var uniqueBldId = NextUniqueResourceId(state, "bld");
                        state.Resources.Add(OfflineStorageRepository.CreateBuildingInstance(uniqueBldId, "BD-11", "2,-1", now));
                    }
                }
                else if (string.Equals(upperId, "GFTE-04", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(upperId, "GFTE-05", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var slot in OfflineStorageRepository.CanonicalLevel1Slots)
                    {
                        if (!slots.Any(s => string.Equals(s, slot, StringComparison.OrdinalIgnoreCase)))
                        {
                            slots.Add(slot);
                        }
                    }
                }

                state.Castle.Slots = slots;

                return true;
            }

            AddResource(state, resourceId, quantity);
            return true;
        }

        private static string NextUniqueResourceId(OfflineBackendState state, string prefix)
        {
            string candidate;
            do
            {
                state.NextSequenceId++;
                candidate = $"{prefix}-{state.NextSequenceId:D3}";
            }
            while (state.Resources.Any(r => r != null && string.Equals(r.Id, candidate, StringComparison.OrdinalIgnoreCase)));
            return candidate;
        }

        private static bool IsAchievementDisabled(RpcAchievement ach)
        {
            if (ach == null || string.IsNullOrWhiteSpace(ach.Properties)) return false;
            try
            {
                return JObject.Parse(ach.Properties)["is_disabled"]?.Value<bool>() ?? false;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsAchievementClaimable(RpcAchievement ach)
        {
            if (ach == null || ach.Values == null) return false;
            var values = ach.Values.ToList();
            if (values.Count == 0) return false;
            if (!values.All(v => v != null && v.Value >= v.Target)) return false;
            if (string.Equals(ach.TimeKey, "challenge", StringComparison.OrdinalIgnoreCase) && !ach.Challenging)
            {
                return false;
            }
            return true;
        }

        private static BattlePass FindBattlePass(OfflineBackendState state, string battlePassId)
        {
            if (state?.BattlePasses == null || state.BattlePasses.Count == 0) return null;
            if (string.IsNullOrWhiteSpace(battlePassId)) return state.BattlePasses.Last();
            return state.BattlePasses.FirstOrDefault(b => string.Equals(b.Id, battlePassId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsBattlePassPremiumUnlocked(BattlePass bp)
        {
            if (bp == null || string.IsNullOrWhiteSpace(bp.PremiumTime)) return false;
            return DateTime.TryParse(bp.PremiumTime, out var dt) && dt.Date != DateTime.MinValue.Date;
        }

        private static int ReadBattlePassMaxLevel(BattlePass bp)
        {
            if (bp == null || string.IsNullOrWhiteSpace(bp.Properties)) return 30;
            try
            {
                return Math.Max(1, JObject.Parse(bp.Properties)["max_level"]?.Value<int>() ?? 30);
            }
            catch
            {
                return 30;
            }
        }

        private static int ReadBattlePassCost(BattlePass bp, string propKey, int fallbackCost, out string resourceId)
        {
            resourceId = "R-02";
            if (bp == null || string.IsNullOrWhiteSpace(bp.Properties)) return fallbackCost;
            try
            {
                var first = (JObject.Parse(bp.Properties)[propKey] as JArray)?.FirstOrDefault();
                if (first != null)
                {
                    var id = first["Id"]?.ToString() ?? first["id"]?.ToString();
                    var qty = first["Quantity"]?.Value<int>() ?? first["quantity"]?.Value<int>() ?? fallbackCost;
                    if (!string.IsNullOrEmpty(id)) resourceId = id;
                    return Math.Max(0, qty);
                }
            }
            catch { /* Use fallback */ }
            return fallbackCost;
        }

        private static int ReadBattlePassBonusLevels(BattlePass bp)
        {
            if (bp == null || string.IsNullOrWhiteSpace(bp.Properties)) return 10;
            try
            {
                var first = (JObject.Parse(bp.Properties)["unlock_premium_plus_reward"] as JArray)?.FirstOrDefault();
                if (first != null)
                {
                    return Math.Max(0, first["Quantity"]?.Value<int>() ?? first["quantity"]?.Value<int>() ?? 10);
                }
            }
            catch { /* Use fallback */ }
            return 10;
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
