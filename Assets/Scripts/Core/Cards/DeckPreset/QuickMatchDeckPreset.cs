using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Pure C#, I/O-free 12-slot Quick Match test deck preset manager (HS-09A).
    /// Supports free cross-pairing across all 144 (12 UnitHalf x 12 TerrainHalf) combinations,
    /// suggested 24 cards (12 Default + 12 Curated CUR_01..CUR_12), duplicate slots,
    /// atomic validation on slot edits/restores, and independent deck building for BattleConfig.CreateQuickMatch.
    /// </summary>
    public sealed class QuickMatchDeckPreset
    {
        public const int SlotCount = QuickMatchDeckPresetData.RequiredSlotCount;

        private static readonly Dictionary<string, DualPurposeCardDefinition> _canonicalByPairKey = BuildCanonicalByPairKey();
        private static readonly Dictionary<string, DualPurposeCardDefinition> _canonicalByCardId = BuildCanonicalByCardId();

        private readonly DualPurposeCardDefinition[] _slots = new DualPurposeCardDefinition[SlotCount];

        public static IReadOnlyList<DualPurposeCardDefinition> SuggestedCards => CuratedCardCatalog.Suggested24Cards;
        public static IReadOnlyList<DualPurposeCardDefinition> All144Cards => CardCatalog.GetAll144Cards();

        public int Count => SlotCount;

        /// <summary>
        /// Returns an independent, read-only snapshot of the 12 current slots.
        /// Subsequent mutations to this preset do not affect previously returned lists.
        /// </summary>
        public IReadOnlyList<DualPurposeCardDefinition> Slots => BuildDeck();

        public bool IsDefaultDeck
        {
            get
            {
                IReadOnlyList<DualPurposeCardDefinition> defaults = CardCatalog.DefaultCards;
                for (int i = 0; i < SlotCount; i++)
                {
                    if (!string.Equals(_slots[i].PairKey, defaults[i].PairKey, StringComparison.Ordinal))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public DualPurposeCardDefinition this[int slotIndex] => GetSlot(slotIndex);

        public event Action PresetChanged;

        /// <summary>
        /// Initializes a 12-slot Quick Match preset populated with <see cref="CardCatalog.DefaultCards"/> (CARD_01..CARD_12).
        /// </summary>
        public QuickMatchDeckPreset()
        {
            ApplyDefaultSlots();
        }

        private QuickMatchDeckPreset(DualPurposeCardDefinition[] preValidatedSlots)
        {
            Array.Copy(preValidatedSlots, _slots, SlotCount);
        }

        public static QuickMatchDeckPreset CreateDefault()
        {
            return new QuickMatchDeckPreset();
        }

        public static bool TryFromData(QuickMatchDeckPresetData data, out QuickMatchDeckPreset preset)
        {
            return TryFromData(data, out preset, out _);
        }

        public static bool TryFromData(
            QuickMatchDeckPresetData data,
            out QuickMatchDeckPreset preset,
            out DeckPresetResult result)
        {
            if (!TryValidateAndResolveData(data, out DualPurposeCardDefinition[] resolved, out result))
            {
                preset = null;
                return false;
            }

            preset = new QuickMatchDeckPreset(resolved);
            result = DeckPresetResult.Ok();
            return true;
        }

        public static bool TryFromSerialized(string payload, out QuickMatchDeckPreset preset)
        {
            return TryFromSerialized(payload, out preset, out _);
        }

        public static bool TryFromSerialized(
            string payload,
            out QuickMatchDeckPreset preset,
            out DeckPresetResult result)
        {
            if (!QuickMatchDeckPresetData.TryParseSerialized(
                    payload,
                    out QuickMatchDeckPresetData data,
                    out DeckPresetFailureReason failureReason,
                    out string errorMessage))
            {
                preset = null;
                result = DeckPresetResult.Fail(failureReason, errorMessage);
                return false;
            }

            return TryFromData(data, out preset, out result);
        }

        public static bool TryResolveCard(string unitHalfId, string terrainHalfId, out DualPurposeCardDefinition card)
        {
            return TryResolveCardInternal(unitHalfId, terrainHalfId, slotIndex: null, out card, out _);
        }

        /// <summary>
        /// Resolves any canonical card from a CardId ("CARD_01" or "CARD_UH_01_TH_12"),
        /// CuratedId ("CUR_01".."CUR_12"), or PairKey ("UH_01+TH_12").
        /// </summary>
        public static bool TryResolveCardById(string cardIdentifier, out DualPurposeCardDefinition card)
        {
            if (string.IsNullOrEmpty(cardIdentifier))
            {
                card = null;
                return false;
            }

            if (_canonicalByCardId.TryGetValue(cardIdentifier, out card))
            {
                return true;
            }

            if (CuratedCardCatalog.TryGetByCuratedId(cardIdentifier, out CuratedCardDefinition curated))
            {
                card = curated.Card;
                return true;
            }

            if (_canonicalByPairKey.TryGetValue(cardIdentifier, out card))
            {
                return true;
            }

            card = null;
            return false;
        }

        public DualPurposeCardDefinition GetSlot(int slotIndex)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slotIndex),
                    slotIndex,
                    $"Slot index must be within [0..{SlotCount - 1}].");
            }

            return _slots[slotIndex];
        }

        public bool TryGetSlot(int slotIndex, out DualPurposeCardDefinition card)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                card = null;
                return false;
            }

            card = _slots[slotIndex];
            return true;
        }

        public DeckSlotPair GetSlotPair(int slotIndex)
        {
            DualPurposeCardDefinition card = GetSlot(slotIndex);
            return new DeckSlotPair(card.UnitHalf.HalfId, card.TerrainHalf.HalfId);
        }

        public bool TryGetSlotPair(int slotIndex, out DeckSlotPair pair)
        {
            if (!TryGetSlot(slotIndex, out DualPurposeCardDefinition card))
            {
                pair = default;
                return false;
            }

            pair = new DeckSlotPair(card.UnitHalf.HalfId, card.TerrainHalf.HalfId);
            return true;
        }

        /// <summary>
        /// Replaces the card at <paramref name="slotIndex"/> (0..11) with any valid (UnitHalfId, TerrainHalfId) pair
        /// from the 144 combinations. Rejects invalid indices or unknown IDs without mutating the preset.
        /// </summary>
        public DeckPresetResult ReplaceSlot(int slotIndex, string unitHalfId, string terrainHalfId)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                return FailInvalidSlotIndex(slotIndex);
            }

            if (!TryResolveCardInternal(unitHalfId, terrainHalfId, slotIndex, out DualPurposeCardDefinition card, out DeckPresetResult failure))
            {
                return failure;
            }

            return ApplySlotMutation(slotIndex, card);
        }

        /// <summary>
        /// Replaces the card at <paramref name="slotIndex"/> (0..11) with a valid <see cref="DualPurposeCardDefinition"/>
        /// whose UnitHalf and TerrainHalf exist in <see cref="CardCatalog"/>.
        /// </summary>
        public DeckPresetResult ReplaceSlot(int slotIndex, DualPurposeCardDefinition card)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                return FailInvalidSlotIndex(slotIndex);
            }

            if (card == null || card.UnitHalf == null || card.TerrainHalf == null)
            {
                return DeckPresetResult.Fail(
                    DeckPresetFailureReason.InvalidCardDefinition,
                    "Card definition and its UnitHalf/TerrainHalf must not be null.",
                    slotIndex);
            }

            if (!TryResolveCardInternal(
                    card.UnitHalf.HalfId,
                    card.TerrainHalf.HalfId,
                    slotIndex,
                    out DualPurposeCardDefinition canonical,
                    out DeckPresetResult failure))
            {
                return failure;
            }

            return ApplySlotMutation(slotIndex, canonical);
        }

        /// <summary>
        /// Replaces the card at <paramref name="slotIndex"/> (0..11) with a curated card from <see cref="CuratedCardCatalog"/>.
        /// </summary>
        public DeckPresetResult ReplaceSlot(int slotIndex, CuratedCardDefinition curatedCard)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                return FailInvalidSlotIndex(slotIndex);
            }

            if (curatedCard == null || curatedCard.Card == null)
            {
                return DeckPresetResult.Fail(
                    DeckPresetFailureReason.InvalidCardDefinition,
                    "CuratedCardDefinition must not be null.",
                    slotIndex);
            }

            return ReplaceSlot(slotIndex, curatedCard.Card);
        }

        /// <summary>
        /// Replaces the card at <paramref name="slotIndex"/> (0..11) by CardId ("CARD_01", "CARD_UH_01_TH_12"),
        /// CuratedId ("CUR_01".."CUR_12"), or PairKey ("UH_01+TH_12").
        /// </summary>
        public DeckPresetResult ReplaceSlotById(int slotIndex, string cardIdentifier)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                return FailInvalidSlotIndex(slotIndex);
            }

            if (!TryResolveCardById(cardIdentifier, out DualPurposeCardDefinition card))
            {
                return DeckPresetResult.Fail(
                    DeckPresetFailureReason.InvalidCardIdentifier,
                    $"Unknown card identifier '{cardIdentifier ?? "<null>"}'.",
                    slotIndex);
            }

            return ApplySlotMutation(slotIndex, card);
        }

        public bool TryReplaceSlot(int slotIndex, string unitHalfId, string terrainHalfId, out DeckPresetResult result)
        {
            result = ReplaceSlot(slotIndex, unitHalfId, terrainHalfId);
            return result.Success;
        }

        public bool TryReplaceSlot(int slotIndex, DualPurposeCardDefinition card, out DeckPresetResult result)
        {
            result = ReplaceSlot(slotIndex, card);
            return result.Success;
        }

        public bool TryReplaceSlot(int slotIndex, CuratedCardDefinition curatedCard, out DeckPresetResult result)
        {
            result = ReplaceSlot(slotIndex, curatedCard);
            return result.Success;
        }

        public bool TryReplaceSlotById(int slotIndex, string cardIdentifier, out DeckPresetResult result)
        {
            result = ReplaceSlotById(slotIndex, cardIdentifier);
            return result.Success;
        }

        /// <summary>
        /// Atomically restores all 12 slots from an immutable <see cref="QuickMatchDeckPresetData"/> snapshot.
        /// If any validation error occurs (null data, slot count != 12, unknown/null IDs),
        /// returns a failure result and leaves the current preset completely unchanged.
        /// </summary>
        public DeckPresetResult Restore(QuickMatchDeckPresetData data)
        {
            if (!TryValidateAndResolveData(data, out DualPurposeCardDefinition[] resolved, out DeckPresetResult failure))
            {
                return failure;
            }

            Array.Copy(resolved, _slots, SlotCount);
            PresetChanged?.Invoke();
            return DeckPresetResult.Ok();
        }

        public bool TryRestore(QuickMatchDeckPresetData data, out DeckPresetResult result)
        {
            result = Restore(data);
            return result.Success;
        }

        /// <summary>
        /// Atomically restores all 12 slots from a pure-C# serialized string produced by <see cref="ExportSerialized"/>.
        /// Rejects malformed, short, oversized, or invalid-ID payloads without mutating the current preset.
        /// </summary>
        public DeckPresetResult RestoreFromSerialized(string payload)
        {
            if (!QuickMatchDeckPresetData.TryParseSerialized(
                    payload,
                    out QuickMatchDeckPresetData data,
                    out DeckPresetFailureReason failureReason,
                    out string errorMessage))
            {
                return DeckPresetResult.Fail(failureReason, errorMessage);
            }

            return Restore(data);
        }

        public bool TryRestoreFromSerialized(string payload, out DeckPresetResult result)
        {
            result = RestoreFromSerialized(payload);
            return result.Success;
        }

        /// <summary>
        /// Resets all 12 slots back to <see cref="CardCatalog.DefaultCards"/> (CARD_01..CARD_12).
        /// </summary>
        public void ResetToDefault()
        {
            ApplyDefaultSlots();
            PresetChanged?.Invoke();
        }

        /// <summary>
        /// Exports an immutable, I/O-free ID snapshot of the 12 slots.
        /// </summary>
        public QuickMatchDeckPresetData ExportData()
        {
            var pairs = new DeckSlotPair[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                DualPurposeCardDefinition card = _slots[i];
                pairs[i] = new DeckSlotPair(card.UnitHalf.HalfId, card.TerrainHalf.HalfId);
            }
            return new QuickMatchDeckPresetData(pairs);
        }

        /// <summary>
        /// Exports the 12 slots as a deterministic pure-C# string ("UH_01+TH_01;...;UH_12+TH_12").
        /// </summary>
        public string ExportSerialized()
        {
            return ExportData().Serialize();
        }

        /// <summary>
        /// Builds an independent 12-card deck list ready to pass to
        /// <see cref="BattleConfig.CreateQuickMatch"/> or <see cref="BattleSession.CreateQuickMatch"/>.
        /// Future edits to this preset will not mutate the returned list or active sessions.
        /// </summary>
        public IReadOnlyList<DualPurposeCardDefinition> BuildDeck()
        {
            var copy = new DualPurposeCardDefinition[SlotCount];
            Array.Copy(_slots, copy, SlotCount);
            return Array.AsReadOnly(copy);
        }

        public QuickMatchDeckPreset Clone()
        {
            return new QuickMatchDeckPreset(_slots);
        }

        private void ApplyDefaultSlots()
        {
            IReadOnlyList<DualPurposeCardDefinition> defaults = CardCatalog.DefaultCards;
            for (int i = 0; i < SlotCount; i++)
            {
                _slots[i] = defaults[i];
            }
        }

        private DeckPresetResult ApplySlotMutation(int slotIndex, DualPurposeCardDefinition card)
        {
            _slots[slotIndex] = card;
            PresetChanged?.Invoke();
            return DeckPresetResult.Ok();
        }

        private static bool IsValidSlotIndex(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SlotCount;
        }

        private static DeckPresetResult FailInvalidSlotIndex(int slotIndex)
        {
            return DeckPresetResult.Fail(
                DeckPresetFailureReason.InvalidSlotIndex,
                $"Slot index {slotIndex} is out of range [0..{SlotCount - 1}].",
                slotIndex);
        }

        private static bool TryValidateAndResolveData(
            QuickMatchDeckPresetData data,
            out DualPurposeCardDefinition[] resolved,
            out DeckPresetResult failure)
        {
            if (data == null)
            {
                resolved = null;
                failure = DeckPresetResult.Fail(
                    DeckPresetFailureReason.NullData,
                    "Preset data cannot be null.");
                return false;
            }

            IReadOnlyList<DeckSlotPair> slots = data.Slots;
            if (slots == null || slots.Count != SlotCount)
            {
                int actualCount = slots != null ? slots.Count : 0;
                resolved = null;
                failure = DeckPresetResult.Fail(
                    DeckPresetFailureReason.InvalidSlotCount,
                    $"Quick Match deck preset requires exactly {SlotCount} slots, got {actualCount}.");
                return false;
            }

            var staged = new DualPurposeCardDefinition[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                DeckSlotPair pair = slots[i];
                if (!TryResolveCardInternal(
                        pair.UnitHalfId,
                        pair.TerrainHalfId,
                        i,
                        out DualPurposeCardDefinition card,
                        out failure))
                {
                    resolved = null;
                    return false;
                }

                staged[i] = card;
            }

            resolved = staged;
            failure = null;
            return true;
        }

        private static bool TryResolveCardInternal(
            string unitHalfId,
            string terrainHalfId,
            int? slotIndex,
            out DualPurposeCardDefinition card,
            out DeckPresetResult failure)
        {
            if (!CardCatalog.TryGetUnitHalf(unitHalfId, out UnitHalfDefinition uh))
            {
                card = null;
                failure = DeckPresetResult.Fail(
                    DeckPresetFailureReason.InvalidUnitHalfId,
                    $"Unknown or empty UnitHalfId '{unitHalfId ?? "<null>"}'.",
                    slotIndex);
                return false;
            }

            if (!CardCatalog.TryGetTerrainHalf(terrainHalfId, out TerrainHalfDefinition th))
            {
                card = null;
                failure = DeckPresetResult.Fail(
                    DeckPresetFailureReason.InvalidTerrainHalfId,
                    $"Unknown or empty TerrainHalfId '{terrainHalfId ?? "<null>"}'.",
                    slotIndex);
                return false;
            }

            string pairKey = $"{uh.HalfId}+{th.HalfId}";
            if (!_canonicalByPairKey.TryGetValue(pairKey, out card))
            {
                card = CardCatalog.CreatePairedCard(uh, th);
            }

            failure = null;
            return true;
        }

        private static Dictionary<string, DualPurposeCardDefinition> BuildCanonicalByPairKey()
        {
            IReadOnlyList<DualPurposeCardDefinition> all144 = CardCatalog.GetAll144Cards();
            var map = new Dictionary<string, DualPurposeCardDefinition>(all144.Count, StringComparer.Ordinal);
            for (int i = 0; i < all144.Count; i++)
            {
                map[all144[i].PairKey] = all144[i];
            }

            IReadOnlyList<CuratedCardDefinition> curated = CuratedCardCatalog.All;
            for (int i = 0; i < curated.Count; i++)
            {
                map[curated[i].PairKey] = curated[i].Card;
            }

            return map;
        }

        private static Dictionary<string, DualPurposeCardDefinition> BuildCanonicalByCardId()
        {
            var map = new Dictionary<string, DualPurposeCardDefinition>(144, StringComparer.Ordinal);
            foreach (DualPurposeCardDefinition card in _canonicalByPairKey.Values)
            {
                map[card.CardId] = card;
            }
            return map;
        }
    }
}
