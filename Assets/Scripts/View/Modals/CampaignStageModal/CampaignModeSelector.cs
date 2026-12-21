using UnityEngine;
using UnityEngine.UI;

public class CampaignModeSelector : MonoBehaviour {
    [Header("Checkbox")]
    public Image checkBox;
    public Sprite iconCheck;
    public Sprite iconUncheck;
    
    [Header("Other")]
    public Button btnComponent;
    // public Sprite defaultFrame;
    // public Sprite selectedFrame;
    private void Awake() {
        btnComponent = GetComponent<Button>();
        
    }

    [HideInInspector]
    private bool _isSelected = false;
    public bool isSelected {
        get => _isSelected;
        set {
            _isSelected = value;
            SetSelected();
        }
    }
    public void SetSelected()
    {
        var btnImage = btnComponent.GetComponent<Image>();
        var btnBehavior = btnComponent.GetComponent<CampaignModeButtonBehavior>();
        // checkBox.sprite = _isSelected ? iconCheck : iconUncheck;
        
        // Change frame
        switch (_isSelected)
        {
            case false:
                btnBehavior.RenderStateUI(CampaignModeButtonState.Idle);
                break;
            case true:
                btnBehavior.RenderStateUI(CampaignModeButtonState.Selected);
                break;
        }
    }

    public void SetPlayed()
    {
        
    }
}