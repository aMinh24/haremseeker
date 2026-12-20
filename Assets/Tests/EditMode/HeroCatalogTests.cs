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
            AssertHero("HERO_01", "Aurelia", "Vanguard", ElementType.Earth);
            AssertHero("HERO_02", "Kaira", "Breaker", ElementType.Earth);
            AssertHero("HERO_03", "Ignis", "Pyromancer", ElementType.Fire);
            AssertHero("HERO_04", "Nereia", "Tideweaver", ElementType.Water);
            AssertHero("HERO_05", "Sylpha", "Duelist", ElementType.Wind);
            AssertHero("HERO_06", "Vespera", "Hexblade", ElementType.Fire);
        }

        private static void AssertHero(string id, string expectedName, string expectedRole, ElementType expectedElement)
        {
            HeroDefinition hero = HeroCatalog.GetById(id);
            Assert.That(hero.Name, Is.EqualTo(expectedName));
            Assert.That(hero.Role, Is.EqualTo(expectedRole));
            Assert.That(hero.Element, Is.EqualTo(expectedElement));
        }
    }
}
