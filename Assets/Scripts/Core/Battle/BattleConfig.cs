using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Configuration for initializing a deterministic BattleSession (Quick Match 3v3 or custom test setup).
    /// </summary>
    public sealed class BattleConfig
    {
        public const int DefaultEnergyPerTurn = 3;
        public const int DefaultCardsDrawnPerTurn = 4;
        public const int DefaultMaxHandSize = 4;
        public const int DefaultEnvTowerIntervalTurns = 2;
        public const int DefaultEnvTowerTargetCount = 2;
        public const int DefaultMaxTurns = 20;

        public ulong Seed { get; set; } = 20261220UL;
        public int EnergyPerTurn { get; set; } = DefaultEnergyPerTurn;
        public int CardsDrawnPerTurn { get; set; } = DefaultCardsDrawnPerTurn;
        public int MaxHandSize { get; set; } = DefaultMaxHandSize;
        public int EnvTowerIntervalTurns { get; set; } = DefaultEnvTowerIntervalTurns;
        public int EnvTowerTargetCount { get; set; } = DefaultEnvTowerTargetCount;
        public int MaxTurns { get; set; } = DefaultMaxTurns;
        public bool EnableHeroPassives { get; set; } = true;
        public bool ShuffleInitialDeck { get; set; } = true;

        public HexBoard InitialBoard { get; set; }
        public IReadOnlyList<DeploymentSlot> AllyDeployments { get; set; }
        public IReadOnlyList<EnemyDeploymentSlot> EnemyDeployments { get; set; }
        public IReadOnlyList<DualPurposeCardDefinition> DeckCards { get; set; }
        public IReadOnlyDictionary<string, HeroDefinition> HeroCatalogOverride { get; set; }
        public IReadOnlyDictionary<string, EnemyDefinition> EnemyCatalogOverride { get; set; }
        public IReadOnlyList<HexCoord> ExcludedTowerCoords { get; set; }
        public IReadOnlyList<string> ActivePowerIds { get; set; }
        public IReadOnlyDictionary<string, int> InitialAllyHpOverrides { get; set; }

        /// <summary>
        /// Creates a standard Quick Match 3v3 configuration aligned with DEMO-01:
        /// 3 Ally Heroes (Aurelia, Ignis, Sylpha by default) vs 3 Enemies (Golem, Dark Knight, Wisp)
        /// and the 12 default Dual-Purpose Cards.
        /// </summary>
        public static BattleConfig CreateQuickMatch(
            ulong seed = 20261220UL,
            IReadOnlyList<DeploymentSlot> customAllyDeployments = null,
            IReadOnlyList<EnemyDeploymentSlot> customEnemyDeployments = null,
            IReadOnlyList<DualPurposeCardDefinition> customDeck = null)
        {
            return new BattleConfig
            {
                Seed = seed,
                AllyDeployments = customAllyDeployments ?? CreateDefaultAllySlots(),
                EnemyDeployments = customEnemyDeployments ?? EnemyCatalog.CreateQuickMatchSlots(),
                DeckCards = customDeck ?? CardCatalog.DefaultCards
            };
        }

        public static DeploymentSlot[] CreateDefaultAllySlots()
        {
            return new[]
            {
                new DeploymentSlot(HeroCatalog.Aurelia.Id, new HexCoord(-1, 0)),
                new DeploymentSlot(HeroCatalog.Ignis.Id, new HexCoord(-2, -1)),
                new DeploymentSlot(HeroCatalog.Sylpha.Id, new HexCoord(-3, 0))
            };
        }
    }
}
