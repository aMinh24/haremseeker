using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Deterministic FNV-1a 64-bit state hasher over <see cref="BattleStateSnapshot"/>
    /// for replay parity and desync detection (CORE-06 §4.2).
    /// </summary>
    public static class BattleStateHasher
    {
        private const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        public static ulong ComputeHash(BattleStateSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            ulong hash = FnvOffsetBasis;
            hash = MixUInt64(hash, snapshot.Seed);
            hash = MixInt32(hash, snapshot.Turn);
            hash = MixInt32(hash, (int)snapshot.Phase);
            hash = MixInt32(hash, (int)snapshot.Outcome);
            hash = MixInt32(hash, snapshot.Energy);
            hash = MixInt32(hash, snapshot.MaxEnergy);
            hash = MixInt32(hash, snapshot.TurnsUntilTowerTick);
            hash = MixInt32(hash, snapshot.DrawPileCount);
            hash = MixInt32(hash, snapshot.DiscardPileCount);
            hash = MixInt32(hash, snapshot.BurnedPileCount);

            if (snapshot.Hand != null)
            {
                hash = MixInt32(hash, snapshot.Hand.Count);
                for (int i = 0; i < snapshot.Hand.Count; i++)
                {
                    CardInstanceSnapshot card = snapshot.Hand[i];
                    hash = MixString(hash, card.InstanceId);
                    hash = MixString(hash, card.CardId);
                    hash = MixBool(hash, card.IsRetained);
                }
            }

            hash = MixUnits(hash, snapshot.Allies);
            hash = MixUnits(hash, snapshot.Enemies);

            if (snapshot.EnemyIntents != null)
            {
                hash = MixInt32(hash, snapshot.EnemyIntents.Count);
                for (int i = 0; i < snapshot.EnemyIntents.Count; i++)
                {
                    EnemyIntentSnapshot intent = snapshot.EnemyIntents[i];
                    hash = MixString(hash, intent.EnemyUnitId);
                    hash = MixInt32(hash, (int)intent.Kind);
                    hash = MixInt32(hash, intent.Damage);
                    hash = MixInt32(hash, intent.Block);
                    hash = MixInt32(hash, intent.StatusToApply.HasValue ? (int)intent.StatusToApply.Value : -1);
                    hash = MixInt32(hash, intent.StatusDuration);
                    hash = MixInt32(hash, intent.StatusValue);
                    hash = MixBool(hash, intent.IsAoe);
                    hash = MixString(hash, intent.TargetUnitId);
                    hash = MixBool(hash, intent.IsStunned);
                }
            }

            if (snapshot.Cells != null)
            {
                hash = MixInt32(hash, snapshot.Cells.Count);
                for (int i = 0; i < snapshot.Cells.Count; i++)
                {
                    BattleCellSnapshot cell = snapshot.Cells[i];
                    hash = MixInt32(hash, cell.Coord.X);
                    hash = MixInt32(hash, cell.Coord.Y);
                    hash = MixString(hash, cell.CellId);
                    hash = MixInt32(hash, (int)cell.Element);
                    hash = MixInt32(hash, cell.Level);
                    hash = MixString(hash, cell.OccupantUnitId);
                    hash = MixBool(hash, cell.IsLocked);
                    hash = MixInt32(hash, cell.PreventCardTurns);
                    hash = MixBool(hash, cell.HasTrap);
                    hash = MixBool(hash, cell.HasSpirit);
                    hash = MixBool(hash, cell.HasStructure);
                    hash = MixInt32(hash, cell.ResonanceChainLength);
                }
            }

            return hash;
        }

        private static ulong MixUnits(ulong hash, IReadOnlyList<BattleUnitSnapshot> units)
        {
            if (units == null)
            {
                return MixInt32(hash, 0);
            }

            hash = MixInt32(hash, units.Count);
            for (int i = 0; i < units.Count; i++)
            {
                BattleUnitSnapshot u = units[i];
                hash = MixString(hash, u.UnitId);
                hash = MixString(hash, u.DefinitionId);
                hash = MixInt32(hash, (int)u.Side);
                hash = MixInt32(hash, u.Coord.X);
                hash = MixInt32(hash, u.Coord.Y);
                hash = MixInt32(hash, u.MaxHp);
                hash = MixInt32(hash, u.LiveHp);
                hash = MixInt32(hash, u.Block);
                hash = MixInt32(hash, u.EffectiveAtk);
                hash = MixInt32(hash, u.EffectiveSpd);
                hash = MixBool(hash, u.IsAlive);
                hash = MixBool(hash, u.IsSubUnit);

                if (u.Statuses != null)
                {
                    hash = MixInt32(hash, u.Statuses.Count);
                    for (int s = 0; s < u.Statuses.Count; s++)
                    {
                        StatusSnapshot st = u.Statuses[s];
                        hash = MixInt32(hash, (int)st.Type);
                        hash = MixInt32(hash, st.RemainingTurns);
                        hash = MixInt32(hash, st.Value);
                    }
                }
            }

            return hash;
        }

        private static ulong MixBool(ulong hash, bool value) => MixByte(hash, value ? (byte)1 : (byte)0);

        private static ulong MixInt32(ulong hash, int value)
        {
            unchecked
            {
                uint v = (uint)value;
                hash = MixByte(hash, (byte)(v & 0xFF));
                hash = MixByte(hash, (byte)((v >> 8) & 0xFF));
                hash = MixByte(hash, (byte)((v >> 16) & 0xFF));
                hash = MixByte(hash, (byte)((v >> 24) & 0xFF));
                return hash;
            }
        }

        private static ulong MixUInt64(ulong hash, ulong value)
        {
            unchecked
            {
                for (int i = 0; i < 8; i++)
                {
                    hash = MixByte(hash, (byte)((value >> (i * 8)) & 0xFF));
                }
                return hash;
            }
        }

        private static ulong MixString(ulong hash, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return MixInt32(hash, 0);
            }

            hash = MixInt32(hash, text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                hash = MixByte(hash, (byte)(ch & 0xFF));
                hash = MixByte(hash, (byte)((ch >> 8) & 0xFF));
            }
            return hash;
        }

        private static ulong MixByte(ulong hash, byte b)
        {
            unchecked
            {
                hash ^= b;
                hash *= FnvPrime;
                return hash;
            }
        }
    }
}
