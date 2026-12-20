namespace Game.Core.Run
{
    /// <summary>
    /// Fixed 5-node Mini-Roguelike Run progression sequence (DEMO-01 §6).
    /// </summary>
    public enum RunNodeType
    {
        Combat = 0,
        PowerReward = 1,
        Camp = 2,
        EliteCombat = 3,
        BossCombat = 4
    }

    /// <summary>
    /// Lifecycle state of an individual node on the 5-node run map.
    /// </summary>
    public enum RunNodeStatus
    {
        Locked = 0,
        Available = 1,
        InProgress = 2,
        Cleared = 3,
        Failed = 4
    }

    /// <summary>
    /// Overall lifecycle state of the Mini-Roguelike Run.
    /// </summary>
    public enum RunStatus
    {
        InProgress = 0,
        Victory = 1,
        Defeat = 2,
        Abandoned = 3
    }

    /// <summary>
    /// Trigger hooks for the 6 Data-Driven Powers (DEMO-01 §6 / CORE-05).
    /// </summary>
    public enum PowerTriggerType
    {
        OnTerrainChanged = 0,
        OnStatusApplied = 1,
        OnTurnStart = 2,
        OnUnitCardPlayed = 3,
        OnBattleStart = 4,
        OnEnvTowerTriggered = 5
    }

    /// <summary>
    /// Kind of pending player decision blocking progression until resolved or skipped.
    /// </summary>
    public enum RunChoiceKind
    {
        None = 0,
        CardReward = 1,
        PowerReward = 2,
        Camp = 3,
        EliteReward = 4
    }

    /// <summary>
    /// Payload type for a single reward option inside a 3-choice offer.
    /// </summary>
    public enum RunRewardOptionKind
    {
        Card = 0,
        Power = 1
    }

    /// <summary>
    /// Action taken at the Node 3 Camp / Rest node.
    /// </summary>
    public enum CampActionKind
    {
        None = 0,
        Heal = 1,
        RemoveCard = 2,
        Skipped = 3
    }

    /// <summary>
    /// Explicit rejection reasons returned by <see cref="IRunController"/> operations.
    /// </summary>
    public enum RunFailureReason
    {
        None = 0,
        RunNotInProgress = 1,
        InvalidNodeIndex = 2,
        NodeLocked = 3,
        NodeAlreadyCleared = 4,
        NodeAlreadyFailed = 5,
        NodeAlreadyInProgress = 6,
        PendingChoiceActive = 7,
        NoActiveBattleNode = 8,
        NoPendingChoice = 9,
        WrongChoiceKind = 10,
        InvalidChoiceIndex = 11,
        PowerAlreadyAcquired = 12,
        DeckEmpty = 13,
        BelowMinDeckSize = 14,
        InvalidCardSelection = 15,
        InvalidBattleResult = 16,
        InvalidConfig = 17
    }
}
