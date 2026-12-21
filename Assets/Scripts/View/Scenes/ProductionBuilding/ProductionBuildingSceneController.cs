using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class ProductionBuildingSceneController : MonoBehaviour
{
    public Transform parentTransform;

    public List<GameObject> Prefabs = new List<GameObject>();

    public enum ProductionBuildingUIType
    {
        OvergearedBlacksmith,
        FallenSacramento,
        IronManufacture
    }

    public void LoadUI(string buildingId, ProductionBuildingUIType type, int tabIndex = -1)
    {
        var uiObject = Instantiate(Prefabs.ElementAt((int)type), parentTransform);
        uiObject.SetActive(false);
        
        HeaderController modalTabController = null;

        switch (type)
        {
            case ProductionBuildingUIType.OvergearedBlacksmith:
                uiObject.TryGetComponent<OvergearedBlacksmithController>(out var overgearedBlacksmithController);
                overgearedBlacksmithController.productionBuildingController.BuildingInstanceId = buildingId;
                // overgearedBlacksmithController.productionBuildingController.RefreshUI();
                modalTabController = overgearedBlacksmithController.headerController;
                SelectTab(tabIndex, modalTabController);

                break;
            case ProductionBuildingUIType.FallenSacramento:
                var fallenSacramentoController = uiObject.GetComponent<FallenSacramentoModal>();

                fallenSacramentoController.productionBuildingController.BuildingInstanceId = buildingId;
                modalTabController = fallenSacramentoController.headerController;

                SelectTab(tabIndex, modalTabController);

                break;
            case ProductionBuildingUIType.IronManufacture:
                uiObject.TryGetComponent<IronManufactureController>(out var ironManufactureController);
                ironManufactureController.productionBuildingController.BuildingInstanceId = buildingId;
                ironManufactureController.productionBuildingController.RefreshUI();

                break;
        }
        
        uiObject.SetActive(true);
    }

    protected void SelectTab(int tabIndex, HeaderController modalTabController)
    {
        if (tabIndex > -1)
        {
            if (tabIndex > 0 && tabIndex <= modalTabController.tabs.Count)
            {
                modalTabController.SelectTabByIndex(tabIndex);
            }
        }
    }

}
