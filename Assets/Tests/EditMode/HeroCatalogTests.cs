using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class HeroCatalogTests
    {
        [Test]
        public void All_Contains6DistinctHeroes_Hero01ThroughHero06_WithValidStatsAndSkills()
        {
            IReadOnlyList<HeroDefinition> heroes = HeroCatalog.All;

            Assert.That(heroes.Count, Is.EqualTo(6));
            Assert.That(heroes.Select(h => h.Id).Distinct().Count(), Is.EqualTo(6));

            var skillIds = new HashSet<string>();
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroDefinition hero = heroes[i];
                string expectedId = $"HERO_{(i + 1):D2}";
                Assert.That(hero.Id, Is.EqualTo(expectedId));
                Assert.That(string.IsNullOrWhiteSpace(hero.Name), Is.False);
                Assert.That(string.IsNullOrWhiteSpace(hero.Role), Is.False);
                Assert.That(hero.Element, Is.Not.EqualTo(ElementType.None));
                Assert.That(hero.Stars, Is.InRange(1, 3));
                Assert.That(hero.MaxHp, Is.GreaterThan(0));
                Assert.That(hero.Atk, Is.GreaterThan(0));
                Assert.That(hero.Spd, Is.GreaterThan(0));
                Assert.That(hero.Eql, Is.GreaterThan(0));
                Assert.That(hero.StartingBlock, Is.GreaterThanOrEqualTo(0));

                Assert.That(hero.PassiveSkill, Is.Not.Null);
                Assert.That(hero.PassiveSkill.Kind, Is.EqualTo(HeroSkillKind.Passive));
                Assert.That(skillIds.Add(hero.PassiveSkill.SkillId), Is.True);

                Assert.That(hero.StarSkill, Is.Not.Null);
                Assert.That(hero.StarSkill.Kind, Is.EqualTo(HeroSkillKind.StarSkill));
                Assert.That(skillIds.Add(hero.StarSkill.SkillId), Is.True);

                Assert.That(hero.SunSkill, Is.Not.Null);
                Assert.That(hero.SunSkill.Kind, Is.EqualTo(HeroSkillKind.SunSkill));
                Assert.That(skillIds.Add(hero.SunSkill.SkillId), Is.True);
            }
        }

        [Test]
        public void HeroIdentityAndElementMapping_MatchesDemoCatalogAndSpec()
        {
            AssertHero("HERO_01", "Aurelia", "Vanguard", ElementType.Earth, ActionType.Protector, AttackType.Single);
            AssertHero("HERO_02", "Kaira", "Breaker", ElementType.Earth, ActionType.BasicAtk, AttackType.Single);
            AssertHero("HERO_03", "Ignis", "Pyromancer", ElementType.Fire, ActionType.BasicAtk, AttackType.Single);
            AssertHero("HERO_04", "Nereia", "Tideweaver", ElementType.Water, ActionType.Heal, AttackType.Single);
            AssertHero("HERO_05", "Sylpha", "Duelist", ElementType.Wind, ActionType.BasicAtk, AttackType.Aoe);
            AssertHero("HERO_06", "Vespera", "Hexblade", ElementType.Fire, ActionType.BasicAtk, AttackType.Single);
        }

        [Test]
        public void All18HeroSkills_And_WaterSubUnit_MatchDemo01Section4Definitions()
        {
            // HERO_01 Aurelia
            HeroDefinition h1 = HeroCatalog.GetById("HERO_01");
            AssertSkill(h1.PassiveSkill, "SK_HERO_01_PASSIVE", HeroSkillKind.Passive, CombatTargetSide.Ally, AttackType.Single, statusId: "STATUS_COVER");
            AssertSkill(h1.StarSkill, "SK_HERO_01_STAR", HeroSkillKind.StarSkill, CombatTargetSide.Enemy, AttackType.Single, statusId: "STATUS_TAUNT", minBaseDamage: 1);
            AssertSkill(h1.SunSkill, "SK_HERO_01_SUN", HeroSkillKind.SunSkill, CombatTargetSide.Ally, AttackType.Single, minBlock: 20, minHealPercent: 1);

            // HERO_02 Kaira
            HeroDefinition h2 = HeroCatalog.GetById("HERO_02");
            AssertSkill(h2.PassiveSkill, "SK_HERO_02_PASSIVE", HeroSkillKind.Passive, CombatTargetSide.Ally, AttackType.Single);
            AssertSkill(h2.StarSkill, "SK_HERO_02_STAR", HeroSkillKind.StarSkill, CombatTargetSide.Ally, AttackType.Single, statusId: "STATUS_REGEN");
            AssertSkill(h2.SunSkill, "SK_HERO_02_SUN", HeroSkillKind.SunSkill, CombatTargetSide.Enemy, AttackType.Single, minBaseDamage: 1);

            // HERO_03 Ignis
            HeroDefinition h3 = HeroCatalog.GetById("HERO_03");
            AssertSkill(h3.PassiveSkill, "SK_HERO_03_PASSIVE", HeroSkillKind.Passive, CombatTargetSide.Enemy, AttackType.Single);
            AssertSkill(h3.StarSkill, "SK_HERO_03_STAR", HeroSkillKind.StarSkill, CombatTargetSide.Enemy, AttackType.Single, statusId: "STATUS_POISON", minBaseDamage: 1);
            AssertSkill(h3.SunSkill, "SK_HERO_03_SUN", HeroSkillKind.SunSkill, CombatTargetSide.Enemy, AttackType.Single, minBaseDamage: 1);

            // HERO_04 Nereia + WaterSubUnit
            HeroDefinition h4 = HeroCatalog.GetById("HERO_04");
            AssertSkill(h4.PassiveSkill, "SK_HERO_04_PASSIVE", HeroSkillKind.Passive, CombatTargetSide.Ally, AttackType.Aoe, minHeal: 1);
            AssertSkill(h4.StarSkill, "SK_HERO_04_STAR", HeroSkillKind.StarSkill, CombatTargetSide.Ally, AttackType.Single, statusId: "STATUS_REGEN", minHeal: 1);
            AssertSkill(h4.SunSkill, "SK_HERO_04_SUN", HeroSkillKind.SunSkill, CombatTargetSide.Ally, AttackType.Single);
            Assert.That(HeroCatalog.WaterSubUnit, Is.Not.Null);
            Assert.That(HeroCatalog.WaterSubUnit.Id, Is.EqualTo("SUB_HERO_04"));
            Assert.That(HeroCatalog.WaterSubUnit.Element, Is.EqualTo(ElementType.Water));
            Assert.That(HeroCatalog.ById.ContainsKey(HeroCatalog.WaterSubUnit.Id), Is.False);

            // HERO_05 Sylpha
            HeroDefinition h5 = HeroCatalog.GetById("HERO_05");
            AssertSkill(h5.PassiveSkill, "SK_HERO_05_PASSIVE", HeroSkillKind.Passive, CombatTargetSide.Ally, AttackType.Single, statusId: "STATUS_HASTE");
            AssertSkill(h5.StarSkill, "SK_HERO_05_STAR", HeroSkillKind.StarSkill, CombatTargetSide.Enemy, AttackType.Aoe, minBaseDamage: 1);
            AssertSkill(h5.SunSkill, "SK_HERO_05_SUN", HeroSkillKind.SunSkill, CombatTargetSide.Enemy, AttackType.Aoe, statusId: "STATUS_CRITICAL", minBaseDamage: 1, minHitCount: 2);

            // HERO_06 Vespera
            HeroDefinition h6 = HeroCatalog.GetById("HERO_06");
            AssertSkill(h6.PassiveSkill, "SK_HERO_06_PASSIVE", HeroSkillKind.Passive, CombatTargetSide.Enemy, AttackType.Single);
            AssertSkill(h6.StarSkill, "SK_HERO_06_STAR", HeroSkillKind.StarSkill, CombatTargetSide.Enemy, AttackType.Single, statusId: "STATUS_DAZE");
            AssertSkill(h6.SunSkill, "SK_HERO_06_SUN", HeroSkillKind.SunSkill, CombatTargetSide.Enemy, AttackType.Single, minBaseDamage: 1);
        }

        private static void AssertHero(
            string id,
            string expectedName,
            string expectedRole,
            ElementType expectedElement,
            ActionType expectedDefaultAction,
            AttackType expectedAttackType)
        {
            HeroDefinition hero = HeroCatalog.GetById(id);
            Assert.That(hero.Name, Is.EqualTo(expectedName));
            Assert.That(hero.Role, Is.EqualTo(expectedRole));
            Assert.That(hero.Element, Is.EqualTo(expectedElement));
            Assert.That(hero.DefaultAction, Is.EqualTo(expectedDefaultAction));
            Assert.That(hero.AttackType, Is.EqualTo(expectedAttackType));
        }

        private static void AssertSkill(
            HeroSkillDefinition skill,
            string expectedId,
            HeroSkillKind expectedKind,
            CombatTargetSide expectedSide,
            AttackType expectedAttackType,
            string statusId = null,
            int minBaseDamage = 0,
            int minBlock = 0,
            int minHeal = 0,
            int minHealPercent = 0,
            int minHitCount = 1)
        {
            Assert.That(skill, Is.Not.Null);
            Assert.That(skill.SkillId, Is.EqualTo(expectedId));
            Assert.That(skill.Kind, Is.EqualTo(expectedKind));
            Assert.That(skill.TargetSide, Is.EqualTo(expectedSide));
            Assert.That(skill.AttackType, Is.EqualTo(expectedAttackType));
            Assert.That(string.IsNullOrWhiteSpace(skill.Name), Is.False);
            Assert.That(string.IsNullOrWhiteSpace(skill.Description), Is.False);
            if (!string.IsNullOrEmpty(statusId))
            {
                Assert.That(skill.StatusId, Is.EqualTo(statusId));
            }
            Assert.That(skill.BaseDamage, Is.GreaterThanOrEqualTo(minBaseDamage));
            Assert.That(skill.BlockAmount, Is.GreaterThanOrEqualTo(minBlock));
            Assert.That(skill.HealAmount, Is.GreaterThanOrEqualTo(minHeal));
            Assert.That(skill.HealPercentMaxHp, Is.GreaterThanOrEqualTo(minHealPercent));
            Assert.That(skill.HitCount, Is.GreaterThanOrEqualTo(minHitCount));
        }
    }
}
