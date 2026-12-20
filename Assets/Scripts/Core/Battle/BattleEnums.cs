namespace Game.Core
{
    /// <summary>
    /// Faction side of a unit on the 20-hex board.
    /// </summary>
    public enum BattleSide
    {
        Ally = 0,
        Enemy = 1
    }

    /// <summary>
    /// Current phase of the deterministic turn state machine.
    /// </summary>
    public enum BattlePhase
    {
        NotStarted = 0,
        EnemyIntent = 1,
        PlayerTurn = 2,
        EnemyTurn = 3,
        TowerTick = 4,
        EndOfTurnTick = 5,
        Ended = 6
    }

    /// <summary>
    /// Match outcome state.
    /// </summary>
    public enum BattleOutcome
    {
        Ongoing = 0,
        Victory = 1,
        Defeat = 2,
        Draw = 3
    }

    /// <summary>
    /// Core combat status effects aligned with DEMO-01 §7 and CORE-05.
    /// </summary>
    public enum BattleStatusType
    {
        Block = 0,
        Cover = 1,
        Taunt = 2,
        Haste = 3,
        Warcry = 4,
        Critical = 5,
        Regen = 6,
        Reflect = 7,
        Invincible = 8,
        Slow = 9,
        Weak = 10,
        Poison = 11,
        Daze = 12
    }

    /// <summary>
    /// Category of an enemy's telegraphed intent for the current turn.
    /// </summary>
    public enum EnemyIntentKind
    {
        Attack = 0,
        Defend = 1,
        AttackAndBlock = 2,
        AttackAndDebuff = 3,
        Buff = 4
    }

    /// <summary>
    /// Explicit rejection reasons when validating or executing a battle command.
    /// </summary>
    public enum CardPlayFailureReason
    {
        None = 0,
        BattleNotActive = 1,
        BattleAlreadyEnded = 2,
        CardNotInHand = 3,
        InsufficientEnergy = 4,
        InvalidHexCoord = 5,
        CellLocked = 6,
        CellPrevented = 7,
        HalfMismatch = 8,
        TargetMissingOrDead = 9,
        WrongTargetFaction = 10,
        TileNotEmpty = 11,
        PlainTileDisallowed = 12,
        InvalidTerrainTarget = 13,
        NoLivingSourceUnit = 14,
        InvalidSourceUnit = 15
    }

    /// <summary>
    /// Event action types recorded in deterministic BattleLogEntry entries.
    /// </summary>
    public enum BattleLogAction
    {
        BattleStarted = 0,
        TurnStarted = 1,
        IntentRevealed = 2,
        CardDrawn = 3,
        DeckReshuffled = 4,
        CardPlayed = 5,
        DamageDealt = 6,
        UnitHealed = 7,
        BlockAdded = 8,
        StatusApplied = 9,
        StatusRemoved = 10,
        StatusTicked = 11,
        TerrainChanged = 12,
        TrapPlaced = 13,
        TrapDetonated = 14,
        SpiritSummoned = 15,
        SpiritTriggered = 16,
        WatchtowerPlaced = 17,
        WatchtowerTriggered = 18,
        CellLockChanged = 19,
        UnitMoved = 20,
        UnitDied = 21,
        EnemyAction = 22,
        EnemyActionSkipped = 23,
        TowerTriggered = 24,
        PassiveTriggered = 25,
        EnergyChanged = 26,
        TurnEnded = 27,
        BattleEnded = 28,
        SubUnitSummoned = 29
    }
}
