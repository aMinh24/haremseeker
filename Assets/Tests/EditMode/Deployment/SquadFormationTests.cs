using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Run;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class SquadFormationTests
    {
        [Test]
        public void CanonicalAllySlots_MatchesHexBoardDemo20AllyCoordsIn3232Order()
        {
            IReadOnlyList<HexCoord> boardAllyCoords = HexBoard.CreateDemo20Board().GetAllAllyCoords();

            Assert.That(SquadFormation.AllySlotCount, Is.EqualTo(10));
            Assert.That(SquadFormation.RequiredHeroCount, Is.EqualTo(3));
            Assert.That(SquadFormation.CanonicalAllySlots.Count, Is.EqualTo(boardAllyCoords.Count));

            var expected = new[]
            {
                new HexCoord(-1, 1), new HexCoord(-1, 0), new HexCoord(-1, -1),
                new HexCoord(-2, 0), new HexCoord(-2, -1),
                new HexCoord(-3, 1), new HexCoord(-3, 0), new HexCoord(-3, -1),
                new HexCoord(-4, 0), new HexCoord(-4, -1)
            };

            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(SquadFormation.CanonicalAllySlots[i], Is.EqualTo(expected[i]));
                Assert.That(boardAllyCoords[i], Is.EqualTo(expected[i]));
                Assert.That(SquadFormation.GetSlotIndex(expected[i]), Is.EqualTo(i));
                Assert.That(SquadFormation.GetCoordForSlot(i), Is.EqualTo(expected[i]));
            }

            Assert.That(SquadFormation.GetSlotIndex(new HexCoord(1, 0)), Is.EqualTo(-1));
            Assert.That(SquadFormation.GetSlotIndex(new HexCoord(-5, 0)), Is.EqualTo(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SquadFormation.GetCoordForSlot(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SquadFormation.GetCoordForSlot(10));
        }

        [Test]
        public void Presets_PassValidation_AndPresetAMatchesBattleConfigDefault()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();
            DeploymentSlot[] presetB = SquadFormation.CreatePresetB();
            DeploymentSlot[] defaultSlots = BattleConfig.CreateDefaultAllySlots();

            Assert.That(SquadFormation.IsValidFormation(presetA), Is.True);
            Assert.That(SquadFormation.IsValidFormation(presetB), Is.True);

            Assert.That(presetA.Length, Is.EqualTo(defaultSlots.Length));
            for (int i = 0; i < defaultSlots.Length; i++)
            {
                Assert.That(presetA[i].HeroId, Is.EqualTo(defaultSlots[i].HeroId));
                Assert.That(presetA[i].Coord, Is.EqualTo(defaultSlots[i].Coord));
            }

            Assert.That(presetB[0].HeroId, Is.EqualTo("HERO_02"));
            Assert.That(presetB[0].Coord, Is.EqualTo(new HexCoord(-1, 0)));
            Assert.That(presetB[1].HeroId, Is.EqualTo("HERO_04"));
            Assert.That(presetB[1].Coord, Is.EqualTo(new HexCoord(-2, -1)));
            Assert.That(presetB[2].HeroId, Is.EqualTo("HERO_06"));
            Assert.That(presetB[2].Coord, Is.EqualTo(new HexCoord(-3, 0)));
        }

        [Test]
        public void NormalizeOrDefault_ReturnsDefensiveCopyOrFallsBackToPresetA()
        {
            DeploymentSlot[] presetB = SquadFormation.CreatePresetB();
            DeploymentSlot[] copy = SquadFormation.NormalizeOrDefault(presetB);

            Assert.That(copy, Is.Not.SameAs(presetB));
            Assert.That(copy, Is.EqualTo(presetB));

            copy[0] = new DeploymentSlot("HERO_01", new HexCoord(-4, 0));
            Assert.That(presetB[0].HeroId, Is.EqualTo("HERO_02"));

            DeploymentSlot[] fallbackFromNull = SquadFormation.NormalizeOrDefault(null);
            Assert.That(fallbackFromNull, Is.EqualTo(SquadFormation.CreatePresetA()));

            var invalid = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(1, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-2, -1)),
                new DeploymentSlot("HERO_05", new HexCoord(-3, 0))
            };
            Assert.That(SquadFormation.IsValidFormation(invalid), Is.False);
            Assert.That(SquadFormation.NormalizeOrDefault(invalid), Is.EqualTo(SquadFormation.CreatePresetA()));
        }

        [Test]
        public void AssignHeroToSlot_MoveDeployedHeroToEmptyHex_MovesOnlyTargetHero()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();
            int emptyBackSlot = SquadFormation.GetSlotIndex(new HexCoord(-4, -1)); // 9

            DeploymentSlot[] updated = SquadFormation.AssignHeroToSlot(presetA, "HERO_01", emptyBackSlot);

            Assert.That(SquadFormation.IsValidFormation(updated), Is.True);
            Assert.That(updated[0], Is.EqualTo(new DeploymentSlot("HERO_01", new HexCoord(-4, -1))));
            Assert.That(updated[1], Is.EqualTo(new DeploymentSlot("HERO_03", new HexCoord(-2, -1))));
            Assert.That(updated[2], Is.EqualTo(new DeploymentSlot("HERO_05", new HexCoord(-3, 0))));
            Assert.That(presetA[0].Coord, Is.EqualTo(new HexCoord(-1, 0)));
        }

        [Test]
        public void AssignHeroToSlot_DeployedHeroOntoOccupiedHex_SwapsCoordinates()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();
            int ignisSlot = SquadFormation.GetSlotIndex(new HexCoord(-2, -1)); // 4

            DeploymentSlot[] updated = SquadFormation.AssignHeroToSlot(presetA, "HERO_01", ignisSlot);

            Assert.That(SquadFormation.IsValidFormation(updated), Is.True);
            Assert.That(updated[0], Is.EqualTo(new DeploymentSlot("HERO_01", new HexCoord(-2, -1))));
            Assert.That(updated[1], Is.EqualTo(new DeploymentSlot("HERO_03", new HexCoord(-1, 0))));
            Assert.That(updated[2], Is.EqualTo(new DeploymentSlot("HERO_05", new HexCoord(-3, 0))));
        }

        [Test]
        public void AssignHeroToSlot_ReserveHeroOntoOccupiedHex_ReplacesOccupant()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();
            int sylphaSlot = SquadFormation.GetSlotIndex(new HexCoord(-3, 0)); // 6

            DeploymentSlot[] updated = SquadFormation.AssignHeroToSlot(presetA, "HERO_06", sylphaSlot);

            Assert.That(SquadFormation.IsValidFormation(updated), Is.True);
            Assert.That(updated[0], Is.EqualTo(new DeploymentSlot("HERO_01", new HexCoord(-1, 0))));
            Assert.That(updated[1], Is.EqualTo(new DeploymentSlot("HERO_03", new HexCoord(-2, -1))));
            Assert.That(updated[2], Is.EqualTo(new DeploymentSlot("HERO_06", new HexCoord(-3, 0))));
        }

        [Test]
        public void AssignHeroToSlot_ReserveHeroOntoEmptyHex_ReplacesOldestHero()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();
            int emptySlot = SquadFormation.GetSlotIndex(new HexCoord(-1, 1)); // 0

            DeploymentSlot[] updated = SquadFormation.AssignHeroToSlot(presetA, "HERO_04", emptySlot);

            Assert.That(SquadFormation.IsValidFormation(updated), Is.True);
            Assert.That(updated[0], Is.EqualTo(new DeploymentSlot("HERO_03", new HexCoord(-2, -1))));
            Assert.That(updated[1], Is.EqualTo(new DeploymentSlot("HERO_05", new HexCoord(-3, 0))));
            Assert.That(updated[2], Is.EqualTo(new DeploymentSlot("HERO_04", new HexCoord(-1, 1))));
        }

        [Test]
        public void AssignHeroToSlot_SameHeroOnSameHex_ReturnsUnchangedCopy()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();
            int aureliaSlot = SquadFormation.GetSlotIndex(new HexCoord(-1, 0)); // 1

            DeploymentSlot[] updated = SquadFormation.AssignHeroToSlot(presetA, "HERO_01", aureliaSlot);

            Assert.That(updated, Is.Not.SameAs(presetA));
            Assert.That(updated, Is.EqualTo(presetA));
        }

        [Test]
        public void AssignHeroToSlot_InvalidArgs_ThrowsExpectedExceptions()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();

            Assert.Throws<ArgumentOutOfRangeException>(() => SquadFormation.AssignHeroToSlot(presetA, "HERO_01", -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SquadFormation.AssignHeroToSlot(presetA, "HERO_01", 10));
            Assert.Throws<ArgumentException>(() => SquadFormation.AssignHeroToSlot(presetA, null, 0));
            Assert.Throws<ArgumentException>(() => SquadFormation.AssignHeroToSlot(presetA, "", 0));
            Assert.Throws<ArgumentException>(() => SquadFormation.AssignHeroToSlot(presetA, "HERO_99", 0));
            Assert.Throws<ArgumentException>(() => SquadFormation.AssignHeroToSlot(presetA, "SUB_HERO_04", 0));
        }

        [Test]
        public void SerializeAndTryDeserialize_RoundTripsPresetsAndCustomFormation()
        {
            DeploymentSlot[] presetA = SquadFormation.CreatePresetA();
            string rawA = SquadFormation.Serialize(presetA);
            Assert.That(rawA, Is.EqualTo("HERO_01@-1,0;HERO_03@-2,-1;HERO_05@-3,0"));
            Assert.That(SquadFormation.TryDeserialize(rawA, out DeploymentSlot[] parsedA), Is.True);
            Assert.That(parsedA, Is.EqualTo(presetA));

            DeploymentSlot[] presetB = SquadFormation.CreatePresetB();
            string rawB = SquadFormation.Serialize(presetB);
            Assert.That(SquadFormation.TryDeserialize(rawB, out DeploymentSlot[] parsedB), Is.True);
            Assert.That(parsedB, Is.EqualTo(presetB));

            DeploymentSlot[] custom = SquadFormation.AssignHeroToSlot(presetA, "HERO_06", 0);
            custom = SquadFormation.AssignHeroToSlot(custom, "HERO_02", 8);
            string rawCustom = SquadFormation.Serialize(custom);
            Assert.That(SquadFormation.TryDeserialize(rawCustom, out DeploymentSlot[] parsedCustom), Is.True);
            Assert.That(parsedCustom, Is.EqualTo(custom));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("HERO_01@-1,0;HERO_03@-2,-1")]
        [TestCase("HERO_01@-1,0;HERO_03@-2,-1;HERO_05@-3,0;HERO_02@-4,0")]
        [TestCase("HERO_01@-1,0;HERO_03@-2,-1;HERO_05@-3,0;")]
        [TestCase("HERO_01@-1;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_01@-1,0,1;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_01@@-1,0;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_01@ -1,0;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_01@abc,0;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_01@-1,0;HERO_01@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_01@-1,0;HERO_03@-1,0;HERO_05@-3,0")]
        [TestCase("HERO_01@1,0;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_01@-5,0;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("SUB_HERO_04@-1,0;HERO_03@-2,-1;HERO_05@-3,0")]
        [TestCase("HERO_99@-1,0;HERO_03@-2,-1;HERO_05@-3,0")]
        public void TryDeserialize_InvalidInputs_ReturnsFalseAndNullSlots(string raw)
        {
            bool ok = SquadFormation.TryDeserialize(raw, out DeploymentSlot[] slots);

            Assert.That(ok, Is.False);
            Assert.That(slots, Is.Null);
        }

        [Test]
        public void Integration_EditedFormationSpawnsExactHeroesAndCoordsInBattleSessionAndRunController()
        {
            DeploymentSlot[] formation = SquadFormation.CreatePresetA();
            // Swap HERO_01 (-1,0) and HERO_03 (-2,-1), then place HERO_06 onto (-1,1) (replaces oldest HERO_01)
            formation = SquadFormation.AssignHeroToSlot(formation, "HERO_01", SquadFormation.GetSlotIndex(new HexCoord(-2, -1)));
            formation = SquadFormation.AssignHeroToSlot(formation, "HERO_06", SquadFormation.GetSlotIndex(new HexCoord(-1, 1)));
            // Expected remaining: HERO_03@(-1,0), HERO_05@(-3,0), HERO_06@(-1,1)
            Assert.That(SquadFormation.IsValidFormation(formation), Is.True);

            // 1. Direct Quick Match BattleSession integration
            BattleConfig quickMatchConfig = BattleConfig.CreateQuickMatch(
                seed: 777UL,
                customAllyDeployments: formation);
            var quickSession = new BattleSession(quickMatchConfig);
            BattleStateSnapshot quickSnapshot = quickSession.GetSnapshot();

            Assert.That(quickSnapshot.Allies.Count, Is.EqualTo(3));
            foreach (DeploymentSlot expectedSlot in formation)
            {
                BattleUnitSnapshot spawned = quickSnapshot.Allies.SingleOrDefault(u => u.DefinitionId == expectedSlot.HeroId);
                Assert.That(spawned, Is.Not.Null, $"Expected hero {expectedSlot.HeroId} in BattleSession.");
                Assert.That(spawned.Coord, Is.EqualTo(expectedSlot.Coord));
            }

            // 2. RunConfig + RunController + CreateActiveBattleConfig integration
            var runConfig = new RunConfig
            {
                Seed = 888UL,
                SquadSlots = formation,
                InitialDeckCards = CardCatalog.DefaultCards
            };
            var run = new RunController(runConfig);

            Assert.That(run.Squad.Count, Is.EqualTo(3));
            for (int i = 0; i < formation.Length; i++)
            {
                Assert.That(run.Squad[i].HeroId, Is.EqualTo(formation[i].HeroId));
                Assert.That(run.Squad[i].DeploymentCoord, Is.EqualTo(formation[i].Coord));
            }

            RunActionResult enterResult = run.EnterNode(0);
            Assert.That(enterResult.Success, Is.True);

            BattleConfig runBattleConfig = run.CreateActiveBattleConfig();
            Assert.That(runBattleConfig, Is.Not.Null);
            var runBattleSession = new BattleSession(runBattleConfig);
            BattleStateSnapshot runBattleSnapshot = runBattleSession.GetSnapshot();

            Assert.That(runBattleSnapshot.Allies.Count, Is.EqualTo(3));
            foreach (DeploymentSlot expectedSlot in formation)
            {
                BattleUnitSnapshot spawned = runBattleSnapshot.Allies.SingleOrDefault(u => u.DefinitionId == expectedSlot.HeroId);
                Assert.That(spawned, Is.Not.Null, $"Expected hero {expectedSlot.HeroId} in RunController battle.");
                Assert.That(spawned.Coord, Is.EqualTo(expectedSlot.Coord));
            }
        }
    }
}
