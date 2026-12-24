using System;
using System.Collections.Generic;
using HaremSeeker.Contracts;
using UnityEngine;

namespace HaremSeeker.Offline
{
    public enum OfflineGuardKind
    {
        Blocked,
        Stubbed
    }

    public sealed class OfflineGuardEntry
    {
        public OfflineGuardKind Kind { get; }
        public string Name { get; }
        public string Reason { get; }
        public DateTime TimestampUtc { get; }

        public OfflineGuardEntry(OfflineGuardKind kind, string name, string reason)
        {
            Kind = kind;
            Name = name ?? string.Empty;
            Reason = reason ?? string.Empty;
            TimestampUtc = DateTime.UtcNow;
        }

        public override string ToString()
        {
            return $"[{TimestampUtc:O}] {Kind} {Name}: {Reason}";
        }
    }

    /// <summary>
    /// Central audit guard ensuring zero outbound network activity and recording
    /// every blocked or stubbed RPC / online action for QA and automated tests.
    /// </summary>
    public sealed class OfflineNetworkGuard : INetworkGuard
    {
        private static readonly Lazy<OfflineNetworkGuard> _default = new Lazy<OfflineNetworkGuard>(() => new OfflineNetworkGuard());
        public static OfflineNetworkGuard Default => _default.Value;

        private readonly object _lock = new object();
        private readonly List<OfflineGuardEntry> _callLog = new List<OfflineGuardEntry>();
        private readonly Dictionary<string, int> _blockedCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _stubbedCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public bool EnableDebugLog { get; set; } = false;

        public int BlockedCount
        {
            get
            {
                lock (_lock)
                {
                    int total = 0;
                    foreach (var kv in _blockedCounts) total += kv.Value;
                    return total;
                }
            }
        }

        public int StubbedCount
        {
            get
            {
                lock (_lock)
                {
                    int total = 0;
                    foreach (var kv in _stubbedCounts) total += kv.Value;
                    return total;
                }
            }
        }

        public IReadOnlyList<OfflineGuardEntry> CallLog
        {
            get
            {
                lock (_lock)
                {
                    return _callLog.ToArray();
                }
            }
        }

        public IReadOnlyDictionary<string, int> BlockedCalls
        {
            get
            {
                lock (_lock)
                {
                    return new Dictionary<string, int>(_blockedCounts, StringComparer.OrdinalIgnoreCase);
                }
            }
        }

        public IReadOnlyDictionary<string, int> StubbedCalls
        {
            get
            {
                lock (_lock)
                {
                    return new Dictionary<string, int>(_stubbedCounts, StringComparer.OrdinalIgnoreCase);
                }
            }
        }

        public void RecordBlocked(string name, string reason = "Offline disabled")
        {
            var safeName = string.IsNullOrEmpty(name) ? "unknown" : name;
            var safeReason = string.IsNullOrEmpty(reason) ? "Offline disabled" : reason;
            lock (_lock)
            {
                _callLog.Add(new OfflineGuardEntry(OfflineGuardKind.Blocked, safeName, safeReason));
                _blockedCounts[safeName] = _blockedCounts.TryGetValue(safeName, out var count) ? count + 1 : 1;
            }
            if (EnableDebugLog)
            {
                Debug.Log($"[OfflineNetworkGuard] BLOCKED {safeName}: {safeReason}");
            }
        }

        public void RecordStubbed(string name, string reason = "Offline stub response")
        {
            var safeName = string.IsNullOrEmpty(name) ? "unknown" : name;
            var safeReason = string.IsNullOrEmpty(reason) ? "Offline stub response" : reason;
            lock (_lock)
            {
                _callLog.Add(new OfflineGuardEntry(OfflineGuardKind.Stubbed, safeName, safeReason));
                _stubbedCounts[safeName] = _stubbedCounts.TryGetValue(safeName, out var count) ? count + 1 : 1;
            }
            if (EnableDebugLog)
            {
                Debug.Log($"[OfflineNetworkGuard] STUBBED {safeName}: {safeReason}");
            }
        }

        public void Reset()
        {
            lock (_lock)
            {
                _callLog.Clear();
                _blockedCounts.Clear();
                _stubbedCounts.Clear();
            }
        }
    }
}
