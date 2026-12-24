using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dnntung.Tutorial;
using HaremSeeker.Core.Messaging;
using HaremSeeker.Contracts;

public class RuneManifestation : MonoBehaviour {
    [Header("UI")]
    public TextMeshProUGUI ticketQuantity;
   // public GameObject Loader;

    public Button openBtn;
    public Button openMultipleBtn;
    
    private readonly Throttle _throttle = new Throttle(1);

    public Action OnModalClose = null;

    public RpcResource BuildingData;

    private void OnEnable()
    {
        RefreshUI();
    }
    
    public void Exit() {
        ModalController.Instance.CloseModal();
    }
    
    private void GenCard(int totalCardToGen)
    {
        _throttle.Run(async () =>
        {
            await GenCardTask(totalCardToGen);
        });
    }

    public GameObject Loader;

    private async Task<bool> GenCardTask(int totalCardToGen)
    {
        // if (!GameStorage.CanUnlockCard()) {
        //     Loader.SetActive(false);
        //     ModalController.Instance.ShowAlert("Error", "No more cards available to unlock!");
        //     return false;
        // }
        
      Loader.SetActive(true);
    
        try
        {
            if (TutorialSignalHandler.Instance != null) TutorialSignalHandler.Instance.enabled = false;
            var acquiredCards =
                await ServerController.Instance.RpcClient.CardGacha(Common.gameConfig.Session, totalCardToGen);
            
            var list = acquiredCards.Select(x => new ObtainableItem() { id = x }).ToList();
            
            foreach (var acquiredCard in acquiredCards)
            {
                GameStorage.UnlockCard("|"+acquiredCard);    
            }

            ModalController.Instance.ShowRewards(new Dictionary<RewardType, List<string>>()
            {
                { RewardType.Rune , acquiredCards.ToList()}
            }, onComplete: () =>
            {
                if (acquiredCards.Count() > 1) ModalController.Instance.ShowObtainableItems(list, ObtainableItemType.Rune, LanguageKeys.ClaimGachaRuneTitle.Text());
                
                if (TutorialSignalHandler.Instance != null) TutorialSignalHandler.Instance.enabled = true;
            });
            
            Loader.SetActive(false);
            
            await GameStorage.Save();
            
            await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                { ResourceCategories.Resource, ResourceCategories.Card });
            
            await BaseBuildingController.ReloadBuildingById(BuildingData.Id);

            return true;
        }
        catch (ApiResponseException e)
        {
            if (e.StatusCode == 400 && e.GrpcStatusCode == 3)
            {
                ModalController.Instance.ShowAlert("Oops",
                    "Sorry, but you have generated over the maximum number of cards allowed!",
                    shouldAnimate: false, backdropType: ModalBackdropType.DarkOverlay);
             Loader.SetActive(false);
                return false;
            }
            if (TutorialSignalHandler.Instance != null) TutorialSignalHandler.Instance.enabled = true;

        }
        catch (Exception e)
        {
            var exString = e.ToString();
            var message = e.Message;
            
            if (exString.Contains("ApiResponseException(StatusCode=400, Message='Max card error.', GrpcStatusCode=3)"))
            {
                message ="Sorry, but you have generated over\nthe maximum number of cards allowed!";
            }
            
            if (exString.Contains("ApiResponseException(StatusCode=400, Message='Quantity balance fail.', GrpcStatusCode=3)"))
            {
                message ="Sorry, your resources is not enough to gacha cards!";
            }
            Logger.Exception(e);
            
            ModalController.Instance.ShowAlert("Oops",
                message,
                shouldAnimate: false, backdropType: ModalBackdropType.DarkOverlay);
        Loader.SetActive(false);
            return false;
        }

        Loader.SetActive(false);
        return false;
    } 
    
    public void Close()
    {
        ModalController.Instance.CloseModal();
        if (OnModalClose != null)
        {
            OnModalClose?.Invoke();
        }
    }
    
    #region init reload resource events
    
    private void RefreshUI()
    {
        var ticket = GameStorage.GetResourceQuantity("R-31");
        
        openBtn.interactable = openMultipleBtn.interactable = (ticket != 0);

        if (ticket < 5)
        {
            openMultipleBtn.interactable = false;
        }
        else
        {
            openBtn.interactable = true;
            openMultipleBtn.interactable = true;
        }
        
        ticketQuantity.text = Common.RenderQuantityWithBoundary(ticket) + "/1";

    }

    private ISubscription _refreshSub;

    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
    {
        if (
            categories == null || !categories.Contains(ResourceCategories.Resource)
        ) return; 
        
        if (!gameObject.activeInHierarchy) return;

        print("RefreshDataEvent >>>");
        
        RefreshUI();
    }

    private void Awake()
    {
        _refreshSub?.Dispose();
        _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, RuneManifestation>(
            this,
            static (self, msg) => self.RefreshDataEvent(msg.Categories));
        
        openBtn.onClick.AddListener(() => { GenCard(1); });
        openMultipleBtn.onClick.AddListener(() => { GenCard(5); });
    }

    private void OnDestroy()
    {
        _refreshSub?.Dispose();
        _refreshSub = null;
    }
    
    #endregion
}