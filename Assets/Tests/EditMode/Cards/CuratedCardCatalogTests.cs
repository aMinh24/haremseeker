using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class CuratedCardCatalogTests
    {
        private static EnemyDefinition CreateTestEnemy(
            string id,
            int maxHp,
            int attackDamage,
            bool applyPoison = false)
        {
            EnemyIntentStep intent = applyPoison
                ? new EnemyIntentStep(
                    EnemyIntentKind.AttackAndDebuff,
                    damage: attackDamage,
                    statusType: BattleStatusType.Poison,
                    statusValue: 2,
                    statusTurns: 3)
                : new EnemyIntentStep(
                    attackDamage > 0 ? EnemyIntentKind.Attack : EnemyIntentKind.Defend,
                    damage: attackDamage,
                    block: attackDamage > 0 ? 0 : 10);

            return new EnemyDefinition(
                id: id,
                name: id,
                role: "Test",
                element: ElementType.None,
                stars: 2,
                maxHp: maxHp,
                atk: Math.Max(1, attackDamage),
                spd: 20,
                startingBlock: 0,
                isBoss: false,
                intentPattern: new[] { intent });
        }

        private static BattleSession CreateSessionForSingleCard(
            DualPurposeCardDefinition card,
            bool injureAndDebuffAllyOnTurn1 = false)
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            board.SetCellTerrain(new HexCoord(-2, 0), ElementType.Earth, 1);
            board.SetCellTerrain(new HexCoord(2, 1), ElementType.Fire, 1);

            EnemyDefinition enm1 = CreateTestEnemy(
                "ENM_TEST_1",
                maxHp: 220,
                attackDamage: injureAndDebuffAllyOnTurn1 ? 50 : 1,
                applyPoison: injureAndDebuffAllyOnTurn1);
            EnemyDefinition enm2 = CreateTestEnemy("ENM_TEST_2", maxHp: 220, attackDamage: 0);

            var session = new BattleSession(new BattleConfig
            {
                Seed = 20261220UL,
                EnergyPerTurn = 10,
                CardsDrawnPerTurn = 4,
                MaxHandSize = 4,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                InitialBoard = board,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_TEST_1", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_TEST_2", new HexCoord(2, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_TEST_1", enm1 },
                    { "ENM_TEST_2", enm2 }
                },
                DeckCards = new[] { card, card, card, card }
            });

            if (injureAndDebuffAllyOnTurn1)
            {
                EndTurnResult endTurn = session.EndTurn();
                Assert.That(endTurn.Success, Is.True);
            }

            return session;
        }

        [Test]
        public void CuratedCatalog_Has12DistinctCrossPairedCards_DividedInto3GroupsOf4_Total24Suggested()
        {
            IReadOnlyList<CuratedCardDefinition> all = CuratedCardCatalog.All;
            IReadOnlyList<DualPurposeCardDefinition> curatedCards = CuratedCardCatalog.CuratedCards;
            IReadOnlyList<DualPurposeCardDefinition> suggested24 = CuratedCardCatalog.Suggested24Cards;
            IReadOnlyList<DualPurposeCardDefinition> defaults = CardCatalog.DefaultCards;

            Assert.That(all.Count, Is.EqualTo(12));
            Assert.That(curatedCards.Count, Is.EqualTo(12));
            Assert.That(defaults.Count, Is.EqualTo(12));
            Assert.That(suggested24.Count, Is.EqualTo(24));

            // 3 tactical groups x 4 cards each
            Assert.That(CuratedCardCatalog.DefenseSustainCards.Count, Is.EqualTo(4));
            Assert.That(CuratedCardCatalog.ControlPoisonCards.Count, Is.EqualTo(4));
            Assert.That(CuratedCardCatalog.TerrainResonanceCards.Count, Is.EqualTo(4));
            Assert.That(CuratedCardCatalog.GetByGroup(CuratedCardGroup.DefenseSustain).Count, Is.EqualTo(4));
            Assert.That(CuratedCardCatalog.GetByGroup(CuratedCardGroup.ControlPoison).Count, Is.EqualTo(4));
            Assert.That(CuratedCardCatalog.GetByGroup(CuratedCardGroup.TerrainResonance).Count, Is.EqualTo(4));
            Assert.That(all.Count(c => c.Group == CuratedCardGroup.DefenseSustain), Is.EqualTo(4));
            Assert.That(all.Count(c => c.Group == CuratedCardGroup.ControlPoison), Is.EqualTo(4));
            Assert.That(all.Count(c => c.Group == CuratedCardGroup.TerrainResonance), Is.EqualTo(4));

            // Stable CUR_01..CUR_12 IDs, unique PairKeys, unique CardIds, no overlap with DefaultCards
            var defaultPairKeys = new HashSet<string>(defaults.Select(d => d.PairKey));
            var all144PairKeys = new HashSet<string>(CardCatalog.GetAll144Cards().Select(c => c.PairKey));

            Assert.That(all.Select(c => c.CuratedId).Distinct().Count(), Is.EqualTo(12));
            Assert.That(all.Select(c => c.PairKey).Distinct().Count(), Is.EqualTo(12));
            Assert.That(all.Select(c => c.CardId).Distinct().Count(), Is.EqualTo(12));
            Assert.That(suggested24.Select(c => c.PairKey).Distinct().Count(), Is.EqualTo(24));

            for (int i = 0; i < all.Count; i++)
            {
                CuratedCardDefinition entry = all[i];
                Assert.That(entry.CuratedId, Is.EqualTo($"CUR_{(i + 1):D2}"));
                Assert.That(entry.Card.IsDefaultPair, Is.False);
                Assert.That(defaultPairKeys.Contains(entry.PairKey), Is.False, $"'{entry.CuratedId}' overlaps a default pair.");
                Assert.That(all144PairKeys.Contains(entry.PairKey), Is.True, $"'{entry.CuratedId}' must exist in the 144 matrix.");

                string uhSuffix = entry.UnitHalfId.Substring(3);
                string thSuffix = entry.TerrainHalfId.Substring(3);
                Assert.That(uhSuffix, Is.Not.EqualTo(thSuffix), $"'{entry.CuratedId}' must be cross-paired (UH_i != TH_i).");

                Assert.That(CuratedCardCatalog.TryGetByCuratedId(entry.CuratedId, out CuratedCardDefinition byCurId), Is.True);
                Assert.That(byCurId, Is.SameAs(entry));
                Assert.That(CuratedCardCatalog.TryGetByPairKey(entry.PairKey, out CuratedCardDefinition byPair), Is.True);
                Assert.That(byPair, Is.SameAs(entry));
                Assert.That(CuratedCardCatalog.TryGetByCardId(entry.CardId, out CuratedCardDefinition byCardId), Is.True);
                Assert.That(byCardId, Is.SameAs(entry));
            }
        }

        [Test]
        public void CuratedCatalog_HasBilingualNamesAndAccurateDescriptions_AndBalancedPlayableEnergyCurve()
        {
            IReadOnlyList<CuratedCardDefinition> all = CuratedCardCatalog.All;

            Assert.That(all.Select(c => c.NameEn).Distinct().Count(), Is.EqualTo(12));
            Assert.That(all.Select(c => c.NameVi).Distinct().Count(), Is.EqualTo(12));

            Assert.That(CuratedCardCatalog.GetGroupNameEn(CuratedCardGroup.DefenseSustain), Is.Not.Empty);
            Assert.That(CuratedCardCatalog.GetGroupNameVi(CuratedCardGroup.DefenseSustain), Is.Not.Empty);
            Assert.That(CuratedCardCatalog.GetGroupNameEn(CuratedCardGroup.ControlPoison), Is.Not.Empty);
            Assert.That(CuratedCardCatalog.GetGroupNameVi(CuratedCardGroup.ControlPoison), Is.Not.Empty);
            Assert.That(CuratedCardCatalog.GetGroupNameEn(CuratedCardGroup.TerrainResonance), Is.Not.Empty);
            Assert.That(CuratedCardCatalog.GetGroupNameVi(CuratedCardGroup.TerrainResonance), Is.Not.Empty);

            int cost0Count = 0;
            int cost1Count = 0;
            int cost2Count = 0;

            foreach (CuratedCardDefinition entry in all)
            {
                Assert.That(entry.NameEn, Is.Not.Empty);
                Assert.That(entry.NameVi, Is.Not.Empty);
                Assert.That(entry.UnitEffectEn, Is.Not.Empty);
                Assert.That(entry.UnitEffectVi, Is.Not.Empty);
                Assert.That(entry.TerrainEffectEn, Is.Not.Empty);
                Assert.That(entry.TerrainEffectVi, Is.Not.Empty);
                Assert.That(entry.DescriptionEn, Does.Contain(entry.UnitEffectEn).And.Contain(entry.TerrainEffectEn));
                Assert.That(entry.DescriptionVi, Does.Contain(entry.UnitEffectVi).And.Contain(entry.TerrainEffectVi));
                Assert.That(entry.GetName(vietnamese: false), Is.EqualTo(entry.NameEn));
                Assert.That(entry.GetName(vietnamese: true), Is.EqualTo(entry.NameVi));
                Assert.That(entry.GetDescription(vietnamese: false), Is.EqualTo(entry.DescriptionEn));
                Assert.That(entry.GetDescription(vietnamese: true), Is.EqualTo(entry.DescriptionVi));

                int expectedCost = Math.Max(0, Math.Min(2, Math.Max(entry.Card.UnitHalf.EnergyCost, entry.Card.TerrainHalf.EnergyCost)));
                Assert.That(entry.EnergyCost, Is.EqualTo(expectedCost));

                if (entry.EnergyCost == 0) cost0Count++;
                else if (entry.EnergyCost == 1) cost1Count++;
                else if (entry.EnergyCost == 2) cost2Count++;
            }

            // Majority cheap cards (Cost 0 & Cost 1) for 3-Energy turns; few Cost 2
            Assert.That(cost0Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(cost0Count + cost1Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(cost2Count, Is.LessThanOrEqualTo(2));
            Assert.That(all.Average(c => c.EnergyCost), Is.LessThanOrEqualTo(1.25));

            // Spot-check exact stat numbers in descriptions match CardCatalog/BattleSession
            Assert.That(CuratedCardCatalog.Cur01.DescriptionEn, Does.Contain("+10 Block").And.Contain("Watchtower"));
            Assert.That(CuratedCardCatalog.Cur02.DescriptionEn, Does.Contain("15% MaxHP").And.Contain("Earth"));
            Assert.That(CuratedCardCatalog.Cur03.DescriptionEn, Does.Contain("+14 Block").And.Contain("Reflect").And.Contain("Water"));
            Assert.That(CuratedCardCatalog.Cur04.DescriptionEn, Does.Contain("Cleanse").And.Contain("Invincible").And.Contain("swap"));
            Assert.That(CuratedCardCatalog.Cur05.DescriptionEn, Does.Contain("Slow").And.Contain("Weak").And.Contain("Lv2"));
            Assert.That(CuratedCardCatalog.Cur06.DescriptionEn, Does.Contain("Poison").And.Contain("Bomb Trap"));
            Assert.That(CuratedCardCatalog.Cur07.DescriptionEn, Does.Contain("Poison").And.Contain("Lock"));
            Assert.That(CuratedCardCatalog.Cur08.DescriptionEn, Does.Contain("Slow").And.Contain("20 AoE damage"));
            Assert.That(CuratedCardCatalog.Cur09.DescriptionEn, Does.Contain("Star Skill").And.Contain("swap"));
            Assert.That(CuratedCardCatalog.Cur10.DescriptionEn, Does.Contain("Critical").And.Contain("Haste").And.Contain("Fire"));
            Assert.That(CuratedCardCatalog.Cur11.DescriptionEn, Does.Contain("12 elemental damage").And.Contain("adjacent Hero"));
            Assert.That(CuratedCardCatalog.Cur12.DescriptionEn, Does.Contain("Sun Skill").And.Contain("Elemental Spirit"));
        }

        [Test]
        public void All12CuratedCards_CanPlayBothUnitAndTerrainHalves_InBattleSession_WithRealStateMutations()
        {
            var allyAureliaCoord = new HexCoord(-1, 0);
            var allyEmptyBackCoord = new HexCoord(-4, 0);
            var allyEarthCoord = new HexCoord(-2, 0);
            var allyIgnisAdjacentCoord = new HexCoord(-1, -1);
            var enemy1Coord = new HexCoord(1, 0);
            var enemy2Coord = new HexCoord(2, 0);
            var enemyFireTileCoord = new HexCoord(3, 0); // Ring-1 adjacent to both (1,0) and (2,0)

            foreach (CuratedCardDefinition entry in CuratedCardCatalog.All)
            {
                bool needsInjuredAndDebuffedAlly = entry.CuratedId == "CUR_02"
                    || entry.CuratedId == "CUR_04"
                    || entry.CuratedId == "CUR_12";

                BattleSession session = CreateSessionForSingleCard(entry.Card, needsInjuredAndDebuffedAlly);
                BattleStateSnapshot before = session.GetSnapshot();
                BattleUnitSnapshot aureliaBefore = before.Allies.First(a => a.UnitId == "HERO_01");
                BattleUnitSnapshot enemy1Before = before.Enemies.First(e => e.UnitId == "ENM_TEST_1");
                BattleUnitSnapshot enemy2Before = before.Enemies.First(e => e.UnitId == "ENM_TEST_2");

                // 1) Resolve Unit Half
                HexCoord unitTarget = entry.Card.UnitHalf.TargetSide == CombatTargetSide.Ally
                    ? allyAureliaCoord
                    : enemy1Coord;
                var unitReq = new CardPlayRequest(
                    session.Hand[0].InstanceId,
                    unitTarget,
                    CardHalfType.Unit,
                    sourceUnitId: "HERO_01");

                CardPlayResult canUnit = session.CanPlayCard(unitReq);
                Assert.That(canUnit.Success, Is.True, $"{entry.CuratedId} CanPlay Unit failed: {canUnit.Message}");

                CardPlayResult unitRes = session.PlayCard(unitReq);
                Assert.That(unitRes.Success, Is.True, $"{entry.CuratedId} Play Unit failed: {unitRes.Message}");
                Assert.That(unitRes.PlayedHalf, Is.EqualTo(CardHalfType.Unit));

                BattleStateSnapshot afterUnit = session.GetSnapshot();
                BattleUnitSnapshot aureliaAfterUnit = afterUnit.Allies.First(a => a.UnitId == "HERO_01");
                BattleUnitSnapshot enemy1AfterUnit = afterUnit.Enemies.First(e => e.UnitId == "ENM_TEST_1");
                BattleUnitSnapshot enemy2AfterUnit = afterUnit.Enemies.First(e => e.UnitId == "ENM_TEST_2");

                AssertUnitHalfMutation(entry.CuratedId, aureliaBefore, aureliaAfterUnit, enemy1Before, enemy1AfterUnit, enemy2Before, enemy2AfterUnit);

                // 2) Resolve Terrain Half
                HexCoord terrainTarget;
                string terrainSourceId = "HERO_01";
                switch (entry.CuratedId)
                {
                    case "CUR_05": // TH_05 LevelUp on Earth Lv1 (-2,0)
                    case "CUR_12": // TH_10 Spirit Call on non-plain Earth Lv1 (-2,0)
                        terrainTarget = allyEarthCoord;
                        break;
                    case "CUR_08": // TH_11 Bombardment on (3,0) adjacent to ENM_TEST_1 (1,0) and ENM_TEST_2 (2,0)
                        terrainTarget = enemyFireTileCoord;
                        break;
                    case "CUR_11": // TH_09 Resonance Shift on (-1,-1) adjacent only to Ignis (Fire)
                        terrainTarget = allyIgnisAdjacentCoord;
                        break;
                    default: // TH_12, TH_01, TH_03, TH_08, TH_06, TH_07, TH_02 on empty plain (-4,0)
                        terrainTarget = allyEmptyBackCoord;
                        break;
                }

                var terrainReq = new CardPlayRequest(
                    session.Hand[0].InstanceId,
                    terrainTarget,
                    CardHalfType.Terrain,
                    sourceUnitId: terrainSourceId);

                CardPlayResult canTerrain = session.CanPlayCard(terrainReq);
                Assert.That(canTerrain.Success, Is.True, $"{entry.CuratedId} CanPlay Terrain failed: {canTerrain.Message}");

                CardPlayResult terrainRes = session.PlayCard(terrainReq);
                Assert.That(terrainRes.Success, Is.True, $"{entry.CuratedId} Play Terrain failed: {terrainRes.Message}");
                Assert.That(terrainRes.PlayedHalf, Is.EqualTo(CardHalfType.Terrain));

                BattleStateSnapshot afterTerrain = session.GetSnapshot();
                AssertTerrainHalfMutation(
                    entry.CuratedId,
                    terrainTarget,
                    afterTerrain,
                    session.LogEntries,
                    enemy1AfterUnit,
                    enemy2AfterUnit);
            }
        }

        [Test]
        public void Suggested24Cards_WorksInQuickMatchBattleSession_WithStandard3EnergyTurn()
        {
            BattleSession session = BattleSession.CreateQuickMatch(
                seed: 20261220UL,
                customDeck: CuratedCardCatalog.Suggested24Cards);

            Assert.That(session.Turn, Is.EqualTo(1));
            Assert.That(session.Energy, Is.EqualTo(3));
            Assert.That(session.Hand.Count, Is.EqualTo(4));
            Assert.That(session.DrawPileCount, Is.EqualTo(20));
            Assert.That(session.Hand.Count + session.DrawPileCount, Is.EqualTo(24));
        }

        private static void AssertUnitHalfMutation(
            string curatedId,
            BattleUnitSnapshot aureliaBefore,
            BattleUnitSnapshot aureliaAfter,
            BattleUnitSnapshot enemy1Before,
            BattleUnitSnapshot enemy1After,
            BattleUnitSnapshot enemy2Before,
            BattleUnitSnapshot enemy2After)
        {
            switch (curatedId)
            {
                case "CUR_01": // UH_01 Guard Stance: +10 Block
                    Assert.That(aureliaAfter.Block, Is.EqualTo(aureliaBefore.Block + 10));
                    break;
                case "CUR_02": // UH_03 Vital Mist: Heal 15% MaxHP
                    Assert.That(aureliaAfter.LiveHp, Is.GreaterThan(aureliaBefore.LiveHp));
                    break;
                case "CUR_03": // UH_07 Iron Skin: +14 Block + Reflect
                    Assert.That(aureliaAfter.Block, Is.EqualTo(aureliaBefore.Block + 14));
                    Assert.That(aureliaAfter.Statuses.Any(s => s.Type == BattleStatusType.Reflect), Is.True);
                    break;
                case "CUR_04": // UH_09 Purify Ward: Cleanse Poison + Invincible
                    Assert.That(aureliaBefore.Statuses.Any(s => s.Type == BattleStatusType.Poison), Is.True);
                    Assert.That(aureliaAfter.Statuses.Any(s => s.Type == BattleStatusType.Poison), Is.False);
                    Assert.That(aureliaAfter.Statuses.Any(s => s.Type == BattleStatusType.Invincible), Is.True);
                    break;
                case "CUR_05": // UH_08 Pinning Gale: Damage + Slow + Weak
                case "CUR_08":
                    Assert.That(enemy1After.LiveHp, Is.LessThan(enemy1Before.LiveHp));
                    Assert.That(enemy1After.Statuses.Any(s => s.Type == BattleStatusType.Slow), Is.True);
                    Assert.That(enemy1After.Statuses.Any(s => s.Type == BattleStatusType.Weak), Is.True);
                    break;
                case "CUR_06": // UH_12 Rot Curse: AoE Poison on ENM_1 and adjacent ENM_2
                case "CUR_07":
                    Assert.That(enemy1After.Statuses.Any(s => s.Type == BattleStatusType.Poison), Is.True);
                    Assert.That(enemy2After.Statuses.Any(s => s.Type == BattleStatusType.Poison), Is.True);
                    break;
                case "CUR_09": // UH_05 Star Dial: Aurelia Star Skill damages frontmost enemy & grants Taunt
                    Assert.That(enemy1After.LiveHp, Is.LessThan(enemy1Before.LiveHp));
                    Assert.That(aureliaAfter.Statuses.Any(s => s.Type == BattleStatusType.Taunt), Is.True);
                    break;
                case "CUR_10": // UH_04 Gale Surge: Critical + Haste
                    Assert.That(aureliaAfter.Statuses.Any(s => s.Type == BattleStatusType.Critical), Is.True);
                    Assert.That(aureliaAfter.Statuses.Any(s => s.Type == BattleStatusType.Haste), Is.True);
                    break;
                case "CUR_11": // UH_06 Conjure: 12 base + 5 for adjacent Earth (-2,0) = >=17 DMG
                    Assert.That(enemy1After.LiveHp, Is.LessThanOrEqualTo(enemy1Before.LiveHp - 17));
                    break;
                case "CUR_12": // UH_11 Sun Dial: Aurelia Sun Skill heals 25% MaxHP & grants +30 Block
                    Assert.That(aureliaAfter.LiveHp, Is.GreaterThan(aureliaBefore.LiveHp));
                    Assert.That(aureliaAfter.Block, Is.EqualTo(aureliaBefore.Block + 30));
                    break;
                default:
                    Assert.Fail($"Unhandled curated card '{curatedId}'.");
                    break;
            }
        }

        private static void AssertTerrainHalfMutation(
            string curatedId,
            HexCoord terrainTarget,
            BattleStateSnapshot afterTerrain,
            IReadOnlyList<BattleLogEntry> logs,
            BattleUnitSnapshot enemy1BeforeTerrain,
            BattleUnitSnapshot enemy2BeforeTerrain)
        {
            BattleCellSnapshot cell = afterTerrain.Cells.First(c => c.Coord == terrainTarget);

            switch (curatedId)
            {
                case "CUR_01": // TH_12 Watchtower
                    Assert.That(cell.HasStructure, Is.True);
                    break;
                case "CUR_02": // TH_01 Earth Hex
                    Assert.That(cell.Element, Is.EqualTo(ElementType.Earth));
                    Assert.That(cell.Level, Is.EqualTo(1));
                    break;
                case "CUR_03": // TH_03 Water Hex
                    Assert.That(cell.Element, Is.EqualTo(ElementType.Water));
                    Assert.That(cell.Level, Is.EqualTo(1));
                    break;
                case "CUR_04": // TH_08 Tactical Swap (Aurelia moves to (-4,0))
                case "CUR_09":
                    Assert.That(afterTerrain.Allies.First(a => a.UnitId == "HERO_01").Coord, Is.EqualTo(terrainTarget));
                    break;
                case "CUR_05": // TH_05 Terrain Upgrade (Earth Lv1 -> Lv2)
                    Assert.That(cell.Element, Is.EqualTo(ElementType.Earth));
                    Assert.That(cell.Level, Is.EqualTo(2));
                    break;
                case "CUR_06": // TH_06 Bomb Trap
                    Assert.That(cell.HasTrap, Is.True);
                    break;
                case "CUR_07": // TH_07 Seal Hex (Lock)
                    Assert.That(cell.IsLocked, Is.True);
                    break;
                case "CUR_08": // TH_11 Bombardment (20 AoE DMG to ENM_1 and ENM_2 + flatten tile to None)
                    Assert.That(cell.Element, Is.EqualTo(ElementType.None));
                    Assert.That(cell.Level, Is.EqualTo(0));
                    Assert.That(afterTerrain.Enemies.First(e => e.UnitId == "ENM_TEST_1").LiveHp, Is.EqualTo(enemy1BeforeTerrain.LiveHp - 20));
                    Assert.That(afterTerrain.Enemies.First(e => e.UnitId == "ENM_TEST_2").LiveHp, Is.EqualTo(enemy2BeforeTerrain.LiveHp - 20));
                    break;
                case "CUR_10": // TH_02 Fire Hex
                    Assert.That(cell.Element, Is.EqualTo(ElementType.Fire));
                    Assert.That(cell.Level, Is.EqualTo(1));
                    break;
                case "CUR_11": // TH_09 Resonance Shift (aligns (-1,-1) to adjacent Ignis's Fire Lv1)
                    Assert.That(cell.Element, Is.EqualTo(ElementType.Fire));
                    Assert.That(cell.Level, Is.EqualTo(1));
                    break;
                case "CUR_12": // TH_10 Spirit Call (Earth Spirit on (-2,0))
                    Assert.That(cell.HasSpirit, Is.True);
                    Assert.That(logs.Any(l =>
                        l.Action == BattleLogAction.SpiritSummoned
                        && l.TargetCoord.HasValue
                        && l.TargetCoord.Value == terrainTarget
                        && l.Detail == ElementType.Earth.ToString()), Is.True);
                    break;
                default:
                    Assert.Fail($"Unhandled curated card '{curatedId}'.");
                    break;
            }
        }
    }
}
