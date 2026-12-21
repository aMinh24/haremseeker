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
        if (GameSettingsController.Instance?.gameSettings != null)
        {
            Common.gameConfig.AnimatedGameBg = GameSettingsController.Instance.gameSettings.graphicQuality == GraphicQuality.Best;
            GameSettingsController.Instance.gameSettings.IsfirstLogin = false;
        }
        
        Logger.Info("Logger says hi!");
        MouseMgr.SetVisible(false);
        isStarted = false;
        
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        StartCoroutine(OfflineBootRoutine());
    }

    private IEnumerator OfflineBootRoutine()
    {
        if (LoadingSenceGame != null)
        {
            LoadingSenceGame.Reset();
        }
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
                if (LoadingSenceGame != null)
                {
                    LoadingSenceGame.loadingPrefix = LanguageKeys.SplashSceneLoadingResourceTitle.Text();
                }

                if (GQLController.Instance != null)
                {
                    isLoggedIn = await GQLController.Instance.InitAuth(AuthenticateProgress);
                }
            }
            catch (Exception e)
            {
                print("SplashScene > InitAuth - Error: " + e.Message);
                isLoggedIn = false;
            }
        
            _isLoggingIn = false;
            
            StopAllCoroutines();
       
            Logger.Info("HoaiNam", "GoToGame 2");

            if (!isLoggedIn)
            {
                Logger.Warning("SplashScene", "Offline InitAuth returned false; continuing directly to BaseScene.");
            }

            StartCoroutine(IE_GoToGame(isLoggedIn: true));
        }
        catch (Exception e)
        {
            Logger.Error("HoaiNam","Something wrong :" + e.Message);
        }
    }

    private void AuthenticateProgress(object value)
    {
        if (value is not float percent || LoadingSenceGame == null) return;
        percent *= 100f;
        StartCoroutine(LoadingSenceGame.FillToPercentage(percent, .2f));
    }

    private void AuthenticateProgress(float value, float duration = -1f)
    {
        if (LoadingSenceGame == null) return;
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
        OnLoggedIn();
        yield return null;
    }

    public void ManualLogin()
    {
        StartCoroutine(OfflineBootRoutine());
    }

    private IEnumerator IE_CountGameLogin(int counter = 10) {
        _isLoggingIn = true;
        yield return new WaitForSeconds(counter);
        if (!_isLoggingIn) yield break;
       
        Logger.Info("HoaiNam", "Wait for log in finish => offline boot");
        yield return IE_GoToGame(true);
    }
    
    public void OnLoggedIn()
    {
        Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true, showLoading: false,
            onLoading: AuthenticateProgress, context: this);
    }

    private void OnDestroy()
    {
        Logger.Info("HoaiNam", "Destroy splash scene");
    }
}
