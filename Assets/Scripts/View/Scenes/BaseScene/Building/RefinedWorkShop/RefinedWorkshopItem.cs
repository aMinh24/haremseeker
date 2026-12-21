using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class RefinedWorkshopItem : MonoBehaviour
{
    public TextMeshProUGUI productName;
    public TextMeshProUGUI productTimer;
    public TextMeshProUGUI productQuantity1;
    public TextMeshProUGUI productQuantity2;
    
    public Image imgMainProduct;
    public Image imgSubProduct1;
    public Image imgSubProduct2;

    public List<ResourceDB> resources;
    public BuildingProduct buildingProductItem;

    //public BuildingProperty buildingProperty;
    [Header("Frame")]
    public Image frame;
    public Sprite defaultFrame;
    public Sprite selectedFrame;
    public bool IsSelecting {
        set {
            frame.sprite = value ? selectedFrame : defaultFrame;
        }
    }

    public int slot;
    
    public void Awake()
    {
          resources = Common.buildingInfoData.resources.ToList();
    }

    // public void setData(BuildingProduct buildingProduct)
    // {
    //     
    //     if (buildingProduct != null)
    //     {
    //         buildingProductItem = buildingProduct;
    //     }
    //     
    //    
    //     var mainResource = resources.Find(resource => resource.id == buildingProductItem.id);
    //     
    //     productName.text = mainResource.name;
    //     StartCoroutine(Common.RenderResourceIcon(buildingProductItem.id, imgMainProduct));
    //     
    //     productTimer.text = convertTime(buildingProductItem.productionTime);
    //     
    //     // StartCoroutine(Common.RenderResourceIcon(buildingProductItem.resources[0].id, imgSubProduct1));
    //     // productQuantity1.text = buildingProductItem.resources[0].quantity.ToString();
    //     
    //     // StartCoroutine(Common.RenderResourceIcon(buildingProductItem.resources[1].id, imgSubProduct2));
    //     // productQuantity2.text = buildingProductItem.resources[1].quantity.ToString();
    // }
    
    public void setData(BuildingProduct buildingProduct)
    {
        if (buildingProduct != null)
        {
            buildingProductItem = buildingProduct;
        }
        
        StartCoroutine(Common.RenderResourceIcon(buildingProductItem.id, imgMainProduct));
        
        productName.text = buildingProductItem.name;
        
        productTimer.text = Common.secondTo_h_pString(buildingProductItem.productionTime);
        
        StartCoroutine(Common.RenderResourceIcon(buildingProductItem.resources[0].id, imgSubProduct1));
        productQuantity1.text = buildingProductItem.resources[0].quantity.ToString();
        
        StartCoroutine(Common.RenderResourceIcon(buildingProductItem.resources[1].id, imgSubProduct2));
        productQuantity2.text = buildingProductItem.resources[1].quantity.ToString();
    }
}
