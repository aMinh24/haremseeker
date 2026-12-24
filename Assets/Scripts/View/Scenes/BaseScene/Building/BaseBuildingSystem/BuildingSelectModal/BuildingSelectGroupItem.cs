using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BuildingSelectGroupItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public BuildingSelectModal buildingSelectModal;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI nameTMP;
    [SerializeField] private TextMeshProUGUI levelTMP;
    public Transform starTrans;
    public GameObject star;
    private List<GameObject> starList = new List<GameObject>(){};
    [SerializeField] private TextMeshProUGUI descTMP;
    [SerializeField] private TextMeshProUGUI quantityTMP;

    [SerializeField] private Image buildingImg;
    [SerializeField] private Image backgroundImg;
    [SerializeField] private List<Sprite> bgs;

    [SerializeField] public Button Button;

    private RpcResource _buildingData;
    public RpcResource buildingData
    {
        get { return _buildingData; }
        set
        {
            _buildingData = value;
        }
    }
    
    //create quantity (int) property, if set to 0, set quantity text blank, else show it
    private int _quantity = 1;
    public int quantity
    {
        get { return _quantity; }
        set
        {
            _quantity = value; 
            SetQuantity(value);
        }
    }

    private void Awake()
    {
        Button.onClick.AddListener(async () =>
        {
            if (buildingSelectModal == null || buildingData == null) return;
            var selectedSlot = buildingSelectModal.selectedSlot;

            buildingSelectModal.buildingItemList =
                buildingSelectModal.buildingItemList.FindAll((building) =>
                    building?.buildingData != null && building.buildingData.ResourceId != buildingData.ResourceId);

            await AddBuildingToSlot(selectedSlot, buildingData);
        });
    }

    private void Start()
    {
        if (_buildingData == null) return;

        nameTMP.text = Common.GetBuildingName(_buildingData.ResourceId);

        if (
            starList.Count == 0 &&
            _buildingData.Rarity > 0
            )
        {
            for (int i = 0; i < _buildingData.Rarity; i++)
            {
                Instantiate(star, starTrans).SetActive(true);
                starList.Add(star);
            }
        }


        descTMP.text = (Common.GetBuildingDesc(_buildingData.ResourceId) ?? string.Empty).ToFormattedItemDescription(new Dictionary<string, string>());

        StartCoroutine(Common.RenderBuildingIcon(_buildingData.ResourceId, buildingImg));

        if (buildingSelectModal?.buildingItemList != null)
        {
            buildingSelectModal.buildingItemList.Add(gameObject.GetComponent<BuildingSelectGroupItem>());
        }
    }

    private void SetQuantity(int itemQuantity)
    {
        quantityTMP.text = $"{LanguageKeys.InventoryQuantity.Text()}: {itemQuantity}";
    }
    

    public async Task AddBuildingToSlot(BuildingSlotController selectedBuildingSlot, RpcResource buildingData)
    {
        if (selectedBuildingSlot == null || buildingData == null) return;
        buildingSelectModal?.SetLoaderState(true);

        BuildingProperty property = null;
        var rawProperties = buildingData.Properties?.Trim();
        if (!string.IsNullOrEmpty(rawProperties) && rawProperties.StartsWith("{"))
        {
            try
            {
                property = JsonConvert.DeserializeObject<BuildingProperty>(rawProperties);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"BuildingSelectGroupItem: failed to parse BuildingProperty: {e.Message}");
            }
        }
        string productKey = null;
        if (property?.productRecipe?.Count > 0)
        {
            productKey = property.productRecipe.FirstOrDefault().Key;
        }

        try
        {
            selectedBuildingSlot.baseBuildingController.addFakeBuilding(selectedBuildingSlot, buildingData);
            buildingSelectModal?.SetLoaderState(false);
            ModalController.Instance.CloseModal(this.gameObject);

            var rs = await ServerController.Instance.RpcClient.AddResourceToMap(
                Common.gameConfig.Session,
                buildingData.Id,
                selectedBuildingSlot.slotId,
                productKey);

            if (rs)
            {
                // Tutorial
                SetTutorialAction();

                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                {
                    ResourceCategories.Building,
                    ResourceCategories.BuildingOnMap,
                    ResourceCategories.Resource
                });
            }
            else
            {
                selectedBuildingSlot.baseBuildingController.removeFakeBuilding(selectedBuildingSlot, buildingData);

                ModalController.Instance.ShowAlert(
                    "Error",
                    "Please try again"
                );
            }
        }
        catch (Exception e)
        {
            buildingSelectModal?.SetLoaderState(false);
            Logger.Info("Exception", "Add building to slot ERROR " + e);
            ModalController.Instance.ShowAlert(
                "Error",
                "Please try again"
            );
        }


        return;
    }

    private void SetTutorialAction()
    {
        if (buildingData == null) return;
        switch (buildingData.ResourceId)
        {
            case "BD-15":
                Common.gameConfig.Tutorial.Do("NV2_1");
                break;
            case "BD-02":
                Common.gameConfig.Tutorial.Do("NV5_1");
                break;
            default: break;
        }
    }
    
    public void ToggleClick(bool isActive)
    {
        Button.interactable = isActive;
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        // MouseMgr.SetCursor(1);
        // SoundManager.Instance.PlaySfx(SfxClips.HoverMain);
        // backgroundImg.sprite = bgs[1];
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // if (!eventData.fullyExited) return;
        // MouseMgr.SetCursor(0);
        // backgroundImg.sprite = bgs[0];
    }
}
