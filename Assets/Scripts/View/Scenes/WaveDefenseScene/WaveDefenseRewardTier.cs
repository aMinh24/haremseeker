using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;

public class WaveDefenseRewardTier : MonoBehaviour
{
    public GameObject LockIcon;
    public GameObject CompletedIcon;

    public Transform parentTrans;
    public WaveDefenseRewardTierBlock rewardTierBlock;
    
    public GameObject popUpRewardPrefabs=null;

    public int index;
    
    public WaveDefenseReward waveDefenseReward;

    public void SetData(RpcAchievement quest)
    {
        rewardTierBlock.index = index;
        rewardTierBlock.waveDefenseReward = waveDefenseReward;
        rewardTierBlock.SetData(quest);
        
        SetLockIcon();
    }
    
    private void SetLockIcon()
    {
        var currentRewardIndex = waveDefenseReward.GetCurrentRewardIndex();
        var currentLevel = index;
        
        if (currentLevel < currentRewardIndex)
        {
            LockIcon.gameObject.SetActive(false);
            CompletedIcon.gameObject.SetActive(true);
        }
        else
        {
            LockIcon.gameObject.SetActive(true);
            CompletedIcon.gameObject.SetActive(false);
        }
    }
}
