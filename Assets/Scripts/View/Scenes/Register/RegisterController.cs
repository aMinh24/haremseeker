using System;
using System.Collections.Generic;
using EditorCools;
using Game;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RegisterController : MonoBehaviour
{
    [Button]
    private async void TestAction()
    {
        
    }

    [Header("Loading")]
    public GameObject loader;
    [Header("OTP Form")]
    public FormController form1;

    public ScrollRect scrollView;
        
    
    public InputField inputEmail;
    public GameObject errorCaption1;
    [Header("Sign up Form")]
    public FormController form2;
    public InputField inputCurrentEmail;
    public InputField inputOtp;
    public InputField inputPassword;
    public InputField inputRepeatPassword;
    public InputField inputName;
    public GameObject errorCaption2;
    [Header("Input Boxes")]
    public Sprite inputIdleBox;
    public Sprite inputFocusedBox;
    public Sprite inputErrorBox;
    private bool isOtpSent = false;
    private bool isAcceptTerms = false;
    
    [Header("Other")]
    private bool shouldRememberUser;

    private bool isLinkAccount = false;
    public TMP_Text textHeader;
    public Button BtnSignIn;
    
    private void Awake()
    {
        inputCurrentEmail.readOnly = true;

        // Turn on form 1 on startup
        form1.gameObject.SetActive(true);

        scrollView.vertical = false;
        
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
            Tracker.Instance.TrackScreenEvent("Register OTP");
        } 
        
        shouldRememberUser = GameSettingsController.Instance.gameSettings.autoLogin;
        if (Common.LoadSceneData?.initSceneData?.NameInit == "LinkMail")
        {
            BtnSignIn.onClick.RemoveAllListeners();
            BtnSignIn.onClick.AddListener(LinkMail);
            textHeader.text="Link Account";
            isLinkAccount = true;
        }
        else
        {
            BtnSignIn.onClick.AddListener(onSubmit);
        }
    }

    private async void LinkMail()
    {
        Debug.Log("LINK MAIL DOING");
      //  var isLoggedIn = await GQLController.Instance.SignUp(otp, email, name, password);
       var email = validateInput(inputCurrentEmail, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        
        var password = validateInput(inputPassword, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        var rePassword = validateInput(inputRepeatPassword, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        }, value =>
        {
            if (value != password)
            {
                displayError(errorCaption2, LanguageKeys.RegisterErrorPasswordNotMatch.Text());
                changeInputBox(inputRepeatPassword, "error");
                return false;
            }
            return true;
        });
        var name = validateInput(inputName, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        
        try {
            if(name is not null) Common.isValidUsername(name);
        } catch(Exception e) {
            displayError(errorCaption2, e.Message);
            changeInputBox(inputName, "error");
            return;
        }
        
        
        var otp = validateInput(inputOtp, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });

        var validated = email != null && password != null  && rePassword != null && name != null && otp != null;
        if (!validated)
        {
            return;
        }

        if (!isAcceptTerms)
        {
            displayError(errorCaption2, LanguageKeys.RegisterErrorTermsOfServiceNotAccepted.Text() );
            return;
        }

        displayError(errorCaption2, "");
        Debug.Log(new JObject {
            {"email", email},
            {"password", password},
            {"otp", otp},
            {"name", name},
        }.ToString());

        loader.SetActive(true);
        try
        {
            var isLoggedIn = await GQLController.Instance.LinkToEmail(Common.gameConfig.Session, email, password,otp,name);
            await GQLController.Instance.LoadGame();
            // if (isLoggedIn != null)
            // {
            //     Tracker.Instance.TrackActionEvent(EventName.newRegister.ToString());
            // }
            onLoggedIn();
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
            validateInput(inputRepeatPassword);
            validateInput(inputOtp);
            validateInput(inputName);
        }
    }

    public async void onSendingOtp()
    {
        var email = validateInput(inputEmail, (InputField input) =>
        {
            displayError(errorCaption1, LanguageKeys.ErrorFillRequireField.Text() );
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
            isOtpSent =  await GQLController.Instance.SendRegisterOtp(email,isLinkAccount);

            Tracker.Instance.TrackActionEvent(EventName.sendOtp.ToString());
            
            // On OTP sent
            form1.gameObject.SetActive(false);

            scrollView.vertical = true;
            
            form2.gameObject.SetActive(true);
            inputCurrentEmail.text = email;
            inputPassword.Select();
            
            Tracker.Instance.TrackScreenEvent("Register");
            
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
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        
        var password = validateInput(inputPassword, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        var rePassword = validateInput(inputRepeatPassword, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        }, value =>
        {
            if (value != password)
            {
                displayError(errorCaption2, LanguageKeys.RegisterErrorPasswordNotMatch.Text());
                changeInputBox(inputRepeatPassword, "error");
                return false;
            }
            return true;
        });
        var name = validateInput(inputName, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        
        try {
            if(name is not null) Common.isValidUsername(name);
        } catch(Exception e) {
            displayError(errorCaption2, e.Message);
            changeInputBox(inputName, "error");
            return;
        }
        
        
        var otp = validateInput(inputOtp, (InputField input) =>
        {
            displayError(errorCaption2, LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });

        var validated = email != null && password != null  && rePassword != null && name != null && otp != null;
        if (!validated)
        {
            return;
        }

        if (!isAcceptTerms)
        {
            displayError(errorCaption2, LanguageKeys.RegisterErrorTermsOfServiceNotAccepted.Text() );
            return;
        }

        displayError(errorCaption2, "");
        Debug.Log(new JObject {
            {"email", email},
            {"password", password},
            {"otp", otp},
            {"name", name},
        }.ToString());

        loader.SetActive(true);
        try
        {
            var isLoggedIn = await GQLController.Instance.SignUp(otp, email, name, password);
            await GQLController.Instance.LoadGame();
            // if (isLoggedIn != null)
            // {
            //     Tracker.Instance.TrackActionEvent(EventName.newRegister.ToString());
            // }
            onLoggedIn();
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

    private void onLoggedIn()
    {
        // Callback after logging in
        Logger.Info("onLoggedIn", "Logged in successfully!");

        if(Common.gameConfig.getGuideView(1)) Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, showLoading:false);
        else
        {
            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.Tutorial
                }
            }, forceClearPersistentAddressable: true, showLoading:false);
        }
    }

    public void onAcceptTerm(bool value)
    {
        isAcceptTerms = value;
    }

    private void displayError(GameObject errorCaption, string message)
    {
        errorCaption.GetComponent<Text>().text = message;
    }

    // private string validateInput(InputField input, Action<InputField> onEmptyValue = null)
    // {
    //     var value = input.text;
    //     if (string.IsNullOrEmpty(value))
    //     {
    //         if (onEmptyValue != null)
    //         {
    //             onEmptyValue(input);
    //             return null;
    //         }
    //     }
    //
    //     changeInputBox(input, !input.isFocused ? "idle" : "focused");
    //
    //     return value;
    // }
    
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

    public void onNavigate(string sceneName)
    {
        try
        {
            var scene = (GameScenes)Enum.Parse(typeof(GameScenes), sceneName);
            Debug.Log("Navigating to scene: " + scene);
            Common.LoadScene(scene);
        }
        catch (Exception e)
        {
            Debug.LogError("Scene not found!");
            Logger.Exception(e);
        }
    }
    
    
}
