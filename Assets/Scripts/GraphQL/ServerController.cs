using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HaremSeeker.Contracts;
using HaremSeeker.Core.State;
using HaremSeeker.Offline;
using UnityEngine;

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
    public RpcClient Rpc;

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
        Rpc = null;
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
        Rpc = null;

        _backend = new OfflineBackendFactory().Create(backendMode);
        Client = _backend.Client;

        if (_backend is OfflineGameBackend offline)
        {
            Rpc = offline.RawRpcClient;
            Rpc.handleErrorAction = HandleRpcError;
        }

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

    public static string Host => "localhost-offline";
}
