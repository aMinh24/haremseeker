using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spine.Unity;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HaremSeeker.Core.Assets
{
    /// <summary>
    /// Centralized Addressables asset service providing scope-based lifetimes,
    /// in-flight request deduplication, single-first sprite loading with multi-sprite fallback,
    /// safe prefab instance tracking, and a warm LRU cache for Spine SkeletonDataAssets.
    /// </summary>
    public sealed class AssetService
    {
        public delegate UniTask<(UnityEngine.Object Asset, AsyncOperationHandle Handle, Action ReleaseOverride)> CustomAssetLoader(
            AssetCacheKey key,
            CancellationToken ct);

        public delegate UniTask<(GameObject Instance, Action ReleaseOverride)> CustomInstanceLoader(
            string address,
            Transform parent,
            CancellationToken ct);

        private sealed class CacheEntry
        {
            public AssetCacheKey Key;
            public AsyncOperationHandle Handle;
            public UnityEngine.Object Asset;
            public AssetLifetimeScope Scope;
            public GameScenes? OwnerScene;
            public int RefCount;
            public bool HeldBySceneScope;
            public bool IsReleased;
            public Action ReleaseOverride;
        }

        private sealed class InFlightLoad
        {
            public readonly List<UniTaskCompletionSource<CacheEntry>> AsyncWaiters =
                new List<UniTaskCompletionSource<CacheEntry>>();

            public int CoroutineWaiters;
            public bool CoroutineNeedsSceneHold;
            public CacheEntry Result;
            public bool IsCompleted;
        }

        private sealed class InstanceRecord
        {
            public GameObject Instance;
            public string Key;
            public AssetLifetimeScope Scope;
            public GameScenes? OwnerScene;
            public bool UsesAddressablesRelease;
            public Action ReleaseOverride;
            public bool IsReleased;
        }

        private sealed class ReferenceEqualityComparer<TObj> : IEqualityComparer<TObj> where TObj : class
        {
            public static readonly ReferenceEqualityComparer<TObj> Instance = new ReferenceEqualityComparer<TObj>();

            public bool Equals(TObj x, TObj y) => ReferenceEquals(x, y);
            public int GetHashCode(TObj obj) => obj == null ? 0 : RuntimeHelpers.GetHashCode(obj);
        }

        private static AssetService _instance;
        private static bool _isQuitting;
        private static bool _quitHooked;

        public static bool IsQuitting => _isQuitting;

        public static AssetService Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new AssetService();
                }

                EnsureQuitHook();
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _isQuitting = false;
            if (_quitHooked)
            {
                Application.quitting -= HandleApplicationQuitting;
                _quitHooked = false;
            }

            if (_instance != null)
            {
                _instance.PurgeAll();
                _instance = null;
            }
        }

        private static void EnsureQuitHook()
        {
            if (_quitHooked)
            {
                return;
            }

            _quitHooked = true;
            Application.quitting += HandleApplicationQuitting;
        }

        private static void HandleApplicationQuitting()
        {
            _isQuitting = true;
            _instance?.PurgeAll();
        }

        private readonly Dictionary<AssetCacheKey, CacheEntry> _activeEntries =
            new Dictionary<AssetCacheKey, CacheEntry>();

        private readonly Dictionary<AssetCacheKey, InFlightLoad> _inFlightLoads =
            new Dictionary<AssetCacheKey, InFlightLoad>();

        private readonly Dictionary<GameObject, InstanceRecord> _activeInstances =
            new Dictionary<GameObject, InstanceRecord>(ReferenceEqualityComparer<GameObject>.Instance);

        private readonly HashSet<string> _knownMultiSpriteAddresses =
            new HashSet<string>(StringComparer.Ordinal);

        private readonly SpineAssetCache _spineCache = new SpineAssetCache();

        private CustomAssetLoader _customAssetLoader;
        private CustomInstanceLoader _customInstanceLoader;
        private GameScenes? _currentScene;
        private int _purgeGeneration;
        private int _totalHandlesCreated;
        private int _totalHandlesReleased;

        public int MaxWarmSpines
        {
            get => _spineCache.MaxWarmSpines;
            set => _spineCache.MaxWarmSpines = value;
        }

        public int ActiveAssetHandleCount => _activeEntries.Count;
        public int ActiveInstanceCount => _activeInstances.Count;
        public int WarmSpineCount => _spineCache.Count;
        public int TotalLoads { get; private set; }
        public int CacheHits { get; private set; }
        public int InFlightDedupHits { get; private set; }

        public int LeakedHandleCount => Math.Max(
            0,
            _totalHandlesCreated - _totalHandlesReleased - _activeEntries.Count - _spineCache.Count - _activeInstances.Count);

        public void SetCustomLoaderForTest(CustomAssetLoader assetLoader, CustomInstanceLoader instanceLoader = null)
        {
            _customAssetLoader = assetLoader;
            _customInstanceLoader = instanceLoader;
        }

        public void OnBeforeSceneUnload(GameScenes? fromScene, GameScenes toScene)
        {
            if (Logger.EnableVerboseLogs)
            {
                Debug.Log($"[AssetService] OnBeforeSceneUnload: {fromScene?.ToString() ?? "null"} -> {toScene}");
            }

            var preserveBaseScene = BaseSceneHost.IsSuspended;
            _currentScene = toScene;

            if (!preserveBaseScene)
            {
                ReleaseSceneScope();
            }
        }

        public void OnAfterSceneLoaded(GameScenes scene)
        {
            _currentScene = scene;
            PruneDeadInstances();

            if (Logger.EnableVerboseLogs)
            {
                Debug.Log($"[AssetService] OnAfterSceneLoaded: {scene} (active={ActiveAssetHandleCount}, warmSpines={WarmSpineCount}, instances={ActiveInstanceCount})");
            }
        }

        public int EvictWarmSpines(int targetCount = 0)
        {
            return _spineCache.EvictWarmSpines(targetCount, OnHandleReleased);
        }

        public void ReleaseSceneScope()
        {
            ReleaseSceneScope(null);
        }

        public void ReleaseSceneScope(GameScenes? sceneToRelease = null)
        {
            var keysToProcess = new List<AssetCacheKey>();
            foreach (var pair in _activeEntries)
            {
                if (pair.Value.Scope == AssetLifetimeScope.Scene &&
                    (!sceneToRelease.HasValue || pair.Value.OwnerScene == sceneToRelease.Value))
                {
                    keysToProcess.Add(pair.Key);
                }
            }

            for (var i = 0; i < keysToProcess.Count; i++)
            {
                var key = keysToProcess[i];
                if (!_activeEntries.TryGetValue(key, out var entry))
                {
                    continue;
                }

                entry.HeldBySceneScope = false;
                DeactivateEntry(entry, allowWarmSpineCache: true);
            }

            if (sceneToRelease.HasValue)
            {
                List<GameObject> instancesToRelease = null;
                foreach (var pair in _activeInstances)
                {
                    if (pair.Value.Scope == AssetLifetimeScope.Scene &&
                        pair.Value.OwnerScene == sceneToRelease.Value)
                    {
                        if (instancesToRelease == null)
                        {
                            instancesToRelease = new List<GameObject>();
                        }
                        instancesToRelease.Add(pair.Key);
                    }
                }

                if (instancesToRelease != null)
                {
                    for (var i = 0; i < instancesToRelease.Count; i++)
                    {
                        var instKey = instancesToRelease[i];
                        if (_activeInstances.TryGetValue(instKey, out var record))
                        {
                            _activeInstances.Remove(instKey);
                            ReleaseInstanceRecord(record);
                        }
                    }
                }
            }

            PruneDeadInstances();
        }

        public void PurgeAll()
        {
            _purgeGeneration++;

            var entries = _activeEntries.Values.ToList();
            _activeEntries.Clear();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.IsReleased)
                {
                    continue;
                }

                entry.IsReleased = true;
                entry.HeldBySceneScope = false;
                entry.RefCount = 0;
                ReleaseEntryHandle(entry);
            }

            _spineCache.EvictWarmSpines(0, OnHandleReleased);

            var instances = _activeInstances.Values.ToList();
            _activeInstances.Clear();
            for (var i = 0; i < instances.Count; i++)
            {
                ReleaseInstanceRecord(instances[i]);
            }

            var pending = _inFlightLoads.Values.ToList();
            _inFlightLoads.Clear();
            for (var i = 0; i < pending.Count; i++)
            {
                CompleteInFlightWaiters(pending[i], null);
            }
        }

        public void ResetForTest()
        {
            PurgeAll();
            _knownMultiSpriteAddresses.Clear();
            _customAssetLoader = null;
            _customInstanceLoader = null;
            _currentScene = null;
            _spineCache.MaxWarmSpines = 24;
            _spineCache.ResetForTest(false);
            TotalLoads = 0;
            CacheHits = 0;
            InFlightDedupHits = 0;
            _totalHandlesCreated = 0;
            _totalHandlesReleased = 0;
        }

        public UniTask<AssetLease<Sprite>> AcquireOrLoadSpriteAsync(
            string address,
            AssetLifetimeScope scope = AssetLifetimeScope.Scene,
            CancellationToken ct = default)
        {
            return AcquireAssetAsync<Sprite>(address, scope, ct);
        }

        public UniTask<AssetLease<T>> AcquireAssetAsync<T>(
            string address,
            AssetLifetimeScope scope = AssetLifetimeScope.Scene,
            CancellationToken ct = default) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(address))
            {
                return UniTask.FromResult<AssetLease<T>>(null);
            }

            return AcquireAssetInternalAsync<T>(address, address, null, scope, ct);
        }

        public UniTask<AssetLease<T>> AcquireAssetAsync<T>(
            AssetReference reference,
            AssetLifetimeScope scope = AssetLifetimeScope.Scene,
            CancellationToken ct = default) where T : UnityEngine.Object
        {
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                return UniTask.FromResult<AssetLease<T>>(null);
            }

            var address = !string.IsNullOrEmpty(reference.AssetGUID)
                ? reference.AssetGUID
                : reference.RuntimeKey?.ToString();
            if (string.IsNullOrEmpty(address))
            {
                return UniTask.FromResult<AssetLease<T>>(null);
            }

            return AcquireAssetInternalAsync<T>(address, reference.RuntimeKey, reference, scope, ct);
        }

        public async UniTask<GameObject> InstantiateAsync(
            string address,
            Transform parent = null,
            AssetLifetimeScope scope = AssetLifetimeScope.Scene,
            CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(address) || _isQuitting)
            {
                return null;
            }

            ct.ThrowIfCancellationRequested();
            var startGen = _purgeGeneration;
            TotalLoads++;

            if (_customInstanceLoader != null)
            {
                var customResult = await _customInstanceLoader(address, parent, ct);
                if (customResult.Instance == null)
                {
                    customResult.ReleaseOverride?.Invoke();
                    return null;
                }

                if (_isQuitting || _purgeGeneration != startGen || ct.IsCancellationRequested)
                {
                    if (customResult.ReleaseOverride != null)
                    {
                        customResult.ReleaseOverride();
                    }
                    else
                    {
                        DestroyObjectSafe(customResult.Instance);
                    }

                    ct.ThrowIfCancellationRequested();
                    return null;
                }

                TrackExternalInstance(customResult.Instance, address, scope, usesAddressablesRelease: false, customResult.ReleaseOverride);
                return customResult.Instance;
            }

            AsyncOperationHandle<GameObject> handle;
            try
            {
                handle = Addressables.InstantiateAsync(address, parent);
            }
            catch (Exception ex)
            {
                if (Logger.EnableVerboseLogs)
                {
                    Debug.LogWarning($"[AssetService] InstantiateAsync failed for '{address}': {ex.Message}");
                }
                return null;
            }

            var instance = await AwaitHandleAsync(handle, ct, releaseInstanceOnCancel: true);
            if (instance == null || !handle.IsValid() || handle.Status != AsyncOperationStatus.Succeeded)
            {
                SafeReleaseInstanceHandle(handle);
                return null;
            }

            if (_isQuitting || _purgeGeneration != startGen || ct.IsCancellationRequested)
            {
                SafeReleaseInstanceHandle(handle);
                ct.ThrowIfCancellationRequested();
                return null;
            }

            TrackExternalInstance(instance, address, scope, usesAddressablesRelease: true, releaseOverride: null);
            return instance;
        }

        public async UniTask<GameObject> InstantiateAsync(
            AssetReference reference,
            Transform parent = null,
            AssetLifetimeScope scope = AssetLifetimeScope.Scene,
            CancellationToken ct = default)
        {
            if (reference == null || !reference.RuntimeKeyIsValid() || _isQuitting)
            {
                return null;
            }

            var key = !string.IsNullOrEmpty(reference.AssetGUID)
                ? reference.AssetGUID
                : reference.RuntimeKey?.ToString() ?? string.Empty;

            ct.ThrowIfCancellationRequested();
            var startGen = _purgeGeneration;
            TotalLoads++;

            if (_customInstanceLoader != null)
            {
                var customResult = await _customInstanceLoader(key, parent, ct);
                if (customResult.Instance == null)
                {
                    customResult.ReleaseOverride?.Invoke();
                    return null;
                }

                if (_isQuitting || _purgeGeneration != startGen || ct.IsCancellationRequested)
                {
                    if (customResult.ReleaseOverride != null)
                    {
                        customResult.ReleaseOverride();
                    }
                    else
                    {
                        DestroyObjectSafe(customResult.Instance);
                    }

                    ct.ThrowIfCancellationRequested();
                    return null;
                }

                TrackExternalInstance(customResult.Instance, key, scope, usesAddressablesRelease: false, customResult.ReleaseOverride);
                return customResult.Instance;
            }

            AsyncOperationHandle<GameObject> handle;
            try
            {
                handle = reference.InstantiateAsync(parent);
            }
            catch (Exception ex)
            {
                if (Logger.EnableVerboseLogs)
                {
                    Debug.LogWarning($"[AssetService] InstantiateAsync(AssetReference) failed for '{key}': {ex.Message}");
                }
                return null;
            }

            var instance = await AwaitHandleAsync(handle, ct, releaseInstanceOnCancel: true);
            if (instance == null || !handle.IsValid() || handle.Status != AsyncOperationStatus.Succeeded)
            {
                SafeReleaseInstanceHandle(handle);
                return null;
            }

            if (_isQuitting || _purgeGeneration != startGen || ct.IsCancellationRequested)
            {
                SafeReleaseInstanceHandle(handle);
                ct.ThrowIfCancellationRequested();
                return null;
            }

            TrackExternalInstance(instance, key, scope, usesAddressablesRelease: true, releaseOverride: null);
            return instance;
        }

        public void TrackExternalInstance(
            GameObject instance,
            string key,
            AssetLifetimeScope scope = AssetLifetimeScope.Scene,
            bool usesAddressablesRelease = true,
            Action releaseOverride = null)
        {
            if (ReferenceEquals(instance, null))
            {
                releaseOverride?.Invoke();
                return;
            }

            if (_activeInstances.TryGetValue(instance, out var existing) && !existing.IsReleased)
            {
                return;
            }

            var record = new InstanceRecord
            {
                Instance = instance,
                Key = key ?? string.Empty,
                Scope = scope,
                OwnerScene = scope == AssetLifetimeScope.Scene ? _currentScene : (GameScenes?)null,
                UsesAddressablesRelease = usesAddressablesRelease,
                ReleaseOverride = releaseOverride,
                IsReleased = false
            };

            _activeInstances[instance] = record;
            _totalHandlesCreated++;

            try
            {
                if (instance != null)
                {
                    var autoRelease = instance.GetComponent<AddressableInstanceAutoRelease>();
                    if (autoRelease == null)
                    {
                        autoRelease = instance.AddComponent<AddressableInstanceAutoRelease>();
                    }

                    autoRelease.Initialize(record.Key, ReleaseInstance);
                }
            }
            catch (Exception)
            {
                // Ignore if GameObject is already being destroyed.
            }
        }

        public void ReleaseInstance(GameObject instance)
        {
            if (ReferenceEquals(instance, null))
            {
                return;
            }

            if (!_activeInstances.TryGetValue(instance, out var record))
            {
                return;
            }

            _activeInstances.Remove(instance);
            ReleaseInstanceRecord(record);
        }

        public bool TryGetCached<T>(string address, out T asset) where T : UnityEngine.Object
        {
            asset = null;
            if (string.IsNullOrEmpty(address))
            {
                return false;
            }

            var key = new AssetCacheKey(typeof(T), address);
            if (TryGetOrPromoteEntry(key, AssetLifetimeScope.Scene, holdBySceneScope: false, out var entry))
            {
                asset = entry.Asset as T;
                if (asset != null)
                {
                    CacheHits++;
                    return true;
                }
            }

            return false;
        }

        public bool StoreLoadedHandle<T>(
            string address,
            AsyncOperationHandle handle,
            T asset,
            AssetLifetimeScope scope = AssetLifetimeScope.Scene,
            bool holdBySceneScope = true) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(address) || asset == null)
            {
                SafeReleaseHandle(handle);
                return false;
            }

            var key = new AssetCacheKey(typeof(T), address);
            if (_activeEntries.TryGetValue(key, out var existing))
            {
                var sameHandle = existing.Handle.Equals(handle);
                if (sameHandle)
                {
                    UpgradeScope(existing, scope);
                    if (holdBySceneScope && existing.Scope == AssetLifetimeScope.Scene)
                    {
                        existing.HeldBySceneScope = true;
                    }
                    return true;
                }

                // Release the OLD handle before replacing — never release the incoming handle.
                existing.IsReleased = true;
                ReleaseEntryHandle(existing);
                _activeEntries.Remove(key);
            }

            var entry = new CacheEntry
            {
                Key = key,
                Handle = handle,
                Asset = asset,
                Scope = scope,
                OwnerScene = scope == AssetLifetimeScope.Scene ? _currentScene : (GameScenes?)null,
                RefCount = 0,
                HeldBySceneScope = holdBySceneScope && scope == AssetLifetimeScope.Scene,
                IsReleased = false,
                ReleaseOverride = null
            };

            _activeEntries[key] = entry;
            _totalHandlesCreated++;
            return true;
        }

        public IEnumerator LoadAssetCoroutine<T>(
            string address,
            AssetLifetimeScope scope,
            Action<T> onLoaded) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(address) || _isQuitting)
            {
                onLoaded?.Invoke(null);
                yield break;
            }

            var key = new AssetCacheKey(typeof(T), address);
            if (TryGetOrPromoteEntry(key, scope, holdBySceneScope: scope == AssetLifetimeScope.Scene, out var cached))
            {
                CacheHits++;
                onLoaded?.Invoke(cached.Asset as T);
                yield break;
            }

            if (_inFlightLoads.TryGetValue(key, out var existing))
            {
                InFlightDedupHits++;
                existing.CoroutineWaiters++;
                if (scope == AssetLifetimeScope.Scene)
                {
                    existing.CoroutineNeedsSceneHold = true;
                }

                while (!existing.IsCompleted)
                {
                    yield return null;
                }

                var shared = existing.Result;
                if (shared != null && !shared.IsReleased && shared.Asset is T sharedTyped)
                {
                    UpgradeScope(shared, scope);
                    if (scope == AssetLifetimeScope.Scene && shared.Scope == AssetLifetimeScope.Scene)
                    {
                        shared.HeldBySceneScope = true;
                    }

                    onLoaded?.Invoke(sharedTyped);
                    yield break;
                }

                onLoaded?.Invoke(null);
                yield break;
            }

            var inFlight = new InFlightLoad
            {
                CoroutineWaiters = 1,
                CoroutineNeedsSceneHold = scope == AssetLifetimeScope.Scene
            };
            _inFlightLoads[key] = inFlight;
            var startGen = _purgeGeneration;
            TotalLoads++;

            AsyncOperationHandle selectedHandle = default;
            UnityEngine.Object resolvedAsset = null;

            var tryMultiFirst = typeof(T) == typeof(Sprite) && _knownMultiSpriteAddresses.Contains(address);
            if (!tryMultiFirst)
            {
                AsyncOperationHandle<T> singleHandle = default;
                var started = false;
                try
                {
                    singleHandle = Addressables.LoadAssetAsync<T>(address);
                    started = true;
                }
                catch (Exception ex)
                {
                    if (Logger.EnableVerboseLogs)
                    {
                        Debug.LogWarning($"[AssetService] Single load failed for '{key}': {ex.Message}");
                    }
                }

                if (started)
                {
                    yield return singleHandle;
                    if (singleHandle.IsValid() && singleHandle.Status == AsyncOperationStatus.Succeeded && singleHandle.Result != null)
                    {
                        selectedHandle = singleHandle;
                        resolvedAsset = singleHandle.Result;
                    }
                    else
                    {
                        SafeReleaseHandle(singleHandle);
                    }
                }
            }

            if (resolvedAsset == null && typeof(T) == typeof(Sprite))
            {
                AsyncOperationHandle<Sprite[]> arrayHandle = default;
                var started = false;
                try
                {
                    arrayHandle = Addressables.LoadAssetAsync<Sprite[]>(address);
                    started = true;
                }
                catch (Exception ex)
                {
                    if (Logger.EnableVerboseLogs)
                    {
                        Debug.LogWarning($"[AssetService] Sprite[] fallback failed for '{address}': {ex.Message}");
                    }
                }

                if (started)
                {
                    yield return arrayHandle;
                    if (arrayHandle.IsValid()
                        && arrayHandle.Status == AsyncOperationStatus.Succeeded
                        && arrayHandle.Result != null
                        && arrayHandle.Result.Length > 0
                        && arrayHandle.Result[0] != null)
                    {
                        _knownMultiSpriteAddresses.Add(address);
                        selectedHandle = arrayHandle;
                        resolvedAsset = arrayHandle.Result[0];
                    }
                    else
                    {
                        SafeReleaseHandle(arrayHandle);
                    }
                }
            }

            var finalized = FinalizeInFlightLoad(
                key,
                inFlight,
                startGen,
                selectedHandle,
                resolvedAsset,
                releaseOverride: null,
                scope,
                holdBySceneScope: scope == AssetLifetimeScope.Scene);

            onLoaded?.Invoke(finalized != null ? finalized.Asset as T : null);
        }

        private async UniTask<AssetLease<T>> AcquireAssetInternalAsync<T>(
            string cacheAddress,
            object runtimeKey,
            AssetReference reference,
            AssetLifetimeScope scope,
            CancellationToken ct) where T : UnityEngine.Object
        {
            if (_isQuitting)
            {
                return null;
            }

            ct.ThrowIfCancellationRequested();

            var key = new AssetCacheKey(typeof(T), cacheAddress);
            if (TryGetOrPromoteEntry(key, scope, holdBySceneScope: false, out var cached))
            {
                CacheHits++;
                return CreateLease<T>(cached, scope);
            }

            if (_inFlightLoads.TryGetValue(key, out var existing))
            {
                InFlightDedupHits++;
                var waiter = new UniTaskCompletionSource<CacheEntry>();
                existing.AsyncWaiters.Add(waiter);
                CacheEntry joinedEntry;
                try
                {
                    joinedEntry = await waiter.Task.AttachExternalCancellation(ct);
                }
                catch (OperationCanceledException)
                {
                    existing.AsyncWaiters.Remove(waiter);
                    throw;
                }

                if (joinedEntry == null || joinedEntry.IsReleased || !(joinedEntry.Asset is T))
                {
                    return null;
                }

                UpgradeScope(joinedEntry, scope);
                return CreateLease<T>(joinedEntry, scope);
            }

            var inFlight = new InFlightLoad();
            _inFlightLoads[key] = inFlight;
            var startGen = _purgeGeneration;
            TotalLoads++;

            CacheEntry loadedEntry;
            try
            {
                loadedEntry = await ExecuteAsyncLoad<T>(
                    key,
                    runtimeKey,
                    reference,
                    inFlight,
                    startGen,
                    scope);
            }
            catch (Exception)
            {
                _inFlightLoads.Remove(key);
                inFlight.IsCompleted = true;
                CompleteInFlightWaiters(inFlight, null);
                throw;
            }

            ct.ThrowIfCancellationRequested();
            if (loadedEntry == null || loadedEntry.IsReleased || !(loadedEntry.Asset is T))
            {
                if (loadedEntry != null && !loadedEntry.IsReleased)
                {
                    TryReleaseUnheldEntry(loadedEntry);
                }
                return null;
            }

            return CreateLease<T>(loadedEntry, scope);
        }

        private async UniTask<CacheEntry> ExecuteAsyncLoad<T>(
            AssetCacheKey key,
            object runtimeKey,
            AssetReference reference,
            InFlightLoad inFlight,
            int startGen,
            AssetLifetimeScope scope) where T : UnityEngine.Object
        {
            AsyncOperationHandle selectedHandle = default;
            UnityEngine.Object resolvedAsset = null;
            Action releaseOverride = null;

            if (_customAssetLoader != null)
            {
                var custom = await _customAssetLoader(key, CancellationToken.None);
                selectedHandle = custom.Handle;
                resolvedAsset = custom.Asset;
                releaseOverride = custom.ReleaseOverride;
            }
            else
            {
                var tryMultiFirst = typeof(T) == typeof(Sprite) && _knownMultiSpriteAddresses.Contains(key.Address);
                if (!tryMultiFirst)
                {
                    AsyncOperationHandle<T> singleHandle = default;
                    var started = false;
                    try
                    {
                        singleHandle = reference != null
                            ? reference.LoadAssetAsync<T>()
                            : Addressables.LoadAssetAsync<T>(runtimeKey);
                        started = true;
                    }
                    catch (Exception ex)
                    {
                        if (Logger.EnableVerboseLogs)
                        {
                            Debug.LogWarning($"[AssetService] Single async load failed for '{key}': {ex.Message}");
                        }
                    }

                    if (started)
                    {
                        var singleResult = await AwaitHandleAsync(singleHandle, CancellationToken.None, releaseInstanceOnCancel: false);
                        if (singleHandle.IsValid() && singleHandle.Status == AsyncOperationStatus.Succeeded && singleResult != null)
                        {
                            selectedHandle = singleHandle;
                            resolvedAsset = singleResult;
                        }
                        else
                        {
                            SafeReleaseHandle(singleHandle);
                        }
                    }
                }

                if (resolvedAsset == null && typeof(T) == typeof(Sprite))
                {
                    AsyncOperationHandle<Sprite[]> arrayHandle = default;
                    var started = false;
                    try
                    {
                        arrayHandle = Addressables.LoadAssetAsync<Sprite[]>(runtimeKey);
                        started = true;
                    }
                    catch (Exception ex)
                    {
                        if (Logger.EnableVerboseLogs)
                        {
                            Debug.LogWarning($"[AssetService] Sprite[] async fallback failed for '{key.Address}': {ex.Message}");
                        }
                    }

                    if (started)
                    {
                        var arrayResult = await AwaitHandleAsync(arrayHandle, CancellationToken.None, releaseInstanceOnCancel: false);
                        if (arrayHandle.IsValid()
                            && arrayHandle.Status == AsyncOperationStatus.Succeeded
                            && arrayResult != null
                            && arrayResult.Length > 0
                            && arrayResult[0] != null)
                        {
                            _knownMultiSpriteAddresses.Add(key.Address);
                            selectedHandle = arrayHandle;
                            resolvedAsset = arrayResult[0];
                        }
                        else
                        {
                            SafeReleaseHandle(arrayHandle);
                        }
                    }
                }
            }

            return FinalizeInFlightLoad(
                key,
                inFlight,
                startGen,
                selectedHandle,
                resolvedAsset,
                releaseOverride,
                scope,
                holdBySceneScope: false);
        }

        private CacheEntry FinalizeInFlightLoad(
            AssetCacheKey key,
            InFlightLoad inFlight,
            int startGen,
            AsyncOperationHandle handle,
            UnityEngine.Object asset,
            Action releaseOverride,
            AssetLifetimeScope scope,
            bool holdBySceneScope)
        {
            _inFlightLoads.Remove(key);
            inFlight.IsCompleted = true;

            if (asset == null)
            {
                ReleaseRawHandle(handle, releaseOverride);
                CompleteInFlightWaiters(inFlight, null);
                return null;
            }

            if (_isQuitting || _purgeGeneration != startGen)
            {
                ReleaseRawHandle(handle, releaseOverride);
                CompleteInFlightWaiters(inFlight, null);
                return null;
            }

            var entry = new CacheEntry
            {
                Key = key,
                Handle = handle,
                Asset = asset,
                Scope = scope,
                OwnerScene = scope == AssetLifetimeScope.Scene ? _currentScene : (GameScenes?)null,
                RefCount = 0,
                HeldBySceneScope = (holdBySceneScope || inFlight.CoroutineNeedsSceneHold) && scope == AssetLifetimeScope.Scene,
                IsReleased = false,
                ReleaseOverride = releaseOverride
            };

            _activeEntries[key] = entry;
            _totalHandlesCreated++;
            inFlight.Result = entry;
            CompleteInFlightWaiters(inFlight, entry);
            return entry;
        }

        private static void CompleteInFlightWaiters(InFlightLoad inFlight, CacheEntry entry)
        {
            for (var i = 0; i < inFlight.AsyncWaiters.Count; i++)
            {
                inFlight.AsyncWaiters[i].TrySetResult(entry);
            }
            inFlight.AsyncWaiters.Clear();
        }

        private bool TryGetOrPromoteEntry(
            AssetCacheKey key,
            AssetLifetimeScope requestedScope,
            bool holdBySceneScope,
            out CacheEntry entry)
        {
            if (_activeEntries.TryGetValue(key, out entry) && !entry.IsReleased && entry.Asset != null)
            {
                UpgradeScope(entry, requestedScope);
                if (holdBySceneScope && entry.Scope == AssetLifetimeScope.Scene)
                {
                    entry.HeldBySceneScope = true;
                }
                return true;
            }

            if (entry != null && (entry.IsReleased || entry.Asset == null))
            {
                _activeEntries.Remove(key);
                if (!entry.IsReleased)
                {
                    entry.IsReleased = true;
                    ReleaseEntryHandle(entry);
                }
            }

            if (key.AssetType == typeof(SkeletonDataAsset)
                && _spineCache.TryTakeInternal(key.Address, out var warmHandle, out var warmAsset, out var releaseOverride))
            {
                if (warmAsset != null)
                {
                    entry = new CacheEntry
                    {
                        Key = key,
                        Handle = warmHandle,
                        Asset = warmAsset,
                        Scope = requestedScope,
                        OwnerScene = requestedScope == AssetLifetimeScope.Scene ? _currentScene : (GameScenes?)null,
                        RefCount = 0,
                        HeldBySceneScope = holdBySceneScope && requestedScope == AssetLifetimeScope.Scene,
                        IsReleased = false,
                        ReleaseOverride = releaseOverride
                    };
                    _activeEntries[key] = entry;
                    return true;
                }

                // Underlying asset became null while warm; release its handle cleanly.
                ReleaseRawHandle(warmHandle, releaseOverride);
                OnHandleReleased();
            }

            entry = null;
            return false;
        }

        private AssetLease<T> CreateLease<T>(CacheEntry entry, AssetLifetimeScope requestedScope) where T : UnityEngine.Object
        {
            entry.RefCount++;
            var asset = entry.Asset as T;
            var keyAddress = entry.Key.Address;
            return new AssetLease<T>(asset, keyAddress, requestedScope, () => ReleaseLease(entry));
        }

        private void ReleaseLease(CacheEntry entry)
        {
            if (entry == null || entry.IsReleased)
            {
                return;
            }

            entry.RefCount = Math.Max(0, entry.RefCount - 1);
            TryReleaseUnheldEntry(entry);
        }

        private void TryReleaseUnheldEntry(CacheEntry entry)
        {
            if (entry == null || entry.IsReleased || entry.RefCount > 0 || entry.HeldBySceneScope)
            {
                return;
            }

            if (entry.Scope == AssetLifetimeScope.Persistent)
            {
                return;
            }

            DeactivateEntry(entry, allowWarmSpineCache: entry.Scope == AssetLifetimeScope.Scene);
        }

        private void DeactivateEntry(CacheEntry entry, bool allowWarmSpineCache)
        {
            if (entry == null || entry.IsReleased)
            {
                return;
            }

            _activeEntries.Remove(entry.Key);
            entry.IsReleased = true;
            entry.HeldBySceneScope = false;
            entry.RefCount = 0;

            if (allowWarmSpineCache && entry.Asset is SkeletonDataAsset skeletonDataAsset)
            {
                _spineCache.Put(entry.Key.Address, entry.Handle, skeletonDataAsset, entry.ReleaseOverride, OnHandleReleased);
                return;
            }

            ReleaseEntryHandle(entry);
        }

        private static void UpgradeScope(CacheEntry entry, AssetLifetimeScope requestedScope)
        {
            if (entry == null)
            {
                return;
            }

            if (requestedScope == AssetLifetimeScope.Persistent)
            {
                entry.Scope = AssetLifetimeScope.Persistent;
                entry.OwnerScene = null;
                entry.HeldBySceneScope = false;
            }
            else if (requestedScope == AssetLifetimeScope.Manual && entry.Scope == AssetLifetimeScope.Scene)
            {
                entry.Scope = AssetLifetimeScope.Manual;
                entry.OwnerScene = null;
                entry.HeldBySceneScope = false;
            }
        }

        private void ReleaseEntryHandle(CacheEntry entry)
        {
            ReleaseRawHandle(entry.Handle, entry.ReleaseOverride);
            OnHandleReleased();
        }

        private void ReleaseInstanceRecord(InstanceRecord record)
        {
            if (record == null || record.IsReleased)
            {
                return;
            }

            record.IsReleased = true;
            OnHandleReleased();

            var instance = record.Instance;
            record.Instance = null;

            try
            {
                if (instance != null)
                {
                    var autoRelease = instance.GetComponent<AddressableInstanceAutoRelease>();
                    autoRelease?.MarkReleased();
                }
            }
            catch (Exception)
            {
                // Ignore if destroyed.
            }

            if (record.ReleaseOverride != null)
            {
                try
                {
                    record.ReleaseOverride();
                }
                catch (Exception)
                {
                    // Ignore release errors during teardown.
                }
                return;
            }

            if (record.UsesAddressablesRelease && instance != null)
            {
                try
                {
                    Addressables.ReleaseInstance(instance);
                }
                catch (Exception)
                {
                    DestroyObjectSafe(instance);
                }
            }
            else if (instance != null)
            {
                DestroyObjectSafe(instance);
            }
        }

        private void PruneDeadInstances()
        {
            List<GameObject> deadKeys = null;
            foreach (var pair in _activeInstances)
            {
                if (pair.Key == null || pair.Value.IsReleased)
                {
                    if (deadKeys == null)
                    {
                        deadKeys = new List<GameObject>();
                    }
                    deadKeys.Add(pair.Key);
                }
            }

            if (deadKeys == null)
            {
                return;
            }

            for (var i = 0; i < deadKeys.Count; i++)
            {
                var key = deadKeys[i];
                if (_activeInstances.TryGetValue(key, out var record))
                {
                    _activeInstances.Remove(key);
                    ReleaseInstanceRecord(record);
                }
            }
        }

        private void OnHandleReleased()
        {
            _totalHandlesReleased++;
        }

        private static void ReleaseRawHandle(AsyncOperationHandle handle, Action releaseOverride)
        {
            if (releaseOverride != null)
            {
                try
                {
                    releaseOverride();
                }
                catch (Exception)
                {
                    // Ignore test/teardown release errors.
                }
                return;
            }

            SafeReleaseHandle(handle);
        }

        private static void SafeReleaseHandle(AsyncOperationHandle handle)
        {
            try
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            catch (Exception)
            {
                // Addressables may already be torn down.
            }
        }

        private static void SafeReleaseInstanceHandle(AsyncOperationHandle<GameObject> handle)
        {
            try
            {
                if (handle.IsValid())
                {
                    Addressables.ReleaseInstance(handle);
                }
            }
            catch (Exception)
            {
                SafeReleaseHandle(handle);
            }
        }

        private static void DestroyObjectSafe(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            try
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(obj);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(obj);
                }
            }
            catch (Exception)
            {
                // Ignore during shutdown.
            }
        }

        private static async UniTask<T> AwaitHandleAsync<T>(
            AsyncOperationHandle<T> handle,
            CancellationToken ct,
            bool releaseInstanceOnCancel)
        {
            if (!handle.IsValid())
            {
                return default;
            }

            if (handle.IsDone)
            {
                return handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : default;
            }

            var tcs = new UniTaskCompletionSource<T>();
            Action<AsyncOperationHandle<T>> onCompleted = null;
            onCompleted = completedHandle =>
            {
                completedHandle.Completed -= onCompleted;
                if (completedHandle.IsValid() && completedHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    tcs.TrySetResult(completedHandle.Result);
                }
                else
                {
                    tcs.TrySetResult(default);
                }
            };

            handle.Completed += onCompleted;

            try
            {
                return await tcs.Task.AttachExternalCancellation(ct);
            }
            catch (OperationCanceledException)
            {
                handle.Completed -= onCompleted;
                if (releaseInstanceOnCancel)
                {
                    try
                    {
                        if (handle.IsValid())
                        {
                            Addressables.ReleaseInstance(handle);
                        }
                    }
                    catch (Exception)
                    {
                        SafeReleaseHandle(handle);
                    }
                }
                throw;
            }
        }
    }
}
