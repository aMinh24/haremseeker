using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using HaremSeeker.Contracts;

public class LandInformation : MonoBehaviour
{
    public Transform ScrollViewContentTrans;
    public Transform LeftPanel;
    public Transform RightPanel;

    [Header("Prefabs")]
    public GameObject ColumnTable;
    public GameObject SingleRowTable;

    public GameObject LandInformationTableRow;
  
    private bool _isInit = false;

    [Serializable]
    public class BuildingInfoField
    {
        public string Id;
        public Sprite Icon;
        public LocalizedString Name = new();
    }

    [Header("Special Building Info")]
    [SerializeField]
    public List<BuildingInfoField> BD14InfoFields;
    [SerializeField]
    public List<BuildingInfoField> BD07InfoFields;
    [SerializeField]
    public List<BuildingInfoField> BD08InfoFields;
    [SerializeField]
    public List<BuildingInfoField> BD10InfoFields;
    [SerializeField]
    public List<BuildingInfoField> BD15InfoFields;
    [SerializeField]
    public List<BuildingInfoField> BD11InfoFields;
    
    private const string MAIN_HALL_ID = "BD-14";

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
            Debug.LogWarning($"LandInformation: failed to parse BuildingProperty: {e.Message}");
            return null;
        }
    }

    private void Start()
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (!gameObject.activeSelf) return;

        for (var i = 0; i < LeftPanel.transform.childCount; i++)
        {
            var obj = LeftPanel.transform.GetChild(i).gameObject;
            if(!obj.activeSelf) continue;
            Destroy(obj);
        }
        
        for (var i = 0; i < RightPanel.transform.childCount; i++)
        {
            var obj = RightPanel.transform.GetChild(i).gameObject;
            if(!obj.activeSelf) continue;
            Destroy(obj);
        } 
        
        var buildingsOnMap = Common.gameConfig?.GameStorage?.BuildingsOnMap;
        var mainHallBuilding = buildingsOnMap?.Values.ToList()
            .Find(bd => bd != null && bd.ResourceId == MAIN_HALL_ID);
        
        RenderStorageInfo();
       // GenResourceInfo("Inventory", Common.gameConfig.GameStorage.Resources.Values.ToList(), true);
        RenderCivicCentreProductionRateInfo(mainHallBuilding);
        RenderBuildingsInfo();
    }

    private async void ShowDebugBluePrint()
    {
        var serverConfig = await GameStorage.GetServerConfig();
        if(ServerController.IsDevServer && serverConfig.debugMode && Common.gameConfig.GameStorage.Blueprints.Count > 0)
        {
            GenResourceInfo("Blueprint", Common.gameConfig.GameStorage.Blueprints.Values.ToList(), false);
        }
    }

    private void RenderStorageInfo()
    {
        var tableBodyTrans = RenderTable(ColumnTable, LanguageKeys.CivicStorageCategory.Text(), LeftPanel);

        var resources = Common.gameConfig?.GameStorage?.Resources;
        if (resources == null) return;

        foreach (var resourceId in DisplayResourceMgr.DisplayResourceList)
        {
            var resource = resources.Values.FirstOrDefault(x => x.ResourceId == resourceId);
            if(resource is null) continue;
            
            var resourceProductivity = Common.GetTotalResourceProductivity(resourceId).ToString();
            var rowValue = $"{Common.FormatMoney(resource.Count)}<color=#00EEB0><size=33px>(+{resourceProductivity}/h)</size></color>";
            
            RenderTableRow(
                Common.GetResourceName(resource.ResourceId),
                tableBodyTrans,
                resourceId: resourceId,
                value: rowValue
            );
        }
    }
    
    private void GenResourceInfo(string header, List<RpcResource> resources, bool isLeftPanel = true)
    {
        var tableBodyTrans = RenderTable(ColumnTable, header, isLeftPanel ? LeftPanel: RightPanel);

        foreach (var resource in resources)
        {
            if(DisplayResourceMgr.DisplayResourceList.Contains(resource.ResourceId)) continue;
            
            if(resource.Count == 0) continue;
            
            var rowValue = $"{Common.FormatMoney(resource.Count)}";

            var resourceId = resource.ResourceId;
            
            if (resourceId.StartsWith("BP|E"))
            {
                resourceId = resourceId.Replace("|","");
            }
            
            RenderTableRow(
                Common.GetResourceName(resource.ResourceId),
                tableBodyTrans,
                resourceId: resourceId,
                value: rowValue
            );
        }
    }
    
    private void RenderBuildingsInfo()
    {
        var ValidBuildingTypes = new List<string>()
        {
            BuildingType.Mining.ToString(),
            BuildingType.Produce.ToString(),
        };


        var SpecialBuildings = new List<string>()
        {
            MAIN_HALL_ID,
            "BD-07",
            "BD-08",
            "BD-10",
            "BD-11"
        };

        var InvalidBuildings = new List<string>()
        {
            "BD-18","BD-15"
        };

        var tableBodyTrans = RenderTable(SingleRowTable,  LanguageKeys.CivicResourceBuildingCategory.Text(), LeftPanel);

        var buildings = Common.gameConfig?.GameStorage?.BuildingsOnMap?.Values;
        if (buildings == null) return;
        foreach (var building in buildings)
        {
            // Not rendering invalid building
            if (building?.ItemSets == null
                || building.ItemSets.Intersect(ValidBuildingTypes).Count() < 0
                || InvalidBuildings.Contains(building.ResourceId))
                continue;

            if (SpecialBuildings.Contains(building.ResourceId))
            {
                // var siblingIndex = SpecialBuildings.IndexOf(buildingVal.ResourceId) + 1;
                var siblingIndex = (building.ResourceId == MAIN_HALL_ID) ? 1 : -1;

                GetSpecificBuildingsInfo(building, siblingIndex);
                continue;
            }

            var raw = building.Properties?.Trim();
            if (string.IsNullOrEmpty(raw) || !raw.StartsWith("{")) continue;
            var property = TryDeserializeBuildingProperty(raw);
            if (property?.productRecipe == null || property.productRecipe.Count == 0) continue;

            var productRecipe = property.productRecipe.ElementAt(0).Value;
            if (productRecipe?.output == null || productRecipe.output.Count == 0) continue;

            var outputProductId = productRecipe.output[0];

            var harvestResourceRatio = building.PendingResources != null && building.PendingResources.Count > 0
                ? property.GetHarvestResourceRatio(property.productRecipe, building.PendingResources)
                : 0f;

            var progress = harvestResourceRatio;
            var currentYield = building.PendingResources != null && building.PendingResources.TryGetValue(outputProductId, out var yieldVal) ? yieldVal : 0;

            // Building data
            var rarity = building.Rarity.ToString();

            var buildingRecordTitle = $"{Common.GetBuildingName(building.ResourceId)} LV{rarity}";
            var labelText = $"{currentYield} / {productRecipe.maxCapacity.ToString()}";

            RenderTableRow(
                buildingRecordTitle,
                tableBodyTrans,
                progressRatio: progress,
                progressLabelText: labelText
            );
        }
    }

    private void GetSpecificBuildingsInfo(RpcResource building, int siblingIndex)
    {
        Transform tableBodyTrans = null;
        var infoFields = new List<BuildingInfoField>();

        var columnTableList = new List<string>() { MAIN_HALL_ID };
        var SingleRowTableList = new List<string>() {"BD-07","BD-08","BD-10","BD-11"};
            
        infoFields = building.ResourceId switch
        {
            "BD-07" => BD07InfoFields,
            "BD-08" => BD08InfoFields,
            "BD-10" => BD10InfoFields,
            "BD-11" => BD11InfoFields,
            "BD-15" => BD15InfoFields,
            MAIN_HALL_ID => BD14InfoFields,
            _ => infoFields
        };

        if (columnTableList.IndexOf(building.ResourceId) != -1)
        {
            tableBodyTrans = RenderTable(
                ColumnTable, 
                Common.GetBuildingName(building.ResourceId), 
                RightPanel,                     
                siblingIndex: siblingIndex
            );

            foreach (var field in infoFields)
            {
                var value = "";
                var fieldName = field.Name.GetLocalizedString();
                LocalizationManager.GetLocalizedString(LanguageKeys.Hero);
                if (fieldName == LocalizationManager.GetLocalizedString(LanguageKeys.Hero))
                {
                    var totalUnit = Common.gameConfig?.AccountUnits;
                    value = totalUnit != null && totalUnit.Count >= 0 ? totalUnit.Count.ToString() : "?";
                }
                else if (fieldName == LocalizationManager.GetLocalizedString(LanguageKeys.CivicCentreBuildingTitle))
                {
                    var totalBuilding = Common.gameConfig?.GameStorage?.Buildings;
                    value = totalBuilding != null && totalBuilding.Count >= 0 ? totalBuilding.Count.ToString() : "?";
                }
                else if (fieldName == LocalizationManager.GetLocalizedString(LanguageKeys.Rune))
                {
                    var totalCard = Common.gameConfig?.GameStorage?.CardRunes;
                    value = totalCard != null && totalCard.Count >= 0 ? totalCard.Count.ToString() : "?";
                }

                // RenderColumnTableRow(building, tableBodyTrans, field.Icon);
                RenderTableRow(
                    field.Name.GetLocalizedString(),
                    tableBodyTrans,
                    value: value
                    // iconSprite: field.Icon
                );
            }
        }
        
        else if (SingleRowTableList.IndexOf(building.ResourceId) != -1)
        {
            if (building.Resources == null || building.Resources.Count <= 0) return;
            
            tableBodyTrans = RenderTable(
                SingleRowTable, 
                Common.GetBuildingName(building.ResourceId), 
                RightPanel,
                siblingIndex: siblingIndex
            );
            
            if (building.ResourceId == "BD-08")
            {
                const string unitType = "UNIT";
                const string eggType = "R";

                var productionRowRendered = false;
                var hatchingRowRendered = false;

                var productionRowIndex = 1;
                var hatchingRowIndex = 1;

                // Logger.Info("rsTask ", JsonConvert.SerializeObject(building.Resources));

                for (var i = 0; i < building.Resources.Count; i++)
                {
                    var rsTask = building.Resources.ElementAt(i);
                    
                    var rsIndex = 0;
                    
                    if (
                            rsTask.Key.Contains(eggType) 
                        )
                    {
                        if (!productionRowRendered && infoFields.Count > 0)
                        {
                            RenderTableRow(
                                infoFields[0].Name.GetLocalizedString(),
                                tableBodyTrans,
                                value:""
                                // iconSprite: infoFields[0].Icon
                            );
                            productionRowRendered = true;  
                        }

                        rsIndex = productionRowIndex;
                        productionRowIndex++;
                    } else if (
                            rsTask.Key.Contains(unitType)
                        )
                    {
                        if (!hatchingRowRendered && infoFields.Count > 1)
                        {
                            RenderTableRow(
                                infoFields[1].Name.GetLocalizedString(),
                                tableBodyTrans,
                                value:""
                                // iconSprite: infoFields[1].Icon
                            );
                            hatchingRowRendered = true;
                        }
                        
                        rsIndex = hatchingRowIndex;
                        hatchingRowIndex++;
                    }
                    
                    var taskRatio = GetProducingBuildingRatio(rsTask.Value);
                    
                    var taskRemainingTimeText = GetTimeRemainingText(rsTask.Value);
                    
                    // Logger.Info("task ratio", taskRatio.ToString());
                    // Logger.Info("taskRemainingTimeText", taskRemainingTimeText);
                    
                    RenderTableRow(
                        $"{LanguageKeys.CommonSlot.Text()} {rsIndex.ToString()}",
                        tableBodyTrans,
                        progressRatio: taskRatio,
                        progressLabelText: taskRemainingTimeText,
                        indentLevel: 2
                    );
                    
                }
                
                return;
            }

            if (building.ResourceId == "BD-11")
            {
                var headerRowRendered = false;

                var productionRowIndex = 1;

                // Logger.Info("rsTask ", JsonConvert.SerializeObject(building.Resources));

                for (var i = 0; i < building.Resources.Count; i++)
                {
                    var rsTask = building.Resources.ElementAt(i);
                    
                    var rsIndex = 0;
                    
                    if (
                           !headerRowRendered && infoFields.Count > 0
                        )
                    {
                        
                        RenderTableRow(
                            infoFields[0].Name.GetLocalizedString(),
                            tableBodyTrans,
                            value:""
                            // iconSprite: infoFields[0].Icon
                        );
                        headerRowRendered = true;

                    }
                    
                    rsIndex = productionRowIndex;
                    productionRowIndex++;

                    var taskRatio = GetProducingBuildingRatio(rsTask.Value);
                    
                    var taskRemainingTimeText = GetTimeRemainingText(rsTask.Value);
                    
                    
                    RenderTableRow(
                        $"{LanguageKeys.CommonSlot.Text()} {rsIndex.ToString()}",
                        tableBodyTrans,
                        progressRatio: taskRatio,
                        progressLabelText: taskRemainingTimeText,
                        indentLevel: 2
                    );
                    
                }
                
                return;
            }
            
            var currentTask = building.Resources?.FirstOrDefault().Value;
            if (currentTask == null) return;
            
            var ratio = GetProducingBuildingRatio(currentTask);
            
            if (ratio <= 0f) return;

            var remainingTimeText = GetTimeRemainingText(currentTask);

            var labelText = $"{remainingTimeText}";
            
            foreach (var field in infoFields)
            {
                RenderTableRow(
                    field.Name.GetLocalizedString(),
                    tableBodyTrans,
                    progressRatio: ratio,
                    progressLabelText: labelText
                    // iconSprite: field.Icon
                );
            }
        }
        
    }

    private void RenderCivicCentreProductionRateInfo(RpcResource building)
    {
        if (building == null) return;
        var property = TryDeserializeBuildingProperty(building.Properties);
        if (property?.productRecipe == null || property.productRecipe.Count == 0) return;

        var productRecipe = property.productRecipe.ElementAt(0).Value;
        if (productRecipe?.output == null || productRecipe.output.Count == 0) return;

        var tableBodyTrans = RenderTable(SingleRowTable, LanguageKeys.CivicCivicCentreCategory.Text(), LeftPanel);

        var resources = Common.gameConfig?.GameStorage?.Resources?.Values?.ToList() ?? new List<RpcResource>();

        var outputProductId = productRecipe.output[0];

        var harvestResourceRatio = building.PendingResources != null && building.PendingResources.Count > 0
            ? property.GetHarvestResourceRatio(property.productRecipe, building.PendingResources)
            : 0f;

        var progress = harvestResourceRatio;

        var currentYield = building.PendingResources != null && building.PendingResources.TryGetValue(outputProductId, out var yieldVal) ? yieldVal : 0;

        var labelText = $"{currentYield} / {productRecipe.maxCapacity.ToString()}";

        if (building.Resources == null) return;
        foreach (var resourceTask in building.Resources)
        {
            if (resourceTask.Value == null) continue;
            var productionRate = Math.Max(resourceTask.Value.Stat, resourceTask.Value.SubStat);
            var resourceID = resources.Find(rs => rs.ResourceId == resourceTask.Key)?.ResourceId;

            RenderTableRow(
                Common.GetResourceName(resourceID),
                tableBodyTrans,
                resourceId: resourceTask.Key,
                // value: $"{productionRate}/h"
                progressRatio: progress,
                progressLabelText: labelText
            );

        }

    }
    private float GetProducingBuildingRatio(RpcResourceOnTask resourceTask)
    {
        if (resourceTask == null
            || !DateTime.TryParse(resourceTask.StartTime, out var startTime)
            || !DateTime.TryParse(resourceTask.EndTime, out var endTime))
        {
            return 0f;
        }

        var totalTime = endTime.Subtract(startTime);
        var remainingTime = endTime.Subtract(Common.gameConfig.ServerTime);
        var timeRemainingInSec = Mathf.FloorToInt((float)remainingTime.TotalSeconds);

        if (
            resourceTask.QuantityUsed - resourceTask.Quantity == 0 &&
            timeRemainingInSec < 0
        )
        {
            return 1f;
        }

        if (totalTime.TotalSeconds <= 0) return 1f;
        return 1 - (timeRemainingInSec / (float)totalTime.TotalSeconds);
    }

    private string GetTimeRemainingText(RpcResourceOnTask resourceTask)
    {
        if (resourceTask == null || !DateTime.TryParse(resourceTask.EndTime, out var endTime))
        {
            return string.Empty;
        }

        var remainingTime = endTime.Subtract(Common.gameConfig.ServerTime);

        var timeRemainingInSec = Mathf.FloorToInt((float)remainingTime.TotalSeconds);

        return BuildingController.Instance.GetTotalRemainingTime(timeRemainingInSec,TimeDisplayFormat.Text);
    }
    
    public Transform RenderTable(
        GameObject TableGO, 
        string header, 
        Transform parentTrans,
        int siblingIndex = -1
        )
    {
        var table = Instantiate(TableGO, parentTrans).GetComponent<LandInformationTable>();
        
        // set go's layer to that of parent
        table.gameObject.SetLayerRecursively(table.transform.parent.gameObject.layer);
        
        if (siblingIndex == 1)
        {
            table.transform.SetAsFirstSibling();
        }
        
        table.tableHeader.text = header;

        
        LayoutRebuilder.ForceRebuildLayoutImmediate(parentTrans.GetComponent<RectTransform>());
        
        return table.tableBodyTrans;
    }

    public void RenderTableRow(
        string fieldName,
        Transform parentTrans,
        string resourceId = null,
        string value = null,
        float progressRatio = 0f,
        string progressLabelText = null,
        Sprite iconSprite = null,
        int indentLevel = 0
        )
    {
        var row = Instantiate(LandInformationTableRow, parentTrans).GetComponent<LandInformationTableRow>();

        // set go's layer to that of parent
        row.gameObject.SetLayerRecursively(row.transform.parent.gameObject.layer);

        if (iconSprite != null)
        {
            row.icon.sprite = iconSprite;
        }
        else if (resourceId != null)
        {
            StartCoroutine(Common.RenderResourceIcon(resourceId, row.icon));
        } else if (iconSprite == null && resourceId == null)
        {
            row.icon.gameObject.SetActive(false);
        }

        row.SetValue(fieldName, value, progressRatio, progressLabelText);
        
        // Indent level
        row.TryGetComponent(out HorizontalLayoutGroup horizontalLayoutGroup);
        if (horizontalLayoutGroup != null)
        {
            if (indentLevel > 0)
            {
                horizontalLayoutGroup.padding.left = indentLevel * 16; // base spacing
            }
        }
        
        LayoutRebuilder.ForceRebuildLayoutImmediate(parentTrans.GetComponent<RectTransform>());
    }
}

