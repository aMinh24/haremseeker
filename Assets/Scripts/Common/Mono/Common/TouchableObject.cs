using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class TouchableObject : MonoBehaviour
{

    public delegate void MouseExitActionDelegate();
    public delegate void MouseOverActionDelegate();
    public delegate void MouseDownActionDelegate(Vector3 mousePosition);
    public delegate void MouseUpActionDelegate(Vector3 mousePosition);
    public delegate void MouseDragActionDelegate(Vector3 mousePosition);

    public delegate void TapActionDelegate();
    public delegate void DragBeginActionDelegate(Vector3 mousePosition);
    public delegate void DragMoveActionDelegate(Vector3 mousePosition);
    public delegate void DragEndActionDelegate(Vector3 mousePosition);


    public MouseExitActionDelegate mouseExitAction;
    public MouseOverActionDelegate mouseOverAction;
    public MouseDownActionDelegate mouseDownAction;
    public MouseUpActionDelegate mouseUpAction;
    public MouseDragActionDelegate mouseDragAction;


    public TapActionDelegate tapAction;
    public DragBeginActionDelegate dragBeginAction;
    public DragMoveActionDelegate dragMoveAction;
    public DragEndActionDelegate dragEndAction;


    private bool isMouseUp = false;
    public bool isMouseDrag { get; private set; }

    [HideInInspector] public bool isEnable = false;

    private DateTime tapTime;
    private Vector3 mouseDragStartPosition;
    private Vector3 spriteDragStartPosition;

    [HideInInspector] public bool isMobileDevice = (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.Android);

    //===============================

    private void OnMouseExit()
    {
        if (!isEnable) return;
        if (mouseExitAction != null) mouseExitAction();
    }

    private void OnMouseOver()
    {
        if (!isEnable) return;
        if (mouseOverAction != null) mouseOverAction();
    }
    private IEnumerator OnMouseDown()
    {

        if (!isEnable) yield break;

        if (tapAction is not null)
        {
            tapTime = DateTime.Now;
        }
        
        isMouseUp = false;
        mouseDragStartPosition = Common.mousePosition();
        spriteDragStartPosition = transform.localPosition;

        // yield return new WaitForSeconds(0.15f);
        yield return new WaitForEndOfFrame();
        if (isMouseUp) yield break;
        if (dragBeginAction == null && mouseDownAction == null) yield break;

        dragBeginAction?.Invoke(Common.mousePosition());
        mouseDownAction?.Invoke(Common.mousePosition());
        isMouseDrag = true;
    }

    private void OnMouseDrag()
    {
        if (!isEnable) return;
        if (!isMouseDrag) return;
        if (isMouseUp) return;

        var mousePosition = Common.mousePosition();

        // Logger.Info("OnMouseDrag", (spriteDragStartPosition + (mousePosition - mouseDragStartPosition)).ToString());
        // transform.localPosition = spriteDragStartPosition + (mousePosition - mouseDragStartPosition);
        if (dragMoveAction == null && mouseDragAction == null ) return;

        transform.position = mousePosition;
        
        mouseDragAction?.Invoke(mousePosition);
        dragMoveAction?.Invoke(mousePosition);
    }
    private void OnMouseUp()
    {
        if (!isEnable) return;

        var mousePosition = Common.mousePosition();

        if (mouseUpAction != null) mouseUpAction(mousePosition);

        isMouseUp = true;

        

        if (isMouseDrag)
        {
            if (dragEndAction != null) dragEndAction(mousePosition);
        }

        
        if (tapAction is not null)
        {
            var time = DateTime.Now.Subtract(tapTime);
            if(time.Milliseconds < 500)
            {
                tapAction();
            }
        }
        
        
    }


}
