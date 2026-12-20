using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Static catalog of the 6 Demo Heroines (HERO_01..HERO_06), aligned with DEMO-01 §4.
    /// </summary>
    public static class HeroCatalog
    {
        public static readonly HeroDefinition Aurelia = new HeroDefinition(
            id: "HERO_01",
            name: "Aurelia",
            role: "Vanguard",
            element: ElementType.Earth,
            stars: 3,
            maxHp: 140,
            atk: 24,
            spd: 18,
            eql: 12,
            startingBlock: 32,
            defaultAction: ActionType.Protector,
            attackType: AttackType.Single,
            passiveSkill: new HeroSkillDefinition(
                "SK_HERO_01_PASSIVE",
                "Bastion Counter",
                "Battle start: gain Cover. When hit by an attack, gain +6 Block and counter-attack for 60% ATK.",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Single,
                blockAmount: 6,
                statusId: "STATUS_COVER",
                statusTurns: 2,
                statusValue: 1,
                secondaryParam: 60),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_01_STAR",
                "Bastion Taunt",
                "Deal 24 single-target Earth DMG and gain Taunt.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 24,
                statusId: "STATUS_TAUNT",
                statusTurns: 1,
                statusValue: 1),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_01_SUN",
                "Citadel Sanctuary",
                "Heal 25% MaxHP and grant +30 Block.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Ally,
                AttackType.Single,
                blockAmount: 30,
                healPercentMaxHp: 25),
            lore: "Iron-willed paladin guarding the shattered sky bridges.");

        public static readonly HeroDefinition Kaira = new HeroDefinition(
            id: "HERO_02",
            name: "Kaira",
            role: "Breaker",
            element: ElementType.Earth,
            stars: 2,
            maxHp: 116,
            atk: 32,
            spd: 24,
            eql: 10,
            startingBlock: 16,
            defaultAction: ActionType.BasicAtk,
            attackType: AttackType.Single,
            passiveSkill: new HeroSkillDefinition(
                "SK_HERO_02_PASSIVE",
                "Fault Step",
                "Turn start: upgrade 1 adjacent Lv1 tile to Lv2, or transform 1 adjacent neutral empty tile to Earth Lv1.",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Single),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_02_STAR",
                "Terra Bloom",
                "Transform up to 2 empty adjacent tiles into Earth Lv1 and apply Regen.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Ally,
                AttackType.Single,
                statusId: "STATUS_REGEN",
                statusTurns: 2,
                statusValue: 5,
                secondaryParam: 2),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_02_SUN",
                "Tectonic Crush",
                "Deal 28 single-target Earth DMG plus +10 DMG per adjacent Earth tile.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 28,
                secondaryParam: 10),
            lore: "Wanders floating quarries hunting ancient rune golems.");

        public static readonly HeroDefinition Ignis = new HeroDefinition(
            id: "HERO_03",
            name: "Ignis",
            role: "Pyromancer",
            element: ElementType.Fire,
            stars: 3,
            maxHp: 98,
            atk: 40,
            spd: 26,
            eql: 12,
            startingBlock: 10,
            defaultAction: ActionType.BasicAtk,
            attackType: AttackType.Single,
            passiveSkill: new HeroSkillDefinition(
                "SK_HERO_03_PASSIVE",
                "Ember Exploit",
                "Deal +15% DMG per active debuff on the target.",
                HeroSkillKind.Passive,
                CombatTargetSide.Enemy,
                AttackType.Single,
                secondaryParam: 15),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_03_STAR",
                "Solar Lance",
                "Deal 24 single-target Fire DMG and apply Poison.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 24,
                statusId: "STATUS_POISON",
                statusTurns: 2,
                statusValue: 3),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_03_SUN",
                "Cinder Ruin",
                "Deal 32 Fire DMG (+16 if Poisoned, +10 per active debuff), prioritizing Poisoned/debuffed foes.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 32,
                secondaryParam: 16),
            lore: "Carries a dying star inside her brass sky-staff.");

        public static readonly HeroDefinition Nereia = new HeroDefinition(
            id: "HERO_04",
            name: "Nereia",
            role: "Tideweaver",
            element: ElementType.Water,
            stars: 2,
            maxHp: 112,
            atk: 22,
            spd: 28,
            eql: 10,
            startingBlock: 22,
            defaultAction: ActionType.Heal,
            attackType: AttackType.Single,
            passiveSkill: new HeroSkillDefinition(
                "SK_HERO_04_PASSIVE",
                "Mist Veil",
                "Each turn, heal self and living allies on adjacent hexes for +6 HP.",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Aoe,
                healAmount: 6),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_04_STAR",
                "Spring Tide",
                "Heal lowest-%HP living ally for +28 HP and apply Regen.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Ally,
                AttackType.Single,
                healAmount: 28,
                statusId: "STATUS_REGEN",
                statusTurns: 2,
                statusValue: 5),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_04_SUN",
                "Tide Summon",
                "Summon a Water SubUnit onto an adjacent empty ally hex.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Ally,
                AttackType.Single),
            lore: "Oracle of the cloud seas who bends rain into glass shields.");

        public static readonly HeroDefinition WaterSubUnit = new HeroDefinition(
            id: "SUB_HERO_04",
            name: "Tide Spirit",
            role: "SubUnit",
            element: ElementType.Water,
            stars: 1,
            maxHp: 36,
            atk: 14,
            spd: 24,
            eql: 0,
            startingBlock: 6,
            defaultAction: ActionType.BasicAtk,
            attackType: AttackType.Single,
            passiveSkill: null,
            starSkill: null,
            sunSkill: null,
            lore: "Water spirit summoned by Nereia.");

        public static readonly HeroDefinition Sylpha = new HeroDefinition(
            id: "HERO_05",
            name: "Sylpha",
            role: "Duelist",
            element: ElementType.Wind,
            stars: 3,
            maxHp: 104,
            atk: 36,
            spd: 34,
            eql: 12,
            startingBlock: 14,
            defaultAction: ActionType.BasicAtk,
            attackType: AttackType.Aoe,
            passiveSkill: new HeroSkillDefinition(
                "SK_HERO_05_PASSIVE",
                "Gale Tempo",
                "Battle start: gain Haste. When landing Critical damage, grant self Warcry (+6 ATK).",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Single,
                statusId: "STATUS_HASTE",
                statusTurns: 2,
                statusValue: 30,
                secondaryParam: 6),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_05_STAR",
                "Zephyr Cleave",
                "AoE strike hitting primary target and adjacent enemies, scaling with SPD (8 + 50% SPD).",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Aoe,
                baseDamage: 8,
                secondaryParam: 50),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_05_SUN",
                "Skyline Waltz",
                "Gain Critical and deal 2 consecutive AoE Wind hits (18 DMG each).",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Aoe,
                baseDamage: 18,
                statusId: "STATUS_CRITICAL",
                statusTurns: 1,
                statusValue: 100,
                hitCount: 2),
            lore: "Swift courier racing stormfronts across the upper spire.");

        public static readonly HeroDefinition Vespera = new HeroDefinition(
            id: "HERO_06",
            name: "Vespera",
            role: "Hexblade",
            element: ElementType.Fire,
            stars: 3,
            maxHp: 106,
            atk: 38,
            spd: 30,
            eql: 12,
            startingBlock: 12,
            defaultAction: ActionType.BasicAtk,
            attackType: AttackType.Single,
            passiveSkill: new HeroSkillDefinition(
                "SK_HERO_06_PASSIVE",
                "Hex Strike",
                "Default basic attack has a 50% chance to inflict Slow or Weak.",
                HeroSkillKind.Passive,
                CombatTargetSide.Enemy,
                AttackType.Single,
                statusId: "STATUS_SLOW",
                statusTurns: 2,
                secondaryParam: 50),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_06_STAR",
                "Stupefy Hex",
                "Inflict Daze (skip turn) on 1 enemy target.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 0,
                statusId: "STATUS_DAZE",
                statusTurns: 1,
                statusValue: 1),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_06_SUN",
                "Eclipse Fang",
                "Deal 42 heavy Fire DMG (1.5x vs controlled foes), prioritizing Dazed/Slowed/Weakened enemies.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 42,
                secondaryParam: 150),
            lore: "Former royal blade sworn to shatter the Void Tower.");

        private static readonly HeroDefinition[] _all =
        {
            Aurelia,
            Kaira,
            Ignis,
            Nereia,
            Sylpha,
            Vespera
        };

        private static readonly Dictionary<string, HeroDefinition> _byId = BuildById();

        public static IReadOnlyList<HeroDefinition> All => _all;
        public static IReadOnlyDictionary<string, HeroDefinition> ById => _byId;

        public static bool TryGetById(string heroId, out HeroDefinition hero)
        {
            if (string.IsNullOrEmpty(heroId))
            {
                hero = null;
                return false;
            }
            return _byId.TryGetValue(heroId, out hero);
        }

        public static HeroDefinition GetById(string heroId)
        {
            if (!TryGetById(heroId, out HeroDefinition hero))
            {
                throw new KeyNotFoundException($"Unknown hero id '{heroId}'.");
            }
            return hero;
        }

        private static Dictionary<string, HeroDefinition> BuildById()
        {
            var dict = new Dictionary<string, HeroDefinition>(_all.Length, StringComparer.Ordinal);
            for (int i = 0; i < _all.Length; i++)
            {
                dict.Add(_all[i].Id, _all[i]);
            }
            return dict;
        }
    }
}
