using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

public class RecoverPasswordController : MonoBehaviour
{
    [Header("Loading")]
    public GameObject loader;
    [Header("OTP Form")]
    public FormController form1;
    public InputField inputEmail;
    public GameObject errorCaption1;
    [Header("Sign up Form")]
    public FormController form2;
    public InputField inputCurrentEmail;
    public InputField inputOtp;
    public InputField inputPassword;
    public InputField inputRepeatPassword;
    public GameObject errorCaption2;
    [Header("Input Boxes")]
    public Sprite inputIdleBox;
    public Sprite inputFocusedBox;
    public Sprite inputErrorBox;
    private bool isOtpSent = false;
    private void Awake()
    {
        inputCurrentEmail.readOnly = true;

        // Turn on form 1 on startup
        form1.gameObject.SetActive(true);
        form1.OnSubmit = onSendingOtp;
        form2.gameObject.SetActive(false);
        form2.OnSubmit = onSubmit;


        loader.SetActive(false);
    }
    private void Start()
    {
        StartCoroutine(form1.FocusField(0));
        if (form1.isActiveAndEnabled)
        {
            Tracker.Instance.TrackScreenEvent("Recover Password OTP");
        } 
    }

    
    private void Update()
    {
        // inputEmail.onValueChanged.AddListener(delegate {validateInput(inputEmail); });
        // inputPassword.onValueChanged.AddListener(delegate {validateInput(inputPassword); });


        if (form1.gameObject.active)
        {
            validateInput(inputEmail);
        }
        else
        {
            validateInput(inputPassword);
            validateInput(inputOtp);
            validateInput(inputRepeatPassword);
        }
    }

    public async void onSendingOtp()
    {
        var email = validateInput(inputEmail, (InputField input) =>
        {
            displayError(errorCaption1, "Please fill the required information.");
            changeInputBox(input, "error");
        });

        var validated = email != null;

        if (!validated)
        {
            return;
        }

        loader.SetActive(true);
        try
        {
            isOtpSent = await GQLController.Instance.SendRecoverPasswordOtp(email);

            Tracker.Instance.TrackActionEvent(EventName.sendOtp.ToString());
            
            // On OTP sent
            form1.gameObject.SetActive(false);
            form2.gameObject.SetActive(true);
            inputCurrentEmail.text = email;
            inputPassword.Select();
            
            Tracker.Instance.TrackScreenEvent("Recover Password");
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
            displayError(errorCaption1, e.Message);
            Logger.Exception(e);
        }
        finally
        {
            loader.SetActive(false);

        }

    }
    public async void onSubmit()
    {
        var email = validateInput(inputCurrentEmail, (InputField input) =>
        {
            displayError(errorCaption2, "Please fill the required information.");
            changeInputBox(input, "error");
        });
        var password = validateInput(inputPassword, (InputField input) =>
        {
            displayError(errorCaption2, "Please fill the required information.");
            changeInputBox(input, "error");
        });
        var rePassword = validateInput(inputRepeatPassword, (InputField input) =>
        {
            displayError(errorCaption2, "Please fill the required information.");
            changeInputBox(input, "error");
        }, value =>
        {
            if (value != password)
            {
                displayError(errorCaption2, "Passwords must match!");
                changeInputBox(inputRepeatPassword, "error");
                return false;
            }
            return true;
        });
        var otp = validateInput(inputOtp, (InputField input) =>
        {
            displayError(errorCaption2, "Please fill the required information.");
            changeInputBox(input, "error");
        });

        var validated = email != null && password != null && rePassword != null && otp != null;
        if (!validated)
        {
            return;
        }

        displayError(errorCaption2, "");
        Debug.Log(new JObject {
            {"email", email},
            {"password", password},
            {"otp", otp},
        }.ToString());

        loader.SetActive(true);
        try
        {
            var isPasswordRecovered = await GQLController.Instance.RecoverPassword(otp, email, password);
            if (isPasswordRecovered != null)
            {
                Tracker.Instance.TrackActionEvent(EventName.resetPassword.ToString());
            }
            onComplete();
        }
        catch (Exception e)
        {
            displayError(errorCaption2, e.Message);
        }
        finally
        {
            loader.SetActive(false);

        }

    }

    private void onComplete()
    {
        // Callback after logging in
        Debug.Log("Change password successfully!!!");
        Common.LoadScene(GameScenes.Login);
    }

    private void displayError(GameObject errorCaption, string message)
    {
        errorCaption.GetComponent<Text>().text = message;
    }

    private string validateInput(InputField input, Action<InputField> onEmptyValue = null, Func<string, bool> customValidation = null)
    {
        var value = input.text;
        if (string.IsNullOrEmpty(value))
        {
            if (onEmptyValue != null)
            {
                onEmptyValue(input);
                return null;
            }
        }

        if (customValidation != null && !customValidation(value))
        {
            return null;
        }

        changeInputBox(input, !input.isFocused ? "idle" : "focused");
        return value;
    }

    private void changeInputBox(InputField input, string status)
    {
        var currentBox = input.GetComponent<Image>().sprite;
        var hasError = currentBox == inputErrorBox;

        switch (status)
        {
            case "idle":
                if (currentBox != inputIdleBox && !hasError)
                {
                    input.GetComponent<Image>().sprite = inputIdleBox;
                }
                break;
            case "focused":
                if (currentBox != inputFocusedBox)
                {
                    input.GetComponent<Image>().sprite = inputFocusedBox;
                }
                break;
            case "error":
                if (currentBox != inputErrorBox)
                {
                    input.GetComponent<Image>().sprite = inputErrorBox;
                }
                break;
        }
    }

}
