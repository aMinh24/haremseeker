using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileSummaryItem : MonoBehaviour
{

    public Image image;

    public TextMeshProUGUI title;

    public TextMeshProUGUI number;

    public void SetData(Sprite sprite, string name, int value,bool forceRenderTitle=true)
    {
        if (sprite != null)
        {
            image.sprite = sprite;
            image.SetNativeSize();
        }
        
       if(forceRenderTitle)  title.text = name;  //NOT HARD CODE//
        number.text = value.ToString();

        LayoutRebuilder.ForceRebuildLayoutImmediate(title.transform.parent.GetComponent<RectTransform>());
    }
}
