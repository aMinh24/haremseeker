using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Core.Messaging;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;
using UnityEngine.AddressableAssets;
using HaremSeeker.Contracts;

public enum ProductionState
{
    Default,
    Producing,
}
public class ProductionBuildingController : MonoBehaviour
{

    [Header("Button Group")]
    public TextMeshProUGUI numberText;
    public GameObject minusBtn;
    public GameObject plusBtn;
    public GameObject clearBtn;
    public GameObject maxBtn;
    public Sprite frameEnableBtn;
    public Sprite frameDisableBtn;

    [Header("UI")]
    public TextMeshProUGUI productNameText;
    public Image productImage;

    public ProducingProgress producingProgress;

    public GameObject timeEstimate;
    public TextMeshProUGUI timer;

    public Transform materialListTrans;
    
    public GameObject btnBegin;
    public GameObject btnCancel;
    public GameObject btnSkip;
    public GameObject btnClaim;
    [Header("Modals addressable")]
    public AssetReference SkipProgressPopupReference; // Sử dụng AssetReference
    [Header("Prefabs")]
    public GameObject materialBlockPrefab;
    private GameObject _skipProgressPopupPrefab;
    private Throttle _throttle = new(1);

    public string BuildingInstanceId { get; set; }
    private RpcResource BuildingData =>
        Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;

    private BuildingProperty _property;
    private List<ProductRecipe> _productRecipeList;
    private ProductInput _productionMethod;
    private string _productKey;

    private static int _minNumber = 1;
    private static int _maxNumber;
    private int _productionRate;
    private int _estimateTime;
    private int _productionQuantity = _minNumber;
    
    private int ProductionQuantity
    {
        get => _productionQuantity;
        set
        {
            _productionQuantity = value;
            numberText.text = value.ToString();
            Logger.Info("HoaiNam", $"Production Quantity = {_productionQuantity}");
        }
    }

    public int EstimateTime
    {
        get => _estimateTime;
        set
        {
            _estimateTime = value;
            timer.text = value > 0 ? BuildingController.Instance.GetTotalRemainingTime(value) : "00:00:00";
            btnBegin.GetComponent<Button>().interactable = (value != 0);
        }
    }

    private List<MaterialBlock> _requirementResourceList = new();

    private bool _isInit = true;

    private DateTime _currentProgressStartTime;
    private DateTime _currentProgressEndTime;
    
    private void OnEnable()
    {
        if (_isInit) return;
        RefreshUI();
    }
    
    private void Start()
    {
        //init prefab
        LoadModals();
        
        // Quantity control buttons event
        SetQuantityButtonsEnable(true);

        // Action buttons click event
        btnClaim.GetComponent<Button>().onClick.AddListener(() =>
        {
            _throttle.Run(() =>
            {
                OnClaimProductClick();
            });
        });
        btnBegin.GetComponent<Button>().onClick.AddListener(() =>
        {
            _throttle.Run(() =>
            {
                OnBeginProductionClick();
            });
        });
        btnCancel.GetComponent<Button>().onClick.AddListener(() =>
        {
            _throttle.Run(() =>
            {
                OnCancelProductionClick();
            });
        });
        
        // RefreshUI();
        
        if (BuildingData != null)
        {
            SetBuildingProperty();
            RenderBuildingInfo();

            RefreshUI();

            _isInit = false;
        }
    }
    
    private void SetQuantityButtonsEnable(bool isEnable)
    {
        var buttons = new List<GameObject>() { minusBtn, plusBtn, clearBtn, maxBtn };
        if (isEnable)
        {
            foreach (var button in buttons)
            {
                SetButtonEnable(button, true);
                button.GetComponent<Button>().onClick.RemoveAllListeners();
            }

            minusBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                MinusAction();
            });
            plusBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                PlusAction();
            });
            clearBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                DelAction();
            });
            maxBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                MaxAction();
            });
        }
        else
        {
            foreach (var button in buttons)
            {
                button.GetComponent<Button>().onClick.RemoveAllListeners();
                SetButtonEnable(button, false);
            }
        }
    }

    public void SetButtonState(bool isEnable)
    {
        var buttons = new List<GameObject>() { minusBtn, plusBtn, clearBtn, maxBtn };
        foreach (var button in buttons)
        {
            button.GetComponent<Image>().sprite = isEnable ? frameEnableBtn : frameDisableBtn;
            button.GetComponent<Button>().interactable = isEnable;
        }

    }
    private void SetButtonEnable(GameObject button, bool isEnable)
    {

        button.GetComponent<ButtonBehavior>().enabled = isEnable;
        var text = button.transform.GetChild(0).gameObject.GetComponent<TextMeshProUGUI>();
        text.color = isEnable ? Color.white : Color.gray;
    }

    private void GetCurrentState()
    {
        // to prevent UI flick
        ShowButtons(false);
        
        if (BuildingData.PendingResources.Count > 0)
        {
            btnClaim.SetActive(true);
            // btnBegin.GetComponent<Button>().interactable = false;

            var productQuantity = GetPendingProductQuantity();

            var outputId = _productRecipeList[0].output[0];

            var btnClaimController = btnClaim.GetComponent<ProductClaimButton>();
            btnClaimController.productId = outputId;
            btnClaimController.quantity = productQuantity;
        }
        else
        {
            btnClaim.SetActive(false);
            // btnBegin.GetComponent<Button>().interactable = true;
        }

        if (
                !Common.ProductionTaskValid(BuildingData)
            )
        {
            SetState(ProductionState.Default);
        }
        else
        {
            SetState(ProductionState.Producing);
        }
        
        ShowButtons(true);

        CheckNum();
    }

    private void SetDefaultState()
    {
        ProductionQuantity = _minNumber;

        timeEstimate.SetActive(true);

        producingProgress.gameObject.SetActive(false);

        btnBegin.SetActive(true);
        btnCancel.SetActive(false);
        btnSkip.SetActive(false);
    }

    private void SetProducingState()
    {
        //Optimizable: Write a method to get producing resource value by its key
        // NOTE: Temporarily disable due to missing properties on updated module
        var productionTask = BuildingData.Resources.Values.FirstOrDefault();

        ProductionQuantity = productionTask.Quantity - productionTask.QuantityUsed + 1;

        timeEstimate.SetActive(false);

        producingProgress.onComplete = HandleProductProgressCompleted;
        if (BuildingData.Resources.Count > 0)
        {
            producingProgress.gameObject.SetActive(true);

            //Optimizable: Write a method to get producing resource value by its key
            producingProgress.productTaskData = BuildingData.Resources.Values.FirstOrDefault();
        }

        btnBegin.SetActive(false);
        btnCancel.SetActive(true);
        btnSkip.SetActive(true);
    }

    private async void HandleProductProgressCompleted()
    {
        await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);
    }

    private async Task<RpcResourceOnTask> GetProductEstimateStat(
        string userResourceId,
        string property,
        IEnumerable<string> units)
    {
        RpcResourceOnTask resourceStat = null;

        try
        {
            var rs = await ServerController.Instance.RpcClient.EstimateStat(
                    Common.gameConfig.Session,
                    userResourceId,
                    property,
                    units
            );

            if (rs != null)
            {
                resourceStat = rs;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return resourceStat;
    }

    private void SetState(ProductionState state)
    {
        switch (state)
        {
            case ProductionState.Default:
                SetDefaultState();
                SetQuantityButtonsEnable(true);
                break;
            case ProductionState.Producing:
                SetProducingState();
                SetQuantityButtonsEnable(false);
                break;
            // case ProductionState.Complete:
            //     InitCompleteState();
            //     break;
            default:
                break;
        }
    }

    // BUTTON CLICK EVENTS
    private async void OnBeginProductionClick()
    {
        var start = DateTime.Now;
        if (
            BuildingData.Resources.Any() &&
            !Common.ProductionTaskValid(BuildingData)
            )
        {
            await CancelProduction();
        }
        
        var rs = await StartProduction();
        if (!rs) return;
        await OnProductStartSuccess();
    }

    private async void OnCancelProductionClick()
    {

        ModalController.Instance.ShowConfirm(
            LanguageKeys.CommonConfirmCancelProductionTitle.Text(),
            LanguageKeys.CommonConfirmCancelProductionContent.Text(),
                onOk: async () =>
                {
                    var rs = await CancelProduction();
                    if (rs == null || !rs) return;

                    await OnProductionCancel();

                    ModalController.Instance.CloseModal();
                    // SetRequirementResources();

                },
                shouldAnimate: false, backdropType: ModalBackdropType.DarkOverlay
            );
    }

    private async void OnClaimProductClick()
    {
        // btnClaim.GetComponent<Button>().interactable = false;
        var rs = await BuildingController.Instance.ClaimResource(BuildingData);
        // btnClaim.GetComponent<Button>().interactable = true;

        if (!Common.ProductionTaskValid(BuildingData))
        {
            await CancelProduction();
        }

        if (rs == null || !rs) return;

        await OnProductClaimed();
    }

    // END BUTTON CLICK EVENTS

    // COMMON
    private void RenderBuildingInfo()
    {
        productNameText.text = GetProductHeader(_productKey);
        
        Common.setObjOpacity(productImage.gameObject,0f);
        StartCoroutine(Common.RenderResourceIcon(_productKey, productImage, (sprite) =>
        {
            Common.setObjOpacity(productImage.gameObject,1f);
        }));
    }

    private string GetProductHeader(string productKey)
    {
        var productName = "";

        switch (productKey)
        {
            case "R-11":
                productName = LanguageKeys.IronManufactureTitle.Text();
                break;
            case "R-30":
                productName = LanguageKeys.OvergeardBlacksmithBlacksmithHammerTitle.Text();
                break;
            case "R-31":
                productName = LanguageKeys.FallenSacramentoTalismanTitle.Text();
                break;
        }

        return productName;
    }

    private int CalculateProductionQuantity(int currentQuantity, int requiredQuantity)
    {
        if (requiredQuantity <= 0) return 99;
        int roundedValue = Mathf.RoundToInt(currentQuantity / requiredQuantity);
        return roundedValue;
    }

    private async Task SetRequirementResources()
    {
        if (_productionMethod?.resources == null) return;
        var resourceList = Common.gameConfig.GameStorage.Resources;
        if (resourceList == null) return;
        int minProductValue = int.MaxValue;
        int limitQuantityProduction = 99;
        if (!(_requirementResourceList.Count > 0))
        {
            List<bool> isSufficient = new List<bool>();

            foreach (var resource in _productionMethod.resources)
            {
                var materialItem = Instantiate(materialBlockPrefab, materialListTrans);
                var controller = materialItem.GetComponent<MaterialBlock>();

                controller.materialData = resource;

                var currentResource = resourceList.Values.ToList().Find(product => product.ResourceId == resource.id);
                controller.currentResourceAmount = currentResource?.Count ?? 0;
                controller.materialQuantity = _productionQuantity;


                // calculate total resource 
                var calculatedValue = CalculateProductionQuantity(controller.currentResourceAmount, controller.materialData.quantity);
                if (calculatedValue < minProductValue)
                {
                    minProductValue = calculatedValue;
                    _maxNumber = minProductValue;

                }

                if (_maxNumber > limitQuantityProduction)
                {
                    _maxNumber = _productRecipeList?.FirstOrDefault()?.maxCapacity ?? limitQuantityProduction;
                }

                isSufficient.Add(controller.isSufficient);

                if (isSufficient.Contains(false))
                {
                    btnBegin.GetComponent<Button>().interactable = false;
                    SetButtonState(false);
                }
                else
                {
                    btnBegin.GetComponent<Button>().interactable = true;
                    SetButtonState(true);

                }

                _requirementResourceList.Add(controller);
            }
        }
        else
        {
            List<bool> isSufficient = new List<bool>();

            foreach (var rResource in _requirementResourceList)
            {
                var currentResource = resourceList.Values.ToList().Find(product => product.ResourceId == rResource.materialData.id);
                rResource.currentResourceAmount = currentResource?.Count ?? 0;

                rResource.materialQuantity = ProductionQuantity;

                isSufficient.Add(rResource.isSufficient);


                var calculatedValue = CalculateProductionQuantity(rResource.currentResourceAmount, rResource.materialData.quantity);
                if (calculatedValue < minProductValue)
                {
                    minProductValue = calculatedValue;
                    _maxNumber = minProductValue;
                }
                if (_maxNumber > limitQuantityProduction)
                {
                    _maxNumber = _productRecipeList?.FirstOrDefault()?.maxCapacity ?? limitQuantityProduction;

                }


                if (isSufficient.Contains(false))
                {
                    btnBegin.GetComponent<Button>().interactable = false;
                    SetButtonState(false);
                }
                else
                {
                    btnBegin.GetComponent<Button>().interactable = true;
                    SetButtonState(true);

                }
            }
        }
    }

    private void SetBuildingProperty()
    {
        var raw = BuildingData?.Properties?.Trim();
        if (string.IsNullOrEmpty(raw) || !raw.StartsWith("{")) return;
        try
        {
            _property = JsonConvert.DeserializeObject<BuildingProperty>(raw);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"ProductionBuildingController: failed to parse BuildingProperty: {e.Message}");
            return;
        }
        if (_property?.productRecipe == null || _property.productRecipe.Count == 0) return;
        _productKey = _property.productRecipe.FirstOrDefault().Key ?? "";

        _productRecipeList = _property.ProductRecipeToList();
        _productionMethod = _productRecipeList.Count > 0 ? Common.GetValueOrDefault(_productRecipeList[0].input, "default") : null;
    }

    private async Task SetBuildingProductionRate(string productKey)
    {
        var estimateTask = await GetProductEstimateStat(
            BuildingData.Id,
            productKey,
            BuildingData.Units
        );

        _currentProgressStartTime = DateTime.Parse(estimateTask.StartTime);
        _currentProgressEndTime = DateTime.Parse(estimateTask.EndTime);

        _productionRate = (int)_currentProgressEndTime.Subtract(_currentProgressStartTime).TotalSeconds;
    }

    private int GetPendingProductQuantity()
    {
        var productId = _productRecipeList != null && _productRecipeList.Count > 0 && _productRecipeList[0].output?.Count == 1
            ? _productRecipeList[0].output[0]
            : null;
        if (string.IsNullOrEmpty(productId) || BuildingData?.PendingResources == null) return 0;
        return BuildingData.PendingResources.TryGetValue(productId, out var quantity) ? quantity : 0;
    }

    private void ShowButtons(bool isActive)
    {
        Common.setObjOpacity(btnBegin.gameObject,isActive ? 1f : 0f);
        Common.setObjOpacity(btnClaim.gameObject,isActive ? 1f : 0f);
        Common.setObjOpacity(btnCancel.gameObject,isActive ? 1f : 0f);
        Common.setObjOpacity(btnSkip.gameObject,isActive ? 1f : 0f);
    }

    // END COMMON

    private async Task<bool> StartProduction()
    {
        var isSuccess = false;
        try
        {
            var rs = await ServerController.Instance.RpcClient.StartProduceToMap(
                Common.gameConfig.Session,
                BuildingData.Id,
                BuildingData.Slot,
                _productKey,
                ProductionQuantity,
                0
            );
            if (rs)
            {
                isSuccess = true;
            }
        }
        catch (Exception e)
        {
            isSuccess = false;
        }

        return isSuccess;
    }

    private async Task OnProductStartSuccess()
    {
        await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);
        // await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>() { ResourceCategories.BuildingOnMap, ResourceCategories.Resource });
    }

    private async Task<bool> CancelProduction()
    {
        var isSuccess = false;
        try
        {
            var rs = await ServerController.Instance.RpcClient.StopProduceToMap(
                Common.gameConfig.Session,
                BuildingData.Id,
                BuildingData.Slot,
                _productKey,
                ProductionQuantity,
                0
            );
            if (rs)
            {
                isSuccess = true;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            isSuccess = false;
        }

        return isSuccess;
    }

    private async Task OnProductionCancel()
    {
        producingProgress.ResetTimer();
        await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);
    }

    private async Task OnProductClaimed()
    {
        btnClaim.gameObject.SetActive(false);
        await BaseBuildingController.ReloadBuildingByIdAndResources(BuildingData.Id);
    }

    // PRODUCT QUANTITY BUTTON GROUP METHOD
    private void PlusAction()
    {
        minusBtn.GetComponent<Image>().sprite = frameEnableBtn;
        minusBtn.GetComponent<Button>().interactable = true;
        ProductionQuantity++;
        CheckNum();
    }

    private void MinusAction()
    {
        if (ProductionQuantity <= _minNumber) return;

        plusBtn.GetComponent<Image>().sprite = frameEnableBtn;
        plusBtn.GetComponent<Button>().interactable = true;
        ProductionQuantity--;
        CheckNum();
    }

    private void DelAction()
    {
        ProductionQuantity = _minNumber;
        CheckNum();
    }

    private void MaxAction()
    {
        ProductionQuantity = _maxNumber;
        CheckNum();
    }
    // End Button group method
    private void CheckNum()
    {
        EstimateTime = _productionRate * _productionQuantity;
        SetRequirementResources();


        if (_productionQuantity == _minNumber)
        {
            minusBtn.GetComponent<Image>().sprite = frameDisableBtn;
            minusBtn.GetComponent<Button>().interactable = false;
            clearBtn.GetComponent<Image>().sprite = frameDisableBtn;
            clearBtn.GetComponent<Button>().interactable = false;
        }

        if (_productionQuantity == _maxNumber)
        {
            plusBtn.GetComponent<Image>().sprite = frameDisableBtn;
            plusBtn.GetComponent<Button>().interactable = false;
            maxBtn.GetComponent<Image>().sprite = frameDisableBtn;
            maxBtn.GetComponent<Button>().interactable = false;
        }

    }

    // END PRODUCT QUANTITY GROUP METHOD
    #region init reload resource events

    public async void RefreshUI()
    {
        if (gameObject.activeSelf)
        {
            await SetBuildingProductionRate(_productKey);
            GetCurrentState();
        }
    }

    private ISubscription _refreshSub;

    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
    {
        if (
            // !categories.Contains(ResourceCategories.Resource)
            // || 
            categories == null || !categories.Contains(ResourceCategories.BuildingOnMap)
            ) return;
        RefreshUI();
    }

    private void Awake()
    {
        _refreshSub?.Dispose();
        _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, ProductionBuildingController>(
            this,
            static (self, msg) => self.RefreshDataEvent(msg.Categories));
    }

    private void OnDestroy()
    {
        _refreshSub?.Dispose();
        _refreshSub = null;
        ReleaseModals();
    }


    #endregion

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
                property = _productKey,
                position = 0,
                quantity = ProductionQuantity,
            };

            c.OnPopupShowed(SkipProductionModal.ProductSkippingType.RuneManifesting, data,
                () => producingProgress.TimeRemaining.TotalSeconds, () => ProductionQuantity, producingProgress);
            c.productionRate = _productionRate;
        }, backdropType: ModalBackdropType.None);
    }
    
}
