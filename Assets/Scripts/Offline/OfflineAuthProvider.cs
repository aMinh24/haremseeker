using System;
using Newtonsoft.Json;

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
                    AvatarFrameUrl = avatarFrame.ToString(),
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
            if (!string.IsNullOrEmpty(avatarFrameUrl) && int.TryParse(avatarFrameUrl, out var frameId))
            {
                state.Profile.AvatarFrame = frameId;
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
