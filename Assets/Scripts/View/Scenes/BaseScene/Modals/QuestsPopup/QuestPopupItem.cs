using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

public class QuestPopupItem : MonoBehaviour
{
    public Button questItem;
    [Header("Resource Reward")]
    public GameObject RewardItemHolder;
    public Image itemImg;
    public TextMeshProUGUI itemCounter;
    [Header("Unit Reward")]
    public GameObject RewardUnitHolder;
    public Image unitImg;
    [Header("TaskPoint Reward")]
    public GameObject RewardTPHolder;
    public TextMeshProUGUI taskPointText;

    [Header("Info")]
    public TextMeshProUGUI title;
    public TextMeshProUGUI subtitle;
    public GameObject ActionBar;
    public Button claimBtn;
    [Header("Progress")]
    public GameObject progressBar;
    public TextMeshProUGUI progressText;
    public RectTransform progressBarRTF;
    [HideInInspector] public RpcAchievement quest;
    [Header("Frame")]
    public Sprite defaultFrame;
    public Sprite selectingFrame;
    public Image frame;
    [Header("Other")]
    public GameObject Loader;
    public Func<RpcAchievement, Task> onClaim = null;
    public bool isFinished = false;
    private bool _withActionBar = false;
    public bool withActionBar
    {
        get => _withActionBar;
        set
        {
            _withActionBar = value;
            frame.sprite = _withActionBar ? selectingFrame : defaultFrame;
            frame.SetNativeSize();
            ActionBar.SetActive(_withActionBar);
        }
    }
    public bool isClaimed = false;
    private Vector2 _progressOriginalSize;

    private void Awake()
    {
        frame = GetComponent<Image>();
        Loader.SetActive(false);
        _progressOriginalSize = progressBarRTF.sizeDelta;
        questItem = GetComponent<Button>();
    }
    public void RenderQuest(RpcAchievement renderingQuest, bool canClaim = false)
    {
        // print("Render quest " + renderingQuest.Name);
        // print("Render quest canClaim " + canClaim);
        // print("Render quest isClaimed " + isClaimed);
        
        quest = renderingQuest;
        RenderInfo();
        // TEMP

        // RenderReward();

        claimBtn.interactable = canClaim;
        // withActionBar = canClaim && !isClaimed;
        //TEMP
        withActionBar = false;
    }
    private void Update()
    {
        questItem.interactable = !isClaimed;
        claimBtn.interactable = !isClaimed;
        // progressBar.SetActive(!isClaimed);
    }
    public void RenderInfo()
    {
        
        // var questParam = JsonConvert.DeserializeObject<QuestParam>(quest.Params);
        // var questDesc = quest.Description.Replace("<var>", questParam.Var.ToString());
        
        //TEMP
        var questDesc = quest.Description;

        subtitle.text = questDesc;
        title.text = quest.Name ?? quest.Id;

        // SetProgressBar();
        progressBar.SetActive(false);
    }

    public void SetProgressBar()
    {        
        // TEMP
        
        // var current = quest.Value;
        // var total = quest.Target;

        // if(total == 0){
        //     progressBar.SetActive(false);
        //     return;
        // } else {
        //     progressBar.SetActive(!isClaimed);
        // }
        //
        // var progress = (float)current / total;
        //
        // if (progress == null || total == 0)
        // {
        //     progressText.text = "0/0";
        //     return;
        // }
        //
        // var percentage = current * 1.0f / total;
        //
        // var currentText = Math.Min(current, total);
        //
        // progressBarRTF.sizeDelta = new Vector2(_progressOriginalSize.x * percentage, _progressOriginalSize.y);
        // progressText.text = $"{currentText}/{total}";
    }

    public async void Claim()
    {
        // Loader.SetActive(true);
        await onClaim?.Invoke(quest);

        // Loader.SetActive(false);
    }
    public void RenderReward()
    {
        // TEMP
        
        // if (!quest.Rewards.Any()) return;
        //
        // var rewards = JsonConvert.DeserializeObject<List<Reward>>(quest.Rewards);
        //
        // var firstReward = rewards.First();
        // // TODO: Show unit reward (if specific)
        //
        // RewardItemHolder.SetActive(firstReward.type != RewardType.Unit);
        // // RewardUnitHolder.SetActive(firstReward.type == RewardType.Unit);
        //
        // RewardItemHolder.SetActive(false);
        // RewardUnitHolder.SetActive(false);
        //
        // var type = GameStorage.GetRewardTypeByResourceId(firstReward.Id);
        //
        // switch (type)
        // {
        //     case RewardType.Unit:
        //         RewardUnitHolder.SetActive(true);
        //
        //         RewardItemHolder.SetActive(false);
        //         RewardTPHolder.SetActive(false);
        //
        //         StartCoroutine(Common.RenderResourceIcon(firstReward.Id, unitImg));
        //         break;
        //     case RewardType.Resource:
        //     case RewardType.Rune:
        //     case RewardType.TaskPoint:
        //         RewardItemHolder.SetActive(true);
        //
        //         RewardUnitHolder.SetActive(false);
        //         RewardTPHolder.SetActive(false);
        //
        //         StartCoroutine(Common.RenderResourceIcon(firstReward.Id, itemImg));
        //         itemCounter.text = firstReward.Quantity.ToString();
        //         break;
        //     // case RewardType.TaskPoint:
        //     //     RewardTPHolder.SetActive(true);
        //
        //     //     RewardItemHolder.SetActive(false);
        //     //     RewardUnitHolder.SetActive(false);
        //
        //     //     taskPointText.text = firstReward.Quantity.ToString();
        //     //     break;
        // }
    }
}