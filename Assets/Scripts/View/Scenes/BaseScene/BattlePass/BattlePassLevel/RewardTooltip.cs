using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class RewardTooltip : MonoBehaviour
{
    public Image rewardImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subtitleText;

    private IEnumerator RenderRewardIcon(string rewardId)
    {
        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, rewardImage));

        rewardImage.color = new Color(rewardImage.color.r, rewardImage.color.g, rewardImage.color.b, 1f);
    }
    
    // public void SetData(BattlePassLevel battlePassLevel, RpcAchievement rpcAchievement, BattlePass battlePass )
    // {
    //     
    //     if (!rpcAchievement.Rewards.Any()) return;
    //     var rewards = JsonConvert.DeserializeObject<List<Reward>>(rpcAchievement.Rewards);
    //     var reward = rewards.First();
    //     
    //     titleText.text = GetResourceName(reward.Id);
    //     StartCoroutine(RenderRewardIcon(reward.Id));
    //     
    //     var property = JsonConvert.DeserializeObject<BattlePassLevelProperties>(rpcAchievement.Properties);
    //     
    //     if (BattlePassController.CheckHasPurchasePremium(battlePass)  == false && property.IsPremium )
    //     {
    //         subtitleText.text = LanguageKeys.BattlepassPremiumPassNeedBattlePass.Text();
    //     }
    //     else
    //     {
    //         subtitleText.text = battlePassLevel.Level;
    //
    //     }
    // }
    
    public void SetData(string title, string subtitle,string resourceId)
    {
        StartCoroutine(RenderRewardIcon(resourceId));
        titleText.text = title;
        subtitleText.text = subtitle;
    }
   
}
