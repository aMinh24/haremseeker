using System;
using System.Collections.Generic;
using System.Linq;
using EditorCools;
using HaremSeeker.Core.Messaging;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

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

    private ISubscription _refreshSub;

    private void RefreshDataEvent(IReadOnlyList<ResourceCategories> categories)
   {
       if (categories == null
           || !categories.Contains(ResourceCategories.BuildingOnMap)
           || !categories.Contains(ResourceCategories.Resource) ) return; 
       
       print("RefreshDataEvent >>>");
       
       RefreshUI();
   }
   
   private void Awake()
   {
       _refreshSub?.Dispose();
       _refreshSub = GameMessenger.Global.Subscribe<ResourcesRefreshedMessage, CivicCentreController>(
           this,
           static (self, msg) => self.RefreshDataEvent(msg.Categories));
       Loader.gameObject.SetActive(false);
   }

   private void OnDestroy()
   {
       _refreshSub?.Dispose();
       _refreshSub = null;
   }
   
   #endregion
 
}
