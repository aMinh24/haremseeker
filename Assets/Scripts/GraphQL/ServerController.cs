using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using HaremSeeker.Contracts;
using HaremSeeker.Core.Assets;
using HaremSeeker.Core.State;
using HaremSeeker.Offline;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ServerController : MonoBehaviour
{
    private static readonly object Lock = new object();
    private static ServerController _instance;
    public static bool IsDevServer = true;

    [SerializeField] private BackendMode backendMode = BackendMode.Offline;

    public delegate void SocketStateChangedDelegate(bool isSocketConnected);
    private readonly List<SocketStateChangedDelegate> socketStateChangedDelegates = new List<SocketStateChangedDelegate>();

    private IGameBackend _backend;

    public static ServerController Instance
    {
        get
        {
            lock (Lock)
            {
                return _instance;
            }
        }
    }

    public BackendMode ActiveBackendMode => _backend?.Mode ?? backendMode;
    public IRpcClient RpcClient => _backend?.Rpc;

    public IClient Client;
    public ISocket Socket;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;

        DontDestroyOnLoad(gameObject);
        Init();
    }

    private void OnDestroy()
    {
        if (Socket != null)
        {
            Socket.Closed -= SocketOnClosed;
            Socket.Connected -= SocketOnConnected;
            if (_backend == null && Socket.IsConnected)
            {
                Socket.CloseAsync();
            }
        }

        _backend?.Dispose();
        _backend = null;
        Socket = null;
        Client = null;
    }

    public void Init()
    {
        StartServer(true);
    }

    public void StartProductServer()
    {
        StartServer(false);
    }

    private void StartServer(bool _isDevServer)
    {
        IsDevServer = _isDevServer;

        if (Socket != null)
        {
            Socket.Closed -= SocketOnClosed;
            Socket.Connected -= SocketOnConnected;
            if (_backend == null && Socket.IsConnected)
            {
                Socket.CloseAsync();
            }
        }

        _backend?.Dispose();
        _backend = null;
        Client = null;
        Socket = null;

        _backend = new OfflineBackendFactory().Create(backendMode);
        Client = _backend.Client;

        RpcClient.ErrorHandler = HandleRpcError;

        Socket = _backend.Socket;
        Socket.Closed += SocketOnClosed;
        Socket.Connected += SocketOnConnected;

        GameStateManager.Instance?.SetStateReader(_backend.StateReader);
    }

    private void HandleRpcError(Exception e)
    {
        if (e == null) return;
#if UNITY_EDITOR
        Logger.Exception(e);
#else
        Debug.LogError(e.Message);
#endif
        throw e;
    }

    private void SocketOnConnected()
    {
        foreach (var item in socketStateChangedDelegates)
        {
            item?.Invoke(true);
        }
    }

    private void SocketOnClosed()
    {
        foreach (var item in socketStateChangedDelegates)
        {
            item?.Invoke(false);
        }
    }

    public void AddSocketStageChangedEvent(SocketStateChangedDelegate action)
    {
        if (action == null || socketStateChangedDelegates.Contains(action)) return;
        socketStateChangedDelegates.Add(action);
    }

    public void RemoveSocketStageChangedEvent(SocketStateChangedDelegate action)
    {
        if (action == null || !socketStateChangedDelegates.Contains(action)) return;
        socketStateChangedDelegates.Remove(action);
    }

    public async void CleanUp()
    {
        if (_instance?.Socket != null)
        {
            await _instance.Socket.CloseAsync();
            _instance.Socket.Closed -= SocketOnClosed;
            _instance.Socket.Connected -= SocketOnConnected;
        }
    }

    /// <summary>
    /// Wipes all offline JSON saves, PlayerPrefs, cached modals/assets, and runtime state,
    /// then reloads SplashScene for a clean fresh-tutorial boot.
    /// </summary>
    public void ClearAllOfflineDataAndRestart()
    {
        try
        {
            OfflineStorageRepository.Default.ResetAllToFreshDefaults();

            var recordsDir = Path.Combine(Application.persistentDataPath, "Records");
            if (Directory.Exists(recordsDir))
            {
                try
                {
                    var recordFiles = Directory.GetFiles(recordsDir, "*.json");
                    for (var i = 0; i < recordFiles.Length; i++)
                    {
                        try { File.Delete(recordFiles[i]); } catch { }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ServerController] Failed to clean Records dir: {ex.Message}");
                }
            }

            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            JobController.Instance?.CleanUp();
            ModalController.Instance?.CleanUp();
            ModalController.Instance?.ClearLoading();
            HaremSeeker.Core.UI.UIManager.Instance.ClearAll();
            HaremSeeker.Core.UI.UIManager.Instance.PurgeAllCachedPrefabs();

            if (BaseTutorialController.Instance != null)
            {
                Destroy(BaseTutorialController.Instance.gameObject);
            }
            if (dnntung.Tutorial.TutorialSignalHandler.Instance != null)
            {
                Destroy(dnntung.Tutorial.TutorialSignalHandler.Instance.gameObject);
            }

            if (QuitController.Instance != null)
            {
                QuitController.Instance.OverridingSceneController = null;
                QuitController.Instance.ResetDialog();
            }

            BaseSceneHost.ForceClearState();
            MainScreenControllers.PurgeCachedModals();
            AssetService.Instance.PurgeAll();
            GameStorage.ResetDirtyTracking();

            Common.ResetGameConfig();
            Common.SceneLoader.ResetForFullRestart();
            Common.lastLoadedGameScene = GameScenes.SplashScene;
            Common.gameConfig.isGameLoaded = false;
            Common.gameConfig.Owner = null;

            if (GQLController.Instance != null)
            {
                var loadedProp = typeof(GQLController).GetProperty(
                    nameof(GQLController.IsUserDataLoaded),
                    BindingFlags.Instance | BindingFlags.Public);
                loadedProp?.SetValue(GQLController.Instance, false);
            }

            Init();
            Time.timeScale = 1f;

            SceneManager.LoadScene("SplashScene", LoadSceneMode.Single);
        }
        catch (Exception e)
        {
            Debug.LogError($"[ServerController] ClearAllOfflineDataAndRestart failed: {e}");
        }
    }

    public static string Host => "localhost-offline";
}
