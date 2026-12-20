using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Core.Run
{
    /// <summary>
    /// Pure C#, deterministic 5-node Mini-Roguelike Run state machine (DEMO-01 §6).
    /// Route: Node 0 Combat -> Node 1 PowerReward -> Node 2 Camp -> Node 3 EliteCombat -> Node 4 BossCombat.
    /// </summary>
    public sealed class RunController : IRunController
    {
        private sealed class MutableNodeState
        {
            public int NodeIndex { get; }
            public RunNodeType NodeType { get; }
            public RunNodeStatus Status { get; set; }
            public RunEncounterDefinition Encounter { get; }
            public bool ClearedBySkip { get; set; }

            public MutableNodeState(int nodeIndex, RunNodeType nodeType, RunNodeStatus status, RunEncounterDefinition encounter)
            {
                NodeIndex = nodeIndex;
                NodeType = nodeType;
                Status = status;
                Encounter = encounter;
            }

            public RunNodeSnapshot ToSnapshot()
            {
                return new RunNodeSnapshot(NodeIndex, NodeType, Status, Encounter, ClearedBySkip);
            }
        }

        private sealed class MutableHeroState
        {
            public HeroDefinition Definition { get; }
            public HexCoord DeploymentCoord { get; }
            public int MaxHp { get; }
            public int CurrentHp { get; set; }

            public bool IsAlive => CurrentHp > 0;

            public MutableHeroState(HeroDefinition definition, HexCoord deploymentCoord)
            {
                Definition = definition;
                DeploymentCoord = deploymentCoord;
                MaxHp = Math.Max(1, definition.MaxHp);
                CurrentHp = MaxHp;
            }

            public RunHeroSnapshot ToSnapshot()
            {
                return new RunHeroSnapshot(Definition, CurrentHp, DeploymentCoord);
            }
        }

        private sealed class ValidatedRunConfig
        {
            public ulong Seed { get; }
            public int MinDeckSize { get; }
            public int CampHealPercent { get; }
            public IReadOnlyList<DeploymentSlot> SquadSlots { get; }
            public IReadOnlyDictionary<string, HeroDefinition> HeroCatalogMap { get; }
            public IReadOnlyDictionary<string, EnemyDefinition> EnemyCatalogMap { get; }
            public IReadOnlyList<DualPurposeCardDefinition> InitialDeckCards { get; }

            public ValidatedRunConfig(
                ulong seed,
                int minDeckSize,
                int campHealPercent,
                IReadOnlyList<DeploymentSlot> squadSlots,
                IReadOnlyDictionary<string, HeroDefinition> heroCatalogMap,
                IReadOnlyDictionary<string, EnemyDefinition> enemyCatalogMap,
                IReadOnlyList<DualPurposeCardDefinition> initialDeckCards)
            {
                Seed = seed;
                MinDeckSize = minDeckSize;
                CampHealPercent = campHealPercent;
                SquadSlots = squadSlots;
                HeroCatalogMap = heroCatalogMap;
                EnemyCatalogMap = enemyCatalogMap;
                InitialDeckCards = initialDeckCards;
            }
        }

        public const int TotalRunNodes = 5;
        public const int RewardOptionCount = 3;

        private static readonly RunNodeType[] CanonicalRoute =
        {
            RunNodeType.Combat,
            RunNodeType.PowerReward,
            RunNodeType.Camp,
            RunNodeType.EliteCombat,
            RunNodeType.BossCombat
        };

        private DeterministicRng _rng;
        private ValidatedRunConfig _activeConfig;
        private readonly List<MutableNodeState> _nodes = new List<MutableNodeState>(TotalRunNodes);
        private readonly List<MutableHeroState> _squad = new List<MutableHeroState>(DeploymentValidator.RequiredHeroCount);
        private readonly List<RunCardSnapshot> _deck = new List<RunCardSnapshot>(16);
        private readonly List<PowerDefinition> _acquiredPowers = new List<PowerDefinition>(6);
        private readonly HashSet<string> _acquiredPowerIds = new HashSet<string>(StringComparer.Ordinal);

        private int _nextCardInstanceSequence;
        private int _nodesCleared;
        private int _battlesWon;
        private int _cardsAdded;
        private int _cardsRemoved;
        private int _rewardsSkipped;
        private CampActionKind _campAction;
        private int _campTotalHpHealed;
        private int _totalTurns;
        private int _totalDamageDealt;
        private int _totalHealingDone;

        public ulong Seed { get; private set; }
        public RunStatus Status { get; private set; }
        public int ActiveNodeIndex { get; private set; }
        public int MinDeckSize => _activeConfig.MinDeckSize;
        public int CampHealPercent => _activeConfig.CampHealPercent;
        public RunPendingChoice PendingChoice { get; private set; }
        public RunSummary Summary { get; private set; }

        public int NextAvailableNodeIndex
        {
            get
            {
                if (Status != RunStatus.InProgress)
                {
                    return -1;
                }

                for (int i = 0; i < _nodes.Count; i++)
                {
                    if (_nodes[i].Status == RunNodeStatus.Available)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }

        public IReadOnlyList<RunNodeSnapshot> Nodes
        {
            get
            {
                var list = new List<RunNodeSnapshot>(_nodes.Count);
                for (int i = 0; i < _nodes.Count; i++)
                {
                    list.Add(_nodes[i].ToSnapshot());
                }
                return list;
            }
        }

        public IReadOnlyList<RunHeroSnapshot> Squad
        {
            get
            {
                var list = new List<RunHeroSnapshot>(_squad.Count);
                for (int i = 0; i < _squad.Count; i++)
                {
                    list.Add(_squad[i].ToSnapshot());
                }
                return list;
            }
        }

        public IReadOnlyList<RunCardSnapshot> Deck => _deck.ToArray();
        public IReadOnlyList<PowerDefinition> AcquiredPowers => _acquiredPowers.ToArray();

        public event Action<RunStateSnapshot> StateChanged;

        public RunController() : this(RunConfig.CreateDefault())
        {
        }

        public RunController(ulong seed) : this(RunConfig.CreateDefault(seed))
        {
        }

        public RunController(RunConfig config)
        {
            if (!TryValidateConfig(config ?? RunConfig.CreateDefault(), out ValidatedRunConfig validated, out string error))
            {
                throw new ArgumentException(error, nameof(config));
            }

            ApplyFreshRunState(validated);
        }

        /// <summary>
        /// Deterministic integer rounding formula for Camp 30% MaxHP heal on living heroes.
        /// </summary>
        public static int CalculateCampHealAmount(int maxHp, int healPercent = RunConfig.DefaultCampHealPercent)
        {
            if (maxHp <= 0 || healPercent <= 0)
            {
                return 0;
            }

            return Math.Max(1, (int)Math.Round(maxHp * (healPercent / 100.0), MidpointRounding.AwayFromZero));
        }

        public RunStateSnapshot GetSnapshot()
        {
            return new RunStateSnapshot(
                Seed,
                Status,
                ActiveNodeIndex,
                NextAvailableNodeIndex,
                _nodesCleared,
                _battlesWon,
                _cardsAdded,
                _cardsRemoved,
                _rewardsSkipped,
                _campAction,
                Nodes,
                Squad,
                Deck,
                AcquiredPowers,
                PendingChoice,
                Summary);
        }

        public RunActionResult StartNewRun(ulong seed)
        {
            return StartNewRun(RunConfig.CreateDefault(seed));
        }

        public RunActionResult StartNewRun(RunConfig config = null)
        {
            if (!TryValidateConfig(config ?? RunConfig.CreateDefault(), out ValidatedRunConfig validated, out string error))
            {
                return RunActionResult.Fail(RunFailureReason.InvalidConfig, error, Status);
            }

            ApplyFreshRunState(validated);
            EmitStateChanged();
            return RunActionResult.Ok(Status);
        }

        public RunActionResult EnterNode(int nodeIndex)
        {
            if (Status != RunStatus.InProgress)
            {
                return RunActionResult.Fail(
                    RunFailureReason.RunNotInProgress,
                    $"Cannot enter node {nodeIndex}: run status is {Status}.",
                    Status);
            }

            if (PendingChoice != null)
            {
                return RunActionResult.Fail(
                    RunFailureReason.PendingChoiceActive,
                    $"Cannot enter node {nodeIndex} while pending choice ({PendingChoice.Kind}) at node {PendingChoice.NodeIndex} is unresolved.",
                    Status);
            }

            if (ActiveNodeIndex >= 0)
            {
                return RunActionResult.Fail(
                    RunFailureReason.NodeAlreadyInProgress,
                    $"Node {ActiveNodeIndex} is already in progress.",
                    Status);
            }

            if (nodeIndex < 0 || nodeIndex >= _nodes.Count)
            {
                return RunActionResult.Fail(
                    RunFailureReason.InvalidNodeIndex,
                    $"Node index {nodeIndex} is out of range [0, {_nodes.Count - 1}].",
                    Status);
            }

            MutableNodeState node = _nodes[nodeIndex];
            switch (node.Status)
            {
                case RunNodeStatus.Locked:
                    return RunActionResult.Fail(
                        RunFailureReason.NodeLocked,
                        $"Node {nodeIndex} ({node.NodeType}) is locked until previous node is resolved.",
                        Status);
                case RunNodeStatus.Cleared:
                    return RunActionResult.Fail(
                        RunFailureReason.NodeAlreadyCleared,
                        $"Node {nodeIndex} ({node.NodeType}) has already been cleared.",
                        Status);
                case RunNodeStatus.Failed:
                    return RunActionResult.Fail(
                        RunFailureReason.NodeAlreadyFailed,
                        $"Node {nodeIndex} ({node.NodeType}) already failed.",
                        Status);
                case RunNodeStatus.InProgress:
                    return RunActionResult.Fail(
                        RunFailureReason.NodeAlreadyInProgress,
                        $"Node {nodeIndex} ({node.NodeType}) is already in progress.",
                        Status);
            }

            node.Status = RunNodeStatus.InProgress;
            ActiveNodeIndex = nodeIndex;

            if (node.NodeType == RunNodeType.PowerReward)
            {
                PendingChoice = BuildPowerRewardChoice(nodeIndex);
                EmitStateChanged();
                return RunActionResult.Ok(Status, pendingChoice: PendingChoice);
            }

            if (node.NodeType == RunNodeType.Camp)
            {
                PendingChoice = new RunPendingChoice(
                    nodeIndex,
                    RunChoiceKind.Camp,
                    Array.Empty<RunRewardOption>(),
                    canSkip: true,
                    campHealPercent: _activeConfig.CampHealPercent,
                    campMinDeckSize: _activeConfig.MinDeckSize);
                EmitStateChanged();
                return RunActionResult.Ok(Status, pendingChoice: PendingChoice);
            }

            EmitStateChanged();
            return RunActionResult.Ok(Status, enteredEncounter: node.Encounter);
        }

        public RunActionResult SubmitBattleResult(RunBattleResult result)
        {
            if (Status != RunStatus.InProgress)
            {
                return RunActionResult.Fail(
                    RunFailureReason.RunNotInProgress,
                    $"Cannot submit battle result: run status is {Status}.",
                    Status);
            }

            if (PendingChoice != null)
            {
                return RunActionResult.Fail(
                    RunFailureReason.PendingChoiceActive,
                    "Battle result for this node was already submitted and a reward choice is pending.",
                    Status);
            }

            if (ActiveNodeIndex < 0 || ActiveNodeIndex >= _nodes.Count)
            {
                return RunActionResult.Fail(
                    RunFailureReason.NoActiveBattleNode,
                    "No active combat node is currently in progress.",
                    Status);
            }

            MutableNodeState node = _nodes[ActiveNodeIndex];
            if (!IsCombatNode(node.NodeType) || node.Status != RunNodeStatus.InProgress)
            {
                return RunActionResult.Fail(
                    RunFailureReason.NoActiveBattleNode,
                    $"Active node {ActiveNodeIndex} ({node.NodeType}) is not an active combat encounter.",
                    Status);
            }

            if (result == null)
            {
                return RunActionResult.Fail(
                    RunFailureReason.InvalidBattleResult,
                    "Battle result cannot be null.",
                    Status);
            }

            if (result.TurnsTaken < 0 || result.TotalDamageDealt < 0 || result.TotalHealingDone < 0)
            {
                return RunActionResult.Fail(
                    RunFailureReason.InvalidBattleResult,
                    "Battle result stats (TurnsTaken, TotalDamageDealt, TotalHealingDone) cannot be negative.",
                    Status);
            }

            if (!TryApplyHeroOutcomes(result.HeroOutcomes, out string outcomeError))
            {
                return RunActionResult.Fail(RunFailureReason.InvalidBattleResult, outcomeError, Status);
            }

            _totalTurns += result.TurnsTaken;
            _totalDamageDealt += result.TotalDamageDealt;
            _totalHealingDone += result.TotalHealingDone;

            if (!result.Victory || CountLivingHeroes() == 0)
            {
                node.Status = RunNodeStatus.Failed;
                Status = RunStatus.Defeat;
                ActiveNodeIndex = -1;
                PendingChoice = null;
                Summary = BuildSummary(RunStatus.Defeat);
                EmitStateChanged();
                return RunActionResult.Ok(Status, summary: Summary);
            }

            _battlesWon++;

            if (node.NodeType == RunNodeType.BossCombat)
            {
                node.Status = RunNodeStatus.Cleared;
                _nodesCleared++;
                Status = RunStatus.Victory;
                ActiveNodeIndex = -1;
                PendingChoice = null;
                Summary = BuildSummary(RunStatus.Victory);
                EmitStateChanged();
                return RunActionResult.Ok(Status, summary: Summary);
            }

            PendingChoice = node.NodeType == RunNodeType.EliteCombat
                ? BuildEliteRewardChoice(node.NodeIndex)
                : BuildCombatCardRewardChoice(node.NodeIndex);

            EmitStateChanged();
            return RunActionResult.Ok(Status, pendingChoice: PendingChoice);
        }

        public RunActionResult ClaimReward(int choiceIndex)
        {
            if (Status != RunStatus.InProgress)
            {
                return RunActionResult.Fail(
                    RunFailureReason.RunNotInProgress,
                    $"Cannot claim reward: run status is {Status}.",
                    Status);
            }

            if (PendingChoice == null)
            {
                return RunActionResult.Fail(
                    RunFailureReason.NoPendingChoice,
                    "There is no pending reward choice to claim.",
                    Status);
            }

            if (PendingChoice.Kind != RunChoiceKind.CardReward &&
                PendingChoice.Kind != RunChoiceKind.PowerReward &&
                PendingChoice.Kind != RunChoiceKind.EliteReward)
            {
                return RunActionResult.Fail(
                    RunFailureReason.WrongChoiceKind,
                    $"Pending choice {PendingChoice.Kind} cannot be claimed via ClaimReward.",
                    Status);
            }

            if (choiceIndex < 0 || choiceIndex >= PendingChoice.Options.Count)
            {
                return RunActionResult.Fail(
                    RunFailureReason.InvalidChoiceIndex,
                    $"Choice index {choiceIndex} is out of range [0, {PendingChoice.Options.Count - 1}].",
                    Status);
            }

            RunRewardOption option = PendingChoice.Options[choiceIndex];
            if (option.Kind == RunRewardOptionKind.Card)
            {
                AddCardToDeck(option.Card);
                _cardsAdded++;
            }
            else if (option.Kind == RunRewardOptionKind.Power)
            {
                if (_acquiredPowerIds.Contains(option.Power.PowerId))
                {
                    return RunActionResult.Fail(
                        RunFailureReason.PowerAlreadyAcquired,
                        $"Power '{option.Power.PowerId}' has already been acquired.",
                        Status);
                }

                _acquiredPowers.Add(option.Power);
                _acquiredPowerIds.Add(option.Power.PowerId);
            }

            CompletePendingNode(clearedBySkip: false);
            EmitStateChanged();
            return RunActionResult.Ok(Status);
        }

        public RunActionResult ChooseCampHeal()
        {
            if (Status != RunStatus.InProgress)
            {
                return RunActionResult.Fail(
                    RunFailureReason.RunNotInProgress,
                    $"Cannot heal at camp: run status is {Status}.",
                    Status);
            }

            if (PendingChoice == null)
            {
                return RunActionResult.Fail(
                    RunFailureReason.NoPendingChoice,
                    "No pending choice is active.",
                    Status);
            }

            if (PendingChoice.Kind != RunChoiceKind.Camp)
            {
                return RunActionResult.Fail(
                    RunFailureReason.WrongChoiceKind,
                    $"Pending choice is {PendingChoice.Kind}, not Camp.",
                    Status);
            }

            int healedThisCamp = 0;
            for (int i = 0; i < _squad.Count; i++)
            {
                MutableHeroState hero = _squad[i];
                if (!hero.IsAlive)
                {
                    continue;
                }

                int healAmount = CalculateCampHealAmount(hero.MaxHp, _activeConfig.CampHealPercent);
                int before = hero.CurrentHp;
                hero.CurrentHp = Math.Min(hero.MaxHp, hero.CurrentHp + healAmount);
                healedThisCamp += hero.CurrentHp - before;
            }

            _campAction = CampActionKind.Heal;
            _campTotalHpHealed += healedThisCamp;
            _totalHealingDone += healedThisCamp;

            CompletePendingNode(clearedBySkip: false);
            EmitStateChanged();
            return RunActionResult.Ok(Status);
        }

        public RunActionResult ChooseCampRemoveCard(string cardInstanceId)
        {
            if (!ValidateCampRemovePreconditions(out RunActionResult failure))
            {
                return failure;
            }

            if (string.IsNullOrEmpty(cardInstanceId))
            {
                return RunActionResult.Fail(
                    RunFailureReason.InvalidCardSelection,
                    "Card instance id cannot be empty.",
                    Status);
            }

            int foundIndex = -1;
            for (int i = 0; i < _deck.Count; i++)
            {
                if (string.Equals(_deck[i].InstanceId, cardInstanceId, StringComparison.Ordinal))
                {
                    foundIndex = i;
                    break;
                }
            }

            if (foundIndex < 0)
            {
                return RunActionResult.Fail(
                    RunFailureReason.InvalidCardSelection,
                    $"Card instance '{cardInstanceId}' was not found in the run deck.",
                    Status);
            }

            _deck.RemoveAt(foundIndex);
            _cardsRemoved++;
            _campAction = CampActionKind.RemoveCard;

            CompletePendingNode(clearedBySkip: false);
            EmitStateChanged();
            return RunActionResult.Ok(Status);
        }

        public RunActionResult ChooseCampRemoveCardAt(int deckIndex)
        {
            if (!ValidateCampRemovePreconditions(out RunActionResult failure))
            {
                return failure;
            }

            if (deckIndex < 0 || deckIndex >= _deck.Count)
            {
                return RunActionResult.Fail(
                    RunFailureReason.InvalidCardSelection,
                    $"Deck index {deckIndex} is out of range [0, {_deck.Count - 1}].",
                    Status);
            }

            _deck.RemoveAt(deckIndex);
            _cardsRemoved++;
            _campAction = CampActionKind.RemoveCard;

            CompletePendingNode(clearedBySkip: false);
            EmitStateChanged();
            return RunActionResult.Ok(Status);
        }

        public RunActionResult SkipPendingChoice()
        {
            if (Status != RunStatus.InProgress)
            {
                return RunActionResult.Fail(
                    RunFailureReason.RunNotInProgress,
                    $"Cannot skip pending choice: run status is {Status}.",
                    Status);
            }

            if (PendingChoice == null)
            {
                return RunActionResult.Fail(
                    RunFailureReason.NoPendingChoice,
                    "There is no pending choice to skip.",
                    Status);
            }

            if (PendingChoice.Kind == RunChoiceKind.Camp)
            {
                _campAction = CampActionKind.Skipped;
            }
            else
            {
                _rewardsSkipped++;
            }

            CompletePendingNode(clearedBySkip: true);
            EmitStateChanged();
            return RunActionResult.Ok(Status);
        }

        public RunActionResult AbandonRun()
        {
            if (Status != RunStatus.InProgress)
            {
                return RunActionResult.Fail(
                    RunFailureReason.RunNotInProgress,
                    $"Cannot abandon run: run status is already {Status}.",
                    Status);
            }

            Status = RunStatus.Abandoned;
            ActiveNodeIndex = -1;
            PendingChoice = null;
            Summary = BuildSummary(RunStatus.Abandoned);
            EmitStateChanged();
            return RunActionResult.Ok(Status, summary: Summary);
        }

        public BattleConfig CreateActiveBattleConfig()
        {
            if (Status != RunStatus.InProgress || ActiveNodeIndex < 0 || ActiveNodeIndex >= _nodes.Count)
            {
                return null;
            }

            MutableNodeState node = _nodes[ActiveNodeIndex];
            if (node.Encounter == null || node.Status != RunNodeStatus.InProgress)
            {
                return null;
            }

            var squadSlots = new DeploymentSlot[_squad.Count];
            var hpOverrides = new Dictionary<string, int>(_squad.Count, StringComparer.Ordinal);
            for (int i = 0; i < _squad.Count; i++)
            {
                squadSlots[i] = new DeploymentSlot(_squad[i].Definition.Id, _squad[i].DeploymentCoord);
                hpOverrides[_squad[i].Definition.Id] = _squad[i].CurrentHp;
            }

            var deckCards = new DualPurposeCardDefinition[_deck.Count];
            for (int i = 0; i < _deck.Count; i++)
            {
                deckCards[i] = _deck[i].Definition;
            }

            string[] activePowerIds = _acquiredPowers.Count > 0
                ? new string[_acquiredPowers.Count]
                : Array.Empty<string>();
            for (int i = 0; i < _acquiredPowers.Count; i++)
            {
                activePowerIds[i] = _acquiredPowers[i].PowerId;
            }

            ulong battleSeed = unchecked(Seed ^ ((ulong)(ActiveNodeIndex + 1) * 0x9E3779B97F4A7C15UL));
            BattleConfig config = node.Encounter.CreateBattleConfig(
                battleSeed,
                squadSlots,
                deckCards,
                _activeConfig.HeroCatalogMap);
            config.ActivePowerIds = activePowerIds;
            config.InitialAllyHpOverrides = new ReadOnlyDictionary<string, int>(hpOverrides);
            return config;
        }

        private bool ValidateCampRemovePreconditions(out RunActionResult failure)
        {
            if (Status != RunStatus.InProgress)
            {
                failure = RunActionResult.Fail(
                    RunFailureReason.RunNotInProgress,
                    $"Cannot remove card at camp: run status is {Status}.",
                    Status);
                return false;
            }

            if (PendingChoice == null)
            {
                failure = RunActionResult.Fail(
                    RunFailureReason.NoPendingChoice,
                    "No pending choice is active.",
                    Status);
                return false;
            }

            if (PendingChoice.Kind != RunChoiceKind.Camp)
            {
                failure = RunActionResult.Fail(
                    RunFailureReason.WrongChoiceKind,
                    $"Pending choice is {PendingChoice.Kind}, not Camp.",
                    Status);
                return false;
            }

            if (_deck.Count == 0)
            {
                failure = RunActionResult.Fail(
                    RunFailureReason.DeckEmpty,
                    "Cannot remove a card from an empty deck.",
                    Status);
                return false;
            }

            if (_deck.Count <= _activeConfig.MinDeckSize)
            {
                failure = RunActionResult.Fail(
                    RunFailureReason.BelowMinDeckSize,
                    $"Cannot remove card: deck size ({_deck.Count}) is at or below minimum ({_activeConfig.MinDeckSize}).",
                    Status);
                return false;
            }

            failure = null;
            return true;
        }

        private void CompletePendingNode(bool clearedBySkip)
        {
            int completedIndex = PendingChoice.NodeIndex;
            MutableNodeState completedNode = _nodes[completedIndex];
            completedNode.Status = RunNodeStatus.Cleared;
            completedNode.ClearedBySkip = clearedBySkip;
            _nodesCleared++;

            PendingChoice = null;
            ActiveNodeIndex = -1;

            int nextIndex = completedIndex + 1;
            if (nextIndex < _nodes.Count && _nodes[nextIndex].Status == RunNodeStatus.Locked)
            {
                _nodes[nextIndex].Status = RunNodeStatus.Available;
            }
        }

        private RunPendingChoice BuildCombatCardRewardChoice(int nodeIndex)
        {
            IReadOnlyList<DualPurposeCardDefinition> allCards = CardCatalog.GetAll144Cards();
            var crossPairedPool = new List<DualPurposeCardDefinition>(132);
            for (int i = 0; i < allCards.Count; i++)
            {
                if (!allCards[i].IsDefaultPair)
                {
                    crossPairedPool.Add(allCards[i]);
                }
            }

            IReadOnlyList<DualPurposeCardDefinition> sourcePool = crossPairedPool.Count >= RewardOptionCount
                ? crossPairedPool
                : allCards;

            List<DualPurposeCardDefinition> picks = DrawDistinctDeterministic(sourcePool, RewardOptionCount);
            var options = new List<RunRewardOption>(picks.Count);
            for (int i = 0; i < picks.Count; i++)
            {
                options.Add(RunRewardOption.ForCard(i, picks[i]));
            }

            return new RunPendingChoice(nodeIndex, RunChoiceKind.CardReward, options, canSkip: true);
        }

        private RunPendingChoice BuildPowerRewardChoice(int nodeIndex)
        {
            List<PowerDefinition> availablePowers = GetUnacquiredPowers();
            int pickCount = Math.Min(RewardOptionCount, availablePowers.Count);
            List<PowerDefinition> picks = DrawDistinctDeterministic(availablePowers, pickCount);

            var options = new List<RunRewardOption>(picks.Count);
            for (int i = 0; i < picks.Count; i++)
            {
                options.Add(RunRewardOption.ForPower(i, picks[i]));
            }

            return new RunPendingChoice(nodeIndex, RunChoiceKind.PowerReward, options, canSkip: true);
        }

        private RunPendingChoice BuildEliteRewardChoice(int nodeIndex)
        {
            List<PowerDefinition> availablePowers = GetUnacquiredPowers();
            IReadOnlyList<DualPurposeCardDefinition> allCards = CardCatalog.GetAll144Cards();
            var threeStarCrossPool = new List<DualPurposeCardDefinition>(64);
            var threeStarFallbackPool = new List<DualPurposeCardDefinition>(64);

            for (int i = 0; i < allCards.Count; i++)
            {
                DualPurposeCardDefinition card = allCards[i];
                if (card.Stars == 3)
                {
                    threeStarFallbackPool.Add(card);
                    if (!card.IsDefaultPair)
                    {
                        threeStarCrossPool.Add(card);
                    }
                }
            }

            IReadOnlyList<DualPurposeCardDefinition> cardPool = threeStarCrossPool.Count >= RewardOptionCount
                ? threeStarCrossPool
                : threeStarFallbackPool;

            var options = new List<RunRewardOption>(RewardOptionCount);
            int cardsNeeded = RewardOptionCount;

            if (availablePowers.Count > 0)
            {
                List<PowerDefinition> pickedPower = DrawDistinctDeterministic(availablePowers, 1);
                options.Add(RunRewardOption.ForPower(0, pickedPower[0]));
                cardsNeeded = RewardOptionCount - 1;
            }

            List<DualPurposeCardDefinition> pickedCards = DrawDistinctDeterministic(cardPool, Math.Min(cardsNeeded, cardPool.Count));
            for (int i = 0; i < pickedCards.Count; i++)
            {
                options.Add(RunRewardOption.ForCard(options.Count, pickedCards[i]));
            }

            return new RunPendingChoice(nodeIndex, RunChoiceKind.EliteReward, options, canSkip: true);
        }

        private List<PowerDefinition> GetUnacquiredPowers()
        {
            var available = new List<PowerDefinition>(PowerCatalog.All.Count);
            for (int i = 0; i < PowerCatalog.All.Count; i++)
            {
                PowerDefinition power = PowerCatalog.All[i];
                if (!_acquiredPowerIds.Contains(power.PowerId))
                {
                    available.Add(power);
                }
            }
            return available;
        }

        private List<T> DrawDistinctDeterministic<T>(IReadOnlyList<T> pool, int count)
        {
            var copy = new List<T>(pool.Count);
            for (int i = 0; i < pool.Count; i++)
            {
                copy.Add(pool[i]);
            }

            int actualCount = Math.Min(count, copy.Count);
            var picked = new List<T>(actualCount);
            for (int i = 0; i < actualCount; i++)
            {
                int swapIdx = _rng.Range(i, copy.Count);
                T chosen = copy[swapIdx];
                copy[swapIdx] = copy[i];
                copy[i] = chosen;
                picked.Add(chosen);
            }

            return picked;
        }

        private bool TryApplyHeroOutcomes(IReadOnlyList<RunHeroBattleOutcome> outcomes, out string error)
        {
            if (outcomes == null || outcomes.Count == 0)
            {
                error = string.Empty;
                return true;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var heroById = new Dictionary<string, MutableHeroState>(_squad.Count, StringComparer.Ordinal);
            for (int i = 0; i < _squad.Count; i++)
            {
                heroById[_squad[i].Definition.Id] = _squad[i];
            }

            for (int i = 0; i < outcomes.Count; i++)
            {
                RunHeroBattleOutcome outcome = outcomes[i];
                if (string.IsNullOrEmpty(outcome.HeroId) || !heroById.TryGetValue(outcome.HeroId, out MutableHeroState hero))
                {
                    error = $"Battle result contains unknown or non-squad hero id '{outcome.HeroId}'.";
                    return false;
                }

                if (!seen.Add(outcome.HeroId))
                {
                    error = $"Battle result contains duplicate hero outcome for '{outcome.HeroId}'.";
                    return false;
                }

                if (!hero.IsAlive)
                {
                    // Heroes fallen in an earlier battle stay at 0 HP across subsequent nodes.
                    hero.CurrentHp = 0;
                    continue;
                }

                hero.CurrentHp = Math.Max(0, Math.Min(hero.MaxHp, outcome.RemainingHp));
            }

            error = string.Empty;
            return true;
        }

        private int CountLivingHeroes()
        {
            int count = 0;
            for (int i = 0; i < _squad.Count; i++)
            {
                if (_squad[i].IsAlive)
                {
                    count++;
                }
            }
            return count;
        }

        private RunSummary BuildSummary(RunStatus finalStatus)
        {
            int livingCount = 0;
            int totalHp = 0;
            int totalMaxHp = 0;
            for (int i = 0; i < _squad.Count; i++)
            {
                MutableHeroState hero = _squad[i];
                if (hero.IsAlive)
                {
                    livingCount++;
                }
                totalHp += hero.CurrentHp;
                totalMaxHp += hero.MaxHp;
            }

            var powerIds = new string[_acquiredPowers.Count];
            for (int i = 0; i < _acquiredPowers.Count; i++)
            {
                powerIds[i] = _acquiredPowers[i].PowerId;
            }

            return new RunSummary(
                Seed,
                finalStatus,
                _nodesCleared,
                _nodes.Count,
                _battlesWon,
                _cardsAdded,
                _cardsRemoved,
                _rewardsSkipped,
                _campAction,
                _campTotalHpHealed,
                _totalTurns,
                _totalDamageDealt,
                _totalHealingDone,
                powerIds,
                livingCount,
                totalHp,
                totalMaxHp,
                _deck.Count);
        }

        private void ApplyFreshRunState(ValidatedRunConfig validated)
        {
            _activeConfig = validated;
            Seed = validated.Seed;
            _rng = new DeterministicRng(validated.Seed);
            Status = RunStatus.InProgress;
            ActiveNodeIndex = -1;
            PendingChoice = null;
            Summary = null;

            _nextCardInstanceSequence = 1;
            _nodesCleared = 0;
            _battlesWon = 0;
            _cardsAdded = 0;
            _cardsRemoved = 0;
            _rewardsSkipped = 0;
            _campAction = CampActionKind.None;
            _campTotalHpHealed = 0;
            _totalTurns = 0;
            _totalDamageDealt = 0;
            _totalHealingDone = 0;

            _nodes.Clear();
            for (int i = 0; i < CanonicalRoute.Length; i++)
            {
                RunNodeType nodeType = CanonicalRoute[i];
                RunNodeStatus initialStatus = i == 0 ? RunNodeStatus.Available : RunNodeStatus.Locked;
                RunEncounterDefinition encounter = RunEncounterCatalog.CreateEncounterForNode(
                    i,
                    nodeType,
                    validated.EnemyCatalogMap);
                _nodes.Add(new MutableNodeState(i, nodeType, initialStatus, encounter));
            }

            _squad.Clear();
            for (int i = 0; i < validated.SquadSlots.Count; i++)
            {
                DeploymentSlot slot = validated.SquadSlots[i];
                HeroDefinition heroDef = validated.HeroCatalogMap[slot.HeroId];
                _squad.Add(new MutableHeroState(heroDef, slot.Coord));
            }

            _deck.Clear();
            for (int i = 0; i < validated.InitialDeckCards.Count; i++)
            {
                AddCardToDeck(validated.InitialDeckCards[i]);
            }

            _acquiredPowers.Clear();
            _acquiredPowerIds.Clear();
        }

        private void AddCardToDeck(DualPurposeCardDefinition definition)
        {
            string instanceId = $"RUN_CARD_{_nextCardInstanceSequence++:D4}";
            _deck.Add(new RunCardSnapshot(instanceId, definition));
        }

        private void EmitStateChanged()
        {
            StateChanged?.Invoke(GetSnapshot());
        }

        private static bool IsCombatNode(RunNodeType nodeType)
        {
            return nodeType == RunNodeType.Combat ||
                   nodeType == RunNodeType.EliteCombat ||
                   nodeType == RunNodeType.BossCombat;
        }

        private static bool TryValidateConfig(
            RunConfig config,
            out ValidatedRunConfig validated,
            out string error)
        {
            if (config.MinDeckSize < 0)
            {
                validated = null;
                error = "MinDeckSize cannot be negative.";
                return false;
            }

            if (config.CampHealPercent <= 0 || config.CampHealPercent > 100)
            {
                validated = null;
                error = "CampHealPercent must be in [1, 100].";
                return false;
            }

            IReadOnlyDictionary<string, HeroDefinition> heroCatalog = config.HeroCatalogOverride ?? HeroCatalog.ById;
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalog = config.EnemyCatalogOverride ?? RunEncounterCatalog.RunEnemyCatalog;
            IReadOnlyList<DeploymentSlot> squadSlots = config.SquadSlots ?? BattleConfig.CreateDefaultAllySlots();

            DeploymentValidationResult deployCheck = DeploymentValidator.Validate(
                HexBoard.CreateDemo20Board(),
                squadSlots,
                heroCatalog);

            if (!deployCheck.IsValid)
            {
                validated = null;
                error = $"Invalid squad deployment: {deployCheck.Message}";
                return false;
            }

            IReadOnlyList<DualPurposeCardDefinition> deckCards = config.InitialDeckCards ?? CardCatalog.DefaultCards;
            for (int i = 0; i < deckCards.Count; i++)
            {
                if (deckCards[i] == null)
                {
                    validated = null;
                    error = $"InitialDeckCards contains null entry at index {i}.";
                    return false;
                }
            }

            validated = new ValidatedRunConfig(
                config.Seed,
                config.MinDeckSize,
                config.CampHealPercent,
                squadSlots,
                heroCatalog,
                enemyCatalog,
                deckCards);
            error = string.Empty;
            return true;
        }
    }
}
