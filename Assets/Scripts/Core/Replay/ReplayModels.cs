using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Game.Core.Run;

namespace Game.Core.Replay
{
    /// <summary>
    /// Origin game mode of a recorded battle replay.
    /// </summary>
    public enum ReplayBattleMode
    {
        QuickMatch = 0,
        RunCombat = 1,
        RunEliteCombat = 2,
        RunBossCombat = 3,
        Custom = 4
    }

    /// <summary>
    /// Deterministic player command types recorded in a battle replay log.
    /// </summary>
    public enum ReplayCommandType
    {
        PlayCard = 0,
        EndTurn = 1,
        Forfeit = 2
    }

    /// <summary>
    /// Lifecycle status of a <see cref="BattleReplayPlayer"/> instance.
    /// </summary>
    public enum ReplayPlaybackStatus
    {
        Ready = 0,
        InProgress = 1,
        Completed = 2,
        Failed = 3,
        CorruptedLog = 4
    }

    /// <summary>
    /// Explicit diagnostic failure codes returned during replay loading, stepping, or verification.
    /// </summary>
    public enum ReplayFailureReason
    {
        None = 0,
        NullLog = 1,
        EmptyOrMalformedJson = 2,
        CorruptedLog = 3,
        InvalidInitialConfig = 4,
        EmptyActionLog = 5,
        NoMoreSteps = 6,
        AlreadyCompleted = 7,
        InvalidTargetTurn = 8,
        InvalidCommand = 9,
        TurnMismatch = 10,
        CommandRejected = 11,
        CommandMismatch = 12,
        InitialStateHashMismatch = 13,
        StepHashMismatch = 14,
        TurnHashMismatch = 15,
        OutcomeMismatch = 16,
        FinalOutcomeMismatch = 17,
        FinalTurnMismatch = 18,
        FinalHashMismatch = 19,
        FinalUnitStateMismatch = 20
    }

    /// <summary>
    /// Immutable snapshot of a single hex cell's initial board configuration.
    /// </summary>
    public sealed class ReplayBoardCellConfig
    {
        public HexCoord Coord { get; }
        public string CellId { get; }
        public ElementType Element { get; }
        public int Level { get; }
        public bool IsLocked { get; }
        public int PreventCardTurns { get; }
        public int DoubleEffectTurns { get; }
        public HexTrapState Trap { get; }
        public HexSpiritState Spirit { get; }
        public HexStructureState Structure { get; }
        public TerrainDefinition CustomTerrain { get; }

        public ReplayBoardCellConfig(
            HexCoord coord,
            string cellId,
            ElementType element,
            int level,
            bool isLocked = false,
            int preventCardTurns = 0,
            int doubleEffectTurns = 0,
            HexTrapState trap = null,
            HexSpiritState spirit = null,
            HexStructureState structure = null,
            TerrainDefinition customTerrain = null)
        {
            Coord = coord;
            CellId = string.IsNullOrEmpty(cellId) ? TerrainCatalog.Plain.CellId : cellId;
            Element = element;
            Level = level;
            IsLocked = isLocked;
            PreventCardTurns = preventCardTurns;
            DoubleEffectTurns = doubleEffectTurns;
            Trap = trap != null
                ? new HexTrapState(trap.TrapId, trap.OwnerSide, trap.TurnsRemaining, trap.BaseDamage, trap.BonusElementDamage)
                : null;
            Spirit = spirit != null
                ? new HexSpiritState(spirit.Element, spirit.OwnerSide, spirit.TurnsRemaining)
                : null;
            Structure = structure != null
                ? new HexStructureState(structure.StructureId, structure.OwnerSide, structure.TurnsRemaining)
                : null;
            CustomTerrain = customTerrain;
        }

        public static ReplayBoardCellConfig FromCellState(HexCellState cell)
        {
            if (cell == null) throw new ArgumentNullException(nameof(cell));
            TerrainDefinition terrain = cell.Terrain ?? TerrainCatalog.Plain;
            TerrainDefinition custom = TerrainCatalog.DefaultById.ContainsKey(terrain.CellId) ? null : terrain;
            return new ReplayBoardCellConfig(
                cell.Coord,
                terrain.CellId,
                cell.Element,
                cell.Level,
                cell.IsLocked,
                cell.PreventCardTurns,
                cell.DoubleEffectTurns,
                cell.Trap,
                cell.Spirit,
                cell.Structure,
                custom);
        }

        public void ApplyToCell(HexCellState target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));

            if (CustomTerrain != null)
            {
                target.Terrain = CustomTerrain;
            }
            else if (TerrainCatalog.DefaultById.TryGetValue(CellId, out TerrainDefinition byId))
            {
                target.Terrain = byId;
            }
            else
            {
                target.Terrain = TerrainCatalog.GetByElementAndLevel(Element, Level);
            }

            target.IsLocked = IsLocked;
            target.PreventCardTurns = PreventCardTurns;
            target.DoubleEffectTurns = DoubleEffectTurns;
            target.Trap = Trap != null
                ? new HexTrapState(Trap.TrapId, Trap.OwnerSide, Trap.TurnsRemaining, Trap.BaseDamage, Trap.BonusElementDamage)
                : null;
            target.Spirit = Spirit != null
                ? new HexSpiritState(Spirit.Element, Spirit.OwnerSide, Spirit.TurnsRemaining)
                : null;
            target.Structure = Structure != null
                ? new HexStructureState(Structure.StructureId, Structure.OwnerSide, Structure.TurnsRemaining)
                : null;
        }
    }

    /// <summary>
    /// Immutable snapshot of a squad hero's Run HP and deployment state entering a battle.
    /// </summary>
    public sealed class ReplayRunHeroState
    {
        public string HeroId { get; }
        public HexCoord DeploymentCoord { get; }
        public int InitialHp { get; }
        public int TrueMaxHp { get; }

        public ReplayRunHeroState(string heroId, HexCoord deploymentCoord, int initialHp, int trueMaxHp)
        {
            HeroId = heroId ?? string.Empty;
            DeploymentCoord = deploymentCoord;
            InitialHp = Math.Max(0, initialHp);
            TrueMaxHp = Math.Max(1, trueMaxHp);
        }
    }

    /// <summary>
    /// Immutable Run metadata (node, carried HP, and acquired Powers) captured when a battle starts from a Mini-Roguelike Run.
    /// </summary>
    public sealed class ReplayRunContext
    {
        public ulong RunSeed { get; }
        public int NodeIndex { get; }
        public RunNodeType NodeType { get; }
        public string EncounterId { get; }
        public string EncounterTitle { get; }
        public bool IsElite { get; }
        public bool IsBoss { get; }
        public IReadOnlyList<ReplayRunHeroState> HeroStates { get; }
        public IReadOnlyList<PowerDefinition> AcquiredPowers { get; }

        public ReplayRunContext(
            ulong runSeed,
            int nodeIndex,
            RunNodeType nodeType,
            string encounterId,
            string encounterTitle,
            bool isElite,
            bool isBoss,
            IReadOnlyList<ReplayRunHeroState> heroStates,
            IReadOnlyList<PowerDefinition> acquiredPowers)
        {
            RunSeed = runSeed;
            NodeIndex = nodeIndex;
            NodeType = nodeType;
            EncounterId = encounterId ?? string.Empty;
            EncounterTitle = encounterTitle ?? string.Empty;
            IsElite = isElite;
            IsBoss = isBoss;

            var clonedHeroes = new List<ReplayRunHeroState>(heroStates != null ? heroStates.Count : 0);
            if (heroStates != null)
            {
                for (int i = 0; i < heroStates.Count; i++)
                {
                    ReplayRunHeroState h = heroStates[i];
                    if (h != null)
                    {
                        clonedHeroes.Add(new ReplayRunHeroState(h.HeroId, h.DeploymentCoord, h.InitialHp, h.TrueMaxHp));
                    }
                }
            }
            HeroStates = clonedHeroes.AsReadOnly();

            var clonedPowers = new List<PowerDefinition>(acquiredPowers != null ? acquiredPowers.Count : 0);
            if (acquiredPowers != null)
            {
                for (int i = 0; i < acquiredPowers.Count; i++)
                {
                    PowerDefinition p = acquiredPowers[i];
                    if (p != null)
                    {
                        clonedPowers.Add(new PowerDefinition(
                            p.PowerId,
                            p.Name,
                            p.DisplayKey,
                            p.Trigger,
                            p.TriggerCondition,
                            p.EffectSummary,
                            p.ParamValue));
                    }
                }
            }
            AcquiredPowers = clonedPowers.AsReadOnly();
        }
    }

    /// <summary>
    /// Deep-copied, immutable initial match configuration for deterministic replay reconstruction.
    /// Completely isolated from mutations to the original <see cref="BattleConfig"/> or <see cref="BattleSession"/>.
    /// </summary>
    public sealed class ReplayInitialConfig
    {
        public ReplayBattleMode Mode { get; }
        public ulong Seed { get; }
        public int EnergyPerTurn { get; }
        public int CardsDrawnPerTurn { get; }
        public int MaxHandSize { get; }
        public int EnvTowerIntervalTurns { get; }
        public int EnvTowerTargetCount { get; }
        public int MaxTurns { get; }
        public bool EnableHeroPassives { get; }
        public bool ShuffleInitialDeck { get; }

        public IReadOnlyList<ReplayBoardCellConfig> InitialCells { get; }
        public IReadOnlyList<DeploymentSlot> AllyDeployments { get; }
        public IReadOnlyList<EnemyDeploymentSlot> EnemyDeployments { get; }
        public IReadOnlyList<DualPurposeCardDefinition> DeckCards { get; }
        public IReadOnlyDictionary<string, HeroDefinition> HeroCatalogOverride { get; }
        public IReadOnlyDictionary<string, EnemyDefinition> EnemyCatalogOverride { get; }
        public IReadOnlyList<HexCoord> ExcludedTowerCoords { get; }
        public ReplayRunContext RunContext { get; }
        public IReadOnlyList<string> ActivePowerIds { get; }
        public IReadOnlyDictionary<string, int> InitialAllyHpOverrides { get; }

        public ReplayInitialConfig(
            ReplayBattleMode mode,
            ulong seed,
            int energyPerTurn,
            int cardsDrawnPerTurn,
            int maxHandSize,
            int envTowerIntervalTurns,
            int envTowerTargetCount,
            int maxTurns,
            bool enableHeroPassives,
            bool shuffleInitialDeck,
            IReadOnlyList<ReplayBoardCellConfig> initialCells,
            IReadOnlyList<DeploymentSlot> allyDeployments,
            IReadOnlyList<EnemyDeploymentSlot> enemyDeployments,
            IReadOnlyList<DualPurposeCardDefinition> deckCards,
            IReadOnlyDictionary<string, HeroDefinition> heroCatalogOverride = null,
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalogOverride = null,
            IReadOnlyList<HexCoord> excludedTowerCoords = null,
            ReplayRunContext runContext = null,
            IReadOnlyList<string> activePowerIds = null,
            IReadOnlyDictionary<string, int> initialAllyHpOverrides = null)
        {
            Mode = mode;
            Seed = seed;
            EnergyPerTurn = energyPerTurn;
            CardsDrawnPerTurn = cardsDrawnPerTurn;
            MaxHandSize = maxHandSize;
            EnvTowerIntervalTurns = envTowerIntervalTurns;
            EnvTowerTargetCount = envTowerTargetCount;
            MaxTurns = maxTurns;
            EnableHeroPassives = enableHeroPassives;
            ShuffleInitialDeck = shuffleInitialDeck;

            InitialCells = CloneCellList(initialCells);
            AllyDeployments = Array.AsReadOnly(CopyArray(allyDeployments));
            EnemyDeployments = Array.AsReadOnly(CopyArray(enemyDeployments));
            DeckCards = Array.AsReadOnly(CloneCardDefinitions(deckCards));
            HeroCatalogOverride = CloneHeroCatalog(heroCatalogOverride);
            EnemyCatalogOverride = CloneEnemyCatalog(enemyCatalogOverride);
            ExcludedTowerCoords = Array.AsReadOnly(CopyArray(excludedTowerCoords));
            RunContext = runContext;
            ActivePowerIds = Array.AsReadOnly(CopyArray(activePowerIds));
            InitialAllyHpOverrides = CloneHpOverrides(initialAllyHpOverrides);
        }

        /// <summary>
        /// Captures an immutable deep copy of a <see cref="BattleConfig"/>.
        /// </summary>
        public static ReplayInitialConfig FromBattleConfig(
            BattleConfig config,
            ReplayBattleMode mode = ReplayBattleMode.QuickMatch,
            ReplayRunContext runContext = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            HexBoard sourceBoard = config.InitialBoard ?? HexBoard.CreateDemo20Board();
            IReadOnlyList<HexCoord> coords = sourceBoard.GetAllCoords();
            var cells = new List<ReplayBoardCellConfig>(coords.Count);
            for (int i = 0; i < coords.Count; i++)
            {
                if (sourceBoard.TryGetCell(coords[i], out HexCellState cell))
                {
                    cells.Add(ReplayBoardCellConfig.FromCellState(cell));
                }
            }

            IReadOnlyList<DeploymentSlot> allies = config.AllyDeployments ?? BattleConfig.CreateDefaultAllySlots();
            IReadOnlyList<EnemyDeploymentSlot> enemies = config.EnemyDeployments ?? EnemyCatalog.CreateQuickMatchSlots();
            IReadOnlyList<DualPurposeCardDefinition> deck = config.DeckCards ?? CardCatalog.DefaultCards;
            IReadOnlyList<HexCoord> excluded = config.ExcludedTowerCoords ?? Array.Empty<HexCoord>();

            return new ReplayInitialConfig(
                mode,
                config.Seed,
                config.EnergyPerTurn,
                config.CardsDrawnPerTurn,
                config.MaxHandSize,
                config.EnvTowerIntervalTurns,
                config.EnvTowerTargetCount,
                config.MaxTurns,
                config.EnableHeroPassives,
                config.ShuffleInitialDeck,
                cells,
                allies,
                enemies,
                deck,
                config.HeroCatalogOverride,
                config.EnemyCatalogOverride,
                excluded,
                runContext,
                config.ActivePowerIds,
                config.InitialAllyHpOverrides);
        }

        /// <summary>
        /// Builds a <see cref="BattleConfig"/> from an active combat node in <paramref name="run"/>,
        /// optionally applying each hero's carried-over Run HP via <see cref="BattleConfig.InitialAllyHpOverrides"/>.
        /// </summary>
        public static BattleConfig CreateRunBattleConfig(IRunController run, bool carryOverHeroHp = true)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));

            BattleConfig config = run.CreateActiveBattleConfig();
            if (config == null)
            {
                throw new InvalidOperationException("RunController does not have an active combat node in progress.");
            }

            if (!carryOverHeroHp)
            {
                config.InitialAllyHpOverrides = null;
                return config;
            }

            if (config.InitialAllyHpOverrides == null)
            {
                RunStateSnapshot runSnap = run.GetSnapshot();
                if (runSnap != null && runSnap.Squad != null)
                {
                    var hpOverrides = new Dictionary<string, int>(runSnap.Squad.Count, StringComparer.Ordinal);
                    for (int i = 0; i < runSnap.Squad.Count; i++)
                    {
                        RunHeroSnapshot heroSnap = runSnap.Squad[i];
                        if (heroSnap != null && !string.IsNullOrEmpty(heroSnap.HeroId))
                        {
                            hpOverrides[heroSnap.HeroId] = Math.Max(0, heroSnap.CurrentHp);
                        }
                    }
                    config.InitialAllyHpOverrides = new ReadOnlyDictionary<string, int>(hpOverrides);
                }
            }

            return config;
        }

        /// <summary>
        /// Captures an immutable <see cref="ReplayInitialConfig"/> for an active Run battle, preserving
        /// carried-over squad HP, node encounter type, and acquired Run Powers.
        /// </summary>
        public static ReplayInitialConfig FromRun(IRunController run, BattleConfig battleConfig = null)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));

            RunStateSnapshot runSnap = run.GetSnapshot();
            if (runSnap == null)
            {
                throw new InvalidOperationException("RunController returned a null snapshot.");
            }

            BattleConfig effectiveConfig = battleConfig ?? run.CreateActiveBattleConfig();
            if (effectiveConfig == null)
            {
                throw new InvalidOperationException("RunController does not have an active combat node in progress.");
            }

            RunNodeSnapshot activeNode = null;
            if (runSnap.ActiveNodeIndex >= 0 && runSnap.Nodes != null && runSnap.ActiveNodeIndex < runSnap.Nodes.Count)
            {
                activeNode = runSnap.Nodes[runSnap.ActiveNodeIndex];
            }

            ReplayBattleMode mode = ReplayBattleMode.RunCombat;
            if (activeNode != null)
            {
                switch (activeNode.NodeType)
                {
                    case RunNodeType.EliteCombat:
                        mode = ReplayBattleMode.RunEliteCombat;
                        break;
                    case RunNodeType.BossCombat:
                        mode = ReplayBattleMode.RunBossCombat;
                        break;
                    default:
                        mode = ReplayBattleMode.RunCombat;
                        break;
                }
            }

            var heroStates = new List<ReplayRunHeroState>(runSnap.Squad != null ? runSnap.Squad.Count : 0);
            if (runSnap.Squad != null)
            {
                for (int i = 0; i < runSnap.Squad.Count; i++)
                {
                    RunHeroSnapshot h = runSnap.Squad[i];
                    if (h != null)
                    {
                        heroStates.Add(new ReplayRunHeroState(h.HeroId, h.DeploymentCoord, h.CurrentHp, h.MaxHp));
                    }
                }
            }

            RunEncounterDefinition enc = activeNode != null ? activeNode.Encounter : null;
            var runContext = new ReplayRunContext(
                runSnap.Seed,
                runSnap.ActiveNodeIndex,
                activeNode != null ? activeNode.NodeType : RunNodeType.Combat,
                enc != null ? enc.EncounterId : string.Empty,
                enc != null ? enc.Title : string.Empty,
                enc != null && enc.IsElite,
                enc != null && enc.IsBoss,
                heroStates,
                runSnap.AcquiredPowers);

            return FromBattleConfig(effectiveConfig, mode, runContext);
        }

        /// <summary>
        /// Materializes a fresh, independent <see cref="BattleConfig"/> clone for constructing a replay <see cref="BattleSession"/>.
        /// </summary>
        public BattleConfig CreateBattleConfig()
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            if (InitialCells != null)
            {
                for (int i = 0; i < InitialCells.Count; i++)
                {
                    ReplayBoardCellConfig cellCfg = InitialCells[i];
                    if (cellCfg != null && board.TryGetCell(cellCfg.Coord, out HexCellState cell))
                    {
                        cellCfg.ApplyToCell(cell);
                    }
                }
            }

            return new BattleConfig
            {
                Seed = Seed,
                EnergyPerTurn = EnergyPerTurn,
                CardsDrawnPerTurn = CardsDrawnPerTurn,
                MaxHandSize = MaxHandSize,
                EnvTowerIntervalTurns = EnvTowerIntervalTurns,
                EnvTowerTargetCount = EnvTowerTargetCount,
                MaxTurns = MaxTurns,
                EnableHeroPassives = EnableHeroPassives,
                ShuffleInitialDeck = ShuffleInitialDeck,
                InitialBoard = board,
                AllyDeployments = CopyArray(AllyDeployments),
                EnemyDeployments = CopyArray(EnemyDeployments),
                DeckCards = CloneCardDefinitions(DeckCards),
                HeroCatalogOverride = CloneHeroCatalog(HeroCatalogOverride),
                EnemyCatalogOverride = CloneEnemyCatalog(EnemyCatalogOverride),
                ExcludedTowerCoords = CopyArray(ExcludedTowerCoords),
                ActivePowerIds = CopyArray(ActivePowerIds),
                InitialAllyHpOverrides = CloneHpOverrides(InitialAllyHpOverrides)
            };
        }

        /// <summary>
        /// Validates structural soundness of this initial config without throwing.
        /// </summary>
        public bool TryValidate(out string error)
        {
            if (EnergyPerTurn < 0)
            {
                error = "EnergyPerTurn cannot be negative.";
                return false;
            }

            if (MaxHandSize < 1)
            {
                error = "MaxHandSize must be at least 1.";
                return false;
            }

            if (CardsDrawnPerTurn < 0)
            {
                error = "CardsDrawnPerTurn cannot be negative.";
                return false;
            }

            if (AllyDeployments == null || AllyDeployments.Count == 0)
            {
                error = "AllyDeployments cannot be null or empty.";
                return false;
            }

            if (EnemyDeployments == null || EnemyDeployments.Count == 0)
            {
                error = "EnemyDeployments cannot be null or empty.";
                return false;
            }

            if (DeckCards == null)
            {
                error = "DeckCards cannot be null.";
                return false;
            }

            for (int i = 0; i < DeckCards.Count; i++)
            {
                if (DeckCards[i] == null)
                {
                    error = $"DeckCards contains null definition at index {i}.";
                    return false;
                }
            }

            HexBoard board = HexBoard.CreateDemo20Board();
            if (InitialCells != null)
            {
                for (int i = 0; i < InitialCells.Count; i++)
                {
                    ReplayBoardCellConfig cellCfg = InitialCells[i];
                    if (cellCfg == null)
                    {
                        error = $"InitialCells contains null entry at index {i}.";
                        return false;
                    }
                    if (!board.TryGetCell(cellCfg.Coord, out HexCellState cell))
                    {
                        error = $"InitialCells contains out-of-board coord {cellCfg.Coord} at index {i}.";
                        return false;
                    }
                    cellCfg.ApplyToCell(cell);
                }
            }

            IReadOnlyDictionary<string, HeroDefinition> heroCatalog = HeroCatalogOverride ?? HeroCatalog.ById;
            DeploymentValidationResult deployRes = DeploymentValidator.Validate(board, AllyDeployments, heroCatalog);
            if (!deployRes.IsValid)
            {
                error = $"Invalid Ally deployment: {deployRes.Message}";
                return false;
            }

            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalog = EnemyCatalogOverride ?? EnemyCatalog.ById;
            var seenEnemyCoords = new HashSet<HexCoord>();
            for (int i = 0; i < EnemyDeployments.Count; i++)
            {
                EnemyDeploymentSlot slot = EnemyDeployments[i];
                if (string.IsNullOrWhiteSpace(slot.EnemyId) || !enemyCatalog.ContainsKey(slot.EnemyId))
                {
                    error = $"Unknown enemy id '{slot.EnemyId}' at index {i}.";
                    return false;
                }

                if (!board.IsValidCoord(slot.Coord) || !board.IsEnemySide(slot.Coord))
                {
                    error = $"Enemy coord {slot.Coord} at index {i} must be on Enemy side (X > 0).";
                    return false;
                }

                if (!seenEnemyCoords.Add(slot.Coord))
                {
                    error = $"Duplicate enemy coord {slot.Coord} at index {i}.";
                    return false;
                }

                HexCellState cell = board.GetCell(slot.Coord);
                if (cell.IsLocked || cell.HasOccupantUnit || cell.HasSpawnedObject)
                {
                    error = $"Enemy coord {slot.Coord} at index {i} is locked or occupied.";
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }

        private static IReadOnlyList<ReplayBoardCellConfig> CloneCellList(IReadOnlyList<ReplayBoardCellConfig> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.AsReadOnly(Array.Empty<ReplayBoardCellConfig>());
            }

            var copy = new List<ReplayBoardCellConfig>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                ReplayBoardCellConfig c = source[i];
                if (c != null)
                {
                    copy.Add(new ReplayBoardCellConfig(
                        c.Coord,
                        c.CellId,
                        c.Element,
                        c.Level,
                        c.IsLocked,
                        c.PreventCardTurns,
                        c.DoubleEffectTurns,
                        c.Trap,
                        c.Spirit,
                        c.Structure,
                        c.CustomTerrain));
                }
            }
            return copy.AsReadOnly();
        }

        private static T[] CopyArray<T>(IReadOnlyList<T> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<T>();
            }

            var arr = new T[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                arr[i] = source[i];
            }
            return arr;
        }

        private static DualPurposeCardDefinition[] CloneCardDefinitions(IReadOnlyList<DualPurposeCardDefinition> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<DualPurposeCardDefinition>();
            }

            var arr = new DualPurposeCardDefinition[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                DualPurposeCardDefinition c = source[i];
                if (c == null)
                {
                    arr[i] = null;
                    continue;
                }

                UnitHalfDefinition uh = CloneUnitHalf(c.UnitHalf);
                TerrainHalfDefinition th = CloneTerrainHalf(c.TerrainHalf);
                arr[i] = new DualPurposeCardDefinition(
                    c.CardId,
                    c.Title,
                    uh,
                    th,
                    c.IsDefaultPair,
                    c.EnergyCost,
                    c.BurnOnResolve);
            }
            return arr;
        }

        internal static UnitHalfDefinition CloneUnitHalf(UnitHalfDefinition u)
        {
            if (u == null) return null;
            return new UnitHalfDefinition(
                u.HalfId,
                u.Name,
                u.Description,
                u.IconKey,
                u.Star,
                u.EnergyCost,
                u.TargetSide,
                u.EffectKind,
                u.ActivationAttack,
                u.TriggersStarSkill,
                u.TriggersSunSkill,
                u.IsAoe,
                u.TriggersDoubleAction,
                u.CleanseDebuffs,
                u.ScalesWithAdjacentTerrain,
                u.ParamA,
                u.ParamB,
                u.ParamC,
                u.StatusId,
                u.StatusDurationTurns);
        }

        internal static TerrainHalfDefinition CloneTerrainHalf(TerrainHalfDefinition t)
        {
            if (t == null) return null;
            return new TerrainHalfDefinition(
                t.HalfId,
                t.Name,
                t.Description,
                t.IconKey,
                t.Star,
                t.EnergyCost,
                t.TargetMode,
                t.ActionCategory,
                t.TransformElement,
                t.DisallowPlainCell,
                t.LocksCell,
                t.IsAoe,
                t.DurationTurns,
                t.ParamA,
                t.ParamB,
                t.ParamC);
        }

        private static IReadOnlyDictionary<string, HeroDefinition> CloneHeroCatalog(IReadOnlyDictionary<string, HeroDefinition> source)
        {
            if (source == null) return null;

            var dict = new Dictionary<string, HeroDefinition>(source.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, HeroDefinition> kvp in source)
            {
                if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                {
                    dict[kvp.Key] = CloneHeroDefinition(kvp.Value);
                }
            }
            return new ReadOnlyDictionary<string, HeroDefinition>(dict);
        }

        private static IReadOnlyDictionary<string, int> CloneHpOverrides(IReadOnlyDictionary<string, int> source)
        {
            if (source == null) return null;

            var dict = new Dictionary<string, int>(source.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> kvp in source)
            {
                if (!string.IsNullOrEmpty(kvp.Key))
                {
                    dict[kvp.Key] = kvp.Value;
                }
            }
            return new ReadOnlyDictionary<string, int>(dict);
        }

        internal static HeroDefinition CloneHeroDefinition(HeroDefinition h)
        {
            return CloneHeroDefinitionWithMaxHp(h, h.MaxHp);
        }

        internal static HeroDefinition CloneHeroDefinitionWithMaxHp(HeroDefinition h, int maxHp)
        {
            if (h == null) return null;
            return new HeroDefinition(
                h.Id,
                h.Name,
                h.Role,
                h.Element,
                h.Stars,
                maxHp,
                h.Atk,
                h.Spd,
                h.Eql,
                h.StartingBlock,
                h.DefaultAction,
                h.AttackType,
                CloneHeroSkill(h.PassiveSkill),
                CloneHeroSkill(h.StarSkill),
                CloneHeroSkill(h.SunSkill),
                h.Lore);
        }

        internal static HeroSkillDefinition CloneHeroSkill(HeroSkillDefinition s)
        {
            if (s == null) return null;
            return new HeroSkillDefinition(
                s.SkillId,
                s.Name,
                s.Description,
                s.Kind,
                s.TargetSide,
                s.AttackType,
                s.BaseDamage,
                s.BlockAmount,
                s.HealAmount,
                s.StatusId,
                s.StatusTurns,
                s.HealPercentMaxHp,
                s.StatusValue,
                s.HitCount,
                s.SecondaryParam);
        }

        private static IReadOnlyDictionary<string, EnemyDefinition> CloneEnemyCatalog(IReadOnlyDictionary<string, EnemyDefinition> source)
        {
            if (source == null) return null;

            var dict = new Dictionary<string, EnemyDefinition>(source.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, EnemyDefinition> kvp in source)
            {
                if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                {
                    dict[kvp.Key] = CloneEnemyDefinition(kvp.Value);
                }
            }
            return new ReadOnlyDictionary<string, EnemyDefinition>(dict);
        }

        internal static EnemyDefinition CloneEnemyDefinition(EnemyDefinition e)
        {
            if (e == null) return null;
            var steps = new EnemyIntentStep[e.IntentPattern.Count];
            for (int i = 0; i < e.IntentPattern.Count; i++)
            {
                EnemyIntentStep st = e.IntentPattern[i];
                steps[i] = new EnemyIntentStep(
                    st.Kind,
                    st.Damage,
                    st.Block,
                    st.StatusType,
                    st.StatusValue,
                    st.StatusTurns,
                    st.IsAoe);
            }

            return new EnemyDefinition(
                e.Id,
                e.Name,
                e.Role,
                e.Element,
                e.Stars,
                e.MaxHp,
                e.Atk,
                e.Spd,
                e.StartingBlock,
                e.IsBoss,
                steps);
        }
    }

    /// <summary>
    /// Single valid, successfully executed player command recorded in sequence.
    /// </summary>
    public sealed class ReplayActionRecord
    {
        public int SequenceIndex { get; }
        public int Turn { get; }
        public ReplayCommandType CommandType { get; }
        public string CardInstanceId { get; }
        public string CardId { get; }
        public CardHalfType? PlayedHalf { get; }
        public HexCoord TargetCoord { get; }
        public string SourceUnitId { get; }
        public ulong ExpectedPostCommandHash { get; }
        public BattleOutcome PostCommandOutcome { get; }

        public ReplayActionRecord(
            int sequenceIndex,
            int turn,
            ReplayCommandType commandType,
            string cardInstanceId = null,
            string cardId = null,
            CardHalfType? playedHalf = null,
            HexCoord targetCoord = default(HexCoord),
            string sourceUnitId = null,
            ulong expectedPostCommandHash = 0UL,
            BattleOutcome postCommandOutcome = BattleOutcome.Ongoing)
        {
            SequenceIndex = sequenceIndex;
            Turn = turn;
            CommandType = commandType;
            CardInstanceId = cardInstanceId ?? string.Empty;
            CardId = cardId ?? string.Empty;
            PlayedHalf = playedHalf;
            TargetCoord = targetCoord;
            SourceUnitId = sourceUnitId ?? string.Empty;
            ExpectedPostCommandHash = expectedPostCommandHash;
            PostCommandOutcome = postCommandOutcome;
        }
    }

    /// <summary>
    /// Per-turn state hash checkpoint recorded at the end of each turn (or battle-ending command).
    /// </summary>
    public sealed class ReplayTurnCheckpoint
    {
        public int Turn { get; }
        public BattleOutcome OutcomeAfterTurn { get; }
        public ulong PostTurnHash { get; }
        public int CommandEndIndex { get; }

        public ReplayTurnCheckpoint(int turn, BattleOutcome outcomeAfterTurn, ulong postTurnHash, int commandEndIndex)
        {
            Turn = turn;
            OutcomeAfterTurn = outcomeAfterTurn;
            PostTurnHash = postTurnHash;
            CommandEndIndex = commandEndIndex;
        }
    }

    /// <summary>
    /// Final per-unit state recorded at the end of the match for post-replay parity verification.
    /// </summary>
    public sealed class ReplayUnitEndState
    {
        public string UnitId { get; }
        public BattleSide Side { get; }
        public int LiveHp { get; }
        public int MaxHp { get; }
        public int Block { get; }
        public bool IsAlive { get; }
        public HexCoord Coord { get; }

        public ReplayUnitEndState(
            string unitId,
            BattleSide side,
            int liveHp,
            int maxHp,
            int block,
            bool isAlive,
            HexCoord coord)
        {
            UnitId = unitId ?? string.Empty;
            Side = side;
            LiveHp = liveHp;
            MaxHp = maxHp;
            Block = block;
            IsAlive = isAlive;
            Coord = coord;
        }

        public static ReplayUnitEndState FromSnapshot(BattleUnitSnapshot unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            return new ReplayUnitEndState(
                unit.UnitId,
                unit.Side,
                unit.LiveHp,
                unit.MaxHp,
                unit.Block,
                unit.IsAlive,
                unit.Coord);
        }
    }

    /// <summary>
    /// Complete, self-contained Pure C# Last-Match Replay payload.
    /// </summary>
    public sealed class BattleReplayLog
    {
        public const string CurrentSchemaVersion = "1.0.0";

        public string SchemaVersion { get; }
        public string MatchId { get; }
        public long CreatedAtUtcTicks { get; }
        public ReplayInitialConfig InitialConfig { get; }
        public ulong InitialStateHash { get; }
        public IReadOnlyList<ReplayActionRecord> Actions { get; }
        public IReadOnlyList<ReplayTurnCheckpoint> TurnCheckpoints { get; }
        public IReadOnlyList<BattleStateSnapshot> TurnSnapshots { get; }
        public BattleOutcome FinalOutcome { get; }
        public int FinalTurn { get; }
        public ulong FinalStateHash { get; }
        public IReadOnlyList<ReplayUnitEndState> FinalUnitStates { get; }

        public BattleReplayLog(
            string matchId,
            ReplayInitialConfig initialConfig,
            ulong initialStateHash,
            IReadOnlyList<ReplayActionRecord> actions,
            IReadOnlyList<ReplayTurnCheckpoint> turnCheckpoints,
            BattleOutcome finalOutcome,
            int finalTurn,
            ulong finalStateHash,
            IReadOnlyList<ReplayUnitEndState> finalUnitStates,
            IReadOnlyList<BattleStateSnapshot> turnSnapshots = null,
            string schemaVersion = CurrentSchemaVersion,
            long createdAtUtcTicks = 0L)
        {
            SchemaVersion = string.IsNullOrEmpty(schemaVersion) ? CurrentSchemaVersion : schemaVersion;
            MatchId = string.IsNullOrEmpty(matchId) ? "MATCH_LOCAL" : matchId;
            CreatedAtUtcTicks = createdAtUtcTicks > 0 ? createdAtUtcTicks : DateTime.UtcNow.Ticks;
            InitialConfig = initialConfig;
            InitialStateHash = initialStateHash;
            Actions = actions ?? Array.Empty<ReplayActionRecord>();
            TurnCheckpoints = turnCheckpoints ?? Array.Empty<ReplayTurnCheckpoint>();
            TurnSnapshots = turnSnapshots ?? Array.Empty<BattleStateSnapshot>();
            FinalOutcome = finalOutcome;
            FinalTurn = finalTurn;
            FinalStateHash = finalStateHash;
            FinalUnitStates = finalUnitStates ?? Array.Empty<ReplayUnitEndState>();
        }

        public string ToJson()
        {
            return ReplayJsonSerializer.Serialize(this);
        }
    }

    /// <summary>
    /// Turn-by-turn hash verification record produced during replay playback.
    /// </summary>
    public sealed class ReplayTurnVerification
    {
        public int Turn { get; }
        public ulong ExpectedHash { get; }
        public ulong ActualHash { get; }
        public bool Matched => ExpectedHash == ActualHash;
        public BattleOutcome ExpectedOutcome { get; }
        public BattleOutcome ActualOutcome { get; }

        public ReplayTurnVerification(
            int turn,
            ulong expectedHash,
            ulong actualHash,
            BattleOutcome expectedOutcome,
            BattleOutcome actualOutcome)
        {
            Turn = turn;
            ExpectedHash = expectedHash;
            ActualHash = actualHash;
            ExpectedOutcome = expectedOutcome;
            ActualOutcome = actualOutcome;
        }
    }

    /// <summary>
    /// Options controlling strictness of replay playback verification.
    /// </summary>
    public sealed class ReplayPlaybackOptions
    {
        public bool RequireNonEmptyActions { get; set; } = true;
        public bool VerifyStepHashes { get; set; } = true;
        public bool VerifyTurnCheckpoints { get; set; } = true;
        public bool VerifyFinalUnitStates { get; set; } = true;
    }

    /// <summary>
    /// Result of executing a single replay step (or step-to-turn) on <see cref="BattleReplayPlayer"/>.
    /// </summary>
    public sealed class ReplayStepResult
    {
        public bool Success { get; }
        public ReplayFailureReason FailureReason { get; }
        public string Message { get; }
        public int StepIndex { get; }
        public int Turn { get; }
        public ReplayCommandType? ExecutedCommand { get; }
        public CardPlayFailureReason CardFailureReason { get; }
        public ulong ExpectedHash { get; }
        public ulong ActualHash { get; }
        public BattleOutcome OutcomeAfterStep { get; }
        public bool IsReplayCompleted { get; }

        private ReplayStepResult(
            bool success,
            ReplayFailureReason failureReason,
            string message,
            int stepIndex,
            int turn,
            ReplayCommandType? executedCommand,
            CardPlayFailureReason cardFailureReason,
            ulong expectedHash,
            ulong actualHash,
            BattleOutcome outcomeAfterStep,
            bool isReplayCompleted)
        {
            Success = success;
            FailureReason = failureReason;
            Message = message ?? string.Empty;
            StepIndex = stepIndex;
            Turn = turn;
            ExecutedCommand = executedCommand;
            CardFailureReason = cardFailureReason;
            ExpectedHash = expectedHash;
            ActualHash = actualHash;
            OutcomeAfterStep = outcomeAfterStep;
            IsReplayCompleted = isReplayCompleted;
        }

        public static ReplayStepResult Ok(
            int stepIndex,
            int turn,
            ReplayCommandType executedCommand,
            ulong actualHash,
            BattleOutcome outcomeAfterStep,
            bool isReplayCompleted)
        {
            return new ReplayStepResult(
                true,
                ReplayFailureReason.None,
                string.Empty,
                stepIndex,
                turn,
                executedCommand,
                CardPlayFailureReason.None,
                actualHash,
                actualHash,
                outcomeAfterStep,
                isReplayCompleted);
        }

        public static ReplayStepResult OkNoOp(
            int stepIndex,
            int turn,
            ulong actualHash,
            BattleOutcome currentOutcome,
            bool isReplayCompleted,
            string message = "")
        {
            return new ReplayStepResult(
                true,
                ReplayFailureReason.None,
                message,
                stepIndex,
                turn,
                null,
                CardPlayFailureReason.None,
                actualHash,
                actualHash,
                currentOutcome,
                isReplayCompleted);
        }

        public static ReplayStepResult Fail(
            ReplayFailureReason reason,
            string message,
            int stepIndex = -1,
            int turn = -1,
            ReplayCommandType? executedCommand = null,
            CardPlayFailureReason cardFailureReason = CardPlayFailureReason.None,
            ulong expectedHash = 0UL,
            ulong actualHash = 0UL,
            BattleOutcome outcomeAfterStep = BattleOutcome.Ongoing)
        {
            return new ReplayStepResult(
                false,
                reason,
                message,
                stepIndex,
                turn,
                executedCommand,
                cardFailureReason,
                expectedHash,
                actualHash,
                outcomeAfterStep,
                false);
        }
    }

    /// <summary>
    /// Full diagnostic verification report produced by <see cref="BattleReplayPlayer.PlayAll"/> or factory validation.
    /// </summary>
    public sealed class ReplayVerificationResult
    {
        public bool Success { get; }
        public ReplayFailureReason FailureReason { get; }
        public string Message { get; }
        public int FailedStepIndex { get; }
        public int FailedTurn { get; }
        public CardPlayFailureReason CardFailureReason { get; }
        public ulong ExpectedHash { get; }
        public ulong ActualHash { get; }
        public BattleOutcome ExpectedOutcome { get; }
        public BattleOutcome ActualOutcome { get; }
        public int ExpectedTurn { get; }
        public int ActualTurn { get; }
        public int StepsExecuted { get; }
        public int TotalSteps { get; }
        public IReadOnlyList<ReplayTurnVerification> TurnVerifications { get; }
        public BattleStateSnapshot FinalSnapshot { get; }

        private ReplayVerificationResult(
            bool success,
            ReplayFailureReason failureReason,
            string message,
            int failedStepIndex,
            int failedTurn,
            CardPlayFailureReason cardFailureReason,
            ulong expectedHash,
            ulong actualHash,
            BattleOutcome expectedOutcome,
            BattleOutcome actualOutcome,
            int expectedTurn,
            int actualTurn,
            int stepsExecuted,
            int totalSteps,
            IReadOnlyList<ReplayTurnVerification> turnVerifications,
            BattleStateSnapshot finalSnapshot)
        {
            Success = success;
            FailureReason = failureReason;
            Message = message ?? string.Empty;
            FailedStepIndex = failedStepIndex;
            FailedTurn = failedTurn;
            CardFailureReason = cardFailureReason;
            ExpectedHash = expectedHash;
            ActualHash = actualHash;
            ExpectedOutcome = expectedOutcome;
            ActualOutcome = actualOutcome;
            ExpectedTurn = expectedTurn;
            ActualTurn = actualTurn;
            StepsExecuted = stepsExecuted;
            TotalSteps = totalSteps;
            TurnVerifications = turnVerifications ?? Array.Empty<ReplayTurnVerification>();
            FinalSnapshot = finalSnapshot;
        }

        public static ReplayVerificationResult Ok(
            int stepsExecuted,
            int totalSteps,
            BattleOutcome outcome,
            int turn,
            ulong stateHash,
            IReadOnlyList<ReplayTurnVerification> turnVerifications,
            BattleStateSnapshot finalSnapshot)
        {
            return new ReplayVerificationResult(
                true,
                ReplayFailureReason.None,
                "Replay verified successfully.",
                -1,
                -1,
                CardPlayFailureReason.None,
                stateHash,
                stateHash,
                outcome,
                outcome,
                turn,
                turn,
                stepsExecuted,
                totalSteps,
                turnVerifications,
                finalSnapshot);
        }

        public static ReplayVerificationResult Fail(
            ReplayFailureReason reason,
            string message,
            int failedStepIndex = -1,
            int failedTurn = -1,
            CardPlayFailureReason cardFailureReason = CardPlayFailureReason.None,
            ulong expectedHash = 0UL,
            ulong actualHash = 0UL,
            BattleOutcome expectedOutcome = BattleOutcome.Ongoing,
            BattleOutcome actualOutcome = BattleOutcome.Ongoing,
            int expectedTurn = 0,
            int actualTurn = 0,
            int stepsExecuted = 0,
            int totalSteps = 0,
            IReadOnlyList<ReplayTurnVerification> turnVerifications = null,
            BattleStateSnapshot finalSnapshot = null)
        {
            return new ReplayVerificationResult(
                false,
                reason,
                message,
                failedStepIndex,
                failedTurn,
                cardFailureReason,
                expectedHash,
                actualHash,
                expectedOutcome,
                actualOutcome,
                expectedTurn,
                actualTurn,
                stepsExecuted,
                totalSteps,
                turnVerifications,
                finalSnapshot);
        }
    }
}
