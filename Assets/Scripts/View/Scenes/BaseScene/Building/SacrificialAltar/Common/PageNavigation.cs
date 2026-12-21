using UnityEngine;
using UnityEngine.UI;
using System;

public class PageNavigation : MonoBehaviour {
    public Button leftButton;
    public  Button rightButton;
    public Action<int> OnNavigation;
  //  public Transform Content, prefabObject;
    private bool _init = false;
    
    private void Start()
    {
        if (!_init)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingLayerName = "Modals";
            canvas.sortingOrder = 3;
            
            gameObject.AddComponent<GraphicRaycaster>();

            _init = true;
        }
    }
    
    private readonly Throttle _throttle = new Throttle(1);

    public bool CanGoNext {
        set {
             rightButton.interactable = value;
        }
    }
    public bool CanGoPrevious {
        set {
            leftButton.interactable = value;
        }
    }

    public void NextHandle()
    {
        OnNavigation?.Invoke(1);
    }
    
    public void PreviousHandle()
    {
        OnNavigation?.Invoke(-1);
    }

    public void Next() {
        //OnNavigation?.Invoke(1);
        
        _throttle.Run(NextHandle, 0.5f);
    }
    public void Previous() {
        //OnNavigation?.Invoke(-1);
        
        _throttle.Run(PreviousHandle, 0.5f);
    }
}