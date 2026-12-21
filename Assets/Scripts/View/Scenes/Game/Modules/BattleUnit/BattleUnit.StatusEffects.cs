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
        //Khoa turn off
        /*private bool CanApplyStatusFx(UnitStatusFXs statucfansFx)
    {
        var validatableStatus = new List<UnitStatusFXs>() { UnitStatusFXs.Sleep, UnitStatusFXs.Confused };
        var hasAnyValidatableStatus = ApplyingStatusFxs.Keys.Count(status => validatableStatus.Contains(status)) > 0;

        var hasHellFetishLink = GetHellFetishes().Count > 0;
        Logger.ConditionalInfo("hasHellFetishLink", isTrue: hasHellFetishLink);
        return !(hasHellFetishLink) && !(hasAnyValidatableStatus && validatableStatus.Contains(statucfansFx));
    }*/

        public IEnumerator ApplyPoisonBomb(
            int totalTurns,
            BattleUnit owner,
            int value = 0,
            float atk = 0.0f,
            bool showTitle = true,
            bool shouldRelay = true)
        {
            if (shouldRelay) game01?.LogUnitApplyPoisonBomb(UniqueId, null, 3, showTitle: true);

            yield return ProcessPoisonBombAnimation();

            yield return ApplyStatusFx(
                UnitStatusFXs.Poison,
                totalTurns,
                owner,
                value,
                atk,
                showTitle,
                shouldRelay: shouldRelay);
        }

        public struct StructStatusFX
        {
            public UnitStatusFXs statusFx;
            public int totalTurns;
            public BattleUnit owner;
            public int value;
            public float atk;
            public bool showTitle;
            public bool isAffected;
            public bool shouldRelay;

            public StructStatusFX(
                BattleCell cell,
                UnitStatusFXs statusFx,
                int totalTurns,
                BattleUnit owner,
                int value = 0,
                float atk = 0.0f,
                bool showTitle = true,
                bool isAffected = false,
                bool shouldRelay = true
            )
            {
                this.statusFx = statusFx;
                this.totalTurns = totalTurns;
                this.owner = owner;
                this.value = value;
                this.atk = atk;
                this.showTitle = showTitle;
                this.isAffected = isAffected;
                this.shouldRelay = shouldRelay;
            }
        }

        /// <summary>
        /// Checking Conditions to can applyStatus
        /// </summary>
        /// <param name="statusFxData"></param>
        /// <param name="statusFx"></param>
        /// <returns></returns>
        private bool CanApplyStatus(UnitStatus statusFxData, UnitStatusFXs statusFx, int totalTurns)
        {
            var hasHellFetishLink = GetHellFetishes().Count > 0;
            //if unit have any buff and use status berserk
            if (statusFxData.buff && ApplyingStatusFxs.ContainsKey((UnitStatusFXs.Berserk))) return false;

            //check status Invincible -> can't get any DEBUFF
            if (ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Invincible))
            {
                /* HellFetish : Không nhận bất kì buff hoặc debuff bên khu vực triệu hồi*/
                if (statusFxData.buff && !hasHellFetishLink) return true;
                else return false;
            }                                                                    
            var validatableStatus = new List<UnitStatusFXs>() { UnitStatusFXs.Sleep, UnitStatusFXs.Confused };
            var hasAnyValidatableStatus =
                ApplyingStatusFxs.Keys.Count(status => validatableStatus.Contains(status)) > 0;
          
            Logger.ConditionalInfo("hasHellFetishLink", isTrue: hasHellFetishLink);
            
            //nếu đang có hellFetish
            //và unit đang mang status SLEEP HOẶC CONFUSED 
            //và status SẼ add vào là SLEEP HOẶC CONFUSED 
            //=> return FALSE
            if (hasHellFetishLink || (hasAnyValidatableStatus && validatableStatus.Contains(statusFx)))
                return false;


            if (totalTurns == 0) return false;
            return true;
        }

        /// <summary>
        /// Kích hoạt status fx lên 1 unit
        /// </summary>
        public IEnumerator ApplyStatusFx(
            UnitStatusFXs statusFx,
            int totalTurns,
            BattleUnit owner,
            int value = 0,
            float atk = 0.0f,
            bool showTitle = true,
            bool isTriggerAttack = false,
            bool forceApplyStatus=false,
            bool shouldRelay = true
        )
        { 
            if (IsDead || LiveHP <= 0) yield break;
            // Prevent adding debuff on immuned units
            Logger.Info($"[{UniqueId}] Try applying {statusFx.ToString()} on {this.UnitConfig.unitInfo.id} ({totalTurns}, {value})");
            if (TryImmune(statusFx)) yield break;
            
            var statusFxData = Common.unitInfoData.status.First(x => x.type == statusFx);
            if (!statusFxData.buff)
            {
                totalTurns =
                    Math.Max(
                        totalTurns - Common.round(game01.GetBuffFloatValue(RougelikeRelics.FlameGrimoire, this)),
                        0);
            }

            var canApplyStatus = forceApplyStatus == true ? true : CanApplyStatus(statusFxData, statusFx, totalTurns);
            Logger.ConditionalInfo(
                $"[{UniqueId}] Can Apply Status {statusFx.ToString()} on {this.UnitConfig.unitInfo.id} ({totalTurns}, {value})", isTrue: canApplyStatus);
            yield return TriggerPassiveSkillAction(GetUnitSkill(UnitSkillType.NonAbsorbent),
                onTriggered: (rs) => { canApplyStatus = false; }, canTrigger: !statusFxData.buff);
            if (!canApplyStatus) yield break;

            if (statusFxData.buff)
            {
                //logic of HC-73, check have any status buff in unit -> active damage to surrounding unit 
                var trapCells = _currentCell.GetSurroundingCells().Where(c => c.BearTrap != null && !c.BearTrap.IsUsing).ToList();
                if (trapCells.Count() > 0)
                {
                    for (int i = 0; i < trapCells.Count(); i++) StartCoroutine(trapCells[i].BearTrap.ActionTrap(shouldRelay));
                }
            }
          



            if (!isTriggerAttack && HasLink)
            {
                // Spread by VoodooDoll
                var voodooDolls = GetVoodooDolls();
                if (voodooDolls.Count > 0)
                {
                    foreach (var link in voodooDolls)
                    {
                        yield return link.Spread(
                            this,
                            0,
                            (unit, spreadedValue) =>
                                unit.ApplyStatusFx(
                                    statusFx,
                                    totalTurns,
                                    owner,
                                    value,
                                    atk,
                                    showTitle,
                                    isTriggerAttack: true));
                    }
                    yield break;
                }
            }
            
            var ownerId = owner is null ? UniqueId : owner.UniqueId;
            var data = new RSBattleUnitApplyingStatus()
            {
                isBuff = statusFxData.buff,
                turn = totalTurns,
                value = value,
                atk = atk,
                ownerId = ownerId
            };

            // Stacking fx (if possible)
            // otherwise get the most turn 
            bool IsOwnedFx = false;
            if (ApplyingStatusFxs.ContainsKey(statusFx))
            {
                IsOwnedFx = true;
                data = ApplyingStatusFxs[statusFx];
                var hasInfiniteTurn = data.turn < 0;

                // Prevent adding/setting on infinite turn (-1)
                if (statusFxData.stackable)
                {
                    data.value += value;
                    data.atk += atk;
                    data.turn += (hasInfiniteTurn ? 0 : totalTurns);
                }
                else
                {
                    data.value = value;
                    data.atk = atk;
                    data.turn = (hasInfiniteTurn ? data.turn : Math.Max(totalTurns, data.turn));
                }

            }
            else
            {
                ApplyingStatusFxs.Add(statusFx, data);
            }

            game01?.ActionLogger.Info(
                $"> [{UniqueId}][STATUS_FX_APPLIED] {statusFx.ToString()} (turn = {data.turn}, value = {data.value}, ATK = {data.atk})");

            if (shouldRelay)
            {
                yield return TrySpecialBehavior(statusFxData);
                if(statusFx == UnitStatusFXs.Block && IsOwnedFx){
                   data.value = value;
                }
                game01.LogUnitApplyStatusFx(
                    UniqueId,
                    statusFx,
                    data,
                    showTitle);
            }


            Logger.Info("Applying status fxs (UPDATED)", JsonConvert.SerializeObject(ApplyingStatusFxs));
            yield return ProcessApplyingStatusFx(statusFx, data, showTitle, value);
            OnStatusFxChanged?.Invoke(statusFx);
        }

        private IEnumerator TrySpecialBehavior(object validateData)
        {
            switch (UnitConfig.unitInfo.id)
            {
                case "M-49":
                {
                    // - Mỗi khi nhận trạng thái Debuff (không tính trạng thái Stun khi bị đánh trí mạng), Enemy tăng thêm 3 @Critical .
                    var statusFxData = (UnitStatus)validateData;
                    if (statusFxData.buff || statusFxData.id == "F-43") yield break;
                    yield return ApplyStatusFx(UnitStatusFXs.Critical, -1, null, 3);
                    break;
                }
            }
        }

        public IEnumerator ProcessApplyingStatusFx(
            UnitStatusFXs statusFx,
            RSBattleUnitApplyingStatus data,
            bool showTitle = true,
            int addingValue = 0
        )
        {
            lock (ApplyingStatusFxs)
            {
                ApplyingStatusFxs[statusFx] = data;
            }

            if (UnitCircle != null) UnitCircle.ToggleStatus(statusFx, true);
            var text = statusFx.ToString();

            switch (statusFx)
            {
                case UnitStatusFXs.Weak:
                {
                    if(game01.Mode == GameMode.Client || game01.Mode == GameMode.Playback) break;
                    if(ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Weak) && MaxHp < _initMaxHP) break;
                    if(_initMaxHP == 0) _initMaxHP = MaxHp; 
                       HP -= Common.round(MaxHp * 0.2f);
                      if(LiveHP > HP){
                      _hpRecoverAfterWeak = (LiveHP - HP);
                       LiveHP = HP;
                      }
                    break;
                }
                case UnitStatusFXs.Frostbite:
                    LiveBLK = 0;
                    RefreshHpCircleBar();
                    break;
                case UnitStatusFXs.Block:
                    text = $"+{addingValue} Block";
                    yield return ShowBlockFx();
                    LiveBLK = Math.Max(LiveBLK + addingValue, 0);
                    // RefreshHpCircleBar();
                    break;
                case UnitStatusFXs.Critical:
                    text = $"+{addingValue} Critical";
                    break;
                case UnitStatusFXs.Slow:
                {
                    ShowSlowFx();
                    break;
                }
                default:
                {

                    ToggleStatusFx(statusFx, true);
                    break;
                }
            }

            var status = Common.unitInfoData.status.First(x => x.type == statusFx);
            var textColor = status.buff ? Common.hexColor("FFA500") : Common.hexColor("9300FF");

            // Apply status fx prefab
            if (statusFx != UnitStatusFXs.Staggered && statusFx!=UnitStatusFXs.Block)
            {
                var displayFx = status.buff ? GameResourceFx.QuickBuff : GameResourceFx.QuickDebuff;
                SoundManager.Instance.PlaySfx(SfxClips.QuickBuff);
                StartCoroutine(ShowGameObjectFx(displayFx, sortingOrder: "10"));
            }

            if (!showTitle) yield break;
            StartCoroutine(ShowText(text, color: textColor, isShaking: false, fontSize: 36));
            yield return game01.Helper.Delay(0.6f);
        }

        //apply block here
        public IEnumerator ApplyBlock()
        {
            var liveDt = LiveData();
            if (liveDt.MaxBLK > 0)
            {
                game01.ActionLogger.Info($"[{UniqueId}]{liveDt.MaxBLK} Block applied");
                yield return ApplyStatusFx(UnitStatusFXs.Block, -1, null, liveDt.MaxBLK);
                RefreshHpCircleBar();
            }
        }

        /// <summary>
        /// UC-65: Ở đầu Action Phase của lượt tiếp theo (không phải lượt hiện tại), Unit nhận @Steel ((pA) lượt) và @Regen ((pB) lượt)
        /// </summary>
        /// <returns></returns>
        private IEnumerator TryInjection()
        {
            //logic of U-65,check at the start of the next turn have any status need run
            if (applyStatusFxsNextTurn.Count > 0)
            {
                foreach (var statusFX in applyStatusFxsNextTurn)
                {
                    yield return ApplyStatusFx(statusFX.statusFx, statusFX.totalTurns,
                        statusFX.owner);
                }

                applyStatusFxsNextTurn.Clear();
            }
        }

        public void RemoveStatusFxs(
            List<UnitStatusFXs> removeableStatuses,
            bool shouldRelay = true)
        {
            if (!removeableStatuses.Any()) return;
            if (shouldRelay) game01.LogUnitRemoveStatus(this, removeableStatuses);
            foreach (var statusFx in removeableStatuses)
            {
                if(statusFx == UnitStatusFXs.Weak && shouldRelay){
                HP = _initMaxHP;
                if(_hpRecoverAfterWeak > 0 && !IsDead){
                LiveHP += _hpRecoverAfterWeak;
                _hpRecoverAfterWeak = 0;
                }
                }
                game01.ActionLogger.Info($"[INFO][REMOVING status {statusFx.ToString()}]");
                
                lock (ApplyingStatusFxs)
                {
                    ApplyingStatusFxs.ForceRemove(statusFx);
                    if (statusFx == UnitStatusFXs.Block)
                    {
                        LiveBLK = 0;
                    }
                }

               
                ToggleStatusFx(statusFx, false);
                if (UnitCircle != null) UnitCircle.ToggleStatus(statusFx, false);
            }
        }

        public void TryRemoveStatusFxs()
        {
            var removeableStatuses = new List<UnitStatusFXs>();
          //  Logger.Info("TryRemoveStatusFxs:", UnitConfig.unitInfo.id);
            foreach (var statusFx in ApplyingStatusFxs.Keys.ToList())
            {
                var data = ApplyingStatusFxs[statusFx];
                Logger.Info("TryRemoveStatusFxs loop:", UnitConfig.unitInfo.id+"/"+data.turn+"/"+data.value);
                if (data.turn <= -1) continue;
                if (data.value == 0 && data.turn == 0) removeableStatuses.Add(statusFx);
                else data.turn -= 1;
                game01.ActionLogger.Info($"[INFO][{statusFx.ToString()}] turn left = {data.turn}");
                if (data.turn == 0){
removeableStatuses.Add(statusFx);
                } 
                if (UnitCircle != null) UnitCircle.RefreshStats(statusFx, data);
            }

            RemoveStatusFxs(removeableStatuses);
        }

        public void TryResetBlockHP() //reset block when end turn && block < 1
        {
            //if unit using status barricaded -> break
            if (ApplyingStatusFxs.ContainsKey((UnitStatusFXs.Barricaded))) return;

            var liveDt = LiveData();
            var maxBlockDecreased = liveDt.LiveBLK;
            var rr44Value = Common.round(game01.GetBuffFloatValue(RougelikeRelics.ShieldInsignia, this));
            if (rr44Value != 0) maxBlockDecreased = rr44Value;
            LiveBLK = Math.Max(liveDt.LiveBLK - maxBlockDecreased, 0);
        }

        public void TryWakeUpFromSleep()
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Sleep)) return;
            RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Sleep });
        }

        private bool TryRiposte()
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Riposte)) return false;
            ApplyingStatusFxs[UnitStatusFXs.Riposte].value -= 1;
            OnStatusFxChanged?.Invoke(UnitStatusFXs.Riposte);

            if (ApplyingStatusFxs[UnitStatusFXs.Riposte].value < 1)
            {
                RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Riposte });
            }
            return true;
        }

        private bool TryImmune(UnitStatusFXs statusFx, bool shouldTrigger = true)
        {
            // Với mỗi đơn vị của Effect này, vô hiệu hóa một hiệu ứng Debuff độc nhất mà đáng lẽ Unit phải nhận được, sau đó trừ đi một đơn vị của Effect này.
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Immune)) return false;
            if (ApplyingStatusFxs[UnitStatusFXs.Immune].value < 1) return false;

            var unitStatus = Common.unitInfoData.status.First(x => x.type == statusFx);
            if (unitStatus.buff) return false;

            if (shouldTrigger)
            {
                ApplyingStatusFxs[UnitStatusFXs.Immune].value -= 1;
                OnStatusFxChanged?.Invoke(UnitStatusFXs.Immune);
                if (ApplyingStatusFxs[UnitStatusFXs.Immune].value < 1)
                {
                    RemoveStatusFxs(new List<UnitStatusFXs>() { UnitStatusFXs.Immune });
                }
            }

            return true;
        }

        //KHOA TURN OFF
        /*private bool CanBeInvincible(UnitStatusFXs statusFx)
    {
        //check if invincible -> not take nothing exception "buff"
        if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Invincible)) return false;

        var unitStatus = Common.unitInfoData.status.First(x => x.type == statusFx);
        if (unitStatus.buff) return false;
        return true;
    }*/

        private ReturnSet TryCover(bool isRealCover)
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover)) return new ReturnSet(false);

            var data = ApplyingStatusFxs[UnitStatusFXs.Cover];
            var coverDamage = data.coverDamage;
            if (isRealCover) data.coverDamage = 0;
            
            game01?.ActionLogger.Info($"[{UnitConfig.unitInfo.id}][COVER] Triggered -> {coverDamage}");
            return new ReturnSet(true, coverDamage);
        }

        private void ResetCover()
        {
            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover)) return;
            var data = ApplyingStatusFxs[UnitStatusFXs.Cover];
            data.coverDamage = 0;
        }

        public IEnumerator ClearDebuffs(bool shouldRelay = true)
        {
            if (shouldRelay) game01.LogUnitClearDebuff(this.UniqueId);
            // StartCoroutine(Common.initEffectObject(clearAllBuffPrefab, transform, LayerName: LayerName, sortingOrder: "100", delayDestroy: 2));
            // StartCoroutine(showSpineEffect(StatusEffectAssetType.ClearAllBuff, delayDestroy: 5f));
            StartCoroutine(ShowGameObjectFx(GameResourceFx.ClearDebuffFx));
            SoundManager.Instance.PlaySfx(SfxClips.Purify);


            StartCoroutine(game01.Helper.DelayCoroutine(0.2f,
                () =>
                {
                    UnityThread.executeCoroutine(ShowText("Purified", Common.hexColor("009CFF"), isShaking: false));
                }));
            lock (ApplyingStatusFxs)
            {
                var removeDebuff = GetDebuffStatusFxs();
                RemoveStatusFxs(removeDebuff);
            }

            yield return game01.Helper.Delay(0.25f);
        }

        public IEnumerator ClearBuffs(bool shouldRelay = true)
        {
            if (shouldRelay) game01.LogUnitClearBuff(this.UniqueId);
            lock (ApplyingStatusFxs)
            {
                var removeBuff = GetBuffStatusFxs();
                RemoveStatusFxs(removeBuff);
                
            }

            yield return game01.Helper.Delay(0.25f);
        }

        private List<UnitStatusFXs> GetDebuffStatusFxs()
        {
            lock (ApplyingStatusFxs)
            {
                var applyingStatusKeys = new List<UnitStatusFXs>();
                applyingStatusKeys.AddRange(ApplyingStatusFxs.Keys);

                var result = new List<UnitStatusFXs>();

                foreach (var item in applyingStatusKeys)
                {
                    if (!ApplyingStatusFxs.ContainsKey(item)) continue;
                    var unitStatus = Common.unitInfoData.status.First(x => x.type == item);
                    if (unitStatus.buff) continue;
                    result.Add(item);
                }

                return result;
            }
        }

        private List<UnitStatusFXs> GetBuffStatusFxs()
        {
            lock (ApplyingStatusFxs)
            {
                var applyingStatusKeys = new List<UnitStatusFXs>();
                applyingStatusKeys.AddRange(ApplyingStatusFxs.Keys);
                var result = new List<UnitStatusFXs>();

                foreach (var item in applyingStatusKeys)
                {
                    if (!ApplyingStatusFxs.ContainsKey(item)) continue;
                    var unitStatus = Common.unitInfoData.status.First(x => x.type == item);
                    if (!unitStatus.buff) continue;
                    result.Add(item);
                }
                return result;
            }
        }

        // public IEnumerator ShowStackingStatusFx(StackableStatusActionType action, StackableStatusType status, bool shouldRelay = true) {
        //     if (shouldRelay) game01.LogStackingStatus(
        //         this, 
        //         action, 
        //         status,
        //         StackableStatuses[status]); 
        //     
        //     switch (action) {
        //         case StackableStatusActionType.Push: {
        //             switch (status)  {
        //                 case StackableStatusType.HealingOrb: {
        //                     yield return ShowText("+1 Healing orb", Color.green, shouldRelay: shouldRelay);
        //                     ToggleStatusFx(
        //                         StatusEffectAssetType.StackableHealingOrb,
        //                         animationName: $"{StackableStatuses[StackableStatusType.HealingOrb].currentCount} idle",
        //                         shouldLoop: true, isOn: true);
        //                     yield return game01.Helper.Delay(0.2f);
        //                     break;
        //                 }
        //                 case StackableStatusType.Fury: {
        //                     yield return ShowText("+1 Fury", Color.red, shouldRelay: shouldRelay);
        //                     break;
        //                 }
        //             }
        //             break;
        //         }
        //         case StackableStatusActionType.Set:
        //         {
        //             switch (status)  {
        //                 case StackableStatusType.Fury: {
        //                     yield return ShowText($"+{StackableStatuses[StackableStatusType.Fury].currentCount} Fury", Color.red, shouldRelay: shouldRelay);
        //                     break;
        //                 }
        //             }
        //             break;
        //         }
        //         case StackableStatusActionType.Pop:
        //         {
        //             switch (status)
        //             {
        //                 case StackableStatusType.HealingOrb:
        //                 {
        //                     // var text = $"-{StackableStatuses[StackableStatusType.HealingOrb].currentCount} Healing orbs";
        //                     // game01.logUnitActionText(this.UniqueId, text, Color.green);
        //                     // yield return ShowText(text, Color.green);
        //
        //                     ToggleStatusFx(
        //                         StatusEffectAssetType.StackableHealingOrb,
        //                         animationName: $"light ball heal", shouldLoop: false, isOn: true);
        //                     for (var i = 0; i < StackableStatuses[StackableStatusType.HealingOrb].currentCount; i++)
        //                     {
        //                         ToggleStatusFx(
        //                             StatusEffectAssetType.StackableHealingOrb,
        //                             index: i,
        //                             animationName: $"{(i + 1)} ball heal", shouldLoop: false);
        //                     }
        //                     
        //                     yield return game01.Helper.Delay(1f);
        //                     ToggleStatusFx(StatusEffectAssetType.StackableHealingOrb, isOn: false);
        //                     break;
        //                 }
        //             }
        //             break;
        //         }
        //     }
        // }
    }
}
