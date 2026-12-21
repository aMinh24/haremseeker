using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CustomizeIdentityController : MonoBehaviour
{
    [Header("UI")] 
    public RectTransform wrapperRectTrans;
    public HorizontalLayoutGroup mainHLayoutGroup;
    private void DeviceScale()
    {
        var paddingLeft = 0;
        var paddingRight = 0;
        
        if (
            Common.IsTablet
        )
        {
            paddingLeft = 200;
            paddingRight = 200;
        }
        else
        {
            paddingLeft = 148;
            paddingRight = 148;
        }

        mainHLayoutGroup.padding.left = paddingLeft;
        mainHLayoutGroup.padding.right = paddingRight;
    }

    public void Awake()
    {
        DeviceScale();
    }
}
