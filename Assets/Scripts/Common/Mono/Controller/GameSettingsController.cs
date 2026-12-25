using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;

[Serializable]
public enum GraphicQuality
{
    Normal = 0,
    Best = 1,
}

[Serializable]
public class GameSettings
{
    public int resolution;
    // public float bgVolume;
    // public float fxVolume;
    public GraphicQuality graphicQuality;
    public int fps;
    public bool autoLogin;
    public string langCode;
    public bool IsfirstLogin;
    public bool isFullScreen = true;
    public GameSettings()
    {
        resolution = -1;
        fps = -1;
        // bgVolume = 1;
        // fxVolume = 1;
        graphicQuality = GraphicQuality.Best;
        autoLogin = false;
        langCode = "en";
        IsfirstLogin = true;
        isFullScreen = true;
    }
}

public class GameSettingsController : MonoBehaviour
{
    [Header("File Storage config")]
    public string fileName;
    public GameSettings gameSettings;
    private FileDataHandler fileDataHandler;
    public static GameSettingsController Instance { get; private set; }
    public event Action OnDisplaySettingsChanged;
    private FullScreenMode _lastObservedFullScreenMode;
    private List<List<int>> gameResolutions;
    private List<int> gameFps;
    private Dictionary<string, int> defaultDeviceSettings;
    [Header("TIMER CHECK INTERNET")]
    [SerializeField] private float timer = 0f;
    private float interval = 5f;
    [SerializeField]private bool isOpenNotiInternet = false;
    [Header("CHECK APP RUN IN BACKGROUND")] [SerializeField]
    private GameObject Objloading;
    private float backgroundStartTime=0f;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);
            return;
        }
        DontDestroyOnLoad(gameObject);

        gameResolutions = Common.gameConfig.AvailableResolution;
        gameFps = Common.gameConfig.AvailableFps;
        

        fileDataHandler = new FileDataHandler(Application.persistentDataPath, fileName);
        gameSettings = fileDataHandler.Load();
        if (gameSettings == null)
        {
            gameSettings = new 
                GameSettings();
            SaveToLocal();
        }
        
        print("GameSettingsController > Awake");
    }
    private void Start()
    {

        defaultDeviceSettings = Common.GetSettingsBasedOnDevice();
        
        _lastObservedFullScreenMode = Screen.fullScreenMode;
        SetResolution(gameSettings.resolution);
        SetFps(gameSettings.fps);
        SetGraphicQuality((int) gameSettings.graphicQuality, gameSettings.fps == -1);
        SetLanguage(gameSettings.langCode, true);
        DOTween.Init(true, true, LogBehaviour.ErrorsOnly).SetCapacity(1250, 50);
        print("GameSettingsController > Start");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F11) && Common.IsRunningOnPC())
        {
            ToggleFullScreen();
        }
#if !UNITY_EDITOR && UNITY_STANDALONE
        if (Screen.fullScreenMode != _lastObservedFullScreenMode)
        {
            _lastObservedFullScreenMode = Screen.fullScreenMode;
            var nowFullScreen = Screen.fullScreenMode != FullScreenMode.Windowed;
            if (gameSettings != null && gameSettings.isFullScreen != nowFullScreen)
            {
                gameSettings.isFullScreen = nowFullScreen;
                SaveToLocal();
                OnDisplaySettingsChanged?.Invoke();
            }
        }
#endif
    }

//feature
    /*private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= interval&& !isOpenNotiInternet)
        {
            isOpenNotiInternet= Common.RetryConnectInternet(GameScenes.SplashScene,
                () =>
                {
                    isOpenNotiInternet = false;
                });
            timer = 0f;
        }
    }*/

    public void SetFps(int index) {
        if (gameFps == null || gameFps.Count == 0) return;
        if (index < 0 || index >= gameFps.Count) {
            gameSettings.fps = gameFps.Count - 1;
        } else {
            gameSettings.fps = index;
        }
        var fps = gameFps[gameSettings.fps];
        Logger.Info("SetFps", $"{fps}");
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fps;
    }
    internal static int ResolveWindowedResolutionIndex(
        IReadOnlyList<List<int>> resolutions,
        int currentIndex,
        int displayWidth,
        int displayHeight)
    {
        if (resolutions == null || resolutions.Count == 0)
        {
            return currentIndex;
        }

        var clampedCurrent = Mathf.Clamp(currentIndex, 0, resolutions.Count - 1);
        var current = resolutions[clampedCurrent];
        if (current != null && current.Count >= 2 && current[0] < displayWidth && current[1] < displayHeight)
        {
            return clampedCurrent;
        }

        var bestIndex = clampedCurrent;
        var bestArea = -1L;
        for (var i = 0; i < resolutions.Count; i++)
        {
            var item = resolutions[i];
            if (item == null || item.Count < 2) continue;
            var w = item[0];
            var h = item[1];
            if (w <= 0 || h <= 0 || w >= displayWidth || h >= displayHeight) continue;
            var area = (long)w * h;
            if (area > bestArea)
            {
                bestArea = area;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    public void SetFullScreen(bool isFullScreen)
    {
        if (gameSettings == null) return;
        gameSettings.isFullScreen = isFullScreen;

        if (!isFullScreen && gameResolutions != null && gameResolutions.Count > 0)
        {
            var displayWidth = 1920;
            var displayHeight = 1080;
#if UNITY_STANDALONE
            if (Display.main != null && Display.main.systemWidth > 0 && Display.main.systemHeight > 0)
            {
                displayWidth = Display.main.systemWidth;
                displayHeight = Display.main.systemHeight;
            }
#endif
            var currentIndex = gameSettings.resolution >= 0 && gameSettings.resolution < gameResolutions.Count
                ? gameSettings.resolution
                : gameResolutions.Count - 1;
            gameSettings.resolution = ResolveWindowedResolutionIndex(
                gameResolutions,
                currentIndex,
                displayWidth,
                displayHeight);
        }

        ApplyResolutionAndDisplayMode(forceSave: true);
        OnDisplaySettingsChanged?.Invoke();
    }

    public void SetDisplayMode(int modeIndex)
    {
        SetFullScreen(modeIndex == 0);
    }

    public void ToggleFullScreen()
    {
        if (gameSettings == null) return;
        SetFullScreen(!gameSettings.isFullScreen);
    }

    public void SetResolution(int index)
    {
        if (gameResolutions == null || gameResolutions.Count == 0) return;
        if (index < 0 || gameResolutions.Count <= index)
        {
            gameSettings.resolution = gameResolutions.Count - 1;
        }
        else 
        {
            gameSettings.resolution = index;
        }
        
        ApplyResolutionAndDisplayMode(forceSave: true);
        OnDisplaySettingsChanged?.Invoke();
    }

    private void ApplyResolutionAndDisplayMode(bool forceSave)
    {
        if (gameSettings == null || gameResolutions == null || gameResolutions.Count == 0) return;
        var resolvedIndex = Mathf.Clamp(gameSettings.resolution, 0, gameResolutions.Count - 1);
        gameSettings.resolution = resolvedIndex;
        var width = gameResolutions[resolvedIndex][0];
        var height = gameResolutions[resolvedIndex][1];
        var targetMode = gameSettings.isFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Logger.Info("SetResolution", $"{width} | {height} | {targetMode}");
#if !UNITY_EDITOR
        if (Screen.width != width || Screen.height != height || Screen.fullScreenMode != targetMode)
        {
            Screen.SetResolution(width, height, targetMode);
        }
        _lastObservedFullScreenMode = targetMode;
#endif
        if (forceSave)
        {
            SaveToLocal();
        }
    }

    public void SetGraphicQuality(int index) => SetGraphicQuality(index, false);
    
    public void SetGraphicQuality(int index, bool isFirstInit)
    {
        // if (isFirstInit)
        // {
        //     gameSettings.graphicQuality = (GraphicQuality)defaultDeviceSettings["graphic"];
        // }
        // else
        // {
        //     gameSettings.graphicQuality = (GraphicQuality)index;
        // }
        
        gameSettings.graphicQuality = (GraphicQuality)index;
        var targetLevel = gameSettings.graphicQuality == GraphicQuality.Best ? 3 : 2;
        if (QualitySettings.names != null && QualitySettings.names.Length > 0)
        {
            targetLevel = Mathf.Clamp(targetLevel, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(targetLevel, true);
        }
        QualitySettings.globalTextureMipmapLimit = 0;

        Common.gameConfig.AnimatedGameBg = GameSettingsController.Instance.gameSettings.graphicQuality == GraphicQuality.Best;
        SaveToLocal();
    }
    
    public void SetLanguage(string langCode, bool preventSaveConfig = false,bool saveToServer=false)
    {
        gameSettings.langCode = langCode;
        Common.SetSystemLanguage(gameSettings.langCode);
        if (preventSaveConfig) return;
        if (saveToServer) SaveLanguageToServer(langCode);
        SaveToLocal();
    }

    public async void SaveLanguageToServer(string langCode="en")
    {
        await ServerController.Instance.Client.UpdateAccountAsync(Common.gameConfig.Session,Common.gameConfig.Owner.userName,langTag: langCode);
    }
    
    public void SaveToLocal()
    {
        fileDataHandler.Save(gameSettings);
    }
    private void OnApplicationQuit()
    {
        fileDataHandler.Save(gameSettings);
    }

    /*private void OnApplicationPause(bool pauseStatus)
    {
        Debug.Log("Application status OnApplicationFocus:"+pauseStatus);
        if (pauseStatus)
        {
            backgroundStartTime = Time.realtimeSinceStartup;
        }
        else
        {
            float backgroundDuration = Time.realtimeSinceStartup - backgroundStartTime;
            Debug.Log("Background duration: " + backgroundDuration + " seconds");
            if (backgroundDuration >= 20)
            {
                CheckPauseStatus();
            }
        }
    }
    private async void CheckPauseStatus()
    {
        
     
        Objloading.SetActive(true);
        try
        {
            Debug.Log("Reset data -> reload scene");
            #if !UNITY_EDITOR
            //reset data -> loadscene
            await GQLController.Instance.Logout(ClearDataLogin: false);
            UnityThread.executeInLateUpdate(() => Common.LoadScene(GameScenes.SplashScene,onAfterLoad: () =>
            {
               //actionOk?.Invoke();
            }));
            Objloading.SetActive(false);
            #endif
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
            Objloading.SetActive(false);
        }

    }*/
}