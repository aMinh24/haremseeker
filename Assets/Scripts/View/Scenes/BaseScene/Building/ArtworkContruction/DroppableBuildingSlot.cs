using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;

public class DroppableBuildingSlot : MonoBehaviour, IDropHandler
{
    public Func<GameObject,Task> OnDropCB;
    
    public void OnDrop(PointerEventData eventData)
    {
        var draggedObject = eventData.pointerDrag;
        // print("Drop at" + dropped);
        
        OnDropCB?.Invoke(draggedObject);
    }
}
