using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;

namespace BaseTutorial
{

    public class BaseTutorialMission
    {
        public BaseTutorialMissionContent Mission;
        public BaseTutorialMissionProgress Progress;
        public RpcAchievement Achievement;

        public BaseTutorialMission(
            BaseTutorialMissionContent mission,
            BaseTutorialMissionProgress progress,
            RpcAchievement achievement
        )
        {
            Mission = mission;
            Progress = progress;
            Achievement = achievement;
        }
    }

    public class BaseTutorialMissionContentData
    {
        [JsonProperty("mission")] public List<BaseTutorialMissionContent> Mission;
        [JsonProperty("features")] public Features Features;
    }
    
    public class BaseTutorialMissionContent
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("vi")] public BaseTutorialMissionLang Vi;
        [JsonProperty("en")] public BaseTutorialMissionLang En;
        [JsonProperty("fr")] public BaseTutorialMissionLang Fr;
        [JsonProperty("es")] public BaseTutorialMissionLang Es;
        [JsonProperty("ru")] public BaseTutorialMissionLang Ru;
        [JsonProperty("zh")] public BaseTutorialMissionLang Zh;

        [JsonIgnore]
        public BaseTutorialMissionLang CurrentLang 
            => GameSettingsController.Instance.gameSettings.langCode switch
            {
                "vi" => Vi,
                "fr" => Fr,
                "es" => Es,
                "ru" => Ru,
                "zh" => Zh,
                _ => En
            };
    }

    public class BaseTutorialMissionLang
    {
         [JsonProperty("title")] public string Name;
         [JsonProperty("rewards")] public List<string> Rewards;
         [JsonProperty("tasks")] public List<BaseTutorialMissionTask> Tasks;
    }
    
    public class BaseTutorialMissionTask
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("guide_name")] public string GuideName;
        [JsonProperty("guide")] public List<BaseTutorialMissionGuide> Guides;
        [JsonProperty("gameFeaturesNeedNotify")] public List<string> GameFeaturesNeedNotify;
        
    }

    public class BaseTutorialMissionGuide
    {
        [JsonProperty("description")] public string Description;
        [JsonProperty("images")] public List<string> Images;
    }

    public class BaseTutorialMissionProgressList
    {
        public List<BaseTutorialMissionProgress> MissionProgresses = new List<BaseTutorialMissionProgress>(){};

        public BaseTutorialMissionProgressList(List<BaseTutorialMissionProgress> progressList)
        {
            MissionProgresses = progressList;
        }

        public void Update(string missionId, int taskIndex)
        {
            var target = MissionProgresses.FirstOrDefault(item => item.Id == missionId);
            if (target == null) return;
            
            for (var i = 0; i < target.Tasks.Count(); i++)
            {
                if(i != taskIndex) continue;

                target.Tasks.ElementAt(i).isCompleted = true;
            }
            var targetIndex = MissionProgresses.ToList().FindIndex(item => item.Id == missionId);
            var updated = MissionProgresses.Replace(targetIndex, target).ToList();
            MissionProgresses = updated;
        }

        public BaseTutorialMissionProgress GetCurrentProgress()
        {
            var list = MissionProgresses.ToList();
            var current = list.FirstOrDefault((progress) =>
            {
                return progress.Tasks.Any(task => !task.isCompleted);
            });
            return current ?? null; // null: completed all mission
        }
    }
    
    public class BaseTutorialMissionProgress
    {
        public string Id;
        public List<TaskStatus> Tasks;

        public BaseTutorialMissionProgress(string id, List<TaskStatus> taskStatusList)
        {
            Id = id;
            Tasks = taskStatusList;
        }
    }

    public class TaskStatus
    {
        public bool isCompleted;
        
        public TaskStatus(bool completed)
        {
            isCompleted = completed;
        }
    }

    #region detailContentFeature
    public class Features
    {
        [JsonProperty("en")] public List<Feature> En { get; set; }
        [JsonProperty("es")] public List<Feature> Es { get; set; }
        [JsonProperty("fr")] public List<Feature> Fr { get; set; }
        [JsonProperty("ru")] public List<Feature> Ru { get; set; }
        [JsonProperty("vi")] public List<Feature> Vi { get; set; }
        [JsonProperty("zh")] public List<Feature> Zh { get; set; }
        [JsonIgnore] public List<Feature> CurrentLang 
            => GameSettingsController.Instance.gameSettings.langCode switch
            {
                "en" => En,
                "es" => Es,
                "fr" => Fr,
                "ru" => Ru,
                "vi" => Vi,
                "zh" => Zh,
                _ => En
            };
    }

    public class Feature
    {
        [JsonProperty("id")] public int id;
        [JsonProperty("type")] public string type;
        [JsonProperty("content")] public string content;
    }
  

    #endregion
}