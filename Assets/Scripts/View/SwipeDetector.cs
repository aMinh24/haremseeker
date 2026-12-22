using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwipeDetector : MonoBehaviour
{
    public enum SwipeDirection
    {
        Unset,Up,Down,Left,Right
    }
    
    private Vector2 _startPosition, _endPosition;

    private bool _isSwiping;
    
    // Bua chu TEMP
    // private SwipeDirection _swipeDirection = SwipeDirection.Unset;
    private SwipeDirection _swipeDirection = SwipeDirection.Right;
    
    private bool _enable;

    private void Awake()
    {
        _enable = true;
    }

    void Update()
    {
        if (!_enable) return;

        if (Input.touchSupported)
        {
            if (Logger.EnableVerboseLogs) Debug.Log("swipe detector | touch supported");
            
            foreach (Touch touch in Input.touches)
            {
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        _startPosition = touch.position;
                        _isSwiping = true;
                        break;
                    case TouchPhase.Moved:
                        if (_isSwiping)
                        {
                            _endPosition = touch.position;
                            DetectSwipePosition();
                        }
                    
                        break;
                    case TouchPhase.Ended:
                        _isSwiping = false;
                        break;
                } 
            }

            return;
        }
        
        if (Input.GetMouseButtonDown(0))
        {
            if (Logger.EnableVerboseLogs) Debug.Log("swipe detector | touch NOT supported");

            _startPosition = Input.mousePosition;
            _isSwiping = true;
        }

        if (Input.GetMouseButtonUp(0))
        {
            _isSwiping = false;
        }

        if (_isSwiping)
        {
            _endPosition = Input.mousePosition;
            DetectSwipePosition();
        }
    }

    private void DetectSwipePosition()
    {
        Vector2 swipeDelta = _endPosition - _startPosition;
        if (Logger.EnableVerboseLogs) print("swipe detector | swipe magnitude " + swipeDelta.magnitude);
        if (swipeDelta.magnitude > 100)
        {
            float x = swipeDelta.x;
            float y = swipeDelta.y;

            if (Mathf.Abs(x) > Mathf.Abs(y))
            {
                if (x > 0)
                {
                    if (Logger.EnableVerboseLogs) Debug.Log("swipe detector | Swipe Right");
                    _swipeDirection = SwipeDirection.Right;
                }
                else
                {
                    if (Logger.EnableVerboseLogs) Debug.Log("swipe detector | Swipe Left");
                    _swipeDirection = SwipeDirection.Left;
                }
            }
            else
            {
                if (y > 0)
                {
                    if (Logger.EnableVerboseLogs) Debug.Log("swipe detector | Swipe Up");
                    _swipeDirection = SwipeDirection.Up;
                }
                else
                {
                    if (Logger.EnableVerboseLogs) Debug.Log("swipe detector | Swipe Down");
                    _swipeDirection = SwipeDirection.Down;
                }
            }
            
            // Reset touch positions for the next swipe
            _startPosition = _endPosition;
        }
    }

    public SwipeDirection GetSwipeDirection()
    {
        return _swipeDirection;
    }

    public bool IsVerticalSwipe()
    {
        return _swipeDirection is SwipeDirection.Down or SwipeDirection.Up;
    }
    
    public bool IsHorizontalSwipe()
    {
        return _swipeDirection is SwipeDirection.Left or SwipeDirection.Right;
    }

    public void ToggleSwipeDetector(bool isActive)
    {
        _enable = isActive;
    }
}
