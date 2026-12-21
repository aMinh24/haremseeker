using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuildingSelectGroup : MonoBehaviour
{
    public BuildingSelectModal buildingSelectModal;
    
    [Header("UI")] 
    public TextMeshProUGUI groupName;
    public GameObject groupItemList;
    private Transform _groupItemListTransform;
    private Button _toggleButton;
    
    [Header("Prefabs")]
    public GameObject BuildingSelectGroupItemPrefab;
    
    [Header("Data")]
    private BuildingGroup _buildingGroupData;
    public BuildingGroup buildingGroupData
    {
        get { return _buildingGroupData; }
        set
        {
            _buildingGroupData = value;
            
            if (value != null)
            {
                switch (value.name)
                {
                    case "mining":
                        groupName.text = LanguageKeys.BaseMiningTitle.Text();
                        break;
                    case "produce":
                        groupName.text = LanguageKeys.BaseProduceTitle.Text();
                        break;
                    case "feature":
                        groupName.text = LanguageKeys.BaseFeatureTitle.Text();
                        break;
                }
                
                

                SetToggleButtonEvent(value.buildingList.Any());
                RenderBuildingGroupItem();
            }
        }
    }

    public Action onToggle = null;
    private bool _isCollapsed = true;

    private void Awake()
    {
        _toggleButton = gameObject.GetComponent<Button>();
        _groupItemListTransform = groupItemList.GetComponent<RectTransform>();
    }

    private void SetToggleButtonEvent(bool canBeToggled = true)
    {
        _toggleButton.onClick.AddListener(canBeToggled ? Toggle : () => {});
    }

    public void Toggle() {
        Collapse(!_isCollapsed);
    }
    public void Collapse(bool status) {
        _isCollapsed = status;
        _groupItemListTransform.gameObject.SetActive(_isCollapsed);
        
        onToggle?.Invoke();
    }
    
    public void RenderBuildingGroupItem()
    {
        if (buildingGroupData.buildingList.Count <= 0)
        {
            Collapse(false);
        }

        //sort buildingGroupData.buildingList by resourceId
        buildingGroupData.buildingList.Sort((x, y) => string.Compare(x.ResourceId, y.ResourceId, StringComparison.Ordinal));

        var groupedItems = new Dictionary<string, BuildingSelectGroupItem>();
        
        foreach (var buildngItem in buildingGroupData.buildingList)
        {
            
            if (buildngItem.ResourceId == "BD-14") continue;
            
            // create string key by combining building resourceId and rarity
            var key = $"{buildngItem.ResourceId}-{buildngItem.Rarity}";

            // if key is not exist in groupedItems, create new one
            if (!groupedItems.ContainsKey(key))
            {
                var buildingGroupItemObject = Instantiate(BuildingSelectGroupItemPrefab, groupItemList.transform);
                var buildingGroupItemController = buildingGroupItemObject.GetComponent<BuildingSelectGroupItem>();
            
                buildingGroupItemController.buildingData = buildngItem;
                buildingGroupItemController.buildingSelectModal = buildingSelectModal;
                
                groupedItems.Add(key, buildingGroupItemController);
                
                groupedItems[key].quantity = 1;
            }
            else
            {
                // if key is exist, add quantity
                // groupedItems[key].SetQuantity(groupedItems[key].quantity + 1);
                groupedItems[key].quantity += 1;
            }
            
            

        }
    }

}
