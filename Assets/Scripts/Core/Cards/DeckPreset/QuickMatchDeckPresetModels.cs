using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Failure reasons returned when mutating or restoring a <see cref="QuickMatchDeckPreset"/>.
    /// </summary>
    public enum DeckPresetFailureReason
    {
        None = 0,
        InvalidSlotIndex = 1,
        NullData = 2,
        InvalidSlotCount = 3,
        InvalidUnitHalfId = 4,
        InvalidTerrainHalfId = 5,
        InvalidCardIdentifier = 6,
        InvalidCardDefinition = 7,
        InvalidSerializedPayload = 8
    }

    /// <summary>
    /// Structured result of a deck preset mutation or restore operation.
    /// Failed operations guarantee the preset state remains completely unchanged.
    /// </summary>
    public sealed class DeckPresetResult
    {
        public bool Success { get; }
        public DeckPresetFailureReason FailureReason { get; }
        public string Message { get; }
        public int? FailedSlotIndex { get; }

        private DeckPresetResult(
            bool success,
            DeckPresetFailureReason failureReason,
            string message,
            int? failedSlotIndex)
        {
            Success = success;
            FailureReason = failureReason;
            Message = message ?? string.Empty;
            FailedSlotIndex = failedSlotIndex;
        }

        public static DeckPresetResult Ok()
        {
            return new DeckPresetResult(true, DeckPresetFailureReason.None, string.Empty, null);
        }

        public static DeckPresetResult Fail(
            DeckPresetFailureReason reason,
            string message,
            int? failedSlotIndex = null)
        {
            return new DeckPresetResult(false, reason, message, failedSlotIndex);
        }
    }

    /// <summary>
    /// Immutable ID-only representation of a single Dual-Purpose Card slot as (UnitHalfId, TerrainHalfId).
    /// </summary>
    public readonly struct DeckSlotPair : IEquatable<DeckSlotPair>
    {
        public string UnitHalfId { get; }
        public string TerrainHalfId { get; }
        public string PairKey => $"{UnitHalfId}+{TerrainHalfId}";

        public DeckSlotPair(string unitHalfId, string terrainHalfId)
        {
            UnitHalfId = unitHalfId ?? string.Empty;
            TerrainHalfId = terrainHalfId ?? string.Empty;
        }

        public bool Equals(DeckSlotPair other)
        {
            return string.Equals(UnitHalfId, other.UnitHalfId, StringComparison.Ordinal)
                && string.Equals(TerrainHalfId, other.TerrainHalfId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is DeckSlotPair other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = UnitHalfId != null ? StringComparer.Ordinal.GetHashCode(UnitHalfId) : 0;
                hash = (hash * 397) ^ (TerrainHalfId != null ? StringComparer.Ordinal.GetHashCode(TerrainHalfId) : 0);
                return hash;
            }
        }

        public static bool operator ==(DeckSlotPair left, DeckSlotPair right) => left.Equals(right);

        public static bool operator !=(DeckSlotPair left, DeckSlotPair right) => !left.Equals(right);

        public override string ToString() => PairKey;
    }

    /// <summary>
    /// Pure C#, immutable, I/O-free ID snapshot of a 12-slot Quick Match test deck preset.
    /// Can be safely passed, cloned, or serialized to/from a pure string without touching disk or PlayerPrefs.
    /// </summary>
    public sealed class QuickMatchDeckPresetData : IEquatable<QuickMatchDeckPresetData>
    {
        public const int RequiredSlotCount = 12;
        public const char SlotSeparator = ';';
        public const char HalfSeparator = '+';

        private readonly DeckSlotPair[] _slots;

        public IReadOnlyList<DeckSlotPair> Slots { get; }
        public int Count => _slots.Length;

        public DeckSlotPair this[int index] => _slots[index];

        public QuickMatchDeckPresetData(IReadOnlyList<DeckSlotPair> slots)
        {
            if (slots == null)
            {
                _slots = Array.Empty<DeckSlotPair>();
            }
            else
            {
                _slots = new DeckSlotPair[slots.Count];
                for (int i = 0; i < slots.Count; i++)
                {
                    DeckSlotPair pair = slots[i];
                    _slots[i] = new DeckSlotPair(pair.UnitHalfId, pair.TerrainHalfId);
                }
            }

            Slots = Array.AsReadOnly(_slots);
        }

        public QuickMatchDeckPresetData(IReadOnlyList<string> unitHalfIds, IReadOnlyList<string> terrainHalfIds)
        {
            if (unitHalfIds == null || terrainHalfIds == null)
            {
                _slots = Array.Empty<DeckSlotPair>();
            }
            else
            {
                int count = Math.Max(unitHalfIds.Count, terrainHalfIds.Count);
                _slots = new DeckSlotPair[count];
                for (int i = 0; i < count; i++)
                {
                    string uhId = i < unitHalfIds.Count ? unitHalfIds[i] : string.Empty;
                    string thId = i < terrainHalfIds.Count ? terrainHalfIds[i] : string.Empty;
                    _slots[i] = new DeckSlotPair(uhId, thId);
                }
            }

            Slots = Array.AsReadOnly(_slots);
        }

        public static QuickMatchDeckPresetData CreateDefault()
        {
            IReadOnlyList<DualPurposeCardDefinition> defaults = CardCatalog.DefaultCards;
            var pairs = new DeckSlotPair[defaults.Count];
            for (int i = 0; i < defaults.Count; i++)
            {
                DualPurposeCardDefinition card = defaults[i];
                pairs[i] = new DeckSlotPair(card.UnitHalf.HalfId, card.TerrainHalf.HalfId);
            }
            return new QuickMatchDeckPresetData(pairs);
        }

        public QuickMatchDeckPresetData Clone()
        {
            return new QuickMatchDeckPresetData(_slots);
        }

        public IReadOnlyList<string> GetUnitHalfIds()
        {
            var ids = new string[_slots.Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                ids[i] = _slots[i].UnitHalfId;
            }
            return Array.AsReadOnly(ids);
        }

        public IReadOnlyList<string> GetTerrainHalfIds()
        {
            var ids = new string[_slots.Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                ids[i] = _slots[i].TerrainHalfId;
            }
            return Array.AsReadOnly(ids);
        }

        /// <summary>
        /// Serializes the slot pairs into a compact pure-C# string ("UH_01+TH_01;...;UH_12+TH_12").
        /// </summary>
        public string Serialize()
        {
            if (_slots.Length == 0)
            {
                return string.Empty;
            }

            var parts = new string[_slots.Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                parts[i] = _slots[i].PairKey;
            }
            return string.Join(SlotSeparator.ToString(), parts);
        }

        /// <summary>
        /// Parses a serialized pure-C# string into a 12-slot <see cref="QuickMatchDeckPresetData"/>.
        /// Validates structural format and exact 12-slot count.
        /// </summary>
        public static bool TryDeserialize(string payload, out QuickMatchDeckPresetData data)
        {
            return TryParseSerialized(payload, out data, out _, out _);
        }

        internal static bool TryParseSerialized(
            string payload,
            out QuickMatchDeckPresetData data,
            out DeckPresetFailureReason failureReason,
            out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(payload))
            {
                data = null;
                failureReason = DeckPresetFailureReason.InvalidSerializedPayload;
                errorMessage = "Serialized preset payload cannot be null or whitespace.";
                return false;
            }

            string[] tokens = payload.Split(new[] { SlotSeparator }, StringSplitOptions.None);
            if (tokens.Length != RequiredSlotCount)
            {
                data = null;
                failureReason = DeckPresetFailureReason.InvalidSlotCount;
                errorMessage = $"Expected {RequiredSlotCount} slots in serialized payload, got {tokens.Length}.";
                return false;
            }

            var pairs = new DeckSlotPair[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (string.IsNullOrWhiteSpace(token))
                {
                    data = null;
                    failureReason = DeckPresetFailureReason.InvalidSerializedPayload;
                    errorMessage = $"Slot {i} in serialized payload is empty.";
                    return false;
                }

                string[] halves = token.Split(new[] { HalfSeparator }, StringSplitOptions.None);
                if (halves.Length != 2 || string.IsNullOrWhiteSpace(halves[0]) || string.IsNullOrWhiteSpace(halves[1]))
                {
                    data = null;
                    failureReason = DeckPresetFailureReason.InvalidSerializedPayload;
                    errorMessage = $"Slot {i} token '{token}' must have format 'UnitHalfId+TerrainHalfId'.";
                    return false;
                }

                pairs[i] = new DeckSlotPair(halves[0], halves[1]);
            }

            data = new QuickMatchDeckPresetData(pairs);
            failureReason = DeckPresetFailureReason.None;
            errorMessage = string.Empty;
            return true;
        }

        public bool Equals(QuickMatchDeckPresetData other)
        {
            if (ReferenceEquals(other, null))
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            if (_slots.Length != other._slots.Length)
            {
                return false;
            }

            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].Equals(other._slots[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as QuickMatchDeckPresetData);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = _slots.Length;
                for (int i = 0; i < _slots.Length; i++)
                {
                    hash = (hash * 397) ^ _slots[i].GetHashCode();
                }
                return hash;
            }
        }
    }
}
