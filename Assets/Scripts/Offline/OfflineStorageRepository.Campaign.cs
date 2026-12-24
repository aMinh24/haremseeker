using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    public sealed partial class OfflineStorageRepository
    {
        public JObject ReadCampaignJsonObject()
        {
            lock (_lock)
            {
                var fullPath = GetFullPath(CampaignDataFile);
                if (!File.Exists(fullPath)) return new JObject();
                var raw = ReadValidJsonOrRecover(fullPath, CampaignDataFile);
                if (string.IsNullOrWhiteSpace(raw)) return new JObject();
                try
                {
                    return JObject.Parse(raw);
                }
                catch
                {
                    return new JObject();
                }
            }
        }

        public void WriteCampaignJsonObject(JObject obj)
        {
            var safeObj = obj ?? new JObject();
            lock (_lock)
            {
                var json = safeObj.ToString(Formatting.Indented);
                WriteAtomic(GetFullPath(CampaignDataFile), json);
                _versions["campaign/data"] = ComputeVersion(json);
            }
        }

        public OfflineCampaignData LoadCampaignData()
        {
            lock (_lock)
            {
                var obj = ReadCampaignJsonObject();
                var data = new OfflineCampaignData
                {
                    CurrentMapId = obj["currentMapId"]?.ToString() ?? string.Empty,
                    CurrentStageIndex = obj["currentStageIndex"]?.Value<int>() ?? -1,
                    Stages = new Dictionary<string, OfflineCampaignStageProgress>(StringComparer.OrdinalIgnoreCase),
                    ClaimedRewards = new List<string>()
                };

                if (obj["claimedRewards"] is JArray claimedArr)
                {
                    foreach (var token in claimedArr)
                    {
                        var key = token?.ToString();
                        if (!string.IsNullOrEmpty(key) && !data.ClaimedRewards.Contains(key, StringComparer.OrdinalIgnoreCase))
                        {
                            data.ClaimedRewards.Add(key);
                        }
                    }
                }

                if (obj["stages"] is JObject stagesObj)
                {
                    foreach (var prop in stagesObj.Properties())
                    {
                        if (string.IsNullOrEmpty(prop.Name)) continue;
                        if (prop.Value is JObject stageObj)
                        {
                            try
                            {
                                var parsed = stageObj.ToObject<OfflineCampaignStageProgress>() ?? new OfflineCampaignStageProgress();
                                parsed.StageId = string.IsNullOrEmpty(parsed.StageId) ? prop.Name : parsed.StageId;
                                parsed.Modes ??= new Dictionary<string, OfflineCampaignModeProgress>(StringComparer.OrdinalIgnoreCase);
                                data.Stages[prop.Name] = parsed;
                            }
                            catch
                            {
                                data.Stages[prop.Name] = new OfflineCampaignStageProgress { StageId = prop.Name };
                            }
                        }
                        else if (prop.Value.Type == JTokenType.Integer)
                        {
                            var stars = Math.Max(0, Math.Min(3, prop.Value.Value<int>()));
                            data.Stages[prop.Name] = new OfflineCampaignStageProgress
                            {
                                StageId = prop.Name,
                                Cleared = stars > 0,
                                BestStars = stars
                            };
                        }
                    }
                }

                return data;
            }
        }

        public void SaveCampaignData(OfflineCampaignData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            lock (_lock)
            {
                // Merge into existing campaign_data.json so PlayerCampaignModeData fields (unitIds, currentPlayingMode, etc.) are preserved.
                var root = ReadCampaignJsonObject();
                if (!string.IsNullOrEmpty(data.CurrentMapId))
                {
                    root["currentMapId"] = data.CurrentMapId;
                }
                if (data.CurrentStageIndex >= -1 && (root["currentStageIndex"] == null || data.CurrentStageIndex >= 0))
                {
                    root["currentStageIndex"] = data.CurrentStageIndex;
                }

                root["stages"] = JObject.FromObject(data.Stages ?? new Dictionary<string, OfflineCampaignStageProgress>(StringComparer.OrdinalIgnoreCase));
                var dedupedClaims = new List<string>();
                if (data.ClaimedRewards != null)
                {
                    foreach (var claim in data.ClaimedRewards)
                    {
                        if (!string.IsNullOrEmpty(claim) && !dedupedClaims.Exists(x => string.Equals(x, claim, StringComparison.OrdinalIgnoreCase)))
                        {
                            dedupedClaims.Add(claim);
                        }
                    }
                }
                root["claimedRewards"] = JArray.FromObject(dedupedClaims);

                WriteCampaignJsonObject(root);
            }
        }
    }
}
