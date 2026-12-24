using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class QuestEventController : MonoBehaviour
{
    public readonly string QuestCategory = QuestCategories.events.ToString();

    public GameObject Loader;
    private Dictionary<string, RpcAchievements> _QuestDict;
    
    public Func<Task<string>> onSceneActive = null;

    public QuestModalController QuestModalController;
    
    public TextMeshProUGUI QuestName;
    public TextMeshProUGUI QuestDescription;
    
    public TextMeshProUGUI ResetTime;

    public ProgressBarController progressBarController;
    
    public Transform RewardListTrans;
    public GameObject Reward;
    private List<GameObject> QuestRewardBlockList = new List<GameObject>();

    public Button ClaimBtn;
    
    private RpcAchievement _Quest;
    public RpcAchievement Quest
    {
        get
        {
            return _Quest;
        }
        set
        {
            _Quest = value;
            Logger.Info("value", JsonConvert.SerializeObject(value));
        }
    }
    
    private QuestState _State;

    public QuestState State
    {
        get
        {
            return _State;
        }

        set
        {
            _State = value;
            RenderQuest();
        }
    }
    
    public void Awake()
    {
        progressBarController.SetFx(false);
        
        ClaimBtn.onClick.AddListener(() =>
        {
            ClaimQuest(Quest);
        });
    }
    
    private async void OnEnable()
    {
        // await RefreshUI();
        QuestModalController.SetRemainingTime(
            QuestCategoryType.Weekly.ToString().ToLower(), 
            ResetTime,
            RefreshUIOnExpired
        );
    }
    
    private async void Start()
    {
        await RefreshUI(true);
    }
    
    private async Task RefreshUIOnExpired()
    {
        await RefreshUI(true);
    }
    
    private async Task RefreshUI(bool reload = false, string questId = null)
    {
        Loader.SetActive(true);
        
        if (questId != null)
        {
            await QuestModalController.RefreshUI(reload, id: questId);
        }
        else
        {
            await QuestModalController.RefreshUI(reload, category: QuestCategory);
        }
        
        _QuestDict = Common.gameConfig?.GameStorage?.QuestDictionary;
        if (_QuestDict != null && _QuestDict.TryGetValue(QuestCategory, out var group) && group?.Achievements != null)
        {
            var achievementList = group.Achievements.Where(a => a != null).ToList();
            if (achievementList.Count > 0)
            {
                Quest = achievementList[achievementList.Count - 1];
                SetState(Quest);
            }
        }
        if (Loader != null) Loader.SetActive(false);
    }
    
    public void SetState(RpcAchievement quest)
    {
        var tempState = QuestState.Default;
        
        if (QuestManager.CheckIsClaimed(quest))
        {
            tempState = QuestState.Claimed;
        }
        else if (QuestManager.CheckCanClaim(quest))
        {
            tempState = QuestState.Claimable;
        }
        
        State = tempState;
    }
    
    private void RenderQuest()
    {
        QuestName.text = Quest.Name;
        QuestDescription.text = Quest.Description;

        SetQuestProgress(Quest.Values);

        RenderReward(Quest, State == QuestState.Claimed);

        switch (State)
        {
            case QuestState.Default:
                
                ClaimBtn.gameObject.SetActive(false);
                
                break;
            case QuestState.Claimable:
                
                ClaimBtn.gameObject.SetActive(true);
                
                break;
            case QuestState.Claimed:
                
                ClaimBtn.gameObject.SetActive(false);

                break;
        }
    }
    
    public void SetQuestProgress(IEnumerable<RpcAchievementValue> Values)
    {
        if (progressBarController == null) return;
        var Progress = Values?.FirstOrDefault();
        if (Progress == null || Progress.Target <= 0)
        {
            progressBarController.SetProgress(0f);
            progressBarController.labelText = "0/1";
            return;
        }
        
        progressBarController.SetProgress((float)Progress.Value / Progress.Target);
        progressBarController.labelText = $"{Math.Min(Progress.Value, Progress.Target)}/{Progress.Target}";
    }
    
    public void RenderReward(RpcAchievement quest, bool isCompleted)
    {
        // reset previous
        if (QuestRewardBlockList.Count > 0)
        {
            QuestRewardBlockList.ForEach(rewardObject => Destroy(rewardObject));
            QuestRewardBlockList.Clear();
        }

        if (quest == null || string.IsNullOrWhiteSpace(quest.Rewards) || !quest.Rewards.TrimStart().StartsWith("[")) return;

        List<Reward> rewards = null;
        try { rewards = JsonConvert.DeserializeObject<List<Reward>>(quest.Rewards); } catch { }
        if (rewards == null || rewards.Count == 0 || Reward == null || RewardListTrans == null) return;

        rewards.ForEach(rw =>
        {
            if (rw == null) return;
            var rewardObject = Instantiate(Reward, RewardListTrans);
            rewardObject.SetActive(true);

            var challengeReward = rewardObject.GetComponent<QuestRewardBlock>();

            if (challengeReward != null) challengeReward.SetData(rw, isCompleted);

            QuestRewardBlockList.Add(rewardObject);
        });
    } 
    
    public async Task ClaimQuest(RpcAchievement quest)
    {
        await QuestModalController.ClaimQuest(quest, OnQuestClaim);
    }
    
    public async Task OnQuestClaim()
    {
        await RefreshUI(true);
    }
}
