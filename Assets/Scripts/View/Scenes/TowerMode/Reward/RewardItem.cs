using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class RewardItem : MonoBehaviour
{
    public Image Icon;
    public TMP_Text Amount;
    public void SetData(Reward reward)
    {
        StartCoroutine(RenderRewardIcon(reward.Id));
        if ( Amount != null)
        {
            Amount.text = reward.Quantity.ToString(); 
        }
    }
    private IEnumerator RenderRewardIcon(string rewardId)
    {
        Icon.color = new Color(Icon.color.r,Icon.color.g,Icon.color.b,0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, Icon));
         
        Icon.color = new Color(Icon.color.r,Icon.color.g,Icon.color.b,1f);
    }
}
