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
using System.Linq;

public class BuildingSkeletonPointerBehavior : MonoBehaviour
{

    public BuildingSlotController buildingSlotController;

    public Action OnClick;

    public enum BuildingState
    {
        Idle,
        Hover,
        Selected
    }

    private BuildingState _state;

    public async Task SetState(BuildingState state)
    {
        _state = state;

        if (_disableEffect) return;
        switch (state)
        {
            case BuildingState.Idle:
                if (buildingSlotController &&
                    buildingSlotController.State == BuildingSlotController.BuildingSlotState.HasBuilding)
                {
                    HideToolTip();
                }

                break;
            case BuildingState.Hover:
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
            case BuildingState.Selected:
                if (buildingSlotController && buildingSlotController.State == BuildingSlotController.BuildingSlotState.HasBuilding)
                {
                    await ShowToolTip();
                }
                
                buildingSlotController.SetHighlightFxToSlot();

                break;
        }
    }

    private bool _isSelected;
    public bool isSelected
    {
        set
        {
            _isSelected = value;
        }
        get
        {
            return _state == BuildingState.Selected;
        }
    }

    private bool _disableEffect;

    public GameObject BuildingInfoToolTipTemplate;
    public BuildingInfoTooltip BuildingInfoTooltip;

    private void Start()
    {
        SetState(BuildingState.Idle);

        if (_disableEffect)
        {
            Common.setObjOpacity(gameObject, 0);
        }
    }

    public void OnSelect(bool isSelected)
    {
        SetState(isSelected ? BuildingState.Selected : BuildingState.Idle);
    }

    public void DeSelectSlot()
    {
        SetState(BuildingState.Idle);
        
        // buildingSlotController.RemoveHighlightFxFromSlot();

        isSelected = false;
    }

    private async Task ShowToolTip()
    {
        await CreateOrUpdateToolTip();
        if (_state == BuildingState.Idle) return;

        BuildingInfoTooltip.FadeIn();

    }

    private void HideToolTip()
    {
        BuildingInfoTooltip.FadeOut();
    }

    private async Task CreateOrUpdateToolTip()
    {
        if (!BuildingInfoTooltip)
        {
            BuildingInfoTooltip = Instantiate(BuildingInfoToolTipTemplate, buildingSlotController.transform).GetComponent<BuildingInfoTooltip>();

            BuildingInfoTooltip.buildingSlotController = buildingSlotController;

            var rt = BuildingInfoTooltip.gameObject.GetComponent<RectTransform>();
            rt.localScale = new Vector3(0.00525f, 0.00525f, 0.00525f);

            var posY = 1.25f;
            
            rt.localPosition = new Vector3(
                rt.localPosition.x,
                posY
            );

            var canvas = BuildingInfoTooltip.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingLayerName = "Base";
            canvas.sortingOrder = 30;
        }

        BuildingInfoTooltip.SetVisibility(false);

        switch (buildingSlotController.buildingData.ResourceId)
        {
            case "BD-18":
                await BuildingInfoTooltip.SetData(buildingSlotController,
                    BuildingInfoTooltip.BuildingInfoTooltipLayout.BettingHouse);
                break;
            default:
                await BuildingInfoTooltip.SetData(buildingSlotController,
                    BuildingInfoTooltip.BuildingInfoTooltipLayout.Default);
                break;
        }
    }

    public void Reset()
    {
        buildingSlotController.RemoveHighlightFxFromSlot();
        
        if (BuildingInfoTooltip != null)
        {
            Destroy(BuildingInfoTooltip.gameObject);
            BuildingInfoTooltip = null;
        }
    }

    // public void OnPointerClick(PointerEventData eventData)
    // {
    //     SoundManager.Instance.PlaySfx(SfxClips.Click);
    // }

}
