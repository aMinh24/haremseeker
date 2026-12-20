using System;

namespace Game.Core
{
    /// <summary>
    /// Which half of a Dual-Purpose Card is resolved when played onto a hex cell.
    /// </summary>
    public enum CardHalfType
    {
        Unit = 0,
        Terrain = 1
    }

    /// <summary>
    /// Targeting mode for a card half on the 20-hex board (DEMO-01 §5.1 &amp; §5.2).
    /// </summary>
    public enum CardTargetMode
    {
        Ally = 0,
        Enemy = 1,
        Tile = 2,
        EmptyTile = 3
    }

    /// <summary>
    /// Mechanical effect kind for the 12 UnitHalf modules (UH_01..UH_12).
    /// </summary>
    public enum UnitHalfEffectKind
    {
        AddBlock = 0,
        DirectDamage = 1,
        HealPercentMaxHp = 2,
        BuffCriticalHaste = 3,
        StarDial = 4,
        ConjureAdjacentTerrainDamage = 5,
        IronSkinBlockReflect = 6,
        DebuffControl = 7,
        CleanseInvincible = 8,
        DoubleTap = 9,
        SunDial = 10,
        RotCurseAoePoison = 11
    }

    /// <summary>
    /// Mechanical action category for the 12 TerrainHalf modules (TH_01..TH_12).
    /// </summary>
    public enum TerrainActionCategory
    {
        Transform = 0,
        LevelUp = 1,
        Trap = 2,
        LockOrBlock = 3,
        Displacement = 4,
        SummonSpirit = 5,
        Bombardment = 6,
        Watchtower = 7
    }

    /// <summary>
    /// Definition of a UnitHalf module (UH_01..UH_12) played onto an Ally or Enemy hero hex.
    /// </summary>
    public sealed class UnitHalfDefinition
    {
        public string HalfId { get; }
        public string Name { get; }
        public string Description { get; }
        public string IconKey { get; }
        public int Star { get; }
        public int EnergyCost { get; }
        public CardTargetMode TargetMode { get; }
        public CombatTargetSide TargetSide { get; }
        public UnitHalfEffectKind EffectKind { get; }
        public bool ActivationAttack { get; }
        public bool TriggersStarSkill { get; }
        public bool TriggersSunSkill { get; }
        public bool IsAoe { get; }
        public bool TriggersDoubleAction { get; }
        public bool CleanseDebuffs { get; }
        public bool ScalesWithAdjacentTerrain { get; }
        public int ParamA { get; }
        public int ParamB { get; }
        public int ParamC { get; }
        public string StatusId { get; }
        public int StatusDurationTurns { get; }

        public UnitHalfDefinition(
            string halfId,
            string name,
            string description,
            string iconKey,
            int star,
            int energyCost,
            CombatTargetSide targetSide,
            UnitHalfEffectKind effectKind,
            bool activationAttack = false,
            bool triggersStarSkill = false,
            bool triggersSunSkill = false,
            bool isAoe = false,
            bool triggersDoubleAction = false,
            bool cleanseDebuffs = false,
            bool scalesWithAdjacentTerrain = false,
            int paramA = 0,
            int paramB = 0,
            int paramC = 0,
            string statusId = null,
            int statusDurationTurns = 0)
        {
            HalfId = halfId ?? string.Empty;
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            IconKey = iconKey ?? string.Empty;
            Star = star;
            EnergyCost = energyCost;
            TargetSide = targetSide;
            TargetMode = targetSide == CombatTargetSide.Ally ? CardTargetMode.Ally : CardTargetMode.Enemy;
            EffectKind = effectKind;
            ActivationAttack = activationAttack;
            TriggersStarSkill = triggersStarSkill;
            TriggersSunSkill = triggersSunSkill;
            IsAoe = isAoe;
            TriggersDoubleAction = triggersDoubleAction;
            CleanseDebuffs = cleanseDebuffs;
            ScalesWithAdjacentTerrain = scalesWithAdjacentTerrain;
            ParamA = paramA;
            ParamB = paramB;
            ParamC = paramC;
            StatusId = statusId ?? string.Empty;
            StatusDurationTurns = statusDurationTurns;
        }
    }

    /// <summary>
    /// Definition of a TerrainHalf module (TH_01..TH_12) played onto a hex tile.
    /// </summary>
    public sealed class TerrainHalfDefinition
    {
        public string HalfId { get; }
        public string Name { get; }
        public string Description { get; }
        public string IconKey { get; }
        public int Star { get; }
        public int EnergyCost { get; }
        public CardTargetMode TargetMode { get; }
        public TerrainActionCategory ActionCategory { get; }
        public ElementType TransformElement { get; }
        public bool RequiresEmptyTile => TargetMode == CardTargetMode.EmptyTile;
        public bool DisallowPlainCell { get; }
        public bool LocksCell { get; }
        public bool IsAoe { get; }
        public int DurationTurns { get; }
        public int ParamA { get; }
        public int ParamB { get; }
        public int ParamC { get; }

        public TerrainHalfDefinition(
            string halfId,
            string name,
            string description,
            string iconKey,
            int star,
            int energyCost,
            CardTargetMode targetMode,
            TerrainActionCategory actionCategory,
            ElementType transformElement = ElementType.None,
            bool disallowPlainCell = false,
            bool locksCell = false,
            bool isAoe = false,
            int durationTurns = 0,
            int paramA = 0,
            int paramB = 0,
            int paramC = 0)
        {
            if (targetMode != CardTargetMode.Tile && targetMode != CardTargetMode.EmptyTile)
            {
                throw new ArgumentException("TerrainHalf TargetMode must be Tile or EmptyTile.", nameof(targetMode));
            }

            HalfId = halfId ?? string.Empty;
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            IconKey = iconKey ?? string.Empty;
            Star = star;
            EnergyCost = energyCost;
            TargetMode = targetMode;
            ActionCategory = actionCategory;
            TransformElement = transformElement;
            DisallowPlainCell = disallowPlainCell;
            LocksCell = locksCell;
            IsAoe = isAoe;
            DurationTurns = durationTurns;
            ParamA = paramA;
            ParamB = paramB;
            ParamC = paramC;
        }
    }

    /// <summary>
    /// Complete Dual-Purpose Card formed by pairing one UnitHalf and one TerrainHalf.
    /// Supports both the 12 default pairs (CARD_01..CARD_12) and all 144 cross-paired combinations.
    /// </summary>
    public sealed class DualPurposeCardDefinition
    {
        public string CardId { get; }
        public string PairKey { get; }
        public string Title { get; }
        public UnitHalfDefinition UnitHalf { get; }
        public TerrainHalfDefinition TerrainHalf { get; }
        public int Stars { get; }
        public int EnergyCost { get; }
        public int CardLoad { get; }
        public bool IsDefaultPair { get; }
        public bool BurnOnResolve { get; }

        public DualPurposeCardDefinition(
            string cardId,
            string title,
            UnitHalfDefinition unitHalf,
            TerrainHalfDefinition terrainHalf,
            bool isDefaultPair,
            int? overrideEnergyCost = null,
            bool burnOnResolve = false)
        {
            UnitHalf = unitHalf ?? throw new ArgumentNullException(nameof(unitHalf));
            TerrainHalf = terrainHalf ?? throw new ArgumentNullException(nameof(terrainHalf));
            CardId = cardId ?? throw new ArgumentNullException(nameof(cardId));
            PairKey = $"{unitHalf.HalfId}+{terrainHalf.HalfId}";
            Title = title ?? $"{unitHalf.Name} / {terrainHalf.Name}";
            Stars = Math.Max(unitHalf.Star, terrainHalf.Star);
            int rawCost = overrideEnergyCost ?? Math.Max(unitHalf.EnergyCost, terrainHalf.EnergyCost);
            EnergyCost = Math.Max(0, Math.Min(2, rawCost));
            CardLoad = unitHalf.Star + terrainHalf.Star;
            IsDefaultPair = isDefaultPair;
            BurnOnResolve = burnOnResolve;
        }
    }
}
