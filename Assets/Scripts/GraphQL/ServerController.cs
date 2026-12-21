using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Nakama;
using UnityEngine;

public class ServerController : MonoBehaviour
{

    private static readonly object Lock = new object();
    private static ServerController _instance;
    public static bool IsDevServer = true;
    
    public delegate void SocketStateChangedDelegate(bool isSocketConnected);
    private List<SocketStateChangedDelegate> socketStateChangedDelegates = new List<SocketStateChangedDelegate>();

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
        else
        {
            _instance = this;
        }
        
        DontDestroyOnLoad(gameObject);
        Init();
    }

    private void OnDestroy() {
        if (Socket is not null && Socket.IsConnected)
        {
            Socket.CloseAsync();
            Client = null;
        }
    }

    public void Init()
    {
        
#if UNITY_EDITOR
        IsDevServer = true;
#endif
        
        StartServer(IsDevServer);
    }

    public void StartProductServer()
    {
#if UNITY_EDITOR
        StartServer(false);
#endif
    }

    private void StartServer(bool _isDevServer)
    {
        IsDevServer = _isDevServer;
        
        var host = Host;
        
        print(host);
        
        if (Socket is not null && Socket.IsConnected)
        {
            Socket.Closed -= SocketOnClosed;
            Socket.Connected -= SocketOnConnected;
            Socket.CloseAsync();
            Client = null;
        }
        
        Client = new Client("https", host, 443, "L![%b+v]qE@8&*]=");

        Rpc = Client.NewRpcClient();
        Rpc.handleErrorAction = HandleRpcError;
        
        
        Socket = Client.NewSocket();
        Socket.Closed += SocketOnClosed;
        Socket.Connected += SocketOnConnected;

        IsDevServer = _isDevServer;
    }

    private void HandleRpcError(Exception e)
    {
        #if UNITY_EDITOR
                Logger.Exception(e);
        #else
            Debug.LogError(e.Message);
        #endif

        
        
        if (e is not ApiResponseException exception) throw e;
        var errorMsg = exception.Message.ToLower();
        if (exception.StatusCode != 401 || (!errorMsg.Contains("token") && !errorMsg.Contains("expire"))) throw exception;

        Logger.Info("Rpc failed","Redirecting");
        Common.gameConfig.Session = null;
        Common.LoadScene(GameScenes.Login, new RSLoadSceneData(){ initLoginData = new RSInitLoginData() { tokenExpired = true } });
    }

    private void SocketOnConnected()
    {
        print("SocketOnConnected");
        
        foreach (var item in socketStateChangedDelegates)
        {
            item.Invoke(true);
        }
    }

    private async void SocketOnClosed()
    {
        print("SocketOnClosed");
        
        foreach (var item in socketStateChangedDelegates)
        {
            item.Invoke(false);
        }
        
        while (!Socket.IsConnected)
        {
            try
            {
                await Client.GetAccountAsync(Common.gameConfig.Session);
            }
            catch (Exception)
            {
                print("No internet");
                await Task.Delay(1000);
                
                if (!Application.isEditor && Application.isPlaying)
                {
                    continue;
                }
            }

            await Socket.ConnectAsync(Common.gameConfig.Session, true);
            print("socket connecting to server END");
        }
    }
    
    public void AddSocketStageChangedEvent(SocketStateChangedDelegate action)
    {
        if (socketStateChangedDelegates.Contains(action)) return;
        socketStateChangedDelegates.Add(action);
    }
	
    public void RemoveSocketStageChangedEvent(SocketStateChangedDelegate action)
    {
        if (!socketStateChangedDelegates.Contains(action)) return;
        socketStateChangedDelegates.Remove(action);
    }

    public async void CleanUp()
    {
        await _instance?.Socket?.CloseAsync();

        // if (Application.isEditor) return;
        Socket.Closed -= SocketOnClosed;
        Socket.Connected -= SocketOnConnected;
    }
    
    public static string Host => IsDevServer 
        ? "server-dev.runeseeker.com" 
        : "rs-hcm.runeseeker.com";
}