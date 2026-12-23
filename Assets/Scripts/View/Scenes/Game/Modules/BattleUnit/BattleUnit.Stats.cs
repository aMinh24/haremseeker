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
        private List<BattleUnit> GetSurroundingUnits()
        {
            return CurrentCell == null
                ? new List<BattleUnit>()
                : CurrentCell.GetSurroundingUnits();
        }

        private List<BattleCell> GetSurroundingCells(int level = -1)
        {
            return CurrentCell == null
                ? new List<BattleCell>()
                : CurrentCell.GetSurroundingCells(level);
        }

        //========================

        public UnitLiveData LiveData(bool validateLiveHp = false)
        {
            var liveData = new UnitLiveData();
            var note = "";

            if (!ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Isolation))
            {
                foreach (var cell in GetSurroundingCells())
                {
                    // Nếu một Unit đứng sát cạnh hai Tô-tem, thì Unit đó chỉ được tính là gắn với Tô-tem xuất hiện trước,
                    // chứ không gắn với Tô-tem xuất hiện sau.
                    if (cell.WolfTotem is not null && Links.Any(c => c.location == cell.location))
                    {
                        liveData.TerrainBLK += cell.WolfTotem.block;
                    }

                    ;

                    if (cell.HasValidUnit || cell.Element == ElementType.None || cell.IsLocked) continue;
                    if (HasElementProof) continue;

                    //if using statusFx berserk -> not add affect By terrain element
                    var data = ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Berserk)
                        ? cell.GetUnitAffectsByElement(this, true)
                        : cell.GetUnitAffectsByElement(this);

                    if (data == null) continue;

                    liveData.ATK += data.atk;
                    liveData.MaxHP += data.maxHp;
                    liveData.SPD += data.spd;
                    liveData.RecoverHP += data.recoverHp;
                    liveData.TerrainBLK += data.blk;
                    liveData.DMG += data.dmg;
                    note += "\n" + data.note;
                }
            }

            var value = 0;
            lock (ApplyingStatusFxs)
            {
                var applyingStatusKeys = new List<UnitStatusFXs>();
                applyingStatusKeys.AddRange(ApplyingStatusFxs.Keys);

                foreach (var status in applyingStatusKeys
                             .Where(status => ApplyingStatusFxs.ContainsKey(status))
                             .Where(status => !TryImmune(status, false)))
                {
                    switch (status)
                    {
                        case UnitStatusFXs.DarkFlame:
                            value = Common.round(ATK * 0.5f);
                            liveData.ATK += value;
                            note += "\n DarkFlame ATK +" + value;
                            break;
                        case UnitStatusFXs.Berserk:
                            value = Common.round(ATK * 0.6f);
                            liveData.ATK += value;
                            note += "\n Berserk ATK +" + value;
                            break;
                        case UnitStatusFXs.Warcry:
                            value = Common.round(HP * 0.2f);
                            liveData.MaxHP += value;
                            note += "\n Warcry MaxHP +" + value;
                            break;
                        case UnitStatusFXs.Slow:
                            value = Common.round(SPD * 0.3f);
                            liveData.SPD -= value;
                            note += "\n Slow SPD -" + value;
                            break;
                        case UnitStatusFXs.Haste:
                            value = Common.round(SPD * 0.3f);
                            liveData.SPD += value;
                            note += "\n Haste SPD +" + value;
                            break;

                        case UnitStatusFXs.Steel:
                            value = Common.round(ATK * 0.3f);
                            liveData.ATK += value;
                            note += "\n Steel ATK +" + value;
                            break;
                        case UnitStatusFXs.Disarm:
                            value = Common.round(ATK * 0.3f);
                            liveData.ATK -= value;
                            note += "\n Disarm ATK -" + value;
                            break;

                        case UnitStatusFXs.Weak:
                            value = Common.round(HP * 0.2f);
                            //liveData.MaxHP -= value;
                            note += "\n Weak MaxHP -" + value;
                            break;
                        case UnitStatusFXs.Isolation:
                            value = Common.round(SPD * 0.4f);
                            liveData.SPD -= value;
                            note += "\n Isolation SPD -" + value;
                            break;
                        case UnitStatusFXs.Frostbite:
                            LiveBLK = 0;
                            liveData.TerrainBLK = 0;
                            note += "\n Frostbite TerrainBLK=" + value;
                            break;
                        case UnitStatusFXs.Critical:
                        {
                            var applyingData = ApplyingStatusFxs[status];
                            liveData.CRI = applyingData.value;
                        }
                            break;
                    }
                }
            }

            if (validateLiveHp && LiveHP > HP + liveData.MaxHP) {
                LiveHP = HP + liveData.MaxHP;
            }
            if (_trailblazerPercentage > 0)
            {
                if (Logger.EnableVerboseLogs) print(
                    $"Trailblazer increase atk {_trailblazerUnitCount}unit {_trailblazerPercentage}% {liveData.ATK}ATK");
                liveData.ATK += Common.round(liveData.ATK * ((float)_trailblazerPercentage / 100.0f));
                if (Logger.EnableVerboseLogs) print($"==> {liveData.ATK}ATK");
            }

            var bonusHp = liveData.MaxHP;
            var bonusSpd = liveData.SPD;
            var bonusAtk = liveData.ATK;

            liveData.OriginalATK = ATK;
            liveData.OriginalHP = HP;
            liveData.OriginalSPD = SPD;
            liveData.LiveHP = LiveHP;
            liveData.LiveBLK = LiveBLK;
            liveData.MaxBLK = liveData.TerrainBLK;
            liveData.note = note;

            // Bonus stats
            foreach (var stat in BonusStat.Values)
            {
                switch (stat.type)
                {
                    case BonusType.Set:
                    {
                        liveData.OriginalATK = stat.Atk;
                        liveData.OriginalHP = stat.MaxHP;
                        liveData.OriginalSPD = stat.Spd;
                        break;
                    }
                    default:
                    {
                        bonusAtk += stat.Atk;
                        bonusHp += stat.MaxHP;
                        bonusSpd += stat.Spd;
                        break;
                    }
                }
            }

            liveData.ATK = Math.Clamp(liveData.OriginalATK + bonusAtk, 0, Math.Abs(liveData.OriginalATK + bonusAtk));
            liveData.MaxHP = Math.Clamp(liveData.OriginalHP + bonusHp, 0, Math.Abs(liveData.OriginalHP + bonusHp));
            liveData.SPD = Math.Clamp(liveData.OriginalSPD + bonusSpd, 0, Math.Abs(liveData.OriginalSPD + bonusSpd));
            liveData.PercentHP = (float)liveData.LiveHP / (float)liveData.MaxHP;
            return liveData;
        }

        private int GetCritDmgValue(int damageHP = 0)
        {
            return Common.round(damageHP * 1.5f);
        }

        private int CalculateDamageByAttackerElement(int dmg, BattleUnit attacker)
        {
            if (attacker is null || Element == attacker.Element) return dmg;
            switch ((int)attacker.Element + "" + (int)Element)
            {
                case "12": // Earth - Water
                case "23": // Water - Fire
                case "34": // FIre - WInd
                case "41": // Wind - Earth
                    return Common.round(dmg * 1.2f);
                case "21": // Water - Earth
                case "32": // Fire - Water
                case "43": // Wind - Fire
                case "14": // Earth- Wind
                    return Common.round(dmg * 0.8f);
                default:
                    return dmg;
            }
        }

        public void ValidateLinks()
        {
            foreach (var cell in Links.ToList())
            {
                cell.WolfTotem?.Validate();
                cell.WatchTower?.Validate();
                cell.VoodooDoll?.Validate();
                cell.HellFetish?.Validate();
                cell.FireDjinn?.Validate();
            }
        }

        private List<BattleUnit> GetHpConnectingUnits(bool includeCurrentUnit = false)
        {
            return !ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection)
                ? new List<BattleUnit>()
                : GetUnits(false, except: includeCurrentUnit ? this : null).FindAll(item =>
                    item.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.HpConnection));
        }

        private List<CellVoodooDoll> GetVoodooDolls()
        {
            if (!HasLink) return new List<CellVoodooDoll>();
            var roots = Links
                .FindAll(item => item.VoodooDoll != null)
                .Select(item => item.VoodooDoll)
                .ToList();
            return roots;
        }

        private List<CellTrident> GetTridents()
        {
            if (!HasLink) return new List<CellTrident>();
            var roots = Links
                .FindAll(item => item.Trident != null)
                .Select(item => item.Trident)
                .ToList();
            return roots;
        }

        private List<CellDevaStatue> GetDevaStatue()
        {
            if (!HasLink) return new List<CellDevaStatue>();
            var roots = Links
                .FindAll(item => item.DevaStatue != null)
                .Select(item => item.DevaStatue)
                .ToList();
            return roots;
        }

        private List<CellDarkEffigy> GetDarkEffigy()
        {
            if (!HasLink) return new List<CellDarkEffigy>();
            var roots = Links
                .FindAll(item => item.DarkEffigy != null)
                .Select(item => item.DarkEffigy)
                .ToList();
            return roots;
        }


        private List<CellHellFetish> GetHellFetishes()
        {
            if (!HasLink) return new List<CellHellFetish>();
            var roots = Links
                .FindAll(item => item.HellFetish != null)
                .Select(item => item.HellFetish)
                .ToList();
            return roots;
        }

        private BattleUnit GetRandomUnit(bool isEnemy = true, bool isAlive = true, BattleUnit except = null)
        {
            var list = GetUnits(isEnemy, isAlive, except ? except : this);
            if (list.Count == 0) return null;

            var item = list[Common.random.Next(0, list.Count)];
            return item;
        }

        [Button]
        public void testGetRandomUnit()
        {
            Debug.Log(GetRandomUnit(false,true,this).UnitConfig.unitInfo.id);
        }

        public static DamageReason GetDamageReason(AttackActionType actionType, string unitId, bool shouldLoadExternal = false)
        {
            var gameBattleDamageData = GameResources.Instance.getGameBattleDamageData(shouldLoadExternal);

            if (!gameBattleDamageData.TryGetValue(unitId, out var attackConfigs))
                return DamageReason.PhysicalAttack;
            
            var config = attackConfigs.Find(ac => ac.attackType == actionType);

            return config?.damageReason ?? DamageReason.PhysicalAttack;
        }
        
        private DamageReason GetDamageReason(AttackActionType actionType)
        {
            return GetDamageReason(actionType, UnitConfig.unitInfo.id);
        }

        private UnitSkill GetSkillDataSafe(int attackIndex)
        {
            if (attackIndex < 0 || attackIndex > UnitConfig.unitInfo.skills.Count)
                return null;
            var skillId = UnitConfig.unitInfo.skills[attackIndex-1];
            return Common.unitInfoData.unitSkills.FirstOrDefault(x => x.id == skillId);
        }

        /// <summary>
        /// Lấy danh sách unit theo yêu cầu 
        /// <para/> - Nếu isEnemyOnly = true => Chỉ lấy attacker
        /// <para/> - Ngược lại chỉ lấy ally 
        /// </summary>
        private List<BattleUnit> GetUnits(
            bool isEnemyOnly = true,
            bool isAliveOnly = true,
            BattleUnit except = null)
        {
            // var rs = new List<BattleUnit>();
            // if (game01 == null) return rs;
            //
            // // Switch all target to opposite side (teammate -> enemies and vice versa...)
            // // if (applyingStatus.ContainsKey(UnitStatusFXs.Confused)) {
            // //     isEnemyOnly = !isEnemyOnly;
            // //     exceptUnit = this;
            // // }
            //
            // foreach (var item in game01.units)
            // {
            //     var isAlly = isEnemy == item.isEnemy || (!isEnemy && !item.isEnemy);
            //     switch (isEnemyOnly)
            //     {
            //         case true when isAlly:
            //         case false when !isAlly:
            //             continue;
            //     }
            //
            //     if (isAliveOnly && item.IsDead) continue;
            //     if (except?.UniqueId == item.UniqueId) continue;
            //     rs.Add(item);
            // }
            //
            // return rs;
            if (isEnemyOnly)
            {
                return game01.GetEnemyUnits(this, isAliveOnly);
            }

            return game01.GetAllyUnits(
                this,
                isAliveOnly,
                includeCurrentSelf: except?.UniqueId != this.UniqueId);
        }

        private BattleUnit GetUnitByPercentHP(bool isEnemyOnly = true, BattleUnit except = null,
            bool getLowestPercentHP = true)
        {
            var units = GetUnits(isEnemyOnly, except: except);
            var unitHpData = new Dictionary<float, List<BattleUnit>>();

            foreach (var item in units)
            {
                if (except == item) continue;
                var liveData = item.LiveData();
                if (!unitHpData.ContainsKey(liveData.PercentHP))
                    unitHpData.Add(liveData.PercentHP, new List<BattleUnit>());
                var listUnit = unitHpData[liveData.PercentHP];
                listUnit.Add(item);
            }

            var keys = unitHpData.Keys.ToList();
            if (keys.Count < 1) return null;

            keys.Sort();
            var selectedKey = getLowestPercentHP ? keys[0] : keys[^1];
            var selectedUnits = unitHpData[selectedKey];
            return selectedUnits[Common.random.Next(selectedUnits.Count)];
        }

        private BattleUnit GetUnitBySpeed(bool isEnemyOnly = true, BattleUnit exceptUnit = null,
            bool getHighestSpeed = true)
        {
            var units = GetUnits(isEnemyOnly);
            BattleUnit selectedUnit = null;
            UnitLiveData selectedLiveData = null;
            foreach (var item in units)
            {
                if (exceptUnit == item) continue;
                var tempLiveData = item.LiveData();
                if (selectedUnit == null
                    || ((tempLiveData.SPD > selectedLiveData.SPD && getHighestSpeed)
                        || (tempLiveData.SPD < selectedLiveData.SPD && !getHighestSpeed)))
                {
                    selectedUnit = item;
                    selectedLiveData = tempLiveData;
                }
            }

            return selectedUnit;
        }

        //call after cell changed
        public void ValidateCellBlock()
        {
            var data = LiveData();


            if (_lastTerrainBLK >= 0 && data.TerrainBLK != _lastTerrainBLK)
            {
                var value = data.TerrainBLK - _lastTerrainBLK;

                if (Logger.EnableVerboseLogs) print("TERRAIN BLOCK CHANGE FROM " + LiveBLK);

                LiveBLK += value;
                if (LiveBLK < 0) LiveBLK = 0;

                // RefreshHpCircleBar();
                if (Logger.EnableVerboseLogs) print("TERRAIN BLOCK CHANGE TO " + LiveBLK);
            }

            _lastTerrainBLK = data.TerrainBLK;
        }

        public BattleUnitData ExportData()
        {
            return new BattleUnitData()
            {
                clientId = ClientId,
                privateId = PrivateId,
                uniqueId = UniqueId,
                id = UnitConfig?.unitInfo?.id,
                hp = HP,
                atk = ATK,
                spd = SPD,
                eql = EQL,
                liveBlk = LiveBLK,
                liveHp = LiveHP,
                location = CurrentCell?.location ?? RSPoint.Empty,
                applyingStatus = ApplyingStatusFxs,
                isEnemy = isEnemy,
                deathType = _deathType
            };
        }




        public void ImportData(BattleUnitData data)
        {
            if (Logger.EnableVerboseLogs) Logger.Info("Importing unit data", JsonConvert.SerializeObject(data));
            PrivateId = data.privateId;
            ClientId = data.clientId;
            HP = data.hp;
            ATK = data.atk;
            SPD = data.spd;
            EQL = data.eql;
            LiveHP = data.liveHp;
            LiveBLK = data.liveBlk;
            _deathType = data.deathType;

            ApplyingStatusFxs.Clear();
            ApplyingStatusFxs.AddRange(data.applyingStatus);

            UnitCircle?.ReloadAllStatus();

        }

        /// <summary>
        /// Get a unit that will cover the attack from the attacking unit
        /// </summary>
        /// <param name="attackingUnit"></param>
        /// <returns></returns>
        private BattleUnit GetCoverableUnit(BattleUnit attackingUnit)
        {
            var allyUnits = GetUnits(false, true, this);
            return allyUnits.FirstOrDefault(u => u.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover));
            // foreach (var item in allyUnits.Where(item => item.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Cover)))
            // {
            //     // 👇 ???
            //     if (attackingUnit.UniqueId != item.UniqueId) return new ReturnSet(true, item);
            // }
            // return new ReturnSet(false);
        }

        private bool checkIsEnemyAttacker(BattleUnit target)
        {
            if (game01.Mode is GameMode.Client or GameMode.Host or GameMode.Watcher or GameMode.Tower)
            {
                return false;
            }

            return isEnemy && !target.isEnemy;
        }

        private bool checkIsUnitAttacker(BattleUnit target)
        {
            if (game01.Mode is GameMode.Client or GameMode.Host or GameMode.Watcher or GameMode.Tower)
            {
                return false;
            }

            return !isEnemy && target.isEnemy;
        }

        private bool CanCrit(BattleUnit target)
        {
            if (!target.isEnemy && game01.HasExternalBuff(RougelikeRelics.DemonsGrimoire)) return false;

            var attackLiveData = this.LiveData();
            var targetLiveData = target.LiveData();
            var flatCritUp = (float)attackLiveData.CRI;
            var aiMod = checkIsEnemyAttacker(target) ? 0.66f : 1.0f;

            var rate = ((((float)attackLiveData.SPD / (float)targetLiveData.SPD) * 7.5f) + flatCritUp) * aiMod;

            if (Logger.EnableVerboseLogs) print(
                $"Critical: {UniqueId} {attackLiveData.CRI} | {attackLiveData.SPD} > {targetLiveData.SPD} ==> {rate}");

            rate = Math.Clamp(Common.round(rate), 0, 100);
            var rolledValue = Common.random.Next(101);
            var canCrit = rolledValue <= rate;

            if (Logger.EnableVerboseLogs) print($" ==> Critical: {rolledValue} vs {rate} -> {canCrit}");
            return canCrit;
        }

        private bool CanEvade(BattleUnit target)
        {
            //Unit khi mang trạng thái này sẽ không thể né tránh bất cứ đòn tấn công nào
            if (target.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Marked)) return false;

            var attackLiveData = this.LiveData();
            var targetLiveData = target.LiveData();
            var flatEvadeUp = (float)targetLiveData.EVADE;
            var aiMod = checkIsUnitAttacker(target) ? 0.66f : 1.0f;

            var rate = ((((float)targetLiveData.SPD / (float)attackLiveData.SPD) * 7.5f) + flatEvadeUp) * aiMod;
            var valueAfterAdj = Common.round(rate) + CalculateAdjRateEvade(target);
            rate = Math.Clamp(valueAfterAdj, 0, 100);

            //check rateRandom in range rate (in pool) -> canEvade = true -> atk target MISS
            var canEvade = Common.random.Next(101) <= rate;

            if (Logger.EnableVerboseLogs) print($"Evade: {attackLiveData.SPD} > {targetLiveData.SPD} ==> {rate} => {canEvade}");
            return canEvade;
        }

        /// <summary>
        /// func use for case adjuste pool rate miss in function "CanEvade" (look like F-47)
        /// </summary>
        /// <returns></returns>
        private int CalculateAdjRateEvade(BattleUnit target)
        {
            int result = 0;
            if (target.ApplyingStatusFxs.ContainsKey(UnitStatusFXs.Evasion))
            {
                return result = target.ApplyingStatusFxs[UnitStatusFXs.Evasion].value;
            }

            return result;
        }


        public bool CanBlockAllSpiritEffect()
        {
            return CheckUnitSkill(UnitSkillType.MagicBarrier).result;
        }
    }
}
