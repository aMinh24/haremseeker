using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArenaTabItemController : MonoBehaviour
{
    public event Action<ArenaTabItemController> OnSelected = null;
    
    public TextMeshProUGUI label;
    
    public Sprite bgDefault;
    public Sprite bgActive;
    
    public void Render(bool isSelected)
    {
        if (isSelected)
        {
            gameObject.GetComponent<Image>().sprite = bgActive;
            // label.
            // label.colorGradientPreset = new TMP_ColorGradient(
            //     new Color32(254, 234 ,179 , 255),
            //     new Color32(254, 234 ,179 , 255),
            //     new Color32(233,150,  52,255 ),
            //     new Color32(233,150,  52,255 )
            // );  

            label.colorGradient = new VertexGradient(
                // new Color32(254, 234 ,179 , 255),
                new Color32(242, 211 ,132 , 255),
                new Color32(242, 211 ,132 , 255),
                new Color32(186,136,  66,255 ),
                new Color32(186,136,  66,255 )
                // new Color32(233,150,  52,255 ) - OLD
            );

        }
        else
        {
            gameObject.GetComponent<Image>().sprite = bgDefault;
            // label.colorGradient = new VertexGradient();
            label.color = new Color32(241,219,169,255);
            
            label.colorGradient = new VertexGradient(
                new Color32(255, 255 ,255 , 255),
                new Color32(255, 255 ,255 , 255),
                new Color32(255, 255 ,255 , 255),
                new Color32(255, 255 ,255 , 255)
            );
        }
    }

    public void onSelect()
    {
        OnSelected?.Invoke(this);
    }
    
    
}
