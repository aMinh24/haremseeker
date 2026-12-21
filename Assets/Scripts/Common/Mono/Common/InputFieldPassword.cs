using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public class InputFieldPassword : MonoBehaviour
{
    public InputField passwordField;
    
    public Button showPasswordBtn;
    public Image showPasswordImage;
    
    public Sprite showIcon;
    public Sprite hiddenIcon;

    public bool initShow = false;
    
    private bool _isShown = true;
    
    private void Awake()
    {
        _isShown = initShow;
        RenderInputComponent(_isShown);
    }

    public void ToggleShowPassword()
    {
        _isShown = !_isShown;
        print("isShown"+_isShown);
        RenderInputComponent(_isShown);
    }

    private void RenderInputComponent(bool isShown)
    {
        showPasswordImage.sprite = _isShown ? hiddenIcon : showIcon;
        passwordField.contentType = _isShown ? InputField.ContentType.Standard : InputField.ContentType.Password;

        passwordField.ForceLabelUpdate(); 
    }
}
