using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ClickOutsideDetector : MonoBehaviour
{
    public GameObject specificObject;
    
    public Action OnClickOutside;
    
    private EventSystem eventSystem;

    void Start()
    {
        eventSystem = EventSystem.current;
    }

    void Update()
    {
        if (specificObject.activeSelf && Input.GetMouseButtonDown(0) && !IsPointerOverSpecificObject())
        {
            // Execute your function here
            OnClickOutside?.Invoke();
            // Debug.Log("Clicked outside the specific object.");

            // Set selected game object to null
            eventSystem.SetSelectedGameObject(null);
        }
    }

    bool IsPointerOverSpecificObject()
    {
        if (specificObject == null)
            return false;

        var pointerEventData = new PointerEventData(eventSystem);
        pointerEventData.position = Input.mousePosition;

        var raycastResults = new List<RaycastResult>();
        eventSystem.RaycastAll(pointerEventData, raycastResults);

        foreach (var hit in raycastResults)
        {
            if (hit.gameObject == specificObject || hit.gameObject.transform.IsChildOf(specificObject.transform))
            {
                return true;
            }
        }

        return false;
    }
}