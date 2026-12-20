using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Catalog of the 12 UnitHalf modules (UH_01..UH_12), 12 TerrainHalf modules (TH_01..TH_12),
    /// the 12 default paired cards (CARD_01..CARD_12), and the full 12x12 = 144 cross-pair matrix.
    /// </summary>
    public static class CardCatalog
    {
        public static readonly UnitHalfDefinition Uh01 = new UnitHalfDefinition(
            "UH_01", "Guard Stance", "Grant Block to 1 Ally Hero.", "ico_uh_01",
            star: 1, energyCost: 1, CombatTargetSide.Ally, UnitHalfEffectKind.AddBlock,
            paramA: 10, statusId: "STATUS_BLOCK", statusDurationTurns: 1);

        public static readonly UnitHalfDefinition Uh02 = new UnitHalfDefinition(
            "UH_02", "Spark Slash", "Deal direct damage to 1 Enemy.", "ico_uh_02",
            star: 1, energyCost: 1, CombatTargetSide.Enemy, UnitHalfEffectKind.DirectDamage,
            paramA: 14);

        public static readonly UnitHalfDefinition Uh03 = new UnitHalfDefinition(
            "UH_03", "Vital Mist", "Heal % MaxHP for 1 Ally Hero.", "ico_uh_03",
            star: 1, energyCost: 1, CombatTargetSide.Ally, UnitHalfEffectKind.HealPercentMaxHp,
            paramA: 15);

        public static readonly UnitHalfDefinition Uh04 = new UnitHalfDefinition(
            "UH_04", "Gale Surge", "Apply Critical and Haste to 1 Ally Hero.", "ico_uh_04",
            star: 1, energyCost: 1, CombatTargetSide.Ally, UnitHalfEffectKind.BuffCriticalHaste,
            paramA: 25, paramB: 1, statusId: "STATUS_CRITICAL", statusDurationTurns: 1);

        public static readonly UnitHalfDefinition Uh05 = new UnitHalfDefinition(
            "UH_05", "Star Dial", "Immediately trigger Ally Hero's Star Skill.", "ico_uh_05",
            star: 2, energyCost: 0, CombatTargetSide.Ally, UnitHalfEffectKind.StarDial,
            triggersStarSkill: true);

        public static readonly UnitHalfDefinition Uh06 = new UnitHalfDefinition(
            "UH_06", "Conjure", "Attack 1 Enemy, scaling with adjacent same-element tiles.", "ico_uh_06",
            star: 2, energyCost: 1, CombatTargetSide.Enemy, UnitHalfEffectKind.ConjureAdjacentTerrainDamage,
            activationAttack: true, scalesWithAdjacentTerrain: true, paramA: 12, paramB: 5);

        public static readonly UnitHalfDefinition Uh07 = new UnitHalfDefinition(
            "UH_07", "Iron Skin", "Grant Block and Reflect to 1 Ally Hero.", "ico_uh_07",
            star: 2, energyCost: 1, CombatTargetSide.Ally, UnitHalfEffectKind.IronSkinBlockReflect,
            paramA: 14, statusId: "STATUS_REFLECT", statusDurationTurns: 1);

        public static readonly UnitHalfDefinition Uh08 = new UnitHalfDefinition(
            "UH_08", "Pinning Gale", "Apply Slow and Weak (or Daze) to 1 Enemy.", "ico_uh_08",
            star: 2, energyCost: 0, CombatTargetSide.Enemy, UnitHalfEffectKind.DebuffControl,
            paramA: 7, statusId: "STATUS_SLOW", statusDurationTurns: 2);

        public static readonly UnitHalfDefinition Uh09 = new UnitHalfDefinition(
            "UH_09", "Purify Ward", "Cleanse all Debuffs and grant Invincible for 1 turn.", "ico_uh_09",
            star: 2, energyCost: 1, CombatTargetSide.Ally, UnitHalfEffectKind.CleanseInvincible,
            cleanseDebuffs: true, statusId: "STATUS_INVINCIBLE", statusDurationTurns: 1);

        public static readonly UnitHalfDefinition Uh10 = new UnitHalfDefinition(
            "UH_10", "Double Tap", "Ally Hero performs default action twice this turn.", "ico_uh_10",
            star: 3, energyCost: 2, CombatTargetSide.Ally, UnitHalfEffectKind.DoubleTap,
            activationAttack: true, triggersDoubleAction: true, paramA: 2);

        public static readonly UnitHalfDefinition Uh11 = new UnitHalfDefinition(
            "UH_11", "Sun Dial", "Immediately trigger Ally Hero's Sun Skill (Ultimate).", "ico_uh_11",
            star: 3, energyCost: 2, CombatTargetSide.Ally, UnitHalfEffectKind.SunDial,
            triggersSunSkill: true);

        public static readonly UnitHalfDefinition Uh12 = new UnitHalfDefinition(
            "UH_12", "Rot Curse", "Apply AoE Poison to Enemy target and adjacent tiles.", "ico_uh_12",
            star: 3, energyCost: 1, CombatTargetSide.Enemy, UnitHalfEffectKind.RotCurseAoePoison,
            isAoe: true, paramA: 2, statusId: "STATUS_POISON", statusDurationTurns: 3);

        public static readonly TerrainHalfDefinition Th01 = new TerrainHalfDefinition(
            "TH_01", "Earth Hex", "Transform an empty tile into Earth terrain (Lv1).", "ico_hex_earth",
            star: 1, energyCost: 1, CardTargetMode.EmptyTile, TerrainActionCategory.Transform,
            transformElement: ElementType.Earth, paramA: 1);

        public static readonly TerrainHalfDefinition Th02 = new TerrainHalfDefinition(
            "TH_02", "Fire Hex", "Transform an empty tile into Fire terrain (Lv1).", "ico_hex_fire",
            star: 1, energyCost: 1, CardTargetMode.EmptyTile, TerrainActionCategory.Transform,
            transformElement: ElementType.Fire, paramA: 1);

        public static readonly TerrainHalfDefinition Th03 = new TerrainHalfDefinition(
            "TH_03", "Water Hex", "Transform an empty tile into Water terrain (Lv1).", "ico_hex_water",
            star: 1, energyCost: 1, CardTargetMode.EmptyTile, TerrainActionCategory.Transform,
            transformElement: ElementType.Water, paramA: 1);

        public static readonly TerrainHalfDefinition Th04 = new TerrainHalfDefinition(
            "TH_04", "Wind Hex", "Transform an empty tile into Wind terrain (Lv1).", "ico_hex_wind",
            star: 1, energyCost: 1, CardTargetMode.EmptyTile, TerrainActionCategory.Transform,
            transformElement: ElementType.Wind, paramA: 1);

        public static readonly TerrainHalfDefinition Th05 = new TerrainHalfDefinition(
            "TH_05", "Terrain Upgrade", "Upgrade a terrain tile from Lv1 to Lv2.", "ico_hex_spirit",
            star: 1, energyCost: 0, CardTargetMode.Tile, TerrainActionCategory.LevelUp,
            paramA: 1);

        public static readonly TerrainHalfDefinition Th06 = new TerrainHalfDefinition(
            "TH_06", "Bomb Trap", "Place a BombTrap onto an empty tile (AoE damage on detonate).", "ico_hex_trap",
            star: 2, energyCost: 1, CardTargetMode.EmptyTile, TerrainActionCategory.Trap,
            isAoe: true, durationTurns: 2, paramA: 16);

        public static readonly TerrainHalfDefinition Th07 = new TerrainHalfDefinition(
            "TH_07", "Seal Hex", "Lock an empty tile, blocking cards and movement.", "ico_hex_lock",
            star: 2, energyCost: 1, CardTargetMode.EmptyTile, TerrainActionCategory.LockOrBlock,
            locksCell: true, durationTurns: 2);

        public static readonly TerrainHalfDefinition Th08 = new TerrainHalfDefinition(
            "TH_08", "Tactical Swap", "Swap or teleport a Hero to the target tile.", "ico_hex_neutral",
            star: 2, energyCost: 0, CardTargetMode.Tile, TerrainActionCategory.Displacement);

        public static readonly TerrainHalfDefinition Th09 = new TerrainHalfDefinition(
            "TH_09", "Resonance Shift", "Align tile to adjacent Hero element (or flatten to None).", "ico_hex_wind",
            star: 2, energyCost: 1, CardTargetMode.Tile, TerrainActionCategory.Transform);

        public static readonly TerrainHalfDefinition Th10 = new TerrainHalfDefinition(
            "TH_10", "Spirit Call", "Summon an elemental Spirit matching a non-plain empty tile.", "ico_hex_spirit",
            star: 3, energyCost: 2, CardTargetMode.EmptyTile, TerrainActionCategory.SummonSpirit,
            disallowPlainCell: true, durationTurns: 2);

        public static readonly TerrainHalfDefinition Th11 = new TerrainHalfDefinition(
            "TH_11", "Bombardment", "Deal AoE damage around target tile and flatten to None.", "ico_hex_tower",
            star: 3, energyCost: 2, CardTargetMode.Tile, TerrainActionCategory.Bombardment,
            isAoe: true, paramA: 20);

        public static readonly TerrainHalfDefinition Th12 = new TerrainHalfDefinition(
            "TH_12", "Watchtower", "Place a Watchtower on an empty tile for 2 turns.", "ico_hex_tower",
            star: 3, energyCost: 1, CardTargetMode.EmptyTile, TerrainActionCategory.Watchtower,
            durationTurns: 2, paramA: 10);

        private static readonly UnitHalfDefinition[] _unitHalves =
        {
            Uh01, Uh02, Uh03, Uh04, Uh05, Uh06, Uh07, Uh08, Uh09, Uh10, Uh11, Uh12
        };

        private static readonly TerrainHalfDefinition[] _terrainHalves =
        {
            Th01, Th02, Th03, Th04, Th05, Th06, Th07, Th08, Th09, Th10, Th11, Th12
        };

        private static readonly string[] DefaultCardTitles =
        {
            "Bastion Step",
            "Ember Strike",
            "Dew Blessing",
            "Gale Lunge",
            "Star Conduit",
            "Crystal Prism",
            "Mirror Ward",
            "Snare Sigil",
            "Pure Sky",
            "Twin Fang",
            "Solar Zenith",
            "Venom Bloom"
        };

        private static readonly Dictionary<string, UnitHalfDefinition> _uhById = BuildUnitHalfMap();
        private static readonly Dictionary<string, TerrainHalfDefinition> _thById = BuildTerrainHalfMap();
        private static readonly DualPurposeCardDefinition[] _default12Cards = BuildDefault12Cards();
        private static readonly Dictionary<string, DualPurposeCardDefinition> _defaultById = BuildDefaultCardMap();
        private static readonly DualPurposeCardDefinition[] _all144Cards = BuildAll144Cards();

        public static IReadOnlyList<UnitHalfDefinition> UnitHalves => _unitHalves;
        public static IReadOnlyList<TerrainHalfDefinition> TerrainHalves => _terrainHalves;
        public static IReadOnlyList<DualPurposeCardDefinition> DefaultCards => _default12Cards;

        public static bool TryGetUnitHalf(string halfId, out UnitHalfDefinition unitHalf)
        {
            if (string.IsNullOrEmpty(halfId))
            {
                unitHalf = null;
                return false;
            }
            return _uhById.TryGetValue(halfId, out unitHalf);
        }

        public static bool TryGetTerrainHalf(string halfId, out TerrainHalfDefinition terrainHalf)
        {
            if (string.IsNullOrEmpty(halfId))
            {
                terrainHalf = null;
                return false;
            }
            return _thById.TryGetValue(halfId, out terrainHalf);
        }

        public static bool TryGetDefaultCard(string cardId, out DualPurposeCardDefinition card)
        {
            if (string.IsNullOrEmpty(cardId))
            {
                card = null;
                return false;
            }
            return _defaultById.TryGetValue(cardId, out card);
        }

        /// <summary>
        /// Creates a paired Dual-Purpose Card from any (UH_i, TH_j) IDs.
        /// Matching diagonal pairs (UH_i, TH_i) resolve to the canonical CARD_01..CARD_12 definitions.
        /// </summary>
        public static DualPurposeCardDefinition CreatePairedCard(string unitHalfId, string terrainHalfId)
        {
            if (!TryGetUnitHalf(unitHalfId, out UnitHalfDefinition uh))
            {
                throw new KeyNotFoundException($"Unknown UnitHalf id '{unitHalfId}'.");
            }

            if (!TryGetTerrainHalf(terrainHalfId, out TerrainHalfDefinition th))
            {
                throw new KeyNotFoundException($"Unknown TerrainHalf id '{terrainHalfId}'.");
            }

            return CreatePairedCard(uh, th);
        }

        /// <summary>
        /// Creates a paired Dual-Purpose Card from any (UH_i, TH_j) definitions.
        /// </summary>
        public static DualPurposeCardDefinition CreatePairedCard(UnitHalfDefinition unitHalf, TerrainHalfDefinition terrainHalf)
        {
            if (unitHalf == null) throw new ArgumentNullException(nameof(unitHalf));
            if (terrainHalf == null) throw new ArgumentNullException(nameof(terrainHalf));

            int uhIndex = Array.IndexOf(_unitHalves, unitHalf);
            int thIndex = Array.IndexOf(_terrainHalves, terrainHalf);
            if (uhIndex >= 0 && uhIndex == thIndex)
            {
                return _default12Cards[uhIndex];
            }

            string cardId = $"CARD_{unitHalf.HalfId}_{terrainHalf.HalfId}";
            string title = $"{unitHalf.Name} / {terrainHalf.Name}";
            return new DualPurposeCardDefinition(cardId, title, unitHalf, terrainHalf, isDefaultPair: false);
        }

        /// <summary>
        /// Returns all 12 x 12 = 144 paired card combinations (UH_i, TH_j).
        /// </summary>
        public static IReadOnlyList<DualPurposeCardDefinition> GetAll144Cards()
        {
            return _all144Cards;
        }

        private static Dictionary<string, UnitHalfDefinition> BuildUnitHalfMap()
        {
            var dict = new Dictionary<string, UnitHalfDefinition>(_unitHalves.Length, StringComparer.Ordinal);
            for (int i = 0; i < _unitHalves.Length; i++)
            {
                dict.Add(_unitHalves[i].HalfId, _unitHalves[i]);
            }
            return dict;
        }

        private static Dictionary<string, TerrainHalfDefinition> BuildTerrainHalfMap()
        {
            var dict = new Dictionary<string, TerrainHalfDefinition>(_terrainHalves.Length, StringComparer.Ordinal);
            for (int i = 0; i < _terrainHalves.Length; i++)
            {
                dict.Add(_terrainHalves[i].HalfId, _terrainHalves[i]);
            }
            return dict;
        }

        private static DualPurposeCardDefinition[] BuildDefault12Cards()
        {
            var cards = new DualPurposeCardDefinition[12];
            for (int i = 0; i < 12; i++)
            {
                string cardId = $"CARD_{(i + 1):D2}";
                cards[i] = new DualPurposeCardDefinition(
                    cardId,
                    DefaultCardTitles[i],
                    _unitHalves[i],
                    _terrainHalves[i],
                    isDefaultPair: true);
            }
            return cards;
        }

        private static Dictionary<string, DualPurposeCardDefinition> BuildDefaultCardMap()
        {
            var dict = new Dictionary<string, DualPurposeCardDefinition>(_default12Cards.Length, StringComparer.Ordinal);
            for (int i = 0; i < _default12Cards.Length; i++)
            {
                dict.Add(_default12Cards[i].CardId, _default12Cards[i]);
            }
            return dict;
        }

        private static DualPurposeCardDefinition[] BuildAll144Cards()
        {
            var cards = new DualPurposeCardDefinition[144];
            int idx = 0;
            for (int u = 0; u < _unitHalves.Length; u++)
            {
                for (int t = 0; t < _terrainHalves.Length; t++)
                {
                    cards[idx++] = CreatePairedCard(_unitHalves[u], _terrainHalves[t]);
                }
            }
            return cards;
        }
    }
}
