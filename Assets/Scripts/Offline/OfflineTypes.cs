using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    public class OfflineSession : ISession
    {
        public string AuthToken { get; set; } = "offline-auth-token";
        public string RefreshToken { get; set; } = "offline-refresh-token";
        public string UserId { get; set; } = OfflineAuthProvider.DefaultUserId;
        public string Username { get; set; } = OfflineAuthProvider.DefaultUsername;
        public bool Created { get; set; } = false;
        public bool IsExpired => false;
        public bool IsRefreshExpired => false;
        public long ExpireTime { get; set; } = 4102444800L; // 2100-01-01T00:00:00Z
        public long CreateTime { get; set; } = 1704067200L; // 2024-01-01T00:00:00Z
        public long RefreshExpireTime { get; set; } = 4102444800L;
        public IDictionary<string, string> Vars { get; set; } = new Dictionary<string, string>();

        public bool HasExpired(DateTime dateTime) => false;
        public bool HasRefreshExpired(DateTime dateTime) => false;

        public override string ToString()
        {
            return $"OfflineSession(UserId={UserId}, Username={Username})";
        }
    }

    public static class Session
    {
        public static ISession Restore(string authToken, string refreshToken = null)
        {
            return OfflineAuthProvider.Default.GetSession();
        }
    }

    public class OfflineSocket : ISocket
    {
        private readonly OfflineNetworkGuard _guard;
        public bool IsConnected { get; private set; }
        public bool IsConnecting => false;

        public event Action Connected;
        public event Action Closed;
        public event Action<Exception> ReceivedError;
        public event Action<IApiNotification> ReceivedNotification;
        public event Action<IMatchState> ReceivedMatchState;
        public event Action<IMatchPresenceEvent> ReceivedMatchPresence;
        public event Action<IMatchmakerMatched> ReceivedMatchmakerMatched;
        public event Action<IStatusPresenceEvent> ReceivedStatusPresence;
        public event Action<IApiChannelMessage> ReceivedChannelMessage;
        public event Action<IChannelPresenceEvent> ReceivedChannelPresence;

        public OfflineSocket(OfflineNetworkGuard guard = null)
        {
            _guard = guard ?? OfflineNetworkGuard.Default;
        }

        public Task ConnectAsync(ISession session, bool appearOnline = false, int connectTimeout = 30, CancellationToken canceller = default)
        {
            IsConnected = true;
            _guard.RecordStubbed("Socket.ConnectAsync", "Offline local session connected (no network)");
            Connected?.Invoke();
            return Task.CompletedTask;
        }

        public Task CloseAsync()
        {
            if (IsConnected)
            {
                IsConnected = false;
                Closed?.Invoke();
            }
            return Task.CompletedTask;
        }

        public Task<IMatch> JoinMatchAsync(IMatchmakerMatched matched)
        {
            _guard.RecordBlocked("Socket.JoinMatchAsync");
            return Task.FromResult<IMatch>(new HaremSeeker.Contracts.Match { Id = matched?.MatchId ?? string.Empty });
        }

        public Task<IMatch> JoinMatchAsync(string matchId, IDictionary<string, string> metadata = null)
        {
            _guard.RecordBlocked("Socket.JoinMatchAsync");
            return Task.FromResult<IMatch>(new HaremSeeker.Contracts.Match { Id = matchId ?? string.Empty });
        }

        public Task LeaveMatchAsync(string matchId)
        {
            _guard.RecordBlocked("Socket.LeaveMatchAsync");
            return Task.CompletedTask;
        }

        public Task SendMatchStateAsync(string matchId, long opCode, string state, IEnumerable<IUserPresence> presences = null)
        {
            _guard.RecordBlocked("Socket.SendMatchStateAsync");
            return Task.CompletedTask;
        }

        public Task SendMatchStateAsync(string matchId, long opCode, byte[] state, IEnumerable<IUserPresence> presences = null)
        {
            _guard.RecordBlocked("Socket.SendMatchStateAsync");
            return Task.CompletedTask;
        }

        public Task<IMatchmakerTicket> AddMatchmakerAsync(string query = "*", int minCount = 2, int maxCount = 8, Dictionary<string, string> stringProperties = null, Dictionary<string, double> numericProperties = null, int? countMultiple = null)
        {
            _guard.RecordBlocked("Socket.AddMatchmakerAsync");
            return Task.FromResult<IMatchmakerTicket>(new MatchmakerTicket { Ticket = string.Empty });
        }

        public Task RemoveMatchmakerAsync(IMatchmakerTicket ticket)
        {
            _guard.RecordBlocked("Socket.RemoveMatchmakerAsync");
            return Task.CompletedTask;
        }

        public Task RemoveMatchmakerAsync(string ticket)
        {
            _guard.RecordBlocked("Socket.RemoveMatchmakerAsync");
            return Task.CompletedTask;
        }

        public Task<IStatus> FollowUsersAsync(IEnumerable<string> userIds, IEnumerable<string> usernames = null)
        {
            _guard.RecordBlocked("Socket.FollowUsersAsync");
            return Task.FromResult<IStatus>(new Status());
        }

        public Task<IChannel> JoinChatAsync(string target, ChannelType type, bool persistence = false, bool hidden = false)
        {
            _guard.RecordBlocked("Socket.JoinChatAsync");
            return Task.FromResult<IChannel>(new Channel { Id = string.Empty, RoomName = target ?? string.Empty });
        }

        public Task LeaveChatAsync(string channelId)
        {
            _guard.RecordBlocked("Socket.LeaveChatAsync");
            return Task.CompletedTask;
        }

        public Task<IChannelMessageAck> WriteChatMessageAsync(string channelId, string content)
        {
            _guard.RecordBlocked("Socket.WriteChatMessageAsync");
            return Task.FromResult<IChannelMessageAck>(new ChannelMessageAck { ChannelId = channelId ?? string.Empty });
        }

        internal void RaiseNotification(IApiNotification notification)
        {
            ReceivedNotification?.Invoke(notification);
        }

        internal void SuppressUnusedEventWarnings()
        {
            _ = ReceivedError;
            _ = ReceivedMatchState;
            _ = ReceivedMatchPresence;
            _ = ReceivedMatchmakerMatched;
            _ = ReceivedStatusPresence;
            _ = ReceivedChannelMessage;
            _ = ReceivedChannelPresence;
        }
    }

    public class Client : IClient
    {
        public OfflineStorageRepository Storage { get; }
        public OfflineAuthProvider Auth { get; }
        public OfflineNetworkGuard Guard { get; }
        public OfflineRpcRouter Router { get; }

        public Client(
            OfflineStorageRepository storage = null,
            OfflineAuthProvider auth = null,
            OfflineNetworkGuard guard = null)
        {
            Guard = guard ?? OfflineNetworkGuard.Default;
            Storage = storage ?? OfflineStorageRepository.Default;
            Auth = auth ?? new OfflineAuthProvider(Storage);
            Router = new OfflineRpcRouter(Storage, Auth, Guard);
        }

        public Client(string scheme, string host, int port, string serverKey)
            : this()
        {
            Guard.RecordStubbed("Client.OfflineInit", $"Ignoring remote host '{host}' (offline mode)");
        }

        public IRpcClient NewRpcClient() => NewOfflineRpcClient();
        public RpcClient NewOfflineRpcClient() => new RpcClient(this, Router);
        public ISocket NewSocket() => new OfflineSocket(Guard);

        public Task<IApiRpc> RpcAsync(ISession session, string id, string payload = "{}", RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordStubbed($"Client.RpcAsync:{id}");
            return Task.FromResult<IApiRpc>(new ApiRpc { Id = id, Payload = "{\"code\":0,\"meta\":\"\",\"msg\":\"offline\",\"data\":null}" });
        }

        public Task<IApiRpc> RpcAsync(string httpKey, string id, string payload = "{}", RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordStubbed($"Client.RpcAsync:{id}");
            return Task.FromResult<IApiRpc>(new ApiRpc { Id = id, Payload = "{\"code\":0,\"meta\":\"\",\"msg\":\"offline\",\"data\":null}" });
        }

        public Task<ISession> AuthenticateEmailAsync(string email, string password, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.AuthenticateEmailAsync");
            return Task.FromResult(Auth.GetSession());
        }

        public Task<ISession> AuthenticateDeviceAsync(string id, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordStubbed("Client.AuthenticateDeviceAsync", "Returning local offline session");
            return Task.FromResult(Auth.GetSession());
        }

        public Task<ISession> SessionRefreshAsync(ISession session, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            return Task.FromResult(Auth.GetSession());
        }

        public Task LinkEmailAsync(ISession session, string email, string password, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.LinkEmailAsync");
            return Task.CompletedTask;
        }

        public Task UnlinkDeviceAsync(ISession session, string id, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.UnlinkDeviceAsync");
            return Task.CompletedTask;
        }

        public Task<IApiAccount> GetAccountAsync(ISession session, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            return Task.FromResult(Auth.GetAccount());
        }

        public Task UpdateAccountAsync(ISession session, string username, string displayName = null, string avatarUrl = null, string langTag = null, string location = null, string timezone = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Auth.UpdateAccount(username: username, displayName: displayName, avatarUrl: avatarUrl, langTag: langTag);
            return Task.CompletedTask;
        }

        public Task<IApiUsers> GetUsersAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, IEnumerable<string> facebookIds = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            var result = new List<IApiUser>();
            if (ids != null)
            {
                foreach (var id in ids)
                {
                    var user = Auth.GetUser(id);
                    if (user != null) result.Add(user);
                }
            }
            return Task.FromResult<IApiUsers>(new ApiUsers { Users = result });
        }

        public Task<IApiStorageObjects> ReadStorageObjectsAsync(ISession session, params IApiReadStorageObjectId[] ids)
        {
            var objects = new List<IApiStorageObject>();
            if (ids != null)
            {
                foreach (var id in ids)
                {
                    if (id == null) continue;
                    var record = Storage.ReadStorage(id.Collection, id.Key, id.UserId);
                    if (record == null) continue;
                    objects.Add(new ApiStorageObject
                    {
                        Collection = record.Collection,
                        Key = record.Key,
                        UserId = record.UserId,
                        Value = record.Value,
                        Version = record.Version
                    });
                }
            }
            return Task.FromResult<IApiStorageObjects>(new ApiStorageObjects { Objects = objects });
        }

        public Task<IApiStorageObjectAcks> WriteStorageObjectsAsync(ISession session, params IApiWriteStorageObject[] objects)
        {
            var acks = new List<IApiStorageObjectAck>();
            if (objects != null)
            {
                foreach (var obj in objects)
                {
                    if (obj == null) continue;
                    var isPublic = obj.PermissionRead >= 2;
                    var record = Storage.WriteStorage(obj.Collection, obj.Key, obj.Value, isPublic, session?.UserId ?? OfflineAuthProvider.DefaultUserId);
                    acks.Add(new ApiStorageObjectAck
                    {
                        Collection = record.Collection,
                        Key = record.Key,
                        Version = record.Version,
                        UserId = record.UserId
                    });
                }
            }
            return Task.FromResult<IApiStorageObjectAcks>(new ApiStorageObjectAcks { Acks = acks });
        }

        public Task<IApiNotificationList> ListNotificationsAsync(ISession session, int? limit = null, string cacheableCursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordStubbed("Client.ListNotificationsAsync");
            return Task.FromResult<IApiNotificationList>(new ApiNotificationList());
        }

        public Task DeleteNotificationsAsync(ISession session, IEnumerable<string> ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordStubbed("Client.DeleteNotificationsAsync");
            return Task.CompletedTask;
        }

        public Task<IApiFriendList> ListFriendsAsync(ISession session, int? state = null, int? limit = null, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.ListFriendsAsync");
            return Task.FromResult<IApiFriendList>(new ApiFriendList());
        }

        public Task AddFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.AddFriendsAsync");
            return Task.CompletedTask;
        }

        public Task DeleteFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.DeleteFriendsAsync");
            return Task.CompletedTask;
        }

        public Task BlockFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.BlockFriendsAsync");
            return Task.CompletedTask;
        }

        public Task<IApiChannelMessageList> ListChannelMessagesAsync(ISession session, string channelId, int? limit = null, bool? forward = null, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordBlocked("Client.ListChannelMessagesAsync");
            return Task.FromResult<IApiChannelMessageList>(new ApiChannelMessageList());
        }

        public Task<IApiLeaderboardRecordList> ListLeaderboardRecordsAsync(ISession session, string leaderboardId, IEnumerable<string> ownerIds = null, long? expiry = null, int? limit = null, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordStubbed($"Client.ListLeaderboardRecordsAsync:{leaderboardId}");
            return Task.FromResult<IApiLeaderboardRecordList>(new ApiLeaderboardRecordList());
        }

        public Task<IApiLeaderboardRecord> WriteLeaderboardRecordAsync(ISession session, string leaderboardId, long score, long? subscore = null, string metadata = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default)
        {
            Guard.RecordStubbed($"Client.WriteLeaderboardRecordAsync:{leaderboardId}");
            return Task.FromResult<IApiLeaderboardRecord>(new ApiLeaderboardRecord
            {
                LeaderboardId = leaderboardId ?? string.Empty,
                OwnerId = Auth.GetSession().UserId,
                Username = Auth.GetSession().Username,
                Score = score.ToString(),
                Subscore = (subscore ?? 0).ToString(),
                Metadata = metadata ?? "{}",
                Rank = "1"
            });
        }
    }
}
