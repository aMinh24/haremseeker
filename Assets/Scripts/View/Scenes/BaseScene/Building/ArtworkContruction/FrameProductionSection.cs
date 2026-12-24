using UnityEngine;
using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine.UI;
using Newtonsoft.Json;
using System.Threading.Tasks;
using NaughtyAttributes;
using UnityEngine.AddressableAssets;
using HaremSeeker.Contracts;

public class FrameProductionSection : MonoBehaviour
{
    public List<BuildingProduct> recipeList;
    public GameObject RecipeListLoader;
    public GameObject ProductLoader;
    public FrameProductItem productTemplate;
    public List<FrameProductItem> productItemList;

    private bool IsNavigating
    {
        get => productItemList.FirstOrDefault()?.IsMoving ?? false;
    }
    public Transform productParentTF;
    public RecipeCard recipeCardTemplate;
    public List<RecipeCard> recipeCardList;
    private RecipeCard _selectingRecipe;
    public RecipeCard SelectingRecipe
    {
        get
        {
            return _selectingRecipe;
        }
        set
        {
            _selectingRecipe = value;
            OnSelectingRecipeStateChange();
        }
    }
    public Transform recipeListTF;
    public PageNavigation navigation;
    public Pagination pagination;
    // public ProductProgressingSection productProgressingSection;
    public ProducingProgress producingProgress;
    public Button productBtn;
    public Button claimBtn;
    public Button skipBtn;
    public RequiredResourceList requiredResourceList;
    public FrameProductItem CurrentProduct => productItemList.ElementAtOrDefault(pagination.CurrentPage);

    public GameObject buildingInfoPopup;



    [HideInInspector]
    public string BuildingInstanceId;
    private RpcResource BuildingData =>
        Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;


    private float PRODUCT_ANCHORED_OFFSET_X = 418;
    private int POSITION_OFFSET = 1;

    private int _totalProductSlot = 4;

    public List<GameObject> SpineList = new List<GameObject>(5) { };

    private readonly Throttle _throttle = new Throttle(1);

    public Image mainBg;
    private bool _isInit = true;

    [Header("Modals addressable")]
    public AssetReference SkipProgressPopupReference; // Sử dụng AssetReference
    private GameObject _skipProgressPopupPrefab;
    //============================================

    private void Awake()
    {
        // productProgressingSection.progressingText.text = "Producing...";
        // productProgressingSection.speedUpButton1Text.text = "Get Instantly"; 
        // productProgressingSection.speedUpButton2Text.text = "Get Instantly"; 
        
        navigation.OnNavigation = (step) =>
        {
            if (CurrentProduct.State == FrameProductState.Init)
            {
                CancelInitNewProduct();
            }

            if (IsNavigating) return;
            ShowSlotAtIndex(pagination.CurrentPage + step);
        };
        LoadModals();
        // DeviceScale();
    }

    private void OnDestroy()
    {
        ReleaseModals();
    }

    private void DeviceScale()
    {
        var bgScale = new Vector3(1f, 1f, 1f);


        if (
            Common.IsTablet
        )
        {
            bgScale = new Vector3(1.75f, 1.75f, 1.75f);
        }
        else
        {
            bgScale = new Vector3(1f, 1f, 1f);
        }

        mainBg.GetComponent<RectTransform>().localScale = bgScale;
    }
    
    private void OnEnable()
    {
        if (_isInit) return;
        
        RefreshUI();
    }
    
    private async void Start()
    {
        producingProgress.gameObject.SetActive(false);

        ShowLoading();
        RenderProductRecipes();
        
        await ValidateFrames();
        
        // RenderProducingEggs(true);
        RefreshUI(true);
        ShowLoading(false);
        
        _isInit = false;
    }

    private void RenderProductRecipes()
    {
        recipeList = new List<BuildingProduct>();
        var raw = BuildingData?.Properties?.Trim();
        if (string.IsNullOrEmpty(raw) || !raw.StartsWith("{")) return;
        BuildingProperty buildingProps = null;
        try
        {
            buildingProps = JsonConvert.DeserializeObject<BuildingProperty>(raw);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"FrameProductionSection: failed to parse BuildingProperty: {e.Message}");
            return;
        }
        if (buildingProps?.productRecipe == null) return;
        foreach (var key in buildingProps.productRecipe.Keys)
        {
            var product = BuildingProduct.FromProductRecipe(key, buildingProps.productRecipe[key]);
            if (product == null) continue;
            recipeList.Add(product);
        }

        recipeList.ForEach(item =>
        {
            var element = ArtworkConstructionController.GetElementTypeByResourceId(item.id);

            var controller = Instantiate(recipeCardTemplate, recipeListTF);
            controller.gameObject.SetActive(true);
            controller.Render(
                element,
                Common.GetResourceName(item.id),
                item.productionTime,
                GetDictFromResourceInputList(item.resources),
                item,
                BuildingData
            );
            controller.OnSelect = () => SelectRecipe(controller);
            recipeCardList.Add(controller);
        });
    }

    private void RenderProducts(bool isFirstRender = false)
    {
        // Get available production slot
        var slotCount = 3;
        var maxSlotCount = 4;

        var producingProduct = new List<BuildingProductProgress>();

        // Get current producing eggs
        foreach (var key in BuildingData.Resources.Keys)
        {
            var resourceKeyData = BuildingResourceKeyData.FromString(key);

            var progressingResourceData = BuildingData.Resources[key];
            var product = new BuildingProductProgress
            {
                taskResourceId = resourceKeyData.resourceId,
                endTime = DateTime.Parse(progressingResourceData.EndTime),
                startTime = DateTime.Parse(progressingResourceData.StartTime),
                slotPosition = progressingResourceData.Position
            };
            producingProduct.Add(product);
        }

        // Get finished production eggs
        foreach (var key in BuildingData.PendingResources.Keys)
        {
            var resourceKeyData = BuildingResourceKeyData.FromString(key);

            var product = producingProduct.FirstOrDefault(x => x.slotPosition == resourceKeyData.position);
            if (product is null) continue;

            product.acquiredResourceId = resourceKeyData.resourceId;
            product.acquiredResourceQuantity = BuildingData.PendingResources[key];
        }

        foreach (var key in BuildingData.PendingFailResources.Keys)
        {
            var resourceKeyData = BuildingResourceKeyData.FromString(key);

            var product = producingProduct.FirstOrDefault(x => x.slotPosition == resourceKeyData.position);
            if (product is null) continue;

            product.acquiredResourceId = resourceKeyData.resourceId;
            product.acquiredResourceQuantity = BuildingData.PendingFailResources[key];
        }

        // Sort by ascending position 
        producingProduct.Sort((a, b) => a.slotPosition.CompareTo(b.slotPosition));

        // Render pagination
        if (isFirstRender)
        {
            pagination.gameObject.SetActive(true);
            pagination.Render(maxSlotCount);

            Common.setObjOpacity(pagination.gameObject, 0f);
        }

        // Go to first product slot
        RenderProgressingProducts(producingProduct, slotCount, maxSlotCount);

        ShowSlotAtIndex(isReload: true);
    }

    private void ValidatePagination()
    {
        navigation.CanGoPrevious = pagination.CurrentPage > 0;
        navigation.CanGoNext = pagination.CurrentPage < pagination.TotalPages - 1;
    }

    private void JumpToSlotBy(int step = 0)
    {
        if (step == 0) return;
        for (var i = 0; i < productItemList.Count; i++)
        {
            productItemList[i].IsSelected = i == pagination.CurrentPage;
            if (step > 0)
            {
                productItemList[i].moveLeft(Math.Abs(step));
            }
            else
            {
                productItemList[i].moveRight(Math.Abs(step));
            }
        }
    }

    private void JumpToSlot(int index = 0, bool isReload = false)
    {

        var step = index - pagination.CurrentPage;

        if (isReload) step = index;

        for (var i = 0; i < productItemList.Count; i++)
        {
            productItemList[i].IsSelected = i == index;

            if (step > 0)
            {
                productItemList[i].moveLeft(Math.Abs(step), !isReload);
            }
            else
            {
                productItemList[i].moveRight(Math.Abs(step), !isReload);
            }
        }
    }

    private void RenderProgressingProducts(
        List<BuildingProductProgress> producingResources,
        int slotCount = 1,
        int maxSlotCount = 1
    )
    {
        for (var i = 0; i < _totalProductSlot; i++)
        {
            var slot = CreateProductSlot(i);
            if (productItemList.Count == 1) slot.IsSelected = true;

            if (producingResources.Count == 0)
            {
                slot.ProductProgress = null;
                continue;
            }

            var productProgress = producingResources.FirstOrDefault(x => x.slotPosition == slot.SlotPosition);
            slot.ProductProgress = productProgress;

            if (productProgress is null) continue;

            var resource = Common.gameConfig.ServerResources.FirstOrDefault(r => r.Id == productProgress.taskResourceId);

            slot.Id = resource.Id;

            var element = ArtworkConstructionController.GetElementTypeByResourceId(resource.Id);

            slot.SetProduct(element: element);
        }
    }

    private FrameProductItem CreateProductSlot(int index = -1)
    {
        FrameProductItem controller = null;
        if (productItemList.ElementAtOrDefault(index) != null)
        {
            controller = productItemList[index];
        }
        else
        {
            controller = Instantiate(productTemplate, productParentTF);
            controller.SlotPosition = index + 1;
            productItemList.Add(controller);
            index = productItemList.Count - 1;

        }

        var rectTransform = controller.GetComponent<RectTransform>();
        // controller.SetResourceId(selectingRecipe.ProductRecipe.id);
        rectTransform.anchoredPosition = new Vector2(index * rectTransform.sizeDelta.x, rectTransform.anchoredPosition.y);
        controller.gameObject.SetActive(true);
        controller.OnInit = () => InitNewProduct();
        controller.isLocked = false;
        return controller;
    }

    private void InitNewProduct(bool shouldSelectFirstRecipe = true)
    {
        var slotIndex = GetFirstInitSlotIndex();

        if (slotIndex < 0)
        {
            ModalController.Instance.ShowAlert(LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), LanguageKeys.FrameNoSlotAvail.Text(), okText: "OK",
                shouldAnimate: false,
                backdropType: ModalBackdropType.DarkOverlay);
            return;
        };

        JumpToSlot(slotIndex);
        pagination.SetPage(slotIndex);
        ValidatePagination();
        CurrentProduct.State = FrameProductState.Init;
        ValidateProductAt();

        // Select first recipe
        if (shouldSelectFirstRecipe)
        {
            recipeCardList.FirstOrDefault()?.Select();
        }
    }

    private int GetFirstInitSlotIndex()
    {
        return productItemList.FindIndex(item => item.State == FrameProductState.Idle);
    }

    private void CancelInitNewProduct()
    {
        CurrentProduct.State = FrameProductState.Idle;
        CurrentProduct.SetProduct(false);
        ValidateProductAt();
        // SelectingRecipe = null;
    }

    private Dictionary<string, int> GetDictFromResourceInputList(List<ProductInputResource> resources)
    {
        var quantityByResourceId = new Dictionary<string, int>();
        foreach (var resource in resources)
        {
            quantityByResourceId.Add(resource.id, resource.quantity);
        }
        return quantityByResourceId;
    }

    private void SelectRecipe(RecipeCard recipeCard)
    {
        if (CurrentProduct == null) return;
        if (CurrentProduct.State != FrameProductState.Init)
        {

            var slotIndex = GetFirstInitSlotIndex();

            if (slotIndex < 0)
            {
                ModalController.Instance.ShowAlert(LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), LanguageKeys.FrameNoSlotAvail.Text(), okText: "OK",
                    shouldAnimate: false,
                    backdropType: ModalBackdropType.DarkOverlay);
                return;
            };

            InitNewProduct(false);
        }

        SelectingRecipe = recipeCard;
        var element = ArtworkConstructionController.GetElementTypeByResourceId(SelectingRecipe.ProductRecipe.id);

        CurrentProduct.SetProduct(element: element, selectForProducing: true);

        var dict = GetDictFromResourceInputList(recipeCard.ProductRecipe.resources);
        requiredResourceList.Render(dict);

        productBtn.interactable = CanProduce(dict);
    }

    public void OnSelectingRecipeStateChange()
    {
        foreach (var recipeCardItem in recipeCardList)
        {
            recipeCardItem.IsSelecting = recipeCardItem.ProductRecipe.id == SelectingRecipe?.ProductRecipe?.id;
        }
    }

    private bool CanProduce(Dictionary<string, int> dict)
    {
        // TODO: Check if enough resource to produce egg
        return requiredResourceList.HasEnoughQuantity;
    }

    private void ValidateProductAt()
    {
        if (CurrentProduct is null) return;

        CurrentProduct.buttonAdd.gameObject.SetActive(false);
        producingProgress.gameObject.SetActive(false);

        requiredResourceList.gameObject.SetActive(false);
        productBtn.gameObject.SetActive(false);
        claimBtn.gameObject.SetActive(false);
        skipBtn.gameObject.SetActive(false);

        switch (CurrentProduct.State)
        {
            case FrameProductState.Progressing:
            {
                skipBtn.gameObject.SetActive(true);
                producingProgress.gameObject.SetActive(true);

                producingProgress.onComplete = () =>
                {
                    CurrentProduct.State = FrameProductState.Claimable;
                    ValidateProductAt();
                };
                var currentProductionKey = BuildingData.Resources.Keys.ToList().Find((rsKey) =>
                    rsKey.Contains($"{CurrentProduct.Id}.{CurrentProduct.SlotPosition}"));
                producingProgress.productTaskData = BuildingData.Resources[currentProductionKey];
                
                return;
            }
            case FrameProductState.Init:
            {
                requiredResourceList.gameObject.SetActive(true);
                productBtn.gameObject.SetActive(true);
                return;
            }
            case FrameProductState.Claimable:
            {
                skipBtn.gameObject.SetActive(false);
                OnFrameClaimable(CurrentProduct);
                return;
            }
            default:
            {
                CurrentProduct.SetProduct(false);
                CurrentProduct.buttonAdd.gameObject.SetActive(true);
                break;
            }
        }
    }
    
    private async void OnFrameClaimable(FrameProductItem frameProductItem)
    {
        
        var recipe = recipeList.FirstOrDefault((item) => item?.id == frameProductItem.Id);
        if (recipe == null) return;
        
        if (recipe.autoClaim)
        {
            if (frameProductItem != null)
            {
                if (frameProductItem.ProductProgress != null)
                {
                    await ServerController.Instance.RpcClient.StopProduceToMap(
                        Common.gameConfig.Session,
                        BuildingData.Id,
                        BuildingData.Slot,
                        frameProductItem.ProductProgress.taskResourceId,
                        1,
                        frameProductItem.ProductProgress.slotPosition
                    );
                }
                await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);
            }
        }
        else
        {
            claimBtn.gameObject.SetActive(true);
        }
    }

    public void ProduceAction()
    {
        _throttle.Run(Produce, 1);
    }

    private async void Produce()
    {
        ProductLoader.SetActive(true);

        // Produce the egg
        try
        {
            var result = await ServerController.Instance.RpcClient.StartProduceToMap(
                Common.gameConfig.Session,
                BuildingData.Id,
                BuildingData.Slot,
                SelectingRecipe.ProductRecipe.id,
                1,
                pagination.CurrentPage + POSITION_OFFSET
            );

            // SelectingRecipe = null;
            await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);

        }
        catch (Exception e)
        {
            Logger.Exception(e);
            ModalController.Instance.ShowAlert("Oops", "Something went wrong!!\nPlease try again later.");

        }

        ProductLoader.SetActive(false);

    }
    public void Claim()
    {

        _throttle.Run(async () =>
        {
            ProductLoader.SetActive(true);
            try
            {

                if (BuildingData == null || CurrentProduct?.ProductProgress == null)
                {
                    ProductLoader.SetActive(false);
                    return;
                }

                var buildingId = BuildingData.Id;
                var buildingSlot = BuildingData.Slot;
                var slotPosition = CurrentProduct.ProductProgress.slotPosition;
                var taskResourceId = CurrentProduct.ProductProgress.taskResourceId;

                //reload resource to make sure data collect correctly
                await BaseBuildingController.ReloadBuildingById(buildingId);

                var productName = CurrentProduct.GetProductName();

                // Sequential RPCs to avoid racing on the same building slot
                await ServerController.Instance.RpcClient.CollectResources(
                    Common.gameConfig.Session,
                    buildingId,
                    slotPosition
                );
                await ServerController.Instance.RpcClient.StopProduceToMap(
                    Common.gameConfig.Session,
                    buildingId,
                    buildingSlot,
                    taskResourceId,
                    1,
                    slotPosition
                );

                // await BaseBuildingController.Reload();
                await BaseBuildingController.ReloadBuildingByIdAndResources(buildingId);

                // ModalController.Instance.ShowAlert("Congratulation", $"You got an <color=#D5AC6C>{productName}</color>.", okText: "OK", backdropType: ModalBackdropType.DarkOverlay, shouldAnimate: false);

            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
            ProductLoader.SetActive(false);
        }, 1);


    }

    private void ShowLoading(bool isShow = true)
    {
        ProductLoader.SetActive(isShow);
        RecipeListLoader.SetActive(isShow);
    }

    private void ShowSlotAtIndex(int slotIndex = -1, bool isReload = false)
    {

        if (slotIndex == -1) slotIndex = pagination.CurrentPage;

        if (slotIndex >= _totalProductSlot) slotIndex = _totalProductSlot - 1;
        if (slotIndex < 0) slotIndex = 0;


        JumpToSlot(slotIndex, isReload);
        pagination.SetPage(slotIndex);
        ValidatePagination();
        ValidateProductAt();
    }


    public void RefreshUI(bool isFirstRender = false)
    {
        if (!gameObject.activeSelf) return;
        if (string.IsNullOrEmpty(BuildingInstanceId)) return;

        RenderProducts(isFirstRender);
    }

    private void SpeedUpWithResource()
    {
        ModalController.Instance.ShowAlert("Yo...", "Don't u have any patience?");
    }

    private void SpeedUpWithAds()
    {
        ModalController.Instance.ShowAlert("Error", "No ads right now, try again later.");
    }
    
    private async Task ValidateFrames()
    {
        var needRefresh = false;
        var eggProductIdTemplate = "R-";
        
        foreach (var resourceTask in BuildingData.Resources)
        {
            if (resourceTask.Key.Contains(eggProductIdTemplate))
            {
                if (DateTime.Now.Subtract(DateTime.Parse(resourceTask.Value.EndTime)).TotalSeconds > 0)
                {
                    var resourceKeyData = BuildingResourceKeyData.FromString(resourceTask.Key);

                    await ServerController.Instance.RpcClient.StopProduceToMap(
                        Common.gameConfig.Session,
                        BuildingData.Id,
                        BuildingData.Slot,
                        resourceKeyData.resourceId,
                        1,
                        resourceTask.Value.Position
                    );
                    
                    needRefresh = true;
                }
            }
        }

        if (needRefresh)
        {
            await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);

        }
    }
    #region Load object from addressable

    private void LoadModals()
    {
        Common.LoadObject(SkipProgressPopupReference,(modal) => _skipProgressPopupPrefab = modal);
    }
    private void ReleaseModals()
    {
        Common.ReleaseObject(SkipProgressPopupReference);
        
    }
    #endregion
    [Button]
    public void OnSkipBtnClicked()
    {
        ModalController.Instance.OpenModal(_skipProgressPopupPrefab, modalObj =>
        {
            if (!modalObj.TryGetComponent(out SkipProductionModal c)) return;
            SkipProductionModal.SkipProgressData data = new()
            {
                userResourceId = BuildingData.Id,
                slot = BuildingData.Slot,
                property = productItemList[pagination.CurrentPage].Id,
                position = pagination.CurrentPage + POSITION_OFFSET,
                quantity = 1,
            };
            c.OnPopupShowed(SkipProductionModal.ProductSkippingType.FrameProducing, data, 
                () => producingProgress.TimeRemaining.TotalSeconds, null, producingProgress);
        }, backdropType: ModalBackdropType.None);
    }
}