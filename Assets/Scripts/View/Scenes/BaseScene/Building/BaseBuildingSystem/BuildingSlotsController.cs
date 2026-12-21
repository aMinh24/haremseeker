using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using NaughtyAttributes;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;

public class BuildingSlotsController : MonoBehaviour
{

    [EditorCools.Button]
    private void TestAction()
    {

    }

    [Header("Prefabs")]
    public Transform ParentTransfrom;
    public GameObject BuildingSlotPrefab;

    [Header("Modal Spawner")]
    public GameObject ModalSpawner;

    [Header("Common Modal Prefabs")]
    public GameObject BuidlingSelectModal;
    public GameObject BuildingActionPopup;

    [Header("Building Modal Prefabs")]
    public GameObject BuildingInfoModal;

    public GameObject CivicCentreModal;

    [Header("Controllers")]
    public BaseBuildingController baseBuildingController;

    [Header("Etc")]
    public GameObject selectedTile;

    [HideInInspector]
    public BuildingSlotController selectedBuildingSlot;
    
    [Button()]
    public void OpenSelectBuildingPopup()
    {
        ModalController.Instance.OpenModal(
            BuildingActionPopup,
            customY: 150,
            isOverlap: true,
            isActionPopup: true
        );
    }
    
    private static readonly List<int> _rows = new List<int>() { 3, 1, 0, 0, -1 };
    // private static List<float> _rows = new List<float>() { 2.75f, 1.25f, -0.15f, -1.25f, -2.75f };

    [SerializeField]
    public List<BuildingSlotController> buildingSlotList;

    public void RenderAvailableBuildingSlots()
    {
        var mainHallData = Common.gameConfig.GameStorage.MainHall;
        var buildingMapData = Common.gameConfig.GameStorage.BuildingsOnMap;

        var list = mainHallData.Slots.ToList();
        
        var mainHallSlotList = mainHallData.Locations.ToList();
        var availableBuildingSlots = list.Concat(mainHallSlotList).ToList();

        // Logger.Info("Main hall ", JsonConvert.SerializeObject(mainHallData));
        // Logger.Info("BASE BUILDING ", JsonConvert.SerializeObject(Common.gameConfig.GameStorage.BuildingsOnMap));

        if (buildingSlotList == null) return;

        foreach (var buildingSlot in buildingSlotList)
        {
            var isUnlocked = availableBuildingSlots.Contains(buildingSlot.slotId);
            buildingSlot.isUnlocked = isUnlocked;

            buildingSlot.onSlotSelect = OnSlotSelect;
            
            // CASE: MAIN HALL BUILDING
            if (mainHallSlotList.Contains(buildingSlot.slotId))
            {
                buildingSlot.isMainHallSlot = true;

                var mainHallBuildingLevel = mainHallData.Locations.Count() == 4 ? 1 : mainHallData.Locations.Count() == 7 ? 2 : 3;

                buildingSlot.level = mainHallBuildingLevel;

                if (buildingSlot.slotId == BaseBuildingController.MAINHALLSLOTID)
                {
                    buildingSlot.buildingData = buildingMapData?.Values.FirstOrDefault(building => building.Slot == buildingSlot.slotId);
                }

                buildingSlot.onBuildingSelect = OnMainHallSlotSelect;
                buildingSlot.stakeOut2D.enabled = false;
            }
            else // CASE: OTHERS
            {
                try
                {
                    buildingSlot.onBuildingSelect = OnBuildingSelect;
                }
                catch (Exception e)
                {
                    Logger.Exception(e);
                }
                buildingSlot.buildingData = buildingMapData?.Values.FirstOrDefault(x => x.Slot == buildingSlot.slotId);
            }

            buildingSlot.OnSpineDoneLoading = OnSpineDoneLoading;
            buildingSlot.SetState();
        }
    }

    public async Task OnMainHallSlotSelect(BuildingSlotController bsController, bool hasBuilding = true)
    {
        ModalController.Instance.OpenModal(
            CivicCentreModal, 
            showPopupAnimation: false,
            canDismissByClickingBackdrop: true
        );

        // Common.LoadScene(GameScenes.CivicCentreUI);
    }

    public async Task OnBuildingSelect(BuildingSlotController bsController, bool hasBuilding = false)
    {
        // Building slot behavior
        // selectedBuildingSlot = bsController;

        // foreach (var buildingSlot in buildingSlotList)
        // {
        //     buildingSlot.buildingButton.TryGetComponent<BuildingSkeletonPointerBehavior>(out var buildingBehavior);
        //     if (buildingBehavior != null)
        //     {
        //         var isSelected = buildingSlot.slotId == selectedBuildingSlot.slotId;
        //         print("building select buildingSlot.slotId " + buildingSlot.slotId);
        //         print("building select selectedBuildingSlot.slotId " + selectedBuildingSlot.slotId);

        //         buildingBehavior.OnSelect(isSelected);
        //     }
        // }

        bsController.buildingButton.TryGetComponent<BuildingSkeletonPointerBehavior>(out var buildingBehavior);
        bsController.TryGetComponent<BuildingSlotPointerBehavior>(out var slotBehavior);
        
        if (buildingBehavior != null)
        {
            buildingBehavior.OnSelect(true);
        }

        GameObject buildingFeatureModal = null;
        GameObject buildingInfoModal = null;

        Action<GameObject> onModalSpawned = null;

        buildingInfoModal = BuildingInfoModal;
        onModalSpawned = modal =>
        {
            var modalController = modal.GetComponent<BuildingReviewModal>();
            if (modalController == null) return;
            
            modalController.buildingData = bsController.buildingData;
            modalController.renderBuildingSpine = bsController.RenderBuildingSpine;

            if(buildingBehavior!= null) buildingBehavior.DeSelectSlot();
            
            if(slotBehavior!= null) slotBehavior.DeSelectSlot();
            
            modalController.OnModalClose = () =>
            {
                // buildingBehavior.DeSelectSlot();
            };
            
            
        };

        Action onBuildingInfoClick = buildingInfoModal is not null
        ? () =>
                {
                    ModalController.Instance.OpenModal(
                        buildingInfoModal,
                        onModalSpawned: onModalSpawned,
                        canDismissByClickingBackdrop: true
                    );
                }
        : null;


        OpenBuildingModal(
            BuildingActionPopup,
            setSelectedBuildingSlot: (modal) =>
            {
                var modalController = modal.GetComponent<BuildingActionPopup>();
                modalController.onInfoButtonClick = onBuildingInfoClick;
                modalController.onSetBuildingVisible = SetBuildingVisible;
                // modalController.onFeatureButtonClick = onBuildingFeatureClick;
                
                bsController.buildingButton.TryGetComponent<BuildingSkeletonPointerBehavior>(
                    out var buildingBehavior);
                bsController.TryGetComponent<BuildingSlotPointerBehavior>(out var slotBehavior);
                
                modalController.OnModalClose = () =>
                {
                    if (buildingBehavior != null)
                    {
                        buildingBehavior.DeSelectSlot();
                    }

                    if (slotBehavior != null)
                    {
                        slotBehavior.DeSelectSlot();
                    }
                };
                // print($"{bsController.buildingData.ResourceId}" +  "IS feature building" + CheckIsFeatureBuilding(bsController.buildingData.ItemSets.ToList()));

                modalController.OnBeforeModalSpawned = () =>
                {

                    if (buildingBehavior != null)
                    {
                        buildingBehavior.DeSelectSlot();
                    }

                    if (slotBehavior != null)
                    {
                        slotBehavior.DeSelectSlot();
                    }
                };
                    
                modalController.selectedSlot = bsController;

            },
            customY: 0,
            isOverLap: true,
            isActionPopup: true
        );

        // var customMode = await GameStorage.GetServerConfigCustomMode();
        // if (customMode.enable)
        // {
        //     if (onBuildingFeatureClick != null)
        //     {
        //         onBuildingFeatureClick.Invoke();
        //     }
        //     else if (onBuildingInfoClick != null)
        //     {
        //         onBuildingInfoClick.Invoke();
        //     }
        // }
        // else
        // {
        //     OpenBuildingModal(
        //         BuildingActionPopup,
        //         setSelectedBuildingSlot,
        //         customY: 0,
        //         isOverLap: true,
        //         isActionPopup: true
        //     );
        // }
    }

    public async Task OnSlotSelect(BuildingSlotController bsController, bool hasBuilding = false)
    {
        // Building slot behavior
        selectedBuildingSlot = bsController;
        foreach (var buildingSlot in buildingSlotList)
        {
            var slotBehavior = buildingSlot.GetComponent<BuildingSlotPointerBehavior>();

            var isSelected = buildingSlot.slotId == selectedBuildingSlot.slotId;

            slotBehavior.OnSelect(isSelected);
        }

        OpenBuildingModal(
            BuidlingSelectModal,
            setSelectedBuildingSlot: modal =>
            {
                var modalController = modal.GetComponent<BuildingSelectModal>();
                modalController.selectedSlot = bsController;

                modalController.OnModalClose = () =>
                {
                    var slotBehavior = bsController.GetComponent<BuildingSlotPointerBehavior>();
                    slotBehavior.DeSelectSlot();
                };
            },
            customX: (int)BuidlingSelectModal.GetComponent<RectTransform>().sizeDelta.x / 2,
            isOverLap: true,
            direction: ModalSlideDirection.FromLeft
        );
    }


    private readonly List<string> SharedModals = new List<string>()
    {
        "BuildingSelectModal"
    };

    private void OpenBuildingModal(
        GameObject modalPrefab,
        Action<GameObject> setSelectedBuildingSlot,
        int customX = 0,
        int customY = 0,
        bool withBackDrop = false,
        bool isOverLap = false,
        bool isActionPopup = false,
        ModalSlideDirection direction = ModalSlideDirection.FromBottom
    )
    {
        ModalController.Instance?.OpenModal(
            modalPrefab,
            backdropType: withBackDrop ? ModalBackdropType.Blur : ModalBackdropType.None,
            customX: customX,
            customY: customY,
            onBeforeModalSpawn: setSelectedBuildingSlot,
            isOverlap: isOverLap,
            isActionPopup: isActionPopup,
            showPopupAnimation: !isActionPopup,
            direction: direction
        );

    }

    public void SetBuildingVisible(string slotId, bool isVisible)
    {
        foreach (var item in buildingSlotList)
        {
            if (item.slotId != slotId) continue;

            for (var i = 0; i < item.transform.childCount; i++)
            {
                var obj = item.transform.GetChild(i).gameObject;
                if (!obj.name.Contains("BuildingSkeleton")) continue;
                obj.SetActive(isVisible);
                break;
            }

            if (isVisible)
            {
                item.SetHighlightFxToSlot();
            }
            else
            {
                item.RemoveHighlightFxFromSlot();
            }
            // item.slotPointerBehavior.selectedSlotHighlight.SetActive(isVisible);
            item.stakeOut2D.gameObject.SetActive(!isVisible);
            item.stakeOut2D.enabled = !isVisible;

            item.buildingButton.TryGetComponent<BuildingSkeletonPointerBehavior>(out var buildingBehavior);
            
            if(buildingBehavior!=null)
                buildingBehavior.BuildingInfoTooltip.gameObject.SetActive(isVisible);

            if (item.slotPointerBehavior != null)
            {
                item.slotPointerBehavior.SetState(
                    isVisible
                        ? BuildingSlotPointerBehavior.BuildingSlotState.Selected
                        : BuildingSlotPointerBehavior.BuildingSlotState.Idle
                );
            }
        }
    }

    // Building spine loading check
    // public Dictionary<string,HashSet<SkeletonDataAsset>> SpinesDoneLoading = new Dictionary<string, HashSet<SkeletonDataAsset>>(){ };
    public List<string> SpinesDoneLoading = new List<string>(){ };

    private void OnSpineDoneLoading(string slotId, SkeletonDataAsset asset)
    {
        // Check game loading is finished
        if (baseBuildingController.gameLoading == null) return;
        
        AddAssetToDictionary(slotId,asset);

        int totalSpines = 0;
        foreach (var buildingSlot in buildingSlotList)
        {
            var spineCount = buildingSlot.CountSpines();
            totalSpines += spineCount;
        }
        
        // Logger.Info("spine || TOtal spine", totalSpines.ToString());
        // Logger.Info("spine || spine done loading", SpinesDoneLoading.Count.ToString());

        ValidateSpineLoading(totalSpines,SpinesDoneLoading.Count);
    }

    private void ValidateSpineLoading(int total, int current)
    {
        // Init load
        if (
            !Common.gameConfig.isGameLoaded
        ) 
            return;
        
        if (total.Equals(current))
        {
            baseBuildingController.SetGameLoading(true);
        }
    }

    private void AddAssetToDictionary(string slotId, SkeletonDataAsset asset)
    {
        SpinesDoneLoading.Add($"{slotId}-{asset}");
    }

    private void ResetSpineLoadingCount()
    {
        SpinesDoneLoading.Clear();
    }

    public void OnDestroy()
    {
        ResetSpineLoadingCount();
    }

    public GameObject FX_SlotOpen;
    
    public void CheckNewOpenSlots(List<string> newSlotList)
    {
        var newlyOpenedSlotIds = newSlotList.Where(i =>
        {
            return !Common.gameConfig.GameStorage.BuildingSlotUnlocked.ContainsKey(i);
            
        }).ToList();
        
        foreach (var slotId in newlyOpenedSlotIds)
        {
            if (Common.gameConfig.GameStorage.RegisterUnlockedBuildingSlot(slotId))
            {
                GameStorage.Save();
            }
        }

        if (newlyOpenedSlotIds.Count > 0)
        {
            foreach (var slotId in newlyOpenedSlotIds)
            {
                // Condition to play animation
                // if (IsUnlockSlotAnimationExpired(slotId)) return;

                var buildingSlot = buildingSlotList.Find(i => slotId ==i.slotId);

                // Condition to play animation
                if (buildingSlot.State != BuildingSlotController.BuildingSlotState.Locked) return;
                
                StartCoroutine(IE_SetAnimationToSlot(buildingSlot));
            }
        }
    }
    
    private const int OPEN_SLOT_ANIMATION_PLAYABLE_DURATION = 1 * 60;
    // private bool IsUnlockSlotAnimationExpired(string slotId)
    // {
    //     if (!Common.gameConfig.GameStorage.BuildingSlotUnlocked.ContainsKey(slotId)) return false;
    //
    //     var slotUnlockedDateTime = Common.gameConfig.GameStorage.BuildingSlotUnlocked[slotId];
    //
    //     if (slotUnlockedDateTime != DateTime.MinValue && DateTime.Now.Subtract(slotUnlockedDateTime).TotalSeconds >
    //         OPEN_SLOT_ANIMATION_PLAYABLE_DURATION)
    //     {
    //         return true;
    //     }
    //
    //     return false;
    // }
    
    public IEnumerator IE_SetAnimationToSlot(BuildingSlotController slot)
    {
        var fxSlotOpen = Instantiate(FX_SlotOpen, slot.transform).GetComponent<OpenBuildingSlotFx>();
        
        fxSlotOpen.gameObject.transform.localPosition = new Vector3(
            fxSlotOpen.gameObject.transform.localPosition.x,    
            fxSlotOpen.gameObject.transform.localPosition.y - 0.2f,    
            fxSlotOpen.gameObject.transform.localPosition.z    
        );
        
        // layer
        Common.SetSortingLayer(fxSlotOpen.gameObject,"Base");
        
        slot.State = BuildingSlotController.BuildingSlotState.Locked;
        
        // init
        slot.lockedSlot2D.gameObject.SetActive(true);
        if (slot.stakeOut2D.gameObject.activeSelf)
        {
            Common.setObjOpacity(slot.stakeOut2D.gameObject,0f);
        }
        else
        {
            slot.stakeOut2D.gameObject.SetActive(false);
        }
        
        yield return new WaitForSeconds(0.75f);
        slot.lockedSlot2D.gameObject.SetActive(false);
        
        yield return new WaitForSeconds(0.15f);
        
        if (slot.stakeOut2D.gameObject.activeSelf)
        {
            Common.setObjOpacity(slot.stakeOut2D.gameObject,1f);
        }
        else
        {
            slot.stakeOut2D.gameObject.SetActive(true);
        }
        
        fxSlotOpen.OnStopCallback = (fxObject) =>
        {
            slot.State = BuildingSlotController.BuildingSlotState.HasBuilding;
            Destroy(fxObject);
        };

        yield return null;
    }

}
