using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Collections;
using System.Threading.Tasks;
using Newtonsoft.Json;
using HaremSeeker.Offline;
using NaughtyAttributes;

public class EggHatchingSection : MonoBehaviour
{
    public GameObject InventoryLoader;
    public GameObject ProgressingItemsLoader;
    public EggHatchingItem eggItemTemplate;
    public List<EggHatchingItem> eggItemList;
    public Transform eggItemParentTF;
    public EggProductTile eggTileTemplate;
    public Transform eggListTF;
    public List<EggProductTile> myEggs;
    public PageNavigation navigation;
    public Pagination pagination;
    public ProductProgressingSection productProgressingSection;
    public ProducingProgress producingProgress;
    public Button hatchBtn;
    public Button crackBtn;
    public Button claimBtn;
    public Button skipBtn;
    public RequiredResourceList requiredResourceList;

    public GameObject buildingInfoPopup;

    public EggHatchingItem CurrentEgg => eggItemList.ElementAtOrDefault(pagination.CurrentPage);
    public bool CurrentEggHasUnit => CurrentEgg.State == EggHatchingState.Crackable && CurrentEgg.ProductProgress.acquiredResourceId != null;
    private EggProductTile _currentEggInInventory = null;
    public EggProductTile CurrentEggInInventory
    {
        get => _currentEggInInventory;
        set
        {
            if (_currentEggInInventory != null)
            {
                _currentEggInInventory.IsSelected = false;
            }
            _currentEggInInventory = value;
            if (_currentEggInInventory == null) return;
            _currentEggInInventory.IsSelected = true;
        }
    }

    private int POSITION_OFFSET = 100;
    private float EGG_ANCHORED_OFFSET_X = 418;
    public bool IsNavigating
    {
        get => eggItemList.FirstOrDefault()?.IsMoving ?? false;
    }

    [HideInInspector]
    public string BuildingInstanceId;

    private RpcResource BuildingData
    {
        get
        {
            return Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;
        }
    }

    private int _totalEggSlot = 4;

    private readonly Throttle _throttle = new Throttle(1);

    private bool _isFirstRender = true;
    private bool _isInit = true;

    public Image leftBg;
    public Image rightBg;

    public Action OnRewardModalSpawned;
    public Action OnRewardModalCompleted;

    [Header("Skip resource progress")] 
    public GameObject skipProgressPopupPrefab;
    
    //===========================================    


    private void Awake()
    {
        // productProgressingSection.progressingText.text = "Hatching...";
        // productProgressingSection.speedUpButton1Text.text = "Hatch Instantly"; 
        // productProgressingSection.speedUpButton2Text.text = "Hatch Instantly"; 

        navigation.OnNavigation = (step) =>
        {

            if (CurrentEgg.State == EggHatchingState.Init)
            {
                CancelInitHatch();
            }
            
            print("hello" + IsNavigating);

            if (IsNavigating) return;

            ShowSlotAtIndex(pagination.CurrentPage + step);

            if (CurrentEggInInventory != null)
            {
                CurrentEggInInventory = null;
            }
        };
    }
    
    public void PopUpBuildingInfo()
    {
        buildingInfoPopup.SetActive(true);
    }

    private void OnEnable()
    {
        if (_isInit) return;
        
        RefreshUI();
    }
    
    private void Start()
    {
        RefreshUI(true);
        _isInit = false;
    }

    public void RefreshUI(bool isShowLoading = false)
    {
        print("egg hatch refresh");
        if (!gameObject.activeSelf) return;
        if (string.IsNullOrEmpty(BuildingInstanceId)) return;

        if(isShowLoading) ShowLoading();
        
        var callback = new Action(() =>
        {
            var producingEggs = GetProducingEggs();
            RenderEgg(producingEggs);
            GetHatchingEggs(producingEggs);
            if(isShowLoading) ShowLoading(false);
            print("hatching egg > RefreshUI");
            
        });

        if (_isFirstRender)
        {
            _throttle.Run(callback, 0.3f);
        }
        else
        {
            // _reloadDebounce.Run(callback, 0.3f, this);
            callback.Invoke();
        }
    }


    private void RenderEgg(List<BuildingProductProgress> producingEggs)
    {
        // Reset list 
        foreach (Transform child in eggListTF)
        {
            if (!child.gameObject.activeSelf) continue;
            Destroy(child.gameObject);
        }

        myEggs.Clear();



        InventoryLoader.SetActive(true);

        //Render eggs on left panel
        foreach (var item in producingEggs)
        {
            print($">>>> {item.taskResourceId}");
            var ownedEgg = CreateEggTile(new RpcResource
            {
                ResourceId = HachingEggController.GetEggIdFromUnitId(item.taskResourceId),
            });
            ownedEgg.ProductProgress = item;
        }

        GetInventoryEggs();
        InventoryLoader.SetActive(false);

    }

    private List<BuildingProductProgress> GetProducingEggs()
    {
        var producingEggs = new Dictionary<int, BuildingProductProgress>();
        var buildingData = BuildingData;
        if (buildingData == null) return new List<BuildingProductProgress>();
        if (buildingData.Resources != null)
        {
            foreach (var key in buildingData.Resources.Keys)
            {
                var resourceKeyData = BuildingResourceKeyData.FromString(key);
                if (resourceKeyData == null || !HachingEggController.IsUnitEgg(resourceKeyData.resourceId)) continue;

                var progressingResourceData = buildingData.Resources[key];
                var product = new BuildingProductProgress
                {
                    taskResourceId = resourceKeyData.resourceId,
                    endTime = DateTime.Parse(progressingResourceData.EndTime),
                    startTime = DateTime.Parse(progressingResourceData.StartTime),
                    slotPosition = progressingResourceData.Position
                };
                producingEggs[progressingResourceData.Position] = product;
            }
        }

        if (buildingData.PendingResources != null)
        {
            foreach (var key in buildingData.PendingResources.Keys)
            {
                var resourceKeyData = BuildingResourceKeyData.FromString(key);
                if (resourceKeyData == null || !HachingEggController.IsUnit(resourceKeyData.resourceId)) continue;
                
                var product = producingEggs.Values.FirstOrDefault(x => x.slotPosition == resourceKeyData.position);
                if (product is null) continue;
                product.acquiredResourceId = resourceKeyData.resourceId;
                product.acquiredResourceQuantity = buildingData.PendingResources[key];
            }
        }

        var sortedKeys = producingEggs.Keys.ToList();
        sortedKeys.Sort();

        return sortedKeys.Select(key => producingEggs[key]).ToList();
    }
    
    

    private void GetInventoryEggs()
    {
        var myResources = Common.gameConfig.GameStorage.Resources;

        foreach (var item in myResources.Values)
        {
            if (!HachingEggController.IsEgg(item.ResourceId)) continue;
            for (var i = 0; i < item.Count; i++)
            {
                CreateEggTile(item);
            }
        }
    }

    private EggProductTile CreateEggTile(RpcResource resource)
    {
        var controller = Instantiate(eggTileTemplate, eggListTF);
        controller.gameObject.SetActive(true);
        controller.Render(resource);
        controller.OnSelect = HandleOnSelectMyEgg;
        controller.OnFinished = EggHatchingDone;
        myEggs.Add(controller);
        return controller;
    }

    private void EggHatchingDone()
    {
        GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);
    }

    private void HandleOnSelectMyEgg(EggProductTile selectingItem)
    {
        CurrentEggInInventory = selectingItem;

        // Jump to current hatching egg
        var isHatching = selectingItem.ProductProgress?.slotPosition > -1;

        if (isHatching)
        {
            if (CurrentEgg.State == EggHatchingState.Init) CancelInitHatch();
            ShowSlotAtIndex(selectingItem.ProductProgress.slotPosition - POSITION_OFFSET - 1);
            return;
        }
        // Otherwise, start init
        // If current egg is being initialized, change egg/resource only
        if (CurrentEgg.State != EggHatchingState.Init)
        {
            InitHatch();
            return;
        }

        RenderSelectingEggForHatching();

    }

    private void RenderSelectingEggForHatching()
    {
        if (CurrentEggInInventory?.ResourceData == null || CurrentEgg == null) return;
        var building = BuildingData
                       ?? Common.gameConfig?.GameStorage?.Buildings?.Values.FirstOrDefault(item =>
                           item.ResourceId == HachingEggController.BuildingResourceId);
        if (building == null || string.IsNullOrEmpty(building.Properties)) return;
        var buildingProps = JsonConvert.DeserializeObject<BuildingProperty>(building.Properties);
        if (buildingProps?.productRecipe == null) return;
        var recipe = Common.GetValueOrDefault(
            buildingProps.productRecipe,
            GetEggUnitIdByEggId(CurrentEggInInventory.ResourceData.ResourceId)
        );
        if (recipe?.input == null || !recipe.input.TryGetValue("default", out var defaultInput) || defaultInput == null) return;

        // Render egg by elemental
        CurrentEgg.SetEgg(HachingEggController.GetElementTypeByEggId(CurrentEggInInventory.ResourceData.ResourceId), true);
        var dict = GetDictFromResourceInputList(defaultInput.resources);
        // Remove egg id (for unit recipe only)
        dict.Remove(CurrentEggInInventory.ResourceData.ResourceId);
        requiredResourceList.Render(dict);

        StartCoroutine(IE_RenderHatchButton(CanHatchEgg(dict)));
    }

    // to prevent UI flick
    private IEnumerator IE_RenderHatchButton(bool canInteract)
    {
        if (hatchBtn.interactable == canInteract) yield break;
        
        hatchBtn.gameObject.SetActive(false);
        
        yield return null;
        hatchBtn.interactable = canInteract;
        
        hatchBtn.gameObject.SetActive(true);
    }

    private int GetFirstInitializeSlotIndex()
    {
        return eggItemList.FindIndex(item => item.State == EggHatchingState.Idle);
    }

    private void GetHatchingEggs(List<BuildingProductProgress> producingEggs)
    {
        // Get available production slot
        const int maxSlotCount = 4;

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
        RenderProgressingProducts(producingEggs);


        ShowSlotAtIndex(isReload: true);
        
        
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

    private void RenderProgressingProducts(List<BuildingProductProgress> producingResources)
    {
        for (var i = 0; i < _totalEggSlot; i++)
        {
            var slot = CreateEggSlot(i);
            slot.IsMoving = false;
            if (eggItemList.Count == 1) slot.IsSelected = true;

            if (producingResources.Count == 0)
            {
                slot.ProductProgress = null;
                continue;
            }

            var productProgress = producingResources.FirstOrDefault(x => x.slotPosition == slot.SlotPosition);
            slot.ProductProgress = productProgress;

            if (productProgress is null) continue;
            var eggId = HachingEggController.GetEggIdFromUnitId(productProgress.taskResourceId);
            var resource = Common.gameConfig.ServerResources.FirstOrDefault(r => r.Id == eggId || r.ResourceId == eggId);
            slot.Id = resource != null ? (resource.ResourceId ?? resource.Id) : eggId;

            slot.SetEgg(HachingEggController.GetElementTypeByEggId(slot.Id));
        }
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

    private EggHatchingItem CreateEggSlot(int index = -1)
    {
        EggHatchingItem controller = null;
        if (eggItemList.ElementAtOrDefault(index) != null)
        {
            controller = eggItemList[index];
        }
        else
        {
            controller = Instantiate(eggItemTemplate, eggItemParentTF);
            controller.SlotPosition = POSITION_OFFSET + index + 1;
            eggItemList.Add(controller);
            index = eggItemList.Count - 1;
        }

        var rectTransform = controller.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = new Vector2(index *  rectTransform.sizeDelta.x, rectTransform.anchoredPosition.y);
        controller.gameObject.SetActive(true);
        controller.isLocked = false;
        controller.OnInit = InitHatch;
        return controller;
    }

    private void CancelInitHatch()
    {
        CurrentEgg.State = EggHatchingState.Idle;
        CurrentEgg.SetEgg(false);
        ValidateProductAt();
    }

    private bool CanHatchEgg(Dictionary<string, int> dict)
    {
        // Check if enough resource to produce egg
        return requiredResourceList.HasEnoughQuantity;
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

    private void InitHatch()
    {
        Debug.Log(
    "InitHatch");
    try

    {
            var slotIndex = GetFirstInitializeSlotIndex();

            if (slotIndex < 0)
            {
                
                ModalController.Instance.ShowAlert(title: LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), 
                    message: LanguageKeys.SacrAltaEggDialogErrorOutOfSlotHatchEggMsg.Text() ,
                    shouldAnimate: false,
                    backdropType: ModalBackdropType.DarkOverlay);
                return;
            };


            var eggSlot = eggItemList[slotIndex];
            eggSlot.State = EggHatchingState.Init;
            ShowSlotAtIndex(slotIndex);

            if (eggSlot == null || eggSlot.State != EggHatchingState.Init)
            {
                throw new Exception("Invalid egg slog");
            };

            // Get first available egg in inventory if no previous selection
            if (CurrentEggInInventory == null)
            {
                CurrentEggInInventory = myEggs.FirstOrDefault(item => item.State == EggHatchingState.Idle);
            }
            // If egg still not found in inventory, show alert message
            if (CurrentEggInInventory == null)
            {

                throw new Exception( LanguageKeys.SacrAltaEggErrorNoEggToHatch.Text());
            }

            RenderSelectingEggForHatching();
        }
        catch (Exception e)
        {
            Logger.Error("InitHatch", e.Message);
            ModalController.Instance.ShowError(message: e.Message);
            CurrentEgg.State = EggHatchingState.Idle;
            ValidateProductAt();
        }

    }

    private void ValidateProductAt()
    {
        if (CurrentEgg == null) return;
        var currentEggState = CurrentEgg.State;

        if (CurrentEgg.buttonAdd != null) CurrentEgg.buttonAdd.gameObject.SetActive(false);
        if (requiredResourceList != null) requiredResourceList.gameObject.SetActive(false);
        
        if (claimBtn != null) claimBtn.gameObject.SetActive(false);
        switch (currentEggState)
        {
            case EggHatchingState.Progressing:
                {
                    if (claimBtn != null) claimBtn.gameObject.SetActive(false);
                    if (crackBtn != null) crackBtn.gameObject.SetActive(false);
                    if (hatchBtn != null) hatchBtn.gameObject.SetActive(false);
                    if (skipBtn != null) skipBtn.gameObject.SetActive(true);
                    if (producingProgress != null) producingProgress.gameObject.SetActive(true);
                    if (productProgressingSection != null)
                    {
                        productProgressingSection.OnFinished = () =>
                        {
                            CurrentEgg.State = EggHatchingState.Crackable;
                            ValidateProductAt();
                        };
                    }
                    
                    var currentProductionKey = BuildingData?.Resources?.Keys.ToList().Find((rsKey) => rsKey.Contains(CurrentEgg.SlotPosition.ToString()));
                    if (producingProgress != null && !string.IsNullOrEmpty(currentProductionKey))
                    {
                        producingProgress.productTaskData = BuildingData.Resources[currentProductionKey];
                    }
                    return;
                }
            case EggHatchingState.Init:
                {
                    if (claimBtn != null) claimBtn.gameObject.SetActive(false);
                    if (crackBtn != null) crackBtn.gameObject.SetActive(false);
                    if (hatchBtn != null) hatchBtn.gameObject.SetActive(true);
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                    if (producingProgress != null) producingProgress.gameObject.SetActive(false);
                    if (requiredResourceList != null) requiredResourceList.gameObject.SetActive(true);
                    return;
                }
            case EggHatchingState.Crackable:
                {
                    if (claimBtn != null) claimBtn.gameObject.SetActive(false);
                    if (crackBtn != null) crackBtn.gameObject.SetActive(true);
                    if (hatchBtn != null) hatchBtn.gameObject.SetActive(false);
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                    if (producingProgress != null) producingProgress.gameObject.SetActive(false);
                    return;
                }
            case EggHatchingState.Claimable:
                {
                    if (claimBtn != null) claimBtn.gameObject.SetActive(true);
                    if (crackBtn != null) crackBtn.gameObject.SetActive(false);
                    if (hatchBtn != null) hatchBtn.gameObject.SetActive(false);
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                    if (producingProgress != null) producingProgress.gameObject.SetActive(false);
                    return;
                }
            default:
                {
                    if (skipBtn != null) skipBtn.gameObject.SetActive(false);
                    if (claimBtn != null) claimBtn.gameObject.SetActive(false);
                    if (crackBtn != null) crackBtn.gameObject.SetActive(false);
                    if (hatchBtn != null) hatchBtn.gameObject.SetActive(false);
                    if (producingProgress != null) producingProgress.gameObject.SetActive(false);
                    CurrentEgg.SetEgg(false);
                    if (CurrentEgg.buttonAdd != null) CurrentEgg.buttonAdd.gameObject.SetActive(true);
                    return;
                }
        }
    }
    public void Hatch()
    {
        _throttle.Run(async () =>
        {
            try
            {

                var unitId = GetEggUnitIdByEggId(CurrentEggInInventory.ResourceData.ResourceId);
                // Start hatching the egg
                var rs = await ServerController.Instance.Rpc.StartProduceToMap(
                    Common.gameConfig.Session,
                    BuildingData.Id,
                    BuildingData.Slot,
                    unitId,
                    1,
                    POSITION_OFFSET + pagination.CurrentPage + 1
                );

                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                {
                    ResourceCategories.Resource
                });
                
                await BaseBuildingController.ReloadBuildingById(BuildingData.Id);

                //Tutorial
                Common.gameConfig.Tutorial.Do("NV3_1");
            }
            catch (Exception e)
            {
                Logger.Exception(e);
                ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(), LanguageKeys.DialogUnknownErrorMsg.Text());

                // Revalidate
                CurrentEgg.State = EggHatchingState.Init;
                CurrentEgg.ProductProgress = null;
                ValidateProductAt();
            }
        });
    }

    public void CrackEgg()
    {
        _throttle.Run(async () =>
        {
            // ProgressingItemsLoader.SetActive(true);
            var start = DateTime.Now;
            
            try
            {
                // revalidate data
                await BaseBuildingController.ReloadBuildingById(BuildingData.Id);
                if (string.IsNullOrEmpty(CurrentEgg.ProductProgress.acquiredResourceId))
                {
                    var resource =
                        BuildingData.PendingResources.FirstOrDefault(x =>
                            x.Key.EndsWith($".{CurrentEgg.SlotPosition}"));

                    CurrentEgg.ProductProgress.acquiredResourceId =
                        HachingEggController.GetResourceIdFromProcessKey(resource.Key);
                }

                if (string.IsNullOrEmpty(CurrentEgg.ProductProgress.acquiredResourceId))
                {
                    ModalController.Instance.ShowAlert(LanguageKeys.DialogUnknownErrorTitle.Text(),
                        LanguageKeys.DialogUnknownErrorMsg.Text(), backdropType: ModalBackdropType.DarkOverlay);

                }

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

                // Show reward
                var rewardData = new Dictionary<RewardType, List<string>>
                {
                    { RewardType.Unit, new List<string>() { CurrentEgg.ProductProgress.acquiredResourceId } }
                };
                var isRandom = CurrentEgg.element == ElementType.None;
                ModalController.Instance.ShowRewards(rewardData, isRandom,
                    () =>
                    {
                        OnRewardModalSpawned?.Invoke();
                    },
                    () =>
                    {
                        OnRewardModalCompleted?.Invoke();
                    }
                );
                
                try
                {
                    // Save to GameStorage
                    GameStorage.UnlockUnit(CurrentEgg.ProductProgress.acquiredResourceId);
                    await GameStorage.Save();
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                }

                
                // Reload Data
                await Task.WhenAll(
                    BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id),
                    GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                    {
                        ResourceCategories.Unit
                    })
                );
            }
            catch (Exception e)
            {
                Logger.Exception(e);
            }
        });
    }

    private string GetEggUnitIdByEggId(string id)
    {
        return $"UNIT-{(int)HachingEggController.GetElementTypeByEggId(id)}";
    }

    public void ClaimEgg()
    {
        // Delete current tile
        Destroy(myEggs.FirstOrDefault(item => item.ProductProgress?.slotPosition == CurrentEgg.ProductProgress.slotPosition)?.gameObject);

        var eggSlot = CreateEggSlot(pagination.CurrentPage);
        eggSlot.State = EggHatchingState.Idle;
        RefreshProductList();
    }

    private void RefreshProductList()
    {
        pagination.Render(eggItemList.Count);
        // Prevent sth
        pagination.SetPage(Math.Clamp(pagination.CurrentPage, 0, eggItemList.Count - 1));
        for (var i = 0; i < eggItemList.Count; i++)
        {
            eggItemList[i].IsSelected = i == pagination.CurrentPage;
            var rectTransform = eggItemList[i].GetComponent<RectTransform>();
            rectTransform.anchoredPosition = new Vector2((i - pagination.CurrentPage) *  rectTransform.sizeDelta.x, rectTransform.anchoredPosition.y);
        }
        ValidateProductAt();
    }

    public void SpeedUpWithResource()
    {
        ModalController.Instance.ShowAlert("Yo...", "Don't u have any patience?");
    }

    private void SpeedUpWithAds()
    {
        ModalController.Instance.ShowAlert("Error", "No ads right now, try again later.");
    }
    
    private void ShowLoading(bool isShow = true)
    {
        InventoryLoader.SetActive(isShow);
        ProgressingItemsLoader.SetActive(isShow);
        
        if(!isShow) return;
        try
        {
            InventoryLoader.GetComponent<Canvas>().sortingLayerName = "RewardSubscenes";
            ProgressingItemsLoader.GetComponent<Canvas>().sortingLayerName = "RewardSubscenes";
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    [Button]
    public void OnSkipBtnClicked()
    {
        ModalController.Instance.OpenModal(skipProgressPopupPrefab, modalObj =>
        {
            if (!modalObj.TryGetComponent(out SkipProductionModal c)) return;

            if (pagination == null)
            {
                ModalController.Instance.ShowAlert(LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), LanguageKeys.FrameNoSlotAvail.Text(), okText: "OK",
                    shouldAnimate: false,
                    backdropType: ModalBackdropType.DarkOverlay);
                return;
            }
            
            //Lấy id trứng dựa trên vị trí đang ấp
            string id = null;
            int offset = 101;
            if (pagination.CurrentPage >= 0 && pagination.CurrentPage <= 4)
            {
                int index = offset + pagination.CurrentPage;
                var eggItem = eggItemList.FirstOrDefault(egg => egg.SlotPosition == index);
                if (eggItem != null)
                {
                    id = eggItem.Id;
                }
            }
            else
            {
                //nếu lỗi không tìm thấy => log ra
                ModalController.Instance.ShowAlert(LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), LanguageKeys.FrameNoSlotAvail.Text(), okText: "OK",
                    shouldAnimate: false,
                    backdropType: ModalBackdropType.DarkOverlay);
                return;
            }

            if (string.IsNullOrEmpty(id) || BuildingData == null)
            {
                ModalController.Instance?.ShowAlert(LanguageKeys.SacrAltaEggDialogErrorOutOfSlotEggTitle.Text(), LanguageKeys.FrameNoSlotAvail.Text(), okText: "OK",
                    shouldAnimate: false,
                    backdropType: ModalBackdropType.DarkOverlay);
                return;
            }

            SkipProductionModal.SkipProgressData data = new()
            {
                userResourceId = BuildingData.Id,
                slot = BuildingData.Slot,
                property = GetEggUnitIdByEggId(id),
                position = POSITION_OFFSET + pagination.CurrentPage + 1,
                quantity = 1,
            };
            c.OnPopupShowed(SkipProductionModal.ProductSkippingType.EggHatching, data, 
                () => producingProgress.TimeRemaining.TotalSeconds, null, producingProgress);
        }, backdropType: ModalBackdropType.None);
    }
    
}