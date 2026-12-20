using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class DeploymentValidationTests
    {
        [Test]
        public void Validate_ThreeDistinctHeroesOnThreeValidAllyHexes_Passes()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            var placements = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-2, -1)),
                new DeploymentSlot("HERO_04", new HexCoord(-4, 0))
            };

            DeploymentValidationResult result = DeploymentValidator.Validate(board, placements);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Reason, Is.EqualTo(DeploymentRejectReason.None));
        }

        [Test]
        public void Validate_DuplicateHex_FailsWithDuplicateCoord()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            var placements = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_02", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-3, 1))
            };

            DeploymentValidationResult result = DeploymentValidator.Validate(board, placements);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Reason, Is.EqualTo(DeploymentRejectReason.DuplicateCoord));
            Assert.That(result.FailingIndex, Is.EqualTo(1));
        }

        [Test]
        public void Validate_EnemySideHex_FailsWithNotAllySideCoord()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            var placements = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_02", new HexCoord(1, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-3, 0))
            };

            DeploymentValidationResult result = DeploymentValidator.Validate(board, placements);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Reason, Is.EqualTo(DeploymentRejectReason.NotAllySideCoord));
            Assert.That(result.FailingIndex, Is.EqualTo(1));
        }

        [Test]
        public void Validate_OutOfBoundsHex_FailsWithOutOfBoardCoord()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            var placements = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_02", new HexCoord(-2, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-5, 0))
            };

            DeploymentValidationResult result = DeploymentValidator.Validate(board, placements);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Reason, Is.EqualTo(DeploymentRejectReason.OutOfBoardCoord));
            Assert.That(result.FailingIndex, Is.EqualTo(2));
        }

        [Test]
        public void Validate_CountNotThree_FailsWithInvalidHeroCount()
        {
            HexBoard board = HexBoard.CreateDemo20Board();

            var twoHeroes = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_02", new HexCoord(-2, 0))
            };
            DeploymentValidationResult twoResult = DeploymentValidator.Validate(board, twoHeroes);
            Assert.That(twoResult.IsValid, Is.False);
            Assert.That(twoResult.Reason, Is.EqualTo(DeploymentRejectReason.InvalidHeroCount));

            var fourHeroes = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_02", new HexCoord(-2, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-3, 0)),
                new DeploymentSlot("HERO_04", new HexCoord(-4, 0))
            };
            DeploymentValidationResult fourResult = DeploymentValidator.Validate(board, fourHeroes);
            Assert.That(fourResult.IsValid, Is.False);
            Assert.That(fourResult.Reason, Is.EqualTo(DeploymentRejectReason.InvalidHeroCount));
        }

        [Test]
        public void Validate_DuplicateOrUnknownHeroId_Fails()
        {
            HexBoard board = HexBoard.CreateDemo20Board();

            var dupHero = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_01", new HexCoord(-2, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-3, 0))
            };
            DeploymentValidationResult dupResult = DeploymentValidator.Validate(board, dupHero);
            Assert.That(dupResult.IsValid, Is.False);
            Assert.That(dupResult.Reason, Is.EqualTo(DeploymentRejectReason.DuplicateHeroId));

            var unknownHero = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_99", new HexCoord(-2, 0)),
                new DeploymentSlot("HERO_03", new HexCoord(-3, 0))
            };
            DeploymentValidationResult unknownResult = DeploymentValidator.Validate(board, unknownHero);
            Assert.That(unknownResult.IsValid, Is.False);
            Assert.That(unknownResult.Reason, Is.EqualTo(DeploymentRejectReason.InvalidHeroId));
        }

        [Test]
        public void Validate_LockedOrOccupiedHex_Fails()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            var lockedCoord = new HexCoord(-2, 0);
            board.SetCellLocked(lockedCoord, true);

            var lockedPlacements = new[]
            {
                new DeploymentSlot("HERO_01", new HexCoord(-1, 0)),
                new DeploymentSlot("HERO_02", lockedCoord),
                new DeploymentSlot("HERO_03", new HexCoord(-3, 0))
            };
            DeploymentValidationResult lockedResult = DeploymentValidator.Validate(board, lockedPlacements);
            Assert.That(lockedResult.IsValid, Is.False);
            Assert.That(lockedResult.Reason, Is.EqualTo(DeploymentRejectReason.CellLocked));
        }
    }
}
