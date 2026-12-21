using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class PopUpBuildingInfo : MonoBehaviour
{
    public GameObject buildingInfo;
    public TextMeshProUGUI title;
    public TextMeshProUGUI content;
    
    public void CloseAction()
    {
        buildingInfo.SetActive(false);
    }
}
