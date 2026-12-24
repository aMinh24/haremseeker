using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaremSeeker.Contracts
{
    /// <summary>
    /// Global contract facade for INetworkGuard. Defaults to a zero-alloc no-op guard
    /// until the active backend binds its concrete implementation (e.g., OfflineNetworkGuard).
    /// </summary>
    public static class NetworkGuard
    {
        private static readonly INetworkGuard NoOp = new NoOpNetworkGuard();
        private static INetworkGuard _default = NoOp;

        public static INetworkGuard Default
        {
            get => _default ?? NoOp;
            set => _default = value ?? NoOp;
        }

        public static void Bind(INetworkGuard guard)
        {
            _default = guard ?? NoOp;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetForTest()
        {
            _default = NoOp;
        }

        private sealed class NoOpNetworkGuard : INetworkGuard
        {
            private static readonly IReadOnlyDictionary<string, int> EmptyCalls =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            public bool EnableDebugLog { get; set; }
            public int BlockedCount => 0;
            public int StubbedCount => 0;
            public IReadOnlyDictionary<string, int> BlockedCalls => EmptyCalls;
            public IReadOnlyDictionary<string, int> StubbedCalls => EmptyCalls;

            public void RecordBlocked(string name, string reason = "Offline disabled")
            {
            }

            public void RecordStubbed(string name, string reason = "Offline stub response")
            {
            }

            public void Reset()
            {
            }
        }
    }
}
