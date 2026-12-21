using System;
using UnityEngine;

public class TouchHoldDetector : MonoBehaviour
{
    // Adjust this value to set the duration required for a hold event
    public float holdDuration = 0.1f;

    private bool _isHolding = false;
    private float _currentHoldTime = 0.0f;
    private Vector2 _touchDeltaPosition = Vector2.zero;

    public Action OnHold;
    
    void Update()
    {
        // Handle touch input
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            HandleInput(touch.phase, touch.position, touch.deltaPosition);
        }

        // Handle mouse input
        if (Input.GetMouseButtonDown(0))
        {
            HandleInput(TouchPhase.Began, Input.mousePosition, Vector2.zero);
        }
        else if (Input.GetMouseButton(0))
        {
            HandleInput(TouchPhase.Stationary, Input.mousePosition, new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")));
        }
        else if (Input.GetMouseButtonUp(0))
        {
            HandleInput(TouchPhase.Ended, Input.mousePosition, Vector2.zero);
        }
    }

    void HandleInput(TouchPhase phase, Vector2 position, Vector2 deltaPosition)
    {
        var start = DateTime.Now;
        // Check if the touch phase is "began"
        if (phase == TouchPhase.Began)
        {
            // Check if the touch is over our GameObject
            if (IsTouchOverObject(position))
            {
                _isHolding = true;
                _currentHoldTime = 0.0f;
            }
        }
        // Check if the touch phase is "stationary" or "moved"
        else if (phase == TouchPhase.Stationary || phase == TouchPhase.Moved)
        {
            // If holding, increase the current hold time
            if (_isHolding)
            {
                _currentHoldTime += Time.deltaTime;
                _touchDeltaPosition = deltaPosition;

                // Check if the hold duration is reached
                if (_currentHoldTime >= holdDuration)
                {
                    HandleHoldEvent(start);
                    // Reset variables after handling the hold event
                    _isHolding = false;
                    _currentHoldTime = 0.0f;
                    _touchDeltaPosition = Vector2.zero;
                }
            }
        }
        // Check if the touch phase is "ended" or "canceled"
        else if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
        {
            // Reset variables when the touch ends or is canceled
            _isHolding = false;
            _currentHoldTime = 0.0f;
            _touchDeltaPosition = Vector2.zero;
        }
    }
    
    
    // private void Update()
    // {
    //     // Iterate through all the touches
    //     for (int i = 0; i < Input.touchCount; i++)
    //     {
    //         Touch touch = Input.GetTouch(i);
    //         
    //         var start = DateTime.Now;
    //         // Check if the touch phase is "began"
    //         if (touch.phase == TouchPhase.Began)
    //         {
    //             // Check if the touch is over our GameObject
    //             if (IsTouchOverObject(touch.position))
    //             {
    //                 _isHolding = true;
    //                 _currentHoldTime = 0.0f;
    //             }
    //         }
    //         // Check if the touch phase is "stationary" or "moved"
    //         else if (touch.phase == TouchPhase.Stationary || touch.phase == TouchPhase.Moved)
    //         {
    //             // If holding, increase the current hold time
    //             if (_isHolding)
    //             {
    //                 // _currentHoldTime += Time.deltaTime;
    //                 _currentHoldTime += Time.deltaTime;
    //                 _touchDeltaPosition = touch.deltaPosition;
    //
    //                 // Check if the hold duration is reached
    //                 if (_currentHoldTime >= holdDuration)
    //                 {
    //                     HandleHoldEvent(start);
    //                     // print("hold debug | delta deltaTime " + touch.deltaTime);
    //                     // Reset variables after handling the hold event
    //                     _isHolding = false;
    //                     _currentHoldTime = 0.0f;
    //                     _touchDeltaPosition = Vector2.zero;
    //                 }
    //             }
    //         }
    //         // Check if the touch phase is "ended" or "canceled"
    //         else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
    //         {
    //             // Reset variables when the touch ends or is canceled
    //             _isHolding = false;
    //             _currentHoldTime = 0.0f;
    //             _touchDeltaPosition = Vector2.zero;
    //         }
    //     }
    // }

    private bool IsTouchOverObject(Vector2 touchPosition)
    {
        // Convert the touch position to a ray
        Ray ray = Camera.main.ScreenPointToRay(touchPosition);
        
        // Check if the ray hits our GameObject
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray);
        return hit.collider != null && hit.collider.gameObject == gameObject;
    }

    private void HandleHoldEvent(DateTime start)
    {
        // Handle the hold event here
        // print("hold debug | in " + DateTime.Now.Subtract(start).TotalSeconds);
        OnHold?.Invoke();
    }

    public bool IsDragBeforeTouchHold()
    {
        return !(_touchDeltaPosition == Vector2.zero);
    }
}
