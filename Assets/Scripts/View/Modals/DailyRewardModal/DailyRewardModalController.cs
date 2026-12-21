using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

public class DailyRewardModalController : MonoBehaviour
{
    // private List<Quest> _dailyQuests;
    // public GameObject rewardCard;
    // public TextMeshProUGUI textRegisteredCount;
    //
    // public GameObject loader;
    //
    // private int _claimedDays = 0;
    // // Start is called before the first frame update
    // private void Awake()
    // {
    //     loader.SetActive(false);
    // }
    //
    // private void Start()
    // {
    //     InitData();
    //     RenderRewardItems();
    // }
    //
    // // Update is called once per frame
    // private void Update()
    // {
    //
    // }
    // private async void InitData()
    // {
    //     var quests = Common.questData.quests.Where(quest => quest.type == QuestType.DailyLogin).ToList();
    //     if (quests == null) return;
    //
    //     _dailyQuests = quests;
    //
    // }
    //
    // public void RenderRegistedDateCount()
    // {
    //     var totalDate = _dailyQuests.Count;
    //     
    //     if (_claimedDays > Common.gameConfig.maximumDailyRewards)
    //     {
    //         _claimedDays = Common.gameConfig.maximumDailyRewards;
    //     }
    //     
    //     textRegisteredCount.text = _claimedDays + " " + "/" + " " + totalDate;
    // }
    //
    // public async void OnClaimSuccess()
    // {
    //     _claimedDays += 1;
    //     RenderRegistedDateCount();
    //
    //     // await Task.Delay(1000);
    //     Exit();
    // }
    //
    // private async Task RenderRewardItems()
    // {
    //     loader.SetActive(true);
    //     var claimedRewards = await ServerController.Instance.Rpc.ListDailyReward(Common.gameConfig.Session);
    //
    //     loader.SetActive(false);
    //     
    //     var claimedRewardList = claimedRewards != null ? claimedRewards.ToList() : new List<RpcDailyReward>();
    //     // var claimedRewardList =  new List<RpcDailyReward>();
    //     _claimedDays = claimedRewardList.Count();
    //
    //     Transform rewardCardListTrans = GameObject.Find("RewardList").GetComponent<Transform>();
    //
    //     for (int i = 0; i < _dailyQuests.Count; i++)
    //     {
    //         GameObject dailyRewardItem = Instantiate(rewardCard, rewardCardListTrans);
    //         dailyRewardItem.SetActive(true);
    //
    //         var daiyRewardCard = dailyRewardItem.GetComponent<DailyRewardCard>();
    //
    //         var cardState = GetRewardCardState( i, claimedRewardList);
    //         daiyRewardCard.RenderRewardCard(_dailyQuests[i], i, cardState);
    //         daiyRewardCard.onCardClick = OnClaimSuccess;
    //
    //     }
    //
    //     RenderRegistedDateCount();
    // }
    //
    // private RewardStateType GetRewardCardState(int cardIndex, List<RpcDailyReward> claimedRewardList)
    // {
    //     var state = RewardStateType.Default;
    //     var now = Int32.Parse(DateTime.Now.ToString("yyyyMMdd"));
    //     var latestClaimedDate = claimedRewardList.Count() == 0 ? 0 : Int32.Parse(claimedRewardList[claimedRewardList.Count() - 1].Day);
    //
    //     if (latestClaimedDate == 0 && cardIndex == 0)
    //     {
    //         state = RewardStateType.Active;
    //     }
    //     else if (latestClaimedDate != 0)
    //     {
    //         if (cardIndex < claimedRewardList.Count())
    //         {
    //             state = RewardStateType.Disable;
    //         }
    //         else if (now > latestClaimedDate && cardIndex == claimedRewardList.Count())
    //         {
    //             state = RewardStateType.Active;
    //         }
    //     }
    //
    //     return state;
    // }
    //
    // public void Exit()
    // {
    //     ModalController.Instance.CloseModal();
    // }
}
