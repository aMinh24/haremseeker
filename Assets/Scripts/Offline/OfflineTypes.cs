using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace HaremSeeker.Offline
{
    public enum ChannelType
    {
        Room = 1,
        DirectMessage = 2,
        Group = 3
    }

    public class RetryConfiguration
    {
        public int BaseDelayMs { get; set; }
        public int MaxRetries { get; set; }
    }

    public class ApiResponseException : Exception
    {
        public long StatusCode { get; }
        public int GrpcStatusCode { get; }

        public ApiResponseException(long statusCode, string message, int grpcStatusCode = 3) : base(message)
        {
            StatusCode = statusCode;
            GrpcStatusCode = grpcStatusCode;
        }

        public ApiResponseException(string message) : base(message)
        {
            StatusCode = 400;
            GrpcStatusCode = 3;
        }

        public override string ToString()
        {
            return $"ApiResponseException(StatusCode={StatusCode}, Message='{Message}', GrpcStatusCode={GrpcStatusCode})";
        }
    }

    public interface IApiRpc
    {
        string Id { get; }
        string Payload { get; }
        string HttpKey { get; }
    }

    public class ApiRpc : IApiRpc
    {
        public string Id { get; set; } = string.Empty;
        public string Payload { get; set; } = "{}";
        public string HttpKey { get; set; } = string.Empty;
    }

    public interface ISession
    {
        string AuthToken { get; }
        string RefreshToken { get; }
        string UserId { get; }
        string Username { get; }
        bool Created { get; }
        bool IsExpired { get; }
        bool IsRefreshExpired { get; }
        long ExpireTime { get; }
        long CreateTime { get; }
        long RefreshExpireTime { get; }
        IDictionary<string, string> Vars { get; }
        bool HasExpired(DateTime dateTime);
        bool HasRefreshExpired(DateTime dateTime);
    }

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

    public interface IApiUser
    {
        string Id { get; }
        string Username { get; }
        string DisplayName { get; }
        string AvatarUrl { get; }
        string AvatarFrameUrl { get; }
        string LangTag { get; }
        string Location { get; }
        string Timezone { get; }
        string Metadata { get; }
        string FacebookId { get; }
        string GoogleId { get; }
        string AppleId { get; }
        string SteamId { get; }
        string GamecenterId { get; }
        bool Online { get; }
        int EdgeCount { get; }
        string CreateTime { get; }
        string UpdateTime { get; }
    }

    public class ApiUser : IApiUser
    {
        public string Id { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = "0";
        public string AvatarFrameUrl { get; set; } = "0";
        public string LangTag { get; set; } = "en";
        public string Location { get; set; } = string.Empty;
        public string Timezone { get; set; } = "UTC";
        public string Metadata { get; set; } = "{\"avatar_frame_url\":0}";
        public string FacebookId { get; set; }
        public string GoogleId { get; set; }
        public string AppleId { get; set; }
        public string SteamId { get; set; }
        public string GamecenterId { get; set; }
        public bool Online { get; set; } = false;
        public int EdgeCount { get; set; } = 0;
        public string CreateTime { get; set; } = "2024-01-01T00:00:00Z";
        public string UpdateTime { get; set; } = "2024-01-01T00:00:00Z";
    }

    public interface IApiUsers
    {
        IEnumerable<IApiUser> Users { get; }
    }

    public class ApiUsers : IApiUsers
    {
        public IEnumerable<IApiUser> Users { get; set; } = Array.Empty<IApiUser>();
    }

    public interface IApiDevice
    {
        string Id { get; }
        IDictionary<string, string> Vars { get; }
    }

    public class ApiDevice : IApiDevice
    {
        public string Id { get; set; } = string.Empty;
        public IDictionary<string, string> Vars { get; set; } = new Dictionary<string, string>();
    }

    public interface IApiAccount
    {
        IApiUser User { get; }
        string Wallet { get; }
        string Email { get; }
        IEnumerable<IApiDevice> Devices { get; }
        string CustomId { get; }
        string VerifyTime { get; }
        string DisableTime { get; }
    }

    public class ApiAccount : IApiAccount
    {
        public IApiUser User { get; set; } = new ApiUser();
        public string Wallet { get; set; } = "{\"xp\":0,\"level\":1}";
        public string Email { get; set; } = string.Empty;
        public IEnumerable<IApiDevice> Devices { get; set; } = Array.Empty<IApiDevice>();
        public string CustomId { get; set; } = string.Empty;
        public string VerifyTime { get; set; } = string.Empty;
        public string DisableTime { get; set; } = string.Empty;
    }

    public interface IUserPresence
    {
        string UserId { get; }
        string SessionId { get; }
        string Username { get; }
        bool Persistence { get; }
        string Status { get; }
    }

    public class UserPresence : IUserPresence
    {
        public string UserId { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public bool Persistence { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public interface IMatch
    {
        string Id { get; }
        bool Authoritative { get; }
        string Label { get; }
        int Size { get; }
        IEnumerable<IUserPresence> Presences { get; }
        IUserPresence Self { get; }
    }

    public class Match : IMatch
    {
        public string Id { get; set; } = string.Empty;
        public bool Authoritative { get; set; }
        public string Label { get; set; } = string.Empty;
        public int Size { get; set; }
        public IEnumerable<IUserPresence> Presences { get; set; } = Array.Empty<IUserPresence>();
        public IUserPresence Self { get; set; } = new UserPresence();
    }

    public interface IMatchState
    {
        string MatchId { get; }
        long OpCode { get; }
        byte[] State { get; }
        IUserPresence UserPresence { get; }
    }

    public class MatchState : IMatchState
    {
        public string MatchId { get; set; } = string.Empty;
        public long OpCode { get; set; }
        public byte[] State { get; set; } = Array.Empty<byte>();
        public IUserPresence UserPresence { get; set; } = new UserPresence();
    }

    public interface IMatchPresenceEvent
    {
        string MatchId { get; }
        IEnumerable<IUserPresence> Joins { get; }
        IEnumerable<IUserPresence> Leaves { get; }
    }

    public class MatchPresenceEvent : IMatchPresenceEvent
    {
        public string MatchId { get; set; } = string.Empty;
        public IEnumerable<IUserPresence> Joins { get; set; } = Array.Empty<IUserPresence>();
        public IEnumerable<IUserPresence> Leaves { get; set; } = Array.Empty<IUserPresence>();
    }

    public interface IMatchmakerUser
    {
        IUserPresence Presence { get; }
        IDictionary<string, string> StringProperties { get; }
        IDictionary<string, double> NumericProperties { get; }
    }

    public class MatchmakerUser : IMatchmakerUser
    {
        public IUserPresence Presence { get; set; } = new UserPresence();
        public IDictionary<string, string> StringProperties { get; set; } = new Dictionary<string, string>();
        public IDictionary<string, double> NumericProperties { get; set; } = new Dictionary<string, double>();
    }

    public interface IMatchmakerMatched
    {
        string Ticket { get; }
        string MatchId { get; }
        string Token { get; }
        IEnumerable<IMatchmakerUser> Users { get; }
        IMatchmakerUser Self { get; }
    }

    public class MatchmakerMatched : IMatchmakerMatched
    {
        public string Ticket { get; set; } = string.Empty;
        public string MatchId { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public IEnumerable<IMatchmakerUser> Users { get; set; } = Array.Empty<IMatchmakerUser>();
        public IMatchmakerUser Self { get; set; } = new MatchmakerUser();
    }

    public interface IMatchmakerTicket
    {
        string Ticket { get; }
    }

    public class MatchmakerTicket : IMatchmakerTicket
    {
        public string Ticket { get; set; } = string.Empty;
    }

    public interface IStatusPresenceEvent
    {
        IEnumerable<IUserPresence> Joins { get; }
        IEnumerable<IUserPresence> Leaves { get; }
    }

    public class StatusPresenceEvent : IStatusPresenceEvent
    {
        public IEnumerable<IUserPresence> Joins { get; set; } = Array.Empty<IUserPresence>();
        public IEnumerable<IUserPresence> Leaves { get; set; } = Array.Empty<IUserPresence>();
    }

    public interface IStatus
    {
        IEnumerable<IUserPresence> Presences { get; }
    }

    public class Status : IStatus
    {
        public IEnumerable<IUserPresence> Presences { get; set; } = Array.Empty<IUserPresence>();
    }

    public interface IChannel
    {
        string Id { get; }
        IEnumerable<IUserPresence> Presences { get; }
        IUserPresence Self { get; }
        string RoomName { get; }
        string GroupId { get; }
        string UserIdOne { get; }
        string UserIdTwo { get; }
    }

    public class Channel : IChannel
    {
        public string Id { get; set; } = string.Empty;
        public IEnumerable<IUserPresence> Presences { get; set; } = Array.Empty<IUserPresence>();
        public IUserPresence Self { get; set; } = new UserPresence();
        public string RoomName { get; set; } = string.Empty;
        public string GroupId { get; set; } = string.Empty;
        public string UserIdOne { get; set; } = string.Empty;
        public string UserIdTwo { get; set; } = string.Empty;
    }

    public interface IChannelMessageAck
    {
        string ChannelId { get; }
        string MessageId { get; }
        string Username { get; }
        int Code { get; }
        string CreateTime { get; }
        string UpdateTime { get; }
        bool Persistent { get; }
    }

    public class ChannelMessageAck : IChannelMessageAck
    {
        public string ChannelId { get; set; } = string.Empty;
        public string MessageId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public int Code { get; set; }
        public string CreateTime { get; set; } = string.Empty;
        public string UpdateTime { get; set; } = string.Empty;
        public bool Persistent { get; set; }
    }

    public interface IApiChannelMessage
    {
        string ChannelId { get; }
        string MessageId { get; }
        int Code { get; }
        string SenderId { get; }
        string Username { get; }
        string Content { get; }
        string CreateTime { get; }
        string UpdateTime { get; }
        bool Persistent { get; }
        string RoomName { get; }
        string GroupId { get; }
        string UserIdOne { get; }
        string UserIdTwo { get; }
    }

    public class ApiChannelMessage : IApiChannelMessage
    {
        public string ChannelId { get; set; } = string.Empty;
        public string MessageId { get; set; } = string.Empty;
        public int Code { get; set; }
        public string SenderId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Content { get; set; } = "{}";
        public string CreateTime { get; set; } = string.Empty;
        public string UpdateTime { get; set; } = string.Empty;
        public bool Persistent { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string GroupId { get; set; } = string.Empty;
        public string UserIdOne { get; set; } = string.Empty;
        public string UserIdTwo { get; set; } = string.Empty;
    }

    public interface IApiChannelMessageList
    {
        IEnumerable<IApiChannelMessage> Messages { get; }
        string NextCursor { get; }
        string PrevCursor { get; }
        string CacheableCursor { get; }
    }

    public class ApiChannelMessageList : IApiChannelMessageList
    {
        public IEnumerable<IApiChannelMessage> Messages { get; set; } = Array.Empty<IApiChannelMessage>();
        public string NextCursor { get; set; }
        public string PrevCursor { get; set; }
        public string CacheableCursor { get; set; }
    }

    public interface IChannelPresenceEvent
    {
        string ChannelId { get; }
        IEnumerable<IUserPresence> Joins { get; }
        IEnumerable<IUserPresence> Leaves { get; }
        string RoomName { get; }
        string GroupId { get; }
        string UserIdOne { get; }
        string UserIdTwo { get; }
    }

    public class ChannelPresenceEvent : IChannelPresenceEvent
    {
        public string ChannelId { get; set; } = string.Empty;
        public IEnumerable<IUserPresence> Joins { get; set; } = Array.Empty<IUserPresence>();
        public IEnumerable<IUserPresence> Leaves { get; set; } = Array.Empty<IUserPresence>();
        public string RoomName { get; set; } = string.Empty;
        public string GroupId { get; set; } = string.Empty;
        public string UserIdOne { get; set; } = string.Empty;
        public string UserIdTwo { get; set; } = string.Empty;
    }

    public interface IApiNotification
    {
        string Id { get; }
        string Subject { get; }
        string Content { get; }
        int Code { get; }
        string SenderId { get; }
        string CreateTime { get; }
        bool Persistent { get; }
    }

    public interface INotification : IApiNotification
    {
    }

    public class ApiNotification : INotification
    {
        public string Id { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Content { get; set; } = "{}";
        public int Code { get; set; }
        public string SenderId { get; set; } = string.Empty;
        public string CreateTime { get; set; } = string.Empty;
        public bool Persistent { get; set; }
    }

    public interface IApiNotificationList
    {
        IEnumerable<IApiNotification> Notifications { get; }
        string CacheableCursor { get; }
    }

    public class ApiNotificationList : IApiNotificationList
    {
        public IEnumerable<IApiNotification> Notifications { get; set; } = Array.Empty<IApiNotification>();
        public string CacheableCursor { get; set; }
    }

    public interface IApiFriend
    {
        IApiUser User { get; }
        int State { get; }
        string UpdateTime { get; }
    }

    public class ApiFriend : IApiFriend
    {
        public IApiUser User { get; set; } = new ApiUser();
        public int State { get; set; }
        public string UpdateTime { get; set; } = string.Empty;
    }

    public interface IApiFriendList
    {
        IEnumerable<IApiFriend> Friends { get; }
        string Cursor { get; }
    }

    public class ApiFriendList : IApiFriendList
    {
        public IEnumerable<IApiFriend> Friends { get; set; } = Array.Empty<IApiFriend>();
        public string Cursor { get; set; }
    }

    public interface IApiLeaderboardRecord
    {
        string LeaderboardId { get; }
        string OwnerId { get; }
        string Username { get; }
        string Score { get; }
        string Subscore { get; }
        int NumScore { get; }
        string Metadata { get; }
        string CreateTime { get; }
        string UpdateTime { get; }
        string ExpiryTime { get; }
        string Rank { get; }
        int MaxNumScore { get; }
    }

    public class ApiLeaderboardRecord : IApiLeaderboardRecord
    {
        public string LeaderboardId { get; set; } = string.Empty;
        public string OwnerId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Score { get; set; } = "0";
        public string Subscore { get; set; } = "0";
        public int NumScore { get; set; }
        public string Metadata { get; set; } = "{}";
        public string CreateTime { get; set; } = string.Empty;
        public string UpdateTime { get; set; } = string.Empty;
        public string ExpiryTime { get; set; } = string.Empty;
        public string Rank { get; set; } = "1";
        public int MaxNumScore { get; set; }
    }

    public interface IApiLeaderboardRecordList
    {
        IEnumerable<IApiLeaderboardRecord> Records { get; }
        IEnumerable<IApiLeaderboardRecord> OwnerRecords { get; }
        string NextCursor { get; }
        string PrevCursor { get; }
        long RankCount { get; }
    }

    public class ApiLeaderboardRecordList : IApiLeaderboardRecordList
    {
        public IEnumerable<IApiLeaderboardRecord> Records { get; set; } = Array.Empty<IApiLeaderboardRecord>();
        public IEnumerable<IApiLeaderboardRecord> OwnerRecords { get; set; } = Array.Empty<IApiLeaderboardRecord>();
        public string NextCursor { get; set; }
        public string PrevCursor { get; set; }
        public long RankCount { get; set; }
    }

    public interface IApiReadStorageObjectId
    {
        string Collection { get; }
        string Key { get; }
        string UserId { get; }
    }

    public class StorageObjectId : IApiReadStorageObjectId
    {
        public string Collection { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
    }

    public interface IApiWriteStorageObject
    {
        string Collection { get; }
        string Key { get; }
        string Value { get; }
        string Version { get; }
        int PermissionRead { get; }
        int PermissionWrite { get; }
    }

    public class WriteStorageObject : IApiWriteStorageObject
    {
        public string Collection { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = "{}";
        public string Version { get; set; }
        public int PermissionRead { get; set; } = 1;
        public int PermissionWrite { get; set; } = 1;
    }

    public interface IApiStorageObject
    {
        string Collection { get; }
        string Key { get; }
        string UserId { get; }
        string Value { get; }
        string Version { get; }
        int PermissionRead { get; }
        int PermissionWrite { get; }
        string CreateTime { get; }
        string UpdateTime { get; }
    }

    public class ApiStorageObject : IApiStorageObject
    {
        public string Collection { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Value { get; set; } = "{}";
        public string Version { get; set; } = string.Empty;
        public int PermissionRead { get; set; } = 1;
        public int PermissionWrite { get; set; } = 1;
        public string CreateTime { get; set; } = string.Empty;
        public string UpdateTime { get; set; } = string.Empty;
    }

    public interface IApiStorageObjects
    {
        IEnumerable<IApiStorageObject> Objects { get; }
    }

    public class ApiStorageObjects : IApiStorageObjects
    {
        public IEnumerable<IApiStorageObject> Objects { get; set; } = Array.Empty<IApiStorageObject>();
    }

    public interface IApiStorageObjectAck
    {
        string Collection { get; }
        string Key { get; }
        string Version { get; }
        string UserId { get; }
    }

    public class ApiStorageObjectAck : IApiStorageObjectAck
    {
        public string Collection { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
    }

    public interface IApiStorageObjectAcks
    {
        IEnumerable<IApiStorageObjectAck> Acks { get; }
    }

    public class ApiStorageObjectAcks : IApiStorageObjectAcks
    {
        public IEnumerable<IApiStorageObjectAck> Acks { get; set; } = Array.Empty<IApiStorageObjectAck>();
    }

    public interface ISocket
    {
        bool IsConnected { get; }
        bool IsConnecting { get; }

        event Action Connected;
        event Action Closed;
        event Action<Exception> ReceivedError;
        event Action<IApiNotification> ReceivedNotification;
        event Action<IMatchState> ReceivedMatchState;
        event Action<IMatchPresenceEvent> ReceivedMatchPresence;
        event Action<IMatchmakerMatched> ReceivedMatchmakerMatched;
        event Action<IStatusPresenceEvent> ReceivedStatusPresence;
        event Action<IApiChannelMessage> ReceivedChannelMessage;
        event Action<IChannelPresenceEvent> ReceivedChannelPresence;

        Task ConnectAsync(ISession session, bool appearOnline = false, int connectTimeout = 30, CancellationToken canceller = default);
        Task CloseAsync();
        Task<IMatch> JoinMatchAsync(IMatchmakerMatched matched);
        Task<IMatch> JoinMatchAsync(string matchId, IDictionary<string, string> metadata = null);
        Task LeaveMatchAsync(string matchId);
        Task SendMatchStateAsync(string matchId, long opCode, string state, IEnumerable<IUserPresence> presences = null);
        Task SendMatchStateAsync(string matchId, long opCode, byte[] state, IEnumerable<IUserPresence> presences = null);
        Task<IMatchmakerTicket> AddMatchmakerAsync(string query = "*", int minCount = 2, int maxCount = 8, Dictionary<string, string> stringProperties = null, Dictionary<string, double> numericProperties = null, int? countMultiple = null);
        Task RemoveMatchmakerAsync(IMatchmakerTicket ticket);
        Task RemoveMatchmakerAsync(string ticket);
        Task<IStatus> FollowUsersAsync(IEnumerable<string> userIds, IEnumerable<string> usernames = null);
        Task<IChannel> JoinChatAsync(string target, ChannelType type, bool persistence = false, bool hidden = false);
        Task LeaveChatAsync(string channelId);
        Task<IChannelMessageAck> WriteChatMessageAsync(string channelId, string content);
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
            return Task.FromResult<IMatch>(new Match { Id = matched?.MatchId ?? string.Empty });
        }

        public Task<IMatch> JoinMatchAsync(string matchId, IDictionary<string, string> metadata = null)
        {
            _guard.RecordBlocked("Socket.JoinMatchAsync");
            return Task.FromResult<IMatch>(new Match { Id = matchId ?? string.Empty });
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

    public interface IClient
    {
        RpcClient NewRpcClient();
        ISocket NewSocket();

        Task<IApiRpc> RpcAsync(ISession session, string id, string payload = "{}", RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task<IApiRpc> RpcAsync(string httpKey, string id, string payload = "{}", RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);

        Task<ISession> AuthenticateEmailAsync(string email, string password, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task<ISession> AuthenticateDeviceAsync(string id, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task<ISession> SessionRefreshAsync(ISession session, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task LinkEmailAsync(ISession session, string email, string password, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task UnlinkDeviceAsync(ISession session, string id, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);

        Task<IApiAccount> GetAccountAsync(ISession session, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task UpdateAccountAsync(ISession session, string username, string displayName = null, string avatarUrl = null, string langTag = null, string location = null, string timezone = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task<IApiUsers> GetUsersAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, IEnumerable<string> facebookIds = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);

        Task<IApiStorageObjects> ReadStorageObjectsAsync(ISession session, params IApiReadStorageObjectId[] ids);
        Task<IApiStorageObjectAcks> WriteStorageObjectsAsync(ISession session, params IApiWriteStorageObject[] objects);

        Task<IApiNotificationList> ListNotificationsAsync(ISession session, int? limit = null, string cacheableCursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task DeleteNotificationsAsync(ISession session, IEnumerable<string> ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);

        Task<IApiFriendList> ListFriendsAsync(ISession session, int? state = null, int? limit = null, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task AddFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task DeleteFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task BlockFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);

        Task<IApiChannelMessageList> ListChannelMessagesAsync(ISession session, string channelId, int? limit = null, bool? forward = null, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task<IApiLeaderboardRecordList> ListLeaderboardRecordsAsync(ISession session, string leaderboardId, IEnumerable<string> ownerIds = null, long? expiry = null, int? limit = null, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
        Task<IApiLeaderboardRecord> WriteLeaderboardRecordAsync(ISession session, string leaderboardId, long score, long? subscore = null, string metadata = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default);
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

        public RpcClient NewRpcClient() => new RpcClient(this, Router);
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

    public static class OfflineJsonExtensions
    {
        public static string ToJson(this object obj)
        {
            return JsonConvert.SerializeObject(obj);
        }

        public static T FromJson<T>(this string json)
        {
            if (string.IsNullOrEmpty(json)) return default;
            return JsonConvert.DeserializeObject<T>(json);
        }
    }
}
