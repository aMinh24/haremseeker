using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BuildingMergeSection : MonoBehaviour
{
    public Transform parentTrans;
    public GameObject BuildingMergeCategoryGO;

    public GameObject Loader;

    public Transform maskTransform;

    private readonly List<string> MergableCategory = new List<string>()
    {
        "produce", "mining"
    };
    
    private readonly List<string> DoNotIncludeTheseBuildings = new List<string>()
    {
        "BD-11", "BD-14"
    };

    public List<BuildingMergeCategory> BuildingMergeCategoryList = new List<BuildingMergeCategory>();

    private void Awake()
    {
        // DeviceScale();
    }

    private void DeviceScale()
    {
        var maskPosition = new Vector3(0f, 0f, 0f);
        var maskScale = new Vector3(0f, 0f, 0f);

        if (
            Common.IsTablet
        )
        {

            maskPosition = new Vector3(505.04f, -170.03f, 0);
            maskScale = new Vector3(238.0944f, 158.5623f, 1f);
        }
        else
        {

            maskPosition = new Vector3(-80f, -9.62f, 0);
            maskScale = new Vector3(397.6177f, 335.4954f, 1f);
        }

        maskTransform.localPosition = maskPosition;
        maskTransform.localScale = maskScale;
    }

    private async void OnEnable()
    {
        if (Loader != null) Loader.SetActive(true);
        await RefreshUI();
        if (Loader != null) Loader.SetActive(false);
    }

    private async Task RefreshUI(string buildingResourceId = null)
    {
        try
        {
            await GameStorage.ReloadResourceByCategory(
                ResourceCategories.Building
            );

            if (buildingResourceId != null)
            {
                RenderBuildingGroup(buildingResourceId);
                return;
            }

            RenderBuildingCategory();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    private void RenderBuildingGroup(string buildingResourceId)
    {
        var targetBuildingGroupData = Common.gameConfig.GameStorage.Buildings.ToList()
            .FindAll(building => building.Value.ResourceId == buildingResourceId);

        if (targetBuildingGroupData.Count == 0) return;
        var targetBuildingGroupFirstData = targetBuildingGroupData.FirstOrDefault().Value;
        if (targetBuildingGroupFirstData?.ItemSets == null) return;
        var targetBuildingCategory = BuildingMergeCategoryList.Find(bCat => targetBuildingGroupFirstData.ItemSets.Contains(bCat.id));
        if (targetBuildingCategory == null) return;

        var targetBuildingGroup = targetBuildingCategory.BuildingMergeGroupList.Find(bGroup => targetBuildingGroupFirstData.ResourceId == bGroup.id);
        if (targetBuildingGroup == null) return;

        targetBuildingGroup.BuildingMergeItemList.ForEach((building) =>
        {
            var buildingData =
                targetBuildingGroupData.Find(keyValuePair => keyValuePair.Key == building.BuildingData.Id);

            building.CreateOrUpdate(buildingData.Value);
        });
    }

    private void RenderBuildingCategory()
    {
        foreach (var buildingKVP in Common.gameConfig.GameStorage.Buildings)
        {
            var building = buildingKVP.Value;
            
            // skip main hall
            if(DoNotIncludeTheseBuildings.Contains(building.ResourceId)) continue;
            
            CreateBuildingCategory(building);
        }
    }

    private void CreateBuildingCategory(RpcResource building)
    {
        if (building?.ItemSets == null) return;
        if (building.ItemSets.ToList().Find(itemSet => MergableCategory.Contains(itemSet)) == null) return;

        var existedCategory = BuildingMergeCategoryList.Find(item => building.ItemSets.Contains(item.id));

        if (existedCategory == null)
        {
            var buildingMergeCategory = Instantiate(BuildingMergeCategoryGO, parentTrans).GetComponent<BuildingMergeCategory>();
            buildingMergeCategory.gameObject.SetActive(true);

            buildingMergeCategory.Reload = RefreshUI;

            var firstItemSet = building.ItemSets.FirstOrDefault();
            if (string.IsNullOrEmpty(firstItemSet)) return;
            buildingMergeCategory.InitCategory(firstItemSet);

            buildingMergeCategory.CreateOrUpdateGroup(building);
            BuildingMergeCategoryList.Add(buildingMergeCategory);
        }
        else
        {
            existedCategory.CreateOrUpdateGroup(building);
        }
    }
}
