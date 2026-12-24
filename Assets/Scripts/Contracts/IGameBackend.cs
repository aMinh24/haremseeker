using System;

namespace HaremSeeker.Contracts
{
    public interface IGameBackend : IDisposable
    {
        BackendMode Mode { get; }
        IClient Client { get; }
        ISocket Socket { get; }
        IRpcClient Rpc { get; }
        IGameStateReader StateReader { get; }
    }
}
