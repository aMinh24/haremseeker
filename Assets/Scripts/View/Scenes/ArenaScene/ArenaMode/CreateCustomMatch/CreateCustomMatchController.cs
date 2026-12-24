using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Threading.Tasks;
using Game;
using GameChat;
using Newtonsoft.Json;
using NaughtyAttributes;
using Unity.VisualScripting;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;

public class CreateCustomMatchController : MonoBehaviour
{
    [Button]
    private void TestAction()
    {
        print("hello1");
        
        startMatchBtn.gameObject.SetActive(false);
        createMatchBtn.gameObject.SetActive(false);
        startMatchBtnDisabled.gameObject.SetActive(false);
        
        // Common.LoadScene(GameScenes.ArenaMode);
        
        // print("hello");

        
        // print(Common.gameConfig.Arena.CurrentCustomMatch.Host.arenaUnitIds); 


        // var enemyUnits = new List<UnitConfig>();
        // foreach (var arenaUnitId in Common.gameConfig.Arena.OpponentPlayerData.arenaUnitIds)
        // {
        //     var index = Common.gameConfig.Arena.OpponentPlayerData.arenaUnitIds.IndexOf(arenaUnitId);
        //     var userResourceId = Common.gameConfig.Arena.OpponentPlayerData.arenaUnitResourceIds[index];
        //     var item = Common.gameConfig.Units.First(x => x.unitInfo.id == arenaUnitId);
        //     item.resource = new RpcResource
        //     {
        //         Id = userResourceId,
        //         ResourceId = arenaUnitId
        //     };
        //     enemyUnits.Add(item);
        // }
    }
    
    private enum ActionButtonType {
        HostWithoutRoom,
        HostWithRoom,
        HostWithRoomWithReadyPlayer,
        JoinerReady,
        JoinerNotReady,
        Watcher
    }

    private enum JoinerCardType
    {
        Empty,
        Filled,
        Invited
    }
    
    [Header("General")]
    public ArenaSceneController arenaSceneController;

    public GameObject InviteOpponentModal;

    public ArenaRoomPlayerInfo card1;
    public ArenaRoomPlayerInfo card2;

    [Header("UI")]
    public TextMeshProUGUI CustomMatchName;
    
    [Header("Guest UI")]
    public TextMeshProUGUI guestTitle;
    public GameObject guestItemContainer;
    public GameObject guestItem;

    [Header("Invite Panel")]
    public GameObject guestCardEmpty;
    [FormerlySerializedAs("guestCardInviteScreen")] public GameObject guestCardInviteBox;
    public GameObject guestCardJoinBox;
    public Button inviteBtn;
    [FormerlySerializedAs("guestCardWaitingScreen")] public GameObject guestCardWaitingBox;
    public TextMeshProUGUI waitingMessage;
    public ChatPopup chatPopup;
    public CountDownTimer timer;

    [Header("Buttons")]
    public Button createMatchBtn;
    public Button startMatchBtn;
    public Button startMatchBtnDisabled;
    public Button leaveMatchBtn;
    public Button joinAsPlayerBtn;
    public ArenaCustomMatchPasswordController passwordController;
    private readonly Throttle _throttle = new Throttle(1);

    private string DefaultCustomMatchName
    {
        get
        {
            if (!ArenaController.IsInCustomMatch) return "";
            return LanguageKeys.ArenaMatchName.Text(new string[]{ Common.gameConfig.Arena.CurrentCustomMatch.Host.name });
        }
    }
    // >>>>>>>

    
    private Coroutine _requestTimerCoroutine;
    private Image _startMatchBtnImage;
    private TextMeshProUGUI _startMatchBtnText;
    private bool _isStarting = false;
    private bool _isLoaded = false;

    private void Awake()
    {
        _startMatchBtnImage = startMatchBtn.GetComponent<Image>();
        _startMatchBtnText = startMatchBtn.GetComponent<ButtonBehavior>().btnText;
    }

    private void InitScene() {
        RefreshMatchUI();
        if (!ArenaController.IsInCustomMatch)
        {
            card1.SetData(Common.gameConfig.Arena.PlayerData, true);
            RenderJoinerCard(JoinerCardType.Empty);
            RenderActionButton(ActionButtonType.HostWithoutRoom);
        }
        else
        {
            Common.gameConfig.Arena.PreActionReceivedNotifier += HandlePreAction;
            passwordController.gameObject.SetActive(Common.gameConfig.Arena.IsHostingCustomMatch);
            Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier += HandleOnJoinerChange;
            if (!Common.gameConfig.Arena.CurrentCustomMatch.IsValidated)
                Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData()
                {
                    type = ArenaPreActionType.RequestValidation
                });
        }
        
        if (!Common.gameConfig.Arena.IsHostingCustomMatch) {
            if (!_isLoaded){
                Common.gameConfig.Arena.RemoveListennerRoomDestroy();
                Common.gameConfig.Arena.RoomDestroyedByHostNotifier += HandleOnRoomDestroyed;
            } 
        }
        arenaSceneController.OnUnitSelectionChange += HandleOnUnitSelectionChange;
    }
    private void OnEnable() {
        InitScene();
        _isLoaded = true;
    }

    private void HandleOnUnitSelectionChange(List<string> unitIds)
    {
        Logger.Info("Custom unit changed!", string.Join(",", unitIds.ToArray()));
        Debug.LogError("Change");



        if (!this.gameObject.activeSelf) return;
        if (!arenaSceneController.HasEnoughUnitSelected) return;


        Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData()
        {
            type = ArenaPreActionType.UpdateUnits,
            data = JsonConvert.SerializeObject(new ArenaPreBattleUpdateUnitsActionData()
            {
                unitIds = unitIds,
                skulls = GameStorage.GetSkullsUnit(unitIds)
            })
        });
        if (ArenaController.IsInCustomMatch)
        {
            if (Common.gameConfig.Arena.IsHostingCustomMatch) card1.RenderUnitSetImages(unitIds);
            else {
                Debug.LogError("client ne");
                card2.RenderUnitSetImages(unitIds);
            }
        }
        else
        {
            // Not create match yet
            card1.RenderUnitSetImages(unitIds);
        }
        
    }

    private async void HandleOnRoomDestroyed(string matchId) {
        arenaSceneController.Loader.SetActive(true);
        await ChatController.LeaveRoom(matchId, true );
        // Do sth after room destroyed
        
        Common.LoadScene(GameScenes.BaseScene, onAfterLoad: () =>
        {
            ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.ArenaRoomDestroy.Text());
        });
     
    }
    private void OnDestroy() {
        Common.gameConfig.Arena.PreActionReceivedNotifier -= HandlePreAction;
        Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier -= HandleOnJoinerChange;

    }
    private void OnDisable() {
        Common.gameConfig.Arena.PreActionReceivedNotifier -= HandlePreAction;
        Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier -= HandleOnJoinerChange;
    }

    private async void HandlePreAction(ArenaPreBattleActionData action)
    {
        Debug.LogError("CAI DITME");
        switch (action.type) {
            case ArenaPreActionType.KickWatcher:
            case ArenaPreActionType.KickJoiner:
            {
                
                var msgData = Common.jsonToObject<ArenaPreBattleKickActionData>(action.data);
                Logger.Info($"{msgData.userId} ->| {Common.gameConfig.Owner.id}");
                if (GameConfig.IsMe(msgData.userId))
                {
                    await Common.gameConfig.Arena.CleanUpAfterChallenge();
                    // Do sth after being kicked
                    Common.LoadScene(
                        GameScenes.BaseScene, 
                        onAfterLoad: () =>
                        {
                            ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), "You have been kicked!",
                                okText: "Return");        
                        });
                }
                break;
            }
            case ArenaPreActionType.ChangeRole:
            {
                // Only trigger on watchers/joiner
                RefreshMatchUI();
                RenderWatchers();
                break;
            }
            case ArenaPreActionType.NotReady: {
                 // Only trigger on hosts
                if (!Common.gameConfig.Arena.IsHostingCustomMatch) return;
                
                RenderActionButton(ActionButtonType.HostWithRoomWithReadyPlayer);
                // Only trigger on init
                if (!_isStarting) return;
                ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.ArenaNotiReady.Text());
                arenaSceneController.Loader.SetActive(false);
                _isStarting = false;
                break;
            }
            case ArenaPreActionType.Lock: {
                
                // Only trigger on joiners/watchers
                if (Common.gameConfig.Arena.IsHostingCustomMatch) return;
                // If the player is not ready yet
                if (!Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady && Common.gameConfig.Arena.IsJoiningCustomMatch) {
                    Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData {
                        type = ArenaPreActionType.NotReady
                    });
                    return;
                }
                arenaSceneController.Loader.SetActive(true);

                await Common.gameConfig.Arena.InitCustomBattle( 
                    Common.gameConfig.Arena.IsJoiningCustomMatch ? GameMode.Client : GameMode.Watcher);
                break;
            }
            case ArenaPreActionType.UpdateUnits:
            {
                card1.RenderUnitSetImages(Common.gameConfig.Arena.CurrentCustomMatch.Host.arenaUnitIds);
                card2.RenderUnitSetImages(Common.gameConfig.Arena.CurrentCustomMatch.Joiner.arenaUnitIds);
                break;
            }
            case ArenaPreActionType.ConfirmValidation:
            {
                var data = JsonConvert.DeserializeObject<ArenaPreBattleValidateData>(action.data);
                if (!data.isValidated)
                {
                    await Common.gameConfig.Arena.CleanUpAfterChallenge();
                    // Do sth after being kicked
                    Common.LoadScene(
                        GameScenes.BaseScene, 
                        onAfterLoad: () =>
                        {
                            ModalController.Instance.ShowAlert("Error", "Cannot join room!",
                                okText: "Return");        
                        });
                    return;
                }

                RefreshMatchUI();
                break;
            }
        }
    }

    private void Update()
    {
        if (!Common.gameConfig.Arena.IsHostingCustomMatch && !Common.gameConfig.Arena.IsJoiningCustomMatch) return;
        RenderStartButton(
            !Common.gameConfig.Arena.IsHostingCustomMatch || 
            (arenaSceneController.HasEnoughUnitSelected && 
            (Common.gameConfig.Arena.CurrentCustomMatch?.CanStart ?? false))
        );
    }

    public async void LeaveMatch()
    {
       /* if (!ArenaController.IsInCustomMatch) return;
        ModalController.Instance.ShowConfirm(LanguageKeys.ArenaDialogExitRoomTitle.Text(), LanguageKeys.ArenaDialogExitRoomMsg.Text(),
            okText: LanguageKeys.CommonYesBtn.Text(),
            cancelText: LanguageKeys.CommonNoBtn.Text(),
            onOk: async () => {
                ModalController.Instance.CloseModal();
                await ChatController.LeaveRoom(Common.gameConfig.Arena.CurrentCustomMatch.MatchId, true );
                await Common.gameConfig.Arena.CleanUpAfterChallenge();
                RenderActionButton(ActionButtonType.HostWithoutRoom);
                InitScene();
                RenderWatchers();
            }
        );
        */
           ModalController.Instance.CloseModal();
                await ChatController.LeaveRoom(Common.gameConfig.Arena.CurrentCustomMatch.MatchId, true );
                await Common.gameConfig.Arena.CleanUpAfterChallenge();
                RenderActionButton(ActionButtonType.HostWithoutRoom);
                InitScene();
                RenderWatchers();
    }

    private async void HandleOnCreateCustomMatch()
    {
        var matchPassword = passwordController.GetPasswordValue();
        var rs = await arenaSceneController.CreateCustomMatch(matchPassword);
        if (!rs) {
            ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.DialogUnknownErrorMsg.Text());
            return;
        }
        
        Common.gameConfig.Arena.PreActionReceivedNotifier += HandlePreAction;
        Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier += HandleOnJoinerChange;
        RefreshMatchUI();
    }

    private void HandleOnJoinerChange(Challenger player, GameMode role, bool joined) {
        if (!ArenaController.IsInCustomMatch) return;
        if (joined)
        {
            if (role != GameMode.Watcher) HandleOnNewJoiner(false);
            Common.gameConfig.Chat.AddUserToRoom(
                Common.gameConfig.Arena.CurrentCustomMatch.MatchId,
                player);
            Logger.NotificationInfo("A new user joined the chat!", JsonConvert.SerializeObject(player.id));
        }
        else
        {
            HandleOnJoinerLeft();
            Common.gameConfig.Chat.RemoveUserFromRoom(Common.gameConfig.Arena.CurrentCustomMatch.MatchId,player.id);
        }
        RenderWatchers();
    }

    private void RenderActionButton(ActionButtonType type)
    {
        Logger.Info(type.ToString());
        createMatchBtn.gameObject.SetActive(false);
        startMatchBtnDisabled.gameObject.SetActive(false);
        startMatchBtn.gameObject.SetActive(false);
        leaveMatchBtn.gameObject.SetActive(true);
        joinAsPlayerBtn.gameObject.SetActive(false);

        switch (type) {
            case ActionButtonType.HostWithoutRoom: {
                leaveMatchBtn.gameObject.SetActive(false);
                createMatchBtn.gameObject.SetActive(true);
                SetActionButtonText(LanguageKeys.ArenaCustomMatchCreateMatchBtn.Text(), createMatchBtn);

                createMatchBtn.onClick.RemoveAllListeners();
                createMatchBtn.onClick.AddListener(HandleOnCreateCustomMatch);

                break;
            }
            case ActionButtonType.HostWithRoom : {
                leaveMatchBtn.gameObject.SetActive(true);
                startMatchBtnDisabled.gameObject.SetActive(true);
                SetActionButtonText( LanguageKeys.ArenaCustomMatchStartBattleBtn.Text(), startMatchBtnDisabled);
                break;
            }
            case ActionButtonType.HostWithRoomWithReadyPlayer: {
                SetActionButtonText(LanguageKeys.ArenaCustomMatchStartBattleBtn.Text(), startMatchBtn);
                startMatchBtn.gameObject.SetActive(true);
                
                startMatchBtn.onClick.RemoveAllListeners();
                startMatchBtn.onClick.AddListener(StartInitBattle);
                break;
            }
            case ActionButtonType.JoinerNotReady: {
                startMatchBtn.gameObject.SetActive(true);
                joinAsPlayerBtn.gameObject.SetActive(true);
                SetActionButtonText( LanguageKeys.ArenaCustomMatchReadyBtn.Text(), startMatchBtn);
                startMatchBtn.onClick.AddListener(Ready);

                break;
            }
            case ActionButtonType.JoinerReady: {
                startMatchBtn.gameObject.SetActive(true);
                SetActionButtonText(LanguageKeys.ArenaCustomMatchReadyBtn.Text(), startMatchBtn);
                startMatchBtn.onClick.AddListener(Ready);

                break;
            }
            case ActionButtonType.Watcher:
            {
                startMatchBtn.gameObject.SetActive(true);
                startMatchBtn.onClick.RemoveAllListeners();
                SetActionButtonText("Waiting for host", startMatchBtn);
                startMatchBtn.interactable = false;
                break;
            }
        }
    }

    private static void SetActionButtonText(string text, Button button) {
        button.GetComponentInChildren<TextMeshProUGUI>().text = text;
    }

    private void RenderJoinerCard(JoinerCardType type)
    {
        
        switch (type)
        {
            case JoinerCardType.Empty:
            {
                guestCardInviteBox.SetActive(!ArenaController.IsInCustomMatch ||  Common.gameConfig.Arena.IsHostingCustomMatch);
                guestCardJoinBox.SetActive(Common.gameConfig.Arena.IsWatchingCustomMatch);
                guestCardWaitingBox.SetActive(false);
                break;
            }
            case JoinerCardType.Filled:
            {
                break;
            }
            case JoinerCardType.Invited:
            {
                guestCardInviteBox.SetActive(false);
                guestCardWaitingBox.SetActive(true);
                break;
            }
        }
        
        if (!Common.gameConfig.Arena.CurrentCustomMatch?.HasEnoughPlayer ?? false) card2.ClearData();
        guestCardEmpty.SetActive(!(Common.gameConfig.Arena.CurrentCustomMatch?.HasEnoughPlayer ?? false));
        card2.gameObject.SetActive(Common.gameConfig.Arena.CurrentCustomMatch?.HasEnoughPlayer ?? false);
    }

    private async void Ready()
    {
        if (!Common.gameConfig.Arena.IsJoiningCustomMatch) return;
        
        var isPreviouslyReady = Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady;
        if (!isPreviouslyReady && !arenaSceneController.HasEnoughUnitSelected) {
            ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.ArenaNotiSelectUnit.Text());
            return;
        }

        arenaSceneController.cardList.IsLocked = !isPreviouslyReady;
        await SetReady(!isPreviouslyReady);
    }

    public async void StartInitBattle() {
        arenaSceneController.Loader.SetActive(true);
        if (!Common.gameConfig.Arena.CurrentCustomMatch.CanStart) {
            ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.ArenaNotiReady.Text());
            return;
        }
        _isStarting = true;
        try {
            await Common.gameConfig.Arena.InitCustomBattle(GameMode.Host);
        }catch(Exception e) {
            Logger.Exception(e);
            _isStarting = false;
            arenaSceneController.Loader.SetActive(false);
            ModalController.Instance.ShowAlert(
                "Error", "Something not right! Try again!"
            );
        }
    }

    private async Task SetReady(bool status) {
        await Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData {
            type =  status ? ArenaPreActionType.Ready : ArenaPreActionType.NotReady
        });
        Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady = status;
        RenderActionButton(status ? ActionButtonType.JoinerReady : ActionButtonType.JoinerNotReady);
    }

    private void RenderWatchers()
    {
        guestTitle.text = $"{LanguageKeys.ArenaCustomMatchGuestList.Text()} ({Common.gameConfig.Arena.CurrentCustomMatch?.Watchers.Count ?? 0}/{GameConfig.MAX_ARENA_WATCHER})";
        foreach (Transform child in guestItemContainer.transform)
        {
            if (!child.gameObject.activeSelf) continue;
            Destroy(child.gameObject);
        }

        var isGuest = false;
        if (Common.gameConfig.Arena.CurrentCustomMatch?.Watchers != null)
            foreach (var watcher in Common.gameConfig.Arena.CurrentCustomMatch?.Watchers)
            {
                if (watcher.id == Common.gameConfig.Session.UserId) isGuest = true;

                var guestNewItem = Common.duplicateObject(guestItem, parent: guestItemContainer.transform);
                guestNewItem.transform.localScale = new Vector3(1, 1, 1);
                guestNewItem.SetActive(true);
                for (var i = 0; i < guestNewItem.transform.childCount; i++)
                {
                    var watcherTile = guestNewItem.transform.GetChild(i).gameObject;
                    if (watcherTile.name == "Button")
                    {
                        var btn = watcherTile.GetComponent<Button>();
                        // Hide btn if not hosting the match
                        if (!Common.gameConfig.Arena.IsHostingCustomMatch) btn.gameObject.SetActive(false);
                        // Add listener to handle on remove event
                        watcherTile.GetComponent<Button>().onClick.AddListener(() => RemoveWatcher(watcher));
                    }
                    else
                    {
                        watcherTile.GetComponent<TextMeshProUGUI>().text = watcher.name;
                    }
                }
            }

        if (!isGuest) return;
        Common.gameConfig.Arena.SetupGuestUser();
    }

    public void OpenInviteOpponentModal()
    {
        ModalController.Instance.OpenModal(
                InviteOpponentModal,
            modal => modal.GetComponent<InviteOpponentModalController>().OnSelect = (challenger) =>
            {
                ModalController.Instance.CloseModal(modal);
                arenaSceneController.OnChallengerSelected(challenger,passwordController.GetPasswordValue());
            }
        );
    }

    public void WaitForGuest(Action onTimeout, Action onCancel, Action onCanceled)
    {
        RenderJoinerCard(JoinerCardType.Invited);
        waitingMessage.text = LanguageKeys.ArenaCustomMatchInviteNotify.Text();
        
        StartCoroutine(WaitForAcceptance(() =>
        {
            if (_requestTimerCoroutine != null)
            {
                StopCoroutine(_requestTimerCoroutine);
            }

            if (Common.gameConfig.Arena.HasChallengeAccepted)
            {
                // PrepareBattle();
                // HandleOnNewJoiner();
            }
            else
            {
                onCanceled?.Invoke();
                HandleOnInvitationDeclined();
            }
        }));

        // Invitation timer
        _requestTimerCoroutine = StartCoroutine(timer.CountDown(10, () =>
        {
            Logger.InvalidInfo("WaitForGuest", "Request timeout");
            if (onTimeout != null)
            {
                onTimeout.Invoke();
                HandleOnInvitationDeclined();
            }
        }));
    }

    private IEnumerator WaitForAcceptance(Action cb)
    {
        yield return new WaitUntil(() => Common.gameConfig.Arena.HasChallengeResolved);
        cb();
    }

    private void HandleOnInvitationDeclined()
    {
        if (_requestTimerCoroutine != null) StopCoroutine(_requestTimerCoroutine);
        RenderJoinerCard(JoinerCardType.Empty);
        waitingMessage.text = "";
    }

    private void HandleOnJoinerLeft()
    {
        if (Common.gameConfig.Arena.CurrentCustomMatch.Joiner is not null) return;
        RenderJoinerCard(JoinerCardType.Empty);
        RenderActionButton(ActionButtonType.HostWithRoom);
    }

    private void HandleOnNewJoiner(bool isWatcher = false)
    {
        // ModalController.Instance.CloseModal(); 
        
        RenderJoinerCard(Common.gameConfig.Arena.CurrentCustomMatch.HasEnoughPlayer
            ? JoinerCardType.Filled
            : JoinerCardType.Empty);
        if (!isWatcher) {
            Debug.LogError("tada client");
            card2.SetData(Common.gameConfig.Arena.CurrentCustomMatch.Joiner, canRemove: true);
        }
    }

    private void RefreshMatchUI()
    {
        var matchExist = ArenaController.IsInCustomMatch ;
        CustomMatchName.text = DefaultCustomMatchName;
        inviteBtn.interactable = matchExist;
        chatPopup.gameObject.SetActive(matchExist);
        passwordController.SetReadOnly(matchExist);

        if (!matchExist)
        {
            return;
        }

        if (!Common.gameConfig.Arena.CurrentCustomMatch.IsValidated)
        {
            arenaSceneController.Loader.SetActive(true);
            return;
        }

        ChatController.JoinRoom(
            Common.gameConfig.Arena.CurrentCustomMatch.MatchId,
            ChannelType.Room,
            false).ContinueWith(task =>
        {
            var rs = task.Result;
            if (!rs) return;

            Common.gameConfig.Chat.AddUsersToRoom(
                Common.gameConfig.Arena.CurrentCustomMatch.MatchId, 
                Common.gameConfig.Arena.CurrentCustomMatch.GetAllPlayers(false).Select(challenger => (UserInfoData) challenger).ToList());
            UnityThread.executeInUpdate(() =>
            {
                chatPopup.StartChat(Common.gameConfig.Arena.CurrentCustomMatch.MatchId, true);
            });
        });
        
        startMatchBtn.onClick.RemoveAllListeners();
        RenderJoinerCard(Common.gameConfig.Arena.CurrentCustomMatch?.Joiner != null
            ? JoinerCardType.Filled
            : JoinerCardType.Empty);
        card1.SetData(Common.gameConfig.Arena.CurrentCustomMatch.Host, true);
        Debug.LogError("2");
        card2.SetData(Common.gameConfig.Arena.CurrentCustomMatch?.Joiner, canRemove: Common.gameConfig.Arena.IsHostingCustomMatch);
        RenderWatchers();
        
        if ( Common.gameConfig.Arena.IsHostingCustomMatch) {
            RenderActionButton(ActionButtonType.HostWithRoom);
        }
        else if (Common.gameConfig.Arena.IsJoiningCustomMatch)
        {
            RenderActionButton(
                Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady 
                    ? ActionButtonType.JoinerReady 
                    : ActionButtonType.JoinerNotReady);
        }
        else if (Common.gameConfig.Arena.IsWatchingCustomMatch)
        {
            RenderActionButton(ActionButtonType.Watcher);
        }
        
        arenaSceneController.Loader.SetActive(false);
    }

    private void RenderStartButton(bool isReady)
    {
        if (startMatchBtn.interactable == isReady) return;
        startMatchBtn.interactable = isReady;
        if (!Common.gameConfig.Arena.IsHostingCustomMatch) {
            return;
        };
        RenderActionButton(isReady 
            ? ActionButtonType.HostWithRoomWithReadyPlayer 
            : ActionButtonType.HostWithRoom);
    }

    /// <summary>
    /// Player change their role (from a player/joiner) to be a watcher
    /// </summary>
    public void MoveToWatchzone()
    {
        if (!Common.gameConfig.Arena.IsJoiningCustomMatch) return;
        if (!Common.gameConfig.Arena.CurrentCustomMatch.CanWatch) return;
        
        _throttle.Run(() =>
        {
            Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData
            {
                type = ArenaPreActionType.ChangeRole,
                data = JsonConvert.SerializeObject(new ArenaPreBattleChangeRoleActionData()
                {
                    userId = Common.gameConfig.Owner.id,
                    newRole = GameMode.Watcher
                })
            });
            Common.gameConfig.Arena.ChangeUserCustomMatchRole(Common.gameConfig.Owner.id, GameMode.Watcher);
            RefreshMatchUI();
            RenderWatchers();
        });
    }

    /// <summary>
    /// Player change their role (from a watcher) to be a player (if available)
    /// </summary>
    public void MoveToPlayzone()
    {
        if (!Common.gameConfig.Arena.IsWatchingCustomMatch) return;
        if (Common.gameConfig.Arena.CurrentCustomMatch.HasEnoughPlayer) return;
         Common.gameConfig.Arena.SetUpClientUser();
        _throttle.Run(() =>
        {
            Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData
            {
                type = ArenaPreActionType.ChangeRole,
                data = JsonConvert.SerializeObject(new ArenaPreBattleChangeRoleActionData()
                {
                    userId = Common.gameConfig.Owner.id,
                    newRole = GameMode.Client
                })
            });
            Common.gameConfig.Arena.ChangeUserCustomMatchRole(Common.gameConfig.Owner.id, GameMode.Client);
            RefreshMatchUI();
            RenderWatchers(); 
        });
    }

    public void RemoveWatcher(Challenger watcher)
    {
        if (!Common.gameConfig.Arena.IsHostingCustomMatch) return;
        _throttle.Run(() =>
        {
            Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData
            {
                type = ArenaPreActionType.KickWatcher,
                data = JsonConvert.SerializeObject(new ArenaPreBattleKickActionData
                {
                    userId = watcher.id
                })
            });    
        });
    }
    
    public void RemoveJoiner()
    {
        if (!Common.gameConfig.Arena.IsHostingCustomMatch) return;
        _throttle.Run(() =>
        {
            Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData
            {
                type = ArenaPreActionType.KickJoiner,
                data = JsonConvert.SerializeObject(new ArenaPreBattleKickActionData
                {
                    userId = Common.gameConfig.Arena.CurrentCustomMatch.Joiner.id
                })
            });
            Common.gameConfig.Arena.CurrentCustomMatch.Joiner = null;
            RenderJoinerCard(JoinerCardType.Empty);    
        });
        
    }
}
