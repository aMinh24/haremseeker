using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Core.Assets;
using Newtonsoft.Json;
using Spine.Unity;
using Unity.VisualScripting;
using UnityEngine;

namespace Game
{
    public enum GameResourceFx
    {
        healingFxPrefab, //unused
        shieldEffectPrefab, //default because of roguelike relic
        poisonEffectPrefab, //default
        skillEffect1Prefab, //UC-05
        skillEffect2Prefab, //UC-07
        skillEffect3Prefab, //UC-09
        clearAllBuffPrefab, //unused
        speedBuffPrefab, //unused
        attackBuffPrefab, //unused
        slowEffectPrefab, //"M-16", "M-35", M-36, M-53, M-59, M-49, U-75 & UC-05, U-56 & UC-09, U-50 & UC-09, U-67 & UC-09, U-75 & UC-09, U-88 & UC-05, UC-13, UC-46
        revivalPrefab, //default
        waterEffect, //HC-30, M-04
        turtleEffect, //currently not use
        bearIceEffect, //U-56 & UC-07
        bearIceEffect2, //U-56 & UC-09
        fireBallEffect, //HC-27, U-50 & UC-09
        tornadoEffect, //HC-30, "M-11" or "U-01" or "M-07" or "M-22" or "M-29" or "M-26"
        fireEffect, //HC-30, HC-24, "M-01" or "M-27" or "M-34", "M-10" or "M-01" or "U-12" or "U-17"
        thunderRodEffect, //"M-17", HC-23
        poisonousEffect, //HC-13
        U_67_Skill2, //U-67
        U_67_Skill3, //U-67
        U_11_Skill2, //U-11, "M-15" or "M-37" or "M-23" or "M-28" or "M-03", "U-11" or "U-06" or "M-03"
        U_19_NormalAtk, //"U-56" or "U-19"
        M_12_HealingFx, //unused
        WaterDamage, //Fire element Units, M-04, HC-30
        ConfusingFx, //HC-13, "M-13", "M-38", "M-40", "M-54", U-17, UC-52
        QuickBuff, //default
        QuickDebuff, //default
        M_06_NormalAtk, //M-06
        FireTornado, //HC-13, "M-21" or "M-05" or "M-39" or "M-24", "U-12" & UC-09, "U-17" & UC-09, "U-50" & UC-07, "U-12" & UC-07, "U-17" & UC-07
        QuickPoison, //"M-25" or "M-30"
        BuffAttackFx, //"UC-03","UC-04","UC-11","UC-14","UC-20","UC-21","UC-24","UC-26","UC-27","UC-29","UC-33","UC-41","UC-44"
        EldursEyeFx, //UC-32
        SprayFx, //UC-55
        ClearDebuffFx, //default
        BuffShieldFx, //default
        HpConnectionFx, // U-14 & UC-09
        IsolationFx, //U-18 & UC-07, U-18 & UC-09
        LightOutFx, //UC-30
        RedBlash,
        WhiteBlash,
        GreenBlash,
        YellowBlash,
        WindSkillFX,
        FireSwoosh,
        WhirlwindFX,
        JungleTieUpFX,
        EmbraceFX,
        PowerBashFX,  //UC-75
        Pandemic, //UC-79
        Voodoo
    }

    public enum GameResourceCellObj
    {
        CellWolfTotem,
        WatchTower,
        VirginIdol,
        VoodooDoll,
        FireDjinn,
        HellFetish,
        WaterMine,
        CellThunderRod,
        Antenna,
        BearTrap,
        BlackIron,
        Trident,
        DevaStatue,
        TerrainBot,
        DarkEffigy
    }
    
    public class GameResources: MonoBehaviour
    {
        #region BattleUnit
        public Dictionary<string, SkeletonDataAsset> loadedEffectDataAssets = null;
        public Dictionary<string, SkeletonDataAsset> loadedDamageEffectDataAssets = null;
        public Dictionary<string, GameObject> loadedFxPrefabs = null;
        public Dictionary<string, GameObject> loadedSubUnitFx = null;
        public Dictionary<string, GameObject> loadedCellSpawnable = null;
        
        
        public SkeletonDataAsset lightEffectDataAsset; //
        public List<SkeletonDataAsset> statusEffectDataAssets; //
        
        #endregion

        #region BattleCell
        
        public Dictionary<string, SkeletonDataAsset> loadedCellSkeletons = null;
        public SkeletonDataAsset lightSkeletonDataAsset;
        public GameObject arrow3D;
        public SkeletonDataAsset castLockerSpineDs;
        public SkeletonDataAsset lockerSpineDs;
        public GameObject EnergyBlock;

        public SkeletonDataAsset lightSkeletonDataAsset3;

        #endregion

        #region GameBattle

        public Dictionary<string, GameObject> loadedGameBattleEffects = null;

        #endregion

        //public Texture2D glassBreakBg;
        public Sprite mapBg;
        public GameObject mapFx;
        
        public bool IsLoaded { get; private set;  }

        public Dictionary<string, GameBattleUnitConfig> gameBattleData = null;
        public Dictionary<string, List<GameBattleDamage>> gameBattleDamageData = null;


        

        #region DamageEffectDataAssets functions
        
        private static Dictionary<DamageReason, string> damageMapKeys => new Dictionary<DamageReason, string>()
        {
            { DamageReason.PhysicalAttack, "Assets/Spines/Effect/Effect Character-Card/Effect Damage/Spark_SkeletonData.asset" },
            { DamageReason.Poison, "Assets/Spines/Effect/Effect Character-Card/Effect Poison/Poison_SkeletonData.asset" },
            { DamageReason.Astronomy, "Assets/Spines/Effect/Effect Character-Card/Effect Damage/Spark_SkeletonData.asset" },
        };
        
        public IEnumerator PreloadDamageEffectDataAsset()
        {
            if(loadedDamageEffectDataAssets is not null) yield break;
            
            var data = new Dictionary<string, SkeletonDataAsset>();
            foreach (var item in damageMapKeys)
            {
                SkeletonDataAsset result = null;
                yield return Common.Run<SkeletonDataAsset>(Common.loadSkeleton("@"+item.Value, null, null), (output) => result = output);
                data[item.Value] = result;
            }

            loadedDamageEffectDataAssets = data;

            CheckLoadedResource();
        }

        public SkeletonDataAsset GetDamageEffectDataAsset(DamageReason damageReason)
        {
            if (loadedDamageEffectDataAssets == null || !damageMapKeys.TryGetValue(damageReason, out var key)) return null;
            return loadedDamageEffectDataAssets.TryGetValue(key, out var sda) ? sda : null;
        }
        
        // public IEnumerator RetrieveDamageEffectDataAssetsByDmgReason(DamageReason damageReason)
        // {
        //     SkeletonDataAsset result = null;
        //     
        //     yield return Common.Run<SkeletonDataAsset>(RetrieveDamageEffectDataAsset( damageMapKeys[damageReason] ), (output) => result = output);
        //     
        //     yield return result;
        // }
        //
        // public IEnumerator RetrieveDamageEffectDataAsset(string addressable)
        // {
        //     if (!loadedDamageEffectDataAssets.ContainsKey(addressable))
        //     {
        //         SkeletonDataAsset result = null;
        //         yield return Common.Run<SkeletonDataAsset>(Common.loadSkeleton("@"+addressable, null, null), (output) => result = output);
        //         loadedDamageEffectDataAssets[addressable] = result;
        //     }
        //     
        //     yield return loadedDamageEffectDataAssets[addressable];
        // }
        
        #endregion
        
        #region EffectDataAsset functions
        
        private static Dictionary<string, string> EffectDataAssetKeyMaps =>new Dictionary<string, string>()
            {
                { "UC-01", "Assets/Spines/Effect/Effect Skill/KhienBaoVe/SheildLight_SkeletonData.asset" },
                { "UC-02", "Assets/Spines/Effect/Effect Skill/Poison/poison_SkeletonData.asset" },
                { "UC-03", "Assets/Spines/Effect/Effect Skill/CrossSword/CrossSword_SkeletonData.asset" },
                { "UC-04", "Assets/Spines/Effect/Effect Skill/Devour/Devour_SkeletonData.asset" },
                { "UC-06", "Assets/Spines/Effect/Effect Skill/Heal/HealEffect_SkeletonData.asset" },
                { "UC-08", "Assets/Spines/Effect/Effect Skill/Heal/HealEffect_SkeletonData.asset" },
                { "UC-10", "Assets/Spines/Effect/Effect Skill/Energize/Engergize_SkeletonData.asset" },
                { "UC-11", "Assets/Spines/Effect/Effect Skill/Conjure/Conjure_SkeletonData.asset" },
                { "UC-13", "Assets/Spines/Effect/Effect Skill/Kneel/Kneel_SkeletonData.asset" },
                { "UC-14", "Assets/Spines/Effect/Effect Skill/Leech/Leech_SkeletonData.asset" },
                { "UC-15", "Assets/Spines/Effect/Effect Skill/KhienBaoVe/SheildLight_SkeletonData.asset" },
                { "UC-16", "Assets/Spines/Effect/Effect Skill/Stasis/Stasis_SkeletonData.asset" },
                { "UC-17", "Assets/Spines/Effect/Effect Skill/Crit up 2/CRIT UP II_SkeletonData.asset" },
                { "UC-18", "Assets/Spines/Effect/Effect Skill/Crit up 2/CRIT UP II_SkeletonData.asset" },
                { "UC-19", "Assets/Spines/Effect/Effect Skill/Brutal/Brutal_SkeletonData.asset" },
                { "UC-20", "Assets/Spines/Effect/Effect Skill/Thunderclap/Thunderclap_SkeletonData.asset" },
                { "UC-21", "Assets/Spines/Effect/Effect Skill/Blood Strike/Bloodstrike_SkeletonData.asset" },
                { "UC-22", "Assets/Spines/Effect/Effect Skill/IronSkin/Ironskin_SkeletonData.asset" },
                { "UC-23", "Assets/Spines/Effect/Effect Skill/Combustion/Combustion_SkeletonData.asset" },
                { "UC-24", "Assets/Spines/Effect/Effect Skill/LetmRip/LetmRip_SkeletonData.asset" },
                { "UC-25", "Assets/Libraries/Hieu/Rune Effects/Slience/Slience_SkeletonData.asset" },
                { "UC-26", "Assets/Libraries/Hieu/Rune Effects/Quick Draw/Quick Draw_SkeletonData.asset" },
                { "UC-27", "Assets/Spines/Effect/Effect Skill/double hit/Double Hit_SkeletonData.asset" },
                { "UC-28", "Assets/Libraries/Hieu/Rune Effects/Hyperaware/Hyperaware_SkeletonData.asset" },
                { "UC-33", "Assets/Libraries/Hieu/Rune Effects/Lone Wolf/Lone Wolf_SkeletonData.asset" },
                { "UC-41", "Assets/Libraries/Hieu/Rune Effects/Old Sifu/Old Sifu_SkeletonData.asset" },
                { "UC-44", "Assets/Libraries/Hieu/Rune Effects/Pinchshot/Pinchshot_SkeletonData.asset" },
                { "UC-47", "Assets/Libraries/Hieu/Rune Effects/Power Rob/Power Rob_SkeletonData.asset" },
                { "UC-49", "Assets/Spines/Effect/Effect Skill/weaken/Weaken_SkeletonData.asset" },
                { "UC-62", "Assets/Libraries/Hieu/Rune Effects/UC-62/Flash cut_SkeletonData.asset" },
                { "UC-63", "Assets/Libraries/Hieu/Rune Effects/UC-63/Blade break_SkeletonData.asset" },
                { "UC-64", "Assets/Libraries/Hieu/Rune Effects/UC-64/Soul Extract_SkeletonData.asset" },
                { "UC-65", "Assets/Libraries/Hieu/Rune Effects/UC-65/Injecttion_SkeletonData.asset" },
                { "UC-66", "Assets/Libraries/Hieu/Rune Effects/UC-66/Titan touch_SkeletonData.asset" },
                { "UC-67", "Assets/Libraries/Hieu/Rune Effects/UC-67/Fountain_SkeletonData.asset" },
                { "UC-68", "Assets/Libraries/Hieu/Rune Effects/UC-68/Venom Leaf_SkeletonData.asset" },
                { "UC-69", "Assets/Libraries/Hieu/Rune Effects/UC-69/Ferocity_SkeletonData.asset" },
                { "UC-71", "Assets/Libraries/Hieu/Rune Effects/UC-71/Urgency_SkeletonData.asset" },
                { "UC-72", "Assets/Libraries/Hieu/Rune Effects/UC-72/Holy work_SkeletonData.asset" },
                { "UC-73", "Assets/Libraries/Hieu/Rune Effects/UC-73/Knighthood_SkeletonData.asset" },
                { "UC-74", "Assets/Libraries/Hieu/Rune Effects/UC-74/Rockskin_SkeletonData.asset" },
                { "UC-76", "Assets/Libraries/Hieu/Rune Effects/UC-76/Cover_SkeletonData.asset"},
                { "UC-77", "Assets/Spines/Effect/Effect Skill/Doze Off/atlas/Doze Off_SkeletonData.asset"},
                { "UC-78", "Assets/Spines/Effect/Effect Skill/LaserSight/LaserSight_SkeletonData.asset"},
                { "UC-79", "Assets/Spines/Effect/Effect Skill/Earwax/atlas/Earwax_SkeletonData.asset"},
                { "UC-80", "Assets/Spines/Effect/Effect Skill/Bloodspring/Bloodspring_SkeletonData.asset"},
                { "UC-81", "Assets/Spines/Effect/Effect Skill/Ring Surge/atlas/Ring Surge_SkeletonData.asset"},
                { "UC-82", "Assets/Spines/Effect/Effect Skill/Ring Bloom/atlas/Ring Bloom_SkeletonData.asset"},
                { "UC-83", "Assets/Spines/Effect/Effect Skill/Ring Strike/atlas/Ring Strike_SkeletonData.asset"},
                { "UC-84", "Assets/Spines/Effect/Effect Skill/Ring Shield/atlas/Ring Shield_SkeletonData.asset"},
            };

        public IEnumerator PreloadEffectDataAsset( List<string> unitShardIds = null)
        {
            if (unitShardIds is not null && !unitShardIds.Contains("UC-06"))
            {
                unitShardIds.Add("UC-06");
            }
            
            var data = new Dictionary<string, SkeletonDataAsset>();
            foreach (var item in EffectDataAssetKeyMaps)
            {
                if(unitShardIds is not null && !unitShardIds.Contains(item.Key) ) continue;
                if(loadedEffectDataAssets is not null && loadedEffectDataAssets.ContainsKey(item.Value)) continue;
                    
                SkeletonDataAsset result = null;
                yield return Common.Run<SkeletonDataAsset>(Common.loadSkeleton("@"+item.Value, null, null), (output) => result = output);
                data[item.Value] = result;
            }
            
            if(loadedEffectDataAssets is null) loadedEffectDataAssets = data;
            else loadedEffectDataAssets.AddRange(data);

            CheckLoadedResource();
        }

        public SkeletonDataAsset GetEffectDataAsset(string unitShardId)
        {
            if (string.IsNullOrEmpty(unitShardId) || loadedEffectDataAssets == null || !EffectDataAssetKeyMaps.TryGetValue(unitShardId, out var key)) return null;
            return loadedEffectDataAssets.TryGetValue(key, out var sda) ? sda : null;
        }

        public IEnumerator RetrieveEffectDataAssetByUnitShard(string unitShardId)
        {
            SkeletonDataAsset result = null;
            
            if (EffectDataAssetKeyMaps.ContainsKey(unitShardId))
            {
                yield return Common.Run<SkeletonDataAsset>(RetrieveEffectDataAsset( EffectDataAssetKeyMaps[unitShardId] ), (output) => result = output);    
            }
            
            yield return result;
        }
        public IEnumerator RetrieveEffectDataAsset(string addressable)
        {
            loadedEffectDataAssets ??= new Dictionary<string, SkeletonDataAsset>();
            if (!loadedEffectDataAssets.ContainsKey(addressable))
            {
                SkeletonDataAsset result = null;
                yield return Common.Run<SkeletonDataAsset>(Common.loadSkeleton("@"+addressable, null, null), (output) => result = output);
                loadedEffectDataAssets[addressable] = result;
            }
            
            if (Logger.EnableVerboseLogs) print($"return result >> {loadedEffectDataAssets[addressable]}");
            yield return loadedEffectDataAssets[addressable];
        }
        
        #endregion

        #region Fx Prefabs functions
        private static Dictionary<GameResourceFx, string> FxPrefabKeyMaps => new Dictionary<GameResourceFx, string>()
            {
                { GameResourceFx.healingFxPrefab, "Assets/Libraries/TuanAnh/Prefabs/280523/Shiva Effect.prefab" },
                {
                    GameResourceFx.shieldEffectPrefab,
                    "Assets/Libraries/TuanAnh/Effect VFX/Prefabs/Shield Effect.prefab"
                },
                {
                    GameResourceFx.poisonEffectPrefab, "Assets/Libraries/TuanAnh/Prefabs/280523/Poison Loop.prefab"
                },
                {
                    GameResourceFx.skillEffect1Prefab, "Assets/Libraries/TuanAnh/Prefabs/Saiyan Aura 1 Dial.prefab"
                },
                {
                    GameResourceFx.skillEffect2Prefab, "Assets/Libraries/TuanAnh/Prefabs/280523/Saiyan Aura.prefab"
                },
                { GameResourceFx.skillEffect3Prefab, "Assets/Libraries/TuanAnh/Prefabs/Saiyan Aura 2.prefab" },
                { GameResourceFx.clearAllBuffPrefab, "Assets/Libraries/TuanAnh/Prefabs/Debuff All.prefab" },
                { GameResourceFx.speedBuffPrefab, "Assets/Libraries/TuanAnh/Prefabs/Buff Spd.prefab" },
                { GameResourceFx.attackBuffPrefab, "Assets/Libraries/TuanAnh/Prefabs/Buff Atk.prefab" },
                { GameResourceFx.slowEffectPrefab, "Assets/Libraries/TuanAnh/Prefabs/Slow Effect.prefab" },
                {
                    GameResourceFx.revivalPrefab,
                    "Assets/Libraries/TuanAnh/Prefabs/Armored Werewolf Revival.prefab"
                },
                { GameResourceFx.waterEffect, "Assets/Libraries/TuanAnh/Prefabs/280523/Water Splash.prefab" },
                { GameResourceFx.turtleEffect, "Assets/Libraries/TuanAnh/Prefabs/280523/Ki Turtle.prefab" },
                { GameResourceFx.bearIceEffect, "Assets/Libraries/TuanAnh/Prefabs/280523/Bear Ice.prefab" },
                { GameResourceFx.bearIceEffect2, "Assets/Libraries/TuanAnh/Prefabs/280523/Bear Ice 2.prefab" },
                {
                    GameResourceFx.fireBallEffect,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Burning Striker Skill 3.1.prefab"
                },
                { GameResourceFx.tornadoEffect, "Assets/Libraries/TuanAnh/Prefabs/Tornado V2.prefab" },
                {
                    GameResourceFx.fireEffect,
                    "Assets/Libraries/TuanAnh/Prefabs/Wanderer Fire Big Burn V3.prefab"
                },
                { GameResourceFx.thunderRodEffect, "Assets/Libraries/TuanAnh/Prefabs/280523/ThunderShock.prefab" },
                { GameResourceFx.poisonousEffect, "Assets/Libraries/TuanAnh/Prefabs/280523/Poison Map.prefab" },
                { GameResourceFx.U_67_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Forest Archer 2.1.prefab" },
                { GameResourceFx.U_67_Skill3, "Assets/Libraries/TuanAnh/Prefabs/Forest Archer 3.1.prefab" },
                { GameResourceFx.U_11_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Slash Effect.prefab" },
                { GameResourceFx.U_19_NormalAtk, "Assets/Libraries/TuanAnh/Prefabs/Claw Slash.prefab" },
                {
                    GameResourceFx.M_12_HealingFx,
                    "Assets/Libraries/TuanAnh/Prefabs/Twin Headed Serpent Buff.prefab"
                },
                { GameResourceFx.WaterDamage, "Assets/Libraries/TuanAnh/Prefabs/Water Tornado.prefab" },
                { GameResourceFx.ConfusingFx, "Assets/Libraries/TuanAnh/Prefabs/Confusion Status Effect.prefab" },
                { GameResourceFx.QuickBuff, "Assets/Libraries/TuanAnh/Prefabs/Quick Buff.prefab" },
                { GameResourceFx.QuickDebuff, "Assets/Libraries/TuanAnh/Prefabs/Quick Debuff.prefab" },
                { GameResourceFx.M_06_NormalAtk, "Assets/Libraries/TuanAnh/Prefabs/Rock-Ground Effect.prefab" },
                { GameResourceFx.FireTornado, "Assets/Libraries/TuanAnh/Prefabs/Fire Tornado.prefab" },
                { GameResourceFx.QuickPoison, "Assets/Libraries/TuanAnh/Prefabs/Poison Quick Hit.prefab" },
                { GameResourceFx.BuffAttackFx, "Assets/Libraries/TuanAnh/Prefabs/Attack Buff Damage.prefab" },
                { GameResourceFx.EldursEyeFx, "Assets/Libraries/TuanAnh/Prefabs/Fire Tornado Card Attack.prefab" },
                { GameResourceFx.SprayFx, "Assets/Libraries/TuanAnh/Prefabs/Spray Rune Effect.prefab" },
                { GameResourceFx.ClearDebuffFx, "Assets/Libraries/TuanAnh/Prefabs/Remove Debuff.prefab" },
                { GameResourceFx.BuffShieldFx, "Prefabs/Shield Effect Smal 4" },
                { GameResourceFx.HpConnectionFx, "Assets/Libraries/TuanAnh/Prefabs/HP Connection.prefab" },
                { GameResourceFx.IsolationFx, "Assets/Libraries/TuanAnh/Prefabs/Goblin Shaman Skill 2.1.prefab" },
                {
                    GameResourceFx.LightOutFx,
                    "Assets/Libraries/TuanAnh/Effect VFX/Resources/Prefabs/Lights Out Effect.prefab"
                },
                { GameResourceFx.RedBlash, "Assets/Libraries/Hieu/Common FX/FX Red Blash Default.prefab" },
                { GameResourceFx.WhiteBlash, "Assets/Libraries/Hieu/Common FX/FX White Blash Default.prefab" },
                { GameResourceFx.GreenBlash, "Assets/Libraries/Hieu/Common FX/FX Green Blash Default.prefab" },
                { GameResourceFx.YellowBlash, "Assets/Libraries/Hieu/Common FX/FX Yellow Blash Default.prefab" },
                { GameResourceFx.WindSkillFX, "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWindSkill.prefab" },
                { GameResourceFx.FireSwoosh, "Assets/Libraries/Hieu/Common FX/FX Fire Swoosh Default.prefab" },
                { GameResourceFx.JungleTieUpFX, "Assets/Libraries/TuanAnh/Prefabs/Jungle Mammoth FX TieUp.prefab" },
                { GameResourceFx.WhirlwindFX, "Prefabs/Whirlwind Effect" },
                { GameResourceFx.EmbraceFX, "Prefabs/Embrace Effect" },
                { GameResourceFx.PowerBashFX, "Assets/RuneSeeker/Skill Rune/Nam Dam.prefab" },
                { GameResourceFx.Pandemic, "Assets/Effect VFX/Resources_moved/Prefabs/Pandemic Effect.prefab"},
                { GameResourceFx.Voodoo, "Voodoo Trigger"}
            };

        public IEnumerator PreloadFxPrefabs(List<string> unitIds = null, List<string> unitShardIds = null, List<string> terrainShardIds = null)
        {
            var filter = new Dictionary<GameResourceFx, List<string>>()
            {
                { GameResourceFx.shieldEffectPrefab, new List<string>() { } },
                { GameResourceFx.poisonEffectPrefab, new List<string>() { } },
                { GameResourceFx.turtleEffect, new List<string>() { } },
                { GameResourceFx.skillEffect1Prefab, new List<string>() { "UC-05" } },
                { GameResourceFx.skillEffect2Prefab, new List<string>() { "UC-07" } },
                { GameResourceFx.skillEffect3Prefab, new List<string>() { "UC-09" } },
                {
                    GameResourceFx.slowEffectPrefab,
                    new List<string>()
                    {
                        "M-16", "M-35", "M-36", "M-53", "M-59", "M-49", "U-75 & UC-05", "U-56 & UC-09", "U-50 & UC-09",
                        "U-67 & UC-09", "U-75 & UC-09", "U-88 & UC-05", "UC-13", "UC-46"
                    }
                },
                { GameResourceFx.revivalPrefab, new List<string>() { } },
                { GameResourceFx.waterEffect, new List<string>() { "HC-30", "M-04" } },
                { GameResourceFx.bearIceEffect, new List<string>() { "U-56 & UC-07" } },
                { GameResourceFx.bearIceEffect2, new List<string>() { "U-56 & UC-09" } },
                { GameResourceFx.fireBallEffect, new List<string>() { "HC-27", "U-50 & UC-09" } },
                {
                    GameResourceFx.tornadoEffect,
                    new List<string>() { "HC-30", "M-11", "U-01", "M-07", "M-22", "M-29", "M-26" }
                },
                {
                    GameResourceFx.fireEffect,
                    new List<string>() { "HC-30", "HC-24", "M-01", "M-27", "M-34", "M-10", "M-01", "U-12", "U-17" }
                },
                { GameResourceFx.thunderRodEffect, new List<string>() { "M-17", "HC-23" } },
                { GameResourceFx.poisonousEffect, new List<string>() { "HC-13" } },
                { GameResourceFx.U_67_Skill2, new List<string>() { "U-67" } },
                { GameResourceFx.U_67_Skill3, new List<string>() { "U-67" } },
                {
                    GameResourceFx.U_11_Skill2,
                    new List<string>() { "U-11", "M-15", "M-37", "M-23", "M-28", "M-03", "U-11", "U-06", "M-03" }
                },
                { GameResourceFx.U_19_NormalAtk, new List<string>() { "U-56", "U-19" } },
                { GameResourceFx.WaterDamage, new List<string>() {} },
                {
                    GameResourceFx.ConfusingFx,
                    new List<string>() { "HC-13", "M-13", "M-38", "M-54", "U-17", "UC-52" }
                },
                { GameResourceFx.QuickBuff, new List<string>() { } },
                { GameResourceFx.QuickDebuff, new List<string>() { } },
                { GameResourceFx.M_06_NormalAtk, new List<string>() { "M-06" } },
                {
                    GameResourceFx.FireTornado,
                    new List<string>()
                    {
                        "HC-13", "M-21", "M-05", "M-39", "M-24", "U-12 & UC-09", "U-17 & UC-09", "U-50 & UC-07",
                        "U-12 & UC-07", "U-17 & UC-07"
                    }
                },
                { GameResourceFx.QuickPoison, new List<string>() { "M-25", "M-30" } },
                {
                    GameResourceFx.BuffAttackFx,
                    new List<string>()
                    {
                        "UC-03", "UC-04", "UC-11", "UC-14", "UC-20", "UC-21", "UC-24", "UC-26", "UC-27", "UC-29",
                        "UC-33", "UC-41", "UC-44","UC-81"
                    }
                },
                { GameResourceFx.EldursEyeFx, new List<string>() { "UC-32" } },
                { GameResourceFx.SprayFx, new List<string>() { "UC-55" } },
                { GameResourceFx.ClearDebuffFx, new List<string>() { } },
                { GameResourceFx.BuffShieldFx, new List<string>() { } },
                { GameResourceFx.HpConnectionFx, new List<string>() { "U-14 & UC-09" } },
                { GameResourceFx.IsolationFx, new List<string>() { "U-18 & UC-07", "U-18 & UC-09" } },
                { GameResourceFx.LightOutFx, new List<string>() { "UC-30" } },
                { GameResourceFx.EmbraceFX, new List<string>() { "HC-29" } },
                { GameResourceFx.Pandemic, new List<string>(){"HC-79"} },
                { GameResourceFx.Voodoo, new List<string>(){"HC-57"} },
        
            };
            
            var data = new Dictionary<string, GameObject>();

            var isUC05 = unitShardIds is not null && unitShardIds.Contains("UC-05");
            var isUC07 = unitShardIds is not null && unitShardIds.Contains("UC-07");
            var isUC09 = unitShardIds is not null && unitShardIds.Contains("UC-09");
            
            foreach (var item in FxPrefabKeyMaps)
            {
                
                if( !filter.ContainsKey(item.Key)  ) continue;
                if(loadedFxPrefabs is not null && loadedFxPrefabs.ContainsKey(item.Value)) continue;
                
                if(unitShardIds is not null || terrainShardIds is not null || unitIds is not null)
                {
                    var filterData = filter[item.Key];
                    if (filterData.Count > 0)
                    {
                        var isAdd = false;
                        foreach (var filterItem in filterData)
                        {
                            var unitId = filterItem.Contains("U-") ? filterItem.Trim() : null;
                            if (unitId is not null)
                            {
                                var isRequireUc05 = unitId.Contains("UC-05");
                                var isRequireUc07 = unitId.Contains("UC-07");
                                var isRequireUc09 = unitId.Contains("UC-09");
                                unitId = unitId.Split("&")[0].Trim();
                                if (unitIds is not null && unitIds.Contains(unitId) && ((isUC05 && isRequireUc05) ||
                                        (isUC07 && isRequireUc07) || (isUC09 && isRequireUc09) ||
                                        (!isRequireUc05 && !isRequireUc07 && !isRequireUc09)))
                                {
                                    isAdd = true;
                                    break;
                                }
                            }

                            var unitShardId = !filterItem.Contains("U-") && filterItem.Contains("UC-")
                                ? filterItem.Trim()
                                : null;
                            if (unitShardId is not null && unitShardIds is not null &&
                                unitShardIds.Contains(unitShardId))
                            {
                                isAdd = true;
                                break;
                            }

                            var terrainShardId = !filterItem.Contains("U-") && filterItem.Contains("HC-")
                                ? filterItem.Trim()
                                : null;
                            if (terrainShardId is not null && terrainShardIds is not null &&
                                terrainShardIds.Contains(terrainShardId))
                            {
                                isAdd = true;
                                break;
                            }
                        }

                        if (!isAdd) continue;
                    }
                }
                
                GameObject result = null;
                yield return Common.Run<GameObject>(Common.loadGameObject(item.Value), (output) => result = output);
                data[item.Value] = result;
            }

            if(loadedFxPrefabs is null) loadedFxPrefabs = data;
            else loadedFxPrefabs.AddRange(data);

            CheckLoadedResource();
        }

        public GameObject GetFxPrefab(GameResourceFx gameResourceFx)
        {
            if (loadedFxPrefabs == null || !FxPrefabKeyMaps.TryGetValue(gameResourceFx, out var key)) return null;
            return loadedFxPrefabs.TryGetValue(key, out var prefab) ? prefab : null;
        }


        public IEnumerator RetrieveFxPrefab(GameResourceFx gameResourceFx)
        {
            var key = FxPrefabKeyMaps[gameResourceFx];
            loadedFxPrefabs ??= new Dictionary<string, GameObject>();
            
            if (loadedFxPrefabs.ContainsKey(key))
            {
                yield return loadedFxPrefabs[key];
            }
            else
            {
                GameObject result = null;
                yield return Common.Run<GameObject>(Common.loadGameObject( key ), (output) => result = output);
                loadedFxPrefabs[key] = result;

                yield return loadedFxPrefabs[key];    
            }
        }

        #endregion
        
        #region SubUnitFx functions

        private static Dictionary<string, string> subUnitFxKeyMaps => new Dictionary<string, string>()
        {
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireIn.prefab", "HC-64 & U-72" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireOut.prefab", "HC-64 & U-72" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireIdle.prefab", "HC-64 & U-72" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireDamage.prefab", "HC-64 & U-72" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireSkill.prefab", "HC-64 & U-72" },
            
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhEarthIdle.prefab", "HC-66 & U-82" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhEarthDamage.prefab", "HC-66 & U-82" },
            
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWaterIn.prefab", "HC-67 & U-76" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWaterOut.prefab", "HC-67 & U-76" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWaterIdle.prefab", "HC-67 & U-76" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWaterDamage.prefab", "HC-67 & U-76" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWaterSkill.prefab", "HC-67 & U-76" },
            
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWindIn.prefab", "HC-65 & U-79 " },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWindOut.prefab", "HC-65 & U-79" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWindIdle.prefab", "HC-65 & U-79" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWindDamage.prefab", "HC-65 & U-79" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhWindSkill.prefab", "HC-65 & U-79 " },

            { "Assets/Libraries/TuanAnh/Prefabs/UndineIdle.prefab", "HC-80" },
            { "Assets/Libraries/TuanAnh/Prefabs/UndineHeal.prefab", "HC-80" },

            { "Assets/Effect VFX/Resources_moved/Prefabs/Yam Heal", "HC-82" },

            { "Assets/Effect VFX/Resources_moved/Prefabs/Sol Buff In.prefab","HC-83" },
            { "Assets/Effect VFX/Resources_moved/Prefabs/Sol Buff Out.prefab","HC-83" },
            { "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireSkill 1.prefab","HC-83" },

            {"Assets/Libraries/TuanAnh/Prefabs/TinhLinhWindSkill 1.prefab","HC-85" }
        };
        
        public IEnumerator PreloadSubUnitFx(List<string> terrainShardIds = null, List<string> unitIds = null)
        {    
            var data = new Dictionary<string, GameObject>();
            foreach (var item in subUnitFxKeyMaps)
            {
                if(loadedSubUnitFx != null && loadedSubUnitFx.ContainsKey(item.Key)) continue;
                // Split the value to get the terrain id in the first element and unit ids in the rest
                var ids = item.Value.Split('&');
                var bindedTerrainIds = ids.Take(1).Select(x => x.Trim()).ToList();
                var bindedUnitIds = ids.Skip(1).Select(x => x.Trim()).ToList();

                // Skip if the unit ids are not in the list of binded unit ids
                // Skip if the terrain ids are not in the list of binded terrain ids
                if((unitIds != null && !unitIds.Any(x => bindedUnitIds.Contains(x))) &&
                   (terrainShardIds != null && !terrainShardIds.Any(x => bindedTerrainIds.Contains(x)))) continue;
                
                GameObject result = null;
                yield return Common.Run<GameObject>(Common.loadGameObject(item.Key), (output) => result = output);
                data[item.Key] = result;

                Logger.Info("(tung) PreloadSubUnitFx: " + item.Key + " loaded");
            }

            if(loadedSubUnitFx is null) loadedSubUnitFx = data;
            else loadedSubUnitFx.AddRange(data);

            CheckLoadedResource();
        }

        public GameObject GetSubUnitFx(int index)
        {
            if (loadedSubUnitFx == null || index < 0 || subUnitFxKeyMaps.Count <= index) return null;
            var key = subUnitFxKeyMaps.Keys.ElementAt(index);
            return loadedSubUnitFx.TryGetValue(key, out var prefab) ? prefab : null;
        }

        #endregion
        
        #region Cell Spawnable Object functions
        private static Dictionary<GameResourceCellObj, string> CellSpawnableKeyMaps => new Dictionary<GameResourceCellObj, string>()
            {
                { GameResourceCellObj.CellWolfTotem, "Assets/Prefabs/Game/CellWolfTotem.prefab" },
                { GameResourceCellObj.WatchTower, "Assets/Prefabs/Game/CellWatchTower.prefab" },
                { GameResourceCellObj.VirginIdol, "Assets/Prefabs/Game/CellVirginIdol.prefab" },
                { GameResourceCellObj.VoodooDoll, "Assets/Prefabs/Game/CellVoodooDoll.prefab" },
                { GameResourceCellObj.FireDjinn, "Assets/Prefabs/Game/CellFireDjinn.prefab" },
                { GameResourceCellObj.HellFetish, "Assets/Prefabs/Game/CellHellFetish.prefab" },
                { GameResourceCellObj.WaterMine, "Assets/Prefabs/Game/CellWaterMine.prefab" },
                { GameResourceCellObj.CellThunderRod, "Assets/Prefabs/Game/CellThunderRod.prefab" },
                { GameResourceCellObj.Antenna, "Assets/Prefabs/Game/CellAntenna.prefab" },
                { GameResourceCellObj.BearTrap, "Assets/Prefabs/Game/CellBearTrap.prefab" },
                { GameResourceCellObj.BlackIron, "Assets/Prefabs/Game/CellBlackIron.prefab" },
                { GameResourceCellObj.Trident, "Assets/Prefabs/Game/CellTrident.prefab" },
                { GameResourceCellObj.DevaStatue, "Assets/Prefabs/Game/CellDevaStatue.prefab" },
                { GameResourceCellObj.TerrainBot, "Assets/Prefabs/Game/CellTerrainBot.prefab"},
                { GameResourceCellObj.DarkEffigy, "Assets/Prefabs/Game/CellDarkEffigy.prefab"}
            };

        public IEnumerator PreloadCellSpawnable()
        {
            if(loadedCellSpawnable is not null) yield break;
            
            var data = new Dictionary<string, GameObject>();
            
            foreach (var item in CellSpawnableKeyMaps)
            {
                GameObject result = null;
                yield return Common.Run<GameObject>(Common.loadGameObject(item.Value), (output) => result = output);
                data[item.Value] = result;
            }

            loadedCellSpawnable = data;

            CheckLoadedResource();
        }

        public GameObject GetCellSpawnable(GameResourceCellObj gameResourceCellObj)
        {
            if (loadedCellSpawnable == null || !CellSpawnableKeyMaps.TryGetValue(gameResourceCellObj, out var key)) return null;
            return loadedCellSpawnable.TryGetValue(key, out var prefab) ? prefab : null;
        }
        

        #endregion

        #region CellSkeleton functions

        private static Dictionary<ElementType, string> cellSkeletonKeyMaps => new()
        {
            {
                ElementType.Earth, "Assets/Spines/Terrain/NenTho/NenTho_SkeletonData.asset"
            },
            {
                ElementType.Water, "Assets/Spines/Terrain/NenThuy/NenThuy_SkeletonData.asset"
            },
            {
                ElementType.Fire, "Assets/Spines/Terrain/NenHoa/NenHoa_SkeletonData.asset"
            },
            {
                ElementType.Wind, "Assets/Spines/Terrain/NenPhong/NenPhong_SkeletonData.asset"
            },
        };
        
        private static Dictionary<ElementType, string> cellSkeleton3KeyMaps => new()
        {
            {
                ElementType.Earth, "Assets/Spines/Terrain/NenTho3x3/NenTho3x3_SkeletonData.asset"
            },
            {
                ElementType.Water, "Assets/Spines/Terrain/NenThuy3x3/NenThuy3x3_SkeletonData.asset"
            },
            {
                ElementType.Fire, "Assets/Spines/Terrain/NenHoa3x3/NenHoa3x3_SkeletonData.asset"
            },
            {
                ElementType.Wind, "Assets/Spines/Terrain/NenPhong3x3/NenPhong3x3_SkeletonData.asset"
            },
        };
        
        public IEnumerator PreloadCellSkeleton()
        {
            if(loadedCellSkeletons is not null) yield break;

            var addressList = cellSkeletonKeyMaps.Values.ToList();
            addressList.AddRange(cellSkeleton3KeyMaps.Values.ToList());
            
            var data = new Dictionary<string, SkeletonDataAsset>();
            foreach (var item in addressList)
            {
                if(loadedCellSkeletons is not null && loadedCellSkeletons.ContainsKey(item)) continue;
                    
                SkeletonDataAsset result = null;
                yield return Common.Run<SkeletonDataAsset>(Common.loadSkeleton("@"+item, null, null), (output) => result = output);
                data[item] = result;
            }
            
            loadedCellSkeletons = data;

            CheckLoadedResource();
        }

        public SkeletonDataAsset GetCellSkeleton(ElementType elementType, bool isCell3 = false)
        {
            if (loadedCellSkeletons == null) return null;
            var map = isCell3 ? cellSkeleton3KeyMaps : cellSkeletonKeyMaps;
            if (!map.TryGetValue(elementType, out var key)) return null;
            return loadedCellSkeletons.TryGetValue(key, out var sda) ? sda : null;
        }
        
        #endregion

        #region GameBattle Effect functions

        private static Dictionary<GameBattleEffect, string> gameBattleEffectKeyMaps =>
            new()
            {
                { GameBattleEffect.M02_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Laser Beam.prefab" },
                { GameBattleEffect.M05_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Laser Beam 2.prefab" },
                { GameBattleEffect.SkillEffect, "Assets/Libraries/TuanAnh/Prefabs/280523/Line Final.prefab" },
                { GameBattleEffect.M28_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Goblin Assasin Slash.prefab" },
                { GameBattleEffect.M11_M29_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Book Attack.prefab" },
                { GameBattleEffect.M30_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Slime Poison.prefab" },
                { GameBattleEffect.M10_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Wanderer Attack.prefab" },
                {
                    GameBattleEffect.M01_T1234_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/280523/Blazing Salamander Skill.prefab"
                },
                {
                    GameBattleEffect.M07_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Crystal Gargoyle Skill.prefab"
                },
                {
                    GameBattleEffect.M04_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/280523/Deep-Sea Sentinel Skill.prefab"
                },
                { GameBattleEffect.M06_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Earthsmasher Skill.prefab" },
                { GameBattleEffect.M03_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Grave Digger Skill.prefab" },
                { GameBattleEffect.M08_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Warden Merfolk Skill.prefab" },
                {
                    GameBattleEffect.U19_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Armored Werewolf Skill 1.prefab"
                },
                {
                    GameBattleEffect.U19_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Armored Werewolf Skill 2.prefab"
                },
                {
                    GameBattleEffect.U19_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Armored Werewolf Skill 3.prefab"
                },
                {
                    GameBattleEffect.U50_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Burning Striker Skill 1.prefab"
                },
                {
                    GameBattleEffect.U50_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Burning Striker Skill 2.prefab"
                },
                {
                    GameBattleEffect.U50_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Burning Striker Skill 3.prefab"
                },
                {
                    GameBattleEffect.U06_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Dwarven Warrior Skill 1.prefab"
                },
                {
                    GameBattleEffect.U06_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Dwarven Warrior Skill 2.prefab"
                },
                {
                    GameBattleEffect.U06_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Dwarven Warrior Skill 3.prefab"
                },
                {
                    GameBattleEffect.U47_U01_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Griffin Defender Skill 2.prefab"
                },
                {
                    GameBattleEffect.U47_U01_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Griffin Defender Skill 3.prefab"
                },
                {
                    GameBattleEffect.U17_Attack, "Assets/Libraries/TuanAnh/Prefabs/040323/Cursed Warlock Skill 1.prefab"
                },
                {
                    GameBattleEffect.U17_Skill2, "Assets/Libraries/TuanAnh/Prefabs/040323/Cursed Warlock Skill 2.prefab"
                },
                {
                    GameBattleEffect.U17_Skill3, "Assets/Libraries/TuanAnh/Prefabs/040323/Cursed Warlock Skill 3.prefab"
                },
                {
                    GameBattleEffect.U03_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Elven High Mage Skill 2.prefab"
                },
                {
                    GameBattleEffect.U03_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Elven High Mage Skill 3.prefab"
                },
                {
                    GameBattleEffect.U11_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Nightblade Hunter Skill 1.prefab"
                },
                {
                    GameBattleEffect.U11_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Nightblade Hunter Skill 2.prefab"
                },
                {
                    GameBattleEffect.U11_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Nightblade Hunter Skill 3.prefab"
                },
                {
                    GameBattleEffect.U12_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Orc Necromancer Skill 1.prefab"
                },
                {
                    GameBattleEffect.U12_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Orc Necromancer Skill 2.prefab"
                },
                {
                    GameBattleEffect.U12_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Orc Necromancer Skill 3.prefab"
                },
                {
                    GameBattleEffect.U02_Skill2,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Vanguard Centaur Skill 2.prefab"
                },
                {
                    GameBattleEffect.U02_Skill3,
                    "Assets/Libraries/TuanAnh/Prefabs/040323/Vanguard Centaur Skill 3.prefab"
                },
                {
                    GameBattleEffect.U56_Skill2, "Assets/Libraries/TuanAnh/Prefabs/040323/Werepolar Bear Skill 2.prefab"
                },
                {
                    GameBattleEffect.U56_Skill3, "Assets/Libraries/TuanAnh/Prefabs/040323/Werepolar Bear Skill 3.prefab"
                },
                {
                    GameBattleEffect.U56_Attack, "Assets/Libraries/TuanAnh/Prefabs/280523/Werepolar Bear Skill 1.prefab"
                },
                { GameBattleEffect.U67_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Forest Archer 2.prefab" },
                { GameBattleEffect.U67_Skill3, "Assets/Libraries/TuanAnh/Prefabs/Forest Archer 3.prefab" },
                { GameBattleEffect.U68_Skill3, "Assets/Libraries/TuanAnh/Prefabs/Tornado Capturer Skill 3.prefab" },
                { GameBattleEffect.M12_Attack, "Assets/Libraries/TuanAnh/Prefabs/Twin Headed Serpent Skill 1.prefab" },
                { GameBattleEffect.M12_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Twin Headed Serpent Skill 2.prefab" },
                { GameBattleEffect.M12_Buff, "Assets/Libraries/TuanAnh/Prefabs/Twin Headed Serpent Buff.prefab" },
                { GameBattleEffect.U68_Buff, "Assets/Libraries/TuanAnh/Prefabs/Tornado Capturer Buff.prefab" },
                { GameBattleEffect.M16_Attack, "Assets/Libraries/TuanAnh/Prefabs/Frozen Owlbear Skill .prefab" },
                { GameBattleEffect.M19_Attack, "Assets/Libraries/TuanAnh/Prefabs/Jailer Harpy Skill .prefab" },
                { GameBattleEffect.M25_Attack, "Assets/Libraries/TuanAnh/Prefabs/Morass Widow Skill.prefab" },
                { GameBattleEffect.M23_Attack, "Assets/Libraries/TuanAnh/Prefabs/Phantom Blade Skill.prefab" },
                { GameBattleEffect.M17_Attack, "Assets/Libraries/TuanAnh/Prefabs/Storm Banshee Skill.prefab" },
                { GameBattleEffect.M21_Attack, "Assets/Libraries/TuanAnh/Prefabs/Treasure Living Skill.prefab" },
                { GameBattleEffect.M24_Attack, "Assets/Libraries/TuanAnh/Prefabs/Wicked Deacon Skill.prefab" },
                { GameBattleEffect.M27_Attack, "Assets/Libraries/TuanAnh/Prefabs/Soul Eater Skill .prefab" },
                { GameBattleEffect.M26_Attack, "Assets/Libraries/TuanAnh/Prefabs/Elder Titan Skill .prefab" },
                { GameBattleEffect.M34_Attack, "Assets/Libraries/TuanAnh/Prefabs/Brutal Witness Skill .prefab" },
                { GameBattleEffect.M39_Attack, "Assets/Libraries/TuanAnh/Prefabs/Fire Unicorn Skill 1.prefab" },
                { GameBattleEffect.M38_Attack, "Assets/Libraries/TuanAnh/Prefabs/Southern Meteoroid Skill.prefab" },
                { GameBattleEffect.M33_Attack, "Assets/Libraries/TuanAnh/Prefabs/Unicorn Skill 1.prefab" },
                { GameBattleEffect.M36_Attack, "Assets/Libraries/TuanAnh/Prefabs/Water Unicorn Skill 1.prefab" },
                {
                    GameBattleEffect.U51_Attack,
                    "Assets/Libraries/TuanAnh/Prefabs/Corrupted Flaming Knight Skill.prefab"
                },
                {
                    GameBattleEffect.U51_Skill1,
                    "Assets/Libraries/TuanAnh/Prefabs/Corrupted Flaming Knight Skill 1.prefab"
                },
                { GameBattleEffect.U69_Attack, "Assets/Libraries/TuanAnh/Prefabs/Rampage Executioner Skill 1.prefab" },
                { GameBattleEffect.U69_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Rampage Executioner Skill 2.prefab" },
                { GameBattleEffect.U14_Attack, "Assets/Libraries/Hieu/Unit/Maiden/Bloody Vestal_Skill 1.prefab" },
                { GameBattleEffect.U14_Skill1, "Assets/Libraries/Hieu/Unit/Maiden/Bloody Vestal_Skill 2.prefab" },
                { GameBattleEffect.U14_Skill2, "Assets/Libraries/Hieu/Unit/Maiden/Bloody Vestal_Skill 3.prefab" },
                { GameBattleEffect.U14_Skill3, "Assets/Libraries/Hieu/Unit/Maiden/Bloody Vestal_Skill 4.prefab" },
                { GameBattleEffect.U07_Attack, "Assets/Libraries/TuanAnh/Prefabs/Elden Graces Skill.prefab" },
                { GameBattleEffect.U07_Skill1, "Assets/Libraries/TuanAnh/Prefabs/Elden Graces Skill 1.prefab" },
                { GameBattleEffect.U07_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Elden Graces Skill 2.prefab" },
                { GameBattleEffect.U07_Skill3, "Assets/Libraries/TuanAnh/Prefabs/Elden Graces Skill 3.prefab" },
                { GameBattleEffect.U47_Attack, "Assets/Libraries/TuanAnh/Prefabs/Woodland Prophet Skill 1.prefab" },
                { GameBattleEffect.U47_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Woodland Prophet Skill 2.prefab" },
                { GameBattleEffect.U47_Skill3, "Assets/Libraries/TuanAnh/Prefabs/Woodland Prophet Skill 3.prefab" },
                { GameBattleEffect.U18_Attack, "Assets/Libraries/TuanAnh/Prefabs/Goblin Shaman Skill .prefab" },
                { GameBattleEffect.U18_Skill1, "Assets/Libraries/TuanAnh/Prefabs/Goblin Shaman Skill 1.prefab" },
                { GameBattleEffect.U18_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Goblin Shaman Skill 2.prefab" },
                { GameBattleEffect.U18_Skill3, "Assets/Libraries/TuanAnh/Prefabs/Goblin Shaman Skill 3.prefab" },
                { GameBattleEffect.U52_Skill2, "Assets/Libraries/TuanAnh/Prefabs/Forge Master Skill 2.prefab" },
                { GameBattleEffect.U52_Skill3, "Assets/Libraries/TuanAnh/Prefabs/Forge Master Skill 3.prefab" },
                { GameBattleEffect.U05_Skill1, "Assets/Libraries/Hieu/Unit/con soc/Squirrel Fencer Skill 1.prefab" },
                { GameBattleEffect.U05_Attack, "Assets/Libraries/TuanAnh/Prefabs/Squirrel Fencer Skill.prefab" },
                {
                    GameBattleEffect.M52_Attack,
                    "Assets/Libraries/TuanAnh/Element VFX/Black Magic/Black mage spells/Prefabs/Spikes/Spikes.prefab"
                },
                { GameBattleEffect.M53_Attack, "Assets/Libraries/TuanAnh/Prefabs/Frost Wildboar Skill.prefab" },
                { GameBattleEffect.M58_Attack, "Assets/Libraries/TuanAnh/Prefabs/Hybrid Golem Skill.prefab" },
                { GameBattleEffect.M54_Attack, "Assets/Libraries/TuanAnh/Prefabs/Jungle Mammoth Skill.prefab" },
                { GameBattleEffect.M42_Attack, "Assets/Libraries/TuanAnh/Prefabs/Morbid Spider Skill .prefab" },
                { GameBattleEffect.M43_Attack, "Assets/Libraries/TuanAnh/Prefabs/Winking Frog Skill .prefab" },
                { GameBattleEffect.M59_Attack, "Assets/Libraries/Hieu/Skill Effects/Ice Worm skill.prefab" },
                { GameBattleEffect.M44_Attack, "Assets/Libraries/Hieu/Skill Effects/Ignis slime skill.prefab" },
                { GameBattleEffect.M48_Attack, "Assets/Libraries/Hieu/Skill Effects/Mortal fusion skill.prefab" },
                { GameBattleEffect.M51_Attack, "Assets/Libraries/TuanAnh/Prefabs/Treant Guardian Skill.prefab" },
                { GameBattleEffect.M57_Attack, "Assets/Prefabs/Game/Whirlwind Djin skill.prefab" },
                { GameBattleEffect.U74_Attack, "Assets/Effect VFX/Resources/Prefabs/Aquatoid Chaperon Skill.prefab" },
                { GameBattleEffect.U74_Skill3, "Assets/Effect VFX/Resources/Prefabs/Aquatoid Chaperon Skill 3.prefab" },
                { GameBattleEffect.U73_Attack, "Assets/Effect VFX/Resources/Prefabs/Darkflame Ancestor Skill.prefab" },
                {
                    GameBattleEffect.U73_Skill3, "Assets/Effect VFX/Resources/Prefabs/Darkflame Ancestor Skill 3.prefab"
                },
                { GameBattleEffect.U77_Attack, "Assets/Effect VFX/Resources/Prefabs/Dingdong Outsider Skill.prefab" },
                { GameBattleEffect.U77_Skill3, "Assets/Effect VFX/Resources/Prefabs/Dingdong Outsider Skill 3.prefab" },
                { GameBattleEffect.U71_Attack, "Assets/Effect VFX/Resources/Prefabs/Holy Flaming Knight Skill.prefab" },
                { GameBattleEffect.U70_Attack, "Assets/Effect VFX/Resources/Prefabs/Inferno Skydrake Skill.prefab" },
                { GameBattleEffect.U70_Skill3, "Assets/Effect VFX/Resources/Prefabs/Inferno Skydrake Skill 3.prefab" },
                { GameBattleEffect.U81_Attack, "Assets/Effect VFX/Resources/Prefabs/Lazuli Pilgrim Skill.prefab" },
                { GameBattleEffect.U81_Skill3, "Assets/Effect VFX/Resources/Prefabs/Lazuli Pilgrim Skill 2.prefab" },
                { GameBattleEffect.U79_Attack, "Assets/Effect VFX/Resources/Prefabs/Nightfall Ranger Skill.prefab" },
                { GameBattleEffect.U83_Attack, "Assets/Effect VFX/Resources/Prefabs/Orc Chieftain Skill.prefab" },
                { GameBattleEffect.U87_Attack, "Assets/Effect VFX/Resources/Prefabs/Permafrost Wyvern Skill.prefab" },
                { GameBattleEffect.U84_Attack, "Assets/Libraries/TuanAnh/Prefabs/Phantom Blade Skill.prefab" },
                { GameBattleEffect.U72_Skill2, "Assets/Libraries/Hieu/FX Update 19_03/Eldur’S Servant Skill 2.prefab" },
                { GameBattleEffect.U80_Attack, "Assets/Libraries/Hieu/FX Update 19_03/Fairy Frog Skill.prefab" },
                {
                    GameBattleEffect.U72_U71_Skill2,
                    "Assets/Libraries/Hieu/FX Update 19_03/Holy Flaming Knight Skill 2.prefab"
                },
                {
                    GameBattleEffect.U71_Buff,
                    "Assets/Libraries/Hieu/FX Update 19_03/Holy Flaming Knight Buff.prefab"
                },
                { GameBattleEffect.U82_Attack, "Assets/Libraries/Hieu/FX Update 19_03/Imperial Priest Skill.prefab" },
                { GameBattleEffect.U82_Skill2, "Assets/Libraries/Hieu/FX Update 19_03/Imperial Priest Skill 2.prefab" },
                { GameBattleEffect.U83_Skill3, "Assets/Libraries/Hieu/FX Update 19_03/Orc Chieftain Skill 3.prefab" },
                { GameBattleEffect.U75_Attack, "Assets/Libraries/Hieu/FX Update 19_03/Swamp Marionette Skill.prefab" },
                {
                    GameBattleEffect.U75_Skill3, "Assets/Libraries/Hieu/FX Update 19_03/Swamp Marionette Skill 3.prefab"
                },
                {
                    GameBattleEffect.U79_Skill2, "Assets/Libraries/Hieu/FX Update 19_03/Nightfall Ranger Skill 2.prefab"
                },
                {
                    GameBattleEffect.M01_U88_Skill1,
                    "Assets/Libraries/Hieu/FX Update 19_03/Ancient Guardian Skill 3.prefab"
                },
                { GameBattleEffect.U76_Buff, "Assets/Effect VFX/Resources/Prefabs/Missy Melody Buff.prefab" },
                { GameBattleEffect.U76_Attack, "Assets/Effect VFX/Resources/Prefabs/Missy Melody Skill.prefab" },
                { GameBattleEffect.U76_Skill2, "Assets/Effect VFX/Resources/Prefabs/Missy Melody Skill 2.prefab" },
                { GameBattleEffect.U76_Skill3, "Assets/Effect VFX/Resources/Prefabs/Missy Melody Skill 3.prefab" },
                { GameBattleEffect.U86_Attack, "Assets/Effect VFX/Resources/Prefabs/Dwarven Markman Skill.prefab" },
                { GameBattleEffect.U86_Skill2, "Assets/Effect VFX/Resources/Prefabs/Dwarven Markman Skill 2.prefab" },
                { GameBattleEffect.U86_Skill3, "Assets/Effect VFX/Resources/Prefabs/Dwarven Markman Skill 3.prefab" },
                { GameBattleEffect.U91_U90_Attack, "Assets/Effect VFX/Resources/Prefabs/Terra Guardian Skill.prefab" },
                { GameBattleEffect.U91_Skill1, "Assets/Libraries/Hieu/FX Update 19_03/Aqua Guardian Skill 1.prefab" },
                { GameBattleEffect.U91_Skill3, "Assets/Libraries/Hieu/FX Update 19_03/Aqua Guardian  Skill 2.prefab" },
                { GameBattleEffect.U90_Skill1, "Assets/Effect VFX/Resources/Prefabs/Terra Guardian Skill 1.prefab" },
                { GameBattleEffect.U89_Skill2, "Assets/Libraries/Hieu/FX Update 19_03/Phalanx Vessel Skill 3.prefab" },
                {
                    GameBattleEffect.U87_Skill2,
                    "Assets/Libraries/Hieu/FX Update 19_03/Permafrost Wyvern Skill 2.prefab"
                },
                {
                    GameBattleEffect.U87_Skill3,
                    "Assets/Libraries/Hieu/FX Update 19_03/Permafrost Wyvern Skill 3.prefab"
                },
                { GameBattleEffect.U80_Skill3, "Assets/Libraries/Hieu/FX Update 19_03/Fairy Frog Skill 3.prefab" }
                ,
               { GameBattleEffect.U84_Skill3, "Assets/Libraries/Hieu/FX Update 19_03/Phantom Horsemen Skill 3.prefab" },
               { GameBattleEffect.U89_Skill3, "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireSkill.prefab" },
               { GameBattleEffect.U78_Skill3, "Prefabs/Mushroom Vagabond Skill 3" },
            };
        
        
        public IEnumerator PreloadGameBattleEffect(List<string> unitIds = null)
        {
            if (Logger.EnableVerboseLogs) print($"PreloadGameBattleEffect { (unitIds is null ? "" : string.Join(",", unitIds)) }");
            
            if (unitIds is not null && unitIds.Count == 0)
            {
                if (Logger.EnableVerboseLogs) print($"PreloadGameBattleEffect => load nothing");
                yield break;
            }
            
            var convertedUnitIds = new List<string>();
            if(unitIds is not null)
            {
                foreach (var item in unitIds)
                {
                    convertedUnitIds.Add(item.Replace("-", ""));
                }
            }

            var data = new Dictionary<string, GameObject>();
            foreach (var item in gameBattleEffectKeyMaps)
            {
                if(loadedGameBattleEffects is not null && loadedGameBattleEffects.ContainsKey(item.Value)) continue;
                
                if(convertedUnitIds.Count > 0)
                {
                    var supportUnits = new List<string>();
                    supportUnits.AddRange(item.Key.ToString().Split("_"));
                    var isValid = false;
                    foreach (var oneItem in supportUnits)
                    {
                        if (!convertedUnitIds.Contains(oneItem)) continue;
                        isValid = true;
                        break;
                    }

                    if (!isValid) continue;
                }
                
                if (Logger.EnableVerboseLogs) print($"Loading {item.Key} {item.Value}");

                GameObject result = null;
                yield return Common.Run<GameObject>(Common.loadGameObject(item.Value), (output) => result = output);
                data[item.Value] = result;
            }

            if (loadedGameBattleEffects is null) loadedGameBattleEffects = data;
            else loadedGameBattleEffects.AddRange(data);

            CheckLoadedResource();
        }

        // public GameObject GetGameBattleEffect(GameBattleEffect gameBattleEffect)
        // {
        //     return !loadedGameBattleEffects.ContainsKey(gameBattleEffectKeyMaps[gameBattleEffect]) ? null : loadedGameBattleEffects[gameBattleEffectKeyMaps[gameBattleEffect]];
        // }
        
        public IEnumerator RetrieveGameBattleEffect(GameBattleEffect gameBattleEffect)
        {
            var key = gameBattleEffectKeyMaps[gameBattleEffect];
            
            if (loadedGameBattleEffects is not null && loadedGameBattleEffects.ContainsKey(key))
            {
                yield return loadedGameBattleEffects[key];
            }
            else
            {
                GameObject result = null;
                yield return Common.Run<GameObject>(Common.loadGameObject( key ), (output) => result = output);
                loadedGameBattleEffects ??= new Dictionary<string, GameObject>(); 
                loadedGameBattleEffects[key] = result;

                yield return loadedGameBattleEffects[key];    
            }
        }

        #endregion




        public Dictionary<string,GameBattleUnitConfig> getGameBattleData(bool shouldLoadExternal = false)
        {
            var isLoadExternal = shouldLoadExternal || Common.isLoadExternalResource;
            if(isLoadExternal || gameBattleData is null)
            {
                gameBattleData =
                    Common.LoadAdvJson<Dictionary<string, GameBattleUnitConfig>>("Jsons/GameBattle", isLoadExternal,
                        true);
            }
            return gameBattleData;
        }
        
        
        public Dictionary<string, List<GameBattleDamage>> getGameBattleDamageData(bool shouldLoadExternal = false)
        {
            var isLoadExternal = shouldLoadExternal || Common.isLoadExternalResource;
            if(isLoadExternal || gameBattleDamageData is null)
            {
                gameBattleDamageData =
                    Common.LoadAdvJson<Dictionary<string, List<GameBattleDamage>>>("Jsons/GameBattleDamage", isLoadExternal,
                        true);
            }
            return gameBattleDamageData;
        }
        
        
        
        
        
        
        
        public static GameResources Instance
        {
            get;
            private set;
        }

        private void CheckLoadedResource()
        {
            if (loadedFxPrefabs is null) return;
            if (loadedEffectDataAssets is null) return;
            if (loadedDamageEffectDataAssets is null) return;
            if (loadedSubUnitFx is null) return;
            if (loadedCellSpawnable is null) return;
            if (loadedCellSkeletons is null) return;
            if (loadedGameBattleEffects is null) return;

            IsLoaded = true;
            
            if (Logger.EnableVerboseLogs) print("LoadGameResources end");
        }

        public IEnumerator LoadGameMap(InGameMap map)
        {
            var mapBgs = Common.IsTablet ?  new Dictionary<InGameMap, string>()
            {
                { 0, "Assets/Images/BattleBg/map_tho_1.jpg" },
                { (InGameMap)1, "Assets/Images/BattleBg/map_thuy_1.jpg" },
                { (InGameMap)2, "Assets/Images/BattleBg/map_thuy_2.jpg" },
                { (InGameMap)3, "Assets/Images/BattleBg/map_hoa_1.jpg" },
                { (InGameMap)4, "Assets/Images/BattleBg/map_phong_1.jpg" },
                { (InGameMap)5, "Assets/Images/BattleBg/map_trung_tinh_1.jpg" },
                { (InGameMap)6, "Assets/Images/BattleBg/map_wave_defense.jpg" },
            } : new Dictionary<InGameMap, string>()
            {
                { 0, "Assets/Images/BattleBg/map_tho_1_mobile.jpg" },
                { (InGameMap)1, "Assets/Images/BattleBg/map_thuy_1_mobile.jpg" },
                { (InGameMap)2, "Assets/Images/BattleBg/map_thuy_2_mobile.jpg" },
                { (InGameMap)3, "Assets/Images/BattleBg/map_hoa_1_mobile.jpg" },
                { (InGameMap)4, "Assets/Images/BattleBg/map_phong_1_mobile.jpg" },
                { (InGameMap)5, "Assets/Images/BattleBg/map_trung_tinh_1_mobile.jpg" },
                { (InGameMap)6, "Assets/Images/BattleBg/map_wave_defense_mobile.jpg" },
            };

            /*var breakBgs = new Dictionary<InGameMap, string>()
            {
                { 0, "Assets/Images/BattleGlassBreakBg/GlassBreakBg-0.jpg" },
                { (InGameMap)1, "Assets/Images/BattleGlassBreakBg/GlassBreakBg-1.jpg" },
                { (InGameMap)2, "Assets/Images/BattleGlassBreakBg/GlassBreakBg-2.jpg" },
                { (InGameMap)3, "Assets/Images/BattleGlassBreakBg/GlassBreakBg-3.jpg" },
                { (InGameMap)4, "Assets/Images/BattleGlassBreakBg/GlassBreakBg-4.jpg" },
                { (InGameMap)5, "Assets/Images/BattleGlassBreakBg/GlassBreakBg-5.jpg" },
                { (InGameMap)6, "Assets/Images/BattleGlassBreakBg/GlassBreakBg-6.jpg" },
            };*/

            var mapFxs = new Dictionary<InGameMap, string>()
            {
                { 0, "Assets/Prefabs/Game/GameMaps/Bao Cat Map.prefab" },
                { (InGameMap)1, "Assets/Prefabs/Game/GameMaps/Rain Map.prefab" },
                { (InGameMap)2, "Assets/Prefabs/Game/GameMaps/Tuyet Map.prefab" },
                { (InGameMap)3, "Assets/Libraries/TuanAnh/Prefabs/Fire Map.prefab" },
                { (InGameMap)4, "Assets/Libraries/TuanAnh/Prefabs/Leaf Map.prefab" },
                { (InGameMap)5, "Assets/Prefabs/Game/GameMaps/Suong Mu Map.prefab" },
                { (InGameMap)6, "Assets/Prefabs/Game/GameMaps/Dungeons Map.prefab" },
            };

            Sprite result = null;
            yield return Common.Run<Sprite>(Common.loadSprite(mapBgs[map]), (output) => result = output);
            mapBg = result;
            
            /*Sprite result2 = null;
            yield return Common.Run<Sprite>(Common.loadSprite(breakBgs[map]), (output) => result2 = output);
            glassBreakBg = result2.texture;*/

            GameObject result3 = null;
            yield return Common.Run<GameObject>(Common.loadGameObject(mapFxs[map]), (output) => result3 = output);
            mapFx = result3;
        }
        
        
        public IEnumerator LoadGameResources( List<string> unitIds = null, List<string> unitShardIds = null, List<string> terrainShardIds = null)
        {
            if (Logger.EnableVerboseLogs)
            {
                print("LoadGameResources start");
                print($"unitIds: { (unitIds is null ? "null" : string.Join(",", unitIds ?? new List<string>())) }");
                print($"unitShardIds: { (unitShardIds is null ? "null" : string.Join(",", unitShardIds ?? new List<string>()))}");
                print($"terrainShardIds: { (terrainShardIds is null ? "null" : string.Join(",", terrainShardIds ?? new List<string>()))}");
            }

            StartCoroutine(PreloadEffectDataAsset(unitShardIds));
            StartCoroutine(PreloadDamageEffectDataAsset());

            StartCoroutine(PreloadFxPrefabs(unitIds, unitShardIds, terrainShardIds));
            StartCoroutine(PreloadCellSpawnable());

            StartCoroutine(PreloadSubUnitFx(terrainShardIds, unitIds));
            StartCoroutine(PreloadCellSkeleton());
            
            StartCoroutine(PreloadGameBattleEffect(unitIds));
            
            yield break;
        }
        
        
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            // StartCoroutine(LoadGameResources());
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            loadedFxPrefabs?.Clear();
            loadedFxPrefabs = null;
            loadedEffectDataAssets?.Clear();
            loadedEffectDataAssets = null;
            loadedDamageEffectDataAssets?.Clear();
            loadedDamageEffectDataAssets = null;
            loadedSubUnitFx?.Clear();
            loadedSubUnitFx = null;
            loadedCellSpawnable?.Clear();
            loadedCellSpawnable = null;
            loadedCellSkeletons?.Clear();
            loadedCellSkeletons = null;
            loadedGameBattleEffects?.Clear();
            loadedGameBattleEffects = null;
            mapBg = null;
            mapFx = null;
            IsLoaded = false;

            AssetService.Instance.ReleaseSceneScope();
        }

        public void Cleanup()
        {
            try
            {
                Destroy(gameObject);
            }
            catch (Exception e)
            {
            }
            Instance = null;
        }
        
    }
}