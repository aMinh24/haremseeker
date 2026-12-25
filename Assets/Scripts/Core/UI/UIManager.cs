using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HaremSeeker.Core.Assets;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace HaremSeeker.Core.UI
{
    /// <summary>
    /// Plain C# UI layer/stack coordinator and centralized AssetService-backed lazy prefab cache.
    /// </summary>
    public sealed class UIManager
    {
        public const int SortingOrderStep = 10;

        public sealed class UIEntry
        {
            public UILayer Layer { get; }
            public string Key { get; }
            public object Payload { get; }
            public int StackIndex { get; }
            public int SortingOrder { get; }
            public Action OnClosed { get; }

            internal UIEntry(
                UILayer layer,
                string key,
                object payload,
                int stackIndex,
                int sortingOrder,
                Action onClosed)
            {
                Layer = layer;
                Key = key ?? string.Empty;
                Payload = payload;
                StackIndex = stackIndex;
                SortingOrder = sortingOrder;
                OnClosed = onClosed;
            }
        }

        private sealed class CachedPrefabEntry
        {
            public AssetLease<GameObject> Lease;
            public GameObject Prefab;
            public bool IsLoading;
            public readonly List<UniTaskCompletionSource<GameObject>> Waiters =
                new List<UniTaskCompletionSource<GameObject>>();
        }

        private static readonly UILayer[] LayerOrderDescending =
        {
            UILayer.System,
            UILayer.Overlay,
            UILayer.Popup,
            UILayer.Screen
        };

        private static UIManager _instance;
        private static bool _quitHookRegistered;

        public static UIManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new UIManager();
                }

                EnsureQuitHook();
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (_quitHookRegistered)
            {
                Application.quitting -= HandleApplicationQuitting;
                _quitHookRegistered = false;
            }

            if (_instance != null)
            {
                _instance.ClearAll();
                _instance.PurgeAllCachedPrefabs();
                _instance = null;
            }
        }

        private static void EnsureQuitHook()
        {
            if (_quitHookRegistered)
            {
                return;
            }

            _quitHookRegistered = true;
            Application.quitting += HandleApplicationQuitting;
        }

        private static void HandleApplicationQuitting()
        {
            _instance?.ClearAll();
            _instance?.PurgeAllCachedPrefabs();
        }

        private readonly Dictionary<UILayer, List<UIEntry>> _layerStacks =
            new Dictionary<UILayer, List<UIEntry>>
            {
                { UILayer.Screen, new List<UIEntry>() },
                { UILayer.Popup, new List<UIEntry>() },
                { UILayer.Overlay, new List<UIEntry>() },
                { UILayer.System, new List<UIEntry>() }
            };

        private readonly List<UIEntry> _globalOrder = new List<UIEntry>();
        private readonly HashSet<string> _openingKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, CachedPrefabEntry> _prefabCache =
            new Dictionary<string, CachedPrefabEntry>(StringComparer.Ordinal);

        public int TotalOpenCount => _globalOrder.Count;
        public int CachedPrefabCount => _prefabCache.Count;

        public static int ComputeSortingOrder(UILayer layer, int stackIndex)
        {
            var clampedIndex = stackIndex < 0 ? 0 : stackIndex;
            return (int)layer + clampedIndex * SortingOrderStep;
        }

        public static string ResolveKey(AssetReference reference)
        {
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                return string.Empty;
            }

            return !string.IsNullOrEmpty(reference.AssetGUID)
                ? reference.AssetGUID
                : reference.RuntimeKey?.ToString() ?? string.Empty;
        }

        public int GetLayerCount(UILayer layer)
        {
            return _layerStacks.TryGetValue(layer, out var stack) ? stack.Count : 0;
        }

        public bool HasLayerEntries(UILayer layer)
        {
            return GetLayerCount(layer) > 0;
        }

        public bool TryBeginOpen(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            return _openingKeys.Add(key);
        }

        public void EndOpen(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            _openingKeys.Remove(key);
        }

        public bool IsOpening(string key)
        {
            return !string.IsNullOrEmpty(key) && _openingKeys.Contains(key);
        }

        public UIEntry TrackEntry(
            UILayer layer,
            string key = null,
            object payload = null,
            Action onClosed = null)
        {
            var stack = GetOrCreateLayerStack(layer);
            var stackIndex = stack.Count == 0
                ? 0
                : Math.Max(stack.Count, stack[stack.Count - 1].StackIndex + 1);
            var sortingOrder = ComputeSortingOrder(layer, stackIndex);
            var entry = new UIEntry(layer, key, payload, stackIndex, sortingOrder, onClosed);
            stack.Add(entry);
            _globalOrder.Add(entry);
            return entry;
        }

        public UIEntry PeekTop()
        {
            for (var i = 0; i < LayerOrderDescending.Length; i++)
            {
                var top = PeekTop(LayerOrderDescending[i]);
                if (top != null)
                {
                    return top;
                }
            }

            return null;
        }

        public UIEntry PeekTop(UILayer layer)
        {
            if (!_layerStacks.TryGetValue(layer, out var stack) || stack.Count == 0)
            {
                return null;
            }

            return stack[stack.Count - 1];
        }

        public UIEntry PopTop()
        {
            for (var i = 0; i < LayerOrderDescending.Length; i++)
            {
                var popped = PopTop(LayerOrderDescending[i]);
                if (popped != null)
                {
                    return popped;
                }
            }

            return null;
        }

        public UIEntry PopTop(UILayer layer)
        {
            if (!_layerStacks.TryGetValue(layer, out var stack) || stack.Count == 0)
            {
                return null;
            }

            var lastIndex = stack.Count - 1;
            var entry = stack[lastIndex];
            stack.RemoveAt(lastIndex);
            _globalOrder.Remove(entry);
            return entry;
        }

        public bool RemoveEntry(UIEntry entry)
        {
            if (entry == null)
            {
                return false;
            }

            var removed = false;
            if (_layerStacks.TryGetValue(entry.Layer, out var stack))
            {
                removed = stack.Remove(entry);
            }

            if (_globalOrder.Remove(entry))
            {
                removed = true;
            }

            return removed;
        }

        public bool RemoveEntryByPayload(object payload)
        {
            if (payload == null)
            {
                return false;
            }

            for (var i = _globalOrder.Count - 1; i >= 0; i--)
            {
                var entry = _globalOrder[i];
                if (ReferenceEquals(entry.Payload, payload))
                {
                    return RemoveEntry(entry);
                }
            }

            return false;
        }

        public void ClearAll()
        {
            foreach (var pair in _layerStacks)
            {
                pair.Value.Clear();
            }

            _globalOrder.Clear();
            _openingKeys.Clear();
        }

        public bool TryGetCachedPrefab(string key, out GameObject prefab)
        {
            prefab = null;
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            if (!_prefabCache.TryGetValue(key, out var entry) || entry.IsLoading)
            {
                return false;
            }

            if (entry.Lease != null && !entry.Lease.IsDisposed && entry.Prefab != null &&
                AssetService.Instance.TryGetCached<GameObject>(key, out var activePrefab))
            {
                entry.Prefab = activePrefab;
                prefab = activePrefab;
                return true;
            }

            DisposeEntry(entry);
            _prefabCache.Remove(key);
            return false;
        }

        public UniTask<GameObject> AcquirePrefabAsync(AssetReference reference, CancellationToken ct = default)
        {
            var key = ResolveKey(reference);
            return AcquirePrefabAsync(key, ct);
        }

        public async UniTask<GameObject> AcquirePrefabAsync(string key, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            ct.ThrowIfCancellationRequested();
            EnsureQuitHook();

            if (_prefabCache.TryGetValue(key, out var existing))
            {
                if (existing.IsLoading)
                {
                    var waiter = new UniTaskCompletionSource<GameObject>();
                    existing.Waiters.Add(waiter);
                    try
                    {
                        return await waiter.Task.AttachExternalCancellation(ct);
                    }
                    catch (OperationCanceledException)
                    {
                        existing.Waiters.Remove(waiter);
                        throw;
                    }
                }

                if (existing.Lease != null && !existing.Lease.IsDisposed && existing.Prefab != null &&
                    AssetService.Instance.TryGetCached<GameObject>(key, out var activePrefab))
                {
                    existing.Prefab = activePrefab;
                    return activePrefab;
                }

                DisposeEntry(existing);
                _prefabCache.Remove(key);
            }

            var newEntry = new CachedPrefabEntry { IsLoading = true };
            _prefabCache[key] = newEntry;

            AssetLease<GameObject> lease = null;
            try
            {
                lease = await AssetService.Instance.AcquireAssetAsync<GameObject>(
                    key,
                    AssetLifetimeScope.Manual,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[UIManager] Failed to load prefab '{key}': {ex.Message}");
            }

            newEntry.IsLoading = false;
            if (!_prefabCache.TryGetValue(key, out var current) || !ReferenceEquals(current, newEntry))
            {
                lease?.Dispose();
                CompleteWaiters(newEntry, null);
                ct.ThrowIfCancellationRequested();
                return null;
            }

            if (lease != null && !lease.IsDisposed && lease.Asset != null)
            {
                newEntry.Lease = lease;
                newEntry.Prefab = lease.Asset;
                CompleteWaiters(newEntry, newEntry.Prefab);
                ct.ThrowIfCancellationRequested();
                return newEntry.Prefab;
            }

            lease?.Dispose();
            _prefabCache.Remove(key);
            CompleteWaiters(newEntry, null);
            ct.ThrowIfCancellationRequested();
            return null;
        }

        public async UniTask<GameObject> InstantiateSubViewAsync(
            AssetReferenceGameObject reference,
            Transform parent,
            CancellationToken ct = default)
        {
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                ct.ThrowIfCancellationRequested();
                return null;
            }

            ct.ThrowIfCancellationRequested();
            var prefab = await AcquirePrefabAsync(reference, ct);
            if (prefab == null)
            {
                return null;
            }

            ct.ThrowIfCancellationRequested();
            return UnityEngine.Object.Instantiate(prefab, parent, false);
        }

        public void ReleaseSubViewPrefab(AssetReferenceGameObject reference)
        {
            ReleasePrefab(reference);
        }

        public void ReleasePrefab(AssetReference reference)
        {
            var key = ResolveKey(reference);
            if (!string.IsNullOrEmpty(key))
            {
                ReleasePrefab(key);
            }

            if (reference != null && reference.IsValid())
            {
                reference.ReleaseAsset();
            }
        }

        public void ReleasePrefab(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            _openingKeys.Remove(key);
            if (!_prefabCache.TryGetValue(key, out var entry))
            {
                return;
            }

            _prefabCache.Remove(key);
            DisposeEntry(entry);
            CompleteWaiters(entry, null);
        }

        public void PurgeAllCachedPrefabs()
        {
            if (_prefabCache.Count == 0)
            {
                return;
            }

            var entries = new List<CachedPrefabEntry>(_prefabCache.Values);
            _prefabCache.Clear();

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null)
                {
                    continue;
                }

                DisposeEntry(entry);
                CompleteWaiters(entry, null);
            }
        }

        public void ResetForTest()
        {
            ClearAll();
            PurgeAllCachedPrefabs();
        }

        private List<UIEntry> GetOrCreateLayerStack(UILayer layer)
        {
            if (!_layerStacks.TryGetValue(layer, out var stack))
            {
                stack = new List<UIEntry>();
                _layerStacks[layer] = stack;
            }

            return stack;
        }

        private static void DisposeEntry(CachedPrefabEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            entry.IsLoading = false;
            entry.Prefab = null;
            var lease = entry.Lease;
            entry.Lease = null;
            lease?.Dispose();
        }

        private static void CompleteWaiters(CachedPrefabEntry entry, GameObject prefab)
        {
            if (entry == null || entry.Waiters.Count == 0)
            {
                return;
            }

            var waiters = new List<UniTaskCompletionSource<GameObject>>(entry.Waiters);
            entry.Waiters.Clear();

            for (var i = 0; i < waiters.Count; i++)
            {
                waiters[i].TrySetResult(prefab);
            }
        }
    }
}
