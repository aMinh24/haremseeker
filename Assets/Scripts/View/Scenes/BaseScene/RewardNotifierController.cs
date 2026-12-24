using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class RewardNotifierController : MonoBehaviour
{
    public enum GameModeRewardType
    {
        all,
        tower_reward = QuestCategories.tower_reward,
        wave_defense = QuestCategories.wave_defense
    }

    public Action onClick;

    public RewardNotifier rewardNotifier;
    
    
    // Start is called before the first frame update
    void Awake()
    {
    }

    void Start()
    {
        if (rewardNotifier != null && rewardNotifier.button != null)
        {
            rewardNotifier.button.onClick.AddListener(() =>
            {
                onClick?.Invoke();
            });
        }
    }

    public async Task ToggleButton(GameModeRewardType type)
    {
        var rs = await CheckHasReward(type);
        SetActive(rs);
    }

    private async Task<bool> CheckHasReward(GameModeRewardType type)
    {
        bool hasReward = false;
        try
        {
            switch (type)
            {
                case GameModeRewardType.tower_reward:
                case GameModeRewardType.wave_defense:
                    hasReward = await CheckAchievementHasRewardByCategory(type);
                    break;
                case GameModeRewardType.all:
                    hasReward = await CheckHasReward(GameModeRewardType.tower_reward)
                        || await CheckHasReward(GameModeRewardType.wave_defense);
                        
                    break;
                default: break;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return hasReward;
    }

    private async Task<bool> CheckAchievementHasRewardByCategory(GameModeRewardType category)
    {
        var hasReward = false;
        
        var rs = await ServerController.Instance.RpcClient.ListAchievement(
            Common.gameConfig.Session,
            category: category.ToString()
        );
        
        var achievements = rs?.FirstOrDefault().Value?.Achievements;
        if (achievements == null) return false;

        foreach (var achievement in achievements)
        {
            if (QuestManager.CheckCanClaim(achievement) && !QuestManager.CheckIsClaimed(achievement))
            {
                hasReward = true;
                break;
            }
        }

        return hasReward;
    }
    
    public void SetActive(bool isActive)
    {
        if (rewardNotifier != null && rewardNotifier.icon != null)
        {
            rewardNotifier.icon.gameObject.SetActive(isActive);
        }
    }
}
