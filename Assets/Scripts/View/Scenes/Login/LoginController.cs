using System;
using System.Collections;
using DG.Tweening;
using Game;
using NaughtyAttributes;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

public class LoginController : MonoBehaviour
{
    [Button]
    private void StartProductServer()
    {
        ServerController.Instance.StartProductServer();
    }
    [Button]
    private void LoginPro()
    {
        ServerController.Instance.StartProductServer();
        inputEmail.text = "uwu";
        inputPassword.text = "00000000";
        onSubmit();
    }
    [Button]
    private void QuickLoginUser01()
    {
        inputEmail.text = "vohiy92523@fectode.com";
        inputPassword.text = "12345678";
        onSubmit();
    }
    [Button]
    private void QuickLoginDev2()
    {
        inputEmail.text = "dev2";
        inputPassword.text = "00000000";
        onSubmit();
    }
    [Button]
    private void QuickLoginUser02()
    {
        inputEmail.text = "cekaret742@mitigado.com";
        inputPassword.text = "12345678";
        onSubmit();
    }
    [Button]
    private void QuickLoginTuboHappy()
    {
        inputEmail.text = "tubohappy@gmail.com";
        inputPassword.text = "12345678";
        onSubmit();
    }
    [Button]
    private void QuickLoginPopeveryday()
    {
        inputEmail.text = "popeveryday@gmail.com";
        inputPassword.text = "12345678";
        onSubmit();
    }
    
    [Button]
    private void QuickLoginThiPhu()
    {
        inputEmail.text = "victorthi10121314@gmail.com";
        inputPassword.text = "00000000";
        onSubmit();
    }
    
    [Button]
    private void QuickLoginTheeFoo()
    {
        inputEmail.text = "thiphu.image@gmail.com";
        inputPassword.text = "00000000";
        onSubmit();
    }
    
    [Button]
    private void QuickLoginRici()
    {
        inputEmail.text = "riciwe6592@farebus.com";
        inputPassword.text = "00000000";
        onSubmit();
    }
    
    [Button]
    private void QuickLoginRune101()
    {
        inputEmail.text = "rune00101@gmail.com";
        inputPassword.text = "Dp1410214!@#";
        onSubmit();
    }
    
    [Button]
    private void QuickLoginDuyPham()
    {
        inputEmail.text = "phamduy88";
        inputPassword.text = "Dp1410214!@#";
        onSubmit();
    }
    

    [Header("Form UI")]
    public FormController form;
    public InputField inputEmail;
    public InputField inputPassword;
    public Sprite inputIdleBox;
    public Sprite inputFocusedBox;
    public Sprite inputErrorBox;
    public Toggle checkbox;
    [Header("Error")]
    public GameObject errorCaption;
    [Header("Other UI")]
    public GameObject loader;

    [Header("Other")]
    public bool usePrevSession = false;
    private bool shouldRememberUser;
    public int inputSelected = 0;
    public GameObject prefabSelectLang;
    [SerializeField]
    private LocalizedStringTable _localizedStringTable;
    private StringTable _currentStringTable;

    [Header("Toggle Login")] 
    private bool _toggleFormMail=true;
    [SerializeField] private CanvasGroup canvasGr_Mail;
    [SerializeField] private CanvasGroup canvasGr_Select;
    private void Awake()
    {
        loader.SetActive(false);
        form.OnSubmit = onSubmit;
    }
    private async void Start()
    {
        MouseMgr.Instance.setVisible(true);
        // loader.SetActive(true);
        // await GQLController.Instance.InitAuth();
        // if (GQLController.Instance.isUserDataLoaded) {
        //     OnLoggedIn();
        //     return;
        // }
        // loader.SetActive(false);
        StartCoroutine(form.FocusField(0));
        checkbox.isOn = GameSettingsController.Instance.gameSettings.autoLogin;
        shouldRememberUser = GameSettingsController.Instance.gameSettings.autoLogin;
        
        
        if(Common.LoadSceneData is not null 
           && Common.LoadSceneData.initLoginData is not null)
        {
            if (Common.LoadSceneData.initLoginData.tokenExpired)
            {
                ModalController.Instance.ShowAlert(title: LanguageKeys.LoginDialogErrorSessionExpiredTitle.Text(), 
                    message: LanguageKeys.LoginDialogErrorSessionExpiredMsg.Text() );    
            }else if (Common.LoadSceneData.initLoginData.duplicateSession)
            {
                try{
                Common.gameConfig.Arena.CurrentCustomMatch = null;
                Common.gameConfig.Arena.CurrentCustomMatch.Host = null;
                Common.gameConfig.Arena.CurrentCustomMatch.Joiner = null;
                }catch(NullReferenceException){
                    
                }
                ModalController.Instance.ShowAlert(title: LanguageKeys.LoginDialogErrorDuplicateLoginSessionTitle.Text(),
                    message: LanguageKeys.LoginDialogErrorDuplicateLoginSessionMsg.Text() );
            }
        }
    }
    private void Update()
    {
        validateInput(inputEmail);
        validateInput(inputPassword);
    }
    public void onRemember(bool value)
    {
        shouldRememberUser = value;
        GameSettingsController.Instance.gameSettings.autoLogin = value;
        GameSettingsController.Instance.SaveToLocal();
    }
    public async void onSubmit()
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        var emailOrUsername = validateInput(inputEmail, (InputField input) =>
        {
            displayError( LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        var password = validateInput(inputPassword, (InputField input) =>
        {
            displayError( LanguageKeys.ErrorFillRequireField.Text() );
            changeInputBox(input, "error");
        });
        var validated = emailOrUsername != null && password != null;

        if (!validated)
        {
            return;
        }

        if (!(await Common.CheckInternetConnectionAsync()))
        {
            displayError( LanguageKeys.ErrorNoInternet.Text());
            return;
        }

        displayError("");
        Debug.Log(new JObject {
                        {"emailOrUsername", emailOrUsername},
                        {"password", password}
                }.ToString());

        loader.SetActive(true);
        try
        {
            var loginData = await GQLController.Instance.Login(emailOrUsername, password, shouldRememberUser);
            await GQLController.Instance.LoadGame();
            OnLoggedIn();
        }
        catch (Exception e)
        {
            if (e.Message=="CheckDeleteAccount deleted.")
            {
                ModalController.Instance.ShowConfirm( LanguageKeys.ConfirmRestoreAccount.Text(),
                    LanguageKeys.RestoreAccountContent.Text(),
                    onOk: async () =>
                    {
                        try
                        {
                            //RESTORE ACCOUNT
                            var loginData = await GQLController.Instance.Login(emailOrUsername, password, shouldRememberUser,restoreAccount:true);
                            await GQLController.Instance.LoadGame();
                            OnLoggedIn();
                        }
                        catch (Exception exception)
                        {
                            throw e;
                        }
                    },
                    onCancel: () =>
                    {
                        loader.SetActive(false);
                    }
                    ,shouldCloseAfterOk: true,
                    shouldAnimate:false
                );
                return;
            }
            displayError( LanguageKeys.LoginErrorLoginFail.Text() );
            Logger.Exception(e);
            loader.SetActive(false);
        }
    }


    public void OnLoggedIn()
    {
        Debug.Log("Logged in successfully!");
        if(Common.gameConfig.getGuideView(1)) Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, showLoading:false);
        else
        {
            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.Tutorial
                }
            }, forceClearPersistentAddressable: true, showLoading: false);
        }
    }

    public void displayError(string message)
    {
        errorCaption.GetComponent<Text>().text = message;
    }
    private string validateInput(InputField input, Action<InputField> onEmptyValue = null)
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

        if (!input.isFocused)
        {
            changeInputBox(input, "idle");
        }
        else
        {
            changeInputBox(input, "focused");
        }

        return value;
    }
    private void changeInputBox(InputField input, string status)
    {
        var currentBox = input.GetComponentInParent<Image>().sprite;
        var hasError = currentBox == inputErrorBox;

        switch (status)
        {
            case "idle":
                if (currentBox != inputIdleBox && !hasError)
                {
                    input.GetComponentInParent<Image>().sprite = inputIdleBox;
                }
                break;
            case "focused":
                if (currentBox != inputFocusedBox)
                {
                    input.GetComponentInParent<Image>().sprite = inputFocusedBox;
                }
                break;
            case "error":
                if (currentBox != inputErrorBox)
                {
                    input.GetComponentInParent<Image>().sprite = inputErrorBox;
                }
                break;
        }
    }

    public void GoToRegisterScreen()
    {
        Common.LoadScene(GameScenes.Register);
    }

    public void LoginWithGuest() //set event in button guest
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        Common.gameConfig.LoginGuest.OnSubmitGuest(true,
            () =>
            {
                loader.SetActive(true);
            } ,
            () =>
            {
                loader.SetActive(false);
            },prefabSelectLang:prefabSelectLang
            );
    }

    #region ToggleFormLogin

    public void ToggleFormMail()
    {
        if (_toggleFormMail)//if active form login mail
        {
            canvasGr_Mail.DOFade(1, 0.3f);
            canvasGr_Mail.interactable = true;
            canvasGr_Mail.blocksRaycasts = true;
            
            canvasGr_Select.DOFade(0, 0.3f);
            canvasGr_Select.interactable = false;
            canvasGr_Select.blocksRaycasts = false;
        }
        else
        {
            canvasGr_Mail.DOFade(0, 0.2f);
            canvasGr_Mail.interactable = false;
            canvasGr_Mail.blocksRaycasts = false;
            
            canvasGr_Select.DOFade(1, 0.2f);
            canvasGr_Select.interactable = true;
            canvasGr_Select.blocksRaycasts = true;
        }
        _toggleFormMail=!_toggleFormMail;
    }

    #endregion
}
