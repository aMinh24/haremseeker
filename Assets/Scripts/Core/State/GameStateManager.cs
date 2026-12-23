using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using HaremSeeker.Contracts;
using HaremSeeker.Core.Messaging;
using HaremSeeker.Offline;

namespace HaremSeeker.Core.State
{
    /// <summary>
    /// Centralized pure-C# coordinator for game flow transitions, domain invalidation notifications,
    /// and strictly read-only snapshots delegated to an IGameStateReader.
    /// </summary>
    public sealed class GameStateManager
    {
        private static readonly Lazy<GameStateManager> _instance =
            new Lazy<GameStateManager>(() => new GameStateManager());

        public static GameStateManager Instance => _instance.Value;

        private readonly object _lock = new object();
        private readonly Dictionary<string, int> _domainChangeCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private IGameStateReader _stateReader;
        private GameStateSnapshot _lastSnapshot;
        private DateTime? _lastDomainEventUtc;

        public GameFlowStateMachine Flow { get; }

        public GameStateSnapshot LastSnapshot
        {
            get
            {
                lock (_lock)
                {
                    return _lastSnapshot;
                }
            }
        }

        public DateTime? LastDomainEventUtc
        {
            get
            {
                lock (_lock)
                {
                    return _lastDomainEventUtc;
                }
            }
        }

        public IReadOnlyDictionary<string, int> DomainChangeCounts
        {
            get
            {
                lock (_lock)
                {
                    return new ReadOnlyDictionary<string, int>(
                        new Dictionary<string, int>(_domainChangeCounts, StringComparer.OrdinalIgnoreCase));
                }
            }
        }

        public event Action<GameFlowTransition> OnFlowChanged;
        public event Action<string, string> OnDomainChanged;
        public event Action<GameStateSnapshot> OnSnapshotCaptured;

        public GameStateManager()
        {
            Flow = new GameFlowStateMachine();
            Flow.OnPhaseChanged += HandleFlowPhaseChanged;
        }

        public void SetStateReader(IGameStateReader reader)
        {
            lock (_lock)
            {
                _stateReader = reader;
            }
        }

        public void NotifyDomainChanged(string domain, string reason = null)
        {
            var normalizedDomain = string.IsNullOrWhiteSpace(domain) ? "unknown" : domain.Trim();
            var normalizedReason = reason ?? string.Empty;
            Action<string, string> handler;

            lock (_lock)
            {
                _domainChangeCounts.TryGetValue(normalizedDomain, out var count);
                _domainChangeCounts[normalizedDomain] = count + 1;
                _lastDomainEventUtc = DateTime.UtcNow;
                handler = OnDomainChanged;
            }

            handler?.Invoke(normalizedDomain, normalizedReason);

            try
            {
                GameMessenger.Global.Publish(new DomainChangedMessage(normalizedDomain, normalizedReason));
            }
            catch
            {
                // Messaging subscribers must never break domain notifications.
            }
        }

        /// <summary>
        /// Captures a read-only snapshot using the registered IGameStateReader.
        /// </summary>
        public GameStateSnapshot CaptureSnapshot()
        {
            IGameStateReader reader;
            lock (_lock)
            {
                reader = _stateReader;
            }

            if (reader == null)
            {
                throw new InvalidOperationException(
                    "No IGameStateReader is registered. Call SetStateReader first or pass a reader/repository explicitly.");
            }

            return CaptureSnapshot(reader);
        }

        /// <summary>
        /// Captures a read-only snapshot using the supplied IGameStateReader.
        /// </summary>
        public GameStateSnapshot CaptureSnapshot(IGameStateReader reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            var snapshot = reader.ReadSnapshot();

            Action<GameStateSnapshot> handler;
            lock (_lock)
            {
                _lastSnapshot = snapshot;
                handler = OnSnapshotCaptured;
            }

            handler?.Invoke(snapshot);
            return snapshot;
        }

        /// <summary>
        /// Backward-compatible overload reading offline_state.json, campaign_data.json, and
        /// roguelike_state.json strictly read-only via OfflineGameStateReader.
        /// </summary>
        public GameStateSnapshot CaptureSnapshot(OfflineStorageRepository repo)
        {
            if (repo == null)
            {
                throw new ArgumentNullException(nameof(repo));
            }

            return CaptureSnapshot(new OfflineGameStateReader(repo));
        }

        public void ResetForTest()
        {
            Flow.Reset();
            lock (_lock)
            {
                _stateReader = null;
                _domainChangeCounts.Clear();
                _lastDomainEventUtc = null;
                _lastSnapshot = null;
            }
        }

        private void HandleFlowPhaseChanged(GameFlowTransition transition)
        {
            OnFlowChanged?.Invoke(transition);
        }
    }
}
