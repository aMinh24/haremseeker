using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Threading.Tasks;
using System.Linq;
using Newtonsoft.Json;
using System.Collections;
using HaremSeeker.Contracts;

public class QuestPopupGroup : MonoBehaviour
{
    public TextMeshProUGUI title;
    public TextMeshProUGUI counter;
    public List<QuestPopupItem> questComponents;
    public RectTransform list;
    public int finishedQuestCount = 0;
    public Action<string, bool> onSelect = null;
    public Action onUpdate = null;
    public Action<List<ObtainableItem>,string> onShowRewardClaimed = null;
    public Action onBeforeClaim = null;
    public Func<Task> onAfterClaim = null;
    public string id;

    public Func<Task> RefreshQuestUI = null;
    
    [Header("Progress")]
    public GameObject QuestProgressPrefab;

    [Header("Timer")]
    public GameObject TimeRemainingContainer;
    public TextMeshProUGUI Timer;

    [Header("Quest Item")]
    public QuestPopupItem questTemplate;

    public enum QuestType
    {
        Life,
        Day,
        Week
    }

    private bool _groupToggleState = false;
    public bool groupToggleState
    {
        get
        {
            return _groupToggleState;
        }
        set
        {
            _groupToggleState = value;
            SetRemainingTime(_questName);
        }
    }

    private string _questName;

    private QuestRewardProgress _questRewardProgress;

    public void RenderQuests(List<RpcAchievement> quests, string titleText = "")
    {
        finishedQuestCount = 0;
        _questName = titleText;

        title.text = titleText;
        if (!list.gameObject.activeSelf) return;

        List<RpcAchievement> questList = new List<RpcAchievement>();

        var groupNameCapitalize = char.ToUpper(titleText[0]) + titleText.Substring(1);
        // TEMP
        // var questType = (QuestPopupGroup.QuestType)Enum.Parse(typeof(QuestPopupGroup.QuestType), groupNameCapitalize);
        // TEMP
        questList = quests;
        
        // switch (questType)
        // {
        //     case (int)QuestType.Life:
        //         questList = quests;
        //         break;
        //     case QuestType.Day:
        //     case QuestType.Week:
        //         List<RpcAchievement> questRewards = new List<RpcAchievement>();
        //
        //         foreach (var quest in quests)
        //         {
        //             var questParam = JsonConvert.DeserializeObject<QuestParam>(quest.Params);
        //             if (questParam.Action.Contains("point"))
        //             {
        //                 questRewards.Add(quest);
        //             }
        //             else
        //             {
        //                 questList.Add(quest);
        //             }
        //         }
        //
        //         if (_questRewardProgress == null)
        //         {
        //             var questRewardProgress = Instantiate(QuestProgressPrefab, list).GetComponent<QuestRewardProgress>();
        //             questRewardProgress.ClaimQuest = ClaimQuest;
        //
        //             _questRewardProgress = questRewardProgress; 
        //         }
        //
        //         _questRewardProgress.SetData(questRewards.ToList());
        //         
        //         break;
        // }

        counter.gameObject.SetActive(quests.Count > 0);
        Logger.Info("questList", JsonConvert.SerializeObject(questList));
        questList.ForEach(item =>
        {
            var canClaim = QuestManager.CheckCanClaim(item);
            
            var isFinished = QuestManager.CheckIsClaimed(item);
            
            var groupItemComponent = questComponents.Find((itemComponent) => itemComponent.quest.Id == item.Id);

            if (groupItemComponent != null)
            {
                groupItemComponent.isClaimed = isFinished;
                groupItemComponent.RenderQuest(item, canClaim);
            }
            else
            {
                var questItemInstance = CreateQuestItem(item, canClaim, isFinished);
                questComponents.Add(questItemInstance);
            }

            finishedQuestCount += (isFinished ? 1 : 0);
        });
        
        counter.text = $"{finishedQuestCount} / {quests.Count}";
    }

    public QuestPopupItem CreateQuestItem(RpcAchievement quest, bool canClaim, bool isFinished)
    {
        var questComponent = Instantiate(questTemplate, list);

        questComponent.gameObject.SetActive(true);
        questComponent.onClaim = ClaimQuest;
        questComponent.isClaimed = isFinished;
        questComponent.RenderQuest(quest, canClaim);

        return questComponent;
    }

    private void SetRemainingTime(string questName)
    {
        if (questName.Contains(QuestType.Day.ToString().ToLower()))
        {
            TimeRemainingContainer.SetActive(true);
            var resetDate = DateTime.Today.AddDays(1);

            SetTimer(resetDate);
        }
        else if (questName.Contains(QuestType.Week.ToString().ToLower()))
        {
            TimeRemainingContainer.SetActive(true);
            
            var lastDateOfWeek = Common.GetLastDayOfWeek(Common.gameConfig.ServerTime);

            var resetDate = lastDateOfWeek;
            SetTimer(resetDate);
        }
        else
        {
            TimeRemainingContainer.SetActive(false);
        }
    }

    private void SetTimer(DateTime resetDate){
        var REMAINING_TIME_THRESHOLD = 5 * 60; // 5 minutes

        var currentTimeToSec = resetDate.Subtract(Common.gameConfig.ServerTime).TotalSeconds;

        if(currentTimeToSec <= 0){
                if(RefreshQuestUI != null){
                    Task.Run(() => {
                        RefreshQuestUI();
                    });
                return; 
            }
        }

        if(currentTimeToSec <  REMAINING_TIME_THRESHOLD){
            StartCoroutine(IE_SetTimer((float)currentTimeToSec));
        } else {
            var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec),TimeDisplayFormat.Text);
            Timer.text = remainingTimeText;
        }
    }

    private IEnumerator IE_SetTimer(float timeInSec)
    {
        while (groupToggleState)
        {
            var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)timeInSec));
            Timer.text = remainingTimeText;

            yield return new WaitForSeconds(1);
        }
    }
    
    public void SelectQuest(Quest quest)
    {
        questComponents.ForEach(item =>
        {
            item.withActionBar = item.quest.Id == quest.id;
        });
        // Recalculate child size
        LayoutRebuilder.ForceRebuildLayoutImmediate(list);
        onUpdate?.Invoke();
    }

    public void Toggle()
    {
        onSelect?.Invoke(id, !list.gameObject.activeSelf);
    }
    public void Collapse(bool status)
    {
        groupToggleState = status;
        list.gameObject.SetActive(status);
    }
    public async Task ClaimQuest(RpcAchievement quest)
    {
        onBeforeClaim?.Invoke();

        try
        {
            var claimQuestRes = await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, quest.Id);
            print("claimed " + JsonConvert.SerializeObject(claimQuestRes.ToList()));

            // Display REWARDs
            var rewardList = claimQuestRes.ToList();
            
            Logger.Info("claimRsList", JsonConvert.SerializeObject(rewardList));

            List<ObtainableItem> obtainableItemList = new List<ObtainableItem>();
            
            foreach (var reward in rewardList)
            {
                var rewardType = GameStorage.GetRewardTypeByResourceId(reward.ResourceId);
                print("rewardType " + rewardType);
                switch (rewardType)
                {
                    case RewardType.Resource:
                    case RewardType.Rune:
                        case RewardType.Unit:
                            var obtainableItem = new ObtainableItem()
                            {
                                id = reward.ResourceId,
                                quantity = reward.Count
                            };
                            
                            obtainableItemList.Add(obtainableItem);
                            break;
                    case RewardType.TaskPoint:
                        await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
                        
                        var PointItem = new ObtainableItem()
                        {
                            id = reward.ResourceId,
                            quantity = reward.Count
                        };
                            
                        obtainableItemList.Add(PointItem);
                        break;
                    case RewardType.XP:
                        // to do: API add custom XP
                        await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
                        
                        var XpItem = new ObtainableItem()
                        {
                            id = reward.ResourceId.ToUpper(),
                            quantity = reward.Count
                        };
                            
                        obtainableItemList.Add(XpItem);
                        break;
                }
            }

            if (obtainableItemList.Any())
            {
                var heading = "Obtain new " + (obtainableItemList.Count() > 1 ? "items" : "item");
                onShowRewardClaimed?.Invoke(obtainableItemList, heading);
            }
            
            // END Display REWARDs
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        finally
        {
            if (onAfterClaim != null)
            {
                await onAfterClaim?.Invoke();
            }
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource); 

            // var currentComponent = questComponents.First(item => item.quest.Id == quest.Id);
            // currentComponent.isClaimed = rs;
            // currentComponent.SetProgressBar();
            // currentComponent.withActionBar = !rs;
            // counter.text = $"{questComponents.FindAll(item => item.isClaimed).Count}/{questComponents.Count}";

            if(RefreshQuestUI != null){
                await RefreshQuestUI();
            }
            
        }
        // Recalculate child size
        LayoutRebuilder.ForceRebuildLayoutImmediate(list);
        onUpdate?.Invoke();
    }
}