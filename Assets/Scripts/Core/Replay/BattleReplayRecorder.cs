using System;
using System.Collections.Generic;
using Game.Core.Run;

namespace Game.Core.Replay
{
    /// <summary>
    /// Records valid, successfully executed player commands, per-command/per-turn state hashes,
    /// and final unit outcomes to build an immutable <see cref="BattleReplayLog"/>.
    /// Cancelled or rejected commands are strictly ignored.
    /// </summary>
    public sealed class BattleReplayRecorder
    {
        private readonly string _matchId;
        private readonly ReplayInitialConfig _initialConfig;
        private readonly ulong _initialStateHash;
        private readonly bool _captureTurnSnapshots;
        private readonly List<ReplayActionRecord> _actions = new List<ReplayActionRecord>();
        private readonly List<ReplayTurnCheckpoint> _turnCheckpoints = new List<ReplayTurnCheckpoint>();
        private readonly List<BattleStateSnapshot> _turnSnapshots = new List<BattleStateSnapshot>();
        private readonly HashSet<int> _checkpointTurns = new HashSet<int>();

        private BattleStateSnapshot _latestSnapshot;
        private ulong _latestStateHash;

        public ReplayInitialConfig InitialConfig => _initialConfig;
        public ulong InitialStateHash => _initialStateHash;
        public int RecordedActionCount => _actions.Count;
        public IReadOnlyList<ReplayActionRecord> Actions => _actions.ToArray();
        public IReadOnlyList<ReplayTurnCheckpoint> TurnCheckpoints => _turnCheckpoints.ToArray();

        public BattleReplayRecorder(
            ReplayInitialConfig initialConfig,
            BattleStateSnapshot initialSnapshot,
            string matchId = null,
            bool captureTurnSnapshots = true)
        {
            _initialConfig = initialConfig ?? throw new ArgumentNullException(nameof(initialConfig));
            if (initialSnapshot == null) throw new ArgumentNullException(nameof(initialSnapshot));

            _matchId = string.IsNullOrEmpty(matchId)
                ? $"MATCH_{initialConfig.Mode}_{initialConfig.Seed}"
                : matchId;
            _captureTurnSnapshots = captureTurnSnapshots;
            _initialStateHash = BattleStateHasher.ComputeHash(initialSnapshot);
            _latestSnapshot = initialSnapshot;
            _latestStateHash = _initialStateHash;

            if (_captureTurnSnapshots)
            {
                _turnSnapshots.Add(initialSnapshot);
            }
        }

        /// <summary>
        /// Executes a <see cref="CardPlayRequest"/> on <paramref name="session"/> and records it
        /// ONLY if execution succeeds.
        /// </summary>
        public CardPlayResult ExecuteAndRecordPlayCard(IBattleSession session, CardPlayRequest request)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            int turnBefore = session.Turn;
            CardPlayResult result = session.PlayCard(request);
            if (result != null && result.Success)
            {
                RecordPlayCard(turnBefore, request, result, session.GetSnapshot());
            }
            return result;
        }

        /// <summary>
        /// Executes <see cref="IBattleSession.EndTurn"/> and records it ONLY if execution succeeds.
        /// </summary>
        public EndTurnResult ExecuteAndRecordEndTurn(IBattleSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            int turnBefore = session.Turn;
            EndTurnResult result = session.EndTurn();
            if (result != null && result.Success)
            {
                RecordEndTurn(turnBefore, result, session.GetSnapshot());
            }
            return result;
        }

        /// <summary>
        /// Executes <see cref="IBattleSession.Forfeit"/> and records it ONLY if execution succeeds.
        /// </summary>
        public EndTurnResult ExecuteAndRecordForfeit(IBattleSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            int turnBefore = session.Turn;
            EndTurnResult result = session.Forfeit();
            if (result != null && result.Success)
            {
                RecordForfeit(turnBefore, result, session.GetSnapshot());
            }
            return result;
        }

        /// <summary>
        /// Records a successfully executed PlayCard command. Rejected/failed results are ignored.
        /// </summary>
        public bool RecordPlayCard(
            int turnBefore,
            CardPlayRequest request,
            CardPlayResult result,
            BattleStateSnapshot postSnapshot)
        {
            if (request == null || result == null || !result.Success || postSnapshot == null)
            {
                return false;
            }

            ulong postHash = BattleStateHasher.ComputeHash(postSnapshot);
            CardHalfType? effectiveHalf = result.PlayedHalf ?? request.PreferredHalf;
            string cardId = FindCardId(request.CardInstanceId, postSnapshot);

            var record = new ReplayActionRecord(
                sequenceIndex: _actions.Count,
                turn: turnBefore,
                commandType: ReplayCommandType.PlayCard,
                cardInstanceId: request.CardInstanceId,
                cardId: cardId,
                playedHalf: effectiveHalf,
                targetCoord: request.TargetCoord,
                sourceUnitId: request.SourceUnitId,
                expectedPostCommandHash: postHash,
                postCommandOutcome: result.OutcomeAfterPlay);

            _actions.Add(record);
            _latestSnapshot = postSnapshot;
            _latestStateHash = postHash;

            if (result.OutcomeAfterPlay != BattleOutcome.Ongoing)
            {
                AddTurnCheckpoint(turnBefore, result.OutcomeAfterPlay, postHash, postSnapshot);
            }

            return true;
        }

        /// <summary>
        /// Records a successfully executed EndTurn command. Rejected/failed results are ignored.
        /// </summary>
        public bool RecordEndTurn(
            int turnBefore,
            EndTurnResult result,
            BattleStateSnapshot postSnapshot)
        {
            if (result == null || !result.Success || postSnapshot == null)
            {
                return false;
            }

            ulong postHash = BattleStateHasher.ComputeHash(postSnapshot);
            var record = new ReplayActionRecord(
                sequenceIndex: _actions.Count,
                turn: turnBefore,
                commandType: ReplayCommandType.EndTurn,
                expectedPostCommandHash: postHash,
                postCommandOutcome: result.Outcome);

            _actions.Add(record);
            _latestSnapshot = postSnapshot;
            _latestStateHash = postHash;
            AddTurnCheckpoint(turnBefore, result.Outcome, postHash, postSnapshot);

            return true;
        }

        /// <summary>
        /// Records a successfully executed Forfeit command. Rejected/failed results are ignored.
        /// </summary>
        public bool RecordForfeit(
            int turnBefore,
            EndTurnResult result,
            BattleStateSnapshot postSnapshot)
        {
            if (result == null || !result.Success || postSnapshot == null)
            {
                return false;
            }

            ulong postHash = BattleStateHasher.ComputeHash(postSnapshot);
            var record = new ReplayActionRecord(
                sequenceIndex: _actions.Count,
                turn: turnBefore,
                commandType: ReplayCommandType.Forfeit,
                expectedPostCommandHash: postHash,
                postCommandOutcome: result.Outcome);

            _actions.Add(record);
            _latestSnapshot = postSnapshot;
            _latestStateHash = postHash;
            AddTurnCheckpoint(turnBefore, result.Outcome, postHash, postSnapshot);

            return true;
        }

        /// <summary>
        /// Produces a self-contained, immutable <see cref="BattleReplayLog"/> snapshot of everything recorded so far.
        /// </summary>
        public BattleReplayLog BuildReplayLog()
        {
            var unitStates = new List<ReplayUnitEndState>();
            if (_latestSnapshot != null)
            {
                if (_latestSnapshot.Allies != null)
                {
                    for (int i = 0; i < _latestSnapshot.Allies.Count; i++)
                    {
                        unitStates.Add(ReplayUnitEndState.FromSnapshot(_latestSnapshot.Allies[i]));
                    }
                }

                if (_latestSnapshot.Enemies != null)
                {
                    for (int i = 0; i < _latestSnapshot.Enemies.Count; i++)
                    {
                        unitStates.Add(ReplayUnitEndState.FromSnapshot(_latestSnapshot.Enemies[i]));
                    }
                }
            }

            return new BattleReplayLog(
                matchId: _matchId,
                initialConfig: _initialConfig,
                initialStateHash: _initialStateHash,
                actions: _actions.ToArray(),
                turnCheckpoints: _turnCheckpoints.ToArray(),
                finalOutcome: _latestSnapshot != null ? _latestSnapshot.Outcome : BattleOutcome.Ongoing,
                finalTurn: _latestSnapshot != null ? _latestSnapshot.Turn : 1,
                finalStateHash: _latestStateHash,
                finalUnitStates: unitStates.ToArray(),
                turnSnapshots: _captureTurnSnapshots ? _turnSnapshots.ToArray() : Array.Empty<BattleStateSnapshot>());
        }

        private void AddTurnCheckpoint(int turn, BattleOutcome outcome, ulong postTurnHash, BattleStateSnapshot snapshot)
        {
            if (_checkpointTurns.Add(turn))
            {
                _turnCheckpoints.Add(new ReplayTurnCheckpoint(turn, outcome, postTurnHash, _actions.Count - 1));
                if (_captureTurnSnapshots && snapshot != null)
                {
                    _turnSnapshots.Add(snapshot);
                }
            }
        }

        private static string FindCardId(string cardInstanceId, BattleStateSnapshot fallbackSnapshot)
        {
            if (string.IsNullOrEmpty(cardInstanceId))
            {
                return string.Empty;
            }

            // BattleSession deterministic format: CI_{index:D3}_{CardId}
            if (cardInstanceId.StartsWith("CI_", StringComparison.Ordinal) && cardInstanceId.Length > 7 && cardInstanceId[6] == '_')
            {
                return cardInstanceId.Substring(7);
            }

            if (fallbackSnapshot != null && fallbackSnapshot.Hand != null)
            {
                for (int i = 0; i < fallbackSnapshot.Hand.Count; i++)
                {
                    if (string.Equals(fallbackSnapshot.Hand[i].InstanceId, cardInstanceId, StringComparison.Ordinal))
                    {
                        return fallbackSnapshot.Hand[i].CardId;
                    }
                }
            }

            return string.Empty;
        }
    }

    /// <summary>
    /// Decorator over <see cref="IBattleSession"/> that transparently records all valid, successfully executed
    /// commands into an internal <see cref="BattleReplayRecorder"/> while ignoring rejected or cancelled actions.
    /// </summary>
    public sealed class RecordedBattleSession : IBattleSession
    {
        private readonly IBattleSession _inner;
        private readonly BattleReplayRecorder _recorder;

        public IBattleSession InnerSession => _inner;
        public BattleReplayRecorder Recorder => _recorder;

        public ulong Seed => _inner.Seed;
        public int Turn => _inner.Turn;
        public BattlePhase Phase => _inner.Phase;
        public BattleOutcome Outcome => _inner.Outcome;
        public int Energy => _inner.Energy;
        public int MaxEnergy => _inner.MaxEnergy;
        public int TurnsUntilTowerTick => _inner.TurnsUntilTowerTick;
        public int DrawPileCount => _inner.DrawPileCount;
        public int DiscardPileCount => _inner.DiscardPileCount;
        public int BurnedPileCount => _inner.BurnedPileCount;

        public IReadOnlyList<CardInstanceSnapshot> Hand => _inner.Hand;
        public IReadOnlyList<EnemyIntentSnapshot> EnemyIntents => _inner.EnemyIntents;
        public IReadOnlyList<BattleLogEntry> LogEntries => _inner.LogEntries;

        public event Action<BattleStateSnapshot> StateChanged
        {
            add { _inner.StateChanged += value; }
            remove { _inner.StateChanged -= value; }
        }

        public event Action<IReadOnlyList<BattleLogEntry>> LogsAppended
        {
            add { _inner.LogsAppended += value; }
            remove { _inner.LogsAppended -= value; }
        }

        public RecordedBattleSession(
            IBattleSession innerSession,
            ReplayInitialConfig initialConfig,
            string matchId = null,
            bool captureTurnSnapshots = true)
        {
            _inner = innerSession ?? throw new ArgumentNullException(nameof(innerSession));
            if (initialConfig == null) throw new ArgumentNullException(nameof(initialConfig));
            _recorder = new BattleReplayRecorder(initialConfig, _inner.GetSnapshot(), matchId, captureTurnSnapshots);
        }

        public static RecordedBattleSession Create(
            BattleConfig config,
            ReplayBattleMode mode = ReplayBattleMode.QuickMatch,
            ReplayRunContext runContext = null,
            string matchId = null,
            bool captureTurnSnapshots = true)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            ReplayInitialConfig initialConfig = ReplayInitialConfig.FromBattleConfig(config, mode, runContext);
            var session = new BattleSession(initialConfig.CreateBattleConfig());
            return new RecordedBattleSession(session, initialConfig, matchId, captureTurnSnapshots);
        }

        public static RecordedBattleSession CreateQuickMatch(
            ulong seed = 20261220UL,
            IReadOnlyList<DeploymentSlot> customAllyDeployments = null,
            IReadOnlyList<EnemyDeploymentSlot> customEnemyDeployments = null,
            IReadOnlyList<DualPurposeCardDefinition> customDeck = null,
            string matchId = null,
            bool captureTurnSnapshots = true)
        {
            BattleConfig config = BattleConfig.CreateQuickMatch(
                seed,
                customAllyDeployments,
                customEnemyDeployments,
                customDeck);
            return Create(config, ReplayBattleMode.QuickMatch, null, matchId, captureTurnSnapshots);
        }

        public static RecordedBattleSession CreateForRun(
            IRunController run,
            bool carryOverHeroHp = true,
            string matchId = null,
            bool captureTurnSnapshots = true)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            BattleConfig config = ReplayInitialConfig.CreateRunBattleConfig(run, carryOverHeroHp);
            ReplayInitialConfig initialConfig = ReplayInitialConfig.FromRun(run, config);
            var session = new BattleSession(initialConfig.CreateBattleConfig());
            return new RecordedBattleSession(session, initialConfig, matchId, captureTurnSnapshots);
        }

        public BattleStateSnapshot GetSnapshot()
        {
            return _inner.GetSnapshot();
        }

        public CardPlayResult CanPlayCard(CardPlayRequest request)
        {
            // Preview/validation never mutates or records commands.
            return _inner.CanPlayCard(request);
        }

        public CardPlayResult PlayCard(CardPlayRequest request)
        {
            return _recorder.ExecuteAndRecordPlayCard(_inner, request);
        }

        public CardPlayResult PlayCard(string cardInstanceId, CardHalfType halfType, HexCoord targetCoord, string sourceUnitId = null)
        {
            return PlayCard(new CardPlayRequest(cardInstanceId, targetCoord, halfType, sourceUnitId));
        }

        public CardPlayResult PlayCard(string cardInstanceId, HexCoord targetCoord, string sourceUnitId = null)
        {
            return PlayCard(new CardPlayRequest(cardInstanceId, targetCoord, null, sourceUnitId));
        }

        public EndTurnResult EndTurn()
        {
            return _recorder.ExecuteAndRecordEndTurn(_inner);
        }

        public EndTurnResult Forfeit()
        {
            return _recorder.ExecuteAndRecordForfeit(_inner);
        }

        public BattleReplayLog BuildReplayLog()
        {
            return _recorder.BuildReplayLog();
        }
    }

    /// <summary>
    /// Pure C# in-memory store for holding the most recent completed (or in-progress) Last-Match replay log.
    /// </summary>
    public sealed class LastMatchReplayStore
    {
        public BattleReplayLog LastMatch { get; private set; }
        public bool HasLastMatch => LastMatch != null;

        public void SetLastMatch(BattleReplayLog replayLog)
        {
            LastMatch = replayLog;
        }

        public void Clear()
        {
            LastMatch = null;
        }

        public bool TryCreatePlayer(
            out BattleReplayPlayer player,
            out ReplayVerificationResult error,
            ReplayPlaybackOptions options = null)
        {
            return BattleReplayPlayer.TryCreate(LastMatch, out player, out error, options);
        }
    }
}
