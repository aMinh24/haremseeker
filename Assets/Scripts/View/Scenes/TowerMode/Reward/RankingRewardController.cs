using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using HaremSeeker.Contracts;

public class RankingRewardController : MonoBehaviour
{
    public GameObject Reward;
    public Transform RewardListTrans;
    public TMP_Text textRank;
    private RpcAchievement questRanking;
    public void SetData(RpcAchievement quest, int rank)
    {
        questRanking=quest;
        textRank.text = "Rank " + CaseRank(rank);
        RenderReward(quest, RewardListTrans);
    }
    /*
     * 1
     * 2
     * 3-5
     * 6-10
     * 11-20
     * 21-50
     */
    private string CaseRank(int rank)
    {
        switch (rank)
        {
            case 0:
                return "1";
                break;
            case 1:
                return "2";
                break;
            case 2:
                return "3-5";
                break;
            case 3:
                return "6-10";
                break;
            case 4:
                return "11-20";
                break;
            case 5:
                return "21-50";
                break;
            default:
                return "0";
                break;
        }

        return "0";
    }
    private void  RenderReward(RpcAchievement quest, Transform targetInstance)
    {
        if (!quest.Rewards.Any()) return;
        var rewards = JsonConvert.DeserializeObject<List<Reward>>(quest.Rewards);
        rewards.ForEach(rw =>
        {
            var rewardObject = Instantiate(Reward, targetInstance);
            rewardObject.SetActive(true);
            var rewardBlock = rewardObject.GetComponent<RewardItem>();
            rewardBlock.SetData(rw);

        });
    }

    public async void ClaimReward()
    {
        try
        {
            Debug.Log("Claim success tower reward");
            SoundManager.Instance.PlaySfx(SfxClips.ClaimReward);
            var claimQuestRes = await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, questRanking?.Id);
            ModalController.Instance.CloseModal();
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
            
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
        }
        
    }
}
