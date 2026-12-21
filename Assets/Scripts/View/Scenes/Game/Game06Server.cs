using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using UnityEngine;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {

        #region VARIABLES

        [HideInInspector] public bool isFullyPresent = true;
        private string _afkingPlayerId = null;

        private List<BattleCard> _usedCards2;
        private List<BattleCard> _unusedCards2;
        public List<BattleCard> _allCards2;
        private List<BattleCard> _showingCards2;

        private List<RSPointString> _battleCellData = null;
        private List<Dictionary<string, string>> _enemyCardData = null;
        private List<BattleUnitData> _enemyUnitData = null;
        private RSGameTransformCell _gameCellData = null;
        private List<RSCardVersusData> _gamePlacedCard = null;
        private PublicStorage _enemyUnitSpecs = null;
        private PublicStorage _allyUnitSpecs = null;
        private bool IsInitUnUsed;

        private bool
            _isReady = false,
            _isReadyActionPhase = false,
            _isEndTurnClicked = false;
        private AlertController _waitDialog;
        private int _leaveWaitCounter = 0, _pingCounter = 0, _messageCounter = 0;
        private Dictionary<string, RSGameSocketMessage> _queueMessages;
        private bool isNetworkDown = false;

        private TimeSpan? timeDiff;
        private bool _isHostReady;
        #endregion

        public Challenger Player1 { private set; get; }
        public Challenger Player2 { private set; get; }

        private IEnumerator InitArenaGame()
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.InitArenaGame", "Online Arena disabled in offline mode");
            _gamePlacedCard = new List<RSCardVersusData>();
            _queueMessages = new Dictionary<string, RSGameSocketMessage>();
            _usedCards2 = new List<BattleCard>();
            _unusedCards2 = new List<BattleCard>();
            _allCards2 = new List<BattleCard>();
            _showingCards2 = new List<BattleCard>();
            _isReady = false;
            _isReadyActionPhase = false;
            _isEndTurnClicked = false;
            IsInitUnUsed = true;
            if (GameHud != null)
            {
                GameHud.OnActionBtnClick = TryEndAction;
                GameHud.OnDebugBtnClick = OnHIDCardClick;
            }
            yield break;
        }

        private IEnumerator InitArenaFirstCommandPhaseForWatcher()
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.InitArenaFirstCommandPhaseForWatcher", "Online Arena watcher disabled in offline mode");
            yield break;
        }

        private IEnumerator InitArenaFirstCommandPhase()
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.InitArenaFirstCommandPhase", "Online Arena disabled in offline mode");
            yield break;
        }

        private IEnumerator StartArenaActionPhase()
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.StartArenaActionPhase", "Online Arena disabled in offline mode");
            yield break;
        }

        private void OnDestroy()
        {
            if (Common.gameConfig != null)
            {
                Common.gameConfig.IsInBattle = false;
                if (Common.gameConfig.Arena != null)
                {
                    Common.gameConfig.Arena.IngameActionReceivedNotifier -= MessageReceived;
                    Common.gameConfig.Arena.IngamePresenceChangeNotifier -= HandlePresenceChange;
                }
            }
            if (GameResources.Instance is not null) GameResources.Instance.Cleanup();
        }

        private bool ShouldGetCardVersusRandomResult => Mode is
            GameMode.Tower or
            GameMode.Campaign or
            GameMode.WaveDefense or
            GameMode.RogueLike or
            GameMode.Simulation;

        private IEnumerator ValidateCardPlaced()
        {
            var result = new Dictionary<RSPoint, RSCardVersusData>();
            foreach (var item in _gamePlacedCard)
            {
                var previousKey = result.Keys.FirstOrDefault(x => x.Equals(item.location));

                if (previousKey is not null)
                {
                    var previousData = result[previousKey];
                    var isLastWin = false; //default base on speed of user, the first one place card is winner

                    if (ShouldGetCardVersusRandomResult)
                    {
                        var randomNumber = Common.random.Next(100) + 1;
                        isLastWin = randomNumber <= 50;
                        if (item.isCardPlacedByAI && !previousData.isCardPlacedByAI) isLastWin = randomNumber <= 40;
                        if (previousData.isCardPlacedByAI && !item.isCardPlacedByAI) isLastWin = randomNumber <= 60;
                    }

                    if (isLastWin)
                    {
                        previousData.loseCardId = previousData.cardId;
                        previousData.loseCreatedTime = previousData.createdTime;
                        previousData.loseDisplayTime = previousData.displayTime;

                        previousData.cardId = item.cardId;
                        previousData.createdTime = item.createdTime;
                        previousData.displayTime = item.displayTime;
                    }
                    else
                    {
                        previousData.loseCardId = item.cardId;
                        previousData.loseCreatedTime = item.createdTime;
                        previousData.loseDisplayTime = item.displayTime;
                    }

                }
                else
                {
                    result.Add(item.location, item);
                }
            }

            yield return UpdateCardPlace(result);
        }


        //call for server only
        private IEnumerator UpdateCardPlace(Dictionary<RSPoint, RSCardVersusData> cardData)
        {
            var cardList = new List<BattleCard>(_allCards);
            if (_allCards2 != null) cardList.AddRange(_allCards2);
            _actionSteps.Clear();


            foreach (var item in cardData)
            {
                if (item.Value == null) continue;
                var cell = battleCells.First(x => x.location.Equals(item.Key));
                if (cell == null) continue;
                var card = cardList.FirstOrDefault(x => x.cardConfig.cardInfo.id == item.Value.cardId);
                if (card == null) continue;

                if (string.IsNullOrEmpty(item.Value.loseCardId))
                {
                    //show client place card
                    if (cell.Rune is null)
                    {
                        _lastClosestCell = cell;
                        OnCardEndDrag(card, Vector3.zero, true);
                    }
                    else //send place card to client
                    {
                        if (Mode == GameMode.Host)
                        {
                            SendSocket(new RSGameSocketActionData()
                            {
                                actionType = RSGameSocketActionType.ActionCardPlace,
                                cardPlace = new RSGameSocketActionCardPlace()
                                {
                                    cardId = card.cardId,
                                    location = cell.location,
                                    isUnitShard = item.Value.isUnitShard,
                                    isEnemyCard = card.isEnemyCard,
                                }
                            }, target: RSGameSocketMessageTarget.Client);
                        }

                        _actionSteps.TryAdd(card, cell);
                    }
                }
                else
                {

                    SendActionLogSocket(new RSGameSocketActionData()
                    {
                        actionType = RSGameSocketActionType.ActionCardVersus,
                        cardVersus = new RSGameSocketActionCardVersus()
                        {
                            location = item.Key,
                            versusData = item.Value,
                            isRandomResult = ShouldGetCardVersusRandomResult

                        }
                    });

                    yield return PlayCardVersus(item.Key, item.Value, ShouldGetCardVersusRandomResult);
                }

                if (item.Value.isEnemyCard) yield return Helper.Delay(0.5f);
            }

            yield break;
        }


        private IEnumerator PlayCardVersus(RSPoint cellLocation, RSCardVersusData cardVersusData, bool isRandomResult, GameMode clientMode = GameMode.None)
        {
            var cardList = new List<BattleCard>(_allCards);
            if (_allCards2 != null) cardList.AddRange(_allCards2);

            var cell = battleCells.FirstOrDefault(x => x.location.Equals(cellLocation));
            var card = cardList.FirstOrDefault(x => x.cardConfig.cardInfo.id == cardVersusData.cardId);
            var loseCard = cardList.FirstOrDefault(x => x.cardConfig.cardInfo.id == cardVersusData.loseCardId);
            if (cell == null || card == null || loseCard == null) yield break;
            _lastClosestCell = cell;
            var isEnemyCard = _allCards2 != null && _allCards2.Contains(card);
            var placeTime = GetShortTime(cardVersusData.createdTime);
            var losePlaceTime = GetShortTime(cardVersusData.loseCreatedTime);
            var isUnitShard = cardVersusData.isUnitShard;
            //use local gameHID time
            placeTime = cardVersusData.displayTime;
            losePlaceTime = cardVersusData.loseDisplayTime;

            var side = "right";
            var offset = new Vector3(-4.35f, -1.42f);

            switch (cell.location.X)
            {
                case <= -3:
                    side = "left";
                    offset = new Vector3(4.5f, -1.32f);
                    break;
                case <= 2 and >= -2 when cell.location.Y >= 0:
                    side = "up";
                    offset = new Vector3(0.0f, -3.5f);
                    break;
                case <= 2 and >= -2:
                    side = "down";
                    offset = new Vector3(0.0f, 0.67f);
                    break;
            }

            var location = cell.transform.localPosition + offset;

            var isWin = !isEnemyCard;
            var sprite1 = isEnemyCard
                ? (isUnitShard ? loseCard.spriteIcon1 : loseCard.spriteIcon2)
                : (isUnitShard ? card.spriteIcon1 : card.spriteIcon2);
            var sprite2 = !isEnemyCard
                ? (isUnitShard ? loseCard.spriteIcon1 : loseCard.spriteIcon2)
                : (isUnitShard ? card.spriteIcon1 : card.spriteIcon2);
            var leftTime = isEnemyCard ? losePlaceTime : placeTime;
            var rightTime = !isEnemyCard ? losePlaceTime : placeTime;
            var cardVersus = Common.duplicateObject(cardVersusPrefab.gameObject).GetComponent<CardVersus>();
            cardVersus.game01 = this;
            cardVersus.container.transform.localPosition = location;
            yield return cardVersus.StartVersus(side, sprite1.sprite, sprite2.sprite, leftTime, rightTime, isWin,
                isRandomResult);
            if (Mode == GameMode.Playback && clientMode == GameMode.Host)
            {
                isWin = isEnemyCard;
            }
            if (isWin)
            {
                _actionSteps.ForceAdd(card, cell, true);

                //clean up client lose card
                _showingCards2.Remove(loseCard);
                loseCard?.gameObject.SetActive(false);
                yield break;
            }
            else
            {
                if (cell.Rune is not null) // tiêu thụ rune thua để ném rune thắng lên, nhưng watcher thì không cần vì đã destroy rồi
                {
                    if (Mode != GameMode.Watcher)
                    {
                        yield return cell.Rune.Process();
                    }
                }
            }

            if (Mode != GameMode.Playback && Mode != GameMode.Watcher)
            {
                card.gameObject.SetActive(true);
            }
            if (Mode != GameMode.Watcher)// ném rune thắng lên, watcher thì không ném vì rune nằm sẵn trên đó rồi
            {
                OnCardEndDrag(card, Vector3.zero, false);
            }
        }


        private IEnumerator ReplaceCellRune(BattleCell cell, BattleCard card, BattleCard loseCard)
        {
            yield return cell.Rune.Process();
            OnCardEndDrag(card, Vector3.zero, false);
        }


        private IEnumerator HandleActionLog(RSGameSocketMessage socketMessage, string createdAt = null, bool IsSaving = true)
        {
            var shouldReverseLocation = !(Mode is GameMode.Watcher
                                          && socketMessage.clientGameMode == GameMode.Client);
            if (Mode != GameMode.Watcher && socketMessage.messageTarget != RSGameSocketMessageTarget.Watchers)
            {
                if (Mode == GameMode.Client)
                {
                    try
                    {
                        if (socketMessage.actionData.actionType == RSGameSocketActionType.ActionCardPlace)
                        {
                            if (!socketMessage.actionData.cardProcess.isEnemyCard)
                            {
                                GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                            }
                        }
                        else
                        {
                            GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                        }
                    }
                    catch (Exception)
                    {
                        GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                    }
                }
                else
                {
                    try
                    {
                        if (socketMessage.actionData.actionType == RSGameSocketActionType.ActionCardPlace)
                        {
                            if (socketMessage.actionData.cardPlace.isEnemyCard)
                            {
                                socketMessage.actionData.cardPlace.location = Helper.ReversePoint(socketMessage.actionData.cardPlace.location);
                                GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                                socketMessage.actionData.cardPlace.location = Helper.ReversePoint(socketMessage.actionData.cardPlace.location);
                            }
                            else
                            {
                                Debug.LogError("Not save");
                            }
                        }
                        else
                        {
                            GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                        }
                    }
                    catch (Exception)
                    {
                        GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                    }
                }
            }
            yield return ProcessGameAction(socketMessage, shouldReverseLocation, createdAt: createdAt);

        }

        private RSGameTransformCell GetGameCellData(List<object> datacell)
        {
            var _cellTransforms = (Dictionary<BattleCell, CellInfo>)datacell[0];
            var _cellTransforms3 = (Dictionary<BattleCell3, CellInfo>)datacell[1];
            var _unusedCells = (List<BattleCell>)datacell[2];



            var cellTransforms = _cellTransforms
                .Select(x => new RSPointString() { location = x.Key.location, content = x.Value.id }).ToList();

            var cellTransforms3 = _cellTransforms3.Select(item =>
                item.Key.Locations.Select(keyLocation => new RSPointString()
                { location = keyLocation, content = item.Value.id }).ToList()).ToList();

            var unusedCells = _unusedCells.Select(item => item.location).ToList();

            return new RSGameTransformCell()
            {
                cellTransforms = cellTransforms,
                cellTransforms3 = cellTransforms3,
                unusedCells = unusedCells
            };
        }

        private List<object> SetGameCellData(RSGameTransformCell transformCell)
        {
            var cellTransformsDic = transformCell.cellTransforms;
            var cellTransforms3List = transformCell.cellTransforms3;
            var unusedCellsList = transformCell.unusedCells;

            var cellTransforms = new Dictionary<BattleCell, CellInfo>();
            var cellTransforms3 = new Dictionary<BattleCell3, CellInfo>();

            foreach (var item in cellTransformsDic)
            {
                var cell = battleCells.First(x => x.location.Equals(Helper.ReversePoint(item.location)));
                var cellInfo = Common.cellInfoData.cells.First(x => x.id == item.content);
                cellTransforms.Add(cell, cellInfo);
            }


            var cachedCell3S = new List<BattleCell3>();
            cachedCell3S.AddRange(battleCell3s);
            battleCell3s.Clear();
            foreach (var item in cellTransforms3List)
            {
                var locations = item.Select(x => Helper.ReversePoint(x.location)).ToList();
                var locationData = Helper.GetCell3LocationData(locations);
                var isCellUp = (bool)locationData["isCellUp"];
                var cellInfo = Common.cellInfoData.cells.First(x => x.id == item.First().content);
                var cell = cachedCell3S.First(x =>
                    x.HasUpperCell == isCellUp && x.cellInfo.element == cellInfo.element);
                cell.Locations = locations;
                cellTransforms3.Add(cell, cellInfo);
                battleCell3s.Add(cell);
                cachedCell3S.Remove(cell);
            }

            foreach (var item in cachedCell3S)
            {
                item.DestroyInGame();
            }


            var unusedCells = unusedCellsList
                .Select(item => battleCells.First(x => x.location.Equals(Helper.ReversePoint(item)))).ToList();

            return new List<object> { cellTransforms, cellTransforms3, unusedCells };
        }


        private void HandlePresenceChange(IMatchPresenceEvent e)
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.HandlePresenceChange", "Online Arena presence disabled in offline mode");
        }
        public IEnumerator ShowDialogOpponentForeit(string nameLose, string nameWin)
        {
            yield return null;
            ModalController.Instance?.ClearLoading();
            if (Mode == GameMode.Watcher)
            {
                OfflineNetworkGuard.Default.RecordBlocked("Game06Server.ArenaCleanup", "Online Arena disabled in offline mode");
            }
            string message = Mode == GameMode.Watcher ? LanguageKeys.Victory.Text(new object[] { nameWin }) : LanguageKeys.Surrendered.Text(new object[] { nameLose });
            ModalController.Instance?.ShowAlert(LanguageKeys.GameMatchEnd.Text(), message, onOk: () =>
            {
                UnityThread.executeInLateUpdate(() =>
                {
                    if (Mode == GameMode.Watcher)
                    {
                        Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, forceClearPersistentAddressable: true);
                        return;
                    }

                    if (battleGuide != null)
                    {
                        Destroy(battleGuide.gameObject);
                        battleGuide = null;
                    }
                    StartCoroutine(ShowEnding(Helper.config.WIN, false));
                    ModalController.Instance?.CloseModal();
                });
            }, LanguageKeys.CommonOkBtn.Text());
        }
        public IEnumerator ShowMatchEndInfo(string message)
        {
            yield return null;
            ModalController.Instance?.ClearLoading();
            if (Mode == GameMode.Watcher)
            {
                OfflineNetworkGuard.Default.RecordBlocked("Game06Server.ArenaCleanup", "Online Arena disabled in offline mode");
            }
            ModalController.Instance?.ShowAlert(LanguageKeys.GameMatchEnd.Text(), message, () =>
            {
                UnityThread.executeInLateUpdate(() =>
                {
                    if (Mode == GameMode.Watcher)
                    {
                        Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, forceClearPersistentAddressable: true);
                        return;
                    }

                    InstantWin();
                    ModalController.Instance?.CloseModal();
                });
            }, LanguageKeys.CommonOkBtn.Text());
        }
        private void ShowWaitDialog(bool isShow, bool shouldCountDown = true, string winUser = null)
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.ShowWaitDialog", "Online Arena wait dialog disabled in offline mode");
            if (!isShow && _waitDialog is not null)
            {
                ModalController.Instance?.CloseModal(_waitDialog.gameObject);
                _waitDialog = null;
            }
        }

        private async void QuitGameAction(bool isWin)
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.QuitGameAction", "Online Arena quit disabled in offline mode");
            if (isWin)
            {
                InstantWin();
                if (_waitDialog != null) ModalController.Instance?.CloseModal(_waitDialog.gameObject);
            }
            else
            {
                Common.LoadPreviousScene();
            }

            MouseMgr.SetVisible(true);
            await Task.CompletedTask;
        }

        private IEnumerator WaitOpponentCounter()
        {
            yield break;
        }

        public Task LeaveBattleProcess()
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.LeaveBattleProcess", "Online Arena leave disabled in offline mode");
            return Task.CompletedTask;
        }


        #region SOCKET FUNCTIONS

        private void SocketStageChanged(bool isSocketConnected)
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.SocketStageChanged", "Online Arena socket disabled in offline mode");
        }
        private IEnumerator WaitForInitMyCard(Action callback) // phòng trường hợp send card cho watcher trước khi init
        {
            yield return new WaitUntil(() => IsInitUnUsed == true);
            callback?.Invoke();
        }

        private void MessageReceived(string msg)
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.MessageReceived", "Online Arena messages disabled in offline mode");
        }

        private void SendActionLogSocket(RSGameSocketMessage socketMessage)
        {
            if (Mode != GameMode.Watcher && socketMessage.messageTarget != RSGameSocketMessageTarget.Watchers)
            {
                if (Mode == GameMode.Client)
                {
                    try
                    {
                        if (socketMessage.actionData.actionType == RSGameSocketActionType.ActionCardPlace)
                        {
                            socketMessage.actionData.cardPlace.location = Helper.ReversePoint(socketMessage.actionData.cardPlace.location);
                            GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                            socketMessage.actionData.cardPlace.location = Helper.ReversePoint(socketMessage.actionData.cardPlace.location);
                        }
                        else
                        {
                            GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                        }
                    }
                    catch (Exception)
                    {
                        GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                    }
                }
                else
                {
                    // if (socketMessage.actionData.cardPlace.isEnemyCard){
                    GameData?.AddAction(GameReplayData.DataType.ActionLog, JsonConvert.SerializeObject(socketMessage));
                    // }
                }
            }
            //if server log place card, log itself but not send to client
            if (Mode is not GameMode.Client
                && Mode is not GameMode.Watcher
                && Mode is not GameMode.Playback)
            {
                if (socketMessage.messageType == RSGameSocketMessageType.ActionData
                    && socketMessage.actionData.actionType == RSGameSocketActionType.ActionCardPlace)
                {
                    _gamePlacedCard ??= new List<RSCardVersusData>();
                    _gamePlacedCard.Add(new RSCardVersusData()
                    {
                        cardId = socketMessage.actionData.cardPlace.cardId,
                        isUnitShard = socketMessage.actionData.cardPlace.isUnitShard,
                        createdTime = GetSyncTime(socketMessage.createdDate),
                        // displayTime = gameHID.textTimer.text,
                        displayTime = GameHud.GetCountdownTime(),
                        location = socketMessage.actionData.cardPlace.location,
                        isEnemyCard = socketMessage.actionData.cardPlace.isEnemyCard,
                    });
                    if (!socketMessage.actionData.cardPlace.isEnemyCard) // send việc host place card qua cho watcher, chỉ send place card của mình, không send card của client vì client tự send 
                    {
                        socketMessage.messageTarget = RSGameSocketMessageTarget.Watchers;
                        SendSocket(socketMessage);
                    }
                    return;
                }
            }
            if (socketMessage.messageType == RSGameSocketMessageType.ActionData
                              && socketMessage.actionData.actionType == RSGameSocketActionType.ActionCardPlace && Mode == GameMode.Client)
            {
                socketMessage.actionData.cardVersus = new RSGameSocketActionCardVersus()
                   {
                        versusData = new RSCardVersusData()
                        {
                            displayTime = GameHud.GetCountdownTime()
                        } 
                   };

            }
            // For arena only
            if (Mode is GameMode.Host
                or GameMode.Client
                or GameMode.Watcher) SendSocket(socketMessage);
        }

        private void SendActionLogSocket(RSGameSocketActionData actionData, bool isAckMessage = false)
        {
            SendActionLogSocket(new RSGameSocketMessage()
            {
                messageType = RSGameSocketMessageType.ActionData,
                actionData = actionData,
                isAckRequired = isAckMessage,
            });
        }

        private async Task SendSocket(RSGameSocketMessageType messageType, bool isAckMessage)
        {
            await SendSocket(new RSGameSocketMessage()
            {
                messageType = messageType,
                isAckRequired = isAckMessage,
            });
        }

        private async Task SendSocket(RSGameSocketMessageType messageType,
            RSGameSocketMessageTarget target = RSGameSocketMessageTarget.Any, bool isAckMessage = false)
        {
            await SendSocket(new RSGameSocketMessage()
            {
                messageType = messageType,
                messageTarget = target,
                isAckRequired = isAckMessage,
            });
        }



        private async Task SendSocket(RSGameSocketActionData actionData, bool isAckMessage = false, RSGameSocketMessageTarget target = RSGameSocketMessageTarget.Any)
        {
            await SendSocket(new RSGameSocketMessage()
            {
                messageType = RSGameSocketMessageType.ActionData,
                actionData = actionData,
                isAckRequired = isAckMessage,
                messageTarget = target
            });
        }

        private Task SendSocket(RSGameSocketMessage socketMessage)
        {
            OfflineNetworkGuard.Default.RecordBlocked(
                $"Game06Server.SendSocket.{socketMessage?.messageType}",
                "Online Arena socket disabled in offline mode");
            return Task.CompletedTask;
        }

        private IEnumerator PingOpponent()
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.PingOpponent", "Online Arena ping disabled in offline mode");
            yield break;
        }

        private IEnumerator SendQueueMessages()
        {
            OfflineNetworkGuard.Default.RecordBlocked("Game06Server.SendQueueMessages", "Online Arena queue disabled in offline mode");
            yield break;
        }

        private void SyncTimeDiff(string dateTime)
        {
            if (string.IsNullOrEmpty(dateTime) ||
                !DateTime.TryParseExact(dateTime, "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out var opDt))
            {
                timeDiff = TimeSpan.Zero;
                return;
            }
            var myDt = DateTime.Now;
            timeDiff = myDt - opDt;
            print("TIME DIFF " + timeDiff);
        }

        private string GetSyncTime(string dateTime)
        {
            if (string.IsNullOrEmpty(dateTime) ||
                !DateTime.TryParseExact(dateTime, "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out var opDt))
            {
                return DateTime.Now.ToString("yyyyMMddHHmmss");
            }
            if (!timeDiff.HasValue) return opDt.ToString("yyyyMMddHHmmss");

            var toMyDt = opDt + timeDiff;
            return toMyDt?.ToString("yyyyMMddHHmmss");
        }

        private string GetShortTime(string dateTime)
        {
            if (string.IsNullOrEmpty(dateTime) ||
                !DateTime.TryParseExact(dateTime, "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out var opDt))
            {
                return "00:00";
            }
            return opDt.ToString("HH:mm");
        }

        #endregion

    }
}
