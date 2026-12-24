using System;
using System.Collections.Generic;
using System.Linq;
using HaremSeeker.Core.Messaging;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class HachingEggController : MonoBehaviour
{
    // [Button]
    // private void ReloadUI()
    // {
    //     RefreshUI();
    // }
    
    [Button]
    private void StopProduce()
    {
        for (var i = 1; i <= 4; i++)
        {
            ServerController.Instance.RpcClient.StopProduceToMap(
                Common.gameConfig.Session,
                BuildingData.Id,
                BuildingData.Slot, "R-29", 1, i
            );    
        }
    }
    
    [Button]
    private void CollectResource()
    {
        ServerController.Instance.RpcClient.CollectResources(
            Common.gameConfig.Session,
            BuildingData.Id,
            1
        );
    }
    
    [Button]
    private void ReloadData()
    {
        BaseBuildingController.Reload();
    }
    
    public TabControllerFlexible tabController;
    public static string BuildingResourceId = "BD-08";
    public EggProducingSection producingSection;
    public EggHatchingSection hatchingSection;

    public Action OnModalClose = null;

    public Action OnRewardModalSpawned;
    public Action OnRewardModalCompleted;
    
    public string BuildingInstanceId {
        set
        {
            print("building instance id " + value);
            if (producingSection != null) producingSection.BuildingInstanceId = value;
            if (hatchingSection != null) hatchingSection.BuildingInstanceId = value;
            print("BuildingInstanceId > refreshUI");
        }
    }
    private RpcResource BuildingData =>
        producingSection != null && Common.gameConfig?.GameStorage?.BuildingsOnMap != null
            ? Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == producingSection.BuildingInstanceId).Value
            : null;
    
    public static bool IsEgg(string resourceId) {
        return !string.IsNullOrEmpty(resourceId) && (new List<string> {"R-29", "R-35", "R-38", "R-36", "R-37"}).Contains(resourceId);
    }
    public static bool IsUnitEgg(string resourceId) {
        return !string.IsNullOrEmpty(resourceId) && (new List<string> {"UNIT-0", "UNIT-1", "UNIT-2", "UNIT-3", "UNIT-4"}).Contains(resourceId);
    }
     public static string GetResourceIdFromProcessKey(string key) {
        if (string.IsNullOrEmpty(key)) return null;
        return key.Split(".").ElementAtOrDefault(0);
    }
    public static bool IsUnit(string resourceId) {
        return !string.IsNullOrEmpty(resourceId) && resourceId.StartsWith("U-");
    }
    public static ElementType GetElementTypeByEggId(string id) {
        switch (id) {
            case "R-35":
                return ElementType.Fire;
            case "R-36":
                return ElementType.Earth;
            case "R-37":
                return ElementType.Water;
            case "R-38":
                return ElementType.Wind;
            default:
                // Logger.Info("Random egg?", id);
                return ElementType.None;
        }
    }
    public static ElementType GetElementTypeByUnitId(string unitId) {
        var unit = Common.unitInfoData?.unitEnemyTroop?.FirstOrDefault(item => item.id == unitId);
        return unit != null ? unit.element : ElementType.None;
    }
    public static string GetEggIdFromUnitId(string eggId) {
          switch (eggId) {
             case "UNIT-3":
                return "R-35";
            case "UNIT-1":
                return "R-36";
            case "UNIT-2":
                return "R-37";
            case "UNIT-4":
                return "R-38";
            default:
                return "R-29";
        }
    }
    public static string GetIdByElementType(ElementType elementType) {
        switch (elementType) {
            case ElementType.Fire: 
                return "R-35";
            case ElementType.Earth:
                return "R-36";
            case ElementType.Water:
                return "R-37";
            case ElementType.Wind:
                return "R-38";
            default:
                return "R-29";
        }
    }

    public Transform maskTransform;
    public Transform leftMaskTransform;
    
    private void DeviceScale()
    {
        var leftMaskPosition = new Vector3(0f,0f,0f);
        var leftMaskScale = new Vector3(0f,0f,0f);
        
        var maskPosition = new Vector3(0f,0f,0f);
        var maskScale = new Vector3(0f,0f,0f);

        if (
            Common.IsTablet
        )
        {
            leftMaskPosition = new Vector3(412.68f,517.642f,0f);
            leftMaskScale = new Vector3(131.67f,165.5f,1f);
            
            maskPosition = new Vector3(418.9416f, 183.92f, 0);
            maskScale = new Vector3(198.7885f,115.3156f,1f);
        }
        else
        {
            leftMaskPosition = new Vector3(412.68f,517.642f,0f);
            leftMaskScale = new Vector3(131.67f,165.5f,1f);
            
            maskPosition = new Vector3(418.9416f, 183.47f, 0);
            maskScale = new Vector3(198.7885f,116.4035f,1f);
        }

        if (leftMaskTransform != null)
        {
            leftMaskTransform.localPosition = leftMaskPosition;
            leftMaskTransform.localScale = leftMaskScale;
        }
        
        if (maskTransform != null)
        {
            maskTransform.localPosition = maskPosition;
            maskTransform.localScale = maskScale;
        }
    }

    private async void Start()
    {
        if (string.IsNullOrEmpty(producingSection?.BuildingInstanceId))
        {
            if ((Common.gameConfig?.GameStorage?.BuildingsOnMap == null || Common.gameConfig.GameStorage.BuildingsOnMap.Count == 0) && GQLController.Instance != null)
            {
                await GQLController.Instance.InitAuth();
                if (this == null) return;
            }

            var buildingsOnMap = Common.gameConfig?.GameStorage?.BuildingsOnMap;
            if (buildingsOnMap != null)
            {
                var altar = buildingsOnMap.FirstOrDefault(x => x.Value != null && x.Value.ResourceId == BuildingResourceId);
                if (!string.IsNullOrEmpty(altar.Key))
                {
                    BuildingInstanceId = altar.Key;
                    if (tabController != null &&
                        (producingSection == null || !producingSection.gameObject.activeSelf) &&
                        (hatchingSection == null || !hatchingSection.gameObject.activeSelf))
                    {
                        tabController.SelectTabByIndex(0);
                    }
                    RefreshUI();
                }
            }
        }
    }

    public void Exit()
    {
        Common.LoadScene(GameScenes.BaseScene);
    }
    
    #region init reload resource events
    
    private void RefreshUI()
    {
        if (Logger.EnableVerboseLogs) print("Egg Controller > refreshUI");
        
        if (producingSection != null) producingSection.RefreshUI(true);
        if (hatchingSection != null) hatchingSection.RefreshUI(true);
    }
    
    private ISubscription _refreshSub;

    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
    {
    
        if (
            categories == null || !categories.Contains(ResourceCategories.BuildingOnMap)
            // && !categories.Contains(ResourceCategories.Resource) 
            ) return; 
        if (Logger.EnableVerboseLogs) print("RefreshDataEvent >>>");
        
        RefreshUI();
    }
    
    private void Awake()
    {
        _refreshSub?.Dispose();
        _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, HachingEggController>(
            this,
            static (self, msg) => self.RefreshDataEvent(msg.Categories));
        DeviceScale();

        if (hatchingSection != null)
        {
            hatchingSection.OnRewardModalSpawned = () =>
            {
                OnRewardModalSpawned?.Invoke();
            };
            
            hatchingSection.OnRewardModalCompleted = () =>
            {
                OnRewardModalCompleted?.Invoke();
            };
        }
    }
    
    private void OnDestroy()
    {
        _refreshSub?.Dispose();
        _refreshSub = null;
    }
    
    
    #endregion

}
