using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Platform-independent deterministic PRNG (SplitMix64 seeding + Xorshift64* generator)
    /// supporting repeatable sequences, integer ranges, and deterministic Fisher-Yates shuffle.
    /// </summary>
    public sealed class DeterministicRng
    {
        private ulong _state;

        public ulong Seed { get; }

        public DeterministicRng(int seed) : this(unchecked((ulong)(long)seed))
        {
        }

        public DeterministicRng(uint seed) : this((ulong)seed)
        {
        }

        public DeterministicRng(ulong seed)
        {
            Seed = seed;
            // Mix seed through SplitMix64 so even seed == 0 produces a well-distributed non-zero state.
            ulong z = seed + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            _state = z ^ (z >> 31);
            if (_state == 0UL)
            {
                _state = 0x9E3779B97F4A7C15UL;
            }
        }

        /// <summary>
        /// Advances the generator and returns a deterministic 64-bit unsigned value.
        /// </summary>
        public ulong NextUInt64()
        {
            ulong x = _state;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            _state = x;
            return x * 0x2545F4914F6CDD1DUL;
        }

        /// <summary>
        /// Returns a deterministic 32-bit unsigned value.
        /// </summary>
        public uint NextUInt32()
        {
            return (uint)(NextUInt64() >> 32);
        }

        /// <summary>
        /// Returns a non-negative 32-bit integer in [0, int.MaxValue].
        /// </summary>
        public int NextInt()
        {
            return (int)(NextUInt32() & 0x7FFFFFFFU);
        }

        /// <summary>
        /// Returns an integer in [0, <paramref name="maxExclusive"/>).
        /// </summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be positive.");
            }

            if (maxExclusive == 1)
            {
                return 0;
            }

            uint bound = (uint)maxExclusive;
            uint threshold = unchecked(0U - bound) % bound;
            while (true)
            {
                uint r = NextUInt32();
                if (r >= threshold)
                {
                    return (int)(r % bound);
                }
            }
        }

        /// <summary>
        /// Returns an integer in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>).
        /// </summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
            }

            long span = (long)maxExclusive - minInclusive;
            if (span <= int.MaxValue)
            {
                return minInclusive + NextInt((int)span);
            }

            ulong uSpan = (ulong)span;
            ulong threshold = (0UL - uSpan) % uSpan;
            while (true)
            {
                ulong r = NextUInt64();
                if (r >= threshold)
                {
                    return (int)(minInclusive + (long)(r % uSpan));
                }
            }
        }

        /// <summary>
        /// Returns a deterministic double in [0.0, 1.0).
        /// </summary>
        public double NextDouble()
        {
            return (NextUInt64() >> 11) * (1.0 / (1UL << 53));
        }

        /// <summary>
        /// Returns a deterministic float in [0.0f, 1.0f).
        /// </summary>
        public float NextFloat()
        {
            return (float)((NextUInt32() >> 8) * (1.0 / (1U << 24)));
        }

        /// <summary>
        /// Returns true with probability <paramref name="percent"/> / 100.
        /// </summary>
        public bool ChancePercent(int percent)
        {
            if (percent <= 0) return false;
            if (percent >= 100) return true;
            return NextInt(100) < percent;
        }

        /// <summary>
        /// Performs an in-place deterministic Fisher-Yates shuffle on <paramref name="list"/>.
        /// </summary>
        public void Shuffle<T>(IList<T> list)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = NextInt(i + 1);
                if (i != j)
                {
                    T tmp = list[i];
                    list[i] = list[j];
                    list[j] = tmp;
                }
            }
        }

        /// <summary>
        /// Picks a random element from a non-empty read-only list.
        /// </summary>
        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (items.Count == 0)
            {
                throw new ArgumentException("Cannot pick from an empty collection.", nameof(items));
            }

            return items[NextInt(items.Count)];
        }
    }
}
