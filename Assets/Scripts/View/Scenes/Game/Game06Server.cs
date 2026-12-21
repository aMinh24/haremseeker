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
            _gamePlacedCard = new List<RSCardVersusData>();
            _queueMessages = new Dictionary<string, RSGameSocketMessage>();
            _usedCards2 = new List<BattleCard>();
            _unusedCards2 = new List<BattleCard>();
            _allCards2 = new List<BattleCard>();
            _showingCards2 = new List<BattleCard>();

            Common.gameConfig.Arena.IngameActionReceivedNotifier += MessageReceived;
            ServerController.Instance.AddSocketStageChangedEvent(SocketStageChanged);

            // gameHID.isReadyButton = true;
            // gameHID.buttonClick = OnHIDClick;
            // gameHID.cardClick = OnHIDCardClick;

            GameHud.OnActionBtnClick = TryEndAction;
            GameHud.OnDebugBtnClick = OnHIDCardClick;


            // StartCoroutine(PingOpponent());
            StartCoroutine(SendQueueMessages());

            print("InitGamePvp 1");

            if (Mode != GameMode.Watcher)
                SendSocket(RSGameSocketMessageType.CmdReady, RSGameSocketMessageTarget.Players, true);

            while (!_isReady)
            {
                if (!ArenaController.IsInAMatch)
                {
                    IsGamePaused = true;
                    ShowWaitDialog(true);
                    yield return new WaitUntil(() => IsGamePaused = false);
                }

                if (Mode == GameMode.Watcher) break;

                yield return Helper.Delay(0.5f);
            }

            Logger.ValidInfo("Init game DONE");

            //init cell
            if (Mode == GameMode.Host)
            {
                _battleCellData = GetCellInitDatas();
                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.DataInitCellData,
                    cellData = _battleCellData,
                    messageTarget = RSGameSocketMessageTarget.Client,
                    isAckRequired = true
                });
            }
            else
            {
                if (Mode == GameMode.Watcher)
                {
                    SendSocket(new RSGameSocketMessage()
                    {
                        messageType = RSGameSocketMessageType.DataInitCellDataRequest,
                        messageTarget = RSGameSocketMessageTarget.Host,
                        isAckRequired = true
                    });
                }

                while (_battleCellData == null) yield return Helper.Delay(0.25f);
            }

            yield return GameResources.Instance.PreloadCellSkeleton();

            InitCells(_battleCellData);
            Logger.ValidInfo("Init cells DONE");

            if (Mode == GameMode.Watcher)
            {
                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.DataInitUnitSpecRequest,
                    messageTarget = RSGameSocketMessageTarget.Host,
                    isAckRequired = true
                });

                while (_enemyUnitSpecs is null || _allyUnitSpecs is null) yield return Helper.Delay(0.25f);
            }
            else
            {
                //send your unit spec to the opponent
                _allyUnitSpecs = GameStorage.GetPublicStorage2();
                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.DataInitUnitSpec,
                    unitSpecData = _allyUnitSpecs,
                    messageTarget = RSGameSocketMessageTarget.Players,
                    isAckRequired = true
                });

                while (_enemyUnitSpecs == null) yield return Helper.Delay(0.25f);
            }


            var arenaData = Common.LoadSceneData.initGameData.arenaData;
            //generate list of selected units
            var unitIndexers = arenaData.player1Units.Select(item =>
                new InitUnitData()
                {
                    privateId = _allyUnitSpecs.unitLiveStats.FirstOrDefault(u => u.id == item.unitInfo.id).privateId,
                    unitId = item.unitInfo.id,
                    unitConfig = item,
                    initType = UnitInitType.PvpHost,
                    isEnemy = false
                }).ToList();
            unitIndexers.AddRange(arenaData.player2Units.Select(item =>
                new InitUnitData()
                {
                    privateId = _enemyUnitSpecs.unitLiveStats.FirstOrDefault(u => u.id == item.unitInfo.id).privateId,
                    unitId = item.unitInfo.id,
                    unitConfig = item,
                    initType = UnitInitType.PvpGuest,
                    isEnemy = true,
                    customStorage = _enemyUnitSpecs
                }));

            //load resource for unit first
            var initCards = new List<Dictionary<string, string>>();
            yield return LoadGameResources(unitIndexers, initCards);

            InitUnits(unitIndexers);
            Logger.ValidInfo("Init units DONE");


            //init card here
            if (Mode != GameMode.Watcher)
            {
                _unusedCards.AddRange(GenerateCards(true));
                // gameHID.cardCounter = _unusedCards.Count;
                GameHud.SetCardCounter(_unusedCards.Count);
                _allCards.AddRange(_unusedCards);
                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.DataInitCardData,
                    cardData = GetLogCardData(),
                    messageTarget = RSGameSocketMessageTarget.Players,
                    isAckRequired = true
                });
            }
            IsInitUnUsed = true;


            // init enemy card
            if (Mode == GameMode.Watcher)
            {
                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.DataInitCardDataRequest,
                    messageTarget = RSGameSocketMessageTarget.Host,
                    isAckRequired = true
                });
            }

            while (_enemyCardData == null) yield return Helper.Delay(0.25f);

            _unusedCards2.AddRange(GenerateCards(_enemyCardData, true));
            _allCards2.AddRange(_unusedCards2);

            //load resource for unit and card
            var playerCardList = _unusedCards.Select(x => $"{x.cardId}").ToList();
            initCards.AddRange(GenerateCardDict(playerCardList));
            var enemyCardList = _unusedCards2.Select(x => $"{x.cardId}").ToList();
            initCards.AddRange(GenerateCardDict(enemyCardList));
            yield return LoadGameResources(unitIndexers, initCards);


            Logger.ValidInfo("Init cards DONE");

            if (Mode != GameMode.Watcher) yield break;
            StartCoroutine(InitArenaFirstCommandPhaseForWatcher());
            // gameHID.isReadyButton = false;
            // gameHID.SetEndTurnGrayscale(true);
        }

        private IEnumerator InitArenaFirstCommandPhaseForWatcher()
        {
            Logger.ValidInfo("InitArenaFirstCommandPhaseForWatcher");

            LockUnitCircle();

            SendSocket(new RSGameSocketMessage()
            {
                messageType = RSGameSocketMessageType.DataInitUnitDataRequest,
                messageTarget = RSGameSocketMessageTarget.Host,
                isAckRequired = true,
            });

            while (_enemyUnitData == null) //doi xem nao moi co du thong tin cac unit
            {
                yield return Helper.Delay(0.25f);
            }
            Logger.ValidInfo("Load units position DONE");

            foreach (var item in units)
            {
                if (!item.isEnemy) continue;
                var tempUnit = _enemyUnitData.First(x => x.id == item.UnitConfig.unitInfo.id);
                item.ClientId = tempUnit.uniqueId.Split("|")[0];
                item.PrivateId = tempUnit.uniqueId.Split("|")[1];
                var cell = battleCells.First(x => x.location.Equals(Helper.ReversePoint(tempUnit.location)));
                item.CurrentCell = cell;
                cell.Unit = item;
            }


            StartCoroutine(ShowAllies());
            yield return ShowEnemies();

            SendSocket(new RSGameSocketMessage()
            {
                messageType = RSGameSocketMessageType.DataInitTransformCellDataRequest,
                messageTarget = RSGameSocketMessageTarget.Host,
                isAckRequired = true,
            });
            while (_gameCellData == null) yield return Helper.Delay(0.25f);

            Logger.ValidInfo("Load cell transform DONE");

            var randomCell = SetGameCellData(_gameCellData);

            yield return ProcessInitRandomCell(randomCell);
        }

        private IEnumerator InitArenaFirstCommandPhase()
        {
            if (Mode == GameMode.Watcher) yield break;

            PreShowAllies();

            // Wait for other send data
            while (true)
            {

                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.DataInitUnitData,
                    messageTarget = Mode == GameMode.Host ? RSGameSocketMessageTarget.Client : RSGameSocketMessageTarget.Host,
                    unitData = GetInitUnitDatas(),
                });
                yield return Helper.Delay(0.25f);
                if (_enemyUnitData != null) break;
            }

            Logger.ValidInfo("Load units position DONE");

            foreach (var item in units)
            {
                if (!item.isEnemy) continue;
                var tempUnit = _enemyUnitData.First(x => x.uniqueId == item.UniqueId);
                var cell = battleCells.First(x => x.location.Equals(Helper.ReversePoint(tempUnit.location)));
                item.CurrentCell = cell;
                cell.Unit = item;
            }

            CleanUpDraggingUnitCircle();
            LockUnitCircle();
            yield return SetPhase(GamePhases.InitPhase);

            StartCoroutine(ShowAllies());
            yield return ShowEnemies();

            ValidateCellBeforeFirstCommandPhase();

            // yield return Helper.Delay(0.2f);
            List<object> randomCells = null;
            if (Mode == GameMode.Host)
            {
                randomCells = InitRandomCell();
                _gameCellData = GetGameCellData(randomCells);
                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.DataInitTransformCellData,
                    transformCellData = _gameCellData,
                    messageTarget = RSGameSocketMessageTarget.Client,
                    isAckRequired = true,
                });

            }
            else
            {
                while (_gameCellData == null) yield return Helper.Delay(0.25f);
                randomCells = SetGameCellData(_gameCellData);
            }

            yield return ProcessInitRandomCell(randomCells);

            // yield return Helper.Delay(.15f);

            if (Mode == GameMode.Host)
            {
                yield return StartCommandPhase(true);
            }
        }


        private IEnumerator StartArenaActionPhase()
        {
            _isEndTurnClicked = true;
            // gameHID.EndTurn();
            SetGameState(GameState.ActionPhase);
            CleanUpBeforeActionPhase();


            SendSocket(RSGameSocketMessageType.CmdActionPhase, true);
            while (!_isReadyActionPhase) yield return Helper.Delay(0.25f);

            yield return Helper.Delay(0.25f);

            if (Mode == GameMode.Host)
            {
                yield return ValidateCardPlaced();
                StartCoroutine(ProcessActionPhase());
            }

            _isEndTurnClicked = false;
            _isReadyActionPhase = false;
            _gamePlacedCard.Clear();
        }

        private void OnDestroy()
        {
            Common.gameConfig.IsInBattle = false;
            Common.gameConfig.Arena.IngameActionReceivedNotifier -= MessageReceived;
            Common.gameConfig.Arena.IngamePresenceChangeNotifier -= HandlePresenceChange;
            ServerController.Instance?.RemoveSocketStageChangedEvent(SocketStageChanged);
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
            var cardList = _allCards;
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
            var cardList = _allCards;
            if (_allCards2 != null) cardList.AddRange(_allCards2);

            var cell = battleCells.First(x => x.location.Equals(cellLocation));
            var card = cardList.First(x => x.cardConfig.cardInfo.id == cardVersusData.cardId);
            _lastClosestCell = cell;
            var isEnemyCard = _allCards2!.Contains(card);
            var loseCard = cardList.First(x => x.cardConfig.cardInfo.id == cardVersusData.loseCardId);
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
            StartCoroutine(WaitForInit());
            // Đợi init tất cả, phòng trường hợp chưa kịp init đã end match do enemy out sớm
            IEnumerator WaitForInit()
            {
                yield return new WaitUntil(() => IsInitAll == true);
                PresenceChange();
            }
            void PresenceChange()
            {
                // trường hợp loading chưa tắt mà đã hiện win, loading sẽ đè lên win
                print($"HandlePresenceChange {e}");
                
                //check ki cai nay
               

                var leftPlayer = e.Leaves?.FirstOrDefault();
                var joinPlayer = e.Joins?.FirstOrDefault();
                var isPlayerJoined = joinPlayer != null &&
                                     (joinPlayer.UserId == Player1.id || joinPlayer.UserId == Player2.id);
                var isPlayerLeft = leftPlayer != null &&
                                   (leftPlayer.UserId == Player1.id || leftPlayer.UserId == Player2.id);
                bool IsWatcherJoinOrLeft = !isPlayerJoined && !isPlayerLeft;


                 if (isGameOver){
                    if(isPlayerLeft){
                        if(leftPlayer.UserId == Common.gameConfig.Arena.CurrentCustomMatch?.Joiner?.id){
                            Common.gameConfig.Arena.CurrentCustomMatch.Joiner = null;
                        }else if(leftPlayer.UserId == Common.gameConfig.Arena.CurrentCustomMatch?.Host?.id){
                            Common.gameConfig.Arena.CleanUpAfterChallenge();
                        }
                    }
                    return;
                } 

                if (_loading != null && !IsWatcherJoinOrLeft)
                {
                    _loading.BlackScreen.SetActive(true);
                    Destroy(_loading.gameObject);
                }

                if (leftPlayer is null) 
                {
                    return;
                }

                if (Mode == GameMode.Watcher
                    && (leftPlayer.UserId == Common.gameConfig.Arena.CurrentCustomMatch.Joiner.id || leftPlayer.UserId == Common.gameConfig.Arena.CurrentCustomMatch.Host.id))
                {
                    isPlayerLeft = true;
                }

                if (isPlayerLeft)
                {
                    _afkingPlayerId = leftPlayer.UserId;
                    IsGamePaused = true;
                    if (GameState == GameState.CommandPhase)
                    {
                        UnityThread.executeInLateUpdate(CleanUpBeforeActionPhase);
                    }
                    Common.gameConfig.Arena.IngamePresenceChangeNotifier -= HandlePresenceChange;


                    SetGameState(GameState.UnInteractable);
                    ModalController.Instance.ClearLoading();
                    string winPlayerName = leftPlayer.UserId == Player1.id ? Player2.name : Player1.name;
                    string message = Mode == GameMode.Watcher ? (winPlayerName + " " + LanguageKeys.CommonVictory.Text()): LanguageKeys.GameOpponentLeft.Text();
                    ModalController.Instance.CloseAllAlert();
                    StartCoroutine(ShowMatchEndInfo(message));
                }
            }
        }
               public IEnumerator ShowDialogOpponentForeit(string nameLose, string nameWin){
            yield return new WaitForEndOfFrame();
             ModalController.Instance.ClearLoading();
             if (Mode == GameMode.Watcher){
            Common.gameConfig.Arena.CleanUpAfterChallenge();
             }
            string message = Mode == GameMode.Watcher ? LanguageKeys.Victory.Text(new object[]{nameWin}) : LanguageKeys.Surrendered.Text(new object[]{nameLose});
                 ModalController.Instance.ShowAlert(LanguageKeys.GameMatchEnd.Text(), message , onOk: () =>
                    {
                        UnityThread.executeInLateUpdate(async () =>
                        {
                            if (Mode == GameMode.Watcher)
                            {
                                //leave match
                                Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, forceClearPersistentAddressable: true);

                                return;
                            }

                            if (ArenaController.IsInCustomMatch)
                            {
                              if(Mode == GameMode.Host){
                             //   Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady = false;
                              }
                            }
                            // InstantWin();
                             if (battleGuide != null)
                      {
                      Destroy(battleGuide.gameObject);
                       battleGuide = null;
                       }
                         StartCoroutine(ShowEnding(Helper.config.WIN, false));
                            ModalController.Instance.CloseModal();
                        });
                    }, LanguageKeys.CommonOkBtn.Text());
        }
        public IEnumerator ShowMatchEndInfo(string message){
            yield return new WaitForEndOfFrame();
            ModalController.Instance.ClearLoading();
              if (Mode == GameMode.Watcher){
            Common.gameConfig.Arena.CleanUpAfterChallenge();
             }
      ModalController.Instance.ShowAlert(LanguageKeys.GameMatchEnd.Text(), message , () =>
                    {
                        UnityThread.executeInLateUpdate(() =>
                        {
                            if (Mode == GameMode.Watcher)
                            {
                                //leave match
                                Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, forceClearPersistentAddressable: true);
                                return;
                            }

                            if (ArenaController.IsInCustomMatch)
                            {
         
                                if (Common.gameConfig.Arena.IsHostingCustomMatch){
                                    Common.gameConfig.Arena.CurrentCustomMatch.Joiner = null;
                                }
                                else {
                                    Common.gameConfig.Arena.CurrentCustomMatch.Host = null;
                                }
                            }
                                InstantWin();
                            
                            ModalController.Instance.CloseModal();
                        });
                    }, LanguageKeys.CommonOkBtn.Text());
        }
        private void ShowWaitDialog(bool isShow, bool shouldCountDown = true, string winUser = null)
        {
            if (isShow)
            {
                if (IsGamePaused && _waitDialog is not null) return;
                SetGameState(GameState.UnInteractable);
                ModalController.Instance.ClearLoading();

                string message = winUser == null ? LanguageKeys.GameOpponentLeft.Text() : (winUser + " " + LanguageKeys.CommonVictory.Text());
                
                ModalController.Instance.ShowConfirm(LanguageKeys.GameMatchEnd.Text(), message ,
                    () =>
                    {
                        QuitGameAction(true);
                        ModalController.Instance.CloseModal();
                    },
                    () => QuitGameAction(false),
                    null,
                    "Wait",
                    onModalSpawned: modal =>
                    {
                        _waitDialog = modal;
                        if (true) // !shouldCountDown
                        {
                            _waitDialog.cancelBtn.SetActive(false);
                            return;
                        }

                        _waitDialog.okBtn.SetActive(false);
                        _waitDialog.cancelBtn.SetActive(true);
                        StartCoroutine(WaitOpponentCounter());
                    });
            }
            else
            {
                ResetGameState();
                IsGamePaused = false;
                if (_waitDialog is null) return;
                ModalController.Instance.CloseModal(_waitDialog.gameObject);
            }
        }

        private async void QuitGameAction(bool isWin)
        {
            if (ArenaController.IsInCustomMatch)
            {
             //   if (Common.gameConfig.Arena.IsHostingCustomMatch)
              //      Common.gameConfig.Arena.CurrentCustomMatch.Joiner = null;
             //   else Common.gameConfig.Arena.CurrentCustomMatch.Host = null;
             Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady = false;
            }

            if (isWin)
            {
                InstantWin();
                ModalController.Instance.CloseModal(_waitDialog.gameObject);

                Tracker.Instance.TrackActionEvent(EventName.quitBattle.ToString(), new Dictionary<string, object>()
                {
                    { "gameMode", Mode.ToString() },
                    {
                        "quitBattleReason", "opponent disconnect"
                    },
                });
            }
            else
            {
                await Common.gameConfig.Arena.CleanUpAfterChallenge(!ArenaController.IsInCustomMatch);
                Common.LoadPreviousScene();
            }

            MouseMgr.SetVisible(true);
        }

        private IEnumerator WaitOpponentCounter()
        {
            var counter = 9;
            _leaveWaitCounter = 9;
            while (counter > 0)
            {
                if (_leaveWaitCounter != counter) yield break;
                if (!IsGamePaused || _waitDialog is null) yield break;

                _waitDialog.cancelText.text = $"Wait ({counter--})";
                _leaveWaitCounter = counter;
                yield return Helper.Delay(1.0f);
            }

            _waitDialog.okBtn.SetActive(true);
            _waitDialog.cancelBtn.SetActive(false);
        }

        public async Task LeaveBattleProcess()
        {
            // Leaving with confirm (confirming)
            await SendSocket(new RSGameSocketMessage() { messageType = RSGameSocketMessageType.CmdOpponentQuit });
            // Leaving with confirm (confirmed)
        }


        #region SOCKET FUNCTIONS

        private void SocketStageChanged(bool isSocketConnected)
        {
            if (isSocketConnected) Common.gameConfig.Arena.JoinMatch();
        }
        private IEnumerator WaitForInitMyCard(Action callback) // phòng trường hợp send card cho watcher trước khi init
        {
            yield return new WaitUntil(() => IsInitUnUsed == true);
            callback.Invoke();
        }

        private void MessageReceived(string msg)
        {

            if (Application.isEditor && isNetworkDown) return;

            var socketData = Common.jsonToObject<RSGameSocketMessage>(msg);

            if (socketData.clientId == Common.gameConfig.clientId) return;
            switch (socketData.messageTarget)
            {
                case RSGameSocketMessageTarget.Host:
                    if (Mode is not GameMode.Host) return;
                    break;
                case RSGameSocketMessageTarget.Client:
                    if (Mode is not GameMode.Client) return;
                    break;
                case RSGameSocketMessageTarget.Players:
                    if (Mode is GameMode.Watcher) return;
                    break;
                case RSGameSocketMessageTarget.Watchers:
                    if (Mode is not GameMode.Watcher) return;
                    break;
                case RSGameSocketMessageTarget.Any:
                default:
                    //if (Mode == socketData.clientGameMode) return;
                    break;
            }
            print("<<<MessageReceived: " + msg);
            if (Mode == GameMode.Host && !string.IsNullOrEmpty(socketData.createdDate))
            {
                if (timeDiff is null) SyncTimeDiff(socketData.createdDate);
                socketData.createdDate = GetSyncTime(socketData.createdDate);
            }
            switch (socketData.messageType)
            {
                case RSGameSocketMessageType.CmdReady:
                    if (Mode == GameMode.Watcher) return;
                    _isReady = true;
                    break;

                //DataInitUnitSpec
                case RSGameSocketMessageType.DataInitUnitSpec:
                    if (Mode == GameMode.Watcher) return;
                    _enemyUnitSpecs = socketData.unitSpecData;
                    break;
                case RSGameSocketMessageType.DataInitUnitSpecServer:
                    if (Mode != GameMode.Watcher) return;
                    _enemyUnitSpecs = socketData.unitSpecData;
                    break;
                case RSGameSocketMessageType.DataInitUnitSpecClient:
                    if (Mode != GameMode.Watcher) return;
                    _allyUnitSpecs = socketData.unitSpecData;
                    break;
                case RSGameSocketMessageType.DataInitUnitSpecRequest:
                    if (Mode != GameMode.Host) return;
                    if (_enemyUnitSpecs is null) return;
                    SendSocket(new RSGameSocketMessage()
                    {
                        messageType = RSGameSocketMessageType.DataInitUnitSpecServer,
                        unitSpecData = GameStorage.GetPublicStorage2(),
                        messageTarget = RSGameSocketMessageTarget.Watchers
                    });

                    SendSocket(new RSGameSocketMessage()
                    {
                        messageType = RSGameSocketMessageType.DataInitUnitSpecClient,
                        unitSpecData = _enemyUnitSpecs,
                        messageTarget = RSGameSocketMessageTarget.Watchers
                    });
                    break;

                //DataInitCardData
                case RSGameSocketMessageType.DataInitCardData:
                    if (Mode == GameMode.Watcher) return;
                    _enemyCardData = socketData.cardData;
                    break;
                case RSGameSocketMessageType.DataInitCardDataClient:
                    if (Mode != GameMode.Watcher) return;
                    // add your card here
                    _unusedCards.AddRange(GenerateCards(socketData.cardData, false));
                    // gameHID.cardCounter = _unusedCards.Count;
                    GameHud.SetCardCounter(_unusedCards.Count);
                    _allCards.AddRange(_unusedCards);
                    break;
                case RSGameSocketMessageType.DataInitCardDataServer:
                    if (Mode != GameMode.Watcher) return;
                    _enemyCardData = socketData.cardData;
                    break;
                case RSGameSocketMessageType.DataInitCardDataRequest:
                    if (Mode != GameMode.Host) return;
                    if (_enemyCardData is null) return;
                    StartCoroutine(WaitForInitMyCard(()=>{
                    SendSocket(new RSGameSocketMessage()
                    {
                        messageType = RSGameSocketMessageType.DataInitCardDataClient,
                        cardData = _enemyCardData,
                        messageTarget = RSGameSocketMessageTarget.Watchers
                    });

                    SendSocket(new RSGameSocketMessage()
                    {
                        messageType = RSGameSocketMessageType.DataInitCardDataServer,
                        cardData = GetLogCardData(),
                        messageTarget = RSGameSocketMessageTarget.Watchers
                    });
                    }));
                    break;

                //DataInitCellData
                case RSGameSocketMessageType.DataInitCellData:
                    if (Mode == GameMode.Host) return;
                    _battleCellData = socketData.cellData;
                    break;
                case RSGameSocketMessageType.DataInitCellDataRequest:
                    if (Mode != GameMode.Host) return;
                    if (_battleCellData is null) return;
                    SendSocket(new RSGameSocketMessage()
                    {
                        messageType = RSGameSocketMessageType.DataInitCellData,
                        cellData = _battleCellData,
                        messageTarget = RSGameSocketMessageTarget.Watchers
                    });
                    break;

                //DataInitUnitData
                case RSGameSocketMessageType.DataInitUnitData:
                    if (Mode == GameMode.Watcher) return;
                    _enemyUnitData = socketData.unitData;
                    // if (!gameHID.isReadyButton && Mode is GameMode.Client)
                    // if (CurrentPhase == GamePhases.InitPhase && Mode is GameMode.Client)
                    // {
                    //     SendSocket(new RSGameSocketMessage()
                    //     {
                    //         messageType = RSGameSocketMessageType.DataInitUnitData,
                    //         unitData = GetInitUnitDatas(),
                    //         messageTarget = RSGameSocketMessageTarget.Host
                    //     });
                    // }
                    break;
                case RSGameSocketMessageType.DataInitUnitDataClient:
                    if (Mode != GameMode.Watcher) return;
                    foreach (var item in units)
                    {
                        if (item.isEnemy) continue;
                        var tempUnit = socketData.unitData.First(x => x.id == item.UnitConfig.unitInfo.id);
                        item.ClientId = tempUnit.uniqueId.Split("|")[0];
                        item.PrivateId = tempUnit.uniqueId.Split("|")[1];
                        var cell = battleCells.First(x => x.location.Equals(tempUnit.location));
                        item.CurrentCell = cell;
                        cell.Unit = item;
                    }

                    break;
                case RSGameSocketMessageType.DataInitUnitDataServer:
                    if (Mode != GameMode.Watcher) return;
                    _enemyUnitData = socketData.unitData;
                    break;
                case RSGameSocketMessageType.DataInitUnitDataRequest:
                    if (Mode != GameMode.Host) return;
                    if (_enemyUnitData is null) return;
                    if (_enemyUnitData.Any(x => x.location == new RSPoint(0, 0)))
                    {
                        StartCoroutine(WaitForGetAllUnit());
                    }
                    else
                    {
                        SendUnitsInfo();
                    }

                    void SendUnitsInfo()
                    {
                        SendSocket(new RSGameSocketMessage()
                        {
                            messageType = RSGameSocketMessageType.DataInitUnitDataClient,
                            unitData = _enemyUnitData,
                            messageTarget = RSGameSocketMessageTarget.Watchers
                        });

                        SendSocket(new RSGameSocketMessage()
                        {
                            messageType = RSGameSocketMessageType.DataInitUnitDataServer,
                            unitData = GetInitUnitDatas(),
                            messageTarget = RSGameSocketMessageTarget.Watchers
                        });
                    }
                    IEnumerator WaitForGetAllUnit()
                    {
                        yield return new WaitUntil(() => !GetInitUnitDatas().Any(x => x.location == new RSPoint(0, 0)));
                        SendUnitsInfo();
                    }
                    break;


                //DataInitTransformCellData
                case RSGameSocketMessageType.DataInitTransformCellData:
                    if (Mode == GameMode.Host) return;
                    _gameCellData = socketData.transformCellData;
                    break;

                case RSGameSocketMessageType.DataInitTransformCellDataRequest:
                    if (Mode != GameMode.Host) return;
                    SendSocket(new RSGameSocketMessage()
                    {
                        messageType = RSGameSocketMessageType.DataInitTransformCellData,
                        transformCellData = _gameCellData,
                        messageTarget = RSGameSocketMessageTarget.Watchers
                    });
                    break;

                //============================== OTHER COMMAND ========================
                case RSGameSocketMessageType.CmdActionPhase:
                    if (socketData.clientGameMode == GameMode.Watcher)
                    {
                        //watcher can not send ready event 
                        break;
                    }
                    _isReadyActionPhase = true;
                    break;

                case RSGameSocketMessageType.CmdOpponentQuit:
                    Debug.Log("Someone left with confirm!");
                    isFullyPresent = false;
                    break;

                case RSGameSocketMessageType.ActionData:
                    if (socketData.clientGameMode == GameMode.Watcher)
                    {
                        //watcher can not send action event 
                        break;
                    }
                    var validated = socketData.clientId != Common.gameConfig.GameStorage.clientId;
                    UnityThread.executeCoroutine(HandleActionLog(socketData, createdAt: socketData.createdDate));
                    break;

                case RSGameSocketMessageType.CmdPing:
                    _pingCounter = 0;
                    _afkingPlayerId = null;
                    ShowWaitDialog(false);
                    break;

                case RSGameSocketMessageType.CmdAckMessage:
                    lock (_queueMessages)
                    {
                        _queueMessages.Remove(socketData.messageId);
                    }

                    break;
            }


            //send ack message
            if (socketData.isAckRequired)
            {
                SendSocket(new RSGameSocketMessage()
                {
                    messageType = RSGameSocketMessageType.CmdAckMessage,
                    messageId = socketData.messageId,
                    messageTarget = socketData.clientGameMode switch
                    {
                        GameMode.Client => RSGameSocketMessageTarget.Client,
                        GameMode.Host => RSGameSocketMessageTarget.Host,
                        _ => RSGameSocketMessageTarget.Watchers
                    }
                });
            }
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

        private async Task SendSocket(RSGameSocketMessage socketMessage)
        {
            if (isGameOver && socketMessage.actionData.gameOver == null) return;
            if (Mode is not (GameMode.Host or GameMode.Client or GameMode.Watcher)) return;

            if (string.IsNullOrEmpty(socketMessage.createdDate))
                socketMessage.createdDate = DateTime.Now.ToString("yyyyMMddHHmmss");

            if (string.IsNullOrEmpty(socketMessage.messageId))
                socketMessage.messageId = $"{Common.gameConfig.clientId}-{_messageCounter++}";

            if (socketMessage.isAckRequired && !_queueMessages.ContainsKey(socketMessage.messageId))
            {
                lock (_queueMessages)
                {
                    _queueMessages.Add(socketMessage.messageId, socketMessage);
                }
            }

            socketMessage.clientId = Common.gameConfig.clientId;
            socketMessage.clientGameMode = Mode;

            var json = Common.objectToJson(socketMessage);

            if (Application.isEditor && isNetworkDown) return;
            await Common.gameConfig.Arena.SendBattleAction(json);
            print($">>>MessageSent: {json}");
        }

        private IEnumerator PingOpponent()
        {
            _pingCounter = 0;
            while (true)
            {
                if (isGameOver) break;
                yield return Helper.Delay(1f);
                _pingCounter++;
                SendSocket(new RSGameSocketMessage() { messageType = RSGameSocketMessageType.CmdPing });
                if (_pingCounter % 3 == 0) Common.gameConfig.Arena.JoinMatch();
            }
        }

        private IEnumerator SendQueueMessages()
        {
            while (true)
            {
                yield return Helper.Delay(1f);

                lock (_queueMessages)
                {
                    foreach (var msg in _queueMessages.Values.ToList())
                    {
                        SendSocket(msg);
                        yield return Helper.Delay(0.15f);
                    }
                }

            }
        }

        private void SyncTimeDiff(string dateTime)
        {
            var opDt = DateTime.ParseExact(dateTime, "yyyyMMddHHmmss", null);
            var myDt = DateTime.Now;
            timeDiff = myDt - opDt;
            print("TIME DIFF " + timeDiff);
        }

        private string GetSyncTime(string dateTime)
        {
            var opDt = DateTime.ParseExact(dateTime, "yyyyMMddHHmmss", null);
            if (!timeDiff.HasValue) return opDt.ToString("yyyyMMddHHmmss");

            var toMyDt = opDt + timeDiff;
            return toMyDt?.ToString("yyyyMMddHHmmss");
        }

        private string GetShortTime(string dateTime)
        {
            var opDt = DateTime.ParseExact(dateTime, "yyyyMMddHHmmss", null);
            return opDt.ToString("HH:mm");
        }

        #endregion

    }
}
