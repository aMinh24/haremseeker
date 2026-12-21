using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class CustomBackGroundLogin : MonoBehaviour
{
    //default in mobile _ScaleObj=1 & _PositionX=0
    private  float _ScaleObj=1; 
    private  float _PositionX=0;

    public RectTransform objLeft,objRight;

    private void Awake()
    {
        if (Common.IsTablet)
        {
            _ScaleObj = 1.4f;
            _PositionX = 250;
        }
        
        objLeft.transform.localScale = new Vector3(_ScaleObj,_ScaleObj,_ScaleObj);
        objRight.transform.localScale = new Vector3(_ScaleObj,_ScaleObj,_ScaleObj);

        objLeft.anchoredPosition = new Vector2(-_PositionX, objLeft.anchoredPosition.y);
        objRight.anchoredPosition = new Vector2(_PositionX, objRight.anchoredPosition.y);
    }
    
}
