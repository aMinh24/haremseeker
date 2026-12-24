using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;

public class BuildingConstructionSection : MonoBehaviour
{
    [Header("UI")]
    public GameObject InventoryLoader;

    public GameObject Loader;

    public Transform frameListTf;
    public List<FrameTile> frameTileList;
    public FrameTile frameTileTemplate;

    public Button constructBtn;
    public RequiredResourceList requiredResourceList;

    private FrameTile _currentItemInInventory = null;
    public FrameTile CurrentItemInInventory
    {
        get => _currentItemInInventory;
        set
        {
            if (_currentItemInInventory != null)
            {
                _currentItemInInventory.IsSelected = false;
            }

            _currentItemInInventory = value;

            if (_currentItemInInventory != null)
            {
                _currentItemInInventory.IsSelected = true;
            }

            OnCurrentItemInInventoryChange();
        }
    }

    public void OnCurrentItemInInventoryChange()
    {
        if (CurrentItemInInventory == null)
        {
            AddImage.gameObject.SetActive(true);
            SelectedFrameButton.gameObject.SetActive(false);

        }
        else
        {
            AddImage.gameObject.SetActive(false);
            SelectedFrameButton.gameObject.SetActive(true);
        }

        RenderRequiredResource();
    }

    public GameObject buildingInfoPopup;

    public Image AddImage;
    public Button SelectedFrameButton;

    public TextMeshProUGUI FrameDescription;

    public List<Sprite> resourceSprites = new List<Sprite>(5);

    [HideInInspector]
    public string BuildingInstanceId;
    private RpcResource BuildingData =>
        Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;

    private readonly Throttle _throttle = new Throttle(1);
    public Image mainBg;

    // public Canvas navigationButtonGroup;

    //===========================================    

    private void Awake()
    {
        constructBtn.onClick.AddListener(async () =>
        {
            await GachaBuilding();
        });

        DeviceScale();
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

    // private void Start()
    // {
    //     print("start");
    //     RefreshUI();
    // }

    private void OnEnable()
    {
        print("OnEnable");
        RefreshUI();
    }

    public void RefreshUI()
    {
        print("gameObject.activeSelf " + gameObject.activeSelf);
        print("BuildingInstanceId " + BuildingInstanceId);

        if (!gameObject.activeSelf) return;
        if (string.IsNullOrEmpty(BuildingInstanceId)) return;

        RenderInventory();
        DeselectCurrentFrame();
        RenderRequiredResource();

        print("building construction > RefreshUI");
    }

    private void RenderInventory()
    {
        print("RenderFrame");
        // Reset list 
        foreach (Transform child in frameListTf)
        {
            if (!child.gameObject.activeSelf) continue;
            Destroy(child.gameObject);
        }

        frameTileList.Clear();

        InventoryLoader.SetActive(true);

        GetInventoryFrames();
        InventoryLoader.SetActive(false);
    }

    private ProductRecipe GetProductInput()
    {
        var productKey = "";
        var recipeDict = new Dictionary<string, ProductRecipe>();
        var raw = BuildingData?.Properties?.Trim();
        if (string.IsNullOrEmpty(raw) || !raw.StartsWith("{")) return null;
        BuildingProperty buildingProps = null;
        try
        {
            buildingProps = JsonConvert.DeserializeObject<BuildingProperty>(raw);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"BuildingConstructionSection: failed to parse BuildingProperty: {e.Message}");
            return null;
        }
        if (buildingProps?.gachaRecipes == null) return null;

        if (CurrentItemInInventory == null)
        {
            productKey = "NO-FRAME";
            recipeDict = buildingProps.gachaRecipes;
        }
        else
        {
            productKey = CurrentItemInInventory.frameData.ResourceId;
            recipeDict = buildingProps.gachaRecipes;
        }

        return Common.GetValueOrDefault(
            recipeDict,
            productKey
        );
    }

    private void RenderRequiredResource()
    {
        print("render required resource");
        var defaultInput = GetProductInput()?.input["default"];

        if (defaultInput == null)
        {
            Logger.Error("RenderRequiringResources", "Invalid default input");
            return;
        }

        var dict = GetDictFromResourceInputList(defaultInput.resources);
        if (CurrentItemInInventory != null)
        {
            dict.Remove(CurrentItemInInventory.frameData.ResourceId);
        }

        requiredResourceList.Render(dict);

        constructBtn.interactable = CanProduce(dict);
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

    private void GetInventoryFrames()
    {
        var myResources = Common.gameConfig.GameStorage.Resources;

        foreach (var item in myResources.Values)
        {
            if (!ArtworkConstructionController.IsFrame(item.ResourceId)) continue;

            var element = ArtworkConstructionController.GetElementTypeByResourceId(item.ResourceId);

            for (var i = 0; i < item.Count; i++)
            {
                CreateFrameTile(item);
            }
        }
    }

    private FrameTile CreateFrameTile(RpcResource resource)
    {
        Logger.Info("frame resource", JsonConvert.SerializeObject(resource));
        var controller = Instantiate(frameTileTemplate, frameListTf);

        controller.gameObject.SetActive(true);
        controller.resourceSprites = resourceSprites;
        controller.Render(resource);
        controller.OnSelect = HandleOnFrameSelect;
        frameTileList.Add(controller);

        return controller;
    }

    private void HandleOnFrameSelect(FrameTile selectingItem)
    {
        CurrentItemInInventory = selectingItem;

        RenderSelectedFrameToGacha();
    }

    private void RenderSelectedFrameToGacha()
    {
        var image = SelectedFrameButton.GetComponent<Image>();
        image.sprite = resourceSprites.ElementAt((int)ArtworkConstructionController.GetElementTypeByResourceId(CurrentItemInInventory.frameData.ResourceId));

        SetFrameDescription();

        SelectedFrameButton.onClick.AddListener(DeselectCurrentFrame);
    }

    private void SetFrameDescription()
    {
       
        switch (CurrentItemInInventory?.frameData?.ResourceId)
        {
            case "R-16":
                FrameDescription.text =  LanguageKeys.DetailGachaBuilding.Text()+ " "+LanguageKeys.BuildingCoal.Text();
                break;
            case "R-17":
                FrameDescription.text =  LanguageKeys.DetailGachaBuilding.Text() + " "+LanguageKeys.BuildingWealth.Text();
                break;
            case "R-18":
                FrameDescription.text =  LanguageKeys.DetailGachaBuilding.Text() + " "+LanguageKeys.BuildingLumber.Text();
                break;
            case "R-19":
                FrameDescription.text =  LanguageKeys.DetailGachaBuilding.Text() +  " "+LanguageKeys.BuildingStone.Text();
                break;
            default:
                FrameDescription.text = LanguageKeys.ArtworkConstructionDescription.Text();
                break;
        }
        
       
    }

    private void DeselectCurrentFrame()
    {
        CurrentItemInInventory = null;
        SetFrameDescription();
    }

    private async Task GachaBuilding()
    {
        constructBtn.interactable = false;

            try
            {
                var resourceId = CurrentItemInInventory != null ? CurrentItemInInventory.frameData.ResourceId : "";
                print("resourceId" + resourceId);
                
                var rs = await ServerController.Instance.RpcClient.BuildingGacha(Common.gameConfig.Session, resourceId);
                if (rs.Count() > 0)
                {
                    var newBuildingIdList = rs.ToList();

                    foreach (var buildingId in newBuildingIdList)
                    {
                        // var building = Common.gameConfig.GameStorage.Buildings.GetValueOrDefault(buildingId);
                        var buildingRs =
                            await ServerController.Instance.RpcClient.ListResource(Common.gameConfig.Session, "building");
                        var building = buildingRs.ToList().Find((building) => building.Id == buildingId);

                        ModalController.Instance.ShowObtainableBuilding(building);
                    }

                    await GameStorage.ReloadResourceByCategories(
                        new List<ResourceCategories>()
                        {
                            ResourceCategories.Building,
                            ResourceCategories.Resource
                        }
                    );

                    // Tutorial
                    Common.gameConfig.Tutorial.Do("NV6_1");

                    if (resourceId != null)
                    {
                        DeselectCurrentFrame();
                        RenderInventory();
                    }

                    RenderRequiredResource();
                }
            }
            catch (Exception e)
            {
                Logger.Exception(e);

                // insufficient resource

                // server error
                ModalController.Instance.ShowAlert(title: "Error", message: "Please try again!");
            }
            finally
            {
                constructBtn.interactable = true;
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

    public void PopUpBuildingInfo()
    {
        buildingInfoPopup.SetActive(true);
    }

    private bool CanProduce(Dictionary<string, int> dict)
    {
        // Check if enough resource to produce egg
        return requiredResourceList.HasEnoughQuantity;
    }

}