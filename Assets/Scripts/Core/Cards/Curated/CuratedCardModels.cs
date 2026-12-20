using System;

namespace Game.Core
{
    /// <summary>
    /// Tactical archetypes for the 12 curated cross-paired Dual-Purpose Cards (CARD-01).
    /// </summary>
    public enum CuratedCardGroup
    {
        DefenseSustain = 0,
        ControlPoison = 1,
        TerrainResonance = 2
    }

    /// <summary>
    /// Curated cross-paired Dual-Purpose Card metadata paired with the canonical
    /// <see cref="DualPurposeCardDefinition"/> produced by <see cref="CardCatalog.CreatePairedCard(string, string)"/>.
    /// </summary>
    public sealed class CuratedCardDefinition
    {
        public string CuratedId { get; }
        public CuratedCardGroup Group { get; }
        public string UnitHalfId => Card.UnitHalf.HalfId;
        public string TerrainHalfId => Card.TerrainHalf.HalfId;
        public string PairKey => Card.PairKey;
        public string CardId => Card.CardId;
        public int Stars => Card.Stars;
        public int EnergyCost => Card.EnergyCost;
        public int CardLoad => Card.CardLoad;
        public string NameEn { get; }
        public string NameVi { get; }
        public string UnitEffectEn { get; }
        public string UnitEffectVi { get; }
        public string TerrainEffectEn { get; }
        public string TerrainEffectVi { get; }
        public string DescriptionEn { get; }
        public string DescriptionVi { get; }
        public DualPurposeCardDefinition Card { get; }

        public CuratedCardDefinition(
            string curatedId,
            CuratedCardGroup group,
            string unitHalfId,
            string terrainHalfId,
            string nameEn,
            string nameVi,
            string unitEffectEn,
            string unitEffectVi,
            string terrainEffectEn,
            string terrainEffectVi)
        {
            if (string.IsNullOrWhiteSpace(curatedId))
            {
                throw new ArgumentException("CuratedId must not be null or whitespace.", nameof(curatedId));
            }

            Card = CardCatalog.CreatePairedCard(unitHalfId, terrainHalfId);
            if (Card.IsDefaultPair)
            {
                throw new ArgumentException(
                    $"Curated card '{curatedId}' cannot reuse default diagonal pair '{Card.PairKey}'.");
            }

            CuratedId = curatedId;
            Group = group;
            NameEn = nameEn ?? throw new ArgumentNullException(nameof(nameEn));
            NameVi = nameVi ?? throw new ArgumentNullException(nameof(nameVi));
            UnitEffectEn = unitEffectEn ?? throw new ArgumentNullException(nameof(unitEffectEn));
            UnitEffectVi = unitEffectVi ?? throw new ArgumentNullException(nameof(unitEffectVi));
            TerrainEffectEn = terrainEffectEn ?? throw new ArgumentNullException(nameof(terrainEffectEn));
            TerrainEffectVi = terrainEffectVi ?? throw new ArgumentNullException(nameof(terrainEffectVi));
            DescriptionEn = $"Unit: {UnitEffectEn} | Terrain: {TerrainEffectEn}";
            DescriptionVi = $"Tướng: {UnitEffectVi} | Địa hình: {TerrainEffectVi}";
        }

        public string GetName(bool vietnamese = false) => vietnamese ? NameVi : NameEn;

        public string GetDescription(bool vietnamese = false) => vietnamese ? DescriptionVi : DescriptionEn;
    }
}
