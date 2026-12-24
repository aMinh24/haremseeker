using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class FrameTile : MonoBehaviour
{
    public Image frameBg;
    public Image resourceImg;

    private bool _isSelected;
    public bool IsSelected
    {
        get
        {
            return _isSelected;
        }

        set
        {
            _isSelected = value;
            
            SetBackground(_isSelected);
        }
    }

    public RpcResource frameData;
    
    public Action<FrameTile> OnSelect = null;

    public List<Sprite> resourceSprites;
    public List<Sprite> frameSprites = new List<Sprite>(5);

    private void SetBackground(bool isSelected)
    {
        frameBg.sprite = frameSprites.ElementAt(Convert.ToInt32(isSelected));
    }
    
    public void Select()
    {
        if (IsSelected) return;
        
        OnSelect?.Invoke(this);
    }
    
    public void Render(RpcResource resource)
    {
        frameData = resource;
        
        resourceImg.sprite =  resourceSprites.ElementAt((int)ArtworkConstructionController.GetElementTypeByResourceId(resource.ResourceId));
    }
    
    
}
