using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardDeskDetailDescText : MonoBehaviour
{
    public Image icon;
    public TextMeshProUGUI text;

    public void Render(string fxId, string content, bool hideBeforeDoneRendering = true, bool append = false)
    {
        if (fxId != null)
        {                
            if(hideBeforeDoneRendering) Common.setObjOpacity(icon.gameObject, 0f);

            StartCoroutine(Common.RenderStatusFxIcon(fxId, icon, (sprite) =>
            {
                if (hideBeforeDoneRendering) Common.setObjOpacity(icon.gameObject, 1f);
            }));
        }
        
        icon.gameObject.SetActive(fxId != null);
        if (append)
        {
            text.text += content;
        }
        else
        {
            text.text = content;
        }
    }
}
