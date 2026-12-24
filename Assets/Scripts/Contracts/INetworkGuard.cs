using System.Collections.Generic;

namespace HaremSeeker.Contracts
{
    /// <summary>
    /// Backend-agnostic network guard contract used by gameplay/UI code to record
    /// blocked or stubbed online actions without referencing the concrete offline backend.
    /// </summary>
    public interface INetworkGuard
    {
        bool EnableDebugLog { get; set; }
        int BlockedCount { get; }
        int StubbedCount { get; }
        IReadOnlyDictionary<string, int> BlockedCalls { get; }
        IReadOnlyDictionary<string, int> StubbedCalls { get; }

        void RecordBlocked(string name, string reason = "Offline disabled");
        void RecordStubbed(string name, string reason = "Offline stub response");
        void Reset();
    }
}
