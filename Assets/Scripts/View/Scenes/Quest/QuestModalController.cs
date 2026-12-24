using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public enum QuestState
{
    Default,
    Claimable,
    Claimed
}

public enum QuestChallengeState
{
    Disabled,
    Default,
    Selected,
    Claimable,
    Claimed
}
public enum QuestTypes
{
    daily,
    weekly,
    challenges,
    achievements
}
public class QuestModalController : MonoBehaviour
{
    // public Dictionary<string, RpcAchievements> QuestList;
    
    public GameObject Loader;
    public GameObject LoaderInner;
    
    public HeaderController TabController;
    
    public void Awake()
    {
        SetLoaderLayer(Loader);
        // SetLoaderLayer(LoaderInner);
    }

    public async void  Start()
    {
        // await RefreshUI(true);
    }
    
    private bool CheckQuestNotifyStatus(RpcAchievement quest)
    {
        var canClaim = QuestManager.CheckCanClaim(quest) && !QuestManager.CheckIsClaimed(quest);
     
        return canClaim;
    }
    
    // private async Task<Dictionary<string, RpcAchievements>> FetchQuests()
    // {
    //     try
    //     {
    //         var rs = await ServerController.Instance.RpcClient.ListAchievement(Common.gameConfig.Session);
    //         Logger.Info("rs quest", JsonConvert.SerializeObject(rs));
    //         return rs;
    //     }
    //     catch (Exception e)
    //     {
    //         Logger.Exception(e);
    //     }
    //
    //     return null;
    // }

    public async Task RefreshUI(bool reload = false,string category = null,string id = null)
    {
        // Loader.SetActive(true);
        // QuestList = await FetchQuests();

        if (reload)
        {
            if (id != null)
            {
                await GameStorage.ReloadQuestById(id);
            }

            if (category != null)
            {
                await GameStorage.ReloadQuestCategory(category);
            }

            if (id == null && category == null)
            {
                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>(){ResourceCategories.Quest});
            }
            
        }
        
        if (Common.gameConfig.GameStorage.QuestDictionary?.Count > 0)
        {
            Logger.Info("Common.gameConfig.GameStorage.QuestDictionary", JsonConvert.SerializeObject(Common.gameConfig.GameStorage.QuestDictionary));
            SetQuestCategoryTabStatus();
        }

        GameStorage.ReloadQuestNotify();

        // Loader.SetActive(false);
    }

    public void SetQuestCategoryTabStatus()
    {
        var questDict = Common.gameConfig?.GameStorage?.QuestDictionary;
        if (questDict == null || TabController?.TabItemControllers == null) return;
        QuestTypes[] questTypes = (QuestTypes[])Enum.GetValues(typeof(QuestTypes));

        for (int i = 0; i < questTypes.Length && i < TabController.TabItemControllers.Count; i++)
        {
            var tabItem = TabController.TabItemControllers[i];
            if (tabItem == null) continue;
            if (!questDict.TryGetValue(questTypes[i].ToString(), out var group) || group?.Achievements == null)
            {
                tabItem.SetActiveIconQuest(false);
                continue;
            }
            var questList = group.Achievements.Where(q => q != null).ToList();
            var metaQuest = questList.Where((quest) =>
            {
                AchievementProperty questProperty = null;
                if (!string.IsNullOrEmpty(quest.Properties) && quest.Properties.TrimStart().StartsWith("{"))
                {
                    try { questProperty = JsonConvert.DeserializeObject<AchievementProperty>(quest.Properties); } catch { }
                }
                return (questProperty?.IsMeta ?? false) || (questProperty?.IsDisabled ?? false);
            }).ToList();
            if (metaQuest.Count > 0)
            {
                questList = questList.Where(quest => !metaQuest.Contains(quest)).ToList();
            }
            var anyNotify = false;
            foreach (var quest in questList)
            {
                if (CheckQuestNotifyStatus(quest))
                {
                    anyNotify = true;
                    break;
                }
            }
            tabItem.SetActiveIconQuest(anyNotify);
        }

    }
    
    public void SetLoaderLayer(GameObject Loader)
    {
        if (Loader == null) return;
        var canvas = Loader.GetComponent<Canvas>();
        if (canvas == null) return;

        canvas.sortingLayerName = "Modals";
        canvas.overrideSorting = true;
        canvas.sortingOrder = 10;
    }

    public async Task ClaimQuest(RpcAchievement quest, Func<Task> onAfterClaim = null, Action onBeforeClaim = null)
    {
        try
        {
            onBeforeClaim?.Invoke();

            var claimQuestRes = await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, quest?.Id);
            
            print("claimed " + JsonConvert.SerializeObject(claimQuestRes?.ToList() ?? new List<RpcClaimAchievement>()));

            // Display REWARDS
            // var rewardList = claimQuestRes.ToList();
            //
            // Logger.Info("claimRsList", JsonConvert.SerializeObject(rewardList));
            //
            // List<ObtainableItem> obtainableItemList = new List<ObtainableItem>();
            //
            // foreach (var reward in rewardList)
            // {
            //     var rewardType = GameStorage.GetRewardTypeByResourceId(reward.ResourceId);
            //     print("rewardType " + rewardType);
            //     switch (rewardType)
            //     {
            //         case RewardType.Resource:
            //         case RewardType.Rune:
            //         case RewardType.Unit:
            //             var obtainableItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(obtainableItem);
            //             break;
            //         case RewardType.TaskPoint:
            //             // await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
            //
            //             var PointItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(PointItem);
            //             break;
            //         case RewardType.XP:
            //             // to do: API add custom XP
            //             await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
            //
            //             var XpItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(XpItem);
            //             break;
            //     }
            // }
            //
            // if (obtainableItemList.Any())
            // {
            //     var title = "Obtain new " + (obtainableItemList.Count() > 1 ? "items" : "item");
            //
            //     ModalController.Instance.ShowObtainableItems(
            //         obtainableItemList,
            //         ObtainableItemType.Resource,
            //         title
            //     );
            // }

            // END Display REWARDS
            
            if (onAfterClaim != null)
            {
                await onAfterClaim?.Invoke();
            }
            
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
            
            // await RefreshUI();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }
    
    public void SetRemainingTime(string questName, TextMeshProUGUI RemainingTimeText, Func<Task> OnTimeout = null)
    {
        if (RemainingTimeText == null) return;
        if (questName.Contains(QuestCategoryType.Daily.ToString().ToLower()))
        {
            var resetDate = DateTime.Today.AddDays(1);
            SetTimer(resetDate, RemainingTimeText, OnTimeout);
        }
        else if (questName.Contains(QuestCategoryType.Weekly.ToString().ToLower()))
        {
            var lastDateOfWeek = Common.GetLastDayOfWeek(Common.gameConfig.ServerTime);

            var resetDate = lastDateOfWeek;
            SetTimer(resetDate, RemainingTimeText, OnTimeout);
        }
        RemainingTimeText.gameObject.SetActive(true);
    }

    public void SetTimer(DateTime resetDate, TextMeshProUGUI RemainingTimeText, Func<Task> OnTimeout = null)
    {
        // var REMAINING_TIME_THRESHOLD = 5 * 60; // 5 minutes

        // if (currentTimeToSec < REMAINING_TIME_THRESHOLD)
        // {
        //     StartCoroutine(IE_SetTimer((float)currentTimeToSec));
        // }
        // else
        // {
        //     var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec), TimeFormat.Text);
        //     ResetTime.text = remainingTimeText;
        // }

        StartCoroutine(IE_SetTimer(resetDate, RemainingTimeText, OnTimeout));
    }

    private IEnumerator IE_SetTimer(DateTime resetDate,  TextMeshProUGUI RemainingTimeText, Func<Task> OnTimeout = null)
    {
        var timespan = (double)1.0f;

        while (timespan > 0.0f)
        {
            var currentTimeToSec = resetDate.Subtract(Common.gameConfig.ServerTime).TotalSeconds;
            timespan = currentTimeToSec;

            var ENABLE_SECOND_TIMESPAN_THRESHOLD = 1f * 60 * 60;
            var displaySecond = timespan < ENABLE_SECOND_TIMESPAN_THRESHOLD ? true : false;

            if (BuildingController.Instance != null && RemainingTimeText != null)
            {
                var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec), TimeDisplayFormat.Text, displaySecond);
                RemainingTimeText.text = remainingTimeText;
            }

            yield return new WaitForSeconds(1);
        }

        if (timespan <= 0.0f)
        {
            if (OnTimeout != null)
            {
                Task.Run(() =>
                {
                    OnTimeout();
                });
            }
        }
    }
    
    public void BackToBaseScene()
    {
        Common.LoadScene(GameScenes.BaseScene);
    }
    public void Close()
    {
        ModalController.Instance.CloseModal(gameObject);
    }
}
