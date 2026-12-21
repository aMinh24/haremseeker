 using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.Collections;
using System.Linq;
using Constants;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using GameChat;
using UnityEngine;
using Exception = System.Exception;
using Game;


public class ChatController : IReloadable<ChatController.ReloadableDataType>
{
    #region Constants
    private const string AUTO_RELOAD_JOB_ID = "ChatController_AutoReload";
    private const int RELOAD_DELAY_IN_SEC = 30;


    #endregion
    
    public enum ReloadableDataType
    {
        Friends,
        IncomingRequests,
        OutcomingRequests,
        BlockedPlayers
    }

    private enum FriendState
    {
        Mutual, Outgoing, Incoming
    }
    
    private DateTime? _lastReloadedAt = null;
    private List<UserInfoData> _friends = null;
    private List<UserInfoData> _incomingFriendRequests = null;
    private List<UserInfoData> _recentPlayers = null;
    private List<UserInfoData> _outgoingFriendRequests = null;
    private List<UserInfoData> _blockedPlayers = null;
    // private readonly Dictionary<string, List<ChatMessageData>> _messagesByChannelIds = new Dictionary<string, List<ChatMessageData>>();
    private readonly Dictionary<string, ChatChannelData> _joinedChannelsByRoomIds = new Dictionary<string, ChatChannelData>();
    private readonly List<string> _roomIdsWithUnseenMessages = new List<string>();
    public static  List<string> UnseenRoomIds => Common.gameConfig.Chat._roomIdsWithUnseenMessages;
    private IReloadable<ReloadableDataType> _reloadableImplementation;
    public event Action<UserInfoData> OnIncomingRequestReceived;
    public event Action<UserInfoData> OnFriendStatusChanged;
    public event Action<UserInfoData> OnOutgoingRequestAccepted;
    public event Action<UserInfoData> OnIncomingRequestResolved;
    public event Action<string, ChatMessageData, bool> OnNewMessageReceived;
    public event Action<string> OnUnseenMessageReceived;
    public event Action<List<ReloadableDataType>> OnDataReloaded;

    public static bool HasIncomingFriendRequests => Common.gameConfig.Chat._incomingFriendRequests.Count > 0;
    public static bool HasOutcomingFriendRequests => Common.gameConfig.Chat._outgoingFriendRequests.Count > 0;
    public static bool HasAnyUnseenMessages => Common.gameConfig.Chat._roomIdsWithUnseenMessages.Count > 0;
    public static bool HasUnseenMessage(string roomId) =>
        Common.gameConfig.Chat._roomIdsWithUnseenMessages.Contains(roomId); 
    
    //-----CONST GLOBAL CHAT---
    public static readonly string GLOBAL_CHAT = "GLOBAL_CHAT";
    public ChatChannelData GetChannel(string roomId)
    {
        return Common.GetValueOrDefault(_joinedChannelsByRoomIds, roomId);
    }

    // public bool SetUserInChannel(string roomId, UserInfoData user)
    // {
    //     if (!_joinedChannelsByRoomIds.ContainsKey(roomId)) return false;
    //     _joinedChannelsByRoomIds[roomId].users = user;
    //     return true;
    // }
    
    public bool AddUserToRoom(string roomId, UserInfoData user)
    {
   
        _joinedChannelsByRoomIds.TryAdd(roomId, new ChatChannelData());
        if (_joinedChannelsByRoomIds[roomId].users.Any(u => u.id == user.id)) return false;
        _joinedChannelsByRoomIds[roomId].users.Add(user);
     
        return true;
    }
    
    public bool AddUsersToRoom(string roomId, List<UserInfoData> users)
    {
        foreach (var user in users)
        {
            AddUserToRoom(roomId, user);
        }

        return true;
    }
    
    public bool RemoveUserFromRoom(string roomId, string userId)
    {
        if (!_joinedChannelsByRoomIds.ContainsKey(roomId)) return false;
        var index = _joinedChannelsByRoomIds[roomId].users.FindIndex(u => u.id == userId);
        if (index < 0) return false; 
        _joinedChannelsByRoomIds[roomId].users.RemoveAt(index);
        return true;
    }

    public async Task ReloadData(List<ReloadableDataType> dataTypes = null)
    {
        Logger.NotificationInfo("Chat", "[Reloading data]");
        dataTypes ??= new List<ReloadableDataType>()
        {
            ReloadableDataType.Friends,
            ReloadableDataType.IncomingRequests,
            ReloadableDataType.OutcomingRequests,
            ReloadableDataType.BlockedPlayers,
        };
        
        await Task.WhenAll(
            dataTypes.Contains(ReloadableDataType.Friends) ? GetFriends(force: true) : Task.CompletedTask,
            dataTypes.Contains(ReloadableDataType.IncomingRequests) ? GetIncomingRequests(force: true) : Task.CompletedTask,
            dataTypes.Contains(ReloadableDataType.OutcomingRequests) ? GetOutgoingRequests(force: true) : Task.CompletedTask,
            dataTypes.Contains(ReloadableDataType.BlockedPlayers) ? GetBlockedPlayers(force: true) : Task.CompletedTask
        
            );
       
        UnityThread.executeInLateUpdate(() =>
        {
            OnDataReloaded?.Invoke(dataTypes);    
        });
    }
    
    public async Task Init()
    {
        Logger.NotificationInfo("Chat", "[Init]");
        try
        {
            await ReloadData()
                .ContinueWith(task => 
                    WatchFriendsStatus(_friends.Select(x => x.id)));
            
            GQLController.Instance.SubscribeToNotificationWatcher(
                NotificationCode.IncomingFriendRequestReceived,
                WaitForIncomingRequests);
            GQLController.Instance.SubscribeToNotificationWatcher(
                NotificationCode.OutgoingFriendRequestAccepted,
                WaitForMyRequestAcceptance);
            GQLController.Instance.SubscribeToNotificationWatcher(
                NotificationCode.UnseenMessage,
                WaitForUnseenMessage);
        
            ServerController.Instance.Socket.ReceivedStatusPresence += WaitForFriendStatusChange;
            ServerController.Instance.Socket.ReceivedChannelMessage += WaitForRoomAction;

            _lastReloadedAt = DateTime.Now;
            JobController.Instance?.Register(AUTO_RELOAD_JOB_ID, AutoReload());
            Logger.ValidInfo("Chat", "[Init] DONE");
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            await CleanUp();
            Logger.InvalidInfo("Chat", "[Init] FAILED");
        }
    }
    public async Task CleanUp()
    {
        ServerController.Instance.Socket.ReceivedStatusPresence -= WaitForFriendStatusChange;
        ServerController.Instance.Socket.ReceivedChannelMessage -= WaitForRoomAction;

        // Exit current chat channel
        if (_joinedChannelsByRoomIds.Keys.Any())
        {
            try {await LeaveAllRoom();}catch(Exception) {}
        }

        _friends = null;
        _incomingFriendRequests = null;
        _outgoingFriendRequests = null;
        _recentPlayers = null;
        _joinedChannelsByRoomIds.Clear();
        _roomIdsWithUnseenMessages.Clear();
    }

    // public static List<string> GetUserIdsWithUnseenMessages()
    // {
    //     return Common.gameConfig.Chat._roomIdsWithUnseenMessages;
    // }
    public async Task<List<UserInfoData>> GetRecentPlayers(bool force = false)
    {
        if (_recentPlayers != null && !force)
        {
            Logger.ValidInfo("GetRecentPlayers", "List found, returning");
            return _recentPlayers;
        }

        if (!force) Logger.InvalidInfo("GetRecentPlayers", "No list found, refreshing");
        try
        {
            _recentPlayers = new List<UserInfoData>();

            var rs = await ServerController.Instance.Rpc.ListRecentRsMatchPlayed(Common.gameConfig.Session);
            var userByIds = rs
                .Where(id => !string.IsNullOrEmpty(id))
                .ToDictionary<string, string, UserInfoData>(id => id, id => null);

            var rs2 = await ServerController.Instance.Client.GetUsersAsync(
                Common.gameConfig.Session,
                userByIds.Keys
            );

            foreach (var item in rs2.Users)
            {
                if (!userByIds.ContainsKey(item.Id)) continue;
                userByIds[item.Id] = UserInfoData.FromIApiUser(item);
            }

            _recentPlayers = userByIds.Values.ToList();
            return _recentPlayers;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            _recentPlayers = null;
            return new List<UserInfoData>();
        }
    }
    public async Task AddToRecentPlayer(string id)
    {
        if (_recentPlayers == null) return;
        // Remove old position of selected user (so it can be pushed to the top) 
        var savedPlayer = _recentPlayers.Find(item => item.id == id);
        if (savedPlayer != null)
        {
            _recentPlayers.Remove(savedPlayer);
        }
        try
        {
            // Get user 
            var rs = await ServerController.Instance.Client.GetUsersAsync(
                Common.gameConfig.Session,
                new[] { id }
            );
            if (!rs.Users.Any()) return;
            // Add at the start 
            _recentPlayers.Insert(0, UserInfoData.FromIApiUser(rs.Users.First()));
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }
    public static async Task<List<UserInfoData>> GetStrangerUsers()//get person strangers
    {
        List<UserInfoData> userStrangers = new List<UserInfoData>();
        var result = await ServerController.Instance.Rpc.ListChannelByMode(Common.gameConfig.Session,Common.gameConfig.Owner.id);
        var users = await ServerController.Instance.Client.GetUsersAsync(
            Common.gameConfig.Session,
            result 
        );
             
        foreach (var u in users.Users)
        {
            var userData = UserInfoData.FromIApiUser(u);
            userStrangers.Add(userData);
            await JoinRoom(userData);
        }
        Debug.Log("User stranger count:"+userStrangers.Count());
        return userStrangers;
    }
    public static void SendChallenge(string userId, string challengeId, string challengeKey)
    {
        try
        {
            var room = Common.gameConfig.Chat._joinedChannelsByRoomIds.GetValueOrDefault(userId);
            if (room != null && room.isJoin)
            {    
                // Force user to exit the current room on blocked
                ServerController.Instance.Socket.WriteChatMessageAsync(
                    room.channelId,
                    JsonConvert.SerializeObject(new ChatAction()
                    {
                        code = ChatCode.CHALLENGE,
                        challenge = new ChatChallengeContent()
                        {
                            id = challengeId,
                            key = challengeKey
                        }
                    }));   
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            
        }
    }

    public static async Task<bool> BlockPlayer(string userId)
    {
        
       
            
        try
        {
            var room = Common.gameConfig.Chat._joinedChannelsByRoomIds.GetValueOrDefault(userId);
            if (room != null && room.isJoin)
            {
                // Force user to exit the current room on blocked
                ServerController.Instance.Socket.WriteChatMessageAsync(
                    room.channelId,
                    JsonConvert.SerializeObject(new ChatAction()
                    {
                        code = ChatCode.BLOCK
                    }));   
            }
            
            await ServerController.Instance.Client.BlockFriendsAsync(Common.gameConfig.Session, new List<string> { userId });
            await GetBlockedPlayers(true);
            return await LeaveRoom(userId, false, false);
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            
        }
        return false;
    }
    
    public static async Task<bool> UnblockPlayer(string userId)
    {
        try
        {
            await ServerController.Instance.Client.DeleteFriendsAsync(Common.gameConfig.Session, new List<string>() {userId});
            await GetBlockedPlayers(true);
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            
        }
        return false;
    }

    public static async Task<List<UserInfoData>> GetBlockedPlayers(bool force = false)
    {
        if (!force && (Common.gameConfig.Chat._blockedPlayers?.Any() ?? false))
        {
            Logger.ValidInfo("GetBlockedPlayers", "List found, returning");
            return Common.gameConfig.Chat._blockedPlayers;
        }
        
        if(Common.gameConfig.Session is null) return new List<UserInfoData>(); 
        
        if (!force) Logger.InvalidInfo("GetFriends", "No list found, refreshing");

        var blockedUsers = new List<UserInfoData>();
        var result = await ServerController.Instance.Client.ListFriendsAsync(Common.gameConfig.Session,state:3,limit:999);
        foreach (var friend in result.Friends)
        {
            var user= UserInfoData.FromIApiUser(friend.User);
            user.isBlocked=true;
            blockedUsers.Add(user);
            await JoinRoom(user,JoinNoSocket:true);
        }

        Common.gameConfig.Chat._blockedPlayers = new List<UserInfoData>();
        Common.gameConfig.Chat._blockedPlayers.AddRange(blockedUsers);
        return blockedUsers;
    }
    public static async Task<List<UserInfoData>> GetFriends(bool force = false)
    {
        if (Common.gameConfig.Chat._friends != null && !force)
        {
            Logger.ValidInfo("GetFriends", "List found, returning");
            return Common.gameConfig.Chat._friends;
        }
        
        if(Common.gameConfig.Session is null) return new List<UserInfoData>(); 

        if (!force)Logger.InvalidInfo("GetFriends", "No list found, refreshing");
        try
        {
            var joinReqs = new List<Task>();
            Common.gameConfig.Chat._friends = new List<UserInfoData>();
            var rs = await ServerController.Instance.Client.ListFriendsAsync(
                Common.gameConfig.Session,
                (int)FriendState.Mutual,
                999
            );
            foreach (var item in rs.Friends)
            {
                var user = UserInfoData.FromIApiUser(item.User);
                user.isFriend = true;
                Common.gameConfig.Chat._friends.Add(user);
                joinReqs.Add(JoinRoom(user));
            }

            await Task.WhenAll(joinReqs);
            return Common.gameConfig.Chat._friends;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            Common.gameConfig.Chat._friends = null;
            return new List<UserInfoData>();
        }
    }

    private void WaitForUnseenMessage(string data)
    {
        var unseenMessageData = JsonConvert.DeserializeObject<UnseenMessageNotificationData>(data);
        _roomIdsWithUnseenMessages.Add(unseenMessageData.username);

        UnityThread.executeInUpdate(() =>
        {
            OnUnseenMessageReceived?.Invoke(unseenMessageData.username);
        });
    }

    private async void WaitForRoomAction(IApiChannelMessage message)
    {
        async Task SetComingRoom(ChatAction action){
            Common.gameConfig.Arena.IncomingCustomMatch = new ArenaCustomMatchData(){
            Host = await Common.gameConfig.Arena.GetPlayerArenaData(message.SenderId),
            MatchId = action.challenge.id,
            ExpiredAt = DateTime.Now.AddSeconds(GameConfig.ARENA_CHALLENGE_TIMEOUT_DURATION_IN_SEC),
            password = action.challenge.key,
            IsLocked = !string.IsNullOrEmpty(action.challenge.key),
            IsValidated = false
            };
        }
        // Prevent handling own messages
        if (GameConfig.IsMe(message.SenderId)) return;
        
        Logger.Info("Handle new action from room "+ message.ChannelId, JsonConvert.SerializeObject(message));
        var action = JsonConvert.DeserializeObject<ChatAction>(message.Content);

  

        // Prevent handling blocked player's messages
        // var blockedPlayers = await ChatController.GetBlockedPlayers();
        // if (blockedPlayers.Any(i => i.id == message.SenderId)) return;
        if (_blockedPlayers.Any(i => i.id == message.SenderId)) {
            Debug.LogError("blocked Players");
            return;
        }
        
        var (roomId, channelData) = _joinedChannelsByRoomIds.FirstOrDefault(x => x.Value.channelId == message.ChannelId);
        if (string.IsNullOrEmpty(roomId)) {
            Debug.LogError("roomId is empty");
            return;
        }



        switch (action.code)
        {
            case ChatCode.CHALLENGE:
            {
                if(!Common.gameConfig.GameStorage.Features.Values.Any(featureResource =>
                    featureResource.ResourceId == "GFTE-02")){
                    Debug.LogError("Not complete tutorial Arena");
                    return;
                }
                if(Common.gameConfig.Arena.IsHoldingRequest){ 
                    Debug.LogError("Still holdingRequest");
                    return;
                }
                  if (roomId == GLOBAL_CHAT) return;
                if (action.challenge == null) return;
                var user = channelData.users.FirstOrDefault(i => i.id == message.SenderId);
                if (user == null)
                {
                    Logger.Error("WaitForRoomAction", "User not found in room data");
                    return;
                }
                if (Common.gameConfig.IsInBattle) {
                   if(Common.gameConfig.PlayingMode != null
                && new List<GameMode>() { GameMode.Client, GameMode.Host, GameMode.Watcher }.Contains(Common.gameConfig
                    .PlayingMode.Value)){
                            Debug.LogError("Can't get invite cause in arena battle (send with Chat)");
                            return;
                    }
                    await SetComingRoom(action);
                
                    Debug.LogError(Common.gameConfig.Arena.IncomingCustomMatch == null);
                    UnityThread.executeInUpdate(() =>{
                        
                     ModalController.Instance.OpenModal(
                ModalController.Instance.ChallengeInvitationPopupTemplate,
                onBeforeModalSpawn: selectedModal =>
            {
                Common.gameConfig.Arena.IsHoldingRequest = true;
                var controller = selectedModal.GetComponent<ChallengeRequestPopupController>();
                controller.CallbackCloseModal = null;
                controller.CallbackCloseModal += () => Common.gameConfig.Arena.IsHoldingRequest = false;
                if (action.challenge.key != null) controller.matchPassword = action.challenge.key.ToString();
            },
                direction: ModalSlideDirection.FromRight,
                backdropType:  ModalBackdropType.None,
                customX: -20,
                customY: -20,
                scale: 1.5f

            );
            });
            return;
                }
               Common.gameConfig.Arena.IsHoldingRequest = true;
                await SetComingRoom(action);
                try{
                       UnityThread.executeInUpdate(() =>{
                ModalController.Instance?.ShowConfirm(LanguageKeys.CommonInviteBtn.Text(), $"<color=white>{user.name}</color> "+LanguageKeys.InviteArenaInChat.Text(), onOk: async () =>
                {
                  
                    Common.gameConfig.Arena.IsHoldingRequest = false;

                   // var rs = await Common.gameConfig.Arena.AnswerChallengeRequest(true,action.challenge.key);
                    var rs = await Common.gameConfig.Arena.JoinArenaMatch(action.challenge.id,  Common.gameConfig.Arena.IncomingCustomMatch.Host, action.challenge.key);
                    if (!rs) {
                        return;
                    }
                    Common.gameConfig.Arena.IncomingCustomMatch = null;
                    Common.LoadScene(GameScenes.Mobile_ArenaModeScene, new RSLoadSceneData()
                    {
                        initSceneData = new ()
                        {
                            action = SceneActions.OpenArenaModal
                        }
                    }, forceRestartScene: false);
                }, shouldCloseAfterOk: true, onCancel: () => {
                    Common.gameConfig.Arena.IsHoldingRequest = false;
                      Common.gameConfig.Arena.IncomingCustomMatch = null;
                    }, IsInviteArena: true);
                      });
                } catch(Exception e){
                    Common.gameConfig.Arena.IsHoldingRequest = false;
                    Debug.LogError(e.Message);
                }
                break;
            }
            case ChatCode.BLOCK:
            {
                if (roomId == GLOBAL_CHAT) return;
                await LeaveRoom(roomId, false, false);
                break;
            }
            case ChatCode.MESSAGE:
            {

                if (channelData.roomId == GLOBAL_CHAT)
                {
                    if (channelData.users.FirstOrDefault(i => i.id == message.SenderId) == null)
                    {
                        Logger.NotificationInfo("New user in global chat", message.SenderId);
                        // Get user info if not existed in room data
                        var userInfo= await GQLController.Instance.GetUser(message.SenderId);
                        AddUserToRoom(GLOBAL_CHAT, userInfo);
                    }
                }
                else
                {
                    var user = channelData.users.FirstOrDefault(i => i.id == message.SenderId);
                    if (user == null)
                    {
                        Logger.Error("WaitForRoomAction", "User not found in room data");
                        return;
                    }
                }
        
                ChatMessageData newMessageData = null;
                var loadedFromList = false;
                Logger.NotificationInfo("New message received!", JsonConvert.SerializeObject(message));
                if (!HasRoom(roomId))
                {
                    // if no message data existed, get room messages instead of adding current 
                    await GetMessages(roomId);
                    newMessageData = _joinedChannelsByRoomIds[roomId].messages.Last();
                    loadedFromList = true;
                }
                else
                {
                    // for non-GLOBAL rooms, exit if messages came from other users
                    var sender = channelData.users.FirstOrDefault(u => u.id == message.SenderId);
                    if (sender == null) return;
                    try
                    {
                        var messageData = new ChatMessageData
                        {
                            id = message.MessageId,
                            user = sender,
                            content = action.message
                        };
                        _joinedChannelsByRoomIds[roomId].messages.Add(messageData);
                        newMessageData = messageData;
                    }
                    catch (Exception e)
                    {
                        Logger.Exception(e);
                        newMessageData = null;
                    }
                }

                if (newMessageData != null)
                {
                    Logger.Info(JsonConvert.SerializeObject(newMessageData));
                    _roomIdsWithUnseenMessages.Add(channelData.roomId);
                    UnityThread.executeInUpdate(() => { OnNewMessageReceived?.Invoke(roomId, newMessageData, loadedFromList);});
                }

                break;
            }
        }
        
    }

    public bool HasRoom(string roomId)
    {
        return _joinedChannelsByRoomIds.ContainsKey(roomId);
    }
    
    public static async Task<List<ChatMessageData>> GetMessages(string roomId)
    {
        // Get room data
        var roomData = Common.gameConfig.Chat._joinedChannelsByRoomIds.GetValueOrDefault(roomId);
        if (roomData == null) return new List<ChatMessageData>();
        
        if (roomData.messages.Any())
        {
            Logger.NotificationInfo("GetMessages", "Messages found, returning");
            return roomData.messages;
        }
        
        Logger.InvalidInfo("GetMessages", "No messages saved, refetching");
        try
        {
            var done = false;
            var batchSize = 100;
            var cursorSavingKey = "Chat_" + roomId;
            var loadedMessages = 0;
            var messagesCursor = PlayerPrefs.GetString(cursorSavingKey, string.Empty);
            while (!done)
            {
                // Get the current value of the cacheable cursor from PlayerPrefs
                var result = await ServerController.Instance.Client.ListChannelMessagesAsync(
                    Common.gameConfig.Session,
                    roomData.channelId,
                    batchSize,forward:true, messagesCursor);
                var messageCount = result.Messages.Count();
                loadedMessages += messageCount;
                
                // Get all user ids from messages
                var userIds = result.Messages.Select(m => m.SenderId).Distinct().ToArray();
                var userIdRs = await ServerController.Instance.Client.GetUsersAsync(
                    Common.gameConfig.Session,
                    userIds
                );
                foreach (var apiUser in userIdRs.Users)
                {
                    Logger.Info("Adding user to room", apiUser.Username);
                    Common.gameConfig.Chat.AddUserToRoom(roomId, UserInfoData.FromIApiUser(apiUser));
                }
            
                foreach (var m in result.Messages)
                {
                    var sender = roomData.users.FirstOrDefault(u => u.id == m.SenderId);
              
                    if (sender == null && GameConfig.IsMe(m.SenderId))
                    {
                        sender = Common.gameConfig.Owner;
                    }

                    if (sender == null)
                    {
                        continue;
                    }

                    try
                    {
                        var action = JsonConvert.DeserializeObject<ChatAction>(m.Content);
                        if (action.code != ChatCode.MESSAGE) continue;

                        roomData.messages.Add(
                            new ChatMessageData
                            {
                                id = m.MessageId,
                                user = sender,
                                content = action.message

                            }
                        );
                    }
                    catch (Exception e)
                    {
                        Logger.Error("Error parsing message", m.Content);
                    }
                }
                
                // If the message count this iteration matched the batch size, there may be more messages to get so continue
                if (messageCount == batchSize)
                {
                    Debug.Log("Attempting to get more messages.");
                    
                    // Update the cursor ready for the next iteration
                    messagesCursor = result.CacheableCursor;
                    
                    continue;
                }
        
                // If we reached this point, there are no more messages
                // Update the cacheable cursor stored in PlayerPrefs
                PlayerPrefs.SetString(cursorSavingKey, messagesCursor);

                // We're done
                Logger.Info($"Finished getting a total of {loadedMessages} messages.");
                done = true;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            roomData.messages.Clear();
        }
        return roomData.messages;
    }

    public static async void InitGlobalChat()
    {
        await JoinRoom(GLOBAL_CHAT, ChannelType.Room);
        Common.gameConfig.Chat.AddUsersToRoom(GLOBAL_CHAT,await GetUsersGlobal(GLOBAL_CHAT) );
    }
    public static async Task<List<UserInfoData>> GetUsersGlobal(string roomId)
    {
        var roomChatData = Common.gameConfig.Chat._joinedChannelsByRoomIds.GetValueOrDefault(roomId);
        if (roomChatData == null) return null;
        var channelId = roomChatData.channelId;
        var result = await ServerController.Instance.Client.ListChannelMessagesAsync(
            Common.gameConfig.Session,
            channelId,
            100,
            forward:true);
        if (result == null) return new List<UserInfoData>();
        
        HashSet<string> uniqueUserIds = new HashSet<string>();
        foreach (var rs in result.Messages)
        {
           if(GameConfig.IsMe(rs.SenderId)) continue;
          uniqueUserIds.Add(rs.SenderId);
        } 
        // Chuyển đổi lại thành danh sách các ID người dùng không trùng lặp
        List<string> uniqueUserIdsList = uniqueUserIds.ToList();
        
        // Get users by ids
        var APIusers = await ServerController.Instance.Client.GetUsersAsync(
            Common.gameConfig.Session, 
            uniqueUserIdsList);
        
        List<UserInfoData> userDatas = new List<UserInfoData>();
        foreach (var apiUser in APIusers.Users)
        {
            var infoData = UserInfoData.FromIApiUser(apiUser);
            userDatas.Add(infoData);
         
        }
        return userDatas;
    }

    private async Task WatchFriendsStatus(IEnumerable<string> userIds)
    {
        var rs = await ServerController.Instance.Socket.FollowUsersAsync(userIds);
        foreach (var presence in rs.Presences)
        {
            var index = _friends.FindIndex(item => item.id == presence.UserId);
            if (index < 0) continue;
            _friends[index].isOnline = true;
        }
    }

    private async void WaitForIncomingRequests(string data)
    {
        Logger.NotificationInfo("New incoming friend request", data);
        var requestData = JsonConvert.DeserializeObject<FriendRequestData>(data);

        try
        {
            // Get user data
            var rs = await ServerController.Instance.Client.GetUsersAsync(
                Common.gameConfig.Session,
                new string[] { },
                new string[] { requestData.username }
                );
            var user = rs.Users.FirstOrDefault(item => item.Username == requestData.username);
            if (user == null) return;

            await ReloadData(new List<ReloadableDataType>() { ReloadableDataType.IncomingRequests });
            UnityThread.executeInUpdate(() => OnIncomingRequestReceived?.Invoke(UserInfoData.FromIApiUser(user)));
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    private async void WaitForMyRequestAcceptance(string data)
    {
        Logger.NotificationInfo("Yoohoo! Friend request accepted", data);
        var requestData = JsonConvert.DeserializeObject<FriendRequestData>(data);

        // Remove pending request from list
        var index = _outgoingFriendRequests.FindIndex(item => item.name == requestData.username);
        if (index <= -1) return;
        
        var user = Common.Clone<UserInfoData>(_outgoingFriendRequests[index]);
        await ReloadData();
        await JoinRoom(user);
        // Callback
        UnityThread.executeInUpdate(
            () => OnOutgoingRequestAccepted?.Invoke(user)
        );

    }
    public static async Task<List<UserInfoData>> GetIncomingRequests(bool force = false)
    {
        // Get requests
        if (Common.gameConfig.Chat._incomingFriendRequests != null && !force)
            return Common.gameConfig.Chat._incomingFriendRequests;
        
        if(Common.gameConfig.Session is null) return new List<UserInfoData>();
        
        try
        {
            Common.gameConfig.Chat._incomingFriendRequests = new List<UserInfoData>();
            var rs = await ServerController.Instance.Client.ListFriendsAsync(
                Common.gameConfig.Session,
                (int)FriendState.Incoming,
                999
            );

            foreach (var item in rs.Friends)
            {
                Common.gameConfig.Chat._incomingFriendRequests.Add(UserInfoData.FromIApiUser(item.User));
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            Common.gameConfig.Chat._incomingFriendRequests = null;
            return new List<UserInfoData>();
        }
        return Common.gameConfig.Chat._incomingFriendRequests;
    }
    public static async Task<List<UserInfoData>> GetOutgoingRequests(bool force = false)
    {
        if(Common.gameConfig.Session is null) return new List<UserInfoData>();
        
        if (Common.gameConfig.Chat._outgoingFriendRequests == null || force)
        {
            try
            {
                Common.gameConfig.Chat._outgoingFriendRequests = new List<UserInfoData>();
                var rs = await ServerController.Instance.Client.ListFriendsAsync(
                    Common.gameConfig.Session,
                    (int)FriendState.Outgoing,
                    999
                );
                foreach (var item in rs.Friends)
                {
                    Common.gameConfig.Chat._outgoingFriendRequests.Add(UserInfoData.FromIApiUser(item.User));
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                Common.gameConfig.Chat._outgoingFriendRequests = null;
                return new List<UserInfoData>();
            }
        }
        return Common.gameConfig.Chat._outgoingFriendRequests;
    }
    public async Task<bool> RemoveFriendRequest(UserInfoData user)
    {
        try
        {
            await ServerController.Instance.Client.DeleteFriendsAsync(
            Common.gameConfig.Session,
            new[] { user.id });

            Logger.ValidInfo("Friend removed!", JsonConvert.SerializeObject(user));

            await GetIncomingRequests(force: true);
            UnityThread.executeInUpdate(() => OnIncomingRequestResolved?.Invoke(user));

            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    public static async Task<bool> CancelMyFriendRequest(UserInfoData user)
    {
        try
        {
            await ServerController.Instance.Client.DeleteFriendsAsync(
            Common.gameConfig.Session,
            new[] { user.id });

            Logger.ValidInfo("Cancelled my request", JsonConvert.SerializeObject(user));

            await GetOutgoingRequests(force: true);
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    public async Task<bool> AcceptFriendRequest(UserInfoData user)
    {
        try
        {
            await ServerController.Instance.Client.AddFriendsAsync(
            Common.gameConfig.Session,
            new[] { user.id });

            Logger.ValidInfo("Yay, we got a new friend", JsonConvert.SerializeObject(user));
            await GetFriends(force: true);
            await GetIncomingRequests( force: true);

            // Join new user chat room/Watch user online status
            await JoinRoom(user);
            await ServerController.Instance.Socket.FollowUsersAsync(new string[] { user.id });

            UnityThread.executeInUpdate(() =>  OnIncomingRequestResolved?.Invoke(user));
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    private void WaitForFriendStatusChange(IStatusPresenceEvent e)
    {
        Logger.NotificationInfo("*Gaze~~", e.ToString());
        foreach (var presence in e.Joins)
        {
            var index = _friends.FindIndex(item => item.id == presence.UserId);
            if (index < 0) continue;
            _friends[index].isOnline = true;
            UnityThread.executeInUpdate(() =>
            {
                OnFriendStatusChanged?.Invoke(_friends[index]);
            });
        }
       
        foreach (var presence in e.Leaves)
        {
       
            var index = _friends.FindIndex(item => item.id == presence.UserId);
            if (index < 0) continue;
            _friends[index].isOnline = false;
            UnityThread.executeInUpdate(() =>
            {
                
                OnFriendStatusChanged?.Invoke(_friends[index]);
            });
        }
    }

    public static async Task JoinRoom(UserInfoData user, ChannelType channelType = ChannelType.DirectMessage,bool JoinNoSocket=false)
    {
        if (Common.gameConfig.Chat._joinedChannelsByRoomIds.ContainsKey(user.id))
        {
            if(Common.gameConfig.Chat._joinedChannelsByRoomIds[user.id].isJoin)return;
        }
       
        if (await JoinRoom(user.id, channelType,JoinNoSocket:JoinNoSocket))
        {
            Logger.ValidInfo("JoinRoom", $"Successfully joining chat with {user.name}");
            Common.gameConfig.Chat.AddUserToRoom(user.id, user);
            
        }
    }

    public static async Task<bool> JoinRoom(
        string roomId, //use userID = roomId
        ChannelType channelType = ChannelType.DirectMessage,
        bool persistence = true,
        bool hidden = false
        ,bool JoinNoSocket=false)
    {
        if (Common.gameConfig.Chat._joinedChannelsByRoomIds.ContainsKey(roomId))
        {
            if(Common.gameConfig.Chat._joinedChannelsByRoomIds[roomId].isJoin) return false;
        }
        try
        {
            var channel = await ServerController.Instance.Socket.JoinChatAsync(
                roomId,
                channelType,
                persistence,
                hidden);

            if (Common.gameConfig.Chat._joinedChannelsByRoomIds.ContainsKey(roomId))
            {
                Common.gameConfig.Chat._joinedChannelsByRoomIds[roomId].channelId = channel.Id;
                Common.gameConfig.Chat._joinedChannelsByRoomIds[roomId].isJoin = true;
            }
            else
            {
                Common.gameConfig.Chat._joinedChannelsByRoomIds.ForceAdd(roomId, new ChatChannelData
                {
                    channelId = channel.Id,
                    roomId = roomId,
                    isJoin = true
                });
            }
            
            if (JoinNoSocket)
            {
                await LeaveRoom(roomId, false, false);
            }
            
            Logger.ValidInfo("JoinRoom", $"Joined room {roomId} | {channel.Id}");
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            Logger.InvalidInfo("JoinRoom", $"Failed joining chat room {roomId}");
            Common.gameConfig.Chat._joinedChannelsByRoomIds.ForceRemove(roomId);
            return false;
        }
    }

    private static async Task LeaveAllRoom()
    {
        var reqs = Common.gameConfig.Chat._joinedChannelsByRoomIds.Values
            .Select(channelData => ServerController.Instance.Socket.LeaveChatAsync(channelData.channelId))
            .ToList();

        await Task.WhenAll(reqs);
    }
    
    public static async Task<bool> LeaveRoom(string roomId, 
        bool shouldRemoveSavedMessages = false, bool shouldRemoveRoom=true
        )
    {
        if (!Common.gameConfig.Chat._joinedChannelsByRoomIds.ContainsKey(roomId)) return false;
        try
        {
            await ServerController.Instance.Socket.LeaveChatAsync(Common.gameConfig.Chat._joinedChannelsByRoomIds[roomId].channelId);
            if (shouldRemoveSavedMessages) Common.gameConfig.Chat._joinedChannelsByRoomIds[roomId].messages.Clear();
            if (shouldRemoveRoom)
            {
                Common.gameConfig.Chat._joinedChannelsByRoomIds.ForceRemove(roomId);
            }
            else
            {
                Common.gameConfig.Chat._joinedChannelsByRoomIds[roomId].isJoin = false;
            }
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    
    public async Task<ChatMessageData> SendMessage(string roomId, string message)
    {
        var userChatData = Common.GetValueOrDefault(_joinedChannelsByRoomIds, roomId);
        if (userChatData == null) return null;
        if (!userChatData.isJoin) return null;
        var messageContent = new ChatMessageContent()
        {
            content = message
        };
        var messageSendAck = await ServerController.Instance.Socket.WriteChatMessageAsync(
            userChatData.channelId,
            JsonConvert.SerializeObject(new ChatAction()
            {
                message = messageContent
            }));
 
        var messageData = new ChatMessageData
        {
            user = Common.gameConfig.Owner,
            content =messageContent,
            id = messageSendAck.MessageId
        };
    
        _joinedChannelsByRoomIds[roomId].messages.Add(messageData);
        return messageData;
    }

    /// <summary>
    /// Add friend using input username
    /// </summary>
    /// <returns>
    /// <para/>-1: null
    /// <para/>0: The selected user has already been friend
    /// <para/>+1: Ok
    /// </returns> 
    public async Task<int> AddFriend(UserInfoData user)
    {
        try
        {
           //  var userIds = await ServerController.Instance.Rpc.ListUserBySearch(
           //      Common.gameConfig.Session,
           //      username
           //  );
           // Debug.Log("khoa addfriend:"+username);
           //  if (!userIds.Any())
           //  {
           //      Logger.InvalidInfo("AddFriend", "Invalid username");
           //      return -1;
           //  }
           //
           //  var rs = await ServerController.Instance.Client.GetUsersAsync(
           //      Common.gameConfig.Session,
           //      userIds
           //  );
           // int tem= rs.Users.Count();
           // Debug.Log("khoa in addfre:" + tem + "/ " + username);
           //  if (!rs.Users.Any())
           //  {
           //      Logger.InvalidInfo("AddFriend", "Invalid username");
           //      return -1;
           //  }

           var userData = user;
            await ServerController.Instance.Client.AddFriendsAsync(
                Common.gameConfig.Session,
                new[] { userData.id }
            );

            // Check if user has already been friend || user inlisist Block
            List<UserInfoData> friendsBlocks =new List<UserInfoData>();
            friendsBlocks = await GetBlockedPlayers();
            if (_friends.Any(item => item.id == userData.id) || 
                friendsBlocks.Any(item => item.id == userData.id)){
                Logger.InvalidInfo("AddFriend", "The requesting user has already been friend");
                return 0;
            }
            // Add to friend list if the selected user has already been in incoming request list
            if (_incomingFriendRequests.Any(item => item.id == userData.id)) {
                await AcceptFriendRequest(userData);
                Logger.InvalidInfo("AddFriend", "The requesting user has already been friend");
                return 0;
            }
            Debug.Log(userData.name);
            Logger.ValidInfo("AddFriend", "Request sent");
            await GetOutgoingRequests(force: true);
            return +1;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            Logger.InvalidInfo("AddFriend", "Unexpected error");
            return -1;
        }
    }

    public static void Seen(string userId)
    {
        if (userId == null) return;
        Common.gameConfig.Chat._roomIdsWithUnseenMessages.ForceRemove(userId);
    }
    
    public IEnumerator AutoReload()
    {
        if (OfflineNetworkGuard.Default != null || ServerController.Instance?.Socket == null || ServerController.Instance.Socket is OfflineSocket)
            yield break;
        if (_lastReloadedAt == null) yield break;
        while (true)
        {
            var duration = DateTime.Now.Subtract(_lastReloadedAt.Value);
            if (duration.TotalSeconds >= RELOAD_DELAY_IN_SEC)
            {
                if (Common.lastLoadedGameScene != GameScenes.Game01)
                {
                    var task = ReloadData();
                    yield return new WaitUntil(() => task.IsCompleted);
                }
            }
           
            yield return new WaitForSeconds(RELOAD_DELAY_IN_SEC);
        }
    }
   

}