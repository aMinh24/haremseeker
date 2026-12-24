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

public class BattlePassQuestTile : MonoBehaviour
{
    public TextMeshProUGUI name;
    public TextMeshProUGUI description;

    public Image rewardImage;
    public TextMeshProUGUI rewardAmount;
    public GameObject check;
    public GameObject rewardBackdrop;
    
    public Button ClaimButton;
    public Func<RpcAchievement,Action,Action,Task> OnClaim = null;

    private QuestState _State;
    
    public ContentFitterRefresh _listSizeRefresher = null;
    
    public QuestState State
    {
        get
        {
            return _State;
        }

        set
        {
            _State = value;
            print("bp state debug " + Quest?.Name + " | " + value );
            RenderUI();
            _listSizeRefresher.RefreshContentFitters();
        }
    }

    public ProgressBarController progressBarController;

    public RpcAchievement Quest;
    
    private readonly Throttle _throttle = new Throttle(1);

    public void Awake()
    {
        progressBarController.SetFx(false);

        ClaimButton.onClick.AddListener(OnQuestTileButtonClick);
    }

    private void OnQuestTileButtonClick()
    {
        _throttle.Run(
            () =>
            {
                SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
                OnClaim?.Invoke(Quest,OnClaimSuccess,OnClaimFailed);
            });
    }

    private void OnClaimSuccess()
    {
        State = QuestState.Claimed;
    }
    
    private void OnClaimFailed()
    {
        State = QuestState.Claimable;
    }
    
    public void SetData(RpcAchievement achievement)
    {
        Quest = achievement;
        SetState(Quest);

        // name.text = achievement.Name;
        // description.text = achievement.Description;

        if (!achievement.Rewards.Any()) return;

        var rewards = JsonConvert.DeserializeObject<List<Reward>>(achievement.Rewards);

        var reward = rewards.First();

        StartCoroutine(RenderRewardIcon(reward.Id));
        rewardAmount.text = reward.Quantity.ToString();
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

    private IEnumerator RenderRewardIcon(string rewardId)
    {
        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, rewardImage));

        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 1f);
    }

    public void RenderUI()
    {
        // name.text = Quest.Name;
        // description.text = Quest.Description;
        name.text = Common.GetQuestNameAndDescByLanguage(Quest).Key;
        description.text = Common.GetQuestNameAndDescByLanguage(Quest).Value;
        switch (State)
        {
            case QuestState.Default:
                check.SetActive(false);
                
                SetDisableQuestColor(false);

                progressBarController.gameObject.SetActive(true);
                SetQuestProgress(Quest.Values);
                
                ClaimButton.interactable = false;
                SetButtonBehavior(false);

                break;
            case QuestState.Claimable:
                check.SetActive(false);
                
                SetDisableQuestColor(false);
                
                progressBarController.gameObject.SetActive(true);
                SetQuestProgress(Quest.Values);
                
                ClaimButton.interactable = true;
                SetButtonBehavior(true);

                break;
            case QuestState.Claimed:
                check.SetActive(true);
                
                SetDisableQuestColor();
                
                progressBarController.gameObject.SetActive(false);
                
                ClaimButton.interactable = false;
                SetButtonBehavior(false);
                
                break;
        }
    }

    private void SetButtonBehavior(bool isActive)
    {
        var buttonBehavior = ClaimButton.GetComponent<ButtonBehavior>();

        if (isActive)
        {
            if (buttonBehavior == null)
            {
                ClaimButton.gameObject.AddComponent<ButtonBehavior>();
            }
        }
        else
        {
            if (buttonBehavior != null)
            {
                Destroy(buttonBehavior);
            }
        }
    }

    public void SetQuestProgress(IEnumerable<RpcAchievementValue> Values)
    {
        var Progress = Values.First();

        print("(float)(Progress?.Value ?? 0) / Progress.Target" + (float)(Progress?.Value ?? 0) / Progress.Target );
        progressBarController.SetProgress((float)(Progress?.Value ?? 0) / Progress.Target);
        progressBarController.labelText = $"{Math.Min(Progress.Value, Progress.Target)}/{Progress.Target}";
    }
    
    private void SetDisableQuestColor(bool isDisabled = true)
    {
        var bgImage = ClaimButton.GetComponent<Image>();
        
        bgImage.color = isDisabled ? new Color32(255,255,255,153): new Color32(255,255,255,255);
        
        rewardBackdrop.SetActive(isDisabled); 
        
        // QuestTileBackground.color = new Color32(255,255,255,153);
        //
        // Check.GetComponent<Image>().color  = new Color32(255,255,255,153);
        // CheckIcon.color  = new Color32(255,255,255,153);
        //
        // CompletedImage.color  = new Color32(34,34,34,161);
    }
}
