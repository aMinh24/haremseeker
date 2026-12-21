using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using EditorCools;
using UnityEngine.EventSystems;

public class InfoResource : MonoBehaviour,
    IBeginDragHandler,
    IEndDragHandler,
    IDragHandler
{
    
    public Image icon;
    public TextMeshProUGUI number;
    public GameObject controller;
    public string nameResource;
    public string descResource;
    
    public ScrollRect scrollRect;

    public void SetValue(string numberValue)
    {
        number.text = numberValue;
    }
    
    #region dragEvent

    public void OnBeginDrag(PointerEventData eventData)
    {
        ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.beginDragHandler);
    }
    
    public void OnDrag(PointerEventData eventData)
    {
        ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.dragHandler);
    }
    
    public void OnEndDrag(PointerEventData eventData)
    {
        ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.endDragHandler);
    }

    #endregion
}
