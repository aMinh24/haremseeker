using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class QuestMetaController : MonoBehaviour
{
    public TextMeshProUGUI Title;
    public TextMeshProUGUI Description;
    
    public TextMeshProUGUI ProgressCount;
    public GameObject Completed;
    public Button ClaimBtn;

    public Func<RpcAchievement,Action,Action, Task> OnClaim = null;
    
    public RpcAchievement Quest;
    
    private QuestState _State;

    public Image chestImg;
    
    public Sprite chestSpriteDefault;
    public Sprite chestSpriteOpen;
    
    public GameObject TimeRemainingContainer;
    public TextMeshProUGUI ResetTime;

    private readonly Throttle _throttle = new Throttle(1);
    
    public QuestState State
    {
        get
        {
            return _State;
        }

        set
        {
            _State = value;
            OnStateChange();
        }
    }
    
    public void Start()
    {
        if (ClaimBtn != null)
        {
            ClaimBtn.onClick.AddListener(() =>
            {
                _throttle.Run(() =>
                {
                    if (SoundManager.Instance != null) SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
                    OnClaim?.Invoke(Quest,OnAfterClaim, OnBeforeClaim);
                });
            });
        }
    }
    private void OnBeforeClaim()
    {
        // SetClaimButtonStyle(false);
    }
    
    private void OnAfterClaim()
    {
        if (Quest != null && !string.IsNullOrWhiteSpace(Quest.Rewards) && Quest.Rewards.TrimStart().StartsWith("["))
        {
            try
            {
                ModalController.Instance?.ShowReward(title : LanguageKeys.QuestHeaderCompletionRewardsTitle.Text(), shouldCloseAfterOk: true, Rewards:JArray.Parse(Quest.Rewards));
            }
            catch { }
        }
        // SetClaimButtonStyle(true);
    }
    
    private void SetClaimButtonStyle(bool isActive)
    {
        ClaimBtn.interactable = isActive;
    }
    
    public void SetData(string header, string desc, RpcAchievement quest)
    {
        Quest = quest;
        
        Title.text = header;
        Description.text = desc;
        
        SetState(Quest);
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

    public void OnStateChange()
    {
        switch (State)
        {
            case QuestState.Default:
                ProgressCount.gameObject.SetActive(true);
                SetQuestProgress(Quest.Id);
                chestImg.sprite = chestSpriteDefault;

                ClaimBtn.gameObject.SetActive(false);
                Completed.gameObject.SetActive(false);
                break;
            case QuestState.Claimable:
                ProgressCount.gameObject.SetActive(false);
                chestImg.sprite = chestSpriteDefault;

                ClaimBtn.gameObject.SetActive(true);
                Completed.gameObject.SetActive(false);
                break;
            case QuestState.Claimed:
                ProgressCount.gameObject.SetActive(false);
                
                ClaimBtn.gameObject.SetActive(false);
                Completed.gameObject.SetActive(true);
                chestImg.sprite = chestSpriteOpen;
                break;
        }
    }

    private async Task<RpcAchievement> GetData(string id)
    {
        await Task.Delay(100);
        
        // refresh quest
        await GameStorage.ReloadQuestById(id);

        Common.gameConfig.GameStorage.QuestDictionary.TryGetValue(Quest.Category, out var questList);
        var target = questList?.Achievements.FirstOrDefault(quest => quest.Id == id);
        print("meta quest " + JsonConvert.SerializeObject(target));

        return target;
    }
    
    private async void SetQuestProgress(string questId)
    {
        // refresh quest
        var targetQuest = await GetData(questId);
        if (ProgressCount == null) return;
        var val = targetQuest?.Values?.FirstOrDefault();
        var completedQuest = val?.Value ?? 0;
        var totalQuest = val?.Target ?? 0;
        
        ProgressCount.text = $"{completedQuest}/{totalQuest}";
    }
    
}
