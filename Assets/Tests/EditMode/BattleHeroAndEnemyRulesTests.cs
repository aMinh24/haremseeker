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
        public void Hero01_Aurelia_PassiveCoverCounter_StarAttackTaunt_SunHealAndLargeBlock()
        {
            var attacker = CustomEnemy("ENM_HITTER", maxHp: 120, damage: 20, element: ElementType.Water);
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)),   // Frontmost, would be hit if not for Cover
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-3, 0)), // Backline, starts with Cover!
                new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-4, 0))
            };

            var session = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_HITTER", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_HITTER", attacker } },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // CARD_05: Star Dial (0 cost)
                    CardCatalog.DefaultCards[10], // CARD_11: Sun Dial (2 cost)
                    CardCatalog.DefaultCards[11], // CARD_12: UH_12 Poison (cost 1)
                    CardCatalog.DefaultCards[0]
                },
                enablePassives: true);

            // 1. Passive Battle Start: Aurelia starts with Cover even on Plain tile
            BattleUnitSnapshot aurelia = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Cover), Is.True);
            Assert.That(session.LogEntries.Any(l => l.ActorId == "HERO_01" && l.Action == BattleLogAction.PassiveTriggered && l.Detail.Contains("Cover")), Is.True);

            // EndTurn 1: ENM_HITTER attacks -> redirected to Aurelia by Cover!
            // Aurelia has 32 StartingBlock: absorbs 20 -> 12 Block, then Passive adds +6 Block -> 18 (then decays at EndOfTurnTick -> 0),
            // AND Aurelia counters for round(24 * 0.6) = 14 * 1.2 (Earth > Water) = 17 DMG (120 -> 103 HP)!
            EndTurnResult t1 = session.EndTurn();
            Assert.That(t1.Success, Is.True);
            BattleStateSnapshot snapT2 = session.GetSnapshot();
            Assert.That(snapT2.Allies.First(a => a.UnitId == "HERO_03").LiveHp, Is.EqualTo(98)); // Ignis untouched due to Cover
            Assert.That(snapT2.Enemies[0].LiveHp, Is.EqualTo(103));
            Assert.That(t1.GeneratedLogs.Any(l => l.ActorId == "HERO_01" && l.Action == BattleLogAction.BlockAdded && l.Value == 6), Is.True);
            Assert.That(t1.GeneratedLogs.Any(l => l.ActorId == "HERO_01" && l.Action == BattleLogAction.PassiveTriggered && l.TargetId == "ENM_HITTER"), Is.True);

            // 2. Star Skill (Bastion Taunt): deals 24 * 1.2 = 29 DMG (103 -> 74) + grants Taunt (1t)
            var starCard = session.Hand.First(c => c.CardId == "CARD_05");
            Assert.That(session.PlayCard(starCard.InstanceId, CardHalfType.Unit, new HexCoord(-3, 0)).Success, Is.True);
            BattleStateSnapshot afterStar = session.GetSnapshot();
            aurelia = afterStar.Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(afterStar.Enemies[0].LiveHp, Is.EqualTo(74));
            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Taunt), Is.True);

            // EndTurn 2: ENM_HITTER (Water) hits Aurelia (Earth, 0 Block -> round(20 * 0.8) = 16 dmg -> 140 -> 124 HP), Aurelia counters again!
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01").LiveHp, Is.EqualTo(124));

            // 3. Sun Skill (Citadel Sanctuary): heals 25% MaxHP (round(140*0.25) = 35 -> 124 + 35 = 140 capped) + grants +30 Block!
            var sunCard = session.Hand.First(c => c.CardId == "CARD_11");
            Assert.That(session.PlayCard(sunCard.InstanceId, CardHalfType.Unit, new HexCoord(-3, 0)).Success, Is.True);
            aurelia = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aurelia.LiveHp, Is.EqualTo(140));
            Assert.That(aurelia.Block, Is.EqualTo(30));
        }

        [Test]
        public void Hero01_Aurelia_PassiveNonTrigger_NoCounterOnTriggeredDamageOrDeadAttacker()
        {
            // Case A: Triggered damage (Poison tick on Aurelia) must NOT grant +6 Block or counter-attack
            var poisoner = CustomEnemy("ENM_POISONER", maxHp: 100, damage: 0, kindOverride: EnemyIntentKind.AttackAndDebuff, statusType: BattleStatusType.Poison, statusValue: 4, statusTurns: 2);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
            };

            var poisonSession = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_POISONER", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_POISONER", poisoner } },
                new[] { CardCatalog.DefaultCards[0], CardCatalog.DefaultCards[1] },
                enablePassives: true);

            EndTurnResult t1 = poisonSession.EndTurn();
            Assert.That(t1.GeneratedLogs.Any(l => l.ActorId == "STATUS_POISON" && l.TargetId == "HERO_01"), Is.True);
            Assert.That(t1.GeneratedLogs.Any(l => l.ActorId == "HERO_01" && l.Action == BattleLogAction.PassiveTriggered), Is.False);
            Assert.That(poisonSession.GetSnapshot().Enemies[0].LiveHp, Is.EqualTo(100));

            // Case B: Dead attacker (killed by Reflect before counter step) must NOT trigger a counter-attack
            var kamikaze = CustomEnemy("ENM_KAMIKAZE", maxHp: 1, damage: 50);
            var caseBSession = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_KAMIKAZE", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_KAMIKAZE", kamikaze } },
                new[] { CardCatalog.DefaultCards[6], CardCatalog.DefaultCards[0] }, // +14 Block (total 46) + Reflect -> 50-46=4 HP dmg -> Reflects 1 -> kills ENM_KAMIKAZE!
                enablePassives: true);
            Assert.That(caseBSession.PlayCard(caseBSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            EndTurnResult caseBEnd = caseBSession.EndTurn();
            Assert.That(caseBEnd.Outcome, Is.EqualTo(BattleOutcome.Victory));
            // Reflect killed ENM_KAMIKAZE, so Aurelia's counter passive must NOT fire on the dead attacker
            Assert.That(caseBEnd.GeneratedLogs.Any(l => l.ActorId == "HERO_01" && l.Action == BattleLogAction.PassiveTriggered), Is.False);
        }

        [Test]
        public void Hero02_Kaira_PassiveTurnStartTerrain_StarTerraBloom_SunEarthScaling()
        {
            // Board setup: Kaira at (-2, 0). Adjacent tiles: (-3,-1), (-3,0), (-1,-1), (-1,0), (-4,0).
            // Place Fire Lv1 at (-1, -1) -> Turn 1 start upgrades (-1,-1) to Fire Lv2!
            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellTerrain(new HexCoord(-1, -1), ElementType.Fire, 1);

            var foe = CustomEnemy("ENM_TARGET", maxHp: 200, damage: 1, element: ElementType.Water);
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-2, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-4, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 1))
            };

            var session = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_TARGET", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_TARGET", foe } },
                new[]
                {
                    CardCatalog.DefaultCards[10], // CARD_11: Sun Dial (baseline 0 adjacent Earth!)
                    CardCatalog.DefaultCards[4],  // CARD_05: Star Dial (creates 2 adjacent Earth + Regen)
                    CardCatalog.DefaultCards[10], // CARD_11: Sun Dial (>=2 adjacent Earth!)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                },
                board: board,
                enablePassives: true);

            BattleStateSnapshot t1Snap = session.GetSnapshot();
            // Turn 1 Passive Priority 1: upgraded adjacent Fire Lv1 at (-1,-1) -> Fire Lv2!
            BattleCellSnapshot upgradedCell = t1Snap.Cells.First(c => c.Coord == new HexCoord(-1, -1));
            Assert.That(upgradedCell.Element, Is.EqualTo(ElementType.Fire));
            Assert.That(upgradedCell.Level, Is.EqualTo(2));

            // Sun Skill baseline (0 adjacent Earth tiles): 28 * 1.2 (Earth > Water) = 34 DMG (200 -> 166)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-2, 0)).Success, Is.True);
            Assert.That(session.GetSnapshot().Enemies[0].LiveHp, Is.EqualTo(166));

            // Star Skill (Terra Bloom): converts up to 2 empty adjacent tiles to Earth Lv1 + applies Regen to Kaira
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-2, 0)).Success, Is.True);
            BattleStateSnapshot afterStar = session.GetSnapshot();
            int adjacentEarthCount = afterStar.Cells.Count(c => new HexCoord(-2, 0).AreAdjacent(c.Coord) && c.Element == ElementType.Earth);
            Assert.That(adjacentEarthCount, Is.EqualTo(2));
            Assert.That(afterStar.Allies.First(a => a.UnitId == "HERO_02").Statuses.Any(s => s.Type == BattleStatusType.Regen), Is.True);

            // EndTurn 1 -> Turn 2 starts: Passive Priority 1 upgrades one of those Earth Lv1 tiles to Lv2!
            Assert.That(session.EndTurn().Success, Is.True);
            // Turn 2 Sun Skill with >=2 adjacent Earth tiles (actually 2 or 3): (28 + 10*adj) * 1.2 >= 48 * 1.2 = 58 DMG (much higher than 34 baseline!)
            var sunCard2 = session.Hand.First(c => c.CardId == "CARD_11");
            int hpBeforeSun2 = session.GetSnapshot().Enemies[0].LiveHp;
            Assert.That(session.PlayCard(sunCard2.InstanceId, CardHalfType.Unit, new HexCoord(-2, 0)).Success, Is.True);
            int dmgDealtSun2 = hpBeforeSun2 - session.GetSnapshot().Enemies[0].LiveHp;
            Assert.That(dmgDealtSun2, Is.GreaterThanOrEqualTo(58));
        }

        [Test]
        public void Hero02_Kaira_PassivePriority2NeutralTile_And_NoOpWhenNoEligibleTile()
        {
            // Priority 2: no Lv1 tiles around Kaira at (-4, 0), neighbors are (-3,0), (-3,-1), (-2,0).
            // Occupy (-3,0) and (-3,-1), leave (-2,0) neutral empty -> Turn 1 sets (-2,0) to Earth Lv1!
            var boardA = HexBoard.CreateDemo20Board();
            var sA = CreateHeroTestSession(
                new[]
                {
                    new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-4, 0)),
                    new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-3, 0)),
                    new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, -1))
                },
                new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_DUMMY", CustomEnemy("ENM_DUMMY", 100, 1) } },
                CardCatalog.DefaultCards,
                board: boardA,
                enablePassives: true);

            BattleCellSnapshot createdCell = sA.GetSnapshot().Cells.First(c => c.Coord == new HexCoord(-2, 0));
            Assert.That(createdCell.Element, Is.EqualTo(ElementType.Earth));
            Assert.That(createdCell.Level, Is.EqualTo(1));

            // No-op: if (-2,0) is ALSO locked, NO adjacent Lv1 and NO neutral empty tile -> no-op!
            var boardB = HexBoard.CreateDemo20Board();
            boardB.SetCellLocked(new HexCoord(-2, 0), true);
            var sB = CreateHeroTestSession(
                new[]
                {
                    new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-4, 0)),
                    new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-3, 0)),
                    new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, -1))
                },
                new[] { new EnemyDeploymentSlot("ENM_DUMMY", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_DUMMY", CustomEnemy("ENM_DUMMY", 100, 1) } },
                CardCatalog.DefaultCards,
                board: boardB,
                enablePassives: true);

            Assert.That(sB.LogEntries.Any(l => l.ActorId == "HERO_02" && l.Action == BattleLogAction.PassiveTriggered), Is.False);
            Assert.That(sB.GetSnapshot().Cells.All(c => c.Element == ElementType.None), Is.True);
        }

        [Test]
        public void Hero03_Ignis_PassiveDebuffScaling_StarPoison_SunPoisonBurst()
        {
            var frontClean = CustomEnemy("ENM_CLEAN", maxHp: 200, damage: 1);
            var backPoisoned = CustomEnemy("ENM_DEBUFFED", maxHp: 200, damage: 1);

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
                    new EnemyDeploymentSlot("ENM_CLEAN", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_DEBUFFED", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_CLEAN", frontClean },
                    { "ENM_DEBUFFED", backPoisoned }
                },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // 0: CARD_05 Star Dial (0 cost) -> 24 DMG + Poison on frontClean
                    CardCatalog.DefaultCards[10], // 1: CARD_11 Sun Dial (2 cost) -> burst on poisoned frontClean
                    CardCatalog.DefaultCards[7],  // 2: CARD_08 UH_08 Slow+Weak on backPoisoned (0 cost)
                    CardCatalog.DefaultCards[11]  // 3: CARD_12 UH_12 Poison on backPoisoned (1 cost)
                },
                enablePassives: true);

            // Baseline 0 debuffs on ENM_CLEAN: Star Skill deals 24 DMG (NO Ember Exploit passive trigger) and applies Poison (3, 2t)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.LogEntries.Any(l => l.ActorId == "HERO_03" && l.Action == BattleLogAction.PassiveTriggered), Is.False);
            BattleUnitSnapshot cleanAfterStar = session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_CLEAN");
            Assert.That(cleanAfterStar.LiveHp, Is.EqualTo(176));
            Assert.That(cleanAfterStar.Statuses.Any(s => s.Type == BattleStatusType.Poison), Is.True);

            // Apply Slow + Weak to ENM_DEBUFFED (200 -> 193) and Poison (via UH_12 at (2,0), adjacent to (1,0) too)
            // Now ENM_DEBUFFED has 3 debuffs (Slow, Weak, Poison) and ENM_CLEAN has 1 debuff (Poison)
            // Wait: play SunDial on Ignis first while ENM_CLEAN has 1 debuff (Poison):
            // Sun Skill (32 + 16 Poison + 10*1 = 58) * 1.15 (Ember Exploit 1 debuff) = 67 DMG (176 -> 109)!
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_CLEAN").LiveHp, Is.EqualTo(109));
            Assert.That(session.LogEntries.Any(l => l.ActorId == "HERO_03" && l.Action == BattleLogAction.PassiveTriggered && l.Value == 1), Is.True);

            // Verify multi-debuff scaling: put Slow+Weak+Poison on a target -> Ignis Passive gives +45% (3 debuffs)
            var multiSession = CreateHeroTestSession(
                allies,
                new[]
                {
                    new EnemyDeploymentSlot("ENM_CLEAN", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_DEBUFFED", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_CLEAN", frontClean },
                    { "ENM_DEBUFFED", backPoisoned }
                },
                new[]
                {
                    CardCatalog.DefaultCards[7],  // UH_08 Slow+Weak on back (200 -> 193)
                    CardCatalog.DefaultCards[11], // UH_12 Poison on back (also hits front!)
                    CardCatalog.DefaultCards[10], // SunDial on Ignis -> prioritizes Poisoned frontmost or wait: front also got Poison from UH_12!
                    CardCatalog.DefaultCards[0]
                },
                enablePassives: true);
            // Put Slow+Weak on ENM_DEBUFFED (2,0) and Poison ONLY on ENM_DEBUFFED by placing front at (1,-1) non-adjacent? No, (1,-1) is adjacent to (2,0).
            // Instead test 3 debuffs on front (1,0): Slow + Weak + Poison -> SunDial = (32+16+30)*1.45 = 113 DMG!
            Assert.That(multiSession.PlayCard(multiSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(1, 0)).Success, Is.True); // 200 -> 193, Slow+Weak
            Assert.That(multiSession.PlayCard(multiSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(1, 0)).Success, Is.True); // Poison
            Assert.That(multiSession.PlayCard(multiSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True); // SunDial: 193 - 113 = 80
            Assert.That(multiSession.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_CLEAN").LiveHp, Is.EqualTo(80));
            Assert.That(multiSession.LogEntries.Any(l => l.ActorId == "HERO_03" && l.Action == BattleLogAction.PassiveTriggered && l.Value == 3), Is.True);
        }

        [Test]
        public void Hero04_Nereia_PassiveAdjacentOnly_StarLowestAllyHealRegen_SunSubUnitLifecycle()
        {
            // Nereia at (-2, 0). Adjacent ally: Ignis at (-1, 0). Non-adjacent ally: Aurelia at (-4, -1)!
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)),   // 98 HP, 10 Block -> 68 HP after AoE - ADJACENT to Nereia
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-2, 0)),  // 112 HP, 22 Block -> 94 HP after AoE
                new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-4, -1))   // 116 HP, 16 Block -> 92 HP after AoE - NON-ADJACENT
            };

            // Use enemy with 40 AoE damage so Kaira ALSO takes 24 HP damage (116 -> 92) to prove non-adjacent is NOT healed!
            var heavyAoe = CustomEnemy("ENM_HEAVY_AOE", maxHp: 100, damage: 40, isAoe: true);
            var session = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_HEAVY_AOE", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_HEAVY_AOE", heavyAoe } },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // Star Dial (0 cost)
                    CardCatalog.DefaultCards[10], // Sun Dial (2 cost)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                },
                enablePassives: true);

            // EndTurn 1: ENM_HEAVY_AOE hits all 3 allies for 40:
            // - Ignis (10 Blk -> 30 HP dmg): 98 -> 68 HP, then Nereia Passive heals adjacent Ignis +6 -> 74 HP!
            // - Nereia (22 Blk -> 18 HP dmg): 112 -> 94 HP, then Nereia Passive heals self +6 -> 100 HP!
            // - Kaira (16 Blk -> 24 HP dmg): 116 -> 92 HP, NON-ADJACENT to (-2,0) -> NOT healed (stays 92)!
            Assert.That(session.EndTurn().Success, Is.True);
            BattleStateSnapshot snapT2 = session.GetSnapshot();
            Assert.That(snapT2.Allies.First(a => a.UnitId == "HERO_03").LiveHp, Is.EqualTo(74));
            Assert.That(snapT2.Allies.First(a => a.UnitId == "HERO_04").LiveHp, Is.EqualTo(100));
            Assert.That(snapT2.Allies.First(a => a.UnitId == "HERO_02").LiveHp, Is.EqualTo(92));

            // Turn 2: Star Dial on Nereia -> heals lowest-%HP living ally (Ignis at 74/98 = 75.5% < Kaira 92/116 = 79.3%) +28 -> 98 HP + Regen (2t)!
            var starCard = session.Hand.First(c => c.CardId == "CARD_05");
            Assert.That(session.PlayCard(starCard.InstanceId, CardHalfType.Unit, new HexCoord(-2, 0)).Success, Is.True);
            BattleUnitSnapshot ignisAfterStar = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_03");
            Assert.That(ignisAfterStar.LiveHp, Is.EqualTo(98));
            Assert.That(ignisAfterStar.Statuses.Any(s => s.Type == BattleStatusType.Regen), Is.True);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_02").LiveHp, Is.EqualTo(92));

            // Turn 2: Sun Dial on Nereia -> summons a Water SubUnit onto an adjacent empty ally hex!
            var sunCard = session.Hand.First(c => c.CardId == "CARD_11");
            CardPlayResult sunRes = session.PlayCard(sunCard.InstanceId, CardHalfType.Unit, new HexCoord(-2, 0));
            Assert.That(sunRes.Success, Is.True);
            Assert.That(sunRes.GeneratedLogs.Any(l => l.Action == BattleLogAction.SubUnitSummoned), Is.True);

            BattleStateSnapshot snapAfterSummon = session.GetSnapshot();
            BattleUnitSnapshot sub = snapAfterSummon.Allies.FirstOrDefault(a => a.IsSubUnit);
            Assert.That(sub, Is.Not.Null);
            Assert.That(sub.IsAlive, Is.True);
            Assert.That(new HexCoord(-2, 0).AreAdjacent(sub.Coord), Is.True);
            Assert.That(snapAfterSummon.Cells.First(c => c.Coord == sub.Coord).OccupantUnitId, Is.EqualTo(sub.UnitId));

            // EndTurn 2: SubUnit ACTUALLY ACTS (deals 14 Water DMG to ENM_HEAVY_AOE -> 86 HP)!
            // Then ENM_HEAVY_AOE kills SubUnit (36 HP + 6 Block = 42 effective, wait: 40 AoE leaves 2 HP! So EndTurn 3 kills it!).
            EndTurnResult t2 = session.EndTurn();
            Assert.That(t2.GeneratedLogs.Any(l => l.ActorId == sub.UnitId && l.Action == BattleLogAction.DamageDealt), Is.True);
            Assert.That(session.GetSnapshot().Enemies[0].LiveHp, Is.EqualTo(86));

            // EndTurn 3: ENM_HEAVY_AOE deals 40 to SubUnit (2 HP, 0 Block) -> SubUnit DIES and is cleaned up on board!
            EndTurnResult t3 = session.EndTurn();
            Assert.That(t3.GeneratedLogs.Any(l => l.Action == BattleLogAction.UnitDied && l.TargetId == sub.UnitId), Is.True);
            BattleStateSnapshot snapT4 = session.GetSnapshot();
            BattleUnitSnapshot deadSub = snapT4.Allies.First(a => a.UnitId == sub.UnitId);
            Assert.That(deadSub.IsAlive, Is.False);
            Assert.That(deadSub.LiveHp, Is.EqualTo(0));
            Assert.That(snapT4.Cells.First(c => c.Coord == sub.Coord).OccupantUnitId, Is.Empty);
            Assert.That(snapT4.Outcome, Is.EqualTo(BattleOutcome.Ongoing)); // Main heroes still alive!
        }

        [Test]
        public void Hero04_Nereia_SunSubUnit_NoSummonIfNoEmptyHex_And_NotCountedAsMainAllyForDefeat()
        {
            // Place Nereia at (-4, 0) whose ONLY ally neighbors are (-3, 0), (-3, -1), (-2, 0).
            // Occupy (-3, 0) & (-3, -1), and Lock (-2, 0) -> ZERO empty adjacent ally hexes!
            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellLocked(new HexCoord(-2, 0), true);

            var sniper = CustomEnemy("ENM_SNIPER", maxHp: 100, damage: 1);
            var blockedSession = CreateHeroTestSession(
                new[]
                {
                    new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-4, 0)),
                    new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-3, 0)),
                    new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-3, -1))
                },
                new[] { new EnemyDeploymentSlot("ENM_SNIPER", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_SNIPER", sniper } },
                new[] { CardCatalog.DefaultCards[10], CardCatalog.DefaultCards[0] },
                board: board,
                enablePassives: true);

            CardPlayResult noSpaceRes = blockedSession.PlayCard(blockedSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-4, 0));
            Assert.That(noSpaceRes.Success, Is.True);
            Assert.That(blockedSession.GetSnapshot().Allies.Any(a => a.IsSubUnit), Is.False);
            Assert.That(noSpaceRes.GeneratedLogs.Any(l => l.Action == BattleLogAction.SubUnitSummoned), Is.False);

            // Elimination rule: If all Main Heroes die while SubUnit is still alive -> Defeat!
            var killer = CustomEnemy("ENM_KILLER", maxHp: 100, damage: 500, isAoe: false);
            HexBoard elimBoard = HexBoard.CreateDemo20Board();
            elimBoard.SetCellLocked(new HexCoord(-2, 0), true);
            var elimSession2 = CreateHeroTestSession(
                new[]
                {
                    new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0)),
                    new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)),
                    new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-2, -1))
                },
                new[]
                {
                    new EnemyDeploymentSlot("ENM_KILLER", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_KILLER", new HexCoord(2, 0)),
                    new EnemyDeploymentSlot("ENM_KILLER", new HexCoord(3, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_KILLER", killer }
                },
                new[] { CardCatalog.DefaultCards[10], CardCatalog.DefaultCards[0] },
                board: elimBoard,
                enablePassives: false);

            Assert.That(elimSession2.PlayCard(elimSession2.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-3, 0)).Success, Is.True);
            BattleUnitSnapshot backSub = elimSession2.GetSnapshot().Allies.First(a => a.IsSubUnit);
            Assert.That(backSub.Coord, Is.EqualTo(new HexCoord(-4, 0)));

            // EndTurn 1: the 3 single-target killers kill Ignis (-1,0), Sylpha (-2,-1), and Nereia (-3,0), leaving SubUnit at (-4,0) ALIVE!
            // Battle MUST end in Defeat because 0 Main Allies remain!
            EndTurnResult elimEnd = elimSession2.EndTurn();
            Assert.That(elimEnd.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(elimSession2.GetSnapshot().Allies.First(a => a.IsSubUnit).IsAlive, Is.True);
        }

        [Test]
        public void Hero05_Sylpha_PassiveHasteAndCritWarcry_StarSpdAoe_SunCritDoubleAoe()
        {
            // Enemies: primary at (1,0), adjacent at (2,0), non-adjacent far back at (4,-1)!
            var e1 = CustomEnemy("ENM_1", maxHp: 200, damage: 1);
            var e2 = CustomEnemy("ENM_2", maxHp: 200, damage: 1);
            var e3 = CustomEnemy("ENM_FAR", maxHp: 200, damage: 1);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
            };

            var session = CreateHeroTestSession(
                allies,
                new[]
                {
                    new EnemyDeploymentSlot("ENM_1", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_2", new HexCoord(2, 0)),
                    new EnemyDeploymentSlot("ENM_FAR", new HexCoord(4, -1))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_1", e1 },
                    { "ENM_2", e2 },
                    { "ENM_FAR", e3 }
                },
                new[]
                {
                    CardCatalog.DefaultCards[4],  // CARD_05 Star Dial (0 cost)
                    CardCatalog.DefaultCards[10], // CARD_11 Sun Dial (2 cost)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                },
                enablePassives: true);

            // 1. Passive Battle Start: Sylpha starts with Haste -> EffectiveSpd = 34 + 10 = 44
            BattleUnitSnapshot sylpha = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_05");
            Assert.That(sylpha.Statuses.Any(s => s.Type == BattleStatusType.Haste), Is.True);
            Assert.That(sylpha.EffectiveSpd, Is.EqualTo(44));

            // 2. Star Skill (Zephyr Cleave) without Critical:
            // - Hits primary ENM_1 (1,0) and adjacent ENM_2 (2,0) for 8 + round(44 * 0.5) = 30 DMG
            // - Does NOT hit far enemy ENM_FAR (4,-1)!
            // - Non-Critical hit does NOT grant Warcry!
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleStateSnapshot afterStar = session.GetSnapshot();
            Assert.That(afterStar.Enemies.First(e => e.UnitId == "ENM_1").LiveHp, Is.EqualTo(170));
            Assert.That(afterStar.Enemies.First(e => e.UnitId == "ENM_2").LiveHp, Is.EqualTo(170));
            Assert.That(afterStar.Enemies.First(e => e.UnitId == "ENM_FAR").LiveHp, Is.EqualTo(200));
            Assert.That(afterStar.Allies.First(a => a.UnitId == "HERO_05").Statuses.Any(s => s.Type == BattleStatusType.Warcry), Is.False);

            // 3. Sun Skill (Skyline Waltz):
            // - Grants Critical (100%)
            // - Deals 2 consecutive AoE hits across all 3 living enemies (18 * 1.5 = 27 per hit -> 54 total each!)
            // - Critical hits trigger Sylpha's Passive Warcry (+6 ATK per crit hit -> +18 ATK across 3*2=6 crit hits)!
            CardPlayResult sunRes = session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0));
            Assert.That(sunRes.Success, Is.True);
            BattleStateSnapshot afterSun = session.GetSnapshot();
            Assert.That(afterSun.Enemies.First(e => e.UnitId == "ENM_1").LiveHp, Is.EqualTo(116));
            Assert.That(afterSun.Enemies.First(e => e.UnitId == "ENM_2").LiveHp, Is.EqualTo(116));
            Assert.That(afterSun.Enemies.First(e => e.UnitId == "ENM_FAR").LiveHp, Is.EqualTo(146));
            Assert.That(sunRes.GeneratedLogs.Count(l => l.ActorId == "HERO_05" && l.Action == BattleLogAction.DamageDealt), Is.EqualTo(6));

            sylpha = afterSun.Allies.First(a => a.UnitId == "HERO_05");
            Assert.That(sylpha.Statuses.Any(s => s.Type == BattleStatusType.Critical), Is.True);
            Assert.That(sylpha.Statuses.Any(s => s.Type == BattleStatusType.Warcry), Is.True);
            Assert.That(sylpha.EffectiveAtk, Is.GreaterThan(HeroCatalog.Sylpha.Atk));
        }

        [Test]
        public void Hero05_Sylpha_StarSkillScalesWithSpdDifference()
        {
            var foeA = CustomEnemy("ENM_SPD", maxHp: 200, damage: 1);
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
            };

            // With Passives ON (Haste -> SPD 44): 8 + 22 = 30 DMG
            var fastSession = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_SPD", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_SPD", foeA } },
                new[] { CardCatalog.DefaultCards[4] },
                enablePassives: true);
            Assert.That(fastSession.PlayCard(fastSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            int fastDmg = 200 - fastSession.GetSnapshot().Enemies[0].LiveHp;

            // With Passives OFF (no Haste -> SPD 34): 8 + 17 = 25 DMG
            var normalSession = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_SPD", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_SPD", foeA } },
                new[] { CardCatalog.DefaultCards[4] },
                enablePassives: false);
            Assert.That(normalSession.PlayCard(normalSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            int normalDmg = 200 - normalSession.GetSnapshot().Enemies[0].LiveHp;

            Assert.That(fastDmg, Is.EqualTo(30));
            Assert.That(normalDmg, Is.EqualTo(25));
        }

        [Test]
        public void Hero06_Vespera_PassiveDeterministicProcAndNonProc_StarDaze_SunControlPriority()
        {
            var frontFoe = CustomEnemy("ENM_FRONT", maxHp: 200, damage: 10);
            var backControlledFoe = CustomEnemy("ENM_CONTROL_BACK", maxHp: 200, damage: 10);

            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Vespera.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Kaira.Id, new HexCoord(-3, 0))
            };

            // 1. Deterministic RNG discovery for Vespera's BasicAtk Passive (DoubleTap triggers 2 basic attacks):
            // Find one seed that procs Slow/Weak and one seed that does NOT proc Slow/Weak.
            ulong? procSeed = null;
            ulong? nonProcSeed = null;
            for (ulong s = 1UL; s <= 100UL && (!procSeed.HasValue || !nonProcSeed.HasValue); s++)
            {
                var probe = CreateHeroTestSession(
                    allies,
                    new[] { new EnemyDeploymentSlot("ENM_FRONT", new HexCoord(1, 0)) },
                    new Dictionary<string, EnemyDefinition> { { "ENM_FRONT", frontFoe } },
                    new[] { CardCatalog.DefaultCards[9] }, // CARD_10: UH_10 DoubleTap (2 basic attacks)
                    enablePassives: true,
                    seed: s);
                probe.PlayCard(probe.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0));
                BattleUnitSnapshot e = probe.GetSnapshot().Enemies[0];
                bool applied = e.Statuses.Any(st => st.Type == BattleStatusType.Slow || st.Type == BattleStatusType.Weak);
                if (applied && !procSeed.HasValue) procSeed = s;
                if (!applied && !nonProcSeed.HasValue) nonProcSeed = s;
            }

            Assert.That(procSeed.HasValue, Is.True, "Expected a deterministic seed where Vespera basic attack procs Slow/Weak.");
            Assert.That(nonProcSeed.HasValue, Is.True, "Expected a deterministic seed where Vespera basic attack does not proc.");

            // Verify proc seed behavior
            var procSession = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_FRONT", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_FRONT", frontFoe } },
                new[] { CardCatalog.DefaultCards[9] },
                enablePassives: true,
                seed: procSeed.Value);
            Assert.That(procSession.PlayCard(procSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleUnitSnapshot procEnemy = procSession.GetSnapshot().Enemies[0];
            Assert.That(procEnemy.Statuses.Any(st => st.Type == BattleStatusType.Slow || st.Type == BattleStatusType.Weak), Is.True);
            Assert.That(procSession.LogEntries.Any(l => l.ActorId == "HERO_06" && l.Action == BattleLogAction.PassiveTriggered), Is.True);

            // Verify non-proc seed behavior
            var nonProcSession = CreateHeroTestSession(
                allies,
                new[] { new EnemyDeploymentSlot("ENM_FRONT", new HexCoord(1, 0)) },
                new Dictionary<string, EnemyDefinition> { { "ENM_FRONT", frontFoe } },
                new[] { CardCatalog.DefaultCards[9] },
                enablePassives: true,
                seed: nonProcSeed.Value);
            Assert.That(nonProcSession.PlayCard(nonProcSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            BattleUnitSnapshot nonProcEnemy = nonProcSession.GetSnapshot().Enemies[0];
            Assert.That(nonProcEnemy.Statuses.Any(st => st.Type == BattleStatusType.Slow || st.Type == BattleStatusType.Weak), Is.False);
            Assert.That(nonProcSession.LogEntries.Any(l => l.ActorId == "HERO_06" && l.Action == BattleLogAction.PassiveTriggered), Is.False);

            // 2. Star Skill (Stupefy Hex) + Sun Skill (Eclipse Fang) control priority & fallback:
            var skillSession = CreateHeroTestSession(
                allies,
                new[]
                {
                    new EnemyDeploymentSlot("ENM_FRONT", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_CONTROL_BACK", new HexCoord(2, 0))
                },
                new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_FRONT", frontFoe },
                    { "ENM_CONTROL_BACK", backControlledFoe }
                },
                new[]
                {
                    CardCatalog.DefaultCards[10], // 0: Sun Dial -> no controlled enemies yet -> fallback hits ENM_FRONT for 42 DMG!
                    CardCatalog.DefaultCards[7],  // 1: UH_08 Slow+Weak on ENM_CONTROL_BACK (200 -> 193)
                    CardCatalog.DefaultCards[10], // 2: Sun Dial -> prioritizes controlled ENM_CONTROL_BACK for 42 * 1.5 = 63 DMG!
                    CardCatalog.DefaultCards[4]   // 3: Star Dial -> inflicts Daze on ENM_FRONT (skip turn!)
                },
                enablePassives: true);

            // Sun Skill fallback (no controlled enemies): hits frontmost ENM_FRONT for 42 DMG (200 -> 158)
            Assert.That(skillSession.PlayCard(skillSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(skillSession.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_FRONT").LiveHp, Is.EqualTo(158));
            Assert.That(skillSession.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_CONTROL_BACK").LiveHp, Is.EqualTo(200));

            // Control ENM_CONTROL_BACK with UH_08 (200 -> 193)
            Assert.That(skillSession.PlayCard(skillSession.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(2, 0)).Success, Is.True);

            // EndTurn 1 to replenish Energy (3), then play SunDial -> prioritizes controlled ENM_CONTROL_BACK (193 - 63 = 130)!
            Assert.That(skillSession.EndTurn().Success, Is.True);
            var sunCard2 = skillSession.Hand.First(c => c.CardId == "CARD_11");
            Assert.That(skillSession.PlayCard(sunCard2.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(skillSession.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_CONTROL_BACK").LiveHp, Is.EqualTo(130));
            Assert.That(skillSession.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_FRONT").LiveHp, Is.EqualTo(158));

            // Star Skill (Stupefy Hex): inflicts Daze on ENM_FRONT -> IsStunned == true -> EnemyActionSkipped on EndTurn!
            var starCard = skillSession.Hand.First(c => c.CardId == "CARD_05");
            Assert.That(skillSession.PlayCard(starCard.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(skillSession.EnemyIntents.First(i => i.EnemyUnitId == "ENM_FRONT").IsStunned, Is.True);
            EndTurnResult t2 = skillSession.EndTurn();
            Assert.That(t2.GeneratedLogs.Any(l => l.ActorId == "ENM_FRONT" && l.Action == BattleLogAction.EnemyActionSkipped), Is.True);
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
