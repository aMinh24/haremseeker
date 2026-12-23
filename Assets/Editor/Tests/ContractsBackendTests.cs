using System;
using System.IO;
using System.Threading.Tasks;
using HaremSeeker.Contracts;
using HaremSeeker.Core.State;
using HaremSeeker.Offline;
using NUnit.Framework;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class ContractsBackendTests
    {
        private string _tempDir;
        private OfflineStorageRepository _storage;
        private OfflineAuthProvider _auth;
        private OfflineNetworkGuard _guard;
        private GameStateManager _stateManager;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "HaremSeeker_ContractsTests_" + Guid.NewGuid().ToString("N"));
            _storage = new OfflineStorageRepository(_tempDir);
            _auth = new OfflineAuthProvider(_storage);
            _guard = new OfflineNetworkGuard();
            _stateManager = new GameStateManager();
        }

        [TearDown]
        public void TearDown()
        {
            _stateManager?.ResetForTest();
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                try
                {
                    Directory.Delete(_tempDir, true);
                }
                catch
                {
                    // Best-effort temp cleanup.
                }
            }
        }

        private static T AwaitWithTimeout<T>(Task<T> task, int timeoutMs = 5000)
        {
            var done = Task.WhenAny(task, Task.Delay(timeoutMs)).GetAwaiter().GetResult();
            Assert.IsTrue(ReferenceEquals(done, task), $"Async task timed out after {timeoutMs} ms.");
            return task.GetAwaiter().GetResult();
        }

        [Test]
        public void RemoteBackendStub_ReturnsRemoteMode_AndThrowsExplicitNotSupported()
        {
            var factory = new OfflineBackendFactory();
            using var backend = factory.Create(BackendMode.Remote, new RemoteBackendOptions { EndpointUrl = "" });

            Assert.AreEqual(BackendMode.Remote, backend.Mode);
            Assert.IsInstanceOf<RemoteBackendStub>(backend);
            Assert.Throws<NotSupportedException>(() => { _ = backend.Client; });
            Assert.Throws<NotSupportedException>(() => { _ = backend.Socket; });
            Assert.Throws<NotSupportedException>(() => { _ = backend.Rpc; });
            Assert.Throws<NotSupportedException>(() => { _ = backend.StateReader; });
        }

        [Test]
        public void OfflineBackendFactory_CreatesOfflineBackend_AndSuppressesDoubleNotifications()
        {
            var factory = new OfflineBackendFactory();
            using var backend = factory.Create(BackendMode.Offline);

            Assert.AreEqual(BackendMode.Offline, backend.Mode);
            Assert.IsInstanceOf<OfflineGameBackend>(backend);
            Assert.IsInstanceOf<RpcDomainEventProxy>(backend.Rpc);
            Assert.IsNotNull(backend.StateReader);

            var offline = (OfflineGameBackend)backend;
            Assert.IsTrue(offline.RawRpcClient.Router.SuppressDirectDomainNotifications,
                "OfflineBackendFactory must suppress direct router notifications when wrapped by RpcDomainEventProxy.");
        }

        [Test]
        public void RpcDomainEventProxy_EmitsDomainChangedExactlyOncePerMutation()
        {
            var client = new Client(_storage, _auth, _guard);
            var rawRpc = client.NewRpcClient();
            rawRpc.Router.SuppressDirectDomainNotifications = true;

            int notifyCount = 0;
            string lastDomain = null;
            string lastReason = null;

            var proxy = new RpcDomainEventProxy(rawRpc, (domain, reason) =>
            {
                notifyCount++;
                lastDomain = domain;
                lastReason = reason;
            });

            var session = _auth.GetSession();
            var serverInfo = AwaitWithTimeout(proxy.GetServerInfo());
            Assert.IsNotNull(serverInfo);
            Assert.AreEqual(0, notifyCount, "Read-only RPCs must not emit domain changes.");

            var granted = AwaitWithTimeout(proxy.DevGrantFullPack(session));
            Assert.IsTrue(granted);
            Assert.GreaterOrEqual(notifyCount, 1);
            Assert.AreEqual(0, proxy.InFlightMutationCount, "In-flight count must return to 0 after completion.");
            Assert.IsFalse(proxy.IsRpcInFlight("DevGrantFullPack"));

            // Verify single domain emission on a single-domain mutation
            notifyCount = 0;
            var renamed = AwaitWithTimeout(proxy.UpdateAccountInfo(session, "TestSeeker", "0", "0"));
            Assert.IsTrue(renamed);
            Assert.AreEqual(1, notifyCount, "Single-domain mutation must emit OnDomainChanged exactly once.");
            Assert.AreEqual("profile", lastDomain);
            Assert.AreEqual("UpdateAccountInfo", lastReason);
        }

        [Test]
        public void GameStateReader_MatchesOfflineStorageRepositorySnapshotExactly()
        {
            var state = _storage.LoadOrCreateState();
            _storage.SaveState(state);

            var reader = new OfflineGameStateReader(_storage);
            var viaReader = _stateManager.CaptureSnapshot(reader);
            var viaRepo = _stateManager.CaptureSnapshot(_storage);

            Assert.AreEqual(viaRepo.Economy.Gold, viaReader.Economy.Gold);
            Assert.AreEqual(viaRepo.Economy.Crystal, viaReader.Economy.Crystal);
            Assert.AreEqual(viaRepo.Roster.UnitCount, viaReader.Roster.UnitCount);
            Assert.AreEqual(viaRepo.Base.BuildingCount, viaReader.Base.BuildingCount);
            Assert.AreEqual(viaRepo.Modes.WaveDefenseMaxWave, viaReader.Modes.WaveDefenseMaxWave);
            Assert.AreEqual(viaRepo.Campaign.ClearedStageCount, viaReader.Campaign.ClearedStageCount);
            Assert.AreEqual(viaRepo.Roguelike.TotalRuns, viaReader.Roguelike.TotalRuns);

            _stateManager.SetStateReader(reader);
            var viaRegistered = _stateManager.CaptureSnapshot();
            Assert.AreEqual(viaRepo.Economy.Gold, viaRegistered.Economy.Gold);
        }
    }
}
