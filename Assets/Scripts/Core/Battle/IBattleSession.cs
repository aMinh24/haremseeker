using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Decoupled Pure C# battle session contract (DEMO-01 §1 / CORE-04 §6).
    /// Supports both offline Quick Match / Roguelike runs and future authoritative server sessions.
    /// </summary>
    public interface IBattleSession
    {
        ulong Seed { get; }
        int Turn { get; }
        BattlePhase Phase { get; }
        BattleOutcome Outcome { get; }
        int Energy { get; }
        int MaxEnergy { get; }
        int TurnsUntilTowerTick { get; }
        int DrawPileCount { get; }
        int DiscardPileCount { get; }
        int BurnedPileCount { get; }

        IReadOnlyList<CardInstanceSnapshot> Hand { get; }
        IReadOnlyList<EnemyIntentSnapshot> EnemyIntents { get; }
        IReadOnlyList<BattleLogEntry> LogEntries { get; }

        event Action<BattleStateSnapshot> StateChanged;
        event Action<IReadOnlyList<BattleLogEntry>> LogsAppended;

        /// <summary>
        /// Returns an immutable snapshot of the entire current battle state.
        /// </summary>
        BattleStateSnapshot GetSnapshot();

        /// <summary>
        /// Validates whether a card play request is currently legal without mutating any state.
        /// </summary>
        CardPlayResult CanPlayCard(CardPlayRequest request);

        /// <summary>
        /// Plays a card from hand onto the target hex immediately if valid.
        /// On invalid play, returns failure without spending Energy or removing the card.
        /// </summary>
        CardPlayResult PlayCard(CardPlayRequest request);

        /// <summary>
        /// Convenience overload specifying the exact card half to resolve.
        /// </summary>
        CardPlayResult PlayCard(string cardInstanceId, CardHalfType halfType, HexCoord targetCoord, string sourceUnitId = null);

        /// <summary>
        /// Convenience overload auto-resolving the card half from the target hex cell.
        /// </summary>
        CardPlayResult PlayCard(string cardInstanceId, HexCoord targetCoord, string sourceUnitId = null);

        /// <summary>
        /// Ends the player's turn, discards remaining non-retained hand cards, resolves alive enemy intents,
        /// Resonance Tower tick, end-of-turn ticks, win/loss/draw checks, and advances to the next turn if ongoing.
        /// </summary>
        EndTurnResult EndTurn();

        /// <summary>
        /// Immediately forfeits the match (Outcome = Defeat).
        /// </summary>
        EndTurnResult Forfeit();
    }
}
