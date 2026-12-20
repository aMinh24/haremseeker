using System;
using System.Collections.Generic;

namespace Game.Core.Run
{
    /// <summary>
    /// Configuration used to start a deterministic 5-node Mini-Roguelike Run.
    /// </summary>
    public sealed class RunConfig
    {
        public const ulong DefaultSeed = 20261220UL;
        public const int DefaultMinDeckSize = 5;
        public const int DefaultCampHealPercent = 30;

        public ulong Seed { get; set; } = DefaultSeed;
        public int MinDeckSize { get; set; } = DefaultMinDeckSize;
        public int CampHealPercent { get; set; } = DefaultCampHealPercent;
        public IReadOnlyList<DeploymentSlot> SquadSlots { get; set; }
        public IReadOnlyList<DualPurposeCardDefinition> InitialDeckCards { get; set; }
        public IReadOnlyDictionary<string, HeroDefinition> HeroCatalogOverride { get; set; }
        public IReadOnlyDictionary<string, EnemyDefinition> EnemyCatalogOverride { get; set; }

        public static RunConfig CreateDefault(ulong seed = DefaultSeed)
        {
            return new RunConfig
            {
                Seed = seed,
                SquadSlots = BattleConfig.CreateDefaultAllySlots(),
                InitialDeckCards = CardCatalog.DefaultCards
            };
        }

        public static RunConfig CreateWithHeroes(
            ulong seed,
            string heroId1,
            string heroId2,
            string heroId3)
        {
            return new RunConfig
            {
                Seed = seed,
                SquadSlots = new[]
                {
                    new DeploymentSlot(heroId1, new HexCoord(-1, 0)),
                    new DeploymentSlot(heroId2, new HexCoord(-2, -1)),
                    new DeploymentSlot(heroId3, new HexCoord(-3, 0))
                },
                InitialDeckCards = CardCatalog.DefaultCards
            };
        }
    }

    /// <summary>
    /// Immutable snapshot of a squad hero's persistent HP and metadata across nodes.
    /// </summary>
    public sealed class RunHeroSnapshot
    {
        public string HeroId { get; }
        public string Name { get; }
        public string Role { get; }
        public ElementType Element { get; }
        public int MaxHp { get; }
        public int CurrentHp { get; }
        public bool IsAlive => CurrentHp > 0;
        public HexCoord DeploymentCoord { get; }
        public HeroDefinition Definition { get; }

        public RunHeroSnapshot(
            HeroDefinition definition,
            int currentHp,
            HexCoord deploymentCoord)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            HeroId = definition.Id;
            Name = definition.Name;
            Role = definition.Role;
            Element = definition.Element;
            MaxHp = Math.Max(1, definition.MaxHp);
            CurrentHp = Math.Max(0, Math.Min(MaxHp, currentHp));
            DeploymentCoord = deploymentCoord;
        }
    }

    /// <summary>
    /// Immutable snapshot of a uniquely tracked Dual-Purpose Card instance in the run deck.
    /// </summary>
    public sealed class RunCardSnapshot
    {
        public string InstanceId { get; }
        public string CardId { get; }
        public string Title { get; }
        public int Stars { get; }
        public int EnergyCost { get; }
        public bool IsDefaultPair { get; }
        public DualPurposeCardDefinition Definition { get; }

        public RunCardSnapshot(string instanceId, DualPurposeCardDefinition definition)
        {
            InstanceId = instanceId ?? throw new ArgumentNullException(nameof(instanceId));
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            CardId = definition.CardId;
            Title = definition.Title;
            Stars = definition.Stars;
            EnergyCost = definition.EnergyCost;
            IsDefaultPair = definition.IsDefaultPair;
        }
    }

    /// <summary>
    /// Pure-C# encounter descriptor for a combat node (Node 1 Combat, Node 4 Elite, Node 5 Boss).
    /// </summary>
    public sealed class RunEncounterDefinition
    {
        public int NodeIndex { get; }
        public RunNodeType NodeType { get; }
        public string EncounterId { get; }
        public string Title { get; }
        public bool IsElite { get; }
        public bool IsBoss { get; }
        public bool EnvTowerEnabled { get; }
        public int EnvTowerIntervalTurns { get; }
        public IReadOnlyList<EnemyDeploymentSlot> EnemyDeployments { get; }
        public IReadOnlyDictionary<string, EnemyDefinition> EnemyCatalog { get; }

        public RunEncounterDefinition(
            int nodeIndex,
            RunNodeType nodeType,
            string encounterId,
            string title,
            bool isElite,
            bool isBoss,
            bool envTowerEnabled,
            int envTowerIntervalTurns,
            IReadOnlyList<EnemyDeploymentSlot> enemyDeployments,
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalog)
        {
            NodeIndex = nodeIndex;
            NodeType = nodeType;
            EncounterId = encounterId ?? throw new ArgumentNullException(nameof(encounterId));
            Title = title ?? string.Empty;
            IsElite = isElite;
            IsBoss = isBoss;
            EnvTowerEnabled = envTowerEnabled;
            EnvTowerIntervalTurns = Math.Max(1, envTowerIntervalTurns);
            EnemyDeployments = enemyDeployments ?? throw new ArgumentNullException(nameof(enemyDeployments));
            EnemyCatalog = enemyCatalog ?? throw new ArgumentNullException(nameof(enemyCatalog));
        }

        /// <summary>
        /// Builds a decoupled <see cref="BattleConfig"/> using the run's current squad and deck.
        /// </summary>
        public BattleConfig CreateBattleConfig(
            ulong battleSeed,
            IReadOnlyList<DeploymentSlot> squadSlots,
            IReadOnlyList<DualPurposeCardDefinition> deckCards,
            IReadOnlyDictionary<string, HeroDefinition> heroCatalogOverride = null)
        {
            return new BattleConfig
            {
                Seed = battleSeed,
                AllyDeployments = squadSlots,
                EnemyDeployments = EnemyDeployments,
                DeckCards = deckCards,
                HeroCatalogOverride = heroCatalogOverride,
                EnemyCatalogOverride = EnemyCatalog,
                EnvTowerIntervalTurns = EnvTowerEnabled ? EnvTowerIntervalTurns : int.MaxValue
            };
        }
    }

    /// <summary>
    /// Post-battle HP outcome for a single squad hero reported back to the run controller.
    /// </summary>
    public readonly struct RunHeroBattleOutcome
    {
        public string HeroId { get; }
        public int RemainingHp { get; }

        public RunHeroBattleOutcome(string heroId, int remainingHp)
        {
            HeroId = heroId ?? string.Empty;
            RemainingHp = remainingHp;
        }
    }

    /// <summary>
    /// Pure-C# battle result DTO submitted after completing a combat node.
    /// Decoupled from Unity and <see cref="IBattleSession"/> internals.
    /// </summary>
    public sealed class RunBattleResult
    {
        public bool Victory { get; }
        public IReadOnlyList<RunHeroBattleOutcome> HeroOutcomes { get; }
        public int TurnsTaken { get; }
        public int TotalDamageDealt { get; }
        public int TotalHealingDone { get; }

        public RunBattleResult(
            bool victory,
            IReadOnlyList<RunHeroBattleOutcome> heroOutcomes = null,
            int turnsTaken = 1,
            int totalDamageDealt = 0,
            int totalHealingDone = 0)
        {
            Victory = victory;
            HeroOutcomes = heroOutcomes ?? Array.Empty<RunHeroBattleOutcome>();
            TurnsTaken = turnsTaken;
            TotalDamageDealt = totalDamageDealt;
            TotalHealingDone = totalHealingDone;
        }
    }

    /// <summary>
    /// Single selectable option inside a 3-choice reward offer.
    /// </summary>
    public sealed class RunRewardOption
    {
        public int ChoiceIndex { get; }
        public RunRewardOptionKind Kind { get; }
        public DualPurposeCardDefinition Card { get; }
        public PowerDefinition Power { get; }

        private RunRewardOption(
            int choiceIndex,
            RunRewardOptionKind kind,
            DualPurposeCardDefinition card,
            PowerDefinition power)
        {
            ChoiceIndex = choiceIndex;
            Kind = kind;
            Card = card;
            Power = power;
        }

        public static RunRewardOption ForCard(int choiceIndex, DualPurposeCardDefinition card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            return new RunRewardOption(choiceIndex, RunRewardOptionKind.Card, card, null);
        }

        public static RunRewardOption ForPower(int choiceIndex, PowerDefinition power)
        {
            if (power == null) throw new ArgumentNullException(nameof(power));
            return new RunRewardOption(choiceIndex, RunRewardOptionKind.Power, null, power);
        }
    }

    /// <summary>
    /// Pending decision blocking run progression until resolved or skipped.
    /// </summary>
    public sealed class RunPendingChoice
    {
        public int NodeIndex { get; }
        public RunChoiceKind Kind { get; }
        public IReadOnlyList<RunRewardOption> Options { get; }
        public bool CanSkip { get; }
        public int CampHealPercent { get; }
        public int CampMinDeckSize { get; }

        public RunPendingChoice(
            int nodeIndex,
            RunChoiceKind kind,
            IReadOnlyList<RunRewardOption> options,
            bool canSkip = true,
            int campHealPercent = RunConfig.DefaultCampHealPercent,
            int campMinDeckSize = RunConfig.DefaultMinDeckSize)
        {
            NodeIndex = nodeIndex;
            Kind = kind;
            Options = options ?? Array.Empty<RunRewardOption>();
            CanSkip = canSkip;
            CampHealPercent = campHealPercent;
            CampMinDeckSize = campMinDeckSize;
        }
    }

    /// <summary>
    /// Immutable snapshot of one node in the 5-node Mini-Roguelike Run route.
    /// </summary>
    public sealed class RunNodeSnapshot
    {
        public int NodeIndex { get; }
        public RunNodeType NodeType { get; }
        public RunNodeStatus Status { get; }
        public RunEncounterDefinition Encounter { get; }
        public bool ClearedBySkip { get; }

        public RunNodeSnapshot(
            int nodeIndex,
            RunNodeType nodeType,
            RunNodeStatus status,
            RunEncounterDefinition encounter,
            bool clearedBySkip)
        {
            NodeIndex = nodeIndex;
            NodeType = nodeType;
            Status = status;
            Encounter = encounter;
            ClearedBySkip = clearedBySkip;
        }
    }

    /// <summary>
    /// Final run statistics produced when the run ends in Victory, Defeat, or Abandoned.
    /// </summary>
    public sealed class RunSummary
    {
        public ulong Seed { get; }
        public RunStatus FinalStatus { get; }
        public int NodesCleared { get; }
        public int TotalNodes { get; }
        public int BattlesWon { get; }
        public int CardsAdded { get; }
        public int CardsRemoved { get; }
        public int RewardsSkipped { get; }
        public CampActionKind CampAction { get; }
        public int CampTotalHpHealed { get; }
        public int TotalTurns { get; }
        public int TotalDamageDealt { get; }
        public int TotalHealingDone { get; }
        public IReadOnlyList<string> AcquiredPowerIds { get; }
        public int SurvivingHeroCount { get; }
        public int TotalSurvivingHp { get; }
        public int TotalMaxHp { get; }
        public int FinalDeckCount { get; }

        public RunSummary(
            ulong seed,
            RunStatus finalStatus,
            int nodesCleared,
            int totalNodes,
            int battlesWon,
            int cardsAdded,
            int cardsRemoved,
            int rewardsSkipped,
            CampActionKind campAction,
            int campTotalHpHealed,
            int totalTurns,
            int totalDamageDealt,
            int totalHealingDone,
            IReadOnlyList<string> acquiredPowerIds,
            int survivingHeroCount,
            int totalSurvivingHp,
            int totalMaxHp,
            int finalDeckCount)
        {
            Seed = seed;
            FinalStatus = finalStatus;
            NodesCleared = nodesCleared;
            TotalNodes = totalNodes;
            BattlesWon = battlesWon;
            CardsAdded = cardsAdded;
            CardsRemoved = cardsRemoved;
            RewardsSkipped = rewardsSkipped;
            CampAction = campAction;
            CampTotalHpHealed = campTotalHpHealed;
            TotalTurns = totalTurns;
            TotalDamageDealt = totalDamageDealt;
            TotalHealingDone = totalHealingDone;
            AcquiredPowerIds = acquiredPowerIds ?? Array.Empty<string>();
            SurvivingHeroCount = survivingHeroCount;
            TotalSurvivingHp = totalSurvivingHp;
            TotalMaxHp = totalMaxHp;
            FinalDeckCount = finalDeckCount;
        }
    }

    /// <summary>
    /// Full immutable snapshot of the run controller state for UI binding, replay verification, and hashing.
    /// </summary>
    public sealed class RunStateSnapshot
    {
        public ulong Seed { get; }
        public RunStatus Status { get; }
        public int ActiveNodeIndex { get; }
        public int NextAvailableNodeIndex { get; }
        public int NodesCleared { get; }
        public int BattlesWon { get; }
        public int CardsAdded { get; }
        public int CardsRemoved { get; }
        public int RewardsSkipped { get; }
        public CampActionKind CampAction { get; }
        public IReadOnlyList<RunNodeSnapshot> Nodes { get; }
        public IReadOnlyList<RunHeroSnapshot> Squad { get; }
        public IReadOnlyList<RunCardSnapshot> Deck { get; }
        public IReadOnlyList<PowerDefinition> AcquiredPowers { get; }
        public RunPendingChoice PendingChoice { get; }
        public RunSummary Summary { get; }

        public RunStateSnapshot(
            ulong seed,
            RunStatus status,
            int activeNodeIndex,
            int nextAvailableNodeIndex,
            int nodesCleared,
            int battlesWon,
            int cardsAdded,
            int cardsRemoved,
            int rewardsSkipped,
            CampActionKind campAction,
            IReadOnlyList<RunNodeSnapshot> nodes,
            IReadOnlyList<RunHeroSnapshot> squad,
            IReadOnlyList<RunCardSnapshot> deck,
            IReadOnlyList<PowerDefinition> acquiredPowers,
            RunPendingChoice pendingChoice,
            RunSummary summary)
        {
            Seed = seed;
            Status = status;
            ActiveNodeIndex = activeNodeIndex;
            NextAvailableNodeIndex = nextAvailableNodeIndex;
            NodesCleared = nodesCleared;
            BattlesWon = battlesWon;
            CardsAdded = cardsAdded;
            CardsRemoved = cardsRemoved;
            RewardsSkipped = rewardsSkipped;
            CampAction = campAction;
            Nodes = nodes;
            Squad = squad;
            Deck = deck;
            AcquiredPowers = acquiredPowers;
            PendingChoice = pendingChoice;
            Summary = summary;
        }
    }

    /// <summary>
    /// Result returned by every state-mutating method on <see cref="IRunController"/>.
    /// </summary>
    public sealed class RunActionResult
    {
        public bool Success { get; }
        public RunFailureReason FailureReason { get; }
        public string Message { get; }
        public RunStatus StatusAfter { get; }
        public RunEncounterDefinition EnteredEncounter { get; }
        public RunPendingChoice PendingChoice { get; }
        public RunSummary Summary { get; }

        private RunActionResult(
            bool success,
            RunFailureReason failureReason,
            string message,
            RunStatus statusAfter,
            RunEncounterDefinition enteredEncounter,
            RunPendingChoice pendingChoice,
            RunSummary summary)
        {
            Success = success;
            FailureReason = failureReason;
            Message = message ?? string.Empty;
            StatusAfter = statusAfter;
            EnteredEncounter = enteredEncounter;
            PendingChoice = pendingChoice;
            Summary = summary;
        }

        public static RunActionResult Ok(
            RunStatus statusAfter,
            RunEncounterDefinition enteredEncounter = null,
            RunPendingChoice pendingChoice = null,
            RunSummary summary = null)
        {
            return new RunActionResult(
                true,
                RunFailureReason.None,
                string.Empty,
                statusAfter,
                enteredEncounter,
                pendingChoice,
                summary);
        }

        public static RunActionResult Fail(
            RunFailureReason reason,
            string message,
            RunStatus currentStatus)
        {
            return new RunActionResult(
                false,
                reason,
                message,
                currentStatus,
                null,
                null,
                null);
        }
    }

    /// <summary>
    /// Deterministic FNV-1a 64-bit state hasher over <see cref="RunStateSnapshot"/>
    /// for replayability and determinism parity verification.
    /// </summary>
    public static class RunStateHasher
    {
        private const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        public static ulong ComputeHash(RunStateSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            ulong hash = FnvOffsetBasis;
            hash = MixUInt64(hash, snapshot.Seed);
            hash = MixInt32(hash, (int)snapshot.Status);
            hash = MixInt32(hash, snapshot.ActiveNodeIndex);
            hash = MixInt32(hash, snapshot.NextAvailableNodeIndex);
            hash = MixInt32(hash, snapshot.NodesCleared);
            hash = MixInt32(hash, snapshot.BattlesWon);
            hash = MixInt32(hash, snapshot.CardsAdded);
            hash = MixInt32(hash, snapshot.CardsRemoved);
            hash = MixInt32(hash, snapshot.RewardsSkipped);
            hash = MixInt32(hash, (int)snapshot.CampAction);

            if (snapshot.Nodes != null)
            {
                hash = MixInt32(hash, snapshot.Nodes.Count);
                for (int i = 0; i < snapshot.Nodes.Count; i++)
                {
                    RunNodeSnapshot node = snapshot.Nodes[i];
                    hash = MixInt32(hash, node.NodeIndex);
                    hash = MixInt32(hash, (int)node.NodeType);
                    hash = MixInt32(hash, (int)node.Status);
                    hash = MixBool(hash, node.ClearedBySkip);
                    hash = MixString(hash, node.Encounter != null ? node.Encounter.EncounterId : string.Empty);
                }
            }

            if (snapshot.Squad != null)
            {
                hash = MixInt32(hash, snapshot.Squad.Count);
                for (int i = 0; i < snapshot.Squad.Count; i++)
                {
                    RunHeroSnapshot hero = snapshot.Squad[i];
                    hash = MixString(hash, hero.HeroId);
                    hash = MixInt32(hash, hero.MaxHp);
                    hash = MixInt32(hash, hero.CurrentHp);
                    hash = MixInt32(hash, hero.DeploymentCoord.X);
                    hash = MixInt32(hash, hero.DeploymentCoord.Y);
                }
            }

            if (snapshot.Deck != null)
            {
                hash = MixInt32(hash, snapshot.Deck.Count);
                for (int i = 0; i < snapshot.Deck.Count; i++)
                {
                    RunCardSnapshot card = snapshot.Deck[i];
                    hash = MixString(hash, card.InstanceId);
                    hash = MixString(hash, card.CardId);
                }
            }

            if (snapshot.AcquiredPowers != null)
            {
                hash = MixInt32(hash, snapshot.AcquiredPowers.Count);
                for (int i = 0; i < snapshot.AcquiredPowers.Count; i++)
                {
                    hash = MixString(hash, snapshot.AcquiredPowers[i].PowerId);
                }
            }

            if (snapshot.PendingChoice != null)
            {
                hash = MixBool(hash, true);
                hash = MixInt32(hash, snapshot.PendingChoice.NodeIndex);
                hash = MixInt32(hash, (int)snapshot.PendingChoice.Kind);
                hash = MixBool(hash, snapshot.PendingChoice.CanSkip);
                if (snapshot.PendingChoice.Options != null)
                {
                    hash = MixInt32(hash, snapshot.PendingChoice.Options.Count);
                    for (int i = 0; i < snapshot.PendingChoice.Options.Count; i++)
                    {
                        RunRewardOption opt = snapshot.PendingChoice.Options[i];
                        hash = MixInt32(hash, opt.ChoiceIndex);
                        hash = MixInt32(hash, (int)opt.Kind);
                        hash = MixString(hash, opt.Card != null ? opt.Card.CardId : string.Empty);
                        hash = MixString(hash, opt.Power != null ? opt.Power.PowerId : string.Empty);
                    }
                }
            }
            else
            {
                hash = MixBool(hash, false);
            }

            if (snapshot.Summary != null)
            {
                hash = MixBool(hash, true);
                hash = MixInt32(hash, (int)snapshot.Summary.FinalStatus);
                hash = MixInt32(hash, snapshot.Summary.TotalTurns);
                hash = MixInt32(hash, snapshot.Summary.TotalDamageDealt);
                hash = MixInt32(hash, snapshot.Summary.TotalHealingDone);
                hash = MixInt32(hash, snapshot.Summary.CampTotalHpHealed);
                hash = MixInt32(hash, snapshot.Summary.TotalSurvivingHp);
            }
            else
            {
                hash = MixBool(hash, false);
            }

            return hash;
        }

        private static ulong MixBool(ulong hash, bool value) => MixByte(hash, value ? (byte)1 : (byte)0);

        private static ulong MixInt32(ulong hash, int value)
        {
            unchecked
            {
                uint v = (uint)value;
                hash = MixByte(hash, (byte)(v & 0xFF));
                hash = MixByte(hash, (byte)((v >> 8) & 0xFF));
                hash = MixByte(hash, (byte)((v >> 16) & 0xFF));
                hash = MixByte(hash, (byte)((v >> 24) & 0xFF));
                return hash;
            }
        }

        private static ulong MixUInt64(ulong hash, ulong value)
        {
            unchecked
            {
                for (int i = 0; i < 8; i++)
                {
                    hash = MixByte(hash, (byte)((value >> (i * 8)) & 0xFF));
                }
                return hash;
            }
        }

        private static ulong MixString(ulong hash, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return MixInt32(hash, 0);
            }

            hash = MixInt32(hash, text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                hash = MixByte(hash, (byte)(ch & 0xFF));
                hash = MixByte(hash, (byte)((ch >> 8) & 0xFF));
            }
            return hash;
        }

        private static ulong MixByte(ulong hash, byte b)
        {
            unchecked
            {
                hash ^= b;
                hash *= FnvPrime;
                return hash;
            }
        }
    }
}
