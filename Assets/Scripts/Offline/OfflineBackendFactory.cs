using System;
using HaremSeeker.Contracts;

namespace HaremSeeker.Offline
{
    /// <summary>
    /// Concrete offline IGameBackend retaining RawRpcClient so legacy ServerController.Rpc
    /// callers remain 100% source-compatible while domain events emit once via RpcDomainEventProxy.
    /// </summary>
    public sealed class OfflineGameBackend : IGameBackend
    {
        private bool _disposed;

        public OfflineGameBackend(
            IClient client,
            ISocket socket,
            RpcClient rawRpcClient,
            IRpcClient rpc,
            IGameStateReader stateReader)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
            Socket = socket ?? throw new ArgumentNullException(nameof(socket));
            RawRpcClient = rawRpcClient ?? throw new ArgumentNullException(nameof(rawRpcClient));
            Rpc = rpc ?? throw new ArgumentNullException(nameof(rpc));
            StateReader = stateReader ?? throw new ArgumentNullException(nameof(stateReader));
        }

        public BackendMode Mode => BackendMode.Offline;
        public IClient Client { get; }
        public ISocket Socket { get; }
        public RpcClient RawRpcClient { get; }
        public IRpcClient Rpc { get; }
        public IGameStateReader StateReader { get; }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (Socket != null && Socket.IsConnected)
            {
                _ = Socket.CloseAsync();
            }
        }
    }

    public sealed class OfflineBackendFactory : IBackendFactory
    {
        public IGameBackend Create(BackendMode mode, RemoteBackendOptions remoteOptions = null)
        {
            if (mode == BackendMode.Remote)
            {
                return new RemoteBackendStub(remoteOptions);
            }

            if (mode != BackendMode.Offline)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported backend mode.");
            }

            var storage = OfflineStorageRepository.Default;
            var guard = OfflineNetworkGuard.Default;
            var auth = new OfflineAuthProvider(storage);
            var client = new Client(storage, auth, guard);
            var socket = client.NewSocket();
            var rawRpc = client.NewRpcClient();
            rawRpc.Router.SuppressDirectDomainNotifications = true;

            var rpcProxy = new RpcDomainEventProxy(rawRpc);
            var stateReader = new OfflineGameStateReader(storage);

            return new OfflineGameBackend(client, socket, rawRpc, rpcProxy, stateReader);
        }
    }
}
