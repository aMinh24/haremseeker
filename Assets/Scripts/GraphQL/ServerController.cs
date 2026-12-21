using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using UnityEngine;

public class ServerController : MonoBehaviour
{
    private static readonly object Lock = new object();
    private static ServerController _instance;
    public static bool IsDevServer = true;

    public delegate void SocketStateChangedDelegate(bool isSocketConnected);
    private readonly List<SocketStateChangedDelegate> socketStateChangedDelegates = new List<SocketStateChangedDelegate>();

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
        if (Socket != null && Socket.IsConnected)
        {
            Socket.CloseAsync();
        }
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
            if (Socket.IsConnected)
            {
                Socket.CloseAsync();
            }
        }

        var storage = OfflineStorageRepository.Default;
        var guard = OfflineNetworkGuard.Default;
        var auth = new OfflineAuthProvider(storage);
        var offlineClient = new Client(storage, auth, guard);

        Client = offlineClient;
        Rpc = offlineClient.NewRpcClient();
        Rpc.handleErrorAction = HandleRpcError;

        Socket = offlineClient.NewSocket();
        Socket.Closed += SocketOnClosed;
        Socket.Connected += SocketOnConnected;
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
