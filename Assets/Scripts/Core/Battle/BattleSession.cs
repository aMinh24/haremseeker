using System;
using System.Collections.Generic;
using Game.Core.Run;

namespace Game.Core
{
    /// <summary>
    /// Pure C#, fully deterministic local battle session implementing the DEMO-01 turn loop:
    /// Enemy Intent preview -> Player Turn (3 Energy, draw up to 4 with deterministic reshuffle, instant card play)
    /// -> End Turn (discard remaining hand, execute alive Enemy intents, Resonance Tower tick, end-of-turn ticks)
    /// -> Victory / Defeat / Draw evaluation.
    /// </summary>
    public sealed class BattleSession : IBattleSession
    {
        private sealed class StatusEntry
        {
            public BattleStatusType Type { get; }
            public int RemainingTurns { get; set; }
            public int Value { get; set; }

            public StatusEntry(BattleStatusType type, int remainingTurns, int value)
            {
                Type = type;
                RemainingTurns = remainingTurns;
                Value = value;
            }
        }

        private readonly struct PendingBlockBonus
        {
            public int Amount { get; }
            public string SourceId { get; }

            public PendingBlockBonus(int amount, string sourceId)
            {
                Amount = amount;
                SourceId = sourceId;
            }
        }

        private sealed class UnitState
        {
            public string UnitId { get; }
            public string DefinitionId { get; }
            public string Name { get; }
            public string Role { get; }
            public BattleSide Side { get; }
            public ElementType Element { get; }
            public int Stars { get; }
            public bool IsBoss { get; }
            public bool IsSubUnit { get; }
            public HexCoord Coord { get; set; }
            public int BaseMaxHp { get; }
            public int LiveHp { get; set; }
            public int Block { get; set; }
            public int BaseAtk { get; }
            public int BaseSpd { get; }
            public ActionType DefaultAction { get; }
            public AttackType AttackType { get; }
            public HeroDefinition HeroDef { get; }
            public EnemyDefinition EnemyDef { get; }
            public Dictionary<BattleStatusType, StatusEntry> Statuses { get; } = new Dictionary<BattleStatusType, StatusEntry>();
            public List<PendingBlockBonus> PendingCarryOverBlocks { get; } = new List<PendingBlockBonus>();

            public bool IsAlive => LiveHp > 0;

            public UnitState(string unitId, HeroDefinition hero, HexCoord coord, bool isSubUnit = false)
            {
                UnitId = unitId;
                DefinitionId = hero.Id;
                Name = hero.Name;
                Role = hero.Role;
                Side = BattleSide.Ally;
                Element = hero.Element;
                Stars = hero.Stars;
                IsBoss = false;
                IsSubUnit = isSubUnit;
                Coord = coord;
                BaseMaxHp = Math.Max(1, hero.MaxHp);
                LiveHp = BaseMaxHp;
                Block = Math.Max(0, hero.StartingBlock);
                BaseAtk = Math.Max(1, hero.Atk);
                BaseSpd = Math.Max(0, hero.Spd);
                DefaultAction = hero.DefaultAction;
                AttackType = hero.AttackType;
                HeroDef = hero;
                SyncBlockStatus(this);
            }

            public UnitState(string unitId, EnemyDefinition enemy, HexCoord coord, bool isSubUnit = false)
            {
                UnitId = unitId;
                DefinitionId = enemy.Id;
                Name = enemy.Name;
                Role = enemy.Role;
                Side = BattleSide.Enemy;
                Element = enemy.Element;
                Stars = enemy.Stars;
                IsBoss = enemy.IsBoss;
                IsSubUnit = isSubUnit;
                Coord = coord;
                BaseMaxHp = Math.Max(1, enemy.MaxHp);
                LiveHp = BaseMaxHp;
                Block = Math.Max(0, enemy.StartingBlock);
                BaseAtk = Math.Max(1, enemy.Atk);
                BaseSpd = Math.Max(0, enemy.Spd);
                DefaultAction = ActionType.BasicAtk;
                AttackType = AttackType.Single;
                EnemyDef = enemy;
                SyncBlockStatus(this);
            }

            public bool HasStatus(BattleStatusType type)
            {
                return Statuses.ContainsKey(type);
            }

            public int GetStatusValue(BattleStatusType type)
            {
                return Statuses.TryGetValue(type, out StatusEntry entry) ? entry.Value : 0;
            }

            public int GetEffectiveMaxHp(HexBoard board)
            {
                TerrainModifierSummary terrain = BattleBoardQuery.ComputeStandingTerrainBonus(board, Coord, Stars);
                int bonusHp = terrain.BonusMaxHp > 0 ? (int)Math.Round(BaseMaxHp * terrain.BonusMaxHp / 100f) : 0;
                return Math.Max(1, BaseMaxHp + bonusHp);
            }

            public int GetEffectiveAtk(HexBoard board)
            {
                TerrainModifierSummary terrain = BattleBoardQuery.ComputeStandingTerrainBonus(board, Coord, Stars);
                int atk = BaseAtk + (terrain.BonusAtk != 0 ? (int)Math.Round(BaseAtk * terrain.BonusAtk / 100f) : 0);

                if (Statuses.TryGetValue(BattleStatusType.Warcry, out StatusEntry warcry))
                {
                    atk += warcry.Value > 0 ? warcry.Value : (int)Math.Round(BaseAtk * 0.25f);
                }

                if (Statuses.TryGetValue(BattleStatusType.Weak, out StatusEntry weak))
                {
                    int pct = weak.Value > 0 ? weak.Value : 25;
                    atk -= (int)Math.Round(BaseAtk * pct / 100f);
                }

                return Math.Max(1, atk);
            }

            public int GetEffectiveSpd(HexBoard board)
            {
                TerrainModifierSummary terrain = BattleBoardQuery.ComputeStandingTerrainBonus(board, Coord, Stars);
                int spd = BaseSpd + (terrain.BonusSpd != 0 ? (int)Math.Round(BaseSpd * terrain.BonusSpd / 100f) : 0);

                if (HasStatus(BattleStatusType.Haste))
                {
                    spd += (int)Math.Round(BaseSpd * 0.30f);
                }

                if (Statuses.TryGetValue(BattleStatusType.Slow, out StatusEntry slow))
                {
                    int pct = slow.Value > 0 ? slow.Value : 30;
                    spd -= (int)Math.Round(BaseSpd * pct / 100f);
                }

                return Math.Max(0, spd);
            }
        }

        private readonly BattleConfig _config;
        private readonly HexBoard _board;
        private readonly DeterministicRng _rng;
        private readonly List<UnitState> _allies = new List<UnitState>(3);
        private readonly List<UnitState> _enemies = new List<UnitState>(4);
        private readonly Dictionary<string, UnitState> _unitsById = new Dictionary<string, UnitState>(StringComparer.Ordinal);
        private readonly List<CardInstance> _drawPile = new List<CardInstance>();
        private readonly List<CardInstance> _hand = new List<CardInstance>();
        private readonly List<CardInstance> _discardPile = new List<CardInstance>();
        private readonly List<CardInstance> _burnedPile = new List<CardInstance>();
        private readonly List<EnemyIntentSnapshot> _currentIntents = new List<EnemyIntentSnapshot>();
        private readonly List<BattleLogEntry> _logEntries = new List<BattleLogEntry>();
        private readonly Dictionary<HexCoord, int> _lockedTileTurns = new Dictionary<HexCoord, int>();
        private readonly HashSet<HexCoord> _excludedTowerCoords = new HashSet<HexCoord>();
        private readonly HashSet<string> _activePowerIds = new HashSet<string>(StringComparer.Ordinal);

        private int _nextLogSeq = 1;
        private int _nextSubUnitSeq = 1;
        private bool _isResolvingVenomSpark;

        public ulong Seed { get; }
        public int Turn { get; private set; }
        public BattlePhase Phase { get; private set; }
        public BattleOutcome Outcome { get; private set; }
        public int Energy { get; private set; }
        public int MaxEnergy => _config.EnergyPerTurn;

        public int TurnsUntilTowerTick
        {
            get
            {
                if (_config.EnvTowerIntervalTurns <= 0)
                {
                    return 0;
                }

                int rem = _config.EnvTowerIntervalTurns - (Turn % _config.EnvTowerIntervalTurns);
                return rem == _config.EnvTowerIntervalTurns ? 0 : rem;
            }
        }

        public int DrawPileCount => _drawPile.Count;
        public int DiscardPileCount => _discardPile.Count;
        public int BurnedPileCount => _burnedPile.Count;

        public bool HasActivePower(string powerId)
        {
            return !string.IsNullOrEmpty(powerId) && _activePowerIds.Contains(powerId);
        }

        public IReadOnlyList<CardInstanceSnapshot> Hand
        {
            get
            {
                var list = new CardInstanceSnapshot[_hand.Count];
                for (int i = 0; i < _hand.Count; i++)
                {
                    list[i] = new CardInstanceSnapshot(_hand[i]);
                }
                return list;
            }
        }

        public IReadOnlyList<EnemyIntentSnapshot> EnemyIntents => _currentIntents.ToArray();
        public IReadOnlyList<BattleLogEntry> LogEntries => _logEntries.AsReadOnly();

        public event Action<BattleStateSnapshot> StateChanged;
        public event Action<IReadOnlyList<BattleLogEntry>> LogsAppended;

        /// <summary>
        /// Creates a standard 3v3 Quick Match session using DEMO-01 defaults.
        /// </summary>
        public static BattleSession CreateQuickMatch(
            ulong seed = 20261220UL,
            IReadOnlyList<DeploymentSlot> customAllyDeployments = null,
            IReadOnlyList<EnemyDeploymentSlot> customEnemyDeployments = null,
            IReadOnlyList<DualPurposeCardDefinition> customDeck = null)
        {
            BattleConfig config = BattleConfig.CreateQuickMatch(
                seed,
                customAllyDeployments,
                customEnemyDeployments,
                customDeck);
            return new BattleSession(config);
        }

        public BattleSession(BattleConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            if (_config.EnergyPerTurn < 0) throw new ArgumentOutOfRangeException(nameof(config), "EnergyPerTurn cannot be negative.");
            if (_config.MaxHandSize < 1) throw new ArgumentOutOfRangeException(nameof(config), "MaxHandSize must be at least 1.");
            if (_config.CardsDrawnPerTurn < 0) throw new ArgumentOutOfRangeException(nameof(config), "CardsDrawnPerTurn cannot be negative.");

            Seed = _config.Seed;
            _rng = new DeterministicRng(Seed);
            _board = CloneBoard(_config.InitialBoard);

            if (_config.ExcludedTowerCoords != null)
            {
                for (int i = 0; i < _config.ExcludedTowerCoords.Count; i++)
                {
                    _excludedTowerCoords.Add(_config.ExcludedTowerCoords[i]);
                }
            }

            if (_config.ActivePowerIds != null)
            {
                for (int i = 0; i < _config.ActivePowerIds.Count; i++)
                {
                    string powerId = _config.ActivePowerIds[i];
                    if (!string.IsNullOrWhiteSpace(powerId))
                    {
                        _activePowerIds.Add(powerId);
                    }
                }
            }

            IReadOnlyDictionary<string, HeroDefinition> heroCatalog = _config.HeroCatalogOverride ?? HeroCatalog.ById;
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalog = _config.EnemyCatalogOverride ?? EnemyCatalog.ById;

            IReadOnlyList<DeploymentSlot> allySlots = _config.AllyDeployments ?? BattleConfig.CreateDefaultAllySlots();
            DeploymentValidationResult deployResult = DeploymentValidator.Validate(_board, allySlots, heroCatalog);
            if (!deployResult.IsValid)
            {
                throw new ArgumentException($"Invalid Ally deployment: {deployResult.Message}", nameof(config));
            }

            IReadOnlyList<EnemyDeploymentSlot> enemySlots = _config.EnemyDeployments ?? EnemyCatalog.CreateQuickMatchSlots();
            ValidateEnemyDeployment(_board, enemySlots, enemyCatalog);

            // Spawn Allies
            for (int i = 0; i < allySlots.Count; i++)
            {
                DeploymentSlot slot = allySlots[i];
                HeroDefinition hero = heroCatalog[slot.HeroId];
                var unit = new UnitState(hero.Id, hero, slot.Coord);
                if (_config.InitialAllyHpOverrides != null &&
                    _config.InitialAllyHpOverrides.TryGetValue(unit.UnitId, out int hpOverride))
                {
                    int clampedHp = Math.Max(0, Math.Min(unit.BaseMaxHp, hpOverride));
                    unit.LiveHp = clampedHp;
                    if (unit.LiveHp <= 0)
                    {
                        unit.Block = 0;
                        unit.Statuses.Clear();
                    }
                }
                _allies.Add(unit);
                _unitsById.Add(unit.UnitId, unit);
                if (unit.IsAlive)
                {
                    _board.PlaceUnit(slot.Coord, unit.UnitId);
                }
            }

            // Spawn Enemies
            bool hasDuplicateEnemyId = HasDuplicateEnemyIds(enemySlots);
            for (int i = 0; i < enemySlots.Count; i++)
            {
                EnemyDeploymentSlot slot = enemySlots[i];
                EnemyDefinition enemy = enemyCatalog[slot.EnemyId];
                string runtimeId = hasDuplicateEnemyId ? $"{enemy.Id}_{i + 1:D2}" : enemy.Id;
                var unit = new UnitState(runtimeId, enemy, slot.Coord);
                _enemies.Add(unit);
                _unitsById.Add(unit.UnitId, unit);
                _board.PlaceUnit(slot.Coord, unit.UnitId);
            }

            // Initialize Deck
            IReadOnlyList<DualPurposeCardDefinition> deckDefs = _config.DeckCards ?? CardCatalog.DefaultCards;
            for (int i = 0; i < deckDefs.Count; i++)
            {
                DualPurposeCardDefinition def = deckDefs[i];
                if (def == null)
                {
                    throw new ArgumentException($"Null card definition at deck index {i}.", nameof(config));
                }
                _drawPile.Add(new CardInstance($"CI_{i + 1:D3}_{def.CardId}", def));
            }

            if (_config.ShuffleInitialDeck && _drawPile.Count > 1)
            {
                _rng.Shuffle(_drawPile);
            }

            Outcome = BattleOutcome.Ongoing;
            Turn = 1;
            Phase = BattlePhase.NotStarted;

            var initialLogs = new List<BattleLogEntry>();
            AppendLog(initialLogs, "SYSTEM", BattleLogAction.BattleStarted, detail: $"Seed={Seed}");

            if (!EvaluateEndCondition(initialLogs))
            {
                ApplyBattleStartPassives(initialLogs);
                BeginPlayerTurn(initialLogs);
            }
            FlushLogs(initialLogs);
        }

        public BattleStateSnapshot GetSnapshot()
        {
            var handSnap = new CardInstanceSnapshot[_hand.Count];
            for (int i = 0; i < _hand.Count; i++)
            {
                handSnap[i] = new CardInstanceSnapshot(_hand[i]);
            }

            var allySnaps = new BattleUnitSnapshot[_allies.Count];
            for (int i = 0; i < _allies.Count; i++)
            {
                allySnaps[i] = CreateUnitSnapshot(_allies[i]);
            }

            var enemySnaps = new BattleUnitSnapshot[_enemies.Count];
            for (int i = 0; i < _enemies.Count; i++)
            {
                enemySnaps[i] = CreateUnitSnapshot(_enemies[i]);
            }

            IReadOnlyList<HexCoord> allCoords = _board.GetAllCoords();
            var cellSnaps = new BattleCellSnapshot[allCoords.Count];
            for (int i = 0; i < allCoords.Count; i++)
            {
                HexCellState cell = _board.GetCell(allCoords[i]);
                cellSnaps[i] = new BattleCellSnapshot(
                    cell.Coord,
                    cell.Terrain != null ? cell.Terrain.CellId : TerrainCatalog.Plain.CellId,
                    cell.Element,
                    cell.Level,
                    cell.OccupantUnitId ?? string.Empty,
                    cell.IsLocked,
                    cell.PreventCardTurns,
                    cell.Trap != null,
                    cell.Spirit != null,
                    cell.Structure != null,
                    BattleBoardQuery.GetResonanceChainLength(_board, cell.Coord));
            }

            return new BattleStateSnapshot(
                Seed,
                Turn,
                Phase,
                Outcome,
                Energy,
                MaxEnergy,
                TurnsUntilTowerTick,
                _drawPile.Count,
                _discardPile.Count,
                _burnedPile.Count,
                handSnap,
                allySnaps,
                enemySnaps,
                _currentIntents.ToArray(),
                cellSnaps);
        }

        /// <summary>
        /// Computes a deterministic 64-bit FNV-1a checksum of the current battle state for replay verification.
        /// </summary>
        public ulong ComputeStateHash()
        {
            return BattleStateHasher.ComputeHash(GetSnapshot());
        }

        public CardPlayResult CanPlayCard(CardPlayRequest request)
        {
            if (request == null)
            {
                return CardPlayResult.Fail(CardPlayFailureReason.CardNotInHand, "CardPlayRequest cannot be null.", Energy, Outcome);
            }

            return ValidateCardRequest(request, out _, out _, out _, out _, out CardHalfType resolvedHalf)
                ? CardPlayResult.Ok(resolvedHalf, 0, Energy, Outcome, Array.Empty<BattleLogEntry>())
                : ValidateOnlyFailure(request);
        }

        public CardPlayResult PlayCard(string cardInstanceId, CardHalfType halfType, HexCoord targetCoord, string sourceUnitId = null)
        {
            return PlayCard(new CardPlayRequest(cardInstanceId, targetCoord, halfType, sourceUnitId));
        }

        public CardPlayResult PlayCard(string cardInstanceId, HexCoord targetCoord, string sourceUnitId = null)
        {
            return PlayCard(new CardPlayRequest(cardInstanceId, targetCoord, null, sourceUnitId));
        }

        public CardPlayResult PlayCard(CardPlayRequest request)
        {
            if (request == null)
            {
                return CardPlayResult.Fail(CardPlayFailureReason.CardNotInHand, "CardPlayRequest cannot be null.", Energy, Outcome);
            }

            if (!ValidateCardRequest(
                    request,
                    out CardInstance card,
                    out HexCellState targetCell,
                    out UnitState targetUnit,
                    out UnitState sourceAlly,
                    out CardHalfType resolvedHalf,
                    out CardPlayFailureReason failureReason,
                    out string failureMessage))
            {
                return CardPlayResult.Fail(failureReason, failureMessage, Energy, Outcome);
            }

            var turnLogs = new List<BattleLogEntry>();
            int cost = card.Definition.EnergyCost;
            Energy -= cost;
            _hand.Remove(card);

            AppendLog(
                turnLogs,
                sourceAlly != null ? sourceAlly.UnitId : "PLAYER",
                BattleLogAction.CardPlayed,
                targetId: targetUnit != null ? targetUnit.UnitId : targetCell.Coord.ToString(),
                targetCoord: targetCell.Coord,
                value: cost,
                detail: $"{card.Definition.CardId}:{resolvedHalf}");

            if (resolvedHalf == CardHalfType.Unit)
            {
                ResolveUnitHalf(card.Definition.UnitHalf, sourceAlly, targetUnit, turnLogs);
            }
            else
            {
                ResolveTerrainHalf(card.Definition.TerrainHalf, sourceAlly, targetCell, turnLogs);
            }

            if (card.Definition.BurnOnResolve)
            {
                _burnedPile.Add(card);
            }
            else
            {
                _discardPile.Add(card);
            }

            EvaluateEndCondition(turnLogs);
            FlushLogs(turnLogs);
            NotifyStateChanged();

            return CardPlayResult.Ok(resolvedHalf, cost, Energy, Outcome, turnLogs.AsReadOnly());
        }

        public EndTurnResult EndTurn()
        {
            if (Outcome != BattleOutcome.Ongoing || Phase == BattlePhase.Ended)
            {
                return EndTurnResult.Fail(
                    CardPlayFailureReason.BattleAlreadyEnded,
                    "Battle has already ended.",
                    Turn,
                    Outcome);
            }

            if (Phase != BattlePhase.PlayerTurn)
            {
                return EndTurnResult.Fail(
                    CardPlayFailureReason.BattleNotActive,
                    $"Cannot end turn during phase {Phase}.",
                    Turn,
                    Outcome);
            }

            int completedTurn = Turn;
            var logs = new List<BattleLogEntry>();

            // 1. Discard remaining non-retained hand cards
            DiscardRemainingHand();

            // 1b. Living Ally SubUnits perform their automatic default action
            ExecuteSubUnitActions(logs);
            if (EvaluateEndCondition(logs))
            {
                FlushLogs(logs);
                NotifyStateChanged();
                return EndTurnResult.Ok(completedTurn, Turn, Outcome, logs.AsReadOnly());
            }

            // 2. Enemy Turn (execute alive enemy actions matching their revealed Intents)
            Phase = BattlePhase.EnemyTurn;
            ExecuteEnemyTurn(logs);
            if (EvaluateEndCondition(logs))
            {
                FlushLogs(logs);
                NotifyStateChanged();
                return EndTurnResult.Ok(completedTurn, Turn, Outcome, logs.AsReadOnly());
            }

            // 3. Resonance Tower tick
            Phase = BattlePhase.TowerTick;
            if (_config.EnvTowerIntervalTurns > 0 && (Turn % _config.EnvTowerIntervalTurns == 0))
            {
                ExecuteResonanceTowerTick(logs);
                if (EvaluateEndCondition(logs))
                {
                    FlushLogs(logs);
                    NotifyStateChanged();
                    return EndTurnResult.Ok(completedTurn, Turn, Outcome, logs.AsReadOnly());
                }
            }

            // 4. End-of-Turn board/status/block ticks
            Phase = BattlePhase.EndOfTurnTick;
            ExecuteEndOfTurnTicks(logs);
            if (EvaluateEndCondition(logs))
            {
                FlushLogs(logs);
                NotifyStateChanged();
                return EndTurnResult.Ok(completedTurn, Turn, Outcome, logs.AsReadOnly());
            }

            // 5. Hard turn limit check (Draw)
            if (_config.MaxTurns > 0 && Turn >= _config.MaxTurns)
            {
                Outcome = BattleOutcome.Draw;
                Phase = BattlePhase.Ended;
                AppendLog(logs, "SYSTEM", BattleLogAction.BattleEnded, value: Turn, detail: "Draw:MaxTurnsReached");
                FlushLogs(logs);
                NotifyStateChanged();
                return EndTurnResult.Ok(completedTurn, Turn, Outcome, logs.AsReadOnly());
            }

            AppendLog(logs, "SYSTEM", BattleLogAction.TurnEnded, value: completedTurn);

            // 6. Advance turn -> compute new Intents -> set Energy = 3 -> draw up to 4
            Turn++;
            BeginPlayerTurn(logs);

            FlushLogs(logs);
            NotifyStateChanged();
            return EndTurnResult.Ok(completedTurn, Turn, Outcome, logs.AsReadOnly());
        }

        public EndTurnResult Forfeit()
        {
            if (Outcome != BattleOutcome.Ongoing || Phase == BattlePhase.Ended)
            {
                return EndTurnResult.Fail(
                    CardPlayFailureReason.BattleAlreadyEnded,
                    "Battle has already ended.",
                    Turn,
                    Outcome);
            }

            var logs = new List<BattleLogEntry>();
            Outcome = BattleOutcome.Defeat;
            Phase = BattlePhase.Ended;
            AppendLog(logs, "PLAYER", BattleLogAction.BattleEnded, value: Turn, detail: "Defeat:Forfeit");
            FlushLogs(logs);
            NotifyStateChanged();

            return EndTurnResult.Ok(Turn, Turn, Outcome, logs.AsReadOnly());
        }

        private void BeginPlayerTurn(List<BattleLogEntry> logs)
        {
            Phase = BattlePhase.EnemyIntent;
            AppendLog(logs, "SYSTEM", BattleLogAction.TurnStarted, value: Turn);

            ComputeEnemyIntents(logs);
            ApplyTurnStartPassives(logs);

            // Apply Start-of-Turn Earth Stand-on-Tile Block for living Allies
            for (int i = 0; i < _allies.Count; i++)
            {
                UnitState ally = _allies[i];
                if (!ally.IsAlive) continue;

                TerrainModifierSummary bonus = BattleBoardQuery.ComputeStandingTerrainBonus(_board, ally.Coord, ally.Stars);
                if (bonus.TerrainBlock > 0)
                {
                    AddBlock(ally, bonus.TerrainBlock, "TERRAIN_EARTH", logs);
                }
            }

            Energy = _config.EnergyPerTurn;
            AppendLog(logs, "PLAYER", BattleLogAction.EnergyChanged, value: Energy);

            int drawCount = _config.CardsDrawnPerTurn;
            int handLimit = _config.MaxHandSize;
            if (Turn == 1 && HasActivePower(PowerCatalog.QuickDraw.PowerId))
            {
                int extra = Math.Max(1, PowerCatalog.QuickDraw.ParamValue);
                drawCount += extra;
                handLimit += extra;
                AppendLog(logs, "POWER", BattleLogAction.PassiveTriggered, targetId: PowerCatalog.QuickDraw.PowerId, value: extra, detail: PowerCatalog.QuickDraw.Name);
            }

            DrawCards(drawCount, logs, handLimit);
            Phase = BattlePhase.PlayerTurn;
        }

        private void ApplyBattleStartPassives(List<BattleLogEntry> logs)
        {
            if (_config.EnableHeroPassives)
            {
                UnitState aurelia = FindLivingAllyByDefinition("HERO_01");
                if (aurelia != null)
                {
                    ApplyStatus(aurelia, BattleStatusType.Cover, value: 1, durationTurns: 2, sourceId: aurelia.UnitId, logs: logs);
                    AppendLog(logs, aurelia.UnitId, BattleLogAction.PassiveTriggered, targetId: aurelia.UnitId, value: 1, detail: "Bastion Counter (Cover)");
                }

                UnitState sylpha = FindLivingAllyByDefinition("HERO_05");
                if (sylpha != null)
                {
                    ApplyStatus(sylpha, BattleStatusType.Haste, value: 30, durationTurns: 2, sourceId: sylpha.UnitId, logs: logs);
                    AppendLog(logs, sylpha.UnitId, BattleLogAction.PassiveTriggered, targetId: sylpha.UnitId, value: 30, detail: "Gale Tempo (Haste)");
                }
            }

            if (HasActivePower(PowerCatalog.FirstShield.PowerId))
            {
                int blockAmt = PowerCatalog.FirstShield.ParamValue;
                int grantedCount = 0;
                for (int i = 0; i < _allies.Count; i++)
                {
                    UnitState ally = _allies[i];
                    if (!ally.IsAlive || ally.IsSubUnit) continue;
                    AddBlock(ally, blockAmt, PowerCatalog.FirstShield.PowerId, logs);
                    grantedCount++;
                }

                if (grantedCount > 0)
                {
                    AppendLog(logs, "POWER", BattleLogAction.PassiveTriggered, targetId: PowerCatalog.FirstShield.PowerId, value: blockAmt, detail: PowerCatalog.FirstShield.Name);
                }
            }
        }

        private void ApplyTurnStartPassives(List<BattleLogEntry> logs)
        {
            if (!_config.EnableHeroPassives)
            {
                return;
            }

            // HERO_02 Passive (Fault Step): Upgrade 1 adjacent Lv1 tile to Lv2,
            // or if none at Lv1, set 1 adjacent neutral empty tile to Earth Lv1.
            UnitState kaira = FindLivingAllyByDefinition("HERO_02");
            if (kaira == null)
            {
                return;
            }

            var neighbors = new List<HexCoord>(_board.GetNeighbors(kaira.Coord, excludeLocked: true));
            neighbors.Sort(BattleBoardQuery.CompareCoords);

            for (int i = 0; i < neighbors.Count; i++)
            {
                HexCellState cell = _board.GetCell(neighbors[i]);
                if (cell.Element != ElementType.None && cell.Level == 1)
                {
                    _board.SetCellTerrain(cell.Coord, cell.Element, 2);
                    AppendLog(logs, kaira.UnitId, BattleLogAction.TerrainChanged, targetCoord: cell.Coord, value: 2, detail: $"{cell.Element} Lv2");
                    AppendLog(logs, kaira.UnitId, BattleLogAction.PassiveTriggered, targetCoord: cell.Coord, value: 2, detail: $"Fault Step (Upgrade {cell.Element} Lv2)");
                    NotifyTerrainChanged(cell.Coord, logs);
                    return;
                }
            }

            for (int i = 0; i < neighbors.Count; i++)
            {
                HexCellState cell = _board.GetCell(neighbors[i]);
                if (cell.Element == ElementType.None && !cell.IsLocked && !cell.HasOccupantUnit && !cell.HasSpawnedObject)
                {
                    _board.SetCellTerrain(cell.Coord, ElementType.Earth, 1);
                    AppendLog(logs, kaira.UnitId, BattleLogAction.TerrainChanged, targetCoord: cell.Coord, value: 1, detail: "Earth");
                    AppendLog(logs, kaira.UnitId, BattleLogAction.PassiveTriggered, targetCoord: cell.Coord, value: 1, detail: "Fault Step (Create Earth Lv1)");
                    NotifyTerrainChanged(cell.Coord, logs);
                    return;
                }
            }
        }

        private void ComputeEnemyIntents(List<BattleLogEntry> logs)
        {
            _currentIntents.Clear();
            for (int i = 0; i < _enemies.Count; i++)
            {
                UnitState enemy = _enemies[i];
                if (!enemy.IsAlive) continue;

                IReadOnlyList<EnemyIntentStep> pattern = enemy.EnemyDef.IntentPattern;
                EnemyIntentStep step = pattern[(Turn - 1) % pattern.Count];
                UnitState target = step.Damage > 0 && !step.IsAoe ? SelectEnemySingleTarget(enemy) : null;

                var intent = new EnemyIntentSnapshot(
                    enemy.UnitId,
                    enemy.Name,
                    enemy.Coord,
                    step.Kind,
                    step.Damage,
                    step.Block,
                    step.StatusType,
                    step.StatusTurns,
                    step.IsAoe,
                    target != null ? target.UnitId : string.Empty,
                    enemy.HasStatus(BattleStatusType.Daze),
                    step.StatusValue);

                _currentIntents.Add(intent);
                AppendLog(
                    logs,
                    enemy.UnitId,
                    BattleLogAction.IntentRevealed,
                    targetId: intent.TargetUnitId,
                    targetCoord: enemy.Coord,
                    value: intent.Damage,
                    detail: $"{intent.Kind}:Dmg={intent.Damage},Blk={intent.Block}");
            }
        }

        private void DrawCards(int count, List<BattleLogEntry> logs, int maxHandLimitOverride = -1)
        {
            int handLimit = maxHandLimitOverride > 0 ? maxHandLimitOverride : _config.MaxHandSize;
            for (int i = 0; i < count; i++)
            {
                if (_hand.Count >= handLimit)
                {
                    break;
                }

                if (_drawPile.Count == 0)
                {
                    if (_discardPile.Count == 0)
                    {
                        break;
                    }

                    ReshuffleDiscardIntoDraw(logs);
                }

                CardInstance drawn = _drawPile[0];
                _drawPile.RemoveAt(0);
                _hand.Add(drawn);
                AppendLog(logs, "PLAYER", BattleLogAction.CardDrawn, targetId: drawn.InstanceId, detail: drawn.Definition.CardId);
            }
        }

        private void ReshuffleDiscardIntoDraw(List<BattleLogEntry> logs)
        {
            int count = _discardPile.Count;
            _drawPile.AddRange(_discardPile);
            _discardPile.Clear();
            _rng.Shuffle(_drawPile);
            AppendLog(logs, "PLAYER", BattleLogAction.DeckReshuffled, value: count, detail: $"Reshuffled {count} cards");
        }

        private void DiscardRemainingHand()
        {
            for (int i = _hand.Count - 1; i >= 0; i--)
            {
                CardInstance card = _hand[i];
                if (!card.IsRetained)
                {
                    _hand.RemoveAt(i);
                    _discardPile.Add(card);
                }
            }
        }

        private CardPlayResult ValidateOnlyFailure(CardPlayRequest request)
        {
            if (request == null)
            {
                return CardPlayResult.Fail(CardPlayFailureReason.CardNotInHand, "CardPlayRequest cannot be null.", Energy, Outcome);
            }

            ValidateCardRequest(
                request,
                out _,
                out _,
                out _,
                out _,
                out _,
                out CardPlayFailureReason reason,
                out string message);
            return CardPlayResult.Fail(reason, message, Energy, Outcome);
        }

        private bool ValidateCardRequest(
            CardPlayRequest request,
            out CardInstance card,
            out HexCellState targetCell,
            out UnitState targetUnit,
            out UnitState sourceAlly,
            out CardHalfType resolvedHalf)
        {
            return ValidateCardRequest(
                request,
                out card,
                out targetCell,
                out targetUnit,
                out sourceAlly,
                out resolvedHalf,
                out _,
                out _);
        }

        private bool ValidateCardRequest(
            CardPlayRequest request,
            out CardInstance card,
            out HexCellState targetCell,
            out UnitState targetUnit,
            out UnitState sourceAlly,
            out CardHalfType resolvedHalf,
            out CardPlayFailureReason reason,
            out string message)
        {
            card = null;
            targetCell = null;
            targetUnit = null;
            sourceAlly = null;
            resolvedHalf = CardHalfType.Unit;
            reason = CardPlayFailureReason.None;
            message = string.Empty;

            if (Outcome != BattleOutcome.Ongoing || Phase == BattlePhase.Ended)
            {
                reason = CardPlayFailureReason.BattleAlreadyEnded;
                message = "Battle has already ended.";
                return false;
            }

            if (Phase != BattlePhase.PlayerTurn)
            {
                reason = CardPlayFailureReason.BattleNotActive;
                message = $"Cards can only be played during PlayerTurn (current: {Phase}).";
                return false;
            }

            card = FindCardInHand(request.CardInstanceId);
            if (card == null)
            {
                reason = CardPlayFailureReason.CardNotInHand;
                message = $"Card instance '{request.CardInstanceId}' is not in hand.";
                return false;
            }

            if (Energy < card.Definition.EnergyCost)
            {
                reason = CardPlayFailureReason.InsufficientEnergy;
                message = $"Insufficient Energy: need {card.Definition.EnergyCost}, have {Energy}.";
                return false;
            }

            if (!_board.TryGetCell(request.TargetCoord, out targetCell))
            {
                reason = CardPlayFailureReason.InvalidHexCoord;
                message = $"Coordinate {request.TargetCoord} is outside the 20-hex board.";
                return false;
            }

            if (targetCell.IsLocked)
            {
                reason = CardPlayFailureReason.CellLocked;
                message = $"Hex {request.TargetCoord} is locked.";
                return false;
            }

            if (targetCell.PreventCardTurns > 0)
            {
                reason = CardPlayFailureReason.CellPrevented;
                message = $"Hex {request.TargetCoord} prevents card targeting.";
                return false;
            }

            TryGetLivingUnitAt(request.TargetCoord, out targetUnit);
            resolvedHalf = request.PreferredHalf ?? (targetUnit != null ? CardHalfType.Unit : CardHalfType.Terrain);

            if (resolvedHalf == CardHalfType.Unit)
            {
                return ValidateUnitHalfTarget(card.Definition.UnitHalf, targetUnit, request.SourceUnitId, out sourceAlly, out reason, out message);
            }

            return ValidateTerrainHalfTarget(card.Definition.TerrainHalf, targetCell, targetUnit, request.SourceUnitId, out sourceAlly, out reason, out message);
        }

        private bool ValidateUnitHalfTarget(
            UnitHalfDefinition uh,
            UnitState targetUnit,
            string requestedSourceId,
            out UnitState sourceAlly,
            out CardPlayFailureReason reason,
            out string message)
        {
            sourceAlly = null;
            reason = CardPlayFailureReason.None;
            message = string.Empty;

            if (targetUnit == null || !targetUnit.IsAlive)
            {
                reason = CardPlayFailureReason.TargetMissingOrDead;
                message = "UnitHalf requires a living unit on the target hex.";
                return false;
            }

            if (targetUnit.IsSubUnit)
            {
                reason = CardPlayFailureReason.InvalidSourceUnit;
                message = "UnitHalf cannot target a summoned SubUnit.";
                return false;
            }

            bool expectsEnemy = uh.TargetSide == CombatTargetSide.Enemy;
            bool isEnemy = targetUnit.Side == BattleSide.Enemy;
            if (expectsEnemy != isEnemy)
            {
                reason = CardPlayFailureReason.WrongTargetFaction;
                message = expectsEnemy
                    ? $"Card half '{uh.HalfId}' requires an Enemy target, got Ally '{targetUnit.UnitId}'."
                    : $"Card half '{uh.HalfId}' requires an Ally target, got Enemy '{targetUnit.UnitId}'.";
                return false;
            }

            if (!ResolveSourceAlly(requestedSourceId, targetUnit.Side == BattleSide.Ally ? targetUnit : null, out sourceAlly, out reason, out message))
            {
                return false;
            }

            return true;
        }

        private bool ValidateTerrainHalfTarget(
            TerrainHalfDefinition th,
            HexCellState targetCell,
            UnitState unitOnCell,
            string requestedSourceId,
            out UnitState sourceAlly,
            out CardPlayFailureReason reason,
            out string message)
        {
            sourceAlly = null;
            reason = CardPlayFailureReason.None;
            message = string.Empty;

            if (th.TargetMode == CardTargetMode.EmptyTile)
            {
                if (unitOnCell != null || targetCell.HasSpawnedObject || targetCell.IsLocked)
                {
                    reason = CardPlayFailureReason.TileNotEmpty;
                    message = $"Terrain half '{th.HalfId}' requires an empty unoccupied hex.";
                    return false;
                }
            }

            if (th.DisallowPlainCell && targetCell.Element == ElementType.None)
            {
                reason = CardPlayFailureReason.PlainTileDisallowed;
                message = $"Terrain half '{th.HalfId}' cannot be played on a Plain tile.";
                return false;
            }

            if (th.ActionCategory == TerrainActionCategory.LevelUp)
            {
                if (targetCell.Element == ElementType.None || targetCell.Level >= 2)
                {
                    reason = CardPlayFailureReason.InvalidTerrainTarget;
                    message = $"Terrain upgrade requires an elemental Lv1 tile (got {targetCell.Element} Lv{targetCell.Level}).";
                    return false;
                }
            }

            if (th.ActionCategory == TerrainActionCategory.Displacement)
            {
                if (unitOnCell != null && unitOnCell.Side == BattleSide.Enemy)
                {
                    reason = CardPlayFailureReason.WrongTargetFaction;
                    message = "Tactical Swap cannot displace onto an Enemy-occupied tile.";
                    return false;
                }

                if (unitOnCell == null && targetCell.HasSpawnedObject)
                {
                    reason = CardPlayFailureReason.TileNotEmpty;
                    message = "Cannot swap onto a tile occupied by a trap, spirit, or structure.";
                    return false;
                }

                if (!ResolveDisplacementSourceAlly(requestedSourceId, unitOnCell, out sourceAlly, out reason, out message))
                {
                    return false;
                }

                return true;
            }

            ResolveSourceAlly(requestedSourceId, null, out sourceAlly, out _, out _);
            return true;
        }

        private bool ResolveSourceAlly(
            string requestedSourceId,
            UnitState preferredAlly,
            out UnitState sourceAlly,
            out CardPlayFailureReason reason,
            out string message)
        {
            reason = CardPlayFailureReason.None;
            message = string.Empty;

            if (!string.IsNullOrEmpty(requestedSourceId))
            {
                if (!_unitsById.TryGetValue(requestedSourceId, out UnitState found) || found.Side != BattleSide.Ally || !found.IsAlive || found.IsSubUnit)
                {
                    sourceAlly = null;
                    reason = CardPlayFailureReason.InvalidSourceUnit;
                    message = $"Requested source Ally '{requestedSourceId}' is invalid or dead.";
                    return false;
                }

                sourceAlly = found;
                return true;
            }

            if (preferredAlly != null && preferredAlly.Side == BattleSide.Ally && preferredAlly.IsAlive && !preferredAlly.IsSubUnit)
            {
                sourceAlly = preferredAlly;
                return true;
            }

            sourceAlly = FindBestLivingAlly();
            if (sourceAlly == null)
            {
                reason = CardPlayFailureReason.NoLivingSourceUnit;
                message = "No living Ally hero available.";
                return false;
            }

            return true;
        }

        private bool ResolveDisplacementSourceAlly(
            string requestedSourceId,
            UnitState unitOnTargetCell,
            out UnitState sourceAlly,
            out CardPlayFailureReason reason,
            out string message)
        {
            reason = CardPlayFailureReason.None;
            message = string.Empty;

            if (!string.IsNullOrEmpty(requestedSourceId))
            {
                if (!_unitsById.TryGetValue(requestedSourceId, out UnitState found) || found.Side != BattleSide.Ally || !found.IsAlive || found.IsSubUnit)
                {
                    sourceAlly = null;
                    reason = CardPlayFailureReason.InvalidSourceUnit;
                    message = $"Requested source Ally '{requestedSourceId}' is invalid or dead.";
                    return false;
                }

                if (unitOnTargetCell != null && ReferenceEquals(found, unitOnTargetCell))
                {
                    sourceAlly = null;
                    reason = CardPlayFailureReason.InvalidSourceUnit;
                    message = "Cannot swap a hero with itself.";
                    return false;
                }

                sourceAlly = found;
                return true;
            }

            // Pick frontmost living non-SubUnit ally not already on targetCell
            UnitState candidate = null;
            for (int i = 0; i < _allies.Count; i++)
            {
                UnitState ally = _allies[i];
                if (!ally.IsAlive || ally.IsSubUnit || ReferenceEquals(ally, unitOnTargetCell))
                {
                    continue;
                }

                if (candidate == null || ally.Coord.X > candidate.Coord.X ||
                    (ally.Coord.X == candidate.Coord.X && ally.Coord.Y > candidate.Coord.Y))
                {
                    candidate = ally;
                }
            }

            if (candidate == null)
            {
                sourceAlly = null;
                reason = CardPlayFailureReason.NoLivingSourceUnit;
                message = "No distinct living Ally hero available to swap or move.";
                return false;
            }

            sourceAlly = candidate;
            return true;
        }

        private void ResolveUnitHalf(UnitHalfDefinition uh, UnitState sourceAlly, UnitState target, List<BattleLogEntry> logs)
        {
            switch (uh.EffectKind)
            {
                case UnitHalfEffectKind.AddBlock:
                    AddBlock(target, uh.ParamA, sourceAlly.UnitId, logs);
                    break;

                case UnitHalfEffectKind.DirectDamage:
                    DealDamage(sourceAlly, target, uh.ParamA, ignoreElement: true, isTriggeredDamage: false, logs: logs);
                    break;

                case UnitHalfEffectKind.HealPercentMaxHp:
                {
                    int amount = Math.Max(1, (int)Math.Round(target.GetEffectiveMaxHp(_board) * uh.ParamA / 100f));
                    HealUnit(target, amount, sourceAlly.UnitId, logs);
                    break;
                }

                case UnitHalfEffectKind.BuffCriticalHaste:
                    ApplyStatus(target, BattleStatusType.Critical, uh.ParamA, uh.StatusDurationTurns, sourceAlly.UnitId, logs);
                    ApplyStatus(target, BattleStatusType.Haste, uh.ParamB, uh.StatusDurationTurns, sourceAlly.UnitId, logs);
                    break;

                case UnitHalfEffectKind.StarDial:
                    TriggerHeroSkill(target, target.HeroDef.StarSkill, logs);
                    TryTriggerDialEcho(target, logs);
                    break;

                case UnitHalfEffectKind.ConjureAdjacentTerrainDamage:
                {
                    int adjacentCount = BattleBoardQuery.CountAdjacentElementTiles(_board, sourceAlly.Coord, sourceAlly.Element);
                    int rawDamage = uh.ParamA + (uh.ParamB * adjacentCount);
                    DealDamage(sourceAlly, target, rawDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                    break;
                }

                case UnitHalfEffectKind.IronSkinBlockReflect:
                    AddBlock(target, uh.ParamA, sourceAlly.UnitId, logs);
                    ApplyStatus(target, BattleStatusType.Reflect, 30, uh.StatusDurationTurns, sourceAlly.UnitId, logs);
                    break;

                case UnitHalfEffectKind.DebuffControl:
                    if (uh.ParamA > 0)
                    {
                        DealDamage(sourceAlly, target, uh.ParamA, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                    }
                    if (target.IsAlive)
                    {
                        ApplyStatus(target, BattleStatusType.Slow, 30, uh.StatusDurationTurns, sourceAlly.UnitId, logs);
                        ApplyStatus(target, BattleStatusType.Weak, 25, uh.StatusDurationTurns, sourceAlly.UnitId, logs);
                    }
                    break;

                case UnitHalfEffectKind.CleanseInvincible:
                    CleanseDebuffs(target, sourceAlly.UnitId, logs);
                    ApplyStatus(target, BattleStatusType.Invincible, 1, uh.StatusDurationTurns, sourceAlly.UnitId, logs);
                    break;

                case UnitHalfEffectKind.DoubleTap:
                {
                    int repeats = Math.Max(1, uh.ParamA);
                    for (int i = 0; i < repeats && target.IsAlive && HasAnyLivingEnemy(); i++)
                    {
                        ExecuteHeroDefaultAction(target, logs);
                    }
                    break;
                }

                case UnitHalfEffectKind.SunDial:
                    TriggerHeroSkill(target, target.HeroDef.SunSkill, logs);
                    TryTriggerDialEcho(target, logs);
                    break;

                case UnitHalfEffectKind.RotCurseAoePoison:
                {
                    var targets = new List<UnitState> { target };
                    IReadOnlyList<HexCoord> neighbors = _board.GetNeighbors(target.Coord, excludeLocked: true);
                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        if (TryGetLivingUnitAt(neighbors[i], out UnitState neighborUnit) && neighborUnit.Side == BattleSide.Enemy)
                        {
                            targets.Add(neighborUnit);
                        }
                    }

                    for (int i = 0; i < targets.Count; i++)
                    {
                        ApplyStatus(targets[i], BattleStatusType.Poison, Math.Max(1, uh.ParamA), uh.StatusDurationTurns, sourceAlly.UnitId, logs);
                    }
                    break;
                }
            }
        }

        private void ResolveTerrainHalf(TerrainHalfDefinition th, UnitState sourceAlly, HexCellState targetCell, List<BattleLogEntry> logs)
        {
            HexCoord coord = targetCell.Coord;

            switch (th.ActionCategory)
            {
                case TerrainActionCategory.Transform:
                    if (th.TransformElement != ElementType.None)
                    {
                        _board.SetCellTerrain(coord, th.TransformElement, Math.Max(1, th.ParamA));
                        AppendLog(logs, "PLAYER", BattleLogAction.TerrainChanged, targetCoord: coord, value: 1, detail: th.TransformElement.ToString());
                        NotifyTerrainChanged(coord, logs);
                    }
                    else
                    {
                        ElementType shiftedElement = FindAdjacentHeroElement(coord);
                        int level = shiftedElement == ElementType.None ? 0 : 1;
                        _board.SetCellTerrain(coord, shiftedElement, level);
                        AppendLog(logs, "PLAYER", BattleLogAction.TerrainChanged, targetCoord: coord, value: level, detail: shiftedElement.ToString());
                        NotifyTerrainChanged(coord, logs);
                    }
                    break;

                case TerrainActionCategory.LevelUp:
                    _board.SetCellTerrain(coord, targetCell.Element, Math.Min(2, targetCell.Level + 1));
                    AppendLog(logs, "PLAYER", BattleLogAction.TerrainChanged, targetCoord: coord, value: targetCell.Level, detail: $"{targetCell.Element} Lv{targetCell.Level}");
                    NotifyTerrainChanged(coord, logs);
                    break;

                case TerrainActionCategory.Trap:
                    targetCell.Trap = new HexTrapState("BOMB_TRAP", 0, Math.Max(1, th.DurationTurns), th.ParamA);
                    AppendLog(logs, "PLAYER", BattleLogAction.TrapPlaced, targetCoord: coord, value: th.ParamA, detail: "BOMB_TRAP");
                    break;

                case TerrainActionCategory.LockOrBlock:
                    _board.SetCellLocked(coord, true);
                    _lockedTileTurns[coord] = Math.Max(1, th.DurationTurns);
                    AppendLog(logs, "PLAYER", BattleLogAction.CellLockChanged, targetCoord: coord, value: 1, detail: "Locked");
                    break;

                case TerrainActionCategory.Displacement:
                    MoveOrSwapAlly(sourceAlly, targetCell, logs);
                    break;

                case TerrainActionCategory.SummonSpirit:
                    targetCell.Spirit = new HexSpiritState(targetCell.Element, 0, Math.Max(1, th.DurationTurns));
                    AppendLog(logs, "PLAYER", BattleLogAction.SpiritSummoned, targetCoord: coord, value: th.DurationTurns, detail: targetCell.Element.ToString());
                    break;

                case TerrainActionCategory.Bombardment:
                {
                    var coordsToHit = new List<HexCoord> { coord };
                    IReadOnlyList<HexCoord> neighbors = _board.GetNeighbors(coord, excludeLocked: false);
                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        coordsToHit.Add(neighbors[i]);
                    }

                    for (int i = 0; i < coordsToHit.Count; i++)
                    {
                        if (TryGetLivingUnitAt(coordsToHit[i], out UnitState unit))
                        {
                            DealDamage(sourceAlly, unit, th.ParamA, ignoreElement: true, isTriggeredDamage: false, logs: logs);
                        }
                    }

                    _board.SetCellTerrain(coord, ElementType.None, 0);
                    AppendLog(logs, "PLAYER", BattleLogAction.TerrainChanged, targetCoord: coord, value: 0, detail: "None");
                    NotifyTerrainChanged(coord, logs);
                    break;
                }

                case TerrainActionCategory.Watchtower:
                    targetCell.Structure = new HexStructureState("WATCHTOWER", 0, Math.Max(1, th.DurationTurns));
                    AppendLog(logs, "PLAYER", BattleLogAction.WatchtowerPlaced, targetCoord: coord, value: th.DurationTurns, detail: "WATCHTOWER");
                    break;
            }
        }

        private void TriggerHeroSkill(UnitState caster, HeroSkillDefinition skill, List<BattleLogEntry> logs)
        {
            if (caster == null || !caster.IsAlive || skill == null)
            {
                return;
            }

            switch (skill.SkillId)
            {
                case "SK_HERO_01_STAR":
                {
                    UnitState target = SelectFrontmostLivingEnemy();
                    if (target != null && skill.BaseDamage > 0)
                    {
                        DealDamage(caster, target, skill.BaseDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                    }
                    if (caster.IsAlive)
                    {
                        ApplyStatus(caster, BattleStatusType.Taunt, 1, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);
                    }
                    return;
                }

                case "SK_HERO_01_SUN":
                {
                    int healPct = skill.HealPercentMaxHp > 0 ? skill.HealPercentMaxHp : 25;
                    int heal = Math.Max(1, (int)Math.Round(caster.GetEffectiveMaxHp(_board) * (healPct / 100f)));
                    HealUnit(caster, heal, caster.UnitId, logs);
                    AddBlock(caster, skill.BlockAmount > 0 ? skill.BlockAmount : 30, caster.UnitId, logs);
                    return;
                }

                case "SK_HERO_02_STAR":
                {
                    int maxConvert = skill.SecondaryParam > 0 ? skill.SecondaryParam : 2;
                    var neighbors = new List<HexCoord>(_board.GetNeighbors(caster.Coord, excludeLocked: true));
                    neighbors.Sort(BattleBoardQuery.CompareCoords);

                    int converted = 0;
                    for (int i = 0; i < neighbors.Count && converted < maxConvert; i++)
                    {
                        HexCellState cell = _board.GetCell(neighbors[i]);
                        if (!cell.IsLocked && !cell.HasOccupantUnit && !cell.HasSpawnedObject && cell.Element != ElementType.Earth)
                        {
                            _board.SetCellTerrain(cell.Coord, ElementType.Earth, 1);
                            AppendLog(logs, caster.UnitId, BattleLogAction.TerrainChanged, targetCoord: cell.Coord, value: 1, detail: "Earth");
                            NotifyTerrainChanged(cell.Coord, logs);
                            converted++;
                        }
                    }

                    int regenVal = skill.StatusValue > 0 ? skill.StatusValue : 5;
                    ApplyStatus(caster, BattleStatusType.Regen, regenVal, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);
                    return;
                }

                case "SK_HERO_02_SUN":
                {
                    UnitState target = SelectFrontmostLivingEnemy();
                    if (target != null)
                    {
                        int adjacentEarth = BattleBoardQuery.CountAdjacentElementTiles(_board, caster.Coord, ElementType.Earth);
                        int perTileBonus = skill.SecondaryParam > 0 ? skill.SecondaryParam : 10;
                        int dmg = skill.BaseDamage + (adjacentEarth * perTileBonus);
                        DealDamage(caster, target, dmg, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                    }
                    return;
                }

                case "SK_HERO_03_STAR":
                {
                    UnitState target = SelectFrontmostLivingEnemy();
                    if (target != null)
                    {
                        if (skill.BaseDamage > 0)
                        {
                            DealDamage(caster, target, skill.BaseDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                        }
                        if (target.IsAlive)
                        {
                            int poisonVal = skill.StatusValue > 0 ? skill.StatusValue : 3;
                            ApplyStatus(target, BattleStatusType.Poison, poisonVal, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);
                        }
                    }
                    return;
                }

                case "SK_HERO_03_SUN":
                {
                    UnitState target = SelectPoisonedOrDebuffedOrFrontmostLivingEnemy();
                    if (target != null)
                    {
                        int debuffCount = CountActiveDebuffs(target);
                        int poisonBonus = target.HasStatus(BattleStatusType.Poison)
                            ? (skill.SecondaryParam > 0 ? skill.SecondaryParam : 16)
                            : 0;
                        int dmg = skill.BaseDamage + poisonBonus + (debuffCount * 10);
                        DealDamage(caster, target, dmg, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                    }
                    return;
                }

                case "SK_HERO_04_STAR":
                {
                    UnitState target = FindLowestHpRatioLivingAlly();
                    if (target != null)
                    {
                        int healAmt = skill.HealAmount > 0 ? skill.HealAmount : 28;
                        HealUnit(target, healAmt, caster.UnitId, logs);
                        int regenVal = skill.StatusValue > 0 ? skill.StatusValue : 5;
                        ApplyStatus(target, BattleStatusType.Regen, regenVal, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);
                    }
                    return;
                }

                case "SK_HERO_04_SUN":
                {
                    SummonSubUnitForCaster(caster, logs);
                    return;
                }

                case "SK_HERO_05_STAR":
                {
                    UnitState primary = SelectFrontmostLivingEnemy();
                    if (primary == null)
                    {
                        return;
                    }

                    var targets = new List<UnitState> { primary };
                    var seenIds = new HashSet<string>(StringComparer.Ordinal) { primary.UnitId };
                    var neighbors = new List<HexCoord>(_board.GetNeighbors(primary.Coord, excludeLocked: true));
                    neighbors.Sort(BattleBoardQuery.CompareCoords);

                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        if (TryGetLivingUnitAt(neighbors[i], out UnitState adj) && adj.Side == BattleSide.Enemy && seenIds.Add(adj.UnitId))
                        {
                            targets.Add(adj);
                        }
                    }

                    int spdPct = skill.SecondaryParam > 0 ? skill.SecondaryParam : 50;
                    int dmg = skill.BaseDamage + (int)Math.Round(caster.GetEffectiveSpd(_board) * (spdPct / 100f));
                    for (int i = 0; i < targets.Count; i++)
                    {
                        if (!caster.IsAlive) break;
                        if (targets[i].IsAlive)
                        {
                            DealDamage(caster, targets[i], dmg, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                        }
                    }
                    return;
                }

                case "SK_HERO_05_SUN":
                {
                    int critVal = skill.StatusValue > 0 ? skill.StatusValue : 100;
                    ApplyStatus(caster, BattleStatusType.Critical, critVal, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);

                    int hits = Math.Max(1, skill.HitCount);
                    for (int hit = 0; hit < hits; hit++)
                    {
                        if (!caster.IsAlive) break;
                        for (int i = 0; i < _enemies.Count; i++)
                        {
                            if (!caster.IsAlive) break;
                            if (_enemies[i].IsAlive)
                            {
                                DealDamage(caster, _enemies[i], skill.BaseDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                            }
                        }
                    }
                    return;
                }

                case "SK_HERO_06_STAR":
                {
                    UnitState target = SelectFrontmostLivingEnemy();
                    if (target != null)
                    {
                        if (skill.BaseDamage > 0)
                        {
                            DealDamage(caster, target, skill.BaseDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                        }
                        if (target.IsAlive)
                        {
                            ApplyStatus(target, BattleStatusType.Daze, 1, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);
                        }
                    }
                    return;
                }

                case "SK_HERO_06_SUN":
                {
                    UnitState target = SelectControlledOrFrontmostLivingEnemy();
                    if (target != null)
                    {
                        bool controlled = IsControlled(target);
                        float mult = controlled ? ((skill.SecondaryParam > 0 ? skill.SecondaryParam : 150) / 100f) : 1f;
                        int dmg = Math.Max(1, (int)Math.Round(skill.BaseDamage * mult));
                        DealDamage(caster, target, dmg, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                    }
                    return;
                }
            }

            if (skill.TargetSide == CombatTargetSide.Ally)
            {
                if (skill.AttackType == AttackType.Aoe)
                {
                    for (int i = 0; i < _allies.Count; i++)
                    {
                        if (_allies[i].IsAlive)
                        {
                            ApplySkillSupportEffect(caster, _allies[i], skill, logs);
                        }
                    }
                }
                else
                {
                    ApplySkillSupportEffect(caster, caster, skill, logs);
                }
            }
            else
            {
                if (skill.AttackType == AttackType.Aoe)
                {
                    for (int i = 0; i < _enemies.Count; i++)
                    {
                        if (_enemies[i].IsAlive)
                        {
                            ApplySkillOffensiveEffect(caster, _enemies[i], skill, logs);
                        }
                    }
                }
                else
                {
                    UnitState target = SelectFrontmostLivingEnemy();
                    if (target != null)
                    {
                        ApplySkillOffensiveEffect(caster, target, skill, logs);
                    }
                }
            }
        }

        private void ApplySkillSupportEffect(UnitState caster, UnitState target, HeroSkillDefinition skill, List<BattleLogEntry> logs)
        {
            if (skill.BlockAmount > 0) AddBlock(target, skill.BlockAmount, caster.UnitId, logs);
            if (skill.HealAmount > 0) HealUnit(target, skill.HealAmount, caster.UnitId, logs);
            if (TryMapStatusId(skill.StatusId, out BattleStatusType statusType))
            {
                ApplyStatus(target, statusType, 30, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);
            }
        }

        private void ApplySkillOffensiveEffect(UnitState caster, UnitState target, HeroSkillDefinition skill, List<BattleLogEntry> logs)
        {
            if (skill.BaseDamage > 0)
            {
                DealDamage(caster, target, skill.BaseDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
            }
            if (skill.HealAmount > 0 && caster.IsAlive)
            {
                HealUnit(caster, skill.HealAmount, caster.UnitId, logs);
            }
            if (target.IsAlive && TryMapStatusId(skill.StatusId, out BattleStatusType statusType))
            {
                int val = statusType == BattleStatusType.Poison ? 3 : 25;
                ApplyStatus(target, statusType, val, Math.Max(1, skill.StatusTurns), caster.UnitId, logs);
            }
        }

        private void ExecuteHeroDefaultAction(UnitState hero, List<BattleLogEntry> logs)
        {
            if (!hero.IsAlive) return;

            if (hero.HasStatus(BattleStatusType.Daze))
            {
                AppendLog(logs, hero.UnitId, BattleLogAction.StatusTicked, targetId: hero.UnitId, detail: "Daze:ActionSkipped");
                return;
            }

            switch (hero.DefaultAction)
            {
                case ActionType.Protector:
                    AddBlock(hero, 10, hero.UnitId, logs);
                    ApplyStatus(hero, BattleStatusType.Cover, 1, 1, hero.UnitId, logs);
                    break;

                case ActionType.Heal:
                {
                    UnitState lowest = FindLowestHpRatioLivingAlly();
                    if (lowest != null)
                    {
                        HealUnit(lowest, hero.GetEffectiveAtk(_board), hero.UnitId, logs);
                    }
                    break;
                }

                default:
                {
                    int atk = hero.GetEffectiveAtk(_board);
                    if (hero.AttackType == AttackType.Aoe)
                    {
                        for (int i = 0; i < _enemies.Count; i++)
                        {
                            if (_enemies[i].IsAlive)
                            {
                                DealDamage(hero, _enemies[i], atk, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                            }
                        }
                    }
                    else
                    {
                        UnitState target = SelectFrontmostLivingEnemy();
                        if (target != null)
                        {
                            DealDamage(hero, target, atk, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                            TryTriggerVesperaBasicAttackPassive(hero, target, logs);
                        }
                    }
                    break;
                }
            }
        }

        private void ExecuteSubUnitActions(List<BattleLogEntry> logs)
        {
            var subUnits = new List<UnitState>();
            for (int i = 0; i < _allies.Count; i++)
            {
                if (_allies[i].IsAlive && _allies[i].IsSubUnit)
                {
                    subUnits.Add(_allies[i]);
                }
            }

            if (subUnits.Count == 0)
            {
                return;
            }

            subUnits.Sort((a, b) =>
            {
                int spdCmp = b.GetEffectiveSpd(_board).CompareTo(a.GetEffectiveSpd(_board));
                if (spdCmp != 0) return spdCmp;
                int coordCmp = BattleBoardQuery.CompareCoords(a.Coord, b.Coord);
                if (coordCmp != 0) return coordCmp;
                return string.Compare(a.UnitId, b.UnitId, StringComparison.Ordinal);
            });

            for (int i = 0; i < subUnits.Count; i++)
            {
                if (Outcome != BattleOutcome.Ongoing || !HasAnyLivingEnemy())
                {
                    break;
                }

                ExecuteHeroDefaultAction(subUnits[i], logs);
            }
        }

        private void SummonSubUnitForCaster(UnitState caster, List<BattleLogEntry> logs)
        {
            var candidates = new List<HexCoord>();
            IReadOnlyList<HexCoord> neighbors = _board.GetNeighbors(caster.Coord, excludeLocked: true);
            for (int i = 0; i < neighbors.Count; i++)
            {
                HexCoord coord = neighbors[i];
                if (!_board.IsAllySide(coord))
                {
                    continue;
                }

                HexCellState cell = _board.GetCell(coord);
                if (cell.IsLocked || cell.HasOccupantUnit || cell.HasSpawnedObject)
                {
                    continue;
                }

                candidates.Add(coord);
            }

            if (candidates.Count == 0)
            {
                return;
            }

            candidates.Sort((a, b) =>
            {
                bool aWater = _board.GetCell(a).Element == ElementType.Water;
                bool bWater = _board.GetCell(b).Element == ElementType.Water;
                if (aWater != bWater) return aWater ? -1 : 1;
                return BattleBoardQuery.CompareCoords(a, b);
            });

            HexCoord spawnCoord = candidates[0];
            string subUnitId = $"SUB_{caster.UnitId}_{_nextSubUnitSeq++:D2}";
            var subUnit = new UnitState(subUnitId, HeroCatalog.WaterSubUnit, spawnCoord, isSubUnit: true);
            _allies.Add(subUnit);
            _unitsById.Add(subUnit.UnitId, subUnit);
            _board.PlaceUnit(spawnCoord, subUnit.UnitId);

            AppendLog(logs, caster.UnitId, BattleLogAction.SubUnitSummoned, targetId: subUnit.UnitId, targetCoord: spawnCoord, value: subUnit.LiveHp, detail: subUnit.Name);
        }

        private void TryTriggerVesperaBasicAttackPassive(UnitState hero, UnitState target, List<BattleLogEntry> logs)
        {
            if (!_config.EnableHeroPassives || hero == null || !hero.IsAlive ||
                !string.Equals(hero.DefinitionId, "HERO_06", StringComparison.Ordinal) ||
                target == null || !target.IsAlive)
            {
                return;
            }

            int chance = hero.HeroDef?.PassiveSkill != null && hero.HeroDef.PassiveSkill.SecondaryParam > 0
                ? hero.HeroDef.PassiveSkill.SecondaryParam
                : 50;
            if (!_rng.ChancePercent(chance))
            {
                return;
            }

            bool inflictSlow = _rng.NextInt(2) == 0;
            BattleStatusType statusType = inflictSlow ? BattleStatusType.Slow : BattleStatusType.Weak;
            int statusVal = inflictSlow ? 30 : 25;
            int duration = hero.HeroDef?.PassiveSkill != null && hero.HeroDef.PassiveSkill.StatusTurns > 0
                ? hero.HeroDef.PassiveSkill.StatusTurns
                : 2;

            ApplyStatus(target, statusType, statusVal, duration, hero.UnitId, logs);
            AppendLog(logs, hero.UnitId, BattleLogAction.PassiveTriggered, targetId: target.UnitId, value: statusVal, detail: $"Hex Strike ({statusType})");
        }

        private void ExecuteEnemyTurn(List<BattleLogEntry> logs)
        {
            // Clear previous turn's Enemy Block right before Enemies act, then apply Earth Stand-on-Tile Block
            for (int i = 0; i < _enemies.Count; i++)
            {
                UnitState enemyUnit = _enemies[i];
                if (enemyUnit.IsAlive)
                {
                    enemyUnit.Block = 0;
                    SyncBlockStatus(enemyUnit);

                    TerrainModifierSummary bonus = BattleBoardQuery.ComputeStandingTerrainBonus(_board, enemyUnit.Coord, enemyUnit.Stars);
                    if (bonus.TerrainBlock > 0)
                    {
                        AddBlock(enemyUnit, bonus.TerrainBlock, "TERRAIN_EARTH", logs);
                    }
                }
            }

            // Sort living enemies deterministically by Effective SPD desc, Coord, UnitId
            var actingEnemies = new List<UnitState>();
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsAlive)
                {
                    actingEnemies.Add(_enemies[i]);
                }
            }

            actingEnemies.Sort((a, b) =>
            {
                int spdCmp = b.GetEffectiveSpd(_board).CompareTo(a.GetEffectiveSpd(_board));
                if (spdCmp != 0) return spdCmp;
                int coordCmp = BattleBoardQuery.CompareCoords(a.Coord, b.Coord);
                if (coordCmp != 0) return coordCmp;
                return string.Compare(a.UnitId, b.UnitId, StringComparison.Ordinal);
            });

            for (int i = 0; i < actingEnemies.Count; i++)
            {
                UnitState enemy = actingEnemies[i];
                if (!enemy.IsAlive) continue;

                if (enemy.HasStatus(BattleStatusType.Daze))
                {
                    AppendLog(logs, enemy.UnitId, BattleLogAction.EnemyActionSkipped, detail: "Daze");
                    continue;
                }

                EnemyIntentSnapshot intent = FindIntentForEnemy(enemy.UnitId);
                if (intent == null) continue;

                AppendLog(logs, enemy.UnitId, BattleLogAction.EnemyAction, targetId: intent.TargetUnitId, value: intent.Damage, detail: intent.Kind.ToString());

                if (intent.Block > 0)
                {
                    AddBlock(enemy, intent.Block, enemy.UnitId, logs);
                }

                if (intent.Damage > 0)
                {
                    int scaledDamage = ScaleIntentDamageByStatuses(enemy, intent.Damage);
                    if (intent.IsAoe)
                    {
                        for (int a = 0; a < _allies.Count; a++)
                        {
                            if (_allies[a].IsAlive)
                            {
                                DealDamage(enemy, _allies[a], scaledDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                                if (intent.StatusToApply.HasValue && _allies[a].IsAlive)
                                {
                                    int statusVal = ResolveIntentStatusValue(intent);
                                    ApplyStatus(_allies[a], intent.StatusToApply.Value, statusVal, Math.Max(1, intent.StatusDuration), enemy.UnitId, logs);
                                }
                            }
                        }
                    }
                    else
                    {
                        UnitState target = SelectEnemySingleTarget(enemy);
                        if (target != null)
                        {
                            DealDamage(enemy, target, scaledDamage, ignoreElement: false, isTriggeredDamage: false, logs: logs);
                            if (intent.StatusToApply.HasValue && target.IsAlive)
                            {
                                int statusVal = ResolveIntentStatusValue(intent);
                                ApplyStatus(target, intent.StatusToApply.Value, statusVal, Math.Max(1, intent.StatusDuration), enemy.UnitId, logs);
                            }
                        }
                    }
                }
                else if (intent.StatusToApply.HasValue)
                {
                    int statusVal = ResolveIntentStatusValue(intent);
                    int statusTurns = Math.Max(1, intent.StatusDuration);
                    if (intent.Kind == EnemyIntentKind.Buff || !IsDebuff(intent.StatusToApply.Value))
                    {
                        if (intent.IsAoe)
                        {
                            for (int e = 0; e < _enemies.Count; e++)
                            {
                                if (_enemies[e].IsAlive)
                                {
                                    ApplyStatus(_enemies[e], intent.StatusToApply.Value, statusVal, statusTurns, enemy.UnitId, logs);
                                }
                            }
                        }
                        else
                        {
                            ApplyStatus(enemy, intent.StatusToApply.Value, statusVal, statusTurns, enemy.UnitId, logs);
                        }
                    }
                    else if (intent.IsAoe)
                    {
                        for (int a = 0; a < _allies.Count; a++)
                        {
                            if (_allies[a].IsAlive)
                            {
                                ApplyStatus(_allies[a], intent.StatusToApply.Value, statusVal, statusTurns, enemy.UnitId, logs);
                            }
                        }
                    }
                    else
                    {
                        UnitState target = SelectEnemySingleTarget(enemy);
                        if (target != null)
                        {
                            ApplyStatus(target, intent.StatusToApply.Value, statusVal, statusTurns, enemy.UnitId, logs);
                        }
                    }
                }

                if (EvaluateEndCondition(logs))
                {
                    return;
                }
            }
        }

        private void ExecuteResonanceTowerTick(List<BattleLogEntry> logs)
        {
            IReadOnlyList<HexCoord> allCoords = _board.GetAllCoords();
            var candidates = new List<HexCoord>();
            for (int i = 0; i < allCoords.Count; i++)
            {
                HexCoord coord = allCoords[i];
                if (_excludedTowerCoords.Contains(coord))
                {
                    continue;
                }

                HexCellState cell = _board.GetCell(coord);
                bool hasLivingUnit = TryGetLivingUnitAt(coord, out _);
                if (hasLivingUnit || cell.IsAvailableForSpawn)
                {
                    candidates.Add(coord);
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            candidates.Sort(BattleBoardQuery.CompareCoords);
            _rng.Shuffle(candidates);

            int targetCount = Math.Min(_config.EnvTowerTargetCount, candidates.Count);
            AppendLog(logs, "ENV_TOWER", BattleLogAction.TowerTriggered, value: targetCount, detail: $"Turn={Turn}");

            bool affectedAllySide = false;
            for (int i = 0; i < targetCount; i++)
            {
                HexCoord coord = candidates[i];
                HexCellState cell = _board.GetCell(coord);

                if (TryGetLivingUnitAt(coord, out UnitState unit))
                {
                    if (coord.IsAllySide || unit.Side == BattleSide.Ally)
                    {
                        affectedAllySide = true;
                    }

                    int roll = _rng.NextInt(3);
                    if (roll == 0)
                    {
                        int dmg = Math.Max(1, (int)Math.Round(unit.GetEffectiveMaxHp(_board) * 0.10f));
                        DealDamage(null, unit, dmg, ignoreElement: true, isTriggeredDamage: true, logs: logs);
                    }
                    else if (roll == 1)
                    {
                        int heal = Math.Max(1, (int)Math.Round(unit.GetEffectiveMaxHp(_board) * 0.20f));
                        HealUnit(unit, heal, "ENV_TOWER", logs);
                    }
                    else
                    {
                        CleanseDebuffs(unit, "ENV_TOWER", logs);
                    }
                }
                else if (cell.IsAvailableForSpawn)
                {
                    if (coord.IsAllySide)
                    {
                        affectedAllySide = true;
                    }

                    var elemOptions = new List<ElementType>(4);
                    if (cell.Element != ElementType.Earth) elemOptions.Add(ElementType.Earth);
                    if (cell.Element != ElementType.Water) elemOptions.Add(ElementType.Water);
                    if (cell.Element != ElementType.Fire) elemOptions.Add(ElementType.Fire);
                    if (cell.Element != ElementType.Wind) elemOptions.Add(ElementType.Wind);
                    ElementType nextElem = _rng.Pick(elemOptions);
                    _board.SetCellTerrain(coord, nextElem, 1);
                    AppendLog(logs, "ENV_TOWER", BattleLogAction.TerrainChanged, targetCoord: coord, value: 1, detail: nextElem.ToString());
                    NotifyTerrainChanged(coord, logs);
                }
            }

            if (affectedAllySide && HasActivePower(PowerCatalog.TowerSync.PowerId))
            {
                int warcryAtk = PowerCatalog.TowerSync.ParamValue;
                int buffedCount = 0;
                for (int i = 0; i < _allies.Count; i++)
                {
                    UnitState ally = _allies[i];
                    if (!ally.IsAlive) continue;
                    ApplyStatus(ally, BattleStatusType.Warcry, value: warcryAtk, durationTurns: 2, sourceId: PowerCatalog.TowerSync.PowerId, logs: logs);
                    buffedCount++;
                }

                if (buffedCount > 0)
                {
                    AppendLog(logs, "POWER", BattleLogAction.PassiveTriggered, targetId: PowerCatalog.TowerSync.PowerId, value: warcryAtk, detail: PowerCatalog.TowerSync.Name);
                }
            }
        }

        private void ExecuteEndOfTurnTicks(List<BattleLogEntry> logs)
        {
            IReadOnlyList<HexCoord> allCoords = _board.GetAllCoords();

            // 1. Watchtowers, Spirits, BombTraps, Cell Locks
            for (int i = 0; i < allCoords.Count; i++)
            {
                HexCoord coord = allCoords[i];
                HexCellState cell = _board.GetCell(coord);

                if (cell.Structure != null && cell.Structure.StructureId == "WATCHTOWER")
                {
                    TickWatchtower(cell, logs);
                }

                if (cell.Spirit != null)
                {
                    TickSpirit(cell, logs);
                }

                if (cell.Trap != null)
                {
                    TickTrap(cell, logs);
                }

                if (cell.PreventCardTurns > 0)
                {
                    cell.PreventCardTurns--;
                }

                if (cell.DoubleEffectTurns > 0)
                {
                    cell.DoubleEffectTurns--;
                }
            }

            // Unlock expired locked cells
            if (_lockedTileTurns.Count > 0)
            {
                var toUpdate = new List<HexCoord>(_lockedTileTurns.Keys);
                for (int i = 0; i < toUpdate.Count; i++)
                {
                    HexCoord coord = toUpdate[i];
                    int rem = _lockedTileTurns[coord] - 1;
                    if (rem <= 0)
                    {
                        _lockedTileTurns.Remove(coord);
                        _board.SetCellLocked(coord, false);
                        AppendLog(logs, "SYSTEM", BattleLogAction.CellLockChanged, targetCoord: coord, value: 0, detail: "Unlocked");
                    }
                    else
                    {
                        _lockedTileTurns[coord] = rem;
                    }
                }
            }

            if (EvaluateEndCondition(logs))
            {
                return;
            }

            // 2. Water Stand-on-Tile healing + HERO_04 Mist Veil passive
            for (int i = 0; i < _allies.Count; i++)
            {
                TickStandingHeal(_allies[i], logs);
            }
            for (int i = 0; i < _enemies.Count; i++)
            {
                TickStandingHeal(_enemies[i], logs);
            }

            if (_config.EnableHeroPassives)
            {
                UnitState nereia = FindLivingAllyByDefinition("HERO_04");
                if (nereia != null)
                {
                    int healAmt = nereia.HeroDef?.PassiveSkill != null && nereia.HeroDef.PassiveSkill.HealAmount > 0
                        ? nereia.HeroDef.PassiveSkill.HealAmount
                        : 6;

                    HealUnit(nereia, healAmt, nereia.UnitId, logs);
                    int healedCount = 1;
                    for (int i = 0; i < _allies.Count; i++)
                    {
                        UnitState ally = _allies[i];
                        if (!ally.IsAlive || ReferenceEquals(ally, nereia)) continue;
                        if (nereia.Coord.AreAdjacent(ally.Coord))
                        {
                            HealUnit(ally, healAmt, nereia.UnitId, logs);
                            healedCount++;
                        }
                    }
                    AppendLog(logs, nereia.UnitId, BattleLogAction.PassiveTriggered, targetId: nereia.UnitId, value: healAmt, detail: $"Mist Veil ({healedCount} units)");
                }
            }

            // 3. Regen & Poison ticks on all living units
            TickUnitEndStatuses(_allies, logs);
            TickUnitEndStatuses(_enemies, logs);

            if (EvaluateEndCondition(logs))
            {
                return;
            }

            // 4. Reset Ally Block & decrement all status durations, then apply Watchtower/Spirit carry-over Block
            for (int i = 0; i < _allies.Count; i++)
            {
                UnitState ally = _allies[i];
                if (!ally.IsAlive) continue;
                ally.Block = 0;
                SyncBlockStatus(ally);
                DecrementStatuses(ally, logs);

                if (ally.PendingCarryOverBlocks.Count > 0)
                {
                    for (int b = 0; b < ally.PendingCarryOverBlocks.Count; b++)
                    {
                        PendingBlockBonus bonus = ally.PendingCarryOverBlocks[b];
                        AddBlock(ally, bonus.Amount, bonus.SourceId, logs);
                    }
                    ally.PendingCarryOverBlocks.Clear();
                }
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                UnitState enemy = _enemies[i];
                if (!enemy.IsAlive) continue;
                DecrementStatuses(enemy, logs);
            }
        }

        private void TickWatchtower(HexCellState cell, List<BattleLogEntry> logs)
        {
            IReadOnlyList<HexCoord> neighbors = _board.GetNeighbors(cell.Coord, excludeLocked: true);
            bool firedAtEnemy = false;
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (TryGetLivingUnitAt(neighbors[i], out UnitState enemy) && enemy.Side == BattleSide.Enemy)
                {
                    DealDamage(null, enemy, 10, ignoreElement: true, isTriggeredDamage: true, logs: logs);
                    firedAtEnemy = true;
                }
            }

            if (!firedAtEnemy)
            {
                for (int i = 0; i < neighbors.Count; i++)
                {
                    if (TryGetLivingUnitAt(neighbors[i], out UnitState ally) && ally.Side == BattleSide.Ally)
                    {
                        ally.PendingCarryOverBlocks.Add(new PendingBlockBonus(6, "WATCHTOWER"));
                    }
                }
            }

            AppendLog(logs, "WATCHTOWER", BattleLogAction.WatchtowerTriggered, targetCoord: cell.Coord);
            cell.Structure.TurnsRemaining--;
            if (cell.Structure.TurnsRemaining <= 0)
            {
                cell.Structure = null;
            }
        }

        private void TickSpirit(HexCellState cell, List<BattleLogEntry> logs)
        {
            HexSpiritState spirit = cell.Spirit;
            IReadOnlyList<HexCoord> neighbors = _board.GetNeighbors(cell.Coord, excludeLocked: true);
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (!TryGetLivingUnitAt(neighbors[i], out UnitState unit)) continue;

                switch (spirit.Element)
                {
                    case ElementType.Earth:
                        if (unit.Side == BattleSide.Ally) unit.PendingCarryOverBlocks.Add(new PendingBlockBonus(6, "SPIRIT_EARTH"));
                        break;
                    case ElementType.Water:
                        if (unit.Side == BattleSide.Ally) HealUnit(unit, 8, "SPIRIT_WATER", logs);
                        break;
                    case ElementType.Fire:
                        if (unit.Side == BattleSide.Enemy) DealDamage(null, unit, 10, ignoreElement: true, isTriggeredDamage: true, logs: logs);
                        break;
                    case ElementType.Wind:
                        if (unit.Side == BattleSide.Enemy) ApplyStatus(unit, BattleStatusType.Slow, 30, 2, "SPIRIT_WIND", logs);
                        break;
                }
            }

            AppendLog(logs, "SPIRIT", BattleLogAction.SpiritTriggered, targetCoord: cell.Coord, detail: spirit.Element.ToString());
            spirit.TurnsRemaining--;
            if (spirit.TurnsRemaining <= 0)
            {
                cell.Spirit = null;
            }
        }

        private void TickTrap(HexCellState cell, List<BattleLogEntry> logs)
        {
            HexTrapState trap = cell.Trap;
            trap.TurnsRemaining--;
            if (trap.TurnsRemaining > 0)
            {
                return;
            }

            int trapDamage = trap.BaseDamage + (cell.Element == ElementType.Water ? trap.BonusElementDamage : 0);
            if (TryGetLivingUnitAt(cell.Coord, out UnitState centerUnit))
            {
                DealDamage(null, centerUnit, trapDamage, ignoreElement: true, isTriggeredDamage: true, logs: logs);
            }

            IReadOnlyList<HexCoord> neighbors = _board.GetNeighbors(cell.Coord, excludeLocked: false);
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (TryGetLivingUnitAt(neighbors[i], out UnitState unit))
                {
                    DealDamage(null, unit, trapDamage, ignoreElement: true, isTriggeredDamage: true, logs: logs);
                }
            }

            AppendLog(logs, "TRAP", BattleLogAction.TrapDetonated, targetCoord: cell.Coord, value: trapDamage, detail: trap.TrapId);
            cell.Trap = null;
        }

        private void TickStandingHeal(UnitState unit, List<BattleLogEntry> logs)
        {
            if (!unit.IsAlive) return;
            TerrainModifierSummary bonus = BattleBoardQuery.ComputeStandingTerrainBonus(_board, unit.Coord, unit.Stars);
            if (bonus.RecoverHpPerTurn > 0)
            {
                int heal = Math.Max(1, (int)Math.Round(unit.GetEffectiveMaxHp(_board) * bonus.RecoverHpPerTurn / 100f));
                HealUnit(unit, heal, "TERRAIN_WATER", logs);
            }
        }

        private void TickUnitEndStatuses(List<UnitState> units, List<BattleLogEntry> logs)
        {
            for (int i = 0; i < units.Count; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive) continue;

                if (unit.Statuses.TryGetValue(BattleStatusType.Regen, out StatusEntry regen))
                {
                    int pct = regen.Value > 0 ? regen.Value : 5;
                    int heal = Math.Max(2, (int)Math.Round(unit.GetEffectiveMaxHp(_board) * (pct / 100f)));
                    HealUnit(unit, heal, "STATUS_REGEN", logs);
                    AppendLog(logs, "STATUS_REGEN", BattleLogAction.StatusTicked, targetId: unit.UnitId, value: heal);
                }

                if (unit.Statuses.TryGetValue(BattleStatusType.Poison, out StatusEntry poison) && unit.IsAlive)
                {
                    int dmg = Math.Max(1, poison.Value);
                    DealDamage(null, unit, dmg, ignoreElement: true, isTriggeredDamage: true, logs: logs);
                    AppendLog(logs, "STATUS_POISON", BattleLogAction.StatusTicked, targetId: unit.UnitId, value: dmg);
                }
            }
        }

        private void DecrementStatuses(UnitState unit, List<BattleLogEntry> logs)
        {
            var expired = new List<BattleStatusType>();
            foreach (KeyValuePair<BattleStatusType, StatusEntry> kvp in unit.Statuses)
            {
                if (kvp.Value.RemainingTurns > 0)
                {
                    kvp.Value.RemainingTurns--;
                    if (kvp.Value.RemainingTurns <= 0)
                    {
                        expired.Add(kvp.Key);
                    }
                }
            }

            if (expired.Count == 0)
            {
                return;
            }

            expired.Sort();
            bool dazeRemovedOnEnemy = false;
            for (int i = 0; i < expired.Count; i++)
            {
                BattleStatusType expiredType = expired[i];
                unit.Statuses.Remove(expiredType);
                if (expiredType == BattleStatusType.Block)
                {
                    unit.Block = 0;
                }
                if (expiredType == BattleStatusType.Daze && unit.Side == BattleSide.Enemy)
                {
                    dazeRemovedOnEnemy = true;
                }
                AppendLog(logs, unit.UnitId, BattleLogAction.StatusRemoved, targetId: unit.UnitId, detail: expiredType.ToString());
            }

            if (dazeRemovedOnEnemy)
            {
                RefreshEnemyIntentStunStates();
            }
        }

        private void DealDamage(
            UnitState attacker,
            UnitState target,
            int rawDamage,
            bool ignoreElement,
            bool isTriggeredDamage,
            List<BattleLogEntry> logs)
        {
            if (target == null || !target.IsAlive || rawDamage <= 0)
            {
                return;
            }

            if (target.HasStatus(BattleStatusType.Invincible))
            {
                AppendLog(logs, attacker != null ? attacker.UnitId : "ENV", BattleLogAction.DamageDealt, target.UnitId, target.Coord, 0, "Invincible");
                return;
            }

            float dmg = rawDamage;
            if (!ignoreElement && attacker != null)
            {
                dmg *= ElementCounterRules.GetDamageMultiplier(attacker.Element, target.Element);
            }

            // HERO_03 Passive: Increases damage dealt per active debuff on target (Weak, Slow, Poison, Daze)
            if (_config.EnableHeroPassives && attacker != null && attacker.DefinitionId == "HERO_03" && !isTriggeredDamage)
            {
                int debuffCount = CountActiveDebuffs(target);
                if (debuffCount > 0)
                {
                    int pctPerDebuff = attacker.HeroDef?.PassiveSkill != null && attacker.HeroDef.PassiveSkill.SecondaryParam > 0
                        ? attacker.HeroDef.PassiveSkill.SecondaryParam
                        : 15;
                    dmg *= 1f + (debuffCount * pctPerDebuff / 100f);
                    AppendLog(logs, attacker.UnitId, BattleLogAction.PassiveTriggered, targetId: target.UnitId, value: debuffCount, detail: $"Ember Exploit (+{debuffCount * pctPerDebuff}% DMG)");
                }
            }

            // Critical roll
            bool isCrit = false;
            if (attacker != null && attacker.Statuses.TryGetValue(BattleStatusType.Critical, out StatusEntry crit))
            {
                if (_rng.ChancePercent(Math.Max(25, crit.Value)))
                {
                    dmg *= 1.5f;
                    isCrit = true;
                }
            }

            int finalRaw = Math.Max(1, (int)Math.Round(dmg));
            int absorbed = Math.Min(target.Block, finalRaw);
            target.Block -= absorbed;
            SyncBlockStatus(target);
            int hpDamage = finalRaw - absorbed;
            target.LiveHp = Math.Max(0, target.LiveHp - hpDamage);

            AppendLog(
                logs,
                attacker != null ? attacker.UnitId : "ENV",
                BattleLogAction.DamageDealt,
                target.UnitId,
                target.Coord,
                hpDamage,
                isCrit ? $"Crit;Blocked={absorbed}" : $"Blocked={absorbed}");

            // HERO_05 Passive: Landing Critical damage grants self Warcry (+ATK)
            if (_config.EnableHeroPassives && attacker != null && attacker.IsAlive && attacker.DefinitionId == "HERO_05" && isCrit && !isTriggeredDamage)
            {
                int warcryAtk = attacker.HeroDef?.PassiveSkill != null && attacker.HeroDef.PassiveSkill.SecondaryParam > 0
                    ? attacker.HeroDef.PassiveSkill.SecondaryParam
                    : 6;
                ApplyStatus(attacker, BattleStatusType.Warcry, value: warcryAtk, durationTurns: 2, sourceId: attacker.UnitId, logs: logs);
                AppendLog(logs, attacker.UnitId, BattleLogAction.PassiveTriggered, targetId: attacker.UnitId, value: warcryAtk, detail: $"Gale Tempo (Warcry +{warcryAtk} ATK)");
            }

            // Reflect
            if (!isTriggeredDamage && attacker != null && attacker.IsAlive && target.HasStatus(BattleStatusType.Reflect) && hpDamage > 0)
            {
                int reflectPct = target.GetStatusValue(BattleStatusType.Reflect);
                float reflectRate = (reflectPct > 0 ? reflectPct : 30) / 100f;
                int reflectDmg = Math.Max(1, (int)Math.Round(hpDamage * reflectRate));
                DealDamage(target, attacker, reflectDmg, ignoreElement: true, isTriggeredDamage: true, logs: logs);
            }

            // HERO_01 Passive: Taking a non-triggered hit/attack grants Block and deals counter-attack damage to living attacker
            if (_config.EnableHeroPassives && !isTriggeredDamage && attacker != null && attacker.IsAlive &&
                !ReferenceEquals(attacker, target) && target.IsAlive && target.DefinitionId == "HERO_01")
            {
                int blockGain = target.HeroDef?.PassiveSkill != null && target.HeroDef.PassiveSkill.BlockAmount > 0
                    ? target.HeroDef.PassiveSkill.BlockAmount
                    : 6;
                int counterPct = target.HeroDef?.PassiveSkill != null && target.HeroDef.PassiveSkill.SecondaryParam > 0
                    ? target.HeroDef.PassiveSkill.SecondaryParam
                    : 60;
                AddBlock(target, blockGain, target.UnitId, logs);
                int counterDmg = Math.Max(1, (int)Math.Round(target.GetEffectiveAtk(_board) * (counterPct / 100f)));
                AppendLog(logs, target.UnitId, BattleLogAction.PassiveTriggered, targetId: attacker.UnitId, value: counterDmg, detail: $"Bastion Counter (+{blockGain} Block, {counterDmg} Counter)");
                DealDamage(target, attacker, counterDmg, ignoreElement: false, isTriggeredDamage: true, logs: logs);
            }

            if (!target.IsAlive)
            {
                _board.ClearUnit(target.Coord);
                target.Block = 0;
                target.PendingCarryOverBlocks.Clear();
                target.Statuses.Clear();
                if (target.Side == BattleSide.Enemy)
                {
                    RefreshEnemyIntentStunStates();
                }
                AppendLog(logs, attacker != null ? attacker.UnitId : "ENV", BattleLogAction.UnitDied, target.UnitId, target.Coord);
            }
        }

        private void HealUnit(UnitState target, int amount, string sourceId, List<BattleLogEntry> logs)
        {
            if (target == null || !target.IsAlive || amount <= 0) return;

            int effectiveMax = target.GetEffectiveMaxHp(_board);
            int before = target.LiveHp;
            target.LiveHp = Math.Min(effectiveMax, target.LiveHp + amount);
            int actual = target.LiveHp - before;

            AppendLog(logs, sourceId, BattleLogAction.UnitHealed, target.UnitId, target.Coord, actual);
        }

        private void AddBlock(UnitState target, int amount, string sourceId, List<BattleLogEntry> logs)
        {
            if (target == null || !target.IsAlive || amount <= 0) return;

            target.Block += amount;
            SyncBlockStatus(target);
            AppendLog(logs, sourceId, BattleLogAction.BlockAdded, target.UnitId, target.Coord, amount, $"TotalBlock={target.Block}");
        }

        private void ApplyStatus(UnitState target, BattleStatusType type, int value, int durationTurns, string sourceId, List<BattleLogEntry> logs)
        {
            if (target == null || !target.IsAlive) return;

            if (type == BattleStatusType.Block)
            {
                AddBlock(target, Math.Max(1, value), sourceId, logs);
                return;
            }

            if (IsDebuff(type) && target.HasStatus(BattleStatusType.Invincible))
            {
                return;
            }

            if (target.Statuses.TryGetValue(type, out StatusEntry existing))
            {
                if (type == BattleStatusType.Poison || type == BattleStatusType.Critical || type == BattleStatusType.Warcry)
                {
                    existing.Value += value;
                    existing.RemainingTurns = Math.Max(existing.RemainingTurns, durationTurns);
                }
                else
                {
                    existing.Value = Math.Max(existing.Value, value);
                    existing.RemainingTurns = Math.Max(existing.RemainingTurns, durationTurns);
                }
            }
            else
            {
                target.Statuses.Add(type, new StatusEntry(type, durationTurns, value));
            }

            if (type == BattleStatusType.Daze && target.Side == BattleSide.Enemy)
            {
                RefreshEnemyIntentStunStates();
            }

            AppendLog(logs, sourceId, BattleLogAction.StatusApplied, target.UnitId, target.Coord, value, $"{type}:{durationTurns}t");

            if (type == BattleStatusType.Poison && target.IsAlive && !_isResolvingVenomSpark && HasActivePower(PowerCatalog.VenomSpark.PowerId))
            {
                _isResolvingVenomSpark = true;
                try
                {
                    int splashDmg = PowerCatalog.VenomSpark.ParamValue;
                    var neighbors = new List<HexCoord>(_board.GetNeighbors(target.Coord, excludeLocked: false));
                    neighbors.Sort(BattleBoardQuery.CompareCoords);

                    int hitCount = 0;
                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        if (TryGetLivingUnitAt(neighbors[i], out UnitState neighborEnemy) &&
                            neighborEnemy.Side == BattleSide.Enemy &&
                            !ReferenceEquals(neighborEnemy, target))
                        {
                            DealDamage(null, neighborEnemy, splashDmg, ignoreElement: true, isTriggeredDamage: true, logs: logs);
                            hitCount++;
                        }
                    }

                    if (hitCount > 0)
                    {
                        AppendLog(logs, "POWER", BattleLogAction.PassiveTriggered, targetId: PowerCatalog.VenomSpark.PowerId, targetCoord: target.Coord, value: splashDmg, detail: PowerCatalog.VenomSpark.Name);
                    }
                }
                finally
                {
                    _isResolvingVenomSpark = false;
                }
            }
        }

        private void NotifyTerrainChanged(HexCoord coord, List<BattleLogEntry> logs)
        {
            if (!HasActivePower(PowerCatalog.TerraGuard.PowerId))
            {
                return;
            }

            int blockAmt = PowerCatalog.TerraGuard.ParamValue;
            var neighbors = new List<HexCoord>(_board.GetNeighbors(coord, excludeLocked: false));
            neighbors.Sort(BattleBoardQuery.CompareCoords);

            int grantedCount = 0;
            for (int i = 0; i < neighbors.Count; i++)
            {
                if (TryGetLivingUnitAt(neighbors[i], out UnitState ally) &&
                    ally.Side == BattleSide.Ally &&
                    !ally.IsSubUnit)
                {
                    AddBlock(ally, blockAmt, PowerCatalog.TerraGuard.PowerId, logs);
                    grantedCount++;
                }
            }

            if (grantedCount > 0)
            {
                AppendLog(logs, "POWER", BattleLogAction.PassiveTriggered, targetId: PowerCatalog.TerraGuard.PowerId, targetCoord: coord, value: blockAmt, detail: PowerCatalog.TerraGuard.Name);
            }
        }

        private void TryTriggerDialEcho(UnitState target, List<BattleLogEntry> logs)
        {
            if (target == null || !target.IsAlive || target.Side != BattleSide.Ally || !HasActivePower(PowerCatalog.DialEcho.PowerId))
            {
                return;
            }

            int healAmt = Math.Max(1, (int)Math.Round(target.GetEffectiveMaxHp(_board) * (PowerCatalog.DialEcho.ParamValue / 100f)));
            HealUnit(target, healAmt, PowerCatalog.DialEcho.PowerId, logs);
            AppendLog(logs, "POWER", BattleLogAction.PassiveTriggered, targetId: target.UnitId, value: healAmt, detail: PowerCatalog.DialEcho.Name);
        }

        private void CleanseDebuffs(UnitState target, string sourceId, List<BattleLogEntry> logs)
        {
            if (target == null || !target.IsAlive) return;

            var toRemove = new List<BattleStatusType>();
            foreach (BattleStatusType type in target.Statuses.Keys)
            {
                if (IsDebuff(type))
                {
                    toRemove.Add(type);
                }
            }

            if (toRemove.Count == 0)
            {
                return;
            }

            toRemove.Sort();
            bool dazeRemovedOnEnemy = false;
            for (int i = 0; i < toRemove.Count; i++)
            {
                BattleStatusType removedType = toRemove[i];
                target.Statuses.Remove(removedType);
                if (removedType == BattleStatusType.Daze && target.Side == BattleSide.Enemy)
                {
                    dazeRemovedOnEnemy = true;
                }
                AppendLog(logs, sourceId, BattleLogAction.StatusRemoved, target.UnitId, target.Coord, detail: removedType.ToString());
            }

            if (dazeRemovedOnEnemy)
            {
                RefreshEnemyIntentStunStates();
            }
        }

        private void MoveOrSwapAlly(UnitState sourceAlly, HexCellState targetCell, List<BattleLogEntry> logs)
        {
            HexCoord from = sourceAlly.Coord;
            HexCoord to = targetCell.Coord;

            if (TryGetLivingUnitAt(to, out UnitState otherAlly) && otherAlly.Side == BattleSide.Ally)
            {
                sourceAlly.Coord = to;
                otherAlly.Coord = from;
                _board.PlaceUnit(to, sourceAlly.UnitId);
                _board.PlaceUnit(from, otherAlly.UnitId);
                AppendLog(logs, sourceAlly.UnitId, BattleLogAction.UnitMoved, otherAlly.UnitId, to, detail: $"Swap {from}<->{to}");
            }
            else
            {
                _board.ClearUnit(from);
                sourceAlly.Coord = to;
                _board.PlaceUnit(to, sourceAlly.UnitId);
                AppendLog(logs, sourceAlly.UnitId, BattleLogAction.UnitMoved, sourceAlly.UnitId, to, detail: $"Move {from}->{to}");
            }
        }

        private bool EvaluateEndCondition(List<BattleLogEntry> logs)
        {
            if (Outcome != BattleOutcome.Ongoing)
            {
                return true;
            }

            bool anyAllyAlive = HasAnyLivingAlly();
            bool anyEnemyAlive = HasAnyLivingEnemy();

            if (!anyAllyAlive && !anyEnemyAlive)
            {
                Outcome = BattleOutcome.Draw;
                Phase = BattlePhase.Ended;
                AppendLog(logs, "SYSTEM", BattleLogAction.BattleEnded, value: Turn, detail: "Draw:SimultaneousElimination");
                return true;
            }

            if (!anyEnemyAlive)
            {
                Outcome = BattleOutcome.Victory;
                Phase = BattlePhase.Ended;
                AppendLog(logs, "SYSTEM", BattleLogAction.BattleEnded, value: Turn, detail: "Victory");
                return true;
            }

            if (!anyAllyAlive)
            {
                Outcome = BattleOutcome.Defeat;
                Phase = BattlePhase.Ended;
                AppendLog(logs, "SYSTEM", BattleLogAction.BattleEnded, value: Turn, detail: "Defeat");
                return true;
            }

            return false;
        }

        private UnitState SelectEnemySingleTarget(UnitState attacker)
        {
            // 1. Taunt override (deterministic tie-break: distance, then frontmost X desc, Y desc, UnitId)
            UnitState tauntTarget = null;
            int bestTauntDist = int.MaxValue;
            for (int i = 0; i < _allies.Count; i++)
            {
                UnitState ally = _allies[i];
                if (!ally.IsAlive || !ally.HasStatus(BattleStatusType.Taunt)) continue;
                int dist = attacker.Coord.GetDistance(ally.Coord);
                if (tauntTarget == null ||
                    dist < bestTauntDist ||
                    (dist == bestTauntDist && ally.Coord.X > tauntTarget.Coord.X) ||
                    (dist == bestTauntDist && ally.Coord.X == tauntTarget.Coord.X && ally.Coord.Y > tauntTarget.Coord.Y) ||
                    (dist == bestTauntDist && ally.Coord.X == tauntTarget.Coord.X && ally.Coord.Y == tauntTarget.Coord.Y &&
                     string.Compare(ally.UnitId, tauntTarget.UnitId, StringComparison.Ordinal) < 0))
                {
                    bestTauntDist = dist;
                    tauntTarget = ally;
                }
            }
            if (tauntTarget != null) return tauntTarget;

            // 2. Closest hex distance, then frontmost (-X closest to 0 -> largest X), then Y desc
            UnitState closest = null;
            int bestDist = int.MaxValue;
            for (int i = 0; i < _allies.Count; i++)
            {
                UnitState ally = _allies[i];
                if (!ally.IsAlive) continue;
                int dist = attacker.Coord.GetDistance(ally.Coord);
                if (closest == null ||
                    dist < bestDist ||
                    (dist == bestDist && ally.Coord.X > closest.Coord.X) ||
                    (dist == bestDist && ally.Coord.X == closest.Coord.X && ally.Coord.Y > closest.Coord.Y) ||
                    (dist == bestDist && ally.Coord.X == closest.Coord.X && ally.Coord.Y == closest.Coord.Y &&
                     string.Compare(ally.UnitId, closest.UnitId, StringComparison.Ordinal) < 0))
                {
                    bestDist = dist;
                    closest = ally;
                }
            }

            if (closest == null) return null;

            // 3. Cover redirect (deterministic frontmost Cover ally)
            if (!closest.HasStatus(BattleStatusType.Cover))
            {
                UnitState coverAlly = null;
                for (int i = 0; i < _allies.Count; i++)
                {
                    UnitState ally = _allies[i];
                    if (!ally.IsAlive || !ally.HasStatus(BattleStatusType.Cover)) continue;
                    if (coverAlly == null ||
                        ally.Coord.X > coverAlly.Coord.X ||
                        (ally.Coord.X == coverAlly.Coord.X && ally.Coord.Y > coverAlly.Coord.Y) ||
                        (ally.Coord.X == coverAlly.Coord.X && ally.Coord.Y == coverAlly.Coord.Y &&
                         string.Compare(ally.UnitId, coverAlly.UnitId, StringComparison.Ordinal) < 0))
                    {
                        coverAlly = ally;
                    }
                }
                if (coverAlly != null) return coverAlly;
            }

            return closest;
        }

        private UnitState SelectFrontmostLivingEnemy()
        {
            UnitState tauntBest = null;
            UnitState best = null;
            for (int i = 0; i < _enemies.Count; i++)
            {
                UnitState enemy = _enemies[i];
                if (!enemy.IsAlive) continue;

                if (enemy.HasStatus(BattleStatusType.Taunt) &&
                    (tauntBest == null || enemy.Coord.X < tauntBest.Coord.X ||
                     (enemy.Coord.X == tauntBest.Coord.X && enemy.Coord.Y > tauntBest.Coord.Y) ||
                     (enemy.Coord.X == tauntBest.Coord.X && enemy.Coord.Y == tauntBest.Coord.Y &&
                      string.Compare(enemy.UnitId, tauntBest.UnitId, StringComparison.Ordinal) < 0)))
                {
                    tauntBest = enemy;
                }

                if (best == null || enemy.Coord.X < best.Coord.X ||
                    (enemy.Coord.X == best.Coord.X && enemy.Coord.Y > best.Coord.Y) ||
                    (enemy.Coord.X == best.Coord.X && enemy.Coord.Y == best.Coord.Y &&
                     string.Compare(enemy.UnitId, best.UnitId, StringComparison.Ordinal) < 0))
                {
                    best = enemy;
                }
            }
            return tauntBest ?? best;
        }

        private UnitState SelectPoisonedOrDebuffedOrFrontmostLivingEnemy()
        {
            UnitState poisoned = SelectBestMatchingEnemy(u => u.HasStatus(BattleStatusType.Poison));
            if (poisoned != null) return poisoned;

            UnitState debuffed = SelectBestMatchingEnemy(HasAnyDebuff);
            if (debuffed != null) return debuffed;

            return SelectFrontmostLivingEnemy();
        }

        private UnitState SelectControlledOrFrontmostLivingEnemy()
        {
            UnitState controlled = SelectBestMatchingEnemy(IsControlled);
            return controlled ?? SelectFrontmostLivingEnemy();
        }

        private UnitState SelectBestMatchingEnemy(Func<UnitState, bool> predicate)
        {
            UnitState tauntMatch = null;
            UnitState normalMatch = null;
            for (int i = 0; i < _enemies.Count; i++)
            {
                UnitState enemy = _enemies[i];
                if (!enemy.IsAlive || !predicate(enemy)) continue;

                if (enemy.HasStatus(BattleStatusType.Taunt) && IsBetterFrontEnemy(enemy, tauntMatch))
                {
                    tauntMatch = enemy;
                }

                if (IsBetterFrontEnemy(enemy, normalMatch))
                {
                    normalMatch = enemy;
                }
            }

            return tauntMatch ?? normalMatch;
        }

        private static bool IsBetterFrontEnemy(UnitState candidate, UnitState current)
        {
            if (current == null) return true;
            if (candidate.Coord.X != current.Coord.X) return candidate.Coord.X < current.Coord.X;
            if (candidate.Coord.Y != current.Coord.Y) return candidate.Coord.Y > current.Coord.Y;
            return string.Compare(candidate.UnitId, current.UnitId, StringComparison.Ordinal) < 0;
        }

        private static int CountActiveDebuffs(UnitState unit)
        {
            if (unit == null) return 0;
            int count = 0;
            foreach (BattleStatusType type in unit.Statuses.Keys)
            {
                if (IsDebuff(type))
                {
                    count++;
                }
            }
            return count;
        }

        private static bool IsControlled(UnitState unit)
        {
            return unit != null &&
                   (unit.HasStatus(BattleStatusType.Daze) ||
                    unit.HasStatus(BattleStatusType.Slow) ||
                    unit.HasStatus(BattleStatusType.Weak));
        }

        private static bool HasAnyDebuff(UnitState unit)
        {
            return CountActiveDebuffs(unit) > 0;
        }

        private int ScaleIntentDamageByStatuses(UnitState enemy, int baseIntentDamage)
        {
            float dmg = baseIntentDamage;
            TerrainModifierSummary terrain = BattleBoardQuery.ComputeStandingTerrainBonus(_board, enemy.Coord, enemy.Stars);
            if (terrain.BonusAtk != 0)
            {
                dmg += (int)Math.Round(baseIntentDamage * terrain.BonusAtk / 100f);
            }
            if (enemy.Statuses.TryGetValue(BattleStatusType.Warcry, out StatusEntry warcry))
            {
                dmg += warcry.Value > 0 ? warcry.Value : (int)Math.Round(baseIntentDamage * 0.25f);
            }
            if (enemy.Statuses.TryGetValue(BattleStatusType.Weak, out StatusEntry weak))
            {
                int pct = weak.Value > 0 ? weak.Value : 25;
                dmg *= (100 - pct) / 100f;
            }
            return Math.Max(0, (int)Math.Round(dmg));
        }

        private static int ResolveIntentStatusValue(EnemyIntentSnapshot intent)
        {
            if (intent.StatusValue > 0)
            {
                return intent.StatusValue;
            }
            return intent.StatusToApply == BattleStatusType.Poison ? 3 : 25;
        }

        private void RefreshEnemyIntentStunStates()
        {
            for (int i = 0; i < _currentIntents.Count; i++)
            {
                EnemyIntentSnapshot old = _currentIntents[i];
                if (_unitsById.TryGetValue(old.EnemyUnitId, out UnitState enemy))
                {
                    bool stunned = enemy.IsAlive && enemy.HasStatus(BattleStatusType.Daze);
                    if (old.IsStunned != stunned)
                    {
                        _currentIntents[i] = new EnemyIntentSnapshot(
                            old.EnemyUnitId,
                            old.EnemyName,
                            old.Coord,
                            old.Kind,
                            old.Damage,
                            old.Block,
                            old.StatusToApply,
                            old.StatusDuration,
                            old.IsAoe,
                            old.TargetUnitId,
                            stunned,
                            old.StatusValue);
                    }
                }
            }
        }

        private static void SyncBlockStatus(UnitState target)
        {
            if (target.Block > 0)
            {
                int duration = target.Side == BattleSide.Ally ? 1 : -1;
                if (target.Statuses.TryGetValue(BattleStatusType.Block, out StatusEntry existing))
                {
                    existing.Value = target.Block;
                    existing.RemainingTurns = duration;
                }
                else
                {
                    target.Statuses[BattleStatusType.Block] = new StatusEntry(BattleStatusType.Block, duration, target.Block);
                }
            }
            else
            {
                target.Statuses.Remove(BattleStatusType.Block);
            }
        }

        private ElementType FindAdjacentHeroElement(HexCoord center)
        {
            IReadOnlyList<HexCoord> neighbors = _board.GetNeighbors(center, excludeLocked: true);
            var sorted = new List<HexCoord>(neighbors);
            sorted.Sort(BattleBoardQuery.CompareCoords);

            for (int i = 0; i < sorted.Count; i++)
            {
                if (TryGetLivingUnitAt(sorted[i], out UnitState unit) && unit.Side == BattleSide.Ally && unit.Element != ElementType.None)
                {
                    return unit.Element;
                }
            }
            for (int i = 0; i < sorted.Count; i++)
            {
                if (TryGetLivingUnitAt(sorted[i], out UnitState unit) && unit.Element != ElementType.None)
                {
                    return unit.Element;
                }
            }
            return ElementType.None;
        }

        private EnemyIntentSnapshot FindIntentForEnemy(string enemyUnitId)
        {
            for (int i = 0; i < _currentIntents.Count; i++)
            {
                if (string.Equals(_currentIntents[i].EnemyUnitId, enemyUnitId, StringComparison.Ordinal))
                {
                    return _currentIntents[i];
                }
            }
            return null;
        }

        private CardInstance FindCardInHand(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return null;
            for (int i = 0; i < _hand.Count; i++)
            {
                if (string.Equals(_hand[i].InstanceId, instanceId, StringComparison.Ordinal))
                {
                    return _hand[i];
                }
            }
            return null;
        }

        private UnitState FindBestLivingAlly()
        {
            UnitState best = null;
            int bestAtk = -1;
            for (int i = 0; i < _allies.Count; i++)
            {
                UnitState ally = _allies[i];
                if (!ally.IsAlive || ally.IsSubUnit) continue;
                int atk = ally.GetEffectiveAtk(_board);
                if (best == null || atk > bestAtk)
                {
                    best = ally;
                    bestAtk = atk;
                }
            }
            return best;
        }

        private UnitState FindLowestHpRatioLivingAlly()
        {
            UnitState best = null;
            float bestRatio = float.MaxValue;
            for (int i = 0; i < _allies.Count; i++)
            {
                UnitState ally = _allies[i];
                if (!ally.IsAlive) continue;
                float ratio = (float)ally.LiveHp / ally.GetEffectiveMaxHp(_board);
                if (best == null || ratio < bestRatio)
                {
                    best = ally;
                    bestRatio = ratio;
                }
            }
            return best;
        }

        private UnitState FindLivingAllyByDefinition(string heroId)
        {
            for (int i = 0; i < _allies.Count; i++)
            {
                if (_allies[i].IsAlive && string.Equals(_allies[i].DefinitionId, heroId, StringComparison.Ordinal))
                {
                    return _allies[i];
                }
            }
            return null;
        }

        private bool TryGetLivingUnitAt(HexCoord coord, out UnitState unit)
        {
            unit = null;
            if (!_board.TryGetCell(coord, out HexCellState cell) || string.IsNullOrEmpty(cell.OccupantUnitId))
            {
                return false;
            }

            if (_unitsById.TryGetValue(cell.OccupantUnitId, out UnitState candidate) && candidate.IsAlive)
            {
                unit = candidate;
                return true;
            }

            return false;
        }

        private bool HasAnyLivingAlly()
        {
            for (int i = 0; i < _allies.Count; i++)
            {
                if (_allies[i].IsAlive && !_allies[i].IsSubUnit) return true;
            }
            return false;
        }

        private bool HasAnyLivingEnemy()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsAlive && !_enemies[i].IsSubUnit) return true;
            }
            return false;
        }

        private BattleUnitSnapshot CreateUnitSnapshot(UnitState u)
        {
            var statuses = new List<StatusSnapshot>(u.Statuses.Count);
            foreach (StatusEntry entry in u.Statuses.Values)
            {
                statuses.Add(new StatusSnapshot(entry.Type, entry.RemainingTurns, entry.Value));
            }
            statuses.Sort((a, b) => a.Type.CompareTo(b.Type));

            return new BattleUnitSnapshot(
                u.UnitId,
                u.DefinitionId,
                u.Name,
                u.Role,
                u.Side,
                u.Element,
                u.Stars,
                u.IsBoss,
                u.Coord,
                u.GetEffectiveMaxHp(_board),
                u.LiveHp,
                u.Block,
                u.BaseAtk,
                u.GetEffectiveAtk(_board),
                u.BaseSpd,
                u.GetEffectiveSpd(_board),
                u.IsAlive,
                statuses.AsReadOnly(),
                u.IsSubUnit);
        }

        private void AppendLog(
            List<BattleLogEntry> batch,
            string actorId,
            BattleLogAction action,
            string targetId = null,
            HexCoord? targetCoord = null,
            int value = 0,
            string detail = null)
        {
            var entry = new BattleLogEntry(_nextLogSeq++, Turn, Phase, actorId, action, targetId, targetCoord, value, detail);
            _logEntries.Add(entry);
            batch.Add(entry);
        }

        private void FlushLogs(List<BattleLogEntry> logs)
        {
            if (logs.Count > 0)
            {
                LogsAppended?.Invoke(logs.AsReadOnly());
            }
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke(GetSnapshot());
        }

        private static bool IsDebuff(BattleStatusType type)
        {
            return type == BattleStatusType.Slow ||
                   type == BattleStatusType.Weak ||
                   type == BattleStatusType.Poison ||
                   type == BattleStatusType.Daze;
        }

        private static bool TryMapStatusId(string statusId, out BattleStatusType type)
        {
            switch (statusId)
            {
                case "STATUS_BLOCK": type = BattleStatusType.Block; return true;
                case "STATUS_COVER": type = BattleStatusType.Cover; return true;
                case "STATUS_TAUNT": type = BattleStatusType.Taunt; return true;
                case "STATUS_HASTE": type = BattleStatusType.Haste; return true;
                case "STATUS_WARCRY": type = BattleStatusType.Warcry; return true;
                case "STATUS_CRITICAL": type = BattleStatusType.Critical; return true;
                case "STATUS_REGEN": type = BattleStatusType.Regen; return true;
                case "STATUS_REFLECT": type = BattleStatusType.Reflect; return true;
                case "STATUS_INVINCIBLE": type = BattleStatusType.Invincible; return true;
                case "STATUS_SLOW": type = BattleStatusType.Slow; return true;
                case "STATUS_WEAK": type = BattleStatusType.Weak; return true;
                case "STATUS_POISON": type = BattleStatusType.Poison; return true;
                case "STATUS_DAZE": type = BattleStatusType.Daze; return true;
                default: type = BattleStatusType.Block; return false;
            }
        }

        private static HexBoard CloneBoard(HexBoard source)
        {
            HexBoard board = HexBoard.CreateDemo20Board();
            if (source == null)
            {
                return board;
            }

            IReadOnlyList<HexCoord> coords = board.GetAllCoords();
            for (int i = 0; i < coords.Count; i++)
            {
                HexCoord coord = coords[i];
                if (!source.TryGetCell(coord, out HexCellState src)) continue;

                HexCellState dst = board.GetCell(coord);
                dst.Terrain = src.Terrain ?? TerrainCatalog.Plain;
                dst.IsLocked = src.IsLocked;
                dst.PreventCardTurns = src.PreventCardTurns;
                dst.DoubleEffectTurns = src.DoubleEffectTurns;
                dst.Trap = src.Trap != null ? new HexTrapState(src.Trap.TrapId, src.Trap.OwnerSide, src.Trap.TurnsRemaining, src.Trap.BaseDamage, src.Trap.BonusElementDamage) : null;
                dst.Spirit = src.Spirit != null ? new HexSpiritState(src.Spirit.Element, src.Spirit.OwnerSide, src.Spirit.TurnsRemaining) : null;
                dst.Structure = src.Structure != null ? new HexStructureState(src.Structure.StructureId, src.Structure.OwnerSide, src.Structure.TurnsRemaining) : null;
            }

            return board;
        }

        private static void ValidateEnemyDeployment(
            HexBoard board,
            IReadOnlyList<EnemyDeploymentSlot> enemySlots,
            IReadOnlyDictionary<string, EnemyDefinition> enemyCatalog)
        {
            if (enemySlots == null || enemySlots.Count == 0)
            {
                throw new ArgumentException("At least one enemy must be deployed.");
            }

            var seenCoords = new HashSet<HexCoord>();
            for (int i = 0; i < enemySlots.Count; i++)
            {
                EnemyDeploymentSlot slot = enemySlots[i];
                if (string.IsNullOrWhiteSpace(slot.EnemyId) || !enemyCatalog.ContainsKey(slot.EnemyId))
                {
                    throw new ArgumentException($"Unknown enemy id '{slot.EnemyId}' at index {i}.");
                }

                if (!board.IsValidCoord(slot.Coord) || !board.IsEnemySide(slot.Coord))
                {
                    throw new ArgumentException($"Enemy coord {slot.Coord} at index {i} must be on Enemy side (X > 0).");
                }

                if (!seenCoords.Add(slot.Coord))
                {
                    throw new ArgumentException($"Duplicate enemy coord {slot.Coord} at index {i}.");
                }

                HexCellState cell = board.GetCell(slot.Coord);
                if (cell.IsLocked || cell.HasOccupantUnit || cell.HasSpawnedObject)
                {
                    throw new ArgumentException($"Enemy coord {slot.Coord} at index {i} is locked or occupied.");
                }
            }
        }

        private static bool HasDuplicateEnemyIds(IReadOnlyList<EnemyDeploymentSlot> slots)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < slots.Count; i++)
            {
                if (!seen.Add(slots[i].EnemyId))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
