using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using Newtonsoft.Json;
using UnityEngine;

namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        //HC-13 cho enmey, loai tru Water if neu ko dung duoc => dung unitshard => if not avaible => apply water on ally => neu ko dc => quang o random ko co unit xung quanh
        //HC-23/hc-25/HC-24/HC-13 quang len cho nhieu unit xung quanh nhat, giam dan neu ko dc
        //HC-23/hc-25/HC-24 neu ko dung duoc => dung unitshard => if not avaible => quang o random ko co unit xung quanh
        IEnumerator AutoPlaceCards(bool placeCard = true, bool isEnemyCard = false, int placeCardAtIndex = -1)
        {
            if (!placeCard) yield break;

            if (Logger.EnableVerboseLogs) print($"autoPlaceCards at Index: {placeCardAtIndex}");

            var showingCard = isEnemyCard ? _showingCards2 : _showingCards;

            var filterCard = "";
            if (placeCardAtIndex >= 0 && placeCardAtIndex < _showingCards.Count)
            {
                filterCard = _showingCards[placeCardAtIndex].cardId;
                if (Logger.EnableVerboseLogs) print($"filterCard: {filterCard}");
            }

            for (var i = showingCard.Count - 1; i >= 0; i--)
            {
                var card = showingCard.ElementAtOrDefault(i);
                if (card == null) continue;
                if (filterCard != "" && card.cardId != filterCard) continue;


                var emptyCells = battleCells.Where(x => x.IsAvailableCell(Mode is GameMode.Simulation)).ToList();

                if (isEnemyCard)
                {
                    emptyCells = emptyCells.Where(x =>
                        _gamePlacedCard.Count(y => y.location.Equals(x.location) && y.isEnemyCard) == 0).ToList();
                }

                var unitCells = battleCells.Where(x => x.HasValidUnit).ToList();
                if (unitCells.Count == 0 && emptyCells.Count == 0) break;


                if (Logger.EnableVerboseLogs) print(
                    $"AUTO PLACE > Card: {card.cardId} {card.cardConfig.cardInfo.unitShard.star} {card.cardConfig.cardInfo.terrainShard.star}");

                var allyCells = unitCells.Where(x => x.Unit.isEnemy == isEnemyCard && x.Rune is null).ToList();
                var enemyCells = unitCells.Where(x => x.Unit.isEnemy != isEnemyCard && x.Rune is null).ToList();


                var isUnitShard = true;
                var isTerrainShard = true;
                var isTargetEnemy = card.cardConfig.cardInfo.unitShard.targetEnemy;

                if ((isTargetEnemy && enemyCells.Count == 0) || (!isTargetEnemy && allyCells.Count == 0))
                    isUnitShard = false;
                if (card.cardConfig.cardInfo.unitShard.aiTags.Contains(RuneShardAITag.None)) isUnitShard = false;
                if (card.cardConfig.cardInfo.terrainShard.aiTags.Contains(RuneShardAITag.None)) isTerrainShard = false;
                if (!isTerrainShard && !isUnitShard) isUnitShard = true;
                if (CurrentTurn <= 1 && card.cardConfig.cardInfo.unitShard.id == "UC-08") isUnitShard = false;


                if (Logger.EnableVerboseLogs) print($"isUnitShard: {isUnitShard} - isTerrainShard: {isTerrainShard}");

                if (!isTerrainShard && !isUnitShard)
                {
                    if (Logger.EnableVerboseLogs) print("Ignore place card");
                    continue;
                }

                if (isUnitShard && isTerrainShard)
                {
                    if (card.cardConfig.cardInfo.unitShard.star == card.cardConfig.cardInfo.terrainShard.star)
                    {
                        isUnitShard = Common.random.Next(10) > 4;
                        if (Logger.EnableVerboseLogs) print($"Random place left/right card {(isUnitShard ? "unit" : "terrain")}");
                    }
                    else
                    {
                        if (card.cardConfig.cardInfo.unitShard.star < card.cardConfig.cardInfo.terrainShard.star)
                        {
                            if (Logger.EnableVerboseLogs) print($"Check star => terrain shard");
                            isUnitShard = false;
                        }
                        else
                        {
                            if (Logger.EnableVerboseLogs) print($"Check star => unit shard");
                        }
                    }
                }

                // if(card.cardId == testCard) isUnitShard = false;


                if (isUnitShard)
                {
                    if (AIDragUnitCardOnCell(card, isTargetEnemy ? enemyCells : allyCells, isTargetEnemy,
                            isEnemyCard) || AIDragTerrainCardOnCells(card, unitCells, isEnemyCard))
                    {
                        yield return Helper.Delay(.1f);
                        continue;
                    }
                }
                else
                {
                    if (AIDragTerrainCardOnCells(card, unitCells, isEnemyCard) || AIDragUnitCardOnCell(card,
                            isTargetEnemy ? enemyCells : allyCells, isTargetEnemy, isEnemyCard))
                    {
                        yield return Helper.Delay(.1f);
                        continue;
                    }
                }

                yield return Helper.Delay(.1f);
            }
        }

        [Obsolete]
        private bool AIDragUnitCardOnCell(BattleCard card, List<BattleCell> unitCells, bool isTargetEnemy,
            bool isEnemyCard)
        {
            if (Logger.EnableVerboseLogs) print(">AIDragUnitCardOnCell");
            var aiTags = card.cardConfig.cardInfo.unitShard.aiTags;
            if (aiTags.Contains(RuneShardAITag.ApplyOnGroup))
            {
                var cellData = new Dictionary<int, List<BattleCell>>();
                foreach (var oneCell in unitCells)
                {
                    var aroundUnits = oneCell.GetSurroundingUnits();
                    var isValidGroup = aroundUnits.Count(x => (!isEnemyCard && x.isEnemy == !isTargetEnemy) ||
                                                              (isEnemyCard && x.isEnemy == isTargetEnemy)) == 0;
                    var groupCount = isValidGroup ? aroundUnits.Count() : 0;
                    if (!cellData.ContainsKey(groupCount)) cellData.Add(groupCount, new List<BattleCell>());
                    var cellDataValue = cellData[groupCount];
                    cellDataValue.Add(oneCell);
                    if (Logger.EnableVerboseLogs) print(">ApplyOnGroup");
                }

                var keys = cellData.Keys.ToList();
                keys.Sort();
                keys.Reverse();

                foreach (var key in keys)
                {
                    if (CheckDragOnCells(card, cellData[key], isEnemyCard: isEnemyCard)) return true;
                }
            }

            if (Logger.EnableVerboseLogs) print(">PlaceRandomOnUnit");
            return CheckDragOnCells(card, unitCells, isEnemyCard: isEnemyCard);
        }

        [Obsolete]
        private bool AIDragTerrainCardOnCells(BattleCard card, List<BattleCell> unitCells, bool isEnemyCard)
        {
            var aiTags = card.cardConfig.cardInfo.terrainShard.aiTags;
            var allyCells = unitCells.Where(x => x.Unit.isEnemy == isEnemyCard).ToList();
            var enemyCells = unitCells.Where(x => x.Unit.isEnemy != isEnemyCard).ToList();
            var isTargetEnemies = new List<bool>();
            var cardElement = ElementType.None;
            if (Logger.EnableVerboseLogs) print(">AIDragTerrainCardOnCells");


            if (aiTags.Contains(RuneShardAITag.Ally))
            {
                isTargetEnemies.Add(false);
                if (Logger.EnableVerboseLogs) print(">Ally");
            }

            if (aiTags.Contains(RuneShardAITag.Enemy))
            {
                isTargetEnemies.Add(true);
                if (Logger.EnableVerboseLogs) print(">Enemy");
            }

            if (aiTags.Contains(RuneShardAITag.Earth) || aiTags.Contains(RuneShardAITag.Water) ||
                aiTags.Contains(RuneShardAITag.Fire) || aiTags.Contains(RuneShardAITag.Wind))
            {
                isTargetEnemies.AddRange(new[] { false, true });

                if (aiTags.Contains(RuneShardAITag.Earth)) cardElement = ElementType.Earth;
                if (aiTags.Contains(RuneShardAITag.Water)) cardElement = ElementType.Water;
                if (aiTags.Contains(RuneShardAITag.Fire)) cardElement = ElementType.Fire;
                if (aiTags.Contains(RuneShardAITag.Wind)) cardElement = ElementType.Wind;

                if (Logger.EnableVerboseLogs) print($">apply base on element {cardElement}");
            }

            var exceptCellElements = new List<ElementType>();
            if (aiTags.Contains(RuneShardAITag.ApplyExceptWater))
            {
                exceptCellElements.Add(ElementType.Water);
                if (Logger.EnableVerboseLogs) print($">ApplyExceptWater");
            }


            foreach (var isTargetEnemy in isTargetEnemies)
            {
                var cells = isTargetEnemy ? enemyCells : allyCells;
                var acceptedElements = Common.GetRelateElements(cardElement, isTargetEnemy);

                if (aiTags.Contains(RuneShardAITag.ApplyOnGroup))
                {
                    if (CheckDragGroupUnitOnCells(card, isTargetEnemy, cells, cardElement, acceptedElements,
                            exceptCellElements, isEnemyCard)) return true;
                }
                else
                {
                    while (cells.Count > 0)
                    {
                        var unitCell = cells[Common.random.Next(cells.Count)];
                        cells.Remove(unitCell);
                        if (Logger.EnableVerboseLogs) print(
                            $"{isTargetEnemy} {unitCell.Unit.Element} {cardElement} {(acceptedElements.Count > 0 ? acceptedElements[0] : "")}");
                        if (CheckDragUnitOnCells(card, isTargetEnemy, unitCell, cardElement, acceptedElements,
                                exceptCellElements, isEnemyCard)) return true;
                    }
                }
            }

            if (!aiTags.Contains(RuneShardAITag.ForceApplySafeCell)) return false;
            var safeCells = battleCells.Where(x =>
                x.IsAvailableCell(Mode is GameMode.Simulation) && x.GetSurroundingUnits().Count == 0).ToList();
            return CheckDragOnCells(card, safeCells, exceptCellElements, isEnemyCard: isEnemyCard);
        }

        [Obsolete]
        private bool CheckDragGroupUnitOnCells(
            BattleCard card,
            bool isTargetEnemy,
            List<BattleCell> cells,
            ElementType cardElement,
            List<ElementType> acceptedElements,
            List<ElementType> exceptCellElements = null,
            bool isEnemyCard = false)
        {
            var exceptElements = exceptCellElements ?? new List<ElementType>();
            exceptElements.Add(cardElement);
            if (Logger.EnableVerboseLogs) print(">GroupUnit");

            var cellData = new Dictionary<int, List<BattleCell>>();
            foreach (var unitCell in cells)
            {
                if (cardElement != ElementType.None && !acceptedElements.Contains(unitCell.Unit.Element)) continue;
                var aroundCells = unitCell.GetSurroundingCells()
                    .Where(x => x.IsAvailableCell(Mode is GameMode.Simulation)).ToList();
                if (aroundCells.Count == 0) continue;

                //gen dic about cell with it units around
                foreach (var oneCell in aroundCells)
                {
                    var aroundUnits = oneCell.GetSurroundingUnits();
                    var isValidGroup = aroundUnits.Count(x => (!isEnemyCard && x.isEnemy == !isTargetEnemy) ||
                                                              (isEnemyCard && x.isEnemy == isTargetEnemy)) == 0;
                    var groupCount = isValidGroup ? aroundUnits.Count() : 0;
                    if (!cellData.ContainsKey(groupCount)) cellData.Add(groupCount, new List<BattleCell>());
                    var cellDataValue = cellData[groupCount];
                    cellDataValue.Add(oneCell);
                }
            }

            var keys = cellData.Keys.ToList();
            keys.Sort();
            keys.Reverse();

            var aiTags = card.cardConfig.cardInfo.terrainShard.aiTags;
            foreach (var key in keys)
            {
                var priorityCells = new List<BattleCell>();
                if (aiTags.Contains(RuneShardAITag.ApplyEarthFirst))
                {
                    if (Logger.EnableVerboseLogs) print(">ApplyEarthFirst");
                    priorityCells.AddRange(cellData[key].Where(x => x.Element == ElementType.Earth));
                }
                else if (aiTags.Contains(RuneShardAITag.ApplyWindFirst))
                {
                    if (Logger.EnableVerboseLogs) print(">ApplyWindFirst");
                    priorityCells.AddRange(cellData[key].Where(x => x.Element == ElementType.Wind));
                }

                if (priorityCells.Count > 0)
                {
                    if (CheckDragOnCells(card, priorityCells, exceptElements, isEnemyCard: isEnemyCard)) return true;

                    if (Logger.EnableVerboseLogs) print(">Remain cells");
                    var remainCells = cellData[key].Where(x => !priorityCells.Contains(x)).ToList();
                    if (CheckDragOnCells(card, remainCells, exceptElements, isEnemyCard: isEnemyCard)) return true;
                }
                else
                {
                    if (Logger.EnableVerboseLogs) print(">Other");
                    if (CheckDragOnCells(card, cellData[key], exceptElements, isEnemyCard: isEnemyCard)) return true;
                }
            }

            return false;
        }

        [Obsolete]
        private bool CheckDragUnitOnCells(BattleCard card, bool isTargetEnemy, BattleCell unitCell,
            ElementType cardElement, List<ElementType> acceptedElements, List<ElementType> exceptCellElements = null,
            bool isEnemyCard = false)
        {
            if (Logger.EnableVerboseLogs) print(">CheckDragUnitOnCells");
            if (cardElement != ElementType.None && !acceptedElements.Contains(unitCell.Unit.Element)) return false;

            var aroundCells = unitCell.GetSurroundingCells().Where(x => x.IsAvailableCell(Mode is GameMode.Simulation))
                .ToList();
            if (aroundCells.Count == 0) return false;

            var exceptElements = exceptCellElements ?? new List<ElementType>();
            exceptElements.Add(cardElement);

            if (cardElement == ElementType.None)
            {
                if (Logger.EnableVerboseLogs) print(">Card element: none");
                return CheckDragOnCells(card, aroundCells, exceptElements, isEnemyCard: isEnemyCard);
            }

            //default is apply attack card => apply on support of enemy and conflict of ally
            //if apply support card => apply on conflict of enemy and support of ally
            var aiTags = card.cardConfig.cardInfo.terrainShard.aiTags;
            var isApplySupportCard = aiTags.Contains(RuneShardAITag.ApplySupportCard);
            List<BattleCell> selectedCells;
            if (isTargetEnemy)
            {
                if (Logger.EnableVerboseLogs) print(">support card>enemy");
                //isApplySupportCard => get conflict elements else get support elements
                var selectedElements = Common.GetRelateUnitElements(unitCell.Unit.Element, isApplySupportCard);
                selectedCells = aroundCells.Where(x => selectedElements.Contains(x.Element)).ToList();
            }
            else
            {
                if (Logger.EnableVerboseLogs) print(">support card>unit");
                //isApplySupportCard => get support elements else get conflict elements
                var selectedElements = Common.GetRelateUnitElements(unitCell.Unit.Element, !isApplySupportCard);
                selectedCells = aroundCells.Where(x => selectedElements.Contains(x.Element)).ToList();
            }

            var remainCells = aroundCells.Where(x => !selectedCells.Contains(x)).ToList();
            selectedCells.AddRange(remainCells);
            return CheckDragOnCells(card, selectedCells, exceptElements, isRandomCheck: false,
                isEnemyCard: isEnemyCard);
        }

        [Obsolete]
        private bool CheckDragOnCells(BattleCard card, List<BattleCell> cells,
            List<ElementType> exceptCellElements = null, bool isRandomCheck = true, bool isEnemyCard = false)
        {
            if (Logger.EnableVerboseLogs) print(">CheckDragOnCells");
            while (cells.Count > 0)
            {
                var cell = isRandomCheck ? cells[Common.random.Next(cells.Count)] : cells[0];
                cells.Remove(cell);

                if (exceptCellElements is not null && exceptCellElements.Contains(cell.Element)) continue;

                if (!CanPlaceOnCell(card, cell, isEnemyCard)) continue;

                if (isEnemyCard)
                {
                    _gamePlacedCard.Add(new RSCardVersusData()
                    {
                        cardId = card.cardId,
                        isUnitShard = cell.HasValidUnitNotSubUnit,
                        createdTime = DateTime.Now.ToString("yyyyMMddHHmmss"),
                        // displayTime = gameHID.textTimer.text,
                        displayTime = GameHud.GetCountdownTime(),
                        location = cell.location,
                        isCardPlacedByAI = true,
                        isEnemyCard = isEnemyCard,
                    });
                }
                else
                {
                    _lastClosestCell = cell;
                    OnCardEndDrag(card, Vector3.zero);
                }

                return true;
            }

            return false;
        }
    }
}