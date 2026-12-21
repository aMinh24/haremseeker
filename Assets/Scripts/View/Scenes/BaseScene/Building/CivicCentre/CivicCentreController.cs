using System;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using HaremSeeker.Offline;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CivicCentreController : MonoBehaviour
{
    [Button]
    private void TestButton()
    {
        RefreshUI();
    }

    // public List<UnitInfo> availableUnits = new List<UnitInfo>();
    public Action OnModalClose = null;
    
    public LandInformation landInformation;
    public AssignUnitToBuildingController assignUnitToBuildingController;

    public HeaderController tabController;
    
    public GameObject Loader;

    private bool _tabSelected = false;

    [HideInInspector]
    public string BuildingInstanceId;
    private RpcResource BuildingData =>
        Common.gameConfig.GameStorage.BuildingsOnMap.FirstOrDefault(x => x.Key == BuildingInstanceId).Value;

   
    private void Start()
    {
        if (_tabSelected) return;

        //run when from : claim reward levelUp -> civiCentre -> tab2
      // if (Common.LoadSceneData?.initSceneData?.btnName == "ClaimGiftLevelUp") SelectTab(2);

    }

    public void SelectTab(int index)
    {
        tabController.SelectTabByIndex(index);
        _tabSelected = true;
    }
    
    public void SelectTab(int index, string buildingId)
    {
        tabController.SelectTabByIndex(index);
        _tabSelected = true;

        assignUnitToBuildingController.fromBuilding = buildingId;
    }
    
    
    public void Close(){
        
       // Common.LoadScene(GameScenes.BaseScene);
       ModalController.Instance.CloseModal();
    }
    
    #region init reload resource events
    
    private void RefreshUI()
    {
        landInformation.RefreshUI();
        // assignUnitToBuildingController.RefreshUI();
    }
    public void Init(string buildingInstanceId)
    {
        BuildingInstanceId = buildingInstanceId;
    }

    private void RefreshDataEvent(List<ResourceCategories> categories)
   {
       if (!categories.Contains(ResourceCategories.BuildingOnMap) 
           || !categories.Contains(ResourceCategories.Resource) ) return; 
       
       print("RefreshDataEvent >>>");
       
       RefreshUI();
   }
   
   private void Awake()
   {
       GameStorage.AddRefreshEvent(RefreshDataEvent);
       Loader.gameObject.SetActive(false);
   }

   private void OnDestroy()
   {
       GameStorage.RemoveRefreshEvent(RefreshDataEvent);
   }
   
   #endregion
 
}
