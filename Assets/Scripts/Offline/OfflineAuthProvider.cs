using System;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    /// <summary>
    /// Deterministic local player authentication and profile provider with zero network activity.
    /// </summary>
    public sealed class OfflineAuthProvider
    {
        public const string DefaultUserId = "offline-player-001";
        public const string DefaultUsername = "Seeker";
        public const string DefaultDisplayName = "Seeker";
        public const string DefaultEmail = "offline@local";
        public const string DefaultAvatarUrl = "0";
        public const int DefaultAvatarFrame = 0;

        public sealed class TowerBotProfile
        {
            public string UserId;
            public string Username;
            public string DisplayName;
            public string AvatarUrl;
            public int AvatarFrame;
            public int Level;
            public int Rank;
            public int Power;
            public string[] UnitResourceIds;
            public string[] UnitInstanceIds;
        }

        public static readonly TowerBotProfile[] SeededTowerBots =
        {
            new TowerBotProfile
            {
                UserId = "tower-bot-001",
                Username = "VanguardBoss",
                DisplayName = "Astra Vanguard",
                AvatarUrl = "1",
                AvatarFrame = 3,
                Level = 12,
                Rank = 1,
                Power = 4800,
                UnitResourceIds = new[] { "U-01", "U-02", "U-03" },
                UnitInstanceIds = new[] { "tower-bot-001-u1", "tower-bot-001-u2", "tower-bot-001-u3" }
            },
            new TowerBotProfile
            {
                UserId = "tower-bot-002",
                Username = "FrostWarden",
                DisplayName = "Frost Warden",
                AvatarUrl = "2",
                AvatarFrame = 2,
                Level = 9,
                Rank = 2,
                Power = 3600,
                UnitResourceIds = new[] { "U-03", "U-07", "U-12" },
                UnitInstanceIds = new[] { "tower-bot-002-u1", "tower-bot-002-u2", "tower-bot-002-u3" }
            },
            new TowerBotProfile
            {
                UserId = "tower-bot-003",
                Username = "IronCentaur",
                DisplayName = "Iron Centaur",
                AvatarUrl = "3",
                AvatarFrame = 1,
                Level = 6,
                Rank = 3,
                Power = 2600,
                UnitResourceIds = new[] { "U-02", "U-05", "U-06" },
                UnitInstanceIds = new[] { "tower-bot-003-u1", "tower-bot-003-u2", "tower-bot-003-u3" }
            },
            new TowerBotProfile
            {
                UserId = "tower-bot-004",
                Username = "ScoutInitiate",
                DisplayName = "Scout Initiate",
                AvatarUrl = "0",
                AvatarFrame = 0,
                Level = 3,
                Rank = 4,
                Power = 1600,
                UnitResourceIds = new[] { "U-01", "U-05", "U-11" },
                UnitInstanceIds = new[] { "tower-bot-004-u1", "tower-bot-004-u2", "tower-bot-004-u3" }
            }
        };

        public static TowerBotProfile FindTowerBot(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            for (int i = 0; i < SeededTowerBots.Length; i++)
            {
                if (string.Equals(SeededTowerBots[i].UserId, userId, StringComparison.OrdinalIgnoreCase))
                {
                    return SeededTowerBots[i];
                }
            }
            return null;
        }

        private static readonly Lazy<OfflineAuthProvider> _default =
            new Lazy<OfflineAuthProvider>(() => new OfflineAuthProvider(OfflineStorageRepository.Default));

        public static OfflineAuthProvider Default => _default.Value;

        private readonly OfflineStorageRepository _storage;
        private OfflineSession _session;

        public ISession CurrentSession => GetSession();

        public OfflineAuthProvider(OfflineStorageRepository storage = null)
        {
            _storage = storage;
            _session = CreateSession();
        }

        public ISession GetSession()
        {
            var profile = _storage?.LoadOrCreateState().Profile;
            var username = !string.IsNullOrEmpty(profile?.Username) ? profile.Username : DefaultUsername;
            if (_session == null || _session.Username != username)
            {
                _session = CreateSession(username);
            }
            return _session;
        }

        public IApiAccount GetAccount()
        {
            var state = _storage?.LoadOrCreateState();
            var profile = state?.Profile;
            var hero = state?.Hero;

            var userId = !string.IsNullOrEmpty(profile?.UserId) ? profile.UserId : DefaultUserId;
            var username = !string.IsNullOrEmpty(profile?.Username) ? profile.Username : DefaultUsername;
            var displayName = !string.IsNullOrEmpty(profile?.DisplayName) ? profile.DisplayName : DefaultDisplayName;
            var avatarUrl = !string.IsNullOrEmpty(profile?.AvatarUrl) ? profile.AvatarUrl : DefaultAvatarUrl;
            var avatarFrame = profile?.AvatarFrame ?? DefaultAvatarFrame;
            var avatarFrameUrl = !string.IsNullOrEmpty(profile?.AvatarFrameUrl) ? profile.AvatarFrameUrl : avatarFrame.ToString();
            var langTag = !string.IsNullOrEmpty(profile?.LangTag) ? profile.LangTag : "en";
            var level = hero?.Level > 0 ? hero.Level : 1;
            var xp = hero?.Xp ?? 0;

            return new ApiAccount
            {
                User = new ApiUser
                {
                    Id = userId,
                    Username = username,
                    DisplayName = displayName,
                    AvatarUrl = avatarUrl,
                    AvatarFrameUrl = avatarFrameUrl,
                    LangTag = langTag,
                    Metadata = JsonConvert.SerializeObject(new { avatar_frame_url = avatarFrame }),
                    Online = true
                },
                Email = profile?.Email ?? DefaultEmail,
                CustomId = userId,
                Devices = Array.Empty<IApiDevice>(),
                Wallet = JsonConvert.SerializeObject(new { xp, level })
            };
        }

        public IApiUser GetUser(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            var account = GetAccount();
            if (string.Equals(userId, account.User.Id, StringComparison.OrdinalIgnoreCase))
            {
                return account.User;
            }
            var bot = FindTowerBot(userId);
            if (bot != null)
            {
                return new ApiUser
                {
                    Id = bot.UserId,
                    Username = bot.Username,
                    DisplayName = bot.DisplayName,
                    AvatarUrl = bot.AvatarUrl,
                    AvatarFrameUrl = bot.AvatarFrame.ToString(),
                    LangTag = "en",
                    Metadata = JsonConvert.SerializeObject(new { avatar_frame_url = bot.AvatarFrame }),
                    Online = false
                };
            }
            return null;
        }

        public void UpdateAccount(
            string username = null,
            string displayName = null,
            string avatarUrl = null,
            string avatarFrameUrl = null,
            string langTag = null)
        {
            if (_storage == null) return;
            var state = _storage.LoadOrCreateState();
            state.Profile ??= new OfflineProfileState();

            if (!string.IsNullOrEmpty(username)) state.Profile.Username = username;
            if (!string.IsNullOrEmpty(displayName)) state.Profile.DisplayName = displayName;
            if (!string.IsNullOrEmpty(avatarUrl)) state.Profile.AvatarUrl = avatarUrl;
            if (!string.IsNullOrEmpty(avatarFrameUrl))
            {
                state.Profile.AvatarFrameUrl = avatarFrameUrl;
                if (int.TryParse(avatarFrameUrl, out var frameId))
                {
                    state.Profile.AvatarFrame = frameId;
                }
            }
            if (!string.IsNullOrEmpty(langTag)) state.Profile.LangTag = langTag;

            _storage.SaveState(state);
            _session = CreateSession(state.Profile.Username);
        }

        private static OfflineSession CreateSession(string username = DefaultUsername)
        {
            return new OfflineSession
            {
                UserId = DefaultUserId,
                Username = string.IsNullOrEmpty(username) ? DefaultUsername : username,
                AuthToken = "offline-auth-token",
                RefreshToken = "offline-refresh-token",
                Created = false,
                ExpireTime = 4102444800L,
                RefreshExpireTime = 4102444800L
            };
        }
    }
}
