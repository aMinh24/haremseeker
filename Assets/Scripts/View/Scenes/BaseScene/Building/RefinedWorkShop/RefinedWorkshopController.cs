using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Core.Messaging;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class DemoAPIResourceData
{
    public int code;
    public List<RpcResource> data = new List<RpcResource>();
}

public class RefinedWorkshopController : MonoBehaviour
{
    private RefinedWorkshopItem _selectedCard;
    public RefinedWorkshopItem selectedCard { 
        get {
            return _selectedCard ;
        }
        set {
            _selectedCard = value;
            OnSelectinItemCardStateChange();
        }
    }
    public List<RefinedWorkshopItem> RefinedWorkshopItemList;
    public RefinedFrameSection refinedFrameSection;

    public int slotIndex = 0;

    [Header("FRAME")] 
    public GameObject stonePrefabs;
    public GameObject parent;

    public List<BuildingProduct> buildingProducts = new List<BuildingProduct>();

    [Header("BASE FRAME")] 
    public List<RefinedFrameSection> listBaseFrame = new List<RefinedFrameSection>();

    public GameObject basePrefabs;
    public GameObject parentBase;

    public GameObject parentDot;
    public GameObject dotPrefabs;
    public int countClick = 0;

    public Button btnLeft;
    public Button btnRight;

    public GameObject buildingInfoPopup;

    private int numTemp = 4; // bien tạm để render các base frame

    public BuildingProduct buildingProduct;

    private List<string> _buildingOnMapIds;
    public Action OnModalClose = null;
    private readonly Throttle _throttle = new Throttle(1);

    [HideInInspector] public string BuildingInstanceId;

    private RpcResource BuildingData =>
        Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;

    public ProducingProgress producingProgress;

    public int ConvertTimeStringToInt(string timeString)
    {
        string[] parts = timeString.Split('*');
        string numberPart = parts[0];
        // Chuyển đổi phần số từ chuỗi thành số nguyên
        int number;
        number = int.Parse(numberPart) * 3600;
        return number;
    }

    private  void Start()
    {
        GetDataBuilding();
        RenderBaseFrame();
        RenderListDot(0);
        RefreshUI();
    }


    public async Task<IEnumerable<RpcResource>> GetBuildingMapData()
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.ListResourceOnMap(Common.gameConfig.Session);
            if (rs != null)
            {
                return rs;
            }
        }
        catch (Exception e)
        {
            Logger.Info("fetch building map error", e.ToString());
        }
        return null;
    }

    public void PopUpBuildingInfo()
    {
        buildingInfoPopup.SetActive(true);
    }
    
    public void GetDataBuilding()
    {
        var raw = BuildingData?.Properties?.Trim();
        if (string.IsNullOrEmpty(raw) || !raw.StartsWith("{")) return;
        BuildingProperty buildingProps = null;
        try
        {
            buildingProps = JsonConvert.DeserializeObject<BuildingProperty>(raw);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"RefinedWorkshopController: failed to parse BuildingProperty: {e.Message}");
            return;
        }
        if (buildingProps?.productRecipe == null) return;

        var recipeList = new List<BuildingProduct>();

        foreach (var key in buildingProps.productRecipe.Keys)
        {
            var product = BuildingProduct.FromProductRecipe(key, buildingProps.productRecipe[key]);

            if (product == null) continue;

            recipeList.Add(product);
        }

        buildingProducts = recipeList;
        for(var index = 0; index < buildingProducts.Count; index++){
            var item = buildingProducts[index];

            var card = Instantiate(stonePrefabs, parent.transform).GetComponent<RefinedWorkshopItem>();
            card.slot =  index;
            RefinedWorkshopItemList.Add(card);

            selectedCard = card;

            card.setData(item);
            var buttonCard = card.GetComponent<Button>();
            buttonCard.onClick.AddListener(() => SelectItemCard(card));


        }

        stonePrefabs.SetActive(false);
    }

    public void SelectItemCard(RefinedWorkshopItem refined)
    {
        selectedCard = refined;

        slotIndex = listBaseFrame.FindIndex(frame => frame.IsState(RefinedFrameSection.AssignStone.Blank));

        if(slotIndex < 0)
        {
            ModalController.Instance.ShowAlert(LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), LanguageKeys.FrameNoSlotAvail.Text(), okText: "OK", 
                shouldAnimate: false,
                backdropType: ModalBackdropType.DarkOverlay);
        }
        
        if (slotIndex >= 0 )
        {
            if (countClick > slotIndex || countClick == slotIndex )
            {
                var count = countClick - slotIndex;
                listBaseFrame[slotIndex].SelectingStone(selectedCard);

                foreach (var item in listBaseFrame)
                {
                    item.ReturnToTopFrame(count);
                    UpdateButton();
                }
                while (count > 0)
                {
                    countClick--;
                    ReloadRenderListDot(countClick);
                    count--;
                }
            }
        
            if (slotIndex > countClick && listBaseFrame[countClick + 1].IsState(RefinedFrameSection.AssignStone.Blank) )
            {
                listBaseFrame[slotIndex].SelectingStone(selectedCard);

                foreach (var item in listBaseFrame)
                {
                    item.moveRight();
                    UpdateButton();
                }
                countClick++;
                ReloadRenderListDot(countClick);
            }
        
        
            if (slotIndex > countClick  )
            {
                int count = 0;
                if (countClick == 0)
                {
                     count = countClick + slotIndex;
                     countClick += slotIndex;
                }
                else
                {
                    count = countClick + slotIndex - 2; 
                    countClick = countClick + slotIndex -1;
                    print($"countClick {countClick} = {countClick} + {slotIndex} - {1}");
                }
                listBaseFrame[slotIndex].SelectingStone(selectedCard);
            
                foreach (var item in listBaseFrame)
                {
                    item.JumpFrame(count);
                    UpdateButton();
                }
                //countClick += slotIndex;
                ReloadRenderListDot(countClick);
            }
        }
    }

    private void OnSelectinItemCardStateChange(){
        foreach(var item in RefinedWorkshopItemList){
            item.IsSelecting =  item.buildingProductItem.id  == selectedCard?.buildingProductItem?.id;
        }
    }
    public void ClickAddImg()
    {
        slotIndex = listBaseFrame.FindIndex(frame => frame.IsState(RefinedFrameSection.AssignStone.Blank));

        if (countClick >= slotIndex )
        {
            listBaseFrame[slotIndex].SelectFirstProduct(buildingProducts);

            var count = countClick - slotIndex;

            foreach (var item in listBaseFrame)
            {
                item.ReturnToTopFrame(count);
                UpdateButton();
            }

            while (count > 0)
            {
                countClick--;
                ReloadRenderListDot(countClick);
                count--;
            }
        }
        
    }

    public void BeginAction()
    {
        _throttle.Run(Begin, 1);

    }
    
    public void Begin()
    {
        if (listBaseFrame[slotIndex].hasActionBegun)
            return;

        listBaseFrame[slotIndex].hasActionBegun = true;
        OnBeginProductionClick();
    }
    
    public async void OnBeginProductionClick()
    {
        var rs = await StartProduction();
        if (!rs) return;

        selectedCard = null;
        SetProductionSelected(true);
        
        // await DisplayResourceMgr.Reload();
        // await GameStorage.Save();
    }

    private async Task<bool> StartProduction()
    {
        var isSuccess = false;
        try
        {
            print($"properties {listBaseFrame[slotIndex].buildingProduct.id}");
            
            var rs = await ServerController.Instance.RpcClient.StartProduceToMap(
                Common.gameConfig.Session,
                BuildingData.Id,
                BuildingData.Slot,
                listBaseFrame[slotIndex].selectedImg,
                1,
                countClick + 1
            );

            await BaseBuildingController.Reload();

            if (rs)
            {
                isSuccess = true;
                Logger.Info("Start Production.....");

            }

        }
        catch (Exception e)
        {
            Logger.Info("Start Production Error ", e.ToString());
            isSuccess = false;
        }
        return isSuccess;
    }

    public string ExtractResourceCode(string input)
    {
        int dotIndex = input.IndexOf('.');
        if (dotIndex != -1)
        {
            return input.Substring(0, dotIndex);
        }
        return input;
    }

    public int ExtractNumberAfterDot(string input)
    {
        int dotIndex = input.IndexOf('.');
        if (dotIndex != -1)
        {
            string partAfterDot = input.Substring(dotIndex + 1);

            if (int.TryParse(partAfterDot, out int number))
            {
                return number;
            }
        }
        return 0;
    }

    public void SetProductionSelected(bool isInit = false)
    {
        Logger.Info("Refresh Data");
        try
        {
            List<int> checkedIndexes = new List<int>();

            var resources = BuildingData.Resources;
            
            foreach (var item in BuildingData.Resources)
            {
                var indexSlot = ExtractNumberAfterDot(item.Key) - 1;
                listBaseFrame[indexSlot].completeID = ExtractResourceCode(item.Key);

                listBaseFrame[indexSlot].SetImageResource( listBaseFrame[indexSlot].completeID);
                
                // listBaseFrame[indexSlot].StartCountdownForItem(resources[item.Key].StartTime,resources[item.Key].EndTime);
                listBaseFrame[indexSlot].resourceTask = resources[item.Key];
                listBaseFrame[indexSlot].setState(RefinedFrameSection.AssignStone.Selected);

                if (countClick > 0)
                {
                    CheckInActiveGroupBtn( listBaseFrame[countClick - 1]);
                }
                checkedIndexes.Add(indexSlot);
            }
            
            foreach (var item in BuildingData.PendingResources)
            {
                print($" complete {item.Key}");
                var indexSlot = ExtractNumberAfterDot(item.Key) - 1;

                listBaseFrame[indexSlot].setState(RefinedFrameSection.AssignStone.Complete);
            
                listBaseFrame[indexSlot].completeID = ExtractResourceCode(item.Key);
                
                listBaseFrame[indexSlot].SetImageResource( listBaseFrame[indexSlot].completeID);
                
                checkedIndexes.Add(indexSlot);
            }

            RefinedWorkshopItemList.ForEach((item) => {
                if(!checkedIndexes.Contains(item.slot)){
                    listBaseFrame[item.slot].setState(RefinedFrameSection.AssignStone.Blank);
                }
            });

        }   
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

 
    public void ClaimAction()
    {
        OnClaimProductionClick();
    }

    public  void OnClaimProductionClick()
    {
        ClaimProduction();
        RefreshDataClaimProduct();
    }

    public void ClaimProduction()
    {
        _throttle.Run(async () =>
            {
                try
                {
                    var rs = await ServerController.Instance.RpcClient.CollectResources(
                        Common.gameConfig.Session,
                        BuildingData.Id,
                        countClick + 1
                    );
            
                    await ServerController.Instance.RpcClient.StopProduceToMap(
                        Common.gameConfig.Session,
                        BuildingData.Id,
                        BuildingData.Slot, listBaseFrame[countClick].completeID, 1, countClick + 1
                    );   
                 
                    await GameStorage.Save();
                }
                catch (Exception)
                {
                    print($"false ");
                }
            },1  );
    }

    public void RefreshDataClaimProduct()
    {
        print("CLAIM " + listBaseFrame[countClick].completeID );
        
        var list = new List<ObtainableItem>() {
                new ObtainableItem {id =listBaseFrame[countClick].completeID , quantity = 1 },
            };
        
        print("ID " +list[0].id);
        ModalController.Instance.ShowObtainableItems(list, ObtainableItemType.Resource, "Resource obtained");
        listBaseFrame[countClick].setState((RefinedFrameSection.AssignStone.Blank));
        
        _throttle.ResetTimer();
    }

    public void ProduceInstanlyAction()
    {
        slotIndex = listBaseFrame.FindIndex(frame => frame.IsState(RefinedFrameSection.AssignStone.Selected));
        listBaseFrame[countClick].StopCountdown();
        // listBaseFrame[countClick].ResetProgress();
        listBaseFrame[countClick].setState(RefinedFrameSection.AssignStone.Complete);

    }

    public void CheckInActiveGroupBtn(RefinedFrameSection refinedFrameSection)
    {
        if (refinedFrameSection.IsState(RefinedFrameSection.AssignStone.Selected))
        {
            refinedFrameSection.ActiveProducingBtn(false);
        }

        if (refinedFrameSection.IsState(RefinedFrameSection.AssignStone.Complete))
        {
            refinedFrameSection.ActiveClaimBtn(false);
        }
    }

    public void CheckActiveGroupBtn(RefinedFrameSection refinedFrameSection)
    {
        if (refinedFrameSection.IsState(RefinedFrameSection.AssignStone.Selected))
        {
            refinedFrameSection.ActiveProducingBtn(true);
        }

        if (refinedFrameSection.IsState(RefinedFrameSection.AssignStone.Complete))
        {
            refinedFrameSection.ActiveClaimBtn(true);
        }
    }

    public void RenderBaseFrame()
    {
        
        for (int i = 0; i < numTemp; i++)
        {
            var cardItem = Instantiate(basePrefabs, parentBase.transform).GetComponent<RefinedFrameSection>();
            cardItem.positionIndex = i;
            cardItem.producingProgress = producingProgress;
            listBaseFrame.Add(cardItem);
        }

        // foreach (var item in listBaseFrame)
        // {
        //     item.setState(RefinedFrameSection.AssignStone.Blank);
        // }

        basePrefabs.SetActive(false);
        UpdateButton();
    }

    public void RenderListDot(int tabIndex)
    {
        for (int i = 0; i < numTemp; i++)
        {
            var isSelected = i == tabIndex;
            var dotItem = Instantiate(dotPrefabs, parentDot.transform).GetComponent<Dot>();
            dotItem.SetDataDotItem(isSelected);
        }

        dotPrefabs.SetActive(false);
    }

    public void ReloadRenderListDot(int tabIndex)
    {
        foreach (Transform item in parentDot.transform)
        {
            if (!item.gameObject.activeSelf) continue;
            Destroy(item.gameObject);
        }

        dotPrefabs.SetActive(true);
        RenderListDot(tabIndex);
    }

    public void UpdateButton()
    {
        int itemCount = listBaseFrame.Count;
        int lastIndex = itemCount - 1;

        bool isLastItemZero = listBaseFrame[lastIndex].positionIndex == 0;
        bool isFirstItemZero = listBaseFrame[0].positionIndex == 0;
        if (listBaseFrame[lastIndex].positionIndex == 0)
        {
            btnLeft.interactable = true;
            btnRight.interactable = false;
        }
        else
        {
            btnRight.interactable = true;
        }

        if (listBaseFrame[0].positionIndex == 0)
        {
            btnLeft.interactable = false;
            btnRight.interactable = true;
        }
        else
        {
            btnLeft.interactable = true;
        }

        if (!isLastItemZero && !isFirstItemZero)
        {
            btnRight.interactable = true;
            btnLeft.interactable = true;
        }
    }

    // public void MoveRightAction()
    // {
    //     _throttle.Run(MoveRight, 1);
    // }
    //
    // public void MoveLeftAction()
    // {
    //     _throttle.Run(MoveLeft, 1);
    // }
    
    public void MoveRight()
    {
        
        foreach (var item in listBaseFrame)
        {
            item.moveRight();
            UpdateButton();
            CheckInActiveGroupBtn(item);
        }

        if (listBaseFrame[countClick].IsState(RefinedFrameSection.AssignStone.Blank))
        {
            listBaseFrame[countClick].setState(RefinedFrameSection.AssignStone.Blank);
            listBaseFrame[countClick].selectedImg = "";
        }

        
        CheckInActiveGroupBtn(listBaseFrame[countClick]);
        countClick++;
        CheckActiveGroupBtn(listBaseFrame[countClick]);
        
        if (countClick == numTemp - 1)
        {
            btnRight.interactable = false;
        }

        ReloadRenderListDot(countClick);

        selectedCard = null;
    }

    public void MoveLeft()
    {

        foreach (var item in listBaseFrame)
        {
            item.moveLeft();
            UpdateButton();
            CheckInActiveGroupBtn(item);

        }

        if (listBaseFrame[countClick].IsState(RefinedFrameSection.AssignStone.Blank))
        {
            listBaseFrame[countClick].setState(RefinedFrameSection.AssignStone.Blank);
            listBaseFrame[countClick].selectedImg = "";
        }

        CheckInActiveGroupBtn(listBaseFrame[countClick]);
        countClick--;
        CheckActiveGroupBtn(listBaseFrame[countClick]);

        ReloadRenderListDot(countClick);

        selectedCard = null;
    }

    public void Exit()
    {
        ModalController.Instance.CloseModal();
        if (OnModalClose != null)
        {
            OnModalClose?.Invoke();
        }
    }

    #region init reload resource events

    public void RefreshUI()
    {
        SetProductionSelected(true);
    }

    private ISubscription _refreshSub;

    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
    {
        if (categories == null
            || !categories.Contains(ResourceCategories.BuildingOnMap)
            || !categories.Contains(ResourceCategories.Resource)) return;

        print("RefreshDataEvent >>>");

        RefreshUI();
    }

    private void Awake()
    {
        _refreshSub?.Dispose();
        _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, RefinedWorkshopController>(
            this,
            static (self, msg) => self.RefreshDataEvent(msg.Categories));
    }

    private void OnDestroy()
    {
        _refreshSub?.Dispose();
        _refreshSub = null;
    }

    #endregion

}

