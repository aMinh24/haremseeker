using System;
using System.Collections;
using Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using NaughtyAttributes;
#if UNITY_IPHONE
using UnityEngine.iOS;
#endif


public partial class SplashScene : MonoBehaviour
{
    [Button]
    private void StartProductServer()
    {
        ServerController.Instance.StartProductServer();
    }
    
    [Button]
    private async void Logout()
    {
        // await GQLController.Instance.Logout();
        ModalController.Instance.ShowLoading();
    }

    public ColorAnimate blackBG;
    public LoadingSenceGame LoadingSenceGame;
    private bool isStarted = true;

    private int autoTestCounter = 0;
    public TextMeshProUGUI resolutionText;
    public GameObject Loader;
    public Button manualLoginBtn;
    private bool _isLoggingIn, _isProcessing;
    public GameObject prefabSelectLang;
    private void Awake()
    {
        Common.gameConfig.OriginalResolution = Screen.currentResolution;
        _isLoggingIn = false;
        // manualLoginBtn.gameObject.SetActive(false);
        // Loader.SetActive(false);
    }

    private void Start()
    {
        var gameSettings = GameSettingsController.Instance.gameSettings;
        Common.gameConfig.AnimatedGameBg = GameSettingsController.Instance.gameSettings.graphicQuality == GraphicQuality.Best;
        
        Logger.Info("Logger says hi!");
        MouseMgr.SetVisible(false);
        isStarted = false;
        
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        StartCoroutine(OfflineBootRoutine());
    }

    private IEnumerator OfflineBootRoutine()
    {
        LoadingSenceGame.Reset();
        AuthenticateProgress(value: .5f, duration: .25f);
        yield return null;
        GotoGame();
    }
    
    

    private void ShowRetryDialog()
    {
        StartCoroutine(OfflineBootRoutine());
    }
    

    private async void GotoGame()
    {
        Logger.Info("HoaiNam", "GoToGame");
        try
        {
            Logger.Info("HoaiNam", "GoToGame 1");

            var isLoggedIn = false;
            // SoundManager.Instance.PlaySfx(SfxClips.Click);
            
            try
            {
                if (GameSettingsController.Instance.gameSettings.autoLogin)
                {
                    // StartCoroutine(IE_CountGameLogin());
                    
                    LoadingSenceGame.loadingPrefix = LanguageKeys.SplashSceneLoadingResourceTitle.Text();
                    isLoggedIn = await GQLController.Instance.InitAuth(AuthenticateProgress);
                }
            }
            catch (Exception e)
            {
                print("SplashScene > InitAuth - Error: " + e.Message);
                isLoggedIn = false;
                // Loader.SetActive(false);
            }
        
            _isLoggingIn = false;
            
            StopAllCoroutines();
       
            Logger.Info("HoaiNam", "GoToGame 2");

            if(isLoggedIn)
            {
                Logger.Info("HoaiNam", "GoToGame 3");

                StartCoroutine(IE_GoToGame(isLoggedIn: true));
                Logger.Info("HoaiNam", "GoToGame 4");

            }
            else
            {
                Logger.Info("HoaiNam", "GoToGame 5");


                StartCoroutine(Common.delayCoroutine(0.5f, () =>
                {
                    Logger.Info("HoaiNam", "GoToGame 6");
                    StartCoroutine(IE_GoToGame(isLoggedIn: false));
                    Logger.Info("HoaiNam", "GoToGame 7");
                }));
                Logger.Info("HoaiNam", "GoToGame 8");

            }
        }
        catch (Exception e)
        {
            Logger.Error("HoaiNam","Something wrong :" + e.Message);
        }
    }

    private void AuthenticateProgress(object value)
    {
        if (value is not float percent) return;
        percent *= 100f;
        StartCoroutine(LoadingSenceGame.FillToPercentage(percent, .2f));
    }

    private void AuthenticateProgress(float value, float duration = -1f)
    {
        var fillDuration = (duration > 0) ? duration : .5f;
        var percent = value * 100;
        StartCoroutine(LoadingSenceGame.FillToPercentage(percent, fillDuration));
    }

    public void CheckForUpdate()
    {
        isStarted = true;
        GotoGame();
    }

    private IEnumerator IE_GoToGame(bool isLoggedIn = false)
    {
        Logger.Info("HoaiNam", "IE_GoToGame");
        isStarted = true;
        if (GameSettingsController.Instance.gameSettings.IsfirstLogin)
        {
            //creat and log creat guest
            Common.gameConfig.LoginGuest.OnSubmitGuest(true,
                () =>
                {
                    // Loader.SetActive(true);
                },
                () =>
                {
                    // Loader.SetActive(false);
                },
                onLoading: AuthenticateProgress,
                context: this,
                prefabSelectLang: prefabSelectLang);
            yield break;
        }

        
        if (!isLoggedIn)
        {
            Common.LoadScene(GameScenes.Login, showLoading: false, onLoading: AuthenticateProgress, context: this);
        }
        else
        {
            OnLoggedIn();
        }
        yield return null;
    }

    public void ManualLogin()
    {
        Common.LoadScene(GameScenes.Login, showLoading: false, onLoading: AuthenticateProgress, context: this);
    }

    private IEnumerator IE_CountGameLogin(int counter = 10) {
        _isLoggingIn = true;
        yield return new WaitForSeconds(counter);
        if (!_isLoggingIn) yield break;
       
        Logger.Info("HoaiNam", "Wait for log in finish => manual login");
        yield return IE_GoToGame();
    }
    
    public void OnLoggedIn()
    {
        if (Common.gameConfig.getGuideView(1))
        {
            Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, showLoading: false,
                onLoading: AuthenticateProgress, context: this);
        }
        else
        {
            Common.LoadScene(GameScenes.Game01, new RSLoadSceneData()
            {
                initGameData = new RSInitGameData()
                {
                    gameMode = GameMode.Tutorial
                }
            }, forceClearPersistentAddressable: true, showLoading: false, onLoading: AuthenticateProgress, context: this);
        }
    }

    private void OnDestroy()
    {
        Logger.Info("HoaiNam", "Destroy splash scene");
    }
}
