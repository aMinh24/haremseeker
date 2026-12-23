namespace HaremSeeker.Contracts
{
    public enum BackendMode
    {
        Offline = 0,
        Remote = 1
    }

    public sealed class RemoteBackendOptions
    {
        public string EndpointUrl;
        public string ApiKey;
        public int TimeoutSeconds = 15;
    }
}
