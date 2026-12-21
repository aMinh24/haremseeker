using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using Game;
using HaremSeeker.Offline;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;

// put some cards for hero OK
// click on card (hero) hero not selected OK
// drag card on hero => show card list
// mouse over effect OK

public class CardDesk : MonoBehaviour
{
    [Button]
    private void TestAction()
    {
        // RefreshUI();

        // Common.LoadScene(GameScenes.BaseScene);

        GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.Unit, ResourceCategories.Resource });


    }

    public DraggableGroups draggableGroups;
    public HeroSlotGroups heroSlotGroups;

    [Header("HeroSlotGroupScrollView")]
    public ScrollRect heroSlotScrollRect;
    public RectTransform heroSlotContentPanel;

    public UnitBackground unitBg;
    public TabGroups tabGroups;
    public GameObject gameLoading;

    public UpdateItemBox updateItemBox;
    [HideInInspector] public GameObject gearUpgradeModal;
    [SerializeField] public GameObject cardDeskGroups;
    public List<CardConfig> cards = new List<CardConfig>();
    public static CardDesk Instance;
    public DisplayResourceMgr resourceMgr;
    public TextMeshProUGUI ownerName;
    private int _saveConfigDelay;

    [Header("Navigation")]
    
    public SkeletonAnimation indicator_next;
    public SkeletonAnimation indicator_prev;

    public GameObject Loader;

    public LevelUp LevelUp;

    [SerializeField] private BattleGuide battleGuide;

    [HideInInspector]
    public string initTab;

    public Canvas RuneListTopCanvas;

    public SwipeDetector swipeDetector;

    public GameObject btnRecycleRune;
    //=================

    private void Awake()
    {
        // DeviceScale();
        //  GameStorage.AddImportCardEvent(RefreshUI);

        gameObject.TryGetComponent(out swipeDetector);
        
        draggableGroups.swipeDetector = swipeDetector;
        
        Common.SetSortingLayer(Loader.gameObject,"Modals",10);
    }
    
    private async void Start()
    {
        // await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.Unit});
        // await GameStorage.ReimportCardFromServer();
        Instance = this;

        if (SoundManager.Instance != null) SoundManager.Instance.PlayBgMusic(BgAudios.Main);
        MouseMgr.SetCursor(0);

        Loader.SetActive(true);

        var isLoggedIn = await GQLController.Instance.InitAuth();
        if (!isLoggedIn)
        {
            Common.LoadScene(GameScenes.Login);
            return;
        }

        // set tab view
        // var callerBtnName = Common.LoadSceneData.initSceneData.btnName;
        var callerBtnName = initTab;
        var cdtype = CardDeckTabType.Units;
        if (callerBtnName != null)
        {
            Enum.TryParse(callerBtnName, true, out cdtype);
        }

        // ownerName.text = Common.gameConfig.Owner.name;
        tabGroups.OnTabChanged = HandleOnTabChanged;

        RefreshUI();

        tabGroups.changeTab((int)cdtype);

        if (cdtype == CardDeckTabType.Units)
        {
            heroSlotGroups.SelectUnitByIndex(0);

            heroSlotScrollRect.ScrollToTarget(heroSlotContentPanel, heroSlotGroups.heroSlots.FirstOrDefault().GetComponent<RectTransform>());
        }
        else if(cdtype == CardDeckTabType.Runes)//only in tab rune -> show button recycle rune
        {
            btnRecycleRune.SetActive(true);
        }

        Loader.SetActive(false);

        if (Common.gameConfig.getGuideView(2))
        {
            Destroy(battleGuide.gameObject);
        }
        else
        {
            if(Common.IsTablet)
            {
                var parent = gameObject.transform.parent.gameObject;
                var canvas = parent.GetComponent<Canvas>();
                Common.FixObjectScaleByCanvas(canvas, new List<GameObject>() { battleGuide.gameObject });
            }
            
            battleGuide.guideAction = BattleGuideAction;
            battleGuide.gameObject.SetActive(true);
            StartCoroutine(Common.delayCoroutine(0.25f, () =>
            {
                battleGuide.NextAction(37);
            }));
        }
        
        // Scroll
        
        heroSlotScrollRect.onValueChanged.AddListener(OnHeroSlotScroll);
    }

    public event Action OnScrollEvent;

    private void OnHeroSlotScroll(Vector2 position)
    {
        OnScrollEvent?.Invoke();
    }

    private void BattleGuideAction(int stepIndex)
    {
        print($"BattleGuideAction {stepIndex}");
        switch (stepIndex)
        {
            case 39:
                Common.gameConfig.setGuideView(3, true);
                Destroy(battleGuide.gameObject);

                if (Common.battleGuideAction is not null) Common.battleGuideAction();
                
                break;
            default:
                break;
        }
    }

    private void HandleOnTabChanged(int index)
    {
        if ((CardDeckTabType)index == CardDeckTabType.Runes)
        {
            // RuneListTopCanvas.sortingLayerName = "Modals";
            heroSlotGroups.ResetItems();
            
            // disable hero slot item fx
            if (heroSlotGroups.selectedSlot != null)
            {
                heroSlotGroups.selectedSlot.showUnitCircle = false;
                heroSlotGroups.selectedSlot.showBg = false;
            }
        }

        else
        {
            heroSlotGroups.ResetItems(true);
            
            // enable hero slot item fx
            heroSlotGroups.selectedSlot.showUnitCircle = true;
            // heroSlotGroups.selectedSlot.showBg = true;
        }
    }
    
    public static Sprite LoadSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (File.Exists(path))
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D texture = new Texture2D(1, 1);
            texture.LoadImage(bytes);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            return sprite;
        }
        return null;
    }

    public static SkeletonGraphic LoadSpineAnimationFromResource(string path, Transform transform)
    {

        //Spine Default shader , Use Spine The animation needs to load it 
        Material material = Resources.Load<Material>("Spines/Materials/SkeletonGraphicDefault");
        SkeletonDataAsset mySkeletonDataAsset = Resources.Load("Spines/" + path) as SkeletonDataAsset;
        // Debug.Log(path);
        // Debug.Log(mySkeletonDataAsset);
        if (mySkeletonDataAsset != null)
        {

            SkeletonGraphic myAnimation = SkeletonGraphic.NewSkeletonGraphicGameObject(mySkeletonDataAsset, transform, material);
            myAnimation.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            myAnimation.name = myAnimation.skeletonDataAsset.name;
            myAnimation.material = material;
            myAnimation.transform.SetAsLastSibling();
            myAnimation.MatchRectTransformWithBounds();
            myAnimation.raycastTarget = false;
            // Refresh 
            myAnimation.Initialize(true);
            return myAnimation;
        }
        return null;
    }

    public bool IsValidCardEql()
    {
        if (heroSlotGroups.CanSave) return true;
        // ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CardDeskDialogErrorEqlLimitMsg.Text(), shouldAnimate: false);
        return false;

    }

    // public async void SaveCardConfig()
    // {
    //     await SaveConfig();
    // }

    public async void MainMenuAction()
    {
        // if (Common.gameConfig.GameStorage.gameGuideState < 6)
        //     Common.gameConfig.GameStorage.gameGuideState++;
        
        // if (!IsValidCardEql()) return;
        
        Loader.SetActive(true);
        
        // await GameStorage.Save();
        var saveResult = await SaveConfig();
        
        if (!saveResult)
        {
            // Kick user out of current scene
            // ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.DialogUnknownErrorMsg.Text(), onOk: () => {
            // });
            // ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CardDeskDialogErrorEqlLimitMsg.Text(), shouldAnimate: false);
            
            Loader.SetActive(false);
            return;
        }
        
        ModalController.Instance.CloseModal(gameObject);
    }
    
    public void showUpdateBox()
    {
        Common.duplicateObject(updateItemBox.gameObject);
    }

    public async Task<bool> SaveConfig()
    {
        try
        {
            var unitCards = new Dictionary<string, List<string>>();

            foreach (var heroSlotItem in heroSlotGroups.heroSlots)
            {
                var (result, unitUuid, cardList) = heroSlotItem.SaveConfig();
                if (!result)
                {
                    // scroll to error slot
                    heroSlotScrollRect.ScrollToTarget(heroSlotContentPanel, heroSlotItem.GetComponent<RectTransform>());
                    
                    ModalController.Instance.ShowAlert(LanguageKeys.CardDeskDialogErrorEqlLimitTitle.Text(), LanguageKeys.CardDeskDialogErrorEqlLimitMsg.Text(), shouldAnimate: false);
                    return false;
                }

                unitCards.Add(unitUuid, cardList);
            }

            var validatedUnitCards = ValidateCards(unitCards);
            
            Logger.Info("CardInfo Validate", "validatedUnitCards " + JsonConvert.SerializeObject(validatedUnitCards));

            return await GameStorage.SyncCardToServer(validatedUnitCards);
        }
        catch (Exception e)
        {
            Loader.SetActive(false);
            Logger.Info("CardInfo Validate", "Exception " + e);
            
            ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.DialogUnknownErrorMsg.Text(), onOk: () => {
            });
            
            return false;
        }
    }
    public Dictionary<string, List<string>> ValidateCards(Dictionary<string, List<string>> unitCards)
    {
        foreach (var key in unitCards.Keys.ToList())
        {
            // Create a list to store values to be removed
            List<string> valuesToRemove = new List<string>();

            // Iterate over the current list's elements
            foreach (string value in unitCards[key])
            {
                // Check if this value exists in any other list in the unitCards
                bool existsInOtherList = unitCards.Values
                    .Where(list => list != unitCards[key]) // Exclude the current list
                    .Any(list => list.Contains(value));

                // If the value exists in another list, mark it for removal
                if (existsInOtherList)
                {
                    valuesToRemove.Add(value);
                }
            }

            // Remove the marked values from the current list
            foreach (string valueToRemove in valuesToRemove)
            {
                unitCards[key].Remove(valueToRemove);
            }
        }

        return unitCards;
    }

    private void TrackSaveEvent(string saveJson, bool isNew = true)
    {
        if (!isNew) return;

        var gameConfig = JsonConvert.DeserializeObject<GameStorage>(saveJson);
        var cardsJson = JsonConvert.SerializeObject(gameConfig.cards);
        Tracker.Instance.TrackActionEvent(EventName.saveRuneCardConfig.ToString(), new Dictionary<string, object>()
        {
            {"cards",cardsJson},
        });
    }

    public void NextUnit()
    {
        heroSlotGroups.CurrentItemIndex += 1;
    }
    public void PrevUnit()
    {
        heroSlotGroups.CurrentItemIndex -= 1;
    }

    // private void RefreshDataEvent(List<ResourceCategories> categories)
    // {
    //     if (!categories.Contains(ResourceCategories.Unit)) return; 
    //     
    //     print("RefreshDataEvent >>>");
    //     Render();
    // }
    
    public List<ProductInputResource> GetRequiredMaterialList(int level)
    {
        var levelRs = Common.gameConfig.GameStorage.unitLevelUpgradeResourceConfig.unitLevelUpgradeResource.ToList().Find(i => i.level == level.ToString());
        return levelRs.resources.ToList();
    }

    public bool CanLevelUp(UnitConfig unitConfig)
    {
        if (unitConfig.resource.Star > Common.gameConfig.GameStorage.unitLevelUpgradeResourceConfig.unitLevelUpgradeResource.ToList().Count) return false;

        var resourceList = Common.gameConfig.GameStorage.Resources;

        var requiredMaterialList = CardDesk.Instance.GetRequiredMaterialList(unitConfig.resource.Star);

        var isSufficient = true;
        foreach (var resource in requiredMaterialList)
        {
            var currentResources = 0;
            var requiredResources = resource.quantity;

            switch (resource.id)
            {
                case "DP":
                    currentResources = unitConfig.resource.Dp;
                    break;
                default:
                    currentResources = resourceList.Values.ToList().Find(product => product.ResourceId == resource.id)?.Count ?? 0;
                    break;
            }

            if (currentResources < requiredResources)
            {
                isSufficient = false;
            }
        }

        return isSufficient;
    }

    public bool ShouldAnimated()
    {
        return !LevelUp.gameObject.activeSelf;
    }

    #region init reload resource events

    public void RefreshUI()
    {
        print("Card desk > refreshUI");
        cards.Clear();
        cards.AddRange(Common.gameConfig.AccountCards.Where(x => x.unit?.unitInfo.id is null));

        heroSlotGroups.Reload();
        draggableGroups.Reload();

        draggableGroups.SetEmptyCardScreen();
    }
    
    private void OnDestroy()
    {
        Instance = null;
        // GameStorage.RemoveImportCardEvent(RefreshUI);
    }


    #endregion

}

// public class UnitBg : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
// {
//     [HideInInspector]
//     public bool isMouseEnter = false;
//     public void OnPointerEnter(PointerEventData eventData)
//     {
//         isMouseEnter = true;
//         print("ENTER");
//     }
//
//     public void OnPointerExit(PointerEventData eventData)
//     {
//         isMouseEnter = false;
//         print("EXIT");
//     }
// }


