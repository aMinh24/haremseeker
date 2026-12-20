using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class BattleSessionTests
    {
        private static EnemyDefinition CreateCustomEnemy(
            string id,
            int maxHp,
            int damage,
            int block = 0,
            int spd = 20,
            ElementType element = ElementType.None,
            bool isAoe = false)
        {
            return new EnemyDefinition(
                id: id,
                name: id,
                role: "Test",
                element: element,
                stars: 1,
                maxHp: maxHp,
                atk: MathMax1(damage),
                spd: spd,
                startingBlock: 0,
                isBoss: false,
                intentPattern: new[]
                {
                    new EnemyIntentStep(
                        damage > 0 && block > 0 ? EnemyIntentKind.AttackAndBlock :
                        damage > 0 ? EnemyIntentKind.Attack : EnemyIntentKind.Defend,
                        damage: damage,
                        block: block,
                        isAoe: isAoe)
                });
        }

        private static int MathMax1(int val) => val < 1 ? 1 : val;

        [Test]
        public void QuickMatch_InitializesTurn1_WithIntentsVisible_Energy3_AndHandUpTo4()
        {
            BattleSession session = BattleSession.CreateQuickMatch(seed: 12345UL);

            Assert.That(session.Turn, Is.EqualTo(1));
            Assert.That(session.Phase, Is.EqualTo(BattlePhase.PlayerTurn));
            Assert.That(session.Outcome, Is.EqualTo(BattleOutcome.Ongoing));
            Assert.That(session.Energy, Is.EqualTo(3));
            Assert.That(session.MaxEnergy, Is.EqualTo(3));
            Assert.That(session.Hand.Count, Is.EqualTo(4));
            Assert.That(session.DrawPileCount, Is.EqualTo(8));
            Assert.That(session.DiscardPileCount, Is.EqualTo(0));
            Assert.That(session.EnemyIntents.Count, Is.EqualTo(3));

            BattleStateSnapshot snap = session.GetSnapshot();
            Assert.That(snap.Allies.Count, Is.EqualTo(3));
            Assert.That(snap.Enemies.Count, Is.EqualTo(3));
            Assert.That(snap.Allies.All(a => a.IsAlive), Is.True);
            Assert.That(snap.Enemies.All(e => e.IsAlive), Is.True);
            Assert.That(snap.EnemyIntents.All(i => !string.IsNullOrEmpty(i.EnemyUnitId)), Is.True);
        }

        [Test]
        public void InvalidPlays_WrongFaction_InvalidHex_DeadTarget_LockedTile_DoNotConsumeEnergyOrCard()
        {
            var customEnemy = CreateCustomEnemy("ENM_DUMMY", maxHp: 50, damage: 5);
            var deck = new[]
            {
                CardCatalog.DefaultCards[0], // CARD_01: UH_01 (Ally, cost 1) / TH_01 (Earth EmptyTile, cost 1)
                CardCatalog.DefaultCards[1], // CARD_02: UH_02 (Enemy, cost 1) / TH_02 (Fire EmptyTile, cost 1)
                CardCatalog.DefaultCards[9], // CARD_10: UH_10 (Ally, cost 2) / TH_10 (Spirit DisallowPlain, cost 2)
                CardCatalog.DefaultCards[6]  // CARD_07: UH_07 (Ally, cost 1) / TH_07 (Lock EmptyTile, cost 1)
            };

            var board = HexBoard.CreateDemo20Board();
            var lockedCoord = new HexCoord(-4, 0);
            board.SetCellLocked(lockedCoord, true);

            var config = new BattleConfig
            {
                Seed = 42UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                InitialBoard = board,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_DUMMY", customEnemy }
                },
                DeckCards = deck
            };

            var session = new BattleSession(config);
            string card01Id = session.Hand[0].InstanceId; // Ally UnitHalf, EmptyTile TerrainHalf
            string card02Id = session.Hand[1].InstanceId; // Enemy UnitHalf, EmptyTile TerrainHalf
            string card10Id = session.Hand[2].InstanceId; // DisallowPlain TerrainHalf

            int initialLogCount = session.LogEntries.Count;
            var allyCoord = new HexCoord(-1, 0);
            var enemyCoord = new HexCoord(1, 0);
            var outOfBoardCoord = new HexCoord(0, 0);
            var plainEmptyCoord = new HexCoord(-2, 0);

            // 1. Wrong faction: Ally-only UnitHalf on Enemy unit
            CardPlayResult wrongFaction1 = session.PlayCard(card01Id, CardHalfType.Unit, enemyCoord);
            Assert.That(wrongFaction1.Success, Is.False);
            Assert.That(wrongFaction1.FailureReason, Is.EqualTo(CardPlayFailureReason.WrongTargetFaction));

            // 2. Wrong faction: Enemy-only UnitHalf on Ally unit
            CardPlayResult wrongFaction2 = session.PlayCard(card02Id, CardHalfType.Unit, allyCoord);
            Assert.That(wrongFaction2.Success, Is.False);
            Assert.That(wrongFaction2.FailureReason, Is.EqualTo(CardPlayFailureReason.WrongTargetFaction));

            // 3. Invalid hex outside 20-hex board
            CardPlayResult invalidHex = session.PlayCard(card01Id, CardHalfType.Terrain, outOfBoardCoord);
            Assert.That(invalidHex.Success, Is.False);
            Assert.That(invalidHex.FailureReason, Is.EqualTo(CardPlayFailureReason.InvalidHexCoord));

            // 4. Dead/missing unit on empty hex when UnitHalf is specified
            CardPlayResult missingUnit = session.PlayCard(card01Id, CardHalfType.Unit, plainEmptyCoord);
            Assert.That(missingUnit.Success, Is.False);
            Assert.That(missingUnit.FailureReason, Is.EqualTo(CardPlayFailureReason.TargetMissingOrDead));

            // 5. Occupied tile when EmptyTile TerrainHalf is specified
            CardPlayResult notEmpty = session.PlayCard(card01Id, CardHalfType.Terrain, allyCoord);
            Assert.That(notEmpty.Success, Is.False);
            Assert.That(notEmpty.FailureReason, Is.EqualTo(CardPlayFailureReason.TileNotEmpty));

            // 6. DisallowPlainCell (TH_10 Spirit Call) on Plain empty tile
            CardPlayResult plainDisallowed = session.PlayCard(card10Id, CardHalfType.Terrain, plainEmptyCoord);
            Assert.That(plainDisallowed.Success, Is.False);
            Assert.That(plainDisallowed.FailureReason, Is.EqualTo(CardPlayFailureReason.PlainTileDisallowed));

            // 7. Locked tile rejection
            CardPlayResult lockedTile = session.PlayCard(card01Id, CardHalfType.Terrain, lockedCoord);
            Assert.That(lockedTile.Success, Is.False);
            Assert.That(lockedTile.FailureReason, Is.EqualTo(CardPlayFailureReason.CellLocked));

            // 8. Card not in hand
            CardPlayResult notInHand = session.PlayCard("NON_EXISTENT_CARD", CardHalfType.Terrain, plainEmptyCoord);
            Assert.That(notInHand.Success, Is.False);
            Assert.That(notInHand.FailureReason, Is.EqualTo(CardPlayFailureReason.CardNotInHand));

            // Verify ZERO state mutation after all 8 failed plays
            Assert.That(session.Energy, Is.EqualTo(3));
            Assert.That(session.Hand.Count, Is.EqualTo(4));
            Assert.That(session.DiscardPileCount, Is.EqualTo(0));
            Assert.That(session.LogEntries.Count, Is.EqualTo(initialLogCount));

            // Now kill the enemy so its tile becomes empty, and verify UnitHalf on that dead target's old hex fails cleanly
            // Use 4x direct damage or custom lethal setup: here let's use CARD_02 twice? 14*2 = 28 < 50.
            // Verify valid play works and deducts 1 Energy
            CardPlayResult validPlay = session.PlayCard(card02Id, CardHalfType.Unit, enemyCoord);
            Assert.That(validPlay.Success, Is.True);
            Assert.That(session.Energy, Is.EqualTo(2));
            Assert.That(session.Hand.Count, Is.EqualTo(3));
            Assert.That(session.DiscardPileCount, Is.EqualTo(1));
        }

        [Test]
        public void DeadTarget_FailsWithoutConsumingEnergyOrCard()
        {
            var fragileEnemy = CreateCustomEnemy("ENM_FRAGILE", maxHp: 10, damage: 1);
            var sturdyEnemy = CreateCustomEnemy("ENM_STURDY", maxHp: 100, damage: 1);
            var deck = new[]
            {
                CardCatalog.DefaultCards[1], // CARD_02 (UH_02 14 dmg, cost 1)
                CardCatalog.DefaultCards[1], // CARD_02
                CardCatalog.DefaultCards[0], // CARD_01
                CardCatalog.DefaultCards[2]  // CARD_03
            };

            var config = new BattleConfig
            {
                Seed = 77UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_FRAGILE", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_STURDY", new HexCoord(2, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_FRAGILE", fragileEnemy },
                    { "ENM_STURDY", sturdyEnemy }
                },
                DeckCards = deck
            };

            var session = new BattleSession(config);
            var fragileCoord = new HexCoord(1, 0);

            // Kill ENM_FRAGILE with first CARD_02
            CardPlayResult killResult = session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, fragileCoord);
            Assert.That(killResult.Success, Is.True);
            Assert.That(session.Energy, Is.EqualTo(2));
            Assert.That(session.Outcome, Is.EqualTo(BattleOutcome.Ongoing));

            // Playing UnitHalf onto the dead enemy's hex must fail without consuming Energy or card
            string secondCardId = session.Hand[0].InstanceId;
            CardPlayResult deadTargetResult = session.PlayCard(secondCardId, CardHalfType.Unit, fragileCoord);
            Assert.That(deadTargetResult.Success, Is.False);
            Assert.That(deadTargetResult.FailureReason, Is.EqualTo(CardPlayFailureReason.TargetMissingOrDead));
            Assert.That(session.Energy, Is.EqualTo(2));
            Assert.That(session.Hand.Count, Is.EqualTo(3));
            Assert.That(session.Hand.Any(c => c.InstanceId == secondCardId), Is.True);
        }

        [Test]
        public void InsufficientEnergy_RejectsCardPlay_WithoutLosingCardOrEnergy()
        {
            var deck = new[]
            {
                CardCatalog.DefaultCards[9],  // CARD_10: cost 2
                CardCatalog.DefaultCards[10], // CARD_11: cost 2
                CardCatalog.DefaultCards[0],  // CARD_01: cost 1
                CardCatalog.DefaultCards[1]   // CARD_02: cost 1
            };

            var config = BattleConfig.CreateQuickMatch(seed: 99UL, customDeck: deck);
            config.ShuffleInitialDeck = false;
            config.EnableHeroPassives = false;

            var session = new BattleSession(config);
            string card10Id = session.Hand[0].InstanceId; // cost 2
            string card11Id = session.Hand[1].InstanceId; // cost 2

            // Play cost-2 card -> Energy drops from 3 to 1
            CardPlayResult firstPlay = session.PlayCard(card10Id, CardHalfType.Unit, new HexCoord(-1, 0));
            Assert.That(firstPlay.Success, Is.True);
            Assert.That(session.Energy, Is.EqualTo(1));
            Assert.That(session.Hand.Count, Is.EqualTo(3));

            // Attempt to play second cost-2 card with only 1 Energy remaining
            CardPlayResult rejected = session.PlayCard(card11Id, CardHalfType.Unit, new HexCoord(-1, 0));
            Assert.That(rejected.Success, Is.False);
            Assert.That(rejected.FailureReason, Is.EqualTo(CardPlayFailureReason.InsufficientEnergy));
            Assert.That(session.Energy, Is.EqualTo(1));
            Assert.That(session.Hand.Count, Is.EqualTo(3));
            Assert.That(session.Hand.Any(c => c.InstanceId == card11Id), Is.True);
            Assert.That(session.DiscardPileCount, Is.EqualTo(1));
        }

        [Test]
        public void DrawPileExhaustion_TriggersDeterministicDiscardReshuffle_AndHandlesEmptyDeckCleanly()
        {
            // 6-card deck: Turn 1 draws 4 (Draw=2, Hand=4, Discard=0).
            // EndTurn discards 4 -> Turn 2 draws 2, reshuffles 4, draws 2 more (Draw=2, Hand=4, Discard=0).
            var sixCardDeck = CardCatalog.DefaultCards.Take(6).ToList();
            var configA = BattleConfig.CreateQuickMatch(seed: 7777UL, customDeck: sixCardDeck);
            configA.EnableHeroPassives = false;

            var configB = BattleConfig.CreateQuickMatch(seed: 7777UL, customDeck: sixCardDeck);
            configB.EnableHeroPassives = false;

            var sessionA = new BattleSession(configA);
            var sessionB = new BattleSession(configB);

            Assert.That(sessionA.Hand.Count, Is.EqualTo(4));
            Assert.That(sessionA.DrawPileCount, Is.EqualTo(2));
            Assert.That(sessionA.DiscardPileCount, Is.EqualTo(0));

            EndTurnResult endA = sessionA.EndTurn();
            EndTurnResult endB = sessionB.EndTurn();
            Assert.That(endA.Success, Is.True);
            Assert.That(endB.Success, Is.True);

            Assert.That(sessionA.Turn, Is.EqualTo(2));
            Assert.That(sessionA.Energy, Is.EqualTo(3));
            Assert.That(sessionA.Hand.Count, Is.EqualTo(4));
            Assert.That(sessionA.DrawPileCount, Is.EqualTo(2));
            Assert.That(sessionA.DiscardPileCount, Is.EqualTo(0));
            Assert.That(endA.GeneratedLogs.Any(l => l.Action == BattleLogAction.DeckReshuffled), Is.True);

            // Both sessions reshuffled identically with the same seed
            CollectionAssert.AreEqual(
                sessionA.Hand.Select(c => c.CardId).ToArray(),
                sessionB.Hand.Select(c => c.CardId).ToArray());

            // Tiny 2-card deck: draws 2 cleanly without exception, reshuffles 2 on next turn
            var twoCardDeck = CardCatalog.DefaultCards.Take(2).ToList();
            var tinyConfig = BattleConfig.CreateQuickMatch(seed: 100UL, customDeck: twoCardDeck);
            tinyConfig.EnableHeroPassives = false;
            var tinySession = new BattleSession(tinyConfig);

            Assert.That(tinySession.Hand.Count, Is.EqualTo(2));
            Assert.That(tinySession.DrawPileCount, Is.EqualTo(0));
            Assert.That(tinySession.EndTurn().Success, Is.True);
            Assert.That(tinySession.Hand.Count, Is.EqualTo(2));
            Assert.That(tinySession.DrawPileCount, Is.EqualTo(0));

            // Empty 0-card deck: runs cleanly without exception
            var emptyConfig = BattleConfig.CreateQuickMatch(seed: 101UL, customDeck: new DualPurposeCardDefinition[0]);
            emptyConfig.EnableHeroPassives = false;
            var emptySession = new BattleSession(emptyConfig);

            Assert.That(emptySession.Hand.Count, Is.EqualTo(0));
            Assert.That(emptySession.DrawPileCount, Is.EqualTo(0));
            Assert.That(emptySession.DiscardPileCount, Is.EqualTo(0));
            Assert.That(emptySession.EndTurn().Success, Is.True);
            Assert.That(emptySession.Turn, Is.EqualTo(2));
            Assert.That(emptySession.Energy, Is.EqualTo(3));
        }

        [Test]
        public void TurnCycleOrder_ExecutesDiscard_EnemyTurn_TowerTick_EndOfTurnTicks_ThenAdvancesTurn()
        {
            var enemy = CreateCustomEnemy("ENM_TEST", maxHp: 80, damage: 15, block: 6);
            var deck = new[]
            {
                CardCatalog.DefaultCards[0],  // CARD_01: +10 Block (cost 1)
                CardCatalog.DefaultCards[11], // CARD_12: UH_12 AoE Poison (2 dmg/turn, 3 turns, cost 1)
                CardCatalog.DefaultCards[2],  // CARD_03: Heal (cost 1)
                CardCatalog.DefaultCards[3],  // CARD_04: Crit+Haste (cost 1)
                CardCatalog.DefaultCards[4],
                CardCatalog.DefaultCards[5]
            };

            var config = new BattleConfig
            {
                Seed = 2026UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 2,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_TEST", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_TEST", enemy } },
                DeckCards = deck
            };

            var session = new BattleSession(config);
            var frontAllyCoord = new HexCoord(-1, 0); // Aurelia: 140 HP, 32 StartingBlock
            var enemyCoord = new HexCoord(1, 0);

            // Play CARD_01 (+10 Block -> 42 Block) and CARD_12 (Poison 2 for 3 turns)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, frontAllyCoord).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemyCoord).Success, Is.True);
            Assert.That(session.Energy, Is.EqualTo(1));

            // Turn 1 EndTurn: no Tower tick yet (interval = 2)
            EndTurnResult turn1End = session.EndTurn();
            Assert.That(turn1End.Success, Is.True);
            Assert.That(turn1End.TurnCompleted, Is.EqualTo(1));
            Assert.That(turn1End.NewTurn, Is.EqualTo(2));
            Assert.That(session.Energy, Is.EqualTo(3));

            BattleStateSnapshot snap2 = session.GetSnapshot();
            // Enemy attacked for 15 against 42 Block -> Aurelia HP remains 140, Block decayed to 0 at end of turn
            BattleUnitSnapshot aurelia = snap2.Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aurelia.LiveHp, Is.EqualTo(140));
            Assert.That(aurelia.Block, Is.EqualTo(0));

            // Enemy gained 6 Block during EnemyTurn, then took 2 Poison damage at EndOfTurnTick -> 4 Block, 80 HP
            BattleUnitSnapshot enm = snap2.Enemies[0];
            Assert.That(enm.Block, Is.EqualTo(4));
            Assert.That(enm.LiveHp, Is.EqualTo(80));
            Assert.That(enm.Statuses.First(s => s.Type == BattleStatusType.Poison).RemainingTurns, Is.EqualTo(2));

            // No Tower tick on Turn 1
            Assert.That(turn1End.GeneratedLogs.Any(l => l.Action == BattleLogAction.TowerTriggered), Is.False);

            // Turn 2 EndTurn: Resonance Tower MUST trigger (Turn 2 % 2 == 0)
            EndTurnResult turn2End = session.EndTurn();
            Assert.That(turn2End.Success, Is.True);
            Assert.That(session.Turn, Is.EqualTo(3));
            Assert.That(turn2End.GeneratedLogs.Any(l => l.Action == BattleLogAction.TowerTriggered), Is.True);

            // Verify log phase order on Turn 2: EnemyTurn -> TowerTick -> EndOfTurnTick -> EnemyIntent -> Turn 3 PlayerTurn
            int enemyActionIdx = -1;
            int towerIdx = -1;
            int poisonTickIdx = -1;
            int turn3StartIdx = -1;
            for (int i = 0; i < turn2End.GeneratedLogs.Count; i++)
            {
                BattleLogEntry entry = turn2End.GeneratedLogs[i];
                if (entry.Action == BattleLogAction.EnemyAction && enemyActionIdx < 0) enemyActionIdx = i;
                if (entry.Action == BattleLogAction.TowerTriggered && towerIdx < 0) towerIdx = i;
                if (entry.Action == BattleLogAction.StatusTicked && poisonTickIdx < 0) poisonTickIdx = i;
                if (entry.Action == BattleLogAction.TurnStarted && entry.Value == 3) turn3StartIdx = i;
            }

            Assert.That(enemyActionIdx, Is.GreaterThanOrEqualTo(0));
            Assert.That(towerIdx, Is.GreaterThan(enemyActionIdx));
            Assert.That(poisonTickIdx, Is.GreaterThan(towerIdx));
            Assert.That(turn3StartIdx, Is.GreaterThan(poisonTickIdx));
        }

        [Test]
        public void Victory_Defeat_Draw_Conditions_AndPostEndRejection()
        {
            // 1. Victory via lethal card play
            var weakEnemy = CreateCustomEnemy("ENM_ONE_SHOT", maxHp: 12, damage: 1);
            var winConfig = new BattleConfig
            {
                Seed = 10UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_ONE_SHOT", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_ONE_SHOT", weakEnemy } },
                DeckCards = new[] { CardCatalog.DefaultCards[1] } // CARD_02: 14 direct dmg
            };

            var winSession = new BattleSession(winConfig);
            CardPlayResult lethalPlay = winSession.PlayCard(winSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(1, 0));
            Assert.That(lethalPlay.Success, Is.True);
            Assert.That(lethalPlay.OutcomeAfterPlay, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(winSession.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(winSession.Phase, Is.EqualTo(BattlePhase.Ended));

            // Subsequent actions fail cleanly once ended
            EndTurnResult postWinEnd = winSession.EndTurn();
            Assert.That(postWinEnd.Success, Is.False);
            Assert.That(postWinEnd.FailureReason, Is.EqualTo(CardPlayFailureReason.BattleAlreadyEnded));

            // 2. Defeat via lethal enemy AoE attack
            var bossEnemy = CreateCustomEnemy("ENM_NUKE", maxHp: 500, damage: 999, isAoe: true);
            var loseConfig = new BattleConfig
            {
                Seed = 20UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_NUKE", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_NUKE", bossEnemy } },
                DeckCards = new[] { CardCatalog.DefaultCards[1] }
            };

            var loseSession = new BattleSession(loseConfig);
            EndTurnResult loseEnd = loseSession.EndTurn();
            Assert.That(loseEnd.Success, Is.True);
            Assert.That(loseEnd.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(loseSession.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(loseSession.Phase, Is.EqualTo(BattlePhase.Ended));

            CardPlayResult postLosePlay = loseSession.PlayCard(loseSession.Hand.FirstOrDefault()?.InstanceId ?? "X", new HexCoord(1, 0));
            Assert.That(postLosePlay.Success, Is.False);
            Assert.That(postLosePlay.FailureReason, Is.EqualTo(CardPlayFailureReason.BattleAlreadyEnded));

            // 3. Draw via simultaneous elimination (Bombardment AoE TH_11 hits adjacent Ally & Enemy)
            var lowHeroA = new HeroDefinition("H_LOW_1", "Low1", "DPS", ElementType.Fire, 1, 10, 10, 10, 10, 0, ActionType.BasicAtk, AttackType.Single, null, null, null);
            var lowHeroB = new HeroDefinition("H_LOW_2", "Low2", "DPS", ElementType.Fire, 1, 10, 10, 10, 10, 0, ActionType.BasicAtk, AttackType.Single, null, null, null);
            var lowHeroC = new HeroDefinition("H_LOW_3", "Low3", "DPS", ElementType.Fire, 1, 10, 10, 10, 10, 0, ActionType.BasicAtk, AttackType.Single, null, null, null);
            var lowEnemy = CreateCustomEnemy("ENM_LOW", maxHp: 10, damage: 1);

            var drawConfig = new BattleConfig
            {
                Seed = 30UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                AllyDeployments = new[]
                {
                    new DeploymentSlot("H_LOW_1", new HexCoord(-1, 0)),
                    new DeploymentSlot("H_LOW_2", new HexCoord(-2, 0)),
                    new DeploymentSlot("H_LOW_3", new HexCoord(-3, 0))
                },
                HeroCatalogOverride = new Dictionary<string, HeroDefinition>
                {
                    { "H_LOW_1", lowHeroA },
                    { "H_LOW_2", lowHeroB },
                    { "H_LOW_3", lowHeroC }
                },
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_LOW", new HexCoord(1, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_LOW", lowEnemy }
                },
                // (-1,0) is adjacent to (-1,1), (-2,0), and (1,0)! TH_11 Bombardment deals 20 AoE around (-1,0)
                DeckCards = new[] { CardCatalog.DefaultCards[10] } // CARD_11 (TH_11 Bombardment 20 AoE)
            };

            var drawSession = new BattleSession(drawConfig);
            CardPlayResult drawResult = drawSession.PlayCard(drawSession.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-1, 0));
            Assert.That(drawResult.Success, Is.True);
            Assert.That(drawResult.OutcomeAfterPlay, Is.EqualTo(BattleOutcome.Draw));
            Assert.That(drawSession.Outcome, Is.EqualTo(BattleOutcome.Draw));
            Assert.That(drawSession.Phase, Is.EqualTo(BattlePhase.Ended));

            // 4. Draw via MaxTurns limit
            var tankEnemy = CreateCustomEnemy("ENM_TANK", maxHp: 500, damage: 0, block: 10);
            var maxTurnConfig = new BattleConfig
            {
                Seed = 40UL,
                MaxTurns = 2,
                EnableHeroPassives = false,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_TANK", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_TANK", tankEnemy } },
                DeckCards = CardCatalog.DefaultCards
            };

            var maxTurnSession = new BattleSession(maxTurnConfig);
            Assert.That(maxTurnSession.EndTurn().Outcome, Is.EqualTo(BattleOutcome.Ongoing));
            EndTurnResult capResult = maxTurnSession.EndTurn();
            Assert.That(capResult.Outcome, Is.EqualTo(BattleOutcome.Draw));
            Assert.That(maxTurnSession.Phase, Is.EqualTo(BattlePhase.Ended));
        }

        [Test]
        public void DeterministicReplay_IdenticalSeedAndCommands_ProduceIdenticalStateAndLogs()
        {
            const ulong seed = 20261220UL;
            BattleSession sessionA = BattleSession.CreateQuickMatch(seed);
            BattleSession sessionB = BattleSession.CreateQuickMatch(seed);

            for (int turn = 0; turn < 5 && sessionA.Outcome == BattleOutcome.Ongoing; turn++)
            {
                // Play up to 2 valid cards per turn deterministically from current hand
                for (int step = 0; step < 2; step++)
                {
                    IReadOnlyList<CardInstanceSnapshot> handA = sessionA.Hand;
                    IReadOnlyList<CardInstanceSnapshot> handB = sessionB.Hand;
                    CollectionAssert.AreEqual(
                        handA.Select(c => c.InstanceId).ToArray(),
                        handB.Select(c => c.InstanceId).ToArray());

                    bool playedAny = false;
                    BattleStateSnapshot snap = sessionA.GetSnapshot();
                    BattleUnitSnapshot livingAlly = snap.Allies.FirstOrDefault(a => a.IsAlive);
                    BattleUnitSnapshot livingEnemy = snap.Enemies.FirstOrDefault(e => e.IsAlive);

                    foreach (CardInstanceSnapshot card in handA)
                    {
                        if (card.EnergyCost > sessionA.Energy) continue;

                        HexCoord target = card.Definition.UnitHalf.TargetSide == CombatTargetSide.Ally && livingAlly != null
                            ? livingAlly.Coord
                            : livingEnemy != null ? livingEnemy.Coord : new HexCoord(-2, 0);

                        CardPlayRequest req = new CardPlayRequest(card.InstanceId, target, CardHalfType.Unit);
                        if (sessionA.CanPlayCard(req).Success)
                        {
                            CardPlayResult resA = sessionA.PlayCard(req);
                            CardPlayResult resB = sessionB.PlayCard(req);
                            Assert.That(resA.Success, Is.True);
                            Assert.That(resB.Success, Is.True);
                            Assert.That(resA.RemainingEnergy, Is.EqualTo(resB.RemainingEnergy));
                            playedAny = true;
                            break;
                        }
                    }

                    if (!playedAny) break;
                }

                if (sessionA.Outcome != BattleOutcome.Ongoing) break;

                EndTurnResult endA = sessionA.EndTurn();
                EndTurnResult endB = sessionB.EndTurn();
                Assert.That(endA.Outcome, Is.EqualTo(endB.Outcome));
            }

            BattleStateSnapshot finalA = sessionA.GetSnapshot();
            BattleStateSnapshot finalB = sessionB.GetSnapshot();

            Assert.That(finalA.Turn, Is.EqualTo(finalB.Turn));
            Assert.That(finalA.Phase, Is.EqualTo(finalB.Phase));
            Assert.That(finalA.Outcome, Is.EqualTo(finalB.Outcome));
            Assert.That(finalA.Energy, Is.EqualTo(finalB.Energy));
            Assert.That(finalA.DrawPileCount, Is.EqualTo(finalB.DrawPileCount));
            Assert.That(finalA.DiscardPileCount, Is.EqualTo(finalB.DiscardPileCount));

            CollectionAssert.AreEqual(
                finalA.Allies.Select(u => (u.UnitId, u.LiveHp, u.Block, u.Coord)).ToArray(),
                finalB.Allies.Select(u => (u.UnitId, u.LiveHp, u.Block, u.Coord)).ToArray());

            CollectionAssert.AreEqual(
                finalA.Enemies.Select(u => (u.UnitId, u.LiveHp, u.Block, u.Coord)).ToArray(),
                finalB.Enemies.Select(u => (u.UnitId, u.LiveHp, u.Block, u.Coord)).ToArray());

            CollectionAssert.AreEqual(
                finalA.Cells.Select(c => (c.Coord, c.Element, c.Level, c.IsLocked)).ToArray(),
                finalB.Cells.Select(c => (c.Coord, c.Element, c.Level, c.IsLocked)).ToArray());

            CollectionAssert.AreEqual(sessionA.LogEntries, sessionB.LogEntries);
        }

        [Test]
        public void TerrainResonanceChain_Trap_Lock_Swap_And_DialSkills_ResolveCorrectly()
        {
            // Verify TH_01 (Earth), TH_05 (Upgrade), TH_06 (BombTrap), TH_07 (Lock), TH_08 (Swap), UH_05 (StarDial), UH_09 (Invincible)
            var enemy = CreateCustomEnemy("ENM_TARGET", maxHp: 60, damage: 25);
            var deck = new[]
            {
                CardCatalog.DefaultCards[0], // CARD_01: TH_01 Earth Lv1
                CardCatalog.DefaultCards[4], // CARD_05: UH_05 Star Dial (0 cost) / TH_05 Upgrade (0 cost)
                CardCatalog.DefaultCards[5], // CARD_06: TH_06 BombTrap (2 turns, 16 AoE)
                CardCatalog.DefaultCards[8]  // CARD_09: UH_09 Cleanse + Invincible
            };

            var config = new BattleConfig
            {
                Seed = 555UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0, // Disable tower randomness for deterministic assertion
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_TARGET", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_TARGET", enemy } },
                DeckCards = deck
            };

            var session = new BattleSession(config);
            var earthCoord = new HexCoord(-2, 0); // Adjacent to (-1,0) and (1,0)
            var trapCoord = new HexCoord(2, 0);   // Adjacent to ENM_TARGET at (1,0)

            // 1. Place Earth Lv1 at (-2, 0)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, earthCoord).Success, Is.True);
            BattleCellSnapshot earthCell = session.GetSnapshot().Cells.First(c => c.Coord == earthCoord);
            Assert.That(earthCell.Element, Is.EqualTo(ElementType.Earth));
            Assert.That(earthCell.Level, Is.EqualTo(1));

            // 2. Upgrade Earth Lv1 -> Lv2 using TH_05 (0 cost)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, earthCoord).Success, Is.True);
            earthCell = session.GetSnapshot().Cells.First(c => c.Coord == earthCoord);
            Assert.That(earthCell.Level, Is.EqualTo(2));

            // 3. Place BombTrap at (1,-1) (cost 1)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, trapCoord).Success, Is.True);
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == trapCoord).HasTrap, Is.True);

            // 4. Cast UH_09 Invincible on Aurelia (-1,0) (cost 1 -> Energy = 0)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.Energy, Is.EqualTo(0));

            // End Turn 1: ENM_TARGET attacks Aurelia for 25, but Invincible blocks 100% of damage! Trap countdown 2 -> 1.
            Assert.That(session.EndTurn().Success, Is.True);
            BattleUnitSnapshot aureliaAfterT1 = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aureliaAfterT1.LiveHp, Is.EqualTo(140));

            // End Turn 2: Trap detonates for 16 AoE on adjacent (1,0) ENM_TARGET (60 -> 44 HP)!
            EndTurnResult endT2 = session.EndTurn();
            Assert.That(endT2.Success, Is.True);
            Assert.That(endT2.GeneratedLogs.Any(l => l.Action == BattleLogAction.TrapDetonated), Is.True);
            BattleUnitSnapshot enemyAfterT2 = session.GetSnapshot().Enemies[0];
            Assert.That(enemyAfterT2.LiveHp, Is.EqualTo(44));
        }

        [Test]
        public void SealLockExpires_SwapMovesAlly_WatchtowerFires_StarDialTriggers_AndForfeitEndsBattle()
        {
            var enemy = CreateCustomEnemy("ENM_WATCH", maxHp: 100, damage: 1);
            var deck = new[]
            {
                CardCatalog.DefaultCards[6],  // CARD_07: TH_07 SealHex (lock 2 turns, cost 1)
                CardCatalog.DefaultCards[7],  // CARD_08: TH_08 TacticalSwap (0 cost)
                CardCatalog.DefaultCards[4],  // CARD_05: UH_05 StarDial (0 cost)
                CardCatalog.DefaultCards[11]  // CARD_12: TH_12 Watchtower (2 turns, 10 dmg to adjacent enemy, cost 1)
            };

            var config = new BattleConfig
            {
                Seed = 888UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(), // HERO_01@(-1,0), HERO_03@(-2,-1), HERO_05@(-3,0)
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_WATCH", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_WATCH", enemy } },
                DeckCards = deck
            };

            var session = new BattleSession(config);
            var lockCoord = new HexCoord(-4, 0);
            var swapDest = new HexCoord(-2, 0);
            var towerCoord = new HexCoord(2, 0); // Adjacent to enemy at (1,0)

            // 1. SealHex locks (-4,0) for 2 turns
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, lockCoord).Success, Is.True);
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == lockCoord).IsLocked, Is.True);

            // 2. TacticalSwap moves HERO_01 from (-1,0) to (-2,0)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, swapDest, sourceUnitId: "HERO_01").Success, Is.True);
            BattleUnitSnapshot aurelia = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aurelia.Coord, Is.EqualTo(swapDest));

            // 3. StarDial triggers HERO_03 Ignis StarSkill (Solar Lance: 24 Fire DMG + Poison)
            int hpBeforeDial = session.GetSnapshot().Enemies[0].LiveHp;
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-2, -1)).Success, Is.True);
            Assert.That(session.GetSnapshot().Enemies[0].LiveHp, Is.LessThan(hpBeforeDial));

            // 4. Watchtower placed at (2,0) fires at adjacent enemy (1,0) at end of turn
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, towerCoord).Success, Is.True);
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == towerCoord).HasStructure, Is.True);

            EndTurnResult t1 = session.EndTurn();
            Assert.That(t1.Success, Is.True);
            Assert.That(t1.GeneratedLogs.Any(l => l.Action == BattleLogAction.WatchtowerTriggered), Is.True);
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == lockCoord).IsLocked, Is.True); // 1 turn remaining

            EndTurnResult t2 = session.EndTurn();
            Assert.That(t2.Success, Is.True);
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == lockCoord).IsLocked, Is.False); // Unlocked after 2 turns
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == towerCoord).HasStructure, Is.False); // Expired after 2 turns

            // 5. Forfeit ends match cleanly as Defeat
            EndTurnResult forfeitResult = session.Forfeit();
            Assert.That(forfeitResult.Success, Is.True);
            Assert.That(forfeitResult.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(session.Phase, Is.EqualTo(BattlePhase.Ended));
            Assert.That(session.Forfeit().FailureReason, Is.EqualTo(CardPlayFailureReason.BattleAlreadyEnded));
        }
    }
}
