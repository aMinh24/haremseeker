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
    }
}

public class GameSettingsController : MonoBehaviour
{
    [Header("File Storage config")]
    public string fileName;
    public GameSettings gameSettings;
    private FileDataHandler fileDataHandler;
    public static GameSettingsController Instance { get; private set; }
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
        
        SetResolution(gameSettings.resolution);
        SetFps(gameSettings.fps);
        SetGraphicQuality((int) gameSettings.graphicQuality, gameSettings.fps == -1);
        SetLanguage(gameSettings.langCode, true);
        DOTween.Init(true, true, LogBehaviour.ErrorsOnly).SetCapacity(1250, 50);
        print("GameSettingsController > Start");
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
    public void SetResolution(int index)
    {
        if (index < 0 || gameResolutions.Count <= index)
        {
            gameSettings.resolution = gameResolutions.Count-1;
            
            // gameSettings.resolution = 0;
            // //apply default config for device
            // var maxWidth = defaultDeviceSettings["max_width"];
            // // var maxHeight = defaultDeviceSettings["max_height"];
            // var lastWidth = 0;
            // var lastHeight = 0;
            //
            // for (var i = 0; i < gameResolutions.Count; i++)
            // {
            //     var item = gameResolutions[i];
            //     var itemWidth = item[0];
            //     // var itemHeight = item[1];
            //     if (itemWidth < lastWidth || itemWidth > maxWidth) continue;
            //     lastWidth = itemWidth;
            //     // lastHeight = itemHeight;
            //     gameSettings.resolution = i;
            // }
        }
        else 
        {
            gameSettings.resolution = index;
        }
        
        var width = gameResolutions[gameSettings.resolution][0];
        var height = gameResolutions[gameSettings.resolution][1];
        Logger.Info("SetResolution", $"{width} | {height}");
#if !UNITY_EDITOR
        if (Screen.width != width || Screen.height != height)
        {
            Screen.SetResolution(width, height, true);
            SaveToLocal();
        }
#endif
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