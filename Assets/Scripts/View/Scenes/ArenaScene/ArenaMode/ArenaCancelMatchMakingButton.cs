using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ArenaCancelMatchMakingButton : MonoBehaviour
{
    [Header("Cancel Button")] 
    public Sprite cancelBtnActive;
    public Sprite cancelBtnDisabled;
    
    // Start is called before the first frame update
    private void Start()
    {
        RenderButtonStyle(false);
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    public void RenderButtonStyle(bool isActive)
    {
        if (isActive)
        {
            gameObject.GetComponent<Button>().interactable = true;
            gameObject.GetComponent<Image>().sprite = cancelBtnActive;
        }
        else
        {
            gameObject.GetComponent<Button>().interactable = false;
            gameObject.GetComponent<Image>().sprite = cancelBtnDisabled;
        }
    }
}
