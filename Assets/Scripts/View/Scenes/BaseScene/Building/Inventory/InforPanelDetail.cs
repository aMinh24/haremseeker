using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class InforPanelDetail : MonoBehaviour
{
    public Image imgRS;
    public TextMeshProUGUI textNameRS;
    public TextMeshProUGUI textQuantity;
    [SerializeField] private Sprite defaultImg;

    public TabControllerFlexible tabctrllr;
    
    public void setImg(Sprite img)
    {
        this.imgRS.sprite = img;
    }
    public void setName(string name)
    {
        this.textNameRS.text = name;
    }
    public void setQuantity(string quantity)
    {
        this.textQuantity.text = quantity;
    }
    public void ResetPanel()
    {
        imgRS.sprite = defaultImg;
        textNameRS.text = "";
        textQuantity.text = "";
    }
}
