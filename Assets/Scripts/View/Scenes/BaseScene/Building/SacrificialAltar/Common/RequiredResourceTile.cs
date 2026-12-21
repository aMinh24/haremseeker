using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class RequiredResourceTile : MonoBehaviour {
    public Image icon;
    public TextMeshProUGUI quantity;
    public void Render(string resourceId, int requiredQuantity, int currentQuantity) {
        if(gameObject.activeSelf) StartCoroutine(Common.RenderResourceIcon(resourceId, icon));
        quantity.text = 
            $"{Common.FormatTextQuantity(Common.FormatCurrency(currentQuantity),currentQuantity >= requiredQuantity) }/<color=#F9DDA6>{Common.FormatCurrency(requiredQuantity)}</color>";
    }
} 