using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Unity.VisualScripting;
using UnityEngine.Serialization;

public class BuildingSlotController : MonoBehaviour
{
    public enum BuildingSlotState
    {
        Locked,
        Default,
        HasBuilding,
    }

    [Header("Properties")]
    public string slotId;

    [Header("UI")]
    public SpriteRenderer lockedSlot2D;
    public SpriteRenderer stakeOut2D;
    public SpriteRenderer buildingSlot2D;

    public Button slotButton;

    public BuildingSlotPointerBehavior slotPointerBehavior;
    public BuildingSkeletonPointerBehavior buildingPointerBehavior;

    [SerializeField]
    public int layerOrder;

    private int _slotLayerOrder;
    private int _stakeLayerOrder;
    private int _buildingLayerOrder;

    [Header("Delegate")]
    [FormerlySerializedAs("onSelect")] public Func<BuildingSlotController, bool, Task> onSlotSelect;
    public Func<BuildingSlotController, bool, Task> onBuildingSelect;

    [Header("Building Spine")]
    private List<SpineAnimator> _baseSAList = new();

    public int CountSpines()
    {
        return Common.GetBuildingConfigTotalSpineURI(_buildingConfig);
    }

    private MaterialPropertyBlock _materialPropertyBlock;
    private MeshRenderer _meshRenderer;
    private BoxCollider2D _boxCollider2d;
    public Button buildingButton;
    public GameObject buildingButtonTemplate;

    [Header("Prefab")]
    public GameObject ClaimResourcePrefab;
    public GameObject BuildingTooltipPrefab;
    public GameObject BuildingInfoToolTipTemplate;

    [Header("Data")]
    private NewBuildingConfig _buildingConfig;

    [Header("Betting")]
    private bool _allowFetchBettingAPI;

    public Action<string, SkeletonDataAsset> OnSpineDoneLoading;


    public bool HasBuilding()
    {
        return State == BuildingSlotState.HasBuilding;
    }

    private RpcResource _buildingData;
    private string _lastTooltipSignature;

    public RpcResource buildingData
    {
        get { return _buildingData; }

        set
        {
            if (!_isInitDone)
            {
                initSlot();
            }

            _buildingData = value;

            if (value is null)
            {
                _lastTooltipSignature = null;
                if (State != BuildingSlotState.HasBuilding) return;

                HideSelector();
                DestroySkeleton();
            }
            else
            {
                SetBuilding();
            }
        }
    }

    public bool isMainHallSlot = false;

    public int level = -1;

    public bool isUnlocked = false;

    [Header("Controllers")]
    public BaseBuildingController baseBuildingController;

    // private GameObject _BuildingTooltipButton;
    private List<GameObject> _BuildingTooltipButtonsInstances = new List<GameObject>() { };

    private void ClearTooltipInstances()
    {
        foreach (var instance in _BuildingTooltipButtonsInstances)
        {
            Destroy(instance);
        }
        _BuildingTooltipButtonsInstances.Clear();
    }

    private ResourceTooltip _claimButton;
    private bool _isInitDone = false;

    [Header("SelectedSlotHighlight")]
    public SelectedSlotHighLight selectedSlotHighLight;

    private GameFeature _gameFeature;

    public void SetHighlightFxToSlot()
    {
        selectedSlotHighLight.gameObject.transform.position = gameObject.transform.position;
        selectedSlotHighLight.SetFxLayerOrder(layerOrder);


        selectedSlotHighLight.gameObject.SetActive(true);
    }

    public void RemoveHighlightFxFromSlot()
    {
        if (selectedSlotHighLight.gameObject.activeSelf)
        {
            selectedSlotHighLight.gameObject.SetActive(false);
        }
    }

    private void Awake()
    {
        _allowFetchBettingAPI = true;
        TryGetComponent(out _gameFeature);
    }

    private void Start()
    {
        initSlot();

        if (_gameFeature != null)
        {
            SetGameFeatureCanvas();
        }
    }

    private void SetGameFeatureCanvas()
    {
        if (_gameFeature.NotifierCanvas == null) return;

        _gameFeature.NotifierCanvas.sortingLayerName = lockedSlot2D.sortingLayerName;
        _gameFeature.NotifierCanvas.sortingOrder = lockedSlot2D.sortingOrder;
    }

    private void initSlot()
    {
        _isInitDone = true;

        slotPointerBehavior = GetComponent<BuildingSlotPointerBehavior>();
        slotPointerBehavior.buildingSlotController = this;

        if (isMainHallSlot)
        {
            slotPointerBehavior.DisableEffect();
        }

        stakeOut2D.gameObject.SetActive(false);
        buildingSlot2D.gameObject.SetActive(false);

        _slotLayerOrder = layerOrder;
        _stakeLayerOrder = layerOrder + 6;
        _buildingLayerOrder = layerOrder + 6;

        buildingSlot2D.sortingLayerName = "default";
        buildingSlot2D.sortingOrder = _slotLayerOrder;

        stakeOut2D.sortingLayerName = "Base";
        stakeOut2D.sortingOrder = _stakeLayerOrder;


        if (lockedSlot2D)
        {
            lockedSlot2D.gameObject.SetActive(false);

            lockedSlot2D.sortingLayerName = "Base";
            lockedSlot2D.sortingOrder = _buildingLayerOrder;
        }

        slotButton = gameObject.GetComponent<Button>();
        slotButton.onClick.AddListener(OnSlotClick);
    }

    public void OnSlotClick()
    {
        if (State == BuildingSlotState.Locked)
        {
            return;
        }

        if (isMainHallSlot)
        {
            return;
        }

        onSlotSelect(this, buildingData != null);
    }

    public void OnBuildingClick()
    {
        if (State == BuildingSlotState.Locked)
        {
            return;
        }

        onBuildingSelect(this, buildingData != null);
    }

    private BuildingSlotState _state;

    public BuildingSlotState State
    {
        get
        {
            return _state;
        }

        set
        {
            _state = value;
            OnStateChange();
        }
    }

    private void OnStateChange()
    {
        switch (State)
        {
            case BuildingSlotState.Locked:
                if (lockedSlot2D != null)
                {
                    lockedSlot2D.gameObject.SetActive(true);
                }

                if (stakeOut2D != null) stakeOut2D.gameObject.SetActive(false);
                if (buildingSlot2D != null) buildingSlot2D.gameObject.SetActive(false);
                break;
            
            case BuildingSlotState.Default:
                if (stakeOut2D != null) stakeOut2D.gameObject.SetActive(true);
                if (buildingSlot2D != null) buildingSlot2D.gameObject.SetActive(true);
                if (lockedSlot2D != null)
                {
                    lockedSlot2D.gameObject.SetActive(false);
                }
                break;

            case BuildingSlotState.HasBuilding:
                if (lockedSlot2D != null)
                {
                    lockedSlot2D.gameObject.SetActive(false);
                }

                if (stakeOut2D != null) stakeOut2D.gameObject.SetActive(false);

                break;
        }

        if (slotPointerBehavior != null)
            slotPointerBehavior.enabled = (State == BuildingSlotState.Default);
        if (slotButton != null)
            slotButton.interactable = (State == BuildingSlotState.Default);

        if (buildingPointerBehavior != null)
            buildingPointerBehavior.enabled = (State == BuildingSlotState.HasBuilding);
    }

    public void SetState()
    {
        if (buildingData != null)
        {
            State = BuildingSlotState.HasBuilding;
        }
        else if (isMainHallSlot || isUnlocked)
        {
            State = BuildingSlotState.Default;
        }
        else
        {
            State = BuildingSlotState.Locked;
        }
    }


    private void SetBuilding()
    {
        if (isMainHallSlot)
        {
            Logger.Info("Main hall level ", GameStorage.MainHallLevel.ToString());
            Logger.Info("level ", level.ToString());
        }

        if (isMainHallSlot && GameStorage.MainHallLevel != level)
        {
            HideSelector();
            DestroySkeleton();

            RenderBuilding();

            GameStorage.MainHallLevel = level;

            return;
        }

        if (State == BuildingSlotState.HasBuilding)
        {
            var sig = BuildTooltipSignature(buildingData);
            if (string.Equals(sig, _lastTooltipSignature, StringComparison.Ordinal))
            {
                return;
            }
            _lastTooltipSignature = sig;

            ClearTooltipInstances();

            if ((buildingData?.ItemSets != null && buildingData.ItemSets.Contains("mining")) ||
                Common.IsMainHall(buildingData?.ResourceId)
            )
            {
                CheckResourceClaimStatus();

            }
            else if (buildingData?.ItemSets != null && buildingData.ItemSets.Contains("produce"))
            {
                CheckProducingStatus();
            }
            else if (buildingData?.ResourceId == "BD-18")
            {
                // temp disable
                // CheckBettingResultStatus();
            }

            if (buildingData?.ResourceId == "BD-08")
            {
                CheckPendingProductionStatus();
            }

            if (buildingData?.ResourceId == "BD-15" && !string.IsNullOrEmpty(buildingData.Properties))
            {
                var properties = TryDeserializeBuildingProperty(buildingData.Properties);
                if (properties?.productRecipe != null && properties.productRecipe.Count > 0)
                {
                    CheckAvailableResourceStatus(properties.productRecipe.FirstOrDefault().Key);
                }
            }

            return;
        };

        RenderBuilding();
    }

    public void RenderBuilding()
    {
        _buildingConfig = Common.GetBuildingConfig(buildingData.ResourceId, level);

        // set up canvas if is main hall
        if (isMainHallSlot)
        {
            gameObject.TryGetComponent<Canvas>(out var canvas);
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();

                canvas.overrideSorting = true;
                canvas.sortingLayerName = "Base";
                canvas.sortingOrder = 20;
            }

            gameObject.TryGetComponent<GraphicRaycaster>(out var graphicRaycaster);
            if (graphicRaycaster == null)
            {
                graphicRaycaster = gameObject.AddComponent<GraphicRaycaster>();
            }
        }


        // Render additional spines (trees,etc...)
        if (_buildingConfig?.additional?.Count > 0)
        {
            foreach (var building in _buildingConfig?.additional.ToList()!)
            {
                RenderBuildingSpine(building, transform);
            }
        }
        RenderBuildingSpine(_buildingConfig, transform, AfterRenderBuilding, 0);

    }

    public void RenderBuildingSpine(NewBuildingConfig buildingConfig, Transform transform, Action<NewBuildingConfig, SpineAnimator> cb = null, int spineIndex = -1)
    {
        if (buildingConfig == null) return;

        StartCoroutine(Common.loadSkeleton(buildingConfig.skeletonAssetUri, (asset, data, skeletonDataAsset) =>
        {
            StartCoroutine(IE_LoadSkeleton(
                skeletonDataAsset,
                buildingConfig,
                transform, (spineAnimator) =>
                {
                    OnSpineDoneLoading?.Invoke(slotId, skeletonDataAsset);
                    cb?.Invoke(buildingConfig, spineAnimator);
                },
                spineIndex));
        }, true));
    }

    public void AfterRenderBuilding(NewBuildingConfig buildingConfig, SpineAnimator building = null)
    {
        stakeOut2D.gameObject.SetActive(false);

        // Building slot behavior
        if (slotPointerBehavior.isSelected)
        {
            slotPointerBehavior.DeSelectSlot();
        }

        State = BuildingSlotState.HasBuilding;

        SetBuildingInteract(building);

        // Button Tooltip
        _lastTooltipSignature = BuildTooltipSignature(buildingData);
        ClearTooltipInstances();

        if (
            (buildingData?.ItemSets != null && buildingData.ItemSets.Contains("mining")) ||
            Common.IsMainHall(buildingData?.ResourceId)
        )
        {
            CheckResourceClaimStatus();

        }
        else if (buildingData?.ItemSets != null && buildingData.ItemSets.Contains("produce"))
        {
            CheckProducingStatus();
        }
        else if (buildingData?.ResourceId == "BD-18")
        {
            // temp disable
            // CheckBettingResultStatus();
        }

        if (buildingData?.ResourceId == "BD-08")
        {
            CheckPendingProductionStatus();
        }

        if (buildingData?.ResourceId == "BD-15" && !string.IsNullOrEmpty(buildingData.Properties))
        {
            var properties = TryDeserializeBuildingProperty(buildingData.Properties);
            if (properties?.productRecipe != null && properties.productRecipe.Count > 0)
            {
                CheckAvailableResourceStatus(properties.productRecipe.FirstOrDefault().Key);
            }
        }
    }

    private void SetBuildingInteract(SpineAnimator building = null)
    {
        // var buildingSkeletonObject = _baseSAList.FirstOrDefault()?.skeletonAnimation.gameObject;
        var buildingSkeletonObject = building.skeletonAnimation.gameObject;

        if (buildingButton == null)
        {
            // box collider acts as a template to set button's rect transform
            if (building != null && _boxCollider2d == null)
            {
                _boxCollider2d = buildingSkeletonObject.AddComponent<BoxCollider2D>();
            }

            var btnPosition = Vector3.zero;
            var btnSize = Vector3.one;

            buildingButton = Instantiate(buildingButtonTemplate, buildingSkeletonObject.transform).GetComponent<Button>();

            buildingButton.transform.SetSiblingIndex(0);

            buildingButton.AddComponent<ButtonBehavior>();

            Common.setObjOpacity(buildingButton.gameObject, 0f);

            // Size
            btnSize = new Vector2(_boxCollider2d.size.x, _boxCollider2d.size.y);

            // Position
            btnPosition = new Vector2(
                _boxCollider2d.offset.x,
                _boxCollider2d.offset.y
            );

            // Custom size + position (fixed)
            switch (buildingData.ResourceId)
            {
                case "BD-14":
                    switch (level)
                    {
                        case 1:
                            btnSize.x += btnSize.x * 1 / 10;
                            btnSize.y -= btnSize.y * 1 / 8;
                            break;
                        case 2:
                            btnSize.x -= btnSize.x * 1 / 8;
                            btnSize.y -= btnSize.y * 1 / 5;
                            break;
                        case 3:
                            btnSize.x -= btnSize.x * 1 / 6;
                            btnSize.y -= btnSize.y * 1 / 4;
                            break;
                    }
                    break;
                case "BD-01":
                    btnSize.y = 16.149f;
                    btnPosition.y = 2.797f;

                    break;
                case "BD-02":
                    btnSize.y = 13.698f;
                    btnPosition.y = 7.858f;

                    break;
                case "BD-05":
                    btnSize.y = 14.143f;
                    btnPosition.y = 1.785f;

                    break;
                case "BD-08":
                    btnSize.y = 15.135f;
                    btnPosition.y = 2.31f;

                    break;
                case "BD-10":
                    btnSize.x = 17.721f;
                    btnPosition.x = 0.066f;
                    break;
            }

            buildingButton.GetComponent<RectTransform>().sizeDelta = btnSize;
            buildingButton.transform.localPosition = btnPosition;

            buildingButton.onClick.AddListener(OnBuildingClick);

            Destroy(_boxCollider2d);
        }

        if (buildingPointerBehavior == null)
        {
            buildingPointerBehavior = buildingButton.AddComponent<BuildingSkeletonPointerBehavior>();
            buildingPointerBehavior.buildingSlotController = this;

            buildingPointerBehavior.OnClick = OnBuildingClick;
            buildingPointerBehavior.BuildingInfoToolTipTemplate = BuildingInfoToolTipTemplate;
        }
    }

    private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset, NewBuildingConfig buildingConfig, Transform transform, Action<SpineAnimator> cb = null, int spineIndex = -1)
    {
        yield return new WaitForSeconds(0.01f);

        // NOTE: size to Scale
        float scale = buildingConfig.scale * 1f;

        Vector3 localScale = new Vector3(scale, scale, scale);
        
        var baseSA = new SpineAnimator(asset, transform, true);
        baseSA.SetAnimation("idle");
        baseSA.setSkin(0);
        var sortingOrder = _buildingLayerOrder + (buildingConfig?.layerDelta ?? 0);
        baseSA.SetLayerSortingOrder("Base", sortingOrder);
        baseSA.Reload();

        baseSA.skeletonAnimation.gameObject.transform.localScale = localScale;
        baseSA.skeletonAnimation.gameObject.name = "BuildingSkeleton";

        _materialPropertyBlock = new MaterialPropertyBlock();
        _meshRenderer = baseSA.skeletonAnimation.gameObject.transform.GetComponent<MeshRenderer>();
        _meshRenderer.SetPropertyBlock(_materialPropertyBlock);

        Vector3 pos = baseSA.skeletonAnimation.gameObject.transform.position;
        float posY = pos.y - buildingConfig.coordinates.y;
        float posX = pos.x - buildingConfig.coordinates.x;
        pos.y = posY;
        pos.x = posX;

        baseSA.skeletonAnimation.gameObject.transform.position = pos;

        _baseSAList.Add(baseSA);

        if (spineIndex >= 0 && spineIndex < _baseSAList.Count)
        {
            var curIndex = _baseSAList.IndexOf(baseSA);
            if (spineIndex != curIndex)
            {
                _baseSAList.MoveItem(curIndex, spineIndex);
            }
        }

        yield return new WaitForEndOfFrame();
        cb?.Invoke((spineIndex == 0) ? baseSA : null);
    }

    public void HideSelector()
    {
        stakeOut2D.gameObject.SetActive(true);
        State = BuildingSlotState.Default;
        if (slotPointerBehavior != null)
        {
            slotPointerBehavior.Reset();
        }
        if (buildingPointerBehavior != null)
        {
            buildingPointerBehavior.Reset();
        }
    }

    public void DestroySkeleton()
    {
        _lastTooltipSignature = null;
        foreach (var baseSA in _baseSAList)
        {
            Destroy(baseSA.skeletonAnimation.gameObject);
        }

        _baseSAList.Clear();

        if (buildingButton != null)
        {
            Destroy(buildingButton.gameObject);
        }

        if (_claimButton != null)
        {
            Destroy(_claimButton);
        }
    }

    #region Tooltip
    private static string BuildTooltipSignature(RpcResource data)
    {
        if (data == null) return string.Empty;
        var sb = new System.Text.StringBuilder(128);
        sb.Append(data.Id).Append('|').Append(data.ResourceId).Append('|').Append(data.UpdateTime).Append('|');
        sb.Append(data.Resources?.Count ?? 0).Append('|')
          .Append(data.PendingResources?.Count ?? 0).Append('|')
          .Append(data.PendingFailResources?.Count ?? 0).Append('|')
          .Append(data.Units?.Count() ?? 0);
        if (data.Resources != null)
        {
            foreach (var kv in data.Resources)
            {
                sb.Append(";R:").Append(kv.Key).Append('=').Append(kv.Value?.EndTime).Append(':').Append(kv.Value?.QuantityUsed ?? 0);
            }
        }
        if (data.PendingResources != null)
        {
            foreach (var kv in data.PendingResources)
            {
                sb.Append(";P:").Append(kv.Key).Append('=').Append(kv.Value);
            }
        }
        if (data.PendingFailResources != null)
        {
            foreach (var kv in data.PendingFailResources)
            {
                sb.Append(";F:").Append(kv.Key).Append('=').Append(kv.Value);
            }
        }
        return sb.ToString();
    }

    public bool IsClaimable()
    {
        var validItemSets = new List<string>()
        {
            BuildingType.Mining.ToString().ToLower(),
            BuildingType.Produce.ToString().ToLower(),
        };

        var invalidBuildingIds = new List<string>()
        {
            "BD-07",
            "BD-08",
            "BD-10"
        };

        var invalidBuildingType = new List<string>()
        {
            BuildingType.Produce.ToString().ToLower()
        };

        if (Common.IsMainHall(_buildingData?.ResourceId)) return true;

        return (
            _buildingData?.ItemSets != null &&
            _buildingData.ItemSets.ToList().Find(item => validItemSets.IndexOf(item) != -1) is not null &&
            !_buildingData.ItemSets.Contains(string.Join(",", invalidBuildingType))
        );
    }
    public void CheckResourceClaimStatus()
    {
        if (!IsClaimable()) return;

        var canClaim = _buildingData?.PendingResources != null && _buildingData.PendingResources.Count > 0 && _buildingData.PendingResources.FirstOrDefault().Value > 0;

        if (canClaim)
            RenderClaimResourceButton(_buildingData?.PendingResources);
    }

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
            Debug.LogWarning($"BuildingSlotController: failed to parse BuildingProperty: {e.Message}");
            return null;
        }
    }

    public void RenderClaimResourceButton(Dictionary<string, int> resourceDict)
    {
        var property = TryDeserializeBuildingProperty(buildingData?.Properties);

        if (_claimButton == null && _baseSAList.Count > 0)
        {
            _claimButton = Instantiate(ClaimResourcePrefab, _baseSAList.FirstOrDefault()?.skeletonAnimation.gameObject.transform).GetComponent<ResourceTooltip>();

            // _ClaimButton.SetActive(false);
            _claimButton.GetComponent<RectTransform>().localPosition = new Vector3(0, 9, 0);
            // _ClaimButton.GetComponent<RectTransform>().localScale = new Vector3(1.95f, 1.95f, 1.95f);

            var resourceTooltip = _claimButton.GetComponent<ResourceTooltip>();

            resourceTooltip.baseLayerOrder = layerOrder + 7;

            var isMainHall = buildingData.ResourceId == "BD-14";

            var resourceTooltipRT = resourceTooltip.GetComponent<RectTransform>();

            // temp: customize claim button on main hall level
            if (isMainHall)
            {
                switch (level)
                {
                    case 1:
                        resourceTooltipRT.localScale = new Vector3(0.027f, 0.027f, 0.027f);
                        resourceTooltipRT.localPosition = new Vector3(-1.03f, 13.99f, 0f);
                        break;
                    case 2:
                        resourceTooltipRT.localScale = new Vector3(0.036f, 0.036f, 0.036f);
                        resourceTooltipRT.localPosition = new Vector3(-0.09f, 17.31f, 0f);
                        break;
                    case 3:
                        resourceTooltipRT.localScale = new Vector3(0.02325f, 0.02325f, 0.02325f);
                        resourceTooltipRT.localPosition = new Vector3(0.04f, 11.54f, 0f);
                        break;
                    default: break;
                }
            }
            else
            {
                resourceTooltipRT.localScale = new Vector3(0.0375f, 0.0375f, 0.0375f);

                if (buildingData.ResourceId == "BD-02")
                {
                    resourceTooltipRT.localPosition = new Vector3(0f, 12.23f, 0f);
                }
                else
                {
                    resourceTooltipRT.localPosition = new Vector3(0f, 6.18f, 0f);
                }
            }

            resourceTooltip.resourceDict = resourceDict;

            resourceTooltip.onClaim = HandleResourceClaim;
            // _ClaimButton.SetActive(true);
        }


        if (_claimButton != null && property?.productRecipe != null && property.productRecipe.Count > 0)
        {
            var harvestResourceRatio = property.GetHarvestResourceRatio(property.productRecipe, buildingData.PendingResources);

            _claimButton.SetProgress(harvestResourceRatio);
        }
    }

    public void CheckProducingStatus()
    {
        var isProducing = Common.ProductionTaskValid(buildingData);
        CreateBuildingTooltipButton(BuildingTooltip.BuildingTooltipType.Gear, buildingData.ResourceId, isActive: isProducing);
    }

    public void CheckPendingProductionStatus()
    {
        var pendingCount = buildingData?.PendingResources?.Count ?? 0;
        CreateBuildingTooltipButton(
            BuildingTooltip.BuildingTooltipType.ProductionCompletedNotify,
            buildingData?.ResourceId,
            isActive: (pendingCount > 0),
            text: pendingCount.ToString()
        );
    }

    public void CheckAvailableResourceStatus(string resourceId)
    {
        var rsQuantity = GameStorage.GetResourceQuantity(resourceId);

        CreateBuildingTooltipButton(
            BuildingTooltip.BuildingTooltipType.ProductionCompletedNotify,
            buildingData.ResourceId,
            isActive: (rsQuantity > 0),
            text: rsQuantity.ToString()
        );
    }

    public Task CheckBettingResultStatus()
    {
        _allowFetchBettingAPI = false;
        OfflineNetworkGuard.Default.RecordBlocked("BuildingSlotController.CheckBettingResultStatus", "BettingHouse disabled offline");
        return Task.CompletedTask;
    }

    private void CreateBuildingTooltipButton(
        BuildingTooltip.BuildingTooltipType toolTipType,
        string buildingId = null,
        string text = null,
        bool isActive = false
    )
    {
        if (_baseSAList.Count > 0 && isActive)
        {
            var buildingTooltip = Instantiate(BuildingTooltipPrefab, _baseSAList.FirstOrDefault()?.skeletonAnimation.gameObject.transform);
            // buildingTooltip.SetActive(true);

            var buttonTooltip = buildingTooltip.GetComponent<BuildingTooltip>();
            buttonTooltip.baseLayerOrder = layerOrder + 7;

            switch (toolTipType)
            {
                case BuildingTooltip.BuildingTooltipType.Gear:
                    buildingTooltip.GetComponent<RectTransform>().localScale = new Vector3(0.0375f, 0.0375f, 0.0375f);
                    buildingTooltip.GetComponent<RectTransform>().localPosition = new Vector3(0f, 6.3f, 0f);
                    break;
                case BuildingTooltip.BuildingTooltipType.ProductionCompletedNotify:

                    switch (buildingId)
                    {
                        case "BD-15":
                            buildingTooltip.GetComponent<RectTransform>().localScale = new Vector3(0.045f, 0.045f, 0.045f);
                            buildingTooltip.GetComponent<RectTransform>().localPosition = new Vector3(7.4f, 2.7f, 0f);
                            break;
                        default:
                            buildingTooltip.GetComponent<RectTransform>().localScale = new Vector3(0.045f, 0.045f, 0.045f);
                            buildingTooltip.GetComponent<RectTransform>().localPosition = new Vector3(7.4f, 2.7f, 0f);
                            break;
                    }

                    break;
            }

            switch (buildingId)
            {
                case "BD-18":
                    buttonTooltip.SetIcon(toolTipType, buildingId);
                    break;
                case "BD-08":
                case "BD-15":
                    buttonTooltip.SetIcon(toolTipType, buildingId, text);
                    break;
                default:
                    buttonTooltip.SetIcon(toolTipType, buildingId);
                    break;
            }

            _BuildingTooltipButtonsInstances.Add(buildingTooltip);
        }

        // _BuildingTooltipButton.SetActive(isActive);
    }

    #endregion

    public async Task<bool> HandleResourceClaim()
    {
        return await BuildingController.Instance.ClaimResource(_buildingData);
    }

    public async Task<int> GetLevel()
    {
        var property = TryDeserializeBuildingProperty(buildingData?.Properties);
        if (property?.productRecipe == null || property.productRecipe.Count == 0) return 0;
        var productResourceKey = property.productRecipe.FirstOrDefault().Key;

        var stat = await Common.GetProductEstimateStat(
            buildingData.Id,
            productResourceKey,
            buildingData.Units
        );

        return stat?.SubStat ?? 0;
    }
}
