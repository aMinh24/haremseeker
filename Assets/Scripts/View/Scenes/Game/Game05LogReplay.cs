using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using Color = UnityEngine.Color;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        private string logFileName = "replay.txt";

        private string logFileName2 = "replay2";

        // private Dictionary<string, object> gameLogData = new Dictionary<string, object>();
        private List<Dictionary<string, object>> actionLogData = new List<Dictionary<string, object>>();
        public GameReplayData GameData = null;

        public bool ShouldRecordGame
        {
            set
            {
                if (value) GameData = new GameReplayData();
                else GameData = null;
            }
        }

        private IEnumerator InitPlaybackGame(GameReplayData customGameData = null)
        {
            _gamePlacedCard = new List<RSCardVersusData>();
            _queueMessages = new Dictionary<string, RSGameSocketMessage>();
            _usedCards2 = new List<BattleCard>();
            _unusedCards2 = new List<BattleCard>();
            _allCards2 = new List<BattleCard>();
            _showingCards2 = new List<BattleCard>();

            // gameHID.isReadyButton = true;
            // gameHID.buttonClick = OnHIDClick;

            if (customGameData == null && Application.isEditor)
            {
                Logger.NotificationInfo("No playback found, getting demo playback");
                //load replay game data
                var jsonFile = Resources.Load("Jsons/Replay") as TextAsset;
                var content = jsonFile.text;

                Logger.Info(content);
                GameData = JsonConvert.DeserializeObject<GameReplayData>(content);
            }
            else
            {
                GameData = customGameData;
            }

            if (GameData == null) throw new Exception("No playback data found!");

            ValidateGameData();
            // CurrentMap = (InGameMap)int.Parse(GameData.initData["mapIndex"].ToString());
            GameTheme.Set((InGameMap)int.Parse(GameData.initData["mapIndex"].ToString()));

            //init cell
            var cellData = new List<RSPointString>();
            foreach (var cell in JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(GameData
                         .initData["cells"]
                         .ToString()))
            {
                cellData.Add(new RSPointString()
                {
                    content = cell["id"].ToString(),
                    location = JsonConvert.DeserializeObject<RSPoint>(cell["location"].ToString())
                });
            }
            
            var unitData =
                JsonConvert.DeserializeObject<List<BattleUnitData>>(GameData.initData["unitStates"].ToString());
            
            var p1Cards = !GameData.shouldReverse ? GameData.initData["p1_cards"] : GameData.initData["p2_cards"];
            var p2Cards = !GameData.shouldReverse ? GameData.initData["p2_cards"] : GameData.initData["p1_cards"];
            
            var initCards = new List<Dictionary<string, string>>();
            var playerCards =
                JsonConvert.DeserializeObject<List<Dictionary<string, string>>>(p1Cards?.ToString() ?? "[]");
            var enemyCards =
                JsonConvert.DeserializeObject<List<Dictionary<string, string>>>(p2Cards?.ToString() ?? "[]");
            initCards.AddRange(playerCards);
            initCards.AddRange(enemyCards);
            
            yield return LoadGameResources(unitData, initCards);
            
            
            InitCells(cellData);
            
            InitUnits(unitData);
            
            InitCards(playerCards, _unusedCards, _allCards);
            Logger.Info("InitPlaybackGame", $"P1 cards = {_unusedCards.Count} {_allCards.Count}");

            InitCards(
                enemyCards,
                _unusedCards2, _allCards2, true);
            Logger.Info("InitPlaybackGame", $"P2 cards = {_unusedCards2.Count} {_allCards2.Count}");
        }

        private void ValidateGameData()
        {
            var startIndex = -1;
            var actionEndGame = false;
            for (var i = 0; i < GameData.actions.Count; i++)
            {
                var action = GameData.actions[i];
                if (action.type == GameReplayData.DataType.Describe) continue;
                var data = JsonConvert.DeserializeObject<RSGameSocketMessage>(action.data);
                
                switch (data?.actionData?.actionType)
                {
                    case RSGameSocketActionType.ActionGameOver:
                        actionEndGame = true;
                        break;
                    case RSGameSocketActionType.ActionGameStart:
                        Logger.Info("Starting game from", JsonConvert.SerializeObject(data));
                        startIndex = i;
                        break;
                }

                if (actionEndGame && startIndex > -1) break;
            }

            if (!actionEndGame)
            {
                GameData.actions.Add(new GameReplayData.ActionData()
                {
                    type = GameReplayData.DataType.ActionLog,
                    data = JsonConvert.SerializeObject(new RSGameSocketMessage()
                    {
                        actionData = new RSGameSocketActionData()
                        {
                            actionType = RSGameSocketActionType.ActionGameOver,
                            gameOver = new RSGameSocketActionGameOver()
                            {
                                result = GameData.statusMgs
                            }
                        }
                    })
                });
            }
            
            
            

            GameData.actions = GameData.actions.Skip(startIndex).ToList();
        }

        private IEnumerator InitPlaybackFirstCommandPhase()
        {
            // PreShowAllies();
            CleanUpDraggingUnitCircle();
            LockUnitCircle();
            yield return SetPhase(GamePhases.InitPhase);

            var cellDataTemp = InitRandomCell();
            StartCoroutine(ShowAllies());
            yield return ShowEnemies();

            ValidateCellBeforeFirstCommandPhase();

            // yield return new WaitForSeconds(0.2f);
            yield return ProcessInitRandomCell(cellDataTemp);
            // yield return new WaitForSeconds(.15f);
            // yield return StartCommandPhase(true);

            foreach (var item in GameData.actions)
            {
                Logger.NotificationInfo("Run action", JsonConvert.SerializeObject(item.data));
                switch (item.type)
                {
                    case GameReplayData.DataType.Describe:
                    {
                        Logger.Info("[DESCRIBE]", item.data);
                        break;
                    }
                    case GameReplayData.DataType.ActionLog:
                    {
                        var data = JsonConvert.DeserializeObject<RSGameSocketMessage>(item.data);
                        yield return ProcessGameAction(data, GameData.shouldReverse);
                        if (data.actionData.actionType == RSGameSocketActionType.ActionPhase &&
                            data.actionData.phase.phase == GamePhases.CommandPhase)
                        {
                            yield return new WaitForSeconds(_waitTime);
                        }

                        break;
                    }
                }
            }
        }
     


        /// <summary>
        /// Replay server action from given data
        /// </summary>
        /// <param name="actionData"></param>
        /// <param name="shouldReverseSide">Reverse flag/location if possible</param>
        /// <param name="createdAt"></param>
        /// <returns></returns>
        private IEnumerator ProcessGameAction(RSGameSocketMessage actionMsg, bool shouldReverseSide = true,
            string createdAt = null, GameMode clientMode = GameMode.None)
        {

            // var cellLocation = reversePoint(cellLocation);
            // var damageTargets = new List<RSUnitDamageData>();
            RSGameSocketActionData actionData = actionMsg.actionData;
            if (actionData.unitStates != null) RefreshUnitState(actionData.unitStates);

            var cardList = _allCards;
            if (_allCards2 != null)
            {
                Logger.Info("Has player2 cards");
                cardList.AddRange(_allCards2);
            }
            switch (actionData.actionType)
            {
                case RSGameSocketActionType.ActionGameStart:
                {
                    if (Mode != GameMode.Client) break;
                    InitGameData();
                    break;
                }
                case RSGameSocketActionType.ActionPhase:
                {
                    var phase = actionData.phase.phase;
                    if (phase == GamePhases.BossPhase)
                        yield return ShowCampaignBoss();
                    else
                    {
                        if (phase == GamePhases.CommandPhase)
                        {
                            _actionSteps.Clear();
                        }

                        if (new List<GameMode>()
                                { GameMode.Client, GameMode.Watcher, GameMode.Playback }
                            .Contains(Mode))
                        {
                            // yield return gameHID.ChangePhase(phase);
                            yield return SetPhase(phase);

                            switch (phase)
                            {
                                case GamePhases.CommandPhase:
                                {
                                   
                                    CurrentTurn = actionData.turn;
                                    SetGameState(GameState.CommandPhase);
                                    
                                    //fix bug client pc not clear cache
                                    Common.ClearCache();
                                    
                                    //set auto end turn if has no cards
                                    if (_unusedCards.Count == 0 && _showingCards.Count == 0)
                                    {
                                        GameHud.TryTriggerActionBtn(GamePhases.CommandPhase);
                                    }

                                    // if (Common.gameConfig.AutoTest)
                                    // {
                                    //     yield return AutoPlaceCards(true);
                                    //     GameHud.TryTriggerActionBtn(GamePhases.CommandPhase);
                                    // }

                                    break;
                                }
                                case GamePhases.ActionPhase:
                                    SetGameState(GameState.ActionPhase);
                                    break;
                            }
                        }
                    }

                    break;
                }
                case RSGameSocketActionType.ActionClearSkillFx:
                {
                    var unit = units.FirstOrDefault(u => u.UniqueId == actionData.clearSkillFx.unitId);
                    if (unit == null) break;
                    unit.CleanUpSkillFx(false);
                    break;
                }
                case RSGameSocketActionType.ActionCardShow:
                {
                    var isEnemyCard = !actionData.cardShow.isEnemyCard;
                    if (Mode == GameMode.Playback) isEnemyCard = actionData.cardShow.isEnemyCard && shouldReverseSide;
                    yield return DoShowCards(
                        actionData.cardShow.cards,
                        isEnemyCard);
                    break;
                }
                case RSGameSocketActionType.ActionCardPlace:
                {

                    var card = cardList.FirstOrDefault(x => x.cardConfig.cardInfo.id == actionData.cardPlace.cardId);
                    var placePoint = shouldReverseSide
                        ? Helper.ReversePoint(actionData.cardPlace.location)
                        : actionData.cardPlace.location;
                    if (card == null)
                    {
                        Logger.InvalidInfo("No valid card found! Skipping action");
                        break;
                    }

                    Logger.Info("Card placed", $"{card.cardId} | {card.isEnemyCard}");
                    switch (Mode)
                    {
                        case GameMode.Host:
                        {
                            _gamePlacedCard ??= new List<RSCardVersusData>();
                            RSCardVersusData versusdata = new RSCardVersusData()
                            {
                                cardId = actionData.cardPlace.cardId,
                                isUnitShard = actionData.cardPlace.isUnitShard,
                                createdTime = GetSyncTime(createdAt),
                                location = placePoint,
                                isEnemyCard = card.isEnemyCard,
                            };
                            if(!_isEndTurnClicked){
                                versusdata.displayTime = GameHud.GetCountdownTime();
                            }else{
                                versusdata.displayTime = actionMsg.actionData.cardVersus.versusData.displayTime;
                            }
                            _gamePlacedCard.Add(versusdata);
                            break;
                        }
                        default:
                        {
                          
                           _lastClosestCell = battleCells.First(x => x.location.Equals(placePoint));
                            if (_lastClosestCell.Rune != null) {
                                if(Mode != GameMode.Watcher) // nếu là watcher thì vẫn cho place trùng card vì versus
                                {
                                break;
                                }
                            }
                            
                            OnCardEndDrag(card, Vector3.zero, false);

                            // yield return new WaitForSeconds(1f);
                            break;
                        }
                    }

                    yield return new WaitForSeconds(0.5f);
                    break;
                }
                case RSGameSocketActionType.ActionCardTransform:
                {
                    foreach (var item2 in actionData.cardTransform.transformCells)
                    {
                        var cellLocation = item2.location;
                        var cellInfoId = item2.content;
                        var transformCellLocation = shouldReverseSide
                            ? Helper.ReversePoint(cellLocation)
                            : cellLocation;
                        var cellTemp = battleCells.First(x => x.location.Equals(transformCellLocation));

                        yield return TransformCell(cellTemp, cellInfoId, false);
                    }

                    break;
                }
                case RSGameSocketActionType.ActionCellTransform:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.cellTransform.location)
                        : actionData.cellTransform.location;
                    var cell = battleCells.First(x =>
                        x.location == location);
                    yield return TransformCell(cell, actionData.cellTransform.cellInfoId, false);
                    break;
                }
                case RSGameSocketActionType.ActionCardProcess:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.cardProcess.location)
                        : actionData.cardProcess.location;
                    var cell2 = battleCells.First(x =>
                        x.location == location);

                    var cardTemp2 = cardList.First(x => x.cardConfig.cardInfo.id == actionData.cardProcess.cardId);

                    if (!cell2.HasValidUnit)
                    {
                        yield return ProcessTerrainCard(cardTemp2, cell2, shouldRelay: false);
                    }
                    else
                    {
                        yield return ProcessUnitCard(cardTemp2, cell2, shouldRelay: false);
                    }

                    break;
                }

                case RSGameSocketActionType.ActionUnitActionText:
                {
                    var targetUnit = units.First(x => x.UniqueId == actionData.unitActionText.unitId);
                    yield return targetUnit.ShowText(
                        actionData.unitActionText.text,
                        actionData.unitActionText.color.color(),
                        actionData.unitActionText.randomPosition,
                        actionData.unitActionText.fontSize,
                        actionData.unitActionText.isShaking
                    );
                    break;
                }

                case RSGameSocketActionType.ActionUnitBattle:
                {
                    var attackUnit = units.First(x => x.UniqueId == actionData.unitBattle.attackId);
                    var targetUnits = units.Where(x => actionData.unitBattle.targetIds.Contains(x.UniqueId)).ToList();

                    if (actionData.unitBattle.attackIndex > 0)
                        StartCoroutine(Helper.DelayCoroutine(1.0f,
                            () => attackUnit.ProcessSkillFx(null, shouldRelay: false)));

                    // yield return PlayVideoBattle(attackUnit, targetUnits, actionData.unitBattle.attackIndex, actionData.unitBattle.damageDie);
                    // PostVideoBattle();

                    yield return attackUnit.ToggleBattleAction(targetUnits, actionData.unitBattle.attackIndex,
                        actionData.unitBattle.damageDie);
                    yield return attackUnit.ToggleBattleAction(targetUnits);
                    break;
                }
                case RSGameSocketActionType.ActionUnitTeleport:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.unitTeleport.location)
                        : actionData.unitTeleport.location;
                    var targetLocation = shouldReverseSide
                        ? Helper.ReversePoint(actionData.unitTeleport.targetLocation)
                        : actionData.unitTeleport.targetLocation;
                    var unit = units.First(x => x.UniqueId == actionData.unitTeleport.unitId);
                    var targetCell = battleCells.First(x =>
                        x.location == targetLocation);

                    if (actionData.unitTeleport.swapUnits) yield return SwapUnits(unit, targetCell.Unit, false);
                    else yield return Teleport(unit, targetCell);
                    break;
                }

                case RSGameSocketActionType.ActionThunderRodDamage:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.thunderRodDamage.location)
                        : actionData.thunderRodDamage.location;
                    var cell = battleCells.First(x =>
                        x.location == location);
                    yield return cell.ThunderRod.DamageAnim(actionData.thunderRodDamage.damage,
                        actionData.thunderRodDamage.isDie);
                    break;
                }

                case RSGameSocketActionType.ActionProcessRune:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.processRune.location)
                        : actionData.processRune.location;
                    var cell = battleCells.First(x =>
                        x.location == location);
                    yield return ToggleLightOnProcessingRune(cell, false);
                    break;
                }

                case RSGameSocketActionType.ActionCellHideWolfTotem:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.cellHideWolfTotem.location)
                        : actionData.cellHideWolfTotem.location;
                    var cell = battleCells.First(x =>
                        x.location == location);
                    yield return cell.ApplyWolfTotem(false);
                    break;
                }
                case RSGameSocketActionType.ActionUnitRemoveStatus:
                {
                    try
                    {
                        var unit = units.First(x => x.UniqueId == actionData.unitRemoveStatus.unitId);
                        unit.RemoveStatusFxs(actionData.unitRemoveStatus.removeStatus, false);
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine(e);
                    }
                    break;
                }


                case RSGameSocketActionType.ActionUnitDamage:
                {
                    foreach (var item in actionData.unitDamage.damageTargets)
                    {
                        var unit = units.First(x => x.UniqueId == item.unitId);
                        var attacker = units.FirstOrDefault(x => x.UniqueId == item.attackerId);
                        if (actionData.unitDamage.damageTargets.IndexOf(item) ==
                            actionData.unitDamage.damageTargets.Count - 1)
                            yield return unit.DamageProcess(
                                item.damageDie.damageHp,
                                actionData.unitDamage.reason,
                                item.damageDie.isDead,
                                item.damageDie.isEvaded,
                                baseDamage: item.damageDie.baseDamageHp,
                                isCritical: item.damageDie.isCritical, attacker: attacker,
                                isTriggerAttack: item.damageDie.isTriggerAttack);
                        else
                            StartCoroutine(unit.DamageProcess(
                                item.damageDie.damageHp,
                                actionData.unitDamage.reason,
                                item.damageDie.isDead,
                                item.damageDie.isEvaded,
                                baseDamage: item.damageDie.baseDamageHp,
                                isCritical: item.damageDie.isCritical, attacker: attacker,
                                isTriggerAttack: item.damageDie.isTriggerAttack));
                    }
                    foreach (var item in actionData.unitDamage.damageTargets.Where(item => item.damageDie.isDead))
                    {
                        var unit = units.First(x => x.UniqueId == item.unitId);
                            if(unit.IsSubUnit)
                                units.Remove(unit);         //remove ref của troop để tránh lỗi khi spawn troop giống hệt lần 2
                        if (actionData.unitDamage.damageTargets.IndexOf(item) ==
                            actionData.unitDamage.damageTargets.Count - 1)
                            yield return unit.Die();
                        else StartCoroutine(unit.Die());
                    }

                    break;
                }

                case RSGameSocketActionType.ActionUnitRecover:
                {
                    var runit = units.First(x => x.UniqueId == actionData.unitRecover.unitId);
                    yield return runit.ProcessRecoveringAnimation(actionData.unitRecover.recoverHP,
                        isRevival: actionData.unitRecover.isRevival);
                    break;
                }

                case RSGameSocketActionType.ActionTriggerEvent:
                {
                    switch (actionData.triggerEvent.triggerType)
                    {
                        case RSGameSocketTriggerEventType.HealingBuff:
                            SoundManager.Instance.PlaySfx(SfxClips.HealingAll);
                            break;
                    }

                    break;
                }

                case RSGameSocketActionType.ActionSpiritAction:
                {
                    print($"ActionSpiritAction: {Common.objectToJson(actionData)}");

                    foreach (var cellItem in battleCells)
                    {
                        if (cellItem.Spirit is null) continue;
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(actionData.spiritAction.location)
                            : actionData.spiritAction.location;
                        if (cellItem.location != location) continue;
                        if (actionData.spiritAction.isKilled)
                        {
                            yield return cellItem.Spirit.KillSpirit();
                            yield break;
                        }

                        yield return cellItem.Spirit.StartPhase(actionData.spiritAction.damageTargets,
                            shouldRelay: false);
                    }

                    break;
                }
                case RSGameSocketActionType.ActionCellMerge:
                {
                    var data = new List<List<BattleCell>>();
                    var tempData = actionData.cellMerge.cellMergeData;

                    foreach (var childData in tempData)
                    {
                        var tempListCell = new List<BattleCell>();
                        foreach (var childLocation in childData.Values.First())
                        {
                            var location = shouldReverseSide
                                ? Helper.ReversePoint(childLocation)
                                : childLocation;
                            foreach (var itemCell in battleCells)
                            {
                                if (!itemCell.location.Equals(location)) continue;
                                tempListCell.Add(itemCell);
                            }
                        }

                        data.Add(tempListCell);
                    }

                    yield return MergeBattleCell3(data, false);
                    break;
                }

                case RSGameSocketActionType.ActionCellUnlocked:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.cellUnlocked.location)
                        : actionData.cellUnlocked.location;
                    var cell = battleCells.First(x => x.location == location);
                    yield return cell.ToggleLocker(false, lockerSpine: GameResources.Instance.castLockerSpineDs);
                }
                    break;

                case RSGameSocketActionType.ActionCellHideEnergyBlock:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.cellHideEnergyBlock.location)
                        : actionData.cellHideEnergyBlock.location;
                    var cell = battleCells.First(x => x.location == location);
                    cell.RemoveDoubleEffect(false);
                    break;
                }

                case RSGameSocketActionType.ActionUnitApplyStatusFx:
                {
                    var applyUnit = units.First(x => x.UniqueId == actionData.unitApplyStatusFx.unitId);
                    var ownerUnit = units.FirstOrDefault(x => x.UniqueId == actionData.unitApplyStatusFx.owner);
                    yield return applyUnit.ProcessApplyingStatusFx(
                        actionData.unitApplyStatusFx.status,
                        new RSBattleUnitApplyingStatus()
                        {
                            ownerId = ownerUnit.UniqueId,
                            atk = actionData.unitApplyStatusFx.atk,
                            turn = actionData.unitApplyStatusFx.turn,
                            value = actionData.unitApplyStatusFx.value,
                        },
                        actionData.unitApplyStatusFx.showTitle,
                        actionData.unitApplyStatusFx.value);
                    break;
                }

                case RSGameSocketActionType.ActionApplyPoisonBomb:
                {
                    var poisonBomb = actionData.poisonBomb;
                    var applyUnit = units.First(x => x.UniqueId == poisonBomb.unitId);
                    yield return applyUnit.ProcessPoisonBombAnimation();
                    break;
                }

                case RSGameSocketActionType.ActionCardVersus:
                {

                    _actionSteps.Clear();
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.cardVersus.location)
                        : actionData.cardVersus.location;
                    yield return PlayCardVersus(location, actionData.cardVersus.versusData,
                        actionData.cardVersus.isRandomResult, clientMode: actionMsg.clientGameMode);
//
if(Mode == GameMode.Watcher){
    _lastClosestCell = battleCells.First(x => x.location.Equals(location));
    if(_lastClosestCell.RuneSecond != null)// sau khi show versus thì huỷ card thứ hai đi ( card thua)
    {
        BattleCell cell = _lastClosestCell;
    yield return cell.RuneSecond.Process(true);
    yield return cell.Rune.transform.DOMoveX(cell.transform.position.x,0.2f);
    }
}
    if(Mode == GameMode.Client){
    var card = cardList.FirstOrDefault(x => x.cardConfig.cardInfo.id == actionData.cardVersus.versusData.cardId);
                    bool isWin = !card.isEnemyCard;  
                    if(isWin) 
                    {
                       break;
                    }
                    if (card == null)
                    {
                        Logger.InvalidInfo("No valid card found! Skipping action");
                        break;
                    }
                           _lastClosestCell = battleCells.First(x => x.location.Equals(location));
                            if (_lastClosestCell.Rune != null) {
                                break;
                            }
                            
                            OnCardEndDrag(card, Vector3.zero, false);

                            // yield return new WaitForSeconds(1f);
   
                }
                yield return new WaitForSeconds(0.5f);
//
                    break;
                }

                case RSGameSocketActionType.ActionClearDebuff:
                {
                    var unit = units.First(x => x.UniqueId == actionData.clearDebuff.unitId);
                    yield return unit.ClearDebuffs(false);
                    break;
                }
                case RSGameSocketActionType.ActionClearBuff:
                {
                    var unit = units.First(x => x.UniqueId == actionData.clearBuff.unitId);
                        yield return (unit.ClearBuffs(false));
                    break;
                }
                // DEPRECATED (Use remove status to remove sleep instead)
                // case RSGameSocketActionType.ActionSleepWakeup:
                // {
                // 	var unit = units.First(x => x.UniqueId == actionData.sleepWakeup.unitId);
                // 	unit.TryWakeUpFromSleep();
                // }
                // 	break;

                case RSGameSocketActionType.ActionAstronomyLightUp:
                {

                    ShowAstronomyLightUpFx(false);
                    break;
                }

                case RSGameSocketActionType.ActionAstronomyLightDown:
                {
                    var location = shouldReverseSide
                        ? Helper.ReversePoint(actionData.astronomyLightDown.location)
                        : actionData.astronomyLightDown.location;
                    var cell = battleCells.First(x =>
                        x.location == location);
                    if (cell == null)
                    {
                        break;
                    }

                    ShowAstronomyLightDownFx(cell, false);
                    break;
                }
                case RSGameSocketActionType.ActionGameForfeit:
                {
                    Debug.LogError("Opponent forfeit");
                    yield return ShowDialogOpponentForeit(actionData.gameOver.LosePlayer, actionData.gameOver.WinPlayer);
                    break;
                }
                case RSGameSocketActionType.ActionGameOver:
                {
                    Debug.LogError("GameOver");
                    // var isWin = actionData.gameOver.isWin;
                    var result = actionData.gameOver.result;

                    // Reverse result
                 //   if (shouldReverseSide)
                    {
                        if (result == Helper.config.WIN)
                        {
                            result = Helper.config.LOSE;
                        }
                        else if (result == Helper.config.LOSE)
                        {
                            result = Helper.config.WIN;
                        }
                    }
                    if(Mode != GameMode.Watcher){
                    yield return ShowEnding(result, false);
                    }else
                    {
                        // watcher
                      string message =  actionData.gameOver.WinPlayer + " " + LanguageKeys.CommonVictory.Text();
                      yield return ShowMatchEndInfo(message);
                    }
                    break;
                }
                case RSGameSocketActionType.ActionCellObject:
                {
                    if (actionData.cellObjectAction.data == null) yield break;

                    if (actionData.cellObjectAction.objectId == CellWatchTower.OBJECT_ID)
                    {
                        var data = JsonConvert.DeserializeObject<CellWatchTowerRelayData>(actionData.cellObjectAction
                            .data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.WatchTower.Replay(data, this, cell.ApplyWatchTower(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellFireDjinn.OBJECT_ID)
                    {
                        var data = JsonConvert.DeserializeObject<CellFireDjinnRelayData>(actionData.cellObjectAction
                            .data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.FireDjinn.Replay(data, this, cell.ApplyFireDjinn(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellVirginIdol.OBJECT_ID)
                    {
                        var data = JsonConvert.DeserializeObject<CellVirginIdolData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.VirginIdol.Replay(data, this, cell.ApplyVirginIdol(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellVoodooDoll.OBJECT_ID)
                    {
                        var data = JsonConvert.DeserializeObject<CellVoodooDollRelayData>(actionData.cellObjectAction
                            .data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.VoodooDoll.Replay(data, this, cell.ApplyVoodooDoll(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellHellFetish.OBJECT_ID)
                    {
                        var data = JsonConvert.DeserializeObject<CellHellFetishRelayData>(actionData.cellObjectAction
                            .data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.HellFetish.Replay(data, this, cell.ApplyHellFetish(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellWaterMine.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<WaterMineRelayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.WaterMine.Replay(data, this, cell.ApplyWaterMine(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellDevaStatue.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<DevaStatueRelayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.DevaStatue.Replay(data, this, cell.ApplyDevaStatue(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellTrident.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<TridentReplayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.Trident.Replay(data, this, cell.ApplyTrident(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellBlackIron.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<BlackIronReplayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.BlackIron.Replay(data, this, cell.ApplyBlackIron(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellBearTrap.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<BearTrapReplayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.BearTrap.Replay(data, this, cell.ApplyBearTrap(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellAntenna.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<AntennaRelayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.Antenna.Replay(data, this, cell.ApplyAntenna(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellTerrainBot.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<TerrainBotRelayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.TerrainBot.Replay(data, this, cell.ApplyTerrainBot(false));
                    }
                    else if (actionData.cellObjectAction.objectId == CellDarkEffigy.ObjectID)
                    {
                        var data = JsonConvert.DeserializeObject<DarkEffigyRelayData>(actionData.cellObjectAction.data);
                        var location = shouldReverseSide
                            ? Helper.ReversePoint(data.cellLocation)
                            : data.cellLocation;
                        var cell = battleCells.First(x => x.location == location);
                        yield return cell.DarkEffigy.Replay(data, this, cell.ApplyDarkEffigy(false));
                    }
                    break;
                }
                case RSGameSocketActionType.ActionSwap:
                {

                    // Get cell
                    var triggeredLocation = shouldReverseSide
                        ? Helper.ReversePoint(actionData.swapAction.triggeredCellLocation)
                        : actionData.swapAction.triggeredCellLocation;
                    var prevCells = new List<BattleCell>();
                    var nextCells = new List<BattleCell>();
                    foreach (var prevLocation in actionData.swapAction.prevCellsLocation)
                    {
                        var finalLocation = shouldReverseSide
                            ? Helper.ReversePoint(prevLocation)
                            : prevLocation;
                        var cell = battleCells.First(x => x.location == finalLocation);
                        prevCells.Add(cell);
                    }

                    foreach (var nextLocation in actionData.swapAction.nextCellsLocation)
                    {
                        var finalLocation = shouldReverseSide
                            ? Helper.ReversePoint(nextLocation)
                            : nextLocation;
                        var cell = battleCells.First(x => x.location == finalLocation);
                        nextCells.Add(cell);
                    }

                    var triggeredCell = battleCells.First(x =>
                        x.location == triggeredLocation);
                    yield return Swap(
                        prevCells,
                        nextCells,
                        triggeredCell: triggeredCell
                    );
                    break;
                }
                case RSGameSocketActionType.ActionSetStackingStatusesData:
                {
                    var unit = units.FirstOrDefault(x => x.UniqueId == actionData.setStackabkeepStatuses.unitId);
                    if (unit == null) yield break;

                    yield return unit.ApplyStackingFx2(actionData.setStackabkeepStatuses.status);
                    switch (actionData.setStackabkeepStatuses.actionType)
                    {
                        case StackableStatusActionType.Set:
                        {
                            unit.StackableStatuses[actionData.setStackabkeepStatuses.status]
                                .SetStackingValue(actionData.setStackabkeepStatuses.data);
                            yield return unit.StackableStatuses[actionData.setStackabkeepStatuses.status].Validate();
                            break;
                        }
                        case StackableStatusActionType.Pop:
                        {
                            yield return unit.StackableStatuses[actionData.setStackabkeepStatuses.status]
                                .Trigger(shouldRelay: false);
                            break;
                        }
                    }


                    break;
                }
                case RSGameSocketActionType.ActionProtectTarget:
                {
                    var target = units.FirstOrDefault(x => x.UniqueId == actionData.protectTarget.targetId);
                    if (target == null) yield break;
                    var protector = units.FirstOrDefault(x => x.UniqueId == actionData.protectTarget.protectorId);
                    if (protector == null) yield break;

                    switch (actionData.protectTarget.actionType)
                    {
                        case ProtectTargetActionType.Set:
                        {
                            yield return target.SetProtector(protector, false);
                            break;
                        }
                        case ProtectTargetActionType.Action:
                        {
                            StartCoroutine(protector.ProtectAction(false));
                            break;
                        }
                    }

                    break;
                }
                case RSGameSocketActionType.ActionUnitApplySkillRuneFx:
                {
                    var target = units.FirstOrDefault(x => x.UniqueId == actionData.skillFx.unitId);
                    if (target == null) yield break;

                    target.ProcessSkillFx(actionData.skillFx.runeId, actionData.skillFx.failed, false);

                    break;
                }
                case RSGameSocketActionType.ActionConfirmDeath:
                {
                    var target = units.FirstOrDefault(x => x.UniqueId == actionData.death.unitId);
                    if (target == null) yield break;
                    target.ConfirmDeath();
                    break;
                }
                case RSGameSocketActionType.ActionSpawnTroop:
                {
                    var finalLocation = shouldReverseSide
                        ? Helper.ReversePoint(actionData.spawnTroop.location)
                        : actionData.spawnTroop.location;
                    var isEnemyProps = shouldReverseSide ? !actionData.spawnTroop.isEnemyProps : actionData.spawnTroop.isEnemyProps;

                    var cell = battleCells.FirstOrDefault(c => c.location == finalLocation);
                    if (cell == null) yield break;
                    yield return SpawnTroop(cell, actionData.spawnTroop.troopId, isEnemyProps,
                        false,shouldRelay:false);
                    break;
                }
                case RSGameSocketActionType.ActionShowOverplayingAlert:
                {
                    yield return TryToggleOverplayingAlert(actionData.showOverplayingAlertData.turnLeft, false, true);
                    break;
                }
                case RSGameSocketActionType.ActionStartOverplayingAction:
                {
                    yield return TryTriggerOverplayingBehaviour(false, true);
                    break;
                }
                case RSGameSocketActionType.ActionUnitAnimation:
                {
                    var unit = units.FirstOrDefault(u => u.UniqueId == actionData.unitAnimation.unitId);
                    if (unit == null) break;
                    unit.LogProcessUnitAninmation(false,actionData.unitAnimation.indextAnimate,false);
                    break;
                }
            }

            if (actionData.delayAfterAction > 0f && Mode == GameMode.Playback)
                yield return new WaitForSeconds(actionData.delayAfterAction);
        }


        private List<Dictionary<string, object>> GetLogCellData(Dictionary<RSPoint, string> cellData = null)
        {
            var result = new List<Dictionary<string, object>>();
            if (cellData == null)
            {
                foreach (var item in battleCells)
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", item.Info.id },
                        { "location", item.location }
                    });
                }
            }
            else
            {
                foreach (var location in cellData.Keys)
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", cellData[location] },
                        { "location", location }
                    });
                }
            }

            return result;
        }

        private List<Dictionary<string, string>> GetLogCardData()
        {
            var cardData = new List<Dictionary<string, string>>();
            foreach (var item in _unusedCards)
            {
                cardData.Add(new Dictionary<string, string>
                {
                    { "uid", item.cardConfig.cardInfo.unitShard.id },
                    { "tid", item.cardConfig.cardInfo.terrainShard.id },
                    { "id", item.cardConfig.cardInfo.id }
                });
            }

            return cardData;
        }

        private void InitGameData(bool shouldRelay = true)
        {
            // if (gameMode != GameMode.Campaign) return;

            var cellData = GetLogCellData();
            var cardData = GetLogCardData();

            var cell3Data = new List<Dictionary<string, object>>();
            foreach (var item in battleCell3s)
            {
                var temp = new Dictionary<string, object>();
                for (var i = 0; i < 3; i++) temp["location" + i] = item.Locations[i];
                temp["id"] = item.cellInfo.id;
                cell3Data.Add(temp);
            }

            var date = DateTime.Now.ToString("yyMMddHHmmss");
            logFileName = date + "-" + ".txt";
            // gameLogData = new Dictionary<string, object>
            // {
            // 	{ "gameId", gameId },
            // 	{ "cells", cellData },
            // 	{ "cell3s", cell3Data },
            // 	{ "unitStates", GetInitUnitDatas() },
            // 	{ "mapIndex", (int)GameTheme.CurrentMap },
            // 	{ "cards", cardData }
            // };

            if (shouldRelay) LogGameStart();
            if (GameData != null && GameData.initData == null)
            {
                Logger.NotificationInfo("Init Record data");
                GameData.initData = new Dictionary<string, object>
                {
                    { "gameId", gameId },
                    { "cells", cellData },
                    { "cell3s", cell3Data },
                    { "unitStates", GetInitUnitDatas() },
                    { "mapIndex", (int)GameTheme.CurrentMap },
                    { "p1_cards", cardData },
                    { "p2_cards", _enemyCardData }
                };
                GameData.shouldReverse = Mode == GameMode.Client;

            }
            // print(Common.dictionaryToJson(gameLogData));
        }

        private void ShowInfo(string text)
        {
            var canvas = GameObject.Find("DebugCanvas");
            if (canvas == null) return;
            for (var i = 0; i < canvas.transform.childCount; i++)
            {
                var child = canvas.transform.GetChild(i).gameObject;
                if (child.name == "GameId")
                {
                    child.GetComponent<TextMeshProUGUI>().text = text;
                }
            }
        }

        private void EndLogData()
        {
            // if (gameMode != GameMode.Campaign) return;

            // gameLogData.Add("actions", actionLogData);
            // var json = Common.dictionaryToJson(gameLogData);
            // Common.WriteLog(logFileName, json);

            if (GameData == null || LogData == null || IsInFirstActionPhase) return;
            GameData.createAt = LogData.startedAt;
            GameData.id = LogData.matchId;

            var gameDataSnapshot = GameData;
            var filename = $"Records/GameData_{LogData.matchId}.json";
            var targetPath = Path.Combine(Application.persistentDataPath.Replace("/", "//"), filename);

            Task.Run(() =>
            {
                try
                {
                    var json = JsonConvert.SerializeObject(gameDataSnapshot);
                    var folderPath = Path.GetDirectoryName(targetPath);
                    if (!string.IsNullOrEmpty(folderPath) && !Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }
                    File.WriteAllText(targetPath, json);
                }
                catch (Exception e)
                {
                    Console.WriteLine($"[Game05LogReplay] Failed to write replay log '{targetPath}': {e.Message}");
                }
            });
        }

        //==================================================

        private void LogDataOrSendSocket(RSGameSocketActionData actionData)
        {
            if (Mode == GameMode.Playback) return;
            SendActionLogSocket(new RSGameSocketMessage()
            {
                messageType = RSGameSocketMessageType.ActionData,
                actionData = actionData,
                createdDate = DateTime.Now.ToString("yyyyMMddHHmmss")
            });
        }

        private void LogCardPlaced(BattleCard card, bool isUnitShard, RSPoint location)
        {
            GameData?.AddAction(GameReplayData.DataType.Describe, $"Start placing cards");
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCardPlace,
                cardPlace = new RSGameSocketActionCardPlace()
                {
                    cardId = card.cardConfig.cardInfo.id,
                    isUnitShard = isUnitShard,
                    location = location,
                    isEnemyCard = card.isEnemyCard,
                }
            });
        }

        public void LogGameStart()
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionGameStart,
            });
        }

        // Action data
        public void LogClearSkillFx(BattleUnit unit)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionClearSkillFx,
                clearSkillFx = new RSGameSocketClearSKillFx()
                {
                    unitId = unit.UniqueId
                },
            });
        }



        public void LogUnitClearDebuff(string unitId)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionClearDebuff,
                clearDebuff = new RSGameSocketActionClearBuffDebuff()
                {
                    unitId = unitId
                }
            });
        }

        public void LogUnitClearBuff(string unitId)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionClearBuff,
                clearBuff = new RSGameSocketActionClearBuffDebuff()
                {
                    unitId = unitId
                }
            });
        }

        public void LogUnitSleepWakeup(string unitId)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionSleepWakeup,
                sleepWakeup = new RSGameSocketActionSleepWakeup()
                {
                    unitId = unitId
                }
            });
        }



        public void LogUnitBattle(string attackId, List<string> targetIds, int attackIndex, RSCheckDamageDie damageDie)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitBattle,
                unitStates = GetInitUnitDatas(),
                unitBattle = new RSGameSocketActionUnitBattle()
                {
                    attackId = attackId,
                    damageDie = damageDie,
                    targetIds = targetIds,
                    attackIndex = attackIndex,
                }
            });

        }

        public void LogUnitActionText(
            string unitId,
            string text,
            Color? color = null,
            bool randomPosition = false,
            float fontSize = 50,
            bool isShaking = true,
            bool isNum = false)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitActionText,
                unitActionText = new RSGameSocketActionUnitActionText()
                {
                    text = text,
                    unitId = unitId,
                    color = color != null ? new ColorSer(color.Value) : null,
                    isNum = isNum,
                    isShaking = isShaking,
                    fontSize = fontSize,
                    randomPosition = randomPosition
                }
            });
        }

        public void LogSpiritAction(RSPoint location, List<RSUnitDamageData> damageTargets = null,
            bool isKilled = false)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionSpiritAction,
                unitStates = GetInitUnitDatas(),
                spiritAction = new RSGameSocketActionSpiritAction()
                {
                    location = location,
                    damageTargets = damageTargets,
                    isKilled = isKilled
                }
            });
        }

        private void LogGamePhase(GamePhases phase)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionPhase,
                unitStates = GetInitUnitDatas(),
                turn = CurrentTurn,
                phase = new RSGameSocketActionPhase()
                {
                    phase = phase,
                }
            });
        }
        
        private void LogGameOverplayingBehaviuor()
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionStartOverplayingAction,
            });
        }

        private void LogGameOverplayingAlert(int turnLeft)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionShowOverplayingAlert,
                showOverplayingAlertData = new RSGameSocketShowOverplayingAlertData()
                {
                    turnLeft = turnLeft
                }
            });
        }

        private void LogCardShow(List<string> cardIds, bool isEnemyCard)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCardShow,
                cardShow = new RSGameSocketActionCardShow()
                {
                    cards = cardIds,
                    isEnemyCard = isEnemyCard,
                }
            });
        }

        private void LogCardTransform(RSPoint location, List<RSPointString> transformCells)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCardTransform,
                cardTransform = new RSGameSocketActionCardTransform()
                {
                    location = location,
                    transformCells = transformCells,
                }
            });
        }

        public void LogStackingStatus(
            BattleUnit unit,
            StackableStatusActionType actionType,
            UnitStackableStatus status,
            StackableStatusData data)
        {
            if (data == null) return;
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionSetStackingStatusesData,
                setStackabkeepStatuses = new RSGameSocketActionSetStackableStatuses
                {
                    data = data,
                    status = status,
                    unitId = unit.UniqueId,
                    actionType = actionType
                }
            });
        }

        public void LogProtectTarget(ProtectTargetActionType actionType, BattleUnit protector, BattleUnit target)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionProtectTarget,
                protectTarget = new RSGameSocketActionProtectTarget
                {
                    actionType = actionType,
                    targetId = target.UniqueId, protectorId = protector.UniqueId
                }
            });
        }

        public void LogCellTransform(RSPoint location, string cellInfoId)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCellTransform,
                cellTransform = new RSGameSocketActionCellTransform()
                {
                    cellInfoId = cellInfoId,
                    location = location,
                }
            });
        }

        /// <summary>
        /// Re-process unit/terrain card
        /// </summary>
        /// <param name="card"></param>
        /// <param name="shardId"></param>
        /// <param name="location"></param>
        /// <param name="unitUpdated"></param>
        /// <param name="damageTargets"></param>
        private void LogProcessCard(
            BattleCard card,
            string shardId,
            RSPoint location,
            bool unitUpdated = false,
            List<RSUnitDamageData> damageTargets = null)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCardProcess,
                unitStates = unitUpdated ? GetInitUnitDatas() : null,
                cardProcess = new RSGameSocketActionCardProcess()
                {
                    cardId = card.cardId,
                    shardId = shardId,
                    isEnemyCard = card.isEnemyCard,
                    location = location,
                    damageTargets = damageTargets,
                }
            });
        }

        private void LogSwap(List<BattleCell> prevCells, List<BattleCell> nextCells, BattleCell triggeredCell)
        {
            LogDataOrSendSocket(new RSGameSocketActionData
            {
                actionType = RSGameSocketActionType.ActionSwap,
                swapAction = new RSGameSocketActionSwap
                {
                    triggeredCellLocation = triggeredCell.location,
                    prevCellsLocation = prevCells.Select(c => c.location).ToList(),
                    nextCellsLocation = nextCells.Select(c => c.location).ToList(),
                }
            });
        }

        public void LogConfirmDeath(BattleUnit unit)
        {
            LogDataOrSendSocket(new RSGameSocketActionData
            {
                actionType = RSGameSocketActionType.ActionConfirmDeath,
                death = new RSGameSocketActionConfirmDeath()
                {
                    unitId = unit.UniqueId
                }
            });
        }

        private void LogUnitTeleport(BattleCell cell, BattleUnit unit, BattleCell targetCell, bool swapUnits)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitTeleport,
                unitTeleport = new RSGameSocketActionUnitTeleport()
                {
                    unitId = unit.UniqueId,
                    location = cell.location,
                    targetLocation = targetCell.location,
                    swapUnits = swapUnits
                }
            });
        }

        public void LogThunderRodDamage(CellThunderRod thunderRod, int damage, bool isDie)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionThunderRodDamage,
                thunderRodDamage = new RSGameSocketActionThunderRodDamage()
                {
                    location = thunderRod.currentCell.location,
                    damage = damage,
                    isDie = isDie
                }
            });
        }

        /// <summary>
        /// Relay rune-processing animation
        /// </summary>
        /// <param name="cell"></param>
        private void LogProcessRune(BattleCell cell)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionProcessRune,
                processRune = new RSGameSocketActionProcessRune()
                {
                    location = cell.location,
                }
            });
        }

        public void LogCellHideWolfTotem(BattleCell cell)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCellHideWolfTotem,
                cellHideWolfTotem = new RSGameSocketActionCellHideWolfTotem()
                {
                    location = cell.location,
                }
            });
        }

        public void LogUnitRemoveStatus(BattleUnit unit, List<UnitStatusFXs> removeStatus)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitRemoveStatus,
                unitRemoveStatus = new RSGameSocketActionUnitRemoveStatus()
                {
                    unitId = unit.UniqueId,
                    removeStatus = removeStatus
                }
            });
        }

        private void LogCellMerge(List<Dictionary<string, List<RSPoint>>> data)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCellMerge,
                cellMerge = new RSGameSocketActionCellMerge()
                {
                    cellMergeData = data,
                }
            });
        }

        public void LogUnitRecover(string unitId, int recoverHp, bool allowExceedMaxHp = false, bool showFx = true,
            bool playSound = true, bool isRevival = false)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitRecover,
                unitStates = GetInitUnitDatas(),
                unitRecover = new RSGameSocketActionUnitRecover()
                {
                    unitId = unitId,
                    recoverHP = recoverHp,
                    allowExceedMaxHp = allowExceedMaxHp,
                    showFx = showFx,
                    playSound = playSound,
                    isRevival = isRevival,
                }
            });
        }

        public void LogTriggerEvent(RSGameSocketTriggerEventType type)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionTriggerEvent,
                unitStates = GetInitUnitDatas(),
                triggerEvent = new RSGameSocketActionTriggerEvent()
                {
                    triggerType = type
                }
            });
        }

        public void LogCellObjectAction(string objectId, string data)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCellObject,
                cellObjectAction = new RSGameSocketCellObjectActionData
                {
                    objectId = objectId,
                    data = data
                }
            });
        }

        public void LogSpawnTroop(BattleCell cell, string troopId, bool isEnemyProps,bool fxSummon)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionSpawnTroop,
                spawnTroop = new RSGameSocketSpawnTroopActionData
                {
                    location = cell.location,
                    troopId = troopId,
                    isEnemyProps = isEnemyProps,
                    fxSummon = fxSummon
                }
            });
        }

        public void LogUnitDamages(List<RSUnitDamageData> damageTargets, DamageReason reason, float delay = 0f)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {

                actionType = RSGameSocketActionType.ActionUnitDamage,
                unitStates = GetInitUnitDatas(),
                delayAfterAction = delay,
                unitDamage = new RSGameSocketActionUnitDamage()
                {
                    damageTargets = damageTargets,
                    reason = reason,
                }
            });
        }

        public void LogAstronomyLightUp()
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionAstronomyLightUp
            });
        }

        public void LogAstronomyLightDown(BattleCell cell)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionAstronomyLightDown,
                astronomyLightDown = new RSGameSocketActionAstronomyLightDown()
                {
                    location = cell.location
                }
            });
        }


        public void LogCellUnlocked(RSPoint location)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCellUnlocked,
                cellUnlocked = new RSGameSocketActionCellUnlocked()
                {
                    location = location,
                }
            });
        }

        public void LogCellHideEnergyBlock(RSPoint location)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionCellHideEnergyBlock,
                cellHideEnergyBlock = new RSGameSocketActionCellHideEnergyBlock()
                {
                    location = location
                }
            });
        }

        public void LogUnitApplyStatusFx(string unitId, UnitStatusFXs status, RSBattleUnitApplyingStatus data,
            bool showTitle = true)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitApplyStatusFx,
                unitStates = GetInitUnitDatas(),
                unitApplyStatusFx = new RSGameSocketActionUnitApplyStatusFx()
                {
                    unitId = unitId,
                    owner = data.ownerId,
                    status = status,
                    value = data.value,
                    atk = data.atk,
                    turn = data.turn,
                    showTitle = showTitle
                }
            });
        }

        public void LogDelay(float delay = 0f)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                delayAfterAction = delay,
                actionType = RSGameSocketActionType.ActionDelay,
            });
        }

        public void LogUnitApplyPoisonBomb(string unitId, string owner, int turn, int value = 0, float atk = 0.0f,
            bool showTitle = true, float delay = 0f)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionApplyPoisonBomb,
                delayAfterAction = delay,
                unitStates = GetInitUnitDatas(),
                poisonBomb = new RSGameSocketActionUnitApplyStatusFx()
                {
                    unitId = unitId,
                    owner = owner,
                    status = UnitStatusFXs.Poison,
                    value = value,
                    atk = atk,
                    turn = turn,
                    showTitle = showTitle
                }
            });
        }

        public void LogUnitApplySkillRuneFx(string unitId, string cardId, bool failed = false)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitApplySkillRuneFx,
                skillFx = new RSGameSocketActionUnitApplySkillRuneFx()
                {
                    unitId = unitId,
                    runeId = cardId,
                    failed = failed
                }
            });
        }

        public void LogGameForfeit(){
            LogDataOrSendSocket(new RSGameSocketActionData(){
                actionType = RSGameSocketActionType.ActionGameForfeit,
                gameOver = new RSGameSocketActionGameOver(){
                   LosePlayer = Common.gameConfig.Owner?.name ?? Player1?.name ?? "Player 1",
                   WinPlayer = Player1?.name == (Common.gameConfig.Owner?.name ?? Player1?.name ?? "Player 1") ? Player2?.name : Player1?.name
                }
            });
        }
        public void LogGameOver(string result, string winPlayer)
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionGameOver,
                unitStates = GetInitUnitDatas(),
                gameOver = new RSGameSocketActionGameOver()
                {
                    result = result,
                    WinPlayer = winPlayer
                }
            });

            if (new List<GameMode>() { GameMode.Client, GameMode.Watcher, GameMode.Playback }.Contains(Mode)) return;

        }
        
        public void LogUnitAnimation(
            string unitId,
            int indexAnimate
           )
        {
            LogDataOrSendSocket(new RSGameSocketActionData()
            {
                actionType = RSGameSocketActionType.ActionUnitAnimation,
                unitAnimation = new RSGameSocketUnitAnimation()
                {
                    indextAnimate = indexAnimate,
                    unitId = unitId,
                }
            });
        }

        //------------------------------------------------

        private void RefreshUnitState(List<BattleUnitData> unitStates)
        {
            foreach (var item in unitStates)
            {
                var unit = units.FirstOrDefault(x => x.UniqueId == item.uniqueId);
                if (unit == null) continue;
                unit.ImportData(item);
            }
        }


        private RSPoint PointFromString(string point, bool reverseX = false)
        {
            var arr = point.Split(",");
            return new RSPoint((reverseX ? -1 : 1) * int.Parse(arr[0]), int.Parse(arr[1]));
        }


        private List<BattleUnitData> GetInitUnitDatas()
        {
            return units.Select(item => item.ExportData()).ToList();
        }

    }
}
