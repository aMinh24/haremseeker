using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
public class RecipeRequiredResource : MonoBehaviour {
    public Image icon;
    public TextMeshProUGUI quantity;
    public string resourceId;
    
    public void Render(string resourceId, int quantity)
    {
        this.resourceId = resourceId;
        
        StartCoroutine(Common.RenderResourceIcon(resourceId, icon));
        this.quantity.text = Common.FormatMoney(quantity);
    }
}