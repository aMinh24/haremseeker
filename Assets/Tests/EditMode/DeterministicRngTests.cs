using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class DeterministicRngTests
    {
        [Test]
        public void IdenticalSeed_ProducesIdenticalSequencesAndDeckShuffles()
        {
            const uint seed = 20261220U;
            var rngA = new DeterministicRng(seed);
            var rngB = new DeterministicRng(seed);

            for (int i = 0; i < 64; i++)
            {
                Assert.That(rngA.NextUInt64(), Is.EqualTo(rngB.NextUInt64()));
                Assert.That(rngA.Range(-50, 50), Is.EqualTo(rngB.Range(-50, 50)));
                Assert.That(rngA.NextFloat(), Is.EqualTo(rngB.NextFloat()));
            }

            List<string> deckA = CardCatalog.DefaultCards.Select(c => c.CardId).ToList();
            List<string> deckB = CardCatalog.DefaultCards.Select(c => c.CardId).ToList();

            rngA.Shuffle(deckA);
            rngB.Shuffle(deckB);

            CollectionAssert.AreEqual(deckA, deckB);
            CollectionAssert.AreEquivalent(CardCatalog.DefaultCards.Select(c => c.CardId), deckA);
        }

        [Test]
        public void DistinctSeeds_ProduceDifferentSequencesAndShuffles()
        {
            var rngZero = new DeterministicRng(0U);
            var rngOne = new DeterministicRng(1U);
            var rngCustom = new DeterministicRng(987654321U);

            var seqZero = Enumerable.Range(0, 16).Select(_ => rngZero.NextUInt64()).ToArray();
            var seqOne = Enumerable.Range(0, 16).Select(_ => rngOne.NextUInt64()).ToArray();
            var seqCustom = Enumerable.Range(0, 16).Select(_ => rngCustom.NextUInt64()).ToArray();

            CollectionAssert.AreNotEqual(seqZero, seqOne);
            CollectionAssert.AreNotEqual(seqOne, seqCustom);
            CollectionAssert.AreNotEqual(seqZero, seqCustom);

            List<string> deckOne = CardCatalog.DefaultCards.Select(c => c.CardId).ToList();
            List<string> deckCustom = CardCatalog.DefaultCards.Select(c => c.CardId).ToList();
            rngOne.Shuffle(deckOne);
            rngCustom.Shuffle(deckCustom);

            CollectionAssert.AreNotEqual(deckOne, deckCustom);
        }

        [Test]
        public void Range_AlwaysStaysWithinInclusiveMinAndExclusiveMax()
        {
            var rng = new DeterministicRng(1337);
            for (int i = 0; i < 500; i++)
            {
                int val = rng.Range(-3, 7);
                Assert.That(val, Is.GreaterThanOrEqualTo(-3));
                Assert.That(val, Is.LessThan(7));
            }
        }
    }
}
