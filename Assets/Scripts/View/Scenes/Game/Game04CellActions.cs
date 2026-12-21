using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using UnityEngine;

namespace Game
{
    public partial

    class Game01
    {
        private IEnumerator ProcessTerrainCard(BattleCard card, BattleCell cell, bool shouldRelay = true)
        {
            ActionLogger.Info(
                $"[RUNE_APPLIED] {card.cardConfig.cardInfo.terrainShard.id} on {cell.location.ToString()}");
            if (!card.isEnemyCard) UseRuneShard(card.cardConfig.cardInfo.terrainShard.id, false);
            switch (card.cardConfig.cardInfo.terrainShard.id)
            {
                case "HC-01":
                case "HC-02":
                case "HC-03":
                case "HC-04":
                case "HC-05":
                case "HC-06":
                case "HC-07":
                case "HC-08":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    var transformData = new Dictionary<string, string>()
                    {
                        { "HC-01", "H-02" },
                        { "HC-02", "H-03" },
                        { "HC-03", "H-12" },
                        { "HC-04", "H-13" },
                        { "HC-05", "H-10" },
                        { "HC-06", "H-11" },
                        { "HC-07", "H-06" },
                        { "HC-08", "H-07" },
                    };

                    var cellId = transformData[card.cardConfig.cardInfo.terrainShard.id];
                    yield return TransformCell(cell, cellId);
                    break;
                }
                case "HC-09":
                {
                    // Ngăn chặn lá bài Rune thay đổi Địa hình của ô mục tiêu này 01 lần.
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location);

                    yield return cell.PreventCardCasting(card.cardConfig.cardInfo.terrainShard.pA);
                    break;
                }
                case "HC-10":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location);

                    yield return cell.Lock();
                    break;
                }
                case "HC-11":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location);

                    yield return cell.Lock();
                    break;
                }
                case "HC-12":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location);
                    cell.LevelUp(shouldRelay);
                    yield return Helper.Delay(0.5f);

                    break;
                }
                case "HC-13":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location);

                    yield return SummonSpirit(cell, card);
                    break;
                }
                case "HC-14":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    var list = cell.GetSurroundingCells().Where(x =>
                        x.Info.element != cell.Info.element &&
                        !x.HasValidUnit &&
                        x.Info.id != "H-01"
                    ).ToList();
                    if (list.Count == 0)
                    {
                        yield break;
                    }

                    var temp = list[Common.random.Next(0, list.Count)];
                    var cellId = temp.Info.id;

                    yield return TransformCell(cell, cellId);
                    break;
                }
                case "HC-15":
                case "HC-16":
                case "HC-17":
                case "HC-18":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    var cardData = new Dictionary<string, ElementType>()
                    {
                        { "HC-16", ElementType.Earth },
                        { "HC-15", ElementType.Water },
                        { "HC-17", ElementType.Fire },
                        { "HC-18", ElementType.Wind },
                    };

                    var transformData = new Dictionary<ElementType, List<string>>()
                    {
                        { ElementType.Earth, new List<string>() { "H-02", "H-03" } },
                        { ElementType.Water, new List<string>() { "H-06", "H-07" } },
                        { ElementType.Fire, new List<string>() { "H-10", "H-11" } },
                        { ElementType.Wind, new List<string>() { "H-12", "H-13" } }
                    };

                    var element = cardData[card.cardConfig.cardInfo.terrainShard.id];
                    var cellIds = transformData[element];
                    var cellId = cellIds[Common.random.Next(0, cellIds.Count)];

                    yield return TransformCell(cell, cellId);
                    break;
                }
                case "HC-20":{

  if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    var cardData = new Dictionary<string, string>()
                    {
                        { "HC-20", "H-02" },
                    };


                    var cellId = cardData[card.cardConfig.cardInfo.terrainShard.id];

                    BattleCell randomCell = null;
                    var transformedCell = Common.cellInfoData.cells.First(item => item.id == cellId);
                    var list = cell.GetSurroundingCells().Where(x =>
                    {
                        return x.Info.element != transformedCell.element && x.IsAvailable;
                    }).ToList();
                    if (list.Count > 0)
                    {
                        var index = Common.random.Next(list.Count);
                        randomCell = list[index];
                    }
                    cell.ClearCellCachedData();
                    cell.Transform(ElementType.Earth);
                    cell.Validate();
                    yield return Helper.Delay(0.8f);

                   if (randomCell != null){
                     randomCell.ClearCellCachedData();
                     randomCell.Transform(ElementType.Earth);
                     randomCell.Validate();
                   }
                    break;
                }
                case "HC-19":
                case "HC-21":
                case "HC-22":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    var cardData = new Dictionary<string, string>()
                    {
                        { "HC-19", "H-10" },
                        { "HC-21", "H-06" },
                        { "HC-22", "H-12" },
                    };


                    var cellId = cardData[card.cardConfig.cardInfo.terrainShard.id];

                    BattleCell randomCell = null;
                    var transformedCell = Common.cellInfoData.cells.First(item => item.id == cellId);
                    var list = cell.GetSurroundingCells().Where(x =>
                    {
                        return x.Info.element != transformedCell.element && x.IsAvailable;
                    }).ToList();
                    if (list.Count > 0)
                    {
                        var index = Common.random.Next(list.Count);
                        randomCell = list[index];
                    }

                    yield return TransformCell(cell, cellId);
                    if (randomCell != null) yield return TransformCell(randomCell, cellId);


                    break;
                }
                case "HC-23":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location);
                    yield return cell.ApplyThunderRod(true, card);
                    break;
                }
                case "HC-24":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    yield return ProcessFatMan(cell, card, shouldRelay);
                    break;
                }
                case "HC-25":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyWolfTotem(true, card);
                    break;
                }
                case "HC-28":
                case "HC-56":
                {
                    // Tăng gấp đôi hiệu ứng của ô Địa hình chỉ định trong *(pA)* lượt.
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location);

                    var applyTurn = card.cardConfig.cardInfo.terrainShard.pA;
                    cell.ApplyDoubleEffect(applyTurn);
                    yield return Helper.Delay(0.75f);

                    break;
                }
                case "HC-54":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    var target = new List<int>() { 1, 3, 5, 7, 9, 11 };
                    var surroundingCells = BattleCell.GetAOECells(cell.location, target, battleCells);
                    var acceptedCells = surroundingCells
                        .Where(x => x.Value.HasValidUnit
                                    && x.Value.Unit.UnitConfig.unitInfo.element == cell.Info.element)
                        .ToList();

                    if (acceptedCells.Count == 0)
                    {
                        yield break;
                    }

                    var acceptedCell = acceptedCells[Common.random.Next(acceptedCells.Count)].Value;
                    LogUnitTeleport(cell, acceptedCell.Unit, cell, false);
                    
                    yield return Teleport(acceptedCell.Unit, cell);
                    if(cell.Unit.HasLink)
                    {
                        cell.Unit.ValidateLinks();
                    }   
                    yield return Helper.Delay(0.25f);
                    break;
                }
                // BETA version
                case "HC-26":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyVirginIdol(true, card);
                    break;
                }
                case "HC-27":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyWatchTower(true, card);
                    break;
                }
                case "HC-29":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (!shouldRelay) break;
                    // Hồi phục (pA)% MaxHP của tất cả các Unit đứng xung quanh 
                    // mà có cùng hệ tứ hành với ô Địa hình mục tiêu.
                    GameObject prefabFX =GameResources.Instance.GetFxPrefab(GameResourceFx.EmbraceFX);
                 
                    StartCoroutine(cell.ShowGameObjectFx(prefabFX));
                    var validSurroundingUnits = cell.GetSurroundingUnits()
                        .Where(item => item.Element == cell.Element);
                    foreach (var item in validSurroundingUnits)
                    {
                        var hpValue = item.MaxHp * card.cardConfig.cardInfo.terrainShard.pA / 100;
                        yield return item.Recover(hpValue);
                    }

                    break;
                }
                case "HC-30":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (!shouldRelay) break;
                    // Tấn công (pA)% MaxHP của tất cả các Unit đứng xung quanh mà
                    // có cùng hệ tứ hành với ô Địa hình mục tiêu.
                    var validSurroundingUnits = cell.GetSurroundingUnits()
                        .Where(item => item.Element == cell.Element);
                    // var reasonsByElements = new Dictionary<ElementType, DamageReason>()
                    // {
                    //     { ElementType.Fire, DamageReason.FireDamage },
                    //     { ElementType.Water, DamageReason.WaterTerrain },
                    //     { ElementType.Wind, DamageReason.WindDamage }
                    // };
                    foreach (var item in validSurroundingUnits)
                    {
                        var dmgValue = card.cardConfig.cardInfo.terrainShard.pA;
                        yield return item.Damage(dmgValue, null, DamageReason.WhirlwindFX);
                       // yield return item.Damage(dmgValue, null, reasonsByElements.GetValueOrDefault(cell.Element));
                    }

                    break;
                }
                case "HC-57":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyVoodooDoll(true, card);
                    break;
                }
                case "HC-58":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyFireDjinn(true, card);
                    break;
                }
                case "HC-59":
                {
                    yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;

                    // Biến đổi ô Địa hình mục tiêu và 
                    // một ô Địa hình ngẫu nhiên sát cạnh thành Đồng bằng (@Plains)
                    var validCells = cell.GetSurroundingCells().FindAll(item => item.IsAvailable);
                    var validCell = validCells.ElementAtOrDefault(Common.random.Next(validCells.Count));

                    cell.Transform(ElementType.None);

                    yield return Helper.Delay(0.2f);

                    if (validCell != null)
                    {
                        LogCellTransform(validCell.location, "H-01");
                        validCell.Transform(ElementType.None);
                    }

                    cell.Validate();
                    validCell?.Validate();
                    break;
                }
                case "HC-60":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    // Hoán đổi ngẫu nhiên vị trí của tất cả các ô Địa hình trong AOE.
                    // AOE: 0, 1, 3, 5, 7, 9, 11
                    var validSurroundingCells = BattleCell.GetAOECells(
                            cell.location, new List<int> { 0, 1, 3, 5, 7, 9, 11 }, battleCells)
                        .Values.Where(item => item.location == cell.location || item.IsAvailable);
                    // Log valid cell id
                    var currentCells = validSurroundingCells.ToList();
                    // Remove rune on triggered cell
                    var triggeredCellIndex = currentCells.FindIndex(x => x.location == cell.location);
                    if (triggeredCellIndex > -1) currentCells[triggeredCellIndex].Rune = null;

                    var shuffledCells = Common.Shuffle(currentCells);
                    yield return Swap(currentCells, shuffledCells, shouldRelay: true, triggeredCell: cell);
                    break;
                }
                case "HC-61":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (!shouldRelay) break;

                    // Biến đổi ô mục tiêu thành Địa hình Lv.1 thuận với Unit đứng sát cạnh. 
                    // Nếu có nhiều hơn một Unit, chọn một Unit ngẫu nhiên. 
                    // Nếu không có Unit nào thì không có gì xảy ra.
                    var validUnits = cell.GetSurroundingUnits();
                    if (validUnits.Count < 1) yield break;
                    var validUnit = validUnits.ElementAtOrDefault(Common.random.Next(validUnits.Count));
                    if (validUnit == null) yield break;

                    Logger.Info("HC-61", $"Transform to cell lv1 with element = {validUnit.Element.ToString()}");

                    cell.Transform(validUnit.Element);
                    cell.Validate();
                    break;
                }
                case "HC-62":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;

                    // Biến đổi ô mục tiêu thành Địa hình Lv.1 thuận với Unit đứng sát cạnh. 
                    // Nếu có nhiều hơn một Unit, chọn một Unit ngẫu nhiên. 
                    // Nếu không có Unit nào thì không có gì xảy ra.
                    var validUnits = cell.GetSurroundingUnits();
                    if (validUnits.Count < 1) yield break;
                    var validUnit = validUnits.ElementAtOrDefault(Common.random.Next(validUnits.Count));
                    if (validUnit == null) yield break;
                    var conflictedElement = Common.GetRelateUnitElements(validUnit.Element, true).First();

                    Logger.Info("HC-62", $"Transform to cell lv1 with element = {conflictedElement.ToString()}");

                    cell.Transform(conflictedElement);
                    cell.Validate();
                    break;
                }
                case "HC-63":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);

                    yield return cell.ApplyHellFetish(true, card);
                    break;
                }
                case "HC-64":
                case "HC-65":
                case "HC-66":
                case "HC-67":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);

                    if (!shouldRelay) break;
                    yield return SpawnTroop(cell, card, true);
                    break;
                }
                case "HC-68":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    //trigger bomb in effect of action Phase (Like nebula or fatman)
                    yield return cell.ApplyWaterMine(true, card);
                    break;
                }
                case "HC-69":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyDevaStatue(true, card);
                    break;
                }
                case "HC-70":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyTrident(true, card);
                    break;
                }
                case "HC-71":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyBlackIron(true, card);
                    break;
                }
                case "HC-72":
                {

                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (!shouldRelay) break;

                    var surroundingCells = cell.GetSurroundingCells(excludeElements: new List<ElementType>() {cell.Element});
                    var elementCurrentCell = cell.Element;
                    var cellsWithDifferentElement = surroundingCells.FindAll(i => !i.HasSpawnedObject && !i.HasValidUnit);
                    
                    if (cellsWithDifferentElement.Any())
                    {
                        /*29/02/2024  Biến đổi một ô Địa hình sát cạnh ô Địa hình mục tiêu
(mà không cùng hệ) thành Địa hình Lv.1 cùng hệ với ô Địa hình mục tiêu.*/
                        // var selectedCell = Common.PickFromList(cellsWithDifferentElement.ToList());
                        // selectedCell.Transform(elementCurrentCell, 1);
                        // cell.Validate();

                        // (Update 24/06/10) Biến đổi (pA) ô Địa hình sát cạnh ô Địa hình mục tiêu (mà không cùng hệ)
                        // thành Địa hình Lv.1 cùng hệ và cùng Level với ô Địa hình mục tiêu.
                        var cellLevel = cell.Info.level;
                        var selectedCells = Common.GetSampleFromList(cellsWithDifferentElement, card.cardConfig.cardInfo.terrainShard.pA);
                        
                        foreach (var selectedCell in selectedCells)
                        {
                            selectedCell.Transform(elementCurrentCell, cellLevel);
                            selectedCell.Validate();
                        }
                    }
                    break;
                }
                case "HC-73":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyBearTrap(true, card);
                    break;
                }
                case "HC-74":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    if (shouldRelay)
                        LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                    yield return cell.ApplyAntenna(true, card);
                    break;
                }
                case "HC-75":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    // Biến đổi ô Địa hình mục tiêu thành @Plains, và tối đa (pA) ô Địa hình (ngẫu nhiên)
                    // liền kề xung quanh thành @Lv.2 Mountains.
                    var validCells = cell.GetSurroundingCells().FindAll(item => item.IsAvailable);
                    var selectedCells = Common.GetSampleFromList(validCells, card.cardConfig.cardInfo.terrainShard.pA);
                    
                    cell.Transform(ElementType.None);
                    yield return Helper.Delay(0.2f);
                    
                    foreach (var selectedCell in selectedCells)
                    {
                        selectedCell.Transform(ElementType.Earth, 2);
                        selectedCell.Validate();
                        yield return Helper.Delay(0.2f);
                    }
                    break;
                }
                case "HC-76":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                  //Biến đổi ô Địa hình mục tiêu thành @Plains, và tối đa (pA) ô Địa hình (ngẫu nhiên)
                  //liền kề xung quanh thành @Lv.2 Waters.
                  var validCells = cell.GetSurroundingCells().FindAll(item => item.IsAvailable);
                  var selectedCells = Common.GetSampleFromList(validCells, card.cardConfig.cardInfo.terrainShard.pA);
                    
                  cell.Transform(ElementType.None);
                  yield return Helper.Delay(0.2f);
                    
                  foreach (var selectedCell in selectedCells)
                  {
                      selectedCell.Transform(ElementType.Water, 2);
                      selectedCell.Validate();
                      yield return Helper.Delay(0.2f);
                  }
                  break;
                }

                case "HC-77":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    // Biến đổi ô Địa hình mục tiêu thành @Plains, và tối đa (pA) ô Địa hình (ngẫu nhiên)
                    // liền kề xung quanh thành @Lv.2 Forest.
                    var validCells = cell.GetSurroundingCells().FindAll(item => item.IsAvailable);
                    var selectedCells = Common.GetSampleFromList(validCells, card.cardConfig.cardInfo.terrainShard.pA);
                    
                    cell.Transform(ElementType.None);
                    yield return Helper.Delay(0.2f);
                    
                    foreach (var selectedCell in selectedCells)
                    {
                        selectedCell.Transform(ElementType.Wind, 2);
                        selectedCell.Validate();
                        yield return Helper.Delay(0.2f);
                    }
                    break;
                }

                case "HC-78":
                {
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    // Biến đổi ô Địa hình mục tiêu thành @Plains, và tối đa (pA) ô Địa hình (ngẫu nhiên)
                    // liền kề xung quanh thành @Lv.2 Lava.
                    var validCells = cell.GetSurroundingCells().FindAll(item => item.IsAvailable);
                    var selectedCells = Common.GetSampleFromList(validCells, card.cardConfig.cardInfo.terrainShard.pA);
                    
                    cell.Transform(ElementType.None);
                    yield return Helper.Delay(0.2f);
                    
                    foreach (var selectedCell in selectedCells)
                    {
                        selectedCell.Transform(ElementType.Fire, 2);
                        selectedCell.Validate();
                        yield return Helper.Delay(0.2f);
                    }
                    break;
                }

                case "HC-79":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                        //Gây câm lặng lên mọi Unit liền kề
                        var validUnits = cell.GetSurroundingUnits();
                        int turnEffect = card.cardConfig.cardInfo.terrainShard.pA;
                        GameObject prefabFX = GameResources.Instance.GetFxPrefab(GameResourceFx.Pandemic);
                        StartCoroutine(cell.ShowGameObjectFx(prefabFX,layerName:"RuneB2",sortingOrder:"10"));
                        if(!shouldRelay) yield break;
                        yield return Helper.Delay(0.2f); 
                        foreach (var unit in validUnits)
                        {
                            yield return unit.ApplyStatusFx(UnitStatusFXs.Silence, turnEffect, null);
                            yield return Helper.Delay(0.2f);
                        }
                        break;
                    }
                case "HC-80":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);

                        if (!shouldRelay) break;
                        yield return SpawnTroop(cell, card, true);
                        break;
                    }
                case "HC-81":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                        if (!shouldRelay) break;
                        var validSurroundingCells = BattleCell.GetAOECells(
                                cell.location, new List<int> { 0, 1, 3, 5, 7, 9, 11 }, battleCells)
                            .Values.Where(item => item.location == cell.location || item.IsAvailable);
                        // Log valid cell id
                        var currentCells = validSurroundingCells.Where(c=>c.Info.level==1);
                        yield return Helper.Delay(0.2f);
                        foreach (var aoecell in currentCells)
                        {
                            aoecell.LevelUp();
                            yield return Helper.Delay(0.2f);
                        }
                        break;
                    }
                case "HC-82":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);

                        if (!shouldRelay) break;
                        yield return SpawnTroop(cell, card, true);
                        break;
                    }
                case "HC-83":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);

                        if (!shouldRelay) break;
                        yield return SpawnTroop(cell, card, true);
                        break;
                    }
                case "HC-84":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);

                        if (!shouldRelay) break;
                        yield return SpawnTroop(cell, card, true);
                        break;
                    }
                case "HC-85":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);

                        if (!shouldRelay) break;
                        yield return SpawnTroop(cell, card, true);
                        break;
                    }
                case "HC-86":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                        yield return cell.ApplyDarkEffigy(true, card);
                        break;
                    }
                case "HC-87":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                        yield return cell.ApplyTerrainBot(true, card);
                        break;
                    }
                case "HC-88":
                    {
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        if (shouldRelay)
                            LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);
                        if (!shouldRelay) break;
                        // Tấn công (pA) damage của tất cả các Unit đứng xung quanh mà
                        // có cùng hệ tứ hành với ô Địa hình mục tiêu.
                        var validSurroundingUnits = cell.GetSurroundingUnits()
                            .Where(item => item.Element == cell.Element);
                        foreach (var item in validSurroundingUnits)
                        {
                            var dmgValue = card.cardConfig.cardInfo.terrainShard.pA;
                            yield return item.Damage(dmgValue, null, DamageReason.WhirlwindFX);
                        }

                        break;
                    }

            }
        }

        private string GetSubUnitId(string shardId)
        {
            var subUnitIdByTerrainShardId = new Dictionary<string, string>()
            {
                { "HC-64", "T-01" },
                { "HC-65", "T-02" },
                { "HC-66", "T-03" },
                { "HC-67", "T-04" },
                { "HC-80", "T-05" },
                { "HC-83", "T-06" },
                { "HC-85", "T-07" },
                { "HC-84", "T-08" },
                { "HC-82", "T-09" }
            };
            return Common.GetValueOrDefault(subUnitIdByTerrainShardId, shardId);
        }

        public IEnumerator SpawnTroop(BattleCell cell,
            string id,
            bool isEnemyProps = false,
            bool FxSummon=false,
            bool shouldRelay = true)
        {
            var element = cell.Element;
            BattleUnit subUnit = null;
            List<GameObject> subUnitFxs = null;
            var clientId = isEnemyProps ? EnemyDefaultClientId : MyDefaultClientId;
            if (shouldRelay) LogSpawnTroop(cell, id, isEnemyProps,FxSummon);

            if (Helper.config.EXCEPTION_SHOW_UNIT_ON_CELL.Contains(id) && FxSummon) //Only rune process FX by skill summmon, not use rune
            {
                cell.slotHighLight.SetFxLayerOrderInGame(cell.LayerName);
                yield return cell.slotHighLight.ProcessSelectSlotHighLight(0.8f);
            }
           
            
            
            switch (id)
            {
                // +5 ATK nếu xuất trận trên ô Địa hình Lửa
                case "T-01":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Fire;
                        subUnit.ATK += subUnit.HasSubUnitElementalBonus ? 5 : 0;
                        break;
                    }
                // +5 SPD nếu xuất trận trên ô Địa hình Gió
                case "T-02":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Wind;
                        subUnit.SPD += subUnit.HasSubUnitElementalBonus ? 5 : 0;
                        break;
                    }
                // +20 MaxHP nếu xuất trận trên ô Địa hình Đất
                case "T-03":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Earth;
                        subUnit.HP += subUnit.HasSubUnitElementalBonus ? 20 : 0;
                        subUnit.LiveHP = subUnit.HP;
                        break;
                    }
                // Hồi phục 15% MaxHP bản thân mỗi lượt nếu xuất trận trên ô Địa hình Nước
                case "T-04":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Water;
                        break;
                    }

                case "T-05":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Water;
                        subUnit.ATK += subUnit.HasSubUnitElementalBonus ? 5 : 0;
                        break;
                    }
                case "T-06":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Fire;
                        subUnit.HP += subUnit.HasSubUnitElementalBonus ? 5 : 0;
                        subUnit.LiveHP = subUnit.HP;
                        break;
                    }
                case "T-07":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Wind;
                        subUnit.HP += subUnit.HasSubUnitElementalBonus ? 5 : 0;
                        subUnit.LiveHP = subUnit.HP;
                        break;
                    }
                case "T-08":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Earth;
                        subUnit.HP += subUnit.HasSubUnitElementalBonus ?5 : 0;
                        subUnit.LiveHP = subUnit.HP;
                        break;
                    }
                case "T-09":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        subUnit.HasSubUnitElementalBonus = element == ElementType.Water;
                        subUnit.HP += subUnit.HasSubUnitElementalBonus ? 5 : 0;
                        subUnit.LiveHP = subUnit.HP;
                        break;
                    }
                case "T-10":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        break;
                    }
                case "T-11":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        break;
                    }
                case "T-12":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        break;
                    }
                case "T-13":
                    {
                        subUnit = InitBattleUnit(new InitUnitData
                        {
                            isEnemy = isEnemyProps,
                            unitId = id,
                            privateId = id
                        }, clientId: clientId);
                        break;
                    }
            }
            if (subUnit == null) yield break;

            subUnit.IsSubUnit = true;
            subUnit.HP += (int)GetBuffFloatValue(
                WaveDefenseBuff.AddAllSubUnit30MaxHp,
                subUnit.UnitConfig,
                subUnit.isEnemy,
                subUnit.IsSubUnit);
            subUnit.LiveHP = subUnit.HP;
            cell.Unit = subUnit;
            subUnit.CurrentCell = cell;
            units.Add(subUnit);
            ShowUnitOnCell(subUnit, cell,shouldRelay: shouldRelay);

            var cells = cell.GetSurroundingCells();
             foreach(var e in cells){
                if(e.VoodooDoll != null)
                {
                    e.VoodooDoll.Validate();
                }
             }

            yield return new WaitUntil(() => subUnit.SpineInitialized);
            yield return subUnit.SetSubUnitAction(UnitActionFx.Idle);
            yield return Helper.Delay(0.25f);

            if (shouldRelay) yield return subUnit.PhaseInitDefaultAction();
        }

        ///<summary>Cho xuất trận Sub unit tại ô Địa hình mục tiêu
        ///<para/> Khi ô Địa hình có Lính xuất trận, ô đó sẽ được coi như một ô Unit khi thả bài.
        ///</summary>
        public IEnumerator SpawnTroop(
            BattleCell cell,
            BattleCard card,
            bool shouldRelay = false
        )
        {
            string unitId = null;
            var canInit = true;
            unitId = GetSubUnitId(card.cardConfig.cardInfo.terrainShard.id);

            if (unitId == null) canInit = false;
            if (!canInit)
            {
                Logger.InvalidInfo("SpawnSubUnit", "Cannot init sub unit");
                yield break;
            }

            yield return SpawnTroop(cell, unitId, card.isEnemyCard, false,shouldRelay);
        }


        /// <summary>
        /// Triệu hồi spirit trên ô địa hình được chọn dựa trên rune tương ứng
        /// </summary>
        private IEnumerator SummonSpirit(BattleCell cell, BattleCard card)
        {
            var tempObj =
                Instantiate(battleSpirit.gameObject, cell.gameObject.transform.position, Quaternion.identity) as
                    GameObject;
            if (_containerTf != null) tempObj.transform.SetParent(_containerTf);
            tempObj.transform.localScale = Vector3.one;
            var objBattleSpirit = tempObj.GetComponentInChildren<BattleSpirit>();
            if (card.isEnemyCard) objBattleSpirit.Flip();
            objBattleSpirit.game01 = this;
            yield return objBattleSpirit.ApplyCard(card, cell);
        }

        /// <summary>
        /// Rải bom xuống ô Địa hình này, biến ô Địa hình thành @Plains, đồng thời gây sát thương (pA) DMG lên mỗi Unit liền kề.
        /// </summary>

        private IEnumerator ProcessFatMan(BattleCell cell, BattleCard card, bool isLog)
        {
            if (isLog) LogProcessCard(card, card.cardConfig.cardInfo.terrainShard.id, cell.location, true);


            Logger.Info("ProcessFatManCard", "Explodeeee");
            var aoeCells2 =
                BattleCell.GetAOECells(cell.location, new List<int>() { 0, 1, 3, 5, 7, 9, 11 }, battleCells);
            var blankCellInfo = Common.cellInfoData.cells.First(c => c.id == "H-01");
            var explodeObj = Common.duplicateObject(explodeEffect, parent: cell.transform);

            Common.SetSortingLayer(explodeObj, cell.LayerName, 10);
            SoundManager.Instance.PlaySfx(SfxClips.Bomb);
            yield return Helper.Delay(0.6f);
            StartCoroutine(ShakeCamera(0.5f, withStoneRain: false));

            cell.Info = blankCellInfo;
            var shouldWaitUntilAOEEnded = false;
            var damageUnits = new List<BattleUnit>();
            foreach (var item in aoeCells2.Values)
            {
                if (item.location == cell.location) continue;
                if (item.Unit == null)
                {
                    StartCoroutine(Common.initEffectSpine(damageDA, cell.transform, customPosition: item.transform));
                    StartCoroutine(Common.initEffectSpine(explodeDA, item.transform));
                    SoundManager.Instance.PlaySfx(SfxClips.WandererFireDamage);
                }
                else if (!item.Unit.IsDead)
                {
                    damageUnits.Add(item.Unit);
                    StartCoroutine(Common.initEffectSpine(explodeDA, item.transform));

                    if (isLog)
                        StartCoroutine(item.Unit.DamageBegin(card.cardConfig.cardInfo.terrainShard.pA, null,
                            damageReason: DamageReason.FireDamage));

                    shouldWaitUntilAOEEnded = true;
                }
            }

            if (!isLog) yield break;

            if (shouldWaitUntilAOEEnded) yield return Helper.Delay(0.2f);

            /*foreach (var item in damageUnits)
		{
			yield return item.DamageEnd();
		}*/
            for (int i = 0; i < damageUnits.Count; i++)
            {
                if (i == damageUnits.Count - 1)
                    yield return damageUnits[i].DamageEnd();
                else
                {
                    StartCoroutine(damageUnits[i].DamageEnd());
                    yield return Helper.Delay(0.2f);
                }
            }
        }


        /// <summary>
        /// Kích hoạt chuỗi tấn công của Rune Nebula (UC-12)
        /// </summary>
        private IEnumerator ProcessNebula(BattleCell cell, BattleCard card, bool isLog)
        {
            var MAIN_DELAY = 0.06f;
            var MULTIPLIER = 0.06f;
            var currentNotMainIndex = 0;
            var DEFAULT_DMG = 20;
            var ANIMATION_DELAY = 0.5f;
            var shouldWaitUntilAOEEnded = false;
            var damageUnits = new List<BattleUnit>();
            var aoeCells2 =
                BattleCell.GetAOECells(cell.location, new List<int>() { 0, 1, 3, 5, 7, 9, 11 }, battleCells);


            if (isLog) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
            if (isLog) yield return ToggleLightOnProcessingRune(cell);


            // Shuffle cells for random animation order
            var shuffledCells = Common.Shuffle(aoeCells2.Values.ToList());
            foreach (var item in shuffledCells)
            {
                // Increase not-main-cell counter
                if (item.location != cell.location)
                {
                    currentNotMainIndex++;
                }

                if (!item.HasValidUnit)
                {
                    Logger.Info("Process unit card/UC-12", "No unit");
                    StartCoroutine(Common.initEffectObject(
                        bladeRainEffect,
                        item.transform,
                        layerName: item.LayerName, delayDestroy: 5,
                        sortingOrder: "100",
                        initDelay: MAIN_DELAY + (currentNotMainIndex * MULTIPLIER)));
                    StartCoroutine(Helper.DelayCoroutine(
                        ANIMATION_DELAY + MAIN_DELAY + (currentNotMainIndex * MULTIPLIER),
                        () => { SoundManager.Instance.PlaySfx(SfxClips.Damage); }));
                }
                else
                {

                    // Otherwise, calculate dmg impact on unit
                    Logger.Info("Process unit card/UC-12", "Has unit");
                    damageUnits.Add(item.Unit);
                    // StartCoroutine(Common.initEffectSpine(explodeDA, item.transform));
                    StartCoroutine(Common.initEffectObject(
                        bladeRainEffect,
                        item.transform,
                        layerName: item.Unit.layerName, delayDestroy: 5,
                        sortingOrder: "100",
                        initDelay: item.location == cell.location
                            ? 0
                            : MAIN_DELAY + (currentNotMainIndex * MULTIPLIER)));

                    if (cell.location == item.location)
                    {
                        StartCoroutine(Helper.DelayCoroutine(ANIMATION_DELAY,
                            () => { StartCoroutine(ShakeCamera(0.75f, maxAmplitude: 5, withStoneRain: false)); }));
                    }

                    StartCoroutine(Helper.DelayCoroutine(item.location == cell.location
                            ? ANIMATION_DELAY
                            : ANIMATION_DELAY + MAIN_DELAY + (currentNotMainIndex * MULTIPLIER),
                        () =>
                        {
                            SoundManager.Instance.PlaySfx(SfxClips.Damage);
                            Debug.Log("khoa check in damage in Unit");
                            //if (isLog) StartCoroutine(item.Unit.Damage(DEFAULT_DMG, null));
                            if (isLog) StartCoroutine(item.Unit.DamageBegin(DEFAULT_DMG, null));
                        }));

                    shouldWaitUntilAOEEnded = true;
                }

            }

            SoundManager.Instance.PlaySfx(SfxClips.NebulaSword);

            if (!isLog) yield break;
            if (shouldWaitUntilAOEEnded) yield return Helper.Delay(1.5f);
            foreach (var item in damageUnits)
            {
                yield return item.DamageEnd();
            }
        }



        private IEnumerator Swap(
            List<BattleCell> prevCells,
            List<BattleCell> newCells,
            bool shouldRelay = false,
            BattleCell triggeredCell = null)
        {
            if (shouldRelay) LogSwap(prevCells, newCells, triggeredCell);

            for (var i = 0; i < prevCells.Count; i++)
            {
                ActionLogger.Info($"[SWAP] {prevCells[i].location.ToString()} -> {newCells[i].location.ToString()} ");
            }

            // Gathering cell data
            // Hide unit
            // Swap cell data
            // - Unit 
            // - Totem
            // - Cell config
            triggeredCell.Rune = null;
            var prevCellInfos = prevCells.Select(cell => cell.Info).ToList();
            var prevCellsData = prevCells.Select(cell => cell.ExportData()).ToList();

            foreach (var cell in prevCells)
            {
                StartCoroutine(Common.initEffectObject(teleportOutPrefab, cell.transform,
                    layerName: cell.LayerName.Replace("Cell", "Unit"), sortingOrder: "100"));
                StartCoroutine(cell.FadeToUnknown());
                yield return Helper.Delay(0.3f);
            }

            for (var i = 0; i < newCells.Count; i++)
            {
                var cell = newCells[i];
                cell.ImportData(prevCellsData[i]);

                StartCoroutine(Common.initEffectObject(teleportInPrefab, cell.transform,
                    layerName: cell.LayerName.Replace("Cell", "Unit"), sortingOrder: "100"));
                cell.Transform(prevCellInfos[i]);
                ShowUnitOnCell(cell.Unit, cell,forceSwap:true);
               
                cell.Unit?.ToggleStatusFxs(true);
                TeleportRune(cell.Rune, cell);
                yield return cell.FadeToKnown();
                yield return Helper.Delay(0.3f);
            }

            foreach (var cell in newCells)
            {
                cell.Unit?.ValidateLinks();
                cell.Validate();
            }

            yield return Helper.Delay(0.25f);

        }
    }
}