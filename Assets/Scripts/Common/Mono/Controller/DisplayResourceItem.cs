using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class DisplayResourceItem : MonoBehaviour
{
    [Header("UI")]
    public Image image;
    public TextMeshProUGUI quantity;
    public TextMeshProUGUI productivity;

    private bool _initRender = true;

    private RpcResource _resourceData;
    public RpcResource resourceData
    {
        get => _resourceData;

        set
        {
            _resourceData = value;
            
            _resourceAmount = _resourceData.Count;
            StartCoroutine(IE_SetResourceQuantity());
        }
    }

    private int _resourceAmount;
    
    private int _productRateInHour;
    
    [HideInInspector]
    public bool isAnimated = false;
    
    public IEnumerator IE_SetResourceQuantity()
    {
        if (_initRender)
        {
            StartCoroutine(IE_SetImage());
            _initRender = false;            
        }

        SetQuantity();

        yield break;

        // if (isAnimated)
        // {
        //     yield return null;
        //     isAnimated = false;
        // }
        // else
        // {
        //     SetQuantity();
        // }
    }
    
    public void SetQuantity()
    {
        // SetQuantityFontSize(_resourceAmount);
        quantity.text = Common.FormatCurrency(_resourceAmount);
    }
    
    public void AddQuantity(int amount)
    {
        _resourceAmount += amount;
        
        // SetQuantityFontSize(_resourceAmount);
        quantity.text = Common.FormatCurrency(_resourceAmount);
    }

    // public void SetQuantityFontSize(int amount)
    // {
    //     if (amount >= 6)
    //     {
    //         quantity.fontSizeMin = 20;
    //         quantity.fontSizeMax = 24; 
    //     }
    //     else
    //     {
    //         quantity.fontSizeMin = 32;
    //         quantity.fontSizeMax = 36;    
    //     }
    // }

    public void SetProductivity()
    {
        _productRateInHour = Common.GetTotalResourceProductivity(_resourceData.ResourceId);
        productivity.text = $"{Common.FormatMoney(_productRateInHour)}/h";
    }

    public IEnumerator IE_SetImage()
    {
        yield return StartCoroutine(Common.RenderResourceIcon(resourceData.ResourceId, image));
        image.color = new Color(image.color.r, image.color.g, image.color.b, 1.0f);
    }

}
