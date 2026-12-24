using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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

        private OfflineGameBackend CreateIsolatedOfflineBackend()
        {
            var client = new Client(_storage, _auth, _guard);
            var socket = client.NewSocket();
            var rawRpc = client.NewOfflineRpcClient();
            rawRpc.Router.SuppressDirectDomainNotifications = true;

            var rpcProxy = new RpcDomainEventProxy(rawRpc);
            var proxiedLegacyRpc = new RpcClient(client, rawRpc.Router, rpcProxy);
            var stateReader = new OfflineGameStateReader(_storage);

            return new OfflineGameBackend(client, socket, rawRpc, rpcProxy, stateReader, proxiedLegacyRpc);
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
            Assert.IsNotNull(offline.ProxiedRpcClient,
                "OfflineGameBackend must expose ProxiedRpcClient for legacy ServerController.RpcClient callers.");
            Assert.IsFalse(ReferenceEquals(offline.ProxiedRpcClient, offline.RawRpcClient),
                "ProxiedRpcClient must be distinct from the raw inner RpcClient.");
            Assert.IsTrue(ReferenceEquals(offline.ProxiedRpcClient.Router, offline.RawRpcClient.Router),
                "ProxiedRpcClient must preserve access to the underlying OfflineRpcRouter.");
            Assert.IsTrue(offline.RawRpcClient.Router.SuppressDirectDomainNotifications,
                "OfflineBackendFactory must suppress direct router notifications when wrapped by RpcDomainEventProxy.");

            int handled = 0;
            Exception received = null;
            Action<Exception> handler = e =>
            {
                handled++;
                received = e;
            };
            var sentinel = new InvalidOperationException("rpc-error");

            backend.Rpc.ErrorHandler = handler;
            Assert.IsNotNull(offline.ProxiedRpcClient.ErrorHandler);
            offline.ProxiedRpcClient.ErrorHandler(sentinel);
            Assert.AreEqual(1, handled, "Setting ErrorHandler via IRpcClient must forward to ProxiedRpcClient without double-wrapping.");
            Assert.AreSame(sentinel, received);

            handled = 0;
            received = null;
            offline.ProxiedRpcClient.ErrorHandler = handler;
            Assert.IsNotNull(offline.ProxiedRpcClient.handleErrorAction,
                "Setting ErrorHandler on ProxiedRpcClient must keep handleErrorAction synced.");
            backend.Rpc.ErrorHandler(sentinel);
            Assert.AreEqual(1, handled, "Setting ErrorHandler via ProxiedRpcClient must forward to IRpcClient without double-wrapping.");
            Assert.AreSame(sentinel, received);

            offline.ProxiedRpcClient.ErrorHandler = null;
            Assert.IsNull(backend.Rpc.ErrorHandler);
            Assert.IsNull(offline.ProxiedRpcClient.handleErrorAction);
        }

        [Test]
        public void RpcDomainEventProxy_EmitsDomainChangedExactlyOncePerMutation()
        {
            var client = new Client(_storage, _auth, _guard);
            var rawRpc = client.NewOfflineRpcClient();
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

        [Test]
        public void ProxiedRpcClient_EmitsGameStateManagerDomainChangedExactlyOncePerMutation()
        {
            using var offline = CreateIsolatedOfflineBackend();
            var session = _auth.GetSession();

            int notifyCount = 0;
            string lastDomain = null;
            string lastReason = null;
            Action<string, string> handler = (domain, reason) =>
            {
                notifyCount++;
                lastDomain = domain;
                lastReason = reason;
            };

            GameStateManager.Instance.OnDomainChanged += handler;
            try
            {
                var updated = AwaitWithTimeout(offline.ProxiedRpcClient.UpdateAccountInfo(session, "ProxiedSeeker", "0", "0"));
                Assert.IsTrue(updated);
                Assert.AreEqual(1, notifyCount, "Mutating RPC via ProxiedRpcClient must emit OnDomainChanged exactly once.");
                Assert.AreEqual("profile", lastDomain);
                Assert.AreEqual("UpdateAccountInfo", lastReason);
            }
            finally
            {
                GameStateManager.Instance.OnDomainChanged -= handler;
            }
        }

        [Test]
        public void BackendRpc_EmitsGameStateManagerDomainChangedExactlyOncePerMutation()
        {
            using IGameBackend backend = CreateIsolatedOfflineBackend();
            var session = _auth.GetSession();

            int notifyCount = 0;
            string lastDomain = null;
            string lastReason = null;
            Action<string, string> handler = (domain, reason) =>
            {
                notifyCount++;
                lastDomain = domain;
                lastReason = reason;
            };

            GameStateManager.Instance.OnDomainChanged += handler;
            try
            {
                var updated = AwaitWithTimeout(backend.Rpc.UpdateAccountInfo(session, "BackendRpcSeeker", "0", "0"));
                Assert.IsTrue(updated);
                Assert.AreEqual(1, notifyCount, "Mutating RPC via backend.Rpc must emit OnDomainChanged exactly once.");
                Assert.AreEqual("profile", lastDomain);
                Assert.AreEqual("UpdateAccountInfo", lastReason);
            }
            finally
            {
                GameStateManager.Instance.OnDomainChanged -= handler;
            }
        }

        [Test]
        public void ProxiedRpcClient_Mutation_MarksGameStorageDirtyCategories()
        {
            using var offline = CreateIsolatedOfflineBackend();
            var session = _auth.GetSession();

            var ensureHook = typeof(GameStorage).GetMethod(
                "EnsureDomainHookRegistered",
                BindingFlags.Static | BindingFlags.NonPublic);
            var dirtyField = typeof(GameStorage).GetField(
                "_dirtyCategories",
                BindingFlags.Static | BindingFlags.NonPublic);

            Assert.IsNotNull(ensureHook, "Expected GameStorage.EnsureDomainHookRegistered to exist.");
            Assert.IsNotNull(dirtyField, "Expected GameStorage._dirtyCategories to exist.");

            GameStorage.ResetDirtyTracking();
            try
            {
                ensureHook.Invoke(null, null);
                var dirtyCategories = dirtyField.GetValue(null) as HashSet<ResourceCategories>;
                Assert.IsNotNull(dirtyCategories);
                Assert.AreEqual(0, dirtyCategories.Count, "Dirty categories must start empty after ResetDirtyTracking.");

                var updated = AwaitWithTimeout(offline.ProxiedRpcClient.UpdateAccountInfo(session, "DirtyCheckSeeker", "0", "0"));
                Assert.IsTrue(updated);
                Assert.IsTrue(dirtyCategories.Contains(ResourceCategories.UserInfo),
                    "UpdateAccountInfo via ProxiedRpcClient must mark ResourceCategories.UserInfo dirty.");

                var claim = AwaitWithTimeout(offline.ProxiedRpcClient.ClaimRoguelikeRunReward(session, "dirty-run-1", 2, 1.0f, true));
                Assert.IsNotNull(claim);
                Assert.IsTrue(claim.Claimed);
                Assert.IsTrue(dirtyCategories.Contains(ResourceCategories.Resource),
                    "ClaimRoguelikeRunReward via ProxiedRpcClient must mark ResourceCategories.Resource dirty.");
                Assert.IsTrue(dirtyCategories.Contains(ResourceCategories.MainHall),
                    "ClaimRoguelikeRunReward via ProxiedRpcClient must mark ResourceCategories.MainHall dirty.");
            }
            finally
            {
                GameStorage.ResetDirtyTracking();
            }
        }

        [Test]
        public void RpcDomainEventProxy_ClaimRoguelikeRunReward_EmitsRoguelikeDomainOnce()
        {
            var client = new Client(_storage, _auth, _guard);
            var rawRpc = client.NewOfflineRpcClient();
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
            var claim = AwaitWithTimeout(proxy.ClaimRoguelikeRunReward(session, "proxy-run-1", 2, 1.5f, true));

            Assert.IsNotNull(claim);
            Assert.IsTrue(claim.Claimed);
            Assert.AreEqual(1, notifyCount, "ClaimRoguelikeRunReward must emit domain change exactly once.");
            Assert.AreEqual("roguelike", lastDomain);
            Assert.AreEqual("ClaimRoguelikeRunReward", lastReason);
            Assert.AreEqual(0, proxy.InFlightMutationCount, "In-flight count must return to 0 after completion.");
            Assert.IsFalse(proxy.IsRpcInFlight("ClaimRoguelikeRunReward"));
        }

        [Test]
        public void RpcDomainEventProxy_ClaimRoguelikeNodeReward_And_DevGetResourceSnapshot_ForwardCleanly()
        {
            var client = new Client(_storage, _auth, _guard);
            var rawRpc = client.NewOfflineRpcClient();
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
            var first = AwaitWithTimeout(proxy.ClaimRoguelikeNodeReward(session, "node-run-1", "n-1", "obol", null, 15));
            Assert.IsNotNull(first);
            Assert.IsTrue(first.Claimed);
            Assert.AreEqual(1, notifyCount);
            Assert.AreEqual("roguelike", lastDomain);
            Assert.AreEqual("ClaimRoguelikeNodeReward", lastReason);

            var duplicate = AwaitWithTimeout(proxy.ClaimRoguelikeNodeReward(session, "node-run-1", "n-1", "obol", null, 15));
            Assert.IsNotNull(duplicate);
            Assert.IsFalse(duplicate.Claimed);
            Assert.IsTrue(duplicate.AlreadyClaimed);
            Assert.AreEqual(1, notifyCount, "Already-claimed node reward must not emit a duplicate domain notification.");

            var snapshot = proxy.DevGetResourceSnapshot(out var heroLv, out _, out _, out _, out _);
            Assert.IsNotNull(snapshot);
            Assert.GreaterOrEqual(heroLv, 1);
            Assert.AreEqual(1, notifyCount, "Read-only DevGetResourceSnapshot must not emit a domain notification.");
        }

        [Test]
        public void NetworkGuard_BindsOfflineGuard_AndServerControllerExposesOnlyRpcClient()
        {
            NetworkGuard.ResetForTest();
            try
            {
                Assert.IsNotNull(NetworkGuard.Default);
                NetworkGuard.Default.RecordBlocked("NoOpProbe");
                Assert.AreEqual(0, NetworkGuard.Default.BlockedCount, "Default unbound NetworkGuard must be a no-op.");

                var factory = new OfflineBackendFactory();
                using var backend = factory.Create(BackendMode.Offline);
                Assert.AreSame(OfflineNetworkGuard.Default, NetworkGuard.Default,
                    "OfflineBackendFactory must bind OfflineNetworkGuard.Default to NetworkGuard.Default.");
            }
            finally
            {
                NetworkGuard.ResetForTest();
            }

            Assert.IsNull(typeof(ServerController).GetField("Rpc", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                "Legacy ServerController.Rpc field must be removed.");
            Assert.IsNull(typeof(ServerController).GetProperty("Rpc", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                "Legacy ServerController.Rpc property must not exist.");
            var rpcClientProp = typeof(ServerController).GetProperty("RpcClient", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(rpcClientProp, "ServerController.RpcClient property must exist.");
            Assert.AreEqual(typeof(IRpcClient), rpcClientProp.PropertyType);
        }
    }
}
