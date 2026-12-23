namespace HaremSeeker.Contracts
{
    public interface IBackendFactory
    {
        IGameBackend Create(BackendMode mode, RemoteBackendOptions remoteOptions = null);
    }
}
