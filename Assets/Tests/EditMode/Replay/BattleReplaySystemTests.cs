using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Replay;
using Game.Core.Run;
using NUnit.Framework;

namespace Game.Core.Tests.Replay
{
    [TestFixture]
    public sealed class BattleReplaySystemTests
    {
        private static EnemyDefinition CreateCustomEnemy(
            string id,
            int maxHp,
            int damage,
            int spd = 20,
            int block = 0,
            ElementType element = ElementType.None)
        {
            return new EnemyDefinition(
                id,
                id,
                "TestFoe",
                element,
                stars: 2,
                maxHp: maxHp,
                atk: Math.Max(1, damage),
                spd: spd,
                startingBlock: block,
                isBoss: false,
                intentPattern: new[]
                {
                    new EnemyIntentStep(
                        damage > 0 ? EnemyIntentKind.Attack : EnemyIntentKind.Defend,
                        damage: damage,
                        block: damage > 0 ? 0 : 8)
                });
        }

        private static bool TryPickDeterministicCardPlay(
            IBattleSession session,
            bool preferTerrain,
            out CardPlayRequest request)
        {
            BattleStateSnapshot snap = session.GetSnapshot();
            BattleUnitSnapshot livingAlly = snap.Allies.FirstOrDefault(a => a.IsAlive);
            BattleUnitSnapshot livingEnemy = snap.Enemies.FirstOrDefault(e => e.IsAlive);
            BattleCellSnapshot emptyPlain = snap.Cells.FirstOrDefault(c =>
                string.IsNullOrEmpty(c.OccupantUnitId) &&
                !c.IsLocked &&
                !c.HasTrap &&
                !c.HasSpirit &&
                !c.HasStructure &&
                c.Element == ElementType.None);
            BattleCellSnapshot emptyAny = snap.Cells.FirstOrDefault(c =>
                string.IsNullOrEmpty(c.OccupantUnitId) &&
                !c.IsLocked &&
                !c.HasTrap &&
                !c.HasSpirit &&
                !c.HasStructure);

            foreach (CardInstanceSnapshot card in session.Hand)
            {
                if (card.EnergyCost > session.Energy)
                {
                    continue;
                }

                if (preferTerrain)
                {
                    BattleCellSnapshot cellTarget = emptyPlain ?? emptyAny;
                    if (cellTarget != null)
                    {
                        var terrainReq = new CardPlayRequest(card.InstanceId, cellTarget.Coord, CardHalfType.Terrain);
                        if (session.CanPlayCard(terrainReq).Success)
                        {
                            request = terrainReq;
                            return true;
                        }
                    }
                }

                HexCoord unitCoord = card.Definition.UnitHalf.TargetSide == CombatTargetSide.Ally
                    ? (livingAlly != null ? livingAlly.Coord : new HexCoord(-1, 0))
                    : (livingEnemy != null ? livingEnemy.Coord : new HexCoord(1, 0));

                var unitReq = new CardPlayRequest(card.InstanceId, unitCoord, CardHalfType.Unit);
                if (session.CanPlayCard(unitReq).Success)
                {
                    request = unitReq;
                    return true;
                }

                if (!preferTerrain)
                {
                    BattleCellSnapshot cellTarget = emptyPlain ?? emptyAny;
                    if (cellTarget != null)
                    {
                        var terrainReq = new CardPlayRequest(card.InstanceId, cellTarget.Coord, CardHalfType.Terrain);
                        if (session.CanPlayCard(terrainReq).Success)
                        {
                            request = terrainReq;
                            return true;
                        }
                    }
                }
            }

            request = null;
            return false;
        }

        [Test]
        public void QuickMatch_FullBattle_UnitAndTerrainHalves_ReplaysWithExactTurnHashesAndOutcome()
        {
            ulong[] seeds = { 20261220UL, 774411UL };

            foreach (ulong seed in seeds)
            {
                RecordedBattleSession recorded = RecordedBattleSession.CreateQuickMatch(seed);
                var originalTurnHashes = new List<ulong>();
                bool playedUnitHalf = false;
                bool playedTerrainHalf = false;

                for (int turnLoop = 0; turnLoop < 20 && recorded.Outcome == BattleOutcome.Ongoing; turnLoop++)
                {
                    for (int step = 0; step < 4 && recorded.Outcome == BattleOutcome.Ongoing; step++)
                    {
                        bool preferTerrain = (step % 2 == 1) || !playedTerrainHalf;
                        if (!TryPickDeterministicCardPlay(recorded, preferTerrain, out CardPlayRequest req))
                        {
                            break;
                        }

                        CardPlayResult res = recorded.PlayCard(req);
                        Assert.That(res.Success, Is.True);
                        if (res.PlayedHalf == CardHalfType.Unit) playedUnitHalf = true;
                        if (res.PlayedHalf == CardHalfType.Terrain) playedTerrainHalf = true;
                    }

                    if (recorded.Outcome != BattleOutcome.Ongoing)
                    {
                        originalTurnHashes.Add(BattleStateHasher.ComputeHash(recorded.GetSnapshot()));
                        break;
                    }

                    EndTurnResult endRes = recorded.EndTurn();
                    Assert.That(endRes.Success, Is.True);
                    originalTurnHashes.Add(BattleStateHasher.ComputeHash(recorded.GetSnapshot()));
                }

                Assert.That(playedUnitHalf, Is.True, "Test should exercise at least one Unit half play.");
                Assert.That(playedTerrainHalf, Is.True, "Test should exercise at least one Terrain half play.");

                BattleReplayLog log = recorded.BuildReplayLog();
                Assert.That(log.InitialConfig.Mode, Is.EqualTo(ReplayBattleMode.QuickMatch));
                Assert.That(log.InitialConfig.Seed, Is.EqualTo(seed));
                Assert.That(log.TurnCheckpoints.Count, Is.EqualTo(originalTurnHashes.Count));

                var store = new LastMatchReplayStore();
                store.SetLastMatch(log);
                Assert.That(store.HasLastMatch, Is.True);
                Assert.That(store.TryCreatePlayer(out BattleReplayPlayer player, out ReplayVerificationResult loadErr), Is.True);
                Assert.That(loadErr, Is.Null);

                ReplayVerificationResult verify = player.PlayAll();
                Assert.That(verify.Success, Is.True, verify.Message);
                Assert.That(verify.FailureReason, Is.EqualTo(ReplayFailureReason.None));
                Assert.That(verify.ActualOutcome, Is.EqualTo(recorded.Outcome));
                Assert.That(verify.ActualTurn, Is.EqualTo(recorded.Turn));
                Assert.That(verify.TurnVerifications.Count, Is.EqualTo(originalTurnHashes.Count));

                for (int i = 0; i < originalTurnHashes.Count; i++)
                {
                    Assert.That(verify.TurnVerifications[i].Matched, Is.True);
                    Assert.That(verify.TurnVerifications[i].ActualHash, Is.EqualTo(originalTurnHashes[i]));
                }

                BattleStateSnapshot originalFinal = recorded.GetSnapshot();
                BattleStateSnapshot replayFinal = verify.FinalSnapshot;
                Assert.That(BattleStateHasher.ComputeHash(replayFinal), Is.EqualTo(BattleStateHasher.ComputeHash(originalFinal)));
                Assert.That(replayFinal.Allies.Select(u => u.LiveHp), Is.EqualTo(originalFinal.Allies.Select(u => u.LiveHp)));
                Assert.That(replayFinal.Enemies.Select(u => u.LiveHp), Is.EqualTo(originalFinal.Enemies.Select(u => u.LiveHp)));

                // Verify JSON serialization round-trip preserves full replay parity
                string json = log.ToJson();
                Assert.That(BattleReplayPlayer.TryCreateFromJson(json, out BattleReplayPlayer jsonPlayer, out ReplayVerificationResult jsonErr), Is.True, jsonErr?.Message);
                ReplayVerificationResult jsonVerify = jsonPlayer.PlayToEnd();
                Assert.That(jsonVerify.Success, Is.True, jsonVerify.Message);
                Assert.That(jsonVerify.ActualHash, Is.EqualTo(verify.ActualHash));
            }
        }

        [Test]
        public void RunBattle_PreservesCarriedHpPowersAndNodeMetadata_AndReplaysDeterministically()
        {
            var run = new RunController(54321UL);

            // Node 0: Combat -> win with damaged heroes
            Assert.That(run.EnterNode(0).Success, Is.True);
            string hero0 = run.Squad[0].HeroId;
            string hero1 = run.Squad[1].HeroId;
            string hero2 = run.Squad[2].HeroId;

            Assert.That(run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(hero0, 82),
                    new RunHeroBattleOutcome(hero1, 51),
                    new RunHeroBattleOutcome(hero2, 74)
                },
                turnsTaken: 3,
                totalDamageDealt: 110,
                totalHealingDone: 0)).Success, Is.True);
            Assert.That(run.ClaimReward(0).Success, Is.True);

            // Node 1: PowerReward -> acquire 1 Power
            Assert.That(run.EnterNode(1).Success, Is.True);
            PowerDefinition chosenPower = run.PendingChoice.Options[0].Power;
            Assert.That(run.ClaimReward(0).Success, Is.True);

            // Node 2: Camp -> skip so exact damaged HP carries into Node 3 EliteCombat
            Assert.That(run.EnterNode(2).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);

            // Node 3: EliteCombat
            RunActionResult enterElite = run.EnterNode(3);
            Assert.That(enterElite.Success, Is.True);
            Assert.That(enterElite.EnteredEncounter.IsElite, Is.True);

            RecordedBattleSession recorded = RecordedBattleSession.CreateForRun(run, carryOverHeroHp: true);
            BattleStateSnapshot startSnap = recorded.GetSnapshot();
            Assert.That(startSnap.Allies.First(a => a.UnitId == hero0).LiveHp, Is.EqualTo(82));
            Assert.That(startSnap.Allies.First(a => a.UnitId == hero1).LiveHp, Is.EqualTo(51));
            Assert.That(startSnap.Allies.First(a => a.UnitId == hero2).LiveHp, Is.EqualTo(74));

            // Play 2 turns with Unit + Terrain cards
            for (int turn = 0; turn < 2 && recorded.Outcome == BattleOutcome.Ongoing; turn++)
            {
                for (int step = 0; step < 3 && recorded.Outcome == BattleOutcome.Ongoing; step++)
                {
                    if (!TryPickDeterministicCardPlay(recorded, step % 2 == 1, out CardPlayRequest req))
                    {
                        break;
                    }
                    Assert.That(recorded.PlayCard(req).Success, Is.True);
                }

                if (recorded.Outcome == BattleOutcome.Ongoing)
                {
                    Assert.That(recorded.EndTurn().Success, Is.True);
                }
            }

            BattleReplayLog log = recorded.BuildReplayLog();
            Assert.That(log.InitialConfig.Mode, Is.EqualTo(ReplayBattleMode.RunEliteCombat));
            Assert.That(log.InitialConfig.RunContext, Is.Not.Null);
            Assert.That(log.InitialConfig.RunContext.RunSeed, Is.EqualTo(54321UL));
            Assert.That(log.InitialConfig.RunContext.NodeIndex, Is.EqualTo(3));
            Assert.That(log.InitialConfig.RunContext.NodeType, Is.EqualTo(RunNodeType.EliteCombat));
            Assert.That(log.InitialConfig.RunContext.IsElite, Is.True);
            Assert.That(log.InitialConfig.RunContext.AcquiredPowers.Count, Is.EqualTo(1));
            Assert.That(log.InitialConfig.RunContext.AcquiredPowers[0].PowerId, Is.EqualTo(chosenPower.PowerId));

            ReplayRunHeroState recordedHero0 = log.InitialConfig.RunContext.HeroStates.First(h => h.HeroId == hero0);
            Assert.That(recordedHero0.InitialHp, Is.EqualTo(82));
            Assert.That(recordedHero0.TrueMaxHp, Is.EqualTo(HeroCatalog.GetById(hero0).MaxHp));

            // Serialize & deserialize Run replay and verify exact carried-HP & hash parity
            string json = log.ToJson();
            Assert.That(BattleReplayPlayer.TryCreateFromJson(json, out BattleReplayPlayer player, out ReplayVerificationResult parseErr), Is.True, parseErr?.Message);

            BattleStateSnapshot replayStart = player.GetCurrentSnapshot();
            Assert.That(replayStart.Allies.First(a => a.UnitId == hero0).LiveHp, Is.EqualTo(82));
            Assert.That(replayStart.Allies.First(a => a.UnitId == hero1).LiveHp, Is.EqualTo(51));
            Assert.That(replayStart.Allies.First(a => a.UnitId == hero2).LiveHp, Is.EqualTo(74));
            Assert.That(player.Log.InitialConfig.RunContext.AcquiredPowers[0].PowerId, Is.EqualTo(chosenPower.PowerId));

            ReplayVerificationResult result = player.PlayAll();
            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.ActualHash, Is.EqualTo(BattleStateHasher.ComputeHash(recorded.GetSnapshot())));
        }

        [Test]
        public void RejectedAndCancelledCommands_AreIgnoredAndDoNotDesyncReplay()
        {
            var customEnemy = CreateCustomEnemy("ENM_TARGET", maxHp: 120, damage: 5);
            var board = HexBoard.CreateDemo20Board();
            board.SetCellLocked(new HexCoord(-4, -1), true);

            var config = new BattleConfig
            {
                Seed = 314159UL,
                EnergyPerTurn = 1,
                CardsDrawnPerTurn = 4,
                MaxHandSize = 4,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                InitialBoard = board,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_TARGET", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_TARGET", customEnemy } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[1], // 0: CARD_02 (UH_02 14 dmg, cost 1)
                    CardCatalog.DefaultCards[1], // 1: CARD_02 (cost 1 -> insufficient energy after 1st!)
                    CardCatalog.DefaultCards[0], // 2: CARD_01 (Ally Block, cost 1)
                    CardCatalog.DefaultCards[3]  // 3: CARD_04 (TH_04 Wind on empty tile, cost 1)
                }
            };

            RecordedBattleSession recorded = RecordedBattleSession.Create(config);
            string card0 = recorded.Hand[0].InstanceId;
            string card1 = recorded.Hand[1].InstanceId;
            string card2 = recorded.Hand[2].InstanceId;
            string card3 = recorded.Hand[3].InstanceId;

            // 1. Preview checks (cancelled drags) must NOT be recorded
            Assert.That(recorded.CanPlayCard(new CardPlayRequest(card0, new HexCoord(1, 0), CardHalfType.Unit)).Success, Is.True);
            Assert.That(recorded.CanPlayCard(new CardPlayRequest(card0, new HexCoord(-1, 0), CardHalfType.Unit)).Success, Is.False);
            Assert.That(recorded.Recorder.RecordedActionCount, Is.EqualTo(0));

            // 2. Rejected plays (wrong target faction, locked cell, out-of-board, unknown card)
            CardPlayResult wrongFaction = recorded.PlayCard(card0, CardHalfType.Unit, new HexCoord(-1, 0));
            Assert.That(wrongFaction.Success, Is.False);
            Assert.That(wrongFaction.FailureReason, Is.EqualTo(CardPlayFailureReason.WrongTargetFaction));

            CardPlayResult lockedTile = recorded.PlayCard(card3, CardHalfType.Terrain, new HexCoord(-4, -1));
            Assert.That(lockedTile.Success, Is.False);
            Assert.That(lockedTile.FailureReason, Is.EqualTo(CardPlayFailureReason.CellLocked));

            CardPlayResult outOfBoard = recorded.PlayCard(card3, CardHalfType.Terrain, new HexCoord(99, 99));
            Assert.That(outOfBoard.Success, Is.False);
            Assert.That(outOfBoard.FailureReason, Is.EqualTo(CardPlayFailureReason.InvalidHexCoord));

            CardPlayResult notInHand = recorded.PlayCard("CI_999_FAKE", CardHalfType.Unit, new HexCoord(1, 0));
            Assert.That(notInHand.Success, Is.False);
            Assert.That(notInHand.FailureReason, Is.EqualTo(CardPlayFailureReason.CardNotInHand));
            Assert.That(recorded.Recorder.RecordedActionCount, Is.EqualTo(0));

            // 3. Valid play spends the 1 Energy
            CardPlayResult validPlay = recorded.PlayCard(card0, CardHalfType.Unit, new HexCoord(1, 0));
            Assert.That(validPlay.Success, Is.True);
            Assert.That(recorded.Energy, Is.EqualTo(0));
            Assert.That(recorded.Recorder.RecordedActionCount, Is.EqualTo(1));

            // 4. Insufficient energy play is rejected and ignored
            CardPlayResult noEnergy = recorded.PlayCard(card1, CardHalfType.Unit, new HexCoord(1, 0));
            Assert.That(noEnergy.Success, Is.False);
            Assert.That(noEnergy.FailureReason, Is.EqualTo(CardPlayFailureReason.InsufficientEnergy));
            Assert.That(recorded.Recorder.RecordedActionCount, Is.EqualTo(1));

            // 5. EndTurn -> Turn 2 -> Play Terrain half & EndTurn
            Assert.That(recorded.EndTurn().Success, Is.True);
            Assert.That(recorded.PlayCard(card3, CardHalfType.Terrain, new HexCoord(-4, 0)).Success, Is.True);
            Assert.That(recorded.EndTurn().Success, Is.True);

            // Manual rejection recording must also be ignored
            Assert.That(recorded.Recorder.RecordPlayCard(recorded.Turn, new CardPlayRequest(card2, new HexCoord(-1, 0)), noEnergy, recorded.GetSnapshot()), Is.False);

            BattleReplayLog log = recorded.BuildReplayLog();
            Assert.That(log.Actions.Count, Is.EqualTo(4)); // PlayCard, EndTurn, PlayCard, EndTurn

            var player = new BattleReplayPlayer(log);
            ReplayVerificationResult result = player.PlayToEnd();
            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.StepsExecuted, Is.EqualTo(4));
            Assert.That(result.ActualHash, Is.EqualTo(BattleStateHasher.ComputeHash(recorded.GetSnapshot())));
        }

        [Test]
        public void StepNext_StepToTurn_And_PlayToEnd_AreConsistent_And_NeverMutateOriginalSessionOrConfig()
        {
            var customBoard = HexBoard.CreateDemo20Board();
            customBoard.SetCellTerrain(new HexCoord(-1, 0), ElementType.Earth, 1);

            var customDeck = new List<DualPurposeCardDefinition>(CardCatalog.DefaultCards);
            var allySlots = BattleConfig.CreateDefaultAllySlots();
            var enemySlots = EnemyCatalog.CreateQuickMatchSlots();

            var config = new BattleConfig
            {
                Seed = 888999UL,
                InitialBoard = customBoard,
                AllyDeployments = allySlots,
                EnemyDeployments = enemySlots,
                DeckCards = customDeck
            };

            ReplayInitialConfig capturedInitial = ReplayInitialConfig.FromBattleConfig(config, ReplayBattleMode.QuickMatch);
            var originalSession = new BattleSession(config);
            var recorder = new BattleReplayRecorder(capturedInitial, originalSession.GetSnapshot());

            // Mutate caller's original BattleConfig objects AFTER capturing ReplayInitialConfig!
            config.Seed = 1UL;
            customBoard.SetCellTerrain(new HexCoord(-1, 0), ElementType.Fire, 2);
            customBoard.SetCellLocked(new HexCoord(-2, 0), true);
            allySlots[0] = new DeploymentSlot(HeroCatalog.Vespera.Id, new HexCoord(-4, -1));
            customDeck.Clear();

            // Play 3 turns on originalSession
            for (int t = 0; t < 3 && originalSession.Outcome == BattleOutcome.Ongoing; t++)
            {
                for (int s = 0; s < 2 && originalSession.Outcome == BattleOutcome.Ongoing; s++)
                {
                    if (!TryPickDeterministicCardPlay(originalSession, s % 2 == 1, out CardPlayRequest req)) break;
                    Assert.That(recorder.ExecuteAndRecordPlayCard(originalSession, req).Success, Is.True);
                }

                if (originalSession.Outcome == BattleOutcome.Ongoing)
                {
                    Assert.That(recorder.ExecuteAndRecordEndTurn(originalSession).Success, Is.True);
                }
            }

            // Snapshot originalSession BEFORE running replay
            BattleStateSnapshot originalSnapBeforeReplay = originalSession.GetSnapshot();
            ulong originalHashBeforeReplay = originalSession.ComputeStateHash();
            int originalTurnBeforeReplay = originalSession.Turn;
            int originalLogCountBeforeReplay = originalSession.LogEntries.Count;

            BattleReplayLog log = recorder.BuildReplayLog();

            // 1. StepNext one command at a time
            var stepPlayer = new BattleReplayPlayer(log);
            Assert.That(stepPlayer.Status, Is.EqualTo(ReplayPlaybackStatus.Ready));
            Assert.That(stepPlayer.CurrentTurn, Is.EqualTo(1));

            int executedCount = 0;
            while (stepPlayer.HasMoreSteps)
            {
                ReplayStepResult step = stepPlayer.StepNext();
                Assert.That(step.Success, Is.True, step.Message);
                executedCount++;
            }

            Assert.That(executedCount, Is.EqualTo(log.Actions.Count));
            Assert.That(stepPlayer.Status, Is.EqualTo(ReplayPlaybackStatus.Completed));
            Assert.That(stepPlayer.ComputeCurrentHash(), Is.EqualTo(originalHashBeforeReplay));

            // 2. StepToTurn(2) -> PlayToEnd()
            var turnSeekPlayer = new BattleReplayPlayer(log);
            ReplayStepResult toTurn2 = turnSeekPlayer.StepToTurn(2);
            Assert.That(toTurn2.Success, Is.True, toTurn2.Message);
            Assert.That(turnSeekPlayer.CurrentTurn, Is.EqualTo(2));
            Assert.That(turnSeekPlayer.Status, Is.EqualTo(ReplayPlaybackStatus.InProgress));

            ReplayVerificationResult fullFromTurn2 = turnSeekPlayer.PlayToEnd();
            Assert.That(fullFromTurn2.Success, Is.True, fullFromTurn2.Message);
            Assert.That(fullFromTurn2.ActualHash, Is.EqualTo(originalHashBeforeReplay));

            // Backward StepToTurn(1) resets cleanly and seeks to Turn 1
            ReplayStepResult rewindTo1 = turnSeekPlayer.StepToTurn(1);
            Assert.That(rewindTo1.Success, Is.True);
            Assert.That(turnSeekPlayer.CurrentTurn, Is.EqualTo(1));
            Assert.That(turnSeekPlayer.PlayAll().ActualHash, Is.EqualTo(originalHashBeforeReplay));

            // 3. Original session must remain 100% untouched
            Assert.That(originalSession.Turn, Is.EqualTo(originalTurnBeforeReplay));
            Assert.That(originalSession.LogEntries.Count, Is.EqualTo(originalLogCountBeforeReplay));
            Assert.That(originalSession.ComputeStateHash(), Is.EqualTo(originalHashBeforeReplay));
            Assert.That(BattleStateHasher.ComputeHash(originalSession.GetSnapshot()), Is.EqualTo(BattleStateHasher.ComputeHash(originalSnapBeforeReplay)));
        }

        [Test]
        public void Forfeit_DuringBattle_RecordsAndReplaysCleanlyToDefeat()
        {
            RecordedBattleSession recorded = RecordedBattleSession.CreateQuickMatch(seed: 424242UL);

            Assert.That(TryPickDeterministicCardPlay(recorded, false, out CardPlayRequest req), Is.True);
            Assert.That(recorded.PlayCard(req).Success, Is.True);
            Assert.That(recorded.EndTurn().Success, Is.True);

            EndTurnResult forfeitRes = recorded.Forfeit();
            Assert.That(forfeitRes.Success, Is.True);
            Assert.That(recorded.Outcome, Is.EqualTo(BattleOutcome.Defeat));

            // Subsequent commands after Forfeit fail and must not be recorded
            Assert.That(recorded.EndTurn().Success, Is.False);
            Assert.That(recorded.Forfeit().Success, Is.False);

            BattleReplayLog log = recorded.BuildReplayLog();
            Assert.That(log.FinalOutcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(log.FinalTurn, Is.EqualTo(2));
            Assert.That(log.Actions.Last().CommandType, Is.EqualTo(ReplayCommandType.Forfeit));

            var player = new BattleReplayPlayer(log);
            ReplayVerificationResult verify = player.PlayAll();
            Assert.That(verify.Success, Is.True, verify.Message);
            Assert.That(verify.ActualOutcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(verify.ActualTurn, Is.EqualTo(2));
            Assert.That(verify.ActualHash, Is.EqualTo(BattleStateHasher.ComputeHash(recorded.GetSnapshot())));
        }

        [Test]
        public void InvalidCommand_TurnHashDesync_And_EmptyOrCorruptedLogs_ReturnClearDiagnosticFailures()
        {
            // Build a valid 2-turn baseline log first
            RecordedBattleSession baseline = RecordedBattleSession.CreateQuickMatch(seed: 13579UL);
            Assert.That(TryPickDeterministicCardPlay(baseline, false, out CardPlayRequest req0), Is.True);
            Assert.That(baseline.PlayCard(req0).Success, Is.True);
            Assert.That(baseline.EndTurn().Success, Is.True);
            Assert.That(baseline.EndTurn().Success, Is.True);
            BattleReplayLog validLog = baseline.BuildReplayLog();

            // 1. Invalid command (tampered PlayCard targeting out-of-board coord) -> CommandRejected
            var badActions = validLog.Actions.ToArray();
            ReplayActionRecord orig0 = badActions[0];
            badActions[0] = new ReplayActionRecord(
                orig0.SequenceIndex,
                orig0.Turn,
                orig0.CommandType,
                orig0.CardInstanceId,
                orig0.CardId,
                orig0.PlayedHalf,
                new HexCoord(99, 99),
                orig0.SourceUnitId,
                orig0.ExpectedPostCommandHash,
                orig0.PostCommandOutcome);

            var badCmdLog = new BattleReplayLog(
                validLog.MatchId,
                validLog.InitialConfig,
                validLog.InitialStateHash,
                badActions,
                validLog.TurnCheckpoints,
                validLog.FinalOutcome,
                validLog.FinalTurn,
                validLog.FinalStateHash,
                validLog.FinalUnitStates);

            var badCmdPlayer = new BattleReplayPlayer(badCmdLog);
            ReplayVerificationResult badCmdRes = badCmdPlayer.PlayAll();
            Assert.That(badCmdRes.Success, Is.False);
            Assert.That(badCmdRes.FailureReason, Is.EqualTo(ReplayFailureReason.CommandRejected));
            Assert.That(badCmdRes.FailedStepIndex, Is.EqualTo(0));
            Assert.That(badCmdRes.FailedTurn, Is.EqualTo(1));
            Assert.That(badCmdRes.CardFailureReason, Is.EqualTo(CardPlayFailureReason.InvalidHexCoord));

            // 2. Turn hash desync on Turn 2 -> TurnHashMismatch with exact Expected vs Actual hash
            var badCheckpoints = validLog.TurnCheckpoints.ToArray();
            ReplayTurnCheckpoint cp2 = badCheckpoints[1];
            badCheckpoints[1] = new ReplayTurnCheckpoint(cp2.Turn, cp2.OutcomeAfterTurn, cp2.PostTurnHash ^ 0xDEADUL, cp2.CommandEndIndex);

            var desyncLog = new BattleReplayLog(
                validLog.MatchId,
                validLog.InitialConfig,
                validLog.InitialStateHash,
                validLog.Actions,
                badCheckpoints,
                validLog.FinalOutcome,
                validLog.FinalTurn,
                validLog.FinalStateHash,
                validLog.FinalUnitStates);

            var desyncPlayer = new BattleReplayPlayer(desyncLog);
            ReplayVerificationResult desyncRes = desyncPlayer.PlayAll();
            Assert.That(desyncRes.Success, Is.False);
            Assert.That(desyncRes.FailureReason, Is.EqualTo(ReplayFailureReason.TurnHashMismatch));
            Assert.That(desyncRes.FailedTurn, Is.EqualTo(2));
            Assert.That(desyncRes.ExpectedHash, Is.EqualTo(cp2.PostTurnHash ^ 0xDEADUL));
            Assert.That(desyncRes.ActualHash, Is.EqualTo(cp2.PostTurnHash));

            // 3. Initial state hash mismatch
            var badInitHashLog = new BattleReplayLog(
                validLog.MatchId,
                validLog.InitialConfig,
                validLog.InitialStateHash ^ 0xBEEFUL,
                validLog.Actions,
                validLog.TurnCheckpoints,
                validLog.FinalOutcome,
                validLog.FinalTurn,
                validLog.FinalStateHash,
                validLog.FinalUnitStates);

            Assert.That(BattleReplayPlayer.TryCreate(badInitHashLog, out _, out ReplayVerificationResult initErr), Is.False);
            Assert.That(initErr.FailureReason, Is.EqualTo(ReplayFailureReason.InitialStateHashMismatch));

            // 4. Null log -> safe failure, no unhandled exception
            var nullPlayer = new BattleReplayPlayer(null);
            Assert.That(nullPlayer.IsValidLog, Is.False);
            ReplayStepResult nullStep = nullPlayer.StepForward();
            Assert.That(nullStep.Success, Is.False);
            Assert.That(nullStep.FailureReason, Is.EqualTo(ReplayFailureReason.NullLog));
            ReplayVerificationResult nullPlay = nullPlayer.PlayAll();
            Assert.That(nullPlay.Success, Is.False);
            Assert.That(nullPlay.FailureReason, Is.EqualTo(ReplayFailureReason.NullLog));

            // 5. Empty action log -> EmptyActionLog
            var emptyActionLog = new BattleReplayLog(
                validLog.MatchId,
                validLog.InitialConfig,
                validLog.InitialStateHash,
                Array.Empty<ReplayActionRecord>(),
                Array.Empty<ReplayTurnCheckpoint>(),
                BattleOutcome.Ongoing,
                1,
                validLog.InitialStateHash,
                Array.Empty<ReplayUnitEndState>());

            var emptyPlayer = new BattleReplayPlayer(emptyActionLog);
            Assert.That(emptyPlayer.IsValidLog, Is.False);
            ReplayVerificationResult emptyRes = emptyPlayer.PlayAll();
            Assert.That(emptyRes.Success, Is.False);
            Assert.That(emptyRes.FailureReason, Is.EqualTo(ReplayFailureReason.EmptyActionLog));

            // 6. Malformed / truncated / empty JSON strings -> safe failure, no unhandled exception
            string[] badJsons =
            {
                null,
                "",
                "   ",
                "{",
                "{\"schemaVersion\":\"1.0.0\",\"matchId\":",
                "{\"schemaVersion\":\"1.0.0\",\"matchId\":\"M1\",\"initialStateHash\":\"not_a_number\",\"finalOutcome\":\"Ongoing\",\"finalTurn\":1,\"finalStateHash\":\"0\"}",
                "[]"
            };

            foreach (string badJson in badJsons)
            {
                bool ok = BattleReplayPlayer.TryCreateFromJson(badJson, out BattleReplayPlayer jp, out ReplayVerificationResult jErr);
                Assert.That(ok, Is.False);
                Assert.That(jp, Is.Null);
                Assert.That(jErr, Is.Not.Null);
                Assert.That(jErr.Success, Is.False);
                Assert.That(jErr.FailureReason, Is.Not.EqualTo(ReplayFailureReason.None));
                Assert.That(jErr.Message, Is.Not.Empty);
            }
        }
    }
}
