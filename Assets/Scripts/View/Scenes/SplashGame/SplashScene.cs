using System;
using System.Collections;
using Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using NaughtyAttributes;
using Unity.Services.Analytics;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
#if UNITY_IPHONE
using UnityEngine.iOS;
#endif


#if UNITY_ANDROID || UNITY_IPHONE
using Firebase.Analytics;
using Firebase.Crashlytics;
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

        StartCoroutine(CheckInternetAndLoadData());
        InitAnalyticsAndCrashlytics();
    }

    private static async void InitFirebaseConfig(ServerConfig serverConfig)
    {
        if (!serverConfig.firebaseAnalytics.enabled && !serverConfig.firebaseAnalytics.enabled) return;
        
        await Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
            var dependencyStatus = task.Result;
            if (dependencyStatus == Firebase.DependencyStatus.Available)
            {
                var isAnalyticsEnabled = false;
                var isCrashlyticsEnabled = false;

                switch (Application.platform)
                {
                    case RuntimePlatform.OSXPlayer:
                    case RuntimePlatform.LinuxPlayer:
                        if (serverConfig.firebaseAnalytics.enabled && serverConfig.firebaseAnalytics.macOSEnabled)
                        {
                            isAnalyticsEnabled = true;
                        }
                        
                        if (serverConfig.firebaseCrashlytics.enabled && serverConfig.firebaseCrashlytics.macOSEnabled)
                        {
                            isCrashlyticsEnabled = true;
                        }
                        break;
                    case RuntimePlatform.WindowsPlayer:
                    {
                        if (serverConfig.firebaseAnalytics.enabled && serverConfig.firebaseAnalytics.windowsEnabled)
                        {
                            isAnalyticsEnabled = true;
                        }
                        
                        if (serverConfig.firebaseCrashlytics.enabled && serverConfig.firebaseCrashlytics.windowsEnabled)
                        {
                            isCrashlyticsEnabled = true;
                        }

                        break;
                    }
                    case RuntimePlatform.IPhonePlayer:
                        if (serverConfig.firebaseAnalytics.enabled && serverConfig.firebaseAnalytics.iOSEnabled)
                        {
                            isAnalyticsEnabled = true;
                        }
                        
                        if (serverConfig.firebaseCrashlytics.enabled && serverConfig.firebaseCrashlytics.iOSEnabled)
                        {
                            isCrashlyticsEnabled = true;
                        }
                        break;
                    case RuntimePlatform.Android:
                        if (serverConfig.firebaseAnalytics.enabled && serverConfig.firebaseAnalytics.androidEnabled)
                        {
                            isAnalyticsEnabled = true;
                        }
                        
                        if (serverConfig.firebaseCrashlytics.enabled && serverConfig.firebaseCrashlytics.androidEnabled)
                        {
                            isCrashlyticsEnabled = true;
                        }
                        break;
                    default:
                        if(Application.isEditor)
                        {
                            isCrashlyticsEnabled = true;
                            isAnalyticsEnabled = true;
                        }
                        break;
                }
                #if UNITY_ANDROID || UNITY_IPHONE
                if(isAnalyticsEnabled)
                {
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                    print($"Firebase analytics initialized done.");
                }
                if(isCrashlyticsEnabled)
                {
                    Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                    
                    print($"Firebase crashlytics initialized done.");
                }
                #endif
            }
            else
            {
                UnityEngine.Debug.LogError(System.String.Format(
                    "Could not resolve all Firebase dependencies: {0}",dependencyStatus));
                // Firebase Unity SDK is not safe to use here.
            }
        });
    }

    /*private static void InitTenjin(ServerConfig serverConfig)
    {
        var apiKey = "";
        
        #if UNITY_IPHONE
        apiKey = "TVMDUKWN58EMXQUWJYGNG4NSDQYJXZ2Z";
        if (ServerController.IsDevServer)
        {
            apiKey = "ZFHYAQRFWQAW1CSFS6H8JNBQANMCMSKF";
        }
        #elif UNITY_ANDROID
        apiKey = "EIZNEFC5VAWSF9TUV5KYYYZSQ4Y15WUF";
        if (ServerController.IsDevServer)
        {
            apiKey = "GTWKHSGSMAKJYCVPTX7FCQZVDDSXT9LA";
        }
        #endif

        if (apiKey == "") return;
        var instance = Tenjin.getInstance(apiKey);

#if UNITY_ANDROID
            instance.SetAppStoreType(AppStoreType.googleplay);
#endif

        
        
        
#if UNITY_IOS
      if (new Version(Device.systemVersion).CompareTo(new Version("14.0")) >= 0) {
        // Tenjin wrapper for requestTrackingAuthorization
        instance.RequestTrackingAuthorizationWithCompletionHandler((status) => {
          Debug.Log("===> App Tracking Transparency Authorization Status: " + status);

          // Sends install/open event to Tenjin
          instance.Connect();

        });
      }
      else {
          instance.Connect();
      }
#elif UNITY_ANDROID

        // Sends install/open event to Tenjin
        instance.Connect();

#endif
        instance.SendEvent("Event Connect");
        
        
        Tracker.Instance?.SetTenjin(instance);
    }

    private static void InitAppFlyers(ServerConfig serverConfig)
    {
        // if (!serverConfig.appflyersAnalytics.enabled && !serverConfig.appflyersAnalytics.enabled) return;
        
        #if UNITY_IOS && !UNITY_EDITOR
        AppsFlyer.waitForATTUserAuthorizationWithTimeoutInterval(60);
        #endif
        
        AppsFlyer.setIsDebug(ServerController.IsDevServer);
        #if UNITY_ANDROID
        if (ServerController.IsDevServer)
        {
            AppsFlyer.initSDK("hGsVTBdaZSApp35huj7cvb", "com.MonsterStudiosInc.RuneSeeker");
        }
        else
        {
            // AppsFlyer.initSDK("hGsVTBdaZSApp35huj7cvb", "com.MonsterStudiosInc.RuneSeeker");
        }
        #elif UNITY_IPHONE
        if (ServerController.IsDevServer)
        {
            AppsFlyer.initSDK("hGsVTBdaZSApp35huj7cvb", "6476439155");
            print("init SDK AppsFlyer dev");
            // AppsFlyer.initSDK("hGsVTBdaZSApp35huj7cvb", "com.Monster-Studios-Inc.RuneSeeker");
        }
        else
        {
            AppsFlyer.initSDK("hGsVTBdaZSApp35huj7cvb", "6476439155");
            print("init SDK AppsFlyer pro");
            // AppsFlyer.initSDK("hGsVTBdaZSApp35huj7cvb", "com.MonsterStudiosInc.RuneSeeker");
        }
        #endif
        
        var consent = AppsFlyerConsent.ForGDPRUser(true, true);
        AppsFlyer.setConsentData(consent);
        
        AppsFlyer.setCustomerUserId("demoId");
        
        AppsFlyer.startSDK();
    }*/

    private static async void InitUnityAnalytics(ServerConfig serverConfig)
    {
        try
        {
            var isEnabled = false;
            switch (Application.platform)
            {
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.LinuxPlayer:
                    if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.macOSEnabled)
                    {
                        isEnabled = true;
                    }
                    break;
                case RuntimePlatform.WindowsPlayer:
                {
                    if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.windowsEnabled)
                    {
                        isEnabled = true;
                    }
                    
                    break;
                }
                case RuntimePlatform.IPhonePlayer:
                    if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.iOSEnabled)
                    {
                        isEnabled = true;
                    }
                    
                    break;
                case RuntimePlatform.Android:
                    if (serverConfig.unityAnalytics.enabled && serverConfig.unityAnalytics.androidEnabled)
                    {
                        isEnabled = true;
                    }
                    
                    break;
                default:
                    if(Application.isEditor)
                    {
                        isEnabled = true;
                    }
                    break;
            }

            if (!isEnabled) return;
            var options = new InitializationOptions();
            var env = ServerController.IsDevServer ? "development" : "production";
            options.SetEnvironmentName(env);
            
            await UnityServices.InitializeAsync(options);
            AnalyticsService.Instance.StartDataCollection();
            
            Tracker.Instance.Init(serverConfig);
            Logger.NotificationInfo($"Unity analytics initialized done. ({env})");
        }
        catch (ConsentCheckException e)
        {
            print(e.ToString());
            print($"Unity analytics initialized ERROR.");
        }
        
        
    }
    
    private static async void InitAnalyticsAndCrashlytics()
    {
        var serverConfig = await GameStorage.GetServerConfig();
        
        #if UNITY_ANDROID || UNITY_IPHONE
        InitFirebaseConfig(serverConfig);
        /*InitAppFlyers(serverConfig);
        InitTenjin(serverConfig);*/
        #endif
        
        InitUnityAnalytics(serverConfig);
    }
    
    

    private IEnumerator CheckInternetAndLoadData()
    {
        LoadingSenceGame.Reset();
        // StartCoroutine(LoadingSenceGame.FillToPercentage(100, 30));
        
        const float checkInterval = 0.25f; // Interval between checks
        const float timeout = 10f; // Timeout for internet connection check
        var checks = 0;
        var isInternetChecked = false;

        while (checks < 3)
        {
            checks++;
            Debug.Log("Checking internet connection, attempt: " + checks);

            yield return StartCoroutine(Common.checkInternetConnection((isConnected) =>
            {
                isInternetChecked = isConnected;
            }, timeout));


            if (isInternetChecked)
            {
                if(Application.platform == RuntimePlatform.Android)
                {
                    ListAllAddressableGroups(); // -> CheckForUpate
                }
                else
                {
                    AuthenticateProgress(value: .5f, duration: 1f);
                    CheckForUpdate();
                }
                
                yield break;
            }
            else
            {
                yield return new WaitForSeconds(checkInterval);
            }

        }

        Debug.Log("Failed to check internet connection after 3 attempts."+isInternetChecked);
        if (!isInternetChecked)
        {
            ShowRetryDialog();
        }
    }
    
    

    private void ShowRetryDialog()
    {
        ModalController.Instance.ShowAlert(LanguageKeys.LoginDialogErrorSessionExpiredTitle.Text(), LanguageKeys.ErrorNoInternet.Text(), okText: LanguageKeys.CommonOkBtn.Text(), onOk:
            () =>
            {
                StartCoroutine(CheckInternetAndLoadData());
            } );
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

    public async void CheckForUpdate()
    {
        Logger.Info("HoaiNam", "CheckForUpdate");

        isStarted = true;
        
        var result = await AutoUpdate.CheckForUpdate();
        if (!result.newVersionAvailable)
        {
            GotoGame();
            return;
        }

        if (result.forceUpdate)
        {
            ModalController.Instance.ShowAlert(
                title: "New Version", 
                message: result.message,
                okText: "Download",
                onOk: () =>
                {
                    AutoUpdate.DownloadNewVersion(result.versionConfig);
                    Common.QuitApplication(true);
                } );
        }
        else
        {
            ModalController.Instance.ShowConfirm(
                title: "New Version", 
                message: result.message, 
                okText:"OK", cancelText: "Cancel", 
                onOk: () =>
                {   
                    AutoUpdate.DownloadNewVersion(result.versionConfig);
                    Common.QuitApplication(true);
                }, 
                onCancel: GotoGame);
        }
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
