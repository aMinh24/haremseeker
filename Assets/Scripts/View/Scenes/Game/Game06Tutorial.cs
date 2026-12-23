using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Game.Managers;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        private bool _tutorialConfirmPending = false;
        private bool _tutorialCompletedForTest = false;

        private IEnumerator InitGameTutorial()
        {
            _tutorialConfirmPending = false;
            _tutorialCompletedForTest = false;

            // Prevent process astronomy tower on these location
            _astronomyExcludedLocation.Add(new(2,0));
            
            if (GameHud != null)
            {
                GameHud.OnActionBtnClick = TryEndAction;
                GameHud.OnDebugBtnClick = OnHIDCardClick;
            }
            
            //generate list of selected units
            var unitIndexers = new List<InitUnitData>
            {
                new() { unitId = "U-70", initType = UnitInitType.Default, isEnemy = false, increasedMaxHpMultipler = 0},
                new() { unitId = "U-67", initType = UnitInitType.Default, isEnemy = false, increasedMaxHpMultipler = 0},
                new() { unitId = "U-86", initType = UnitInitType.Default, isEnemy = false, increasedMaxHpMultipler = 0},
                new() { unitId = "M-16", initType = UnitInitType.Default, isEnemy = true, powerMultipler = 0.72f,increasedMaxHpMultipler=0.43f},
                new() { unitId = "M-35", initType = UnitInitType.Default, isEnemy = true, powerMultipler = 0.72f,increasedMaxHpMultipler=0.43f},
                new() { unitId = "M-23", initType = UnitInitType.Default, isEnemy = true, powerMultipler = 0.72f,increasedMaxHpMultipler=0.43f},
            };

            var initCards = new List<Dictionary<string, string>>
            {
                new() { { "uid", "UC-27" }, { "tid", "HC-13" }, { "id", "id04" } },
                new() { { "uid", "UC-09" }, { "tid", "HC-20" }, { "id", "id03" } },
                new() { { "uid", "UC-12" }, { "tid", "HC-24" }, { "id", "id02" } },
                new() { { "uid", "UC-01" }, { "tid", "HC-78" }, { "id", "id01" } },
                new() { { "uid", "UC-16" }, { "tid", "HC-13" }, { "id", "id05" } },
                new() { { "uid", "UC-08" }, { "tid", "HC-27" }, { "id", "id06" } },
                new() { { "uid", "UC-09" }, { "tid", "HC-06" }, { "id", "id07" } },
                new() { { "uid", "UC-10" }, { "tid", "HC-30" }, { "id", "id08" } },
            };

            yield return LoadGameResources(unitIndexers, initCards);

            var cellData = new List<RSPointString>();

            if (battleGuide?.GuideData?.initCells != null)
            {
                foreach (var key in battleGuide.GuideData.initCells.Keys)
                {
                    var arr = key.Split(",");
                    if (arr.Length < 2) continue;
                    cellData.Add(new RSPointString()
                    {
                        location = new RSPoint(int.Parse(arr[0]), int.Parse(arr[1])),
                        content = battleGuide.GuideData.initCells[key]
                    });
                }
            }
            
            InitCells(cellData);
            InitUnits(unitIndexers);
            InitCards(initCards, _unusedCards, _allCards);
        }

        

        private void InitGameTutorialEnd()
        {
            if (battleGuide == null)
            {
                _tutorialConfirmPending = false;
                return;
            }

            if (ModalController.Instance == null)
            {
                _tutorialConfirmPending = false;
                battleGuide.guideAction = BattleGuideAction;
                battleGuide.gameObject.SetActive(true);
                StartCoroutine(Helper.DelayCoroutine(0.5f, () =>
                {
                    if (battleGuide != null && battleGuide.stepIndex < 0) battleGuide.NextAction();
                }));
                return;
            }

            _tutorialConfirmPending = true;
            ModalController.Instance.ShowConfirm(LanguageKeys.CommonNotice.Text(),
                LanguageKeys.BattleTutorialDialogConfirmSkipTutorialMsg.Text(),
                okText: LanguageKeys.BattleTutorialSkipTutorialBtn.Text(),
                cancelText: LanguageKeys.BattleTutorialPlayTutorialBtn.Text(),
                onOk: async () =>
                {
                    _tutorialConfirmPending = false;
                    _tutorialCompletedForTest = true;
                    if (Logger.EnableVerboseLogs) print("skip tutorial & save step");
                    await FinishTutorialAndLoadVideoIntro();
                },
                onCancel: () =>
                {
                    _tutorialConfirmPending = false;
                    if (battleGuide != null)
                    {
                        battleGuide.guideAction = BattleGuideAction;
                        battleGuide.gameObject.SetActive(true);
                        StartCoroutine(Helper.DelayCoroutine(0.5f, () =>
                        {
                            if (battleGuide != null && battleGuide.stepIndex < 0) battleGuide.NextAction();
                        }));
                    }

                    ModalController.Instance?.CloseModal();
                },
                shouldCloseAfterOk: true
            );
        }

        public bool AdvanceTutorialStepForTest()
        {
            if (battleGuide == null) return false;

            if (_tutorialConfirmPending)
            {
                _tutorialConfirmPending = false;
                ModalController.Instance?.CloseModal();
                battleGuide.guideAction = BattleGuideAction;
                battleGuide.gameObject.SetActive(true);
                battleGuide.NextAction(0);
                return true;
            }

            if (battleGuide.guideAction == null)
            {
                battleGuide.guideAction = BattleGuideAction;
            }

            if (!battleGuide.gameObject.activeSelf)
            {
                battleGuide.gameObject.SetActive(true);
            }

            if (_tutorialCompletedForTest || battleGuide.stepIndex >= 31)
            {
                _tutorialCompletedForTest = true;
                return false;
            }

            if (battleGuide.stepIndex == 30)
            {
                battleGuide.NextAction(31);
                _tutorialCompletedForTest = true;
                return true;
            }

            battleGuide.NextAction();
            if (battleGuide.stepIndex >= 31)
            {
                _tutorialCompletedForTest = true;
            }
            return true;
        }

        public string GetTutorialSnapshotJson()
        {
            var step = battleGuide != null ? battleGuide.stepIndex : -1;
            var snapshot = new
            {
                isInitAll = IsInitAll,
                mode = Mode.ToString(),
                hasBattleGuide = battleGuide != null,
                stepIndex = step,
                isGuideActive = battleGuide != null && battleGuide.gameObject.activeInHierarchy,
                isConfirmPending = _tutorialConfirmPending,
                isTutorialCompleted = _tutorialCompletedForTest || step >= 31,
                isGameOver = isGameOver,
                handCardCount = _showingCards?.Count ?? 0,
                unitCount = units?.Count ?? 0,
                blockedNetworkCount = HaremSeeker.Offline.OfflineNetworkGuard.Default.BlockedCount
            };
            return JsonConvert.SerializeObject(snapshot);
        }

        private void BattleGuideAction(int stepIndex)
        {
            if (Logger.EnableVerboseLogs) print($"BattleGuideAction {stepIndex}");
            switch (stepIndex)
            {
                default:
                    break;
                case 0:
                case 1:
                case 2:
                case 5:
                    if (_unitCircles != null)
                    {
                        for (var i = 0; i < Math.Min(3, _unitCircles.Count); i++)
                        {
                            _unitCircles[i]?.LockDrag();
                        }
                    }
                    break;
                case 3: //start drag unit
                {
                    var dropCell = battleCells?.FirstOrDefault(x => x.location == new RSPoint(-3, -1));
                    if (dropCell == null || _unitCircles == null || _unitCircles.Count == 0 || _unitCircles[0] == null) break;

                    battleGuide.SetArrowDialogPosition(
                        new Vector3(
                            dropCell.gameObject.transform.position.x + 1f,
                            dropCell.gameObject.transform.position.y,
                            0
                        )
                    );

                    _unitCircles[0].LockDrag(false);
                    var startObj = _unitCircles[0].gameObject;
                    var targetObj = dropCell.gameObject;
                    
                    var startPos = new Vector3(startObj.transform.position.x + 0.5f, startObj.transform.position.y, 1);
                    if(Common.IsTablet) startPos = new Vector3(startObj.transform.position.x+0.35f, startObj.transform.position.y -0.25f , 1);
                    
                    var endPos = new Vector3(targetObj.transform.position.x-0.125f, targetObj.transform.position.y + 1.1f, 1);
                    if(Common.IsTablet) endPos = new Vector3(targetObj.transform.position.x-0.125f, targetObj.transform.position.y + 0.95f, 1);
                    
                    var midPos = new Vector3(endPos.x-0.5f, startPos.y);
                    if(Common.IsTablet) midPos = new Vector3(endPos.x-0.5f, startPos.y - (startPos.y - endPos.y)/2 + 0.5f);
                    
                    battleGuide.ShowDragArrow(startPos, midPos, endPos);

                    //show spine highlight at drop cell
                    battleGuide.ShowSelectedTile(dropCell);

                    GameHud?.ToggleActionBtns(false, false);
                }
                    break;
                case 4:
                    battleGuide.RenderBattleGuideElement(gameObject);
                    break;
                case 6:
                {
                    GameHud?.ToggleActionBtns(true, false, true);
                    GameHud?.SetPlayerUI(GameHudManager.PlayerUiType.NotReady);

                    var readyBtn = GameObject.Find("Ready Jewel");
                    if (readyBtn != null)
                    {
                        var arrowPos2 = new Vector3(readyBtn.transform.position.x - 0.6f, readyBtn.transform.position.y);
                        battleGuide.SetArrowDialogPosition(arrowPos2);
                    }
                }
                    
                    break;
                case 7: //highlight unit to drag
                    if (_unitCircles != null)
                    {
                        if (_unitCircles.Count > 0 && _unitCircles[0] != null) _unitCircles[0].LockDrag();
                        if (_unitCircles.Count > 1 && _unitCircles[1] != null) _unitCircles[1].LockDrag(false);
                        if (_unitCircles.Count > 2 && _unitCircles[2] != null) _unitCircles[2].LockDrag(false);
                    }

                    var enemies = units?.Where(x => x != null && x.isEnemy).ToList() ?? new List<BattleUnit>();
                    var targetCell0 = battleCells?.FirstOrDefault(x => x.location == new RSPoint(3, 0));
                    var targetCell1 = battleCells?.FirstOrDefault(x => x.location == new RSPoint(4, 0));
                    var targetCell2 = battleCells?.FirstOrDefault(x => x.location == new RSPoint(3, -1));
                    if (enemies.Count >= 3 && targetCell0 != null && targetCell1 != null && targetCell2 != null)
                    {
                        if (enemies[0].CurrentCell != null) enemies[0].CurrentCell.Unit = null;
                        if (enemies[1].CurrentCell != null) enemies[1].CurrentCell.Unit = null;
                        if (enemies[2].CurrentCell != null) enemies[2].CurrentCell.Unit = null;

                        enemies[0].CurrentCell = targetCell0;
                        enemies[1].CurrentCell = targetCell1;
                        enemies[2].CurrentCell = targetCell2;

                        enemies[0].CurrentCell.Unit = enemies[0];
                        enemies[1].CurrentCell.Unit = enemies[1];
                        enemies[2].CurrentCell.Unit = enemies[2];
                    }
                    
                    break;
                case 8:
                case 12:
                case 13:
                    foreach (var item in _allCards)
                    {
                        item.isEnable = false;
                    }
                    break;
                
                case 14:
                    if (_showingCards == null || _showingCards.Count == 0 || _showingCards[0] == null) break;

                    var arrowPos = new Vector3(0, _showingCards[0].transform.position.y + 1f);
                    if(Common.IsTablet) arrowPos = new Vector3(-0.1f, _showingCards[0].transform.position.y + 0.75f);
                    battleGuide.SetArrowDialogPosition(arrowPos);

                    foreach (var card in _showingCards)
                    {
                        var cloneCard = Common.duplicateObject(card.gameObject, parent: card.transform.parent);
                        cloneCard.GetComponent<BattleCard>().enabled = false;
                        cloneCard.transform.position = card.transform.position;

                        Common.SetSortingLayer(cloneCard, "Modals");
                        
                        battleGuide.RenderBattleGuideElement(cloneCard);
                    }
                    break;
                case 15: //set card index & drop position
                    if (_showingCards != null)
                    {
                        foreach (var item in _showingCards)
                        {
                            if (item == null || item.cardId != "id01") continue;
                            battleGuide.SetCardIndex(3 - item.cardPosition);
                            break;
                        }
                    }

                    var unit = units?.FirstOrDefault(x => x?.UnitConfig?.unitInfo?.id == "U-11");
                    if (unit != null && unit.CurrentCell != null)
                    {
                        var targetCell = unit.CurrentCell;
                        var surroundingCells = BattleCell.GetAOECells(unit.CurrentCell.location,
                            new List<int>() { 1, 3, 5, 7, 9, 11 }, battleCells);
                        var fireCell =
                            surroundingCells.Values.FirstOrDefault(
                                x => !x.HasValidUnit && x.Element == ElementType.Fire && x.Cell3 is null);
                        if (fireCell is not null) targetCell = fireCell;
                        else
                        {
                            var anyCell = surroundingCells.Values.FirstOrDefault(x =>
                                !x.HasValidUnit && x.Element != ElementType.Wind);
                            if (anyCell is not null) targetCell = anyCell;
                        }

                        battleGuide.SetFireCellPosition(targetCell.transform.position);
                    }

                    break;
                case 16:
                {
                    GameHud?.HideCardDetail();
                    
                    GameHud?.ToggleActionBtns(false, true);
                    GameHud?.SetPlayerUI(GameHudManager.PlayerUiType.EndTurn);

                    var dropCell = battleCells?.FirstOrDefault(x => x.location == new RSPoint(0, 0));
                    if (dropCell == null || _showingCards == null || _showingCards.Count == 0) break;
                    var card = _showingCards.Last();
                    if (card == null) break;
                    card.isEnable = true;

                    foreach (var item in _showingCards.Where(item => !item.Equals(card)))
                    {
                        item.isEnable = false;
                    }
                    
                    
                    //show green arrow
                    var startObj = card.gameObject;
                    var targetObj = dropCell.gameObject;
                    var startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.85f , 1);
                    if(Common.IsTablet) startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.75f , 1);
                    var endPos = new Vector3(targetObj.transform.position.x-1.65f, targetObj.transform.position.y, 1);
                    if(Common.IsTablet) endPos = new Vector3(targetObj.transform.position.x-1.35f, targetObj.transform.position.y, 1);
                    var midPos = new Vector3(startPos.x, startPos.y - (startPos.y - endPos.y)/2 + 1.35f );
                    if(Common.IsTablet) midPos = new Vector3(startPos.x, startPos.y - (startPos.y - endPos.y)/2 + 1f );
                    battleGuide.ShowDragArrow(startPos, midPos, endPos, "MapEffect");
                    
                    //show spine highlight at drop cell
                    battleGuide.ShowSelectedTile(dropCell);
                    
                    //update position for arrow dialog
                    battleGuide.SetArrowDialogPosition(new Vector3(dropCell.transform.position.x + 0.85f, dropCell.transform.position.y));
                    
                }
                    break;
                
                case 18:
                {
                    GameHud?.HideCardDetail();

                    var dropCell = battleCells?.FirstOrDefault(x => x.location == new RSPoint(4, 0));
                    if (dropCell == null || _showingCards == null || _showingCards.Count == 0) break;
                    var card = _showingCards.Last();
                    if (card == null) break;
                    card.isEnable = true;

                    foreach (var item in _showingCards.Where(item => !item.Equals(card)))
                    {
                        item.isEnable = false;
                    }
                    
                    //show green arrow
                    var startObj = card.gameObject;
                    var targetObj = dropCell.gameObject;
                    var startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.85f , 1);
                    if(Common.IsTablet) startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.75f , 1);
                    var endPos = new Vector3(targetObj.transform.position.x-1.45f, targetObj.transform.position.y, 1);
                    if(Common.IsTablet) endPos = new Vector3(targetObj.transform.position.x-1.35f, targetObj.transform.position.y, 1);
                    var midPos = new Vector3(startPos.x + 0.5f, startPos.y - (startPos.y - endPos.y)/2 + 1.5f );
                    if(Common.IsTablet) midPos = new Vector3(startPos.x, startPos.y - (startPos.y - endPos.y)/2 + 1f );
                    battleGuide.ShowDragArrow(startPos, midPos, endPos, "MapEffect");
                    
                    //show spine highlight at drop cell
                    battleGuide.ShowSelectedTile(dropCell);
                    
                    //update position for arrow dialog
                    battleGuide.SetArrowDialogPosition(new Vector3(dropCell.transform.position.x, dropCell.transform.position.y + 0.85f));
                    
                }
                    break;
               
                
                
                case 22:
                {
                    // foreach (var item in _showingCards)
                    // {
                    //     item.isEnable = false;
                    // }
                    //
                    // GameHud.SetPlayerUI(GameHudManager.PlayerUiType.NotReady);
                    //
                    // StartCoroutine(Common.delayCoroutine(1.8f, () =>
                    // {
                    //     GameHud.SetPlayerUI(GameHudManager.PlayerUiType.EndTurn);
                    //     
                    //     foreach (var item in _showingCards)
                    //     {
                    //         item.isEnable = false;
                    //     }
                    //     
                    //     GameHud.HideCardDetail();
                    // }));
                    
                    
                    break;
                }

                case 23:
                {
                    GameHud?.HideCardDetail();
                    
                    GameHud?.SetPlayerUI(GameHudManager.PlayerUiType.EndTurn);

                    if (units == null || units.Count <= 1 || units[1]?.CurrentCell == null || _showingCards == null || _showingCards.Count <= 1 || _showingCards[1] == null) break;
                    var dropCell = units[1].CurrentCell;
                    var card = _showingCards[1];
                    card.isEnable = true;

                    foreach (var item in _showingCards.Where(item => !item.Equals(card)))
                    {
                        item.isEnable = false;
                    }
                    
                    //show green arrow
                    var startObj = card.gameObject;
                    var targetObj = dropCell.gameObject;
                    var startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.95f , 1);
                    if(Common.IsTablet) startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.75f , 1);
                    var endPos = new Vector3(targetObj.transform.position.x+1.5f, targetObj.transform.position.y, 1);
                    if(Common.IsTablet) endPos = new Vector3(targetObj.transform.position.x+1.25f, targetObj.transform.position.y, 1);
                    var midPos = new Vector3(startPos.x-0.5f, startPos.y - (startPos.y - endPos.y)/2 + 1.25f );
                    if(Common.IsTablet) midPos = new Vector3(startPos.x, startPos.y - (startPos.y - endPos.y)/2 + 0.5f );
                    battleGuide.ShowDragArrow(startPos, midPos, endPos, "MapEffect");
                    
                    //show spine highlight at drop cell
                    battleGuide.ShowSelectedTile(dropCell);
                    
                    //update position for arrow dialog
                    battleGuide.SetArrowDialogPosition(new Vector3(dropCell.transform.position.x, dropCell.transform.position.y - 0.5f));
                }
                    break;
                
                case 24:
                {
                    GameHud?.HideCardDetail();

                    var dropCell = battleCells?.FirstOrDefault(x => x.location == new RSPoint(2, 0));
                    if (dropCell == null || _showingCards == null || _showingCards.Count == 0 || _showingCards[0] == null) break;
                    var card = _showingCards[0];
                    card.isEnable = true;

                    foreach (var item in _showingCards.Where(item => !item.Equals(card)))
                    {
                        item.isEnable = false;
                    }
                    
                    //show green arrow
                    var startObj = card.gameObject;
                    var targetObj = dropCell.gameObject;
                    var startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.95f , 1);
                    if(Common.IsTablet) startPos = new Vector3(startObj.transform.position.x, startObj.transform.position.y + 0.75f , 1);
                    var endPos = new Vector3(targetObj.transform.position.x+1.25f, targetObj.transform.position.y-0.25f, 1);
                    if(Common.IsTablet) endPos = new Vector3(targetObj.transform.position.x+0.95f, targetObj.transform.position.y-0.5f, 1);
                    var midPos = new Vector3(startPos.x, startPos.y - (startPos.y - endPos.y)/2 + 0.5f );
                    if(Common.IsTablet) midPos = new Vector3(startPos.x, startPos.y - (startPos.y - endPos.y)/2 + 0.5f );
                    battleGuide.ShowDragArrow(startPos, midPos, endPos, "MapEffect");
                    
                    //show spine highlight at drop cell
                    battleGuide.ShowSelectedTile(dropCell);
                    
                    //update position for arrow dialog
                    battleGuide.SetArrowDialogPosition(new Vector3(dropCell.transform.position.x - 0.85f, dropCell.transform.position.y));
                }
                    break;
                
                case 21:
                case 25:
                {
                    GameHud?.ToggleActionBtns(false, true);
                    GameHud?.SetPlayerUI(GameHudManager.PlayerUiType.StartTurn);
                    
                    var endTurnBtn = GameObject.Find("End Turn Jewel");
                    if (endTurnBtn != null)
                    {
                        var arrowPos2 = new Vector3(endTurnBtn.transform.position.x - 0.6f, endTurnBtn.transform.position.y);
                        battleGuide.SetArrowDialogPosition(arrowPos2);
                    }
                    
                    StartCoroutine(preventCardDragUntilStep( stepIndex == 21? 23 : 28 ));
                }
                    break;
                
                case 26:
                    
                    break;
                
                case 28:
                    foreach (var item in _showingCards)
                    {
                        item.isEnable = false;
                    }
                    
                    
                    GameHud.SetPlayerUI(GameHudManager.PlayerUiType.EndTurn);
                        
                    foreach (var item in _showingCards)
                    {
                        item.isEnable = false;
                    }
                        
                    GameHud.HideCardDetail();
                    break;
                
                case 29:
                    foreach (var item in _allCards)
                    {
                        item.isEnable = true;
                    }
                    GameHud.SetPlayerUI(GameHudManager.PlayerUiType.StartTurn);
                    break;

                case 31:
                    battleGuide.gameObject.SetActive(true);
                    break;
                

            }
        }

        private IEnumerator InitTutorialFirstCommandPhase()
        {
            // Set unit init here
            battleGuide.gameObject.SetActive(false);
            yield return SetPhase(GamePhases.InitPhase);

            PreShowAllies();
            CleanUpDraggingUnitCircle();
            LockUnitCircle();

            var datacell = InitRandomCell();

            // yield return Helper.Delay(0.5f);
            // gameHID.isReadyButton = false;
            StartCoroutine(ShowAllies());
            yield return ShowEnemies();

            ValidateCellBeforeFirstCommandPhase();

            // yield return Helper.Delay(0.2f);
            yield return ProcessInitRandomCell(datacell);
            // yield return Helper.Delay(.15f);

            yield return StartCommandPhase(true, shouldShowActionButton: false);


        }
        
        private IEnumerator ProcessTutorialPreCommandPhase()
        {
            if (battleGuide == null) yield break;
            if (Logger.EnableVerboseLogs) print($"ProcessTutorialPreCommandPhase {battleGuide.stepIndex}");
            
            if ( battleGuide.stepIndex >= 21)
            {
                yield return ShowCards();

                if (battleGuide != null && battleGuide.stepIndex is 21 or 25)
                {
                    battleGuide.gameObject.SetActive(true);
                    battleGuide.NextAction();
                }
                
                yield break;
            }
            
            yield return new WaitForSeconds(0.5f);
            if (battleGuide == null) yield break;

            if (battleGuide.stepIndex < 0)
            {
                battleGuide.gameObject.SetActive(true);
                battleGuide.NextAction();
            }

            while (battleGuide != null && !isGameOver && battleGuide.stepIndex < 13)
            {
                yield return new WaitForSeconds(0.1f);
            }
            if (battleGuide == null || isGameOver) yield break;

            yield return ShowCards();

            StartCoroutine(preventCardDragUntilStep(15));

            StartCoroutine(Helper.DelayCoroutine(2.0f, () =>
            {
                if (battleGuide != null && battleGuide.stepIndex == 13)
                {
                    battleGuide.NextAction();
                }
            }));
        }

        private IEnumerator preventCardDragUntilStep(int stepIndex)
        {
            while (battleGuide != null && !isGameOver && battleGuide.stepIndex < stepIndex)
            {
                if (_allCards != null)
                {
                    foreach (var card in _allCards)
                    {
                        if (card != null && card.isEnable) card.isEnable = false;
                    }
                }
                
                yield return null;
            }
        }
        
        private void StartActionPhaseTutorial()
        {
            if (battleGuide != null)
            {
                if (Logger.EnableVerboseLogs) print($"StartActionPhaseTutorial {battleGuide.stepIndex}");
                battleGuide.gameObject.SetActive(false);
            }

            _isEndTurnClicked = true;
            SetGameState(GameState.ActionPhase);
            CleanUpBeforeActionPhase();

            StartCoroutine(ProcessActionPhase());

            _isEndTurnClicked = false;
        }
        
        private static async Task FinishTutorialAndLoadVideoIntro()
        {
            if (Common.gameConfig?.GameStorage != null)
            {
                Common.gameConfig.GameStorage.isGuideView = new Dictionary<string, bool>()
                {
                    {"1", true},
                    {"2", true},
                    {"3", true},
                    {"4", true},
                };
                await GameStorage.Save();
            }
            
            // Tracker
            Tracker.Instance?.TrackActionEvent(EventName.newRegister.ToString());
            
            Common.LoadScene(GameScenes.VideoPlayer, new RSLoadSceneData(){ initVideoData = new RSInitVideoScene()
            {
                videoAddress = "Assets/Videos/intro-hq.mp4",
                nextScene = GameScenes.BaseScene
            } }, shouldCleanUpAddressable:true, forceClearPersistentAddressable:true, showLoading:false);
        }


        #region Card & Unit events

        private void OnCircleStartDragTutorial()
        {
            if (battleGuide is null) return;
            if (Logger.EnableVerboseLogs) print($"OnCircleStartDragTutorial {battleGuide.stepIndex}");
            switch (battleGuide.stepIndex)
            {
                case > 6:
                    return;
                case 6:
                    battleGuide.gameObject.SetActive(false);
                    break;
            }
        }

        private void OnCircleEndDragTutorial(bool isSuccess)
        {
            if (battleGuide is null) return;
            if (Logger.EnableVerboseLogs) print($"OnCircleEndDragTutorial {isSuccess} {battleGuide.stepIndex}");

            if (battleGuide.stepIndex >= 7) return;

            if (battleGuide.stepIndex >= 6 && _unitCircles != null && _unitCircles.Count >= 3)
            {
                if (!_unitCircles[0].isDragged) return;
                if (!_unitCircles[1].isDragged) return;
                if (!_unitCircles[2].isDragged) return;
            }

            if (isSuccess)
            {
                battleGuide.gameObject.SetActive(true);
                battleGuide.NextAction(6);
            }
        }

        private void OnCircleDraggingTutorial(UnitCircle obj, Vector3 mousePosition)
        {
            if (battleGuide is null) return;
            var limitCells = battleGuide.stepIndex < 7 ? 
                battleCells.Where(x => x.location == new RSPoint(-3, -1)).ToList()
                : battleCells.Where(x => x.location != new RSPoint(-3, -1)).ToList();
            CheckBattleCellHover(mousePosition, obj.battleUnit, limitCells);
        }

        private void OnCardDraggingTutorial(BattleCard obj, Vector3 mousePosition)
        {
            if (battleGuide is null) return;
            var limitCells = battleGuide.stepIndex switch
            {
                16 => battleCells.Where(x => x.location == new RSPoint(0, 0)).ToList(),
                18 => battleCells.Where(x => x.location == new RSPoint(4, 0)).ToList(),
                23 => (units != null && units.Count > 1 && units[1]?.CurrentCell != null) ? new List<BattleCell>() { units[1].CurrentCell } : battleCells,
                24 => battleCells.Where(x => x.location == new RSPoint(2, 0)).ToList(),
                _ => battleCells
            };

            
            CheckBattleCellHover(mousePosition, limitCells:limitCells);
        }


        private void CardStartDragTutorial()
        {
            
        }
        
        
        

        private void OnCardEndDragTutorial(bool isSuccess)
        {
            if (battleGuide is null) return;
            if (Logger.EnableVerboseLogs) print($"OnCardEndDragTutorial {isSuccess} {battleGuide.stepIndex}");
            if (battleGuide.stepIndex > 30) return;
            if (isSuccess)
            {
                if(battleGuide.stepIndex is 16 or 18 or 23 or 24) battleGuide.NextAction();
            }
        }

        #endregion

        
    }
}