using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class BuildingMergeItem : MonoBehaviour
{

    public enum BuildingMergeState
    {
        Default,
        Locked,
        Draggable,
        EndDrag,
        Droppable
    }
    
    public Image backgroundImg;
    public Image image;
    public Image rarityBgImg;
    public Image star;

    public TextMeshProUGUI rarity;

    public GameObject Disabled;
    public List<Sprite> BackgroundSprites = new List<Sprite>() { };

    public RpcResource BuildingData;

    private BuildingMergeState _state;
    public BuildingMergeState State
    {
        get
        {
            return _state;
        }
        set
        {
            _state = value;
            OnStateChange();
        }
    }
    
    public bool isOnMap = false;
    
    public List<BuildingMergeItem> BuildingMergeItemList;
    
    public DraggableBuildingSlot draggableBuildingSlot;
    public DroppableBuildingSlot droppableBuildingSlot;

    public GameObject MergeFxTemplate;
    public GameObject MergeFx;
    
    public Func<string,Task> Reload = null;

    [Header("Reload Layout")] 
    public RectTransform rootTrans;
    public RectTransform categoryTrans;
    public RectTransform groupTrans;
    public RectTransform listItemTrans;

    public ScrollRect mainScrollRect;

    private void OnStateChange()
    {
        Logger.Info("State", State.ToString());

        switch (State)
        {
            case BuildingMergeState.Default:
                
                Disabled.SetActive(false);
                backgroundImg.sprite = BackgroundSprites.ElementAt(Convert.ToInt32(false));
                backgroundImg.color = Color.white;
                
                if (gameObject.GetComponent<DraggableBuildingSlot>() == null)
                {
                    draggableBuildingSlot = gameObject.AddComponent<DraggableBuildingSlot>();
                    draggableBuildingSlot.scrollRect = mainScrollRect;
                    
                    InitDragBehavior();
                }
                
                break;
            case BuildingMergeState.Locked:
                
                Disabled.SetActive(true);
                backgroundImg.sprite = BackgroundSprites.ElementAt(Convert.ToInt32(true));

                if (draggableBuildingSlot != null)
                {
                    Destroy(draggableBuildingSlot);
                }
                
                break;
            case BuildingMergeState.Draggable:

                gameObject.transform.localScale = new Vector3(0.96f,0.96f,0.96f);
                
                // SetOpacity(backgroundImg, 0.8f);
                SetOpacity(image, 0.8f);
                SetOpacity(rarityBgImg, 0.8f);
                SetOpacity(star, 0.8f);
                    
                break;
            
            case BuildingMergeState.EndDrag:

                gameObject.transform.localScale = new Vector3(1f,1f,1f);
                
                // SetOpacity(backgroundImg, 1f);
                SetOpacity(image, 1f);
                SetOpacity(rarityBgImg, 1f);
                SetOpacity(star, 1f);
                    
                break;
            
            case BuildingMergeState.Droppable:

                backgroundImg.color = Color.green;
                
                if (gameObject.GetComponent<DroppableBuildingSlot>() == null)
                {
                    droppableBuildingSlot = gameObject.AddComponent<DroppableBuildingSlot>();
                    droppableBuildingSlot.OnDropCB = OnDrop;
                }
                break;
        }
    }

    public void CreateOrUpdate(RpcResource building)
    {
        BuildingData = building;

        Logger.Info("building id", BuildingData.Id);
        Logger.Info("rarity", BuildingData.Rarity.ToString());
        Logger.Info("name", BuildingData.Name);
        
        StartCoroutine(IE_RenderBuildingIcon(building));
        
        rarity.text = building.Rarity.ToString();
        // idText.text = building.Id.Substring(building.Id.Length - 4, 4);
        SetState();
    }

    public void SetState()
    {
        isOnMap = Common.gameConfig.GameStorage.BuildingsOnMap.Keys.Contains(BuildingData.Id);
        
        State = isOnMap ? BuildingMergeState.Locked : BuildingMergeState.Default;
    }
    
    private IEnumerator IE_RenderBuildingIcon(RpcResource buildingData)
    {
        StartCoroutine(Common.RenderBuildingIcon(buildingData.ResourceId,image, OnBuildingImageRendered));

        yield return new WaitForEndOfFrame();
    }
    
    private void OnBuildingImageRendered(Sprite sprite = null)
    {
        SetOpacity(image,1f);
    }
    
    
    // Drag Behavior
    private void InitDragBehavior()
    {
        draggableBuildingSlot.OnCanDragCB = OnBeginDrag;
        draggableBuildingSlot.OnPointerUpCB = OnEndDrag;
        
        // draggableBuildingSlot.OnBeginDragCB = OnBeginDrag;
        draggableBuildingSlot.OnDraggingCB = OnDragging;
        draggableBuildingSlot.OnEndDragCB = OnEndDrag;
    }

    private void OnBeginDrag()
    {
        // Logger.Info("dragged building",BuildingData.Id );
        
        State = BuildingMergeState.Draggable;
        // draggableBuildingSlot.isDragging = false;
   
        foreach (var building in BuildingMergeItemList)
        {
            if (
                building.BuildingData.Id == BuildingData.Id ||
                building.isOnMap
            )
            {
                continue;
            }

            if (building.BuildingData.Rarity == BuildingData.Rarity)
            {
                building.State = BuildingMergeState.Droppable;
            }
        }
    }

    private void OnDragging()
    {
        // draggableBuildingSlot.isDragging = true;
    }
    
    private void OnEndDrag()
    {
        Logger.Info("Drag", "End Drag");

        State = BuildingMergeState.EndDrag;
        // draggableBuildingSlot.isDragging = false;

        foreach (var building in BuildingMergeItemList)
        {
            if (
                building.BuildingData.Id == BuildingData.Id ||
                building.isOnMap
            )
            {
                continue;
            }
            
            building.State = BuildingMergeState.Default;
                
            if (building.droppableBuildingSlot != null)
            {
                Destroy(building.droppableBuildingSlot);
            }
        }
        
        draggableBuildingSlot.DestroyDragObject();
    }
    
    private async Task OnDrop(GameObject draggedObject)
    {
        var draggedBuilding = draggedObject.GetComponent<BuildingMergeItem>();
        
        Logger.Info("building dragged",draggedBuilding.BuildingData.Id);
        Logger.Info("building onDrop",BuildingData.Id);
        
        StartCoroutine(IE_MergeAnim(gameObject, OnMergeAnimComplete));
        var mergeRs = await MergeBuilding(draggedBuilding.BuildingData.Id,BuildingData.Id);
        if (mergeRs)
        {
            // Remove item that has been merged
            Destroy(draggedObject);
            BuildingMergeItemList.RemoveAll(building => building.BuildingData.Id == draggedBuilding.BuildingData.Id);

            OnMergeAnimComplete(draggedBuilding);
            
            // Logger.Info("Merge event", $"Building destroy!");
            // BuildingMergeItemList.ForEach(item => Logger.Info("building list item", item.BuildingData.Id));
            
        }
    }

    private async Task OnMergeAnimComplete(BuildingMergeItem building)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(listItemTrans);
        LayoutRebuilder.ForceRebuildLayoutImmediate(groupTrans);
        // await Reload?.Invoke(building.BuildingData.Id);
        await Reload?.Invoke(building.BuildingData.ResourceId);
        LayoutRebuilder.ForceRebuildLayoutImmediate(categoryTrans);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rootTrans);
    }

    private IEnumerator IE_MergeAnim(GameObject mergeItem, Func<BuildingMergeItem,Task> onAnimCompleteCB)
    {
        yield return new WaitForSeconds(0.15f);
        SoundManager.Instance.PlaySfx(SfxClips.UnitDragDown);
        var mergeFx = Instantiate(MergeFxTemplate,mergeItem.transform);
        mergeFx.transform.localScale = new Vector3(73f, 73f, 73f);

        var buildingMergeItem = mergeItem.GetComponent<BuildingMergeItem>();
        var targetBuilding = BuildingMergeItemList.Find(building => building.BuildingData.Id == buildingMergeItem.BuildingData.Id);
        // Logger.Info("targetBuilding",targetBuilding.BuildingData.Id);

        targetBuilding.MergeFx = mergeFx;
        
        yield return new WaitForEndOfFrame();
        // onAnimCompleteCB?.Invoke(targetBuilding);
    }
    
    // END Drag Behavior

    private async Task<bool> MergeBuilding(string srcId, string destId)
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.MergeBuilding(
                Common.gameConfig.Session,
                srcId,
                destId
            );

            if (rs)
            {
                return true;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            ModalController.Instance.ShowAlert("Error", "Building merge failed! Please try again.");
        }
        
        return false;
    }
    
    private void SetOpacity(Image image, float alpha)
    {
        var newColor = image.color;
        newColor.a = alpha;
        image.color = newColor;
    }
    
}
