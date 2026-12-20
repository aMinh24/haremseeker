using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class CardCatalogTests
    {
        [Test]
        public void Halves_Contain12DistinctUnitHalvesAnd12DistinctTerrainHalves()
        {
            IReadOnlyList<UnitHalfDefinition> unitHalves = CardCatalog.UnitHalves;
            IReadOnlyList<TerrainHalfDefinition> terrainHalves = CardCatalog.TerrainHalves;

            Assert.That(unitHalves.Count, Is.EqualTo(12));
            Assert.That(terrainHalves.Count, Is.EqualTo(12));
            Assert.That(unitHalves.Select(u => u.HalfId).Distinct().Count(), Is.EqualTo(12));
            Assert.That(terrainHalves.Select(t => t.HalfId).Distinct().Count(), Is.EqualTo(12));

            for (int i = 0; i < 12; i++)
            {
                UnitHalfDefinition uh = unitHalves[i];
                Assert.That(uh.HalfId, Is.EqualTo($"UH_{(i + 1):D2}"));
                Assert.That(uh.Star, Is.InRange(1, 3));
                Assert.That(uh.EnergyCost, Is.InRange(0, 2));
                Assert.That(uh.TargetMode == CardTargetMode.Ally || uh.TargetMode == CardTargetMode.Enemy, Is.True);

                TerrainHalfDefinition th = terrainHalves[i];
                Assert.That(th.HalfId, Is.EqualTo($"TH_{(i + 1):D2}"));
                Assert.That(th.Star, Is.InRange(1, 3));
                Assert.That(th.EnergyCost, Is.InRange(0, 2));
                Assert.That(th.TargetMode == CardTargetMode.Tile || th.TargetMode == CardTargetMode.EmptyTile, Is.True);
            }

            // Key DEMO-01 §5.1 & §5.2 flags
            Assert.That(CardCatalog.Uh05.TriggersStarSkill, Is.True);
            Assert.That(CardCatalog.Uh06.ActivationAttack, Is.True);
            Assert.That(CardCatalog.Uh06.ScalesWithAdjacentTerrain, Is.True);
            Assert.That(CardCatalog.Uh09.CleanseDebuffs, Is.True);
            Assert.That(CardCatalog.Uh10.TriggersDoubleAction, Is.True);
            Assert.That(CardCatalog.Uh11.TriggersSunSkill, Is.True);
            Assert.That(CardCatalog.Uh12.IsAoe, Is.True);

            Assert.That(CardCatalog.Th07.LocksCell, Is.True);
            Assert.That(CardCatalog.Th10.DisallowPlainCell, Is.True);
            Assert.That(CardCatalog.Th11.IsAoe, Is.True);
        }

        [Test]
        public void Default12Cards_MatchDiagonalPairs_Card01ThroughCard12()
        {
            IReadOnlyList<DualPurposeCardDefinition> defaults = CardCatalog.DefaultCards;

            Assert.That(defaults.Count, Is.EqualTo(12));
            for (int i = 0; i < 12; i++)
            {
                DualPurposeCardDefinition card = defaults[i];
                Assert.That(card.CardId, Is.EqualTo($"CARD_{(i + 1):D2}"));
                Assert.That(card.IsDefaultPair, Is.True);
                Assert.That(card.UnitHalf.HalfId, Is.EqualTo($"UH_{(i + 1):D2}"));
                Assert.That(card.TerrainHalf.HalfId, Is.EqualTo($"TH_{(i + 1):D2}"));
                Assert.That(card.CardLoad, Is.EqualTo(card.UnitHalf.Star + card.TerrainHalf.Star));
                Assert.That(card.Stars, Is.InRange(1, 3));
                Assert.That(card.EnergyCost, Is.InRange(0, 2));
            }
        }

        [Test]
        public void GetAll144Cards_ContainsAll144DistinctAndValidCombinations()
        {
            IReadOnlyList<DualPurposeCardDefinition> all144 = CardCatalog.GetAll144Cards();

            Assert.That(all144.Count, Is.EqualTo(144));
            Assert.That(all144.Select(c => c.CardId).Distinct().Count(), Is.EqualTo(144));
            Assert.That(all144.Select(c => c.PairKey).Distinct().Count(), Is.EqualTo(144));

            // All 12 default cards are present
            Assert.That(all144.Count(c => c.IsDefaultPair), Is.EqualTo(12));
            foreach (DualPurposeCardDefinition defCard in CardCatalog.DefaultCards)
            {
                Assert.That(all144.Any(c => c.CardId == defCard.CardId && c.PairKey == defCard.PairKey), Is.True);
            }

            // Arbitrary cross-pair factory produces valid card (e.g., UH_05 Star Dial + TH_06 BombTrap)
            DualPurposeCardDefinition crossCard = CardCatalog.CreatePairedCard("UH_05", "TH_06");
            Assert.That(crossCard.IsDefaultPair, Is.False);
            Assert.That(crossCard.UnitHalf.HalfId, Is.EqualTo("UH_05"));
            Assert.That(crossCard.TerrainHalf.HalfId, Is.EqualTo("TH_06"));
            Assert.That(crossCard.Stars, Is.EqualTo(2));
            Assert.That(crossCard.CardLoad, Is.EqualTo(4));
            Assert.That(all144.Any(c => c.PairKey == crossCard.PairKey), Is.True);
        }
    }
}
