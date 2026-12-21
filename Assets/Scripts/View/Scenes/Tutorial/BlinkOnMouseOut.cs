using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BlinkOnMouseOut : MonoBehaviour, IPointerExitHandler
{
    public GameObject blinkInstance;
    public Action OnMouseOut = null;
    
    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;

        if (blinkInstance == null) return;
        
        MouseMgr.SetCursor(0);
        
        OnMouseOut?.Invoke();
        
        print("OnPointerExit");
    }
}
