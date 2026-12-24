using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using TMPro;
using UnityEngine.UI;
using System.Linq;
using System.Threading.Tasks;
using Spine.Unity;
using HaremSeeker.Contracts;

public class BuildingReviewModal : MonoBehaviour
{
    private NewBuildingConfig _buildingConfig;

    private RpcResource _buildingData;
    public RpcResource buildingData
    {
        get { return _buildingData; }
        set
        {
            _buildingData = value;

            if (value != null)
            {
                print("value " + JsonConvert.SerializeObject(value));
                _buildingConfig = Common.GetBuildingConfig(value.ResourceId);
                // Init();
            }
        }
    }

    private int _baseStat;
    private int _currentStat;

    [Header("Spine")]
    public Transform coverImageTransform;
    public Action<NewBuildingConfig, Transform, Action<NewBuildingConfig, SpineAnimator>, int> renderBuildingSpine;

    [Header("UI")]
    public TextMeshProUGUI title;
    public Image coverImage;

    public Image resourceImg;
    public TextMeshProUGUI resourceText;

    public ProgressBarController progressBarController;
    
    public Transform ratingStarsTrans;
    public GameObject ratingStar;
    public List<Sprite> ratingStarSprites;

    public TextMeshProUGUI capacity;
    public TextMeshProUGUI rarity;
    public TextMeshProUGUI productionRate;
    public TextMeshProUGUI level;

    public TextMeshProUGUI efficiency;
    [Header("Element")]
    public Image elementImage;
    public TextMeshProUGUI element;

    public TextMeshProUGUI description;

    public GameObject UnitsWrapper;
    public GameObject UnitInBuilding;
    
    [Header("Spine")]
    public GameObject buildingPrefab;
    public Transform buildingTrans;

    private GameObject _buildingGraphicObj;
    private SkeletonGraphic _buildingSkeleton;
    private SpineAnimator _buildingSA;
    private string _animName = null;
    
    [Header("Data")]
    private int _minRating = 1;
    private int _maxRating = 5;

    [Header("Controller")]
    public UnitOnBuildingSlots unitOnBuildingSlots;

    [Header("Modal")]
    public GameObject CivicCentreModal;

    [Header("Delegate")]
    public Action OnModalClose = null;

    private void Awake()
    {
        progressBarController.SetFx(false);
    }
    
    private void Start()
    {
        Init();
    }

    public async void Init()
    {
        title.text = Common.GetBuildingName(buildingData.ResourceId);
        // description.text = buildingData.Description;

        // Cover image
        // StartCoroutine(Common.RenderBuildingIcon(buildingData.ResourceId, coverImage));
        RenderBuildingSPine(buildingData.ResourceId);

        // Resource yield
        var raw = buildingData?.Properties?.Trim();
        BuildingProperty property = null;
        if (!string.IsNullOrEmpty(raw) && raw.StartsWith("{"))
        {
            try
            {
                property = JsonConvert.DeserializeObject<BuildingProperty>(raw);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"BuildingReviewModal: failed to parse BuildingProperty: {e.Message}");
            }
        }
        if (property?.productRecipe == null || property.productRecipe.Count == 0) return;
        var productResourceKey = property.productRecipe.FirstOrDefault().Key;

        // Production rate
        await GetProductStats(productResourceKey);

        if (buildingData.ItemSets.ToList().IndexOf(BuildingType.Mining.ToString().ToLower()) != -1)
        {
            if (property.productRecipe.Count > 0)
            {
                var productRecipe = property.productRecipe.ElementAt(0).Value;

                var outputProductId = productRecipe.output[0];
                // Optimizable: Common function to get resource by id
                var productList = Common.gameConfig.GameStorage.Resources;
                var resource = productList.Values.ToList().Find(product => product.ResourceId == outputProductId);

                resourceText.text = Common.GetResourceName(resource.ResourceId);
                StartCoroutine(Common.RenderResourceIcon(resource.ResourceId, resourceImg));

                var maxCapacity = productRecipe.maxCapacity;

                SetResourceProgressBar(property, maxCapacity, outputProductId);
            }
        }

        // Rating
        // setRatingStar(buildingData.Rarity);
        rarity.text = buildingData.Rarity.ToString();
        
       /*Tera = 1,
       Aqua = 2,
       Ignis = 3,
       Aer = 4*/
        switch (property.element)
        {
            case 1:
                element.text = LanguageKeys.CommonElementTera.Text();
                break;
            case 2:
                element.text = LanguageKeys.CommonElementAqua.Text();
                break;
            case 3:
                element.text = LanguageKeys.CommonElementIgnis.Text();
                break;
            case 4:
                element.text = LanguageKeys.CommonElementAer.Text();
                break;
            default:
                element.text = "???";
                break;
        }

        StartCoroutine(Common.RenderElementIcon(property.element.ToString(), elementImage));

        // Production rate
        productionRate.text = GetProductionRateText(productResourceKey, property.unit);

        // Level
        var stat = await Common.GetProductEstimateStat(
            buildingData.Id,
            productResourceKey,
            buildingData.Units
        );
        level.text = (stat != null) ? stat.SubStat.ToString() : "";
        
        // Efficiency
        double bonus = Math.Floor(((double)_currentStat / (double)_baseStat) * 100);
        efficiency.text = $"{bonus}%";

        // Unit in charge
        if (buildingData.Units.ToList().Any())
        {
            // Optimizable: Turn getUnitConfig into global methods
            var unitConfigs = Common.gameConfig.Units;
            var availableUnitInfoList = new List<UnitInfo>();

            if (unitConfigs.Any())
            {
                availableUnitInfoList = buildingData.Units.Select(unitId =>
                {
                    var unitConfig = unitConfigs.Find(unitConfig => unitConfig.unitInfo.id == unitId);
                    return unitConfig.unitInfo;
                }).ToList();
            }
            print("unitConfigs " + JsonConvert.SerializeObject(availableUnitInfoList));

            unitOnBuildingSlots.unitOnBuildingData = availableUnitInfoList;
        }

        unitOnBuildingSlots.isDisplayMode = true;
        unitOnBuildingSlots.RenderSlots(buildingData);
        unitOnBuildingSlots.onSlotClick = OnBuildingSLotItemClick;

    }
    
    private void RenderBuildingSPine(string buildingId)
    {
        _buildingConfig = Common.GetBuildingConfig(buildingId);
        
        if (_buildingConfig == null) return;
        StartCoroutine(Common.loadSkeleton(
            _buildingConfig.skeletonAssetUri,
            (asset, data, skeletonDataAsset) => StartCoroutine(IE_LoadSkeleton(skeletonDataAsset, buildingId))));
    }

    public async Task GetProductStats(string productResourceKey)
    {
        var rsBase = await Common.GetProductEstimateStat(buildingData.Id, productResourceKey, new List<string>());
        _baseStat = rsBase.Stat;

        var rsCurrent = await Common.GetProductEstimateStat(buildingData.Id, productResourceKey, buildingData.Units);
        _currentStat = rsCurrent.Stat;
    }

    public void SetResourceProgressBar(BuildingProperty property, int maxCapacity, string outputProductId)
    {
        // print("buildingData.PendingResources " + buildingData.PendingResources.Count);

        var harvestResourceRatio = buildingData.PendingResources.Count > 0
            ? property.GetHarvestResourceRatio(property.productRecipe, buildingData.PendingResources)
            : 0f;

        print("harvestResourceRatio " + harvestResourceRatio);
        // progressBarController.progress = harvestResourceRatio;
        progressBarController.SetProgress(harvestResourceRatio);

        var currentYield = buildingData.PendingResources.Count > 0 ? buildingData.PendingResources[outputProductId] : 0;

        progressBarController.labelText = $"{LanguageKeys.CommonCapacity.Text()} : {currentYield}/{maxCapacity.ToString()}";

        // var progressBarWidth = progressBarTrans.sizeDelta.x;
        // var progressBarInnerSize = progressBarInnerTrans.sizeDelta;
        //
        // var currentProgressbarInnerSize = new Vector2((float)(harvestResourceRatio) * progressBarWidth, progressBarInnerSize.y);
        // progressBarInnerTrans.sizeDelta = currentProgressbarInnerSize; 
    }

    public void OnBuildingSLotItemClick(bool isSelect)
    {
        Close();
        ModalController.Instance.OpenModal(
            CivicCentreModal,
            showPopupAnimation: false,
            isOverlap: true,
            onModalSpawned: modal =>
            {
                var controller = modal.GetComponent<CivicCentreController>();
                controller.SelectTab(1, _buildingData.Id);
                controller.OnModalClose = OnModalClose;
            });
        
        // Common.LoadScene(
        //     GameScenes.CivicCentreUI,
        //     onAfterLoad: () =>
        //     {
        //         var uiObject = GameObject.Find("CivicCentreModal(Mobile)");
        //         if (uiObject == null) return;
        //         
        //         var uiController = uiObject.GetComponent<CivicCentreController>();
        //         uiController.SelectTab(1, _buildingData.Id);
        //     }
        // );
    }

    public string GetProductionRateText(string resourceId, string productionUnit)
    {
        Dictionary<int, string> productionUnitDict = new Dictionary<int, string>()
        {
            {(int)BuildingProductUnit.reducebyminute,"reduce by minute"},
            {(int)BuildingProductUnit.itemperhour,LanguageKeys.CommonPerHour.Text()},
        };

        var productionRateText = productionUnitDict[(int)Enum.Parse(typeof(BuildingProductUnit), productionUnit.ToLower())];

        return $"{_currentStat} {productionRateText}";
    }

    public void setRatingStar(int rarity)
    {
        print("rarity " + rarity);
        int index = _minRating;

        while (index <= _maxRating)
        {
            var star = Instantiate(ratingStar, ratingStarsTrans);
            star.SetActive(true);

            star.GetComponent<Image>().sprite = ratingStarSprites[index <= rarity ? 1 : 0];

            index++;
        }
    }

    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset, string buildingId)
    {
        yield return new WaitForEndOfFrame();
        
        _buildingGraphicObj = Instantiate(buildingPrefab);
        _buildingGraphicObj.transform.SetParent(buildingTrans);
        _buildingGraphicObj.transform.localPosition = new Vector3(
            _buildingGraphicObj.transform.localPosition.x,
            _buildingGraphicObj.transform.localPosition.y, 0);
        
        // float scale = (_buildingConfig.scale * 1f - 0.1f) * 1.3f;
        float scale = 0.32f;
        _buildingGraphicObj.transform.localScale = new Vector3(scale, scale, scale);
        
        var unitRT = _buildingGraphicObj.GetComponent<RectTransform>();
        
        float posY = 0f;

        switch (buildingId)
        {
            case "BD-02":
                posY = -250f;
                break;
            default:
                posY = -50f;
                break;
        }

        unitRT.anchoredPosition = new Vector3(0f, posY, 0f);
        
        _buildingSkeleton = _buildingGraphicObj.GetComponent<SkeletonGraphic>();
        
        _buildingSA = new SpineAnimator(asset, this.transform, true);
        _buildingSA.SetAnimation("idle");
        _buildingSA.setSkin(0);
        _buildingSA.Reload();
        
        _buildingSkeleton.skeletonDataAsset = _buildingSA.skeletonDataAsset;
        
        _buildingSkeleton.AnimationState.TimeScale = 1f;
        _animName = _buildingSA.skeletonAnimation.AnimationState.ToString();
        _buildingSkeleton.AnimationState.SetAnimation(0, _animName, true);
        yield return new WaitForEndOfFrame();
    }
    
    public void Close()
    {
        ModalController.Instance.CloseModal();
        if (OnModalClose != null)
        {
            OnModalClose?.Invoke();
        }
    }
}
