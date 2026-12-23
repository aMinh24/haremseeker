using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.Assets;
using NUnit.Framework;
using Spine.Unity;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HaremSeeker.Editor.Tests
{
    [TestFixture]
    public sealed class AssetServiceTests
    {
        private AssetService _service;

        [SetUp]
        public void SetUp()
        {
            _service = AssetService.Instance;
            _service.ResetForTest();
        }

        [TearDown]
        public void TearDown()
        {
            _service.ResetForTest();
        }

        private static T RunSync<T>(UniTask<T> task)
        {
            return task.GetAwaiter().GetResult();
        }

        [Test]
        public void AcquireAndRelease_RefCountsAndZeroLeaks()
        {
            int loadCalls = 0;
            int releaseCalls = 0;
            var dummyObj = new GameObject("TestPrefab_RefCount");
            try
            {
                _service.SetCustomLoaderForTest((key, ct) =>
                {
                    loadCalls++;
                    return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                        (dummyObj, default, () => releaseCalls++));
                });

                var lease1 = RunSync(_service.AcquireAssetAsync<GameObject>("test/prefab_a", AssetLifetimeScope.Manual));
                var lease2 = RunSync(_service.AcquireAssetAsync<GameObject>("test/prefab_a", AssetLifetimeScope.Manual));

                Assert.IsNotNull(lease1);
                Assert.IsNotNull(lease2);
                Assert.AreEqual(dummyObj, lease1.Asset);
                Assert.AreEqual(1, loadCalls, "Second acquire must hit active cache instead of reloading.");
                Assert.AreEqual(1, _service.ActiveAssetHandleCount);
                Assert.AreEqual(1, _service.CacheHits);

                lease1.Dispose();
                lease1.Dispose(); // idempotent
                Assert.AreEqual(0, releaseCalls, "Handle must stay alive while lease2 is still held.");
                Assert.AreEqual(1, _service.ActiveAssetHandleCount);

                lease2.Dispose();
                Assert.AreEqual(1, releaseCalls, "Handle must release once refCount reaches zero.");
                Assert.AreEqual(0, _service.ActiveAssetHandleCount);
                Assert.AreEqual(0, _service.LeakedHandleCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dummyObj);
            }
        }

        [Test]
        public void InFlightDeduplication_SharesSingleLoadAcrossConcurrentRequests()
        {
            int loadCalls = 0;
            int releaseCalls = 0;
            var gate = new UniTaskCompletionSource<(UnityEngine.Object, AsyncOperationHandle, Action)>();
            var dummyObj = new GameObject("TestPrefab_Dedup");
            try
            {
                _service.SetCustomLoaderForTest((key, ct) =>
                {
                    loadCalls++;
                    return gate.Task;
                });

                var t1 = _service.AcquireAssetAsync<GameObject>("test/dedup", AssetLifetimeScope.Manual);
                var t2 = _service.AcquireAssetAsync<GameObject>("test/dedup", AssetLifetimeScope.Manual);

                Assert.AreEqual(1, loadCalls, "Concurrent requests for the same key must share one loader call.");
                Assert.AreEqual(1, _service.InFlightDedupHits);

                gate.TrySetResult((dummyObj, default, () => releaseCalls++));

                var l1 = RunSync(t1);
                var l2 = RunSync(t2);
                Assert.AreEqual(dummyObj, l1.Asset);
                Assert.AreEqual(dummyObj, l2.Asset);

                l1.Dispose();
                Assert.AreEqual(0, releaseCalls);
                l2.Dispose();
                Assert.AreEqual(1, releaseCalls);
                Assert.AreEqual(0, _service.LeakedHandleCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dummyObj);
            }
        }

        [Test]
        public void SpineAssetCache_LruEvictsOldestAndClearsHandles()
        {
            int releaseCount = 0;
            var s1 = ScriptableObject.CreateInstance<SkeletonDataAsset>();
            var s2 = ScriptableObject.CreateInstance<SkeletonDataAsset>();
            var s3 = ScriptableObject.CreateInstance<SkeletonDataAsset>();
            try
            {
                _service.MaxWarmSpines = 2;
                _service.SetCustomLoaderForTest((key, ct) =>
                {
                    SkeletonDataAsset asset = key.Address == "spine/1" ? s1 :
                        key.Address == "spine/2" ? s2 : s3;
                    return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                        (asset, default, () => releaseCount++));
                });

                var l1 = RunSync(_service.AcquireAssetAsync<SkeletonDataAsset>("spine/1", AssetLifetimeScope.Scene));
                var l2 = RunSync(_service.AcquireAssetAsync<SkeletonDataAsset>("spine/2", AssetLifetimeScope.Scene));
                var l3 = RunSync(_service.AcquireAssetAsync<SkeletonDataAsset>("spine/3", AssetLifetimeScope.Scene));
                l1.Dispose();
                l2.Dispose();
                l3.Dispose();

                // Scene scope holds them until ReleaseSceneScope moves them into warm LRU cache
                _service.ReleaseSceneScope();
                Assert.AreEqual(2, _service.WarmSpineCount, "Warm Spine LRU cache must cap at MaxWarmSpines=2.");
                Assert.AreEqual(1, releaseCount, "Oldest spine (spine/1) must be evicted and released.");

                var evicted = _service.EvictWarmSpines(0);
                Assert.AreEqual(2, evicted);
                Assert.AreEqual(0, _service.WarmSpineCount);
                Assert.AreEqual(3, releaseCount, "Evicting all warm Spines must release every handle.");
                Assert.AreEqual(0, _service.ActiveAssetHandleCount);
                Assert.AreEqual(0, _service.LeakedHandleCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(s1);
                UnityEngine.Object.DestroyImmediate(s2);
                UnityEngine.Object.DestroyImmediate(s3);
            }
        }

        [Test]
        public void ReleaseSceneScope_ReleasesSceneAssetsWhileKeepingPersistent()
        {
            int sceneReleased = 0;
            int persistentReleased = 0;
            var sceneObj = new GameObject("SceneFx");
            var persistentObj = new GameObject("PersistentUi");
            try
            {
                _service.SetCustomLoaderForTest((key, ct) =>
                {
                    if (key.Address == "fx/scene")
                    {
                        return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                            (sceneObj, default, () => sceneReleased++));
                    }
                    return UniTask.FromResult<(UnityEngine.Object, AsyncOperationHandle, Action)>(
                        (persistentObj, default, () => persistentReleased++));
                });

                var ls = RunSync(_service.AcquireAssetAsync<GameObject>("fx/scene", AssetLifetimeScope.Scene));
                var lp = RunSync(_service.AcquireAssetAsync<GameObject>("ui/persistent", AssetLifetimeScope.Persistent));
                ls.Dispose();
                lp.Dispose();

                _service.ReleaseSceneScope();
                Assert.AreEqual(1, sceneReleased, "Scene-scoped asset must release on ReleaseSceneScope.");
                Assert.AreEqual(0, persistentReleased, "Persistent-scoped asset must survive ReleaseSceneScope.");

                _service.PurgeAll();
                Assert.AreEqual(1, persistentReleased, "PurgeAll must release persistent assets.");
                Assert.AreEqual(0, _service.LeakedHandleCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sceneObj);
                UnityEngine.Object.DestroyImmediate(persistentObj);
            }
        }

        [Test]
        public void CommonRun_WhenCoroutineYieldsNothing_OutputsDefaultWithoutInvalidCast()
        {
            static IEnumerator EmptyRoutine()
            {
                yield break;
            }

            GameObject output = new GameObject("Sentinel");
            try
            {
                var runner = Common.Run<GameObject>(EmptyRoutine(), r => output = r);
                while (runner.MoveNext()) { }
                Assert.IsNull(output, "Common.Run<T> must pass default(T) instead of throwing InvalidCastException.");
            }
            finally
            {
                if (output != null) UnityEngine.Object.DestroyImmediate(output);
            }
        }

        [Test]
        public void AddressableGetter_ActiveHandleCount_TracksSetAndReleaseCleanly()
        {
            var getter = new AddressableGetter();
            Assert.AreEqual(0, getter.ActiveHandleCount);
            getter.Set("key/a", default, false);
            Assert.AreEqual(1, getter.ActiveHandleCount);
            getter.Release("key/a");
            Assert.AreEqual(0, getter.ActiveHandleCount);
        }
    }
}
