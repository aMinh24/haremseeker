using System.Collections.Generic;
using System;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine.Serialization;

public enum RewardType {
    Resource,
    Building,
    Unit, 
    Rune,
    TaskPoint,
    Obol,
    XP
}

public enum QuestType {
    DailyLogin,
    WinPVPMatch,
    UpgradeGear,
    KillUnit,
    WinPVEStage,
    WinTowerMatch,
    Attendance,
}

public enum QuestCategoryType {
    Daily,
    Weekly,
    Achievements,
}

public enum QuestChallengeDifficulty
{
    Easy,
    Normal,
    Hard
}

[Serializable]
public class Reward {
    [JsonProperty("resource_id")]
    public string Id;
    [JsonProperty("quantity")]
    public int Quantity;
}


[Serializable]
public class QuestParam {
    [JsonProperty("var")]
    public int Var;
    [JsonProperty("mode")]
    public string Mode;
    [JsonProperty("action")]
    public string Action;
    [JsonProperty("level")]
    public int Level;
    [JsonProperty("status")]
    public int Status;
}


public class AchievementProperty
{
    [JsonProperty("is_meta")] 
    public bool IsMeta;
    [JsonProperty("difficulty")] 
    public string Difficulty;
    [JsonProperty("abandon_cost")] 
    public IEnumerable<Reward> AbandonCost;

    [JsonProperty("is_disabled")] public bool IsDisabled;

}



[Serializable]
public class Quest {
    public string id;
    public string name = null;
    public string desc = "???";
    public QuestType type;
    public int quantity = 1;
    public int requiredLevel = -1;
    public string unitId = null;
    public string stageId = null;
    public string mapId = null;
    public int? mapIndex = null;
    public CampaignRank? rank = null;
    public List<Reward> rewards = new List<Reward>();
    public DateTime? createdAt = null;
    public DateTime? finishedAt = null;
    public int progressedQuantity = 0;

    public List< int> GetProgress() {
        var rs = new List<int>();
        switch(type) {
            case QuestType.UpgradeGear:
                // * (Alpha only)
                // TODO(BETA): Auto-count instead
                var upgradedInfo = Common.gameConfig.GameStorage.equipments.FindAll(item => {
                    return item.level >= requiredLevel;
                });
                progressedQuantity = Math.Clamp(upgradedInfo.Count, 0, quantity);
                break;
            case QuestType.KillUnit:
                var unitKills = Common.gameConfig.ActionHistory.unitKills;
                if (unitKills.ContainsKey(unitId)) {
                    progressedQuantity = Math.Clamp(unitKills[unitId], 0, quantity);  
                }else {
                    progressedQuantity = 0;
                }
                break;
            case QuestType.Attendance:
                var claimedRewardDates = Common.gameConfig.latestDailyRewardList.Count;
                progressedQuantity = Math.Clamp(claimedRewardDates, 0, quantity);  ;
                break;
        }
        rs.Add(progressedQuantity);
        rs.Add(quantity);

        return rs;
    }
    public bool IsClaimed() {
        return finishedAt != null;
    }
    public bool Validate(bool refresh = true) {
        if (refresh) GetProgress();
        return progressedQuantity >= quantity;
    }
    public bool CanClaim(bool refresh = true) {
        return Validate(refresh) && !IsClaimed();
    }
    // The prop will be revalidated by type after add, so the calculated value 
    // will be considered as valid progress value or not
    public void AddProgress() {
        progressedQuantity=Math.Clamp(progressedQuantity+1, 0, quantity);
    }
    public SubmitableQuest ToSubmitable() {
        return new SubmitableQuest {
            id = id,
            progressedQuantity = progressedQuantity,
            finishedAt = finishedAt
        };
    }
}



[Serializable]
public class SubmitableQuest{
    public string id;
    public int progressedQuantity = 0;
    public DateTime? finishedAt = null;
}



[Serializable]
public  class SubmitableQuestGroup {
    public string id;
    public List<SubmitableQuest> items = new List<SubmitableQuest>();
}



[Serializable]
public class SubmitableQuestCollectionData {
    public List<SubmitableQuestGroup> questGroups = new List<SubmitableQuestGroup>();
}




[Serializable]
public class QuestGroup {
    public string id;
    public string name;
    public int type;
    public List<Quest> items = new List<Quest>(); 
     public SubmitableQuestGroup ToSubmitable() {
        var submitableQuests = new List<SubmitableQuest>();
        items.ForEach(item => submitableQuests.Add(item.ToSubmitable()));
        return new SubmitableQuestGroup {
            id = id,
            items = submitableQuests
        };
    }
}



#region For Quest Table

[Serializable]
public class QuestDataEntity
{
    #region descriptions
    [JsonProperty("description")] public string description;
    [JsonProperty("description_es")] public string description_es;
    [JsonProperty("description_fr")] public string description_fr;
    [JsonProperty("description_ru")] public string description_ru;
    [JsonProperty("description_vi")] public string description_vi;
    [JsonProperty("description_zh")] public string description_zh;
    #endregion
    
    #region  names
    [JsonProperty("name")] public string name;
    [JsonProperty("name_es")] public string name_es;
    [JsonProperty("name_fr")] public string name_fr;
    [JsonProperty("name_ru")] public string name_ru;
    [JsonProperty("name_vi")] public string name_vi;
    [JsonProperty("name_zh")] public string name_zh;
    #endregion

    [JsonProperty("id")] public string id;
    [JsonProperty("reward")] private string _rewardStr;
    [JsonProperty("uuid")] public string uuid;
    [JsonProperty("var")] public string var;

    public IEnumerable<string> Rewards() 
        => _rewardStr.Split("\n").ToArray();
}

// Daily + Weekly
[Serializable]
public class QuestData
{
    [JsonProperty("quests")] public QuestDataEntity[] questEntities;
}

// Challenges
[Serializable]
public class ChallengeQuestEntity : QuestDataEntity
{
    [JsonProperty("abandon")] public string abandon;
}
[Serializable]
public class ChallengeQuestData
{
    [JsonProperty("quests")] public ChallengeQuestEntity[] chalengeQuestEntities;
}

// Achievements
[Serializable]
public class AchievementQuestEntity : QuestDataEntity {}
[Serializable]
public class AchievementQuestData
{
    [JsonProperty("quests")] public AchievementQuestEntity[] achievementQuestEntities;
}


// Battlepass daily
// [Serializable]
// public class BattlepassQuestEntity : QuestDataEntity
// {
//     [JsonProperty("var")] public int var;
// }

// [Serializable]
// public class BattlepassQuestData
// {
//     [JsonProperty("quests")] public BattlepassQuestEntity[] battlepassQuestEntities;
// }

#endregion For Quest Table