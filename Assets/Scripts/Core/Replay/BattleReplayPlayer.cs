using System;
using System.Collections.Generic;

namespace Game.Core.Replay
{
    /// <summary>
    /// Deterministic, Pure C# Last-Match Replay player and verifier.
    /// Reconstructs a completely independent <see cref="BattleSession"/> from <see cref="ReplayInitialConfig"/>,
    /// supports step-by-step (<see cref="StepForward"/> / <see cref="StepNext"/> / <see cref="StepToTurn"/>) and
    /// full playback (<see cref="PlayAll"/> / <see cref="PlayToEnd"/> / <see cref="RunToEnd"/>),
    /// verifies per-step and per-turn <see cref="BattleStateHasher"/> hashes plus final unit HP/outcomes,
    /// and never throws unhandled crashes on empty, corrupted, or desynced logs.
    /// </summary>
    public sealed class BattleReplayPlayer
    {
        private readonly BattleReplayLog _log;
        private readonly ReplayPlaybackOptions _options;
        private readonly Dictionary<int, ReplayTurnCheckpoint> _checkpointsByTurn = new Dictionary<int, ReplayTurnCheckpoint>();
        private readonly List<ReplayTurnVerification> _turnVerifications = new List<ReplayTurnVerification>();

        private BattleSession _session;
        private int _currentActionIndex;

        public BattleReplayLog Log => _log;
        public IBattleSession Session => _session;
        public ReplayPlaybackStatus Status { get; private set; }
        public bool IsValidLog => Status != ReplayPlaybackStatus.CorruptedLog;
        public bool HasMoreSteps => IsValidLog && Status != ReplayPlaybackStatus.Failed && Status != ReplayPlaybackStatus.Completed && _log != null && _log.Actions != null && _currentActionIndex < _log.Actions.Count;
        public int CurrentActionIndex => _currentActionIndex;
        public int TotalActionCount => _log != null && _log.Actions != null ? _log.Actions.Count : 0;
        public int CurrentTurn => _session != null ? _session.Turn : 0;
        public BattleOutcome CurrentOutcome => _session != null ? _session.Outcome : BattleOutcome.Ongoing;
        public ReplayVerificationResult LastError { get; private set; }
        public IReadOnlyList<ReplayTurnVerification> TurnVerifications => _turnVerifications.ToArray();

        public BattleReplayPlayer(BattleReplayLog log, ReplayPlaybackOptions options = null)
        {
            _log = log;
            _options = options ?? new ReplayPlaybackOptions();
            Initialize();
        }

        public static bool TryCreate(
            BattleReplayLog log,
            out BattleReplayPlayer player,
            out ReplayVerificationResult error,
            ReplayPlaybackOptions options = null)
        {
            player = new BattleReplayPlayer(log, options);
            if (!player.IsValidLog || player.Status == ReplayPlaybackStatus.Failed)
            {
                error = player.LastError;
                return false;
            }

            error = null;
            return true;
        }

        public static bool TryCreateFromJson(
            string json,
            out BattleReplayPlayer player,
            out ReplayVerificationResult error,
            ReplayPlaybackOptions options = null)
        {
            if (!ReplayJsonSerializer.TryDeserialize(json, out BattleReplayLog log, out ReplayFailureReason reason, out string parseError))
            {
                player = null;
                error = ReplayVerificationResult.Fail(reason, parseError);
                return false;
            }

            return TryCreate(log, out player, out error, options);
        }

        public BattleStateSnapshot GetCurrentSnapshot()
        {
            return _session != null ? _session.GetSnapshot() : null;
        }

        public ulong ComputeCurrentHash()
        {
            return _session != null ? _session.ComputeStateHash() : 0UL;
        }

        /// <summary>
        /// Resets playback back to Turn 1 initial state by rebuilding a fresh <see cref="BattleSession"/>.
        /// </summary>
        public bool Reset()
        {
            Initialize();
            return IsValidLog && Status != ReplayPlaybackStatus.Failed;
        }

        /// <summary>
        /// Executes the next single recorded command and verifies state hash &amp; outcome parity.
        /// </summary>
        public ReplayStepResult StepForward()
        {
            if (!IsValidLog || Status == ReplayPlaybackStatus.Failed)
            {
                ReplayVerificationResult err = LastError ?? ReplayVerificationResult.Fail(ReplayFailureReason.CorruptedLog, "Replay log is invalid.");
                return ReplayStepResult.Fail(
                    err.FailureReason,
                    err.Message,
                    err.FailedStepIndex,
                    err.FailedTurn,
                    cardFailureReason: err.CardFailureReason,
                    expectedHash: err.ExpectedHash,
                    actualHash: err.ActualHash,
                    outcomeAfterStep: CurrentOutcome);
            }

            if (Status == ReplayPlaybackStatus.Completed)
            {
                return ReplayStepResult.Fail(
                    ReplayFailureReason.AlreadyCompleted,
                    "Replay has already completed all recorded steps.",
                    _currentActionIndex,
                    CurrentTurn,
                    outcomeAfterStep: CurrentOutcome);
            }

            if (_log.Actions == null || _currentActionIndex >= _log.Actions.Count)
            {
                return ReplayStepResult.Fail(
                    ReplayFailureReason.NoMoreSteps,
                    "No more replay steps remain.",
                    _currentActionIndex,
                    CurrentTurn,
                    outcomeAfterStep: CurrentOutcome);
            }

            int stepIdx = _currentActionIndex;
            ReplayActionRecord action = _log.Actions[stepIdx];
            if (action == null)
            {
                return FailPlayback(
                    ReplayFailureReason.InvalidCommand,
                    $"Replay action at index {stepIdx} is null.",
                    stepIdx,
                    CurrentTurn);
            }

            if (action.SequenceIndex != stepIdx)
            {
                return FailPlayback(
                    ReplayFailureReason.CorruptedLog,
                    $"Replay sequence mismatch at step {stepIdx}: recorded SequenceIndex={action.SequenceIndex}.",
                    stepIdx,
                    CurrentTurn);
            }

            if (action.Turn != _session.Turn)
            {
                return FailPlayback(
                    ReplayFailureReason.TurnMismatch,
                    $"Replay turn mismatch at step {stepIdx}: expected Turn {action.Turn}, actual Turn {_session.Turn}.",
                    stepIdx,
                    _session.Turn,
                    executedCommand: action.CommandType,
                    expectedTurn: action.Turn,
                    actualTurn: _session.Turn);
            }

            int commandTurn = _session.Turn;
            switch (action.CommandType)
            {
                case ReplayCommandType.PlayCard:
                    if (string.IsNullOrEmpty(action.CardInstanceId))
                    {
                        return FailPlayback(
                            ReplayFailureReason.InvalidCommand,
                            $"PlayCard command at step {stepIdx} (Turn {commandTurn}) has empty CardInstanceId.",
                            stepIdx,
                            commandTurn,
                            executedCommand: action.CommandType);
                    }

                    var req = new CardPlayRequest(
                        action.CardInstanceId,
                        action.TargetCoord,
                        action.PlayedHalf,
                        string.IsNullOrEmpty(action.SourceUnitId) ? null : action.SourceUnitId);

                    CardPlayResult playResult = _session.PlayCard(req);
                    if (!playResult.Success)
                    {
                        return FailPlayback(
                            ReplayFailureReason.CommandRejected,
                            $"PlayCard '{action.CardInstanceId}' at step {stepIdx} (Turn {commandTurn}) was rejected: {playResult.FailureReason} - {playResult.Message}",
                            stepIdx,
                            commandTurn,
                            executedCommand: action.CommandType,
                            cardFailureReason: playResult.FailureReason);
                    }

                    if (action.PlayedHalf.HasValue && playResult.PlayedHalf != action.PlayedHalf)
                    {
                        return FailPlayback(
                            ReplayFailureReason.CommandMismatch,
                            $"PlayCard '{action.CardInstanceId}' at step {stepIdx} resolved to {playResult.PlayedHalf} instead of recorded {action.PlayedHalf}.",
                            stepIdx,
                            commandTurn,
                            executedCommand: action.CommandType);
                    }
                    break;

                case ReplayCommandType.EndTurn:
                    EndTurnResult endResult = _session.EndTurn();
                    if (!endResult.Success)
                    {
                        return FailPlayback(
                            ReplayFailureReason.CommandRejected,
                            $"EndTurn at step {stepIdx} (Turn {commandTurn}) was rejected: {endResult.FailureReason} - {endResult.Message}",
                            stepIdx,
                            commandTurn,
                            executedCommand: action.CommandType,
                            cardFailureReason: endResult.FailureReason);
                    }
                    break;

                case ReplayCommandType.Forfeit:
                    EndTurnResult forfeitResult = _session.Forfeit();
                    if (!forfeitResult.Success)
                    {
                        return FailPlayback(
                            ReplayFailureReason.CommandRejected,
                            $"Forfeit at step {stepIdx} (Turn {commandTurn}) was rejected: {forfeitResult.FailureReason} - {forfeitResult.Message}",
                            stepIdx,
                            commandTurn,
                            executedCommand: action.CommandType,
                            cardFailureReason: forfeitResult.FailureReason);
                    }
                    break;

                default:
                    return FailPlayback(
                        ReplayFailureReason.InvalidCommand,
                        $"Unknown ReplayCommandType '{(int)action.CommandType}' at step {stepIdx}.",
                        stepIdx,
                        commandTurn);
            }

            ulong actualHash = _session.ComputeStateHash();

            if (action.PostCommandOutcome != _session.Outcome)
            {
                return FailPlayback(
                    ReplayFailureReason.OutcomeMismatch,
                    $"Outcome mismatch at step {stepIdx} (Turn {commandTurn}): expected {action.PostCommandOutcome}, actual {_session.Outcome}.",
                    stepIdx,
                    commandTurn,
                    executedCommand: action.CommandType,
                    expectedOutcome: action.PostCommandOutcome,
                    actualOutcome: _session.Outcome);
            }

            bool isTurnBoundary = action.CommandType == ReplayCommandType.EndTurn ||
                                  action.CommandType == ReplayCommandType.Forfeit ||
                                  _session.Outcome != BattleOutcome.Ongoing;

            if (_options.VerifyTurnCheckpoints &&
                isTurnBoundary &&
                _checkpointsByTurn.TryGetValue(commandTurn, out ReplayTurnCheckpoint checkpoint))
            {
                _turnVerifications.Add(new ReplayTurnVerification(
                    commandTurn,
                    checkpoint.PostTurnHash,
                    actualHash,
                    checkpoint.OutcomeAfterTurn,
                    _session.Outcome));

                if (checkpoint.PostTurnHash != actualHash)
                {
                    return FailPlayback(
                        ReplayFailureReason.TurnHashMismatch,
                        $"Turn {commandTurn} hash desync at step {stepIdx}: expected 0x{checkpoint.PostTurnHash:X16}, actual 0x{actualHash:X16}.",
                        stepIdx,
                        commandTurn,
                        executedCommand: action.CommandType,
                        expectedHash: checkpoint.PostTurnHash,
                        actualHash: actualHash);
                }

                if (checkpoint.OutcomeAfterTurn != _session.Outcome)
                {
                    return FailPlayback(
                        ReplayFailureReason.OutcomeMismatch,
                        $"Turn {commandTurn} outcome mismatch at step {stepIdx}: expected {checkpoint.OutcomeAfterTurn}, actual {_session.Outcome}.",
                        stepIdx,
                        commandTurn,
                        executedCommand: action.CommandType,
                        expectedOutcome: checkpoint.OutcomeAfterTurn,
                        actualOutcome: _session.Outcome);
                }
            }

            if (_options.VerifyStepHashes &&
                action.ExpectedPostCommandHash != 0UL &&
                action.ExpectedPostCommandHash != actualHash)
            {
                return FailPlayback(
                    ReplayFailureReason.StepHashMismatch,
                    $"State hash desync after step {stepIdx} ({action.CommandType} on Turn {commandTurn}): expected 0x{action.ExpectedPostCommandHash:X16}, actual 0x{actualHash:X16}.",
                    stepIdx,
                    commandTurn,
                    executedCommand: action.CommandType,
                    expectedHash: action.ExpectedPostCommandHash,
                    actualHash: actualHash);
            }

            _currentActionIndex++;

            if (_currentActionIndex >= _log.Actions.Count)
            {
                if (!VerifyFinalState(actualHash, stepIdx, commandTurn, out ReplayStepResult finalFail))
                {
                    return finalFail;
                }

                Status = ReplayPlaybackStatus.Completed;
                return ReplayStepResult.Ok(
                    stepIdx,
                    commandTurn,
                    action.CommandType,
                    actualHash,
                    _session.Outcome,
                    isReplayCompleted: true);
            }

            Status = ReplayPlaybackStatus.InProgress;
            return ReplayStepResult.Ok(
                stepIdx,
                commandTurn,
                action.CommandType,
                actualHash,
                _session.Outcome,
                isReplayCompleted: false);
        }

        /// <summary>
        /// Alias for <see cref="StepForward"/>.
        /// </summary>
        public ReplayStepResult StepNext()
        {
            return StepForward();
        }

        /// <summary>
        /// Advances (or rewinds via <see cref="Reset"/> and replays) until <see cref="CurrentTurn"/> reaches
        /// <paramref name="targetTurn"/> or the replay ends.
        /// </summary>
        public ReplayStepResult StepToTurn(int targetTurn)
        {
            if (targetTurn < 1)
            {
                return ReplayStepResult.Fail(
                    ReplayFailureReason.InvalidTargetTurn,
                    $"Target turn must be >= 1, got {targetTurn}.",
                    _currentActionIndex,
                    CurrentTurn);
            }

            if (!IsValidLog || Status == ReplayPlaybackStatus.Failed)
            {
                return StepForward();
            }

            if (targetTurn < _session.Turn)
            {
                if (!Reset())
                {
                    return StepForward();
                }
            }

            if (_session.Turn >= targetTurn || !HasMoreSteps)
            {
                return ReplayStepResult.OkNoOp(
                    _currentActionIndex - 1,
                    _session.Turn,
                    ComputeCurrentHash(),
                    _session.Outcome,
                    Status == ReplayPlaybackStatus.Completed);
            }

            ReplayStepResult lastResult = null;
            while (HasMoreSteps && _session.Turn < targetTurn)
            {
                lastResult = StepForward();
                if (!lastResult.Success)
                {
                    return lastResult;
                }
            }

            return lastResult ?? ReplayStepResult.OkNoOp(
                _currentActionIndex - 1,
                _session.Turn,
                ComputeCurrentHash(),
                _session.Outcome,
                Status == ReplayPlaybackStatus.Completed);
        }

        /// <summary>
        /// Plays all remaining steps to completion and verifies all hashes, outcome, turn, and final unit states.
        /// </summary>
        public ReplayVerificationResult PlayAll()
        {
            if (!IsValidLog || Status == ReplayPlaybackStatus.Failed)
            {
                return LastError ?? ReplayVerificationResult.Fail(ReplayFailureReason.CorruptedLog, "Replay log is invalid.");
            }

            if (Status == ReplayPlaybackStatus.Completed)
            {
                return ReplayVerificationResult.Ok(
                    _currentActionIndex,
                    TotalActionCount,
                    CurrentOutcome,
                    CurrentTurn,
                    ComputeCurrentHash(),
                    _turnVerifications.ToArray(),
                    GetCurrentSnapshot());
            }

            while (HasMoreSteps)
            {
                ReplayStepResult step = StepForward();
                if (!step.Success)
                {
                    return LastError;
                }
            }

            return ReplayVerificationResult.Ok(
                _currentActionIndex,
                TotalActionCount,
                CurrentOutcome,
                CurrentTurn,
                ComputeCurrentHash(),
                _turnVerifications.ToArray(),
                GetCurrentSnapshot());
        }

        /// <summary>
        /// Alias for <see cref="PlayAll"/>.
        /// </summary>
        public ReplayVerificationResult PlayToEnd()
        {
            return PlayAll();
        }

        /// <summary>
        /// Alias for <see cref="PlayAll"/>.
        /// </summary>
        public ReplayVerificationResult RunToEnd()
        {
            return PlayAll();
        }

        private void Initialize()
        {
            _session = null;
            _currentActionIndex = 0;
            _turnVerifications.Clear();
            _checkpointsByTurn.Clear();
            LastError = null;

            if (_log == null)
            {
                SetCorrupted(ReplayFailureReason.NullLog, "Replay log cannot be null.");
                return;
            }

            if (_log.InitialConfig == null)
            {
                SetCorrupted(ReplayFailureReason.InvalidInitialConfig, "Replay log is missing InitialConfig.");
                return;
            }

            if (!_log.InitialConfig.TryValidate(out string configError))
            {
                SetCorrupted(ReplayFailureReason.InvalidInitialConfig, $"Invalid InitialConfig: {configError}");
                return;
            }

            if (_log.Actions == null)
            {
                SetCorrupted(ReplayFailureReason.CorruptedLog, "Replay log Actions list cannot be null.");
                return;
            }

            if (_options.RequireNonEmptyActions && _log.Actions.Count == 0)
            {
                SetCorrupted(ReplayFailureReason.EmptyActionLog, "Replay log contains zero recorded actions.");
                return;
            }

            if (_log.TurnCheckpoints != null)
            {
                for (int i = 0; i < _log.TurnCheckpoints.Count; i++)
                {
                    ReplayTurnCheckpoint cp = _log.TurnCheckpoints[i];
                    if (cp == null)
                    {
                        SetCorrupted(ReplayFailureReason.CorruptedLog, $"TurnCheckpoints contains null entry at index {i}.");
                        return;
                    }
                    _checkpointsByTurn[cp.Turn] = cp;
                }
            }

            try
            {
                BattleConfig config = _log.InitialConfig.CreateBattleConfig();
                _session = new BattleSession(config);
            }
            catch (Exception ex)
            {
                SetCorrupted(ReplayFailureReason.InvalidInitialConfig, $"Failed to initialize BattleSession: {ex.Message}");
                return;
            }

            ulong actualInitialHash = _session.ComputeStateHash();
            if (_log.InitialStateHash != 0UL && actualInitialHash != _log.InitialStateHash)
            {
                Status = ReplayPlaybackStatus.Failed;
                LastError = ReplayVerificationResult.Fail(
                    ReplayFailureReason.InitialStateHashMismatch,
                    $"Initial state hash mismatch: expected 0x{_log.InitialStateHash:X16}, actual 0x{actualInitialHash:X16}.",
                    failedStepIndex: -1,
                    failedTurn: 1,
                    expectedHash: _log.InitialStateHash,
                    actualHash: actualInitialHash,
                    expectedOutcome: _log.FinalOutcome,
                    actualOutcome: _session.Outcome,
                    expectedTurn: _log.FinalTurn,
                    actualTurn: _session.Turn,
                    stepsExecuted: 0,
                    totalSteps: _log.Actions.Count,
                    finalSnapshot: _session.GetSnapshot());
                return;
            }

            if (_log.Actions.Count == 0)
            {
                if (!VerifyFinalState(actualInitialHash, -1, _session.Turn, out _))
                {
                    return;
                }
                Status = ReplayPlaybackStatus.Completed;
                return;
            }

            Status = ReplayPlaybackStatus.Ready;
        }

        private bool VerifyFinalState(ulong actualFinalHash, int lastStepIndex, int lastTurn, out ReplayStepResult failureStep)
        {
            BattleStateSnapshot finalSnap = _session.GetSnapshot();

            if (_log.FinalOutcome != _session.Outcome)
            {
                failureStep = FailPlayback(
                    ReplayFailureReason.FinalOutcomeMismatch,
                    $"Final outcome mismatch: expected {_log.FinalOutcome}, actual {_session.Outcome}.",
                    lastStepIndex,
                    lastTurn,
                    expectedOutcome: _log.FinalOutcome,
                    actualOutcome: _session.Outcome);
                return false;
            }

            if (_log.FinalTurn > 0 && _log.FinalTurn != _session.Turn)
            {
                failureStep = FailPlayback(
                    ReplayFailureReason.FinalTurnMismatch,
                    $"Final turn mismatch: expected {_log.FinalTurn}, actual {_session.Turn}.",
                    lastStepIndex,
                    lastTurn,
                    expectedTurn: _log.FinalTurn,
                    actualTurn: _session.Turn);
                return false;
            }

            if (_log.FinalStateHash != 0UL && _log.FinalStateHash != actualFinalHash)
            {
                failureStep = FailPlayback(
                    ReplayFailureReason.FinalHashMismatch,
                    $"Final state hash mismatch: expected 0x{_log.FinalStateHash:X16}, actual 0x{actualFinalHash:X16}.",
                    lastStepIndex,
                    lastTurn,
                    expectedHash: _log.FinalStateHash,
                    actualHash: actualFinalHash);
                return false;
            }

            if (_options.VerifyFinalUnitStates && _log.FinalUnitStates != null && _log.FinalUnitStates.Count > 0)
            {
                var actualUnits = new Dictionary<string, BattleUnitSnapshot>(StringComparer.Ordinal);
                if (finalSnap.Allies != null)
                {
                    for (int i = 0; i < finalSnap.Allies.Count; i++)
                    {
                        actualUnits[finalSnap.Allies[i].UnitId] = finalSnap.Allies[i];
                    }
                }
                if (finalSnap.Enemies != null)
                {
                    for (int i = 0; i < finalSnap.Enemies.Count; i++)
                    {
                        actualUnits[finalSnap.Enemies[i].UnitId] = finalSnap.Enemies[i];
                    }
                }

                if (actualUnits.Count != _log.FinalUnitStates.Count)
                {
                    failureStep = FailPlayback(
                        ReplayFailureReason.FinalUnitStateMismatch,
                        $"Final unit count mismatch: expected {_log.FinalUnitStates.Count}, actual {actualUnits.Count}.",
                        lastStepIndex,
                        lastTurn);
                    return false;
                }

                for (int i = 0; i < _log.FinalUnitStates.Count; i++)
                {
                    ReplayUnitEndState expected = _log.FinalUnitStates[i];
                    if (expected == null || !actualUnits.TryGetValue(expected.UnitId, out BattleUnitSnapshot actual))
                    {
                        failureStep = FailPlayback(
                            ReplayFailureReason.FinalUnitStateMismatch,
                            $"Missing expected unit '{expected?.UnitId}' in final replay state.",
                            lastStepIndex,
                            lastTurn);
                        return false;
                    }

                    if (actual.LiveHp != expected.LiveHp ||
                        actual.MaxHp != expected.MaxHp ||
                        actual.Block != expected.Block ||
                        actual.IsAlive != expected.IsAlive ||
                        !actual.Coord.Equals(expected.Coord))
                    {
                        failureStep = FailPlayback(
                            ReplayFailureReason.FinalUnitStateMismatch,
                            $"Unit '{expected.UnitId}' mismatch: expected HP={expected.LiveHp}/{expected.MaxHp} Blk={expected.Block} @{expected.Coord}, actual HP={actual.LiveHp}/{actual.MaxHp} Blk={actual.Block} @{actual.Coord}.",
                            lastStepIndex,
                            lastTurn);
                        return false;
                    }
                }
            }

            failureStep = null;
            return true;
        }

        private void SetCorrupted(ReplayFailureReason reason, string message)
        {
            Status = ReplayPlaybackStatus.CorruptedLog;
            LastError = ReplayVerificationResult.Fail(
                reason,
                message,
                totalSteps: TotalActionCount);
        }

        private ReplayStepResult FailPlayback(
            ReplayFailureReason reason,
            string message,
            int stepIndex,
            int turn,
            ReplayCommandType? executedCommand = null,
            CardPlayFailureReason cardFailureReason = CardPlayFailureReason.None,
            ulong expectedHash = 0UL,
            ulong actualHash = 0UL,
            BattleOutcome? expectedOutcome = null,
            BattleOutcome? actualOutcome = null,
            int? expectedTurn = null,
            int? actualTurn = null)
        {
            Status = ReplayPlaybackStatus.Failed;
            BattleStateSnapshot snap = GetCurrentSnapshot();
            BattleOutcome actOutcome = actualOutcome ?? (snap != null ? snap.Outcome : BattleOutcome.Ongoing);
            BattleOutcome expOutcome = expectedOutcome ?? (_log != null ? _log.FinalOutcome : BattleOutcome.Ongoing);
            int actTurn = actualTurn ?? (snap != null ? snap.Turn : turn);
            int expTurn = expectedTurn ?? (_log != null ? _log.FinalTurn : turn);

            LastError = ReplayVerificationResult.Fail(
                reason,
                message,
                failedStepIndex: stepIndex,
                failedTurn: turn,
                cardFailureReason: cardFailureReason,
                expectedHash: expectedHash,
                actualHash: actualHash,
                expectedOutcome: expOutcome,
                actualOutcome: actOutcome,
                expectedTurn: expTurn,
                actualTurn: actTurn,
                stepsExecuted: _currentActionIndex,
                totalSteps: TotalActionCount,
                turnVerifications: _turnVerifications.ToArray(),
                finalSnapshot: snap);

            return ReplayStepResult.Fail(
                reason,
                message,
                stepIndex,
                turn,
                executedCommand,
                cardFailureReason,
                expectedHash,
                actualHash,
                actOutcome);
        }
    }
}
