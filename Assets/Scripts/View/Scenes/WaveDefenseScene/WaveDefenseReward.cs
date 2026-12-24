using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class WaveDefenseReward : MonoBehaviour
{
 private readonly string QuestCategory = QuestCategories.wave_defense.ToString();
    
    public WaveDefenseRewardTierList waveDefenseRewardTierList;
    public List<RpcAchievement> Quests;

    public CountdownTimer countdownTimer;
    
    public GameObject Loader;

    public HeaderController TabController;
    
    [Header("Display Reward")] 
    public Image displayResourceImage;
    public TextMeshProUGUI displayTitle;
    public TextMeshProUGUI displayDesc;
    

    public void Awake()
    {
        SetDisplayRewardVisibility(false);
    }
    private void OnEnable()
    {
        Open();
        SetBattlePassTabStatus();
    }

    private void Start()
    {
       
    }

    private bool _isInit = true;
    
    public async Task Reload(bool refresh = false)
    {
        if (refresh)
        {
            await GameStorage.ReloadQuestCategory(QuestCategory);
        }

        if (_isInit && Loader != null) Loader.SetActive(true);

        var questDict = Common.gameConfig?.GameStorage?.QuestDictionary;
        if (questDict != null && questDict.TryGetValue(QuestCategory, out var questGroup) && questGroup?.Achievements != null)
        {
            Quests = questGroup.Achievements.ToList();
        }
        else
        {
            Quests = new List<RpcAchievement>();
        }

        if (waveDefenseRewardTierList != null)
        {
            waveDefenseRewardTierList.Quests = Quests;
        }

        SetCountDownTimer();

        if (_isInit && Loader != null) Loader.SetActive(false);
        _isInit = false;
        SetBattlePassTabStatus();
    }

    // public async Task<List<RpcAchievement>> GetQuests(bool refresh = false)
    // {
    //     if (Quests == null || refresh)
    //     {
    //         var questDict = await FetchQuests();
    //         return questDict[QuestCategory]?.Achievements.ToList();
    //     }
    //     
    //     return Quests;
    //     
    // }
    //
    // public static async Task<Dictionary<string, RpcAchievements>> FetchQuests()
    // {
    //     try
    //     {
    //         var rs = await ServerController.Instance.RpcClient.ListAchievement(Common.gameConfig.Session);
    //         return rs;
    //     }
    //     catch (Exception e)
    //     {
    //         Logger.Exception(e);
    //     }
    //
    //     return null;
    // }

    public int GetCurrentRewardIndex()
    {
        if (Quests == null || Quests.Count == 0) return 0;
        var currentIndex = 0;
        foreach (var quest in Quests)
        {
            if (QuestManager.CheckCanClaim(quest))
            {
                currentIndex++;
            }
        }

        return currentIndex;
    }

    // public void OnRewardSelected()
    // {
    //     selectedReward.isSelected = true;
    //     RenderDisplayReward();
    // }
    
    // public void RenderDisplayReward()
    // {
    //
    //     var rewards = JsonConvert.DeserializeObject<List<Reward>>(selectedReward.Quest.Rewards);
    //     var reward = rewards.First();
    //     
    //     if (reward != null)
    //     {
    //         SetDisplayRewardVisibility(true);
    //         
    //         displayTitle.text = $"{reward.Quantity} {Common.GetResourceName(reward.Id)}";
    //     }
    //     
    // }

    private void SetDisplayRewardVisibility(bool isActive)
    {
        if (displayResourceImage != null) displayResourceImage.gameObject.SetActive(isActive);
        if (displayTitle != null) displayTitle.gameObject.SetActive(isActive);
        if (displayDesc != null) displayDesc.gameObject.SetActive(isActive);
    }

    private void SetCountDownTimer()
    {
        if (countdownTimer == null || Quests == null || Quests.Count == 0) return;
        var timeKey = Quests.First()?.TimeKey ?? string.Empty;
        var endDate = DateTime.Today.AddDays(1);
        
        if (timeKey.Contains("daily"))
        {
            endDate = DateTime.Today.AddDays(1);
        }
        else if (timeKey.Contains("weekly"))
        {
            endDate = Common.GetLastDayOfWeek(Common.gameConfig.ServerTime);
        }

        countdownTimer.T_OnTimeOut += () =>
        {
            _ = Reload(true);
        };
            
        countdownTimer.Countdown(endDate.AddTicks(+1));
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Reload(true);
    }
    
    public void Close()
    {
        gameObject.SetActive(false);
    }


    #region Notify Tab 

    public void SetBattlePassTabStatus()
    {
        var questDict = Common.gameConfig?.GameStorage?.QuestDictionary;
        var hasTabIcon = TabController != null && TabController.TabItemControllers != null && TabController.TabItemControllers.Count > 1;
        if (questDict == null || !questDict.TryGetValue(QuestCategory, out var questGroup) || questGroup?.Achievements == null)
        {
            if (hasTabIcon) TabController.TabItemControllers[1].SetActiveIconQuest(false);
            return;
        }

        var questList = questGroup.Achievements.ToList();
        print("QUEST LIST: " + questList.Count);
        var hasNotify = false;
        foreach (var quest in questList)
        {
            if (CheckQuestNotifyStatus(quest))
            {
                hasNotify = true;
                break;
            }
        }
        if (hasTabIcon) TabController.TabItemControllers[1].SetActiveIconQuest(hasNotify);
    }
    private bool CheckQuestNotifyStatus(RpcAchievement quest)
    {
        var canClaim = QuestManager.CheckCanClaim(quest) && !QuestManager.CheckIsClaimed(quest);
     
        return canClaim;
    }

    #endregion
}
