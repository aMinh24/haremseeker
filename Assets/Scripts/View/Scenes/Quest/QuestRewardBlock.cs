using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestRewardBlock : MonoBehaviour
{
    public Image Icon;
    public TextMeshProUGUI Name = null;
    public TextMeshProUGUI Amount = null;

    public GameObject DisabledMask = null;
    public GameObject Check;
    
    public void SetData(Reward reward, bool isCompleted = false, bool displayName = false, bool displayAmount = false)
    {
        if (DisabledMask != null)
        {
            DisabledMask.SetActive(isCompleted);
        }
        Check.SetActive(isCompleted);
        
        StartCoroutine(RenderRewardIcon(reward.Id));
        
        if (displayName && Name != null)
        {
            Name.text = Common.GetResourceName(reward.Id) ?? reward.Id;
            
            // Custom Style
            if (reward.Id == "xp")
            {
                Name.fontStyle = FontStyles.UpperCase;
            }
        }
      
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
