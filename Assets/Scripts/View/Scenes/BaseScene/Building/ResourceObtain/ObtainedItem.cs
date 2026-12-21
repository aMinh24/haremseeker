using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObtainedItem : MonoBehaviour
{
    public Image image;
    public Action<string,Image> renderImage = null;
    
    public TextMeshProUGUI quantity;

    private KeyValuePair<string, int> _resourceData;
    public KeyValuePair<string, int> resourceData
    {
        get { return _resourceData; }
        set
        {
            _resourceData = value;
            if (value.Key != null )
            {
                quantity.gameObject.SetActive(true);
                quantity.text = value.Value.ToString();
                
                StartCoroutine(Common.RenderResourceIcon(value.Key, image));
                
            }
        }
    }
    
}
