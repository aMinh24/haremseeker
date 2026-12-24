using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EditorCools;
using HaremSeeker.Core.Messaging;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;
public class ArtworkConstructionController : MonoBehaviour
{
    [Button]
    private void ReloadUI()
    {
        RefreshUI();
    }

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

    public static string BuildingResourceId = "BD-11";

    public BuildingConstructionSection constructionSection;
    public FrameProductionSection productionSection;

    public Canvas mainCanvas;
    public Image mainBg;
    public Transform maskTransform;

    // public 

    public Action OnModalClose = null;
    public string BuildingInstanceId
    {
        set
        {
            if (productionSection != null)
            {
                productionSection.BuildingInstanceId = value;
                productionSection.RefreshUI();
            }

            if (constructionSection != null)
            {
                constructionSection.BuildingInstanceId = value;
                constructionSection.RefreshUI();
            }
        }
    }
    private RpcResource BuildingData =>
        Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == productionSection.BuildingInstanceId).Value;

    public static bool IsFrame(string resourceId)
    {
        return (new List<string> { "R-16", "R-17", "R-18", "R-19" }).Contains(resourceId);
    }

    public static string GetResourceIdFromProcessKey(string key)
    {
        return key.Split(".").ElementAtOrDefault(0);
    }
    public static bool IsUnit(string resourceId)
    {
        return resourceId.StartsWith("U-");
    }


    public static ElementType GetElementTypeByResourceId(string id)
    {
        switch (id)
        {
            case "R-16":
                return ElementType.Fire;
            case "R-19":
                return ElementType.Earth;
            case "R-17":
                return ElementType.Water;
            case "R-18":
                return ElementType.Wind;
            default:
                // Logger.Info("Random egg?", id);
                return ElementType.None;
        }
    }

    public static ElementType GetElementTypeByUnitId(string unitId)
    {
        var unit = Common.unitInfoData.unitEnemyTroop.FirstOrDefault(item => item.id == unitId);
        return unit.element;
    }

    public static string GetEggIdFromUnitId(string eggId)
    {
        switch (eggId)
        {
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

    public static string GetIdByElementType(ElementType elementType)
    {
        switch (elementType)
        {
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
    
    public void Exit()
    {
        Common.LoadScene(GameScenes.BaseScene);
    }


    #region init reload resource events

    private void RefreshUI()
    {
        productionSection.RefreshUI();
        // constructionSection.RefreshUI();
    }

    private ISubscription _refreshSub;

    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
    {

        if (categories == null || !categories.Contains(ResourceCategories.BuildingOnMap)
            // && !categories.Contains(ResourceCategories.Resource)
            ) return;
        print("RefreshDataEvent >>>");
        RefreshUI();
    }

    private void Awake()
    {
        _refreshSub?.Dispose();
        _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, ArtworkConstructionController>(
            this,
            static (self, msg) => self.RefreshDataEvent(msg.Categories));

        // DeviceScale();
    }

    private void DeviceScale()
    {
        var matchWidthOrHeight = 1f;
        var bgScale = new Vector3(1f, 1f, 1f);

        var maskPosition = new Vector3(0f, 0f, 0f);
        var maskScale = new Vector3(0f, 0f, 0f);

        if (
            Common.IsTablet
        )
        {
            matchWidthOrHeight = 0f;
            bgScale = new Vector3(1.75f, 1.75f, 1.75f);

            maskPosition = new Vector3(505.04f, -170.03f, 0);
            maskScale = new Vector3(238.0944f, 158.5623f, 1f);
        }
        else
        {
            matchWidthOrHeight = 1f;
            bgScale = new Vector3(1f, 1f, 1f);

            maskPosition = new Vector3(505.04f, 185.89f, 0);
            maskScale = new Vector3(238.0944f, 123.203f, 1f);
        }

        // mainCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight = matchWidthOrHeight;
        // mainBg.GetComponent<RectTransform>().localScale = bgScale;

        maskTransform.localPosition = maskPosition;
        maskTransform.localScale = maskScale;
    }

    private void OnDestroy()
    {
        _refreshSub?.Dispose();
        _refreshSub = null;
    }


    #endregion

}
