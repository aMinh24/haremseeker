using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Pure deterministic board query helpers for Resonance Chains, hex distance targeting,
    /// and canonical unit/cell ordering.
    /// </summary>
    internal static class BattleBoardQuery
    {
        /// <summary>
        /// Computes the connected same-element Resonance Chain length containing <paramref name="origin"/>.
        /// Returns 0 if the tile is Plain or locked.
        /// </summary>
        public static int GetResonanceChainLength(HexBoard board, HexCoord origin)
        {
            if (board == null || !board.TryGetCell(origin, out HexCellState startCell))
            {
                return 0;
            }

            if (startCell.IsLocked || startCell.Element == ElementType.None)
            {
                return 0;
            }

            ElementType element = startCell.Element;
            var visited = new HashSet<HexCoord> { origin };
            var queue = new Queue<HexCoord>();
            queue.Enqueue(origin);

            while (queue.Count > 0)
            {
                HexCoord current = queue.Dequeue();
                IReadOnlyList<HexCoord> neighbors = board.GetNeighbors(current, excludeLocked: true);
                for (int i = 0; i < neighbors.Count; i++)
                {
                    HexCoord next = neighbors[i];
                    if (visited.Contains(next))
                    {
                        continue;
                    }

                    HexCellState neighborCell = board.GetCell(next);
                    if (neighborCell.Element == element)
                    {
                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            return visited.Count;
        }

        /// <summary>
        /// Computes Stand-on-Tile + Resonance Chain terrain modifier summary for a unit standing on its current cell.
        /// Per DEMO-01 §2.2, units receive support bonuses directly from their standing tile without conflict penalties,
        /// amplified by +25% per additional connected same-element tile in the Resonance Chain.
        /// </summary>
        public static TerrainModifierSummary ComputeStandingTerrainBonus(HexBoard board, HexCoord coord, int unitStars)
        {
            var summary = new TerrainModifierSummary();
            if (board == null || !board.TryGetCell(coord, out HexCellState cell))
            {
                return summary;
            }

            if (cell.IsLocked || cell.Terrain == null || cell.Element == ElementType.None)
            {
                return summary;
            }

            TerrainEffectStat[] stats = cell.Terrain.SupportEffectsByUnitStar;
            if (stats == null || stats.Length == 0)
            {
                return summary;
            }

            int starIndex = Math.Max(0, Math.Min(stats.Length - 1, unitStars - 1));
            TerrainEffectStat stat = stats[starIndex];
            int chainLength = Math.Max(1, GetResonanceChainLength(board, coord));
            float multiplier = 1.0f + 0.25f * (chainLength - 1);
            int scaledValue = (int)Math.Round(stat.Value * multiplier);

            switch (stat.EffectType)
            {
                case CellEffectType.Attack:
                    summary.BonusAtk = scaledValue;
                    break;
                case CellEffectType.Speed:
                    summary.BonusSpd = scaledValue;
                    break;
                case CellEffectType.MaxHp:
                    summary.BonusMaxHp = scaledValue;
                    break;
                case CellEffectType.HpEarnAtActionPhase:
                    summary.RecoverHpPerTurn = scaledValue;
                    break;
                case CellEffectType.BlockAddDefenceAtActionPhase:
                    summary.TerrainBlock = scaledValue;
                    break;
            }

            return summary;
        }

        /// <summary>
        /// Counts Ring-1 non-locked neighbor tiles matching <paramref name="element"/>.
        /// </summary>
        public static int CountAdjacentElementTiles(HexBoard board, HexCoord center, ElementType element)
        {
            if (board == null || element == ElementType.None)
            {
                return 0;
            }

            int count = 0;
            IReadOnlyList<HexCoord> neighbors = board.GetNeighbors(center, excludeLocked: true);
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (board.GetCell(neighbors[i]).Element == element)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Compares two coordinates canonically (X ascending, then Y descending) for deterministic ordering.
        /// </summary>
        public static int CompareCoords(HexCoord a, HexCoord b)
        {
            int cmp = a.X.CompareTo(b.X);
            if (cmp != 0) return cmp;
            return b.Y.CompareTo(a.Y);
        }
    }
}
