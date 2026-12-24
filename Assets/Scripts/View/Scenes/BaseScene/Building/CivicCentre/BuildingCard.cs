using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EditorCools;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BuildingCard : MonoBehaviour
{
    [Header("UI")]
    public Sprite cardActive;
    public Sprite cardDisable;
    public List<Sprite> elementBackgroundBuilding;
    public TextMeshProUGUI productivityBuilding;
    public Image imgBuilding;
    public TextMeshProUGUI nameBuilding;
    public Image imgElement;
    public TextMeshProUGUI bonus;
    public TextMeshProUGUI startCount;
    public bool isSelecting = false;
    
    // [Header("Slot")]
    // public GameObject slotPrefabs;
    // public GameObject parentSlot;
    private int checkSlotItem = 0;
    private int totalSlot = 5;
    private int slotIndex = 0;

    [FormerlySerializedAs("assignUnitController")] [Header("Controller")]
    public AssignUnitToBuildingController assignUnitToBuildingController;
    public UnitOnBuildingSlots unitOnBuildingSlots;

    [Header("Data")]
    private RpcResource _buildingCardData;
    public RpcResource buildingCardData
    {
        get { return _buildingCardData; }
        set
        {
            _buildingCardData = value;
            
            if (value != null)
            {
                SetDataBuilding(value);
                if (value.Units.Any())
                {
                    foreach (var unitId in value.Units)
                    {
                        // OnUnitAdded(unitId);
                    }
                    // AssignUnitItemCardToBuildingSlot(value.Units.ToList());
                }
            }
        }
    }

    public List<BuildingCard> buildingCardPool;
    public List<UnitItemCard> unitCardPool;

    public List<SlotItemCard> slotItemCards;

    [Header("Delegate")] 
    public Action<GameObject> OnBuildingSlotRender;

    private void Awake()
    {
        this.enabled = true;
    }
    private async void Start()
    {
        await GetProductionRateBonus();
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
            Debug.LogWarning($"BuildingCard: failed to parse BuildingProperty: {e.Message}");
            return null;
        }
    }

    public void SetDataBuilding(RpcResource building)
    {
        var buildingProperty = TryDeserializeBuildingProperty(building?.Properties);
        var element = buildingProperty != null ? (int)buildingProperty.element : 0;
        var sprite = elementBackgroundBuilding[element];
        imgElement.sprite = sprite;
        StartCoroutine(Common.RenderBuildingIcon(building.ResourceId, imgBuilding));

        nameBuilding.text = Common.GetBuildingName(building.ResourceId);

        int indexStart = _buildingCardData.Rarity ;
        startCount.text =indexStart.ToString();
        
        var unitInfoList = Common.gameConfig.Units
        .Where(unitConfig => building.Units.ToList().IndexOf(unitConfig.unitInfo.id) != -1)
        .Select(unitConfig => unitConfig.unitInfo)
        .ToList();

        // print("unitInfoList " + JsonConvert.SerializeObject(unitInfoList));

        unitOnBuildingSlots.unitOnBuildingData = unitInfoList;
        unitOnBuildingSlots.onSlotClick = ClickSlotItem;
        unitOnBuildingSlots.onUnitRemove = RemoveUnitDelegate;
        
        slotItemCards = unitOnBuildingSlots.RenderSlots(buildingCardData, OnBuildingSlotRender);
    }
    
    public async Task OnUnitAdded(UnitInfo unitData)
    {
        var index = slotItemCards.FindIndex(x => x.isEmptySlot);

        // print("Unit data added " + unitData.id);
        // print("Unit data index " + index);

        if (!slotItemCards[index].isSelecting) return;
        
        if (slotItemCards[index].isSelecting)
        {
            assignUnitToBuildingController.SetUnitCardState();

            slotItemCards[index].setUnit(unitData, buildingCardData);
            
            var targetUnitCard = unitCardPool.Find(unitCard => unitCard.unitCardData.id == unitData.id);
            targetUnitCard.gameObject.SetActive(false);
        }

        await GetProductionRateBonus();
        //Check next button can click and select continute unit
        //slotItemCards[index+1].
        unitOnBuildingSlots.ClickSlotItem();
    }

    public async Task<bool> RemoveUnitFromBuilding(UnitInfo unitInfo, RpcResource buildingCardData)
    {
        try
        {
            var property = TryDeserializeBuildingProperty(buildingCardData?.Properties);
            string productKey = null;
            if (property?.productRecipe?.Count > 0) {
                productKey = property.productRecipe.FirstOrDefault().Key;
            }
            
            if (Logger.EnableVerboseLogs)
            {
                print("unit remove from building " +  buildingCardData.Id);
                print("unit remove from building " +  buildingCardData.Slot);
                print("unit remove from building " +  productKey);
                print("unit remove from building " +  unitInfo.id);
            }

            var rs = await ServerController.Instance.RpcClient.DeleteUnitToMap(
                Common.gameConfig.Session,
                buildingCardData.Id,
                buildingCardData.Slot,
                productKey,
                unitInfo.id
            );
            if (rs)
            {
                Logger.Info("RemoveUnitFromMap",$"Remove Unit {unitInfo.id} from {buildingCardData.Name} Success!");
                return true;
                // OnUnitRemoved(unitId);
            }
        }
        catch (Exception e)
        {
            Logger.Info("RemoveUnitFromMap Error ", e.ToString());
        }
        return false;
    }

    public async Task RemoveUnitDelegate(UnitInfo unitInfo)
    {
        var rs = await RemoveUnitFromBuilding(
            unitInfo,
            buildingCardData
        );

        if (rs)
        {
            OnUnitRemoved(unitInfo.id);
            
            await GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
        }
    }

    public async Task OnUnitRemoved(string unitId)
    {
        var index = slotItemCards.FindIndex((item) =>
            item.unitData?.id == unitId);

        if (index < 0) return;

        // unitCardPool.Add(slotItemCards[index].unitItemCard);

        assignUnitToBuildingController.SetUnitCardState();

        slotItemCards[index].unitData = null;
        slotItemCards[index].setState(CardState.Disabled);

        if (assignUnitToBuildingController?.selectedBuilding != null)
        {
            foreach (var slotItemCard in assignUnitToBuildingController.selectedBuilding.slotItemCards)
            {
                if (slotItemCard.isSelecting)
                {
                    assignUnitToBuildingController.SetUnitCardState();
                
                    slotItemCard.ToggleCard(false);
                }
            }
        }

        foreach (var itemCard in slotItemCards)
        {
            if (itemCard.isEmptySlot)
            {
                itemCard.transform.SetAsLastSibling();
            }
        }

        var targetUnitCard = unitCardPool.Find(unitCard => unitCard.unitCardData.id == unitId);
        targetUnitCard.gameObject.SetActive(true);
        
        await GetProductionRateBonus();
    }

    public void ClickSlotItem(bool isSelected)
    {
        assignUnitToBuildingController.SetUnitCardState(!isSelected);

        var currentBuildingCard = isSelected ? null : this;

        assignUnitToBuildingController.SetSelectedBuildingCard(currentBuildingCard);
        // assignUnitController.selectedBuilding = currentBuildingCard;
    }

    public void checkSlot()
    {
        if (checkSlotItem < totalSlot)
        {
            // RenderSlot();
        }

    }

    public async Task GetProductionRateBonus()
    {
        var property = TryDeserializeBuildingProperty(_buildingCardData?.Properties);
        var productKey = property?.productRecipe?.Count > 0
            ? (property.productRecipe.FirstOrDefault().Key ?? "")
            : "";
        
        int currentStat = 0;
        int baseStat = 0;

        var unitOnBuildingList = unitOnBuildingSlots.slotItemCards.Select(card => card?.unitData?.id).OfType<string>() ;
        
        var currentTask = await GetProductEstimateStat(
            _buildingCardData.Id,
            productKey,
            unitOnBuildingList
        );
        
        if (currentTask != null)
        {
            currentStat = currentTask.Stat;
        }
        
        var baseTask = await GetProductEstimateStat(
            _buildingCardData.Id,
            productKey,
            Enumerable.Empty<string>()
        );
        
        if (baseTask != null)
        {
            baseStat = baseTask.Stat;
        }
        
        bonus.text = $"+{(currentStat - baseStat).ToString("0.##")}/h";
    }
    
    public async Task<RpcResourceOnTask> GetProductEstimateStat(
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
        catch(Exception e)
        {
            Logger.Exception(e);
        }

        return resourceStat;
    }
}

