using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Static catalog of the 6 Demo Heroines (HERO_01..HERO_06), aligned with DemoUIDataCatalog and DEMO-01.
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
                "Bastion Oath",
                "Start battle with +8 Block on Earth tiles.",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Single,
                blockAmount: 8),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_01_STAR",
                "Amber Aegis",
                "Grant +14 Block to front-row allies.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Ally,
                AttackType.Aoe,
                blockAmount: 14,
                statusId: "STATUS_TAUNT",
                statusTurns: 1),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_01_SUN",
                "Citadel Slam",
                "Deal 32 DMG scaling with current Block.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 32),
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
                "+15% DMG when Resonance Chain >= 2.",
                HeroSkillKind.Passive,
                CombatTargetSide.Enemy,
                AttackType.Single),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_02_STAR",
                "Quake Fang",
                "Deal 18 DMG and crack 6 enemy Block.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 18),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_02_SUN",
                "Stone Tempest",
                "Strike all enemies for 22 Earth DMG.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Aoe,
                baseDamage: 22),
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
                "Cinder Echo",
                "Fire tiles burn attackers for 5 DMG.",
                HeroSkillKind.Passive,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 5),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_03_STAR",
                "Solar Lance",
                "Deal 24 Fire DMG and apply Burn.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 24,
                statusId: "STATUS_POISON",
                statusTurns: 2),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_03_SUN",
                "Phoenix Nova",
                "Deal 34 AoE Fire DMG to all foes.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Aoe,
                baseDamage: 34),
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
                "Heal lowest ally +6 HP each Turn End.",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Single,
                healAmount: 6),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_04_STAR",
                "Spring Tide",
                "Heal team +12 HP and cleanse 1 debuff.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Ally,
                AttackType.Aoe,
                healAmount: 12,
                statusId: "STATUS_REGEN",
                statusTurns: 2),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_04_SUN",
                "Abyss Mirror",
                "Grant +10 Block and reflect 12 DMG.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Ally,
                AttackType.Single,
                blockAmount: 10,
                statusId: "STATUS_REFLECT",
                statusTurns: 1),
            lore: "Oracle of the cloud seas who bends rain into glass shields.");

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
                "First 0-cost card draws +1 card.",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Single,
                statusId: "STATUS_HASTE",
                statusTurns: 1),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_05_STAR",
                "Twin Zephyr",
                "Strike twice for 12 Wind DMG.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Aoe,
                baseDamage: 12),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_05_SUN",
                "Skyline Waltz",
                "Deal 28 DMG and gain +1 Energy.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Aoe,
                baseDamage: 28,
                statusId: "STATUS_CRITICAL",
                statusTurns: 1),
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
                "Ember Pact",
                "Gain +4 ATK whenever a card reshuffles.",
                HeroSkillKind.Passive,
                CombatTargetSide.Ally,
                AttackType.Single,
                statusId: "STATUS_WARCRY",
                statusTurns: 1),
            starSkill: new HeroSkillDefinition(
                "SK_HERO_06_STAR",
                "Crimson Edge",
                "Deal 22 DMG and siphon +6 HP.",
                HeroSkillKind.StarSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 22,
                healAmount: 6,
                statusId: "STATUS_DAZE",
                statusTurns: 1),
            sunSkill: new HeroSkillDefinition(
                "SK_HERO_06_SUN",
                "Eclipse Fang",
                "Execute for 42 DMG on weakened foes.",
                HeroSkillKind.SunSkill,
                CombatTargetSide.Enemy,
                AttackType.Single,
                baseDamage: 42),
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
