using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Game;
using Mobile.UI.Modals;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HaremSeeker.Contracts;

namespace Mobile.UI
{
    public class Mobile_CreateCustomMatchSection : MonoBehaviour
    {
        private enum ActionButtonType
        {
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

        [SerializeField, ReadOnly] private bool _isStarting = false;
        [SerializeField] public Mobile_ArenaModeScene SceneController;
        [SerializeField] private Mobile_PlayerCard card1;
        [SerializeField] private Mobile_PlayerCard card2;
        [SerializeField] private Button _btnCreate;
        [SerializeField] private Button _btnAction;
        [SerializeField] private Button _btnLeave;
        [SerializeField] private Button _btnJoinAsPlayer;
        [SerializeField] private Button _btnInvite;
        // [SerializeField] private ChatPopup _chatPopup;

        [Header("UI")]
        [SerializeField] private Mobile_CustomMatchCreateForm _createFormPanel;
        [SerializeField] private GameObject _infoPanel;
        [SerializeField] private TextMeshProUGUI _matchName;
        [SerializeField] private ContentFitterRefresh _matchNameSizeRefresher;
        [SerializeField] private GameObject _iconMatchLocker;

        [SerializeField] private Sprite _joinerBackground;
        [SerializeField] private Sprite _emptyBackground;
        [SerializeField] private Image _backgroundPlayer2;

        [Header("Watcher UI")]
        [SerializeField]
        private Mobile_SpectatingMenu _watcherMenu;

        [Header("Invite Panel")]
        [SerializeField] private GameObject card2InviteBox;
        [SerializeField] private GameObject card2WaitingBox;
        [SerializeField] private GameObject card2JoinAsPlayerBox;

        [SerializeField] private TextMeshProUGUI _invitationWaitingMessage;
        [SerializeField] private CountDownTimer _timer;

        [Header("Modals")]
        public GameObject InviteOpponentModal;
        private Coroutine _requestTimerCoroutine;
        private Coroutine _acceptanceCoroutine;
        private Throttle _throttle = new(1);

        private bool _isAddListennerStart;

        private void InitScene()
        {
            if (!ArenaController.IsInCustomMatch)
            {
                Logger.Info("InitScene", "No room found");
                _createFormPanel.Data = new ArenaCustomMatchCreateData()
                {
                    name = SceneController.DefaultCustomMatchName,
                    maxGuestCount = 50
                };
                _createFormPanel.OnSubmit = (data) => HandleOnCreateCustomMatch();

                card1.SetData(Common.gameConfig.Arena.PlayerData, true);
                RenderJoinerCard(JoinerCardType.Empty);
                RenderActionButton(ActionButtonType.HostWithoutRoom);

            }



            else
            {
                Logger.Info("InitScene", "Room found");
    
                // Remove old events and rebind new events
                Common.gameConfig.Arena.PreActionReceivedNotifier -= HandlePreAction;
                Common.gameConfig.Arena.RemoveListennerOfCustomMatchPresenseChangeNotifier(nameof(HandleOnJoinerChange));
                Common.gameConfig.Arena.PreActionReceivedNotifier += HandlePreAction;
                Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier += HandleOnJoinerChange;
                // Wait for host validation before rendering room UI
                if (!Common.gameConfig.Arena.CurrentCustomMatch.IsValidated)
                {
                    Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData()
                    {
                        type = ArenaPreActionType.RequestValidation,
                    });
                }
                if(Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady && Common.gameConfig.Arena.CurrentCustomMatch.Joiner.id == Common.gameConfig.Owner.id){
                    ToggleReadyState();
                } 
                
            }
            RefreshMatchUI();
            if (!Common.gameConfig.Arena.IsHostingCustomMatch)
            {
                    Common.gameConfig.Arena.RemoveListennerRoomDestroy();
                    Common.gameConfig.Arena.RoomDestroyedByHostNotifier += HandleOnRoomDestroyed;
            }

 
        }

        public void LockerIconInteraction(bool IsOpen){
            _iconMatchLocker.SetActive(IsOpen);
        }
  
        private void Awake()
        {
            _iconMatchLocker.SetActive(false);
            card1.OnTrySelectUnit = HandleOnSelectUnit;
            card2.OnTrySelectUnit = HandleOnSelectUnit;
        }

        private void HandleOnSelectUnit(string userId, UnitAvatar unit)
        {
            if (!GameConfig.IsMe(userId)) return;
            SceneController.HandleOnSelectedUnitChanged(unit.unitId);
            unit.Reset();
            SceneController._unitSelector.OpenMenu();
        }

        private void OnEnable()
        {
            Logger.NotificationInfo("Init Mobile_CreateCustomMatchSection");
            InitScene();
        }

        public void RenderPlayerUnits()
        {
            if (!this.gameObject.activeSelf) return;
            if (!SceneController.HasEnoughUnitSelected) return;
            if(SceneController.HasEnoughUnitSelected)
            _btnCreate.interactable = true;
            var unitIds = SceneController.SelectedUnitConfigs.Select(u => u.unitInfo.id).ToList();

            var skull = GameStorage.GetSkullsUnit(unitIds);
            Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData()
            {
                type = ArenaPreActionType.UpdateUnits,
                data = JsonConvert.SerializeObject(new ArenaPreBattleUpdateUnitsActionData()
                {
                    unitIds = unitIds,
                    skulls = skull
                })
            });
            
            switch (ArenaController.Role)
            {
                case GameMode.Host:
                    {
                        Common.gameConfig.Arena.CurrentCustomMatch.Host.arenaUnitIds = unitIds;
                        Common.gameConfig.Arena.CurrentCustomMatch.Host.arenaUnitSkull = skull;
                        break;
                    }
                case GameMode.Client:
                    {
                        Common.gameConfig.Arena.CurrentCustomMatch.Joiner.arenaUnitIds = unitIds;
                        Common.gameConfig.Arena.CurrentCustomMatch.Joiner.arenaUnitSkull = skull;
                        break;
                    }
            }

            if (ArenaController.IsInCustomMatch)
            {
                if (Common.gameConfig.Arena.IsHostingCustomMatch)
                {
                     card1.RenderUnitSetImages(unitIds, skull);
                }
                else {
                    card2.RenderUnitSetImages(unitIds, skull);
                }
            }
            else
            {
                // Not create match yet
                card1.RenderUnitSetImages(unitIds, skull);
            }
        }

        private async Task LeaveMatch(string matchId)
        {
            try{
            SceneController?.Loader?.SetActive(true);
            await ChatController.LeaveRoom(matchId, true);
            SceneController?.Loader?.SetActive(false);
            }catch(MissingReferenceException){
                
            }
        }

        public async void HandleOnRoomChanged(string prevMatchId, string currentMatchId)
        {
            if (!string.IsNullOrEmpty(prevMatchId))
            {
                await LeaveMatch(prevMatchId);
            }
            InitScene();
        }

        private async void HandleOnRoomDestroyed(string matchId)
        {
            await LeaveMatch(matchId);
            // Do sth after room destroyed
            SceneController.TryExit(() =>
            {
                ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.ArenaRoomDestroy.Text());
            });

        }
        private void OnDestroy()
        {
            Common.gameConfig.Arena.PreActionReceivedNotifier -= HandlePreAction;
            Common.gameConfig.Arena.RemoveListennerOfCustomMatchPresenseChangeNotifier(nameof(HandleOnJoinerChange));
        }
        private void OnDisable()
        {
            Common.gameConfig.Arena.PreActionReceivedNotifier -= HandlePreAction;
            Common.gameConfig.Arena.RemoveListennerOfCustomMatchPresenseChangeNotifier(nameof(HandleOnJoinerChange));
        }



        private async void HandlePreAction(ArenaPreBattleActionData action)
        {
            switch (action.type)
            {
                case ArenaPreActionType.KickWatcher:
                case ArenaPreActionType.KickJoiner:
                    {

                        var msgData = Common.jsonToObject<ArenaPreBattleKickActionData>(action.data);
                        Logger.Info($"{msgData.userId} ->| {Common.gameConfig.Owner.id}");
                        if (GameConfig.IsMe(msgData.userId))
                        {
                            await Common.gameConfig.Arena.CleanUpAfterChallenge();
                            // Do sth after being kicked

                            ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.ArenaKickedMsg.Text(),
                                okText: LanguageKeys.CommonOkBtn.Text());
                            SceneController.OpenTab(Mobile_ArenaModeScene.SectionType.JoinCustom);
                            //InitScene();
                        }
                        break;
                    }
                case ArenaPreActionType.ChangeRole:
                    {
                        RefreshMatchUI();
                        _watcherMenu.ShouldReRender = true;
                        break;
                    }
                case ArenaPreActionType.NotReady:
                    {
                        // Only trigger on hosts
                        if (!Common.gameConfig.Arena.IsHostingCustomMatch) return;

                        // Only trigger on init
                        if (!_isStarting) return;
                        ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.ArenaAlertReady.Text());
                        SceneController.Loader.SetActive(false);
                        _isStarting = false;
                        break;
                    }
                case ArenaPreActionType.Lock:
                    {

                        // Only trigger on joiners/watchers
                        if (Common.gameConfig.Arena.IsHostingCustomMatch) return;
                        // If the player is not ready yet
                        if (!Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady && Common.gameConfig.Arena.IsJoiningCustomMatch)
                        {
                            Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData
                            {
                                type = ArenaPreActionType.NotReady
                            });
                            return;
                        }
                        SceneController.Loader.SetActive(true);

                        await Common.gameConfig.Arena.InitCustomBattle(
                            Common.gameConfig.Arena.IsJoiningCustomMatch
                                ? GameMode.Client
                                : GameMode.Watcher);
                        break;
                    }
                case ArenaPreActionType.UpdateUnits:
                    {
                        card1.RenderUnitSetImages(Common.gameConfig.Arena.CurrentCustomMatch.Host.arenaUnitIds,  Common.gameConfig.Arena.CurrentCustomMatch.Host.arenaUnitSkull);
                        card2.RenderUnitSetImages(Common.gameConfig.Arena.CurrentCustomMatch.Joiner.arenaUnitIds, Common.gameConfig.Arena.CurrentCustomMatch.Joiner.arenaUnitSkull);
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
                                    ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.ArenaCanNotJoinRoom.Text(),
                                        okText: LanguageKeys.CommonBackBtn.Text());
                                });
                            return;
                        }

                        RefreshMatchUI();
                        _watcherMenu.ShouldReRender = true;        

                        break;
                    }
            }
        }

        private void Update()
        {
            if (!Common.gameConfig.Arena.IsHostingCustomMatch
                && !Common.gameConfig.Arena.IsJoiningCustomMatch) return;
            RenderStartButton(
                !Common.gameConfig.Arena.IsHostingCustomMatch ||
                (SceneController.HasEnoughUnitSelected &&
                (Common.gameConfig.Arena.CurrentCustomMatch?.CanStart ?? false))
            );
        }

        public async void TryLeaveMatch()
        {
            if (!ArenaController.IsInCustomMatch) return;
              if(_requestTimerCoroutine != null){
                    StopCoroutine(_requestTimerCoroutine);
                    }
                    if(_acceptanceCoroutine != null){
                    StopCoroutine(_acceptanceCoroutine); 
                    }
                    await LeaveMatch(Common.gameConfig.Arena.CurrentCustomMatch.MatchId);
                    await Common.gameConfig.Arena.CleanUpAfterChallenge();
                    InitScene();
                     LockerIconInteraction(false);
        }

        private async void HandleOnCreateCustomMatch()
        {
            var rs = await SceneController.CreateCustomMatch(_createFormPanel.Data);
            if (!rs)
            {
                ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.DialogUnknownErrorMsg.Text());
                return;
            }

            Common.gameConfig.Arena.PreActionReceivedNotifier += HandlePreAction;
            Common.gameConfig.Arena.RemoveListennerOfCustomMatchPresenseChangeNotifier(nameof(HandleOnJoinerChange));
            Common.gameConfig.Arena.CustomMatchPresenseChangeNotifier += HandleOnJoinerChange;
            RefreshMatchUI();
        }

        private void HandleOnJoinerChange(Challenger player, GameMode role, bool joined)
        {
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
                Common.gameConfig.Chat.RemoveUserFromRoom(Common.gameConfig.Arena.CurrentCustomMatch.MatchId, player.id);
            }
            _watcherMenu.ShouldReRender = true;

        }

        private void RenderActionButton(ActionButtonType type)
        {
            _btnCreate.gameObject.SetActive(false);
            _btnAction.gameObject.SetActive(false);
            _btnLeave.gameObject.SetActive(true);
            _btnJoinAsPlayer.gameObject.SetActive(false);

            switch (type)
            {
                case ActionButtonType.HostWithoutRoom:
                    {
                        _btnLeave.gameObject.SetActive(false);
                        _btnCreate.gameObject.SetActive(true);
                        if(!SceneController.HasEnoughUnitSelected){
                            _btnCreate.interactable = false;
                        }
                        SetActionButtonText(LanguageKeys.ArenaCustomMatchCreateMatchBtn.Text(), _btnCreate);
                        break;
                    }
                case ActionButtonType.HostWithRoom:
                    {
                        SetActionButtonText(LanguageKeys.ArenaCustomMatchStartBattleBtn.Text(), _btnAction);
                        _btnAction.gameObject.SetActive(true);
                        _btnLeave.gameObject.SetActive(true);
                        break;
                    }
                case ActionButtonType.HostWithRoomWithReadyPlayer:
                    {
                        SetActionButtonText(LanguageKeys.ArenaCustomMatchStartBattleBtn.Text(), _btnAction);
                        _btnAction.gameObject.SetActive(true);
                        _btnAction.onClick.RemoveAllListeners();
                        _btnAction.onClick.AddListener(StartInitBattle);
                        _isAddListennerStart = true;
                        break;
                    }
                case ActionButtonType.JoinerNotReady:
                    {
                        _btnAction.gameObject.SetActive(true);
                        _btnJoinAsPlayer.gameObject.SetActive(true);
                        _btnAction.onClick.RemoveAllListeners();
                        _btnAction.onClick.AddListener(ToggleReadyState);
                        SetActionButtonText(LanguageKeys.ArenaCustomMatchReadyBtn.Text(), _btnAction);
                        break;
                    }
                case ActionButtonType.JoinerReady:
                    {
                        _btnAction.gameObject.SetActive(true);
                        _btnAction.onClick.RemoveAllListeners();
                        _btnAction.onClick.AddListener(ToggleReadyState);
                        SetActionButtonText(LanguageKeys.CommonCancelBtn.Text(), _btnAction);
                        break;
                    }
                case ActionButtonType.Watcher:
                    {
                        _btnJoinAsPlayer.gameObject.SetActive(true);
                        _btnAction.gameObject.SetActive(true);
                        _btnAction.onClick.RemoveAllListeners();
                        SetActionButtonText(LanguageKeys.ArenaCustomMatchWaitForHostBtn.Text(), _btnAction);
                        _btnAction.interactable = false;
                        break;
                    }
            }
        }

        private static void SetActionButtonText(string text, Button button)
        {
            button.GetComponentInChildren<TextMeshProUGUI>().text = text;
        }

        private void RenderJoinerCard(JoinerCardType type)
        {
            Logger.Info("RenderJoinerCard -> type", type.ToString());
            card2.gameObject.SetActive(false);
            card2InviteBox.SetActive(false);
            card2WaitingBox.SetActive(false);
            card2JoinAsPlayerBox.SetActive(false);
            switch (type)
            {
                case JoinerCardType.Empty:
                    {
                        card2InviteBox.SetActive(!ArenaController.IsInCustomMatch
                                                 || Common.gameConfig.Arena.IsHostingCustomMatch);
                        card2JoinAsPlayerBox.SetActive(Common.gameConfig.Arena.IsWatchingCustomMatch);
                        break;
                    }
                case JoinerCardType.Filled:
                    {
                        card2.gameObject.SetActive(true);
                        break;
                    }
                case JoinerCardType.Invited:
                    {
                        card2WaitingBox.SetActive(true);
                        break;
                    }
            }
            _backgroundPlayer2.sprite = card2.gameObject.activeSelf ? _joinerBackground : _emptyBackground;
            if (!Common.gameConfig.Arena.CurrentCustomMatch?.HasEnoughPlayer ?? false) card2.ClearData();
        }

        private async void ToggleReadyState()
        {
            if (!Common.gameConfig.Arena.IsJoiningCustomMatch) return;

            var isPreviouslyReady = Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady;
            if (!isPreviouslyReady && !SceneController.HasEnoughUnitSelected)
            {
                ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.ArenaNotiSelectUnit.Text());
                return;
            }

            await SetReady(!isPreviouslyReady);
        }

        public async void StartInitBattle()
        {
            SceneController.Loader.SetActive(true);
            if (!Common.gameConfig.Arena.CurrentCustomMatch.CanStart)
            {
                ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.ArenaAlertReady.Text());
                return;
            }
            _isStarting = true;
            try
            {
                await Common.gameConfig.Arena.InitCustomBattle(GameMode.Host);
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                _isStarting = false;
                SceneController.Loader.SetActive(false);
                ModalController.Instance.ShowAlert(
                    LanguageKeys.DialogUnknownErrorTitle.Text(), "Something not right! Try again!"
                );
            }
        }

        private async Task SetReady(bool status)
        {
            await Common.gameConfig.Arena.SendPreBattleAction(new ArenaPreBattleActionData
            {
                type = status ? ArenaPreActionType.Ready : ArenaPreActionType.NotReady
            });
            Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady = status;
            RenderActionButton(status ? ActionButtonType.JoinerReady : ActionButtonType.JoinerNotReady);
        }

        private void RenderWatchers()
        {
            // _watcherBoxTitle.text = $"{LanguageKeys.ArenaCustomMatchGuestList.Text()} ({Common.gameConfig.Arena.CurrentCustomMatch?.Watchers.Count ?? 0}/{GameConfig.MAX_ARENA_WATCHER})";
            // foreach (Transform child in _watcherListRtf.transform)
            // {
            //     if (!child.gameObject.activeSelf) continue;
            //     Destroy(child.gameObject);
            // }
            //
            // var isGuest = false;
            // if (Common.gameConfig.Arena.CurrentCustomMatch?.Watchers != null)
            //     foreach (var watcher in Common.gameConfig.Arena.CurrentCustomMatch?.Watchers)
            //     {
            //         if (watcher.id == Common.gameConfig.Session.UserId) isGuest = true;
            //
            //         var guestNewItem = Common.duplicateObject(_watcherTile, parent: _watcherListRtf.transform);
            //         guestNewItem.transform.localScale = new Vector3(1, 1, 1);
            //         guestNewItem.SetActive(true);
            //         for (var i = 0; i < guestNewItem.transform.childCount; i++)
            //         {
            //             var watcherTile = guestNewItem.transform.GetChild(i).gameObject;
            //             if (watcherTile.name == "Button")
            //             {
            //                 var btn = watcherTile.GetComponent<Button>();
            //                 // Hide btn if not hosting the match
            //                 if (!Common.gameConfig.Arena.IsHostingCustomMatch) btn.gameObject.SetActive(false);
            //                 // Add listener to handle on remove event
            //                 watcherTile.GetComponent<Button>().onClick.AddListener(() => RemoveWatcher(watcher));
            //             }
            //             else
            //             {
            //                 watcherTile.GetComponent<TextMeshProUGUI>().text = watcher.name;
            //             }
            //         }
            //     }
            //
            // if (!isGuest) return;
            // Common.gameConfig.Arena.SetupGuestUser();
        }

        public void OpenInviteOpponentModal()
        {
            ModalController.Instance.OpenModal(
                    InviteOpponentModal,
                modal => modal.GetComponent<Mobile_InvitePlayerModal>().OnSelect = (challenger) =>
                {
                    ModalController.Instance.CloseModal(modal);
                    SceneController.Invite(challenger);
                }
            );
        }

        public void WaitForGuest(Action onTimeout, Action onCancel, Action onCancelled)
        {
            RenderJoinerCard(JoinerCardType.Invited);
            _invitationWaitingMessage.text = LanguageKeys.ArenaCustomMatchInviteNotify.Text();
            _acceptanceCoroutine = StartCoroutine(WaitForAcceptance(() =>
            {
                if (_requestTimerCoroutine != null)
                {
                    StopCoroutine(_requestTimerCoroutine);
                    if (Common.gameConfig.Arena.CurrentCustomMatch.Joiner is null)
                    {
                        RenderJoinerCard(JoinerCardType.Empty);
                    }
                }

                if (Common.gameConfig.Arena.HasChallengeAccepted)
                {
                    // PrepareBattle();
                    // HandleOnNewJoiner();
                }
                else
                {
                    onCancelled?.Invoke();
                    HandleOnOpponentCancellation();
                }
                _acceptanceCoroutine = null;
            }));

            // Invitation timer
            _requestTimerCoroutine = StartCoroutine(_timer.CountDown(10, () =>
            {
                Logger.InvalidInfo("WaitForGuest", "Request timeout");
                if (_acceptanceCoroutine != null)
                {
                    StopCoroutine(_acceptanceCoroutine);
                }

                if (onTimeout != null)
                {
                    onTimeout.Invoke();
                    HandleOnOpponentCancellation();
                }
                _requestTimerCoroutine = null;
            }));
        }

        private IEnumerator WaitForAcceptance(Action cb)
        {
            while (true)
            {
                Logger.ConditionalInfo("@dnntung: HasChallengeResolved", isTrue: Common.gameConfig.Arena.HasChallengeResolved);
                if (Common.gameConfig.Arena.HasChallengeResolved) break;
                yield return new WaitForSecondsRealtime(0.25f);
            }

            Logger.ConditionalInfo("@dnntung: WaitForGuest", "Guess answered", Common.gameConfig.Arena.HasChallengeResolved);
            cb();
        }

        private void HandleOnOpponentCancellation()
        {
            if (_requestTimerCoroutine != null) StopCoroutine(_requestTimerCoroutine);
            RenderJoinerCard(JoinerCardType.Empty);
            _invitationWaitingMessage.text = "";
        }

        private void HandleOnJoinerLeft()
        {
            if (Common.gameConfig.Arena.CurrentCustomMatch.Joiner is not null) return;
            RenderJoinerCard(JoinerCardType.Empty);

            RenderActionButton(
                Common.gameConfig.Arena.IsHostingCustomMatch
                    ? ActionButtonType.HostWithRoom
                    : ActionButtonType.Watcher);
        }

        private void HandleOnNewJoiner(bool isWatcher = false)
        {
            // ModalController.Instance.CloseModal(); 
            if(_requestTimerCoroutine != null){
            StopCoroutine(_requestTimerCoroutine);
            }
            if(_acceptanceCoroutine != null){
                StopCoroutine(_acceptanceCoroutine);
            }
            RenderJoinerCard(Common.gameConfig.Arena.CurrentCustomMatch.HasEnoughPlayer
                ? JoinerCardType.Filled
                : JoinerCardType.Empty);
            if (!isWatcher){
                card2.SetData(Common.gameConfig.Arena.CurrentCustomMatch.Joiner, canRemove: true);
            }
        }

        private void RefreshMatchUI()
        {
            var matchExisted = ArenaController.IsInCustomMatch;
            string matchName = (Common.gameConfig.Arena.CurrentCustomMatch?.name ?? "").Replace("'s match",""); // Remove replace soon!
            if(!string.IsNullOrEmpty(matchName)){
            _matchName.text = LanguageKeys.ArenaMatchName.Text(new string[]{matchName});
            }else{
                _matchName.text = null;
                _iconMatchLocker.SetActive(false);
            }
            _matchNameSizeRefresher.RefreshContentFitters();
            _btnInvite.interactable = matchExisted;

            // _chatPopup.gameObject.SetActive(matchExisted);
            _infoPanel.gameObject.SetActive(ArenaController.IsInCustomMatch);
            _createFormPanel.gameObject.SetActive(!ArenaController.IsInCustomMatch);
            _watcherMenu.gameObject.SetActive(ArenaController.IsInCustomMatch && Common.gameConfig.Arena.CurrentCustomMatch.maxWatcherCount != 0);
            if (!matchExisted) return;
            if (!Common.gameConfig.Arena.CurrentCustomMatch.IsValidated)
            {
                // Wait until Host validate user joining request
                SceneController.Loader.SetActive(true);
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
                    Common.gameConfig.Arena.CurrentCustomMatch.GetAllPlayers(false).Select(challenger => (UserInfoData)challenger).ToList());
                // UnityThread.executeInUpdate(() =>
                // {
                //     _chatPopup.StartChat(Common.gameConfig.Arena.CurrentCustomMatch.MatchId, true);
                // });
            });

            RenderJoinerCard(Common.gameConfig.Arena.CurrentCustomMatch?.Joiner != null
                ? JoinerCardType.Filled
                : JoinerCardType.Empty);
            card1.SetData(Common.gameConfig.Arena.CurrentCustomMatch!.Host, true);
            card2.SetData(Common.gameConfig.Arena.CurrentCustomMatch!.Joiner, canRemove: Common.gameConfig.Arena.IsHostingCustomMatch);

            // Setup UI
            _btnAction.onClick.RemoveAllListeners();
            if (Common.gameConfig.Arena.IsHostingCustomMatch)
            {
                RenderActionButton(ActionButtonType.HostWithRoom);
            }
            else if (Common.gameConfig.Arena.IsJoiningCustomMatch)
            {
                RenderActionButton(
                    Common.gameConfig.Arena.CurrentCustomMatch!.HasAllPlayersReady
                        ? ActionButtonType.JoinerReady
                        : ActionButtonType.JoinerNotReady);
            }
            else if (Common.gameConfig.Arena.IsWatchingCustomMatch)
            {
                RenderActionButton(ActionButtonType.Watcher);
            }
            _iconMatchLocker.SetActive(Common.gameConfig.Arena.CurrentCustomMatch!.IsLocked);
            SceneController.Loader.SetActive(false);
        }

        private void RenderStartButton(bool isReady)
        {
            if (_btnAction.interactable && isReady){
                if(!_isAddListennerStart && Common.gameConfig.Arena.IsHostingCustomMatch){
                     RenderActionButton(ActionButtonType.HostWithRoomWithReadyPlayer);
                }
                else{
                return;
                }
            } 
            _btnAction.interactable = isReady;
            if (!Common.gameConfig.Arena.IsHostingCustomMatch)
            {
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
            if (Common.gameConfig.Arena.IsHostingCustomMatch) return;
            if (!Common.gameConfig.Arena.CurrentCustomMatch.CanWatch) return;
            if(Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady) ToggleReadyState();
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
                _watcherMenu.ShouldReRender = true;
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
                _watcherMenu.ShouldReRender = true;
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
                // Common.gameConfig.Arena.CurrentCustomMatch.Joiner = null;
                // RenderJoinerCard(JoinerCardType.Empty);    
            });

        }

        public void TryOpenUnitSelector()
        {

        }
    }
}