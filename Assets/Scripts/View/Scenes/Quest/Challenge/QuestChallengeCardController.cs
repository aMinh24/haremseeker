using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class QuestChallengeCardController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI")]
    public Image QuestTileBackground;
    public Sprite defaultBg;
    public Sprite activeBg;

    public Button ResetQuestBtn;
    public Image DifficultyImage;
    public TextMeshProUGUI DifficultyText;

    public Action<Image, RpcAchievement, TextMeshProUGUI> RenderDifficultyImage = null;
    public TextMeshProUGUI QuestName;
    public TextMeshProUGUI QuestDescription;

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
        }
    }

    private QuestChallengeState _State;

    public QuestChallengeState State
    {
        get
        {
            return _State;
        }

        set
        {
            _State = value;

            RenderUI();

            if (OnQuestStateChange != null)
            {
                OnQuestStateChange?.Invoke();
            }

        }
    }
    public Action OnQuestStateChange = null;
    public ProgressBarController progressBarController;
    public Transform RewardListTrans;
    public GameObject Reward;
    private List<GameObject> QuestRewardBlockList = new List<GameObject>();

    public GameObject DisabledMask;
    public GameObject Completed;    
    
    public Button SelectBtn;
    public Button AbandonBtn;
    public Button ClaimBtn;

    public Func<RpcAchievement,Action, Action, Task> OnClaim = null;
    public Func<RpcAchievement,Task> OnSelect = null;
    public Func<RpcAchievement,Task> OnAbandon = null;

    public void Awake()
    {
        progressBarController.SetFx(false);
        
        ClaimBtn.onClick.AddListener(() =>
        {
            OnClaim?.Invoke(_Quest,OnBeforeClaim,OnAfterClaim);
        });
        
        SelectBtn.onClick.AddListener(() =>
        {
            OnSelect?.Invoke(_Quest);
        });
        
        AbandonBtn.onClick.AddListener(() =>
        {
            OnAbandon?.Invoke(_Quest);
        });
    }
    
    private void OnBeforeClaim()
    {
        SetClaimButtonStyle(false);
    }
    
    private void OnAfterClaim()
    {
        SetClaimButtonStyle(true);
    }

    private void SetClaimButtonStyle(bool isActive)
    {
        ClaimBtn.interactable = isActive;
    }

    public bool IsSelected()
    {
        return Quest.Challenging;
    }
    
    public void SetData(RpcAchievement questData)
    {
        ResetQuestBtn.gameObject.SetActive(false);

        Quest = questData;
        SetState(Quest);
    }

    public void SetState(RpcAchievement quest)
    {
        var tempState = QuestChallengeState.Default;
        
        if (QuestManager.CheckIsClaimed(quest))
        {
            tempState = QuestChallengeState.Claimed;
        }
        else if (QuestManager.CheckCanClaim(quest) && IsSelected())
        {
            tempState = QuestChallengeState.Claimable;
        } else if (IsSelected())
        {
            tempState = QuestChallengeState.Selected;
        }
        
        State = tempState;
    }

    public void RenderUI()
    {
        QuestName.text = Common.GetQuestNameAndDescByLanguage(Quest).Key;  
        QuestDescription.text = Common.GetQuestNameAndDescByLanguage(Quest).Value;

        RenderDifficultyImage?.Invoke(DifficultyImage, Quest, DifficultyText);
        SetQuestProgress(Quest.Values);

        DisabledMask.gameObject.SetActive(false);
        Completed.gameObject.SetActive(false);

        RenderReward(_Quest, State == QuestChallengeState.Claimed);

        switch (State)
        {
            case QuestChallengeState.Default:
                
                SelectBtn.gameObject.SetActive(true);
                AbandonBtn.gameObject.SetActive(false);
                ClaimBtn.gameObject.SetActive(false);
                
                break;
            case QuestChallengeState.Selected:

                SelectBtn.gameObject.SetActive(false);
                AbandonBtn.gameObject.SetActive(true);
                ClaimBtn.gameObject.SetActive(false);
                
                break;
            case QuestChallengeState.Claimable:

                SelectBtn.gameObject.SetActive(false);
                AbandonBtn.gameObject.SetActive(false);
                ClaimBtn.gameObject.SetActive(true);
                
                break;
            case QuestChallengeState.Claimed:
                
                SelectBtn.gameObject.SetActive(false);
                AbandonBtn.gameObject.SetActive(false);
                ClaimBtn.gameObject.SetActive(false);
                
                DisabledMask.gameObject.SetActive(true);
                Completed.gameObject.SetActive(true);

                break;
            case QuestChallengeState.Disabled:
                
                DisabledMask.gameObject.SetActive(true);
                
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
    
    // User Interact
    public void OnPointerEnter(PointerEventData eventData)
    {
        // QuestTileBackground.sprite = activeBg;
    }
    public void OnPointerExit(PointerEventData eventData)
    {
        // QuestTileBackground.sprite = defaultBg;
    }
    // End User Interact
}
