using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum CampaignModeButtonState
{
    Idle,
    Hover,
    Selected,
}

public class CampaignModeButtonBehavior : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Button buttonObj;
    public Image checkBoxImg;
    private CampaignModeButtonState _state;

    public Material disableGrayScale;
    public Material enableGrayScale;

    // Start is called before the first frame update
    private void Start()
    {
    }
    
    private void SetState(CampaignModeButtonState state)
    {
        _state = state;
        RenderStateUI(state);
    }

    public void RenderStateUI(CampaignModeButtonState state)
    {
        var btnImage = buttonObj.GetComponent<Image>();
        
        // Change frame
        switch (state)
        {
            case CampaignModeButtonState.Idle:
                // checkBoxImg.material.SetColor("_TintColor", new Color(1,1,1,0.5f) );
                // checkBoxImg.material.SetColor("_Color", new Color(1,1,1,0.5f) );
                // checkBoxImg.material.color = new Color(1, 1, 1, 0.5f);

                btnImage.material = disableGrayScale;
                btnImage.material.SetFloat("GrayscaleAmount", 0.8f);
                btnImage.material.SetFloat("GrayscaleBrightness", 1f);

                checkBoxImg.material = disableGrayScale;
                checkBoxImg.material.SetFloat("GrayscaleAmount", 0.8f);
                checkBoxImg.material.SetFloat("GrayscaleBrightness", 1f);
                
                break;
            case CampaignModeButtonState.Hover:
            case CampaignModeButtonState.Selected:
                btnImage.material = enableGrayScale;
                checkBoxImg.material = enableGrayScale;

                // checkBoxImg.material.SetColor("_TintColor", new Color(1,1,1,1f) );
                // checkBoxImg.material.SetColor("_Color", new Color(1,1,1,1) );
                // checkBoxImg.material.color = new Color(1, 1, 1, 1);

                
                break;
        }
        
        
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        MouseMgr.Instance.setCursor(MouseCursorType.Hand);
        SetState(CampaignModeButtonState.Hover);

    }
    public void OnPointerExit(PointerEventData eventData)
    {
        var campaignModeSelector = gameObject.GetComponent<CampaignModeSelector>();

        MouseMgr.Instance.setCursor(MouseCursorType.Arrow);
        
        if (campaignModeSelector.isSelected)
        {
            SetState(CampaignModeButtonState.Selected);
            return;
        }
        SetState(CampaignModeButtonState.Idle);
    }
    
    public void OnPointerClick(PointerEventData eventData)
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        var campaignModeSelector = gameObject.GetComponent<CampaignModeSelector>();
        // if (!campaignModeSelector.isSelected)
        // {
        //     if (gameObject == null)
        //     {
        //         SetState(CampaignModeButtonState.Selected);
        //     }
        //
        //     return;
        // }
    }
}
