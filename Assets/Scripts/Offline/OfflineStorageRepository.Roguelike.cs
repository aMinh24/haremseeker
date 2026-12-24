using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    public sealed partial class OfflineStorageRepository
    {
        public OfflineRoguelikeStateSnapshot LoadRoguelikeStateSnapshot()
        {
            lock (_lock)
            {
                var fullPath = GetFullPath(RoguelikeStateFile);
                if (!File.Exists(fullPath))
                {
                    return new OfflineRoguelikeStateSnapshot();
                }

                var raw = ReadValidJsonOrRecover(fullPath, RoguelikeStateFile);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return new OfflineRoguelikeStateSnapshot();
                }

                try
                {
                    var snapshot = JsonConvert.DeserializeObject<OfflineRoguelikeStateSnapshot>(raw) ?? new OfflineRoguelikeStateSnapshot();
                    snapshot.CurrentId ??= string.Empty;
                    snapshot.Maps ??= new Dictionary<string, RpcRoguelike>();
                    snapshot.Runs ??= new Dictionary<string, OfflineRoguelikeRunState>();
                    snapshot.ClaimedNodeIds ??= new List<string>();
                    snapshot.ClaimedNodeKeys ??= new List<string>();
                    if (snapshot.ActiveRun == null && !string.IsNullOrEmpty(snapshot.CurrentId) && snapshot.Runs.TryGetValue(snapshot.CurrentId, out var active))
                    {
                        snapshot.ActiveRun = active;
                    }
                    return snapshot;
                }
                catch
                {
                    return new OfflineRoguelikeStateSnapshot();
                }
            }
        }
    }
}
