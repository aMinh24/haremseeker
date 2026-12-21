using System.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;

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
        RewardListTrans.TryGetComponent<ContentSizeFitter>(out var contentSizeFitter);
        contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.MinSize;
        
        progressBarController.SetFx(false);

        ClaimBtn.onClick.AddListener(() =>
        {
            _throttle.Run(() =>
            {
                SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
                OnClaim?.Invoke(_Quest,OnBeforeClaim,OnAfterClaim);
            });
        });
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
        var Progress = Values.First();

        progressBarController.SetProgress((float)(Progress?.Value ?? 0) / Progress.Target);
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

        if (!quest.Rewards.Any()) return;

        var rewards = JsonConvert.DeserializeObject<List<Reward>>(quest.Rewards);
        rewards.ForEach(rw =>
        {
            
            var rewardObject = Instantiate(Reward, RewardListTrans);
            rewardObject.SetActive(true);

            var rewardBlock = rewardObject.GetComponent<QuestRewardBlock>();
            rewardBlock.SetData(rw, isCompleted, displayName: true, displayAmount: true);

            QuestRewardBlockList.Add(rewardObject);
            
        });
        
        LayoutRebuilder.ForceRebuildLayoutImmediate(RewardListTrans.GetComponent<RectTransform>());
    }
}
