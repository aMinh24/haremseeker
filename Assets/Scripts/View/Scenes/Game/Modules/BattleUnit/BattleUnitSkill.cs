using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine;

namespace Game
{
    public partial class BattleUnit : MonoBehaviour
    {
        private List<UnitSkill> _skills = new List<UnitSkill>();

        //private List<UnitSkillType> _usedPassiveSkills = new List<UnitSkillType>();
        private Dictionary<UnitSkillType, object> _usedPassiveSkills = new Dictionary<UnitSkillType, object>();

        [System.Obsolete]
        private IEnumerator defaultActionBomb()
        {
            
            // kich hoat bom o default action
            if (_plantedBomb != null && _plantedBomb.Count > 0 && _plantedBomb.ContainsKey(UnitSkillType.NukeButton))
            {
                var nukeBombData = _plantedBomb.Values.First();
                var result = nukeBombData.Values.Where(x => x == true).Count() > 0;
                if (result)
                {
                    var cellInfo = Common.cellInfoData.cells.Where(x => x.id == "H-01").First();
                    ToggleForAction(true, true);
                    foreach (var item in nukeBombData.Keys)
                    {
                        item.RemovePlanBomb(this);
                        item.ClearCellCachedData();
                        item.Transform(cellInfo);
                    }

                    yield return game01.Helper.Delay(0.5f);
                    ToggleForAction(true, false);
                }
            }

            if (_plantedBomb != null && _plantedBomb.Count > 0 &&
                _plantedBomb.ContainsKey(UnitSkillType.InstantEvaporation))
            {
                var instantBombData = _plantedBomb.Values.First();
                var result = instantBombData.Values.Where(x => x == true).Count() > 0;
                if (result)
                {
                    var cellInfo = Common.cellInfoData.cells.Where(x => x.id == "H-01").First();
                    ToggleForAction(true, true);
                    var value = Common.round(this.LiveData().ATK * 0.5f);
                    foreach (var item in instantBombData.Keys)
                    {
                        item.RemovePlanBomb(this);
                        if (item.Unit is null)
                        {
                            item.ClearCellCachedData();
                            item.Transform(cellInfo);
                        }
                        else
                        {
                            yield return Attack(item.Unit, value);
                        }
                    }
                }

                yield return game01.Helper.Delay(0.5f);
                ToggleForAction(true, false);
            }
        }


        [System.Obsolete]
        public IEnumerator TriggerSkillAction(UnitAttackAction actionType, UnitSkill skill = null,
            bool isTriggered = false)
        {
            if (skill == null)
            {
                skill = GetUnitSkill(actionType);
            }

            if (skill == null) yield break;

            if (!isTriggered)
            {
                if (HasLink)
                {
                    var devaStatues = GetDevaStatue();
                    if (devaStatues.Count > 0)
                    {
                        yield return devaStatues[0].Action_SkillCard(this, actionType, skill);
                        yield break;
                    }
                }
            }


            switch (actionType)
            {
                case UnitAttackAction.Passive: // Star
                    yield return TriggerPassiveSkillAction(skill);
                    break;
                case UnitAttackAction.RuneAction1: // Skill 1
                    UnitAttackAction = UnitAttackAction.RuneAction1;
                    ToggleForAction(true, true);
                    yield return TriggerRuneAction1(skill);
                    ToggleForAction(true, false);
                    ProcessSkillFx(null);
                    break;
                case UnitAttackAction.RuneAction2: // Skill 2
                    UnitAttackAction = UnitAttackAction.RuneAction2;
                    ToggleForAction(true, true);
                    yield return TriggerRuneAction2(skill);
                    ToggleForAction(true, false);
                    ProcessSkillFx(null);
                    break;
                case UnitAttackAction.RuneAction3: // Skill 3 (Ultimate)
                    UnitAttackAction = UnitAttackAction.RuneAction3;
                    ToggleForAction(true, true);
                    yield return TriggerRuneAction3(skill);
                    ToggleForAction(true, false);
                    ProcessSkillFx(null);
                    break;
            }
        }

        [System.Obsolete]
        private IEnumerator TriggerPassiveSkillAction(
            UnitSkill skill,
            Action<object> onTriggered = null,
            bool canTrigger = true,
            List<BattleUnit> targets = null,
            Dictionary<string, object> data = null)
        {
            if (skill == null) yield break;
            if (!canTrigger) yield break;
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Silence)) yield break;
      
            game01.ActionLogger.Info($"[{UniqueId}][Triggering passive skill] =" + skill.type);

            var liveData = this.LiveData();
            var enemy = GetRandomUnit(!IsConfusing, except: this);
            switch (skill.type)
            {
                case UnitSkillType.NonAbsorbent:
                {
                    // Unit không thể nhận bất cứ Debuff nào.
                    onTriggered?.Invoke(true);
                    break;
                }
                case UnitSkillType.Phalanx:
                {
                    // (Update 24/06/11) PASSIVE SKILL: Mỗi đòn tấn công Unit gây ra có (pA)% khả năng gây trạng thái @Disarm ((pB) lượt)

                    if (targets?.Count < 1) break;
                    canTrigger = Common.HasPossibility(skill.pA1);

                    if (!canTrigger) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Disarm, skill.pB1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Disarm, skill.pB1, this);
                    }
                    break;
                }
                case UnitSkillType.PoisonTouch:
                {
                    // yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);

                    // ACITVE SKILL 1: Tăng số @Healing Orb của bản thân lên (pA) (tối đa).
                    // yield return ApplyStackingFx2(UnitStackableStatus.HealingOrb, new StackableStatusData()
                    // {
                    //     maxCount = 1
                    // });
                    //
                    // StartCoroutine(ShowText("+2 Max Orbs", Color.green, shouldRelay: true));
                    // yield return game01.Helper.Delay(0.2f);
                    // StackableStatuses[UnitStackableStatus.HealingOrb].SetMaxStack(skill.pA1);
                    
                    // (Update 24/06/11) PASSIVE SKILL: Mỗi đòn tấn công Unit gây ra có (pA)% khả năng gây trạng thái Poison (F-10) ((pB) lượt)
                    if (targets?.Count < 1) break;
                    canTrigger = Common.HasPossibility(skill.pA1);

                    if (!canTrigger) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Poison, skill.pB1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Poison, skill.pB1, this);
                    }

                    break;
                }
                case UnitSkillType.DarkWarp:
                {
                    // Mỗi khi Unit thực hiện một đòn đánh chí mạng thành công,
                    // biến đổi (pA) ô Địa hình khắc hệ ngẫu nhiên xung quanh Unit thành @Lv.1 Lava.
                    var conflictedCells =
                        GetSurroundingCells().FindAll(c => c.Element != this.Element && c.IsAvailable);
                    var selectedCells = Common.GetSampleFromList(conflictedCells, skill.pA1);
                    foreach (var cell in selectedCells)
                    {
                        cell.Transform(ElementType.Fire, 1);
                        yield return game01.Helper.Delay(0.2f);
                    }

                    yield return game01.Helper.Delay(0.3f);
                    break;
                }
                case UnitSkillType.Mudbinding:
                {
                    // Khi %Max HP ≤ (pA), trao trạng thái @Disarm ((pB) lượt) lên tất cả Unit đối thủ.
                    // Hiệu lực một lần duy nhất mỗi trận.
                    canTrigger = !_usedPassiveSkills.ContainsKey(skill.type)
                                 && liveData.LiveHP <= Common.round(skill.pA1 * liveData.MaxHP / 100f);

                    if (!canTrigger) break;

                    targets = game01.GetEnemyUnits(true);
                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Disarm, skill.pB1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Disarm, skill.pB1, this);
                    }

                    break;
                }
                case UnitSkillType.Heartbreak:
                {
                    // Đầu mỗi lượt, hy sinh (pA)% MaxHP và xóa bỏ toàn bộ debuff của bản thân.
                    // (Update 24/6/11) Đầu mỗi lượt, hy sinh HP tương đương (pA)% CurrentHP và nhận (pB) Immune
                    var sacrificingHpAmount = Math.Max(Common.round(skill.pA1 * liveData.LiveHP / 100f), 1);
                    canTrigger = sacrificingHpAmount + 1 <= liveData.LiveHP;
                    if (!canTrigger) break;

                    yield return this.Damage(sacrificingHpAmount, null, DamageReason.None, isTriggerAttack: true);
                    // yield return ClearDebuffs();
                    yield return this.ApplyStatusFx(UnitStatusFXs.Immune, -1, this, skill.pB1);                    
                    break;
                }
                case UnitSkillType.WeddingVow:
                {
                    // Ở đầu mỗi lượt, Unit được tăng thêm (pA) ATK.
                    if (!BonusStat.ContainsKey(BonusReason.WeddingVow))
                    {
                        BonusStat.Add(BonusReason.WeddingVow,
                            new UnitBonusStatData() { Atk = 0, type = BonusType.Add });
                    }

                    BonusStat[BonusReason.WeddingVow].Atk += skill.pA1;
                    break;
                }
                case UnitSkillType.MountainGod:
                {
                    // Ở đầu mỗi lượt, Unit biến đổi (pA) ô Địa hình khác hệ sát cạnh thành @Lv.2 Mountains.
                    var conflictedCells =
                        GetSurroundingCells().FindAll(c => c.Element != this.Element && c.IsAvailable);
                    var selectedCells = Common.GetSampleFromList(conflictedCells, skill.pA1);
                    foreach (var cell in selectedCells)
                    {
                        cell.Transform(ElementType.Earth, 2);
                        yield return game01.Helper.Delay(0.2f);
                    }

                    yield return game01.Helper.Delay(0.3f);
                    break;
                }
                case UnitSkillType.Photosynthesis:
                {
                    // Khi thực hiện thành công một đòn tấn công chí mạng,
                    // có (pA)% khả năng Unit xóa bỏ toàn bộ Debuff mà bản thân đang mang.
                    canTrigger = Common.HasPossibility(skill.pA1);
                    if (!canTrigger) break;
                    yield return ClearDebuffs();
                    break;
                }
                case UnitSkillType.Foliage:
                {
                    // Mỗi khi nhận một đòn đánh, Unit nhận thêm (pA) @Evasion.
                    yield return ApplyStatusFx(UnitStatusFXs.Evasion, -1, this, skill.pA1);
                    break;
                }
                case UnitSkillType.FrozenHeart:
                {
                    // Đầu mỗi lượt, có (pA)% khả năng nhận được (pB) @Immune.
                    canTrigger = Common.HasPossibility(skill.pA1);
                    if (!canTrigger) break;
                    yield return ApplyStatusFx(UnitStatusFXs.Immune, -1, this, skill.pB1);
                    break;
                }
                case UnitSkillType.TrackingBug:
                {
                    // Mỗi khi tấn công, Unit có (pA)% khả năng gây trạng thái @Marked ((pB) lượt) lên mục tiêu.

                    if (targets?.Count < 1) break;
                    canTrigger = Common.HasPossibility(skill.pA1);

                    if (!canTrigger) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Marked, skill.pB1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Marked, skill.pB1, this);
                    }

                    break;
                }
                case UnitSkillType.GoldenBridle:
                {
                    // Khởi đầu trận đấu với trạng thái @Barricaded ((pA) lượt).
                    yield return ApplyStatusFx(UnitStatusFXs.Barricaded, skill.pA1, this);
                    break;
                }
                case UnitSkillType.HorseArmor:
                {
                    // Đầu mỗi lượt, Unit nhận (pA) @Block.
                    yield return ApplyStatusFx(UnitStatusFXs.Block, -1, this, skill.pA1);
                    break;
                }
                case UnitSkillType.CeramicArmor:
                {
                    // Mỗi khi bị tấn công gây sát thương, tung đòn phản công DMG = (pA)% ATK.
                    if (targets == null) break;
                    var target = targets.FirstOrDefault();
                    if (target == null) break;
                    yield return Attack(target, Common.round(liveData.ATK * skill.pA1 / 100f), isTriggerAttack: true,isCounterAttack:true);
                    break;
                }
                case UnitSkillType.HardenedFlesh:
                {
                    // Mỗi khi bị tấn công gây sát thương, Unit nhận (pA) @Block.
                    yield return ApplyStatusFx(UnitStatusFXs.Block, -1, this, skill.pA1);
                    break;
                }
                case UnitSkillType.DulledSenses:
                {
                    // Mỗi khi Unit thực hiện một đòn đánh thành công,
                    // gây trạng thái @Dull ((pA) lượt) với (pB)% khả năng thành công.
                    if (targets?.Count < 1) break;
                    canTrigger = Common.HasPossibility(skill.pB1);
                    if (!canTrigger) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Dull, skill.pA1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Dull, skill.pA1, this);
                    }

                    break;
                }
                case UnitSkillType.SolidCloud:
                {
                    // Khởi đầu trận đấu với trạng thái @Barricaded ((pA) lượt).
                    yield return ApplyStatusFx(UnitStatusFXs.Barricaded, skill.pA1, this);
                    break;
                }
                case UnitSkillType.Transparency:
                {
                    // Mỗi khi Unit thực hiện thành công một đòn đánh chí mạng, Unit nhận (pA) @Immune.
                    yield return ApplyStatusFx(UnitStatusFXs.Immune, -1, this, skill.pA1);
                    break;
                }
                case UnitSkillType.PhantomImage:
                {
                    // Mỗi lượt, trao (pA) @Immune cho một Unit đồng minh ngẫu nhiên ngoài bản thân.
                    var target = Common.PickFromList(GetUnits(IsConfusing, except: this));
                    if (target == null) break;
                    yield return target.ApplyStatusFx(UnitStatusFXs.Immune, -1, this, skill.pA1);

                    break;
                }
                case UnitSkillType.GasMask:
                {
                    // Khởi đầu trận đấu với (pA) @Immune.
                    yield return ApplyStatusFx(UnitStatusFXs.Immune, -1, this, skill.pA1);
                    break;
                }
                case UnitSkillType.SleepingPill:
                {
                    // Mỗi khi tấn công, Unit có (pA)% khả năng gây trạng thái @Sleep ((pB) lượt)
                    if (targets?.Count < 1) break;
                    canTrigger = Common.HasPossibility(skill.pA1);
                    if (!canTrigger) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Sleep, skill.pB1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Sleep, skill.pB1, this);
                    }

                    break;
                }
                case UnitSkillType.Whistle:
                {
                    // Mỗi khi Unit thực hiện thành công một đòn đánh chí mạng,
                    // Unit trao trạng thái @Haste ((pA) lượt) lên một Unit đồng minh ngẫu nhiên ngoài bản thân.
                    var target = Common.PickFromList(GetUnits(IsConfusing, except: this));
                    if (target == null) break;
                    yield return target.ApplyStatusFx(UnitStatusFXs.Haste, skill.pA1, this);
                    break;
                }
                case UnitSkillType.SwiftWind:
                {
                    // Khởi đầu trận đấu với trạng thái @Haste ((pA) lượt).
                    yield return ApplyStatusFx(UnitStatusFXs.Haste, skill.pA1, this);
                    break;
                }
                case UnitSkillType.ToxicMist:
                {
                    // Khi %Max HP ≤ (pA), trao trạng thái @Poison ((pB) lượt) cho tất cả Unit đối thủ trên sân với (pC)% khả năng thành công.
                    canTrigger = !_usedPassiveSkills.ContainsKey(skill.type)
                                 && liveData.LiveHP <= Common.round(skill.pA1 * liveData.MaxHP / 100f)
                                 && Common.HasPossibility(skill.pC1);
                    if (!canTrigger) break;

                    targets = game01.GetEnemyUnits(true);
                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Poison, skill.pB1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Poison, skill.pB1, this);
                    }

                    break;
                }
                case UnitSkillType.PoisonBite:
                {
                    // Mỗi khi tấn công, Unit có (pA)% khả năng gây trạng thái @Poison ((pB) lượt)
                    if (targets?.Count < 1) break;
                    canTrigger = Common.HasPossibility(skill.pA1);
                    if (!canTrigger) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Poison, skill.pB1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Poison, skill.pB1, this);
                    }

                    break;
                }
                case UnitSkillType.TroubledWater:
                {
                    // Mỗi khi Unit thực hiện thành công một đòn đánh chí mạng,
                    // Unit được hồi phục HP tương đương (pA)% ATK của Unit.
                    yield return Recover(Common.round(skill.pA1 * liveData.ATK / 100f));
                    break;
                }
                case UnitSkillType.TidalForce:
                {
                    try
                    {
                        // Tính số ô Địa hình Nước xung quanh Unit
                        var elementalCellCount = GetSurroundingCells().Count(x => x.Element == ElementType.Water);
                        var critical = elementalCellCount * skill.pA1;

                        // Nếu không có giá trị Critical và nội tại chưa được sử dụng, dừng xử lý
                        if (critical == 0 && !_usedPassiveSkills.ContainsKey(UnitSkillType.TidalForce))
                            yield break;

                        // Kiểm tra và loại bỏ giá trị Critical từ nội tại trước đó
                        if (_usedPassiveSkills.TryGetValue(UnitSkillType.TidalForce, out var previousCritical))
                        {
                            if (ApplyingStatusFxs.TryGetValue(UnitStatusFXs.Critical, out var criticalFx))
                            {
                                // Trừ giá trị trước đó
                                criticalFx.value -= previousCritical.ToInt();

                                // Nếu giá trị Critical <= 0, loại bỏ trạng thái
                                if (criticalFx.value <= 0)
                                {
                                    RemoveStatusFxs(new List<UnitStatusFXs> { UnitStatusFXs.Critical });
                                }

                               // OnStatusFxChanged?.Invoke(UnitStatusFXs.Critical);
                            }

                            // Loại bỏ nội tại cũ khỏi danh sách
                            _usedPassiveSkills.Remove(UnitSkillType.TidalForce);
                        }

                        // Cập nhật giá trị mới cho Critical
                        if (critical > 0)
                        {
                            _usedPassiveSkills[UnitSkillType.TidalForce] = critical;
                            StartCoroutine(ApplyStatusFx(UnitStatusFXs.Critical, -1, this, critical,forceApplyStatus:true));
                        }
                        else
                        {
                            Logger.Info("No Critical to apply for TidalForce in this turn");
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.Error($"Error processing TidalForce");
                    }

                    break;
                }

                case UnitSkillType.Siren:
                {
                    // Khi %Max HP ≤ (pA), (trước khi chết), kêu lên một tiếng thét gây sát thương DMG = (pB)% ATK lên tất cả Unit đối thủ,
                    // đồng thời có (pC)% khả năng gây trạng thái @Dull (2 lượt) lên mỗi đối thủ.
                    var canApplyFx = Common.HasPossibility(skill.pC1);
                    var dmgAmount = Common.round(skill.pB1 * liveData.ATK / 100f);
                    targets = game01.GetEnemyUnits(true);
                    for (var i = 0; i < targets.Count; i++)
                    {
                        var target = targets[i];
                        yield return target.Damage(dmgAmount, this);
                    }

                    if (!canApplyFx) break;
                    for (var i = 0; i < targets!.Count; i++)
                    {
                        var target = targets[i];
                        yield return target.ApplyStatusFx(UnitStatusFXs.Dull, 2, this);
                    }

                    yield return new WaitForSeconds(1f);
                    break;
                }
                case UnitSkillType.Lighthouse:
                {
                    // Mỗi lượt, hồi phục cho bản thân và mọi Unit đồng minh sát cạnh lượng HP tương đương (pA)% ATK * số Unit đồng minh còn sống

                    var allLiving = GetUnits(IsConfusing, except: this);
                    var healingAmount = Common.round(skill.pA1 * liveData.ATK * allLiving.Count / 100f);
                    yield return Recover(healingAmount);
                    var allySurrounding = GetSurroundingUnits().ToList();
                    for (var i = 0; i < allySurrounding.Count; i++)
                    {
                        var target = allySurrounding[i];
                        if (i < allySurrounding.Count - 1)
                        {
                            StartCoroutine(target.Recover(healingAmount));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.Recover(healingAmount);
                    }

                    break;
                }
                case UnitSkillType.Mudshot:
                {
                    if (targets?.Count < 1) break;
                    // Mỗi khi tấn công, Unit có (pA)% khả năng gây trạng thái @Slow ((pB) lượt)
                    canTrigger = Common.HasPossibility(skill.pA1);

                    if (!canTrigger) break;
                    yield return targets.First().ApplyStatusFx(UnitStatusFXs.Slow, skill.pB1, null);

                    break;
                }
                case UnitSkillType.ScubaDiving:
                {
                    // Với mỗi ô Địa hình Nước xung quanh, Unit được tăng thêm (pA) ATK.
                    var waterCellCount = GetSurroundingCells().Count(x => x.Element == ElementType.Water);
                    onTriggered?.Invoke(waterCellCount * skill.pA1);
                    break;
                }
                case UnitSkillType.HealingSalt:
                {
                    // Mỗi lượt, vào lần đầu trúng đòn tấn công của đối thủ, Unit hồi phục HP tương đương (pA)% MaxHP.
                    yield return Recover(Common.round(skill.pA1 * liveData.MaxHP / 100f));
                    break;
                }
                case UnitSkillType.DarkEyes:
                {
                    // Khởi đầu trận đấu với (pA) @Critical.
                    yield return ApplyStatusFx(UnitStatusFXs.Critical, -1, this, skill.pA1);
                    break;
                }
                case UnitSkillType.EyesForEyes:
                {
                    if (targets == null) break;
                    // Khi bị một Unit đối thủ tấn công gây sát thương, tung một đòn phản công với DMG = (pA)% ATK.
                    yield return Attack(targets.First(), Common.round(liveData.ATK * skill.pA1 / 100f),
                        isTriggerAttack: true,isCounterAttack:true);
                    break;
                }
                case UnitSkillType.CloseEncounters:
                {
                    // Khi %Max HP ≤ (pA), nhận trạng thái @Steel ((pB) lượt)
                    // Update 18/3/2024 Khi CurrentHP ≤ (pA)% MaxHP, nhận trạng thái @Steel ((pB) lượt)
                    canTrigger = !_usedPassiveSkills.ContainsKey(skill.type)
                                 && liveData.LiveHP <= Common.round(skill.pA1 * liveData.MaxHP / 100f);
                    if (!canTrigger) break;
                    LogProcessUnitAninmation(true,4);
                    yield return ApplyStatusFx(UnitStatusFXs.Steel, skill.pB1, this);
                    break;
                }
                case UnitSkillType.FireHeal:
                {
                    // Mỗi lượt, hồi phục HP tương đương (pA)% CurrentHP cho tất cả Unit đồng minh thuộc hệ Lửa.
                    targets = GetUnits(IsConfusing, except: this)
                        .FindAll(u => u.Element == ElementType.Fire);
                    var healingAmount = Common.round(skill.pA1 * liveData.LiveHP / 100f);
                    for (var i = 0; i < targets.Count; i++)
                    {
                        var target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.Recover(healingAmount));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.Recover(healingAmount);
                    }

                    break;
                }
                case UnitSkillType.DragonEyes:
                {
                    // Khởi đầu trận đấu với trạng thái @Steel ((pA) lượt).
                    yield return ApplyStatusFx(UnitStatusFXs.Steel, skill.pA1, this);
                    break;
                }
                case UnitSkillType.FireCleanse:
                {
                    // Mỗi lượt, xóa bỏ toàn bộ Debuff cho một Unit đồng minh (bao gồm bản thân) ngẫu nhiên.

                    targets = GetUnits(false, true);
                    if (!targets.Any()) break;
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill1); //show process animate in terrain
                    yield return Common.PickFromList(targets).ClearDebuffs();
                    break;
                }
                case UnitSkillType.Fireblood:
                {
                    // Mỗi lượt, hồi phục HP tương đương (pA)% CurrentHP * số ô Địa hình Lửa xung quanh.
                    var surroundingFireCellsCount = GetSurroundingCells().Count(c => c.Element == ElementType.Fire);
                    yield return Recover(Common.round(skill.pA1 * liveData.LiveHP * surroundingFireCellsCount / 100f));
                    break;
                }
                case UnitSkillType.BlizzardCoat:
                {
                    // Với mỗi ô Địa hình Nước liền kề, Unit được nhận thêm (pA) ATK.
                    var waterCellCount = GetSurroundingCells().Count(x => x.Element == ElementType.Water);
                    onTriggered?.Invoke(waterCellCount * skill.pA1);
                    break;
                }
                case UnitSkillType.GreatTree:
                {
                    if (targets == null) break;
                    if (data == null) break;

                    // Khi tấn công một Unit đối thủ, sát thương gây ra tăng thêm tương đương (pA)% ATK 
                    // của Unit với mỗi debuff mà đối thủ đang sẵn có (không bao gồm debuff do Unit gây ra với đòn đánh đó).
                    var damageHp = 1;
                    try
                    {
                        damageHp= data["damage_hp"].ToInt();
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(e.Message+"?GreatTree?");
                    }
                    // var ignoreElementBonus = Convert.ToBoolean(data["ignore_element_bonus"]);
                    var finalDmgByUnitIds = new Dictionary<string, int>();

                    foreach (var target in targets)
                    {
                        finalDmgByUnitIds.Add(target.UniqueId,
                            damageHp + Common.round(target.GetDebuffStatusFxs().Count * skill.pA1 * 100f /
                                                    liveData.ATK));
                    }

                    onTriggered?.Invoke(finalDmgByUnitIds);
                    break;
                }
                case UnitSkillType.SharpKnives:
                {
                    // Khi tấn công chí mạng thành công một đối thủ, Unit nhận @Steel ((pA) lượt)
                    yield return ApplyStatusFx(UnitStatusFXs.Steel, skill.pA1, this);
                    break;
                }
                case UnitSkillType.Trailblazer:
                {
                    // Tăng (pA)% ATK khi chỉ còn 2 Unit đồng minh trên sân. 
                    // Tăng (pB)% ATK khi chỉ còn một mình trên sân.

                    var aliveAllyCount = game01.GetAllyUnits(this, true, false, false, false).Count;

                    // Clear previous passive skill to recalculate current ATK 
                    BonusStat.ForceRemove(BonusReason.TrailBlazer);
                    switch (aliveAllyCount)
                    {
                        case >= 2:
                            yield break;
                        case >= 1:
                            BonusStat.Add(BonusReason.TrailBlazer, new UnitBonusStatData()
                            {
                                Atk = Common.round(liveData.ATK * skill.pA1 / 100f),
                                type = BonusType.Add
                            });
                            break;
                        default:
                            BonusStat.Add(BonusReason.TrailBlazer, new UnitBonusStatData()
                            {
                                Atk = Common.round(liveData.ATK * skill.pB1 / 100f),
                                type = BonusType.Add
                            });
                            break;
                    }

                    onTriggered?.Invoke(null);
                    break;
                }
                case UnitSkillType.LoyalSerf:
                {
                    // Lần đầu trong trận đấu khi HP ≤ 0, hồi phục HP của Unit về mức (pA)% MaxHP. 
                    // Chỉ có tác dụng một lần duy nhất.

                    if (!IsDead) break;
                    var healAmount = Common.round(liveData.MaxHP * (skill.pA1 / 100.0f));
                    game01?.ActionLogger.Info(
                        $"> [{UnitConfig.unitInfo.id}][REVIVED] (passive, recovered hp = {healAmount})");
                    _revivedReasons.Add(UnitSkillType.LoyalSerf.ToString());
                    yield return Recover(healAmount, isReviveAction: true);

                    onTriggered?.Invoke(null);
                    break;
                }
                case UnitSkillType.ChainOfDeath:
                {
                    // Khi kết liễu một đối thủ, Unit ngay lập tức được thực hiện thêm một đòn tấn công tới một mục tiêu ngẫu nhiên khác, 
                    // với DMG = (pA)% ATK
                    yield return Attack(enemy, Common.round(skill.pA1 * ATK / 100f));
                    break;
                }
                case UnitSkillType.LastWords:
                {
                    // Khi Unit chết, lập tức gây trạng thái @Warcry ((pA) lượt) lên tất cả các Unit đồng đội còn lại trên sân, 
                    // đồng thời hồi phục cho các mục tiêu này một lượng tương đương (pB)% Base MaxHP của chúng.

                    if (!this.IsDead) break;

                    var allies = game01.GetAllyUnits(this, isAliveOnly: true, includeCurrentSelf: false);
                    foreach (var u in allies)
                    {
                        if (u == null) continue;
                        yield return u.ApplyStatusFx(UnitStatusFXs.Warcry, skill.pA1, null);
                        yield return u.Recover(Common.round(skill.pB1 * u.MaxHp / 100f));
                    }

                    break;
                }
                case UnitSkillType.SplitFlesh:
                {
                    // Mỗi khi Unit này phải nhận sát thương đơn mục tiêu, có (pA)% khả năng Unit sẽ chỉ nhận 1 DMG.
                    canTrigger = Common.random.Next(101) <= skill.pA1;
                    if (canTrigger && onTriggered != null)
                    {
                        Logger.ValidInfo("TriggerPassiveSkillAction", "S-95");
                        onTriggered?.Invoke(null);
                        _hasTargetPreAttackActionTriggered = true;
                        yield break;
                    }

                    Logger.InvalidInfo("TriggerPassiveSkillAction", "S-95");
                    break;
                }
                case UnitSkillType.Wondersmithing:
                {
                    if (this.IsDead) break;

                    // Khi đến lượt của mình, Unit sẽ nâng cấp một ô Địa hình Lv.1 bất kỳ bên cạnh mình. 
                    // Thực hiện trước hành động chính của Unit (hành động mặc định hoặc hành động từ bài Unit)
                    var surroundingCells = CurrentCell.GetSurroundingCells(1, false, isAvailableOnly: true);
                    if (!surroundingCells.Any()) break;
                    var selectedCell = surroundingCells.ElementAtOrDefault(Common.random.Next(surroundingCells.Count));
                    if (selectedCell == null) break;
                    yield return ShowText("Bonk!", Color.gray, shouldRelay: true);

                    selectedCell.LevelUp();
                    yield return game01.Helper.Delay(0.5f);
                    break;
                }
                case UnitSkillType.QuickEyes:
                case UnitSkillType.HardenedSkin:
                {
                    if (game01.CurrentTurn <= 1)
                    {
                        var effects = new Dictionary<UnitStatusFXs, List<int>>();

                        switch ((UnitSkillType)skill.type)
                        {
                            case UnitSkillType.QuickEyes:
                                effects.Add(UnitStatusFXs.Haste, new List<int>() { skill.pA1, 0 });
                                effects.Add(UnitStatusFXs.Immune, new List<int>() { -1, skill.pB1 });
                                break;
                            case UnitSkillType.HardenedSkin:
                                effects.Add(UnitStatusFXs.Cover, new List<int>() { skill.pA1, 0 });
                                effects.Add(UnitStatusFXs.Haste, new List<int>() { skill.pB1, 0 });
                                break;
                        }

                        foreach (var item in effects)
                        {
                            yield return ApplyStatusFx(item.Key, item.Value[0], this, value: item.Value[1],
                                showTitle: false);
                            if (effects.Keys.ToList().IndexOf(item.Key) == 0) yield return new WaitForEndOfFrame();
                        }
                    }

                    break;
                }
                case UnitSkillType.QueensBlessing:
                {
                    if (game01.CurrentTurn <= 1)
                    {
                        LogProcessUnitAninmation(true,4);
                        var applyValue = 0;
                        var applyEffect = UnitStatusFXs.Invincible;
                        var applyTurn = skill.pA1;
                        yield return new WaitForSeconds(0.4f);
                        yield return ApplyStatusFx(applyEffect, applyTurn, this, applyValue, showTitle: false);
                    }

                    break;
                }
                case UnitSkillType.WolfenBeads: //Motherland
                {
                    
                    try
                    {
                        // Tính tổng số ô hệ Thổ xung quanh Unit
                        var totalEarthCells = GetSurroundingCells().Count(x => x.Element == this.Element);
                        var critical = totalEarthCells * skill.pA1;

                        // Kiểm tra và loại bỏ giá trị Critical từ nội tại trước đó
                        if (_usedPassiveSkills.TryGetValue(UnitSkillType.WolfenBeads, out var previousCritical))
                        {
                            if (ApplyingStatusFxs.TryGetValue(UnitStatusFXs.Critical, out var criticalFx))
                            {
                                Logger.Info($"Remove previous Critical value = {previousCritical.ToInt()}");

                                // Trừ giá trị trước đó
                                criticalFx.value -= previousCritical.ToInt();

                                // Nếu giá trị Critical <= 0, loại bỏ trạng thái
                                if (criticalFx.value <= 0)
                                {
                                    RemoveStatusFxs(new List<UnitStatusFXs> { UnitStatusFXs.Critical });
                                }

                                //OnStatusFxChanged?.Invoke(UnitStatusFXs.Critical);
                            }

                            // Loại bỏ nội tại cũ khỏi danh sách
                            _usedPassiveSkills.Remove(UnitSkillType.WolfenBeads);
                        }

                        // Cập nhật giá trị mới cho Critical
                        if (critical > 0)
                        {
                            _usedPassiveSkills[UnitSkillType.WolfenBeads] = critical;
                            StartCoroutine(ApplyStatusFx(UnitStatusFXs.Critical, -1, this, critical,forceApplyStatus:true));
                        }
                        else
                        {
                            Logger.Info("No Critical to apply for this turn");
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.Error($"Error processing WolfenBeads");
                    }

                    break;
                }

                case UnitSkillType.OceanBlessing:
                {
                    if (game01.CurrentTurn > 1)
                    {
                        var aroundAlly = GetSurroundingUnits().Where(x =>
                            (!IsConfusing && x.isEnemy == isEnemy) || (IsConfusing && x.isEnemy != isEnemy)).ToList();
                        if (!aroundAlly.Contains(this)) aroundAlly.Add(this);

                        foreach (var item in aroundAlly)
                        {
                            liveData = item.LiveData();

                            StartCoroutine(item.Recover(Common.round(liveData.MaxHP * ((float)skill.pA1 / 100.0f))));
                            yield return game01.Helper.Delay(0.5f);
                        }

                        yield return game01.Helper.Delay(0.5f);
                    }

                    break;
                }
                case UnitSkillType.MorningDew:
                {
                    // Mỗi lượt nhận (pA) @Healing Orb.
                    if (IsDead) yield break;
                    yield return ApplyStackingFx2(UnitStackableStatus.HealingOrb, new StackableStatusData()
                    {
                        maxCount = 1
                    });

                    if (!StackableStatuses[UnitStackableStatus.HealingOrb].AddStackingValue(skill.pA1)) yield break;
                    yield return StackableStatuses[UnitStackableStatus.HealingOrb].Validate();
                    yield return ShowText($"+{skill.pA1} orbs", Color.green, shouldRelay: true);
                    break;
                }
                case UnitSkillType.MarkOfTrueWarriors:
                {
                    if (IsDead) break;
                    // Bắt đầu trận đấu với (pA) @Fury.
                    yield return ApplyStackingFx2(UnitStackableStatus.Fury, new StackableStatusData()
                    {
                        maxCount = UnitStackingFuryFX.MAX_ORB
                    });
                    if (!StackableStatuses[UnitStackableStatus.Fury].AddStackingValue(skill.pA1)) yield break;

                    yield return StackableStatuses[UnitStackableStatus.Fury].Validate();
                    yield return ShowText($"+{skill.pA1} Fury", Color.red, shouldRelay: true);
                    break;
                }
                case UnitSkillType.Endure:
                {
                    if (IsDead) break;
                    // Nhận thêm (pA) @Fury mỗi khi nhận sát thương mục tiêu đơn.
                    yield return ApplyStackingFx2(UnitStackableStatus.Fury, new StackableStatusData()
                    {
                        maxCount = UnitStackingFuryFX.MAX_ORB
                    });
                    if (!StackableStatuses[UnitStackableStatus.Fury].AddStackingValue(skill.pA1)) yield break;
                    yield return StackableStatuses[UnitStackableStatus.Fury].Validate();
                    yield return ShowText($"+{skill.pA1} Fury", Color.red, shouldRelay: true);
                    break;
                }
                case UnitSkillType.EarthbornBlood:
                {
                    if (IsDead || targets==null || !isEnemy) break;
                    Logger.Info("(EARTHBORN BLOOD) triggered EarthbornBloodAttack");
                    var totalDebuffCount = GetDebuffStatusFxs().Count;
                    var damageValue = Common.round(
                        LiveData().ATK * (skill.pA1 / 100.0f) +
                        (skill.pB1 / 100.0f) * totalDebuffCount);
                    yield return Attack(targets.FirstOrDefault(), damageValue, true);
                    break;
                }
            }

            if (canTrigger) _usedPassiveSkills.ForceAdd(skill.type, null);
            yield return null;
        }

        [System.Obsolete]
        private IEnumerator TriggerRuneAction1(UnitSkill skill)
        {
            var liveData = this.LiveData();
            var target = GetRandomUnit(!IsConfusing, except: this);
            var targets = GetUnits(!IsConfusing, except: this);
            switch ((UnitSkillType)skill.type)
            {
                case UnitSkillType.Grit:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill1);

                    // Nhận (pA) @Block.
                    yield return ApplyStatusFx(UnitStatusFXs.Block, -1, this, skill.pA1);
                    break;
                }
                case UnitSkillType.Inhale:
                {
                    var value = Common.round(liveData.ATK * 0.8f);
                    yield return this.Damage(value, null);
                    yield return ApplyStatusFx(UnitStatusFXs.Cover, 1, this);
                    break;
                }
                case UnitSkillType.Flash:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill1);

                    yield return ApplyStatusFx(UnitStatusFXs.Haste, skill.pA1, this);
                    break;
                }
                case UnitSkillType.Seppuku:
                {
                    var value = Common.round(HP * 0.4f);
                    yield return this.Damage(value, null);
                    if (!IsDead) yield return ApplyStatusFx(UnitStatusFXs.Steel, 2, this);
                    break;
                }
                case UnitSkillType.CultistAttack:
                {
                    if (target is null) yield break;
                    var value = game01.battleCells.Where(x => x.Spirit != null).Count();
                    value = Common.round(liveData.ATK * 0.75f * (value == 0 ? 0.5f : value));
                    yield return Attack(target, value);
                    break;
                }
                case UnitSkillType.KnivesOut:
                {
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * 0.3f);
                    for (var i = 0; i < 3; i++)
                    {
                        target = GetRandomUnit(!IsConfusing, except: this);
                        yield return Attack(target, value);
                    }

                    break;
                }
                case UnitSkillType.BombTrap:
                {
                    target = GetRandomUnit(!IsConfusing, true, except: this);
                    if (target is null) yield break;
                    target.ToggleForAction(false, true);
                    yield return target.ApplyStatusFx(UnitStatusFXs.BombTrap, -1, this);
                    target.ToggleForAction(false, false);
                    break;
                }
                case UnitSkillType.DivineWater:
                {
                    if (target is null) yield break;
                    // Tấn công một đối thủ với DMG = (pA)% ATK, 
                    // và (pB)% khả năng gây trạng thái @Disarm ((pC) lượt) lên đối thủ.
                    var atkValue = Common.round(liveData.ATK * skill.pA1 / 100f);
                    yield return Attack(target, atkValue);
                    if (Common.random.Next(101) > skill.pB1)
                    {
                        print("No luck to apply DivineWater>slow");
                        yield break;
                    }

                    yield return target.ApplyStatusFx(UnitStatusFXs.Disarm, skill.pC1, this);
                    break;
                }
                case UnitSkillType.MaskThrow:
                {
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * 0.8f);
                    yield return Attack(target, value);
                    break;
                }

                case UnitSkillType.KnightsResolve:
                {
                    var value = Common.round(HP * 0.15f);
                    yield return Recover(value);
                    break;
                }

                case UnitSkillType.WhiteFlock:
                {
                    if (target is null) yield break;
                    var value = ApplyingStatusFxs.ContainsKey(UnitStatusFXs.BirdServant)
                        ? (int)ApplyingStatusFxs[UnitStatusFXs.BirdServant].turn
                        : 0;
                    value = Common.round(ATK * 0.8f) + (value * Common.round(liveData.ATK * 0.02f));
                    yield return Attack(target, value);
                    break;
                }
                case UnitSkillType.HoldYourBreath:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill1);

                    // Gây trạng thái @Steel ((pA) lượt) lên bản thân.
                    yield return ApplyStatusFx(UnitStatusFXs.Steel, skill.pA1, this);
                    break;
                }
                case UnitSkillType.GetArmed:
                {
                    if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.BodyBomb) &&
                        (int)ApplyingStatusFxs[UnitStatusFXs.BodyBomb].turn >= 3) yield break;
                    yield return ApplyStatusFx(UnitStatusFXs.BodyBomb, 1, this);
                    break;
                }

                case UnitSkillType.ThreadsNeedle:
                {
                    yield return Attack(target);
                    break;
                }
                case UnitSkillType.Warcry:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill1);

                    // Gây trạng thái buff @Warcry ((pA) lượt) lên bản thân, 
                    // đồng thời tự hồi phục HP tương đương (pB)% Base MaxHP.
                    yield return ApplyStatusFx(UnitStatusFXs.Warcry, skill.pA1, this);
                    yield return Recover(Common.round(UnitConfig.unitInfo.hp * (skill.pB1 / 100f)));
                    break;
                }
                case UnitSkillType.GeoPillars:
                {
                    // Tấn công đối thủ ngẫu nhiên,
                    // gây sát thương DMG = (pA)% ATK + (pB)% ATK * số Địa hình Thủy xung quanh đối thủ.
                    int cellCountWater = target.GetSurroundingCells().Count(c => c.Element == ElementType.Water);
                    var dmgAmount = Common.round((skill.pA1 * liveData.ATK / 100f) +
                                                 (skill.pB1 * liveData.ATK * cellCountWater / 100f));
                    yield return Attack(target, dmgAmount);
                    break;
                }
                case UnitSkillType.HydroAttack:
                {
                    // Tấn công đối thủ ngẫu nhiên, gây sát thương DMG = (pA)% MaxHP.
                    yield return Attack(target, Common.round(skill.pA1 * liveData.MaxHP / 100f));
                    break;
                }
                case UnitSkillType.RazorLeaf:
                {
                    // Tấn công một Unit đối thủ bất kỳ với sát thương DMG = (pA)% ATK,
                    // với (pB)% khả năng gây trạng thái @Slow ((pC) lượt)
                    yield return Attack(target, Common.round(skill.pA1 * liveData.ATK / 100f));
               
                    var canApplyFx = Common.HasPossibility(skill.pB1);
                    if (!canApplyFx) break;

                    yield return target.ApplyStatusFx(UnitStatusFXs.Slow, skill.pC1, this);
                    break;
                }
            }

            yield return null;
        }

        [System.Obsolete]
        private IEnumerator TriggerRuneAction2(UnitSkill skill)
        {
            var liveData = this.LiveData();
            var target = GetRandomUnit(!IsConfusing, except: this);
            var targets = GetUnits(!IsConfusing, except: this);

            switch ((UnitSkillType)skill.type)
            {
                case UnitSkillType.Assassinate:
                {
                    target = GetUnitByPercentHP(!IsConfusing, except: this);
                    if (target is null) yield break;
                    yield return Attack(target, target.LiveData().ATK);
                    break;
                }
                case UnitSkillType.MarkofVengeance:
                {
                    if (target is null) yield break;

                    var rate = Common.random.Next(1, 101);
                    if (rate < skill.pB1)
                    {
                        target.ToggleForAction(false, true);
                        yield return target.ApplyStatusFx(UnitStatusFXs.Vengeance, 1, this);
                        target.ToggleForAction(false, false);
                    }

                    break;
                }
                case UnitSkillType.RestorationMist:
                {
                    target = GetUnitByPercentHP(IsConfusing, except: this);
                    if (target is null) yield break;
                    var recoverHp = Common.round(target.HP * 0.25f);
                    yield return target.Recover(recoverHp);
                    break;
                }
                case UnitSkillType.FuryStrike:
                case UnitSkillType.Flurry:
                case UnitSkillType.Backsplitter:
                case UnitSkillType.MagicalChant:
                case UnitSkillType.MagicBeam:
                case UnitSkillType.MagicSling:
                case UnitSkillType.MadSlap:
                case UnitSkillType.IronClaw:
                case UnitSkillType.AxeSwing:
                case UnitSkillType.LightArrow:
                case UnitSkillType.TidalWave:
                {
                    // Tấn công một mục tiêu ngẫu nhiên với DMG = (pA)% ATK.
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * skill.pA1 / 100f);
                    yield return Attack(target, value);
                    break;
                }
                case UnitSkillType.NotsoFast:
                {
                    // Tấn công mục tiêu có SPD cao nhất bên đối thủ, với DMG = (pA)% ATK.
                    target = GetUnitBySpeed(!IsConfusing, exceptUnit: this);
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * skill.pA1 / 100f);
                    yield return Attack(target, value);
                    break;
                }
                case UnitSkillType.LightningStorm:
                {
                    if (target == null) break;
                    //Tấn công AOE 2 lần:
                    // - lần 1 với DMG = (pA)% SPD 
                    // - lần 2 với DMG = (pB)% SPD.
                    var affectedUnits = BattleCell.GetAOECells(target.CurrentCell.location,
                            new List<int>() { 0, 3, 7, 11 },
                            game01.battleCells)
                        .Values
                        .Where(x => x.HasValidUnit && x.Unit.isEnemy == target.isEnemy)
                        .Select(x => x.Unit);

                    var atkPercentages = new List<int>() { skill.pA1, skill.pB1 };
                    foreach (var value in atkPercentages)
                    {
                        UnitAttackAction = UnitAttackAction.RuneAction2;
                        var atkValue = Common.round(value * liveData.SPD / 100f);
                        yield return Attack(target, dmg: atkValue);
                        foreach (var u in affectedUnits)
                        {
                            if (target.UniqueId == u.UniqueId) continue;
                            StartCoroutine(u.Damage(atkValue, this, isTriggerAttack: true));
                            yield return game01.Helper.Delay(0.2f);
                        }
                    }

                    break;
                }
                case UnitSkillType.Unsheathe:
                {
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * 0.4f);
                    yield return Attack(target, value);
                    value = liveData.ATK;
                    yield return Attack(target, value);
                    break;
                }
                case UnitSkillType.BloodOath:
                {
                    yield return ApplyStatusFx(UnitStatusFXs.Cover, 2, this);
                    break;
                }
                case UnitSkillType.Stealth:
                {
                    yield return ApplyStatusFx(UnitStatusFXs.Invincible, 2, this);
                    break;
                }
                case UnitSkillType.SelfHarm:
                {
                    var value = liveData.ATK;
                    yield return Damage(value, null);
                    break;
                }
                case UnitSkillType.HideThePain:
                {
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * 0.5f);
                    yield return Attack(target, value);
                    yield return ApplyStatusFx(UnitStatusFXs.Reflect, 1, this);
                    break;
                }
                case UnitSkillType.VampiricClaws:
                {
                    if (target is null) yield break;
                    var value = Common.round(HP * 0.1f);
                    StartCoroutine(Damage(value, null));
                    yield return Attack(target);
                    break;
                }
                case UnitSkillType.IsolationPod:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);

                    // Gây trạng thái @Isolation ((pA) lượt) lên toàn bộ đối thủ trên sân với tỷ lệ thành công (pB)%. 
                    // Đối thủ mang trạng thái này sẽ bị bao bọc bởi một lớp bong bóng và bị nhấc bổng lên không trung.
                    foreach (var item in targets)
                    {
                        if (Common.random.Next(101) > skill.pB1) continue;
                        StartCoroutine(item.ApplyStatusFx(UnitStatusFXs.Isolation, skill.pA1, this));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    break;
                }
                case UnitSkillType.Prayer:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                    // Hồi phục cho bản thân một lượng HP tương đương (pA)% MaxHP.
                    yield return Recover(Common.round(skill.pA1 * MaxHp / 100f));
                    break;
                }
                case UnitSkillType.DarkFlame:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);

                    // yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                    // Gây trạng thái @Dark Flame (pA) lượt) lên bản thân.
                    yield return ApplyStatusFx(UnitStatusFXs.DarkFlame, skill.pA1, this);
                    CleanUpSkillFx(true);
                    break;
                }
                case UnitSkillType.IronBeard:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);

                    // Gây trạng thái @Regen (pA) lượt) lên bản thân.
                    yield return ApplyStatusFx(UnitStatusFXs.Regen, skill.pA1, this);
                    break;
                }
                case UnitSkillType.FistComets:
                {
                    if (target == null) break;
                    // Tiêu tốn toàn bộ số @Fury đang có. 
                    // Tấn công một mục tiêu ngẫu nhiên, với sát thương DMG = (pA)% ATK * số lượng fury tiêu tốn.
                    if (!StackableStatuses.ContainsKey(UnitStackableStatus.Fury)) yield break;


                    var orbSpent = StackableStatuses[UnitStackableStatus.Fury].StackingData.currentCount;
                    yield return StackableStatuses[UnitStackableStatus.Fury].Trigger();

                    var text = $"-{orbSpent} Fury";
                    yield return ShowText(text, Color.red, shouldRelay: true);

                    var finalAtkValue = Common.round(orbSpent * (skill.pA1 / 100f) * liveData.ATK);
                    yield return Attack(target, finalAtkValue);
                    break;
                }
                case UnitSkillType.Sacrifire:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);

                    // Hy sinh lượng HP tương đương (pA)% MaxHP, xóa bỏ toàn bộ Debuff cho tất cả Unit đồng minh bao gồm bản thân.
                    yield return this.Damage(Common.round(skill.pA1 * liveData.MaxHP / 100f), null, DamageReason.None,
                        isTriggerAttack: true);
                    targets = GetUnits(IsConfusing);
                    foreach (var battleUnit in targets)
                    {
                        StartCoroutine(battleUnit.ClearDebuffs());
                        yield return game01.Helper.Delay(0.2f);
                    }

                    yield return game01.Helper.Delay(0.3f);
                    break;
                }
                case UnitSkillType.FireServant:
                {
                    // Triệu hồi Troop (ID = (pA)) @Flamengo  tại một ô Địa hình bất kỳ sát cạnh Unit (ưu tiên Địa hình Lửa).
                    /*var cells = GetSurroundingCells().FindAll(c => c.IsAvailable);
                    if (!cells.Any())
                    {
                        yield return ShowText("FAIL RUNE", Color.red);
                        break;
                    }

                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                    var prioritizeCells = cells.FindAll(c => c.Element == ElementType.Fire);
                    var selectedCell = prioritizeCells.Any()
                        ? Common.PickFromList(prioritizeCells)
                        : Common.PickFromList(cells);

                    yield return game01.SpawnTroop(selectedCell, "T-01", isEnemy);
                    break;*/
                    var allys = GetUnits(false, isAliveOnly: true);
                    bool canSummonTroop = true;
                    foreach (var ally in allys)
                    {
                        if (ally.IsSubUnit && ally.Element == ElementType.Fire)
                        {
                            canSummonTroop = false;
                            break;
                        }
                    }

                    if (canSummonTroop)
                    {
                        var cells = GetSurroundingCells().FindAll(c => c.IsAvailable);
                        if (!cells.Any())
                        {
                            yield return ShowText("FAIL RUNE", Color.red);
                            break;
                        }

                        yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                        var prioritizeCells = cells.FindAll(c => c.Element == ElementType.Fire);
                        var selectedCell = prioritizeCells.Any()
                            ? Common.PickFromList(prioritizeCells)
                            : Common.PickFromList(cells);

                        yield return game01.SpawnTroop(selectedCell, "T-01", isEnemy,FxSummon:true);
                    }
                    else
                    {
                        UnitAttackAction = UnitAttackAction.DefaultAction;
                        yield return Attack(target);
                    }

                    break;
                }
                case UnitSkillType.Waterling:
                {
                    // Triệu hồi Troop (ID = (pA)) @Qaterlulu tại một ô Địa hình bất kỳ sát cạnh Unit (ưu tiên Địa hình Nước).
                    /*var cells = GetSurroundingCells().FindAll(c => c.IsAvailable);
                    if (!cells.Any())
                    {
                        yield return ShowText("FAIL RUNE", Color.red);
                        break;
                    }

                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                    var prioritizeCells = cells.FindAll(c => c.Element == ElementType.Water);
                    var selectedCell = prioritizeCells.Any()
                        ? Common.PickFromList(prioritizeCells)
                        : Common.PickFromList(cells);

                    yield return game01.SpawnTroop(selectedCell, "T-04", isEnemy);
                    break;*/
                    var allys = GetUnits(false, isAliveOnly: true);
                    bool canSummonTroop = true;
                    foreach (var ally in allys)
                    {
                        if (ally.IsSubUnit && ally.Element == ElementType.Water)
                        {
                            canSummonTroop = false;
                            break;
                        }
                    }

                    if (canSummonTroop)
                    {
                        var cells = GetSurroundingCells().FindAll(c => c.IsAvailable);
                        if (!cells.Any())
                        {
                            yield return ShowText("FAIL RUNE", Color.red);
                            break;
                        }

                        yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                        var prioritizeCells = cells.FindAll(c => c.Element == ElementType.Water);
                        var selectedCell = prioritizeCells.Any()
                            ? Common.PickFromList(prioritizeCells)
                            : Common.PickFromList(cells);

                        yield return game01.SpawnTroop(selectedCell, "T-04", isEnemy,FxSummon:true);
                    }
                    else
                    {
                        UnitAttackAction = UnitAttackAction.DefaultAction;
                        yield return Attack(target);
                    }

                    break;
                }
                case UnitSkillType.SonOfTheForest:
                {
                    // Triệu hồi Troop (ID = (pA)) @Airbas tại một ô Địa hình bất kỳ sát cạnh Unit (ưu tiên Địa hình Gió).
                    /*var cells = GetSurroundingCells().FindAll(c => c.IsAvailable);
                    if (!cells.Any())
                    {
                        yield return ShowText("FAIL RUNE", Color.red);
                        break;
                    }

                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                    var prioritizeCells = cells.FindAll(c => c.Element == ElementType.Wind);
                    var selectedCell = prioritizeCells.Any()
                        ? Common.PickFromList(prioritizeCells)
                        : Common.PickFromList(cells);

                    yield return game01.SpawnTroop(selectedCell, "T-02", isEnemy);
                    break;*/
                    var allys = GetUnits(false, isAliveOnly: true);
                    bool canSummonTroop = true;
                    foreach (var ally in allys)
                    {
                        if (ally.IsSubUnit && ally.Element == ElementType.Wind)
                        {
                            canSummonTroop = false;
                            break;
                        }
                    }

                    if (canSummonTroop)
                    {
                        var cells = GetSurroundingCells().FindAll(c => c.IsAvailable);
                        if (!cells.Any())
                        {
                            yield return ShowText("FAIL RUNE", Color.red);
                            break;
                        }

                        yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                        var prioritizeCells = cells.FindAll(c => c.Element == ElementType.Wind);
                        var selectedCell = prioritizeCells.Any()
                            ? Common.PickFromList(prioritizeCells)
                            : Common.PickFromList(cells);

                        yield return game01.SpawnTroop(selectedCell, "T-02", isEnemy,FxSummon:true);
                    }
                    else
                    {
                        UnitAttackAction = UnitAttackAction.DefaultAction;
                        yield return Attack(target);
                    }

                    break;
                }

                case UnitSkillType.Earthling:
                {
                    /*Triệu hồi Troop (ID = (pA)) @Rocky tại một ô Địa hình bất kỳ sát cạnh Unit (ưu tiên Địa hình Đất).
                        Nếu đã có Troop đồng minh này trên sân, Unit sẽ thực hiện hành động mặc định thay vì triệu hồi.*/
                    var allys = GetUnits(false, isAliveOnly: true);
                    bool canSummonTroop = true;
                    foreach (var ally in allys)
                    {
                        if (ally.IsSubUnit && ally.Element == ElementType.Earth)
                        {
                            canSummonTroop = false;
                            break;
                        }
                    }

                    if (canSummonTroop)
                    {
                        var cells = GetSurroundingCells().FindAll(c => c.IsAvailable);
                        if (!cells.Any())
                        {
                            yield return ShowText("FAIL RUNE", Color.red);
                            break;
                        }

                        yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);
                        var prioritizeCells = cells.FindAll(c => c.Element == ElementType.Earth);
                        var selectedCell = prioritizeCells.Any()
                            ? Common.PickFromList(prioritizeCells)
                            : Common.PickFromList(cells);

                        yield return game01.SpawnTroop(selectedCell, "T-03", isEnemy,FxSummon:true);
                    }
                    else
                    {
                        UnitAttackAction = UnitAttackAction.DefaultAction;
                        yield return Attack(target);
                    }

                    break;
                }
                case UnitSkillType.PowerSurge:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill2);

                    // Gây trạng thái @Steel ((pA) lượt) lên tất cả đồng minh bao gồm bản thân.
                    // Có (pB)% khả năng gây thêm trạng thái @Berserk ((pC) lượt) lên mỗi mục tiêu.
                    targets = GetUnits(IsConfusing);

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Steel, skill.pA1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Steel, skill.pA1, this);
                    }

                    var canApply2 = Common.HasPossibility(skill.pB1);
                    if (!canApply2) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Berserk, skill.pC1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Berserk, skill.pC1, this);
                    }

                    break;
                }
                case UnitSkillType.ReflectUp:
                {
                    // Trao (pA) @Riposte cho tất cả Unit đồng minh bao gồm bản thân.
                    /*targets =  GetUnits(!IsConfusing);
                    for (var i = 0; i < targets!.Count; i ++)
                    {
                        target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Riposte, -1,null,skill.pA1));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }
                        yield return target.ApplyStatusFx(UnitStatusFXs.Riposte ,-1,null, skill.pA1);
                    }*/

                    targets = GetUnits(false, true);

                    foreach (var ally in targets)
                    {
                        StartCoroutine(ally.ApplyStatusFx(UnitStatusFXs.Riposte, -1, null, skill.pA1));
                        yield return game01.Helper.Delay(0.2f);
                    }
                    CleanUpSkillFx(true);
                    break;
                }
                case UnitSkillType.FreezingCry:
                {
                    // Tấn công tất cả Unit đối thủ với DMG = (pA)% ATK, và có (pB)%
                    // khả năng gây trạng thái @Deaf ((pC) lượt) lên mỗi mục tiêu.
                    yield return Attack(targets, Common.round(skill.pA1 * liveData.ATK / 100f));
                   
                    for (var i = 0; i < targets!.Count; i++)
                    {
                        target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Deaf, skill.pC1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }
                        var canApply = Common.HasPossibility(skill.pB1);
                        if (!canApply) continue;
                        yield return target.ApplyStatusFx(UnitStatusFXs.Deaf, skill.pC1, this);
                    }

                    break;
                }
            }

            yield return null;
        }

        [System.Obsolete]
        private IEnumerator TriggerRuneAction3(UnitSkill skill)
        {
            var liveData = this.LiveData();
            var target = GetRandomUnit(!IsConfusing, except: this);
            var targets = GetUnits(!IsConfusing, except: this);

            switch ((UnitSkillType)skill.type)
            {
                case UnitSkillType.Tsunami:
                {
                    yield return AttackByPercentage(target, skill.pA1);
                    break;
                }
                case UnitSkillType.ThousandBlades:
                {
                    if (target is null) yield break;
                    var surroundingCells = BattleCell.GetAOECells(target.CurrentCell.location,
                        new List<int>() { 0, 1, 7 },
                        game01.battleCells);
                    foreach (var item in surroundingCells.Values)
                    {
                        if (item.Unit is null) continue;
                        if (item.Unit.isEnemy == isEnemy) continue;
                        yield return Attack(item.Unit);
                    }

                    break;
                }
                case UnitSkillType.HadesOrder:
                {
                    yield return ApplyStatusFx(UnitStatusFXs.HadesOrder, 1, this);
                    break;
                }
                case UnitSkillType.Kneedrop:
                case UnitSkillType.TimeBender:
                case UnitSkillType.StripofFlesh:
                case UnitSkillType.WolfenBite: //evil chant
                case UnitSkillType.Lancelot:
                case UnitSkillType.MagicBubble:
                case UnitSkillType.MindSpinner:
                case UnitSkillType.NorthWind:
                case UnitSkillType.TongueSplitter:
                case UnitSkillType.DeepCut:
                case UnitSkillType.SparrowShot:
                {
                    var effects = new List<RSGameSocketActionUnitApplyStatusFx>();

                    switch ((UnitSkillType)skill.type)
                    {
                        case UnitSkillType.DeepCut:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Sleep, turn = skill.pC1 });
                            break;
                        case UnitSkillType.TongueSplitter:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Disarm, turn = skill.pC1 });
                            break;
                        case UnitSkillType.NorthWind:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Slow, turn = skill.pC1 });
                            break;
                        case UnitSkillType.Kneedrop:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Weak, turn = skill.pC1 });
                            break;
                        case UnitSkillType.TimeBender:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Slow, turn = skill.pC1 });
                            break;
                        case UnitSkillType.StripofFlesh:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Disarm, turn = skill.pC1 });
                            break;
                        case UnitSkillType.WolfenBite:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Poison, turn = skill.pC1 });
                            break;
                        case UnitSkillType.Lancelot:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Disarm, turn = skill.pC1 });
                            break;
                        case UnitSkillType.MagicBubble:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Sleep, turn = skill.pC1 });
                            break;
                        case UnitSkillType.MindSpinner:
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Confused, turn = skill.pC1 });
                            break;
                        case UnitSkillType.SparrowShot:
                            target = null;
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Slow, turn = skill.pC1 });
                            effects.Add(new RSGameSocketActionUnitApplyStatusFx()
                                { status = UnitStatusFXs.Weak, turn = skill.pC1 });
                            break;
                    }

                    yield return AttackAndApplyEffect(target, skill.pA1, skill.pB1, effects,
                        (int)AttackActionType.Skill3);
                    break;
                }
                case UnitSkillType.TrueFace:
                {
                    var value = Common.round(liveData.ATK * 0.5f);
                    foreach (var item in targets)
                    {
                        yield return Attack(item, value);

                        if (item.IsDead) continue;
                        item.ToggleForAction(false, true);
                        yield return item.ApplyStatusFx(UnitStatusFXs.Slow, 1, this);
                        item.ToggleForAction(false, false);
                    }

                    break;
                }
                case UnitSkillType.BannerOfWar:
                {
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * 0.5f);
                    yield return Attack(target, value);
                    var surroundingCells = BattleCell.GetAOECells(target.CurrentCell.location,
                        new List<int>() { -9, 9, 0, 3, -3 },
                        game01.battleCells);
                    foreach (var item in surroundingCells.Values)
                    {
                        if (item.Unit is null) continue;
                        if (item.Unit.IsDead) continue;
                        yield return Attack(item.Unit, value);
                    }

                    break;
                }
                case UnitSkillType.ChopChop:
                {
                    foreach (var item in GetUnits(IsConfusing ? true : false, true, this))
                    {
                        item.ToggleForAction(false, true);
                        yield return item.ApplyStatusFx(UnitStatusFXs.Haste, 2, this);
                        item.ToggleForAction(false, false);
                    }

                    break;
                }
                case UnitSkillType.Exhale:
                {
                    yield return ApplyStatusFx(UnitStatusFXs.Cover, 1, this);
                    yield return ApplyStatusFx(UnitStatusFXs.Regen, 2, this);
                    break;
                }
                case UnitSkillType.LightningChain:
                {
                    // Phóng luồng điện để Tấn công Unit mục tiêu và 
                    // một Unit khác sát bên cạnh mục tiêu đó (nếu có) với DMG = (pA)% SPD.
                    if (target is null) yield break;
                    var atkValue = Common.round(LiveData().SPD * skill.pA1 / 100f);
                    var nearbyUnits = target.CurrentCell.GetSurroundingUnits(isEnemyOnly: true);
                    yield return Attack(target, atkValue);

                    if (nearbyUnits.Count > 0)
                    {
                        target = nearbyUnits[Common.random.Next(0, nearbyUnits.Count)];
                        yield return target.Damage(atkValue, null, isTriggerAttack: true,
                            damageReason: GetDamageReason(AttackActionType.Skill3));
                    }

                    break;
                }
                case UnitSkillType.LotusBlade:
                {
                    if (target is null) yield break;
                    yield return Attack(target, Common.round(liveData.ATK * 0.6f));
                    var surroundingCells = BattleCell.GetAOECells(target.CurrentCell.location,
                        new List<int>() { 1, 5, 9 },
                        game01.battleCells);
                    foreach (var item in surroundingCells.Values)
                    {
                        if (item.Unit is null) continue;
                        if (item.Unit.IsDead) continue;
                        yield return Attack(item.Unit, Common.round(liveData.ATK * 0.6f));
                    }

                    break;
                }
                case UnitSkillType.CallOfIsothorpe:
                {
                    var spiritCells = game01.battleCells
                        .Where(x => x.Spirit != null && x.Spirit.IsEnemy == isEnemy)
                        .ToList();
                    if (spiritCells.Count == 0) yield break;
                    foreach (var item in spiritCells)
                    {
                        item.ToggleForAction(false, true);
                        item.Spirit.PhaseTurnLeft += 2;
                        yield return game01.Helper.Delay(0.3f);
                        item.ToggleForAction(false, false);
                    }

                    break;
                }
                case UnitSkillType.Mug:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);

                    // Tấn công mục tiêu với DMG = (pA)% ATK và cướp toàn bộ Buff hiện có của mục tiêu, 
                    // với tỷ lệ cướp thành công mỗi Buff là (pB)%. 
                    // Mỗi Buff cướp được sẽ được gây lên một Unit đồng minh bất kỳ.

                    var allyUnit = GetRandomUnit(IsConfusing, true, except: this);
                    if (target is null || allyUnit is null) yield break;
                    var value = Common.round(liveData.ATK * (skill.pA1 / 100f));
                    var tmpList = new List<UnitStatusFXs>();

                    target.ToggleForAction(false, true);
                    foreach (var item in target.ApplyingStatusFxs.Keys)
                    {
                        if (Common.random.Next(101) >= skill.pB1) continue;
                        tmpList.Add(item);
                    }

                    foreach (var item in tmpList)
                    {
                        allyUnit.ToggleForAction(false, true);
                        StartCoroutine(allyUnit.ApplyStatusFx(item, (int)target.ApplyingStatusFxs[item].turn, this));
                        target.RemoveStatusFxs(new List<UnitStatusFXs> { item });
                        allyUnit.ToggleForAction(false, false);

                        allyUnit = GetRandomUnit(IsConfusing, true, except: this);
                    }

                    target.ToggleForAction(false, false);
                    break;
                }
                case UnitSkillType.Possession:
                {
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * 0.25f);
                    for (var i = 0; i < 3; i++)
                    {
                        yield return Attack(target, value);
                        target = GetRandomUnit(!IsConfusing, except: this);
                    }

                    break;
                }
                case UnitSkillType.NukeButton:
                {
                    if (target is null) yield break;

                    var nukeBombData = new Dictionary<BattleCell, bool>();

                    var value = Common.round(liveData.ATK * 0.7f);
                    yield return Attack(target, value);

                    var surroundingCells = BattleCell.GetAOECells(target.CurrentCell.location,
                        new List<int>() { 1, 3, 5, 7, 9, 11 },
                        game01.battleCells);

                    foreach (var item in surroundingCells)
                    {
                        if (item.Value.HasValidUnit) continue;
                        item.Value.PlacePlanBomb(this, UnitSkillType.NukeButton);
                        nukeBombData.Add(item.Value, false);
                    }

                    if (_plantedBomb is null)
                        _plantedBomb = new Dictionary<UnitSkillType, Dictionary<BattleCell, bool>>();
                    _plantedBomb.Add(UnitSkillType.NukeButton, nukeBombData);
                    break;
                }
                case UnitSkillType.Fellowship:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);
                    // Gây trạng thái @HP Connection ((pA) lượt) cho mọi Unit đồng minh.
                    var allies = GetUnits(isEnemyOnly: false);
                    allies.Remove(this);
                    allies.Insert(0, this);
                    foreach (var u in allies)
                    {
                        StartCoroutine(u.ApplyStatusFx(UnitStatusFXs.HpConnection, skill.pA1,this));
                        yield return game01.Helper.Delay(0.4f);
                    }

                    break;
                }
                case UnitSkillType.SweetNectar:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);
                    if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.BirdServant)) yield break;
                    var value = (int)ApplyingStatusFxs[UnitStatusFXs.BirdServant].turn;
                    value = Common.round(liveData.ATK * 0.3f) * value;
                    foreach (var item in GetUnits(IsConfusing, true, this))
                    {
                        StartCoroutine(item.Recover(value));
                    }

                    RemoveStatusFxs(new List<UnitStatusFXs> { UnitStatusFXs.BirdServant });
                    break;
                }
                case UnitSkillType.TasteThePain:
                {
                    target = GetRandomUnit(IsConfusing, true, except: this);
                    if (target is null) yield break;
                    foreach (var item in GetUnits(IsConfusing, true, this))
                    {
                        yield return ApplyStatusFx(UnitStatusFXs.Reflect, 1, this);
                        if (Common.random.Next(0, 100) < 50) print("No luck to apply TastethePain>Warcry");
                        else yield return ApplyStatusFx(UnitStatusFXs.Warcry, 1, this);
                    }

                    break;
                }

                case UnitSkillType.Bloodthirst:
                {
                    if (target is null) yield break;
                    var value = Common.round(liveData.ATK * 1.2f);
                    yield return Attack(target, value);
                    value = Common.round(HP * 0.2f);
                    yield return Recover(value);
                    break;
                }

                case UnitSkillType.SuddenBurst:
                {
                    // Tấn công một đối thủ ngẫu nhiên, nhưng ưu tiên đối thủ có trạng thái @Isolation, 
                    // với sát thương DMG = (pA)% ATK. 
                    // Sát thương sẽ được tăng tương ứng với (pB)% ATK nếu mục tiêu mang trạng thái . 
                    // Trạng thái  sau đó sẽ bị hủy bỏ.
                    if (targets == null || targets.Count <= 0)
                    {
                        break;
                    }
                    var shuffledEnemies = Common.Shuffle(targets);
                    // Prioritize enemy with Isolation fx affected
                    var selectedEnemy =
                        shuffledEnemies.FirstOrDefault(u => u.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Isolation))
                        ?? shuffledEnemies.First();
                    if (selectedEnemy == null) break;
                    var atkPercentageBonus = skill.pA1;
                    if (selectedEnemy.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Isolation))
                    {
                        atkPercentageBonus += skill.pB1;
                    }

                    var atkValue = Common.round(liveData.ATK * atkPercentageBonus / 100f);

                    yield return Attack(selectedEnemy, atkValue);

                    // Remove status fx if available
                    try
                    {
                        selectedEnemy.RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Isolation });
                    }
                    catch (Exception e)
                    {
                        Debug.LogError(e.Message);
                    }
                    break;
                }

                case UnitSkillType.SuicideCharge:
                {
                    target = GetUnitByPercentHP(!IsConfusing, except: this, false);
                    if (target is null) yield break;
                    var bombCounter = ApplyingStatusFxs.ContainsKey(UnitStatusFXs.BodyBomb)
                        ? (int)ApplyingStatusFxs[UnitStatusFXs.BodyBomb].turn
                        : 0;
                    var value = Common.round(liveData.ATK * 1.0f) * bombCounter;
                    yield return Attack(target, value);

                    value = Common.round(liveData.ATK * 0.4f) * bombCounter;
                    var surroundingCells = BattleCell.GetAOECells(target.CurrentCell.location,
                        new List<int>() { 1, 3, 5, 7, 9, 11 },
                        game01.battleCells);
                    foreach (var item in surroundingCells.Values)
                    {
                        if (item.Unit is null) continue;
                        yield return Attack(target, value);
                    }

                    value = Common.round(liveData.ATK * 0.3f) * bombCounter;
                    yield return Damage(value, null);
                    break;
                }

                case UnitSkillType.BodySwap:
                {
                    if (target is null) yield break;
                    yield return ApplyStatusFx(UnitStatusFXs.BodySwap, 3, this);
                    yield return ProcessBodySwap(target);
                    break;
                }
                case UnitSkillType.GraceOfTheSun:
                {
                    // yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);
                    //     Logger.Info("GraceOfTheSun!!!", StackableStatuses[StackableStatusType.HealingOrb].currentCount.ToString());


                    // Hồi phục cho toàn bộ đồng minh bao gồm bản thân một lượng HP tương ứng với
                    // (pA)% Base MaxHP của đối tượng * số lượng Healing Orb mà Unit có.
                    // Sau đó xỏa bỏ toàn bộ @Healing Orb.
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);
                    if (!StackableStatuses.ContainsKey(UnitStackableStatus.HealingOrb)) break;

                    // game01.LogStackingStatus(
                    //     this, 
                    //     StackableStatusActionType.Set, 
                    //     StackableStatusType.HealingOrb,
                    //     StackableStatuses[StackableStatusType.HealingOrb]); 

                    var orbSpent = StackableStatuses[UnitStackableStatus.HealingOrb].StackingData.currentCount;
                    yield return StackableStatuses[UnitStackableStatus.HealingOrb].Trigger();

                    yield return ShowText($"-{orbSpent} orbs", Color.green, shouldRelay: true);

                    var allies = GetUnits(isEnemyOnly: false);
                    foreach (var u in allies)
                    {
                        StartCoroutine(
                            u.Recover(Common.round(orbSpent * (skill.pA1 / 100f) * u.UnitConfig.unitInfo.hp)));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    break;
                }
                case UnitSkillType.MountainEngineer:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);

                    // Biến đổi nhiều nhất (pA) ô Địa hình không phải là 
                    // Địa hình Mountains (Lv1 hoặc 2) xung quanh bản thân thành Địa hình @Lv.2 Mountains. 
                    // Địa hình lớn (lv3) không thể bị ảnh hưởng.
                    var surroundingCells = CurrentCell.GetSurroundingCells(
                        hasUnitOnly: false,
                        excludeElements: new List<ElementType>
                        {
                            ElementType.Earth,
                        }, isAvailableOnly: true);
                    foreach (var cell in Common.GetSampleFromList(surroundingCells, skill.pA1))
                    {
                        cell.Transform(ElementType.Earth, 2, skipDuplicate: true);
                        yield return (Common.ShakeCamera(0.25f, 0, 10)); 
                      
                    }

                    yield return game01.Helper.Delay(0.5f);
                    break;
                }
                case UnitSkillType.Hellfire:
                {
                    // Gây sát thương đơn lên mục tiêu ngẫu nhiên, với DMG = (pA)% ATK + (pB)% * số ô Địa hình Lửa xung quanh
                    var cellCount = GetSurroundingCells().Count(c => c.Element == ElementType.Fire);
                    var dmgAmount = Common.round((cellCount * skill.pB1 * liveData.ATK / 100f) +
                                                 (skill.pA1 * liveData.ATK / 100f));
                    // Debug.Log("khoa check var:"+(cellCount * skill.pB1 * liveData.ATK / 100f)+"/"+(skill.pA1 * liveData.ATK / 100f));
                    yield return Attack(target, dmgAmount);

                    break;
                }
                case UnitSkillType.DarkTransform:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);

                    // Biến đổi nhiều nhất (pA) ô Địa hình không phải là Địa hình Lửa (Lv1 hoặc 2)
                    // xung quanh bản thân thành Địa hình @Lv.2 Lava. Địa hình lớn không thể bị ảnh hưởng.
                    var surroundingCells = CurrentCell.GetSurroundingCells(
                        hasUnitOnly: false,
                        excludeElements: new List<ElementType>
                        {
                            ElementType.Fire,
                        }, isAvailableOnly: true);
                    foreach (var cell in Common.GetSampleFromList(surroundingCells, skill.pA1))
                    {
                        cell.Transform(ElementType.Fire, 2, skipDuplicate: true);
                        yield return (Common.ShakeCamera(0.25f, 0, 10)); 
                    }

                    yield return game01.Helper.Delay(0.3f);
                    break;
                }
                case UnitSkillType.Aquaform:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);

                    // Biến đổi nhiều nhất (pA) ô Địa hình không phải là Địa hình Nước (Lv1 hoặc 2)
                    // xung quanh bản thân thành Địa hình @Lv.2 Waters. Địa hình lớn không thể bị ảnh hưởng.
                    var surroundingCells = CurrentCell.GetSurroundingCells(
                        hasUnitOnly: false,
                        excludeElements: new List<ElementType>
                        {
                            ElementType.Water,
                        }, isAvailableOnly: true);
                    foreach (var cell in Common.GetSampleFromList(surroundingCells, skill.pA1))
                    {
                        cell.Transform(ElementType.Water, 2, skipDuplicate: true);
                        yield return game01.Helper.Delay(0.2f);
                    }

                    yield return game01.Helper.Delay(0.3f);
                    break;
                }
                case UnitSkillType.AntiGravity:
                {
                    // Gây sát thương DMG = (pA)% ATK và có (pB)% khả năng gây trạng thái @Slow ((pC) lượt) lên tất cả Unit đối thủ.
                    yield return Attack(targets, Common.round(skill.pA1 * liveData.ATK / 100f));

                    var canApplyFx = Common.HasPossibility(skill.pB1);
                    if (!canApplyFx) break;

                    for (var i = 0; i < targets!.Count; i++)
                    {
                        target = targets[i];
                        if (i < targets.Count - 1)
                        {
                            StartCoroutine(target.ApplyStatusFx(UnitStatusFXs.Slow, skill.pC1, this));
                            yield return game01.Helper.Delay(0.2f);
                            continue;
                        }

                        yield return target.ApplyStatusFx(UnitStatusFXs.Slow, skill.pC1, this);
                    }

                    break;
                }
                case UnitSkillType.Aquablast:
                {
                    // Tấn công tất cả Unit đối thủ trên sân, gây sát thương DMG = (pA)% ATK + (pB)% ATK * %HP đã mất của Unit.
                    var dmgAmount = Common.round((skill.pA1 * liveData.ATK / 100f)
                                                 + ((skill.pB1 * liveData.ATK / 100f)
                                                    * (1 - liveData.PercentHP) * 100));
                    //  Debug.Log("khoa check in Aquablast:"+(skill.pA1 * liveData.ATK / 100f) +"+"+(skill.pB1 * liveData.ATK / 100f) +"*"+ (1 - liveData.PercentHP)*100);
                    yield return Attack(targets, dmgAmount);
                    break;
                }
                case UnitSkillType.VenomStrike:
                {
                    // Tấn công một Unit đối thủ ngẫu nhiên, gây sát thương DMG = (pA)% ATK + (pB)% ATK * số Debuff mục tiêu đang mang.
                    if (target == null) yield break;
                    var holdingDebuffCount = target.ApplyingStatusFxs.Count(s => { return !s.Value.isBuff; });
                    Logger.Info(skill.type.ToString() + "-> DEbuff count", holdingDebuffCount.ToString());
                    var dmgAmount = Common.round((skill.pA1 * liveData.ATK / 100f) +
                                                 ((skill.pB1 * liveData.ATK / 100f) * holdingDebuffCount));
                    yield return Attack(target, dmgAmount);
                    break;
                }
                case UnitSkillType.SleepMist:
                {
                    // Tấn công một Unit đối thủ ngẫu nhiên, gây sát thương DMG = (pA)% ATK
                    // và gây trạng thái @Sleep ((pB) lượt) với (pC)% khả năng thành công.
                    yield return Attack(target, Common.round(skill.pA1 * liveData.ATK / 100f));

                    var canApplyFx = Common.HasPossibility(skill.pC1);
                    if (!canApplyFx) break;

                    yield return target.ApplyStatusFx(UnitStatusFXs.Sleep, skill.pB1, this);
                    break;
                }
                case UnitSkillType.CombatStim:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);
                    // Hồi phục HP cho bản thân tương ứng (pA)% MaxHP, đồng thời nhận trạng thái @Berserk ((pB) lượt)
                    yield return Recover(Common.round(skill.pA1 * liveData.MaxHP / 100f));
                    yield return ApplyStatusFx(UnitStatusFXs.Berserk, skill.pB1, this);
                    break;
                }
                case UnitSkillType.WillToFight:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);

                    // Trao trạng thái @Barricaded ((pA) lượt) cho tất cả Unit đồng minh bao gồm bản thân.
                    targets = GetUnits(IsConfusing);
                    if (targets.Count != 0)
                    {
                        foreach (var ally in targets)
                        {
                            StartCoroutine(ally.ApplyStatusFx(UnitStatusFXs.Barricaded, skill.pA1, this));
                            yield return game01.Helper.Delay(0.2f);
                        }
                    }


                    break;
                }
                case UnitSkillType.Bombard:
                {
                    // Tấn công tất cả Unit đối thủ trên sân, gây sát thương DMG = (pA)% ATK.
                    // Các mục tiêu mạng trạng thái @Marked nhận thêm sát thương tương ứng (pB)% ATK.
                    var markedTargets = targets.FindAll(u => u.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Marked));
              
                    yield return Attack(targets, Common.round(skill.pA1 * liveData.ATK / 100f));
                    foreach (var battleUnit in markedTargets)
                    {
                       
                        StartCoroutine(battleUnit.Damage(Common.round(skill.pB1 * liveData.ATK / 100f), this));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    if (markedTargets.Any()) yield return game01.Helper.Delay(0.3f);
                    

                    break;
                }
                case UnitSkillType.Overload:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);
                    // Hy sinh (pA)% MaxHP của bản thân để nổ tung,
                    // gây sát thương DMG = (pB)% ATK + (pC)% ATK * số lượt đã trôi qua cho tất cả Unit đối thủ trên sân.
                    var dmgAmount = Common.round((skill.pC1 * liveData.ATK * (game01.CurrentTurn - 1) / 100f) +
                                                 (skill.pB1 * liveData.ATK / 100f));
                    yield return this.DamageBegin(Common.round(skill.pA1 * liveData.MaxHP / 100f), null, DamageReason.None,
                        isTriggerAttack: true);
                    foreach (var battleUnit in targets)
                    {
                        StartCoroutine(battleUnit.Damage(dmgAmount, this, DamageReason.FireTornado));
                        yield return game01.Helper.Delay(0.2f);
                    }

                    yield return game01.Helper.Delay(0.3f);
                    yield return this.DamageEnd();
                    break;
                }
                
                case UnitSkillType.Typhoon:
                {
                    // Tấn công tất cả Unit đối thủ trên sân, gây sát thương DMG = (pA)% CurrentHP, sau đó hy sinh (pB)% Current HP.
                    yield return Attack(targets, Common.round(skill.pA1 * liveData.LiveHP / 100f));
                    yield return this.Damage(Common.round(skill.pB1 * liveData.LiveHP / 100f), null, DamageReason.None,
                        isTriggerAttack: true);
                    break;
                }
                case UnitSkillType.ColdWind:
                {
                    // Tấn công tất cả Unit đối thủ với DMG = (pA)% ATK, và xóa toàn bộ Buff của các Unit đối thủ.
                    yield return Attack(targets, Common.round(skill.pA1 * liveData.ATK / 100f));
                    
                    foreach (var battleUnit in targets)
                    {
                        yield return (battleUnit.ClearBuffs());
                        yield return game01.Helper.Delay(0.2f);
                    }

                    yield return game01.Helper.Delay(0.3f);
                    break;
                }
                case UnitSkillType.RealityBending:
                {
                    yield return ShowBattleAction(attackActionType: AttackActionType.Skill3);

                    // Biến đổi nhiều nhất (pA) ô Địa hình không phải là Địa hình Forest (Lv1 hoặc 2)
                    // xung quanh bản thân thành Địa hình @Lv.2 Forest. Địa hình lớn không thể bị ảnh hưởng.
                    var surroundingCells = CurrentCell.GetSurroundingCells(
                        hasUnitOnly: false,
                        excludeElements: new List<ElementType>
                        {
                            ElementType.Wind,
                        }, isAvailableOnly: true);
                    foreach (var cell in Common.GetSampleFromList(surroundingCells, skill.pA1))
                    {
                        cell.Transform(ElementType.Wind, 2, skipDuplicate: true);
                        yield return game01.Helper.Delay(0.2f);
                    }

                    yield return game01.Helper.Delay(0.5f);
                    break;
                }
            }

            yield return null;
        }

        /// <summary>
        /// Trigger unit skill action
        /// </summary>
        [System.Obsolete]
        public IEnumerator SkillAction(UnitAttackAction actionType)
        {
            yield return SkillAction(GetUnitSkill(actionType));
        }

        [System.Obsolete]
        public IEnumerator SkillAction(UnitSkill customSkill = null)
        {
            if (customSkill == null)
            {
                Logger.InvalidInfo("SkillAction", "Skill not found!");
            }

            ;
            Logger.ValidInfo("SkillAction", customSkill?.type.ToString());
            if (IsDead) yield break;
            if (game01 is null) yield break;

            var enemy = GetRandomUnit(!IsConfusing, except: this);
            var enemies = GetUnits(!IsConfusing, except: this);

            var liveData = this.LiveData();
            var currentSkill = customSkill ?? GetSelectedUnitSkill();
            if (currentSkill is null) yield break;

            var currentSkillType = (UnitSkillType)currentSkill.type;
            yield return TriggerSkillAction(GetUnitAttackAction(currentSkill.slot), currentSkill);

            // ? DEPRECATED
            switch (currentSkillType)
            {
                // case UnitSkillType.GoldenFlock:
                // {
                // 	if (enemy is null) yield break;
                // 	value = Common.round(liveData.ATK * 0.8f);
                // 	foreach (var item in ApplyingStatusFxs.Keys)
                // 	{
                // 		if (item != UnitStatusFXs.BirdServant) continue;
                // 		value += ApplyingStatusFxs[item].turn * Common.round(liveData.ATK * 0.02f);
                // 	}

                // 	yield return Attack(enemy, value);

                // 	enemy = GetUnitByPercentHP(IsConfusing, except: this);
                // 	if (enemy is null) yield break;
                // 	ToggleForAction(true, true);
                // 	yield return enemy.Recover(value);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.DominanceAssertion:
                // {
                // 	ToggleForAction(true, true);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Warcry, 3, this);
                // 	value = Common.round(liveData.MaxHP * 0.05f);
                // 	yield return Recover(value);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.KnightsCreed:
                // {
                // 	ToggleForAction(true, true);
                // 	value = Common.round(liveData.MaxHP * (liveData.LiveHP < 20 ? 0.2f : 0.15f));
                // 	yield return Recover(value);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.ShadowCloak:
                // {
                // 	ToggleForAction(true, true);
                // 	yield return ApplyStatusFx(UnitStatusFXs.ShadowCloak, 2, this);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.SuppressthePain:
                // {
                // 	if (enemy is null) yield break;
                // 	value = Common.round(liveData.ATK * 0.55f);
                // 	ToggleForAction(true, true);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Block, 1, this, 5);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Reflect, 2, this);
                // 	yield return Attack(enemy, value);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.Hyperfocus:
                // {
                // 	ToggleForAction(true, true);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Steel, 2, this);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Haste, 2, this);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.InfernalCreed:
                // {
                // 	ToggleForAction(true, true);
                // 	yield return ApplyStatusFx(UnitStatusFXs.InfernalCreed, 1, this, atk: 0.6f);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.Spark:
                // {
                // 	ToggleForAction(true, true);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Haste, 2, this);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Critical, 2, this, 10);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.ZealotStrike:
                // {
                // 	if (enemy is null) yield break;
                // 	ToggleForAction(true, true);
                // 	value = game01.battleCells.Count(x => x.Spirit != null);
                // 	value = Common.round(liveData.ATK * 0.75f * (value == 0 ? 0.5f : value));
                // 	yield return Attack(enemy, value);
                // 	if (Common.random.Next(0, 100) > 60) print("No luck to apply ZealotStrike>PrimalFear");
                // 	else yield return ApplyStatusFx(UnitStatusFXs.PrimalFear, 2, this);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.BombTraps:
                // {
                // 	ToggleForAction(true, true);
                // 	enemy = GetRandomUnit(IsConfusing, true, except: this);
                // 	if (enemy != null)
                // 	{
                // 		enemy.ToggleForAction(false, true);
                // 		yield return enemy.ApplyStatusFx(UnitStatusFXs.BombTrap, -1, this, atk: 0.7f);
                // 		enemy.ToggleForAction(false, false);
                // 	}

                // 	yield return ApplyStatusFx(UnitStatusFXs.BombTrap, -1, this, atk: 0.7f);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.HeavenlyNectar:
                // {
                // 	if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.BirdServant)) value = 0;
                // 	else value = (int)ApplyingStatusFxs[UnitStatusFXs.BirdServant].turn;
                // 	value = Common.round(liveData.ATK * 0.3f * (value == 0 ? 0.5f : value));

                // 	ToggleForAction(true, true);
                // 	if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.BirdServant))
                // 	{
                // 		yield return extractEffectStatus(UnitStatusFXs.BirdServant);
                // 	}

                // 	foreach (var item in GetUnits(IsConfusing))
                // 	{
                // 		yield return item.Recover(value);
                // 	}

                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.DivineChain:
                // {
                // 	if (enemy is null) yield break;
                // 	ToggleForAction(true, true);
                // 	value = Common.round(liveData.SPD * 1.0f);
                // 	yield return Attack(enemy, value);

                // 	enemies.Clear();
                // 	surroundingCells = BattleCell.GetAOECells(enemy.CurrentCell.location, new List<int>() { 1, 3, 5, 7, 9, 11 },
                // 		game01.battleCells);
                // 	foreach (var item in surroundingCells)
                // 	{
                // 		if (item.Value.unit is null) continue;
                // 		enemies.Add(item.Value.unit);
                // 	}

                // 	value = Common.round(liveData.SPD * 0.8f);
                // 	if (enemies.Count > 0) enemy = enemies[Common.random.Next(0, enemies.Count)];
                // 	yield return Attack(enemy, value);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.FinnegansWake:
                // {
                // 	var spiritCells1 = game01.battleCells
                // 		.Where(x => x.Spirit != null && x.Spirit.IsEnemy == IsEnemy).ToList();
                // 	if (spiritCells1.Count == 0) yield break;
                // 	ToggleForAction(true, true);
                // 	foreach (var item in spiritCells1)
                // 	{
                // 		item.Spirit.PhaseTurnLeft += 2;
                // 		item.Spirit.SPD += 10;
                // 	}

                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.InstantEvaporation:
                // {
                // 	if (enemy is null) yield break;

                // 	var instantBombData = new Dictionary<BattleCell, bool>();


                // 	ToggleForAction(true, true);
                // 	value = Common.round(liveData.ATK * 0.7f);
                // 	yield return Attack(enemy, value);

                // 	surroundingCells = BattleCell.GetAOECells(enemy.CurrentCell.location, new List<int>() { 1, 3, 5, 7, 9, 11 },
                // 		game01.battleCells);

                // 	foreach (var item in surroundingCells)
                // 	{
                // 		if (item.Value.hasValidUnit) continue;
                // 		item.Value.PlacePlanBomb(this, UnitSkillType.InstantEvaporation);
                // 		instantBombData.Add(item.Value, false);
                // 	}

                // 	if (_plantedBomb is null) _plantedBomb = new Dictionary<UnitSkillType, Dictionary<BattleCell, bool>>();


                // 	_plantedBomb.Add(UnitSkillType.InstantEvaporation, instantBombData);

                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.Unperson:
                // {
                // 	if (enemy is null) yield break;
                // 	ToggleForAction(true, true);
                // 	enemy = GetUnitByPercentHP(!IsConfusing, except: this);
                // 	value = Common.round(liveData.ATK * 1.0f);
                // 	yield return Attack(enemy, value);
                // 	if (!enemy.IsDead && enemy.liveData().PercentHP <= 0.3f)
                // 	{
                // 		value = Common.round(liveData.ATK * 0.45f);
                // 		yield return Attack(enemy, value);
                // 	}

                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.RaysofLight:
                // {
                // 	if (enemy is null) yield break;
                // 	ToggleForAction(true, true);
                // 	value = Common.round(liveData.ATK * 1.2f);
                // 	surroundingCells = BattleCell.GetAOECells(enemy.CurrentCell.location, new List<int>() { 0, 1, 7 },
                // 		game01.battleCells);

                // 	int totalDamage = 0;
                // 	foreach (var item in surroundingCells)
                // 	{
                // 		if (item.Value.unit is null) continue;
                // 		yield return item.Value.unit.Damage(value, this);
                // 		totalDamage += item.Value.unit._lastDamageHP;
                // 	}

                // 	if (enemy != this) enemy.ToggleForAction(false, false);
                // 	enemy = GetUnitByPercentHP(IsConfusing, except: this);
                // 	yield return enemy.Recover(totalDamage);
                // 	if (enemy != this) enemy.ToggleForAction(false, false);

                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.ShadesofDark:
                // {
                // 	if (enemy is null) yield break;
                // 	ToggleForAction(true, true);
                // 	value = Common.round(liveData.ATK * 1.2f);
                // 	surroundingCells = BattleCell.GetAOECells(enemy.CurrentCell.location, new List<int>() { 0, 1, 7 },
                // 		game01.battleCells);
                // 	foreach (var item in surroundingCells)
                // 	{
                // 		if (item.Value.unit is null) continue;
                // 		yield return Attack(item.Value.unit, value);
                // 		if (item.Value.unit._lastDamageHP == 0) continue;
                // 		if (Common.random.Next(0, 100) > 50) continue;
                // 		yield return item.Value.unit.ApplyStatusFx(UnitStatusFXs.Daze, 1, this);
                // 		yield return item.Value.unit.ApplyStatusFx(UnitStatusFXs.Weak, 1, this);
                // 	}

                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.BloodPrice:
                // {
                // 	ToggleForAction(true, true);
                // 	value = Common.round(liveData.OriginalHP * 0.4f);
                // 	yield return Damage(value, this);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Steel, 2, this);
                // 	yield return ApplyStatusFx(UnitStatusFXs.Critical, 10, this);
                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.LotusDance:
                // {
                // 	if (enemy is null) yield break;
                // 	enemies = enemies.Where(x => x.liveData().SPD < liveData.SPD).ToList();
                // 	if (enemies.Count == 0) yield break;
                // 	value = Common.round(liveData.ATK * 0.6f);
                // 	ToggleForAction(true, true);
                // 	foreach (var item in enemies)
                // 	{
                // 		yield return Attack(item, value);
                // 	}

                // 	ToggleForAction(true, false);
                // 	break;
                // }
                // case UnitSkillType.LotusFirewhip:
                // {
                // 	if (enemy is null) yield break;
                // 	value = Common.round(liveData.ATK * 0.6f);
                // 	surroundingCells = BattleCell.GetAOECells(enemy.CurrentCell.location,
                // 		new List<int>() { 0, 1, 3, 5, 7, 9, 11, -3, -6, -9, -12 }, game01.battleCells);
                // 	foreach (var item in surroundingCells)
                // 	{
                // 		if (item.Value.unit is null) continue;
                // 		yield return Attack(item.Value.unit, value);
                // 	}
                // 	break;
                // }
            }

            yield return null;
        }

        [System.Obsolete]
        private IEnumerator AttackByPercentage(BattleUnit unit, int atkPercentage, int? customAttackIndex = null)
        {
            var liveData = this.LiveData();
            var value = Common.round(liveData.ATK * (atkPercentage / 100.0f));

            yield return Attack(unit, value, customAttackIndex: customAttackIndex);
        }

        [System.Obsolete]
        public IEnumerator ApplyStatusFxsByChance(BattleUnit target, int applyRate,
            List<RSGameSocketActionUnitApplyStatusFx> effects, bool showDamage = false)
        {
            // Hit
            if (showDamage)
            {
                StartCoroutine(DamageAnim(new List<Dictionary<int, float>>()
                    {
                        new Dictionary<int, float>() { { 0, 0 } }
                    },
                    showDamage: true,
                    showText: false,
                    playSound: true));
                yield return game01.Helper.Delay(0.15f);
            }

            // Sleep with chance
            Logger.Info("Applying statuses", JsonConvert.SerializeObject(effects));
            if (Common.random.Next(1, 101) > applyRate)
                Logger.InvalidInfo("No luck, applying failed");
            else
            {
                foreach (var item in effects)
                {
                    yield return target.ApplyStatusFx(item.status, item.turn, this, item.value, item.atk);
                }

                Logger.ValidInfo("Applying success");
            }
        }

        [System.Obsolete]
        private IEnumerator
            AttackAndApplyEffect(
                BattleUnit unit,
                int atkPercent,
                int applyRate,
                List<RSGameSocketActionUnitApplyStatusFx> effects,
                int? customAttackIndex = null
            )
        {
            yield return AttackByPercentage(unit, atkPercent, customAttackIndex);

            if (_lastAttack is null) yield break;

            foreach (var item in _lastAttack.Where(item => !item.Key.IsDead && !item.Value.isEvaded))
            {
                yield return ApplyStatusFxsByChance(item.Key, applyRate, effects);
            }
        }

        private UnitSkill GetSelectedUnitSkill()
        {
            return GetUnitSkills().FirstOrDefault(x => x.slot == GetSkillSlot(UnitAttackAction));
        }

        private List<UnitSkill> GetUnitSkills()
        {
            return _skills;
        }

        /// <summary>
        /// Get triggerer skill by type (if available)
        /// </summary>
        private UnitSkill GetUnitSkill(UnitSkillType type)
        {
            return _skills.FirstOrDefault(x => x.type == type);
        }

        private UnitAttackAction GetUnitAttackAction(int slot)
        {
            switch (slot)
            {
                case 1:
                    return UnitAttackAction.RuneAction1;
                case 2:
                    return UnitAttackAction.RuneAction2;
                case 3:
                    return UnitAttackAction.RuneAction3;
                default:
                    return UnitAttackAction.DefaultAction;
            }
        }

        private int GetSkillSlot(UnitAttackAction actionType)
        {
            var slot = -1;
            switch (actionType)
            {
                case UnitAttackAction.RuneAction1:
                    slot = 1;
                    break;
                case UnitAttackAction.RuneAction2:
                    slot = 2;
                    break;
                case UnitAttackAction.RuneAction3:
                    slot = 3;
                    break;
            }

            return slot;
        }

        private UnitSkill GetUnitSkill(UnitAttackAction actionType)
        {
            var slot = GetSkillSlot(actionType);
            if (slot == -1) return null;
            return _skills.FirstOrDefault(x => x.slot == slot);
        }

        private ReturnSet CheckUnitSkill(UnitSkillType type)
        {
            var unitSkill = GetUnitSkills().FirstOrDefault(x => x.type == type);
            return unitSkill is null ? new ReturnSet(false) : new ReturnSet(true, unitSkill);
        }

        private void GetSkills()
        {
            var config = Common.gameConfig.Units.FirstOrDefault(u => u.unitInfo.id == this.UnitConfig.unitInfo.id);
            if (config == null) return;

            _skills = Common.unitInfoData.unitSkills.Where(item => config.unitInfo.skills.Contains(item.id)).ToList();
        }
    }
}