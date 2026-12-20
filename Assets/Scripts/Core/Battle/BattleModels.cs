using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Immutable snapshot of an active status effect on a unit.
    /// </summary>
    public sealed class StatusSnapshot
    {
        public BattleStatusType Type { get; }
        public int RemainingTurns { get; }
        public int Value { get; }

        public StatusSnapshot(BattleStatusType type, int remainingTurns, int value)
        {
            Type = type;
            RemainingTurns = remainingTurns;
            Value = value;
        }
    }

    /// <summary>
    /// Runtime instance of a Dual-Purpose Card in the deck, hand, or discard pile.
    /// </summary>
    public sealed class CardInstance
    {
        public string InstanceId { get; }
        public DualPurposeCardDefinition Definition { get; }
        public bool IsRetained { get; set; }

        public CardInstance(string instanceId, DualPurposeCardDefinition definition, bool isRetained = false)
        {
            InstanceId = instanceId ?? throw new ArgumentNullException(nameof(instanceId));
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            IsRetained = isRetained;
        }
    }

    /// <summary>
    /// Immutable preview of a card instance for state snapshots.
    /// </summary>
    public sealed class CardInstanceSnapshot
    {
        public string InstanceId { get; }
        public string CardId { get; }
        public string Title { get; }
        public int EnergyCost { get; }
        public int Stars { get; }
        public bool IsRetained { get; }
        public DualPurposeCardDefinition Definition { get; }

        public CardInstanceSnapshot(CardInstance source)
        {
            InstanceId = source.InstanceId;
            CardId = source.Definition.CardId;
            Title = source.Definition.Title;
            EnergyCost = source.Definition.EnergyCost;
            Stars = source.Definition.Stars;
            IsRetained = source.IsRetained;
            Definition = source.Definition;
        }
    }

    /// <summary>
    /// Immutable snapshot of a unit (Ally Hero or Enemy) on the battlefield.
    /// </summary>
    public sealed class BattleUnitSnapshot
    {
        public string UnitId { get; }
        public string DefinitionId { get; }
        public string Name { get; }
        public string Role { get; }
        public BattleSide Side { get; }
        public ElementType Element { get; }
        public int Stars { get; }
        public bool IsBoss { get; }
        public HexCoord Coord { get; }
        public int MaxHp { get; }
        public int LiveHp { get; }
        public int Block { get; }
        public int BaseAtk { get; }
        public int EffectiveAtk { get; }
        public int BaseSpd { get; }
        public int EffectiveSpd { get; }
        public bool IsAlive { get; }
        public bool IsSubUnit { get; }
        public IReadOnlyList<StatusSnapshot> Statuses { get; }

        public BattleUnitSnapshot(
            string unitId,
            string definitionId,
            string name,
            string role,
            BattleSide side,
            ElementType element,
            int stars,
            bool isBoss,
            HexCoord coord,
            int maxHp,
            int liveHp,
            int block,
            int baseAtk,
            int effectiveAtk,
            int baseSpd,
            int effectiveSpd,
            bool isAlive,
            IReadOnlyList<StatusSnapshot> statuses,
            bool isSubUnit = false)
        {
            UnitId = unitId;
            DefinitionId = definitionId;
            Name = name;
            Role = role;
            Side = side;
            Element = element;
            Stars = stars;
            IsBoss = isBoss;
            Coord = coord;
            MaxHp = maxHp;
            LiveHp = liveHp;
            Block = block;
            BaseAtk = baseAtk;
            EffectiveAtk = effectiveAtk;
            BaseSpd = baseSpd;
            EffectiveSpd = effectiveSpd;
            IsAlive = isAlive;
            IsSubUnit = isSubUnit;
            Statuses = statuses;
        }
    }

    /// <summary>
    /// Immutable snapshot of an enemy's telegraphed intent for the current turn.
    /// </summary>
    public sealed class EnemyIntentSnapshot
    {
        public string EnemyUnitId { get; }
        public string EnemyName { get; }
        public HexCoord Coord { get; }
        public EnemyIntentKind Kind { get; }
        public int Damage { get; }
        public int Block { get; }
        public BattleStatusType? StatusToApply { get; }
        public int StatusDuration { get; }
        public int StatusValue { get; }
        public bool IsAoe { get; }
        public string TargetUnitId { get; }
        public bool IsStunned { get; }

        public EnemyIntentSnapshot(
            string enemyUnitId,
            string enemyName,
            HexCoord coord,
            EnemyIntentKind kind,
            int damage,
            int block,
            BattleStatusType? statusToApply,
            int statusDuration,
            bool isAoe,
            string targetUnitId,
            bool isStunned,
            int statusValue = 0)
        {
            EnemyUnitId = enemyUnitId;
            EnemyName = enemyName;
            Coord = coord;
            Kind = kind;
            Damage = damage;
            Block = block;
            StatusToApply = statusToApply;
            StatusDuration = statusDuration;
            StatusValue = statusValue;
            IsAoe = isAoe;
            TargetUnitId = targetUnitId;
            IsStunned = isStunned;
        }
    }

    /// <summary>
    /// Immutable snapshot of a single hex cell on the 20-hex board.
    /// </summary>
    public sealed class BattleCellSnapshot
    {
        public HexCoord Coord { get; }
        public string CellId { get; }
        public ElementType Element { get; }
        public int Level { get; }
        public string OccupantUnitId { get; }
        public bool IsLocked { get; }
        public int PreventCardTurns { get; }
        public bool HasTrap { get; }
        public bool HasSpirit { get; }
        public bool HasStructure { get; }
        public int ResonanceChainLength { get; }

        public BattleCellSnapshot(
            HexCoord coord,
            string cellId,
            ElementType element,
            int level,
            string occupantUnitId,
            bool isLocked,
            int preventCardTurns,
            bool hasTrap,
            bool hasSpirit,
            bool hasStructure,
            int resonanceChainLength)
        {
            Coord = coord;
            CellId = cellId;
            Element = element;
            Level = level;
            OccupantUnitId = occupantUnitId;
            IsLocked = isLocked;
            PreventCardTurns = preventCardTurns;
            HasTrap = hasTrap;
            HasSpirit = hasSpirit;
            HasStructure = hasStructure;
            ResonanceChainLength = resonanceChainLength;
        }
    }

    /// <summary>
    /// Deterministic battle log entry suitable for UI logs and replay verification.
    /// </summary>
    public sealed class BattleLogEntry : IEquatable<BattleLogEntry>
    {
        public int Sequence { get; }
        public int Turn { get; }
        public BattlePhase Phase { get; }
        public string ActorId { get; }
        public BattleLogAction Action { get; }
        public string TargetId { get; }
        public HexCoord? TargetCoord { get; }
        public int Value { get; }
        public string Detail { get; }

        public BattleLogEntry(
            int sequence,
            int turn,
            BattlePhase phase,
            string actorId,
            BattleLogAction action,
            string targetId = null,
            HexCoord? targetCoord = null,
            int value = 0,
            string detail = null)
        {
            Sequence = sequence;
            Turn = turn;
            Phase = phase;
            ActorId = actorId ?? string.Empty;
            Action = action;
            TargetId = targetId ?? string.Empty;
            TargetCoord = targetCoord;
            Value = value;
            Detail = detail ?? string.Empty;
        }

        public bool Equals(BattleLogEntry other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return Sequence == other.Sequence &&
                   Turn == other.Turn &&
                   Phase == other.Phase &&
                   string.Equals(ActorId, other.ActorId, StringComparison.Ordinal) &&
                   Action == other.Action &&
                   string.Equals(TargetId, other.TargetId, StringComparison.Ordinal) &&
                   Nullable.Equals(TargetCoord, other.TargetCoord) &&
                   Value == other.Value &&
                   string.Equals(Detail, other.Detail, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is BattleLogEntry other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Sequence;
                hash = (hash * 397) ^ Turn;
                hash = (hash * 397) ^ (int)Phase;
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(ActorId);
                hash = (hash * 397) ^ (int)Action;
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(TargetId);
                hash = (hash * 397) ^ TargetCoord.GetHashCode();
                hash = (hash * 397) ^ Value;
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(Detail);
                return hash;
            }
        }

        public override string ToString()
        {
            string coordText = TargetCoord.HasValue ? TargetCoord.Value.ToString() : "-";
            return $"[#{Sequence} T{Turn} {Phase}] {ActorId} {Action} -> {TargetId}@{coordText} ({Value}) {Detail}";
        }
    }

    /// <summary>
    /// Full immutable snapshot of the battle session at a point in time.
    /// </summary>
    public sealed class BattleStateSnapshot
    {
        public ulong Seed { get; }
        public int Turn { get; }
        public BattlePhase Phase { get; }
        public BattleOutcome Outcome { get; }
        public int Energy { get; }
        public int MaxEnergy { get; }
        public int TurnsUntilTowerTick { get; }
        public int DrawPileCount { get; }
        public int DiscardPileCount { get; }
        public int BurnedPileCount { get; }
        public IReadOnlyList<CardInstanceSnapshot> Hand { get; }
        public IReadOnlyList<BattleUnitSnapshot> Allies { get; }
        public IReadOnlyList<BattleUnitSnapshot> Enemies { get; }
        public IReadOnlyList<EnemyIntentSnapshot> EnemyIntents { get; }
        public IReadOnlyList<BattleCellSnapshot> Cells { get; }

        public BattleStateSnapshot(
            ulong seed,
            int turn,
            BattlePhase phase,
            BattleOutcome outcome,
            int energy,
            int maxEnergy,
            int turnsUntilTowerTick,
            int drawPileCount,
            int discardPileCount,
            int burnedPileCount,
            IReadOnlyList<CardInstanceSnapshot> hand,
            IReadOnlyList<BattleUnitSnapshot> allies,
            IReadOnlyList<BattleUnitSnapshot> enemies,
            IReadOnlyList<EnemyIntentSnapshot> enemyIntents,
            IReadOnlyList<BattleCellSnapshot> cells)
        {
            Seed = seed;
            Turn = turn;
            Phase = phase;
            Outcome = outcome;
            Energy = energy;
            MaxEnergy = maxEnergy;
            TurnsUntilTowerTick = turnsUntilTowerTick;
            DrawPileCount = drawPileCount;
            DiscardPileCount = discardPileCount;
            BurnedPileCount = burnedPileCount;
            Hand = hand;
            Allies = allies;
            Enemies = enemies;
            EnemyIntents = enemyIntents;
            Cells = cells;
        }
    }

    /// <summary>
    /// Request to play a Dual-Purpose Card from hand onto a target hex coordinate.
    /// </summary>
    public sealed class CardPlayRequest
    {
        public string CardInstanceId { get; }
        public HexCoord TargetCoord { get; }
        public CardHalfType? PreferredHalf { get; }
        public string SourceUnitId { get; }

        public CardPlayRequest(
            string cardInstanceId,
            HexCoord targetCoord,
            CardHalfType? preferredHalf = null,
            string sourceUnitId = null)
        {
            CardInstanceId = cardInstanceId ?? string.Empty;
            TargetCoord = targetCoord;
            PreferredHalf = preferredHalf;
            SourceUnitId = sourceUnitId;
        }
    }

    /// <summary>
    /// Result of validating or executing a PlayCard call.
    /// </summary>
    public sealed class CardPlayResult
    {
        public bool Success { get; }
        public CardPlayFailureReason FailureReason { get; }
        public string Message { get; }
        public CardHalfType? PlayedHalf { get; }
        public int EnergySpent { get; }
        public int RemainingEnergy { get; }
        public BattleOutcome OutcomeAfterPlay { get; }
        public IReadOnlyList<BattleLogEntry> GeneratedLogs { get; }

        private CardPlayResult(
            bool success,
            CardPlayFailureReason failureReason,
            string message,
            CardHalfType? playedHalf,
            int energySpent,
            int remainingEnergy,
            BattleOutcome outcomeAfterPlay,
            IReadOnlyList<BattleLogEntry> generatedLogs)
        {
            Success = success;
            FailureReason = failureReason;
            Message = message ?? string.Empty;
            PlayedHalf = playedHalf;
            EnergySpent = energySpent;
            RemainingEnergy = remainingEnergy;
            OutcomeAfterPlay = outcomeAfterPlay;
            GeneratedLogs = generatedLogs ?? Array.Empty<BattleLogEntry>();
        }

        public static CardPlayResult Ok(
            CardHalfType playedHalf,
            int energySpent,
            int remainingEnergy,
            BattleOutcome outcomeAfterPlay,
            IReadOnlyList<BattleLogEntry> generatedLogs)
        {
            return new CardPlayResult(
                true,
                CardPlayFailureReason.None,
                string.Empty,
                playedHalf,
                energySpent,
                remainingEnergy,
                outcomeAfterPlay,
                generatedLogs);
        }

        public static CardPlayResult Fail(
            CardPlayFailureReason reason,
            string message,
            int remainingEnergy,
            BattleOutcome currentOutcome)
        {
            return new CardPlayResult(
                false,
                reason,
                message,
                null,
                0,
                remainingEnergy,
                currentOutcome,
                Array.Empty<BattleLogEntry>());
        }
    }

    /// <summary>
    /// Result of executing EndTurn or Forfeit.
    /// </summary>
    public sealed class EndTurnResult
    {
        public bool Success { get; }
        public CardPlayFailureReason FailureReason { get; }
        public string Message { get; }
        public int TurnCompleted { get; }
        public int NewTurn { get; }
        public BattleOutcome Outcome { get; }
        public IReadOnlyList<BattleLogEntry> GeneratedLogs { get; }

        private EndTurnResult(
            bool success,
            CardPlayFailureReason failureReason,
            string message,
            int turnCompleted,
            int newTurn,
            BattleOutcome outcome,
            IReadOnlyList<BattleLogEntry> generatedLogs)
        {
            Success = success;
            FailureReason = failureReason;
            Message = message ?? string.Empty;
            TurnCompleted = turnCompleted;
            NewTurn = newTurn;
            Outcome = outcome;
            GeneratedLogs = generatedLogs ?? Array.Empty<BattleLogEntry>();
        }

        public static EndTurnResult Ok(
            int turnCompleted,
            int newTurn,
            BattleOutcome outcome,
            IReadOnlyList<BattleLogEntry> generatedLogs)
        {
            return new EndTurnResult(
                true,
                CardPlayFailureReason.None,
                string.Empty,
                turnCompleted,
                newTurn,
                outcome,
                generatedLogs);
        }

        public static EndTurnResult Fail(
            CardPlayFailureReason reason,
            string message,
            int currentTurn,
            BattleOutcome outcome)
        {
            return new EndTurnResult(
                false,
                reason,
                message,
                currentTurn,
                currentTurn,
                outcome,
                Array.Empty<BattleLogEntry>());
        }
    }
}
