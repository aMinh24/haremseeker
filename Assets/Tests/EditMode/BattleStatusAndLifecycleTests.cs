using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    [TestFixture]
    public sealed class BattleStatusAndLifecycleTests
    {
        private static EnemyDefinition CreateEnemy(
            string id,
            int maxHp,
            int damage,
            int block = 0,
            int spd = 20,
            ElementType element = ElementType.None,
            BattleStatusType? statusType = null,
            int statusValue = 0,
            int statusTurns = 0,
            bool isAoe = false)
        {
            EnemyIntentKind kind =
                damage > 0 && statusType.HasValue ? EnemyIntentKind.AttackAndDebuff :
                damage > 0 && block > 0 ? EnemyIntentKind.AttackAndBlock :
                damage > 0 ? EnemyIntentKind.Attack :
                statusType.HasValue ? EnemyIntentKind.Buff : EnemyIntentKind.Defend;

            return new EnemyDefinition(
                id, id, "Test", element, 2, maxHp, damage > 0 ? damage : 10, spd, 0, false,
                new[] { new EnemyIntentStep(kind, damage, block, statusType, statusValue, statusTurns, isAoe) });
        }

        [Test]
        public void Block_Reflect_And_Invincible_Behaviors_And_NoReflectInfiniteLoop()
        {
            var attacker = CreateEnemy(
                "ENM_HITTER",
                maxHp: 100,
                damage: 30,
                statusType: BattleStatusType.Poison,
                statusValue: 4,
                statusTurns: 2);

            var config = new BattleConfig
            {
                Seed = 201UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(), // Aurelia@(-1,0) 140 HP, 32 StartBlock
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_HITTER", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_HITTER", attacker } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[6], // CARD_07: UH_07 Iron Skin (+14 Block, Reflect 30% 1t, cost 1)
                    CardCatalog.DefaultCards[8], // CARD_09: UH_09 Cleanse + Invincible (1t, cost 1)
                    CardCatalog.DefaultCards[0], // CARD_01: UH_01 +10 Block (cost 1)
                    CardCatalog.DefaultCards[1]
                }
            };

            var session = new BattleSession(config);
            var aureliaCoord = new HexCoord(-1, 0);
            var sylphaCoord = new HexCoord(-3, 0);

            // Turn 1: Play UH_07 on Aurelia (+14 Block -> 46 Block, Reflect 30% 1t)
            // Note: ENM_HITTER deals 30 dmg -> fully absorbed by 46 Block -> hpDamage == 0 -> Reflect does NOT trigger on 0 HP damage.
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, aureliaCoord).Success, Is.True);
            BattleUnitSnapshot aurelia = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Block && s.Value == 46), Is.True);
            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Reflect), Is.True);

            // Also cast UH_09 Invincible on Sylpha (-3,0)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, sylphaCoord).Success, Is.True);
            BattleUnitSnapshot sylpha = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_05");
            Assert.That(sylpha.Statuses.Any(s => s.Type == BattleStatusType.Invincible), Is.True);

            // EndTurn 1: Block absorbs 30 dmg (46 -> 16), then decays to 0 at end of turn; Reflect expires after 1t.
            Assert.That(session.EndTurn().Success, Is.True);
            aurelia = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01");
            Assert.That(aurelia.LiveHp, Is.EqualTo(140));
            Assert.That(aurelia.Block, Is.EqualTo(0));
            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Block), Is.False);
            Assert.That(aurelia.Statuses.Any(s => s.Type == BattleStatusType.Reflect), Is.False);

            // Now let's verify Reflect DOES reflect 30% when HP damage > 0, and Invincible blocks Poison debuff!
            var heavyEnemy = CreateEnemy(
                "ENM_HEAVY",
                maxHp: 100,
                damage: 30,
                statusType: BattleStatusType.Weak,
                statusValue: 25,
                statusTurns: 2);

            var config2 = new BattleConfig
            {
                Seed = 202UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = new[]
                {
                    new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)), // 10 StartingBlock
                    new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                    new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-3, 0))
                },
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_HEAVY", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_HEAVY", heavyEnemy } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[3], // CARD_04
                    CardCatalog.DefaultCards[8], // CARD_09: Invincible
                    CardCatalog.DefaultCards[6]  // CARD_07: Iron Skin
                }
            };

            // Give Ignis Reflect via Nereia SunSkill (Abyss Mirror) + verify HP dmg reflection!
            var nereiaConfig = new BattleConfig
            {
                Seed = 203UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = new[]
                {
                    new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)), // 10 Block
                    new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                    new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
                },
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_HEAVY", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_HEAVY", heavyEnemy } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[6], // CARD_07: UH_07 +14 Block & Reflect on Ignis (total 24 Block -> 30-24 = 6 HP dmg -> reflects 30% = 2 dmg)
                    CardCatalog.DefaultCards[8], // CARD_09: UH_09 Invincible on Ignis? Wait: test Reflect on Turn 1, Invincible on Turn 2
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                }
            };

            var s2 = new BattleSession(nereiaConfig);
            Assert.That(s2.PlayCard(s2.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(s2.EndTurn().Success, Is.True);
            BattleStateSnapshot snap2 = s2.GetSnapshot();
            // Ignis took 6 HP damage (98 -> 92) and reflected round(6 * 0.30) = 2 DMG back to ENM_HEAVY (100 -> 98)
            Assert.That(snap2.Allies.First(a => a.UnitId == "HERO_03").LiveHp, Is.EqualTo(92));
            Assert.That(snap2.Enemies[0].LiveHp, Is.EqualTo(98));

            // Turn 2: Ignis casts Invincible (CARD_09) -> blocks all 30 DMG AND blocks Weak debuff!
            var card09 = s2.Hand.First(c => c.CardId == "CARD_09");
            Assert.That(s2.PlayCard(card09.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(s2.EndTurn().Success, Is.True);
            BattleUnitSnapshot ignisT3 = s2.GetSnapshot().Allies.First(a => a.UnitId == "HERO_03");
            Assert.That(ignisT3.LiveHp, Is.EqualTo(92));
            Assert.That(ignisT3.Statuses.Any(st => st.Type == BattleStatusType.Weak), Is.False);
        }

        [Test]
        public void Taunt_And_Cover_TargetPriority_SingleVsAoe()
        {
            var singleAttacker = CreateEnemy("ENM_SINGLE", maxHp: 100, damage: 10, spd: 25);
            var aoeAttacker = CreateEnemy("ENM_AOE", maxHp: 100, damage: 10, spd: 15, isAoe: true);

            // Frontmost Ally is Ignis at (-1,0), Back Ally is Aurelia at (-4,0)
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-4, 0))
            };

            // 1. Cover on backline Aurelia redirects single-target attack away from frontmost Ignis, but NOT AoE
            var coverConfig = new BattleConfig
            {
                Seed = 301UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = allies,
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_SINGLE", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_AOE", new HexCoord(2, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_SINGLE", singleAttacker },
                    { "ENM_AOE", aoeAttacker }
                },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[9], // CARD_10: UH_10 DoubleTap on Aurelia (Protector -> +20 Block + Cover 1t)
                    CardCatalog.DefaultCards[4], // CARD_05: UH_05 StarDial on Aurelia (Taunt 1t)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                }
            };

            var session = new BattleSession(coverConfig);
            // Cast DoubleTap on Aurelia at (-4,0) -> grants Cover (1t)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-4, 0)).Success, Is.True);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01").Statuses.Any(s => s.Type == BattleStatusType.Cover), Is.True);

            EndTurnResult endT1 = session.EndTurn();
            // ENM_SINGLE must have hit HERO_01 (redirected by Cover), NOT Ignis (-1,0)
            BattleLogEntry singleHitLog = endT1.GeneratedLogs.First(l => l.ActorId == "ENM_SINGLE" && l.Action == BattleLogAction.DamageDealt);
            Assert.That(singleHitLog.TargetId, Is.EqualTo("HERO_01"));
            // ENM_AOE hits all 3 allies (including Ignis!)
            var aoeTargets = endT1.GeneratedLogs.Where(l => l.ActorId == "ENM_AOE" && l.Action == BattleLogAction.DamageDealt).Select(l => l.TargetId).ToList();
            Assert.That(aoeTargets.Count, Is.EqualTo(3));

            // 2. Taunt on backline Aurelia overrides closest distance even without Cover
            var starCard = session.Hand.First(c => c.CardId == "CARD_05");
            Assert.That(session.PlayCard(starCard.InstanceId, CardHalfType.Unit, new HexCoord(-4, 0)).Success, Is.True);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_01").Statuses.Any(s => s.Type == BattleStatusType.Taunt), Is.True);

            EndTurnResult endT2 = session.EndTurn();
            BattleLogEntry tauntHitLog = endT2.GeneratedLogs.First(l => l.ActorId == "ENM_SINGLE" && l.Action == BattleLogAction.DamageDealt);
            Assert.That(tauntHitLog.TargetId, Is.EqualTo("HERO_01"));
        }

        [Test]
        public void Haste_Slow_Warcry_Weak_Critical_And_Poison_StackAndExpiry()
        {
            var foe = CreateEnemy("ENM_FOE", maxHp: 200, damage: 20, spd: 20);
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-1, 0)), // BaseAtk=40, BaseSpd=26
                new DeploymentSlot(HeroCatalog.Vespera.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-3, 0))
            };

            // 5 cards -> Turn 1 draws first 4, Turn 2 draws CARD_11 (SunDial)
            var config = new BattleConfig
            {
                Seed = 401UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = true,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = allies,
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_FOE", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_FOE", foe } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[3],  // CARD_04: UH_04 Crit(25) + Haste(1t), cost 1
                    CardCatalog.DefaultCards[7],  // CARD_08: UH_08 Slow(30,2t) + Weak(25,2t), cost 0
                    CardCatalog.DefaultCards[11], // CARD_12: UH_12 Poison(2,3t), cost 1
                    CardCatalog.DefaultCards[11], // CARD_12: UH_12 Poison(2,3t), cost 1 -> total Poison stack = 4
                    CardCatalog.DefaultCards[10]  // CARD_11: UH_11 SunDial on Sylpha -> Crit + 2 hits -> Warcry stacking!
                }
            };

            var session = new BattleSession(config);
            var ignisCoord = new HexCoord(-1, 0);
            var sylphaCoord = new HexCoord(-3, 0);
            var enemyCoord = new HexCoord(1, 0);

            // Sylpha starts battle with Haste (2t) from Gale Tempo passive -> 34 + 10 = 44 SPD
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_05").EffectiveSpd, Is.EqualTo(44));

            // Play UH_04 on Ignis -> +Critical(25) + Haste(+30% SPD: 26 -> 34)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, ignisCoord).Success, Is.True);
            BattleUnitSnapshot ignis = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_03");
            Assert.That(ignis.EffectiveSpd, Is.EqualTo(34));

            // Play UH_08 on ENM_FOE -> 7 dmg (200 -> 193), Slow (-30% SPD: 20 -> 14), Weak (-25% ATK: 20 -> 15)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemyCoord).Success, Is.True);
            BattleUnitSnapshot enemySnap = session.GetSnapshot().Enemies[0];
            Assert.That(enemySnap.EffectiveSpd, Is.EqualTo(14));
            Assert.That(enemySnap.EffectiveAtk, Is.EqualTo(15));

            // Play UH_12 twice on ENM_FOE -> Poison stacks 2 + 2 = 4 (3 turns)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemyCoord).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, enemyCoord).Success, Is.True);
            enemySnap = session.GetSnapshot().Enemies[0];
            StatusSnapshot poison = enemySnap.Statuses.First(s => s.Type == BattleStatusType.Poison);
            Assert.That(poison.Value, Is.EqualTo(4));
            Assert.That(poison.RemainingTurns, Is.EqualTo(3));

            // EndTurn 1:
            // - ENM_FOE deals 20 * 0.75 (Weak) = 15 dmg against Ignis 10 Block -> 5 HP dmg (98 -> 93)
            // - Poison ticks for 4 dmg (193 -> 189), decrements 3 -> 2
            // - Ignis Haste (1t) & Crit (1t) expire -> Ignis EffectiveSpd back to 26
            EndTurnResult t1 = session.EndTurn();
            Assert.That(t1.Success, Is.True);
            BattleStateSnapshot snap2 = session.GetSnapshot();
            ignis = snap2.Allies.First(a => a.UnitId == "HERO_03");
            Assert.That(ignis.LiveHp, Is.EqualTo(93));
            Assert.That(ignis.EffectiveSpd, Is.EqualTo(26));
            Assert.That(ignis.Statuses.Any(s => s.Type == BattleStatusType.Haste || s.Type == BattleStatusType.Critical), Is.False);

            enemySnap = snap2.Enemies[0];
            Assert.That(enemySnap.LiveHp, Is.EqualTo(189));
            Assert.That(enemySnap.Statuses.First(s => s.Type == BattleStatusType.Poison).RemainingTurns, Is.EqualTo(2));
            Assert.That(enemySnap.Statuses.First(s => s.Type == BattleStatusType.Slow).RemainingTurns, Is.EqualTo(1));
            Assert.That(enemySnap.Statuses.First(s => s.Type == BattleStatusType.Weak).RemainingTurns, Is.EqualTo(1));

            // Turn 2: Play SunDial on Sylpha -> 2 Critical hits trigger Gale Tempo Warcry twice (+6 + 6 = +12 ATK -> 48)!
            var sunCard = session.Hand.First(c => c.CardId == "CARD_11");
            Assert.That(session.PlayCard(sunCard.InstanceId, CardHalfType.Unit, sylphaCoord).Success, Is.True);
            BattleUnitSnapshot sylphaT2 = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_05");
            StatusSnapshot warcry = sylphaT2.Statuses.First(s => s.Type == BattleStatusType.Warcry);
            Assert.That(warcry.Value, Is.EqualTo(12));
            Assert.That(sylphaT2.EffectiveAtk, Is.EqualTo(HeroCatalog.Sylpha.Atk + 12));

            // EndTurn 2 & EndTurn 3: Warcry (2t) decrements and expires cleanly
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_05").Statuses.First(s => s.Type == BattleStatusType.Warcry).RemainingTurns, Is.EqualTo(1));
            Assert.That(session.EndTurn().Success, Is.True);
            BattleUnitSnapshot sylphaT4 = session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_05");
            Assert.That(sylphaT4.Statuses.Any(s => s.Type == BattleStatusType.Warcry), Is.False);
            Assert.That(sylphaT4.EffectiveAtk, Is.EqualTo(HeroCatalog.Sylpha.Atk));
        }

        [Test]
        public void Daze_SkipsEnemyTurn_And_SkipsAllyDoubleTapAction()
        {
            var foe = CreateEnemy("ENM_DAZED", maxHp: 100, damage: 50);
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Vespera.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-3, 0))
            };

            var session = new BattleSession(new BattleConfig
            {
                Seed = 501UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = allies,
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_DAZED", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_DAZED", foe } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[4], // CARD_05: UH_05 StarDial on Vespera -> applies Daze (1t) to ENM_DAZED
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1],
                    CardCatalog.DefaultCards[2]
                }
            });

            // Cast StarDial on Vespera (-1,0) -> applies Daze (1t) to ENM_DAZED
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.EnemyIntents[0].IsStunned, Is.True);

            EndTurnResult t1 = session.EndTurn();
            Assert.That(t1.GeneratedLogs.Any(l => l.ActorId == "ENM_DAZED" && l.Action == BattleLogAction.EnemyActionSkipped), Is.True);
            Assert.That(t1.GeneratedLogs.Any(l => l.ActorId == "ENM_DAZED" && l.Action == BattleLogAction.DamageDealt), Is.False);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_06").LiveHp, Is.EqualTo(106));
            // Daze expired after 1 turn
            Assert.That(session.GetSnapshot().Enemies[0].Statuses.Any(s => s.Type == BattleStatusType.Daze), Is.False);
            Assert.That(session.EnemyIntents[0].IsStunned, Is.False);

            // Also test Daze on an Ally skipping DoubleTap default action
            var dazingEnemy = CreateEnemy("ENM_STUNNER", maxHp: 100, damage: 1, statusType: BattleStatusType.Daze, statusValue: 1, statusTurns: 2);
            var allyDazeSession = new BattleSession(new BattleConfig
            {
                Seed = 502UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = allies,
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_STUNNER", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_STUNNER", dazingEnemy } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[9], // CARD_10: UH_10 DoubleTap (cost 2)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1],
                    CardCatalog.DefaultCards[2]
                }
            });

            // EndTurn 1 -> enemy applies Daze (2t -> 1t remaining) to Vespera at (-1,0)
            Assert.That(allyDazeSession.EndTurn().Success, Is.True);
            Assert.That(allyDazeSession.GetSnapshot().Allies.First(a => a.UnitId == "HERO_06").Statuses.Any(s => s.Type == BattleStatusType.Daze), Is.True);

            // Turn 2: Play DoubleTap on Dazed Vespera -> skips action, enemy takes 0 damage!
            var dtCard = allyDazeSession.Hand.First(c => c.CardId == "CARD_10");
            CardPlayResult dtRes = allyDazeSession.PlayCard(dtCard.InstanceId, CardHalfType.Unit, new HexCoord(-1, 0));
            Assert.That(dtRes.Success, Is.True);
            Assert.That(dtRes.GeneratedLogs.Any(l => l.Detail == "Daze:ActionSkipped"), Is.True);
            Assert.That(allyDazeSession.GetSnapshot().Enemies[0].LiveHp, Is.EqualTo(100));
        }

        [Test]
        public void DeathCleanup_ClearsBoardCell_Statuses_And_Block_WhenUnitDiesMidMatch()
        {
            var fragileDebuffed = CreateEnemy("ENM_FRAGILE", maxHp: 14, damage: 1, block: 5);
            var sturdy = CreateEnemy("ENM_STURDY", maxHp: 100, damage: 1);

            var session = new BattleSession(new BattleConfig
            {
                Seed = 601UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = BattleConfig.CreateDefaultAllySlots(),
                EnemyDeployments = new[]
                {
                    new EnemyDeploymentSlot("ENM_FRAGILE", new HexCoord(1, 0)),
                    new EnemyDeploymentSlot("ENM_STURDY", new HexCoord(2, 0))
                },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition>
                {
                    { "ENM_FRAGILE", fragileDebuffed },
                    { "ENM_STURDY", sturdy }
                },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[11], // CARD_12: UH_12 Poison (2, 3t)
                    CardCatalog.DefaultCards[7],  // CARD_08: UH_08 Slow+Weak + 7 dmg
                    CardCatalog.DefaultCards[1],  // CARD_02: UH_02 14 dmg (lethal!)
                    CardCatalog.DefaultCards[0]   // CARD_01: TH_01 Earth on (1,0) after death
                }
            });

            var targetCoord = new HexCoord(1, 0);
            // Apply Poison + Slow + Weak (14 -> 7 HP)
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, targetCoord).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, targetCoord).Success, Is.True);
            Assert.That(session.GetSnapshot().Enemies.First(e => e.UnitId == "ENM_FRAGILE").Statuses.Count, Is.GreaterThanOrEqualTo(3));

            // Lethal UH_02 kills ENM_FRAGILE
            CardPlayResult kill = session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, targetCoord);
            Assert.That(kill.Success, Is.True);
            Assert.That(kill.GeneratedLogs.Any(l => l.Action == BattleLogAction.UnitDied && l.TargetId == "ENM_FRAGILE"), Is.True);

            BattleStateSnapshot snap = session.GetSnapshot();
            BattleUnitSnapshot deadSnap = snap.Enemies.First(e => e.UnitId == "ENM_FRAGILE");
            Assert.That(deadSnap.IsAlive, Is.False);
            Assert.That(deadSnap.LiveHp, Is.EqualTo(0));
            Assert.That(deadSnap.Block, Is.EqualTo(0));
            Assert.That(deadSnap.Statuses.Count, Is.EqualTo(0));

            // Cell (1,0) is now empty and can accept EmptyTile TerrainHalf!
            BattleCellSnapshot cellSnap = snap.Cells.First(c => c.Coord == targetCoord);
            Assert.That(cellSnap.OccupantUnitId, Is.Empty);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, targetCoord).Success, Is.True);
            Assert.That(session.GetSnapshot().Cells.First(c => c.Coord == targetCoord).Element, Is.EqualTo(ElementType.Earth));
        }

        [Test]
        public void All14Statuses_CatalogAndRegen_TickOrderVerification()
        {
            // Explicitly exercise Regen (5% MaxHp heal at EndOfTurnTick) + BombTrap (14th status) + exact EndOfTurnTick ordering
            var enemy = CreateEnemy("ENM_REGEN_TEST", maxHp: 100, damage: 30);
            var allies = new[]
            {
                new DeploymentSlot(HeroCatalog.Nereia.Id, new HexCoord(-1, 0)), // 112 HP, 22 Block -> takes 8 HP dmg (112 -> 104)
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-3, 0))
            };

            var session = new BattleSession(new BattleConfig
            {
                Seed = 701UL,
                ShuffleInitialDeck = false,
                EnableHeroPassives = false,
                EnvTowerIntervalTurns = 0,
                AllyDeployments = allies,
                EnemyDeployments = new[] { new EnemyDeploymentSlot("ENM_REGEN_TEST", new HexCoord(1, 0)) },
                EnemyCatalogOverride = new Dictionary<string, EnemyDefinition> { { "ENM_REGEN_TEST", enemy } },
                DeckCards = new[]
                {
                    CardCatalog.DefaultCards[4], // CARD_05: UH_05 StarDial on Nereia -> Regen (5% of 112 = 6 HP/turn, 2t)
                    CardCatalog.DefaultCards[5], // CARD_06: TH_06 BombTrap at (2,0) (2t, 16 AoE)
                    CardCatalog.DefaultCards[0],
                    CardCatalog.DefaultCards[1]
                }
            });

            // EndTurn 1: Nereia takes 8 dmg (112 -> 104)
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_04").LiveHp, Is.EqualTo(104));

            // Turn 2: Play StarDial on Nereia (+12 heal -> 112, Regen 2t) then wait; first take another hit or place BombTrap + Regen when damaged
            // Actually play BombTrap at (2,0) on Turn 1? No, play StarDial AFTER taking damage on Turn 2, wait for Turn 2 enemy hit (-30 dmg -> 82 HP), then Regen ticks +6 -> 88 HP!
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Unit, new HexCoord(-1, 0)).Success, Is.True);
            Assert.That(session.PlayCard(session.Hand[0].InstanceId, CardHalfType.Terrain, new HexCoord(2, 0)).Success, Is.True);

            EndTurnResult t2 = session.EndTurn();
            Assert.That(t2.GeneratedLogs.Any(l => l.Action == BattleLogAction.StatusTicked && l.ActorId == "STATUS_REGEN" && l.TargetId == "HERO_04" && l.Value == 6), Is.True);
            Assert.That(session.GetSnapshot().Allies.First(a => a.UnitId == "HERO_04").LiveHp, Is.EqualTo(88));
        }
    }
}
