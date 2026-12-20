using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaremSeeker.UI
{
    public enum UIScreenId
    {
        UI01_Title,
        UI02_Lobby,
        UI03_Squad,
        UI04_HeroDetail,
        UI05_Deck,
        UI06_SkyMap,
        UI08_Battle
    }

    public enum NodeModalMode
    {
        RewardSelect,
        CampChoice,
        RunIntro,
        DeckInspect
    }

    [Serializable]
    public class HeroDef
    {
        public string id;
        public string name;
        public string role;
        public string element;
        public int stars;
        public int hp;
        public int atk;
        public int spd;
        public int blk;
        public string passiveName;
        public string passiveDesc;
        public string starSkillName;
        public string starSkillDesc;
        public string sunSkillName;
        public string sunSkillDesc;
        public string lore;
        public string portraitKey;
        public Color accentColor;
    }

    [Serializable]
    public class CardDef
    {
        public string id;
        public string title;
        public int stars;
        public int cost;
        public string element;
        public string uhName;
        public string uhDesc;
        public string uhIconKey;
        public string thName;
        public string thDesc;
        public string thIconKey;
        public int mockDmg;
        public int mockBlk;
        public int mockHeal;
        public bool mockAoe;
    }

    [Serializable]
    public class PowerDef
    {
        public string id;
        public string name;
        public string element;
        public string effectDesc;
        public string iconKey;
        public bool activeByDefault;
    }

    [Serializable]
    public class MapNodeDef
    {
        public int index;
        public string title;
        public string subtitle;
        public string nodeType; // Combat, Power, Camp, Elite, Boss
        public string iconKey;
        public bool cleared;
        public bool unlocked;
        public bool isCurrent;
    }

    [Serializable]
    public class EnemyDef
    {
        public string id;
        public string name;
        public string role;
        public int maxHp;
        public string portraitKey;
        public Color tint;
        public int[] intentDamages;
        public int[] intentBlocks;
    }

    /// <summary>
    /// Static demo catalog for all 6 Heroines, 12 Dual-Purpose Cards, 6 Powers, 5-Node Run, and 3 Enemies.
    /// </summary>
    public static class DemoUIDataCatalog
    {
        public static readonly List<HeroDef> Heroes = new List<HeroDef>
        {
            new HeroDef {
                id = "HERO_01", name = "Aurelia", role = "Vanguard", element = "EARTH", stars = 3,
                hp = 140, atk = 24, spd = 18, blk = 32,
                passiveName = "Bastion Oath", passiveDesc = "Start battle with +8 Block on Earth tiles.",
                starSkillName = "Amber Aegis", starSkillDesc = "Grant +14 Block to front-row allies.",
                sunSkillName = "Citadel Slam", sunSkillDesc = "Deal 32 DMG scaling with current Block.",
                lore = "Iron-willed paladin guarding the shattered sky bridges.",
                portraitKey = "hero_01", accentColor = UIPalette.ElemEarth
            },
            new HeroDef {
                id = "HERO_02", name = "Kaira", role = "Breaker", element = "EARTH", stars = 2,
                hp = 116, atk = 32, spd = 24, blk = 16,
                passiveName = "Fault Step", passiveDesc = "+15% DMG when Resonance Chain >= 2.",
                starSkillName = "Quake Fang", starSkillDesc = "Deal 18 DMG and crack 6 enemy Block.",
                sunSkillName = "Stone Tempest", sunSkillDesc = "Strike all enemies for 22 Earth DMG.",
                lore = "Wanders floating quarries hunting ancient rune golems.",
                portraitKey = "hero_02", accentColor = UIPalette.ElemEarth
            },
            new HeroDef {
                id = "HERO_03", name = "Ignis", role = "Pyromancer", element = "FIRE", stars = 3,
                hp = 98, atk = 40, spd = 26, blk = 10,
                passiveName = "Cinder Echo", passiveDesc = "Fire tiles burn attackers for 5 DMG.",
                starSkillName = "Solar Lance", starSkillDesc = "Deal 24 Fire DMG and apply Burn.",
                sunSkillName = "Phoenix Nova", sunSkillDesc = "Deal 34 AoE Fire DMG to all foes.",
                lore = "Carries a dying star inside her brass sky-staff.",
                portraitKey = "hero_03", accentColor = UIPalette.ElemFire
            },
            new HeroDef {
                id = "HERO_04", name = "Nereia", role = "Tideweaver", element = "WATER", stars = 2,
                hp = 112, atk = 22, spd = 28, blk = 22,
                passiveName = "Mist Veil", passiveDesc = "Heal lowest ally +6 HP each Turn End.",
                starSkillName = "Spring Tide", starSkillDesc = "Heal team +12 HP and cleanse 1 debuff.",
                sunSkillName = "Abyss Mirror", sunSkillDesc = "Grant +10 Block and reflect 12 DMG.",
                lore = "Oracle of the cloud seas who bends rain into glass shields.",
                portraitKey = "hero_04", accentColor = UIPalette.ElemWater
            },
            new HeroDef {
                id = "HERO_05", name = "Sylpha", role = "Duelist", element = "WIND", stars = 3,
                hp = 104, atk = 36, spd = 34, blk = 14,
                passiveName = "Gale Tempo", passiveDesc = "First 0-cost card draws +1 card.",
                starSkillName = "Twin Zephyr", starSkillDesc = "Strike twice for 12 Wind DMG.",
                sunSkillName = "Skyline Waltz", sunSkillDesc = "Deal 28 DMG and gain +1 Energy.",
                lore = "Swift courier racing stormfronts across the upper spire.",
                portraitKey = "hero_05", accentColor = UIPalette.ElemWind
            },
            new HeroDef {
                id = "HERO_06", name = "Vespera", role = "Hexblade", element = "FIRE", stars = 3,
                hp = 106, atk = 38, spd = 30, blk = 12,
                passiveName = "Ember Pact", passiveDesc = "Gain +4 ATK whenever a card reshuffles.",
                starSkillName = "Crimson Edge", starSkillDesc = "Deal 22 DMG and siphon +6 HP.",
                sunSkillName = "Eclipse Fang", sunSkillDesc = "Execute for 42 DMG on weakened foes.",
                lore = "Former royal blade sworn to shatter the Void Tower.",
                portraitKey = "hero_06", accentColor = UIPalette.ElemFire
            }
        };

        public static readonly List<CardDef> Cards = new List<CardDef>
        {
            new CardDef { id="CARD_01", title="Bastion Step", stars=1, cost=1, element="EARTH",
                uhName="Guard Stance", uhDesc="+10 Block to ally.", uhIconKey="ico_uh_01",
                thName="Earth Hex", thDesc="Set Earth tile (+25% Block).", thIconKey="ico_hex_earth",
                mockDmg=0, mockBlk=10, mockHeal=0 },
            new CardDef { id="CARD_02", title="Ember Strike", stars=1, cost=1, element="FIRE",
                uhName="Spark Slash", uhDesc="Deal 14 DMG to front enemy.", uhIconKey="ico_uh_02",
                thName="Fire Hex", thDesc="Ignite tile (+5 Burn).", thIconKey="ico_hex_fire",
                mockDmg=14, mockBlk=0, mockHeal=0 },
            new CardDef { id="CARD_03", title="Dew Blessing", stars=1, cost=1, element="WATER",
                uhName="Vital Mist", uhDesc="Heal squad +10 HP.", uhIconKey="ico_uh_03",
                thName="Water Hex", thDesc="Tide tile (+4 Regen/turn).", thIconKey="ico_hex_water",
                mockDmg=0, mockBlk=0, mockHeal=10 },
            new CardDef { id="CARD_04", title="Gale Lunge", stars=2, cost=1, element="WIND",
                uhName="Critical Cut", uhDesc="Deal 18 DMG (Crit bonus).", uhIconKey="ico_uh_04",
                thName="Wind Hex", thDesc="Tailwind (+1 Chain step).", thIconKey="ico_hex_wind",
                mockDmg=18, mockBlk=0, mockHeal=0 },
            new CardDef { id="CARD_05", title="Star Conduit", stars=2, cost=0, element="WATER",
                uhName="Star Charge", uhDesc="Deal 8 DMG + +6 Block.", uhIconKey="ico_uh_05",
                thName="Spirit Hex", thDesc="Boost Star Dial by +1.", thIconKey="ico_hex_spirit",
                mockDmg=8, mockBlk=6, mockHeal=0 },
            new CardDef { id="CARD_06", title="Crystal Prism", stars=2, cost=1, element="EARTH",
                uhName="Shard Barrage", uhDesc="Hit ALL enemies for 12 DMG.", uhIconKey="ico_uh_06",
                thName="Neutral Hex", thDesc="Reset tile resonance.", thIconKey="ico_hex_neutral",
                mockDmg=12, mockBlk=0, mockHeal=0, mockAoe=true },
            new CardDef { id="CARD_07", title="Mirror Ward", stars=2, cost=1, element="WATER",
                uhName="Reflect Shell", uhDesc="+14 Block & reflect next hit.", uhIconKey="ico_uh_07",
                thName="Water Hex", thDesc="Slow adjacent enemy tile.", thIconKey="ico_hex_water",
                mockDmg=0, mockBlk=14, mockHeal=0 },
            new CardDef { id="CARD_08", title="Snare Sigil", stars=1, cost=0, element="WIND",
                uhName="Pinning Gale", uhDesc="Deal 7 DMG & reduce intent.", uhIconKey="ico_uh_08",
                thName="Trap Hex", thDesc="Enemy takes +6 entry DMG.", thIconKey="ico_hex_trap",
                mockDmg=7, mockBlk=0, mockHeal=0 },
            new CardDef { id="CARD_09", title="Pure Sky", stars=2, cost=1, element="WIND",
                uhName="Cleanse Breeze", uhDesc="Heal +8 HP & +8 Block.", uhIconKey="ico_uh_09",
                thName="Wind Hex", thDesc="Clear trap on tile.", thIconKey="ico_hex_wind",
                mockDmg=0, mockBlk=8, mockHeal=8 },
            new CardDef { id="CARD_10", title="Twin Fang", stars=3, cost=2, element="FIRE",
                uhName="Double Tap", uhDesc="Deal 26 DMG (2x13 hits).", uhIconKey="ico_uh_10",
                thName="Fire Hex", thDesc="Overheat tile (+4 ATK).", thIconKey="ico_hex_fire",
                mockDmg=26, mockBlk=0, mockHeal=0 },
            new CardDef { id="CARD_11", title="Solar Zenith", stars=3, cost=2, element="FIRE",
                uhName="Sun Dial Burst", uhDesc="Hit ALL enemies for 20 DMG.", uhIconKey="ico_uh_11",
                thName="Tower Hex", thDesc="Suppress ENV_TOWER 1 turn.", thIconKey="ico_hex_tower",
                mockDmg=20, mockBlk=0, mockHeal=0, mockAoe=true },
            new CardDef { id="CARD_12", title="Venom Bloom", stars=3, cost=1, element="EARTH",
                uhName="Blight Cloud", uhDesc="AoE 11 DMG & +6 Block.", uhIconKey="ico_uh_12",
                thName="Lock Hex", thDesc="Seal enemy front hex.", thIconKey="ico_hex_lock",
                mockDmg=11, mockBlk=6, mockHeal=0, mockAoe=true }
        };

        public static readonly List<PowerDef> Powers = new List<PowerDef>
        {
            new PowerDef { id="PWR_01", name="Resonance Core", element="WATER", effectDesc="+4 Block per Chain link.", iconKey="ico_crystal", activeByDefault=true },
            new PowerDef { id="PWR_02", name="Ember Heart", element="FIRE", effectDesc="First Attack each turn +6 DMG.", iconKey="ico_elem_fire", activeByDefault=true },
            new PowerDef { id="PWR_03", name="Iron Anchor", element="EARTH", effectDesc="Keep 50% Block across turns.", iconKey="ico_elem_earth", activeByDefault=false },
            new PowerDef { id="PWR_04", name="Gale Lantern", element="WIND", effectDesc="Draw +1 card on reshuffle.", iconKey="ico_elem_wind", activeByDefault=false },
            new PowerDef { id="PWR_05", name="Tower Breaker", element="FIRE", effectDesc="Cut ENV_TOWER zap by 40%.", iconKey="ico_tower", activeByDefault=false },
            new PowerDef { id="PWR_06", name="Sky Sanctuary", element="WATER", effectDesc="Heal +10 HP after each Victory.", iconKey="ico_stat_hp", activeByDefault=false }
        };

        public static List<MapNodeDef> CreateDefaultMapNodes()
        {
            return new List<MapNodeDef>
            {
                new MapNodeDef { index=0, title="1. Bridge Outpost", subtitle="Cleared", nodeType="Combat", iconKey="ico_check", cleared=true, unlocked=true, isCurrent=false },
                new MapNodeDef { index=1, title="2. Crystal Shrine", subtitle="Power Reward", nodeType="Power", iconKey="ico_crystal", cleared=false, unlocked=true, isCurrent=true },
                new MapNodeDef { index=2, title="3. Sky Campfire", subtitle="Heal or Cut", nodeType="Camp", iconKey="ico_campfire", cleared=false, unlocked=false, isCurrent=false },
                new MapNodeDef { index=3, title="4. Spire Vanguard", subtitle="Elite Squad", nodeType="Elite", iconKey="ico_skull", cleared=false, unlocked=false, isCurrent=false },
                new MapNodeDef { index=4, title="5. ENV_TOWER Boss", subtitle="Final Ascent", nodeType="Boss", iconKey="ico_tower", cleared=false, unlocked=false, isCurrent=false }
            };
        }

        public static List<EnemyDef> CreateBattleEnemies()
        {
            return new List<EnemyDef>
            {
                new EnemyDef { id="ENM_GOLEM", name="Rune Golem", role="Tank", maxHp=68, portraitKey="enemy_golem",
                    tint=UIPalette.ElemEarth, intentDamages=new[]{8, 12, 0}, intentBlocks=new[]{6, 0, 14} },
                new EnemyDef { id="ENM_KNIGHT", name="Shadow Knight", role="Boss", maxHp=86, portraitKey="enemy_knight",
                    tint=UIPalette.ElemVoid, intentDamages=new[]{11, 15, 9}, intentBlocks=new[]{0, 8, 6} },
                new EnemyDef { id="ENM_WISP", name="Void Wisp", role="Caster", maxHp=52, portraitKey="enemy_wisp",
                    tint=UIPalette.DangerRed, intentDamages=new[]{9, 7, 13}, intentBlocks=new[]{0, 8, 0} }
            };
        }
    }
}
