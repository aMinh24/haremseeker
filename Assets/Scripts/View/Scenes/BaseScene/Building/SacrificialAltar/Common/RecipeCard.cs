using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using System;
using System.Threading.Tasks;
using HaremSeeker.Contracts;

public class RecipeCard : MonoBehaviour {
    public Image product;
    public TextMeshProUGUI productName;
    public TextMeshProUGUI time;
    public Sprite itemNoneSprite;
    public Sprite itemFireSprite;
    public Sprite itemWaterSprite;
    public Sprite itemEarthSprite;
    public Sprite itemAirSprite;
    public RecipeRequiredResource requiredResourceTemplate;
    public List<RecipeRequiredResource> requiredResources = new List<RecipeRequiredResource>();
    public Transform requiredResourceParent;
    public Action OnSelect = null;
    [Header("Frame")]
    public Image frame;
    public Sprite defaultFrame;
    public Sprite selectedFrame;
    public bool IsSelecting {
        set {
            frame.sprite = value ? selectedFrame : defaultFrame;
        }
    }
    // >>>>>>
    public BuildingProduct ProductRecipe;

    public List<RecipeRequiredResource> requiredResourceList;
    
    public void Render(
        ElementType type, 
        string name, 
        int productionTimeInSec, 
        Dictionary<string, int> quantityByResourceId,
        BuildingProduct productRecipe,
        RpcResource buildingData
    ) {
        ProductRecipe = productRecipe;
        switch (type) {
            case ElementType.None:
                product.sprite = itemNoneSprite; break;
            case ElementType.Fire:
                product.sprite = itemFireSprite; break;
            case ElementType.Water:
                product.sprite = itemWaterSprite; break;
            case ElementType.Earth:
                product.sprite = itemEarthSprite; break;
            case ElementType.Wind: 
                product.sprite = itemAirSprite; break;
        }
        
        productName.text = name;
        
        EstimateProductionTime(
            buildingData.Id,
            productRecipe.id,
            buildingData.Units,
            (productionTime) =>
            {
                time.text = Common.secondTo_h_pString(productionTime);
            }
        );


        if (quantityByResourceId.Count > 2)
        {
            requiredResourceParent.localScale = new Vector3(0.75f,0.75f,0.75f);
        }
        else
        {
            requiredResourceParent.localScale = Vector3.one;
        }
        
        foreach (KeyValuePair<string, int> item in quantityByResourceId)
        {
            var existed = requiredResourceList.Find(resourceCard => resourceCard.resourceId == item.Key);
            if (existed != null)
            {
                if (existed.icon.sprite.name != item.Key)
                {
                    existed.Render(item.Key, item.Value);
                } 
                
                continue;
            }
            
            var requiredResource = Instantiate(requiredResourceTemplate, requiredResourceParent);
        
            requiredResource.gameObject.SetActive(true);
            requiredResource.Render(item.Key, item.Value);
            
            requiredResourceList.Add(requiredResource);
        }
        
        LayoutRebuilder.ForceRebuildLayoutImmediate(requiredResourceParent.GetComponent<RectTransform>());
    }
    
    private async void EstimateProductionTime(
        string userResourceId, 
        string property, 
        IEnumerable<string> units,
        Action<int> Cb
    )
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.EstimateStat(
                Common.gameConfig.Session,
                userResourceId,
                property,
                units
            );

            if (rs != null)
            {
                var endTime = DateTime.Parse(rs.EndTime);
                var startTime = DateTime.Parse(rs.StartTime);
        
                Cb?.Invoke((int)endTime.Subtract(startTime).TotalSeconds);
            }
        }
        catch(Exception e)
        {
            Logger.Exception(e);
        }
    }
    
    public void Select() {
        OnSelect?.Invoke();
    }
}