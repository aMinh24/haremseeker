using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Game.Constants;
using Game.Rougelike.Constants;
using NaughtyAttributes;
using Newtonsoft.Json;
using Unity.Burst.Intrinsics;
using UnityEngine;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour

    {
        public BattleGuide battleGuide;

        [Header("[DEBUG] Cards")] [SerializeField, ReadOnly]
        public BattleCard draggingCard;

        [SerializeField, ReadOnly] public BattleCard hoverCard;

        // private List<GameObject> cardDetails = new List<GameObject>();
        private GameObject objgameObject;
        [SerializeField, ReadOnly] public bool isPlacing = false;
        [SerializeField, ReadOnly] private List<string> _prioritizedCardIds = new List<string>();

        [Obsolete]
        private IEnumerator InitFirstCommandPhase()
        {
            // gameHID.isReadyButton = false;
            switch (Mode)
            {
                case GameMode.Host or GameMode.Client or GameMode.Watcher:
                    yield return InitArenaFirstCommandPhase();
                    yield break;
                case GameMode.Tower or GameMode.Campaign:
                    yield return InitTowerCampaignFirstCommandPhase();
                    yield break;
                case GameMode.Tutorial:
                    yield return InitTutorialFirstCommandPhase();
                    yield break;
                case GameMode.WaveDefense:
                    yield return InitWaveDefenseFirstCommandPhase();
                    yield break;
                case GameMode.RogueLike:
                    yield return InitRougelikeFirstCommandPhase();
                    yield break;
                case GameMode.Simulation:
                {
                    yield return InitSimulationFirstCommandPhase();
                    yield break;
                }
                case GameMode.Playback:
                    yield return InitPlaybackFirstCommandPhase();
                    yield break;
                default:
                {
                    PreShowAllies();
                    CleanUpDraggingUnitCircle();
                    LockUnitCircle();
                    yield return SetPhase(GamePhases.InitPhase);

                    var cellDataTemp = InitRandomCell();
                    StartCoroutine(ShowAllies());
                    yield return ShowEnemies();

                    ValidateCellBeforeFirstCommandPhase();

                    // yield return Helper.Delay(0.2f);
                    yield return ProcessInitRandomCell(cellDataTemp);
                    // yield return Helper.Delay(.15f);
                    yield return StartCommandPhase(true);
                    break;
                }
            }


        }

        private void ValidateCellBeforeFirstCommandPhase()
        {
            //reset all unit cell to plain
            foreach (var item in units) item?.CurrentCell?.ResetPlain();

            //reset all blank cell to random
           if(Mode == GameMode.Host)
            {
            var blankCells = battleCells.Where(x => x.Unit is null && x.Info.id == "H-01");
            foreach (var item in blankCells)
            {
                var nextCellInfo = Common.cellInfoData.cells[Common.random.Next(1, Common.cellInfoData.cells.Length)];
                item.CacheCell(nextCellInfo);
            }
            }
        }

        [Obsolete]
        private IEnumerator StartCommandPhase(
            bool isInFirstCommandPhase = false,
            bool skipEndPhase = false,
            bool shouldShowActionButton = true)
        {
            
            if (isGameOver) yield break;
  
            IsInActionPhase = false;
            
            print("StartCommandPhase");
            if (CurrentTurn%2 == 0 && CurrentTurn > 1) Common.ClearCache();

            if (isInFirstCommandPhase)
            {
                InitGameData();
                yield return MergeBattleCell3();
            }
            else if (!skipEndPhase)
            {
                yield return Helper.Delay(0.3f);

                Logger.Info("StartCommandPhase", "Starting command phase on units");
                var tmpUnits = units.ToList();
                foreach (var item in tmpUnits)
                {
                    if (IsGamePaused) yield return CheckGamePaused();
                    yield return item.EndActionPhase();
                }
                
                if (CheckEndGame(forceEndOnClear: true))
                {
                    yield break;
                }

                Logger.Info("StartCommandPhase", "Starting command phase on cells");
                foreach (var item in battleCells)
                {
                    if (IsGamePaused) yield return CheckGamePaused();
                    yield return item.EndActionPhase();
                }
                if (CheckEndGame(forceEndOnClear: true)) yield break;

                Logger.ValidInfo("StartCommandPhase", "Started command phase on cells");

                // Validate and merge lv3 cells
                yield return MergeBattleCell3();
                // Validate and kill spirits 
                yield return KillSpirits();
                
                yield return TryTriggerOverplayingBehaviour();
                if (CheckEndGame(forceEndOnClear: true)) yield break;
                
                yield return ProcessAstronomyTower();
                if (CheckEndGame(forceEndOnClear: true)) yield break;
                
                Logger.Info("StartCommandPhase", "Process end action phase on units");
                foreach (var item in units)
                {
                    item.PostEndActionPhase();
                }

            }
            else
            {
                yield return MergeBattleCell3();
            }

            if(Mode == GameMode.Campaign && units.Any(unit => HasDyingDialogue(unit)) && _currentDialog != null)
            {
                yield return new WaitUntil(() => _currentDialog == null);
                 if (CheckEndGame(forceEndOnClear: true)) 
                    {
                        yield break;
                    }
            }
            
            if (CheckEndGame(forceEndOnClear: true)) yield break;

            yield return ProcessPreCommandPhase();
            CurrentTurn++;

            if (CheckEndGame(forceEndOnClear: true)) yield break;
            yield return TryToggleOverplayingAlert(Helper.config.MAX_TURN_DRAW - CurrentTurn);
            LogGamePhase(GamePhases.CommandPhase);
            // yield return gameHID.ChangePhase(GamePhases.CommandPhase);
           SetGameState( GameState.CommandPhase);
            //if gameMode is host or client set timer else set to infinity time
            // gameHID.StartTimer(Mode is GameMode.Host or GameMode.Client ? _waitTime : 0);
            yield return SetPhase(GamePhases.CommandPhase, shouldShowActionButton);
            yield return ProcessPostCommandPhase();
        }

        [Obsolete]
        private IEnumerator ProcessPreCommandPhase()
        {
            switch (Mode)
            {
                case GameMode.WaveDefense:
                {
                    yield return ProcessWaveDefensePreCommandPhase();
                    break;
                }
                case GameMode.Playback:
                {
                    break;
                }
                case GameMode.Tutorial:
                {
                    yield return ProcessTutorialPreCommandPhase();
                    break;
                }
                default:
                {
                    yield return ShowCards();
                    break;
                }
            }
        }

        [Obsolete]
        private IEnumerator ProcessPostCommandPhase()
        {
            _isOpponentReady = false;
            _isMeReady = false;

            switch (Mode)
            {
                case GameMode.Tower:
                case GameMode.Campaign:
                {
                    yield return ProcessTowerCampaignPostCommandPhase();
                    break;

                }
                case GameMode.WaveDefense:
                {
                    yield return ProcessWaveDefensePostCommandPhase();
                    break;
                }
                case GameMode.RogueLike:
                {
                    yield return ProcessRougelikePostCommandPhase();
                    break;
                }
                case GameMode.Simulation:
                {
                    yield return ProcessSimulationPostCommandPhase();
                    break;
                }
            }
            
            Debug.Log("Game ProcessPostCommandPhase counter card:"+_allCards.Count+"/"+_unusedCards.Count+"/"+_showingCards.Count);
            if (_unusedCards.Count == 0 && _showingCards.Count == 0)
            {
                if(isGameOver) yield break;
                GameHud.TryTriggerActionBtn(GamePhases.CommandPhase);
                GameHud.ToggleSpeedUpButton(true);
            }
        }



        [Obsolete]
        private IEnumerator ShowCards(List<string> cardData = null, bool shouldShowEnemyCard = true)
        {
            yield return DoShowCards(cardData);
            if (shouldShowEnemyCard && Mode is
                    GameMode.Host or
                    GameMode.Tower or
                    GameMode.Campaign or
                    GameMode.WaveDefense or
                    GameMode.RogueLike or
                    GameMode.Simulation)
                yield return DoShowCards(cardData, true);
        }

        [Obsolete]
        private IEnumerator DoShowCards(
            List<string> cardData = null, bool isEnemyCard = false)
        {
            var maxCardShown = GameConfig.GAME_MAX_SELECTABLE_CARDS_PER_TURN;
            var rr58 = GetBuffFloatValue(RougelikeRelics.DamnationShard);
            if (rr58 != 0) maxCardShown = Common.round(rr58);

            var unusedCards = isEnemyCard ? _unusedCards2 : this._unusedCards;
            var showingCards = isEnemyCard ? _showingCards2 : this._showingCards;
            var allCards = isEnemyCard ? _allCards2 : this._allCards;

            if (showingCards.Count == maxCardShown) yield break;
            if (unusedCards.Count == 0) yield break;

            var shownCards = new List<string>();
            var showableCards = new List<BattleCard>();
            var prevUnusedCardCount = unusedCards.Count;

            if (cardData is null)
            {
                var maxCardDrawn = maxCardShown - showingCards.Count();
                for (var i = 0; i < maxCardDrawn; i++)
                {
                    if (unusedCards.Count < 1) break;
                    var selectedCard = unusedCards.First();
                    if (!isEnemyCard && _prioritizedCardIds.Any())
                    {
                        var prioritizedCard =
                            unusedCards.FirstOrDefault(c => c.cardConfig.cardInfo.id == _prioritizedCardIds.First());

                        selectedCard = prioritizedCard ?? selectedCard;
                        if (selectedCard.cardConfig.cardInfo.id == prioritizedCard?.cardConfig.cardInfo.id)
                        {
                            _prioritizedCardIds.Remove(selectedCard.cardConfig.cardInfo.id);
                        }
                    }

                    showableCards.Add(selectedCard);
                    unusedCards.Remove(selectedCard);
                }
            }
            else
            {
                foreach (var id in cardData)
                {
                    Logger.Info("DoShowCard -> cardData id", id);
                    showableCards.Add(allCards.First(x =>
                    {
                        Logger.Info("DoShowCard -> allCard id", x.cardConfig.cardInfo.id);
                        return x.cardConfig.cardInfo.id == id;
                    }));
                }

                foreach (var card in showableCards)
                {
                    unusedCards.Remove(card);
                }
            }

            if (!isEnemyCard) StartCoroutine(GameHud.CountCardOnMove(prevUnusedCardCount, unusedCards.Count));
            for (var i = 0; i < showableCards.Count; i++)
            {
                if (i > 0) yield return Helper.Delay(0.05f * i);
                // 👇 Re-render card counter
                // if (!isEnemyCard)
                // {
                // 	gameHID.cardCounter--;
                // }

                var cardItem = showableCards[i];
                cardItem.MoveCard(showingCards.Count());

                shownCards.Add(cardItem.cardConfig.cardInfo.id);
                showingCards.Add(cardItem);
            }

            if (Mode is GameMode.Campaign
                or GameMode.Demo
                or GameMode.Host
                or GameMode.RogueLike
                or GameMode.WaveDefense
                or GameMode.Simulation)
                LogCardShow(shownCards, isEnemyCard);

            yield return Helper.Delay(0.25f);
        }


        private List<object> InitRandomCell()
        {
            var addedPoints = new List<RSPoint>();
            var availableCell3s = GetAvailableBattleCell3();
            var cellInfos = GetAvailableCellInfo();

            var cellTransforms = new Dictionary<BattleCell, CellInfo>();
            var cellTransforms3 = new Dictionary<BattleCell3, CellInfo>();
            var unusedCells = new List<BattleCell>();
            var cachedCell3s = new List<BattleCell3>();
            cachedCell3s.AddRange(battleCell3s);
            battleCell3s.Clear();

            //not show merge cell3 at first
            availableCell3s.Clear();

            foreach (var item in availableCell3s)
            {

                var cellLocation = GetBattleCellLocations(item);

                addedPoints.AddRange(cellLocation);

                var cellInfo = cellInfos[Common.random.Next(0, cellInfos.Count)];

                var locationData = Helper.GetCell3LocationData(cellLocation);
                var isCellUp = (bool)locationData["isCellUp"];

                BattleCell3 bctemp3 = null;
                foreach (var cell3 in cachedCell3s)
                {
                    if (cell3.HasUpperCell == isCellUp && cell3.cellInfo.element == cellInfo.element)
                    {
                        bctemp3 = cell3;
                        break;
                    }
                }

                bctemp3.game01 = this;
                bctemp3.Locations = cellLocation;
                cellTransforms3.Add(bctemp3, cellInfo);
                battleCell3s.Add(bctemp3);

                cellInfos.Remove(cellInfo);
                cachedCell3s.Remove(bctemp3);
            }

            foreach (var item in cachedCell3s)
            {
                item.DestroyInGame();
            }

            cachedCell3s.Clear();
            cachedCell3s = null;



            foreach (var item in battleCells)
            {
                if (item.HasValidUnit)
                {
                    item.ClearCellCachedData();
                    continue;
                }

                var isContains = false;
                foreach (var item2 in addedPoints)
                {
                    if (item2.Equals(item.location))
                    {
                        isContains = true;
                        unusedCells.Add(item);
                        break;
                    }
                }

                if (isContains) continue;

                cellTransforms.Add(item, item.Info);
            }

            return new List<object>() { cellTransforms, cellTransforms3, unusedCells };
        }


        private IEnumerator ProcessInitRandomCell(List<object> data)
        {
            StartCoroutine(ShakeCamera(maxAmplitude: 7, withStoneRain: false));

            var cellTransforms = (Dictionary<BattleCell, CellInfo>)data[0];
            var cellTransforms3 = (Dictionary<BattleCell3, CellInfo>)data[1];
            var unusedCells = (List<BattleCell>)data[2];

            var indexer = 1;
            foreach (var item in battleCells)
            {
                if (unusedCells.Contains(item)) continue;
                if (!cellTransforms.ContainsKey(item)) continue;
                var cellInfo = cellTransforms[item];

                item.Transform(cellInfo);

                indexer++;
                yield return Helper.Delay(0.1f);

                if (Common.random.Next(0, 3) == 0 || indexer == battleCells.Count || indexer == (battleCells.Count / 2))
                {
                    // print("battleCell3s: " + battleCell3s.Count);
                    foreach (var item3 in battleCell3s)
                    {
                        if (!cellTransforms3.ContainsKey(item3)) continue;
                        var cellInfo3 = cellTransforms3[item3];
                        item3.Transform(cellInfo3);
                        battleCell3s.Remove(item3);
                        StartCoroutine(HideUnusedCell(item3, unusedCells));
                        break;
                    }
                }
            }

            _isShakingCamera = false;
        }

        private IEnumerator HideUnusedCell(BattleCell3 cell, List<BattleCell> unusedCells)
        {
            yield return Helper.Delay(0.15f);
            foreach (var item2 in unusedCells)
            {
                if (cell.Locations.Where(x => x.Equals(item2.location)).Count() == 0) continue;
                item2.ClearCellCachedData();
                item2.Cell3 = cell;
                item2.Pause(true);
                item2.gameObject.SetActive(false);
            }
        }


        private List<CellInfo> GetAvailableCellInfo()
        {
            var listIds = new List<string>() { "H-02", "H-06", "H-10", "H-12" };
            var result = new List<CellInfo>();

            foreach (var item in Common.cellInfoData.cells)
            {
                foreach (var cellId in listIds)
                {
                    if (item.id != cellId) continue;
                    result.Add(item);
                    break;
                }
            }

            return result;
        }

        private IEnumerator StakeCard(bool isCardDragCompleted)
        {
            var counter = 1;
            var cardPosition = 0;
            BattleCard previousCard = null;

            foreach (var item in _showingCards)
            {

                if (draggingCard == null)
                {
                    if (isCardDragCompleted && !item.isUsed)
                    {
                        item.ResetPosition(true, cardPosition);
                        cardPosition++;
                    }
                    else item.moveTowardOtherCard(null);

                    continue;
                }

                if (item == draggingCard)
                {
                    previousCard = item;
                    continue;
                }

                if (previousCard == null) continue;

                yield return Helper.Delay(0.05f * counter);

                if (draggingCard == null) break;

                item.moveTowardOtherCard(previousCard);

                previousCard = item;

                counter++;
            }
        }

        //===============

        private void OnCardStartDrag(BattleCard obj, Vector3 mousePosition)
        {
            if (Mode is GameMode.Tutorial) CardStartDragTutorial();
            SoundManager.Instance?.PlaySfx(SfxClips.CardDragUp);
            draggingCard = obj;
            StartCoroutine(StakeCard(false));
        }

        [Obsolete]
        private void OnCardDragging(BattleCard obj, Vector3 mousePosition)
        {
            // Clear selecting cell light		
            _lastClosestCell?.ToggleHoverLight(false);
            
            if (Mode == GameMode.Tutorial)
            {
                OnCardDraggingTutorial(obj, mousePosition);
            }
            else
            {
                CheckBattleCellHover(mousePosition);
            }
            
            _lastClosestCell?.ToggleHoverLight(true);
            obj.State = (_lastClosestCell?.CanApplyTerrainShard ?? false)
                ? BattleCardState.DraggingRight
                : (_lastClosestCell?.HasValidUnitNotSubUnit ?? false)
                    ? BattleCardState.DraggingLeft
                    : BattleCardState.DraggingNone;
            
        }

        [Obsolete]
        private void OnCardEndDrag(BattleCard card, Vector3 mousePosition)
        {
            OnCardEndDrag(card, mousePosition, true);
        }

        [Obsolete]
        private void OnCardEndDrag(BattleCard card, Vector3 mousePosition, bool shouldRelay)
        {
            draggingCard = null;
            isPlacing = true;
            ResetBattleCellSavedState(true);
            if ((_lastClosestCell is null
                || _lastClosestCell.Rune is not null
                || !CanPlaceOnCell(card, _lastClosestCell, card.isEnemyCard)) && Mode != GameMode.Playback && Mode != GameMode.Watcher)
            {
                Logger.Info("OnCardEndDrag", "Return to deck");
                card.ReturnToDeck();
                StartCoroutine(StakeCard(false));
                if (Mode is GameMode.Tutorial) OnCardEndDragTutorial(false);
                isPlacing = false;
            }
            else
            {
                Logger.Info("OnCardEndDrag", "Card placed");
                // Success
                SoundManager.Instance?.PlaySfx(SfxClips.CardDragDown);
                if (_actionSteps.ContainsKey(card)) _actionSteps.Remove(card);
                _actionSteps.Add(card, _lastClosestCell);

                if (card.isEnemyCard) _showingCards2.Remove(card);
                else _showingCards.Remove(card);

                _lastClosestCell.PlaceCard(card);
                card.ApplyCard(_lastClosestCell, () => { isPlacing = false; });

                StartCoroutine(StakeCard(true));

                var tempObj = Instantiate(cellRune.gameObject, _lastClosestCell.gameObject.transform.position,
                    Quaternion.identity) as GameObject;
                if (_containerTf != null) tempObj.transform.SetParent(_containerTf);
                tempObj.transform.localScale = Vector3.one;
                var objCellRune = tempObj.GetComponent<CellRune>();
                objCellRune.game01 = this;
                if(_lastClosestCell.Rune is not null){
                    Transform rune1 = _lastClosestCell.Rune.transform;
                   rune1.DOMoveX(_lastClosestCell.gameObject.transform.position.x - 0.25f,0.2f);
                    objCellRune.ApplySecondCard(card, _lastClosestCell);
                    objCellRune.SetLayerSecondCard();
                    Transform rune2 = _lastClosestCell.RuneSecond.transform;
                    rune2.DOMoveX(_lastClosestCell.gameObject.transform.position.x + 0.25f,0.2f);
                }
                else{
                objCellRune.ApplyCard(card, _lastClosestCell);
                }
                if (shouldRelay) LogCardPlaced(card, objCellRune.IsUnitShard, _lastClosestCell.location);

                if(Tracker.Instance is not null)
                {
                    Tracker.Instance.TrackActionEvent(EventName.gameDropCardOnCell.ToString(),
                        new Dictionary<string, object>()
                        {
                            { "gameId", gameId },
                            { "cardId", card.cardConfig.cardInfo.id },
                            { "isUnitShard", objCellRune.IsUnitShard },
                            { "locationX", _lastClosestCell.location.X },
                            { "locationY", _lastClosestCell.location.X },
                            { "locationIsOnEnemySide", _lastClosestCell.location.IsOnEnemySide },
                        });
                }

                if (Mode is GameMode.Tutorial) OnCardEndDragTutorial(true);
            }

        }


        //is simulate mode =>	ally apply card on real => check real
        //						enemy apply card on GamePlaceCard list => not check on real

        private bool CanPlaceOnCell(BattleCard card, BattleCell cell, bool isEnemyCard = false)
        {
            if (!isEnemyCard) Logger.Info($"Validate card {card.cardId} on cell {cell.location.ToString()}");
            var rs = CheckCardOnCell2(card, cell, isEnemyCard);
            Logger.ConditionalInfo(
                $"Card validated -> {rs?.data?.ToString()}",
                $"{card?.cardConfig?.cardInfo?.id} | {cell?.location?.ToString()} | {isEnemyCard}",
                rs.result);
            return rs.result;
        }

        private ReturnSet CheckCardOnCell2(BattleCard card, BattleCell cell, bool isEnemyCard = false)
        {

            if (card.cardConfig.cardInfo.terrainShard.id == "HC-13" && !cell.HasValidUnit && cell.Info.id == "H-01")
            {
                Logger.InvalidInfo("CheckCardOnCell2 -> No spawnable spirit found");
                return new ReturnSet(false, 1);
            }

            if (cell.Spirit is not null)
            {
                Logger.InvalidInfo("CheckCardOnCell2 -> Has spirit");
                return new ReturnSet(false, 2);
            }

            if (cell.IsLocked)
            {
                Logger.InvalidInfo("CheckCardOnCell2 -> Cell locked");
                return new ReturnSet(false, 3);
            }

            if (cell.PreventApplyingCardTurn > 0)
            {
                Logger.InvalidInfo("CheckCardOnCell2 -> Cell not available for placing card");
                return new ReturnSet(false, 4);
            }

            if (cell.Cell3 is not null)
            {
                Logger.InvalidInfo("CheckCardOnCell2 -> Cell3");
                return new ReturnSet(false, 5);
            }

            /*if (cell.ThunderRod is not null)
		{
			Logger.InvalidInfo("CheckCardOnCell2 -> Totem found");
			return new ReturnSet(false, 6);
		}
		if (cell.WolfTotem is not null)
		{
			Logger.InvalidInfo("CheckCardOnCell2 -> Totem found");
			return new ReturnSet(false, 7);
		}*/
            if (cell.DoubleEffectTurn > 0)
            {
                Logger.InvalidInfo("CheckCardOnCell2 -> Totem found");
                return new ReturnSet(false, 8);
            }

            /*if (cell.VirginIdol is not null)
		{
			Logger.InvalidInfo("CheckCardOnCell2 -> Totem found");
			return new ReturnSet(false, 12);
		}*/
            if (cell.HasSpawnedObject)
            {
                Logger.InvalidInfo("CheckCardOnCell2 -> spawned found");
                return new ReturnSet(false, 6);
            }

            Logger.ConditionalInfo("CheckCardOnCell2 -> HasValidUnit", cell.Unit?.UniqueId, cell.HasValidUnit);
            HashSet<string> troopCards = new HashSet<string>() { "HC-64", "HC-65", "HC-66", "HC-67", "HC-80", "HC-82", "HC-83", "HC-84", "HC-85" };
            //drag unitCard into Cell
            switch (cell.HasValidUnit)
            {
                //kiểm tra player đang muốn thả card lên unit cùng phe && unit đang dùng status deaf
                case true when cell.Unit.isEnemy == card.isEnemyCard &&
                               cell.Unit.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Deaf):
                {
                    return new ReturnSet(false, 9_1);
                }
                //KHÔNG CHO PHÉP THẢ BÀI KHI card của player và dùng card đó vào KHÁC mục tiêu mặc định của card
                case true when !card.isEnemyCard && card.cardConfig.cardInfo.unitShard.targetEnemy != cell.Unit.isEnemy:
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Invalid target side");
                    return new ReturnSet(false, 9);
                }
                //KHÔNG CHO PHÉP THẢ BÀI KHI card của enemy và dùng card đó vào ĐÚNG mục tiêu của mặc định
                case true when card.isEnemyCard && card.cardConfig.cardInfo.unitShard.targetEnemy == cell.Unit.isEnemy:
                    Logger.InvalidInfo("CheckCardOnCell2 -> Invalid target side");
                    return new ReturnSet(false, 10);
                case true when !cell.HasValidUnitNotSubUnit:
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Sub unit found");
                    return new ReturnSet(false, 11);
                }
                // không cho phép xuất hiện 2 Troop giống hệt nhau hoặc cùng nguyên tố (của mỗi phe) trên sân đấu
                // (VD: không thể cùng lúc có 2 Bear Troop cùng phe)
                case (false) when
                    (isEnemyCard
                        ? GetEnemyUnits(isAliveOnly: true)
                        : GetAllyUnits(isAliveOnly: true))
                    .Any(x =>
                        x.UnitConfig.unitInfo.id == GetSubUnitId(card.cardConfig.cardInfo.terrainShard.id)
                        || (x.UnitConfig.unitInfo.id.StartsWith("T-") && troopCards.Contains(card.cardConfig.cardInfo.terrainShard.id) && x.Element == ArtworkConstructionController.GetElementTypeByUnitId(GetSubUnitId(card.cardConfig.cardInfo.terrainShard.id)))):
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Troop with same type or element found");
                    return new ReturnSet(false, 13);
                }
                // Prevent placing 2 troop with same type or element on the same side in one turn
                case false when
                    troopCards.Contains(card.cardConfig.cardInfo
                        .terrainShard?.id)
                    && _actionSteps.Any(x =>
                        x.Value.Rune.Card.isEnemyCard == card.isEnemyCard
                        && troopCards.Contains(x.Value.Rune.Card.cardConfig.cardInfo.terrainShard.id)
                        && !x.Value.HasValidUnit
                        && (x.Value.Rune.Card.cardConfig.cardInfo.terrainShard.id ==
                        card.cardConfig.cardInfo.terrainShard.id
                        || ArtworkConstructionController.GetElementTypeByUnitId(GetSubUnitId(x.Value.Rune.Card.cardConfig.cardInfo.terrainShard.id))==
                        ArtworkConstructionController.GetElementTypeByUnitId(GetSubUnitId(card.cardConfig.cardInfo.terrainShard.id)))):
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Card spawning troop with same type found");
                    return new ReturnSet(false, 14);
                }
                
                // Không thể có hai Tượng quỷ cùng phe cùng tồn tại một lúc (không cho sử dụng Rune nếu không hợp lệ).
                case false when card.cardConfig.cardInfo.terrainShard.id == "HC-63"
                                && battleCells.Any(c => c.HasEnemyProps == isEnemyCard && c.HellFetish != null):
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Multiple Hell Fetish in same side found");
                    return new ReturnSet(false, 15);
                }
                // Không thể có hai Tượng thần lửa cùng phe cùng tồn tại một lúc (không cho sử dụng Rune nếu không hợp lệ)
                case false when card.cardConfig.cardInfo.terrainShard.id == "HC-58"
                                && battleCells.Any(c => c.HasEnemyProps == isEnemyCard && c.FireDjinn != null):
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Multiple Fire Djinn in same side found");
                    return new ReturnSet(false, 16);
                }
                // Không thể có hai Tô-tem cùng phe cùng tồn tại một lúc (không cho sử dụng Rune nếu không hợp lệ).
                case false when card.cardConfig.cardInfo.terrainShard.id == "HC-25"
                                && battleCells.Any(c => c.HasEnemyProps == isEnemyCard && c.WolfTotem != null):
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Multiple Wolf Totem in same side found");
                    return new ReturnSet(false, 17);
                }
                //Only one Trident can be summoned. If a Hero is near two Tridents, only the first one takes effect.
                case false when card.cardConfig.cardInfo.terrainShard.id == "HC-70" &&
                                battleCells.Any(c => c.HasEnemyProps == isEnemyCard && c.Trident != null):
                {
                    Logger.InvalidInfo(
                        $"CheckCardOnCell2 -> Multiple Trident in same side ({(isEnemyCard ? "enemy" : "ally")}) found");
                    return new ReturnSet(false, 21);
                }
                case false when card.cardConfig.cardInfo.terrainShard.id == "HC-86" &&
                        battleCells.Any(c => c.HasEnemyProps == isEnemyCard && c.DarkEffigy != null):
                    {
                        Logger.InvalidInfo(
                            $"CheckCardOnCell2 -> Multiple DarkEffigy in same side ({(isEnemyCard ? "enemy" : "ally")}) found");
                        return new ReturnSet(false, 21);
                    }
                case false when card.cardConfig.cardInfo.terrainShard.id == "HC-87" &&
                            battleCells.Any(c => c.HasEnemyProps == isEnemyCard && c.TerrainBot != null):
                    {
                        Logger.InvalidInfo(
                            $"CheckCardOnCell2 -> Multiple TerrainBot in same side ({(isEnemyCard ? "enemy" : "ally")}) found");
                        return new ReturnSet(false, 21);
                    }
                // Prevent placing 2 totems with same type on the same side in one turn
                case false when
                    new List<string>() { "HC-63", "HC-58", "HC-25", "HC-70","HC-86","HC-87" }.Contains(card.cardConfig.cardInfo
                        .terrainShard?.id)
                    && _actionSteps.Any(x =>
                        x.Value.Rune.Card.isEnemyCard == card.isEnemyCard
                        && !x.Value.HasValidUnit
                        && x.Value.Rune.Card.cardConfig.cardInfo.terrainShard.id ==
                        card.cardConfig.cardInfo.terrainShard.id):
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Card spawning totems with same type found");
                    return new ReturnSet(false, 20);
                }
            }

            if (isEnemyCard)
            {
                if (_gamePlacedCard.Count(x => x.isCardPlacedByAI
                                               && x.cardId != card.cardId
                                               && x.location.Equals(cell.location)
                                               && x.isEnemyCard) > 0)
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Conflicted with AI's previous placement on same location");
                    return new ReturnSet(false, 15);
                }
            }
            else
            {
                if (cell.Rune is not null)
                {
                    Logger.InvalidInfo("CheckCardOnCell2 -> Conflicted with previous placement on same location");
                    return new ReturnSet(false, 17);
                }
            }

            return new ReturnSet(true);
        }

        //    [Obsolete]
        //    public void ShowCardDetail(BattleCard card, bool isShow)
        // {
        // 	if (isShow)
        // 	{
        // 		if (hoverCard == card) return;
        //
        // 		HideAllCardDetail();
        //
        // 		hoverCard = card;
        // 		objgameObject = Instantiate(cardDetail.gameObject, new Vector3(0.0f, 0.0f), Quaternion.identity) as GameObject;
        // 		cardDetails.Insert(0, objgameObject);
        // 		if (!objgameObject) return;
        //
        // 		var cardDetailTemp = objgameObject.GetComponent<CardDetail>();
        // 		cardDetailTemp.battleCard = card;
        // 	}
        // 	else
        // 	{
        // 		HideAllCardDetail();
        // 	}
        // }
        //
        //    [Obsolete]
        //    private void HideAllCardDetail()
        // {
        // 	foreach (var item in cardDetails)
        // 	{
        // 		var cardDetail = item.GetComponent<CardDetail>();
        //
        // 		if (cardDetail.battleCard.State != BattleCardState.Normal)
        // 			cardDetail.battleCard.State = BattleCardState.Normal;
        //
        // 		cardDetail.Dispose();
        // 	}
        // 	Destroy(objgameObject);
        // 	cardDetails.Clear();
        // 	hoverCard = null;
        // }

        private List<BattleCell> GetHighlightCells(BattleCard card, BattleCell targetCell)
        {
            if (targetCell.HasValidUnitNotSubUnit)
            {
                switch (card.cardConfig.cardInfo.unitShard.id)
                {
                    case "UC-70":
                    case "UC-02":
                    case "UC-12":
                    {
                        var target = new List<int>() { 0, 1, 3, 5, 7, 9, 11 };
                        var rs = BattleCell.GetAOECells(targetCell.location, target, battleCells);
                        return rs.Values.ToList<BattleCell>();
                    }
                    case "UC-55":
                    {
                        var target = new List<int>() { -9, 9, 0, 3, -3 };
                        var rs = BattleCell.GetAOECells(targetCell.location, target, battleCells);
                        return rs.Values.ToList<BattleCell>();
                    }
                    case "UC-60":
                        return units.Where(x => !x.IsDead && !x.isEnemy).Select(x => x.CurrentCell).ToList();
                    case "UC-61":
                        return units.Where(x => !x.IsDead && x.isEnemy).Select(x => x.CurrentCell).ToList();

                    default:
                        return new List<BattleCell>() { targetCell };
                }
            }
            else
            {
                switch (card.cardConfig.cardInfo.terrainShard.id)
                {
                    case "HC-24":
                    {
                        var target = new List<int>() { 0, 1, 3, 5, 7, 9, 11 };
                        var rs = BattleCell.GetAOECells(targetCell.location, target, battleCells);
                        return rs.Values.ToList<BattleCell>();
                    }
                    case "HC-54":
                    {
                        var target = new List<int>() { 1, 3, 5, 7, 9, 11 };
                        var rs = BattleCell.GetAOECells(targetCell.location, target, battleCells);
                        return rs.Values.ToList<BattleCell>();
                    }
                    case "HC-79":
                    {
                        var target = new List<int>() { 0, 1, 3, 5, 7, 9, 11 };
                        var rs = BattleCell.GetAOECells(targetCell.location, target, battleCells);
                        return rs.Values.ToList<BattleCell>();
                    }
                    case "HC-81":
                    {
                        var target = new List<int>() { 0, 1, 3, 5, 7, 9, 11 };
                        var rs = BattleCell.GetAOECells(targetCell.location, target, battleCells);
                        return rs.Values.ToList<BattleCell>();
                    }
                    default:
                        return new List<BattleCell>() { targetCell };
                }
            }
        }

    }

}