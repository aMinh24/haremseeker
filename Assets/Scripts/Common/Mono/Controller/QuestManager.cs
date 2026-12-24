using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

public class QuestManager
{
    public List<QuestGroup> questGroups = new List<QuestGroup>();
    public List<string> claimableQuestIds = new List<string>();
    private bool _isLoaded = false;

    public enum QuestGroupCategoryType{
        Quest,
        BattlePass
    }
    
    static readonly List<string> QuestCategoryList = new List<string>()
    {
        "daily", "weekly", "challenges", "event", "achievements"
    };
    
    static readonly List<string> QuestBattlePassCategoryList = new List<string>()
    {
        "battlepass_daily", "battlepass_weekly", "battlepass_level"
    };
    static readonly List<string> QuestBattlePassCategoryLevel = new List<string>()
    {
         "battlepass_level"
    };

    public async Task<bool> Save()
    {
        var submitableQuestGroups = new List<SubmitableQuestGroup>();
        questGroups.ForEach(group =>
        {
            submitableQuestGroups.Add(group.ToSubmitable());
        });

        try
        {
            await GQLController.Instance.SaveStorage(
                "private", "quests",
                JsonConvert.SerializeObject(new SubmitableQuestCollectionData
                {
                    questGroups = submitableQuestGroups
                }), false);
            Logger.Info("QuestManager/Save", "OK");
            return true;
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            return false;
        }
    }
    public void ValidateQuestsByType(QuestType type)
    {
        // Travel/validate all quests with selected type
        questGroups.ForEach(group =>
        {
            group.items.ForEach(item =>
            {
                if (item.type == type)
                {
                    item.AddProgress();
                    var canClaim = item.CanClaim();
                    if (canClaim && !claimableQuestIds.Contains(item.id))
                    {
                        claimableQuestIds.Add(item.id);
                    }
                }
            });
        });
    }
    public async Task<Dictionary<RewardType, List<string>>> Claim(string questGroupId, string questId)
    {
        var showableRewards = new Dictionary<RewardType, List<string>>();
        var group = questGroups.Find(item => item.id == questGroupId);
        var quest = group.items.Find(item => item.id == questId);
        quest.finishedAt = DateTime.Now;
        try
        {
            claimableQuestIds.Remove(quest.id);
        }
        catch (Exception) { }

        quest.rewards.ForEach(item =>
        {
            var type = GameStorage.GetRewardTypeByResourceId(item.Id);
            if (!showableRewards.ContainsKey(type))
            {
                showableRewards.Add(type, new List<string>());
            }
            // Common.gameConfig.GameStorage.SetResource(item.id, prev => prev + item.quantity);
            Common.gameConfig.GameStorage.EarnResource(item.Id, item.Quantity);
            if (type == RewardType.Unit)
            {
                string unlockedId = null;

                unlockedId = GameStorage.UnlockRandomUnit();

                showableRewards[type].Add(unlockedId);
            }
            else if (type == RewardType.Rune)
            {
                var unlockedId = GameStorage.UnlockRandomCard();
                showableRewards[type].Add(unlockedId);
            }
        });

        // Save data
        await Task.WhenAll(
            GameStorage.Save(),
            Save()
        );

        return showableRewards;
    }
    
    // New Quest System

    public static bool CheckQuestsIsClaimable(QuestGroupCategoryType questGroupCategoryType = QuestGroupCategoryType.Quest)
    {
        var isClaimable = false;
        var questCategoryGroup = new List<string>(){};
        
        switch (questGroupCategoryType)
        {
            case QuestGroupCategoryType.Quest:
                questCategoryGroup = QuestCategoryList;
                break;
            case QuestGroupCategoryType.BattlePass:
                questCategoryGroup = QuestBattlePassCategoryLevel;
                break;
        }
        
        // var quests = await ServerController.Instance.RpcClient.ListAchievement(Common.gameConfig.Session);
        
        var quests = Common.gameConfig.GameStorage.QuestDictionary;
        var questGroups = new List<RpcAchievements>(){};
        
        quests.Keys.ToList().ForEach((questCategoryName) =>
        {
            if (questCategoryGroup.Contains(questCategoryName))
            {
                questGroups.Add(quests[questCategoryName]);
            }
        });
        
        if (questGroups.Count <= 0) return false;

        foreach (var questGroup in questGroups)
        {
            foreach (var quest in questGroup.Achievements)
            {
                var properties = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties);
                if (properties.IsDisabled)
                {
                    continue;
                }
                
                var canClaim = CheckCanClaim(quest) && !CheckIsClaimed(quest);

                if (canClaim)
                {
                    isClaimable = true;
                    break;
                }
            }
            
            if (isClaimable)
            {
                break;
            }
        }
        
        return isClaimable;
    }
    public static bool CheckCanClaim(RpcAchievement quest)
    {
        var valueExceedTarget = quest.Values.Count(quest => (quest.Value >= quest.Target)) == quest.Values.Count();

        var customCondition = true;
        
        switch (quest.TimeKey)
        {
            case "challenge":
                customCondition = quest.Challenging;
                break;
            default: break;
        }
        var isCompleted = valueExceedTarget && customCondition;

        return isCompleted;
    }
    public static bool CheckIsClaimed(RpcAchievement quest)
    {
        var claimDate = DateTime.Parse(quest.ClaimTime).Date;

        var defaultDate = new DateTime().Date;

        return CheckCanClaim(quest) && claimDate != defaultDate;
    }
    
    public static DateTime GetClaimTime(RpcAchievement quest)
    {
        return DateTime.Parse(quest.ClaimTime);
    }

    public static int GetTotalQuest(List<RpcAchievement> achievements)
    {
        var totalQuest = 0;

        foreach (var quest in achievements)
        {
            var property = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties);

            if (property.IsMeta)
            {
                continue;
            }

            totalQuest += 1;
        }

        return totalQuest;
    }
    
    public static int GetCompletedQuest(List<RpcAchievement> achievements)
    {
        var completedQuest = 0;

        foreach (var quest in achievements)
        {
            if (CheckIsClaimed(quest))
            {
                completedQuest += 1;
            }
        }

        return completedQuest;
    }

    public static bool CheckIsPeriodQuest(string questCategory)
    {
        var periodQuests = new List<string>()
        {
            QuestCategoryType.Daily.ToString().ToLower(),
            QuestCategoryType.Weekly.ToString().ToLower()
        };

        return periodQuests.Contains(questCategory);
    }
    
    public static List<RpcAchievement> SortQuests(List<RpcAchievement> questList)
    {
        var sortedQuests = new List<RpcAchievement>() { };
        var claimableQuestList = new List<RpcAchievement>() { };
        var claimedQuestList = new List<RpcAchievement>() { };
        var lockedQuestList = new List<RpcAchievement>() { };

        foreach (var quest in questList)
        {
            var isClaimedQuest = CheckIsClaimed(quest);
            var canClaimedQuest = CheckCanClaim(quest);

            var properties = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties);
            if (properties.IsDisabled)
            {
                continue;
            }
            
            if (isClaimedQuest)
            {
                claimedQuestList.Add(quest);
            } else if (canClaimedQuest)
            {
                claimableQuestList.Add(quest);
            }
            else
            {
                lockedQuestList.Add(quest);
            }
        }
        
        sortedQuests = claimableQuestList.Concat(lockedQuestList).ToList().Concat(claimedQuestList).ToList();
        return sortedQuests;
    }

}