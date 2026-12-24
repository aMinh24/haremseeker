using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BattlePassController : MonoBehaviour
{
    [Button]
    private void TestAction()
    {
        // battlePassLevelListController.Test();

        // Init();
    }
    
    [Header("Controller")]
    public BattlePassLevelListController battlePassLevelListController;
    public HeaderController TabController;
    [Header("UI")] public TextMeshProUGUI Name;
    public Image Background;
    public TextMeshProUGUI Duration;

    public TextMeshProUGUI Level;
    public TextMeshProUGUI BattlePassPoint;

    [Header("PremiumPurchaseBtn")] public Button PremiumPurchaseBtn;
    public Image ResourceImage;
    public TextMeshProUGUI ResourceQuantity;
    public GameObject DefaultTitle;
    public GameObject PurchasedTitle;

    public Button LevelPurchaseBtn;

    public GameObject UpgradeLevelModal;
    public BattlePassPremiumPurchase BattlePassPremiumPurchase;

    public BattlePass BattlePass;

    public static readonly string BattlePassResourceId = "R-41";
    public static readonly int BattlePassMaxXPPerLevel = 1000;
    
    [Header("Variables")]
    public bool isInit = true;
    
    [Header("TabController")]
    public HeaderController tabController;

    [Header("Refesh Size UI")] public ContentFitterRefresh contentTextDuration;
    private async void Awake()
    {
        LevelPurchaseBtn.onClick.AddListener(OpenBoostLevelModal);

        tabController.OnTabSelect = RefreshTabBattlePass;
        
        var lastDateOfWeek = Common.GetLastDayOfWeek(Common.gameConfig.ServerTime);
        SetRemainingTime(lastDateOfWeek);
    }

   
    private async void Start(){
        if (isInit)
        {
            await GetBattlePassInfo();
            await battlePassLevelListController.Reload(init: true);
        }
        isInit = false;
        SetBattlePassTabStatus();
        contentTextDuration.RefreshContentFitters();
    }
    
    public  async void RefreshTabBattlePass(int tabIndex )
    {
        if (!isInit && tabIndex == 0)
        {
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
            await Reload();
        }
        else
        {
            return;
        }
    }
    
    private void RenderBattlePassInfo()
    {
        //Name.text = BattlePass.Name;
        
        if (null != null)
        {
            // SetRemainingTime();
        }
    }

    private void RenderBattlePassLevel()
    {
        Level.text = BattlePass.Level.ToString();

        var bpResourceQuantity = GetBattlePassXPQuantity();
        BattlePassPoint.text = $"{bpResourceQuantity}/{BattlePassMaxXPPerLevel}";
    }

    private void RenderBattlePassPurchaseButton()
    {
        if (CheckHasPurchasePremium(BattlePass))
        {
            PurchasedTitle.SetActive(true);

            DefaultTitle.SetActive(false);

            PremiumPurchaseBtn.interactable = false;
        }
        else
        {
            var properties = JsonConvert.DeserializeObject<BattlePassProperties>(BattlePass.Properties);
            var premiumUnlockOption = properties.UnlockPremium.ToList().First();
            
            ResourceQuantity.text = premiumUnlockOption.Quantity.ToString();
            ResourceQuantity.text = premiumUnlockOption.Quantity.ToString();

            StartCoroutine(RenderRewardIcon(premiumUnlockOption.Id, ResourceImage));

            PremiumPurchaseBtn.onClick.AddListener(OpenPremiumPassPurchase);
        }
    }

    // BattlePass XP function
    public static int GetBattlePassXPQuantity()
    {
        var bpResource =
            Common.gameConfig.GameStorage.Resources.Values.FirstOrDefault(x => x.ResourceId == BattlePassResourceId);

        return bpResource?.Count ?? 0;
    }
    // END BattlePass XP function

    public async Task GetBattlePassInfo(bool refresh = false)
    {
        if (refresh)
        {
            await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.BattlePassInfo });
        }
        
        // var battlePassList = await FetchBattlePasses();
        BattlePass = GameStorage.GetCurrentBattlePass(Common.gameConfig.GameStorage.BattlePassInfo);
        
        Logger.Info("BattlePass", JsonConvert.SerializeObject(BattlePass));
        
        if (BattlePass != null)
        {
            RenderBattlePassInfo();
            RenderBattlePassLevel();
            RenderBattlePassPurchaseButton();
            SetPurchaseLevelButtonState();

            battlePassLevelListController.BattlePass = BattlePass;
        }
    }

    private void SetPurchaseLevelButtonState(){
        var properties = JsonConvert.DeserializeObject<BattlePassProperties>(BattlePass.Properties);
        if(BattlePass.Level < properties.MaxLevel) return;

        LevelPurchaseBtn.interactable = false;
    }

    public async Task ReloadQuest(bool refresh = false, string category = null, string id = null)
    {
        var startTime = DateTime.Now;
        if (refresh)
        {
            if (id != null)
            {
                await GameStorage.ReloadQuestById(id);
            }

            if (category != null)
            {
                await GameStorage.ReloadQuestCategory(category);
            }

            if (id == null && category == null)
            {
                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>(){ResourceCategories.Quest});
            }
            SetBattlePassTabStatus();
        }
        
        Logger.Info("BP time GetQuests", DateTime.Now.Subtract(startTime).TotalSeconds.ToString());

    }
    
    public async Task Reload()
    {
        await GetBattlePassInfo(true);
        SetBattlePassTabStatus();
        await battlePassLevelListController.Reload(true);
    }

    public async Task Reset()
    {
        await GetBattlePassInfo(true);
        await battlePassLevelListController.Reload(true, true);
    }

    public async Task ClaimQuest(RpcAchievement quest, Func<Task> OnClaimSuccess = null,Func<Task> OnClaimFailed = null)
    {
        try
        {
            var claimQuestRes =
                await ServerController.Instance.RpcClient.ClaimAchievement(Common.gameConfig.Session, quest?.Id);
            print("claimed " + JsonConvert.SerializeObject(claimQuestRes.ToList()));
            await OnClaimSuccess?.Invoke();

            // Display REWARDS
            // var rewardList = claimQuestRes.ToList();
            //
            // Logger.Info("claimRsList", JsonConvert.SerializeObject(rewardList));
            //
            // List<ObtainableItem> obtainableItemList = new List<ObtainableItem>();
            //
            // foreach (var reward in rewardList)
            // {
            //     var rewardType = GameStorage.GetRewardTypeByResourceId(reward.ResourceId);
            //     print("rewardType " + rewardType);
            //     switch (rewardType)
            //     {
            //         case RewardType.Resource:
            //         case RewardType.Rune:
            //         case RewardType.Unit:
            //             var obtainableItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(obtainableItem);
            //             break;
            //         case RewardType.TaskPoint:
            //             // await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
            //
            //             var PointItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(PointItem);
            //             break;
            //         case RewardType.XP:
            //             // to do: API add custom XP
            //             await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
            //
            //             var XpItem = new ObtainableItem()
            //             {
            //                 id = reward.ResourceId,
            //                 quantity = reward.Count
            //             };
            //
            //             obtainableItemList.Add(XpItem);
            //             break;
            //     }
            // }
            //
            // if (obtainableItemList.Any())
            // {
            //     var itemsOrItem = (obtainableItemList.Count() > 1 ? "items" : "item");
            //     var title = LanguageKeys.CommonObtainNew.Text().Replace("[ITEMS]", itemsOrItem);
            //
            //     ModalController.Instance.ShowObtainableItems(
            //         obtainableItemList,
            //         ObtainableItemType.Resource,
            //         title
            //     );
            // }

            // END Display REWARDS
        }
        catch (Exception e)
        {
            Logger.Info($"Exception: claim battle pass level quest ID {quest.Id} ");
            Logger.Exception(e);
            await OnClaimFailed?.Invoke();
        }
        finally
        {
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
            await Reload();
        }
    }

    private void OpenPremiumPassPurchase()
    {
        BattlePassPremiumPurchase.gameObject.SetActive(true);

        BattlePassPremiumPurchase.RenderComponents(BattlePass);
        BattlePassPremiumPurchase.OnPurchaseSuccessDelegate = Reset;
    }

    private void OpenBoostLevelModal()
    {
        ModalController.Instance.OpenModal(
            UpgradeLevelModal,
            onModalSpawned: modal =>
            {
                var controller = modal.GetComponent<BattlePassUpgradeLevel>();
                controller.BattlePassController = this;
            },
            backdropType:ModalBackdropType.DarkOverlay
        );
    }

    // public void OpenLevelModal()
    // {
    //     var controller = UpgradeLevelModal.GetComponent<BattlePassUpgradeLevel>();
    //     controller.BattlePassController = this;
    //     UpgradeLevelModal.SetActive(true);
    //
    // }
    
    public void CloseLevelModal()
    {
        UpgradeLevelModal.SetActive(false);
    }
    // Premium Status
    public static bool CheckHasPurchasePremium(BattlePass battlePass)
    {
        var defaultDate = new DateTime().Date;
        var premiumPurchaseDate = DateTime.Parse(battlePass.PremiumTime).Date;

        return premiumPurchaseDate != defaultDate;
    }

    private IEnumerator RenderRewardIcon(string rewardId, Image image)
    {
        image.color = new Color(image.color.r, image.color.g, image.color.b, 0f);
        yield return StartCoroutine(Common.RenderResourceIcon(rewardId, image));

        image.color = new Color(image.color.r, image.color.g, image.color.b, 1f);
    }
    public void BackToBaseScene()
    {
        Common.LoadScene(GameScenes.BaseScene);
    }
    public void Close()
    {
        ModalController.Instance.CloseModal(gameObject);
        GameStorage.ReloadQuestNotify();
        if (BattlePassPremiumPurchase.gameObject.activeSelf)
        {
            BattlePassPremiumPurchase.Close();
        }
    }
    
    public void SetRemainingTime( DateTime endTime, Func<Task> OnTimeout = null)
    {
        SetTimer(endTime, OnTimeout);
        
        Duration.gameObject.SetActive(true);
    }
    
    public void SetTimer(DateTime resetDate, Func<Task> OnTimeout = null)
    {
        // var REMAINING_TIME_THRESHOLD = 5 * 60; // 5 minutes

        // if (currentTimeToSec < REMAINING_TIME_THRESHOLD)
        // {
        //     StartCoroutine(IE_SetTimer((float)currentTimeToSec));
        // }
        // else
        // {
        //     var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec), TimeFormat.Text);
        //     ResetTime.text = remainingTimeText;
        // }

        StartCoroutine(IE_SetTimer(resetDate, OnTimeout));
    }

    private IEnumerator IE_SetTimer(DateTime resetDate, Func<Task> OnTimeout = null)
    {
        var timespan = (double)1.0f;

        while (timespan > 0.0f)
        {
            var currentTimeToSec = resetDate.Subtract(Common.gameConfig.ServerTime).TotalSeconds;
            timespan = currentTimeToSec;

            var ENABLE_SECOND_TIMESPAN_THRESHOLD = 1f * 60 * 60;
            var displaySecond = timespan < ENABLE_SECOND_TIMESPAN_THRESHOLD ? true : false;

            var remainingTimeText = BuildingController.Instance.GetTotalRemainingTime(Mathf.FloorToInt((float)currentTimeToSec), TimeDisplayFormat.Text, displaySecond);
            Duration.text = remainingTimeText;

            yield return new WaitForSeconds(1);
        }

        if (timespan <= 0.0f)
        {
            if (OnTimeout != null)
            {
                Task.Run(() =>
                {
                    OnTimeout();
                });
            }
        }
    }
    public enum BattlePassType
    {
        battlepass_level,
        battlepass_daily,
        battlepass_weekly
    }
    
    public void SetBattlePassTabStatus()
    {
        BattlePassType[] questTypes = (BattlePassType[])Enum.GetValues(typeof(BattlePassType));

     
            var questList = Common.gameConfig.GameStorage.QuestDictionary[questTypes[0].ToString()].Achievements.ToList();
            print( "QUEST LIST: "+questList.Count);
        
            foreach (var quest in questList)
            {
                var hasNotify = CheckQuestNotifyStatus(quest);
                if (hasNotify == true)
                {
                    TabController.TabItemControllers[0].SetActiveIconQuest(hasNotify);
                    break;
                }
               
                TabController.TabItemControllers[0].SetActiveIconQuest(false);
            }
        
    }
    private bool CheckQuestNotifyStatus(RpcAchievement quest)
    {
        var canClaim = QuestManager.CheckCanClaim(quest) && !QuestManager.CheckIsClaimed(quest);
     
        return canClaim;
    }
}