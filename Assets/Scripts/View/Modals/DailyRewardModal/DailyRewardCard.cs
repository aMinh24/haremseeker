using System;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DailyRewardCard : MonoBehaviour
{
    // public TextMeshProUGUI cardName;
    // public TextMeshProUGUI cardQuantity;
    // public GameObject cardImageObj;
    //
    // public GameObject spinner;
    //
    // [Header("Main Frame")]
    // public GameObject mainFrame;
    // public Sprite disabledMainFrame;
    // public Sprite defaultMainFrame;
    // public Sprite activeMainFrame;
    //
    // [Header("Button")]
    // public GameObject Button;
    // public GameObject checkIcon;
    // private Quest _rewardCardData;
    // public Action onCardClick = null;
    //
    // public GameObject DailyRewardModal;
    //
    // [Button]
    // private void CallCardReward() {
    //     ShowRewards(new Dictionary<RewardType, List<string>> {
    //         // {RewardType.Unit, "U-11"},
    //         {RewardType.Rune, new List<string> {$"{Common.gameConfig.GameStorage.clientId}|UC-01|HC-02"}}
    //     });
    // }
    //
    // private void ShowRewards(Dictionary<RewardType, List<string>> showableRewards) {
    //     Logger.Info("Show claimed");
    //     ModalController.Instance.ShowRewards(showableRewards, onComplete:() => {
    //         // Clean up
    //         gameObject.SetActive(true);
    //     });
    //     gameObject.SetActive(false);
    // }
    //
    // public void RenderRewardCard(Quest rewardCard, int cardIndex, RewardStateType cardState)
    // {        
    //     if (rewardCard != null)
    //     {
    //         _rewardCardData = rewardCard;
    //     }
    //     else return;
    //     
    //     this.cardName.text = "Day" + " " + (cardIndex + 1);
    //     this.cardQuantity.text = _rewardCardData.rewards[0].Quantity.ToString();
    //
    //     var cardImage = cardImageObj.GetComponent<Image>();
    //     StartCoroutine(Common.RenderResourceIcon(_rewardCardData.rewards[0].Id, cardImage));
    //     
    //     SetRewardCardState(cardState);
    // }
    //
    // public void SetRewardCardState(RewardStateType state = RewardStateType.Default)
    // {
    //     var mainImage = mainFrame.GetComponent<Image>();
    //     var btnText = Button.transform.Find("text").GetComponent<TextMeshProUGUI>();
    //     var cardBtn = GetComponent<Button>();
    //     var btnBehavior = GetComponent<ButtonBehavior>();
    //     var cardImage = cardImageObj.GetComponent<Image>();
    //     
    //     switch (state)
    //     {
    //         case RewardStateType.Disable:
    //             mainImage.sprite = disabledMainFrame;
    //             
    //             cardBtn.interactable = false;
    //             btnBehavior.enabled = false;
    //
    //             cardQuantity.faceColor = new Color32(cardQuantity.faceColor.r,cardQuantity.faceColor.g,cardQuantity.faceColor.b,90);
    //             cardImage.color = new Color(cardImage.color.r,cardImage.color.g,cardImage.color.b,0.3f);
    //                 
    //             btnText.text = "Claimed";
    //             btnText.color = new Color32(111, 109, 103,255);
    //             checkIcon.SetActive(true);
    //             
    //             break;
    //         case RewardStateType.Default :
    //             mainImage.sprite = defaultMainFrame;
    //             
    //             cardBtn.interactable = false;
    //             btnBehavior.enabled = false;
    //             
    //             btnText.color = new Color32(241, 219, 169,255);
    //             
    //             break;
    //         case RewardStateType.Active:
    //             mainImage.sprite = activeMainFrame;
    //             
    //             cardBtn.interactable = true;
    //             btnBehavior.enabled = true;
    //             
    //             btnText.color = new Color32(65, 17, 1,255);
    //
    //             break;
    //     }
    // }
    //
    // public async void ClaimReward()
    // {
    //     var cardBtn = this.gameObject.GetComponent<Button>();
    //     var btnBehavior = this.gameObject.GetComponent<ButtonBehavior>();
    //     
    //     cardBtn.interactable = false;
    //     btnBehavior.enabled = false;
    //     
    //     try
    //     {
    //         spinner.SetActive(true);
    //         var claimRes = await ServerController.Instance.RpcClient.ClaimDailyReward(Common.gameConfig.Session);
    //         if (!claimRes) return;
    //         
    //         var claimedDR = await ServerController.Instance.RpcClient.ListDailyReward(Common.gameConfig.Session);
    //         var latestClaimedDRToDate = claimedDR.ToList().Last().Day;
    //         
    //         Common.gameConfig.latestDailyRewardList.Add(latestClaimedDRToDate ?? DateTime.Now.ToString("yyyyMMdd"));
    //         
    //         Common.gameConfig.IsClaimCurrentDailyReward = "true";
    //         
    //         // Finish quest and add reward to user wallet
    //         string itemImagePath = null;
    //         
    //         var type = GameStorage.GetRewardTypeByResourceId(_rewardCardData.rewards[0].Id);
    //         print("type"+type);
    //         switch (type)
    //         {
    //             case RewardType.Resource:
    //                 // Common.gameConfig.GameStorage.SetResource(_rewardCardData.rewards[0].id,
    //                 //     prev => prev + _rewardCardData.rewards[0].quantity);
    //                 Common.gameConfig.GameStorage.EarnResource(
    //                     _rewardCardData.rewards[0].Id, 
    //                     _rewardCardData.rewards[0].Quantity);
    //                 itemImagePath = $"resourceIcons/{_rewardCardData.rewards[0].Id}.png";
    //                 
    //                 break;
    //             case RewardType.Building:
    //                 break;
    //             case RewardType.Unit:
    //                 break;
    //             case RewardType.Rune:
    //                 var cardId = GameStorage.UnlockRandomCard();
    //                 var showableRewards = new Dictionary<RewardType, List<string>>
    //                 {
    //                     // {RewardType.Unit, "U-11"},
    //                     { RewardType.Rune, new List<string> {cardId} }
    //                 };
    //                 
    //                 ModalController.Instance.ShowRewards(showableRewards, onComplete: () => {
    //                     // Clean up
    //                     // DailyRewardModal.SetActive(true);
    //                 });
    //                 DailyRewardModal.SetActive(false);
    //
    //                 break;
    //             default: 
    //                 return;
    //         }
    //         
    //         
    //         await GameStorage.Save();
    //         
    //         // Set state on claim success
    //         SetRewardCardState(RewardStateType.Disable);
    //         DisplayResourceMgr.Reload();
    //         onCardClick?.Invoke();
    //
    //         Tracker.Instance.TrackActionEvent("Claim Daily Reward", new Dictionary<string, object>()
    //         {
    //             {"rewards", _rewardCardData.rewards },
    //             {"claimAt", DateTime.Now}
    //         });
    //         
    //         // Alert claimed message
    //         if (type.ToString() != "Rune")
    //         {
    //             var resource = Common.gameConfig.Resources.Where(r => r.id == _rewardCardData.rewards[0].Id).First();
    //             ModalController.Instance.ShowAlert(
    //                 "You Got",
    //                 $"<color=#f1dba9>{_rewardCardData.rewards[0].Quantity}</color>" +" "+ resource.name,
    //                 okText: "OK",
    //                 imagePath: itemImagePath
    //             ); 
    //         }
    //     }
    //     catch (Exception e)
    //     {
    //         Logger.Exception(e);
    //         ModalController.Instance.ShowAlert("Error","Server error. Try again later !");
    //         cardBtn.interactable = true;
    //     }
    //     finally
    //     {
    //         spinner.SetActive(false);
    //     }
    // }
}

