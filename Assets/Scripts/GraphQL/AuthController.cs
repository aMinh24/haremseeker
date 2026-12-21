using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using UnityEngine;

public enum NotificationCode
{
    IncomingMessage = -1,
    IncomingFriendRequestReceived = -2,
    OutgoingFriendRequestAccepted = -3,
    ArenaChallengeRequest = 100,
    ArenaCancelChallengeRequest = 101,
    NotificationCodeLevelUp = 102,
    NotificationCodeNewAchievement = 103,
    ConflictedSession = -7,
    UnseenMessage = 16,
}

public partial class GQLController
{
    public bool IsUserDataLoaded { get; private set; }
    private readonly Dictionary<NotificationCode, List<Action<string>>> _notificationCallbacksByCodes = new Dictionary<NotificationCode, List<Action<string>>>();
    private readonly List<Action<string>> _defaultNotificationCallbacks = new List<Action<string>>();

    public async Task<bool> InitAuth(Action<object> progressCallback = null)
    {
        if (IsUserDataLoaded)
        {
            return true;
        }

        if (ServerController.Instance == null || ServerController.Instance.Client == null)
        {
            return false;
        }

        if (Common.gameConfig.Session == null)
        {
            Common.gameConfig.Session = OfflineAuthProvider.Default.GetSession();
        }

        return await LoadGame(progressCallback);
    }

    public async Task<bool> Logout(bool ClearDataLogin = true)
    {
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

        if (ServerController.Instance?.Socket != null)
        {
            ServerController.Instance.Socket.ReceivedNotification -= HandleNotification;
        }
        _notificationCallbacksByCodes.Clear();
        _storageVersions.Clear();

        if (ClearDataLogin)
        {
            PlayerPrefs.DeleteKey(PrefKeys.AuthToken);
            PlayerPrefs.DeleteKey(PrefKeys.RefreshToken);
        }

        Common.gameConfig.Session = OfflineAuthProvider.Default.GetSession();
        Common.gameConfig.Owner = null;
        Common.ResetGameConfig();
        Common.gameConfig.Tutorial.CleanUp();

        Tracker.Instance?.TrackActionEvent(EventName.logOut.ToString());
        IsUserDataLoaded = false;
        if (GameSettingsController.Instance?.gameSettings != null)
        {
            GameSettingsController.Instance.gameSettings.IsfirstLogin = false;
        }

        ServerController.Instance?.Init();
        return true;
    }

    public Task<bool> SendRegisterOtp(string email, bool isLink = false)
    {
        OfflineNetworkGuard.Default.RecordBlocked("GQLController.SendRegisterOtp");
        return Task.FromResult(false);
    }

    public Task<bool> SendRecoverPasswordOtp(string email)
    {
        OfflineNetworkGuard.Default.RecordBlocked("GQLController.SendRecoverPasswordOtp");
        return Task.FromResult(false);
    }

    public Task<LoginInfoData> SignUp(string otp, string email, string name, string password, bool shouldSave = true)
    {
        OfflineNetworkGuard.Default.RecordBlocked("GQLController.SignUp");
        var session = OfflineAuthProvider.Default.GetSession();
        CacheSession(session);
        return Task.FromResult(new LoginInfoData
        {
            accessToken = session.AuthToken,
            refreshToken = session.RefreshToken
        });
    }

    public Task<LoginInfoData> LinkToEmail(ISession session, string email, string password, string otp, string name, bool shouldSave = false)
    {
        OfflineNetworkGuard.Default.RecordBlocked("GQLController.LinkToEmail");
        var current = session ?? OfflineAuthProvider.Default.GetSession();
        return Task.FromResult(new LoginInfoData
        {
            accessToken = current.AuthToken,
            refreshToken = current.RefreshToken
        });
    }

    public Task<bool> RecoverPassword(string otp, string email, string password)
    {
        OfflineNetworkGuard.Default.RecordBlocked("GQLController.RecoverPassword");
        return Task.FromResult(false);
    }

    private static void CacheSession(ISession session)
    {
        Common.gameConfig.Session = session ?? OfflineAuthProvider.Default.GetSession();
    }

    public async Task<bool> LoadGame(Action<object> progressCallback = null)
    {
        try
        {
            progressCallback?.Invoke(.51f);
            await GetOwner();
            progressCallback?.Invoke(.52f);
            await SyncServerTime();
            progressCallback?.Invoke(.53f);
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
            await Common.gameConfig.WaveDefense.Init();
            progressCallback?.Invoke(.81f);
            await Common.gameConfig.Tower.Init();
            progressCallback?.Invoke(.82f);
            await Common.gameConfig.Campaign.Init();
            progressCallback?.Invoke(.83f);
            await Common.gameConfig.Chat.Init();
            progressCallback?.Invoke(.84f);
            await Common.gameConfig.Rougelike.Init();
            progressCallback?.Invoke(.85f);
            await Common.gameConfig.Arena.Init();
            progressCallback?.Invoke(.86f);
            await Common.gameConfig.HeroLevel.Init();
            progressCallback?.Invoke(.87f);
            await Common.gameConfig.Achievement.Init();
            progressCallback?.Invoke(.88f);
            await Common.gameConfig.Tutorial.Init();
            progressCallback?.Invoke(.89f);
            await Common.gameConfig.Tutorial.TryClaimOnLoadGame();

            if (ServerController.Instance?.Socket != null)
            {
                ServerController.Instance.Socket.ReceivedNotification -= HandleNotification;
                ServerController.Instance.Socket.ReceivedNotification += HandleNotification;
            }

            IsUserDataLoaded = true;
            progressCallback?.Invoke(.9f);
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            IsUserDataLoaded = false;
            return false;
        }
    }

    public Task<LoginInfoData> Login(string emailOrUsername, string password, bool shouldSave = true, bool restoreAccount = false)
    {
        OfflineNetworkGuard.Default.RecordBlocked("GQLController.Login");
        var session = OfflineAuthProvider.Default.GetSession();
        CacheSession(session);
        return Task.FromResult(new LoginInfoData
        {
            accessToken = session.AuthToken,
            refreshToken = session.RefreshToken
        });
    }

    public async Task<bool> GetOwner()
    {
        try
        {
            if (Common.gameConfig.Session == null)
            {
                Common.gameConfig.Session = OfflineAuthProvider.Default.GetSession();
            }
            if (ServerController.Instance?.Socket != null && !ServerController.Instance.Socket.IsConnected)
            {
                await ServerController.Instance.Socket.ConnectAsync(Common.gameConfig.Session, true);
            }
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
            return true;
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
            var metaData = !string.IsNullOrEmpty(account.User.Metadata)
                ? JsonConvert.DeserializeObject<UserInfoMetaData>(account.User.Metadata)
                : null;
            var displayName = !string.IsNullOrEmpty(account.User.DisplayName)
                ? account.User.DisplayName
                : account.User.Username;

            int avatarId = 0;
            if (!string.IsNullOrEmpty(account.User.AvatarUrl))
            {
                int.TryParse(account.User.AvatarUrl, out avatarId);
            }

            Common.gameConfig.Owner = new UserInfoData
            {
                id = account.User.Id,
                uid = account.User.Id,
                name = displayName,
                userName = account.User.Username,
                email = account.Email,
                avatarGame = avatarId,
                avatarFrame = metaData?.avatarFrame ?? 0,
                wallet = Common.jsonToObject<UserInfoDataWallet>(account.Wallet) ?? new UserInfoDataWallet { level = 1, xp = 0 },
                typeLogin = TypeLogin.None,
                isOnline = true
            };
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    public async Task UpdateOwnerData(string displayName, int avatarId, int avatarFrameId = -1, string langTag = "en")
    {
        await ServerController.Instance.Client.UpdateAccountAsync(
            Common.gameConfig.Session,
            Common.gameConfig.Owner?.userName ?? OfflineAuthProvider.DefaultUsername,
            displayName: displayName,
            avatarUrl: avatarId.ToString(),
            langTag: langTag);

        if (avatarFrameId != -1)
        {
            OfflineAuthProvider.Default.UpdateAccount(avatarFrameUrl: avatarFrameId.ToString());
        }

        if (Common.gameConfig.Owner != null)
        {
            Common.gameConfig.Owner.name = displayName;
            Common.gameConfig.Owner.avatarGame = avatarId;
            if (avatarFrameId != -1) Common.gameConfig.Owner.avatarFrame = avatarFrameId;
            Common.gameConfig.Owner.langTag = langTag;
        }
    }

    public bool SubscribeToNotificationWatcher(NotificationCode code, Action<string> dataWatcher)
    {
        if (dataWatcher == null) return false;
        OfflineNetworkGuard.Default.RecordStubbed($"GQLController.SubscribeToNotificationWatcher:{code}");
        if (!_notificationCallbacksByCodes.ContainsKey(code))
        {
            _notificationCallbacksByCodes.Add(code, new List<Action<string>>());
        }

        var listWatcher = _notificationCallbacksByCodes[code];
        if (!listWatcher.Contains(dataWatcher))
        {
            listWatcher.Add(dataWatcher);
        }
        return true;
    }

    public bool UnsubscribeFromNotificationWatcher(NotificationCode code, Action<string> dataWatcher)
    {
        if (dataWatcher == null || !_notificationCallbacksByCodes.ContainsKey(code)) return false;
        return _notificationCallbacksByCodes[code].Remove(dataWatcher);
    }

    private void BroadcastActionByNotification(IApiNotification notification, bool shouldTrigger = true)
    {
        if (notification == null) return;
        lock (_notificationCallbacksByCodes)
        {
            foreach (var key in _notificationCallbacksByCodes.Keys.ToList())
            {
                if (notification.Code == (int)key && shouldTrigger)
                {
                    foreach (var cb in _notificationCallbacksByCodes[key].ToList())
                    {
                        cb?.Invoke(notification.Content);
                    }
                    return;
                }
            }
        }
    }

    private void HandleNotification(IApiNotification notification)
    {
        BroadcastActionByNotification(notification);
        foreach (var cb in _defaultNotificationCallbacks)
        {
            cb?.Invoke(notification?.Content);
        }
    }
}
