using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.WaveDefense.Entities;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;


/// <summary>
/// Validate/Storing external data (buffs, debuffs)
/// </summary>
namespace Game
{
    public partial

    class Game01 : MonoBehaviour
    {
        [Header("[DEBUG] External buffs/debuffs")] [SerializeField, ReadOnly]
        public List<string> ExternalBuffs = new List<string>();

        [SerializeField, ReadOnly] public List<string> ExternalDebuffs = new List<string>();
        [SerializeField, ReadOnly] public List<string> UsedExternalBuffs = new List<string>();
        public readonly Dictionary<string, int> StackCounter = new Dictionary<string, int>();

        private const string None = "None";

        public void AddStackToCounters()
        {
            foreach (var stackId in StackCounter.Keys.ToList())
            {
                StackCounter[stackId] += 1;
            }
        }

        public void SetStackCounters(Dictionary<string, int> stackCounters)
        {
            Logger.Info("Init stack counter", JsonConvert.SerializeObject(stackCounters));
            foreach (var (id, value) in stackCounters)
            {
                StackCounter.ForceAdd(id, value, true);
            }
        }

        public bool HasExternalBuff(string buff) => buff == None || ExternalBuffs.Contains(buff);
        public bool HasExternalDebuff(string debuff) => debuff == None || ExternalDebuffs.Contains(debuff);

        public IEnumerator TriggerBuffAction(string buff, bool shouldSkipValidation = false)
        {
            if (!shouldSkipValidation && !HasExternalBuff(buff)) yield break;
            ActionLogger.Info($"[BUFF activated][{buff}]");
            Logger.Info("Current counters", $"{JsonConvert.SerializeObject(StackCounter)}");


            switch (buff)
            {
                case RougelikeRelics.CelestialHorn:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    // Tất cả Unit đồng minh nhận (pA) @Block trong lượt thứ (pB) của mỗi trận đấu.
                    if (CurrentTurn == relic.pB)
                    {
                        var targets = GetAllyUnits(true);
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var item = targets[i];
                            if (i == targets.Count - 1)
                                yield return item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true);
                            else
                                StartCoroutine(item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true));
                        }
                    }

                    break;
                }
                case RougelikeRelics.HolyRoot:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    // Tất cả Unit đồng minh nhận (pA) @Block trong lượt thứ (pB) của mỗi trận đấu.
                    if (CurrentTurn == relic.pB)
                    {
                        var targets = GetAllyUnits(true);
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var item = targets[i];
                            if (i == targets.Count - 1)
                                yield return item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true);
                            else
                                StartCoroutine(item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true));
                        }
                    }

                    break;
                }
                case RougelikeRelics.TitanicStaff:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    // Tất cả Unit đồng minh nhận (pA) @Block trong lượt thứ (pB) của mỗi trận đấu.
                    if (CurrentTurn == relic.pB)
                    {
                        var targets = GetAllyUnits(true);
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var item = targets[i];
                            if (i == targets.Count - 1)
                                yield return item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true);
                            else
                                StartCoroutine(item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true));
                        }
                    }

                    break;
                }
                case RougelikeRelics.BenedictionGrail:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    //Cứ mỗi *(pA)* lượt (xuyên qua trận đấu.), hồi phục *(pB)*% MaxHP cho Unit với %HP thấp nhất
                    var currentCounter = StackCounter.GetValueOrDefault(RougelikeRelics.BenedictionGrail);
                    if (currentCounter == 0 || relic.pB == 0) break;
                    var canTrigger = (currentCounter * 1f % relic.pA) == 0;
                    if (!canTrigger) break;

                    var selectedUnit = GetAllyUnits(true).OrderBy(u => u.LiveHP).FirstOrDefault();
                    if (selectedUnit == null) break;

                    yield return selectedUnit.Recover(Common.round(selectedUnit.MaxHp * relic.pA / 100f),
                        shouldNotSpread: true);
                    break;
                }
                case RougelikeRelics.InvincibleGauntlet:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    // Cứ mỗi (pB) lượt (xuyên trận đấu), tất cả Unit đồng minh sẽ nhận được @Invincible ((pA) lượt) vào đầu lượt đó.
                    var currentCounter = StackCounter.GetValueOrDefault(RougelikeRelics.InvincibleGauntlet);
                    if (currentCounter == 0 || relic.pA == 0) break;
                    var canTrigger = (currentCounter * 1f % relic.pB) == 0;

                    if (!canTrigger) break;

                    var targets = GetAllyUnits(true);
                    for (var i = 0; i < targets.Count; i++)
                    {
                        var item = targets[i];
                        if (i == targets.Count - 1)
                            yield return item.ApplyStatusFx(UnitStatusFXs.Invincible, relic.pA, null, isTriggerAttack: true);
                        else
                            StartCoroutine(item.ApplyStatusFx(UnitStatusFXs.Invincible, relic.pA, null,
                                isTriggerAttack: true));
                    }

                    break;
                }
                case RougelikeRelics.BlightTome:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    // Mỗi khi người chơi chơi (pB) bài Địa hình trong cùng một Command Phase, mọi Unit đối thủ sẽ nhận (pA) DMG vào đầu Action Phase cùng lượt đó.
                    if (AllyTerrainShardUsedInCurrentTurn >= relic.pB)
                    {
                        var targets = GetEnemyUnits(true);
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var item = targets[i];
                            if (i == targets.Count - 1)
                                yield return item.DamageBegin(relic.pA, null, isTriggerAttack: true);
                            else StartCoroutine(item.DamageBegin(relic.pA, null, isTriggerAttack: true));
                        }

                        foreach (var item in targets)
                        {
                            yield return item.DamageEnd();
                        }
                    }

                    break;
                }
                case RougelikeRelics.DarkStar:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    // Mỗi khi người chơi chơi (pB) bài Unit trong cùng một Command Phase, mọi Unit đồng minh sẽ nhận (pA) @Block.
                    if (AllyUnitShardUsedInCurrentTurn >= relic.pB)
                    {
                        var targets = GetAllyUnits(true);
                        for (var i = 0; i < targets.Count; i++)
                        {
                            var item = targets[i];
                            if (i == targets.Count - 1)
                                yield return item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true);
                            else
                                StartCoroutine(item.ApplyStatusFx(UnitStatusFXs.Block, -1, null, relic.pA,
                                    isTriggerAttack: true));
                        }
                    }

                    break;
                }

            }
        }

        public IEnumerator TriggerBuffAction(string buff, BattleUnit unit, bool shouldSkipValidation = false)
        {
            if (!shouldSkipValidation && !HasExternalBuff(buff)) yield break;
            ActionLogger.Info($"[BUFF activated][{buff}]");

            switch (buff)
            {
                case WaveDefenseBuff.TriggerEarthUnit30BlockEachTurn:
                {
                    if (!unit.isEnemy && unit.Element == ElementType.Earth)
                    {
                        yield return unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null, 30);
                    }

                    break;
                }
                case WaveDefenseBuff.TriggerAllUnit15P_HpEachWave:
                {
                    if (!unit.isEnemy)
                    {
                        yield return unit.Recover(Common.round(0.15f * unit.LiveData().MaxHP));
                    }

                    break;
                }
                case RougelikeRelics.StormSkull:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    // Mỗi khi có một đối thủ bị kết liễu, một Unit đồng minh ngẫu nhiên sẽ nhận được @Haste ((pA) lượt)
                    if (!unit.isEnemy) break;
                    var selectedUnit = Common.PickFromList(GetAllyUnits(true));
                    if (selectedUnit == null) break;
                    yield return selectedUnit.ApplyStatusFx(UnitStatusFXs.Haste, relic.pA, null, isTriggerAttack: true);
                    break;
                }
            }
        }

        public IEnumerator TriggerDebuffAction(string debuff, BattleUnit unit, bool shouldSkipValidation = false)
        {
            if (!shouldSkipValidation && !HasExternalDebuff(debuff)) yield break;
            ActionLogger.Info($"[DEBUFF activated][{debuff}]");

            switch (debuff)
            {
                case WaveDefenseDebuff.AddAllEnemy20BlockEachTurn:
                {
                    if (unit.isEnemy)
                    {
                        yield return unit.ApplyStatusFx(UnitStatusFXs.Block, -1, null, 20);
                    }

                    break;
                }
            }
        }

        public float GetBuffFloatValue(string buff, BattleUnit unit, object data = null)
        {
            return GetBuffFloatValue(buff, unit?.UnitConfig, unit?.isEnemy ?? false, unit?.IsSubUnit ?? false, data);
        }

        public bool GetBuffBoolValue(string buff, BattleUnit unit)
        {
            return GetBuffFloatValue(buff, unit?.UnitConfig, unit?.isEnemy ?? false, unit?.IsSubUnit ?? false) == 1;
        }

        public float GetBuffFloatValue(
            string buff,
            UnitConfig unitConfig = null,
            bool isEnemy = false,
            bool isSubUnit = false,
            object data = null)
        {
            if (!HasExternalBuff(buff)) return 0;
            var rs = 0f;
            switch (buff)
            {
                case WaveDefenseBuff.AddWindUnit30P_Spd:
                {
                    if (unitConfig == null) rs = 0;
                    if (unitConfig?.unitInfo.element == ElementType.Wind && !isEnemy) rs = 0.3f;
                    break;
                }
                case WaveDefenseBuff.AddWaterUnit30P_MaxHp:
                {
                    if (unitConfig == null) rs = 0;
                    if (unitConfig?.unitInfo.element == ElementType.Water && !isEnemy) rs = 0.3f;
                    break;
                }
                case WaveDefenseBuff.AddFireUnit30P_ATK:
                {
                    if (unitConfig == null) rs = 0;

                    if (unitConfig?.unitInfo.element == ElementType.Fire && !isEnemy) rs = 0.3f;
                    break;
                }
                case WaveDefenseBuff.AddAllUnit15P_CritChance:
                {
                    if (unitConfig == null) rs = 0;

                    if (!isEnemy) rs = 0.15f;
                    break;
                }
                case WaveDefenseBuff.AddAllSubUnit30MaxHp:
                {
                    if (unitConfig == null) rs = 0;
                    if (isSubUnit && !isEnemy) rs = 30;
                    break;
                }
                case WaveDefenseBuff.AddAllTotem1TurnAlive:
                {
                    rs = 1;
                    break;

                }
                case RougelikeRelics.DemonsGrimoire:
                {
                    if (unitConfig == null) rs = 0;

                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    // Unit đồng minh không thể nhận sát thương chí mạng.
                    if (isEnemy) break;
                    rs = 1;
                    break;

                }
                case RougelikeRelics.SparrowUrn:
                {
                    if (unitConfig == null) rs = 0;
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    if (isEnemy) break;
                    rs = relic.pA;
                    break;

                }
                case RougelikeRelics.DominionArk:
                {
                    if (unitConfig == null) break;
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    // Tăng (pA)% sát thương của đòn đánh đầu tiên của Unit đồng minh mỗi trận đấu
                    if (isEnemy) break;
                    if (HasFirstAllyAttackTriggered) break;
                    rs = relic.pA / 100f;
                    break;

                }
                case RougelikeRelics.FlameGrimoire:
                {
                    if (unitConfig == null) rs = 0;
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    // -(pA) lượt hiệu lực cho mọi Debuff mà Unit đồng minh nhận được.
                    if (isEnemy) break;
                    rs = relic.pA;

                    break;
                }
                case RougelikeRelics.DiabloicGrail:
                {
                    if (unitConfig == null) break;
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    if (isEnemy) break;
                    if (isSubUnit) break;

                    // Sửa logic: số lượng Rune 3 sọ sử dụng sẽ là biến (pA), và (pA) = 3
                    if (Ally3StarRuneUsedInCurrentTurn < relic.pA) break;
                    // Mỗi lượt, nếu người chơi sử dụng ít nhất một Rune 3 sọ, thì đòn đánh đầu tiên của Unit đồng minh trong Action Phase sẽ chắc chắn là đòn trí mạng.
                    if (HasFirstAllyAttackTriggeredInTurn) break;

                    Logger.Info("Diabolic grail triggered!!!");
                    rs = 1; // true
                    break;

                }
                case RougelikeRelics.SacredTiara:
                {
                    if (unitConfig == null) break;
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    // (DEPRECATED) Ngăn chặn lần nhận sát thương đầu tiên mỗi trận của tất cả Unit đồng minh. Sát thương nhận được = 0.

                    if (isEnemy) break;
                    // Sửa logic: Giảm (pA)% DMG cho lần nhận sát thương đầu tiên mỗi trận của tất cả Unit đồng minh.
                    rs = data.ToFloat() * relic.pA / 100f;
                    break;
                }
                case RougelikeRelics.DamnationShard:
                {
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;
                    // Mỗi lượt, người chơi chỉ có thể rút tối đa *(pB)* lá Rune.
                    rs = relic.pB;
                    break;
                }

                case RougelikeRelics.FrozenFossil:
                {
                    if (unitConfig == null) rs = 0;
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    if (UsedExternalBuffs.Contains(relic.id)) break;
                    if (isEnemy) break;
                    // Khi có một Unit chết, lập tức hồi sinh Unit đó và hồi phục về đầy HP. Relic chỉ hiệu lực một lần duy nhất.
                    rs = 1;
                    UsedExternalBuffs.Add(relic.id);
                    break;
                }
                case RougelikeRelics.ShieldInsignia:
                {
                    if (unitConfig == null) rs = 0;
                    var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == buff);
                    if (relic == null) break;

                    // Khi kết thúc Action Phase mỗi lượt, thay vì xóa hết @Block, Unit đồng minh chỉ bị xóa mất tối đa (pA) 
                    return relic.pA;
                }
            }

            if (rs != 0)
            {
                ActionLogger.Info($"[BUFF triggered][{buff}]");
            }

            return rs;
        }

        public float GetDebuffValue(string buff, BattleUnit unit)
        {
            return GetDebuffValue(buff, unit.UnitConfig, unit.isEnemy, unit.IsSubUnit);
        }

        public float GetDebuffValue(
            string debuff,
            UnitConfig unitConfig,
            bool isEnemy = false,
            bool isSubUnit = false)
        {
            if (!HasExternalBuff(debuff)) return 0;
            ActionLogger.Info($"[DEBUFF activated][{debuff}]");
            switch (debuff)
            {
                case WaveDefenseDebuff.AddAllEnemy15P_Spd:
                {
                    if (isEnemy) return 0.15f;
                    break;
                }
                case WaveDefenseDebuff.AddAllEnemy15P_MaxHp:
                {
                    if (isEnemy) return 0.15f;
                    break;
                }
                case WaveDefenseDebuff.AddAllEnemy15P_ATK:
                {
                    if (isEnemy) return 0.15f;
                    break;
                }
            }

            return 0;
        }
    }
}