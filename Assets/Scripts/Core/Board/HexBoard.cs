using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// 20-Hex tactical board (10 Ally hexes with X &lt; 0 in 3-2-3-2 front-to-back rows,
    /// 10 Enemy hexes with X &gt; 0 in 2-3-2-3 front-to-back rows) matching CORE-01 and DEMO-01.
    /// </summary>
    public sealed class HexBoard
    {
        public const int TotalHexCount = 20;
        public const int AllyHexCount = 10;
        public const int EnemyHexCount = 10;

        private static readonly HexCoord[] CanonicalAllyCoords =
        {
            // Front (X = -1, 3 hexes)
            new HexCoord(-1, 1), new HexCoord(-1, 0), new HexCoord(-1, -1),
            // Mid-Front (X = -2, 2 hexes)
            new HexCoord(-2, 0), new HexCoord(-2, -1),
            // Mid-Back (X = -3, 3 hexes)
            new HexCoord(-3, 1), new HexCoord(-3, 0), new HexCoord(-3, -1),
            // Back (X = -4, 2 hexes)
            new HexCoord(-4, 0), new HexCoord(-4, -1)
        };

        private static readonly HexCoord[] CanonicalEnemyCoords =
        {
            // Front (X = 1, 2 hexes)
            new HexCoord(1, 0), new HexCoord(1, -1),
            // Mid-Front (X = 2, 3 hexes)
            new HexCoord(2, 1), new HexCoord(2, 0), new HexCoord(2, -1),
            // Mid-Back (X = 3, 2 hexes)
            new HexCoord(3, 0), new HexCoord(3, -1),
            // Back (X = 4, 3 hexes)
            new HexCoord(4, 1), new HexCoord(4, 0), new HexCoord(4, -1)
        };

        private readonly Dictionary<HexCoord, HexCellState> _cells = new Dictionary<HexCoord, HexCellState>();
        private readonly List<HexCoord> _allCoords = new List<HexCoord>(TotalHexCount);
        private readonly List<HexCoord> _allyCoords = new List<HexCoord>(AllyHexCount);
        private readonly List<HexCoord> _enemyCoords = new List<HexCoord>(EnemyHexCount);
        private readonly IReadOnlyDictionary<string, TerrainDefinition> _terrainCatalog;
        private readonly TerrainDefinition _plainTerrain;

        public IReadOnlyDictionary<HexCoord, HexCellState> Cells => _cells;

        private HexBoard(
            IReadOnlyDictionary<string, TerrainDefinition> terrainCatalog,
            TerrainDefinition plainTerrain)
        {
            _terrainCatalog = terrainCatalog ?? TerrainCatalog.DefaultById;
            _plainTerrain = plainTerrain ?? TerrainCatalog.Plain;
        }

        /// <summary>
        /// Creates the canonical 20-hex Demo board using the default terrain catalog.
        /// </summary>
        public static HexBoard CreateDemo20Board()
        {
            return CreateDemo20Board(TerrainCatalog.DefaultById, TerrainCatalog.Plain);
        }

        /// <summary>
        /// Creates the canonical 20-hex Demo board (10 Ally + 10 Enemy) with custom terrain definitions.
        /// </summary>
        public static HexBoard CreateDemo20Board(
            IReadOnlyDictionary<string, TerrainDefinition> terrainCatalog,
            TerrainDefinition plainTerrain)
        {
            var board = new HexBoard(terrainCatalog, plainTerrain);

            for (int i = 0; i < CanonicalAllyCoords.Length; i++)
            {
                HexCoord coord = CanonicalAllyCoords[i];
                board._cells.Add(coord, new HexCellState(coord, board._plainTerrain));
                board._allyCoords.Add(coord);
                board._allCoords.Add(coord);
            }

            for (int i = 0; i < CanonicalEnemyCoords.Length; i++)
            {
                HexCoord coord = CanonicalEnemyCoords[i];
                board._cells.Add(coord, new HexCellState(coord, board._plainTerrain));
                board._enemyCoords.Add(coord);
                board._allCoords.Add(coord);
            }

            return board;
        }

        public bool IsValidCoord(HexCoord coord)
        {
            return _cells.ContainsKey(coord);
        }

        public bool IsAllySide(HexCoord coord)
        {
            return IsValidCoord(coord) && coord.IsAllySide;
        }

        public bool IsEnemySide(HexCoord coord)
        {
            return IsValidCoord(coord) && coord.IsEnemySide;
        }

        public IReadOnlyList<HexCoord> GetAllCoords()
        {
            return _allCoords;
        }

        public IReadOnlyList<HexCoord> GetAllAllyCoords()
        {
            return _allyCoords;
        }

        public IReadOnlyList<HexCoord> GetAllEnemyCoords()
        {
            return _enemyCoords;
        }

        public bool TryGetCell(HexCoord coord, out HexCellState cell)
        {
            return _cells.TryGetValue(coord, out cell);
        }

        public HexCellState GetCell(HexCoord coord)
        {
            if (!_cells.TryGetValue(coord, out HexCellState cell))
            {
                throw new KeyNotFoundException($"Hex coordinate {coord} is not on the 20-hex board.");
            }
            return cell;
        }

        /// <summary>
        /// Returns all valid Ring-1 neighbor coordinates on the board for <paramref name="center"/>.
        /// </summary>
        public IReadOnlyList<HexCoord> GetNeighbors(HexCoord center, bool excludeLocked = false)
        {
            var result = new List<HexCoord>(6);
            foreach (HexCoord candidate in center.GetNeighborCoords())
            {
                if (_cells.TryGetValue(candidate, out HexCellState cell) && (!excludeLocked || !cell.IsLocked))
                {
                    result.Add(candidate);
                }
            }
            return result;
        }

        /// <summary>
        /// Returns all valid Ring-1 neighbor cell states on the board for <paramref name="center"/>.
        /// </summary>
        public IEnumerable<HexCellState> GetNeighborCells(HexCoord center, bool excludeLocked = true)
        {
            foreach (HexCoord candidate in center.GetNeighborCoords())
            {
                if (_cells.TryGetValue(candidate, out HexCellState cell) && (!excludeLocked || !cell.IsLocked))
                {
                    yield return cell;
                }
            }
        }

        public int GetDistance(HexCoord a, HexCoord b)
        {
            return HexCoord.GetDistance(a, b);
        }

        public bool AreAdjacent(HexCoord a, HexCoord b)
        {
            return IsValidCoord(a) && IsValidCoord(b) && HexCoord.AreAdjacent(a, b);
        }

        public bool TransformCell(HexCoord coord, string terrainId)
        {
            if (!_cells.TryGetValue(coord, out HexCellState cell) || cell.IsLocked)
            {
                return false;
            }

            if (string.IsNullOrEmpty(terrainId) || !_terrainCatalog.TryGetValue(terrainId, out TerrainDefinition def))
            {
                return false;
            }

            cell.Terrain = def;
            return true;
        }

        public bool SetCellTerrain(HexCoord coord, ElementType element, int level)
        {
            if (!_cells.TryGetValue(coord, out HexCellState cell) || cell.IsLocked)
            {
                return false;
            }

            TerrainDefinition def = TerrainCatalog.GetByElementAndLevel(element, level);
            cell.Terrain = def;
            return true;
        }

        public bool SetCellLocked(HexCoord coord, bool isLocked)
        {
            if (!_cells.TryGetValue(coord, out HexCellState cell))
            {
                return false;
            }

            cell.IsLocked = isLocked;
            return true;
        }

        public bool PlaceUnit(HexCoord coord, string unitId)
        {
            if (string.IsNullOrEmpty(unitId) || !_cells.TryGetValue(coord, out HexCellState cell) || cell.IsLocked)
            {
                return false;
            }

            cell.OccupantUnitId = unitId;
            return true;
        }

        public bool ClearUnit(HexCoord coord)
        {
            if (!_cells.TryGetValue(coord, out HexCellState cell))
            {
                return false;
            }

            cell.OccupantUnitId = null;
            return true;
        }
    }
}
