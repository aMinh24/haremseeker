using System;
using System.Collections.Generic;

namespace Game.Core.Run
{
    /// <summary>
    /// Built-in encounter definitions for the 5-node Mini-Roguelike Run (Node 1 Combat, Node 4 Elite, Node 5 Boss + ENV_TOWER).
    /// </summary>
    public static class RunEncounterCatalog
    {
        public static readonly EnemyDefinition EliteVenomHexer = new EnemyDefinition(
            id: "ENM_ELITE_HEXER",
            name: "Blight Hexer",
            role: "Elite",
            element: ElementType.Fire,
            stars: 3,
            maxHp: 96,
            atk: 14,
            spd: 24,
            startingBlock: 10,
            isBoss: false,
            intentPattern: new[]
            {
                new EnemyIntentStep(
                    EnemyIntentKind.AttackAndDebuff,
                    damage: 12,
                    statusType: BattleStatusType.Poison,
                    statusValue: 4,
                    statusTurns: 2,
                    isAoe: false),
                new EnemyIntentStep(EnemyIntentKind.AttackAndBlock, damage: 14, block: 12),
                new EnemyIntentStep(
                    EnemyIntentKind.AttackAndDebuff,
                    damage: 10,
                    block: 8,
                    statusType: BattleStatusType.Weak,
                    statusValue: 25,
                    statusTurns: 2)
            });

        public static readonly EnemyDefinition TowerOverlordBoss = new EnemyDefinition(
            id: "ENM_BOSS_OVERLORD",
            name: "Spire Overlord",
            role: "Boss",
            element: ElementType.Fire,
            stars: 3,
            maxHp: 145,
            atk: 17,
            spd: 25,
            startingBlock: 16,
            isBoss: true,
            intentPattern: new[]
            {
                new EnemyIntentStep(EnemyIntentKind.AttackAndBlock, damage: 16, block: 12),
                new EnemyIntentStep(
                    EnemyIntentKind.AttackAndDebuff,
                    damage: 14,
                    statusType: BattleStatusType.Poison,
                    statusValue: 4,
                    statusTurns: 2,
                    isAoe: true),
                new EnemyIntentStep(EnemyIntentKind.Attack, damage: 22)
            });

        private static readonly IReadOnlyDictionary<string, EnemyDefinition> _runEnemyCatalog = BuildEnemyCatalog();

        public static IReadOnlyDictionary<string, EnemyDefinition> RunEnemyCatalog => _runEnemyCatalog;

        public static RunEncounterDefinition CreateEncounterForNode(
            int nodeIndex,
            RunNodeType nodeType,
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalogOverride = null)
        {
            IReadOnlyDictionary<string, EnemyDefinition> catalog = enemyCatalogOverride ?? _runEnemyCatalog;

            switch (nodeType)
            {
                case RunNodeType.Combat:
                    return new RunEncounterDefinition(
                        nodeIndex: nodeIndex,
                        nodeType: nodeType,
                        encounterId: "ENC_RUN_01_COMBAT",
                        title: "Outskirt Skirmish",
                        isElite: false,
                        isBoss: false,
                        envTowerEnabled: true,
                        envTowerIntervalTurns: BattleConfig.DefaultEnvTowerIntervalTurns,
                        enemyDeployments: new[]
                        {
                            new EnemyDeploymentSlot(EnemyCatalog.Wisp.Id, new HexCoord(1, 0)),
                            new EnemyDeploymentSlot(EnemyCatalog.Golem.Id, new HexCoord(2, 0))
                        },
                        enemyCatalog: catalog);

                case RunNodeType.EliteCombat:
                    return new RunEncounterDefinition(
                        nodeIndex: nodeIndex,
                        nodeType: nodeType,
                        encounterId: "ENC_RUN_04_ELITE",
                        title: "Blight Vanguard",
                        isElite: true,
                        isBoss: false,
                        envTowerEnabled: true,
                        envTowerIntervalTurns: BattleConfig.DefaultEnvTowerIntervalTurns,
                        enemyDeployments: new[]
                        {
                            new EnemyDeploymentSlot(EnemyCatalog.Golem.Id, new HexCoord(1, 0)),
                            new EnemyDeploymentSlot(EliteVenomHexer.Id, new HexCoord(2, 0)),
                            new EnemyDeploymentSlot(EnemyCatalog.Wisp.Id, new HexCoord(3, -1))
                        },
                        enemyCatalog: catalog);

                case RunNodeType.BossCombat:
                    return new RunEncounterDefinition(
                        nodeIndex: nodeIndex,
                        nodeType: nodeType,
                        encounterId: "ENC_RUN_05_BOSS",
                        title: "Spire Overlord & ENV_TOWER",
                        isElite: false,
                        isBoss: true,
                        envTowerEnabled: true,
                        envTowerIntervalTurns: 1,
                        enemyDeployments: new[]
                        {
                            new EnemyDeploymentSlot(EnemyCatalog.Golem.Id, new HexCoord(1, 0)),
                            new EnemyDeploymentSlot(TowerOverlordBoss.Id, new HexCoord(2, 0)),
                            new EnemyDeploymentSlot(EnemyCatalog.Wisp.Id, new HexCoord(3, -1))
                        },
                        enemyCatalog: catalog);

                default:
                    return null;
            }
        }

        private static Dictionary<string, EnemyDefinition> BuildEnemyCatalog()
        {
            var dict = new Dictionary<string, EnemyDefinition>(StringComparer.Ordinal);
            foreach (EnemyDefinition enemy in EnemyCatalog.All)
            {
                dict[enemy.Id] = enemy;
            }
            dict[EliteVenomHexer.Id] = EliteVenomHexer;
            dict[TowerOverlordBoss.Id] = TowerOverlordBoss;
            return dict;
        }
    }
}
