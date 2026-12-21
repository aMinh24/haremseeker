using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using Newtonsoft.Json;
using NaughtyAttributes;
using Spine.Unity;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class BuildingSlotPointerBehavior : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [Button]
    private void TestAction()
    {
        // item.stakeOut2D.enabled = !isVisible;
    }
    
    [Header("UI")]
    private SpriteRenderer _buildingSlot2d;
    public BuildingSlotController buildingSlotController;
    
    public SkeletonAnimation backFx;
    public SkeletonAnimation baseFx;
    public SkeletonAnimation frontFx;

    public enum BuildingSlotState
    {
        Idle,
        Hover,
        Selected
    }


    private BuildingSlotState _state;

    private bool _isSelected;
    public bool isSelected
    {
        set
        {
            _isSelected = value;
        }
        get
        {
            return _state == BuildingSlotState.Selected;
        }
    }

    private bool _disableEffect = false;

    public GameObject BuildingInfoToolTipTemplate;
    public BuildingInfoTooltip BuildingInfoTooltip;

    private void Start()
    {
        _buildingSlot2d = gameObject.GetComponent<BuildingSlotController>().buildingSlot2D;
        // if (gameObject.activeSelf)
        // {
        //     print("slotte " + buildingSlotController.buildingData.Slot);
        // }

        SetState(BuildingSlotState.Idle);

        if (_disableEffect)
        {
            Common.setObjOpacity(gameObject, 0);
            // CommonHelper.SetGameObjectAlpha(_buildingSlot2d,0f);               
        }
    }

    public async Task SetState(BuildingSlotState state)
    {
        _state = state;

        if (_disableEffect) return;
        switch (state)
        {
            case BuildingSlotState.Idle:
                if (_buildingSlot2d != null)
                {
                    _buildingSlot2d.color = new Color(_buildingSlot2d.color.r, _buildingSlot2d.color.b, _buildingSlot2d.color.g, 0.5f);
                }

                // if (buildingSlotController && 
                //     buildingSlotController.State == BuildingSlotController.BuildingSlotState.HasBuilding)
                // {
                //     HideToolTip();
                // }

                break;
            case BuildingSlotState.Hover:
                // if (buildingSlotController && buildingSlotController.hasBuilding && !buildingSlotController.isMainHallSlot)
                // {
                //     await ShowToolTip();
                // }
                // else
                // if (_buildingSlot2d != null)
                // {
                //     _buildingSlot2d.color = new Color(_buildingSlot2d.color.r, _buildingSlot2d.color.b, _buildingSlot2d.color.g, 1f);
                //
                // }

                break;
            case BuildingSlotState.Selected:

                // if (buildingSlotController && buildingSlotController.State == BuildingSlotController.BuildingSlotState.HasBuilding)
                // {
                //     await ShowToolTip();
                // }
                
                if (
                    buildingSlotController &&
                    buildingSlotController.State == BuildingSlotController.BuildingSlotState.HasBuilding &&
                    !buildingSlotController.isMainHallSlot
                    )
                {
                }
                else
                if (_buildingSlot2d != null)
                {
                    _buildingSlot2d.color = new Color(_buildingSlot2d.color.r, _buildingSlot2d.color.b, _buildingSlot2d.color.g, 1f);
                
                }

                buildingSlotController.SetHighlightFxToSlot();

                // selectedSlotHighlight.transform.position = buildingSlotController.gameObject.transform.position;
                // selectedSlotHighlight.SetActive(true);
                //
                // var order = buildingSlotController.layerOrder;
                // _selectedSlotHighLight.SetFxLayerOrder(order);

                break;
        }
    }
    public void OnSelect(bool isSelected)
    {
        SetState(isSelected ? BuildingSlotState.Selected : BuildingSlotState.Idle);
    }

    public void DeSelectSlot()
    {
        SetState(BuildingSlotState.Idle);

        buildingSlotController.RemoveHighlightFxFromSlot();
        
        // if (selectedSlotHighlight.activeSelf)
        // {
        //     selectedSlotHighlight.SetActive(false);
        // }

        isSelected = false;
    }

    // HANDLE POINTER EVENT
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_state == BuildingSlotState.Selected) return;
        if (buildingSlotController.HasBuilding()) return;
        
        // print("ENTER");
        MouseMgr.Instance.setCursor(MouseCursorType.Hand);
        SetState(BuildingSlotState.Hover);

    }
    public void OnPointerExit(PointerEventData eventData)
    {
        if (_state == BuildingSlotState.Selected) return;
        if (buildingSlotController.HasBuilding()) return;

        MouseMgr.Instance.setCursor(MouseCursorType.Arrow);
        SetState(BuildingSlotState.Idle);

    }
    public void OnPointerDown(PointerEventData eventData)
    {
        if (_state == BuildingSlotState.Selected) return;
        if (buildingSlotController.HasBuilding()) return;
        
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        if (gameObject == null)
        {
        }
    }

    public void DisableEffect()
    {
        _disableEffect = true;
    }

    public void Reset()
    {
        // selectedSlotHighlight.SetActive(false);
        buildingSlotController.RemoveHighlightFxFromSlot();

        if (BuildingInfoTooltip != null)
        {
            Destroy(BuildingInfoTooltip.gameObject);
            BuildingInfoTooltip = null;
        }
    }
}
