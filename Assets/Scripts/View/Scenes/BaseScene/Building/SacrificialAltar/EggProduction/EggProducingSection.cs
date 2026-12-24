using UnityEngine;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.UI;
using Newtonsoft.Json;
using NaughtyAttributes;
using UnityEngine.AddressableAssets;
using HaremSeeker.Contracts;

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
    public EggProductItem CurrentEgg => pagination != null && eggItemList != null ? eggItemList.ElementAtOrDefault(pagination.CurrentPage) : null;

    public GameObject buildingInfoPopup;
    
    [HideInInspector]
    public string BuildingInstanceId;
    private RpcResource BuildingData
    {
        get
        {
            var buildingsOnMap = Common.gameConfig?.GameStorage?.BuildingsOnMap;
            if (buildingsOnMap == null || string.IsNullOrEmpty(BuildingInstanceId)) return null;
            return buildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;
        }
    }

    private float EGG_ANCHORED_OFFSET_X = 747;
    private int POSITION_OFFSET = 1;

    private int _totalEggSlot = 4;

    public List<GameObject> EggSpineList = new List<GameObject>(5) { };
    
    private readonly Throttle _throttle = new Throttle(1);
    private readonly Debounce _reloadDebounce = new Debounce();

    private bool _isFirstRender = true;
    private bool _isInit = true;
    private bool _recipeRendered = false;
    private bool _isProducing = false;
    private bool _isClaiming = false;

    private static BuildingProperty TryDeserializeBuildingProperty(string properties)
    {
        var raw = properties?.Trim();
        if (string.IsNullOrEmpty(raw) || !raw.StartsWith("{")) return null;
        try
        {
            return JsonConvert.DeserializeObject<BuildingProperty>(raw);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"EggProducingSection: failed to parse BuildingProperty: {e.Message}");
            return null;
        }
    }
    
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
            if (CurrentEgg?.State == EggProductState.Init)
            {
                CancelInitNewProduct();
            }

            if (IsNavigating || pagination == null) return;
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
        var buildingData = BuildingData;
        if (buildingData == null) return;
        var buildingProps = TryDeserializeBuildingProperty(buildingData.Properties);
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

            var existed = recipeCardList.Find(recipeCard => recipeCard?.ProductRecipe != null && recipeCard.ProductRecipe.id == item.id);
            if (existed != null)
            {
                existed.Render(
                    element,
                    Common.GetResourceName(item.id) ?? item.name,
                    item.productionTime,
                    GetDictFromResourceInputList(item.resources),
                    item,
                    buildingData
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
                    buildingData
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
                if (progressingResourceData == null) continue;
                var startTime = DateTime.TryParse(progressingResourceData.StartTime, out var parsedStart)
                    ? parsedStart
                    : Common.gameConfig.ServerTime;
                var endTime = DateTime.TryParse(progressingResourceData.EndTime, out var parsedEnd)
                    ? parsedEnd
                    : Common.gameConfig.ServerTime;
                var product = new BuildingProductProgress
                {
                    taskResourceId = resourceKeyData.resourceId,
                    endTime = endTime,
                    startTime = startTime,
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
        
        if (_isFirstRender && pagination != null)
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
        if (navigation == null || pagination == null) return;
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
            var resource = Common.gameConfig?.ServerResources?.FirstOrDefault(r => r != null && (r.Id == productProgress.taskResourceId || r.ResourceId == productProgress.taskResourceId));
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
        if (CurrentEgg == null) return;
        CurrentEgg.State = EggProductState.Idle;
        CurrentEgg.SetEgg(false);
        ValidateProductAt();
        // selectingRecipe = null;
    }

    private Dictionary<string, int> GetDictFromResourceInputList(List<ProductInputResource> resources)
    {
        var quantityByResourceId = new Dictionary<string, int>();
        if (resources == null) return quantityByResourceId;
        foreach (var resource in resources)
        {
            if (resource == null || string.IsNullOrEmpty(resource.id)) continue;
            quantityByResourceId[resource.id] = resource.quantity;
        }
        return quantityByResourceId;
    }

    private void SelectRecipe(RecipeCard recipeCard)
    {
        if (CurrentEgg == null || recipeCard?.ProductRecipe == null) return;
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
        if (EggSpineList != null && EggSpineList.Count > 0)
        {
            var elementIdx = Mathf.Clamp((int)element, 0, EggSpineList.Count - 1);
            CurrentEgg.SetEgg(EggSpineList[elementIdx], element, true);
        }

        var dict = GetDictFromResourceInputList(recipeCard.ProductRecipe.resources);
        if (requiredResourceList != null) requiredResourceList.Render(dict);

        if (productBtn != null) productBtn.interactable = CanProduceEgg(dict);
    }

    private void OnSelectingRecipeStateChange(){
        foreach(var recipeCardItem in recipeCardList){
            if (recipeCardItem?.ProductRecipe == null) continue;
            recipeCardItem.IsSelecting =  recipeCardItem.ProductRecipe.id == selectingRecipe?.ProductRecipe?.id;
        }
    }

    private bool CanProduceEgg(Dictionary<string, int> dict)
    {
        return requiredResourceList != null && requiredResourceList.HasEnoughQuantity;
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
                            if (CurrentEgg == null) return;
                            CurrentEgg.State = EggProductState.Claimable;
                            ValidateProductAt();
                        };
                    }
                    if (skipBtn != null) skipBtn.gameObject.SetActive(true);

                    if (CurrentEgg.ProductProgress != null && BuildingData?.Resources != null)
                    {
                        var currentProductionKey = BuildingData.Resources.Keys.ToList().Find((rsKey) => rsKey.Contains($"{CurrentEgg.Id}.{CurrentEgg.ProductProgress.slotPosition}"));
                        if (producingProgress != null && !string.IsNullOrEmpty(currentProductionKey) && BuildingData.Resources.TryGetValue(currentProductionKey, out var taskData))
                        {
                            producingProgress.productTaskData = taskData;
                        }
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
        
        if (BuildingData?.Resources == null || ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null) return;
        foreach (var resourceTask in BuildingData.Resources)
        {
            if (resourceTask.Value != null && !string.IsNullOrEmpty(resourceTask.Key) && resourceTask.Key.Contains(eggProductIdTemplate))
            {
                if (DateTime.TryParse(resourceTask.Value.EndTime, out var endTime) && DateTime.Now.Subtract(endTime).TotalSeconds > 0)
                {
                    var resourceKeyData = BuildingResourceKeyData.FromString(resourceTask.Key);
                    if (resourceKeyData == null) continue;
                    Logger.Info("Stop egg debug " + JsonConvert.SerializeObject(resourceKeyData));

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

    private async void OnEggClaimable(EggProductItem eggProductItem)
    {
        try
        {
            if (eggProductItem == null || recipeList == null) return;
            var eggRecipe = recipeList.FirstOrDefault((item) => item?.id == eggProductItem.Id);
            if (eggRecipe == null) return;

            if (eggRecipe.autoClaim)
            {
                var buildingData = BuildingData;
                if (buildingData == null || ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null) return;
                // if production task still exist
                if (eggProductItem.ProductProgress != null)
                {
                    await ServerController.Instance.RpcClient.StopProduceToMap(
                        Common.gameConfig.Session,
                        buildingData.Id,
                        buildingData.Slot,
                        eggProductItem.ProductProgress.taskResourceId,
                        1,
                        eggProductItem.ProductProgress.slotPosition
                    );
                }
                await BaseBuildingController.ReloadBuildingByIdAndResources(buildingData.Id);
            }
            else
            {
                if (claimBtn != null) claimBtn.gameObject.SetActive(true);
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    public void ProduceAction()
    {
        if (_isProducing) return;
        _throttle.Run(async () =>
        {
            await Produce();
        }, 1);
    }

    // Produce the egg
    private async Task Produce()
    {
        if (_isProducing) return;
        var buildingData = BuildingData;
        if (buildingData == null || selectingRecipe?.ProductRecipe == null || pagination == null || ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null)
        {
            ModalController.Instance?.ShowAlert("Oops", "Something went wrong!!\nPlease try again later.");
            return;
        }

        _isProducing = true;
        if (productBtn != null) productBtn.interactable = false;
        var buildingId = buildingData.Id;
        var buildingSlot = buildingData.Slot;
        var recipeId = selectingRecipe.ProductRecipe.id;
        var slotPosition = pagination.CurrentPage + POSITION_OFFSET;

        try
        {
            var rs = await ServerController.Instance.RpcClient.StartProduceToMap(
                Common.gameConfig.Session,
                buildingId,
                buildingSlot,
                recipeId,
                1,
                slotPosition
            );

            if (!rs)
            {
                ModalController.Instance?.ShowAlert("Oops", "Something went wrong!!\nPlease try again later.");
                return;
            }

            // selectingRecipe = null;
            await BaseBuildingController.ReloadBuildingByIdAndResources(buildingId);

        }
        catch (Exception e)
        {
            Logger.Exception(e);
            ModalController.Instance?.ShowAlert("Oops", "Something went wrong!!\nPlease try again later.");
        }
        finally
        {
            _isProducing = false;
            if (productBtn != null) productBtn.interactable = true;
        }
    }

    public void ClaimAction()
    {
        if (_isClaiming) return;
        _throttle.Run(async () =>
        {
            await ClaimEgg();
        }, 1);
    }

    public async Task ClaimEgg()
    {
        if (_isClaiming) return;
        var buildingData = BuildingData;
        var currentEgg = CurrentEgg;
        var currentProgress = currentEgg?.ProductProgress;
        if (buildingData == null || currentEgg == null || currentProgress == null || ServerController.Instance?.RpcClient == null || Common.gameConfig?.Session == null)
        {
            ModalController.Instance?.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.DialogUnknownErrorMsg.Text());
            return;
        }

        _isClaiming = true;
        if (claimBtn != null) claimBtn.interactable = false;

        var buildingId = buildingData.Id;
        var buildingSlot = buildingData.Slot;
        var slotPosition = currentProgress.slotPosition > 0 ? currentProgress.slotPosition : currentEgg.SlotPosition;
        var taskResourceId = currentProgress.taskResourceId;
        var eggName = currentEgg.GetEggName();
        var isFailProduce = currentProgress.isFailProduce;

        try
        {
            // Sequential RPCs to avoid racing on the same building slot
            var collected = await ServerController.Instance.RpcClient.CollectResources(
                Common.gameConfig.Session,
                buildingId,
                slotPosition
            );

            var postList = await ServerController.Instance.RpcClient.ListResourceOnMap(
                Common.gameConfig.Session,
                new[] { buildingId }
            );
            var postCollectBuilding = postList?.FirstOrDefault(b => b != null && b.Id == buildingId);
            var hasActiveTaskForSlot = postCollectBuilding?.Resources != null &&
                postCollectBuilding.Resources.Any(kv =>
                    kv.Value != null &&
                    kv.Value.Position == slotPosition &&
                    (string.IsNullOrEmpty(taskResourceId) || (!string.IsNullOrEmpty(kv.Key) && kv.Key.StartsWith(taskResourceId, StringComparison.Ordinal))));

            if (hasActiveTaskForSlot)
            {
                await ServerController.Instance.RpcClient.StopProduceToMap(
                    Common.gameConfig.Session,
                    buildingId,
                    buildingSlot,
                    taskResourceId,
                    1,
                    slotPosition
                );
            }

            await BaseBuildingController.ReloadBuildingByIdAndResources(buildingId);

            if (!collected && !isFailProduce)
            {
                ModalController.Instance?.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.DialogUnknownErrorMsg.Text());
                return;
            }

            if (isFailProduce)
            {
                ModalController.Instance?.ShowAlert(LanguageKeys.SacrAltaEggDialogClaimErrorEggTitle.Text(),
                    LanguageKeys.SacrAltaEggDialogClaimErrorEggMsg.Text().Replace("[EGG-NAME]", eggName), okText:  LanguageKeys.CommonOkBtn.Text(),
                    backdropType: ModalBackdropType.DarkOverlay, shouldAnimate: false);
            }

        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        finally
        {
            _isClaiming = false;
            if (claimBtn != null) claimBtn.interactable = true;
        }
    }

    private void ShowSlotAtIndex(int slotIndex = -1, bool isReload = false)
    {
        if (pagination == null) return;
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

        try
        {
            RenderEggRecipes();

            if (_isInit)
            {
                await ValidateEggs();
            }

            RenderProducingEggs();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        finally
        {
            if (isShowLoading) ShowLoading(false);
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
        if (_skipProgressPopupPrefab == null || ModalController.Instance == null || BuildingData == null || pagination == null || CurrentEgg == null || producingProgress == null) return;
        ModalController.Instance.OpenModal(_skipProgressPopupPrefab, modalObj =>
        {
            if (modalObj == null || !modalObj.TryGetComponent(out SkipProductionModal c)) return;
            var currentEgg = CurrentEgg;
            var property = !string.IsNullOrEmpty(currentEgg?.Id)
                ? currentEgg.Id
                : currentEgg?.ProductProgress?.taskResourceId;
            if (BuildingData == null || string.IsNullOrEmpty(property)) return;
            SkipProductionModal.SkipProgressData data = new()
            {
                userResourceId = BuildingData.Id,
                slot = BuildingData.Slot,
                property = property,
                position = pagination.CurrentPage + POSITION_OFFSET,
                quantity = 1,
            };
            c.OnPopupShowed(SkipProductionModal.ProductSkippingType.EggProducing, data,
                () => producingProgress != null ? producingProgress.TimeRemaining.TotalSeconds : 0, null, producingProgress);
        }, backdropType: ModalBackdropType.None);
    }
}