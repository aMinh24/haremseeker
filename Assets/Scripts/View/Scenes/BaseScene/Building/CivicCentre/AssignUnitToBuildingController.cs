using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using Spine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AssignUnitToBuildingController : MonoBehaviour
{
    [Header("Units")]
    public GameObject unitPrefab;
    public GameObject parentUnit;

    public List<UnitItemCard> unitCardPool = new List<UnitItemCard>();

    [Header("Buildings")] 
    public ScrollRect leftPanelScrollRect;
    public RectTransform leftPanelScrollContent;
    [HideInInspector]
    public BuildingCard buildingCard;
        
    public GameObject buildingPrefab;
    public GameObject parentBuilding;

    public List<BuildingCard> buildingCardPool = new List<BuildingCard>();

    private BuildingCard _selectedBuilding;
    public BuildingCard selectedBuilding
    {
        get { return _selectedBuilding; }
        set
        {
            _selectedBuilding = value;
            if (value != null)
            {
                // Reset unit slots state of unselected buildings
                foreach (var building in buildingCardPool)
                {
                    if (building.buildingCardData.Id != value.buildingCardData.Id)
                    {
                        foreach (var slot in building.unitOnBuildingSlots.slotItemCards)
                        {
                            if (slot.isEmptySlot)
                            {
                                slot.ToggleCard(false);
                            }
                        }
                    }
                }
            }
        }
    }

    // public void onUnitAdded(Action cb = null)
    // {
    //     if (cb != null)
    //     {
    //         cb();
    //     }
    // }

    public List<string> unitInBuildingList = new List<string>();

    [Header("Data")]
    private bool _initDataFetched = false;
    [HideInInspector]
    public string fromBuilding = null;

    [Header("Controller")] 
    public CivicCentreController civicCentreController;
    
    [Header("NeedNotifyFeature")] 
    public List<GameFeature> GameFeaturesNeedNotify = new List<GameFeature>();
    
    //===================================

    private void Start()
    {
        print("fromBuilding " + fromBuilding);
        RefreshUI();
        
        //Tutorial
        CheckGameFeatureNotifyStatus();
    }
    
    // private void OnEnable()
    // {
    //     RefreshUI();
    // }

    public void RefreshUI()
    {
        if (!gameObject.activeSelf) return;
        
        Logger.Info("RefreshUI", "Assign Unit");

        unitCardPool.Clear();
        buildingCardPool.Clear();
        
        civicCentreController.Loader.SetActive(true);
        RenderBuildings(false);
        RenderUnits();
        civicCentreController.Loader.SetActive(false);
    }
    
    private List<UnitConfig> GetAvailableUnitConfigs()
    {
        var availableUnits = Common.gameConfig.AccountUnits;

        var unitConfigs = Common.gameConfig.Units;
        var availableUnitConfigs = new List<UnitConfig>();

        if (availableUnits.Any() && unitConfigs.Any())
        {
            availableUnitConfigs = availableUnits.Select(unitId => unitConfigs.Find(unitConfig => unitConfig.unitInfo.id == unitId.unitInfo.id)).ToList();
        }

        return availableUnitConfigs;
    }
    
    public void RenderUnits(bool isSelectMode = false)
    {
        var availableUnitConfigs = GetAvailableUnitConfigs();
        
        for (var i = 0; i < parentUnit.transform.childCount; i++)
        {
            var obj = parentUnit.transform.GetChild(i).gameObject;
            if(obj.activeSelf) Destroy(obj);
        }
        
        foreach (var unitConfig in availableUnitConfigs)
        {
            var item = Instantiate(unitPrefab, parentUnit.transform).GetComponent<UnitItemCard>();
            item.gameObject.SetActive(true);
            Common.setObjOpacity(item.gameObject, 0);
            
            item.assignUnitToBuildingController = this;
            item.unitCardData = unitConfig?.unitInfo;
            
            unitCardPool.Add(item);
        }
    }

    private void RenderBuildings(bool isSelectMode)
    {
        // foreach (var building in buildingCardPool)
        // {
        //     var data = building.buildingCardData.Id;
        //     Logger.Info("Current building", JsonConvert.SerializeObject(data));
        // }
        
        if (buildingCardPool.Count > 0) return;

        var availableBuildings = Common.gameConfig.GameStorage.BuildingsOnMap.Values.Where(x => x.ItemSets.Contains("mining") && x.ResourceId != "BD-14").ToList();
        
        for (var i = 0; i < parentBuilding.transform.childCount; i++)
        {
            var obj = parentBuilding.transform.GetChild(i).gameObject;
            if(obj.activeSelf) Destroy(obj);
        }
        
        var sortedIds = availableBuildings.Select(x => $"{x.ResourceId}|{x.Id}").ToList();
        
        sortedIds.Sort();

        foreach (var sortedId in sortedIds)
        {
            var instanceId = sortedId.Split("|")[1];
            var building = Common.gameConfig.GameStorage.BuildingsOnMap[instanceId];
            
            var item = Instantiate(buildingPrefab, parentBuilding.transform).GetComponent<BuildingCard>();

            item.OnBuildingSlotRender = OnBuildingSlotRender;
            
            item.gameObject.SetActive(true);

            if (fromBuilding != null && fromBuilding == instanceId)
            {
                item.transform.SetSiblingIndex(0);
            }
            
            item.buildingCardData = building;
            item.buildingCardPool = buildingCardPool;
            item.unitCardPool = unitCardPool;

            item.assignUnitToBuildingController = this;
            unitInBuildingList.AddRange(building.Units);
            buildingCardPool.Add(item); 
        }
    }

    public void OnBuildingSlotRender(GameObject slot)
    {
        slot.TryGetComponent(out GameFeature gameFeature);
        if (gameFeature != null)
        {
            GameFeaturesNeedNotify.Add(gameFeature);
        }
    }

    public async Task<bool> AddUnitToBuilding(UnitInfo unitInfo, BuildingCard building)
    {
        var buildingCardData = building.buildingCardData;
        
        try
        {
            var raw = buildingCardData?.Properties?.Trim();
            BuildingProperty property = null;
            if (!string.IsNullOrEmpty(raw) && raw.StartsWith("{"))
            {
                try
                {
                    property = JsonConvert.DeserializeObject<BuildingProperty>(raw);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"AssignUnitToBuildingController: failed to parse BuildingProperty: {ex.Message}");
                }
            }
            string productKey = null;
            if (property?.productRecipe?.Count > 0) {
                productKey = property.productRecipe.FirstOrDefault().Key;
            }
            print($"AddUnitToBuilding {buildingCardData.Id} {buildingCardData.Slot} {productKey} {unitInfo.id}");
            var rs = await ServerController.Instance.Rpc.AddUnitToMap(
                Common.gameConfig.Session,
                buildingCardData.Id,
                buildingCardData.Slot,
                productKey,
                unitInfo.id
            );
            if (rs)
            {
                Logger.Info("AddUnitToMap",$"Add Unit {unitInfo.id} on {buildingCardData.Name} Success!");
                
                // Tutorial
                Common.gameConfig.Tutorial.Do("NV5_2");
                
                return true;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return false;
    }

    public async Task AddUnitToBuildingDelegate(UnitInfo unitInfo)
    {
        var rs = await AddUnitToBuilding(unitInfo, selectedBuilding);
        if (rs)
        {
            selectedBuilding.OnUnitAdded(unitInfo);
            await GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);
            await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);

        }
    }

    public void SetSelectedBuildingCard(BuildingCard buildingCard)
    {
        selectedBuilding = buildingCard;
    }

    public void SetUnitCardState(bool isActive = false)
    {
        foreach (var item in unitCardPool)
        {
            item.Reload(isActive);
        }
    }
    
    private void CheckGameFeatureNotifyStatus()
    {
        Logger.Info("current mission ", JsonConvert.SerializeObject(Common.gameConfig.Tutorial.Data.Progress));

        var progress = Common.gameConfig.Tutorial.Data.Progress.FirstOrDefault(progress =>
            progress.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);

        if (progress == null) return;
        
        var mission = Common.BaseTutorialMissionContentData.Mission
            .FirstOrDefault(m => m.Id == Common.gameConfig.Tutorial.Data.CurrentMissionId);
        
        var currentTaskIndex = progress.GetUnFinishedTaskIndex();
        var task = mission?.CurrentLang.Tasks.ElementAtOrDefault(currentTaskIndex);

        // Reset if current task null
        if (
            task == null
        )
        {
            ValidateGameFeatureNotify(new List<string>(){""});
            return;
        }
        
        ValidateGameFeatureNotify(task.GameFeaturesNeedNotify);
    }
    
    public void ValidateGameFeatureNotify(List<string> needNotifyGameObjects)
    {
        GameFeaturesNeedNotify.ForEach(gameFeature =>
        {
            print("needNotifyGameObjects " + JsonConvert.SerializeObject(needNotifyGameObjects));
            print("gameFeature.gameObject.name " + gameFeature.gameObject.name);
               
            gameFeature.SetNotifier(needNotifyGameObjects.Contains(gameFeature.gameObject.name));
        });
    }
}
