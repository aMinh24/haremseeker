using System;
using UnityEngine;

public class OvergearedBlacksmithController : MonoBehaviour
{
    public HeaderController headerController;
    public GameObject Loader;

    public ProductionBuildingController productionBuildingController;
    public BlueprintProduction blueprintProduction;

    public Action OnModalClose = null;

    private void Awake()
    {
        Loader.gameObject.SetActive(false);

        blueprintProduction.Loader = Loader;

        // headerController.OnTabSelect = OnTabSelectEvent;
    }

    private void OnTabSelectEvent(int tabIndex)
    {
        if (tabIndex == 0)
        {
            productionBuildingController.RefreshUI();
        }
    }

}
