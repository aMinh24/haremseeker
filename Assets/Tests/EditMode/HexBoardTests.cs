using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class HexBoardTests
    {
        [Test]
        public void CreateDemo20Board_HasExact20Hexes_10Ally3232And10Enemy2323()
        {
            HexBoard board = HexBoard.CreateDemo20Board();

            IReadOnlyList<HexCoord> allCoords = board.GetAllCoords();
            IReadOnlyList<HexCoord> allyCoords = board.GetAllAllyCoords();
            IReadOnlyList<HexCoord> enemyCoords = board.GetAllEnemyCoords();

            Assert.That(allCoords.Count, Is.EqualTo(20));
            Assert.That(allyCoords.Count, Is.EqualTo(10));
            Assert.That(enemyCoords.Count, Is.EqualTo(10));
            Assert.That(allCoords.Distinct().Count(), Is.EqualTo(20));

            Assert.That(allyCoords.All(c => c.X < 0 && board.IsAllySide(c) && !board.IsEnemySide(c)), Is.True);
            Assert.That(enemyCoords.All(c => c.X > 0 && board.IsEnemySide(c) && !board.IsAllySide(c)), Is.True);
            Assert.That(allCoords.Any(c => c.X == 0), Is.False);

            // Ally front-to-back rows: X=-1 (3), X=-2 (2), X=-3 (3), X=-4 (2)
            Assert.That(allyCoords.Count(c => c.X == -1), Is.EqualTo(3));
            Assert.That(allyCoords.Count(c => c.X == -2), Is.EqualTo(2));
            Assert.That(allyCoords.Count(c => c.X == -3), Is.EqualTo(3));
            Assert.That(allyCoords.Count(c => c.X == -4), Is.EqualTo(2));

            // Enemy front-to-back rows: X=1 (2), X=2 (3), X=3 (2), X=4 (3)
            Assert.That(enemyCoords.Count(c => c.X == 1), Is.EqualTo(2));
            Assert.That(enemyCoords.Count(c => c.X == 2), Is.EqualTo(3));
            Assert.That(enemyCoords.Count(c => c.X == 3), Is.EqualTo(2));
            Assert.That(enemyCoords.Count(c => c.X == 4), Is.EqualTo(3));
        }

        [Test]
        public void Symmetry_TranslateAndMirrorX_MatchBoardParityAndSideRules()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            IReadOnlyList<HexCoord> allyCoords = board.GetAllAllyCoords();

            // Shifting Ally columns [-4,-3,-2,-1] by +5 maps 1-to-1 onto Enemy columns [1,2,3,4]
            foreach (HexCoord ally in allyCoords)
            {
                HexCoord shiftedEnemy = new HexCoord(ally.X + 5, ally.Y);
                Assert.That(board.IsValidCoord(shiftedEnemy), Is.True, $"Expected {shiftedEnemy} to exist on board.");
                Assert.That(board.IsEnemySide(shiftedEnemy), Is.True);

                HexCoord mirrored = ally.MirrorX();
                Assert.That(mirrored.X, Is.EqualTo(-ally.X));
                Assert.That(mirrored.Y, Is.EqualTo(ally.Y));
                Assert.That(mirrored.IsEvenColumn, Is.EqualTo(ally.IsEvenColumn));
            }
        }

        [Test]
        public void OutOfBoardCoords_AreRejectedByValidationHelpers()
        {
            HexBoard board = HexBoard.CreateDemo20Board();

            HexCoord[] invalidCoords =
            {
                new HexCoord(0, 0),
                new HexCoord(0, -1),
                new HexCoord(-5, 0),
                new HexCoord(5, 0),
                new HexCoord(-4, 1),
                new HexCoord(1, 1),
                new HexCoord(-1, 2)
            };

            foreach (HexCoord coord in invalidCoords)
            {
                Assert.That(board.IsValidCoord(coord), Is.False, $"Expected {coord} to be invalid.");
                Assert.That(board.IsAllySide(coord), Is.False);
                Assert.That(board.IsEnemySide(coord), Is.False);
            }
        }

        [Test]
        public void Neighbors_Distance_And_Adjacency_AreSymmetricAndExact()
        {
            HexBoard board = HexBoard.CreateDemo20Board();

            // Cross-border front hexes (-1, 0) and (1, 0) are adjacent (distance 1)
            var allyFrontCenter = new HexCoord(-1, 0);
            var enemyFrontTop = new HexCoord(1, 0);
            Assert.That(board.AreAdjacent(allyFrontCenter, enemyFrontTop), Is.True);
            Assert.That(board.GetDistance(allyFrontCenter, enemyFrontTop), Is.EqualTo(1));

            // Every board neighbor must be valid, symmetric, and have distance == 1
            foreach (HexCoord coord in board.GetAllCoords())
            {
                IReadOnlyList<HexCoord> neighbors = board.GetNeighbors(coord);
                Assert.That(neighbors.Count, Is.GreaterThanOrEqualTo(1));
                Assert.That(neighbors.Count, Is.LessThanOrEqualTo(6));

                foreach (HexCoord neighbor in neighbors)
                {
                    Assert.That(board.IsValidCoord(neighbor), Is.True);
                    Assert.That(board.GetDistance(coord, neighbor), Is.EqualTo(1));
                    Assert.That(board.AreAdjacent(coord, neighbor), Is.True);
                    Assert.That(board.AreAdjacent(neighbor, coord), Is.True);
                    Assert.That(board.GetNeighbors(neighbor), Has.Member(coord));
                }
            }

            // Interior hex (-2, 0) has 5 Ring-1 neighbors on the 20-hex board (only X=0 neighbor is absent)
            Assert.That(board.GetNeighbors(new HexCoord(-2, 0)).Count, Is.EqualTo(5));
        }

        [Test]
        public void Neighbors_CanExcludeLockedCells_And_TerrainPrimitivesUpdateState()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            var center = new HexCoord(-2, 0);
            var lockedNeighbor = new HexCoord(-1, 0);

            Assert.That(board.SetCellLocked(lockedNeighbor, true), Is.True);
            Assert.That(board.GetNeighbors(center, excludeLocked: false), Has.Member(lockedNeighbor));
            Assert.That(board.GetNeighbors(center, excludeLocked: true), Has.No.Member(lockedNeighbor));

            // Locked cell cannot be transformed
            Assert.That(board.SetCellTerrain(lockedNeighbor, ElementType.Fire, 1), Is.False);

            // Unlocked cell supports Earth/Fire/Water/Wind Lv1..Lv2
            var activeHex = new HexCoord(-3, 0);
            Assert.That(board.SetCellTerrain(activeHex, ElementType.Earth, 1), Is.True);
            HexCellState cell = board.GetCell(activeHex);
            Assert.That(cell.Element, Is.EqualTo(ElementType.Earth));
            Assert.That(cell.Level, Is.EqualTo(1));
            Assert.That(cell.EffectType, Is.EqualTo(CellEffectType.BlockAddDefenceAtActionPhase));

            Assert.That(board.SetCellTerrain(activeHex, ElementType.Fire, 2), Is.True);
            Assert.That(cell.Element, Is.EqualTo(ElementType.Fire));
            Assert.That(cell.Level, Is.EqualTo(2));
            Assert.That(cell.EffectType, Is.EqualTo(CellEffectType.Attack));
        }
    }
}
