using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeResourceItem : MonoBehaviour {

    #region Variables
    private Image _resourceImg;
    private TextMeshProUGUI _resourceText;
    private int _currentAmount = 0;
    private int _requiredAmount = 0;
    public bool hasEnoughResource {
        get {
            return _currentAmount >= _requiredAmount;
        }
    }
        
    #endregion

    #region Methods
        
    #endregion
    private void Awake() {
        _resourceImg = GetComponentInChildren<Image>();
        _resourceText = GetComponentInChildren<TextMeshProUGUI>();
    }
    public void SetResourceAmount(int currentAmount, int requiredAmount) {
        _currentAmount = currentAmount;
        _requiredAmount = requiredAmount;

        string color = "white";
        if (!hasEnoughResource) {
            color = "red";
        }
        _resourceText.text = 
            $"{Common.FormatTextQuantity(Common.FormatCurrency(currentAmount),currentAmount >= requiredAmount) }/<color=#F9DDA6>{Common.FormatCurrency(requiredAmount)}</color>";
    }
}