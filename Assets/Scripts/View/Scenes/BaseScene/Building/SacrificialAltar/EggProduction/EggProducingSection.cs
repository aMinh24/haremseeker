using UnityEngine;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.UI;
using Newtonsoft.Json;
using HaremSeeker.Offline;
using NaughtyAttributes;
using UnityEngine.AddressableAssets;

public class EggProducingSection : MonoBehaviour
{
    [Button]
    private void TestAction()
    {
        print("hello");
    }

    public GameObject RecipeListLoader;
    public GameObject ProductLoader;
    public EggProductItem eggItemTemplate;
    public List<EggProductItem> eggItemList;

    private bool IsNavigating
    {
        get => eggItemList.FirstOrDefault()?.IsMoving ?? false;
    }
    public Transform eggItemParentTF;
    public RecipeCard recipeCardTemplate;
    public List<RecipeCard> recipeCardList;
    public RecipeCard _selectingRecipe;
    public RecipeCard selectingRecipe{
        get{
            return _selectingRecipe;
        }
        set{
            _selectingRecipe = value;
            OnSelectingRecipeStateChange();
        }
    }

    public List<BuildingProduct> recipeList;
    public Transform recipeListTF;
    public PageNavigation navigation;
    public Pagination pagination;
    // public ProductProgressingSection productProgressingSection;
    public ProducingProgress producingProgress;
    public Button productBtn;
    public Button claimBtn;
    public Button skipBtn;
    public RequiredResourceList requiredResourceList;
    public EggProductItem CurrentEgg => eggItemList.ElementAtOrDefault(pagination.CurrentPage);

    public GameObject buildingInfoPopup;
    
    [HideInInspector]
    public string BuildingInstanceId;
    private RpcResource BuildingData =>
        Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;


    private float EGG_ANCHORED_OFFSET_X = 747;
    private int POSITION_OFFSET = 1;

    private int _totalEggSlot = 4;

    public List<GameObject> EggSpineList = new List<GameObject>(5) { };
    
    private readonly Throttle _throttle = new Throttle(1);
    private readonly Debounce _reloadDebounce = new Debounce();

    private bool _isFirstRender = true;
    private bool _isInit = true;
    private bool _recipeRendered = false;
    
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
            if (CurrentEgg.State == EggProductState.Init)
            {
                CancelInitNewProduct();
            }

            if (IsNavigating) return;
            ShowSlotAtIndex(pagination.CurrentPage + step);
        };
        LoadModals();
    }
    private void OnDestroy()
    {
        ReleaseModals();
    }
    private void OnEnable()
    {
        if (_isInit) return;

        RefreshUI();
    }
    
    private void Start()
    {
        requiredResourceList.gameObject.SetActive(false);
        RefreshUI();
        _isInit = false;
    }
    
    public void PopUpBuildingInfo()
    {
        buildingInfoPopup.SetActive(true);
    }

    private void RenderEggRecipes()
    {
        if (BuildingData == null || string.IsNullOrEmpty(BuildingData.Properties)) return;
        var buildingProps = JsonConvert.DeserializeObject<BuildingProperty>(BuildingData.Properties);
        if (buildingProps?.productRecipe == null) return;
        
        recipeList = new List<BuildingProduct>();
        
        foreach (var key in buildingProps.productRecipe.Keys)
        {
            if (HachingEggController.IsUnitEgg(key)) continue;
            var product = BuildingProduct.FromProductRecipe(key, buildingProps.productRecipe[key]);
            if (product == null) continue;
            recipeList.Add(product);
        }

        recipeList.ForEach(item =>
        {
            var element = HachingEggController.GetElementTypeByEggId(item.id);

            var existed = recipeCardList.Find(recipeCard => recipeCard.ProductRecipe.id == item.id);
            if (existed != null)
            {
                existed.Render(
                    element,
                    Common.GetResourceName(item.id) ?? item.name,
                    item.productionTime,
                    GetDictFromResourceInputList(item.resources),
                    item,
                    BuildingData
                );
            }
            else
            {
                var recipeCard = Instantiate(recipeCardTemplate, recipeListTF);
                recipeCard.gameObject.SetActive(true);
                recipeCard.Render(
                    element,
                    Common.GetResourceName(item.id) ?? item.name,
                    item.productionTime,
                    GetDictFromResourceInputList(item.resources),
                    item,
                    BuildingData
                );
                
                recipeCard.OnSelect = () => SelectRecipe(recipeCard);
                recipeCardList.Add(recipeCard);
            }
        });

        if (recipeListTF is RectTransform recipeRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(recipeRect);
        }
    }
    
    private void RenderProducingEggs()
    {
        // Get available production slot
        var slotCount = 3;
        var maxSlotCount = 4;

        // Logger.Info("Get busy slot");
        var producingEggs = new List<BuildingProductProgress>();

        if (BuildingData == null) return;
        // Get current producing eggs
        if (BuildingData.Resources != null)
        {
            foreach (var key in BuildingData.Resources.Keys)
            {
                var resourceKeyData = BuildingResourceKeyData.FromString(key);
                if (resourceKeyData == null || !HachingEggController.IsEgg(resourceKeyData.resourceId)) continue;

                var progressingResourceData = BuildingData.Resources[key];
                var product = new BuildingProductProgress
                {
                    taskResourceId = resourceKeyData.resourceId,
                    endTime = DateTime.Parse(progressingResourceData.EndTime),
                    startTime = DateTime.Parse(progressingResourceData.StartTime),
                    slotPosition = progressingResourceData.Position
                };
                producingEggs.Add(product);
            }
        }

        // Get finished production eggs
        // Logger.Info("Get finished slot");
        if (BuildingData.PendingResources != null)
        {
            foreach (var key in BuildingData.PendingResources.Keys)
            {
                var resourceKeyData = BuildingResourceKeyData.FromString(key);
                if (resourceKeyData == null || !HachingEggController.IsEgg(resourceKeyData.resourceId)) continue;

                var product = producingEggs.FirstOrDefault(x => x.slotPosition == resourceKeyData.position);
                if (product is null) continue;
                product.acquiredResourceId = resourceKeyData.resourceId;
                product.acquiredResourceQuantity = BuildingData.PendingResources[key];
            }
        }

        if (BuildingData.PendingFailResources != null)
        {
            foreach (var key in BuildingData.PendingFailResources.Keys)
            {
                var resourceKeyData = BuildingResourceKeyData.FromString(key);
                if (resourceKeyData == null || !HachingEggController.IsEgg(resourceKeyData.resourceId)) continue;

                var product = producingEggs.FirstOrDefault(x => x.slotPosition == resourceKeyData.position);
                if (product is null) continue;
                product.acquiredResourceId = resourceKeyData.resourceId;
                product.acquiredResourceQuantity = BuildingData.PendingFailResources[key];
                product.isFailProduce = true;
            }
        }




        // Sort by ascending position 
        producingEggs.Sort((a, b) => a.slotPosition.CompareTo(b.slotPosition));

        // Render pagination
        
        if (_isFirstRender)
        {
            pagination.gameObject.SetActive(true);
            pagination.Render(maxSlotCount);
            
            Common.setObjOpacity(pagination.gameObject,0f);
        }

        _isFirstRender = false;

        // Go to first product slot
        // print($"producingEggs {producingEggs.Count}");
        RenderProgressingProducts(producingEggs, slotCount, maxSlotCount);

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
        for (var i = 0; i < eggItemList.Count; i++)
        {
            eggItemList[i].IsSelected = i == pagination.CurrentPage;
            if (step > 0)
            {
                eggItemList[i].moveLeft(Math.Abs(step));
            }
            else
            {
                eggItemList[i].moveRight(Math.Abs(step));
            }
        }
    }

    private void JumpToSlot(int index = 0, bool isReload = false)
    {

        var step = index - pagination.CurrentPage;

        if (isReload) step = index;

        for (var i = 0; i < eggItemList.Count; i++)
        {
            eggItemList[i].IsSelected = i == index;

            if (step > 0)
            {
                eggItemList[i].moveLeft(Math.Abs(step), !isReload);
            }
            else
            {
                eggItemList[i].moveRight(Math.Abs(step), !isReload);
            }
        }
    }



    private void RenderProgressingProducts(
        List<BuildingProductProgress> producingResources,
        int slotCount = 1,
        int maxSlotCount = 1
    )
    {
        for (var i = 0; i < _totalEggSlot; i++)
        {
            var slot = CreateEggSlot(i);
            if (eggItemList.Count == 1) slot.IsSelected = true;

            if (producingResources.Count == 0)
            {
                slot.ProductProgress = null;
                continue;
            }

            var productProgress = producingResources.FirstOrDefault(x => x.slotPosition == slot.SlotPosition);
            
            print($"slot:{i} SlotPosition:{slot.SlotPosition} {JsonConvert.SerializeObject(productProgress)}");
            
            slot.ProductProgress = productProgress;
            
            if (productProgress is null)
            {
                continue;
            }

            // print($"productProgress.taskResourceId: {productProgress.taskResourceId}");
            var resource = Common.gameConfig.ServerResources.FirstOrDefault(r => r.Id == productProgress.taskResourceId || r.ResourceId == productProgress.taskResourceId);
            if (resource == null) continue;

            slot.Id = resource.ResourceId ?? resource.Id;
            var element = HachingEggController.GetElementTypeByEggId(slot.Id);
            
            var elementIdx = Mathf.Clamp((int)element, 0, Math.Max(0, EggSpineList.Count - 1));
            if (EggSpineList.Count > 0) slot.SetEgg(EggSpineList[elementIdx], element);
        }
    }

    private EggProductItem CreateEggSlot(int index = -1)
    {
        EggProductItem controller = null;
        if (eggItemList.ElementAtOrDefault(index) != null)
        {
            controller = eggItemList[index];
        }
        else
        {
            controller = Instantiate(eggItemTemplate, eggItemParentTF);
            controller.SlotPosition = index + 1;
            eggItemList.Add(controller);
            index = eggItemList.Count - 1;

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

        print("InitNewProduct");

        var slotIndex = GetFirstInitSlotIndex();

        if (slotIndex < 0)
        {
            print("Hello!!");
            ModalController.Instance.ShowAlert(title: LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), 
                message: LanguageKeys.SacrAltaEggDialogErrorOutOfSlotProduceEggMsg.Text(),
                shouldAnimate: false,
                backdropType: ModalBackdropType.DarkOverlay);    
            
            // ModalController.Instance.ShowAlert("Out of slot", "There is no slot available to produce egg!", okText: "OK",
            //     shouldAnimate: false,
            //     backdropType: ModalBackdropType.DarkOverlay);
            return;
        };

        JumpToSlot(slotIndex);
        pagination.SetPage(slotIndex);
        ValidatePagination();
        CurrentEgg.State = EggProductState.Init;
        ValidateProductAt();

        // Select first recipe
        if (shouldSelectFirstRecipe)
        {
            recipeCardList.FirstOrDefault()?.Select();
        }
    }

    private int GetFirstInitSlotIndex()
    {
        return eggItemList.FindIndex(item => item.State == EggProductState.Idle);
    }

    private void CancelInitNewProduct()
    {
        CurrentEgg.State = EggProductState.Idle;
        CurrentEgg.SetEgg(false);
        ValidateProductAt();
        // selectingRecipe = null;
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
        if (CurrentEgg == null) return;
        if (CurrentEgg.State != EggProductState.Init)
        {

            var slotIndex = GetFirstInitSlotIndex();

            if (slotIndex < 0)
            {

                ModalController.Instance.ShowAlert(title: LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), 
                    message: LanguageKeys.SacrAltaEggDialogErrorOutOfSlotProduceEggMsg.Text() ,
                    shouldAnimate: false,
                    backdropType: ModalBackdropType.DarkOverlay);    
                // ModalController.Instance.ShowAlert("Out of slot", "There is no slot available to produce egg!", okText: "OK",
                //     shouldAnimate: false,
                //     backdropType: ModalBackdropType.DarkOverlay);
                return;
            };

            InitNewProduct(false);
        }

        selectingRecipe = recipeCard;
        var element = HachingEggController.GetElementTypeByEggId(selectingRecipe.ProductRecipe.id);
        CurrentEgg.SetEgg(EggSpineList.ElementAt((int)element),element, true);

        var dict = GetDictFromResourceInputList(recipeCard.ProductRecipe.resources);
        requiredResourceList.Render(dict);

        productBtn.interactable = CanProduceEgg(dict);
    }

    private void OnSelectingRecipeStateChange(){
        foreach(var recipeCardItem in recipeCardList){
            recipeCardItem.IsSelecting =  recipeCardItem.ProductRecipe.id == selectingRecipe?.ProductRecipe?.id;
        }
    }

    private bool CanProduceEgg(Dictionary<string, int> dict)
    {
        return requiredResourceList.HasEnoughQuantity;
    }

    private void ValidateProductAt()
    {
        if (CurrentEgg is null) return;

        var currentEggState = CurrentEgg.State;


        if (CurrentEgg.buttonAdd != null) CurrentEgg.buttonAdd.gameObject.SetActive(false);
        if (producingProgress != null) producingProgress.gameObject.SetActive(false);
        if (skipBtn != null) skipBtn.gameObject.SetActive(false);
        if (requiredResourceList != null) requiredResourceList.gameObject.SetActive(false);

        if (productBtn != null) productBtn.gameObject.SetActive(false);
        if (claimBtn != null) claimBtn.gameObject.SetActive(false);

        switch (currentEggState)
        {
            case EggProductState.Progressing:
                {
                    if (producingProgress != null)
                    {
                        producingProgress.gameObject.SetActive(true);
                        producingProgress.onComplete = () =>
                        {
                            CurrentEgg.State = EggProductState.Claimable;
                            ValidateProductAt();
                        };
                    }
                    if (skipBtn != null) skipBtn.gameObject.SetActive(true);
                    
                    var currentProductionKey = BuildingData?.Resources?.Keys.ToList().Find((rsKey) => rsKey.Contains($"{CurrentEgg.Id}.{CurrentEgg.ProductProgress.slotPosition}"));
                    if (producingProgress != null && !string.IsNullOrEmpty(currentProductionKey))
                    {
                        producingProgress.productTaskData = BuildingData.Resources[currentProductionKey];
                    }
                    return;
                }
            case EggProductState.Init:
                {
                    if (requiredResourceList != null) requiredResourceList.gameObject.SetActive(true);
                    if (productBtn != null) productBtn.gameObject.SetActive(true);
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                    return;
                }
            case EggProductState.Fail:
                {
                    if (claimBtn != null) claimBtn.gameObject.SetActive(true);
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                    return;
                }
            case EggProductState.Claimable:
                {
                    OnEggClaimable(CurrentEgg);
                    return;
                }
            default:
                {
                    CurrentEgg.SetEgg(false);
                    if (CurrentEgg.buttonAdd != null) CurrentEgg.buttonAdd.gameObject.SetActive(true);
                    break;
                }
        }
    }
    
    private async Task ValidateEggs()
    {
        var needRefresh = false;
        var eggProductIdTemplate = "R-";
        
        if (BuildingData?.Resources == null) return;
        foreach (var resourceTask in BuildingData.Resources)
        {
            if (resourceTask.Key.Contains(eggProductIdTemplate))
            {
                if (DateTime.TryParse(resourceTask.Value.EndTime, out var endTime) && DateTime.Now.Subtract(endTime).TotalSeconds > 0)
                {
                    var resourceKeyData = BuildingResourceKeyData.FromString(resourceTask.Key);
                    if (resourceKeyData == null) continue;
                    Logger.Info("Stop egg debug " + JsonConvert.SerializeObject(resourceKeyData));

                    await ServerController.Instance.Rpc.StopProduceToMap(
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

    private async void OnEggClaimable(EggProductItem eggProductItem)
    {
        var eggRecipe = recipeList.FirstOrDefault((item) => item?.id == eggProductItem.Id);
        if (eggRecipe == null) return;
        
        if (eggRecipe.autoClaim)
        {
            // if production task still exist
            if (eggProductItem != null)
            {
                if (eggProductItem.ProductProgress != null)
                {                
                    await ServerController.Instance.Rpc.StopProduceToMap(
                        Common.gameConfig.Session,
                        BuildingData.Id,
                        BuildingData.Slot,
                        eggProductItem.ProductProgress.taskResourceId,
                        1,
                        eggProductItem.ProductProgress.slotPosition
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
        _throttle.Run(async () =>
        {
            await Produce();
        }, 1);
    }
    
    // Produce the egg
    private async Task Produce()
    {
        try
        {
            await ServerController.Instance.Rpc.StartProduceToMap(
                Common.gameConfig.Session,
                BuildingData.Id,
                BuildingData.Slot,
                selectingRecipe.ProductRecipe.id,
                1,
                pagination.CurrentPage + POSITION_OFFSET
            );

            // selectingRecipe = null;
            await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);

        }
        catch (Exception e)
        {
            Logger.Exception(e);
            ModalController.Instance.ShowAlert("Oops", "Something went wrong!!\nPlease try again later.");
        }
    }
    
    public void ClaimAction()
    {
        _throttle.Run(async () =>
        {
            var start = DateTime.Now;

            await ClaimEgg();
        }, 1);
    }
    
    public async Task ClaimEgg()
    {
        try
        {
            var eggName = CurrentEgg.GetEggName();
            var isFailProduce = CurrentEgg.ProductProgress.isFailProduce;

            await Task.WhenAll(
                ServerController.Instance.Rpc.CollectResources(
                Common.gameConfig.Session,
                BuildingData.Id,
                CurrentEgg.ProductProgress.slotPosition
                ),
                ServerController.Instance.Rpc.StopProduceToMap(
                    Common.gameConfig.Session,
                    BuildingData.Id,
                    BuildingData.Slot,
                    CurrentEgg.ProductProgress.taskResourceId,
                    1,
                    CurrentEgg.ProductProgress.slotPosition
                )
            );

            await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);

            if (isFailProduce)
            {
                ModalController.Instance.ShowAlert(LanguageKeys.SacrAltaEggDialogClaimErrorEggTitle.Text(),
                    LanguageKeys.SacrAltaEggDialogClaimErrorEggMsg.Text().Replace("[EGG-NAME]", eggName), okText:  LanguageKeys.CommonOkBtn.Text(),
                    backdropType: ModalBackdropType.DarkOverlay, shouldAnimate: false);
            }

        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }
    
    private void ShowSlotAtIndex(int slotIndex = -1, bool isReload = false)
    {

        if (slotIndex == -1) slotIndex = pagination.CurrentPage;

        if (slotIndex >= _totalEggSlot) slotIndex = _totalEggSlot - 1;
        if (slotIndex < 0) slotIndex = 0;

        JumpToSlot(slotIndex, isReload);
        pagination.SetPage(slotIndex);
        ValidatePagination();
        ValidateProductAt();
    }
    
    public async void RefreshUI(bool isShowLoading = false)
    {
        if (!gameObject.activeSelf) return;
        if (string.IsNullOrEmpty(BuildingInstanceId)) return;
        
        if(isShowLoading) ShowLoading();
        
        RenderEggRecipes();

        if (_isInit)
        {
            await ValidateEggs();
        }
        
        var callback = new Action(() =>
        {
            RenderProducingEggs();
            
            if(isShowLoading) ShowLoading(false);
            
        });
        
        if (_isFirstRender)
        {
            _throttle.Run(callback, 0.3f);
        }
        else
        {
            callback.Invoke();
            // _reloadDebounce.Run(callback, 0.3f, this);    
        }
    }

    private void SpeedUpWithResource()
    {
        ModalController.Instance.ShowAlert("Yo...", "Don't u have any patience?");
    }

    private void SpeedUpWithAds()
    {
        ModalController.Instance.ShowAlert("Error", "No ads right now, try again later.");
    }
    
    private void ShowLoading(bool isShow = true)
    {
        ProductLoader.SetActive(isShow);
        if(!isShow) return;
        try
        {
            ProductLoader.GetComponent<Canvas>().sortingLayerName = "RewardSubscenes";
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }
    #region Load object from addressable

    private void LoadModals()
    {
        if (SkipProgressPopupReference != null && SkipProgressPopupReference.RuntimeKeyIsValid())
        {
            Common.LoadObject(SkipProgressPopupReference,(modal) => _skipProgressPopupPrefab = modal);
        }
    }
    private void ReleaseModals()
    {
        if (SkipProgressPopupReference != null && SkipProgressPopupReference.RuntimeKeyIsValid())
        {
            Common.ReleaseObject(SkipProgressPopupReference);
        }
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
                property = eggItemList[pagination.CurrentPage].Id,
                position = pagination.CurrentPage + POSITION_OFFSET,
                quantity = 1,
            };
            c.OnPopupShowed(SkipProductionModal.ProductSkippingType.EggProducing, data,
                () => producingProgress.TimeRemaining.TotalSeconds, null, producingProgress);
        }, backdropType: ModalBackdropType.None);
    }
}