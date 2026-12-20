using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Replay;
using Game.Core.Run;
using NUnit.Framework;

namespace Game.Core.Tests.Run
{
    [TestFixture]
    public sealed class RunBattleIntegrationTests
    {
        private static EnemyDefinition CreateTestEnemy(
            string id,
            int maxHp = 200,
            int damage = 5,
            int spd = 10,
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
                startingBlock: 0,
                isBoss: false,
                intentPattern: new[]
                {
                    new EnemyIntentStep(
                        damage > 0 ? EnemyIntentKind.Attack : EnemyIntentKind.Defend,
                        damage: damage,
                        block: damage > 0 ? 0 : 5)
                });
        }

        [Test]
        public void Power_FirstShield_Grants10BlockToLivingAlliesAtBattleStart_AndLogsPassive()
        {
            var config = new BattleConfig
            {
                Seed = 1001UL,
                EnableHeroPassives = false,
                ShuffleInitialDeck = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_DUMMY", CreateTestEnemy("ENM_DUMMY") }
                },
                DeckCards = CardCatalog.DefaultCards,
                ActivePowerIds = new[] { PowerCatalog.FirstShield.PowerId },
                InitialAllyHpOverrides = new Dictionary<string, int>
                {
                    { HeroCatalog.Sylpha.Id, 0 } // KO'd hero should NOT receive Block
                }
            };

            var session = new BattleSession(config);
            Assert.That(session.HasActivePower(PowerCatalog.FirstShield.PowerId), Is.True);

            BattleStateSnapshot snap = session.GetSnapshot();
            BattleUnitSnapshot aurelia = snap.Allies.First(a => a.UnitId == HeroCatalog.Aurelia.Id);
            BattleUnitSnapshot ignis = snap.Allies.First(a => a.UnitId == HeroCatalog.Ignis.Id);
            BattleUnitSnapshot sylpha = snap.Allies.First(a => a.UnitId == HeroCatalog.Sylpha.Id);

            Assert.That(aurelia.Block, Is.EqualTo(HeroCatalog.Aurelia.StartingBlock + 10));
            Assert.That(ignis.Block, Is.EqualTo(HeroCatalog.Ignis.StartingBlock + 10));
            Assert.That(sylpha.IsAlive, Is.False);
            Assert.That(sylpha.Block, Is.EqualTo(0));

            Assert.That(session.LogEntries.Any(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.ActorId == "POWER" &&
                l.TargetId == PowerCatalog.FirstShield.PowerId &&
                l.Value == PowerCatalog.FirstShield.ParamValue &&
                l.Detail == PowerCatalog.FirstShield.Name), Is.True);
        }

        [Test]
        public void Power_QuickDraw_DrawsFifthCardOnTurn1_EvenWhenMaxHandSizeIs4_ThenReturnsTo4OnTurn2()
        {
            var config = new BattleConfig
            {
                Seed = 1002UL,
                CardsDrawnPerTurn = 4,
                MaxHandSize = 4,
                EnableHeroPassives = false,
                ShuffleInitialDeck = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_DUMMY", CreateTestEnemy("ENM_DUMMY", maxHp: 300, damage: 1) }
                },
                DeckCards = CardCatalog.DefaultCards,
                ActivePowerIds = new[] { PowerCatalog.QuickDraw.PowerId }
            };

            var session = new BattleSession(config);
            Assert.That(session.Turn, Is.EqualTo(1));
            Assert.That(session.Hand.Count, Is.EqualTo(5));
            Assert.That(session.LogEntries.Count(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.ActorId == "POWER" &&
                l.TargetId == PowerCatalog.QuickDraw.PowerId &&
                l.Value == PowerCatalog.QuickDraw.ParamValue &&
                l.Detail == PowerCatalog.QuickDraw.Name), Is.EqualTo(1));

            EndTurnResult endTurn = session.EndTurn();
            Assert.That(endTurn.Success, Is.True);
            Assert.That(session.Turn, Is.EqualTo(2));
            Assert.That(session.Hand.Count, Is.EqualTo(4));
            Assert.That(session.LogEntries.Count(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.TargetId == PowerCatalog.QuickDraw.PowerId), Is.EqualTo(1));
        }

        [Test]
        public void Power_TerraGuard_Grants6BlockToAdjacentAlliesOnly_OnTerrainChange()
        {
            // Aurelia at (-1, 0), Sylpha at (-3, 0). Empty plain tile (-2, 0) is adjacent to BOTH (-1,0) and (-3,0)?
            // Wait: (-1,0) and (-2,0) have distance 1? Let's verify: (-2,0) is even X, offsets include (1,0) -> (-1,0) and (-1,0) -> (-3,0)!
            // Ignis at (-4, -1) is NOT adjacent to (-2, 0).
            var board = HexBoard.CreateDemo20Board();
            var allySlots = new[]
            {
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-3, 0)),
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-4, -1))
            };

            var config = new BattleConfig
            {
                Seed = 1003UL,
                InitialBoard = board,
                EnableHeroPassives = false,
                ShuffleInitialDeck = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = allySlots,
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(2, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_DUMMY", CreateTestEnemy("ENM_DUMMY", maxHp: 300, damage: 1) }
                },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[0], // CARD_01: TH_01 Earth Hex (Transform)
                    CardCatalog.DefaultCards[4], // CARD_05: TH_05 Terrain Upgrade (LevelUp)
                    CardCatalog.DefaultCards[10], // CARD_11: TH_11 Bombardment (Bombardment)
                    CardCatalog.DefaultCards[1]
                },
                ActivePowerIds = new[] { PowerCatalog.TerraGuard.PowerId }
            };

            var session = new BattleSession(config);
            int aureliaBaseBlock = session.GetSnapshot().Allies.First(a => a.UnitId == HeroCatalog.Aurelia.Id).Block;
            int sylphaBaseBlock = session.GetSnapshot().Allies.First(a => a.UnitId == HeroCatalog.Sylpha.Id).Block;
            int ignisBaseBlock = session.GetSnapshot().Allies.First(a => a.UnitId == HeroCatalog.Ignis.Id).Block;

            // Play TH_01 Transform on (-2, 0) -> adjacent to Aurelia (-1,0) and Sylpha (-3,0), NOT Ignis (-4,-1)
            string transformCard = session.Hand[0].InstanceId;
            CardPlayResult transformRes = session.PlayCard(transformCard, CardHalfType.Terrain, new HexCoord(-2, 0));
            Assert.That(transformRes.Success, Is.True);

            BattleStateSnapshot afterTransform = session.GetSnapshot();
            Assert.That(afterTransform.Allies.First(a => a.UnitId == HeroCatalog.Aurelia.Id).Block, Is.EqualTo(aureliaBaseBlock + 6));
            Assert.That(afterTransform.Allies.First(a => a.UnitId == HeroCatalog.Sylpha.Id).Block, Is.EqualTo(sylphaBaseBlock + 6));
            Assert.That(afterTransform.Allies.First(a => a.UnitId == HeroCatalog.Ignis.Id).Block, Is.EqualTo(ignisBaseBlock));

            // Play TH_05 LevelUp on (-2, 0) -> grants +6 more Block to Aurelia & Sylpha
            string levelUpCard = session.Hand[0].InstanceId;
            CardPlayResult levelUpRes = session.PlayCard(levelUpCard, CardHalfType.Terrain, new HexCoord(-2, 0));
            Assert.That(levelUpRes.Success, Is.True);

            BattleStateSnapshot afterLevelUp = session.GetSnapshot();
            Assert.That(afterLevelUp.Allies.First(a => a.UnitId == HeroCatalog.Aurelia.Id).Block, Is.EqualTo(aureliaBaseBlock + 12));
            Assert.That(afterLevelUp.Allies.First(a => a.UnitId == HeroCatalog.Sylpha.Id).Block, Is.EqualTo(sylphaBaseBlock + 12));
            Assert.That(afterLevelUp.Allies.First(a => a.UnitId == HeroCatalog.Ignis.Id).Block, Is.EqualTo(ignisBaseBlock));

            Assert.That(session.LogEntries.Count(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.ActorId == "POWER" &&
                l.TargetId == PowerCatalog.TerraGuard.PowerId &&
                l.Value == PowerCatalog.TerraGuard.ParamValue &&
                l.Detail == PowerCatalog.TerraGuard.Name), Is.EqualTo(2));
        }

        [Test]
        public void Power_VenomSpark_Deals4SplashDamageToAdjacentEnemies_WhenPoisonApplied()
        {
            // Enemy A at (1, 0), Enemy B (adjacent to (1,0)) at (2, 0), Enemy C (far, not adjacent) at (4, 0)
            var enemyA = CreateTestEnemy("ENM_A", maxHp: 100, damage: 1);
            var enemyB = CreateTestEnemy("ENM_B", maxHp: 100, damage: 1);
            var enemyC = CreateTestEnemy("ENM_C", maxHp: 100, damage: 1);

            // Use StarDial on Ignis (HERO_03): deals 24 Fire DMG and applies Poison to frontmost enemy (Enemy A at (1,0))
            var config = new BattleConfig
            {
                Seed = 1004UL,
                EnableHeroPassives = false,
                ShuffleInitialDeck = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_A", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_B", new HexCoord(2, 0)),
                    new EnemyDeploymentSlot("ENM_C", new HexCoord(4, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_A", enemyA },
                    { "ENM_B", enemyB },
                    { "ENM_C", enemyC }
                },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[4], // CARD_05: UH_05 StarDial (cost 0)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1],
                    CardCatalog.DefaultCards[2]
                },
                ActivePowerIds = new[] { PowerCatalog.VenomSpark.PowerId }
            };

            var session = new BattleSession(config);
            string starDialCard = session.Hand[0].InstanceId;

            // Target Ignis with StarDial -> Solar Lance hits Enemy A at (1,0) and applies Poison
            CardPlayResult res = session.PlayCard(starDialCard, CardHalfType.Unit, new HexCoord(-2, -1));
            Assert.That(res.Success, Is.True);

            BattleStateSnapshot snap = session.GetSnapshot();
            BattleUnitSnapshot snapA = snap.Enemies.First(e => e.UnitId == "ENM_A");
            BattleUnitSnapshot snapB = snap.Enemies.First(e => e.UnitId == "ENM_B");
            BattleUnitSnapshot snapC = snap.Enemies.First(e => e.UnitId == "ENM_C");

            Assert.That(snapA.Statuses.Any(s => s.Type == BattleStatusType.Poison), Is.True);
            Assert.That(snapB.LiveHp, Is.EqualTo(100 - PowerCatalog.VenomSpark.ParamValue));
            Assert.That(snapC.LiveHp, Is.EqualTo(100));

            Assert.That(session.LogEntries.Any(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.ActorId == "POWER" &&
                l.TargetId == PowerCatalog.VenomSpark.PowerId &&
                l.Value == PowerCatalog.VenomSpark.ParamValue &&
                l.Detail == PowerCatalog.VenomSpark.Name), Is.True);
        }

        [Test]
        public void Power_DialEcho_Heals8PercentMaxHpOnStarDialAndSunDial()
        {
            // Ignis MaxHp = 98 -> 8% of 98 = 7.84 -> Math.Round = 8
            int expectedHeal = Math.Max(1, (int)Math.Round(HeroCatalog.Ignis.MaxHp * (PowerCatalog.DialEcho.ParamValue / 100f)));
            Assert.That(expectedHeal, Is.EqualTo(8));

            var config = new BattleConfig
            {
                Seed = 1005UL,
                EnableHeroPassives = false,
                ShuffleInitialDeck = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_DUMMY", CreateTestEnemy("ENM_DUMMY", maxHp: 500, damage: 1) }
                },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[4],  // CARD_05: UH_05 StarDial (cost 0)
                    CardCatalog.DefaultCards[10], // CARD_11: UH_11 SunDial (cost 2)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                },
                ActivePowerIds = new[] { PowerCatalog.DialEcho.PowerId },
                InitialAllyHpOverrides = new Dictionary<string, int>
                {
                    { HeroCatalog.Ignis.Id, 50 }
                }
            };

            var session = new BattleSession(config);
            string starDial = session.Hand[0].InstanceId;
            string sunDial = session.Hand[1].InstanceId;

            Assert.That(session.PlayCard(starDial, CardHalfType.Unit, new HexCoord(-2, -1)).Success, Is.True);
            BattleStateSnapshot afterStar = session.GetSnapshot();
            Assert.That(afterStar.Allies.First(a => a.UnitId == HeroCatalog.Ignis.Id).LiveHp, Is.EqualTo(50 + expectedHeal));

            Assert.That(session.PlayCard(sunDial, CardHalfType.Unit, new HexCoord(-2, -1)).Success, Is.True);
            BattleStateSnapshot afterSun = session.GetSnapshot();
            Assert.That(afterSun.Allies.First(a => a.UnitId == HeroCatalog.Ignis.Id).LiveHp, Is.EqualTo(50 + (expectedHeal * 2)));

            Assert.That(session.LogEntries.Count(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.ActorId == "POWER" &&
                l.TargetId == HeroCatalog.Ignis.Id &&
                l.Value == expectedHeal &&
                l.Detail == PowerCatalog.DialEcho.Name), Is.EqualTo(2));
        }

        [Test]
        public void Power_TowerSync_GrantsWarcry5ToLivingAllies_OnlyWhenTowerTargetsAllySide()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            List<HexCoord> enemySideExclusions = board.GetAllCoords().Where(c => c.IsEnemySide).ToList();

            var configTriggers = new BattleConfig
            {
                Seed = 1006UL,
                EnableHeroPassives = false,
                ShuffleInitialDeck = false,
                EnvTowerIntervalTurns = 1,
                EnvTowerTargetCount = 2,
                ExcludedTowerCoords = enemySideExclusions,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_DUMMY", CreateTestEnemy("ENM_DUMMY", maxHp: 300, damage: 1) }
                },
                DeckCards = CardCatalog.DefaultCards,
                ActivePowerIds = new[] { PowerCatalog.TowerSync.PowerId },
                InitialAllyHpOverrides = new Dictionary<string, int>
                {
                    { HeroCatalog.Sylpha.Id, 0 }
                }
            };

            var session = new BattleSession(configTriggers);
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(session.Turn, Is.EqualTo(2));

            BattleStateSnapshot turn2Snap = session.GetSnapshot();
            BattleUnitSnapshot aurelia = turn2Snap.Allies.First(a => a.UnitId == HeroCatalog.Aurelia.Id);
            BattleUnitSnapshot ignis = turn2Snap.Allies.First(a => a.UnitId == HeroCatalog.Ignis.Id);
            BattleUnitSnapshot sylpha = turn2Snap.Allies.First(a => a.UnitId == HeroCatalog.Sylpha.Id);

            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Warcry && s.Value == 5 && s.RemainingTurns == 1), Is.True);
            Assert.That(ignis.Statuses.Any(s => s.Type == BattleStatusType.Warcry && s.Value == 5 && s.RemainingTurns == 1), Is.True);
            Assert.That(ignis.EffectiveAtk, Is.EqualTo(HeroCatalog.Ignis.Atk + 5));
            Assert.That(sylpha.IsAlive, Is.False);
            Assert.That(sylpha.Statuses.Count, Is.EqualTo(0));

            Assert.That(session.LogEntries.Any(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.ActorId == "POWER" &&
                l.TargetId == PowerCatalog.TowerSync.PowerId &&
                l.Value == PowerCatalog.TowerSync.ParamValue &&
                l.Detail == PowerCatalog.TowerSync.Name), Is.True);

            // Negative case: exclude all Ally-side tiles so Tower only targets Enemy side -> TowerSync does NOT trigger
            List<HexCoord> allySideExclusions = board.GetAllCoords().Where(c => c.IsAllySide).ToList();
            var configNoAllyTarget = new BattleConfig
            {
                Seed = 1007UL,
                EnableHeroPassives = false,
                ShuffleInitialDeck = false,
                EnvTowerIntervalTurns = 1,
                EnvTowerTargetCount = 2,
                ExcludedTowerCoords = allySideExclusions,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_DUMMY", CreateTestEnemy("ENM_DUMMY", maxHp: 300, damage: 1) }
                },
                DeckCards = CardCatalog.DefaultCards,
                ActivePowerIds = new[] { PowerCatalog.TowerSync.PowerId }
            };

            var noTriggerSession = new BattleSession(configNoAllyTarget);
            Assert.That(noTriggerSession.EndTurn().Success, Is.True);
            BattleStateSnapshot noTriggerSnap = noTriggerSession.GetSnapshot();
            Assert.That(noTriggerSnap.Allies.All(a => !a.Statuses.Any(s => s.Type == BattleStatusType.Warcry)), Is.True);
            Assert.That(noTriggerSession.LogEntries.Any(l =>
                l.Action == BattleLogAction.PassiveTriggered &&
                l.TargetId == PowerCatalog.TowerSync.PowerId), Is.False);
        }

        [Test]
        public void FullRunRoundTrip_CombatPowerCampHealEliteBoss_PreservesHpPowersAndKoState()
        {
            var run = new RunController(20261220UL);
            string hero0 = run.Squad[0].HeroId; // Aurelia (140)
            string hero1 = run.Squad[1].HeroId; // Ignis (98)
            string hero2 = run.Squad[2].HeroId; // Sylpha (104)

            // Node 0: Combat
            Assert.That(run.EnterNode(0).Success, Is.True);
            BattleConfig combatCfg = run.CreateActiveBattleConfig();
            Assert.That(combatCfg.ActivePowerIds, Is.Empty);
            Assert.That(combatCfg.InitialAllyHpOverrides[hero0], Is.EqualTo(HeroCatalog.Aurelia.MaxHp));

            var combatSession = new BattleSession(combatCfg);
            Assert.That(combatSession.Outcome, Is.EqualTo(BattleOutcome.Ongoing));

            // Submit Combat victory with damaged Hero0, Hero1 and KO'd Hero2
            Assert.That(run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(hero0, 80),
                    new RunHeroBattleOutcome(hero1, 40),
                    new RunHeroBattleOutcome(hero2, 0)
                },
                turnsTaken: 2,
                totalDamageDealt: 100)).Success, Is.True);
            Assert.That(run.ClaimReward(0).Success, Is.True);

            // Node 1: PowerReward
            Assert.That(run.EnterNode(1).Success, Is.True);
            PowerDefinition acquiredPower = run.PendingChoice.Options[0].Power;
            Assert.That(run.ClaimReward(0).Success, Is.True);
            Assert.That(run.AcquiredPowers.Count, Is.EqualTo(1));

            // Node 2: Camp -> Heal 30% MaxHP (living only)
            Assert.That(run.EnterNode(2).Success, Is.True);
            Assert.That(run.ChooseCampHeal().Success, Is.True);
            int expectedHp0 = Math.Min(HeroCatalog.Aurelia.MaxHp, 80 + RunController.CalculateCampHealAmount(HeroCatalog.Aurelia.MaxHp));
            int expectedHp1 = Math.Min(HeroCatalog.Ignis.MaxHp, 40 + RunController.CalculateCampHealAmount(HeroCatalog.Ignis.MaxHp));
            Assert.That(run.Squad[0].CurrentHp, Is.EqualTo(expectedHp0));
            Assert.That(run.Squad[1].CurrentHp, Is.EqualTo(expectedHp1));
            Assert.That(run.Squad[2].CurrentHp, Is.EqualTo(0));

            // Node 3: EliteCombat -> ActivePowerIds & InitialAllyHpOverrides flow into BattleSession
            Assert.That(run.EnterNode(3).Success, Is.True);
            BattleConfig eliteCfg = run.CreateActiveBattleConfig();
            Assert.That(eliteCfg.ActivePowerIds, Contains.Item(acquiredPower.PowerId));
            Assert.That(eliteCfg.InitialAllyHpOverrides[hero0], Is.EqualTo(expectedHp0));
            Assert.That(eliteCfg.InitialAllyHpOverrides[hero1], Is.EqualTo(expectedHp1));
            Assert.That(eliteCfg.InitialAllyHpOverrides[hero2], Is.EqualTo(0));

            var eliteSession = new BattleSession(eliteCfg);
            Assert.That(eliteSession.HasActivePower(acquiredPower.PowerId), Is.True);
            BattleStateSnapshot eliteStart = eliteSession.GetSnapshot();
            Assert.That(eliteStart.Allies.First(a => a.UnitId == hero0).LiveHp, Is.EqualTo(expectedHp0));
            Assert.That(eliteStart.Allies.First(a => a.UnitId == hero1).LiveHp, Is.EqualTo(expectedHp1));
            BattleUnitSnapshot eliteHero2 = eliteStart.Allies.First(a => a.UnitId == hero2);
            Assert.That(eliteHero2.IsAlive, Is.False);
            Assert.That(eliteHero2.LiveHp, Is.EqualTo(0));
            Assert.That(eliteHero2.Block, Is.EqualTo(0));
            Assert.That(eliteHero2.Statuses.Count, Is.EqualTo(0));

            Assert.That(run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(hero0, expectedHp0 - 10),
                    new RunHeroBattleOutcome(hero1, expectedHp1 - 5),
                    new RunHeroBattleOutcome(hero2, 0)
                },
                turnsTaken: 3,
                totalDamageDealt: 180)).Success, Is.True);

            // Claim Power or Card from Elite reward
            Assert.That(run.ClaimReward(0).Success, Is.True);

            // Node 4: BossCombat -> ENV_TOWER active & all acquired powers active
            Assert.That(run.EnterNode(4).Success, Is.True);
            BattleConfig bossCfg = run.CreateActiveBattleConfig();
            Assert.That(bossCfg.EnvTowerIntervalTurns, Is.EqualTo(1));
            Assert.That(bossCfg.ActivePowerIds.Count, Is.EqualTo(run.AcquiredPowers.Count));

            var bossSession = new BattleSession(bossCfg);
            Assert.That(bossSession.GetSnapshot().Allies.First(a => a.UnitId == hero2).IsAlive, Is.False);

            Assert.That(run.SubmitBattleResult(new RunBattleResult(
                victory: true,
                heroOutcomes: new[]
                {
                    new RunHeroBattleOutcome(hero0, 50),
                    new RunHeroBattleOutcome(hero1, 30),
                    new RunHeroBattleOutcome(hero2, 0)
                },
                turnsTaken: 4,
                totalDamageDealt: 250)).Success, Is.True);

            Assert.That(run.Status, Is.EqualTo(RunStatus.Victory));
            Assert.That(run.Summary, Is.Not.Null);
            Assert.That(run.Summary.SurvivingHeroCount, Is.EqualTo(2));
        }

        [Test]
        public void CarriedZeroHp_AllAlliesDeadAtStart_EndsGracefullyInDefeat()
        {
            var config = new BattleConfig
            {
                Seed = 7777UL,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = EnemyCatalog.CreateQuickMatchSlots(),
                DeckCards = CardCatalog.DefaultCards,
                ActivePowerIds = new[] { PowerCatalog.FirstShield.PowerId, PowerCatalog.QuickDraw.PowerId },
                InitialAllyHpOverrides = new Dictionary<string, int>
                {
                    { HeroCatalog.Aurelia.Id, 0 },
                    { HeroCatalog.Ignis.Id, -10 }, // clamped to 0
                    { HeroCatalog.Sylpha.Id, 0 }
                }
            };

            var session = new BattleSession(config);
            Assert.That(session.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(session.Phase, Is.EqualTo(BattlePhase.Ended));
            Assert.That(session.GetSnapshot().Allies.All(a => !a.IsAlive && a.LiveHp == 0 && a.Block == 0), Is.True);
            Assert.That(session.EndTurn().Success, Is.False);
        }

        [Test]
        public void ReplayParity_RunBattleWithActivePowers_JsonRoundTripMatchesExactHash()
        {
            var run = new RunController(98765UL);
            string hero0 = run.Squad[0].HeroId;
            string hero1 = run.Squad[1].HeroId;
            string hero2 = run.Squad[2].HeroId;

            Assert.That(run.EnterNode(0).Success, Is.True);
            Assert.That(run.SubmitBattleResult(new RunBattleResult(
                true,
                new[]
                {
                    new RunHeroBattleOutcome(hero0, 90),
                    new RunHeroBattleOutcome(hero1, 55),
                    new RunHeroBattleOutcome(hero2, 0)
                })).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);

            // Node 1: acquire a Power
            Assert.That(run.EnterNode(1).Success, Is.True);
            PowerDefinition chosenPower = run.PendingChoice.Options[0].Power;
            Assert.That(run.ClaimReward(0).Success, Is.True);

            // Node 2: Camp skip
            Assert.That(run.EnterNode(2).Success, Is.True);
            Assert.That(run.SkipPendingChoice().Success, Is.True);

            // Node 3: Elite -> RecordedBattleSession with Run powers & carried HP (including 0 HP KO'd hero2)
            Assert.That(run.EnterNode(3).Success, Is.True);
            RecordedBattleSession recorded = RecordedBattleSession.CreateForRun(run, carryOverHeroHp: true);

            BattleStateSnapshot startSnap = recorded.GetSnapshot();
            Assert.That(startSnap.Allies.First(a => a.UnitId == hero0).LiveHp, Is.EqualTo(90));
            Assert.That(startSnap.Allies.First(a => a.UnitId == hero0).MaxHp, Is.EqualTo(HeroCatalog.Aurelia.MaxHp));
            Assert.That(startSnap.Allies.First(a => a.UnitId == hero1).LiveHp, Is.EqualTo(55));
            Assert.That(startSnap.Allies.First(a => a.UnitId == hero2).IsAlive, Is.False);

            // Play a couple of turns
            for (int t = 0; t < 2 && recorded.Outcome == BattleOutcome.Ongoing; t++)
            {
                foreach (CardInstanceSnapshot card in recorded.Hand.ToArray())
                {
                    if (card.EnergyCost > recorded.Energy || recorded.Outcome != BattleOutcome.Ongoing)
                    {
                        continue;
                    }

                    BattleStateSnapshot snap = recorded.GetSnapshot();
                    HexCoord target = card.Definition.UnitHalf.TargetSide == CombatTargetSide.Ally
                        ? snap.Allies.First(a => a.IsAlive).Coord
                        : snap.Enemies.First(e => e.IsAlive).Coord;
                    recorded.PlayCard(card.InstanceId, CardHalfType.Unit, target);
                }

                if (recorded.Outcome == BattleOutcome.Ongoing)
                {
                    Assert.That(recorded.EndTurn().Success, Is.True);
                }
            }

            BattleReplayLog log = recorded.BuildReplayLog();
            Assert.That(log.InitialConfig.ActivePowerIds, Contains.Item(chosenPower.PowerId));
            Assert.That(log.InitialConfig.InitialAllyHpOverrides[hero0], Is.EqualTo(90));
            Assert.That(log.InitialConfig.InitialAllyHpOverrides[hero2], Is.EqualTo(0));

            string json = log.ToJson();
            Assert.That(json, Does.Contain("\"activePowerIds\""));
            Assert.That(json, Does.Contain("\"initialAllyHpOverrides\""));

            Assert.That(BattleReplayPlayer.TryCreateFromJson(json, out BattleReplayPlayer player, out ReplayVerificationResult err), Is.True, err?.Message);
            ReplayVerificationResult verify = player.PlayAll();
            Assert.That(verify.Success, Is.True, verify.Message);
            Assert.That(verify.ActualHash, Is.EqualTo(BattleStateHasher.ComputeHash(recorded.GetSnapshot())));
        }

        [Test]
        public void ReplayJsonDeserializer_AcceptsLegacyJsonWithoutPowerOrHpOverrideFields()
        {
            RecordedBattleSession recorded = RecordedBattleSession.CreateQuickMatch(seed: 112233UL);
            Assert.That(recorded.EndTurn().Success, Is.True);
            BattleReplayLog log = recorded.BuildReplayLog();
            string json = log.ToJson();

            Assert.That(json.Contains("\"activePowerIds\""), Is.False);
            Assert.That(json.Contains("\"initialAllyHpOverrides\""), Is.False);

            Assert.That(BattleReplayPlayer.TryCreateFromJson(json, out BattleReplayPlayer player, out ReplayVerificationResult err), Is.True, err?.Message);
            Assert.That(player.Log.InitialConfig.ActivePowerIds, Is.Empty);
            Assert.That(player.Log.InitialConfig.InitialAllyHpOverrides, Is.Null);
            ReplayVerificationResult verify = player.PlayAll();
            Assert.That(verify.Success, Is.True, verify.Message);
        }
    }
}
