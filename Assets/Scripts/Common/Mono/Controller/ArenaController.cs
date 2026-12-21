using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Constants;
using Game;
using Game.Constants;
using Google.MiniJSON;
using Mobile.UI.Modals;
using Nakama;
using NaughtyAttributes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ArenaController: GameModeController
{
    #region ENUMS

    private enum MatchListenerType {
        Idle,
        WaitingForResponse, 
        Exit 
    }
    #endregion
    
    #region Variables
    public Challenger PlayerData;

    // public Challenger OpponentPlayerData;

    public Challenger CurrentPlayer1
    {
        get
        {
            if (IsInCustomMatch) return CurrentCustomMatch.Host;
            if (IsInRandomMatch) return CurrentRandomMatch.Me;
            return null;
        }
    }
    public Challenger CurrentPlayer2
    {
        get
        {
            if (IsInCustomMatch) return CurrentCustomMatch.Joiner;
            if (IsInRandomMatch) return CurrentRandomMatch.Opponent;
            return null;
        }
    }
    public ArenaRandomMatchData CurrentRandomMatch;
    public ArenaCustomMatchData CurrentCustomMatch;
    
    private readonly List<Challenger> _invitedPlayers = new List<Challenger>();
    public bool IsHostingCustomMatch => GameConfig.IsMe(CurrentCustomMatch?.Host?.id);
    public bool IsJoiningCustomMatch => GameConfig.IsMe(CurrentCustomMatch?.Joiner?.id);

    public bool IsWatchingCustomMatch =>
        CurrentCustomMatch?.Watchers?.Any(user => user.id == Common.gameConfig.Owner.id) ?? false;
    public ArenaCustomMatchData IncomingCustomMatch;
    public Dictionary<string, ArenaCustomMatchData> PendingFriendlyMatches = new Dictionary<string, ArenaCustomMatchData>();
    public static bool IsInCustomMatch => Common.gameConfig.Arena.CurrentCustomMatch?.Host != null;
    public static bool IsInRandomMatch => Common.gameConfig.Arena.CurrentRandomMatch != null;
    public static bool IsInAMatch => IsInCustomMatch || IsInRandomMatch;
    public string CurrentMatchId => CurrentCustomMatch?.MatchId ?? CurrentRandomMatch?.MatchId;
    public static string DefaultCustomMatchName => LanguageKeys.ArenaMatchName.Text(new string[]{Common.gameConfig.Owner.name});
    public event Action<Challenger, GameMode, bool> CustomMatchPresenseChangeNotifier; 
    public event Action<string> IngameActionReceivedNotifier;
    public event Action<IMatchPresenceEvent> IngamePresenceChangeNotifier;
    public event Action<bool> MatchingSuccessNotifier;
    public event Action<ArenaPreBattleActionData> PreActionReceivedNotifier;
    public event Action<string> RoomDestroyedByHostNotifier;



    public void RemoveListennerRoomDestroy(){
        RoomDestroyedByHostNotifier = null;
    }
    /// <summary>
    /// Event on room navigation
    /// <returns>(1) status = success/failed</returns>
    /// <returns>(2) scene</returns>
    /// <returns>(3) navigation data</returns>
    /// </summary>
    public event Action<bool, GameScenes, object> RoomNavigationNotifier;
    
    /// <summary>
    /// Event on room change (for in-room behavior)
    /// <returns>(1) prev match id</returns>
    /// <returns>(2) current match id</returns>
    /// </summary>
    public event Action<string, string> RoomChangedNotifier;
    
    private GameMode? _role = null;
    public static GameMode? Role => Common.gameConfig.Arena._role;
    public bool HasChallengeAccepted;
    public bool HasChallengeResolved;

    public IMatch lastJoinedMatch { get; private set; }

    public bool HasEnoughUnitSelected => PlayerData?.arenaUnitResourceIds?.Count >= GameConfig.MAX_UNIT_SELECTION;
    public bool IsHoldingRequest;
    private bool _isWatchingForReq;
    private IMatchmakerTicket _matchmakerTicket;
    public bool IsMatching => _matchmakerTicket != null;
    private bool _isJoiningMatch = false;

    #endregion
    public void RemoveListennerOfCustomMatchPresenseChangeNotifier(string name){
{
    if (Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier != null)
    {
        Delegate[] invocationList = Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier.GetInvocationList();
        
        foreach (Delegate d in invocationList)
        {
            if (d.Method.Name == name)
            {
                Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier -= 
                    (Action<Challenger, GameMode, bool>)d;
            }
        }
    }
}
    }
    #region Default Methods
    public override async Task<bool> Init()
    {
        ControllerName = "Arena controller";
        LeaderboardName = Leaderboards.ArenaMode;
        storageCollection = "arena";
        storageKey = "data";

        var rs = true;
        if (await GetPlayerData()) WatchIncomingRequest();
        else
        {
            Logger.InvalidInfo("No arena data found, creating...");
            rs = await SavePlayerData(Challenger.FromUserInfoData(Common.gameConfig.Owner));
        }
        return rs && await base.Init();
    }
        

        

    public override async Task<bool> GetPlayerData()
    {
        try
        {
            var user = Common.gameConfig.Owner;
            var challengerData = await GetPlayerArenaData(user.id, user);
            if (challengerData == null)
            {
                PlayerData = Challenger.FromUserInfoData(Common.gameConfig.Owner);
                PlayerData.wallet = new UserInfoDataWallet()
                {
                    level = Common.gameConfig.Owner.wallet.level
                };
            }
            else
            {
                challengerData.id = user.id;
                PlayerData = challengerData;
            }
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    
    public async Task<bool> SavePlayerData(Challenger data)
    {
        PlayerData = data;
        return await base.SavePlayerData( PlayerData.ToJson().ToString());
    }

    public async Task<bool> SavePlayerData(
        List<UnitConfig> saveableUnits = null)
    {
        PlayerData ??= Challenger.FromUserInfoData(Common.gameConfig.Owner);
        if (saveableUnits != null)
        {
            PlayerData.arenaUnitIds = saveableUnits
                .Select(x=>x.unitInfo.id)
                .ToList()
                .GetRange(0, 3);
            PlayerData.arenaUnitResourceIds = saveableUnits
                .Select(x=>x.resource.Id)
                .ToList()
                .GetRange(0, 3);
            PlayerData.arenaUnitSkull = GameStorage.GetSkullsUnit(PlayerData.arenaUnitIds);
        }

        return await base.SavePlayerData(PlayerData.ToJson().ToString());
    }

    public async Task<bool> SubmitToLeaderboard()
    {
        return await base.SubmitToLeaderboard(
            PlayerData.winCount + PlayerData.streakCount,
            PlayerData.winCount / Math.Max(PlayerData.lossCount, 1),
            JsonConvert.SerializeObject(PlayerData));
    }
    
    public override async Task CleanUp() {
        try
        {
            await CleanUpAfterChallenge();
            GQLController.Instance.UnsubscribeFromNotificationWatcher(
                NotificationCode.ArenaChallengeRequest, 
                OnChallengeRequestReceived);
        }catch(Exception) {}
        _isWatchingForReq = false;
        PlayerData = null;
        // OpponentPlayerData = null;
    }
    
    public override async Task<bool> SummarizeMatch(bool isVictory, bool isValidMatch = true, bool force = false)
    {
        await base.SummarizeMatch(isVictory, isValidMatch, force);
        // Prevent saving new stat/new leaderboard record for custom matches
        if (IsInCustomMatch) return false;
        
        // if (force)
        // {
        //     Common.gameConfig.Arena.PlayerData.lossCount += 1;
        // }
        // else if (!isValidMatch)
        // {
        //     Common.gameConfig.Arena.PlayerData.winCount += 1;
        // }
        // else 
        if(isVictory)
        {
            Common.gameConfig.Arena.PlayerData.winCount += 1;
            Common.gameConfig.Arena.PlayerData.streakCount++;
        }
        else
        {
            Common.gameConfig.Arena.PlayerData.lossCount += 1;
            Common.gameConfig.Arena.PlayerData.streakCount = 0;
        }

        await Common.gameConfig.Arena.SavePlayerData();
        await Common.gameConfig.Arena.SubmitToLeaderboard();
        return true;
    }
    #endregion

    #region Event Listeners

    private async void OnChallengeRequestAccepted(IMatchPresenceEvent matchEvent)
    {
        Logger.NotificationInfo("@dnntung: Challenge accepted", matchEvent.ToString());
        var joiner = matchEvent.Joins.FirstOrDefault(item => !GameConfig.IsMe(item.UserId));
        if (joiner == null) {
            Logger.InvalidInfo("WaitForChallengeAccepted", "No valid joiner");
            return;
        }
        _invitedPlayers.Add(Common.gameConfig.Arena.CurrentRandomMatch.Opponent);
        var invitedPlayerIndex = _invitedPlayers.FindIndex(item => item.id == joiner.UserId);
        var invitedPlayerData = invitedPlayerIndex > -1 ? _invitedPlayers[invitedPlayerIndex] : null;
        if (invitedPlayerData == null)
        {
            Logger.InvalidInfo("WaitForChallengeAccepted", "No valid invited player");
            return;
        }
        
        var isChallengeAccepted = (IsInCustomMatch && CurrentCustomMatch.Host.id != joiner.UserId) || 
                                  (IsInRandomMatch && CurrentRandomMatch.Me.id != joiner.UserId);
        Logger.ConditionalInfo("WaitForChallengeAccepted/Response (OK)", isTrue: isChallengeAccepted);
        if (!isChallengeAccepted) {
            // Clean up on decline
            CleanUpMatchListenersByType(MatchListenerType.WaitingForResponse);
            if (CurrentCustomMatch != null) CurrentCustomMatch.Joiner = null;
        }
        else
        {
            // Set current Match (for both match types)
            // Only one match type can run
            try {
                Tracker.Instance.TrackActionEvent(EventName.pvpChallengeAccepted.ToString(), new Dictionary<string, object>
                {
                    {"opponentWinCount", invitedPlayerData.winCount},
                    {"opponentLossCount", invitedPlayerData.lossCount},
                    {"opponentStreakCount", invitedPlayerData.streakCount},
                    {"opponentArenaUnitIds", string.Join(",",invitedPlayerData.arenaUnitIds)},
                    {"opponentArenaUnitResourceIds",  string.Join(",",invitedPlayerData.arenaUnitResourceIds)},
                });
                
                // await SetupCustomMatch(joiner.UserId);
                if (IsInRandomMatch) SetupMatchListeners(startImmediate: true);
            }catch(Exception e) {
                Logger.Exception(e);
                await CleanUpAfterChallenge();
            }
            
            HasChallengeAccepted = true;
        }

        HasChallengeResolved = true;
        _invitedPlayers.RemoveAt(invitedPlayerIndex);
    }

    private bool IsWatcher(string userId)
    {
        return userId != CurrentCustomMatch.Host?.id && userId != CurrentCustomMatch.Joiner?.id;
    }
    /// <summary>
    /// Xử lí event khi có người chơi vào/ra khỏi phòng
    /// </summary>
    private async void OnMatchPresenceChange(IMatchPresenceEvent e)
    {
        var joinPlayer = e.Joins?.FirstOrDefault(item => !GameConfig.IsMe(item.UserId));
        var leftPlayer = e.Leaves?.FirstOrDefault(item => !GameConfig.IsMe(item.UserId));
        switch (IsInCustomMatch)
        {
            case false when !PendingFriendlyMatches.Any() && !IsInRandomMatch:
            case true when CurrentCustomMatch.Host.id == joinPlayer?.UserId:

             Debug.LogError("Presence change during custom match ");
             return;
        }
         Logger.NotificationInfo("Present changed", e.ToString());

        // Host left the match while in the game
        // if (
        //     leftPlayer != null && 
        //     Common.gameConfig.IsInBattle && 
        //     leftPlayer.UserId == CurrentCustomMatch?.Host.id
        // ) {
        //     CurrentCustomMatch!.Host = null;
        // }                                   
        //
        if ( (IsInCustomMatch && Common.gameConfig.Arena.CurrentCustomMatch.IsPlaying) || IsInRandomMatch) {
            UnityThread.executeInUpdate(() => IngamePresenceChangeNotifier?.Invoke(e));
            if(IsInCustomMatch){
                if(joinPlayer != null) {
                    return;
                }
                if(leftPlayer != null)
                {
                    if(IsWatcher(leftPlayer.UserId)){
                    CurrentCustomMatch.InvalidatedUserIds.Remove(leftPlayer.UserId);
                    bool IsStrangerWatcherJoinroom = Common.gameConfig.Arena.CurrentCustomMatch.Watchers.Where(e => e.id == leftPlayer.UserId).FirstOrDefault() == null;
                    if(IsStrangerWatcherJoinroom){
                      return;
                   }
                    else{
                    Debug.LogError("not return to hanlde watcher leave room");
                    }
                    }
                }
            }
            else{
             return;
            }
        }
        string id = null;
        if (joinPlayer!=null) {
            await HandleJoinedPlayer(joinPlayer);
            id = joinPlayer.UserId;
            IsHoldingRequest = false;
        }
        else if (leftPlayer!=null) {
            if(Common.gameConfig.IsInBattle){
                if(IsInCustomMatch)
                {
                    if(!IsWatcher(leftPlayer.UserId)){
                     Common.gameConfig.IsInBattle = false;
                    }
                }
                else
                {
                Common.gameConfig.IsInBattle = false;
                }
            }
            await HandleLeftPlayer(leftPlayer);
            id = leftPlayer.UserId;
            Common.gameConfig.PlayingMode = null;
            IsHoldingRequest = false;
        }
        Logger.Info("Room after presence update", JsonConvert.SerializeObject(CurrentCustomMatch));
    }
        
    ///<summary>
    /// Event chờ kết quả ghép trận
    /// Kết quả trả về sẽ được sàng lọc (kiểm duyệt dữ liệu arena) trước khi
    /// thực sự cho phép tạo/vào phòng
    ///</summary>
    private async void OnMatchmakerResultReceived(IMatchmakerMatched matched)
    {
        Logger.Info("WaitForMatchmakerResult", $"Challenger found! {matched}");
        // Get opponent challenger data
        if (!matched.Users.Any()) return;
        var challengerData = await GetPlayerArenaData(matched.Users
            .FirstOrDefault(item => item.Presence.UserId != Common.gameConfig.Owner.id)
            ?.Presence.UserId);
        
        if (challengerData == null)
        {
            await CancelMatchmakingTicket();
            await CreateMatchmakingTicket();
        }

        // Setup room and navigate to pre battle scene
        lastJoinedMatch = await ServerController.Instance.Socket.JoinMatchAsync(matched);
        Logger.Info("WaitForMatchmakerResult", $"Match joined | {lastJoinedMatch}");
        CurrentRandomMatch = new ArenaRandomMatchData {
            MatchId = lastJoinedMatch.Id,
            Me = PlayerData,
            Opponent = challengerData 
        }; 
        // OpponentPlayerData = challengerData;

        var hasPresence = lastJoinedMatch.Presences.Any(item => !GameConfig.IsMe(item.UserId));
        if (hasPresence)
        {
            Logger.Info("WaitForMatchmakerResult", "Presence found!");
            _matchmakerTicket = null;
            SetupMatchListeners();
            UnityThread.executeInUpdate(() => MatchingSuccessNotifier?.Invoke(true));
            return;
        }

        Logger.Info("WaitForMatchmakerResult", "Presence not found!");
        ServerController.Instance.Socket.ReceivedMatchPresence += OnChallengeRequestAccepted;
        UnityThread.executeInUpdate(() => MatchingSuccessNotifier?.Invoke(false));
    } 
    
    /// <summary>
    /// Event handler chính nhận dữ liệu các hành động trong/ngoài trận đấu trong 1 phòng
    /// </summary>
    private void OnBattleActionReceived(IMatchState matchState)
    {
        var stateJsonInString = Encoding.UTF8.GetString(matchState.State);
        // Logger.Info("Match state received", stateJsonInString);
        switch (matchState.OpCode)
        {
            case ArenaOpCodes.PreBattle:
                PerformPreBattleAction(stateJsonInString);
                return;
            case ArenaOpCodes.Battle:
                // Perform battle action
                UnityThread.executeInUpdate(() => IngameActionReceivedNotifier?.Invoke(stateJsonInString));
                return;
            default:
                Logger.InvalidInfo("WaitForBattleAction", $"Unsupported op code {matchState.OpCode} | {stateJsonInString}");
                return;
        }
    }



    /// <summary>
    /// Event handler chính nhận dữ liệu lời mời thách đấu arena từ người chơi khác 
    /// </summary>
    /// <param name="data"></param>
    private async void OnChallengeRequestReceived(string data)
    {
        Logger.NotificationInfo("New challenge request", data);

        // Prevent receiving requests while :
        // -> is in game (DEPRECATED)
        // -> is currently holding a request
         if(!Common.gameConfig.GameStorage.Features.Values.Any(featureResource =>
                    featureResource.ResourceId == "GFTE-02")){
                    Debug.LogError("Not complete tutorial Arena");
                    return;
        }
        
        if(IsHoldingRequest) {

            Debug.LogError("Holding request");
            return;
        }
        if(Common.gameConfig.PlayingMode != null
                && new List<GameMode>() { GameMode.Client, GameMode.Host, GameMode.Watcher }.Contains(Common.gameConfig
                    .PlayingMode.Value) && Common.gameConfig.IsInBattle){
                        Debug.LogError("Can't get invite cause in arena battle");
            return;  
                    }
  

        IsHoldingRequest = true;
        var objectData = JObject.Parse(data);

        objectData.TryGetValue("match_id", out var matchId);
        objectData.TryGetValue("user_id", out var userId);
        objectData.TryGetValue("password", out var password);

        if (matchId == null || userId == null) return;

        IncomingCustomMatch = new ArenaCustomMatchData {
            Host = await GetPlayerArenaData(userId.ToString()), 
            MatchId = matchId.ToString(),
            ExpiredAt = DateTime.Now.AddSeconds(GameConfig.ARENA_CHALLENGE_TIMEOUT_DURATION_IN_SEC),
        };

        if (IncomingCustomMatch.Host == null)
        {
            Logger.InvalidInfo("Invalid challenge, skipping...");
            return;
        }

        var modal = ModalController.Instance.ChallengeInvitationModalTemplate;
        var direction = ModalSlideDirection.FromBottom;
        Action<GameObject> onBeforeModalSpawn = selectedModal =>
        {
            ModalController.Instance.CloseAllAlert();
            var controller = selectedModal.GetComponent<Mobile_ChallengeInvitationModal>();
            if (password != null) controller.matchPassword = password.ToString();
        };
        var withBackdrop = true;
        var customPos = new Vector2(0, 0);
        float? customScale = null;

        if (Common.gameConfig.IsInBattle)
        {
            modal = ModalController.Instance.ChallengeInvitationPopupTemplate;
            direction = ModalSlideDirection.FromRight;
            onBeforeModalSpawn = selectedModal =>
            {
                var controller = selectedModal.GetComponent<ChallengeRequestPopupController>();
                if (password != null) controller.matchPassword = password.ToString();
            };
            withBackdrop = false;
            customPos = new Vector2(-20, -20);
            customScale = 1.5f;
        }

        UnityThread.executeInUpdate(() =>
        {
            ModalController.Instance.OpenModal(
                modal,
                onBeforeModalSpawn,
                direction: direction,
                backdropType: withBackdrop ? ModalBackdropType.Blur : ModalBackdropType.None,
                customX: customPos.x,
                customY: customPos.y,
                scale: customScale
            );
        });
    }

    /// <summary>
    /// Event handler chính xử lí lời từ chối của người chơi được mời
    /// </summary>
    private async void OnChallengeRequestCancelled(string dataInString)
    {
        var data = JsonConvert.DeserializeObject<ArenaChallengeCancellationData>(dataInString);
        var invitedPlayerIndex = _invitedPlayers.FindIndex(item => item.id == data.userId);
        if (invitedPlayerIndex < 0)
        {
            Logger.InvalidInfo("WaitForChallengeCancelled", "No valid invited player");
            return;
        }
        var invitedPlayerData = _invitedPlayers[invitedPlayerIndex];
        _invitedPlayers.RemoveAt(invitedPlayerIndex);
        
        await CleanUpAfterChallenge(false);
        HasChallengeResolved = true;

        Logger.NotificationInfo($"Challenge request to {data.userId} has been cancelled");
        Tracker.Instance.TrackActionEvent(EventName.pvpChallengeRejected.ToString(), new Dictionary<string, object>
        {
            {"opponentWinCount", invitedPlayerData.winCount},
            {"opponentLossCount", invitedPlayerData.lossCount},
            {"opponentStreakCount", invitedPlayerData.streakCount},
            {"opponentArenaUnitIds", string.Join(",",invitedPlayerData.arenaUnitIds)},
            {"opponentArenaUnitResourceIds",  string.Join(",",invitedPlayerData.arenaUnitResourceIds)},
        });

        UnityThread.executeInLateUpdate(() =>
        {
            ModalController.Instance.ShowAlert(
                LanguageKeys.CommonAlert.Text(),
                LanguageKeys.DeclinedRequestArena.Text(),
                okText: LanguageKeys.CommonBackBtn.Text()
            );
        });
    }
    
    #endregion
    
    #region Methods

   
    
    private async Task SetupRandomMatch(string opponentUserId) {
        if (!IsInRandomMatch) return;
        CurrentRandomMatch.Opponent = await GetPlayerArenaData(opponentUserId);
    }

    private void SetupMatchListeners(bool startImmediate = true)
    {
        if (startImmediate) {
            // Update status
            Common.gameConfig.IsInBattle = true;
        }

        // Prevent overlapping
        CleanUpMatchListenersByType();

        Logger.Info("Listening up events");
        // Listen for battle action/battle opponent to join the room
        ServerController.Instance.Socket.ReceivedMatchState += OnBattleActionReceived;
        ServerController.Instance.Socket.ReceivedMatchPresence += OnMatchPresenceChange;
    }

    private void CleanUpMatchListenersByType(MatchListenerType type = MatchListenerType.Exit) {
        Logger.Info("Cleaning up events");
        switch(type) {
            case MatchListenerType.Idle: {
                ServerController.Instance.Socket.ReceivedMatchState -= OnBattleActionReceived;
                ServerController.Instance.Socket.ReceivedMatchPresence -= OnMatchPresenceChange;
                break;
            }
            case MatchListenerType.WaitingForResponse: {
                ServerController.Instance.Socket.ReceivedMatchPresence -= OnChallengeRequestAccepted;
                GQLController.Instance.UnsubscribeFromNotificationWatcher(
                    NotificationCode.ArenaCancelChallengeRequest, OnChallengeRequestCancelled);
                break;
            }
            default: {
                ServerController.Instance.Socket.ReceivedMatchState -= OnBattleActionReceived;
                ServerController.Instance.Socket.ReceivedMatchPresence -= OnChallengeRequestAccepted;
                ServerController.Instance.Socket.ReceivedMatchPresence -= OnMatchPresenceChange;
                break;
            }
        }
    }


    /// <summary>
    ///  Hàm con của OnMatchPresenceChange, xử lí người chơi vừa vào phòng
    /// </summary>
    private async Task HandleJoinedPlayer(IUserPresence joinPlayer)
    {
        var isInFriendlyMatch = false;
        if (PendingFriendlyMatches.ContainsKey(joinPlayer.UserId))
        {
            Logger.Info("Found pending match", joinPlayer.UserId);
            CurrentCustomMatch = PendingFriendlyMatches[joinPlayer.UserId];
            CurrentCustomMatch.Host = PlayerData;
            CurrentCustomMatch.IsValidated = true;
            CurrentCustomMatch.IsLocked = false; //old true
            _role = GameMode.Host;
            isInFriendlyMatch = true;
            PendingFriendlyMatches.ForceRemove(joinPlayer.UserId);
            PendingInviteChat.Instance.ClearPendingSequence(joinPlayer.UserId);
        }
        if (!IsInCustomMatch || !IsHostingCustomMatch) return;    
        CurrentCustomMatch.InvalidatedUserIds.Add(joinPlayer.UserId);
        SetupMatchListeners(false);

        if (isInFriendlyMatch)
        {
            UnityThread.executeInUpdate(() =>
            {
               RoomNavigationNotifier?.Invoke(true, GameScenes.Mobile_ArenaModeScene, null);
               HandleChallengeNavigationBinh(true, GameScenes.Mobile_ArenaModeScene, null);
            });
            
        }
    }

        private void HandleChallengeNavigationBinh(bool success, GameScenes scene, object data)
        {
            switch (scene)
            {
                case GameScenes.Mobile_ArenaModeScene when success:
                    Common.LoadScene(GameScenes.BaseScene, new RSLoadSceneData()
                    {
                        initSceneData = new RSInitSceneData()
                        {
                            action = SceneActions.OpenArenaModal
                        }
                    }, forceRestartScene: false, onComplete: () =>
                    {
                         foreach (var (userId, matchData) in Common.gameConfig.Arena.PendingFriendlyMatches)
            {
               CleanUpAfterChallenge2(true, userId);
            }
                        
                    });
                    break;
            }
        }
    /// <summary>
    /// Hàm con của OnMatchPresenceChange, xử lí người chơi vừa ra khỏi phòng
    /// </summary>
    private async Task HandleLeftPlayer(IUserPresence leftPlayer)
    {
        if (!IsInCustomMatch) {
            return;
        }
        var playerRole = CurrentCustomMatch.GetPlayerRole(leftPlayer.UserId);

        switch (playerRole)
        {
            case GameMode.Host:
            { Logger.NotificationInfo("A host left the match!");
                // Is in room
                if (!Common.gameConfig.IsInBattle)
                {
                    var matchId = CurrentCustomMatch.MatchId;
                    CleanUpAfterChallenge();
                    UnityThread.executeInUpdate(() => {
                        RoomDestroyedByHostNotifier?.Invoke(matchId);
                    });
                    break;
                }
                // Is in battle
                CurrentCustomMatch.Joiner = null;
                CurrentCustomMatch.HasAllPlayersReady = false;
                break;
            }
            case GameMode.Client:
            {
                Logger.NotificationInfo("A joiner left the match!");
                CurrentCustomMatch.Joiner = null;
                CurrentCustomMatch.HasAllPlayersReady = false;
                break;
            }
            case GameMode.Watcher:
            {
                Logger.NotificationInfo("A watcher left the match!");
                var removeableIndex = CurrentCustomMatch.Watchers.FindIndex(p => p.id == leftPlayer.UserId);
                if (removeableIndex > -1) CurrentCustomMatch.Watchers.RemoveAt(removeableIndex);
                break;
            }
        }
        CurrentCustomMatch.InvalidatedUserIds.Remove(leftPlayer.UserId);
        UnityThread.executeInUpdate(() => {
            if (playerRole == null)
            {
                // No valid role -> no valid player in the room
                return;
            }
            CustomMatchPresenseChangeNotifier?.Invoke(new Challenger() {id = leftPlayer.UserId, name = leftPlayer.Username}, playerRole.Value, false);
        });
    }
    
    ///<summary>
    /// Bắt đầu ghép trận. 
    ///</summary>
    public async Task CreateMatchmakingTicket()
    {
        if (_matchmakerTicket != null) return;
        var query = "*";
        const int MAX_MATCHED_PLAYER = 2;
        _matchmakerTicket = await ServerController.Instance.Socket.AddMatchmakerAsync(
            query, MAX_MATCHED_PLAYER, MAX_MATCHED_PLAYER);
        ServerController.Instance.Socket.ReceivedMatchmakerMatched += OnMatchmakerResultReceived;
    }
    ///<summary>
    /// Cancel ghép trận. 
    ///</summary>
    public async Task CancelMatchmakingTicket()
    {
        ServerController.Instance.Socket.ReceivedMatchmakerMatched -= OnMatchmakerResultReceived;
        try
        {
            await ServerController.Instance.Socket.RemoveMatchmakerAsync(_matchmakerTicket);
        }
        catch (Exception)
        {
            // ignored
        }

        _matchmakerTicket = null;
    }

    /// <summary>
    /// Gửi socket các hành động trong phòng (trước khi bắt đầu trận đấu)
    /// </summary>
    public async Task SendPreBattleAction(ArenaPreBattleActionData action)
    {
        if (!IsInAMatch) return;
        // Assign role before sending action
        if (_role != null) {
            action.senderRole = _role.Value;
        }
        action.userId = Common.gameConfig.Owner.id;
        
        var data = JsonConvert.SerializeObject(action);
        Logger.Info("SendPreBattleAction", $"Sending pre-battle action | {data}");
        await ServerController.Instance.Socket.SendMatchStateAsync(CurrentMatchId, ArenaOpCodes.PreBattle, data);
    }
    
    public async Task SendBattleAction(string data)
    {
        Logger.Info($"Sending action (role = {_role.ToString()}, match = {CurrentMatchId})", data);
        await ServerController.Instance.Socket.SendMatchStateAsync(CurrentMatchId, ArenaOpCodes.Battle, data);
    }

    public void ChangeUserCustomMatchRole(string userId, GameMode newRole)
    {
        GameMode? oldRole = null;
        Challenger userChallengerData = null;
        
        //Define old role
        if (CurrentCustomMatch.Joiner?.id == userId)
        {
            oldRole = GameMode.Client;
            userChallengerData = CurrentCustomMatch.Joiner;
        }
        else if (CurrentCustomMatch.Watchers.Any(w => w.id == userId))
        {
            oldRole = GameMode.Watcher;
            userChallengerData = CurrentCustomMatch.Watchers.FirstOrDefault(w => w.id == userId);
        }
        Logger.Info("ChangeUserCustomMatchRole -> oldRole", oldRole.ToString());
        Logger.Info("ChangeUserCustomMatchRole -> newRole", newRole.ToString());

        if (oldRole == null || userChallengerData == null) return;
        if (newRole == oldRole) return;

        //Define new role
        switch (newRole)
        {
            case GameMode.Client:
            {
                if (CurrentCustomMatch.HasEnoughPlayer) return;
                CurrentCustomMatch.Joiner = userChallengerData;
                CurrentCustomMatch.Watchers.Remove(userChallengerData);
                break;
            }
            case GameMode.Watcher:
            {
                if (!CurrentCustomMatch.CanWatch || CurrentCustomMatch.Watchers.Any(w => w.id == userId)) return;
                if(CurrentCustomMatch.IsPlaying) return;
                CurrentCustomMatch.Watchers.Add(userChallengerData);
                CurrentCustomMatch.Joiner = null;
                break;
            }
        }
    }

    /// <summary>
    /// Nhận vừa xử lí các hành động trong phòng (trước khi bắt đầu trận đấu)
    /// </summary>
    private async void PerformPreBattleAction(string actionDataInString) {
        var actionData = JsonConvert.DeserializeObject<ArenaPreBattleActionData>(actionDataInString);

        // Prevent trigger action from firing role
        if (actionData.senderRole == _role && actionData.userId == Common.gameConfig.Owner.id) {
            return;
        }
        Logger.NotificationInfo($"New pre-action from ({actionData.senderRole.ToString()})", $"Performing pre-battle action | {actionDataInString}");
        switch (actionData.type) {
            case ArenaPreActionType.ChangeRole:
            {
                var updatedData = JsonConvert.DeserializeObject<ArenaPreBattleChangeRoleActionData>(actionData.data);
                ChangeUserCustomMatchRole(updatedData.userId, updatedData.newRole);
                break;
            }
            case ArenaPreActionType.UpdateUnits:
            {
                var updatedData = JsonConvert.DeserializeObject<ArenaPreBattleUpdateUnitsActionData>(actionData.data);
                switch (actionData.senderRole)
                {
                    case GameMode.Client:
                    {
                        CurrentCustomMatch.Joiner.arenaUnitIds = updatedData.unitIds;
                        CurrentCustomMatch.Joiner.arenaUnitSkull = updatedData.skulls;
                        break;
                    }
                    case GameMode.Host:
                    {
                        CurrentCustomMatch.Host.arenaUnitIds = updatedData.unitIds;
                        CurrentCustomMatch.Host.arenaUnitSkull = updatedData.skulls;
                        break;
                    }
                }
                break;
            }
            case ArenaPreActionType.Ready:
                Logger.Info("PerformPreBattleAction", "All players have Ready!");
                CurrentCustomMatch.HasAllPlayersReady = true;
                break;
            case ArenaPreActionType.NotReady:
                Logger.Info("PerformPreBattleAction", "A player has un-Ready!");
                CurrentCustomMatch.HasAllPlayersReady = false;
                break;
            case ArenaPreActionType.Lock:
                if (!IsHostingCustomMatch) break;
                
                // All players has locked their action
                // Ready to roll!!!
                await StartCustomMatch();
                break;
            case ArenaPreActionType.Start:
            {
                Common.gameConfig.PlayingMode = _role;
                  var stateJson = JObject.Parse(actionData.data);
                stateJson.TryGetValue("mapIndex", out var mapIndex);

                if (_role is GameMode.Client)
                {
                    Logger.Info($"{_role.ToString()}", "Resending match info to confirm", methodColor: "cyan");
                    await SendPreBattleAction(new ArenaPreBattleActionData {
                        type = ArenaPreActionType.Start,
                        data = new JObject
                        {
                            ["action"] = "start",
                            ["mapIndex"] = mapIndex
                        }.ToString()
                    });
                }

                Logger.Info($"{_role.ToString()}", "Starting game", methodColor: "green");

                // setting up player1, player2 data
                Challenger player1 = null, player2 = null;
                List<UnitConfig> customPlayer1UnitConfigs = null, customPlayer2UnitConfigs = null;
                if (IsInRandomMatch)
                {
                    player1 = CurrentRandomMatch.Me;
                    customPlayer1UnitConfigs = Common.gameConfig.AccountUnits;
                    player2 = CurrentRandomMatch.Opponent;
                }
                else if (IsInCustomMatch)
                {
                    player1 = _role != GameMode.Client ? CurrentCustomMatch.Host : CurrentCustomMatch.Joiner;
                    player2 = _role != GameMode.Client ? CurrentCustomMatch.Joiner : CurrentCustomMatch.Host;
                    
                    if (_role == GameMode.Watcher)
                    {
                        player1 = CurrentCustomMatch.Joiner;
                        player2 = CurrentCustomMatch.Host;
                    }
                }
                
                var player1Units = _role == GameMode.Watcher 
                    ? GetChallengerUnitConfigs(player1, customPlayer1UnitConfigs) 
                    : GetMyUnitConfigs();
                var player2Units = GetChallengerUnitConfigs(player2, customPlayer2UnitConfigs);
               UnityThread.executeInUpdate(() =>
               {
                   RoomNavigationNotifier?.Invoke(true, GameScenes.Game01, new RSLoadSceneData
                   {
                       initGameData = new RSInitGameData
                       {
                           gameMode = _role!.Value,
                           map = (InGameMap) ((int)mapIndex),
                           arenaData = new RSInitArenaData
                           {
                               player1 = player1,
                               player2 = player2,
                               player1Units = player1Units,
                               player2Units = player2Units
                           }
                       }
                   });
               });

                // UnityThread.executeInUpdate(() =>
                // {
                //     Common.LoadScene(GameScenes.Game01, new RSLoadSceneData
                //     {
                //         initGameData = new RSInitGameData
                //         {
                //             gameMode = _role!.Value,
                //             map = (InGameMap) ((int)mapIndex),
                //             arenaData = new RSInitArenaData
                //             {
                //                 player1 = player1,
                //                 player2 = player2,
                //                 player1Units = player1Units,
                //                 player2Units = player2Units
                //             }
                //         }
                //     }, true, forceClearPersistentAddressable: true);
                // });
                
                return;
            }
            case ArenaPreActionType.ConfirmValidation:
            {
                if (_role != null) return;
                var data = JsonConvert.DeserializeObject<ArenaPreBattleValidateData>(actionData.data);

                if (!data.isValidated) break;
                _role = data.assignedRole;
                Logger.NotificationInfo($"Host confirmed you as {_role.ToString()}");
                Logger.Info("Validated room", JsonConvert.SerializeObject(data.roomData));
                CurrentCustomMatch = data.roomData;
                if(_role == GameMode.Client && CurrentCustomMatch.Joiner.arenaUnitSkull.Count == 0)
                {
                    CurrentCustomMatch.Joiner.arenaUnitSkull = GameStorage.GetSkullsUnit(CurrentCustomMatch.Joiner.arenaUnitIds);
                }
                
                break;
            }
            case ArenaPreActionType.RoomUpdate:
            {
                if (IsHostingCustomMatch) return;
                
                var data = JsonConvert.DeserializeObject<ArenaPreBattleRoomUpdateActionData>(actionData.data);
                CurrentCustomMatch = data.updatedRoom;
                break;
            }
            case ArenaPreActionType.RequestValidation:
            {
                if (!IsHostingCustomMatch) return;
                
                // Prevent requested user join if not valid in host room | host is playing | invalid profile
                if (!CurrentCustomMatch.InvalidatedUserIds.Contains(actionData.userId) || CurrentCustomMatch.IsPlaying)
                {
                    Logger.InvalidInfo("RequestValidation", "Invalid user request");
                    SendPreBattleAction(new ArenaPreBattleActionData()
                    {
                        type = ArenaPreActionType.ConfirmValidation,
                        data = JsonConvert.SerializeObject(new ArenaPreBattleValidateData()
                        {
                            isValidated = false
                        })
                    });
                   
                    return;
                }
                var challengerData = await GetPlayerArenaData(actionData.userId, shouldGetDefaultOnNull: true);
                if (challengerData == null)
                {
                    Logger.InvalidInfo("RequestValidation", "Invalid challenger data");
                    SendPreBattleAction(new ArenaPreBattleActionData()
                    {
                        data = JsonConvert.SerializeObject(new ArenaPreBattleValidateData()
                        {
                            isValidated = false
                        })
                    });
                    return;
                }

                GameMode? assignedGameMode;

                // Prioritize Filling playable slot before fill in watching group 
                if (!CurrentCustomMatch.HasEnoughPlayer)
                {
                    CurrentCustomMatch.Joiner = challengerData;
                    assignedGameMode = GameMode.Client;
                }
                else if (CurrentCustomMatch.CanWatch)
                {
                    if(CurrentCustomMatch.IsPlaying) return;
                    CurrentCustomMatch.Watchers.Add(challengerData);
                    assignedGameMode = GameMode.Watcher;
                }
                else
                {
                    // If requested user cannot join (for any other reason)
                    assignedGameMode = null;
                }

                // Assigning as validated user
                if (assignedGameMode != null)
                {
                    Logger.NotificationInfo($"New joiner as {assignedGameMode.ToString()}");
                    CurrentCustomMatch.InvalidatedUserIds.Remove(actionData.userId);
                    
                    // Broadcast to all other players
                    SendPreBattleAction(new ArenaPreBattleActionData()
                    {
                        type = ArenaPreActionType.NewJoiner,
                        data = JsonConvert.SerializeObject(new ArenaPreBattleNewJoinerData()
                        {
                            userId = actionData.userId,
                            role =  assignedGameMode.Value,
                        })
                    });
                    UnityThread.executeInUpdate(() =>
                    {
                        CustomMatchPresenseChangeNotifier?.Invoke(challengerData, assignedGameMode.Value, true);
                    });
                }

                CurrentCustomMatch.IsValidated = true;
                CurrentCustomMatch.IsLocked = !string.IsNullOrEmpty(CurrentCustomMatch.password);
               
                SendPreBattleAction(new ArenaPreBattleActionData()
                {
                    type = ArenaPreActionType.ConfirmValidation,
                    data = JsonConvert.SerializeObject(new ArenaPreBattleValidateData()
                    {
                        isValidated = assignedGameMode != null,
                        assignedRole = assignedGameMode,
                        roomData = assignedGameMode != null ? CurrentCustomMatch : null
                    })
                });
           
                break;
            }
            case ArenaPreActionType.NewJoiner:
            {
                if (IsHostingCustomMatch) return;
                var data = JsonConvert.DeserializeObject<ArenaPreBattleNewJoinerData>(actionData.data);
                if (GameConfig.IsMe(data.userId)) return;
                var challengerData =
                    await Common.gameConfig.Arena.GetPlayerArenaData(data.userId, shouldGetDefaultOnNull: true);


                switch (data.role)
                {
                    case GameMode.Client:
                    {
                        CurrentCustomMatch.Joiner = challengerData;
                        break;
                    }
                    case GameMode.Watcher:
                    {
                        CurrentCustomMatch.Watchers.ForceAdd(challengerData);
                        break;
                    }
                }
                UnityThread.executeInUpdate(() =>
                {
                    CustomMatchPresenseChangeNotifier?.Invoke(challengerData, data.role, true);
                });
                break;
            }
              
        }
        if(PreActionReceivedNotifier != null)
        {
        UnityThread.executeInUpdate(() => PreActionReceivedNotifier.Invoke(actionData));
        } 
        else
        {
            if(CurrentCustomMatch != null && actionData.type == ArenaPreActionType.KickJoiner)
            {
                await Common.gameConfig.Arena.CleanUpAfterChallenge();
            };
        }
    }

    List<UnitConfig> GetMyUnitConfigs()
    {
        var myUnits = new List<UnitConfig>();
        var ids = string.Join(",", Common.gameConfig.Arena.PlayerData.arenaUnitIds);
        var ids2 = string.Join(".", Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds
            .Select(item => Common.gameConfig.AccountUnits
                .First(x => x.resource.Id == item))
            .Select(item2 => item2.unitInfo.id)
            .ToList()
        );
        if (Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds.Count == 0 || ids != ids2)
        {
            foreach (var unitId in Common.gameConfig.Arena.PlayerData.arenaUnitIds)
            {
                myUnits.Add(Common.gameConfig.AccountUnits.First(x=>x.unitInfo.id == unitId));
            }

            Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds =
                myUnits.Select(x => x.resource.Id).ToList();
        }
        if(!myUnits.Any())
        {
            foreach (var userResourceId in Common.gameConfig.Arena.PlayerData.arenaUnitResourceIds)
            {
                myUnits.Add(Common.gameConfig.AccountUnits.First(x => x.resource.Id == userResourceId));
            }
        }

        return myUnits;
    }

    public List<UnitConfig> GetChallengerUnitConfigs(Challenger challenger, List<UnitConfig> customUnitConfigs = null)
    {
        var units = new List<UnitConfig>();
        foreach (var arenaUnitId in challenger.arenaUnitIds)
        {
            var index = challenger.arenaUnitIds.IndexOf(arenaUnitId);
            var userResourceId = challenger.arenaUnitResourceIds[index];
            var config = (customUnitConfigs ?? Common.gameConfig.Units).First(x => x.unitInfo.id == arenaUnitId);
            config.resource ??= new RpcResource
            {
                Id = userResourceId,
                ResourceId = arenaUnitId
            };
            units.Add(config);
        }

        return units;
    }


    public async Task InitCustomBattle(GameMode gameMode) {
        _role = gameMode;
        Common.gameConfig.IsInBattle = true;

        Logger.Info(">>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>");
        Logger.Info("Init custom battle", _role.ToString());
        Logger.Info(">>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>");
        Logger.Info("STARTING...");

        // Verify both players
        CurrentCustomMatch.Host = await GetPlayerArenaData(CurrentCustomMatch.Host.id);
        CurrentCustomMatch.Joiner = await GetPlayerArenaData(CurrentCustomMatch.Joiner.id);
        if(gameMode == GameMode.Host){
            Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady = false;
        }
        if(gameMode != GameMode.Watcher)
        {
            await SendPreBattleAction(new ArenaPreBattleActionData
            {
                type = ArenaPreActionType.Lock,
            });
        }
        
        Logger.Info($"{_role.ToString()}", "LOCKED", methodColor: "orange");
    }
    
    public async Task InitBattle(bool asServer = true, bool forceError = false)
    {
        _role = asServer ? GameMode.Host : GameMode.Client;
        Common.gameConfig.IsInBattle = true;
        
        try
        {

            if (forceError)
            {
                throw new Exception("FORCE ERROR: InitBattle ");
            }
            
            // Verify both players
            CurrentRandomMatch.Opponent = await GetPlayerArenaData(CurrentRandomMatch.Opponent.id);
            CurrentRandomMatch.Me = await GetPlayerArenaData(CurrentRandomMatch.Me.id);
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            CleanUpAfterChallenge();
            UnityThread.executeInUpdate(() =>
            {
                RoomNavigationNotifier?.Invoke(false, GameScenes.BaseScene, null);
            });
            // UnityThread.executeInUpdate(() =>
            // {
            //     ModalController.Instance.ShowAlert(
            //         "Error", "Something not right! Exiting...",
            //         async () =>
            //         {
            //             await CleanUpAfterChallenge();
            //             Common.LoadScene(GameScenes.BaseScene);
            //         });
            // });
        }

    }
    
    public async Task<Challenger> GetPlayerArenaData(string userId, UserInfoData user = null, bool shouldGetDefaultOnNull = false)
    {
        try
        {
            user ??= await GQLController.Instance.GetUser(userId);
            var storageData = await GQLController.Instance.LoadStorage("arena", "data", userId);

            if ( user == null) return null;
            if (storageData == null && !shouldGetDefaultOnNull)
            {
                return null;
            }

            var challengerData = storageData != null 
                ? Challenger.FromJson(storageData.data) 
                : new Challenger();
            var skulls = new List<string>();
            int Level = 0;
            bool IsError = false;
            try
            {
                skulls = storageData.data.GetValue("arenaSkulls").ToString().Split(",").ToList();
                Level = int.Parse(storageData.data.GetValue("level").ToString());

            }catch(Exception){
                if(GameConfig.IsMe(userId)){
                Debug.LogError("First login to new arena");
                IsError = true;
                Level = Common.gameConfig.Owner.wallet.level;
                skulls = GameStorage.GetSkullsUnit(challengerData.arenaUnitIds);
                }
            }
            challengerData.id = user.id;
            challengerData.name = user.name;
            challengerData.avatarGame = user.avatarGame;
            challengerData.avatarFrame = user.avatarFrame; 
            if(challengerData.wallet == null){
            challengerData.wallet = new UserInfoDataWallet()
            {
                level = Level
            };
            } else
            {
                challengerData.wallet.level = Level;
            }
            challengerData.arenaUnitSkull = skulls;
             if(GameConfig.IsMe(userId)){
            if(IsError)
            {
                Debug.LogError("Saving new data arena");
                SavePlayerData(challengerData);
            }
             }
            return challengerData;

        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return null;
        }
    }
    
    public bool WatchIncomingRequest()
    {
        if (_isWatchingForReq) return true;
        _isWatchingForReq = true;
        try
        {
            GQLController.Instance.SubscribeToNotificationWatcher(NotificationCode.ArenaChallengeRequest, OnChallengeRequestReceived);
            Logger.Info("WatchIncomingRequest", "Waiting for request");
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    
    public async Task<List<Challenger>> GetArenaChallengers()
    {
        var list = new List<Challenger>();
        try
        {
            var user = Common.gameConfig.Owner;
            var onlineUsers = await GQLController.Instance.GetOnlineUsers();
            var onlineUserIds = new List<string>(Array.ConvertAll(onlineUsers.ToArray(), item => item.id));

            var challengerDataItems = await GQLController.Instance.LoadConfigs("arena/data", onlineUserIds);
            challengerDataItems.ForEach(item =>
            {
                var challengerData = Challenger.FromJson(item);
                var userData = onlineUsers.Find(x => x.id == challengerData.id);

                if (userData == null) return;

                challengerData.name = userData.name;
                challengerData.avatarGame = userData.avatarGame;
                challengerData.avatarFrame = userData.avatarFrame;

                // Prevent getting the user themselves
                if (challengerData.id == user.id) return;
                list.Add(challengerData);
            });
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        return list;
    }
    
    public async Task<bool> AnswerChallengeRequest(bool isAccepted = false, string password = null)
    {
        var answeredAt = DateTime.Now;
        var hasExpired = IncomingCustomMatch?.ExpiredAt == null || answeredAt > IncomingCustomMatch.ExpiredAt;

        // Prevent callback on expired requests
        if (hasExpired)
        {
            IncomingCustomMatch = null;
            Logger.InvalidInfo("AnswerChallengeRequest", "Request expired! Cannot answer request");
            await CleanUpAfterChallenge(!IsInCustomMatch);
            return false;
        }
        try
        {
            if (isAccepted)
            {
                // Clean up current match if existed
                // Save the current match id before cleaning up
                var prevMatchId = "";
                if (IsInCustomMatch) {
                    prevMatchId = CurrentCustomMatch.MatchId;
                    await CleanUpAfterChallenge();
                }
                CurrentCustomMatch = IncomingCustomMatch;
                IncomingCustomMatch = null;
                IsHoldingRequest = false;
                // OpponentPlayerData = IncomingCustomMatch.Host;
                _role = null;

                //For matches that have password, send it in metadata param
                var metaData = password != null ? new Dictionary<string, string> { { "password", password } } : null;
                lastJoinedMatch = await ServerController.Instance.Socket.JoinMatchAsync(CurrentCustomMatch.MatchId, metaData);
                SetupMatchListeners(false);

                Logger.ValidInfo("AnswerChallengeRequest", "Request accepted! Redirecting");
                RoomChangedNotifier?.Invoke( prevMatchId, CurrentCustomMatch.MatchId);
            }
            else
            {
                Logger.InvalidInfo("AnswerChallengeRequest", $"Request cancelled {IncomingCustomMatch.Host.id}");
                ServerController.Instance.Rpc.CancelChallengeMatch(
                    Common.gameConfig.Session,
                    IncomingCustomMatch.MatchId,
                    IncomingCustomMatch.Host.id
                );
                IncomingCustomMatch = null;
                await CleanUpAfterChallenge(!IsInCustomMatch);
            }
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            await CleanUpAfterChallenge(!IsInCustomMatch);
            return false;
        }

    }
    
    public async Task<bool> CreateChallengeRequest(Challenger playerArenaData, string password = null)
    {
        if (CurrentCustomMatch == null) return false;
        _invitedPlayers.Add(playerArenaData);
        IsHoldingRequest = true;
        HasChallengeAccepted = false;
        HasChallengeResolved = false;

        try
        {
            CleanUpMatchListenersByType(MatchListenerType.WaitingForResponse);
            
            ServerController.Instance.Socket.ReceivedMatchPresence += OnChallengeRequestAccepted;
            GQLController.Instance.SubscribeToNotificationWatcher(
                NotificationCode.ArenaCancelChallengeRequest, OnChallengeRequestCancelled);

            Logger.NotificationInfo("CreateArenaChallengeRequest", $"Sending challenge to {playerArenaData.name} ({playerArenaData.id})");

            await ServerController.Instance.Rpc.ChallengeMatch(Common.gameConfig.Session, CurrentCustomMatch.MatchId, playerArenaData.id, password);
            return true;

        }
        catch (Exception e)
        {
            Logger.Exception(e);
            await CleanUpAfterChallenge();
            return false;
        }
    }

    public void RemoveFriendMatchRequest(string userId)
    {
        PendingFriendlyMatches.ForceRemove(userId);
    }

    public async Task<ArenaCustomMatchData> CreateFriendlyMatch(string userId, ArenaCustomMatchCreateData data)
    {
        if (IsInCustomMatch || IsInRandomMatch) return null;
        if (PendingFriendlyMatches.ContainsKey(userId))
        {
            Debug.LogError("User is invited previously");
            Logger.InvalidInfo("User is invited previously");
            return null;
        }
        Logger.Info("CreateFriendlyMatch", JsonConvert.SerializeObject(data));
        var rs = new ArenaCustomMatchData()
        {
            maxWatcherCount = data.maxGuestCount,
            name = data.name,
            password = data.password
        };
        try
        { 
            var match = await CreateArenaMatch(rs);
            if (match == null) return null;

            rs.MatchId = match.Id;

            var metaData = data.password != null 
                ? new Dictionary<string, string> { { "password", data.password } } 
                : null;
            lastJoinedMatch = await ServerController.Instance.Socket.JoinMatchAsync(rs.MatchId, metaData);
            SetupMatchListeners(false); 

            Logger.Info("CreateFriendlyMatch", $"Match ID | {rs.MatchId}");
            PendingFriendlyMatches.Add(userId, rs);
            return rs;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            await CleanUpAfterChallenge();
            return null;
        }
    }

    public async Task<bool> CreateAndJoinArenaMatch(ArenaCustomMatchCreateData data)
    {
        Logger.Info("CreateAndJoinArenaMatch", JsonConvert.SerializeObject(data));
        CurrentCustomMatch = new ArenaCustomMatchData {
            Host = PlayerData, 
            name = data.name,
            IsValidated = true,
            password = data.password,
            IsLocked = !string.IsNullOrEmpty(data.password),
            maxWatcherCount = data.maxGuestCount
        };
        try
        { 
            var match = await CreateArenaMatch(CurrentCustomMatch);
            if (match == null) return false;

            CurrentCustomMatch.MatchId = match.Id;
            _role = GameMode.Host;

            var metaData = CurrentCustomMatch.password != null 
                ? new Dictionary<string, string> { { "password", CurrentCustomMatch.password } } 
                : null;
            lastJoinedMatch = await ServerController.Instance.Socket.JoinMatchAsync(CurrentCustomMatch.MatchId, metaData);
            SetupMatchListeners(false); 

            Logger.Info("CreatePublicArenaMatch", $"Match ID | {CurrentCustomMatch.MatchId}");
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            await CleanUpAfterChallenge();
            return false;
        }
    }

    public async Task<RpcMatch> CreateArenaMatch(ArenaCustomMatchData matchData)
    {
        try
        {
            // note: matchPlayload is a json contain all key-value pair that can be use to filter match later
            var matchPayload = new Dictionary<string, object>
            {
                {"host", Common.gameConfig.Arena.PlayerData },
                {"match_name", matchData.name},
                {"max_watcher_count", matchData.maxWatcherCount},
            };
            if (!string.IsNullOrEmpty(matchData.password))
            {
                matchPayload.Add("password", matchData.password);
                matchPayload.Add("hasPassword", true);
            }
            if(CurrentCustomMatch != null){
               CurrentCustomMatch.maxWatcherCount = matchData.maxWatcherCount;
            }
            var match = await ServerController.Instance.Rpc.CreateMatch(Common.gameConfig.Session, matchPayload);
            Logger.Info("CreateArenaMatch -> matchData", JsonConvert.SerializeObject(match));
            Logger.NotificationInfo("CreateArenaMatch", $"New match created | {matchData.MatchId}");

            return match;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            await CleanUpAfterChallenge();
            return null;
        }
    }

    public async Task<bool> JoinArenaMatch(
        string matchId, Challenger hostPlayer, string password = null)
    {
           DateTime answeredAt = DateTime.Now;

           if(IncomingCustomMatch != null){
        var hasExpired = IncomingCustomMatch.ExpiredAt == null || answeredAt > IncomingCustomMatch.ExpiredAt;
        // Prevent callback on expired requests
        if (hasExpired)
        { 
            Logger.InvalidInfo("AnswerChallengeRequest", "Request expired! Cannot answer request");
            IncomingCustomMatch = null;
            await CleanUpAfterChallenge(!IsInCustomMatch);
            return false;
        }
           }

        _isJoiningMatch = true;
        
        try
        {
            // update variables
            // OpponentPlayerData = hostPlayer;
            // Update status
            if (IsInCustomMatch) {
                await CleanUpAfterChallenge();
            }

            //NOTE: if match has password, send it in metadata param
            var metaData = password != null 
                ? new Dictionary<string, string> { { "password", password } } 
                : null;
            lastJoinedMatch = await ServerController.Instance.Socket.JoinMatchAsync(matchId, metaData);
            CurrentCustomMatch = new ArenaCustomMatchData(){ MatchId = matchId, Host = await GetPlayerArenaData(lastJoinedMatch.Presences.First().UserId)};
           // CurrentCustomMatch = IncomingCustomMatch;
            _role = null;
            SetupMatchListeners(false); 
            Logger.ValidInfo("JoinArenaMatch", "Joined! Redirecting");
            
            RoomChangedNotifier?.Invoke( null, CurrentCustomMatch.MatchId);

            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            string message = e.GetBaseException().Message;
            switch(message)
            {
                case "Match join rejected":
                {
                    break;
                }
                case "Match not found":
                {
                    ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.ArenaRoomDestroy.Text());
                    break;
                }
                default: 
                {
                    Debug.LogError("Need check!: " + message);
                    break;
                }
            }
            await CleanUpAfterChallenge();
            _isJoiningMatch = false;
            return false;
        }
    }

    private async Task<bool> StartCustomMatch() {
        if (!Common.gameConfig.IsInBattle) return false;
        if (_role is GameMode.Client or GameMode.Watcher) return false;
        // Get random battle maps
        var mapIndex = Common.random.Next(4);
        try
        {
            Logger.Info($"{_role.ToString()}", "Sending match info",  methodColor: "cyan");
            await SendPreBattleAction(new ArenaPreBattleActionData {
                type = ArenaPreActionType.Start,
                data = new JObject
                {
                    ["action"] = "start",
                    ["mapIndex"] = mapIndex
                }.ToString()
            });
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    public async Task<bool> StartArenaChallenge()
    {
        if (!Common.gameConfig.IsInBattle) return false;
        // Server sent pre-action first
        if (_role == GameMode.Client) return false;

        // Get random battle maps
        await Task.Delay(1500);
        var mapIndex = Common.random.Next(4);
        try
        {
            Logger.Info($"{_role.ToString()}", "Sending match info", methodColor: "cyan");
             await SendPreBattleAction(new ArenaPreBattleActionData {
                type = ArenaPreActionType.Start,
                data = new JObject
                {
                    ["action"] = "start",
                    ["mapIndex"] = mapIndex
                }.ToString()
            });

            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }

    public void ResetChallengeData(bool shouldCleanUpMatch = true)
    {
        // OpponentPlayerData = null;
        HasChallengeAccepted = false;
        HasChallengeResolved = false;
        IsHoldingRequest = false;
        Common.gameConfig.PlayingMode = null;
        if (!shouldCleanUpMatch) return;
        
        _role = null;
        CurrentCustomMatch = null;
        CurrentRandomMatch = null;
        _invitedPlayers.Clear();
        PreActionReceivedNotifier = null;
    }

    public void SetupGuestUser()
    {
        _role = GameMode.Watcher;
    }
    public void SetUpClientUser(){
        _role = GameMode.Client;
    }

    public async Task LeaveMatch()
    {
        await ServerController.Instance.Socket.LeaveMatchAsync(CurrentCustomMatch.MatchId);
    }

    public async Task JoinMatch()
    {
        lastJoinedMatch = await ServerController.Instance.Socket.JoinMatchAsync(CurrentCustomMatch.MatchId);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="shouldCleanUpMatch">Clean up everything except the current match (events, variables...)?</param>
    /// <param name="userId">(For friendly matches only) Clean up pending friendly match invitation only</param>
    public async Task CleanUpAfterChallenge(
        bool shouldCleanUpMatch = true,
        string userId = null,
        bool IsLeaveReal = true
    )
    {
        // Clean up matchmaker
      //  await CancelMatchmakingTicket();
       // ServerController.Instance.Socket.ReceivedMatchmakerMatched -= OnMatchmakerResultReceived;

        // Clean up current custom match
        bool IsRandomMatch = false;
        if (shouldCleanUpMatch) {

       Logger.Info("CleanUpAfterChallenge", "Cleaning up current match");
            GQLController.Instance.UnsubscribeFromNotificationWatcher(
            NotificationCode.ArenaCancelChallengeRequest, OnChallengeRequestCancelled);
            if (CurrentCustomMatch != null)
            {
                if(IsLeaveReal){
                await ServerController.Instance.Socket.LeaveMatchAsync(CurrentCustomMatch.MatchId);
                CurrentCustomMatch = null;
                CleanUpMatchListenersByType();
                Debug.LogError("Leave default");
                }
            }
            if (CurrentRandomMatch != null)
            {
                await ServerController.Instance.Socket.LeaveMatchAsync(CurrentRandomMatch.MatchId);
                CurrentRandomMatch = null;
                CleanUpMatchListenersByType();
                IsRandomMatch = true;
            }
            if (!string.IsNullOrEmpty(userId) && PendingFriendlyMatches.TryGetValue(userId, out var match))
            {
                await ServerController.Instance.Socket.LeaveMatchAsync(match.MatchId);
                PendingFriendlyMatches.ForceRemove(userId);
                return;
            }
        }
         if(IsLeaveReal || IsRandomMatch ){
           ResetChallengeData(shouldCleanUpMatch);
         }
    }
    
     public async Task CleanUpAfterChallenge2(
        bool shouldCleanUpMatch = true,
        string userId = null
    )
    {
        // Clean up matchmaker
        await CancelMatchmakingTicket();

        // Clean up current custom match
        if (shouldCleanUpMatch) {
            Logger.Info("CleanUpAfterChallenge", "Cleaning up current match");
            if (!string.IsNullOrEmpty(userId) && PendingFriendlyMatches.TryGetValue(userId, out var match))
            {
                await ServerController.Instance.Socket.LeaveMatchAsync(match.MatchId);
                PendingFriendlyMatches.ForceRemove(userId);
                return;
            }
            //CleanUpMatchListenersByType();
        }
      //  ResetChallengeData(shouldCleanUpMatch);
    }

    #endregion
}