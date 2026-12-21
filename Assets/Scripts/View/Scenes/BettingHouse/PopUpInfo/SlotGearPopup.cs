using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class SlotGearPopup : MonoBehaviour
{
    [Header("Icon")]
    public Image icon;
    public Image wrapperBg;
    public List<Sprite> gearFrameList = new List<Sprite>() { };
            
    [Header("Detail")]
    public TextMeshProUGUI name;
    public TextMeshProUGUI type;
    public TextMeshProUGUI valueMainStat;
    public TextMeshProUGUI valueLevel;
    private Vector3 POPUP_TF_OFFSET = new Vector3(0.4f, 0.9f, 5);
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
            string gearId,
            RectTransform selectedItemRTF)
    {
        
        StartCoroutine(Common.RenderGear(gearId, icon, (sprite) =>
        {
            _popUpInfoGearRTF.position = selectedItemRTF.position + POPUP_TF_OFFSET;
        }));
      
    }
   
}
