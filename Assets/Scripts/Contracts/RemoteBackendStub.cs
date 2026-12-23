using System;
using HaremSeeker.Offline;

namespace HaremSeeker.Contracts
{
    /// <summary>
    /// Placeholder backend returned for BackendMode.Remote until a real HTTP/WebSocket backend is configured.
    /// Performs zero network calls and fails fast with a clear NotSupportedException on access.
    /// </summary>
    public sealed class RemoteBackendStub : IGameBackend
    {
        private const string NotConfiguredMessage =
            "Remote backend endpoint not configured yet. Configure RemoteBackendOptions or switch BackendMode.Offline.";

        public RemoteBackendOptions Options { get; }

        public RemoteBackendStub(RemoteBackendOptions options = null)
        {
            Options = options;
        }

        public BackendMode Mode => BackendMode.Remote;

        public IClient Client => throw CreateNotSupported();
        public ISocket Socket => throw CreateNotSupported();
        public IRpcClient Rpc => throw CreateNotSupported();
        public IGameStateReader StateReader => throw CreateNotSupported();

        public void EnsureConfigured()
        {
            throw CreateNotSupported();
        }

        public void Dispose()
        {
        }

        private static NotSupportedException CreateNotSupported()
        {
            return new NotSupportedException(NotConfiguredMessage);
        }
    }
}
