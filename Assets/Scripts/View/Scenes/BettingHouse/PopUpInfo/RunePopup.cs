using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RunePopup : MonoBehaviour
{
    private Vector3 POPUP_TF_OFFSET = new Vector3(5.4f, -0.5f, 5);
    private RectTransform _popUpInfoGearRTF;

    
    private void Awake()
    {
        _popUpInfoGearRTF = this.GetComponent<RectTransform>();
        Hide();
    }
    public void Hide()
    {
        _popUpInfoGearRTF.position = new Vector3(_popUpInfoGearRTF.position.x, _popUpInfoGearRTF.position.y, 0);
    }
    
    public void ShowInfo(
        RectTransform selectedItemRTF)
    {
        
        // StartCoroutine(Common.RenderGear(gearId, icon, (sprite) =>
        // {
        _popUpInfoGearRTF.position = selectedItemRTF.position + POPUP_TF_OFFSET;
        // }));
      
    }
}
