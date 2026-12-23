using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;

public class DraggableBuildingSlot : MonoBehaviour,
    IBeginDragHandler, 
    IDragHandler,
    IEndDragHandler,
    IPointerUpHandler
{
    public GameObject dragObject;

    public Action OnCanDragCB;
    public Action OnPointerUpCB;
    
    public Action OnBeginDragCB;
    public Action OnDraggingCB;
    public Action OnEndDragCB;

    [Header("Properties")]
    private bool _canDrag = false;
    public bool canDrag
    {
        set
        {
            if (Logger.EnableVerboseLogs) print("can drag " + value);
            _canDrag = value;
        }

        get
        {
            return _canDrag;
        }
    }
    
    private bool _initHoldDetector = false;

    public bool isDragging;
    
    [Header("Misc")]
    public ScrollRect scrollRect;
    
    public async void Awake()
    {
        if (!_initHoldDetector)
        {
            var holdDetector = gameObject.AddComponent<TouchHoldDetector>();
            
            // var dragMergeDelay = await GameStorage.GetDragMergeDelay();
            var dragMergeDelay = 0.12f;
            holdDetector.holdDuration = dragMergeDelay;

            // if (dragMergeDelay > 0f)
            // {
            //     holdDetector.holdDuration = dragMergeDelay;
            // }
            
            var boxCollider2D = gameObject.AddComponent<BoxCollider2D>();
            boxCollider2D.size = gameObject.GetComponent<RectTransform>().sizeDelta;

            holdDetector.OnHold = () =>
            {
                canDrag = true;
                
                // if (!holdDetector.IsDragBeforeTouchHold())
                // {
                //     print("dragz debug | can drag");
                //     OnCanDragCB?.Invoke();
                // }
                
                OnCanDragCB?.Invoke();
                
                // Handheld.Vibrate();
            };
            
            _initHoldDetector = true;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Logger.EnableVerboseLogs)
        {
            print("OnBeginDrag...");
            print("OnBeginDrag can drag " + canDrag);
        }
        isDragging = false;

        if (!canDrag)
        {
            ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.beginDragHandler);
            return;
        
        }

        if (dragObject == null)
        {
            CreateDragObject();
        }
        
        if (Logger.EnableVerboseLogs) print("dragz debug | dragObject " + (dragObject != null));

        OnBeginDragCB?.Invoke();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (Logger.EnableVerboseLogs)
        {
            print("on drag...");
            print("can drag " + canDrag);
        }
        isDragging = true;
        
        OnDraggingCB?.Invoke();
        
        if (!canDrag)
        {
            ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.dragHandler);
            return;
        }

        // Logger.Info("Drag", "Dragging...");
        if (dragObject != null)
        {
            var screenPoint = (Vector3)Input.mousePosition;
            screenPoint.z = 1000f; //distance of the plane from the camera
        
            var modalCamera = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<Camera>();
            
            dragObject.transform.position = modalCamera.ScreenToWorldPoint(screenPoint);
            
        }
        
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;

        if (!canDrag)
        {
            ExecuteEvents.Execute(scrollRect.gameObject, eventData, ExecuteEvents.endDragHandler);
        }
        
        // Logger.Info("Drag", "End Drag");
        OnEndDragCB?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isDragging) return;
        
        OnPointerUpCB?.Invoke();
    }

    private void CreateDragObject()
    {
        dragObject = Instantiate(gameObject, transform);
        
        dragObject.GetComponent<RectTransform>().sizeDelta = gameObject.GetComponent<RectTransform>().sizeDelta;
        
        dragObject.transform.localScale = new Vector3(1.05f,1.05f,1.05f);
        
        var canvas = dragObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "Modals";
        canvas.sortingOrder = 11;

        dragObject.GetComponent<Image>().raycastTarget = false;
    }

    public void DestroyDragObject()
    {
        canDrag = false;
        
        Destroy(dragObject);
        dragObject = null;
    }
    
}
