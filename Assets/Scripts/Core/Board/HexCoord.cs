using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Pointy-top half-offset doubled-column hex coordinate (RSPoint in CORE-01).
    /// Ally side uses X &lt; 0, Enemy side uses X &gt; 0.
    /// </summary>
    public readonly struct HexCoord : IEquatable<HexCoord>
    {
        public int X { get; }
        public int Y { get; }

        public HexCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool IsAllySide => X < 0;
        public bool IsEnemySide => X > 0;
        public bool IsNeutralColumn => X == 0;

        /// <summary>
        /// True when X is even (parity-safe for negative X).
        /// Odd columns (|X| % 2 == 1) are shifted +0.5 vertical step in world space.
        /// </summary>
        public bool IsEvenColumn => (X & 1) == 0;

        /// <summary>
        /// Ring-1 neighbor offsets in clockwise order (NE, E, SE, SW, W, NW) when X is even.
        /// </summary>
        public static readonly HexCoord[] EvenColumnNeighborOffsets =
        {
            new HexCoord(1, 0),
            new HexCoord(2, 0),
            new HexCoord(1, -1),
            new HexCoord(-1, -1),
            new HexCoord(-2, 0),
            new HexCoord(-1, 0)
        };

        /// <summary>
        /// Ring-1 neighbor offsets in clockwise order (NE, E, SE, SW, W, NW) when X is odd.
        /// </summary>
        public static readonly HexCoord[] OddColumnNeighborOffsets =
        {
            new HexCoord(1, 1),
            new HexCoord(2, 0),
            new HexCoord(1, 0),
            new HexCoord(-1, 0),
            new HexCoord(-2, 0),
            new HexCoord(-1, 1)
        };

        /// <summary>
        /// Mirrors across the X = 0 axis: (X, Y) -&gt; (-X, Y).
        /// </summary>
        public HexCoord MirrorX()
        {
            return new HexCoord(-X, Y);
        }

        /// <summary>
        /// Enumerates all 6 theoretical Ring-1 neighbor coordinates around this hex.
        /// </summary>
        public IEnumerable<HexCoord> GetNeighborCoords()
        {
            HexCoord[] offsets = IsEvenColumn ? EvenColumnNeighborOffsets : OddColumnNeighborOffsets;
            for (int i = 0; i < offsets.Length; i++)
            {
                yield return new HexCoord(X + offsets[i].X, Y + offsets[i].Y);
            }
        }

        /// <summary>
        /// Converts this doubled-column coordinate to canonical cube coordinates (q, r, s) with q + r + s == 0.
        /// </summary>
        public void ToCube(out int q, out int r, out int s)
        {
            r = (2 * Y) + (X & 1);
            q = (X - r) >> 1;
            s = -q - r;
        }

        /// <summary>
        /// Returns exact hex grid distance between this coordinate and <paramref name="other"/>.
        /// </summary>
        public int GetDistance(HexCoord other)
        {
            return GetDistance(this, other);
        }

        /// <summary>
        /// Returns true when <paramref name="other"/> is an immediate Ring-1 neighbor (distance == 1).
        /// </summary>
        public bool AreAdjacent(HexCoord other)
        {
            return AreAdjacent(this, other);
        }

        public static int GetDistance(HexCoord a, HexCoord b)
        {
            a.ToCube(out int aq, out int ar, out int asCoord);
            b.ToCube(out int bq, out int br, out int bsCoord);
            int dq = Math.Abs(aq - bq);
            int dr = Math.Abs(ar - br);
            int ds = Math.Abs(asCoord - bsCoord);
            return (dq + dr + ds) >> 1;
        }

        public static bool AreAdjacent(HexCoord a, HexCoord b)
        {
            return GetDistance(a, b) == 1;
        }

        public bool Equals(HexCoord other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Y;
            }
        }

        public static bool operator ==(HexCoord left, HexCoord right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(HexCoord left, HexCoord right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return $"({X},{Y})";
        }
    }
}
