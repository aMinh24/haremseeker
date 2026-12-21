using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace Game
{
    public partial

    class Game01
    {
        private IEnumerator ProcessUnitCard(BattleCard card, BattleCell cell, bool shouldRelay = true)
        {
            if (!cell.HasValidUnitNotSubUnit) yield break;
            ActionLogger.Info($"[RUNE_APPLIED] {card.cardConfig.cardInfo.unitShard.id}");
            if (!card.isEnemyCard) UseRuneShard(card.cardConfig.cardInfo.unitShard.id);

            switch (card.cardConfig.cardInfo.unitShard.id)
            {
                case "UC-03":
                case "UC-04":
                case "UC-11":
                case "UC-14":
                case "UC-20":
                case "UC-21":
                case "UC-24":
                case "UC-26":
                case "UC-27":
                case "UC-29":
                case "UC-33":
                case "UC-41":
                case "UC-44":
                case "UC-81":
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    yield return ProcessRuneUnitShardFxOnCell(cell, card);
                    StartCoroutine(cell.Unit.ShowGameObjectFx(GameResources.Instance.GetFxPrefab(GameResourceFx.BuffAttackFx)));
                    

                    cell.Unit.ApplyingUnitShard = card.cardConfig.cardInfo.unitShard;
                    break;

                case "UC-01":
                    {
                        // Trao (pA) @Block cho Unit.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null, 20);
                        break;
                    }
                case "UC-02":
                    {
                        // Gây trạng thái @Poison ((pA) lượt) lên Unit mục tiêu và tất cả các Unit khác xung quanh mục tiêu đó (AOE).
                        // 	AOE: 0, 1, 3, 5, 7, 9, 11
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        if (!shouldRelay) break;
                        yield return ApplyAOEPoison(cell, card);
                        break;
                    }
                case "UC-05": // Star dial (trigger active skill 1)
                case "UC-07": // Moon dial (trigger active skill 2)
                case "UC-09": // Sun dial (trigger active skill 3)
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    cell.Unit.ApplyingUnitShard = card.cardConfig.cardInfo.unitShard;

                    if (!shouldRelay) break;
                    cell.Unit.ApplySkillRune(card);
                    yield return Helper.Delay(0.6f);
                    break;
                case "UC-06":
                    // Tăng một lượng HP bằng (pA)% HP hiện tại (không phải MaxHP) của Unit này. Số lượng HP vượt quá MaxHP vẫn sẽ được tính cho đến cuối Action phase.
                    // Trong giai đoạn Resolve của Action Phase, nếu HP vẫn vượt quá MaxHP, lượng HP thừa sẽ biến mất.
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    yield return cell.Unit.Recover(Common.round(cell.Unit.LiveHP * 0.5f), true);
                    break;

                case "UC-08":
                    //Hồi phục lượng HP bằng (pA)% Base MaxHP của Unit này.
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    if (!shouldRelay) break;
                    yield return cell.Unit.Recover(Common.round(cell.Unit.HP * 0.25f));
                    yield return Helper.Delay(1f);
                    break;
                case "UC-10":
                    // Gây trạng thái @Steel lên Unit. Hiệu lực đến cuối trận đấu.
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    yield return ProcessRuneUnitShardFxOnCell(cell, card);

                    if (!shouldRelay) break;
                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Steel, -1, null);
                    yield return Helper.Delay(0.3f);
                    break;
                case "UC-12":
                    // Tấn công AOE gây sát thương (pA) DMG cho mỗi Unit mục tiêu. AOE: 0, 1, 3, 5, 7, 9, 11
                    yield return ProcessNebula(cell, card, shouldRelay);
                    //yield return new WaitForSeconds(1f);
                    Debug.Log("khoa check in nebula complete <2>");
                    break;
                case "UC-13":
                    // Gây trạng thái @Slow ((pA) lượt) và @Disarm ((pB) lượt) cho đối thủ.
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    yield return ProcessRuneUnitShardFxOnCell(cell, card);

                    if (!shouldRelay) break;
                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Slow, 3, null);
                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Disarm, 3, null);
                    break;

                case "UC-15":
                    // Kích hoạt (pA) @Block cho Unit.
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    yield return ProcessRuneUnitShardFxOnCell(cell, card);

                    if (!shouldRelay) break;
                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null, 30);
                    break;
                case "UC-16":
                    // Kích hoạt (pA) @Block cho Unit, nhưng Unit sẽ nhận trạng thái @Daze ((pB) lượt).
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                    yield return ProcessRuneUnitShardFxOnCell(cell, card);

                    if (!shouldRelay) break;
                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null, 45);
                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Cover, 1, null);
                    break;
                case "UC-17":
                    {
                        // Kích hoạt (pA) @Critical cho Unit.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);


                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Critical, -1, null, 10);
                        break;
                    }
                case "UC-18":
                    {
                        // Kích hoạt (pA) @Critical cho Unit.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Critical, -1, null, 20);
                        break;
                    }
                case "UC-19":
                    {
                        // Kích hoạt (pA) @Critical cho Unit, nhưng gây trạng thái @Weak ((pB) lượt) cho Unit.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Critical, -1, null, 30);
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Weak, 2, null);
                        break;
                    }
                case "UC-22":
                    {
                        // Kích hoạt (pA) @Block cho Unit.
                        // Mỗi khi Unit bị tấn công ở lượt này, tung một đòn phản công với DMG = (pB)% ATK.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null,
                            card.cardConfig.cardInfo.unitShard.pA);
                        cell.Unit.ApplyCounterAttack(Common.round(cell.Unit.LiveData().ATK *
                                                                  (card.cardConfig.cardInfo.unitShard.pB / 100f)));
                        break;
                    }
                case "UC-23":
                    {
                        // Gây trạng thái @Combust (3 lượt) lên Unit.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Combust, 3, null);
                        break;
                    }
                case "UC-25":
                    {
                        // Gây trạng thái @Silence ((pA) lượt) lên Unit đối thủ này.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(
                            UnitStatusFXs.Silence,
                            card.cardConfig.cardInfo.unitShard.pA, null);
                        break;
                    }
                case "UC-28":
                    {
                        // Với mỗi Unit đối thủ đang đứng trên sân đấu, nhận (pA) @Block.
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        // Get total block value
                        var enemyCount = GetEnemyUnits(true).Count();

                        yield return cell.Unit.ApplyStatusFx(
                            UnitStatusFXs.Block,
                            -1,
                            null,
                            enemyCount * card.cardConfig.cardInfo.unitShard.pA);
                        break;
                    }
                case "UC-30":
                    {
                        // Gây (pA) DMG lên mục tiêu.
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        if (!shouldRelay) break;
                        yield return cell.Unit.Damage(card.cardConfig.cardInfo.unitShard.pA, null, DamageReason.LightOut);
                        break;
                    }
                case "UC-32":
                    {
                        // Với mỗi ô Địa hình Lửa xung quanh mục tiêu, thẻ bài gây ra sát thương (pA) DMG lên mục tiêu.
                        // Nếu không có ô nào, thì sát thương là (pB).
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        if (!shouldRelay) break;
                        var fireTerrainCount = cell
                            .GetSurroundingCells()
                            .Count(item => item.Info.element == ElementType.Fire);
                        var finalDmg = fireTerrainCount > 0
                            ? fireTerrainCount * card.cardConfig.cardInfo.unitShard.pA
                            : card.cardConfig.cardInfo.unitShard.pB;
                        yield return cell.Unit.Damage(finalDmg, null, damageReason: DamageReason.EldursEyes);
                        break;
                    }
                case "UC-40":
                    {
                        // Hồi phục (pA)% MaxHP của mục tiêu và gây trạng thái @Steel ((pB) lượt) cho mục tiêu.
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        if (!shouldRelay) break;
                        yield return cell.Unit.Recover(Common.round(cell.Unit.HP * card.cardConfig.cardInfo.unitShard.pA /
                                                                    100f));
                        yield return Helper.Delay(1f);

                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Steel, card.cardConfig.cardInfo.unitShard.pB,
                            null);
                        break;
                    }
                case "UC-42":
                    {
                        // Gây trạng thái @Invincible ((pA) lượt) lên mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Invincible,
                            card.cardConfig.cardInfo.unitShard.pA, null);
                        break;
                    }
                case "UC-47":
                    {
                        // Gây trạng thái @Disarm ((pA) lượt) lên mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Disarm, card.cardConfig.cardInfo.unitShard.pA,
                            null);
                        break;
                    }

                case "UC-46":
                    {
                        // Gây trạng thái @Slow ((pA) lượt) lên mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Slow, 2, null, 10);
                        break;
                    }

                case "UC-49":
                    {
                        // Gây trạng thái @Weak ((pA) lượt) lên mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Weak, 2, null, 10);
                        break;
                    }
                case "UC-52":
                    {
                        // Gây trạng thái @Confused ((pA) lượt) lên mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Confused, card.cardConfig.cardInfo.unitShard.pA,
                            null);
                        break;
                    }

                case "UC-53":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return cell.Unit.ClearDebuffs();
                        break;
                    }

                case "UC-55":
                    {
                        // Gây (pA) DMG cho toàn bộ Unit đối thủ nằm trong AOE. Đồng thời biến đổi mọi ô Địa hình lẻ trong AOE thành Đồng bằng (@Plains).
                        //
                        // 	AOE: -9, 9, 0, 3, -3
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);


                        if (!shouldRelay) break;
                        var aoeCells =
                            BattleCell.GetAOECells(cell.location, new List<int>() { -9, 9, 0, 3, -3 }, battleCells);
                        foreach (var item in aoeCells.Values)
                        {
                            StartCoroutine(Common.initEffectObject(GameResources.Instance.GetFxPrefab(GameResourceFx.SprayFx), item.transform, delayDestroy: 1f,
                                layerName: item.LayerName.Replace("Cell", "Unit")));
                            yield return Helper.Delay(0.2f);
                            if (!item.HasValidUnit) continue;
                            StartCoroutine(
                                item.Unit.Damage(card.cardConfig.cardInfo.unitShard.pA, null, DamageReason.Spray));
                        }

                        foreach (var item in aoeCells.Values)
                        {
                            if (item.Element == ElementType.None) continue;
                            item.Transform(ElementType.None);
                            yield return Helper.Delay(0.2f);
                        }

                        yield return Helper.Delay(0.2f);

                        break;
                    }
                case "UC-60":
                // Tráo đổi vị trí của Unit đối thủ mục tiêu với vị trí của một Unit đối thủ bất kỳ khác trên sân đấu.
                // Nếu không có Unit đối thủ nào khác thì báo lỗi Fail Rune.
                case "UC-61":
                    {
                        // Tráo đổi vị trí của Unit đồng minh mục tiêu với vị trí của một Unit đồng minh bất kỳ khác trên sân đấu.
                        // Nếu không có Unit đối thủ nào khác thì báo lỗi Fail Rune.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        var availableCells = GetAllyUnits(cell.Unit, isAliveOnly: true, includeCurrentSelf: false)
                            .Select(x => x.CurrentCell).ToList();
                        var swappingCell = Common.PickFromList(availableCells);
                        if (swappingCell == null) break;

                        yield return Swap(
                            new List<BattleCell>() { cell, swappingCell },
                            new List<BattleCell>() { swappingCell, cell },
                            shouldRelay: true, triggeredCell: cell);
                        break;
                    }
                case "UC-62":
                case "UC-63":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        //Gây trạng thái @Dull ((pA) lượt) lên mục tiêu.
                        yield return (cell.Unit.ApplyStatusFx(UnitStatusFXs.Dull, card.cardConfig.cardInfo.unitShard.pA,
                            null));
                        yield return Helper.Delay(0.2f);
                        if (!shouldRelay) break;
                        break;
                    }
                case "UC-64":
                    {
                        //Unit nhận sát thương tương ứng (pA)% Current HP. Đồng thời,
                        //biến đổi tối đa (pB) ô Địa hình ngẫu nhiên liền kề Unit (mà không thuộc cùng hệ với Unit)
                        //thành Địa hình Lv1 cùng hệ với Unit.
                        //new update - sát thương gây ra min = 1
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        //Get element we need transform terrain
                        var elementUnit = cell.Unit.Element;
                        //get List cell surrounding unit and element of cell != element of unit
                        var cellAffects = cell.GetSurroundingCells()
                            .Where(c => (c.Element != elementUnit) && !c.HasValidUnit && !c.HasValidUnitNotSubUnit && !c.HasSpawnedObject).ToList();
                        
                        //unit take damage by % currentHP* pA
                        float damageByCurrentHP = ((card.cardConfig.cardInfo.unitShard.pA) / 100f) * cell.Unit.LiveHP;
                        if (damageByCurrentHP < 1) damageByCurrentHP = 1; //guaranteed damage min = 1
                        if (shouldRelay) StartCoroutine(cell.Unit.Damage(Mathf.RoundToInt(damageByCurrentHP), null));

                        yield return Helper.Delay(0.2f);
                        
                        if (cellAffects.Count != 0)
                        {
                            int numShards = card.cardConfig.cardInfo.unitShard.pB;
                            int numCells = Mathf.Min(cellAffects.Count, numShards);
                            
                            for (int i = 0; i < numCells; i++)
                            {
                                var selectedCell = Common.PickFromList(cellAffects);
                                if (shouldRelay) selectedCell.Transform(elementUnit, 1);
                                cellAffects.Remove(selectedCell);
                            }
                        }
                        
                        yield return Helper.Delay(0.3f);
                        if (!shouldRelay) break;

                        break;
                    }
                case "UC-65":
                    {
                        //Ở đầu Action Phase của lượt tiếp theo (không phải lượt hiện tại), Unit nhận @Steel ((pA) lượt) và @Regen ((pB) lượt)
                        // LINK CONTACT function: StartActionPhase in battleUnit
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        //creat struct data statusFx -> start next turn -> run
                        BattleUnit.StructStatusFX statusFxData_Steel = new BattleUnit.StructStatusFX(cell,
                            UnitStatusFXs.Steel, card.cardConfig.cardInfo.unitShard.pA, null);
                        BattleUnit.StructStatusFX statusFxData_Regen = new BattleUnit.StructStatusFX(cell,
                            UnitStatusFXs.Regen, card.cardConfig.cardInfo.unitShard.pB, null);
                        //add all status to list -> run 
                        cell.Unit.applyStatusFxsNextTurn.Add(statusFxData_Steel);
                        cell.Unit.applyStatusFxsNextTurn.Add(statusFxData_Regen);


                        break;
                    }
                case "UC-66":
                    {
                        //Với mỗi ô Địa hình Đất xung quanh Unit mục tiêu, trao (pA) @Block cho Unit. Nếu không có ô Địa hình Đất nào, trao (pB) .
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        int countCellEarthSurround =
                            cell.GetSurroundingCells().Where(c => c.Element == ElementType.Earth).Count();
                        int valueEffect = card.cardConfig.cardInfo.unitShard.pB;
                        if (countCellEarthSurround > 0)
                        {
                            valueEffect = card.cardConfig.cardInfo.unitShard.pA * countCellEarthSurround;
                        }

                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null, valueEffect);
                        yield return Helper.Delay(0.2f);

                        break;
                    }

                case "UC-67":
                    {
                        //Gây trạng thái @Regen cho Unit mục tiêu, với số lượt hiệu lực của trạng thái = (pA) + Số ô Địa hình Nước xung quanh Unit mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        int countCellWaterSurround =
                            cell.GetSurroundingCells().Where(c => c.Element == ElementType.Water).Count();
                        int turnEffect = card.cardConfig.cardInfo.unitShard.pA + countCellWaterSurround;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Regen, turnEffect, null);
                        yield return Helper.Delay(0.2f);
                        if (!shouldRelay) break;

                        break;
                    }

                case "UC-68":
                    {
                        //Gây trạng thái @Poison cho Unit mục tiêu, với số lượt hiệu lực của trạng thái = (pA) + Số ô Địa hình Nước xung quanh Unit mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        int countCellWaterSurround =
                            cell.GetSurroundingCells().Where(c => c.Element == ElementType.Water).Count();
                        int turnEffect = card.cardConfig.cardInfo.unitShard.pA + countCellWaterSurround;
                        yield return (cell.Unit.ApplyStatusFx(UnitStatusFXs.Poison, turnEffect, null));
                        yield return Helper.Delay(0.2f);

                        break;
                    }
                case "UC-69":
                    {
                        //Gây trạng thái @Berserk ((pA) lượt) lên Unit.

                        /* @Berserk = Tăng 60% ATK của Unit. Khi Unit mang trạng thái này, 
                    Unit sẽ KHÔNG THỂ NHẬN THÊM Buff mới, KHÔNG THỂ nhận hồi máu từ 
                    bất cứ nguồn nào, và KHÔNG THỂ nhận hiệu ứng thuận hệ từ Địa hình 
                    xung quanh. Các Buff Unit hiện có trước khi nhận trạng thái này thì vẫn 
                    có hiệu lực. Unit vẫn có thể nhận trạng thái Debuff và các hiệu ứng 
                    xấu từ địa hình.*/

                        /*CONTACT TO FUNCTION:
                        . NOT RECOVER HP -> RECOVER
                        . NOT GET AFFECT TERRIAN -> liveData (in battleUnit)
                        . NOT TAKE STATUSFX.BUFF in "CanApplyStatus"
                        . Increase 60% ATk -> liveData (switch case) */

                        //	if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return (cell.Unit.ApplyStatusFx(UnitStatusFXs.Berserk, card.cardConfig.cardInfo.unitShard.pA,
                            null));

                        break;
                    }
                case "UC-70":
                    {
                        //Xóa bỏ toàn bộ Debuff của toàn bộ Unit trong AOE. AOE: 0, 1, 3, 5, 7, 9, 11
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        var aoeCells = BattleCell.GetAOECells(cell.location, new List<int>() { 0, 1, 3, 5, 7, 9, 11 },
                            battleCells);

                        yield return (Common.initEffectObject(fairyBreath, cell.transform, layerName: cell.LayerName,
                            delayDestroy: 1.5f, sortingOrder: "100"));
                        if (!shouldRelay) break;

                        foreach (var cel in aoeCells.Values)
                        {
                            //check if have unit in that cell -> clear debuff
                            if (cel.HasValidUnit) yield return (cel.Unit.ClearDebuffs());
                        }

                        yield return Helper.Delay(0.2f);

                        break;
                    }
                case "UC-71":
                    {
                        //Gây trạng thái @Haste ((pA) lượt) lên mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Haste, card.cardConfig.cardInfo.unitShard.pA,
                            null);
                        break;
                    }
                case "UC-72":
                    {
                        //Trao (pA) @Immune cho mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Immune, -1, null,
                            card.cardConfig.cardInfo.unitShard.pA);


                        break;
                    }
                case "UC-73":
                    {
                        //Gây trạng thái @Cover ((pA) lượt) lên mục tiêu.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);

                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        int turnEffect = card.cardConfig.cardInfo.unitShard.pA;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Cover, turnEffect, null);
                        break;
                    }
                case "UC-74":
                    {
                        /*Trao (pA) @Block cho Unit và trạng thái @Barricaded ((pB) lượt).
                    Nếu có trạng thái này, khi kết thúc Action Phase của lượt hiện tại,
                    (nếu còn) của Unit sẽ không bị xoá đi.#3##2#*/

                        //CONTACT FUNCTION : ResetBlockHP (in battleUnit)
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null,
                            card.cardConfig.cardInfo.unitShard.pA);
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Barricaded,
                            card.cardConfig.cardInfo.unitShard.pB, null);
                        yield return Helper.Delay(0.2f);

                        break;
                    }
                case "UC-75":
                    {
                        //Gây p(A) damage lên 1 kẻ địch
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        yield return cell.Unit.Damage(card.cardConfig.cardInfo.unitShard.pA, null, DamageReason.PowerBash);
                        break;
                    }
                case "UC-76":
                    {
                        //Gây cover lên 1 kẻ địch p(A) lượt
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);

                        if (!shouldRelay) break;
                        int turnEffect = card.cardConfig.cardInfo.unitShard.pA;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Cover, turnEffect, null);
                        break;
                    }
                case "UC-77":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);
                     //   yield return Helper.Delay(1f);
                        if (!shouldRelay) break;
                        int turnEffect = card.cardConfig.cardInfo.unitShard.pA;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Sleep, turnEffect, null);
                        break;
                    }
                case "UC-78":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);
                       // yield return Helper.Delay(0.5f);
                        if (!shouldRelay) break;
                        int turnEffect = card.cardConfig.cardInfo.unitShard.pA;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Marked, turnEffect, null);
                        break;
                    }
                case "UC-79":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);
                       // yield return Helper.Delay(1f);
                        if (!shouldRelay) break;
                        int turnEffect = card.cardConfig.cardInfo.unitShard.pA;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Deaf, turnEffect, null);
                        break;
                    }
                case "UC-80":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    
                        yield return ProcessRuneUnitShardFxOnCell(cell, card);
                        
                        if (!shouldRelay) break;
                        int amount = card.cardConfig.cardInfo.unitShard.pA;
                        yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Riposte, -1, null, value: amount);
                        break;
                    }
                case "UC-82":
                    { //Hồi phục HP cho mục tiêu một lượng tương đương (pA)% MaxHP * số ô Địa hình cùng hệ xung quanh bản thân.
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        var countTerrain = cell.GetSurroundingCells().Where(c => c.Element == cell.Unit.Element).Count();
                        int percentEffect = card.cardConfig.cardInfo.unitShard.pA;
                        if (countTerrain == 0)
                        {
                            StartCoroutine(cell.Unit.ShowText("FAIL RUNE", Color.red));
                        }
                        else
                        {
                            yield return ProcessRuneUnitShardFxOnCell(cell, card);
                           // yield return Helper.Delay(0.5f);
                        }
                        if (!shouldRelay) break;
                        if (countTerrain > 0)
                        {
                            yield return cell.Unit.Recover(Common.round(cell.Unit.HP * countTerrain * percentEffect / 100));
                            //yield return Helper.Delay(1f);
                        }
                        break;
                    }
                case "UC-83":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        int amountPerRipo = card.cardConfig.cardInfo.unitShard.pA;
                        var countTerrain = cell.GetSurroundingCells().Where(c => c.Element == cell.Unit.Element).Count();
                        var amount = countTerrain / amountPerRipo;
                        if (amount == 0)
                        {
                            StartCoroutine(cell.Unit.ShowText("FAIL RUNE", Color.red));
                        }
                        else
                        {
                            yield return ProcessRuneUnitShardFxOnCell(cell, card);
                           // yield return Helper.Delay(1f);
                        }
                        if (!shouldRelay) break;
                        if (amount > 0) yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Riposte, -1, null, value: amount);
                        break;
                    }
                case "UC-84":
                    {
                        if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                        if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                        int amountPerImmu = card.cardConfig.cardInfo.unitShard.pA;
                        var countTerrain = cell.GetSurroundingCells().Where(c => c.Element == cell.Unit.Element).Count();
                        var amount = countTerrain / amountPerImmu;
                        if (amount == 0)
                        {
                            StartCoroutine(cell.Unit.ShowText("FAIL RUNE", Color.red));
                        }
                        else
                        {
                            yield return ProcessRuneUnitShardFxOnCell(cell, card);
                           // yield return Helper.Delay(1f);
                        }
                        if (!shouldRelay) break;
                        if (amount > 0) yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Immune, -1, null, value: amount);
                        break;
                    }
                    /*case "UC-74":
                {
                    /*Trao (pA) @Block cho Unit và trạng thái @Barricaded ((pB) lượt).
                    Nếu có trạng thái này, khi kết thúc Action Phase của lượt hiện tại,
                    (nếu còn) của Unit sẽ không bị xoá đi.#2##1#

                    //CONTACT FUNCTION : ResetBlockHP (in battleUnit)
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    yield return ProcessRuneFxOnCell(cell, card);

                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Evasion,99,null,card.cardConfig.cardInfo.unitShard.pA);

                    if (!shouldRelay) break;
                    break;
                }*/
                    /*case "UC-75":
                {
                    //testing new FX 47
                    //CONTACT FUNCTION : "calculateAdjRateEvade" in battleUnit
                    if (shouldRelay) LogProcessCard(card, card.cardConfig.cardInfo.unitShard.id, cell.location, true);
                    if (shouldRelay) yield return ToggleLightOnProcessingRune(cell);
                    yield return ProcessRuneFxOnCell(cell, card);

                    if (!shouldRelay) break;
                    yield return cell.Unit.ApplyStatusFx(UnitStatusFXs.Riposte,999,null);


                    break;
                }*/

            }
        }

    }
}
