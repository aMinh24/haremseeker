using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MaterialBlock : MonoBehaviour
{
    [Header("UI")]
    public GameObject imageWrapper;
    public Image image;

    public GameObject unitAvatarWrapper;
    public Image unitImage;
    public Image unitMask;

    public TextMeshProUGUI requirement;

    [Header("Data")]
    private ProductInputResource _materialData;

    public ProductInputResource materialData
    {
        get { return _materialData; }
        set
        {
            _materialData = value;
            Init();
        }
    }

    public int _materialQuantity;

    public int materialQuantity
    {
        get { return _materialQuantity; }
        set
        {
            _materialQuantity = value;
            SetQuantity(value);
        }
    }

    public int currentResourceAmount;

    public bool isSufficient = false;

    public void Init()
    {
        if (!gameObject.activeSelf) return;

        SetImage();
    }

    // public void Start()
    // {
    //     if (_materialData != null)
    //     {
    //         Init();
    //     }
    // }

    public void SetQuantity(int quantity)
    {
        var requiredQuantity = quantity > 0 ? _materialData.quantity * quantity : _materialData.quantity;

        isSufficient = currentResourceAmount >= requiredQuantity;
        requirement.text = 
            $"{Common.FormatTextQuantity(Common.FormatCurrency(currentResourceAmount),currentResourceAmount >= requiredQuantity) }/<color=#F9DDA6>{Common.FormatCurrency(requiredQuantity)}</color>";
    }

    public void SetImage()
    {
        if (materialData.id.Contains("U-"))
        {
            imageWrapper.SetActive(false);
            unitAvatarWrapper.SetActive(true);
            
            Common.setObjOpacity(unitImage.gameObject, 0f);
            Common.setObjOpacity(unitMask.gameObject, 0f);

            StartCoroutine(Common.RenderUnitAvatar(_materialData.id, unitImage, (sprite) =>
            {
                Common.setObjOpacity(unitImage.gameObject, 1f);
                Common.setObjOpacity(unitMask.gameObject, 1f);

            }));
        }
        else
        {
            imageWrapper.SetActive(true);
            unitAvatarWrapper.SetActive(false);
            
            Common.setObjOpacity(image.gameObject, 0f);

            StartCoroutine(Common.RenderResourceIcon(_materialData.id, image, (sprite) =>
            {
                Common.setObjOpacity(image.gameObject, 1f);
            }));
        }
    }

    public void RevalidateImage()
    {
        if (materialData == null) return;
        
        if (materialData.id.Contains("U-"))
        {
            if (unitImage.color.a != 0) return;
        }
        else
        {
            if (image.color.a != 0) return;
        }

        SetImage();
    }
}
