using System;
using System.Collections.Generic;

namespace Game.Core.Run
{
    /// <summary>
    /// Decoupled pure-C# controller contract for the 5-node Mini-Roguelike Run (DEMO-01 §6).
    /// </summary>
    public interface IRunController
    {
        ulong Seed { get; }
        RunStatus Status { get; }
        int ActiveNodeIndex { get; }
        int NextAvailableNodeIndex { get; }
        int MinDeckSize { get; }
        int CampHealPercent { get; }

        IReadOnlyList<RunNodeSnapshot> Nodes { get; }
        IReadOnlyList<RunHeroSnapshot> Squad { get; }
        IReadOnlyList<RunCardSnapshot> Deck { get; }
        IReadOnlyList<PowerDefinition> AcquiredPowers { get; }
        RunPendingChoice PendingChoice { get; }
        RunSummary Summary { get; }

        event Action<RunStateSnapshot> StateChanged;

        RunStateSnapshot GetSnapshot();

        RunActionResult StartNewRun(RunConfig config = null);
        RunActionResult StartNewRun(ulong seed);

        RunActionResult EnterNode(int nodeIndex);
        RunActionResult SubmitBattleResult(RunBattleResult result);
        RunActionResult ClaimReward(int choiceIndex);

        RunActionResult ChooseCampHeal();
        RunActionResult ChooseCampRemoveCard(string cardInstanceId);
        RunActionResult ChooseCampRemoveCardAt(int deckIndex);

        RunActionResult SkipPendingChoice();
        RunActionResult AbandonRun();

        BattleConfig CreateActiveBattleConfig();
    }
}
