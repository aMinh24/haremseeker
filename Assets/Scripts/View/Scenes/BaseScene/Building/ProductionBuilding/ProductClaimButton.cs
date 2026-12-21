using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProductClaimButton : MonoBehaviour
{
    [Header("UI")] 
    public TextMeshProUGUI quantityText;
    public Image resourceImage;

    private string _productId;
    private bool _isInit = false;
    public string productId
    {
        get { return _productId; }
        set
        {
            _productId = value;
            if (value != null && !_isInit)
            {
                StartCoroutine(RenderResourceImage());
            }
        }
    }
    
    private int _quantity;
    public int quantity
    {
        get { return _quantity; }
        set
        {
            _quantity = value;
            quantityText.text = $"{LanguageKeys.CommonClaimBtn.Text()} {value.ToString()}";
            quantityText.autoSizeTextContainer = true;
        }
    }

    public IEnumerator RenderResourceImage()
    {
        yield return StartCoroutine(Common.RenderResourceIcon(productId,resourceImage));
        
        resourceImage.color = new Color(
            resourceImage.color.r,
            resourceImage.color.g,
            resourceImage.color.b,
            1
        );

        _isInit = true;
    }
}
