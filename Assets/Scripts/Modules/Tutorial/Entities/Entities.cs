using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine.Serialization;

namespace dnntung.Tutorial
{
    public class TutorialSignalData 
    {
        public TutorialSignal Signal;
        public TutorialSignalPayload Data;
        
        
    }

    public class TutorialSignalPayload
    {
        public string MissionId;
        public int TaskIndex;
        public string AchievementId;
    }

    public class TutorialProgressData
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("tasks")] public List<bool> Tasks;
        [JsonProperty("claimed_at")] public DateTime? ClaimedAt = null;
        [JsonIgnore] public bool IsCompleted
        {
            get
            {
                return Tasks != null && Tasks.All(i => i);
            }
            set
            {
                if (Tasks == null) return;
                Logger.Info("TutorialProgressData", $"Force set Quest {Id} to {value}");
                for (var i = 0; i < Tasks.Count; i++)
                {
                    Tasks[i] = value;
                }
            }
        }

        public int GetUnFinishedTaskIndex()
        {
            if (Tasks == null) return -1;
            var index = 0;
            var taskIndex = -1;

            foreach (var task in Tasks)
            {
                if (!task) taskIndex = index;

                if (taskIndex == 0) break; 
                
                index++;
            }
            
            return taskIndex;
        }
    }

    [Serializable]
    public class TutorialStorageData
    {
        [JsonProperty("current_mission_id")] public string CurrentMissionId;
        [JsonProperty("missions")] public List<TutorialProgressData> Progress = new();
        [JsonProperty("version")] public string Version;
        [JsonProperty("completed_at")] public DateTime? CompletedAt = null;
        [JsonProperty("started_at")] public DateTime? StartedAt = null;
    }
}