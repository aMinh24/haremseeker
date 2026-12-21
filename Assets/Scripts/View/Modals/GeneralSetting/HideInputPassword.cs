using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HideInputPassword : MonoBehaviour
{
    public TMP_InputField TMP_Input;
    public InputField Default_Input;
    public Image imgEye;
    public Sprite spriteOpen;
    public Sprite spriteClose;
    private bool isPasswordVisible = false;
    

    public void TogglePasswordVisibility()
    {
        
        if (TMP_Input != null)
        {
            Debug.Log("Toggle Eye Password TMP_Input");
            isPasswordVisible = !isPasswordVisible;

            if (isPasswordVisible)
            {
                TMP_Input.contentType = TMP_InputField.ContentType.Standard;
                imgEye.sprite = spriteOpen;
            }
            else
            {
                TMP_Input.contentType = TMP_InputField.ContentType.Password;
                imgEye.sprite = spriteClose;
            }

            TMP_Input.ForceLabelUpdate();
            return;
        }
        else if (Default_Input != null)
        {
            Debug.Log("Toggle Eye Password default Input");
            isPasswordVisible = !isPasswordVisible;

            if (isPasswordVisible)
            {
                Default_Input.contentType = InputField.ContentType.Standard;
                imgEye.sprite = spriteOpen;
            }
            else
            {
                Default_Input.contentType = InputField.ContentType.Password;
                imgEye.sprite = spriteClose;
            }

            Default_Input.ForceLabelUpdate();
            return;
        }
        else
        {
            Debug.LogError("TMP_Input and Default_Input are both null!");
        }
    }
}
