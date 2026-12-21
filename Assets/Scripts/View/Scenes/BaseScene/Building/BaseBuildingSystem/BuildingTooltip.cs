using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class BuildingTooltip : MonoBehaviour
{
    [Header("Data")]
    [HideInInspector]
    public int baseLayerOrder;
    
    [Header("UI")]
    public Canvas Canvas;
    public SpriteRenderer BoxWrapper2D;
    
    public GameObject gearIcon;
    
    [FormerlySerializedAs("bellNotify")] public GameObject bellNotifyIcon;
    
    public GameObject bellProductionCompletedIcon;
    public GameObject bellProductionWrapper;
    public TextMeshProUGUI bellProductionText;
    
    public enum BuildingTooltipType
    {
        Gear,
        BellNotify,
        ProductionCompletedNotify
    }
    
    private void Start()
    {
        Canvas.overrideSorting = true;
        Canvas.sortingLayerName = "Base";
        Canvas.sortingOrder = baseLayerOrder + 1;
        
        BoxWrapper2D.sortingOrder = baseLayerOrder;

        
        bellProductionCompletedIcon.TryGetComponent<SkeletonAnimation>(out var bellSA);
        if (bellSA != null)
        {
            bellSA.TryGetComponent(out Renderer renderer);
            if (renderer != null)
            {
                renderer.sortingLayerName = Canvas.sortingLayerName;
                renderer.sortingOrder = baseLayerOrder + 1;
            }
        }
    }

    public void SetIcon(BuildingTooltipType type, string resourceId = null, string text = null)
    {
        Reset();
        
        switch (type)
        {
            case BuildingTooltipType.Gear:
                BoxWrapper2D.gameObject.SetActive(true);
                gearIcon.SetActive(true);
                
                break;
            case BuildingTooltipType.BellNotify:
                BoxWrapper2D.gameObject.SetActive(true);
                bellNotifyIcon.SetActive(true);
                
                break;
            case BuildingTooltipType.ProductionCompletedNotify:
                BoxWrapper2D.gameObject.SetActive(false);
                
                bellProductionCompletedIcon.SetActive(true);
                bellProductionWrapper.SetActive(true);
                bellProductionText.text = text;
                
                break;
            default: break;
        }
    }

    private void Reset()
    {
        BoxWrapper2D.gameObject.SetActive(false);

        bellNotifyIcon.SetActive(false);
        gearIcon.SetActive(false);
        
        bellProductionCompletedIcon.SetActive(false);
        bellProductionWrapper.SetActive(false);
    }
}
