using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Single stat modifier entry provided by a terrain definition.
    /// </summary>
    public sealed class TerrainEffectStat
    {
        public CellEffectType EffectType { get; }
        public int Value { get; }
        public bool IsPercent { get; }

        public TerrainEffectStat(CellEffectType effectType, int value, bool isPercent)
        {
            EffectType = effectType;
            Value = value;
            IsPercent = isPercent;
        }
    }

    /// <summary>
    /// Static definition for a terrain cell configuration (H-01..H-13 in CORE-01).
    /// </summary>
    public sealed class TerrainDefinition
    {
        public string CellId { get; }
        public ElementType SupportElement { get; }
        public ElementType ConflictElement { get; }
        public int Level { get; }
        public CellEffectType PrimaryEffectType { get; }
        public TerrainEffectStat[] SupportEffectsByUnitStar { get; }
        public TerrainEffectStat ConflictEffect { get; }

        public TerrainDefinition(
            string cellId,
            ElementType supportElement,
            ElementType conflictElement,
            int level,
            CellEffectType primaryEffectType,
            TerrainEffectStat[] supportEffectsByUnitStar = null,
            TerrainEffectStat conflictEffect = null)
        {
            CellId = cellId ?? "H-01";
            SupportElement = supportElement;
            ConflictElement = conflictElement;
            Level = level;
            PrimaryEffectType = primaryEffectType;
            SupportEffectsByUnitStar = supportEffectsByUnitStar ?? Array.Empty<TerrainEffectStat>();
            ConflictEffect = conflictEffect;
        }
    }

    /// <summary>
    /// Default catalog of terrain definitions for Level 0 (Plain) and Level 1..2 elemental tiles.
    /// </summary>
    public static class TerrainCatalog
    {
        public static readonly TerrainDefinition Plain = new TerrainDefinition(
            "H-01", ElementType.None, ElementType.None, 0, CellEffectType.None);

        public static readonly TerrainDefinition EarthLv1 = new TerrainDefinition(
            "H-02", ElementType.Earth, ElementCounterRules.GetConflictElement(ElementType.Earth), 1,
            CellEffectType.BlockAddDefenceAtActionPhase,
            new[]
            {
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 2, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 3, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 4, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 5, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 6, false)
            },
            new TerrainEffectStat(CellEffectType.DamageWhileBeingAttacked, 5, true));

        public static readonly TerrainDefinition EarthLv2 = new TerrainDefinition(
            "H-03", ElementType.Earth, ElementCounterRules.GetConflictElement(ElementType.Earth), 2,
            CellEffectType.BlockAddDefenceAtActionPhase,
            new[]
            {
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 4, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 6, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 8, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 10, false),
                new TerrainEffectStat(CellEffectType.BlockAddDefenceAtActionPhase, 12, false)
            },
            new TerrainEffectStat(CellEffectType.DamageWhileBeingAttacked, 10, true));

        public static readonly TerrainDefinition WaterLv1 = new TerrainDefinition(
            "H-06", ElementType.Water, ElementCounterRules.GetConflictElement(ElementType.Water), 1,
            CellEffectType.HpEarnAtActionPhase,
            new[]
            {
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 3, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 4, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 5, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 6, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 7, true)
            },
            new TerrainEffectStat(CellEffectType.HpLoseAtActionPhase, 5, true));

        public static readonly TerrainDefinition WaterLv2 = new TerrainDefinition(
            "H-07", ElementType.Water, ElementCounterRules.GetConflictElement(ElementType.Water), 2,
            CellEffectType.HpEarnAtActionPhase,
            new[]
            {
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 6, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 8, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 10, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 12, true),
                new TerrainEffectStat(CellEffectType.HpEarnAtActionPhase, 14, true)
            },
            new TerrainEffectStat(CellEffectType.HpLoseAtActionPhase, 10, true));

        public static readonly TerrainDefinition FireLv1 = new TerrainDefinition(
            "H-10", ElementType.Fire, ElementCounterRules.GetConflictElement(ElementType.Fire), 1,
            CellEffectType.Attack,
            new[]
            {
                new TerrainEffectStat(CellEffectType.Attack, 7, true),
                new TerrainEffectStat(CellEffectType.Attack, 9, true),
                new TerrainEffectStat(CellEffectType.Attack, 9, true),
                new TerrainEffectStat(CellEffectType.Attack, 10, true),
                new TerrainEffectStat(CellEffectType.Attack, 11, true)
            },
            new TerrainEffectStat(CellEffectType.Attack, -5, true));

        public static readonly TerrainDefinition FireLv2 = new TerrainDefinition(
            "H-11", ElementType.Fire, ElementCounterRules.GetConflictElement(ElementType.Fire), 2,
            CellEffectType.Attack,
            new[]
            {
                new TerrainEffectStat(CellEffectType.Attack, 14, true),
                new TerrainEffectStat(CellEffectType.Attack, 16, true),
                new TerrainEffectStat(CellEffectType.Attack, 18, true),
                new TerrainEffectStat(CellEffectType.Attack, 20, true),
                new TerrainEffectStat(CellEffectType.Attack, 22, true)
            },
            new TerrainEffectStat(CellEffectType.Attack, -10, true));

        public static readonly TerrainDefinition WindLv1 = new TerrainDefinition(
            "H-12", ElementType.Wind, ElementCounterRules.GetConflictElement(ElementType.Wind), 1,
            CellEffectType.Speed,
            new[]
            {
                new TerrainEffectStat(CellEffectType.Speed, 7, true),
                new TerrainEffectStat(CellEffectType.Speed, 8, true),
                new TerrainEffectStat(CellEffectType.Speed, 9, true),
                new TerrainEffectStat(CellEffectType.Speed, 10, true),
                new TerrainEffectStat(CellEffectType.Speed, 11, true)
            },
            new TerrainEffectStat(CellEffectType.Speed, -8, true));

        public static readonly TerrainDefinition WindLv2 = new TerrainDefinition(
            "H-13", ElementType.Wind, ElementCounterRules.GetConflictElement(ElementType.Wind), 2,
            CellEffectType.Speed,
            new[]
            {
                new TerrainEffectStat(CellEffectType.Speed, 14, true),
                new TerrainEffectStat(CellEffectType.Speed, 16, true),
                new TerrainEffectStat(CellEffectType.Speed, 18, true),
                new TerrainEffectStat(CellEffectType.Speed, 20, true),
                new TerrainEffectStat(CellEffectType.Speed, 22, true)
            },
            new TerrainEffectStat(CellEffectType.Speed, -16, true));

        private static readonly Dictionary<string, TerrainDefinition> _byId = new Dictionary<string, TerrainDefinition>(StringComparer.Ordinal)
        {
            { Plain.CellId, Plain },
            { EarthLv1.CellId, EarthLv1 },
            { EarthLv2.CellId, EarthLv2 },
            { WaterLv1.CellId, WaterLv1 },
            { WaterLv2.CellId, WaterLv2 },
            { FireLv1.CellId, FireLv1 },
            { FireLv2.CellId, FireLv2 },
            { WindLv1.CellId, WindLv1 },
            { WindLv2.CellId, WindLv2 }
        };

        public static IReadOnlyDictionary<string, TerrainDefinition> DefaultById => _byId;

        /// <summary>
        /// Resolves a built-in terrain definition for an element and level (clamped 1..2 for elemental, 0 for None).
        /// </summary>
        public static TerrainDefinition GetByElementAndLevel(ElementType element, int level)
        {
            if (element == ElementType.None || level <= 0)
            {
                return Plain;
            }

            int clampedLevel = level >= 2 ? 2 : 1;
            switch (element)
            {
                case ElementType.Earth:
                    return clampedLevel == 2 ? EarthLv2 : EarthLv1;
                case ElementType.Water:
                    return clampedLevel == 2 ? WaterLv2 : WaterLv1;
                case ElementType.Fire:
                    return clampedLevel == 2 ? FireLv2 : FireLv1;
                case ElementType.Wind:
                    return clampedLevel == 2 ? WindLv2 : WindLv1;
                default:
                    return Plain;
            }
        }
    }

    /// <summary>
    /// Trap state placed on a hex cell (e.g., BombTrap from TH_06).
    /// </summary>
    public sealed class HexTrapState
    {
        public string TrapId { get; }
        public int OwnerSide { get; }
        public int TurnsRemaining { get; set; }
        public int BaseDamage { get; }
        public int BonusElementDamage { get; }

        public HexTrapState(string trapId, int ownerSide, int turnsRemaining, int baseDamage, int bonusElementDamage = 0)
        {
            TrapId = trapId ?? string.Empty;
            OwnerSide = ownerSide;
            TurnsRemaining = turnsRemaining;
            BaseDamage = baseDamage;
            BonusElementDamage = bonusElementDamage;
        }
    }

    /// <summary>
    /// Summoned Spirit state bound to a hex cell (TH_10).
    /// </summary>
    public sealed class HexSpiritState
    {
        public ElementType Element { get; }
        public int OwnerSide { get; }
        public int TurnsRemaining { get; set; }

        public HexSpiritState(ElementType element, int ownerSide, int turnsRemaining)
        {
            Element = element;
            OwnerSide = ownerSide;
            TurnsRemaining = turnsRemaining;
        }
    }

    /// <summary>
    /// Watchtower / Totem structure state placed on a hex cell (TH_12).
    /// </summary>
    public sealed class HexStructureState
    {
        public string StructureId { get; }
        public int OwnerSide { get; }
        public int TurnsRemaining { get; set; }

        public HexStructureState(string structureId, int ownerSide, int turnsRemaining)
        {
            StructureId = structureId ?? string.Empty;
            OwnerSide = ownerSide;
            TurnsRemaining = turnsRemaining;
        }
    }

    /// <summary>
    /// Runtime state of a single hex cell on the 20-hex board.
    /// </summary>
    public sealed class HexCellState
    {
        public HexCoord Coord { get; }
        public TerrainDefinition Terrain { get; set; }
        public string OccupantUnitId { get; set; }
        public bool IsLocked { get; set; }
        public int PreventCardTurns { get; set; }
        public int DoubleEffectTurns { get; set; }
        public HexTrapState Trap { get; set; }
        public HexSpiritState Spirit { get; set; }
        public HexStructureState Structure { get; set; }

        public ElementType Element => Terrain != null ? Terrain.SupportElement : ElementType.None;
        public int Level => Terrain != null ? Terrain.Level : 0;
        public CellEffectType EffectType => Terrain != null ? Terrain.PrimaryEffectType : CellEffectType.None;
        public bool HasOccupantUnit => !string.IsNullOrEmpty(OccupantUnitId);
        public bool HasTrapOrSpirit => Trap != null || Spirit != null;
        public bool HasSpawnedObject => Trap != null || Spirit != null || Structure != null;

        public bool IsAvailableForSpawn =>
            !HasOccupantUnit &&
            !IsLocked &&
            PreventCardTurns < 1 &&
            DoubleEffectTurns < 1 &&
            !HasSpawnedObject;

        public HexCellState(HexCoord coord, TerrainDefinition plainTerrain)
        {
            Coord = coord;
            Terrain = plainTerrain ?? TerrainCatalog.Plain;
        }
    }

    /// <summary>
    /// Aggregated terrain stat modifiers computed for a unit.
    /// </summary>
    public sealed class TerrainModifierSummary
    {
        public int BonusAtk { get; set; }
        public int BonusMaxHp { get; set; }
        public int BonusSpd { get; set; }
        public int RecoverHpPerTurn { get; set; }
        public int TerrainBlock { get; set; }
        public int IncomingDamagePercent { get; set; }
    }
}
