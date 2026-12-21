using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Entities;
using NaughtyAttributes;
using Spine.Unity;
using UnityEngine;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        public bool CanForceEnd =>
            !new List<GameMode>() { GameMode.WaveDefense, GameMode.Campaign, GameMode.RogueLike }.Contains(Mode);

        [Header("[DEBUG] Stats")] [SerializeField, ReadOnly]
        public int AllyTerrainShardUsedInCurrentTurn = 0;

        [SerializeField, ReadOnly] public int AllyUnitShardUsedInCurrentTurn = 0;
        [SerializeField, ReadOnly] public int Ally3StarRuneUsedInCurrentTurn = 0;
        [SerializeField, ReadOnly] public bool HasFirstAllyAttackTriggered = false;
        [SerializeField, ReadOnly] public bool HasFirstEnemyAttackTriggered = false;
        [SerializeField, ReadOnly] public bool HasFirstAllyAttackTriggeredInTurn = false;
        [SerializeField, ReadOnly] public bool HasFirstEnemyAttackTriggeredInTurn = false;
        [SerializeField, ReadOnly] public bool IsInActionPhase = false;
        


        private void StartActionPhase()
        {

            if (isGameOver) return;
            
            if (IsInActionPhase) return;
            IsInActionPhase = true;
            
            //in order to prevent touch too many time the end turn
            StartCoroutine(Common.delayCoroutine(3, () => { IsInActionPhase = false; }));
            
            Logger.NotificationInfo("Start ActionPhase");


            // Clear cell hover fx
            _lastClosestCell?.ToggleHoverLight(false);
            ResetBattleCellSavedState(true);
            _lastClosestCell = null;
            _lastHighlightCells = null;

            if (CheckEndGame()) return;
            switch (Mode)
            {
                case GameMode.Tutorial:
                {
                    StartActionPhaseTutorial();
                    return;
                }
                case GameMode.Watcher:
                case GameMode.Client:
                case GameMode.Host:
                {
                    StartCoroutine(StartArenaActionPhase());
                    return;
                }
                case GameMode.Tower:
                case GameMode.Campaign:
                {
                    StartCoroutine(StartActionPhaseTowerCampaign());
                    return;
                }
                case GameMode.WaveDefense:
                {
                    StartCoroutine(StartWaveDefenseActionPhase());
                    return;
                }
                case GameMode.RogueLike:
                {
                    StartCoroutine(StartRougelikeActionPhase());
                    return;
                }
                case GameMode.Simulation:
                {
                    StartCoroutine(StartSimulationActionPhase());
                    return;
                }
                default:
                {
                 
                    StartCoroutine(ProcessActionPhase());
                    return;
                }
            }
        }


        private IEnumerator ProcessActionPhase()
        {
            CleanUpBeforeActionPhase();
            
            if (isGameOver) yield break;

            //setUp card for ally
            var actionCards = _actionSteps.Keys.ToList();
            AllyTerrainShardUsedInCurrentTurn = actionCards.Count(c => !_actionSteps[c].HasValidUnit && !c.isEnemyCard);
            AllyUnitShardUsedInCurrentTurn = actionCards.Count(c => _actionSteps[c].HasValidUnit && !c.isEnemyCard);
            Ally3StarRuneUsedInCurrentTurn = actionCards.Count(c =>
            {
                if (c.isEnemyCard) return false;
                var skullCount = _actionSteps[c].HasValidUnit
                    ? c.cardConfig.cardInfo.unitShard.star
                    : c.cardConfig.cardInfo.terrainShard.star;
                return skullCount >= 3;
            });
            Logger.Info("3-skull-rune used = " + Ally3StarRuneUsedInCurrentTurn);
            HasFirstAllyAttackTriggeredInTurn = false;
            HasFirstEnemyAttackTriggeredInTurn = false;

            SetGameState(GameState.ActionPhase);
            LogGamePhase(GamePhases.ActionPhase);
            // yield return gameHID.ChangePhase(GamePhases.ActionPhase);
            yield return SetPhase(GamePhases.ActionPhase);
            
            if (isGameOver) yield break;

            if (IsGamePaused) yield return CheckGamePaused();

            // Init units buff/debuff on startup
            Logger.NotificationInfo($"Phase (Turn) {CurrentTurn}");
            if (IsInFirstActionPhase)
            {
                Logger.Info("ProcessActionPhase", "Starting init phase on units");
                foreach (var item in units)
                {
                    if (IsGamePaused) yield return CheckGamePaused();
                    yield return item.StartInitPhase();
                }
            }
            
            if (isGameOver) yield break;

            AddStackToCounters();
            yield return ProcessPreActionPhase();
            
            if (isGameOver) yield break;

            Logger.NotificationInfo("ProcessActionPhase", "Starting action phase on units");
            foreach (var item in units)
            {
                if (isGameOver) break;
                if (IsGamePaused) yield return CheckGamePaused();
                yield return item.StartActionPhase();
            }
            
            if (isGameOver) yield break;

            Logger.NotificationInfo("ProcessActionPhase", "Starting action phase on cells");
            foreach (var item in battleCells)
            {
                if (isGameOver) break;
                if (IsGamePaused) yield return CheckGamePaused();
                yield return item.StartActionPhase();
            }
            
            if (isGameOver) yield break;

            Logger.NotificationInfo("ProcessActionPhase", "Starting action phase on runes");
            foreach (var card in actionCards)
            {
                if (isGameOver) break;
                if (IsGamePaused) yield return CheckGamePaused();

                var cell = Common.GetValueOrDefault(_actionSteps, card);
                if (cell == null) continue;

                if (cell.HasValidUnitNotSubUnit) yield return ProcessUnitCard(card, cell);
                else yield return ProcessTerrainCard(card, cell);

                if (card.isEnemyCard) _usedCards2.Add(card);
                else _usedCards.Add(card);

                if (CheckEndGame(forceEndOnClear: CanForceEnd)) yield break;
            }

            foreach (var (card, cell) in _actionSteps)
            {
                cell.Rune = null;
            }

            _actionSteps.Clear();
            
            if (isGameOver) yield break;

            foreach (var item in battleCells)
            {
                yield return item.WaterMine?.Trigger(
                    item.ApplyWaterMine(false));
            }
            
            if (isGameOver) yield break;

            Logger.NotificationInfo("ProcessActionPhase", "Processing unit passive skills");
            foreach (var item in units)
            {
                if (IsGamePaused) yield return CheckGamePaused();
                yield return item.StartPassiveSkillAction();
            }
            
            if (isGameOver) yield break;

            if (IsGamePaused) yield return CheckGamePaused();
            if (CheckEndGame(forceEndOnClear: true)) yield break;
        
            yield return TriggerSpiritAction();
            
            if (isGameOver) yield break;
            
            foreach (var item in units)
            {
                if (isGameOver) break;
                //apply block after card action
                yield return item.ApplyBlock();
            }
            
            if (isGameOver) yield break;

            yield return StartBattleActions();
            
            if (isGameOver) yield break;
            
            yield return ProcessPostActionPhase();
        }

        private IEnumerator ProcessPreActionPhase()
        {
            switch (Mode)
            {
                case GameMode.RogueLike:
                {
                    yield return ProcessRougelikePreActionPhase();
                    break;
                }
            }

            yield return null;

        }

        private IEnumerator ProcessPostActionPhase()
        {
            yield return null;
        }



        // ReSharper disable Unity.PerformanceAnalysis

        private IEnumerator ToggleLightOnProcessingRune(BattleCell cell, bool shouldRelay = true)
        {
            if (shouldRelay) LogProcessRune(cell);

            cell.ToggleHoverLight(true);
            if (cell.Rune != null) StartCoroutine(cell.Rune.Process());
            yield return Helper.Delay(0.3f);
            cell.ToggleHoverLight(false);
        }



        private IEnumerator Teleport(BattleUnit unit, BattleCell targetCell, bool isSwapUnit = false)
        {

            var previousCellInfos = targetCell.Info;
            var plainCellInfos = Common.cellInfoData.cells.First(x => x.id == "H-01");


            var previousCell = unit.CurrentCell;
            previousCell.Unit = null;
            var currentCellRune = previousCell.Rune;

            StartCoroutine(Common.initEffectObject(teleportOutPrefab, previousCell.transform,
                layerName: previousCell.LayerName.Replace("Cell", "Unit"), sortingOrder: "100"));

            if (isSwapUnit)
            {
                yield return Helper.Delay(0.3f);
                targetCell.Transform(previousCellInfos);
                currentCellRune?.FadeToUnknown();
                unit.Toggle(false);
                yield return Helper.Delay(0.3f);
                unit.gameObject.SetActive(false);
                yield return Helper.Delay(0.2f);
            }
            else
            {
                targetCell.Transform(plainCellInfos);
                currentCellRune?.FadeToUnknown();
                unit.Toggle(false);
                yield return Helper.Delay(0.4f);
            }


            StartCoroutine(Common.initEffectObject(teleportInPrefab, targetCell.transform,
                layerName: targetCell.LayerName.Replace("Cell", "Unit"), sortingOrder: "100"));

            StartCoroutine(Helper.DelayCoroutine(0.3f, () =>
            {
                ShowUnitOnCell(unit, targetCell);

                if (currentCellRune != null)
                {
                    TeleportRune(currentCellRune, targetCell);
                }

                targetCell.ResetPlain();
            }));


            if (!isSwapUnit) previousCell.Transform(previousCellInfos);

            unit.ValidateCellBlock();

            yield return Helper.Delay(0.5f);
        }

        private void TeleportRune(CellRune runeInCell, BattleCell targetCell)
        {
            if (runeInCell == null) return;
            runeInCell.MoveToCell(targetCell);
            _actionSteps[runeInCell.Card] = targetCell;
        }


        private IEnumerator SwapUnits(BattleUnit unit1, BattleUnit unit2, bool shouldRelay = true)
        {
            var cell1 = unit1.CurrentCell;
            var cell2 = unit2.CurrentCell;
            if (shouldRelay) LogUnitTeleport(cell2, unit1, cell2, true);

            StartCoroutine(Helper.DelayCoroutine(0.3f, () => { StartCoroutine(Teleport(unit2, cell1, true)); }));
            yield return Teleport(unit1, cell2, true);


            yield return Helper.Delay(0.5f);
        }

        public void RemoveUnitRune(BattleCard card)
        {
            if (!_actionSteps.ContainsKey(card)) return;
            _actionSteps.Remove(card);
        }

        private IEnumerator ApplyAOEPoison(BattleCell cell, BattleCard card)
        {
            StartCoroutine(ApplyAOEPoisonOnCell(cell, card));

            var aoeCells = BattleCell.GetAOECells(cell.location, new List<int>() { 0, 1, 3, 5, 7, 9, 11 }, battleCells);
            foreach (var item in aoeCells.Values)
            {
                if (item.location.Equals(cell.location)) continue;
                if (item.Unit is { IsDead: true }) continue;
                yield return Helper.Delay(0.35f);
                StartCoroutine(ApplyAOEPoisonOnCell(item, card));
            }

            yield return Helper.Delay(2.0f);
        }


        private IEnumerator ApplyAOEPoisonOnCell(BattleCell cell, BattleCard card)
        {
            yield return ProcessRuneUnitShardFxOnCell(cell, card);
            if (cell.Unit != null) yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Poison, 3, null);
        }


        /// <summary>
        /// Chạy fx animation cho một số rune nhất định khi apply rune lên unit
        /// </summary>
        private IEnumerator ProcessRuneUnitShardFxOnCell(BattleCell cell, BattleCard card, bool shouldShowFx = true)
        {
            if (GameResources.Instance == null) yield break;

            var effectSDA = GameResources.Instance.GetEffectDataAsset(card.cardConfig.cardInfo.unitShard.id);

            if (effectSDA is null)
            {
                yield return Common.Run<SkeletonDataAsset>(GameResources.Instance.RetrieveEffectDataAssetByUnitShard(card.cardConfig.cardInfo.unitShard.id), (output) => effectSDA = output);
            }
            
            if (shouldShowFx && effectSDA is not null)
            {
                SoundManager.Instance?.PlaySfx( card.cardConfig.cardInfo.unitShard.id == "UC-06" || card.cardConfig.cardInfo.unitShard.id == "UC-08"
                    ? SfxClips.Healing
                    : SfxClips.BuffEffect);
                if (cell.Unit != null) StartCoroutine(cell.Unit.ProcessStatusFxAnimation(effectSDA));
                yield return Helper.Delay(0.5f);
            }
        }


        /// <summary>
        /// Biến đổi địa hình theo theo id cell tương ứng
        /// </summary>
        private IEnumerator TransformCell(BattleCell cell, string cellId, bool shouldRelay = true)
        {
            if (shouldRelay)
                LogCardTransform(cell.location, new List<RSPointString>
                {
                    new() { location = cell.location, content = cellId }
                });

            if (!cell.gameObject.activeSelf) yield break;
            if (cell.Info.id == cellId)
            {
                yield break;
            }

            if (cellId != "")
            {
                var temp = Common.cellInfoData.cells.Where(c => c.id == cellId);
                if (temp.Any())
                {
                    var cellInfo = temp.First();
                    if (cell.Info.id != cellInfo.id)
                    {
                        cell.ClearCellCachedData();
                        cell.Transform(cellInfo);
                    }
                }
            }

            yield return Helper.Delay(0.8f);

            //validate block for all units around
            foreach (var item in cell.GetSurroundingUnits())
            {
                item.ValidateCellBlock();
            }
        }

        private IEnumerator ValidateActionPhase()
        {
            while (GameState == GameState.ActionPhase)
            {
                yield return Helper.Delay(5);
            }
        }

        private IEnumerator ShowBoss(InitUnitData boss)
        {
            if (boss == null)
            {
                Logger.Error("No boss data found!!!");
                yield break;
            }
            
            IsShowingBoss = true;
            yield return CleanUpEnemies();

            LogGamePhase(GamePhases.BossPhase);
            InitUnits(new List<InitUnitData>()
            {
              boss
            });
            yield return ShowEnemies();
            IsShowingBoss = false;
            yield return ProcessTryEndActionPhaseBoss();
            // yield return gameHID.ChangePhase(GamePhases.BossPhase);
            yield return SetPhase(GamePhases.BossPhase);
            yield return Helper.Delay(0.4f);
            yield return StartCommandPhase(skipEndPhase: true);
        }
        
        public IEnumerator CleanUpEnemies()
        {
            // Clean up previous enemies
            // Clean up enemy troops (sub units)
            foreach (var enemyUnit in GetEnemyUnits(true, true))
            {
                if (!enemyUnit.IsDead)
                {
                    yield return enemyUnit.ForceDie();
                }

                GameHud.RemoveUnitCircle(enemyUnit.UnitCircle);

                try
                {
                    // Clean up unit circle
                    var unitCircleIndex = _unitCircles.FindIndex(x => x.battleUnit.UniqueId == enemyUnit.UniqueId);
                    if (unitCircleIndex > -1)
                    {
                        Destroy(_unitCircles[unitCircleIndex].gameObject);
                        _unitCircles.RemoveAt(unitCircleIndex);
                    }

                    // Clean up unit spine
                    var index = units.FindIndex(x => x.UniqueId == enemyUnit.UniqueId);
                    if (index > -1) units.RemoveAt(index);
                    Destroy(enemyUnit.gameObject);
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                }

            }
        }

    }

}