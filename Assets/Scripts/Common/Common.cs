using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.Assets;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Localization.Settings;
using HaremSeeker.Contracts;
using Random = System.Random;

#region GAME ENUMS

public enum ScreenAspectRatio
{
    iPadRatio4_3,
    StandardRatio16_9,
    WideRatio195_9
}


public enum RuneShardAITag
{
    Auto = 0,
    Earth = 1,
    Water = 2,
    Fire = 3,
    Wind = 4,
    Ally = 5,
    Enemy = 6,
    None = 7, // do nothing
    ApplyOnGroup = 8, // sort cell have total around unit descending or apply on unit in group
    ApplyExceptWater = 9, //apply on cell except water element
    ForceApplySafeCell = 10, //if 2 rune not work => apply on cell has no unit around.
    ApplyWindFirst = 11, // for thunderRod
    ApplyEarthFirst = 12, // for wolf totem
    ApplySupportCard = 13, //apply for support cell (ally) or conflict cell(enemy) ex: HC-09 HC-28 
}

public enum TypeLogin
{
    None,
    Email,// login & register account by mail
    Google,
    Facebook,
    Apple,
    Device // acc guest
}
//NOT apply by number, APPLY BY "SCENE NAME" ONLY
public enum GameScenes
{
    SplashScene,
    Login,
    Register,
    RecoverPassword,
    BaseScene,
    CardDesk,
    Game01,
    BattlePass,
    Quest,
    Leaderboard,
    BrokkForgeUI,
    TowerModeMB,
    InventoryUI,
    CivicCentreUI,
    Mobile_CampaignMapScene,
    Mobile_WaveDefenseInitScene,
    Mobile_RoguelikeMapScene,
    Mobile_RoguelikeInitScene,
    Mobile_TowerModeInitScene,
    Mobile_ArenaModeScene,
    ArtworkConstructionUI,
    ProductionBuildingUI,
    HatchingEggUI,
    BettingHouse,
    ProfileScene,
    VideoPlayer,
    SampleScene,
    GameGenerator,
    Tablet_CampaignMapScene,
    Tablet_Game01,
    Tablet_RoguelikeMapScene
}

public static class PrefKeys
{
    public const string AuthToken = "authToken";
    public const string RefreshToken = "refreshToken";
    public const string LanguageCode = "languageCode";

}

public static class UpdateXPKeys
{
    public const string FirstRoguelikeOfDay = "first_roguelike_of_day";
    public const string WinPve = "win_pve";
    public const string FinishPvp = "win_lose_pvp";
    public const string Demo50XP = "mb_dev";
}

public enum LangCodes
{
    English,
    Vietnamese
}

public enum ElementType
{
    None = 0,
    Earth = 1, //Thổ
    Water = 2, //Thuỷ
    Fire = 3, //Hoả
    Wind = 4  //Phong
}

public enum ElementNameType
{
    None = 0,
    Tera = 1,
    Aqua = 2,
    Ignis = 3,
    Aer = 4
}



public enum CellEffectType
{
    None = 0,
    Attack = 1,
    Speed = 2,
    MaxHp = 3,
    HpEarnAtActionPhase = 4, //base on current HP
    BlockAddDefenceAtActionPhase = 5,
    DamageWhileBeingAttacked = 6,
    HpLoseAtActionPhase = 7, //base on Current HP
}



public enum RewardStateType
{
    Disable = -1,
    Default = 0,
    Active = 1,
};

public enum ResourceCategories
{
    Building, BuildingOnMap, Resource, Unit, Blueprint, Card, InitGame, BaseScene, MainHall, GearLevel, Gear, Xp, UserInfo, BattlePassInfo, Quest, Feature, Map_Slot
}

public enum QuestCategories
{
    daily, weekly, challenges, events, achievements, wave_defense, battlepass_daily, battlepass_weekly, battlepass_level, tower_reward, tutorial
}

#endregion

public partial class Common
{
    public static Random random = new Random();
    public static readonly bool isLoadExternalResource = false;

    private static int _nextCounter = 0;
    public static int NextCounter => _nextCounter++;

    public static GameConfig gameConfig = new GameConfig();

    public static GameScenes lastLoadedGameScene = GameScenes.SplashScene;

    public static Action battleGuideAction = null;


    public static void print(object obj)
    {
        if (!Logger.EnableVerboseLogs) return;
        MonoBehaviour.print(obj);
    }

    public static IEnumerator Delay(Action callback = null){
        yield return null;
        callback?.Invoke();
    }
    public static IEnumerator DelayForSeconds(float second, Action callback = null){
        yield return new WaitForSecondsRealtime(second);
        callback?.Invoke();
    }

    public static string GetUniqueId()
    {
        return Guid.NewGuid().ToString();
    }


    public static readonly SceneLoader SceneLoader = new SceneLoader();
    private static AddressableGetter _addressableGetter = new AddressableGetter();
    public static RSLoadSceneData LoadSceneData => SceneLoader.SceneData;

    public static void LoadScene(
        GameScenes scene,
        RSLoadSceneData data = null,
        bool shouldCleanUpAddressable = true,
        Action onAfterLoad = null,
        bool showLoading = true,
        bool forceClearPersistentAddressable = false,
        bool forceRestartScene = true,
        Action onComplete = null,
        Action<object> onLoading = null,
        MonoBehaviour context = null
        )
    {
        var isFastBaseResume = (scene == GameScenes.BaseScene || scene == GameScenes.Mobile_ArenaModeScene) &&
                               BaseSceneHost.IsSuspended &&
                               BaseSceneHost.ActiveOverlayScene != null;
        if (showLoading && !isFastBaseResume)
        {

            // Show loading if force restart scene is true or the scene is not the same as the current scene
            if (forceRestartScene || SceneLoader.IsInOtherScene(scene))
            {
                UnityThread.executeInFixedUpdate(() =>
                {
                    ModalController.Instance?.ShowLoading();
                });
            }

        }

        SceneLoader.LoadScene(scene: scene, data: data,
            onBeforeLoad: (scene) =>
            {
                ModalController.Instance?.CleanUp();
                if (QuitController.Instance != null) QuitController.Instance.OverridingSceneController = null;
                QuitController.Instance?.ResetDialog();

                // if (scene.Equals(GameScenes.BaseScene))
                // {
                //     GameStorage.ReloadResourceByCategory(ResourceCategories.BaseScene);
                // }
            },
            onAfterLoad: (scene) =>
            {
                Common.lastLoadedGameScene = scene;
                var isAdditiveOverSuspendedBase = BaseSceneHost.IsSuspended || SceneLoader.LastTransitionWasAdditive;
                if (shouldCleanUpAddressable)
                {
                    if (forceClearPersistentAddressable)
                    {
                        _addressableGetter.CleanUp(true);
                        AssetService.Instance.ReleaseSceneScope();
                        AssetService.Instance.PurgeAll();
                        ClearCache();
                    }
                    else if (isAdditiveOverSuspendedBase)
                    {
                        if (SceneLoader.LastUnloadedOverlayScene.HasValue)
                        {
                            AssetService.Instance.ReleaseSceneScope(SceneLoader.LastUnloadedOverlayScene.Value);
                        }
                    }
                    else
                    {
                        _addressableGetter.CleanUp(false);
                        AssetService.Instance.ReleaseSceneScope();
                    }
                }
                else if (forceClearPersistentAddressable)
                {
                    _addressableGetter.CleanUp(true);
                    AssetService.Instance.PurgeAll();
                    ClearCache();
                }

                var excludedTrackScenes = new List<GameScenes>()
                    { GameScenes.Login, GameScenes.Register, GameScenes.RecoverPassword };
                if (excludedTrackScenes.Contains(scene)) return;

                Tracker.Instance?.TrackScreenEvent(scene.ToString());

                // if (data is not null)
                // {
                //     Tracker.Instance.SendData("ScreenData", new Dictionary<string, object>()
                //     {
                //         { "screen", scene.ToString() },
                //         { "data", data }
                //     });
                // }

                onAfterLoad?.Invoke();
            }, forceRestartScene: forceRestartScene, onComplete: onComplete, onLoading: onLoading, context: context);

    }

    public static void LoadPreviousScene(Action onAfterLoad = null, bool shouldCleanUpAddressable = true, bool forceClearPersistentAddressable = false)
    {
        SceneLoader.LoadPreviousScene(
            (scene) =>
            {
                ModalController.Instance?.CleanUp();
                if (QuitController.Instance != null) QuitController.Instance.OverridingSceneController = null;
                QuitController.Instance?.ResetDialog();

                if (scene.Equals(GameScenes.BaseScene) && !BaseSceneHost.IsSuspended)
                {
                    _ = GameStorage.ReloadBaseSceneIfDirtyAsync();
                }

            },
            (scene) =>
            {
                var isAdditiveOverSuspendedBase = BaseSceneHost.IsSuspended || SceneLoader.LastTransitionWasAdditive;
                if (shouldCleanUpAddressable)
                {
                    if (forceClearPersistentAddressable)
                    {
                        _addressableGetter.CleanUp(true);
                        AssetService.Instance.ReleaseSceneScope();
                        AssetService.Instance.PurgeAll();
                        ClearCache();
                    }
                    else if (isAdditiveOverSuspendedBase)
                    {
                        if (SceneLoader.LastUnloadedOverlayScene.HasValue)
                        {
                            AssetService.Instance.ReleaseSceneScope(SceneLoader.LastUnloadedOverlayScene.Value);
                        }
                    }
                    else
                    {
                        _addressableGetter.CleanUp(false);
                        AssetService.Instance.ReleaseSceneScope();
                    }
                }
                else if (forceClearPersistentAddressable)
                {
                    _addressableGetter.CleanUp(true);
                    AssetService.Instance.PurgeAll();
                    ClearCache();
                }
                var excemptTrackScenes = new List<GameScenes>()
                    { GameScenes.Login, GameScenes.Register, GameScenes.RecoverPassword };
                if (excemptTrackScenes.Contains(scene)) return;

                Tracker.Instance?.TrackScreenEvent(scene.ToString());

                onAfterLoad?.Invoke();
            });
    }

    // yield return Common.Run<int>(CalculationCoroutine(), (output) => result = output);
    public static IEnumerator Run<T>(IEnumerator target, Action<T> output)
    {
        object result = null;
        while (target.MoveNext())
        {
            result = target.Current;
            yield return result;
        }

        print($@">> Common.Run result: {result} {typeof(T)}");

        if (result is T typed)
            output(typed);
        else
            output(default);
    }


    public static void WriteLog(string filename, string content)
    {
        try
        {
            var path = Path.Combine(Application.persistentDataPath.Replace("/", "//"), filename);
            // Extract folder path and filename from the full path
            string folderPath = Path.GetDirectoryName(path);
            string fileName = Path.GetFileName(path);

            // Ensure folder exists (create it if necessary)
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // Write content to the file
            try
            {
                File.WriteAllText(path, content);
                if (Logger.EnableVerboseLogs) Debug.Log("File written successfully: " + path);
            }
            catch (IOException e)
            {
                Debug.LogError("Error writing to file: " + e.Message);
            }
            Logger.Info($"File written at {path}");
            // var fileWriter = new StreamWriter(path, true);
            // fileWriter.Write(content);
            // fileWriter.Close();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
    }

    public static string readLog(String filename, string defaultValue = null)
    {
        var path = Application.persistentDataPath + "/" + filename;

        if (!File.Exists(path))
        {
            print($"File NOT EXIST: {path}");
            if (defaultValue == null) return null;
            WriteLog(filename, defaultValue);
            return defaultValue;
        }

        try
        {
            var fileReader = new StreamReader(path, true);
            var content = fileReader.ReadToEnd();
            fileReader.Close();
            return content;
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }

        return null;
    }

    public static String readLog(String filename)
    {
        var path = Application.persistentDataPath + "/" + filename;

        try
        {
            var reader = new StreamReader(path);
            var content = reader.ReadToEnd();
            reader.Close();
            return content;
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            return null;
        }
    }

    public static bool fileExists(String filename)
    {
        var path = Application.persistentDataPath + "/" + filename;
        return File.Exists(path);
    }


    public static Dictionary<string, object> jsonToDictionary(string json, bool includeFormat = true)
    {
        if (!includeFormat) return JsonConvert.DeserializeObject<Dictionary<string, object>>(json);

        return JsonConvert.DeserializeObject<Dictionary<string, object>>(json, new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.All,
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Full
        });
    }


    public static String dictionaryToJson(Dictionary<string, object> data, bool includeFormat = true)
    {
        if (includeFormat)
            return JsonConvert.SerializeObject(data, new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.All,
                TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Full
            });

        return JsonConvert.SerializeObject(data);
    }

    public static string objectToJson(object obj)
    {
        return JsonConvert.SerializeObject(obj);
    }

    public static T jsonToObject<T>(string json)
    {
        return JsonConvert.DeserializeObject<T>(json);
    }

    public static object forceConvertType(object obj, Type type)
    {
        return obj is JArray ? JsonConvert.DeserializeObject(obj.ToString(), type) : obj;
    }

    public static void QuitApplication(bool forceQuit = false)
    {
        if (forceQuit) QuitController.isAllowToQuit = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        Application.Quit();
    }


    public static string genGameId()
    {
        return Guid.NewGuid().ToString("N");
    }



    public static Task<Texture2D> getRemoteTexture(string url)
    {
        NetworkGuard.Default.RecordBlocked(
            string.IsNullOrEmpty(url) ? "Common.getRemoteTexture" : url,
            "Remote texture download disabled in offline mode");
        return Task.FromResult<Texture2D>(null);
    }

    public static string md5Hash(string input)
    {
        using var md5Hash = MD5.Create();
        var data = md5Hash.ComputeHash(Encoding.UTF8.GetBytes(input));
        var sBuilder = new StringBuilder();

        for (var i = 0; i < data.Length; i++)
        {
            sBuilder.Append(data[i].ToString("x2"));
        }

        return sBuilder.ToString();
    }

    public static string GetCodeName(string prefix, int index)
    {
        return $"{prefix}-{index:00}";
    }

    public static IEnumerator delayCoroutine(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
        yield return action;
    }

    public static IEnumerator delayCoroutine(float delay, Func<Task> action)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
        yield return action;
    }
     public static IEnumerator delayCoroutineFrom(float startTime,float delay, Action action)
    {
       float elapsedTime = 0f;

        while (elapsedTime < delay)
        {
            elapsedTime = Time.time - startTime;
            yield return null;
        }
        action?.Invoke();
    } 

    public static IEnumerator checkInternetConnection(Action<bool> action, float timeout = 8f)
    {
        action?.Invoke(true);
        yield break;
    }



    public static Task<bool> CheckInternetConnectionAsync(float timeout = 5f)
    {
        return Task.FromResult(true);
    }

    private static Task<bool> PingServerAsync(string ipAddress, float timeout)
    {
        return Task.FromResult(true);
    }

    private static Task<bool> CheckServerReachabilityAsync(string url, float timeout)
    {
        return Task.FromResult(true);
    }



    public static T Clone<T>(T source)
    {
        var serialized = JsonConvert.SerializeObject(source);
        return JsonConvert.DeserializeObject<T>(serialized);
    }

    public static void ResetGameConfig()
    {
        gameConfig = new GameConfig();
    }


    public static IEnumerator IntervalCoroutine(Action cb, float delay)
    {
        while (true)
        {
            cb?.Invoke();
            yield return new WaitForSeconds(delay);
            if (Logger.EnableVerboseLogs) Debug.Log("Repeat");
        }
    }



    public static bool HasJson(string path)
    {
        var filePath = Path.Combine(Application.persistentDataPath, path);
        return File.Exists(filePath);
    }

    public static T LoadAdvJson<T>(string path, bool isExternal, bool useJsonConvert, bool shouldReplaceDefault = true)
    {
        var content = "";

        if (isExternal) content = LoadExternalJson(path, shouldReplaceDefault);
        else
        {
            var jsonFile = Resources.Load(path) as TextAsset;
            content = jsonFile.text;
        }

        return useJsonConvert
            ? JsonConvert.DeserializeObject<T>(content)
            //not support JsonProperty
            : JsonUtility.FromJson<T>(content);
    }

    public static string LoadExternalJson(string path, bool shouldReplaceDefault = true)
    {
        var content = "";
        var finalJsonFile = path;
        if (shouldReplaceDefault)
        {
            var jsonFile = Resources.Load(path) as TextAsset;
            content = jsonFile.text;
            finalJsonFile = $"{path.Replace("/", "_")}.json";
        }
        content = readLog(finalJsonFile, content);
        return content;
    }


    private static string GetArg(string name)
    {
        var args = System.Environment.GetCommandLineArgs();
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == name && args.Length > i + 1)
            {
                return args[i + 1];
            }
        }
        return null;
    }
    public static async Task<bool> UpdateXp(string action, Dictionary<string, object> metadata)
    {
        try
        {
            await ServerController.Instance.RpcClient.UpdateXp(Common.gameConfig.Session, action, metadata);
            var level = Common.gameConfig.Owner.wallet.level;
            await GQLController.Instance.ReloadOwner();
            if (level != Common.gameConfig.Owner.wallet.level)
            {
                await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
                await GameStorage.ReloadResourceByCategory(ResourceCategories.MainHall);

                // await GameStorage.GetMyMainHal(true);
                // await GameStorage.ReloadResourceByCategory(ResourceCategories.BuildingOnMap);
            }

            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }

        return false;
    }


    private const float ClearCacheCooldownSeconds = 30f;
    private static float _lastClearCacheTime = -ClearCacheCooldownSeconds;
    private static AsyncOperation _unloadUnusedAssetsOp;

    public static void ClearCache()
    {
        var now = Time.realtimeSinceStartup;
        if (now - _lastClearCacheTime < ClearCacheCooldownSeconds) return;
        if (_unloadUnusedAssetsOp != null && !_unloadUnusedAssetsOp.isDone) return;
        _lastClearCacheTime = now;
        _unloadUnusedAssetsOp = Resources.UnloadUnusedAssets();
    }

    public static async Task<PlayerCampaignModeData> GetPlayerData()
    {
        try
        {
            var storageData = await GQLController.Instance.LoadStorage("campaign", "data", Common.gameConfig.Owner.id);
            var playerData = storageData.data.ToObject<PlayerCampaignModeData>();
            return playerData;

        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return null;
    }

    public static async Task<RpcResourceOnTask> GetProductEstimateStat(
        string userResourceId,
        string property,
        IEnumerable<string> units)
    {
        RpcResourceOnTask resourceStat = null;

        try
        {
            var rs = await ServerController.Instance.RpcClient.EstimateStat(
                Common.gameConfig.Session,
                userResourceId,
                property,
                units
            );

            if (rs != null)
            {
                resourceStat = rs;
            }
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return resourceStat;
    }



    public static async void SetSystemLanguage(string langCode)
    {
        print($"SetSystemLanguage {langCode}");

        await UniTask.WaitUntil(() => LocalizationSettings.AvailableLocales.Locales.Count > 0);

        foreach (var item in LocalizationSettings.AvailableLocales.Locales)
        {
            print($"SetSystemLanguage > item: {item}");
            if (item.Identifier.Code != langCode.Trim().ToLower()) continue;
            LocalizationSettings.SelectedLocale = item;
            print($"SetSystemLanguage {langCode}");
            break;
        }
    }


    public static Dictionary<string, int> GetSettingsBasedOnDevice()
    {
        var systemMemorySize = SystemInfo.systemMemorySize;
        var processorCount = SystemInfo.processorCount;
        var processorType = SystemInfo.processorType;

        if (Logger.EnableVerboseLogs)
        {
            Debug.Log($"System Memory: {systemMemorySize} MB");
            Debug.Log($"Processor Count: {processorCount}");
            Debug.Log($"Processor Type: {processorType}");
        }

        var deviceSettings = new Dictionary<string, int>();

        // Determine frame rate and resolution based on RAM and CPU
        if (systemMemorySize >= 8000 && processorCount >= 8)
        {
            // High-end device
            deviceSettings["max_frame_rate"] = 60;
            // QHD resolution
            deviceSettings["max_width"] = 2560;
            deviceSettings["max_height"] = 1440;
            deviceSettings["graphic"] = 1; //best
        }
        else if (systemMemorySize >= 6000 && processorCount >= 6)
        {
            // Upper mid-range device
            // High-end device
            deviceSettings["max_frame_rate"] = 60;
            // Full HD resolution
            deviceSettings["max_width"] = 1920;
            deviceSettings["max_height"] = 1080;
            deviceSettings["graphic"] = 1; //best
        }
        else if (systemMemorySize >= 4000 && processorCount >= 4)
        {
            // Mid-range device
            deviceSettings["max_frame_rate"] = 40;
            // QHD resolution
            deviceSettings["max_width"] = 1280;
            deviceSettings["max_height"] = 720;
            deviceSettings["graphic"] = 0; //normal
        }
        else
        {
            // Low-end device
            deviceSettings["max_frame_rate"] = 30;
            // FWVGA resolution
            deviceSettings["max_width"] = 854;
            deviceSettings["max_height"] = 480;
            deviceSettings["graphic"] = 0; //normal
        }

        print(Common.objectToJson(deviceSettings));

        return deviceSettings;
    }


    private GameObject modalNotiInternet = null;
    public static async Task<bool> RetryConnectInternet(GameScenes scene, Action actionOk = null, bool isShowModal = false)
    {
        Debug.LogWarning("CHECK CONNECT INTERNET");
        if (!await CheckInternetConnectionAsync())
        {

            ModalController.Instance.ShowAlert(LanguageKeys.LoginDialogErrorSessionExpiredTitle.Text(),
                LanguageKeys.ErrorNoInternet.Text(), okText: LanguageKeys.CommonOkBtn.Text(), onOk:
                async () =>
                {

                    await GQLController.Instance.Logout(ClearDataLogin: false);
                    UnityThread.executeInLateUpdate(() => LoadScene(GameScenes.SplashScene, onAfterLoad: () =>
                    {
                        actionOk?.Invoke();
                    }));


                }, shouldAnimate: false);
            return true;
        }

        return false;
    }
    public static bool IsRunningOnPC()
    {
        return Application.platform == RuntimePlatform.WindowsPlayer ||
               Application.platform == RuntimePlatform.OSXPlayer ||
               Application.platform == RuntimePlatform.LinuxPlayer ||
               Application.platform == RuntimePlatform.WindowsEditor; // Bao gồm khi chạy trong Unity Editor trên PC
    }

}
