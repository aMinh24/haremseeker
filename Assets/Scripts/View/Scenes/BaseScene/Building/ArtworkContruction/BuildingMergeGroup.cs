using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BuildingMergeGroup : MonoBehaviour
{
    [HideInInspector]
    public string id;
    public TextMeshProUGUI label;
    public Image elementImage;
    public ElementalSpriteRenderer elementalSpriteRenderer;
    
    public Transform parentTrans;
    public GameObject BuildingMergeItem;

    public List<BuildingMergeItem> BuildingMergeItemList = new List<BuildingMergeItem>() { };
    
    public Func<string,Task> Reload = null;

    public void OnDisable()
    {
        // refresh remaining MergeFX
        BuildingMergeItemList.ForEach(building =>
        {
            if (building.MergeFx != null)
            {
                Destroy(building.MergeFx);
            }
        });
    }

    public void InitGroup(RpcResource building)
    {
        id = building.ResourceId;
        label.text = Common.GetBuildingName(building.ResourceId);

        var raw = building?.Properties?.Trim();
        BuildingProperty buildingProperty = null;
        if (!string.IsNullOrEmpty(raw) && raw.StartsWith("{"))
        {
            try
            {
                buildingProperty = JsonConvert.DeserializeObject<BuildingProperty>(raw);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"BuildingMergeGroup: failed to parse BuildingProperty: {e.Message}");
            }
        }
        if (buildingProperty != null)
        {
            elementalSpriteRenderer.RenderElemental(elementImage, buildingProperty.element);
        }
    }

    public void CreateOrUpdateItem(RpcResource buildingData)
    {
        var existedItem = BuildingMergeItemList.Find(item => item.BuildingData.Id == buildingData.Id);
        
        if (existedItem == null)
        {
            var buildingItem = Instantiate(BuildingMergeItem, parentTrans).GetComponent<BuildingMergeItem>();
            buildingItem.gameObject.SetActive(true);
        
            buildingItem.Reload = Reload;
            buildingItem.BuildingMergeItemList = BuildingMergeItemList;

            buildingItem.CreateOrUpdate(buildingData);
            
            BuildingMergeItemList.Add(buildingItem);
        }
        else
        {
            existedItem.CreateOrUpdate(buildingData);
        }

    }
}
