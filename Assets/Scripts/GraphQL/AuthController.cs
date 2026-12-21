using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nakama;
using Newtonsoft.Json;
using UnityEngine;

public enum NotificationCode {
    IncomingMessage = -1,
    IncomingFriendRequestReceived = -2,
    OutgoingFriendRequestAccepted = -3,
    ArenaChallengeRequest = 100, 
    ArenaCancelChallengeRequest = 101, 
    NotificationCodeLevelUp = 102, 
    NotificationCodeNewAchievement= 103,
    ConflictedSession = -7,
    UnseenMessage = 16,
}

public partial class GQLController
{
    public bool IsUserDataLoaded { get; private set; }
    private Dictionary<NotificationCode, List<Action<string>>> _notificationCallbacksByCodes = new Dictionary<NotificationCode, List<Action<string>>>();
    private readonly List<Action<string>> _defaultNotificationCallbacks = new List<Action<string>>();
    private readonly List<NotificationCode> _removableNotificationCode = new List<NotificationCode>() {
        NotificationCode.IncomingMessage,
        NotificationCode.IncomingFriendRequestReceived,
        NotificationCode.ConflictedSession,
        NotificationCode.ArenaChallengeRequest,
        NotificationCode.OutgoingFriendRequestAccepted, 
        NotificationCode.UnseenMessage
    };

    public async Task<bool> InitAuth(Action<object> progressCallback = null)
    {
        if (IsUserDataLoaded)
        {
            return true;
        }
        if (!await Common.CheckInternetConnectionAsync()) return false;
        if (Common.gameConfig.Session == null)
        {
            try
            {
                await GetSessionFromSavedToken();
            }
            catch (Exception) { }
        }
        var hasLoggedIn = Common.gameConfig.Session != null;
        if (!hasLoggedIn)
        {
            return false;
        }
        return await LoadGame(progressCallback);
    }
    public async Task<bool> Logout(bool ClearDataLogin =true)
    {
        // Clean up controllers
        JobController.Instance?.CleanUp();
        await Task.WhenAll(
            Common.gameConfig.Arena.CleanUp(),
            Common.gameConfig.Campaign.CleanUp(),
            Common.gameConfig.WaveDefense.CleanUp(),
            Common.gameConfig.Rougelike.CleanUp(),
            Common.gameConfig.Tower.CleanUp(),
            Common.gameConfig.Chat.CleanUp()
        );
        
        Common.gameConfig.isGameLoaded = false;

        // Clean-up notification watcher
        ServerController.Instance.Socket.ReceivedNotification -= HandleNotification;
        _notificationCallbacksByCodes.Clear();
        
        // clear storage version
        _storageVersions.Clear();

      if(ClearDataLogin){
          // Remove local session
          PlayerPrefs.DeleteKey(PrefKeys.AuthToken);
          PlayerPrefs.DeleteKey(PrefKeys.RefreshToken);
      }

        // Remove current session
        Common.gameConfig.Session = null;
        Common.gameConfig.Owner = null;
        Common.ResetGameConfig();
        
        // Clean Tutorial 
        Common.gameConfig.Tutorial.CleanUp();
        
        // Tracking Logout event
        Tracker.Instance.TrackActionEvent(EventName.logOut.ToString());
        IsUserDataLoaded = false;
        GameSettingsController.Instance.gameSettings.IsfirstLogin = false;
        // Reset server controller
        ServerController.Instance.Init();
        return true;
    }

  
    public async Task<bool> SendRegisterOtp(string email,bool isLink=false)
    {
        try
        {
            // var json = Common.dictionaryToJson(new Dictionary<string, object>{
            //     { "email", email }
            // }, false);
            // var rs = await ServerController.Instance.CallRpcFunc("sendOtp", json);
            var rs =isLink? await ServerController.Instance.Rpc.SendOtpLink(email): await ServerController.Instance.Rpc.SendOtp(email);
            Logger.Info("SendRegisterOtp", $"Result | {rs.ToString()}");
            return true;

        }
        catch (Exception e)
        {
            throw e;
        }
    }
    public async Task<bool> SendRecoverPasswordOtp(string email)
    {
        try
        {
            // var json = Common.dictionaryToJson(new Dictionary<string, object>{
            //     { "email", email }
            // }, false);
            // var rs = await ServerController.Instance.CallRpcFunc("sendResetOtp", json);
            var rs = await ServerController.Instance.Rpc.SendResetOtp(email);
            Logger.Info("SendRecoverPasswordOtp", $"Result | {rs.ToString()}");
            return true;

        }
        catch (Exception e)
        {
            throw e;
        }
    }

    public async Task<LoginInfoData> SignUp(string otp, string email, string name, string password, bool shouldSave=true)
    {
        try
        {
            var session = await ServerController.Instance.Client.AuthenticateEmailAsync(email, password, name, true, new Dictionary<string, string>
            {
                ["otp"] = otp
            });
            await ServerController.Instance.Client.UpdateAccountAsync(session, username:name,displayName:name);
            var data = new LoginInfoData
            {
                accessToken = session.AuthToken,
                refreshToken = session.RefreshToken
            };
            
            // Common.gameConfig.session = session;
            if(shouldSave) SaveTokensToLocal(session);
            Tracker.Instance.TrackScreenEvent("Login");
        
            CacheSession(session);
            
            return data;
        }
        catch (Exception e)
        {
            throw e;
        }
    }

    public async Task<LoginInfoData> LinkToEmail(ISession session, string email, string password,string otp,string name,
        bool shouldSave = false)
    {
     
        try
        {
            //link new email to account
            await  ServerController.Instance.Client.LinkEmailAsync(session, email, password
                , new Dictionary<string, string>
                {
                    ["otp"] = otp
                });
            //Rename This useraccount
            await ServerController.Instance.Client.UpdateAccountAsync(session,username: name,displayName:name);
            
            //get current deviceID and unlink it
            IApiAccount _apiCurrentAccount= await ServerController.Instance.Client.GetAccountAsync(session);
            var currentStatus=_apiCurrentAccount.Devices.GetEnumerator();
            if (currentStatus.MoveNext() && currentStatus.Current.Id != null) //check if current account have devicedID -> acc guest
            {
                await ServerController.Instance.Client.UnlinkDeviceAsync(session,currentStatus.Current.Id);
                Debug.LogError("hehe:"+currentStatus.Current.Id);
            }
          
            var data = new LoginInfoData
            {
                accessToken = session.AuthToken,
                refreshToken = session.RefreshToken
            };
            if(shouldSave) SaveTokensToLocal(session);
            return data;
        }
        catch (Exception e)
        {
            throw e;
        }
    }

    public async Task<bool> RecoverPassword(string otp, string email, string password)
    {
        try
        {
            var rs = await ServerController.Instance.Rpc.VerifyResetOtp(email, otp, password);
            return true;
        }
        catch (Exception e)
        {
            throw e;
        }
    }

    private async Task<LoginInfoData> GetSessionFromSavedToken()
    {
        try
        {
            var session = GetSessionFromLocal();
            if (session == null) return null;
            if (session.IsExpired)
            {
                Logger.Warning("GetSessionFromSavedToken", "Token expired, refreshing");
                session = await ServerController.Instance.Client.SessionRefreshAsync(session);
                SaveTokensToLocal(session);
            }
            var data = new LoginInfoData
            {
                accessToken = session.AuthToken,
                refreshToken = session.RefreshToken
            };

            // Common.gameConfig.session = session;
            CacheSession(session);
            return data;
        }
        catch (Exception e)
        {
            throw e;
        }
    }

    private static void CacheSession(ISession session)
    {
        Common.gameConfig.Session = session;
    }

    private void SaveTokensToLocal(ISession session)
    {
        Logger.Info("SaveTokensToLocal", $"Saving token to local | {session.ToString()}");

        PlayerPrefs.SetString(PrefKeys.AuthToken, session.AuthToken);
        PlayerPrefs.SetString(PrefKeys.RefreshToken, session.RefreshToken);
    }

    private ISession GetSessionFromLocal()
    {
        var authToken = PlayerPrefs.GetString(PrefKeys.AuthToken, null);
        var refreshToken = PlayerPrefs.GetString(PrefKeys.RefreshToken, null);

        Logger.Info("GetSessionFromLocal", $"authToken={authToken} | refreshToken={refreshToken}");
        return Session.Restore(authToken, refreshToken);
    }
    // Hoai Nam: Load game progress: from 50% to 90%
    public async Task<bool> LoadGame(Action<object> progressCallback = null)
    {
        try
        {
            progressCallback?.Invoke(.51f);
            await GetOwner();
            progressCallback?.Invoke(.52f);
            await SyncServerTime();
            progressCallback?.Invoke(.53f);
            // await Common.gameConfig.ActionHistory.Load();
            await GameConfig.GetGameResources();
            progressCallback?.Invoke(.54f);
            await GameStorage.Load();
            progressCallback?.Invoke(.55f);
            await GameStorage.GetUnitLevelUpgradeResource();
            progressCallback?.Invoke(.6f);
            await GameStorage.GetMyMainHal();
            progressCallback?.Invoke(.65f);
            await GameStorage.ReloadResourceByCategory(ResourceCategories.InitGame);
            progressCallback?.Invoke(.7f);
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Quest);
            progressCallback?.Invoke(.75f);
            await GameStorage.ReimportCards();
            progressCallback?.Invoke(.8f);
            // await Task.WhenAll(
            //     Common.gameConfig.WaveDefense.Init(),
            //     Common.gameConfig.Tower.Init(),
            //     Common.gameConfig.Campaign.Init(),
            //     Common.gameConfig.Chat.Init(),
            //     Common.gameConfig.Rougelike.Init(),
            //     // Common.gameConfig.QuestManager.Load(),
            //     Common.gameConfig.Arena.Init(),
            //     Common.gameConfig.HeroLevel.Init(),
            //     Common.gameConfig.Achievement.Init(),
            //     Common.gameConfig.Tutorial.Init()
            //     );
            await Common.gameConfig.WaveDefense.Init();
            progressCallback?.Invoke(.81f);
            await Common.gameConfig.Tower.Init();
            progressCallback?.Invoke(.82f);
            await Common.gameConfig.Campaign.Init();
            progressCallback?.Invoke(.83f);
            await Common.gameConfig.Chat.Init();
            progressCallback?.Invoke(.84f);
            await Common.gameConfig.Rougelike.Init();
            // Common.gameConfig.QuestManager.Load(),
            progressCallback?.Invoke(.85f);
            await Common.gameConfig.Arena.Init();
            progressCallback?.Invoke(.86f);
            await Common.gameConfig.HeroLevel.Init();
            progressCallback?.Invoke(.87f);
            await Common.gameConfig.Achievement.Init();
            progressCallback?.Invoke(.88f);
            await Common.gameConfig.Tutorial.Init();
            //check if success all misson but not claim reward -> claim it
            progressCallback?.Invoke(.89f);
            
            
//s             COMMENT TO BUILD PRO TESTING
            await Common.gameConfig.Tutorial.TryClaimOnLoadGame();
            
            
            
            await GetOfflineNotifications();
            var gameSettings = GameSettingsController.Instance.gameSettings;
            GameSettingsController.Instance.SaveLanguageToServer(gameSettings.langCode);
            // Listen to notification
            ServerController.Instance.Socket.ReceivedNotification += HandleNotification;
            IsUserDataLoaded = true;
            

            // set service's custom user id
            if(Common.gameConfig.Owner is not null)
            {
                try
                {
                    var customId = $"{Common.gameConfig.Owner.uid} ({Common.gameConfig.Owner.id}, {Common.gameConfig.Owner.name}, {Common.gameConfig.Owner.email})";
                    Tracker.Instance?.SetUserCustomId(customId);
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                }
            }
            progressCallback?.Invoke(.9f);
            return true;

        }catch (Exception e)
        {
            Logger.Exception(e);
            await Logout();
            throw e;
        }
    }
    public async Task<LoginInfoData> Login(string emailOrUsername, string password, bool shouldSave = true,bool restoreAccount=false)
    {
        var isEmail = Common.IsValidEmail(emailOrUsername);
        try
        {
            // Logger.Info("Login", $"{emailOrUsername} | {password} | shouldSave={shouldSave}");
            var session = restoreAccount != true
                ? await ServerController.Instance.Client.AuthenticateEmailAsync(
                    isEmail ? emailOrUsername : "",
                    password,
                    !isEmail ? emailOrUsername : null,
                    false
                )
                : await ServerController.Instance.Client.AuthenticateEmailAsync(
                    isEmail ? emailOrUsername : "",
                    password,
                    !isEmail ? emailOrUsername : null,
                    false,
                    new Dictionary<string, string>
                    {
                        ["undelete"] = "1"
                    }
                );
            var account= await ServerController.Instance.Client.GetAccountAsync(session);
            if (account.User.DisplayName == null)
            {
                await ServerController.Instance.Client.UpdateAccountAsync(session, displayName: account.User.Username,
                    username: account.User.Username);
            }
            Logger.Info("Login", "Success");
            var data = new LoginInfoData
            {
                accessToken = session.AuthToken,
                refreshToken = session.RefreshToken
            };

            if (shouldSave)
            {
                SaveTokensToLocal(session);
            }
            
            Tracker.Instance.TrackScreenEvent("Login");

            // Common.gameConfig.session = session;
            CacheSession(session);
            return data;
        }
        catch (Exception e)
        {
            
            throw e;
        }
    }
    public async Task<bool> GetOwner()
    {
        try
        {
            await ServerController.Instance.Socket.ConnectAsync(Common.gameConfig.Session, true);
            Logger.Info("GetOwner", "Socket connected");
            return await ReloadOwner();
            
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    private async Task<bool> SyncServerTime()
    {
        try
        {
            var serverInfo = await ServerController.Instance.Rpc.GetServerInfo();
            Common.gameConfig.UpdateServerTime(serverInfo);
            Logger.Info("GetServerInfo", "Socket connected");
            return await ReloadOwner();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    

    public async Task<bool> ReloadOwner()
    {
        try
        {
            var account = await ServerController.Instance.Client.GetAccountAsync(Common.gameConfig.Session);
            Logger.Info("GetOwner", $"account | {account.ToString()}");
            var metaData = JsonConvert.DeserializeObject<UserInfoMetaData>(account.User.Metadata);
            var displayName = account.User.DisplayName != null ? account.User.DisplayName : account.User.Username;
           var typelog =GetTypeLogin(account);
            var data = new UserInfoData
            {
                id = account.User.Id,
                name = displayName,
                userName = account.User.Username,
                email = account.Email,
                avatarGame = int.Parse(account.User.AvatarUrl ?? "0"),
                avatarFrame = metaData?.avatarFrame ?? 0,
                wallet = Common.jsonToObject<UserInfoDataWallet>(account.Wallet),
                typeLogin = typelog
            };
            SubscribeToNotificationWatcher(NotificationCode.ConflictedSession, WatchConflictedSession);
            Logger.Info("GetOwner", "Waiting for conflict");
            Common.gameConfig.Owner = data;
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
        
    }

    private TypeLogin GetTypeLogin(IApiAccount apiAcc)
    {
     
        if (apiAcc.Devices.Count() != 0)
        {
          return TypeLogin.Device;
        }
        else if (apiAcc.Email.Count() !=0)
        {
            return TypeLogin.Email;
        }
        else if (apiAcc.User.FacebookId!=null)
        {
            return TypeLogin.Facebook;
        }
        else if (apiAcc.User.GoogleId!=null)
        {
            return TypeLogin.Google;
        }else if (apiAcc.User.AppleId!=null)
        {
            return TypeLogin.Apple;
        }
        else
        {
          return TypeLogin.None;
        }
        // Use a switch expression for more concise type checking
        /*return apiAcc switch
        {
            { Devices.Count(): !=0 } => TypeLogin.Device,
            { Email.Count(): !=} => TypeLogin.Email,
            { User: { FacebookId: not null } } => TypeLogin.Facebook,
            { User: { GoogleId: not null } } => TypeLogin.Google,
            { User: { AppleId: not null } } => TypeLogin.Apple,
            _ => TypeLogin.None
        };*/
    }
    private void WatchConflictedSession(string content)
    {
        if (Common.gameConfig.Session is null || Common.gameConfig.Owner is null) return;
        
        try
        {
            lock (_notificationCallbacksByCodes)
            {
                _notificationCallbacksByCodes[NotificationCode.ConflictedSession].Remove(WatchConflictedSession);
            }
        }
        catch (Exception e) { }
        
        Common.gameConfig.Session = null;
        Common.gameConfig.Owner = null;
        
        Logout();
        
        UnityThread.executeInLateUpdate(() =>
        {
            Common.LoadScene(GameScenes.Login, new RSLoadSceneData(){ initLoginData = new RSInitLoginData() { duplicateSession = true } });
        });
        
        
    }

    // public async Task UpdateOwnerData(string username, int avatarId, string langTag = "en")
    // {
    //     try
    //     {
    //         await ServerController.Instance.Client.UpdateAccountAsync(Common.gameConfig.Session, username, avatarUrl: avatarId.ToString(), langTag: langTag);
    //
    //         Common.gameConfig.Owner.name = username;
    //         Common.gameConfig.Owner.avatarGame = avatarId;
    //     }
    //     catch (Exception e)
    //     {
    //         throw e;
    //     }
    // }
    
    public async Task UpdateOwnerData(string displayName, int avatarId, int avatarFrameId = -1, string langTag = "en")
    {
        try
        {
            if (avatarFrameId != -1)
            {
                await ServerController.Instance.Rpc.UpdateAccountInfo(
                    Common.gameConfig.Session, displayName, avatarUrl: avatarId.ToString(), avatarFrameUrl: avatarFrameId.ToString());
                
                Common.gameConfig.Owner.avatarFrame = avatarFrameId;
            }
            else
            {
                await ServerController.Instance.Client.UpdateAccountAsync(
                    Common.gameConfig.Session,Common.gameConfig.Owner.userName ,displayName:displayName, avatarUrl: avatarId.ToString());
                
                Common.gameConfig.Owner.name = displayName;
                Common.gameConfig.Owner.avatarGame = avatarId;
            }
    
        }
        catch (Exception e)
        {
            throw e;
        }
    }

    public bool SubscribeToNotificationWatcher(NotificationCode code, Action<string> dataWatcher) {
        if (!_notificationCallbacksByCodes.ContainsKey(code)) {
            _notificationCallbacksByCodes.Add(code, new List<Action<string>>());
        }

        var listWatcher = _notificationCallbacksByCodes[code]; 
        if(!listWatcher.Contains(dataWatcher)) {
            _notificationCallbacksByCodes[code].Add(dataWatcher);
        }
        
        return true;
    }
    public bool UnsubscribeFromNotificationWatcher(NotificationCode code, Action<string> dataWatcher) {
        if (!_notificationCallbacksByCodes.ContainsKey(code)) return false;
        if (_notificationCallbacksByCodes[code].IndexOf(dataWatcher) < 0) return false;
        
        _notificationCallbacksByCodes[code].Remove(dataWatcher);
        return true;
    }

    private async Task  GetOfflineNotifications(int limit = 100) {
        var rs = await  ServerController.Instance.Client.ListNotificationsAsync(
            Common.gameConfig.Session, limit, cacheableCursor: null);

        Logger.NotificationInfo("GetOfflineNotifications", rs.ToString());
        
        var removableIds = new List<string>();
        foreach(var item in rs.Notifications) {
            if (_removableNotificationCode.Contains((NotificationCode) item.Code)) {
                removableIds.Add(item.Id);
            }
            BroadcastActionByNotification(
                item, 
                item.Code == (int) NotificationCode.UnseenMessage);
        }
        if (removableIds.Count > 0) {
            await ServerController.Instance.Client.DeleteNotificationsAsync(
                Common.gameConfig.Session,
                removableIds
            );
            Logger.NotificationInfo("Clean up Offline notifications");
        }
        Logger.ValidInfo("GetOfflineNotifications", "DONE");
    }

    private void BroadcastActionByNotification(IApiNotification notification, bool shouldTrigger = true) {
        lock (_notificationCallbacksByCodes)
        {
            foreach (var key in _notificationCallbacksByCodes.Keys.ToList()) {
                if (notification.Code == (int) key && shouldTrigger) {
                    // Broadcast to all detached callbacks
                    foreach(var cb in _notificationCallbacksByCodes[key].ToList()) {
                        cb.Invoke(notification.Content);
                    }
                    return;
                }
            }
        }
        
    }

    private void HandleNotification(IApiNotification notification) {
        BroadcastActionByNotification(notification);
        _defaultNotificationCallbacks.ForEach(cb => cb.Invoke(notification.Content));
    }
}
