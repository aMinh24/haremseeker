using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Run;
using NUnit.Framework;

namespace Game.Core.Tests.Run
{
    [TestFixture]
    public sealed class RunControllerTests
    {
        [Test]
        public void Full5NodeVictoryFlow_WithCampHeal_PreservesHpDeckPowersAndBuildsSummary()
        {
            var run = new RunController(12345UL);

            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.Nodes.Count, Is.EqualTo(5));
            Assert.That(run.Nodes[0].NodeType, Is.EqualTo(RunNodeType.Combat));
            Assert.That(run.Nodes[0].Status, Is.EqualTo(RunNodeStatus.Available));
            Assert.That(run.Nodes[1].NodeType, Is.EqualTo(RunNodeType.PowerReward));
            Assert.That(run.Nodes[1].Status, Is.EqualTo(RunNodeStatus.Locked));
            Assert.That(run.Nodes[2].NodeType, Is.EqualTo(RunNodeType.Camp));
            Assert.That(run.Nodes[3].NodeType, Is.EqualTo(RunNodeType.EliteCombat));
            Assert.That(run.Nodes[4].NodeType, Is.EqualTo(RunNodeType.BossCombat));
            Assert.That(run.Squad.Count, Is.EqualTo(3));
            Assert.That(run.Deck.Count, Is.EqualTo(12));
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(0));

            // Node 1: Combat
            RunActionResult enter0 = run.EnterNode(0);
            Assert.That(enter0.Success, Is.True);
            Assert.That(enter0.EnteredEncounter, Is.Not.Null);
            Assert.That(enter0.EnteredEncounter.IsElite, Is.False);
            Assert.That(enter0.EnteredEncounter.IsBoss, Is.False);

            // BattleConfig bridge works cleanly with BattleSession
            BattleConfig node1BattleConfig = run.CreateActiveBattleConfig();
            Assert.That(node1BattleConfig, Is.Not.Null);
            var battleSession = new BattleSession(node1BattleConfig);
            Assert.That(battleSession.GetSnapshot().Allies.Count, Is.EqualTo(3));

            // Hero 0 takes damage, Hero 1 survives at low HP, Hero 2 falls (0 HP)
            string hero0Id = run.Squad[0].HeroId; // Aurelia (140 MaxHp)
            string hero1Id = run.Squad[1].HeroId; // Ignis (98 MaxHp)
            string hero2Id = run.Squad[2].HeroId; // Sylpha (104 MaxHp)

            RunActionResult win0 = run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(hero0Id, 80),
                    new RunHeroBattleOutcome(hero1Id, 40),
                    new RunHeroBattleOutcome(hero2Id, 0)
                },
                turnsTaken: 3,
                totalDamageDealt: 120,
                totalHealingDone: 10));

            Assert.That(win0.Success, Is.True);
            Assert.That(run.PendingChoice, Is.Not.Null);
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.CardReward));
            Assert.That(run.PendingChoice.Options.Count, Is.EqualTo(3));
            Assert.That(run.PendingChoice.Options.All(o => o.Kind == RunRewardOptionKind.Card), Is.True);
            Assert.That(run.PendingChoice.Options.All(o => !o.Card.IsDefaultPair), Is.True);
            Assert.That(run.PendingChoice.Options.Select(o => o.Card.CardId).Distinct().Count(), Is.EqualTo(3));

            DualPurposeCardDefinition chosenCard = run.PendingChoice.Options[1].Card;
            RunActionResult claim0 = run.ClaimReward(1);
            Assert.That(claim0.Success, Is.True);
            Assert.That(run.Deck.Count, Is.EqualTo(13));
            Assert.That(run.Deck[12].CardId, Is.EqualTo(chosenCard.CardId));
            Assert.That(run.Nodes[0].Status, Is.EqualTo(RunNodeStatus.Cleared));
            Assert.That(run.Nodes[1].Status, Is.EqualTo(RunNodeStatus.Available));

            // Node 2: PowerReward
            RunActionResult enter1 = run.EnterNode(1);
            Assert.That(enter1.Success, Is.True);
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.PowerReward));
            Assert.That(run.PendingChoice.Options.Count, Is.EqualTo(3));
            Assert.That(run.PendingChoice.Options.All(o => o.Kind == RunRewardOptionKind.Power), Is.True);
            Assert.That(run.PendingChoice.Options.Select(o => o.Power.PowerId).Distinct().Count(), Is.EqualTo(3));

            PowerDefinition firstPower = run.PendingChoice.Options[0].Power;
            RunActionResult claim1 = run.ClaimReward(0);
            Assert.That(claim1.Success, Is.True);
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(1));
            Assert.That(run.AcquiredPowers[0].PowerId, Is.EqualTo(firstPower.PowerId));
            Assert.That(run.Nodes[2].Status, Is.EqualTo(RunNodeStatus.Available));

            // Node 3: Camp -> Heal 30% MaxHP (dead hero stays at 0 HP)
            RunActionResult enter2 = run.EnterNode(2);
            Assert.That(enter2.Success, Is.True);
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.Camp));

            int expectedHeal0 = RunController.CalculateCampHealAmount(run.Squad[0].MaxHp); // 42
            int expectedHeal1 = RunController.CalculateCampHealAmount(run.Squad[1].MaxHp); // 29
            RunActionResult campHeal = run.ChooseCampHeal();
            Assert.That(campHeal.Success, Is.True);
            Assert.That(run.Squad[0].CurrentHp, Is.EqualTo(80 + expectedHeal0));
            Assert.That(run.Squad[1].CurrentHp, Is.EqualTo(40 + expectedHeal1));
            Assert.That(run.Squad[2].CurrentHp, Is.EqualTo(0));
            Assert.That(run.Nodes[3].Status, Is.EqualTo(RunNodeStatus.Available));

            // Node 4: EliteCombat
            RunActionResult enter3 = run.EnterNode(3);
            Assert.That(enter3.Success, Is.True);
            Assert.That(enter3.EnteredEncounter.IsElite, Is.True);
            Assert.That(enter3.EnteredEncounter.IsBoss, Is.False);

            // Submitting positive HP for already-dead hero2 must keep hero2 at 0 HP
            RunActionResult win3 = run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(hero0Id, 110),
                    new RunHeroBattleOutcome(hero1Id, 60),
                    new RunHeroBattleOutcome(hero2Id, 50)
                },
                turnsTaken: 4,
                totalDamageDealt: 210,
                totalHealingDone: 15));

            Assert.That(win3.Success, Is.True);
            Assert.That(run.Squad[2].CurrentHp, Is.EqualTo(0));
            Assert.That(run.PendingChoice.Kind, Is.EqualTo(RunChoiceKind.EliteReward));
            Assert.That(run.PendingChoice.Options.Count, Is.EqualTo(3));

            // Elite offers 1 unacquired Power (excluding firstPower) + 2 3-Star Dual-Cards
            List<RunRewardOption> elitePowerOpts = run.PendingChoice.Options.Where(o => o.Kind == RunRewardOptionKind.Power).ToList();
            List<RunRewardOption> eliteCardOpts = run.PendingChoice.Options.Where(o => o.Kind == RunRewardOptionKind.Card).ToList();
            Assert.That(elitePowerOpts.Count, Is.EqualTo(1));
            Assert.That(elitePowerOpts[0].Power.PowerId, Is.Not.EqualTo(firstPower.PowerId));
            Assert.That(eliteCardOpts.Count, Is.EqualTo(2));
            Assert.That(eliteCardOpts.All(c => c.Card.Stars == 3), Is.True);

            // Claim the 3-Star card at index 1
            RunActionResult claim3 = run.ClaimReward(1);
            Assert.That(claim3.Success, Is.True);
            Assert.That(run.Deck.Count, Is.EqualTo(14));
            Assert.That(run.Deck[13].Stars, Is.EqualTo(3));
            Assert.That(run.Nodes[4].Status, Is.EqualTo(RunNodeStatus.Available));

            // Node 5: BossCombat + ENV_TOWER
            RunActionResult enter4 = run.EnterNode(4);
            Assert.That(enter4.Success, Is.True);
            Assert.That(enter4.EnteredEncounter.IsBoss, Is.True);
            Assert.That(enter4.EnteredEncounter.EnvTowerEnabled, Is.True);
            Assert.That(enter4.EnteredEncounter.EnvTowerIntervalTurns, Is.EqualTo(1));

            RunActionResult win4 = run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(hero0Id, 95),
                    new RunHeroBattleOutcome(hero1Id, 42),
                    new RunHeroBattleOutcome(hero2Id, 0)
                },
                turnsTaken: 5,
                totalDamageDealt: 320,
                totalHealingDone: 20));

            Assert.That(win4.Success, Is.True);
            Assert.That(run.Status, Is.EqualTo(RunStatus.Victory));
            Assert.That(run.NextAvailableNodeIndex, Is.EqualTo(-1));
            Assert.That(run.Summary, Is.Not.Null);
            Assert.That(run.Summary.FinalStatus, Is.EqualTo(RunStatus.Victory));
            Assert.That(run.Summary.Seed, Is.EqualTo(12345UL));
            Assert.That(run.Summary.NodesCleared, Is.EqualTo(5));
            Assert.That(run.Summary.BattlesWon, Is.EqualTo(3));
            Assert.That(run.Summary.CardsAdded, Is.EqualTo(2));
            Assert.That(run.Summary.CardsRemoved, Is.EqualTo(0));
            Assert.That(run.Summary.CampAction, Is.EqualTo(CampActionKind.Heal));
            Assert.That(run.Summary.CampTotalHpHealed, Is.EqualTo(expectedHeal0 + expectedHeal1));
            Assert.That(run.Summary.AcquiredPowerIds, Is.EqualTo(new[] { firstPower.PowerId }));
            Assert.That(run.Summary.SurvivingHeroCount, Is.EqualTo(2));
            Assert.That(run.Summary.TotalSurvivingHp, Is.EqualTo(95 + 42));
            Assert.That(run.Summary.FinalDeckCount, Is.EqualTo(14));
            Assert.That(run.Summary.TotalTurns, Is.EqualTo(12));
            Assert.That(run.Summary.TotalDamageDealt, Is.EqualTo(650));
        }

        [Test]
        public void Full5NodeVictoryFlow_WithCampRemoveDuplicateInstance_RemovesOnlySelectedInstance()
        {
            DualPurposeCardDefinition dupCard = CardCatalog.DefaultCards[0];
            var config = new RunConfig
            {
                Seed = 777UL,
                InitialDeckCards = new[]
                {
                    dupCard,
                    dupCard,
                    CardCatalog.DefaultCards[1],
                    CardCatalog.DefaultCards[2],
                    CardCatalog.DefaultCards[3],
                    CardCatalog.DefaultCards[4]
                }
            };

            var run = new RunController(config);
            string firstDupInstanceId = run.Deck[0].InstanceId;
            string secondDupInstanceId = run.Deck[1].InstanceId;
            Assert.That(firstDupInstanceId, Is.Not.EqualTo(secondDupInstanceId));

            // Clear Node 0 & Skip reward, Clear Node 1 & Claim power
            Assert.That(run.EnterNode(0).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(true)).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);
            Assert.That(run.EnterNode(1).Success, Is.True);
            Assert.That(run.ClaimReward(0).Success, Is.True);

            // Node 2: Camp remove first duplicate instance by InstanceId
            Assert.That(run.EnterNode(2).Success, Is.True);
            RunActionResult removeRes = run.ChooseCampRemoveCard(firstDupInstanceId);
            Assert.That(removeRes.Success, Is.True);

            Assert.That(run.Deck.Count, Is.EqualTo(5));
            Assert.That(run.Deck.Any(c => c.InstanceId == firstDupInstanceId), Is.False);
            Assert.That(run.Deck.Any(c => c.InstanceId == secondDupInstanceId), Is.True);

            // Node 3: Elite -> Claim Power at index 0
            Assert.That(run.EnterNode(3).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(true)).Success, Is.True);
            Assert.That(run.ClaimReward(0).Success, Is.True);
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(2));
            Assert.That(run.AcquiredPowers.Select(p => p.PowerId).Distinct().Count(), Is.EqualTo(2));

            // Node 4: Boss -> Victory
            Assert.That(run.EnterNode(4).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(true)).Success, Is.True);
            Assert.That(run.Status, Is.EqualTo(RunStatus.Victory));
            Assert.That(run.Summary.CardsRemoved, Is.EqualTo(1));
            Assert.That(run.Summary.RewardsSkipped, Is.EqualTo(1));
            Assert.That(run.Summary.CampAction, Is.EqualTo(CampActionKind.RemoveCard));
        }

        [Test]
        public void CampHeal_CapsAtMaxHp_AndDoesNotExceedMax()
        {
            var run = new RunController(99UL);
            string hero0Id = run.Squad[0].HeroId;
            int maxHp0 = run.Squad[0].MaxHp;

            Assert.That(run.EnterNode(0).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(
                true,
                new[] { new RunHeroBattleOutcome(hero0Id, maxHp0 - 5) })).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);
            Assert.That(run.EnterNode(1).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);
            Assert.That(run.EnterNode(2).Success, Is.True);
            Assert.That(run.ChooseCampHeal().Success, Is.True);

            Assert.That(run.Squad[0].CurrentHp, Is.EqualTo(maxHp0));
            Assert.That(run.Summary, Is.Null); // Run still in progress
        }

        [Test]
        public void SameSeedDeterminism_AndDistinctSeedVariation_HoldAcrossAllOffersAndHash()
        {
            RunStateSnapshot PlaySequence(ulong seed)
            {
                var r = new RunController(seed);
                r.EnterNode(0);
                r.SubmitBattleResult(new RunBattleResult(true));
                r.ClaimReward(2);
                r.EnterNode(1);
                r.ClaimReward(1);
                r.EnterNode(2);
                r.ChooseCampRemoveCardAt(0);
                r.EnterNode(3);
                r.SubmitBattleResult(new RunBattleResult(true));
                r.ClaimReward(0);
                r.EnterNode(4);
                r.SubmitBattleResult(new RunBattleResult(true));
                return r.GetSnapshot();
            }

            RunStateSnapshot runA1 = PlaySequence(555123UL);
            RunStateSnapshot runA2 = PlaySequence(555123UL);
            RunStateSnapshot runB = PlaySequence(999888UL);

            ulong hashA1 = RunStateHasher.ComputeHash(runA1);
            ulong hashA2 = RunStateHasher.ComputeHash(runA2);
            ulong hashB = RunStateHasher.ComputeHash(runB);

            Assert.That(hashA1, Is.EqualTo(hashA2));
            Assert.That(runA1.Deck.Select(c => c.CardId), Is.EqualTo(runA2.Deck.Select(c => c.CardId)));
            Assert.That(runA1.AcquiredPowers.Select(p => p.PowerId), Is.EqualTo(runA2.AcquiredPowers.Select(p => p.PowerId)));

            Assert.That(hashB, Is.Not.EqualTo(hashA1));

            // Compare raw generated offers between distinct seeds across all 3 offer types
            var offersA = CaptureAllOffers(10101UL);
            var offersB = CaptureAllOffers(20202UL);
            Assert.That(offersA.combatCards, Is.Not.EqualTo(offersB.combatCards));
            Assert.That(offersA.powers, Is.Not.EqualTo(offersB.powers));
            Assert.That(offersA.eliteOptions, Is.Not.EqualTo(offersB.eliteOptions));
        }

        private static (string[] combatCards, string[] powers, string[] eliteOptions) CaptureAllOffers(ulong seed)
        {
            var r = new RunController(seed);
            r.EnterNode(0);
            r.SubmitBattleResult(new RunBattleResult(true));
            string[] combatCards = r.PendingChoice.Options.Select(o => o.Card.CardId).ToArray();
            r.SkipPendingChoice();

            r.EnterNode(1);
            string[] powers = r.PendingChoice.Options.Select(o => o.Power.PowerId).ToArray();
            r.ClaimReward(0);

            r.EnterNode(2);
            r.SkipPendingChoice();

            r.EnterNode(3);
            r.SubmitBattleResult(new RunBattleResult(true));
            string[] eliteOptions = r.PendingChoice.Options
                .Select(o => o.Kind == RunRewardOptionKind.Power ? o.Power.PowerId : o.Card.CardId)
                .ToArray();

            return (combatCards, powers, eliteOptions);
        }

        [Test]
        public void NodeLocking_RejectsLockedClearedInProgressAndInvalidNodes()
        {
            var run = new RunController(42UL);

            // Out-of-order entry on locked nodes
            RunActionResult locked1 = run.EnterNode(1);
            Assert.That(locked1.Success, Is.False);
            Assert.That(locked1.FailureReason, Is.EqualTo(RunFailureReason.NodeLocked));

            RunActionResult invalidNeg = run.EnterNode(-1);
            Assert.That(invalidNeg.Success, Is.False);
            Assert.That(invalidNeg.FailureReason, Is.EqualTo(RunFailureReason.InvalidNodeIndex));

            RunActionResult invalidHigh = run.EnterNode(5);
            Assert.That(invalidHigh.Success, Is.False);
            Assert.That(invalidHigh.FailureReason, Is.EqualTo(RunFailureReason.InvalidNodeIndex));

            // Enter node 0 -> cannot re-enter node 0 or enter node 1 while battle is active
            Assert.That(run.EnterNode(0).Success, Is.True);
            RunActionResult reenter0 = run.EnterNode(0);
            Assert.That(reenter0.Success, Is.False);
            Assert.That(reenter0.FailureReason, Is.EqualTo(RunFailureReason.NodeAlreadyInProgress));

            // Win battle -> reward is pending -> cannot enter node 1 before claiming/skipping
            Assert.That(run.SubmitBattleResult(new RunBattleResult(true)).Success, Is.True);
            RunActionResult advanceWhilePending = run.EnterNode(1);
            Assert.That(advanceWhilePending.Success, Is.False);
            Assert.That(advanceWhilePending.FailureReason, Is.EqualTo(RunFailureReason.PendingChoiceActive));

            // Claim reward -> node 0 is cleared and cannot be re-entered
            Assert.That(run.ClaimReward(0).Success, Is.True);
            RunActionResult reenterCleared = run.EnterNode(0);
            Assert.That(reenterCleared.Success, Is.False);
            Assert.That(reenterCleared.FailureReason, Is.EqualTo(RunFailureReason.NodeAlreadyCleared));
        }

        [Test]
        public void AntiDoubleClaim_AndSkipIdempotency_PreventDuplicateMutations()
        {
            var run = new RunController(77UL);

            // Node 0: ClaimReward twice fails
            Assert.That(run.EnterNode(0).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(true)).Success, Is.True);

            // Invalid choice index does not consume reward
            RunActionResult badIdx = run.ClaimReward(99);
            Assert.That(badIdx.Success, Is.False);
            Assert.That(badIdx.FailureReason, Is.EqualTo(RunFailureReason.InvalidChoiceIndex));
            Assert.That(run.PendingChoice, Is.Not.Null);

            // Wrong action (Camp heal during CardReward) rejected
            RunActionResult wrongKind = run.ChooseCampHeal();
            Assert.That(wrongKind.Success, Is.False);
            Assert.That(wrongKind.FailureReason, Is.EqualTo(RunFailureReason.WrongChoiceKind));

            Assert.That(run.ClaimReward(0).Success, Is.True);
            ulong hashAfterClaim = RunStateHasher.ComputeHash(run.GetSnapshot());

            RunActionResult doubleClaim = run.ClaimReward(0);
            Assert.That(doubleClaim.Success, Is.False);
            Assert.That(doubleClaim.FailureReason, Is.EqualTo(RunFailureReason.NoPendingChoice));
            Assert.That(RunStateHasher.ComputeHash(run.GetSnapshot()), Is.EqualTo(hashAfterClaim));

            // Node 1: Skip -> cannot claim after skip, and second skip does not mutate state
            Assert.That(run.EnterNode(1).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);
            ulong hashAfterSkip = RunStateHasher.ComputeHash(run.GetSnapshot());

            RunActionResult claimAfterSkip = run.ClaimReward(0);
            Assert.That(claimAfterSkip.Success, Is.False);
            Assert.That(claimAfterSkip.FailureReason, Is.EqualTo(RunFailureReason.NoPendingChoice));

            RunActionResult skipAgain = run.SkipPendingChoice();
            Assert.That(skipAgain.Success, Is.False);
            Assert.That(skipAgain.FailureReason, Is.EqualTo(RunFailureReason.NoPendingChoice));
            Assert.That(RunStateHasher.ComputeHash(run.GetSnapshot()), Is.EqualTo(hashAfterSkip));

            // Node 2: Camp cannot choose two options
            Assert.That(run.EnterNode(2).Success, Is.True);
            RunActionResult wrongClaimAtCamp = run.ClaimReward(0);
            Assert.That(wrongClaimAtCamp.Success, Is.False);
            Assert.That(wrongClaimAtCamp.FailureReason, Is.EqualTo(RunFailureReason.WrongChoiceKind));

            Assert.That(run.ChooseCampHeal().Success, Is.True);
            RunActionResult secondCampChoice = run.ChooseCampRemoveCardAt(0);
            Assert.That(secondCampChoice.Success, Is.False);
            Assert.That(secondCampChoice.FailureReason, Is.EqualTo(RunFailureReason.NoPendingChoice));
        }

        [Test]
        public void InvalidCampRemoval_RejectsOutOfRangeBelowMinDeckAndEmptyDeck()
        {
            // Case 1: Out-of-range index & missing instanceId on normal deck
            var run = new RunController(100UL);
            AdvanceToCamp(run);

            RunActionResult negIdx = run.ChooseCampRemoveCardAt(-1);
            Assert.That(negIdx.Success, Is.False);
            Assert.That(negIdx.FailureReason, Is.EqualTo(RunFailureReason.InvalidCardSelection));

            RunActionResult highIdx = run.ChooseCampRemoveCardAt(run.Deck.Count);
            Assert.That(highIdx.Success, Is.False);
            Assert.That(highIdx.FailureReason, Is.EqualTo(RunFailureReason.InvalidCardSelection));

            RunActionResult missingId = run.ChooseCampRemoveCard("MISSING_INSTANCE");
            Assert.That(missingId.Success, Is.False);
            Assert.That(missingId.FailureReason, Is.EqualTo(RunFailureReason.InvalidCardSelection));
            Assert.That(run.PendingChoice, Is.Not.Null);

            // Case 2: At minimum deck size (default 5)
            var minDeckConfig = new RunConfig
            {
                Seed = 101UL,
                InitialDeckCards = CardCatalog.DefaultCards.Take(RunConfig.DefaultMinDeckSize).ToArray()
            };
            var minDeckRun = new RunController(minDeckConfig);
            AdvanceToCamp(minDeckRun);

            RunActionResult belowMin = minDeckRun.ChooseCampRemoveCardAt(0);
            Assert.That(belowMin.Success, Is.False);
            Assert.That(belowMin.FailureReason, Is.EqualTo(RunFailureReason.BelowMinDeckSize));

            // Case 3: Empty deck (MinDeckSize = 0, empty InitialDeckCards)
            var emptyDeckConfig = new RunConfig
            {
                Seed = 102UL,
                MinDeckSize = 0,
                InitialDeckCards = Array.Empty<DualPurposeCardDefinition>()
            };
            var emptyDeckRun = new RunController(emptyDeckConfig);
            AdvanceToCamp(emptyDeckRun);

            RunActionResult emptyRes = emptyDeckRun.ChooseCampRemoveCardAt(0);
            Assert.That(emptyRes.Success, Is.False);
            Assert.That(emptyRes.FailureReason, Is.EqualTo(RunFailureReason.DeckEmpty));
        }

        [Test]
        public void DefeatAndAbandon_EndRunAndBlockFurtherProgress_UntilStartNewRunResetsCleanly()
        {
            // Defeat via Victory = false
            var run = new RunController(333UL);
            Assert.That(run.EnterNode(0).Success, Is.True);
            RunActionResult defeatRes = run.SubmitBattleResult(new RunBattleResult(
                victory: false,
                heroOutcomes: new[] { new RunHeroBattleOutcome(run.Squad[0].HeroId, 20) },
                turnsTaken: 2));

            Assert.That(defeatRes.Success, Is.True);
            Assert.That(run.Status, Is.EqualTo(RunStatus.Defeat));
            Assert.That(run.Nodes[0].Status, Is.EqualTo(RunNodeStatus.Failed));
            Assert.That(run.Summary, Is.Not.Null);
            Assert.That(run.Summary.FinalStatus, Is.EqualTo(RunStatus.Defeat));

            RunActionResult enterAfterDefeat = run.EnterNode(1);
            Assert.That(enterAfterDefeat.Success, Is.False);
            Assert.That(enterAfterDefeat.FailureReason, Is.EqualTo(RunFailureReason.RunNotInProgress));

            RunActionResult abandonAfterDefeat = run.AbandonRun();
            Assert.That(abandonAfterDefeat.Success, Is.False);
            Assert.That(abandonAfterDefeat.FailureReason, Is.EqualTo(RunFailureReason.RunNotInProgress));

            // Defeat when all heroes reach 0 HP even if Victory flag was true
            Assert.That(run.StartNewRun(444UL).Success, Is.True);
            Assert.That(run.EnterNode(0).Success, Is.True);
            RunActionResult zeroHpRes = run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(run.Squad[0].HeroId, 0),
                    new RunHeroBattleOutcome(run.Squad[1].HeroId, 0),
                    new RunHeroBattleOutcome(run.Squad[2].HeroId, 0)
                }));
            Assert.That(zeroHpRes.Success, Is.True);
            Assert.That(run.Status, Is.EqualTo(RunStatus.Defeat));

            // Abandon mid-run
            Assert.That(run.StartNewRun(555UL).Success, Is.True);
            Assert.That(run.EnterNode(0).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(true)).Success, Is.True);
            Assert.That(run.ClaimReward(0).Success, Is.True);
            Assert.That(run.EnterNode(1).Success, Is.True);
            Assert.That(run.ClaimReward(0).Success, Is.True);
            Assert.That(run.Deck.Count, Is.EqualTo(13));
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(1));

            RunActionResult abandonRes = run.AbandonRun();
            Assert.That(abandonRes.Success, Is.True);
            Assert.That(run.Status, Is.EqualTo(RunStatus.Abandoned));
            Assert.That(run.Summary.FinalStatus, Is.EqualTo(RunStatus.Abandoned));
            Assert.That(run.EnterNode(2).FailureReason, Is.EqualTo(RunFailureReason.RunNotInProgress));

            // Clean restart resets everything with zero carryover
            RunActionResult restartRes = run.StartNewRun(888UL);
            Assert.That(restartRes.Success, Is.True);
            Assert.That(run.Seed, Is.EqualTo(888UL));
            Assert.That(run.Status, Is.EqualTo(RunStatus.InProgress));
            Assert.That(run.ActiveNodeIndex, Is.EqualTo(-1));
            Assert.That(run.NextAvailableNodeIndex, Is.EqualTo(0));
            Assert.That(run.PendingChoice, Is.Null);
            Assert.That(run.Summary, Is.Null);
            Assert.That(run.Deck.Count, Is.EqualTo(12));
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(0));
            Assert.That(run.Squad.All(h => h.CurrentHp == h.MaxHp), Is.True);
            Assert.That(run.Nodes[0].Status, Is.EqualTo(RunNodeStatus.Available));
            Assert.That(run.Nodes.Skip(1).All(n => n.Status == RunNodeStatus.Locked), Is.True);
        }

        [Test]
        public void InvalidBattleResult_AndInvalidConfig_AreRejectedWithoutMutatingState()
        {
            var run = new RunController(606UL);
            ulong initialHash = RunStateHasher.ComputeHash(run.GetSnapshot());

            // StartNewRun with invalid config keeps existing run intact
            RunActionResult badConfigRes = run.StartNewRun(new RunConfig
            {
                MinDeckSize = -1
            });
            Assert.That(badConfigRes.Success, Is.False);
            Assert.That(badConfigRes.FailureReason, Is.EqualTo(RunFailureReason.InvalidConfig));
            Assert.That(RunStateHasher.ComputeHash(run.GetSnapshot()), Is.EqualTo(initialHash));

            // Submit battle result with unknown hero id or duplicate hero id fails cleanly
            Assert.That(run.EnterNode(0).Success, Is.True);
            RunActionResult unknownHeroRes = run.SubmitBattleResult(new RunBattleResult(
                true,
                new[] { new RunHeroBattleOutcome("HERO_99", 50) }));
            Assert.That(unknownHeroRes.Success, Is.False);
            Assert.That(unknownHeroRes.FailureReason, Is.EqualTo(RunFailureReason.InvalidBattleResult));

            RunActionResult dupHeroRes = run.SubmitBattleResult(new RunBattleResult(
                true,
                new[]
                {
                    new RunHeroBattleOutcome(run.Squad[0].HeroId, 50),
                    new RunHeroBattleOutcome(run.Squad[0].HeroId, 40)
                }));
            Assert.That(dupHeroRes.Success, Is.False);
            Assert.That(dupHeroRes.FailureReason, Is.EqualTo(RunFailureReason.InvalidBattleResult));
        }

        private static void AdvanceToCamp(RunController run)
        {
            Assert.That(run.EnterNode(0).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(true)).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);
            Assert.That(run.EnterNode(1).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);
            Assert.That(run.EnterNode(2).Success, Is.True);
        }
    }
}
