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

public class BattlePassLevelGroupController : MonoBehaviour
{
    public BattlePass BattlePass;
    public BattlePassLevel Level;

    public TextMeshProUGUI name;

    public GameObject LockIcon;
    public GameObject CompletedIcon;

    public Transform parentTrans;
    public BattlePassLevelBlock battlePassLevelBlockFree;
    public BattlePassLevelBlock battlePassLevelBlockPremium;

    public BattlePassController BattlePassController;

    public Transform parentPopUpRewardPremiumTrans;
    public Transform parentPopUpRewardNotPreTrans;
   
   // public GameObject popUpRewardPrefabs;
    
    public void SetData(BattlePassLevel battlePassLevel)
    {
        Logger.Info("battlePassRewardLevel", JsonConvert.SerializeObject(battlePassLevel));
        
        Level = battlePassLevel;

        name.text = battlePassLevel.Level;

        battlePassLevel.Achievements.ToList().ForEach((bpTier) =>
        {
            var property = JsonConvert.DeserializeObject<BattlePassLevelProperties>(bpTier.Properties);
            if (property.IsPremium)
            {
                battlePassLevelBlockPremium.BattlePassController = BattlePassController;
                battlePassLevelBlockPremium.SetData(bpTier);
             
                battlePassLevelBlockPremium.BattlePassLevel = battlePassLevel;
                battlePassLevelBlockPremium.battlePass = BattlePass;
            }
            else
            {
                battlePassLevelBlockFree.BattlePassController = BattlePassController;
                battlePassLevelBlockFree.SetData(bpTier);

                battlePassLevelBlockFree.BattlePassLevel = battlePassLevel;
                battlePassLevelBlockFree.battlePass = BattlePass;
            }
        });

        SetLockIcon();
    }
    
    public void UpdateLevelBlockData(RpcAchievement battlePassData)
    {
        var property = JsonConvert.DeserializeObject<BattlePassLevelProperties>(battlePassData.Properties);
        if (property.IsPremium)
        {
            battlePassLevelBlockPremium.BattlePassController = BattlePassController;
            battlePassLevelBlockPremium.SetData(battlePassData);
        }
        else
        {
            battlePassLevelBlockFree.BattlePassController = BattlePassController;
            battlePassLevelBlockFree.SetData(battlePassData);
        }
    }

    private void SetLockIcon()
    {
        var currentLevel = BattlePass.Level;
        if (currentLevel >= Int32.Parse(Level.Level))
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
