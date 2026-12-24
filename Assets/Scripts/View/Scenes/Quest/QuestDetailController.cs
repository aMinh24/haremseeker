using System.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;
using HaremSeeker.Contracts;

public class QuestDetailController : MonoBehaviour
{
    public TextMeshProUGUI Name;
    public TextMeshProUGUI Description;

    public GameObject Notify;
    public TextMeshProUGUI NotifyText;

    private Dictionary<string, RpcAchievements> _QuestDict;
    // public GameObject TimeRemainingContainer;
    // public TextMeshProUGUI ResetTime;
    public GameObject Check;
    public ProgressBarController progressBarController;

    public Transform RewardListTrans;
    public GameObject Reward;
    private List<GameObject> QuestRewardBlockList = new List<GameObject>();

    private RpcAchievement _Quest;

    private QuestTileController _QuestTileController;
    public QuestTileController QuestTileController
    {
        get
        {
            return _QuestTileController;
        }

        set
        {
            _QuestTileController = value;
            _Quest = value.Quest;

            RenderUI();

            _QuestTileController.OnQuestStateChange = RenderUI;
        }
    }

    private readonly Throttle _throttle = new Throttle(1);
    
    public Button ClaimBtn;
    public Func<RpcAchievement, Action, Action, Task> OnClaim = null;
    public Func<Task> OnQuestDurationExpired = null;

    public void Awake()
    {
        if (RewardListTrans != null && RewardListTrans.TryGetComponent<ContentSizeFitter>(out var contentSizeFitter))
        {
            contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.MinSize;
        }
        
        if (progressBarController != null) progressBarController.SetFx(false);

        if (ClaimBtn != null)
        {
            ClaimBtn.onClick.AddListener(() =>
            {
                _throttle.Run(() =>
                {
                    if (SoundManager.Instance != null) SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
                    OnClaim?.Invoke(_Quest,OnBeforeClaim,OnAfterClaim);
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
        // SetClaimButtonStyle(true);
    }

    private void SetClaimButtonStyle(bool isActive)
    {
        ClaimBtn.interactable = isActive;
    }
    
    private void RenderUI()
    {
        // Name.text = _Quest.Name;
        // Description.text = _Quest.Description;
        Name.text = Common.GetQuestNameAndDescByLanguage(_Quest).Key;
        Description.text = Common.GetQuestNameAndDescByLanguage(_Quest).Value;
        RenderReward(_Quest, QuestTileController.State == QuestState.Claimed);

        switch (QuestTileController.State)
        {
            case QuestState.Default:
                Check.SetActive(false);

                // Notify.SetActive(false);

                SetQuestProgress(_Quest.Values);

                ClaimBtn.gameObject.SetActive(false);

                break;
            case QuestState.Claimable:
                Check.SetActive(true);

                // Notify.SetActive(true);
                // NotifyText.text = LanguageKeys.QuestRewardsAvailableTitle.Text();

                SetQuestProgress(_Quest.Values);
                
                ClaimBtn.gameObject.SetActive(true);
                break;
            case QuestState.Claimed:
                Check.SetActive(true);

                // Notify.SetActive(true);
                // NotifyText.text = LanguageKeys.QuestNoticeCompleteTitle.Text();
                
                SetQuestProgress(_Quest.Values);
                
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

            var rewardBlock = rewardObject.GetComponent<QuestRewardBlock>();
            if (rewardBlock != null) rewardBlock.SetData(rw, isCompleted, displayName: true, displayAmount: true);

            QuestRewardBlockList.Add(rewardObject);
            
        });
        
        LayoutRebuilder.ForceRebuildLayoutImmediate(RewardListTrans.GetComponent<RectTransform>());
    }
}
