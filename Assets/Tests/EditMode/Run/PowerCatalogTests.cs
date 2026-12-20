using System.Collections.Generic;
using System.Linq;
using Game.Core.Run;
using NUnit.Framework;

namespace Game.Core.Tests.Run
{
    [TestFixture]
    public sealed class PowerCatalogTests
    {
        [Test]
        public void PowerCatalog_ContainsAll6Demo01PowersWithDistinctIdsAndMetadata()
        {
            IReadOnlyList<PowerDefinition> powers = PowerCatalog.All;

            Assert.That(powers.Count, Is.EqualTo(6));
            Assert.That(powers.Select(p => p.PowerId).Distinct().Count(), Is.EqualTo(6));

            string[] expectedIds =
            {
                "PWR_TERRA_GUARD",
                "PWR_VENOM_SPARK",
                "PWR_QUICK_DRAW",
                "PWR_DIAL_ECHO",
                "PWR_FIRST_SHIELD",
                "PWR_TOWER_SYNC"
            };

            foreach (string expectedId in expectedIds)
            {
                Assert.That(PowerCatalog.TryGetById(expectedId, out PowerDefinition power), Is.True, expectedId);
                Assert.That(power, Is.Not.Null);
                Assert.That(power.Name, Is.Not.Empty);
                Assert.That(power.DisplayKey, Is.Not.Empty);
                Assert.That(power.TriggerCondition, Is.Not.Empty);
                Assert.That(power.EffectSummary, Is.Not.Empty);
                Assert.That(power.ParamValue, Is.GreaterThan(0));
                Assert.That(PowerCatalog.GetById(expectedId), Is.SameAs(power));
            }

            Assert.That(PowerCatalog.TerraGuard.Trigger, Is.EqualTo(PowerTriggerType.OnTerrainChanged));
            Assert.That(PowerCatalog.VenomSpark.Trigger, Is.EqualTo(PowerTriggerType.OnStatusApplied));
            Assert.That(PowerCatalog.QuickDraw.Trigger, Is.EqualTo(PowerTriggerType.OnTurnStart));
            Assert.That(PowerCatalog.DialEcho.Trigger, Is.EqualTo(PowerTriggerType.OnUnitCardPlayed));
            Assert.That(PowerCatalog.FirstShield.Trigger, Is.EqualTo(PowerTriggerType.OnBattleStart));
            Assert.That(PowerCatalog.TowerSync.Trigger, Is.EqualTo(PowerTriggerType.OnEnvTowerTriggered));
        }

        [Test]
        public void PowerCatalog_LookupMissingId_ReturnsFalseOrThrows()
        {
            Assert.That(PowerCatalog.TryGetById(null, out PowerDefinition nullPower), Is.False);
            Assert.That(nullPower, Is.Null);
            Assert.That(PowerCatalog.TryGetById("PWR_NON_EXISTENT", out PowerDefinition missing), Is.False);
            Assert.That(missing, Is.Null);
            Assert.Throws<KeyNotFoundException>(() => PowerCatalog.GetById("PWR_NON_EXISTENT"));
        }
    }
}
