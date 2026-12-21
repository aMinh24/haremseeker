using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

public class SampleSceneResourceAnim : MonoBehaviour
{
    public Transform rsTooltipPlace;
    public GameObject RsTooltipPrefab;
    
    public int rsQuantity = 100;
    public Button claimBtn;
    public Button resetBtn;

    public Transform DropzoneTrans;
    private GameObject _resourceTT;
    
    private void Start()
    {
        _resourceTT = createResourceTooltip();
        SetButton();
        
        resetBtn.onClick.AddListener(
            () =>
            {
                Destroy(_resourceTT);
                RemoveButtonEvent();
                
                _resourceTT = createResourceTooltip();
                SetButton();
            });
    }

    private GameObject createResourceTooltip()
    {
        var rsTooltip = Instantiate(RsTooltipPrefab, rsTooltipPlace);
        
        var controller = rsTooltip.GetComponent<ResourceTooltip>();
        rsTooltip.GetComponent<RectTransform>().localPosition =  new Vector3(-10,8,0);
        
        rsTooltip.GetComponent<RectTransform>().localScale = new Vector3(0.0075f,0.0075f,0.0075f);
        var rsDict = new Dictionary<string, int>()
        {
            { "R-03", rsQuantity }
        };
        controller.resourceDict = rsDict;

        // controller.targetTrans = DropzoneTrans;
        
         return rsTooltip;
    }

    private void SetButton()
    {
        claimBtn.onClick.AddListener(OnButtonClaim);
    }

    private void RemoveButtonEvent()
    {
        claimBtn.onClick.RemoveListener(OnButtonClaim);
    }

    public void OnButtonClaim()
    {
        // var controller = _resourceTT.GetComponent<ResourceTooltip>();
        // controller.AfterClaimSuccess();
    }
}
