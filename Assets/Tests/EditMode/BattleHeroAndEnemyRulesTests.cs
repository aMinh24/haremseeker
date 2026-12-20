using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class BattleHeroAndEnemyRulesTests
    {
        private static BattleSession CreateHeroTestSession(
            DeploymentSlot[] allies,
            EnemyDeploymentSlot[] enemies,
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalog,
            IReadOnlyList<DualPurposeCardDefinition> deck,
            HexBoard board = null,
            bool enablePassives = true,
            ulong seed = 1001UL)
        {
            var config = new BattleConfig
            {
                Seed = seed,
                ShuffleInitialDeck = false,
                EnableHeroPassives = enablePassives,
                EnvTowerIntervalTurns = 0,
                InitialBoard = board,
                AllyDeployments = allies,
                EnemyDeployments = enemies,
                EnemyCatalogOverride = enemyCatalog,
                DeckCards = deck
            };
            return new BattleSession(config);
        }

        private static EnemyDefinition CustomEnemy(
            string id,
            int maxHp,
            int damage,
            int block = 0,
            int spd = 20,
            ElementType element = ElementType.None,
            EnemyIntentKind? kindOverride = null,
            BattleStatusType? statusType = null,
            int statusValue = 0,
            int statusTurns = 0,
            bool isAoe = false)
        {
            EnemyIntentKind kind = kindOverride ?? (
                damage > 0 && statusType.HasValue ? EnemyIntentKind.AttackAndDebuff :
                damage > 0 && block > 0 ? EnemyIntentKind.AttackAndBlock :
                damage > 0 ? EnemyIntentKind.Attack :
                statusType.HasValue ? EnemyIntentKind.Buff : EnemyIntentKind.Defend);

            return new EnemyDefinition(
                id: id,
                name: id,
                role: "Test",
                element: element,
                stars: 2,
                maxHp: maxHp,
                atk: damage > 0 ? damage : 10,
                spd: spd,
                startingBlock: 0,
                isBoss: false,
                intentPattern: new[]
                {
                    new EnemyIntentStep(kind, damage, block, statusType, statusValue, statusTurns, isAoe)
                });
        }

        [Test]
        public void Hero01_Aurelia_PassiveOnEarth_StarAmberAegis_SunCitadelSlam()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellTerrain(new HexCoord(-1, 0), ElementType.Earth, 1);

            var enemy = CustomEnemy("ENM_DUMMY", maxHp: 120, damage: 10);
            var starCard = CardCatalog.DefaultCards[4];  // CARD_05: UH_05 Star Dial (0 cost)
            var sunCard = CardCatalog.DefaultCards[10];  // CARD_11: UH_11 Sun Dial (2 cost)
            var session = CreateHeroTestSession(
                BattleConfig.CreateDefaultAllySlots(), // HERO_01@(-1,0), HERO_03@(-2,-1), HERO_05@(-3,0)
                new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_DUMMY", enemy } },
                new[] { starCard, sunCard, CardCatalog.DefaultCards[0], CardCatalog.DefaultCards[1] },
                board: board,
                enablePassives: true);

            // Passive Bastion Oath: 32 starting block + 8 passive on Earth + 4 Earth Lv1 start-of-turn block = 44
            BattleUnitSnapshot aurelia = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aurelia.Block, Is.EqualTo(44));
            Assert.That(session.LogEntries.Any(l => l.ActorId == "HERO_01" && l.Action == BattleLogAction.PassiveTriggered && l.Detail.Contains("Bastion Oath")), Is.True);

            // Star Skill (Amber Aegis): +14 Block to all living allies and Taunt (1t) on HERO_01
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleStateSnapshot afterStar = session.GetSnapshot();
            aurelia = afterStar.Allies.First(a => a.UnitId == "HERO_01");
            BattleUnitSnapshot ignis = afterStar.Allies.First(a => a.UnitId == "HERO_03");
            Assert.That(aurelia.Block, Is.EqualTo(58));
            Assert.That(ignis.Block, Is.EqualTo(HeroCatalog.Ignis.StartingBlock + 14));
            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Taunt), Is.True);

            // Sun Skill (Citadel Slam): 32 + current Block (58) = 90 DMG vs ENM_DUMMY (120 -> 30 HP)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleUnitSnapshot enm = session.GetSnapshot().Enemies[0];
            Assert.That(enm.LiveHp, Is.EqualTo(30));
        }

        [Test]
        public void Hero02_Kaira_PassiveFaultStepResonance_StarQuakeFang_SunStoneTempest()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellTerrain(new HexCoord(-1, 0), ElementType.Earth, 1);
            board.SetCellTerrain(new HexCoord(-2, 0), ElementType.Earth, 1); // Resonance Chain = 2 at (-1,0)

            var shieldedEnemy = CustomEnemy("ENM_SHIELD", maxHp: 100, damage: 5, block: 10, element: ElementType.Water);
            var secondEnemy = CustomEnemy("ENM_SECOND", maxHp: 100, damage: 5, block: 0, element: ElementType.Water);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
            };

            var session = CreateHeroTestSession(
                allies,
                new[]
                {
                    new EnemyDeploymentSlot("ENM_SHIELD", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_SECOND", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_SHIELD", shieldedEnemy },
                    { "ENM_SECOND", secondEnemy }
                },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // Star Dial (0 cost)
                    CardCatalog.DefaultCards[10], // Sun Dial (2 cost)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                },
                board: board,
                enablePassives: true);

            // End Turn 1 so ENM_SHIELD gains 10 Block
            Assert.That(session.EndTurn().Success, Is.True);

            // Turn 2: Play Star Dial on HERO_02: cracks 6 Block (10 -> 4), deals 18 * 1.2 (Earth>Water) * 1.15 (Fault Step) = 25 -> 4 absorbed, 21 HP dmg
            var starCard = session.Hand.First(c => c.CardId == "CARD_05");
            Assert.That(session.PlayCard(starCard.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleUnitSnapshot e1 = session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_SHIELD");
            Assert.That(e1.Block, Is.EqualTo(0));
            Assert.That(e1.LiveHp, Is.EqualTo(79));
            Assert.That(session.LogEntries.Any(l => l.ActorId == "HERO_02" && l.Action == BattleLogAction.PassiveTriggered), Is.True);

            // Play Sun Dial on HERO_02 (Stone Tempest): 22 * 1.2 * 1.15 = 30 Earth AoE to both enemies
            var sunCard = session.Hand.First(c => c.CardId == "CARD_11");
            Assert.That(session.PlayCard(sunCard.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleUnitSnapshot e1AfterSun = session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_SHIELD");
            BattleUnitSnapshot e2AfterSun = session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_SECOND");
            Assert.That(e1AfterSun.LiveHp, Is.EqualTo(49));
            Assert.That(e2AfterSun.LiveHp, Is.EqualTo(70));
        }

        [Test]
        public void Hero03_Ignis_PassiveCinderEchoOnFire_StarSolarLance_SunPhoenixNova()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellTerrain(new HexCoord(-1, 0), ElementType.Fire, 1);

            var attackerEnemy = CustomEnemy("ENM_FIRE_FOE", maxHp: 120, damage: 5, element: ElementType.Wind);
            var backEnemy = CustomEnemy("ENM_BACK", maxHp: 120, damage: 0, element: ElementType.Wind);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
            };

            var session = CreateHeroTestSession(
                allies,
                new[]
                {
                    new EnemyDeploymentSlot("ENM_FIRE_FOE", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_BACK", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_FIRE_FOE", attackerEnemy },
                    { "ENM_BACK", backEnemy }
                },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // Star Dial (0 cost)
                    CardCatalog.DefaultCards[10], // Sun Dial (2 cost)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                },
                board: board,
                enablePassives: true);

            // Star Skill (Solar Lance): 24 * 1.2 (Fire>Wind) = 29 DMG + Poison (3, 2t)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleUnitSnapshot front = session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_FIRE_FOE");
            Assert.That(front.LiveHp, Is.EqualTo(91));
            Assert.That(front.Statuses.Any(s => s.Type == BattleStatusType.Poison), Is.True);

            // Sun Skill (Phoenix Nova): 34 * 1.2 = 41 AoE Fire DMG to all foes
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleStateSnapshot snapAfterSun = session.GetSnapshot();
            Assert.That(snapAfterSun.Enemies.First(e => e.UnitId == "ENM_FIRE_FOE").LiveHp, Is.EqualTo(50));
            Assert.That(snapAfterSun.Enemies.First(e => e.UnitId == "ENM_BACK").LiveHp, Is.EqualTo(79));

            // EndTurn: ENM_FIRE_FOE attacks HERO_03 standing on Fire -> Cinder Echo burns attacker for 5 * 1.2 = 6 DMG!
            // Also Poison ticks for 3 DMG on ENM_FIRE_FOE (50 - 6 - 3 = 41).
            Assert.That(session.EndTurn().Success, Is.True);
            BattleUnitSnapshot frontAfterTurn = session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_FIRE_FOE");
            Assert.That(frontAfterTurn.LiveHp, Is.EqualTo(41));
            Assert.That(session.LogEntries.Any(l => l.ActorId == "HERO_03" && l.Action == BattleLogAction.PassiveTriggered && l.Detail == "Cinder Echo"), Is.True);
        }

        [Test]
        public void Hero04_Nereia_PassiveMistVeil_StarSpringTide_SunAbyssMirror()
        {
            var debufferEnemy = CustomEnemy(
                "ENM_HEXER",
                maxHp: 120,
                damage: 25,
                statusType: BattleStatusType.Weak,
                statusValue: 25,
                statusTurns: 2);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)),   // 98 HP, 10 Block -> takes 15 HP dmg -> 83 HP + Weak
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-3, 0))
            };

            var session = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_HEXER", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_HEXER", debufferEnemy } },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // Star Dial (0 cost)
                    CardCatalog.DefaultCards[10], // Sun Dial (2 cost)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                },
                enablePassives: true);

            // EndTurn 1: ENM_HEXER hits Ignis (10 Block absorbs 10, 15 HP dmg -> 83/98) and applies Weak.
            // Then Mist Veil heals lowest ally (Ignis) +6 HP -> 89/98.
            Assert.That(session.EndTurn().Success, Is.True);
            BattleUnitSnapshot ignisT2 = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_03");
            Assert.That(ignisT2.LiveHp, Is.EqualTo(89));
            Assert.That(ignisT2.Statuses.Any(s => s.Type == BattleStatusType.Weak), Is.True);

            // Turn 2: Star Dial on Nereia (Spring Tide) -> heals team +12 (Ignis 89 -> 98), cleanses Weak, applies Regen (2t)
            var starCard = session.Hand.First(c => c.CardId == "CARD_05");
            Assert.That(session.PlayCard(starCard.InstanceId, CardHalfType.Unit, new HexCoord(-2, -1)).Success, Is.True);
            ignisT2 = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_03");
            Assert.That(ignisT2.LiveHp, Is.EqualTo(98));
            Assert.That(ignisT2.Statuses.Any(s => s.Type == BattleStatusType.Weak), Is.False);
            Assert.That(ignisT2.Statuses.Any(s => s.Type == BattleStatusType.Regen), Is.True);

            // Sun Dial on Nereia (Abyss Mirror) -> +10 Block (Turn 1 StartingBlock decayed at Turn 1 EndTurn) and Reflect (1t)
            var sunCard = session.Hand.First(c => c.CardId == "CARD_11");
            Assert.That(session.PlayCard(sunCard.InstanceId, CardHalfType.Unit, new HexCoord(-2, -1)).Success, Is.True);
            BattleUnitSnapshot nereia = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_04");
            Assert.That(nereia.Block, Is.EqualTo(10));
            Assert.That(nereia.Statuses.Any(s => s.Type == BattleStatusType.Reflect), Is.True);
        }

        [Test]
        public void Hero05_Sylpha_PassiveGaleTempo_StarTwinZephyr_SunSkylineWaltz()
        {
            var foe1 = CustomEnemy("ENM_1", maxHp: 120, damage: 1);
            var foe2 = CustomEnemy("ENM_2", maxHp: 120, damage: 1);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
            };

            // 6 cards in deck: Draw 4 in hand, 2 in draw pile.
            var session = CreateHeroTestSession(
                allies,
                new[]
                {
                    new EnemyDeploymentSlot("ENM_1", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_2", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_1", foe1 },
                    { "ENM_2", foe2 }
                },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // CARD_05 Star Dial (0 cost)
                    CardCatalog.DefaultCards[7],  // CARD_08 Pinning Gale (0 cost)
                    CardCatalog.DefaultCards[10], // CARD_11 Sun Dial (2 cost)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1],
                    CardCatalog.DefaultCards[2]
                },
                enablePassives: true);

            Assert.That(session.Hand.Count, Is.EqualTo(4));
            Assert.That(session.DrawPileCount, Is.EqualTo(2));

            // Play first 0-cost card (Star Dial on Sylpha): Twin Zephyr strikes twice for 12 AoE (24 total per enemy)
            // AND Gale Tempo draws +1 card (Hand: 4 -> 3 -> 4, Draw: 2 -> 1)!
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.Hand.Count, Is.EqualTo(4));
            Assert.That(session.DrawPileCount, Is.EqualTo(1));
            Assert.That(session.GetSnapshot().Enemies.All(e => e.LiveHp == 96), Is.True);

            // Second 0-cost card does NOT trigger Gale Tempo a second time in the same turn
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(1, 0)).Success, Is.True);
            Assert.That(session.Hand.Count, Is.EqualTo(3));
            Assert.That(session.DrawPileCount, Is.EqualTo(1));

            // Sun Dial on Sylpha (Skyline Waltz, cost 2): deals 28 AoE (+ possible crit) and grants +1 Energy (3 -> 1 -> 2)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.Energy, Is.EqualTo(2));
            Assert.That(session.GetSnapshot().Enemies.All(e => e.LiveHp <= 68), Is.True);
        }

        [Test]
        public void Hero06_Vespera_PassiveEmberPact_StarCrimsonEdge_SunEclipseFang()
        {
            var frontFoe = CustomEnemy("ENM_FRONT", maxHp: 120, damage: 10);
            var weakBackFoe = CustomEnemy("ENM_WEAK_BACK", maxHp: 120, damage: 10);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Vespera.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-3, 0))
            };

            // 4-card deck: Turn 1 draws all 4 (Draw=0). EndTurn discards remaining -> Turn 2 triggers Reshuffle!
            var session = CreateHeroTestSession(
                allies,
                new[]
                {
                    new EnemyDeploymentSlot("ENM_FRONT", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_WEAK_BACK", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_FRONT", frontFoe },
                    { "ENM_WEAK_BACK", weakBackFoe }
                },
                new[]
                {
                    CardCatalog.DefaultCards[7],  // CARD_08: UH_08 Slow+Weak (0 cost)
                    CardCatalog.DefaultCards[4],  // CARD_05: UH_05 Star Dial (0 cost)
                    CardCatalog.DefaultCards[10], // CARD_11: UH_11 Sun Dial (2 cost)
                    CardCatalog.DefaultCards[0]   // CARD_01
                },
                enablePassives: true);

            // EndTurn 1: ENM_FRONT hits Vespera (12 Block absorbs 10, then Turn 2 enemy hits or we test siphon).
            // First play UH_08 on back enemy (ENM_WEAK_BACK) so it is debuffed (7 dmg -> 113 HP, Slow + Weak)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(2, 0)).Success, Is.True);

            // Play Sun Dial on Vespera (Eclipse Fang): prioritizes debuffed ENM_WEAK_BACK and executes for 42 * 1.5 = 63 DMG! (113 -> 50 HP)
            var sunCard = session.Hand.First(c => c.CardId == "CARD_11");
            Assert.That(session.PlayCard(sunCard.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleUnitSnapshot backAfterSun = session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_WEAK_BACK");
            Assert.That(backAfterSun.LiveHp, Is.EqualTo(50));

            // End Turn 1: ENM_FRONT & ENM_WEAK_BACK deal 10 + round(10*0.75)=8 = 18 against Vespera's 12 Block -> 6 HP dmg (106 -> 100).
            // Reshuffle at Turn 2 triggers Ember Pact (+4 ATK Warcry: 38 -> 42 EffectiveAtk)!
            Assert.That(session.EndTurn().Success, Is.True);
            BattleUnitSnapshot vesperaT2 = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_06");
            Assert.That(vesperaT2.LiveHp, Is.EqualTo(100));
            Assert.That(vesperaT2.EffectiveAtk, Is.EqualTo(HeroCatalog.Vespera.Atk + 4));

            // Turn 2: Star Dial on Vespera (Crimson Edge): 22 DMG to frontmost enemy + siphon +6 HP (101 -> 106) + Daze (1t)
            var starCard = session.Hand.First(c => c.CardId == "CARD_05");
            Assert.That(session.PlayCard(starCard.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleStateSnapshot snapAfterStar = session.GetSnapshot();
            vesperaT2 = snapAfterStar.Allies.First(a => a.UnitId == "HERO_06");
            BattleUnitSnapshot frontAfterStar = snapAfterStar.Enemies.First(e => e.UnitId == "ENM_FRONT");
            Assert.That(vesperaT2.LiveHp, Is.EqualTo(106));
            Assert.That(frontAfterStar.LiveHp, Is.EqualTo(98));
            Assert.That(frontAfterStar.Statuses.Any(s => s.Type == BattleStatusType.Daze), Is.True);
            Assert.That(snapAfterStar.EnemyIntents.First(i => i.EnemyUnitId == "ENM_FRONT").IsStunned, Is.True);
        }

        [Test]
        public void All3EnemyTypes_IntentCycle_SpeedOrder_BuffIntent_AndTargetingRules()
        {
            // Verify ENM_GOLEM, ENM_KNIGHT, ENM_WISP 3-turn intent cycles and execution order (Wisp SPD 26 > Knight SPD 22 > Golem SPD 14)
            var session = BattleSession.CreateQuickMatch(seed: 4242UL);

            // Turn 1 Intents:
            // Golem: AttackAndBlock (8 dmg, 6 blk)
            // Knight: Attack (11 dmg)
            // Wisp: Attack (9 dmg)
            IReadOnlyList<EnemyIntentSnapshot> t1Intents = session.EnemyIntents;
            Assert.That(t1Intents.Count, Is.EqualTo(3));
            Assert.That(t1Intents.First(i => i.EnemyUnitId == "ENM_GOLEM").Kind, Is.EqualTo(EnemyIntentKind.AttackAndBlock));
            Assert.That(t1Intents.First(i => i.EnemyUnitId == "ENM_KNIGHT").Kind, Is.EqualTo(EnemyIntentKind.Attack));
            Assert.That(t1Intents.First(i => i.EnemyUnitId == "ENM_WISP").Kind, Is.EqualTo(EnemyIntentKind.Attack));

            EndTurnResult endT1 = session.EndTurn();
            var enemyOrderT1 = endT1.GeneratedLogs
                .Where(l => l.Action == BattleLogAction.EnemyAction)
                .Select(l => l.ActorId)
                .ToArray();
            CollectionAssert.AreEqual(new[] { "ENM_WISP", "ENM_KNIGHT", "ENM_GOLEM" }, enemyOrderT1);

            // Turn 2 Intents:
            // Golem: Attack (12)
            // Knight: AttackAndBlock (15, 8)
            // Wisp: AttackAndBlock (7, 8)
            IReadOnlyList<EnemyIntentSnapshot> t2Intents = session.EnemyIntents;
            Assert.That(t2Intents.First(i => i.EnemyUnitId == "ENM_GOLEM").Kind, Is.EqualTo(EnemyIntentKind.Attack));
            Assert.That(t2Intents.First(i => i.EnemyUnitId == "ENM_KNIGHT").Kind, Is.EqualTo(EnemyIntentKind.AttackAndBlock));
            Assert.That(t2Intents.First(i => i.EnemyUnitId == "ENM_WISP").Kind, Is.EqualTo(EnemyIntentKind.AttackAndBlock));

            Assert.That(session.EndTurn().Success, Is.True);

            // Turn 3 Intents:
            // Golem: Defend (14 blk)
            // Knight: AttackAndDebuff (9 dmg, 6 blk, Weak 25, 2t)
            // Wisp: AttackAndDebuff (13 dmg, Poison 3, 2t)
            IReadOnlyList<EnemyIntentSnapshot> t3Intents = session.EnemyIntents;
            Assert.That(t3Intents.First(i => i.EnemyUnitId == "ENM_GOLEM").Kind, Is.EqualTo(EnemyIntentKind.Defend));
            Assert.That(t3Intents.First(i => i.EnemyUnitId == "ENM_KNIGHT").StatusToApply, Is.EqualTo(BattleStatusType.Weak));
            Assert.That(t3Intents.First(i => i.EnemyUnitId == "ENM_WISP").StatusToApply, Is.EqualTo(BattleStatusType.Poison));

            Assert.That(session.EndTurn().Success, Is.True);

            // Turn 4 wraps back to step 0
            Assert.That(session.EnemyIntents.First(i => i.EnemyUnitId == "ENM_GOLEM").Kind, Is.EqualTo(EnemyIntentKind.AttackAndBlock));
        }

        [Test]
        public void EnemyBuffIntent_AppliesBuffToSelfOrAllies_NotToPlayerHeroes()
        {
            var bufferEnemy = CustomEnemy(
                "ENM_BUFFER",
                maxHp: 80,
                damage: 0,
                kindOverride: EnemyIntentKind.Buff,
                statusType: BattleStatusType.Warcry,
                statusValue: 6,
                statusTurns: 3,
                isAoe: false);

            var aoeBufferEnemy = CustomEnemy(
                "ENM_AOE_BUFFER",
                maxHp: 80,
                damage: 0,
                kindOverride: EnemyIntentKind.Buff,
                statusType: BattleStatusType.Haste,
                statusValue: 30,
                statusTurns: 2,
                isAoe: true);

            var session = CreateHeroTestSession(
                BattleConfig.CreateDefaultAllySlots(),
                new[]
                {
                    new EnemyDeploymentSlot("ENM_BUFFER", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_AOE_BUFFER", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_BUFFER", bufferEnemy },
                    { "ENM_AOE_BUFFER", aoeBufferEnemy }
                },
                CardCatalog.DefaultCards,
                enablePassives: false);

            Assert.That(session.EndTurn().Success, Is.True);
            BattleStateSnapshot snap = session.GetSnapshot();

            // Allies must NOT receive enemy Buff intents
            Assert.That(snap.Allies.Any(a => a.Statuses.Any(s => s.Type == BattleStatusType.Warcry || s.Type == BattleStatusType.Haste)), Is.False);

            // ENM_BUFFER receives Warcry (+6 ATK) and Haste (from AoE buffer)
            BattleUnitSnapshot e1 = snap.Enemies.First(e => e.UnitId == "ENM_BUFFER");
            BattleUnitSnapshot e2 = snap.Enemies.First(e => e.UnitId == "ENM_AOE_BUFFER");
            Assert.That(e1.Statuses.Any(s => s.Type == BattleStatusType.Warcry && s.Value == 6), Is.True);
            Assert.That(e1.EffectiveAtk, Is.EqualTo(16));
            Assert.That(e1.Statuses.Any(s => s.Type == BattleStatusType.Haste), Is.True);
            Assert.That(e2.Statuses.Any(s => s.Type == BattleStatusType.Haste), Is.True);
        }
    }
}
