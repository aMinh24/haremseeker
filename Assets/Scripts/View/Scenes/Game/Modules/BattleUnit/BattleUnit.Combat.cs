using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Constants;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using Color = UnityEngine.Color;

namespace Game
{
    

    public partial class BattleUnit : MonoBehaviour
    {
        private ReturnSet IsThunderRodCoverDamage(int dmg, BattleUnit enemy)
        {
            if (enemy == null) return new ReturnSet(false);

            var pillarCells = Links.FindAll(cell => cell.ThunderRod != null);
            if (pillarCells.Count < 1) return new ReturnSet(false);

            var result = (from item
                    in pillarCells
                select item.ThunderRod
                into pillar
                where pillar.HP > 0
                select pillar.IsDamageToDie(dmg)).ToList();

            return new ReturnSet(result.Count > 0, result);
        }

        private ReturnSet IsDarkEffigyCoverDamage(int dmg, BattleUnit enemy)
        {
            if (enemy == null) return new ReturnSet(false);
            var darkEffigyCells = Links.FindAll(cell => cell.DarkEffigy != null);
            if (darkEffigyCells.Count < 1) return new ReturnSet(false);
            var result = (from item
                    in darkEffigyCells
                          select item.DarkEffigy into darkEffigy
                          where !darkEffigy.Died
                          select darkEffigy).ToList();
            return new ReturnSet(result.Count() > 0, result);
        }

        /// <summary>
        /// Tính toán hành động gây dmg cho unit
        /// </summary>
        public RSCheckDamageDie CalculateDamageToDie(
            int dmg,
            BattleUnit attacker,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool ignoreElementBonus = false,
            bool forceCrit = false,
            bool forceMiss = false,
            bool ignoreBlock = false,
            bool forceNormalAtk = false
        )
        {

            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Invincible))
            {
                game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][INVINCIBLE][Triggered]");
                return new RSCheckDamageDie(false, 0, LiveBLK, false, false);
            }

            var data = LiveData();
            var damageValue = Math.Abs(dmg);
            if (FirstDamage == null)
            {
                damageValue -= Common.round(game01.GetBuffFloatValue(RougelikeRelics.SacredTiara, this, damageValue));
            }

            //adjust damage by attacker element
            damageValue = ignoreElementBonus
                ? damageValue
                : CalculateDamageByAttackerElement(damageValue, attacker);
            var baseDamageValue = damageValue;

            //adjust damage by cover status
            if (damageReason == DamageReason.PhysicalAttack && attacker is not null)
            {
                var coverRs = TryCover(false);
                if (coverRs.result) damageValue += (int)coverRs.data;
            }

            //adjust damage by terrain DMG
            if (attacker != null && data.DMG > 0)
            {
                damageValue += Common.round(data.DMG * damageValue / 100.0f);
            }

            //evade and crit
            var shouldEvade = !forceNormalAtk && attacker is not null && attacker.CanEvade(this);
            var shouldCrit = !forceNormalAtk && attacker is not null && attacker.CanCrit(this);

            Logger.Info("Should crit = " + shouldCrit);
            Logger.Info("Should evade = " + shouldEvade);

            // Only miss when *forceCrit is false
            if ((shouldEvade || forceMiss) && !forceCrit)
            {
                shouldEvade = true;
                damageValue = 0;
                shouldCrit = false;
            }
            // Only crit when hit not miss or *forceCrit is true
            else if (shouldCrit || forceCrit)
            {
                shouldCrit = true;
                shouldEvade = false;
                damageValue = GetCritDmgValue(damageValue);
            }

            if (!shouldEvade)
            {
                damageValue -= Common.round(game01.GetBuffFloatValue(RougelikeRelics.SparrowUrn, this));
                damageValue =
                    Common.round(damageValue * (1 + game01.GetBuffFloatValue(RougelikeRelics.DominionArk, attacker)));
            }

            //calculation with BLOCK
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}] Dmg received after blocked = {damageValue} - {LiveBLK}");
            var finalLiveBLK = LiveBLK;
            if (!ignoreBlock && finalLiveBLK > 0)
            {
                finalLiveBLK -= damageValue;
                if (finalLiveBLK <= 0)
                {
                    damageValue = finalLiveBLK < 0 ? -finalLiveBLK : 0;
                    finalLiveBLK = 0;
                }
                else
                {
                    damageValue = 0;
                }
            }

            //check die or not
            var shouldDie = LiveHP <= damageValue;

            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][DMG_RESULT] {baseDamageValue} -> {damageValue}");
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}] Block left = {finalLiveBLK}");

            return new RSCheckDamageDie(
                shouldDie,
                damageValue,
                finalLiveBLK,
                shouldEvade,
                shouldCrit,
                baseDamageValue);
        }

        public IEnumerator DamageProcess(
            int damage,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool isDie = false,
            bool isEvaded = false,
            bool showDamageFx = true,
            int baseDamage = 0,
            bool isCritical = false,
            BattleUnit attacker = null,
            bool isTriggerAttack = false)
        {
            if (isEvaded && !this.isEnemy) game01.Evade(baseDamage, attacker);
            if (isCritical && this.isEnemy) game01.Crit(damage, attacker);

            yield return DamageAnim(
                new List<Dictionary<int, float>> { new Dictionary<int, float> { { damage, 0 } } },
                damageReason: damageReason,
                isDie: isDie,
                isEvaded: isEvaded,
                showDamage: showDamageFx,
                isTriggerAttack: isTriggerAttack);

            // LastReceivedDamageValue = damage;
            // LiveHP -= damage;
            // if (LiveHP <= 0 || isDie)
            // {
            //     LiveHP = 0;
            //     ProcessSkillFx(null);
            // }

            RefreshHpCircleBar();
        }

        public IEnumerator Damage(
            int dmg,
            BattleUnit attacker,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool isTriggerAttack = false,
            RSCheckDamageDie customDamageData = null,
            bool forceCrit = false,
            bool forceMiss = false,
            bool critWithoutAdditionalDmg = false)
        {
            if (_baseSA == null || IsDead)
            {
                Logger.Info("Damage", "Unit died! No damage data available");
                yield break;
            }

            yield return DamageBegin(dmg, 
                attacker, 
                damageReason, 
                isTriggerAttack,
                customDamageData: customDamageData,
                forceCrit: forceCrit, 
                forceMiss: forceMiss,
                critWithoutAdditionalDmg: critWithoutAdditionalDmg);
            yield return DamageEnd();

        }

        private IEnumerator DamagePillarBegin(int dmg, BattleUnit attackUnit)
        {
            var pillarCells = Links.FindAll(cell => cell.ThunderRod != null);
            if (pillarCells.Count < 1) yield break;

            foreach (var item in pillarCells)
            {
                var pillar = item.ThunderRod;
                if (pillar.HP <= 0) continue;

                var rs = pillar.IsDamageToDie(dmg);
                game01?.LogThunderRodDamage(pillar, rs.damageHp, rs.isDie);
                if (pillarCells.IndexOf(item) == pillarCells.Count - 1)
                    yield return pillar.DamageBegin(dmg, this, attackUnit);
                else StartCoroutine(pillar.DamageBegin(dmg, this, attackUnit));
            }
        }


        private IEnumerator DamagePillarEnd(BattleUnit attackUnit)
        {
            var pillarCells = Links.FindAll(cell => cell.ThunderRod != null);
            if (pillarCells.Count < 1) yield break;

            Logger.Info("(THUNDER ROD) broken!");

            foreach (var item in pillarCells)
            {
                var pillar = item.ThunderRod;
                if (pillarCells.IndexOf(item) == pillarCells.Count - 1) yield return pillar.DamageEnd(this, attackUnit);
                else StartCoroutine(pillar.DamageEnd(this, attackUnit));
            }
        }

        /// <summary>
        /// Thực hiện hành động gây dmg cho unit, kèm theo FX
        /// <para/> log? true
        /// </summary>

        public IEnumerator DamageBegin(
            int damageValue,
            BattleUnit attacker,
            DamageReason damageReason = DamageReason.PhysicalAttack,
            bool isTriggerAttack = false,
            bool showDamageFx = true,
            RSCheckDamageDie customDamageData = null,
            bool forceCrit = false,
            bool forceMiss = false,
            bool forceNormalAtk = false,
            bool isAttackAction = false,
            bool critWithoutAdditionalDmg = false
        )
        {
            if (_baseSA == null || IsDead) yield break;

            game01?.ActionLogger.Info(
                message:
                $"[{this.UnitConfig.unitInfo.id}][DMG]{(attacker != null ? $"(by {attacker.UnitConfig.unitInfo.id})" : "")}{(isTriggerAttack ? "[TRIGGERED]" : "")}");
            if (Protector != null)
            {
                StartCoroutine(Protector.ProtectAction());
                yield return Protector.Damage(
                    damageValue,
                    null,
                    damageReason,
                    isTriggerAttack: true,
                    forceCrit: forceCrit,
                    forceMiss: forceMiss);
                yield break;
            }

            var damageData = customDamageData;

            switch (isTriggerAttack)
            {
                // Tất cả Unit đồng minh mang trạng thái này sẽ được kết nối vào một chiếc vòng. 
                // Mỗi khi Unit mang trạng thái này nhận sát thương hay hồi phục, 
                // lượng sát thương hoặc hồi phục đó sẽ được chia đều cho tất cả những Unit cùng phe có mang trạng thái
                case false when ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection):
                {
                    damageData ??= CalculateDamageToDie(
                        damageValue,
                        attacker,
                        damageReason,
                        forceCrit: forceCrit,
                        forceMiss: forceMiss,
                        forceNormalAtk: forceNormalAtk);
                    damageData.isTriggerAttack = false;
                    damageData.isCritical =  damageData.isCritical || critWithoutAdditionalDmg;

                    if (damageData.isEvaded) break;

                    var connectingUnits = GetHpConnectingUnits();
                    game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][HP_CONNECTION] Triggered");
                    var baseDamage = Common.round(damageData.damageHp * 1f / connectingUnits.Count);
                    yield return Spread(connectingUnits, damageData.damageHp, (unit, spreadValue) =>
                        unit.Damage(
                            Common.round(spreadValue),
                            null,
                            damageReason,
                            isTriggerAttack: true, 
                            forceCrit: false, 
                            forceMiss: false,
                            critWithoutAdditionalDmg: damageData.isCritical), true
                    );
                    damageData.damageHp = baseDamage;
                    break;
                }
                // Spread on first damage
                case false when Links.Count > 0 && GetVoodooDolls().Count > 0:
                {
                    damageData ??= CalculateDamageToDie(
                        damageValue,
                        attacker,
                        damageReason,
                        forceCrit: forceCrit,
                        forceMiss: forceMiss,
                        forceNormalAtk: forceNormalAtk);
                    damageData.isTriggerAttack = false;
                    damageData.isCritical =  damageData.isCritical || critWithoutAdditionalDmg;

                    if (damageData.isEvaded) break;
                    
                    if (Logger.EnableVerboseLogs) Debug.Log($"@dnntung ({UniqueId} <- {attacker?.UniqueId}) : Voodoo: " + damageData.damageHp + " - " + damageData.isCritical + " - " + damageData.isEvaded);
                    
                    // Spread by VoodooDoll
                    foreach (var link in GetVoodooDolls())
                    {
                        var baseDamage = link.GetSpreadValue(this, damageData.damageHp);
                        yield return link.Spread(this, damageData.damageHp, (unit, spreadValue) =>
                            {
                                return unit.Damage(
                                    Common.round(spreadValue),
                                    null,
                                    damageReason,
                                    isTriggerAttack: true, 
                                    forceCrit: false,
                                    forceMiss: false,
                                    critWithoutAdditionalDmg: damageData.isCritical);
                            }, true
                        );
                        damageData.damageHp = baseDamage;
                         if(LiveHP <= baseDamage){
                            damageData.isDead = true;
                        }
                        else{
                            damageData.isDead = false;
                        }
                    }
                    break;
                }
                default:
                {
                    damageData ??= CalculateDamageToDie(
                        damageValue,
                        attacker,
                        damageReason,
                        forceCrit: forceCrit,
                        forceMiss: forceMiss,
                        forceNormalAtk: forceNormalAtk);
                    
                    break;
                }
            }
            
            if (Logger.EnableVerboseLogs) Debug.Log($"@dnntung ({UniqueId} <- {attacker?.UniqueId}) : default: " + damageData.damageHp + " - " + damageData.isCritical + " - " + damageData.isEvaded);

            LiveBLK = damageData.liveBlk;
            damageData.isTriggerAttack = isTriggerAttack;
            damageData.isCritical =  damageData.isCritical || critWithoutAdditionalDmg;
            

            game01?.ActionLogger.ConditionalInfo($"[{UnitConfig.unitInfo.id}][EVADED]", damageData.isEvaded);
            game01?.ActionLogger.ConditionalInfo($"[{UnitConfig.unitInfo.id}][CRIT]", damageData.isCritical);


            // Covered by Star Fx
            if ((damageReason != DamageReason.WaterTerrain &&
                 damageReason != DamageReason.Poison &&
                 damageReason != DamageReason.Astronomy) &&
                attacker is not null
               )
            {
                TryCover(true);
            }

            // Covered by totem
            var rsPillar = IsThunderRodCoverDamage(damageData.damageHp, this);
            if (rsPillar.result)
            {
                game01?.ActionLogger.Info("> [TRIGGERED][THUNDER_ROD]");
                StartCoroutine(DamagePillarBegin(damageData.damageHp, attacker));
                damageData.damageHp = 0;
                damageData.isDead = false;
            }

            int dmgData = 0;
            CellDarkEffigy cellDarkEffigyTmp = null;
            // Cover by Dark Effigy
            if ((damageData.isDead || damageData.damageHp >= LiveHP) && !IsSubUnit)
            {
                var rsDarkEffigy = IsDarkEffigyCoverDamage(damageData.damageHp, this);
                if (rsDarkEffigy.result)
                {
                    cellDarkEffigyTmp = ((List<CellDarkEffigy>)rsDarkEffigy.data)[0];
                    if (!cellDarkEffigyTmp.Died)
                    {
                        cellDarkEffigyTmp.Died = true;
                        dmgData = damageData.damageHp;
                        damageData.damageHp = LiveHP - 1;
                        damageData.isDead = false;
                    }
                }
            }
            game01?.LogUnitDamages(new List<RSUnitDamageData>()
            {
                RSUnitDamageData.Init(UniqueId, damageData, attacker)
            }, damageReason);

            // Update stats
            if (_firstDamage == null) _firstDamage = damageData;
            if (_firstDamageInTurn == null) _firstDamageInTurn = damageData;
            _lastDamage = damageData;
            _lastDamageInTurn = damageData;

            if (isAttackAction)
            {
                if (_firstHit == null) _firstHit = damageData;
                if (_firstHitInTurn == null) _firstHitInTurn = damageData;
                _lastHit = damageData;
                _lastHitInTurn = damageData;
            }
            
            LastReceivedDamageValue = damageData.damageHp;
            LiveHP = Math.Max(LiveHP - damageData.damageHp, 0);

            // Run attack scene
            yield return DamageProcess(
                damageData.damageHp,
                damageReason,
                damageData.isDead,
                damageData.isEvaded,
                baseDamage: damageData.baseDamageHp,
                isCritical: damageData.isCritical);
            if (cellDarkEffigyTmp!=null)
            {
                StartCoroutine(cellDarkEffigyTmp.CoverUnitFromDeath(dmgData, this, attacker));
            }
            if (damageData.isCritical)
            {
                yield return ApplyStatusFx(
                    UnitStatusFXs.Staggered,
                    1,
                    attacker,
                    showTitle: false,
                    isTriggerAttack: isTriggerAttack);
            }

            // totem final action (out of turn)
            if (rsPillar.result) yield return DamagePillarEnd(attacker);

            // reflected by status fx
            if (isTriggerAttack) yield break;

            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Reflect) || attacker is null) yield break;
            var reflectDamage = Common.round(damageData.damageHp * 0.3f);
            Logger.Info("(REFLECT) status triggered", reflectDamage.ToString());
            yield return attacker.Damage(reflectDamage, this, damageReason, isTriggerAttack: true);
            Logger.Info("(END)");
        }

        private IEnumerator Spread(
            List<BattleUnit> linkingUnits,
            float totalSpreadingValue = 0f,
            Func<BattleUnit, float, IEnumerator> spreadingAction = null,
            bool skipMainUnit = false,
            float delay = 0.2f
        )
        {
            var mainUnit = this;
            if (spreadingAction == null) yield break;
            game01?.ActionLogger.Info(
                $">> [{mainUnit.UnitConfig.unitInfo.id}][SPREAD] To {string.Join(",", linkingUnits.Select(u => u.UnitConfig.unitInfo.id))}");
            var unitById = new Dictionary<string, BattleUnit>();
            linkingUnits.ForEach(item =>
            {
                if (item.UniqueId == mainUnit.UniqueId) return;
                if (!unitById.ContainsKey(item.UniqueId))
                {
                    unitById.Add(item.UniqueId, item);
                }
            });

            // Always trigger main unit first
            if (!skipMainUnit)
            {
                yield return spreadingAction(mainUnit, totalSpreadingValue / linkingUnits.Count);
            }

            yield return game01.Helper.Delay(delay);
            foreach (var item in unitById.Values)
            {
                yield return spreadingAction(item, totalSpreadingValue / linkingUnits.Count);
                yield return game01.Helper.Delay(delay);
            }
        }


        public IEnumerator DamageEnd()
        {
            if (_deathType != null) yield break;
            yield return new WaitUntil(() => !_isFinalizingDamage);
            _isFinalizingDamage = true;
            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.Mudbinding));
            if (LiveHP <= 0)
            {
                var hasNotDied = false;
                yield return Die();
                yield return TryRevive(() => hasNotDied = true);

                if (!hasNotDied)
                {
                    game01.LogConfirmDeath(this);
                    ConfirmDeath();
                    yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.Trailblazer));
                    yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.LastWords));
                    yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.Siren));

                    yield return game01.TriggerBuffAction(RougelikeRelics.StormSkull, this);
                }
            }
            else
            {
                TryWakeUpFromSleep();
                yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.CloseEncounters));
                yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.ToxicMist));

            }

            _isFinalizingDamage = false;
        }

        public IEnumerator ForceDie()
        {
            LiveHP = 0;
            yield return Die();
            ConfirmDeath();
        }

        public void ConfirmDeath()
        {
            _deathType = UnitDeathType.Full;
            // Remove protecting target
            if (ProtectingTarget != null)
            {
                ProtectingTarget.Protector = null;
                ProtectingTarget = null;
            }

            if (this.isEnemy)
                game01?.Kill(
                    this);
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}({UniqueId} | {this.isEnemy})][DEAD!]");
            if (CurrentCell != null)
            {
                CurrentCell.ToggleForAction(false, false, false);
                CurrentCell.ToggleHoverLight(false);
                CurrentCell.Unit = null;
                this.CurrentCell = null;
            }

            // Prevent destroy unit so that it can be sum up later
            this.gameObject.SetActive(false);
        }

        public IEnumerator Die()
        {
            if (_deathType != null) yield break;
            // yield return game01.Helper.Delay(0.25f);
            Logger.NotificationInfo($"{UnitConfig.unitInfo.id} Dead!");

            RefreshHpCircleBar();
            RemoveStatusFxs(ApplyingStatusFxs.Keys.Where(fx => fx != UnitStatusFXs.Silence).ToList());
            StartCoroutine(ClearStackingFx());
            StartCoroutine(ClearActionFx());
            yield return game01.Helper.Delay(0.2f);

            //remove unused rune on unit
            if (CurrentCell?.Rune is not null)
            {
                CurrentCell.ToggleForAction(false, false);

                //remove action step
                game01?.RemoveUnitRune(CurrentCell.Rune.Card);
                yield return CurrentCell.Rune.ConsumeRune();
                CurrentCell.Rune = null;
            }

            if (game01 != null) yield return game01.ShowDyingDialogue(this);
            yield return ProcessDyingAnimation();
            _deathType = UnitDeathType.Half;
        }

        public IEnumerator Recover(
            int hp,
            bool allowExceedMaxHp = false,
            bool showFx = true,
            bool playSound = true,
            bool isReviveAction = false,
            bool shouldRelay = true,
            bool shouldNotSpread = false)
        {
            //check applying status berserk -> can't recover HP
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Berserk)) yield break;

            game01?.ActionLogger.ConditionalInfo($"[{UnitConfig.unitInfo.id}][HEAL] {hp}", shouldNotSpread,
                $"triggered", true);

            if (LiveHP <= 0 && !isReviveAction) yield break; //if HP<0 and not Revive => not recover

            // Prevent multiple revival
            if (!shouldNotSpread && !isReviveAction)
            {
                if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection))
                {
                    var connectingUnits = GetHpConnectingUnits();
                    yield return Spread(
                        connectingUnits,
                        hp,
                        (unit, spreadedValue) => unit.Recover(
                            (int)spreadedValue,
                            allowExceedMaxHp,
                            showFx,
                            playSound,
                            false,
                            true,
                            shouldNotSpread: true)
                    );
                    yield break;
                }

                if (HasLink)
                {
                    // Spread by VoodooDoll
                    var voodooDolls = GetVoodooDolls();
                    if (voodooDolls.Count > 0)
                    {
                        foreach (var link in voodooDolls)
                        {
                            yield return link.Spread(this, hp, (unit, spreadedValue) => unit.Recover(
                                (int)spreadedValue,
                                allowExceedMaxHp,
                                showFx,
                                playSound,
                                false,
                                true,
                                shouldNotSpread: true));
                        }

                        ;
                        yield break;
                    }

                    var Tridents = GetTridents();
                    if (Tridents.Count > 0)
                    {
                        if (Logger.EnableVerboseLogs) Debug.Log("Recover:" + name + " > damage:" + hp);
                        StartCoroutine(Damage(hp, null));

                        yield break;
                    }
                }
            }
         
            var canRevive = isReviveAction && IsDead && !IsFullyDead;
            if (shouldRelay) game01?.LogUnitRecover(UniqueId, hp, allowExceedMaxHp, showFx, playSound, canRevive);
            yield return ProcessRecoveringAnimation(hp, allowExceedMaxHp, showFx, playSound, canRevive);

            if (IsDead) yield break;

            // POST HEAL
            //Kiểm tra xem xung quanh unit có cái bear trap nào không ? nếu có thì sẽ chạy trigger bấy nhiêu lần
            var trapCells = _currentCell.GetSurroundingCells().Where(c => c.BearTrap != null).ToList();
            if (trapCells.Count() > 0)
            {
                for (int i = 0; i < trapCells.Count(); i++)
                {
                    StartCoroutine(trapCells[i].BearTrap.ActionTrap(shouldRelay));
                }
            }
            
            
        }

        public void ApplyCounterAttack(int dmg)
        {
            if (IsDead) return;
            _shouldCounterAttack = true;
            _counteredAttackDmg = dmg;
        }

        public IEnumerator StartInitPhase()
        {
            // Logger.Info($"INIT ACTION PHASE (unit {unitConfig.unitInfo.runeId}) >>>>>>>>>>>>>>>>>");

            ValidateCellBlock();
            GetSkills();
            RefreshHpCircleBar();

            // Trigger init status fxs
            foreach (var (statusFx, data) in InitStatusFxs)
            {
                yield return ApplyStatusFx(statusFx, data.turn, null, data.value);
            }

            InitStatusFxs.Clear();

            //Trigger passive skills at startup
            var passiveSkill = GetUnitSkills().FirstOrDefault(x => x.OnlyTriggerOnInit && !x.active);
            yield return TriggerPassiveSkillAction(passiveSkill);
        }

        public IEnumerator StartPassiveSkillAction()
        {
            if (IsDead) yield break;
            // Trigger passive skills
            var unitSkills = GetUnitSkills()
                .FindAll(x => !x.active && !x.OnlyTriggerOnCondition && !x.OnlyTriggerOnInit);
            foreach (var skill in unitSkills)
            {
                yield return TriggerPassiveSkillAction(skill);
            }
        }

        public IEnumerator StartActionPhase()
        {
            if (IsDead) yield break;
            _isEndPhaseExecuting = false;

            yield return TryInjection();
            // ResetImmune();
            ResetCover();

            yield return PhaseInitDefaultAction();
            // if (game01.IsInFirstActionPhase) yield break;

            lock (ApplyingStatusFxs)
            {
                foreach (var status in ApplyingStatusFxs.Keys.ToList()
                             .Where(status => !TryImmune(status, false)))
                {
                    switch (status)
                    {

                        case UnitStatusFXs.Combust:
                        {
                            var value = Common.round(HP * 5 / 100);
                            yield return Damage(value, null);
                            yield return Attack();
                        }
                            break;
                        case UnitStatusFXs.DarkFlame:
                        {
                            // Tăng 50% ATK cho Unit, đồng thời Unit cũng mất đi 10% MaxHP tại Action Phase mỗi lượt.
                            yield return Damage(Common.round(LiveData().MaxHP * 0.1f), null, DamageReason.None);
                            break;
                        }
                        case UnitStatusFXs.Wounded:
                        {
                            var value = Common.round(LiveData().MaxHP * 10 / 100);
                            yield return Damage(value, null);
                        }
                            break;
                    }
                }
            }

        }


        public IEnumerator EndActionPhase()
        {
            if (game01 is null) yield break;
            if (IsFullyDead)
            {
                // cleanup dead unit (if no other unit are on that cell)
                if (CurrentCell != null && CurrentCell.Unit?.UniqueId == UniqueId)
                {
                    CurrentCell.Unit = null;
                }

                yield break;
            }

            // Force die if unit is dead but buggy somehow???
            if (IsDead && !IsFullyDead)
            {
                yield return ForceDie();
                yield break;
            }
            //check not execute endphase two times
            if (_isEndPhaseExecuting) yield break;
            _isEndPhaseExecuting = true;

            var liveDt = LiveData(true);
            if (Logger.EnableVerboseLogs) Logger.Info("End action phase", JsonConvert.SerializeObject(liveDt));

            lock (ApplyingStatusFxs)
            {
                foreach (var status in ApplyingStatusFxs.Keys.ToList())
                {
                    var data = ApplyingStatusFxs.GetValueOrDefault(status);
                    if (data == null) continue;
                    var owner = game01.units.FirstOrDefault(x => x.UniqueId == data.ownerId);

                    // Special status behaviors
                    switch (status)
                    {
                        case UnitStatusFXs.Regen:
                        {
                            var value = Common.round(HP * 0.05f);
                            // game01.LogUnitRecover(UniqueId, value);
                            yield return Recover(value);
                        }
                            break;
                        case UnitStatusFXs.Poison:
                            if (TryImmune(status)) continue;
                            var poisonDmg = Common.round(liveDt.MaxHP * 0.15f);
                            var damageReason = DamageReason.Poison;
                            yield return Damage(poisonDmg, null, damageReason);
                            yield return game01.Helper.Delay(0.15f);
                            break;
                        case UnitStatusFXs.BodySwap:
                            if (data.turn == 1)
                            {
                                yield return ProcessBodySwap(owner);
                            }

                            break;
                    }

                }
            }

            // Heal for T-04
            if (UnitConfig.unitInfo.id == "T-04" && HasSubUnitElementalBonus)
            {
                yield return Recover(Common.round(LiveData().MaxHP * 0.15f));
            }

            Dictionary<string, string> altarDict = new Dictionary<string, string>
            {
                {"T-06","T-10" },
                {"T-07","T-11" },
                {"T-08","T-12" },
                {"T-09","T-13" },
            };

            if (altarDict.ContainsKey(UnitConfig.unitInfo.id))
            {
                var curCell = CurrentCell;
                yield return ForceDie();
                game01.LogConfirmDeath(this);
                yield return game01.Helper.Delay(0.2f);               
                yield return game01.SpawnTroop(curCell, altarDict[UnitConfig.unitInfo.id], isEnemy,FxSummon:false);
                yield break;
            }

            switch (liveDt.RecoverHP)
            {
                //recover hp
                case > 0:
                    // game01.LogUnitRecover(UniqueId, liveDt.RecoverHP);
                    yield return Recover(liveDt.RecoverHP);
                    break;
                //water terrain damage
                case < 0:
                {
                    var damageHp = Math.Abs(LiveData().RecoverHP);
                    yield return Damage(damageHp, null, DamageReason.WaterTerrain);
                    yield return game01.Helper.Delay(0.2f);
                    break;
                }
            }
        }

        public void PostEndActionPhase()
        {
            TryResetBlockHP();
            TryRemoveStatusFxs();

            //reset counter attack
            _shouldCounterAttack = false;
            _counteredAttackDmg = 0;
            
            //reset shardId
            ApplyingUnitShard = null;

            //remove unit skill effect
            ProcessSkillFx(null, shouldRelay: true);

            // Reset protector
            Protector = null;
            CleanUpStatsOnEndTurn();
        }

        private IEnumerator ProcessBodySwap(BattleUnit enemy)
        {
            ToggleForAction(true, true);
            enemy.ToggleForAction(false, true);
            var liveData = this.LiveData();
            var enemyLiveData = enemy.LiveData();
            ATK = enemyLiveData.OriginalATK;
            SPD = enemyLiveData.OriginalSPD;
            HP = enemyLiveData.OriginalHP;
            LiveHP = Common.round(this.LiveData().MaxHP * enemyLiveData.PercentHP);
            yield return ShowText("Swap Body");

            enemy.ATK = liveData.OriginalATK;
            enemy.SPD = liveData.OriginalSPD;
            enemy.HP = liveData.OriginalHP;
            enemy.LiveHP = Common.round(enemy.LiveData().MaxHP * liveData.PercentHP);
            enemy.ToggleForAction(false, false);
            ToggleForAction(true, false);
        }

        public IEnumerator PhaseInitDefaultAction()
        {
            // Trigger buff/debuff
            if (Element == ElementType.Earth && !isEnemy)
                yield return game01.TriggerBuffAction(WaveDefenseBuff.TriggerEarthUnit30BlockEachTurn, this);
            if (isEnemy)
                yield return game01.TriggerDebuffAction(WaveDefenseDebuff.AddAllEnemy20BlockEachTurn, this);
            if (UnitConfig.unitInfo.action == ActionType.Protector)
                yield return SetProtectTarget();
        }

        /// <summary>
        /// Chọn ra một Unit đồng minh có %HP thấp nhất làm mục tiêu bảo vệ, và nhận thay mọi sát thương mà Unit đó nhận được trong lượt này. 
        /// Sát thương có tính quan hệ tứ hành.
        /// </summary>
        private IEnumerator SetProtectTarget()
        {

            var availableUnits = game01.GetAllyUnits(this, isAliveOnly: true, false, false, false)
                .Where(u => u.UniqueId != this.UniqueId).ToList();
            var protectableTarget = Common.Min(availableUnits, x => x.LiveHP);

            yield return protectableTarget.SetProtector(this);
            yield return null;
        }


        public IEnumerator ProtectAction(bool shouldRelay = true
        )
        {
            if (ProtectingTarget == null) yield break;
            if (shouldRelay) game01.LogProtectTarget(ProtectTargetActionType.Action, this, ProtectingTarget);

            game01?.ActionLogger.Info(
                $"[{this.UnitConfig.unitInfo.id}][PROTECTED] {ProtectingTarget.UnitConfig.unitInfo.id}");
            yield return ProtectingTarget.ShowText("Protected", Color.gray);
            yield return null;
        }

        /// <summary>
        /// Thực hiện hành động trước khi thực hiện tấn công mặc định
        /// </summary>

        public IEnumerator PreDefaultAction()
        {
            var preDefaultPassiveSkills = new List<UnitSkillType>()
            {
                UnitSkillType.Wondersmithing
            };
            foreach (var skill in preDefaultPassiveSkills
                         .Select(this.GetUnitSkill)
                         .Where(skill => skill != null))
            {
                yield return TriggerPassiveSkillAction(skill);
                yield break;
            }
        }


        /// <summary>
        /// Thực hiện hành động của Unit, bao gồm:
        /// - Đánh thường
        /// - Đòn đánh sử dụng Rune
        /// - Đòn đánh sử dụng Active skill (bằng cách sử dụng Rune)
        /// </summary>
        
        public IEnumerator DefaultAction()
        {
            // ? Currently not being used yet
            // yield return defaultActionBomb();


            if (IsDead) yield break;
            /*[Update logic 16/12/24]*/
            if (IsConfusing &&ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover) ) yield break;
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Sleep)) yield break;
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Staggered)) yield break;
            if (!string.IsNullOrEmpty(ApplyingUnitShard?.id))
            {
                if (Logger.EnableVerboseLogs) Logger.Info("Triggering applying shard action", JsonConvert.SerializeObject(ApplyingUnitShard));

                var enemy = GetRandomUnit(!IsConfusing, except: this);
                var unitData = LiveData();
                switch (ApplyingUnitShard.id)
                {
                    case "UC-03":
                    {
                        // Unit mục tiêu thực hiện Hành động mặc định hai lần.
                        yield return Attack();
                        yield return Attack();
                    }
                        break;
                    case "UC-04":
                    {
                        // Tấn công với sát thương bằng (pA)% MaxHP của Unit này.
                        var value = Common.round(unitData.MaxHP * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> maxHP ({unitData.MaxHP}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        yield return Attack(dmg: value);
                        break;
                    }
                    case "UC-11":
                    {
                        // Tấn công với sát thương bằng (pA)% ATK nhân với với mỗi ô Địa hình xung quanh Unit mục tiêu mà có cùng @Hệ Tứ hành với Unit mục tiêu đó.
                        // Nếu không có ô Địa hình hợp lệ nào, gây (pB) DMG.
                        // Nếu nằm kề 2 ô của Địa hình lớn thì sẽ tính là 2 ô.
                        if (enemy == null) yield break;
                        var totalCells = enemy.GetSurroundingCells().Count(x =>
                            (x.Cell3 != null && x.Cell3.Element == enemy.Element) ||
                            x.Element == enemy.Element);
                        var dmg = Common.round((unitData.ATK * ApplyingUnitShard.pA / 100f) * totalCells);
                        if (totalCells < 1) dmg = ApplyingUnitShard.pB;

                        if (totalCells < 1)
                        {
                            game01.ActionLogger.Info(
                                $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> pB ({ApplyingUnitShard.pB}) = {dmg}");
                        }
                        else
                            game01.ActionLogger.Info(
                                $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> totalCells ({totalCells}) * {unitData.ATK} * pA ({ApplyingUnitShard.pA / 100f}) = {dmg}");

                        yield return Attack(enemy, dmg);
                        break;
                    }
                    case "UC-14":
                    {
                        // Tấn công một mục tiêu ngẫu nhiên với DMG = (pA)% ATK, và chuyển hóa (pB)% DMG thành HP hồi phục cho bản thân.
                        if (enemy == null) yield break;
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        yield return Attack(enemy, value);

                        var healingAmount = Common.round(enemy.LastReceivedDamageValue * ApplyingUnitShard.pB / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] (Heal) -> prevDmg ({enemy.LastReceivedDamageValue}) * pB ({ApplyingUnitShard.pB / 100f})  = {healingAmount}");
                        yield return Recover(healingAmount);
                    }
                        break;
                    case "UC-20":
                    {
                        // Tấn công 3 lần, mỗi lần lên một đối thủ ngẫu nhiên (check riêng biệt), với DMG = (pA)% ATK.
                        if (enemy == null) yield break;
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");

                        yield return Attack(dmg: value);
                        yield return Attack(dmg: value);
                        yield return Attack(dmg: value);
                    }
                        break;
                    case "UC-21":
                    {
                        // Hy sinh lượng HP tương đương (pA)% Base MaxHP để tấn công gây sát thương DMG = (pB)% ATK.
                        var sacrificedHpAmount = Common.round(unitData.OriginalHP * ApplyingUnitShard.pA / 100f);
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pB / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] (Lose HP) -> baseHp ({unitData.OriginalHP}) * pA ({ApplyingUnitShard.pA / 100f})  = {sacrificedHpAmount}");
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pB ({ApplyingUnitShard.pB / 100f})  = {value}");

                        yield return Damage(sacrificedHpAmount, null);
                        yield return Attack(dmg: value);
                    }
                        break;
                    case "UC-24":
                    {
                        // Với mỗi trạng thái Debuff độc nhất (unique) mà Unit có,
                        // tấn công một lần lên một đối thủ ngẫu nhiên với DMG = (pA)% ATK.
                        var debuffStatuses = (from item in ApplyingStatusFxs.Keys
                            let unitStatus = Common.unitInfoData.status.First(x => x.type == item)
                            where !unitStatus.buff
                            select item).ToList();

                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");

                        for (var i = 0; i < debuffStatuses.Count; i++)
                        {
                            yield return Attack(dmg: value);
                        }

                        break;
                    }
                    case "UC-26":
                    {
                        if (enemy == null) break;

                        // Unit tấn công gây sát thương DMG = (pA)% ATK, 
                        // sau đó nhận (pB) @Block về bản thân.
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] (Apply BLOCK) -> pB ({ApplyingUnitShard.pB})");

                        yield return Attack(enemy, value);
                        yield return ApplyStatusFx(UnitStatusFXs.Block, -1, null, ApplyingUnitShard.pB);
                        break;
                    }
                    case "UC-27":
                    {
                        // Unit tấn công hai lần lên một mục tiêu,
                        // lần đầu với sát thương DMG = (pA)% ATK mỗi lần.
                        if (enemy == null) yield break;
                        var value = Common.round(unitData.ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");
                        yield return Attack(enemy, value);
                        yield return Attack(enemy, value);
                    }
                        break;
                    case "UC-29":
                    {
                        if (enemy == null) break;
                        // Unit tấn công gây sát thương DMG = (pA)% ATK và bỏ qua quan hệ Tứ hành giữa Unit và mục tiêu.
                        var value = Common.round(LiveData().ATK * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f})  = {value}");

                        yield return Attack(enemy, value, ignoreElementBonus: true);
                        break;
                    }
                    case "UC-33":
                    {
                        if (enemy == null) break;
                        // Unit tấn công gây sát thương tương đương DMG = (pA)% ATK * ( [số lượng Enemy còn sống] / [số lượng Ally còn sống] ).
                        var aliveEnemyCount = game01.GetEnemyUnits(this, isAliveOnly: true).Count;
                        var aliveAllyCount = game01.GetAllyUnits(this, isAliveOnly: true).Count;
                        var atkPercentage = (1f * aliveEnemyCount / (aliveAllyCount == 0 ? 1 : aliveAllyCount)) *
                            ApplyingUnitShard.pA / 100f;
                        var value = Common.round(unitData.ATK * atkPercentage);

                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> {unitData.ATK} * pA ({ApplyingUnitShard.pA / 100f}) * (aliveEnemy ({aliveEnemyCount}) / aliveUnit ({aliveAllyCount})) = {value}");
                        yield return Attack(enemy, value);
                        break;
                    }
                    case "UC-41":
                    {
                        if (enemy == null) break;
                        //Unit tấn công gây sát thương DMG = (pA)% ATK * số lượt hiện tại của trận đấu.
                        var value = Common.round(LiveData().ATK * game01.CurrentTurn * ApplyingUnitShard.pA / 100f);
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * pA ({ApplyingUnitShard.pA / 100f}) * currentTurn ({game01.CurrentTurn})  = {value}");

                        yield return Attack(enemy, value);
                        break;
                    }
                    case "UC-44":
                    {
                        if (enemy == null) break;
                        // Unit tấn công gây sát thương DMG = (pA)% ATK. 
                        // Với mỗi (pB)% HP mà Unit đã mất, sát thương sẽ được tăng lên (pC)% DMG.
                        var atkPercentage = ApplyingUnitShard.pA / 100f;
                        var baseAtkPercentage = atkPercentage;
                        var hpPercentageLeft = unitData.LiveHP * 1f / unitData.MaxHP;
                        var hpPercentageLost = 1 - hpPercentageLeft;
                        var hpPercentageDivider = ApplyingUnitShard.pB / 100f;
                        atkPercentage += (hpPercentageLost / hpPercentageDivider) * ApplyingUnitShard.pC / 100f;
                        var value = Common.round(unitData.ATK * atkPercentage);

                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> baseIncreased%ATK={baseAtkPercentage}, %HpLost({hpPercentageLost}, count={hpPercentageDivider}) -> {atkPercentage}");
                        game01.ActionLogger.Info(
                            $"[{this.UnitConfig.unitInfo.id}][{ApplyingUnitShard.id}] -> ATK ({unitData.ATK}) * increased%ATK ({atkPercentage}) = {value}");

                        yield return Attack(enemy, value);
                        break;
                    }
                    case "UC-81":
                        {
                            var atkPercentage = ApplyingUnitShard.pA / 100f;
                            var countTerrain = GetSurroundingCells().Where(c => c.Element == Element).Count();
                            var value = Common.round(unitData.ATK * atkPercentage * countTerrain);
                            yield return Attack(enemy, value>1?value:1);
                            break;
                        }
                    case "UC-09":
                    case "UC-07":
                    case "UC-05":
                        yield return SkillAction(UnitAttackAction);
                        break;

                }

                ApplyingUnitShard = null;
                yield break;
            }

            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Daze)) yield break;

            // Check action type then execute corresponding action
            switch (UnitConfig.unitInfo.action)
            {
                case ActionType.Heal:
                    yield return TryHeal();
                    break;
                case ActionType.CounterAttack:
                case ActionType.Idle: //do nothing
                case ActionType.Protector:
                    break;
                case ActionType.Special:
                    yield return SpecialAttack();
                    break;
                case ActionType.BasicAtk:
                default:
                    yield return Attack();
                    break;
            }
        }

        private IEnumerator TryHeal()
        {
            switch (UnitConfig.unitInfo.id)
            {
                case "T-05":
                    {
                        game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Attack));
                        yield return new WaitForSeconds(0.32f);
                        int amountHealToSurround = LiveData().ATK;
                        var surroundTarget = GetSurroundingUnits().Where(u => GetUnits(isEnemyOnly: IsConfusing, except: this).Contains(u));              
                        foreach (var target in surroundTarget)
                        {                           
                            yield return target.Recover(amountHealToSurround);
                        }
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Idle));
                        break;
                    }
                case "T-13":
                    {
                        game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Attack));
                        var allies = GetUnits(false, except: this);
                        var lowestHpAlly = allies.OrderBy(u => (double)u.LiveHP/u.MaxHp ).FirstOrDefault();
                        if(lowestHpAlly == null) break;
                        int amountHealToSurround = LiveData().ATK;
                        yield return lowestHpAlly.Recover(amountHealToSurround);
                        yield return game01.Helper.Delay(0.3f);
                        foreach (var u in allies)
                        {
                            yield return u.ClearDebuffs();
                        }
                        StartCoroutine(SetSubUnitAction(UnitActionFx.Idle));
                        break;
                    }
                default:
                    yield return ShowBattleAction(HealAction(), AttackActionType.Buff);
                    break;
            }
        }

        private IEnumerator SpecialAttack()
        {
            Logger.NotificationInfo($"({UniqueId}) Special attack!");
            switch (UnitConfig.unitInfo.id)
            {
                case "M-12":
                    var chanceRates = new List<int>() { 100, 50, 20 };
                    var aoeAttackValue = Common.round(LiveData().ATK * 0.7f);
                    var healAmount = Common.round(LiveHP * 0.6f);
                    var recoveringTarget = this;
                    if (IsConfusing)
                    {
                        chanceRates = new List<int>() { 0, -1, 100 };
                        recoveringTarget = GetRandomUnit();
                    }

                    var actionsWithChance = new Dictionary<int, IEnumerator>
                    {
                        // 50% Đánh thường với 100% dmg
                        { chanceRates[0], Attack() },
                        // 30% Đánh AOE với 70% dmg
                        {
                            chanceRates[1], Attack(dmg: aoeAttackValue, customAttackIndex: (int)AttackActionType.Skill2)
                        },
                        // Heal 60% HP hiện tại
                        {
                            chanceRates[2],
                            ShowBattleAction(recoveringTarget.Recover(healAmount), AttackActionType.Buff)
                        }
                    };
                    yield return ProcessActionByChance(actionsWithChance);
                    break;
                case "M-49":
                {
                    // Đến lượt, thực hiện 3 đòn tấn công độc lập liên tiếp, mỗi đòn DMG = 100% ATK.
                    yield return Attack();
                    yield return Attack();
                    yield return Attack();
                    break;
                }
                case "T-10":
                {
                    game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                    var allies = GetUnits(false, except:this);
                    foreach (var ally in allies)
                    {
                        yield return ally.ApplyStatusFx(UnitStatusFXs.Steel, 2, null);
                    }
                        yield return game01.Helper.Delay(0.4f);
                        yield return Attack();
                        break;
                }
                case "T-11":
                    {
                        game01.LogUnitBattle(UniqueId, new List<string>(), (int)AttackActionType.Normal, null);
                        var surroundUnits = GetSurroundingUnits();
                        yield return game01.Helper.Delay(1f);
                        yield return Attack(surroundUnits);
                        break;
                    }
                case "T-12":
                    {
                        yield return ApplyStatusFx(UnitStatusFXs.Cover, 2, null);
                        yield return ApplyStatusFx(UnitStatusFXs.Barricaded,2, null);
                        yield return ApplyStatusFx(UnitStatusFXs.Block, -1, null, value: 30);
                        break;
                    }
                case "T-06":
                    {
                        break;
                    }
            }
        }

        private IEnumerator ProcessActionByChance(Dictionary<int, IEnumerator> actionsWithChance)
        {
            // Roll
            var rolledPercentage = Common.random.Next(0, 101);
            Logger.Info("ProcessActionByChance", $"Rolled percentage={rolledPercentage}");

            // Validate and perform corresponding action
            // Sort chance by ascending order
            var sortedKeys = actionsWithChance.Keys.ToList();
            sortedKeys.Sort();
            foreach (var checkpoint in sortedKeys.Where(checkpoint => rolledPercentage <= checkpoint))
            {
                Logger.Info("ProcessActionByChance", $"Action with percentage={checkpoint} triggered");
                yield return actionsWithChance[checkpoint];
                // Exit
                yield break;
            }

            // Trigger last action if no action triggered (default action)
            Logger.Warning("ProcessActionByChance", $"Trigger default action");
            yield return actionsWithChance[sortedKeys[^1]];
        }


        private IEnumerator HealAction()
        {
            // StartCoroutine(Common.initEffectObject(healingFxPrefab, transform, LayerName: LayerName, sortingOrder: "100"));
            game01.LogTriggerEvent(RSGameSocketTriggerEventType.HealingBuff);
            SoundManager.Instance.PlaySfx(SfxClips.HealingAll);
            // yield return game01.Helper.Delay(0.3f);

            var units = new List<BattleUnit>() { GetUnitByPercentHP(IsConfusing) };
            var liveData = this.LiveData();
            foreach (var item in units)
            {
                if (item == null) continue;
                var value = liveData.ATK;
                StartCoroutine(item.Recover(value, playSound: false));
                yield return game01.Helper.Delay(0.5f);
            }

            yield return game01.Helper.Delay(0.5f);
        }

        public IEnumerator Attack(
            List<BattleUnit> targets,
            int dmg = -1,
            bool isTriggerAttack = false,
            int? customAttackIndex = null,
            bool ignoreElementBonus = false,
            bool isCounterAttack=false)
        {
            if (game01 is null) yield break;
            if (IsDead) yield break;
            if (dmg < 1)
            {
                var liveDt = LiveData();
                dmg = liveDt.ATK;
            }

            if (!targets.Any()) yield break;
            
            if (Logger.EnableVerboseLogs) print($"{UnitConfig.unitInfo.id} attack {string.Join(",", targets.Select(x=>x.UnitConfig.unitInfo.id))}");

            _lastAttack = null;
            var damage = dmg;
            _hasTargetPreAttackActionTriggered = false;
            var attackIndex = isTriggerAttack switch
            {
                false when UnitAttackAction == UnitAttackAction.RuneAction1 => (int)AttackActionType.Skill1,
                false when UnitAttackAction == UnitAttackAction.RuneAction2 => (int)AttackActionType.Skill2,
                false when UnitAttackAction == UnitAttackAction.RuneAction3 => (int)AttackActionType.Skill3,
                _ => customAttackIndex ?? (int)AttackActionType.Normal
            };

            // Pre attack actions
            yield return PreAttackAction(targets, damage, attackIndex, isTriggerAttack, ignoreElementBonus);

            if (!_hasTargetPreAttackActionTriggered)
            {
                // Trigger default action if pre attack action is not triggered
                yield return AttackAction(targets, damage, attackIndex, isTriggerAttack, ignoreElementBonus,isCounterAttack);
            }

            // Post attack actions
            yield return PostAttackAction(targets, targets.Count > 1,attackIndex,isCounterAttack);

            if (isTriggerAttack) yield break;
            
            

            foreach (var counterableTarget in _lastAttack?.Keys.ToList() ?? new List<BattleUnit>())
            {
                yield return counterableTarget.CounterAttackAction(this);
            }
        }

        public IEnumerator Attack(
            BattleUnit target = null,
            int dmg = -1,
            bool isTriggerAttack = false,
            int? customAttackIndex = null,
            bool ignoreElementBonus = false,
            bool isCounterAttack= false
        )
        {
            var isMultipleAttack = UnitConfig.unitInfo.attackType == AttackType.Aoe;
            if (!isMultipleAttack && target is { IsDead: true }) yield break;
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Staggered)) yield break;

            var attackIndex = isTriggerAttack switch
            {
                false when UnitAttackAction == UnitAttackAction.RuneAction1 => (int)AttackActionType.Skill1,
                false when UnitAttackAction == UnitAttackAction.RuneAction2 => (int)AttackActionType.Skill2,
                false when UnitAttackAction == UnitAttackAction.RuneAction3 => (int)AttackActionType.Skill3,
                _ => customAttackIndex ?? (int)AttackActionType.Normal
            };

            switch (UnitConfig.unitInfo.id)
            {
                // ATTACK MULTI UNITS ============
                case "M-12" when attackIndex == (int)AttackActionType.Skill2:
                case "U-67" when attackIndex == (int)AttackActionType.Skill3:
                    isMultipleAttack = true;
                    break;
            }

            isMultipleAttack = isMultipleAttack && target == null;
            var targetUnits = isMultipleAttack
                ? GetUnits(!IsConfusing, except: this)
                : new List<BattleUnit>()
                {
                    target
                    ?? GetRandomUnit(!IsConfusing, except: this)
                };
            if (!targetUnits.All(x => x is not null)) yield break;
            
            yield return Attack(targetUnits, dmg, isTriggerAttack, customAttackIndex, ignoreElementBonus,isCounterAttack);

        }


        public IEnumerator CounterAttackAction(BattleUnit target)
        {
            var canCounterAttack = _shouldCounterAttack || new List<ActionType>
            {
                ActionType.Idle,
                ActionType.CounterAttack
            }.Contains(UnitConfig.unitInfo.action);
            if (!canCounterAttack) yield break;
            if (target.IsDead) yield break;
            if(ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover) && !target.isEnemy) yield break; //nếu đang mang trong mình cover và bị đánh thì sẽ không đánh lại (dùng cho case đánh chính mình đối với ngựa tank)
            _counteredAttackDmg = UnitConfig.unitInfo.action switch
            {
                // Override counter attack dmg on default action types
                ActionType.CounterAttack => target.LiveData().ATK,
                ActionType.Idle => Common.round(target.LiveData().ATK * 0.3f),
                _ => _counteredAttackDmg
            };
            yield return Attack(target, _counteredAttackDmg, true);
            yield return game01.Helper.Delay(0.2f);
        }


        private IEnumerator PreAttackAction(List<BattleUnit> targets, int damage, int attackIndex, bool isTriggerAttack,
            bool ignoreElementBonus)
        {
            var target = targets.First();
            var passiveSkillTypes = new List<UnitSkillType>()
            {
                UnitSkillType.SplitFlesh
            };
            foreach (var skillType in passiveSkillTypes)
            {
                var skill = target.GetUnitSkill(skillType);
                if (skill == null) continue;
                switch (skillType)
                {
                    case (UnitSkillType.SplitFlesh):
                    {
                        yield return target.TriggerPassiveSkillAction(skill,
                            (data) => { _hasTargetPreAttackActionTriggered = true; });
                        if (!_hasTargetPreAttackActionTriggered) break;
                        yield return AttackAction(targets, 1, attackIndex, true, true);
                        break;
                    }
                    default:
                        _hasTargetPreAttackActionTriggered = true;
                        break;
                }

                break;
            }

            // Try getting coverable unit
            //for ally cover single attack
            if (targets.Count == 1)
            {
                var coveringUnit = targets[0].GetCoverableUnit(this);
                if (coveringUnit != null)
                {
                    Logger.Info("Attack", "Covering single attack");
                    targets.Clear();
                    targets.Add(coveringUnit);
                }
            }
        }


        private IEnumerator PostAttackAction(List<BattleUnit> targets,
            bool isMultipleAttack = false,int attackIndex=0,bool isCounterAttack=false)
        {
            var actor = this;
            foreach (var target in targets)
            {
                var targetPassiveSkills = new Dictionary<UnitSkillType, bool>()
                {
                    { UnitSkillType.Endure, !isMultipleAttack },
                    { UnitSkillType.HardenedFlesh, !target.IsDead },
                    { UnitSkillType.CeramicArmor, !target.IsDead && !isCounterAttack}, //Khi bị đánh lại bằng damage phản đòn -> ko kích hoạt passive phản đòn của CeramicArmor
                    { UnitSkillType.Foliage, !target.IsDead },
                    { UnitSkillType.EyesForEyes, !target.IsDead && !isCounterAttack }, //Khi bị đánh lại bằng damage phản đòn -> ko kích hoạt passive phản đòn của EyesForEyes
                    { UnitSkillType.EarthbornBlood, !target.IsDead && attackIndex>0   },
                    {
                        UnitSkillType.HealingSalt, !target.IsDead
                                                   && (_lastAttack?.Any((attackData) =>
                                                           attackData.Key.UniqueId == target.UniqueId
                                                           // Same time -> same attack
                                                           && attackData.Value.createdAt ==
                                                           target.FirstHitInTurn?.createdAt)
                                                       ?? false)
                    }
                };
                var actorPassiveSkills = new Dictionary<UnitSkillType, bool>()
                {
                    { UnitSkillType.ChainOfDeath, target.IsDead },
                    { UnitSkillType.Mudshot, !target.IsDead },
                    { UnitSkillType.PoisonBite, !target.IsDead },
                    { UnitSkillType.TrackingBug, !target.IsDead },
                    { UnitSkillType.SleepingPill, !target.IsDead },
                    { UnitSkillType.DulledSenses, !target.IsDead },
                    { UnitSkillType.PoisonTouch, !target.IsDead},
                    { UnitSkillType.Phalanx, !target.IsDead},
                    {
                        UnitSkillType.SharpKnives, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                   ?? false
                    },
                    {
                        UnitSkillType.TroubledWater, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                     ?? false
                    },
                    {
                        UnitSkillType.Whistle, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                               ?? false
                    },
                    {
                        UnitSkillType.Transparency, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                    ?? false
                    },
                    {
                        UnitSkillType.Photosynthesis, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                      ?? false
                    },
                    {
                        UnitSkillType.DarkWarp, _lastAttack?.Any((attackData) => attackData.Value.isCritical)
                                                ?? false
                    },
                };

                Logger.Info("Try triggering on actor side");
                // Trigger on actor side
                foreach (var skillData in actorPassiveSkills)
                {
          
                    var skill = actor.GetUnitSkill(skillData.Key);
                    if (skill == null) continue;
                    yield return actor.TriggerPassiveSkillAction(skill, canTrigger: skillData.Value, targets: targets);
                }

                Logger.Info("Try triggering on target side");
                // Trigger on target side
                foreach (var skillData in targetPassiveSkills)
                {
                    
                    var skill = target.GetUnitSkill(skillData.Key);
                    if (skill == null) continue;
                    yield return target.TriggerPassiveSkillAction(skill, canTrigger: skillData.Value,
                        targets: new List<BattleUnit>(){this});
                }

            

              
                
                yield return TriggerAttackEffect(target);
            }
        }

        private IEnumerator TriggerAttackEffect(BattleUnit target)
        {
            var effects = new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>();
            switch (target.UnitConfig.unitInfo.id)
            {
                default:
                {
                    var attackEffectsByChances =
                        new Dictionary<string, Dictionary<RSGameSocketActionUnitApplyStatusFx, int>>()
                        {
                            // - Mỗi đòn đánh có 25% khả năng gây trạng thái @Confused (1 lượt)
                            {
                                "M-13", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        25
                                    }
                                }
                            },
                            {
                                "M-16", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 50% khả năng gây trạng thái @Poison (1 lượt)
                            {
                                "M-25", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 1 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 50% khả năng gây trạng thái @Poison (1 lượt)
                            {
                                "M-30", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 1 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Sleep (3 lượt)
                            {
                                "M-22", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Sleep, turn = 3 },
                                        40
                                    }
                                }
                            },
                            {
                                "M-23", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Disarm, turn = 2 },
                                        40
                                    }
                                }
                            },
                            {
                                "M-35", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            {
                                "M-36", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            {
                                "M-38", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        20
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 25% khả năng gây trạng thái @Confused (1 lượt)
                            //update 11/10/2024 xóa bỏ hiệu ứng confuse của M40 https://app.clickup.com/t/86cvz4pnr
                            /*{
                                "M-40", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        25
                                    }
                                }
                            },*/
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Poison (1 lượt)
                            {
                                "M-41", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 1 },
                                        40
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 30% khả năng gây trạng thái @Sleep (2 lượt)
                            {
                                "M-43", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Sleep, turn = 2 },
                                        30
                                    }
                                }
                            },
                            // Mỗi đòn đánh có 50% khả năng gây trạng thái @Slow (2 lượt)
                            {
                                "M-53", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            //Mỗi đòn đánh có 40% khả năng gây trạng thái @Confused (1 lượt)
                            {
                                "M-54", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Confused, turn = 1 },
                                        40
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Poison (2 lượt)
                            {
                                "M-56", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Poison, turn = 2 },
                                        40
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 40% khả năng gây trạng thái @Disarm (1 lượt)
                            {
                                "M-50", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Disarm, turn = 1 },
                                        40
                                    }
                                }
                            },
                            // -Mỗi đòn đánh có 50% khả năng gây trạng thái @Slow (2 lượt)
                            {
                                "M-59", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        50
                                    }
                                }
                            },
                            // - Mỗi đòn đánh có 15% khả năng gây trạng thái @Slow (2 lượt)
                            {
                                "M-49", new Dictionary<RSGameSocketActionUnitApplyStatusFx, int>()
                                {
                                    {
                                        new RSGameSocketActionUnitApplyStatusFx()
                                            { status = UnitStatusFXs.Slow, turn = 2 },
                                        15
                                    }
                                }
                            },

                        };

                    effects = attackEffectsByChances.GetValueOrDefault(UnitConfig.unitInfo.id);
                    break;
                }
            }


            if (effects != null)
            {
                foreach (var item in effects)
                {
                    foreach (var (dmgTarget, attackData) in _lastAttack)
                    {
                        if (attackData.isEvaded) continue;
                        yield return ApplyStatusFxsByChance(dmgTarget, item.Value,
                            new List<RSGameSocketActionUnitApplyStatusFx>() { item.Key });
                    }
                }
            }

            yield return null;
        }


        private IEnumerator AttackAction(
            List<BattleUnit> targets,
            int damage,
            int attackIndex,
            bool isTriggerAttack,
            bool ignoreElementBonus = false,
            bool isCounterAttack=false)
        {
            targets = targets.FindAll(u => u is not null);
            var damageData = new Dictionary<BattleUnit, RSCheckDamageDie>();
            var pillarDmgValues = new Dictionary<BattleUnit, int>();

            var damageHp = damage;
            var forceCrit = game01.GetBuffBoolValue(RougelikeRelics.DiabloicGrail, this);
            var forceMiss = false;

            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.BlizzardCoat),
                (data) => { damageHp += data.ToInt(); });
            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.ScubaDiving),
                (data) => { damageHp += data.ToInt(); });


            foreach (var item in targets)
            {
                var damageDie = item.CalculateDamageToDie(
                    damageHp,
                    this,
                    ignoreElementBonus: ignoreElementBonus,
                    forceNormalAtk: ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Dull),
                    forceCrit: forceCrit,
                    forceMiss: forceMiss);
                pillarDmgValues.Add(item, damageDie.damageHp);

                var rsPillar = item.IsThunderRodCoverDamage(damageDie.damageHp, this);
                if (rsPillar.result)
                {
                    damageDie.damageHp = 0;
                    damageDie.isDead = false;
                }

                damageData.Add(item, damageDie);
            }

            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.GreatTree),
                (data) =>
                {
                    damageData.Clear();
                    var damageHpByUnitIds =
                        JsonConvert.DeserializeObject<Dictionary<string, int>>(JsonConvert.SerializeObject(data));
                    foreach (var (unitId, dmg) in damageHpByUnitIds)
                    {
                        var enemy = targets.First(u => u.UniqueId == unitId);
                        var damageDie = enemy.CalculateDamageToDie(
                            damageHp,
                            this,
                            ignoreElementBonus: ignoreElementBonus,
                            forceNormalAtk: ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Dull),
                            forceCrit: forceCrit,
                            forceMiss: forceMiss);
                        pillarDmgValues.ForceAdd(enemy, damageDie.damageHp, true);

                        var rsPillar = enemy.IsThunderRodCoverDamage(damageDie.damageHp, this);
                        if (rsPillar.result)
                        {
                            damageDie.damageHp = 0;
                            damageDie.isDead = false;
                        }

                        damageData.Add(enemy, damageDie);
                    }
                },
                targets: targets,
                data: new Dictionary<string, object>()
                {
                    { "ignore_element_bonus", ignoreElementBonus },
                    { "damage_hp", damageHp }
                });

            game01.LogUnitBattle(UniqueId, targets.Select(x => x.UniqueId).ToList(), attackIndex,
                damageData.Values.First());
            yield return ToggleBattleAction(targets, attackIndex, damageData.Values.First());
               

            var damageReason = GetDamageReason((AttackActionType)attackIndex);

            for (var i = 0; i < targets.Count; i++)
            {
                var item = targets[i];
                var damageDie = damageData[item];
                var damageValue = pillarDmgValues[item];
                damageDie.damageHp = damageValue;

                /*use for case :When attacked, Unit with this status will launch
            a counterattack on its attacker with DMG = 100% ATK. AND IF THIS IS A ATTACK COUNTER -> NOT RIPOSTE*/
                if (item.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Riposte) && damageDie.damageHp != 0 && !isCounterAttack)
                {
                    yield return Damage(item.UnitConfig.unitInfo.atk, null);
                    item.TryRiposte();
                }

                if (UnitConfig.unitInfo.id == "U-67")
                {
                    if (i == 0)
                        yield return item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                            customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded));
                    else
                        StartCoroutine(game01.Helper.DelayCoroutine(0.15f * (i - 1), () =>
                        {
                            StartCoroutine(item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                                customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded)));
                        }));
                }
                else
                {
                    if (i == targets.Count - 1)
                        yield return item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                            customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded));
                    else
                        StartCoroutine(item.DamageBegin(damageDie.damageHp, this, damageReason, isTriggerAttack,
                            customDamageData: damageDie, isAttackAction: true, forceCrit: damageDie.isCritical, forceMiss: damageDie.isEvaded, forceNormalAtk: !(damageDie.isCritical || damageDie.isEvaded)));
                }
            }

            foreach (var item in targets)
            {
                yield return item.DamageEnd();
            }

            if (!GameConfig.ShouldSkipVisual) yield return ToggleBattleAction(targets);

            game01.HasFirstAllyAttackTriggered =
                game01.HasFirstAllyAttackTriggered || (!this.isEnemy && !this.IsSubUnit);
            game01.HasFirstEnemyAttackTriggered =
                game01.HasFirstEnemyAttackTriggered || (this.isEnemy && !this.IsSubUnit);
            game01.HasFirstAllyAttackTriggeredInTurn =
                game01.HasFirstAllyAttackTriggeredInTurn || (!this.isEnemy && !this.IsSubUnit);
            game01.HasFirstEnemyAttackTriggeredInTurn =
                game01.HasFirstEnemyAttackTriggeredInTurn || (this.isEnemy && !this.IsSubUnit);

            // Validate > Delay for dying animation
            if (damageData.Count(x => x.Value.isDead) > 0)
            {
                yield return game01.Helper.Delay(0.25f);
            }

            // Update stats
            if (!(_firstAttack?.Any() ?? false)) _firstAttack = damageData;
            if (!(_firstAttackInTurn?.Any() ?? false)) _firstAttackInTurn = damageData;
            _lastAttack = damageData;
            _lastAttackInTurn = damageData;

        }

        // DEPRECATED (use Trigger<...>SkillAction() instead) 
        // private ReturnSet CheckSkillForAttack(UnitSkillType type)
        // {
        //     var rs = CheckUnitSkill(type);
        //     var atk = 0;
        //     
        //     if (!rs.result) return new ReturnSet(rs.result, atk);
        //
        //     var unitSkill = (UnitSkill)rs.data;
        //     atk = Common.round( LiveData().ATK * ((float)unitSkill.pA1 / 100.0f) );
        //     return new ReturnSet(rs.result, atk);
        // }

        public void PlaceCardBombTrigger(BattleCard card, BattleCell triggerCell, UnitSkillType unitSkillType)
        {
            if (_plantedBomb == null || _plantedBomb.Count == 0) return;
            if (!_plantedBomb.ContainsKey(unitSkillType)) return;
            var data = _plantedBomb[unitSkillType];
            if (!data.ContainsKey(triggerCell)) return;
            data[triggerCell] = true;
            _plantedBomb[unitSkillType] = data;
        }

        /// <summary>
        /// Áp dụng các rune kích hoạt Active Skill tương ứng (Skill 1,2,3)
        /// </summary>
        public void ApplySkillRune(BattleCard card = null)
        {
            var failed = false;
            UnitAttackAction = card?.cardConfig?.cardInfo?.unitShard.id switch
            {
                "UC-07" => UnitAttackAction.RuneAction2,
                "UC-09" => UnitAttackAction.RuneAction3,
                "UC-05" => UnitAttackAction.RuneAction1,
                _ => UnitAttackAction.DefaultAction
            };

            var unitSkill = GetSelectedUnitSkill();
            if (Logger.EnableVerboseLogs) Logger.Info(UnitAttackAction.ToString(), JsonConvert.SerializeObject(unitSkill));

            if (!(unitSkill?.active ?? false))
            {
                failed = true;
            }

            ProcessSkillFx(card?.cardConfig?.cardInfo?.unitShard?.id, failed, true);
        }

        private IEnumerator TryRevive(Action onRevived = null)
        {
            Logger.ValidInfo("Start TryRevive", $"[Unit: {UnitConfig?.unitInfo?.id}]/ [IsFullyDead:{IsFullyDead}]");
            if (IsFullyDead) yield break;
            var liveData = this.LiveData();
            var isRevived = false;

            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.LoyalSerf),
                (data) => { isRevived = true; }, !_revivedReasons.Contains(UnitSkillType.LoyalSerf.ToString()));

            if (!isRevived && !_revivedReasons.Contains(RougelikeRelics.FrozenFossil) &&
                game01.HasExternalBuff(RougelikeRelics.FrozenFossil))
            {
                var healAmount =
                    Common.round(liveData.MaxHP * game01.GetBuffFloatValue(RougelikeRelics.FrozenFossil, this));
                _revivedReasons.Add(RougelikeRelics.FrozenFossil);
                if(healAmount<=0) yield break; 
                game01?.ActionLogger.Info(
                    $"> [{UnitConfig.unitInfo.id}][REVIVED] (relic, recovered hp = {healAmount})");
                yield return Recover(healAmount, isReviveAction: true);
                isRevived = true;
                
                Logger.ValidInfo("Doing TryRevive", $"[Unit: {UnitConfig?.unitInfo?.id}]/ [healAmount:{healAmount}]/ [healAmount:{healAmount}]");
            }
            Logger.ValidInfo("End TryRevive", $"[Unit: {UnitConfig?.unitInfo?.id}]/ [isRevived:{isRevived}]");
            if (!isRevived) yield break;

            RemoveStatusFxs(ApplyingStatusFxs.Keys.ToList());
            onRevived?.Invoke();
        }

        // private IEnumerator TriggerTrailBlazer(Action onApplied = null)
        // {
        //     if (game01 is null) yield break;
        //     foreach (var unit in game01.units.Where(x => x.isEnemy == isEnemy && !x.IsDead))
        //     {
        //         if(game01 is null) continue;
        //         if (!CheckUnitSkill(UnitSkillType.Trailblazer).result) continue;

        //         var totalAlly = game01.units.Count(x => x.isEnemy == isEnemy && !x.IsDead);
        //         if( totalAlly > 3 || totalAlly < 1 || totalAlly == _trailblazerUnitCount) continue;
        //         _trailblazerUnitCount = totalAlly;

        //         if (totalAlly == 3)
        //         {
        //             _trailblazerPercentage = 0;
        //             continue;
        //         }

        //         var unitSkill = Common.unitInfoData.unitSkills.FirstOrDefault(x => x.type == UnitSkillType.Trailblazer);
        //         _trailblazerPercentage = totalAlly == 2 ? unitSkill.pA1 : unitSkill.pB1;
        //         game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][TRIGGERED] Trail Blazer skill ({_trailblazerUnitCount} -> {_trailblazerPercentage}%)");
        //     }
        //     onApplied?.Invoke();
        // }
    }
}
