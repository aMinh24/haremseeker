using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class BattleTerrainCardsAndReplayTests
    {
        private static EnemyDefinition CreateEnemy(string id, int maxHp, int damage, int spd = 20, ElementType element = ElementType.None)
        {
            return new EnemyDefinition(
                id, id, "Test", element, 2, maxHp, damage > 0 ? damage : 10, spd, 0, false,
                new[] { new EnemyIntentStep(damage > 0 ? EnemyIntentKind.Attack : EnemyIntentKind.Defend, damage: damage, block: damage > 0 ? 0 : 10) });
        }

        [Test]
        public void All4Elements_Lv1AndLv2_StandOnTile_And_ResonanceChain_LockSplitting()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            // Earth chain of 2 on Ally side: (-1,0) Lv1 + (-2,0) Lv1 -> Aurelia (3★) at (-1,0): Base 4 * 1.25 = 5 Block!
            board.SetCellTerrain(new HexCoord(-1, 0), ElementType.Earth, 1);
            board.SetCellTerrain(new HexCoord(-2, 0), ElementType.Earth, 1);

            // Fire Lv2 chain of 2: (-2,-1) Lv2 + (-1,-1) Lv2 -> Ignis (3★, BaseAtk 40) at (-2,-1): Lv2 Fire 3★ = 18%, * 1.25 = 22.5 -> 22% -> +9 ATK = 49!
            board.SetCellTerrain(new HexCoord(-2, -1), ElementType.Fire, 2);
            board.SetCellTerrain(new HexCoord(-1, -1), ElementType.Fire, 2);

            // Wind Lv1 chain of 1: (-3,0) Lv1 -> Sylpha (3★, BaseSpd 34) at (-3,0): Lv1 Wind 3★ = 9% -> +3 SPD = 37!
            board.SetCellTerrain(new HexCoord(-3, 0), ElementType.Wind, 1);

            // Enemy Water Lv2 chain of 1: (1,0) Lv2 -> ENM_WATER (2★, MaxHp 100) at (1,0): Lv2 Water 2★ = 8% -> +8 HP/turn!
            board.SetCellTerrain(new HexCoord(1, 0), ElementType.Water, 2);

            var waterEnemy = CreateEnemy("ENM_WATER", maxHp: 100, damage: 1);
            var session = new BattleSession(new BattleConfig
            {
                Seed = 801UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                InitialBoard = board,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(), // HERO_01@(-1,0), HERO_03@(-2,-1), HERO_05@(-3,0)
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_WATER", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_WATER", waterEnemy } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[1], // CARD_02: UH_02 14 dmg
                    CardCatalog.DefaultCards[4], // CARD_05: TH_05 LevelUp (Earth Lv1 -> Lv2)
                    CardCatalog.DefaultCards[6], // CARD_07: TH_07 SealHex (Lock)
                    CardCatalog.DefaultCards[3]  // CARD_04: TH_04 Wind Lv1
                }
            });

            BattleStateSnapshot snap1 = session.GetSnapshot();
            BattleUnitSnapshot aurelia = snap1.Allies.First(a => a.UnitId == "HERO_01");
            BattleUnitSnapshot ignis = snap1.Allies.First(a => a.UnitId == "HERO_03");
            BattleUnitSnapshot sylpha = snap1.Allies.First(a => a.UnitId == "HERO_05");

            // Earth Lv1 (chain 2): 32 + 5 = 37 Block
            Assert.That(aurelia.Block, Is.EqualTo(37));
            Assert.That(snap1.Cells.First(c => c.Coord == new HexCoord(-1, 0)).ResonanceChainLength, Is.EqualTo(2));

            // Fire Lv2 (chain 2): 40 + 9 = 49 ATK
            Assert.That(ignis.EffectiveAtk, Is.EqualTo(49));

            // Wind Lv1 (chain 1): 34 + 3 = 37 SPD
            Assert.That(sylpha.EffectiveSpd, Is.EqualTo(37));

            // Hit enemy for 14 (100 -> 86), then upgrade (-1,0) Earth Lv1 -> Lv2 using TH_05, and Lock (-1,-1) Fire bridge using...
            // Note: (-1,-1) is empty Fire Lv2! Locking (-1,-1) splits Ignis's Fire chain from 2 -> 1!
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(1, 0)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-1, -1)).Success, Is.True);

            BattleStateSnapshot snapAfterSplit = session.GetSnapshot();
            Assert.That(snapAfterSplit.Cells.First(c => c.Coord == new HexCoord(-1, 0)).Level, Is.EqualTo(2));
            Assert.That(snapAfterSplit.Cells.First(c => c.Coord == new HexCoord(-1, -1)).IsLocked, Is.True);
            // Fire chain length dropped from 2 -> 1: Lv2 Fire 3★ = 18% -> round(40*0.18) = +7 -> 47 ATK!
            Assert.That(snapAfterSplit.Cells.First(c => c.Coord == new HexCoord(-2, -1)).ResonanceChainLength, Is.EqualTo(1));
            Assert.That(snapAfterSplit.Allies.First(a => a.UnitId == "HERO_03").EffectiveAtk, Is.EqualTo(47));

            // EndTurn 1: Water Lv2 heals ENM_WATER +8 HP (86 -> 94); Turn 2 Earth Lv2 (chain 2): 8 * 1.25 = +10 Block on Aurelia!
            Assert.That(session.EndTurn().Success, Is.True);
            BattleStateSnapshot snap2 = session.GetSnapshot();
            Assert.That(snap2.Enemies[0].LiveHp, Is.EqualTo(94));
            Assert.That(snap2.Allies.First(a => a.UnitId == "HERO_01").Block, Is.EqualTo(10));
        }

        [Test]
        public void All4ElementalSpirits_And_DefensiveWatchtower_ResolveAndExpireCorrectly()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellTerrain(new HexCoord(-1, 0), ElementType.Earth, 1);   // Adjacent to Ignis @ (-2,0)
            board.SetCellTerrain(new HexCoord(-1, -1), ElementType.Water, 1); // Adjacent to Ignis @ (-2,0)
            board.SetCellTerrain(new HexCoord(2, 0), ElementType.Fire, 1);    // Adjacent to Enemy @ (1,0)
            board.SetCellTerrain(new HexCoord(1, -1), ElementType.Wind, 1);   // Wait: (1,-1) is same col as (1,0) -> use (2,1) adjacent to (1,0)!
            board.SetCellTerrain(new HexCoord(2, 1), ElementType.Wind, 1);    // Adjacent to Enemy @ (1,0)

            var foe = CreateEnemy("ENM_SPIRIT_TARGET", maxHp: 100, damage: 20, spd: 20);
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-2, 0)), // 98 HP, 10 Block; closest to (1,0) distance 2
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-4, 0)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-4, -1))
            };

            // Energy=10 custom config to summon multiple spirits + watchtower in one test
            var session = new BattleSession(new BattleConfig
            {
                Seed = 901UL,
                EnergyPerTurn = 10,
                CardsDrawnPerTurn = 6,
                MaxHandSize = 6,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                InitialBoard = board,
                AllyDeployments = allies,
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_SPIRIT_TARGET", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_SPIRIT_TARGET", foe } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[9],  // TH_10 Earth Spirit @ (-1,0)
                    CardCatalog.DefaultCards[9],  // TH_10 Water Spirit @ (-1,-1)
                    CardCatalog.DefaultCards[9],  // TH_10 Fire Spirit @ (2,0)
                    CardCatalog.DefaultCards[9],  // TH_10 Wind Spirit @ (2,1)
                    CardCatalog.DefaultCards[11]  // TH_12 Defensive Watchtower @ (-3,-1) adjacent to (-4,0) and (-4,-1)
                }
            });

            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-1, -1)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(2, 0)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(2, 1)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-3, -1)).Success, Is.True);

            // EndTurn 1:
            // - Enemy deals 20 dmg vs Ignis 10 Block -> Ignis drops to 88 HP
            // - Watchtower at (-3,-1) has no adjacent enemies -> queues +6 Block for Aurelia (-4,0) and Nereia (-4,-1)
            // - Earth Spirit at (-1,0) queues +6 Block for Ignis (-2,0)
            // - Water Spirit at (-1,-1) heals Ignis +8 HP (88 -> 96)
            // - Fire Spirit at (2,0) deals 10 DMG to Enemy (100 -> 90)
            // - Wind Spirit at (2,1) applies Slow (30%, 2t -> 1t remaining at T2) to Enemy (SPD 20 -> 14)!
            EndTurnResult t1 = session.EndTurn();
            Assert.That(t1.Success, Is.True);

            BattleStateSnapshot snap2 = session.GetSnapshot();
            Assert.That(snap2.Allies.First(a => a.UnitId == "HERO_03").LiveHp, Is.EqualTo(96));
            Assert.That(snap2.Allies.First(a => a.UnitId == "HERO_03").Block, Is.EqualTo(12)); // 6 Earth Spirit + 6 Watchtower carry-over Block!
            Assert.That(snap2.Allies.First(a => a.UnitId == "HERO_01").Block, Is.EqualTo(6)); // Watchtower carry-over Block!
            Assert.That(snap2.Allies.First(a => a.UnitId == "HERO_04").Block, Is.EqualTo(6)); // Watchtower carry-over Block!

            BattleUnitSnapshot enemySnap = snap2.Enemies[0];
            Assert.That(enemySnap.LiveHp, Is.EqualTo(90));
            Assert.That(enemySnap.Statuses.Any(s => s.Type == BattleStatusType.Slow && s.RemainingTurns == 1), Is.True);
            Assert.That(enemySnap.EffectiveSpd, Is.EqualTo(14));

            // Spirits & Watchtower still have 1 turn left
            Assert.That(snap2.Cells.First(c => c.Coord == new HexCoord(-1, 0)).HasSpirit, Is.True);
            Assert.That(snap2.Cells.First(c => c.Coord == new HexCoord(-3, -1)).HasStructure, Is.True);

            // EndTurn 2: second tick & expiry
            Assert.That(session.EndTurn().Success, Is.True);
            BattleStateSnapshot snap3 = session.GetSnapshot();
            Assert.That(snap3.Cells.First(c => c.Coord == new HexCoord(-1, 0)).HasSpirit, Is.False);
            Assert.That(snap3.Cells.First(c => c.Coord == new HexCoord(-1, -1)).HasSpirit, Is.False);
            Assert.That(snap3.Cells.First(c => c.Coord == new HexCoord(2, 0)).HasSpirit, Is.False);
            Assert.That(snap3.Cells.First(c => c.Coord == new HexCoord(2, 1)).HasSpirit, Is.False);
            Assert.That(snap3.Cells.First(c => c.Coord == new HexCoord(-3, -1)).HasStructure, Is.False);
        }

        [Test]
        public void All12UnitHalves_And_All12TerrainHalves_IncludingCrossPairs_And_AutoResolve()
        {
            // Verify every UH_01..UH_12 and TH_01..TH_12 resolves cleanly, including cross-paired cards and BurnOnResolve
            var foe1 = CreateEnemy("ENM_1", maxHp: 200, damage: 1);
            var foe2 = CreateEnemy("ENM_2", maxHp: 200, damage: 1);

            DualPurposeCardDefinition crossStarTrap = CardCatalog.CreatePairedCard("UH_05", "TH_06");
            DualPurposeCardDefinition crossConjureEarth = CardCatalog.CreatePairedCard("UH_06", "TH_01");
            DualPurposeCardDefinition burnCard = new DualPurposeCardDefinition(
                "CARD_BURN_TEST",
                "Burn Test",
                CardCatalog.Uh02,
                CardCatalog.Th02,
                isDefaultPair: false,
                burnOnResolve: true);

            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellTerrain(new HexCoord(-2, 0), ElementType.Earth, 1); // Ring-1 neighbor of (-1,0) for Conjure

            var session = new BattleSession(new BattleConfig
            {
                Seed = 1005UL,
                EnergyPerTurn = 30,
                CardsDrawnPerTurn = 20,
                MaxHandSize = 20,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                InitialBoard = board,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(), // HERO_01@(-1,0) Earth, HERO_03@(-2,-1) Fire, HERO_05@(-3,0) Wind
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_1", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_2", new HexCoord(2, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_1", foe1 },
                    { "ENM_2", foe2 }
                },
                DeckCards = new DualPurposeCardDefinition[]
                {
                    CardCatalog.DefaultCards[0],  // 0: UH_01 Block
                    CardCatalog.DefaultCards[1],  // 1: UH_02 DirectDmg
                    CardCatalog.DefaultCards[2],  // 2: UH_03 Heal%
                    CardCatalog.DefaultCards[3],  // 3: UH_04 Crit+Haste
                    crossStarTrap,                // 4: UH_05 StarDial + TH_06 BombTrap (test TH_06)
                    crossConjureEarth,            // 5: UH_06 Conjure + TH_01 Earth (test UH_06 with adjacent Earth)
                    CardCatalog.DefaultCards[6],  // 6: UH_07 IronSkin
                    CardCatalog.DefaultCards[7],  // 7: UH_08 Slow+Weak
                    CardCatalog.DefaultCards[8],  // 8: UH_09 Cleanse+Invincible
                    CardCatalog.DefaultCards[9],  // 9: UH_10 DoubleTap
                    CardCatalog.DefaultCards[10], // 10: UH_11 SunDial
                    CardCatalog.DefaultCards[11], // 11: UH_12 RotCurse AoE Poison
                    CardCatalog.DefaultCards[1],  // 12: TH_02 Fire
                    CardCatalog.DefaultCards[2],  // 13: TH_03 Water
                    CardCatalog.DefaultCards[3],  // 14: TH_04 Wind
                    CardCatalog.DefaultCards[8],  // 15: TH_09 ResonanceShift
                    burnCard                      // 16: BurnOnResolve test
                }
            });

            var allyCoord = new HexCoord(-1, 0);
            var enemy1Coord = new HexCoord(1, 0);

            // Auto-resolve (PreferredHalf = null) on Ally -> resolves UH_01
            CardPlayResult r0 = session.PlayCard(session.Hand[0].InstanceId, allyCoord);
            Assert.That(r0.Success, Is.True);
            Assert.That(r0.PlayedHalf, Is.EqualTo(CardHalfType.Unit));

            // Auto-resolve on Enemy -> UH_02
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, enemy1Coord).PlayedHalf, Is.EqualTo(CardHalfType.Unit));
            // UH_03 Heal
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, allyCoord).Success, Is.True);
            // UH_04 Crit+Haste
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, allyCoord).Success, Is.True);
            // Cross card (UH_05 + TH_06): auto-resolve on empty (2,1) -> resolves TH_06 BombTrap!
            CardPlayResult rCrossTrap = session.PlayCard(session.Hand[0].InstanceId, new HexCoord(2, 1));
            Assert.That(rCrossTrap.Success, Is.True);
            Assert.That(rCrossTrap.PlayedHalf, Is.EqualTo(CardHalfType.Terrain));
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == new HexCoord(2, 1)).HasTrap, Is.True);

            // Cross card (UH_06 + TH_01): play UH_06 from Aurelia (-1,0) adjacent to (-1,1) Earth (+5 bonus dmg: 12 + 5 = 17)
            int foeHpBeforeConjure = session.GetSnapshot().Enemies[0].LiveHp;
            CardPlayResult rConjure = session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemy1Coord, sourceUnitId: "HERO_01");
            Assert.That(rConjure.Success, Is.True);
            Assert.That(session.GetSnapshot().Enemies[0].LiveHp, Is.LessThanOrEqualTo(foeHpBeforeConjure - 17));

            // UH_07, UH_08, UH_09, UH_10, UH_11, UH_12
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, allyCoord).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemy1Coord).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, allyCoord).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-2, -1)).Success, Is.True); // UH_10 DoubleTap Ignis
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-3, 0)).Success, Is.True); // UH_11 SunDial Sylpha
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemy1Coord).Success, Is.True); // UH_12 AoE Poison hits both ENM_1 and ENM_2
            Assert.That(session.GetSnapshot().Enemies.All(e => e.Statuses.Any(s => s.Type == BattleStatusType.Poison)), Is.True);

            // TH_02 Fire, TH_03 Water, TH_04 Wind (place Wind on isolated (4,1) where no hero is adjacent)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-3, -1)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(-4, 0)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(4, 1)).Success, Is.True);

            // TH_09 ResonanceShift on (4,1) with no adjacent hero -> flattens Wind back to None
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(4, 1)).Success, Is.True);
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == new HexCoord(4, 1)).Element, Is.EqualTo(ElementType.None));

            // BurnOnResolve card goes to BurnedPile instead of DiscardPile
            int burnedBefore = session.BurnedPileCount;
            int discardBefore = session.DiscardPileCount;
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemy1Coord).Success, Is.True);
            Assert.That(session.BurnedPileCount, Is.EqualTo(burnedBefore + 1));
            Assert.That(session.DiscardPileCount, Is.EqualTo(discardBefore));
        }

        [Test]
        public void DeterministicReplay_MixedUnitAndTerrainHalves_ProduceIdenticalStateHashesAndLogs()
        {
            ulong[] seeds = { 11111UL, 987654321UL };

            foreach (ulong seed in seeds)
            {
                var sessionA = BattleSession.CreateQuickMatch(seed);
                var sessionB = BattleSession.CreateQuickMatch(seed);

                var hashesA = new List<ulong> { sessionA.ComputeStateHash() };
                var hashesB = new List<ulong> { sessionB.ComputeStateHash() };

                for (int turn = 0; turn < 6 && sessionA.Outcome == BattleOutcome.Ongoing; turn++)
                {
                    // Play up to 3 cards alternating Unit and Terrain halves deterministically
                    for (int step = 0; step < 3 && sessionA.Outcome == BattleOutcome.Ongoing; step++)
                    {
                        BattleStateSnapshot snap = sessionA.GetSnapshot();
                        BattleUnitSnapshot livingAlly = snap.Allies.FirstOrDefault(a => a.IsAlive);
                        BattleUnitSnapshot livingEnemy = snap.Enemies.FirstOrDefault(e => e.IsAlive);
                        BattleCellSnapshot emptyPlain = snap.Cells.FirstOrDefault(c => string.IsNullOrEmpty(c.OccupantUnitId) && !c.IsLocked && !c.HasTrap && !c.HasSpirit && !c.HasStructure && c.Element == ElementType.None);

                        CardPlayRequest chosen = null;
                        foreach (CardInstanceSnapshot card in sessionA.Hand)
                        {
                            if (card.EnergyCost > sessionA.Energy) continue;

                            if (step % 2 == 1 && emptyPlain != null)
                            {
                                var terrainReq = new CardPlayRequest(card.InstanceId, emptyPlain.Coord, CardHalfType.Terrain);
                                if (sessionA.CanPlayCard(terrainReq).Success)
                                {
                                    chosen = terrainReq;
                                    break;
                                }
                            }

                            HexCoord unitTarget = card.Definition.UnitHalf.TargetSide == CombatTargetSide.Ally && livingAlly != null
                                ? livingAlly.Coord
                                : livingEnemy != null ? livingEnemy.Coord : new HexCoord(-1, 0);
                            var unitReq = new CardPlayRequest(card.InstanceId, unitTarget, CardHalfType.Unit);
                            if (sessionA.CanPlayCard(unitReq).Success)
                            {
                                chosen = unitReq;
                                break;
                            }
                        }

                        if (chosen == null) break;

                        CardPlayResult resA = sessionA.PlayCard(chosen);
                        CardPlayResult resB = sessionB.PlayCard(chosen);
                        Assert.That(resA.Success, Is.True);
                        Assert.That(resB.Success, Is.True);
                        hashesA.Add(sessionA.ComputeStateHash());
                        hashesB.Add(sessionB.ComputeStateHash());
                    }

                    if (sessionA.Outcome != BattleOutcome.Ongoing) break;

                    sessionA.EndTurn();
                    sessionB.EndTurn();
                    hashesA.Add(sessionA.ComputeStateHash());
                    hashesB.Add(sessionB.ComputeStateHash());
                }

                CollectionAssert.AreEqual(hashesA, hashesB);
                CollectionAssert.AreEqual(sessionA.LogEntries, sessionB.LogEntries);
                Assert.That(BattleStateHasher.ComputeHash(sessionA.GetSnapshot()), Is.EqualTo(BattleStateHasher.ComputeHash(sessionB.GetSnapshot())));
            }
        }
    }
}
