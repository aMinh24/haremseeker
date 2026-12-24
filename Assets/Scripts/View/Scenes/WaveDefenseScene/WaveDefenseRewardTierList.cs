using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class WaveDefenseRewardTierList : MonoBehaviour
{
    private List<RpcAchievement> _quests;
    public List<RpcAchievement> Quests
    {
        get
        {
            return _quests;
        }

        set
        {
            _quests = value;
            Reload();
        }
    }

    public Transform ListTrans;
    public GameObject WaveDefenseRewardTierPrefab;

    public ProgressBarController progressBarController;

    public Dictionary<string, WaveDefenseRewardTier> RewardTierList = new Dictionary<string, WaveDefenseRewardTier>();

    public ContentFitterRefresh ContentFitterRefresh;
    
    public Slider ScrollViewSlider;

    public WaveDefenseRewardTierBlock NeedReloadedItem = null;

    private bool _progressBarInitSetup = false;

    private bool _init;

    private int _currentLevel;

    public WaveDefenseReward waveDefenseReward;

    private void Awake()
    {
        progressBarController.SetFx(false);
    }

    public void Reload(bool refresh = false, bool init = false)
    {
        RefreshUI(refresh, init);
    }

    private void RefreshUI(bool refresh, bool init)
    {
        if (Quests is null) return;
        _init = init;
        Logger.Info("Quests get ", JsonConvert.SerializeObject(Quests));
        
        if (_init)
        {
            RenderRewardBlocks(Quests);
        }
        else
        if (NeedReloadedItem != null && RewardTierList?.Count > 0)
        {
            RenderRewardBlock(Quests);
        }
        else
        {
            RenderRewardBlocks(Quests);
        }
    }

    private void RenderRewardBlocks(List<RpcAchievement> questList)
    {
        for (var i = 0; i < questList.Count; i++)
        {
            var quest = questList[i];
            
            if (RewardTierList.TryGetValue(i.ToString(), out var existed))
            {
                existed.SetData(quest);
            }
            else
            {
                var rewardTier = Instantiate(WaveDefenseRewardTierPrefab, ListTrans).GetComponent<WaveDefenseRewardTier>();
                
                rewardTier.index = i;
                rewardTier.waveDefenseReward = waveDefenseReward;
                rewardTier.SetData(quest);

                RewardTierList.Add(i.ToString(),rewardTier);
                
                // if (i == 0)
                // {
                //     waveDefenseReward.selectedReward = rewardTier.rewardTierBlock;
                // }
            }
        }

        ContentFitterRefresh.RefreshContentFitters();

        _init = false;
        SetProgressBar();
    }

    private void RenderRewardBlock(List<RpcAchievement> questList)
    {
        var newData = questList.Find((quest) => quest.Id == NeedReloadedItem.Quest.Id);
        if (newData != null)
        {
            if (RewardTierList.TryGetValue(NeedReloadedItem.index.ToString(), out var existed))
            {
                existed.SetData(newData);
            }
        }

        NeedReloadedItem = null;
        SetProgressBar();
    }

    private void SetProgressBar()
    {
        if (!_progressBarInitSetup)
        {
            progressBarController.gameObject.SetActive(true);
            SetProgressbarWidth(gameObject.GetComponent<RectTransform>().sizeDelta.x);
            // ScrollViewSlider.value = 0;
        }

        SetProgress();
    }

    private void SetProgressbarWidth(float width)
    {
        var progressbarTransform = progressBarController.gameObject.gameObject.GetComponent<RectTransform>();
        var widthWithOffset = width + 20.0f;

        progressbarTransform.offsetMax = new Vector2(widthWithOffset, progressbarTransform.offsetMax.y);

        _progressBarInitSetup = true;
    }

    public void SetProgress()
    {
        if (progressBarController == null || Quests == null || Quests.Count == 0)
        {
            progressBarController?.SetProgress(0f);
            return;
        }
        float current = Math.Max(0, (waveDefenseReward != null ? waveDefenseReward.GetCurrentRewardIndex() : 0) - 1 / 2.3f);
        float total = Quests.Count;
        
        progressBarController.SetProgress((float)current / total);
    }
}
