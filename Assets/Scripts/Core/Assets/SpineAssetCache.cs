using System;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HaremSeeker.Core.Assets
{
    /// <summary>
    /// LRU warm cache for scene-released Spine SkeletonDataAsset handles.
    /// Evicted entries clear Spine cached skeleton/state data and release their Addressables handle.
    /// </summary>
    public sealed class SpineAssetCache
    {
        private struct WarmSpineEntry
        {
            public string Key;
            public AsyncOperationHandle Handle;
            public SkeletonDataAsset Asset;
            public Action ReleaseOverride;
        }

        private readonly LinkedList<WarmSpineEntry> _lru = new LinkedList<WarmSpineEntry>();
        private readonly Dictionary<string, LinkedListNode<WarmSpineEntry>> _map =
            new Dictionary<string, LinkedListNode<WarmSpineEntry>>(StringComparer.Ordinal);

        private int _maxWarmSpines = 24;

        public int MaxWarmSpines
        {
            get => _maxWarmSpines;
            set
            {
                _maxWarmSpines = Math.Max(0, value);
                EvictWarmSpines(_maxWarmSpines);
            }
        }

        public int Count => _map.Count;
        public int EvictedCount { get; private set; }

        public void Put(string key, AsyncOperationHandle handle, SkeletonDataAsset asset)
        {
            PutInternal(key, handle, asset, null, null);
        }

        internal void Put(
            string key,
            AsyncOperationHandle handle,
            SkeletonDataAsset asset,
            Action releaseOverride,
            Action onReleased = null)
        {
            PutInternal(key, handle, asset, releaseOverride, onReleased);
        }

        private void PutInternal(
            string key,
            AsyncOperationHandle handle,
            SkeletonDataAsset asset,
            Action releaseOverride,
            Action onReleased)
        {
            if (string.IsNullOrEmpty(key))
            {
                ClearAndRelease(new WarmSpineEntry
                {
                    Key = string.Empty,
                    Handle = handle,
                    Asset = asset,
                    ReleaseOverride = releaseOverride
                });
                onReleased?.Invoke();
                return;
            }

            if (_map.TryGetValue(key, out var existingNode))
            {
                var existing = existingNode.Value;
                var isSameHandle = existing.Handle.Equals(handle) && ReferenceEquals(existing.ReleaseOverride, releaseOverride);
                if (!isSameHandle)
                {
                    ClearAndRelease(existing);
                    onReleased?.Invoke();
                }

                existingNode.Value = new WarmSpineEntry
                {
                    Key = key,
                    Handle = handle,
                    Asset = asset,
                    ReleaseOverride = releaseOverride
                };
                _lru.Remove(existingNode);
                _lru.AddFirst(existingNode);
            }
            else
            {
                if (_maxWarmSpines <= 0)
                {
                    ClearAndRelease(new WarmSpineEntry
                    {
                        Key = key,
                        Handle = handle,
                        Asset = asset,
                        ReleaseOverride = releaseOverride
                    });
                    EvictedCount++;
                    onReleased?.Invoke();
                    return;
                }

                var node = _lru.AddFirst(new WarmSpineEntry
                {
                    Key = key,
                    Handle = handle,
                    Asset = asset,
                    ReleaseOverride = releaseOverride
                });
                _map[key] = node;
            }

            EvictWarmSpines(_maxWarmSpines, onReleased);
        }

        public bool TryTake(string key, out AsyncOperationHandle handle, out SkeletonDataAsset asset)
        {
            return TryTakeInternal(key, out handle, out asset, out _);
        }

        internal bool TryTakeInternal(
            string key,
            out AsyncOperationHandle handle,
            out SkeletonDataAsset asset,
            out Action releaseOverride)
        {
            if (!string.IsNullOrEmpty(key) && _map.TryGetValue(key, out var node))
            {
                _map.Remove(key);
                _lru.Remove(node);
                handle = node.Value.Handle;
                asset = node.Value.Asset;
                releaseOverride = node.Value.ReleaseOverride;
                return true;
            }

            handle = default;
            asset = null;
            releaseOverride = null;
            return false;
        }

        public int EvictWarmSpines(int targetCount = 0)
        {
            return EvictWarmSpines(targetCount, null);
        }

        internal int EvictWarmSpines(int targetCount, Action onReleased)
        {
            var clampedTarget = Math.Max(0, targetCount);
            var evicted = 0;

            while (_lru.Count > clampedTarget)
            {
                var tail = _lru.Last;
                if (tail == null)
                {
                    break;
                }

                var entry = tail.Value;
                _lru.RemoveLast();
                if (!string.IsNullOrEmpty(entry.Key))
                {
                    _map.Remove(entry.Key);
                }

                ClearAndRelease(entry);
                EvictedCount++;
                evicted++;
                onReleased?.Invoke();
            }

            return evicted;
        }

        internal void ResetForTest(bool releaseEntries = true)
        {
            if (releaseEntries)
            {
                ClearWithoutAccounting();
            }
            else
            {
                _lru.Clear();
                _map.Clear();
            }

            EvictedCount = 0;
        }

        internal void ClearWithoutAccounting()
        {
            while (_lru.Count > 0)
            {
                var tail = _lru.Last;
                if (tail == null)
                {
                    break;
                }

                var entry = tail.Value;
                _lru.RemoveLast();
                if (!string.IsNullOrEmpty(entry.Key))
                {
                    _map.Remove(entry.Key);
                }

                ClearAndRelease(entry);
            }
        }

        private static void ClearAndRelease(WarmSpineEntry entry)
        {
            try
            {
                if (entry.Asset != null)
                {
                    entry.Asset.Clear();
                }
            }
            catch (Exception)
            {
                // Guard against destroyed/mocked assets during teardown or EditMode tests.
            }

            if (entry.ReleaseOverride != null)
            {
                try
                {
                    entry.ReleaseOverride();
                }
                catch (Exception)
                {
                    // Never throw during eviction/cleanup.
                }
                return;
            }

            try
            {
                if (entry.Handle.IsValid())
                {
                    Addressables.Release(entry.Handle);
                }
            }
            catch (Exception)
            {
                // Addressables may already be shut down during quit or test teardown.
            }
        }
    }
}
