using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;


public class ModalTowerReward : MonoBehaviour
{
   public GameObject Reward;
   public Transform RewardListTrans_1, RewardListTrans_2, RewardListTrans_3, RewardListTrans_4, RewardListTrans_5, RewardListTrans_6;
   private Dictionary<string, RpcAchievements> _QuestDict;
   [SerializeField] private TextMeshProUGUI _timeRemain;

   private void Start()
   {
      try
      {
         _QuestDict = Common.gameConfig.GameStorage.QuestDictionary;
         var listAchieTowerReward = _QuestDict[QuestCategories.tower_reward.ToString().ToLower()].Achievements.ToList();
         RenderReward(listAchieTowerReward[0], RewardListTrans_1);
         RenderReward(listAchieTowerReward[1], RewardListTrans_2);
         RenderReward(listAchieTowerReward[2], RewardListTrans_3);
         RenderReward(listAchieTowerReward[3], RewardListTrans_4);
         RenderReward(listAchieTowerReward[4], RewardListTrans_5);
         RenderReward(listAchieTowerReward[5], RewardListTrans_6);
      }
      catch (Exception e)
      {
         Debug.LogError("Have some wrong init data reward tower :" + e.Message);
      }

      StartCoroutine(Common.CoutdownTimeRemainToward(_timeRemain,LanguageKeys.TimeRewardTowardMode.Text() + " ", () => CloseModal()));

   }
   private void OnDestroy()
   {
      StopAllCoroutines();
   }



     public void CloseModal()
   {
      SoundManager.Instance.PlaySfx(SfxClips.Click);
      ModalController.Instance.CloseModal();
   }
   public void RenderReward(RpcAchievement quest, Transform targetInstance)
   {
      if (!quest.Rewards.Any()) return;
      var rewards = JsonConvert.DeserializeObject<List<Reward>>(quest.Rewards);
      rewards.ForEach(rw =>
      {
         Debug.Log("khoa:" + rw.Quantity);
         var rewardObject = Instantiate(Reward, targetInstance);
         rewardObject.SetActive(true);
         var rewardBlock = rewardObject.GetComponent<RewardItem>();
         rewardBlock.SetData(rw);

      });
   }

}
