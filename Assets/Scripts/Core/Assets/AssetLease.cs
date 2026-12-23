using System;
using System.Threading;
using UnityEngine;

namespace HaremSeeker.Core.Assets
{
    /// <summary>
    /// Ref-counted lease over a cached Addressables asset. Disposing is idempotent and releases once.
    /// </summary>
    public sealed class AssetLease<T> : IDisposable where T : UnityEngine.Object
    {
        private Action _onDispose;
        private int _disposed;

        public T Asset { get; }
        public string Key { get; }
        public AssetLifetimeScope Scope { get; }
        public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        public AssetLease(T asset, string key, AssetLifetimeScope scope, Action onDispose)
        {
            Asset = asset;
            Key = key ?? string.Empty;
            Scope = scope;
            _onDispose = onDispose;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            var callback = Interlocked.Exchange(ref _onDispose, null);
            callback?.Invoke();
        }
    }

    /// <summary>
    /// Attached to instantiated Addressables prefabs so destroying the GameObject releases the instance once.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AddressableInstanceAutoRelease : MonoBehaviour
    {
        private static bool _isQuitting;
        private bool _released;

        public string Key { get; private set; }
        public Action<GameObject> ReleaseAction { get; private set; }
        public bool IsReleased => _released;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _isQuitting = false;
        }

        public void Initialize(string key, Action<GameObject> releaseAction)
        {
            Key = key ?? string.Empty;
            ReleaseAction = releaseAction;
            _released = false;
        }

        public void MarkReleased()
        {
            _released = true;
            ReleaseAction = null;
        }

        private void OnApplicationQuit()
        {
            _isQuitting = true;
        }

        private void OnDestroy()
        {
            if (_released || _isQuitting || AssetService.IsQuitting)
            {
                return;
            }

            _released = true;
            var action = ReleaseAction;
            ReleaseAction = null;
            action?.Invoke(gameObject);
        }
    }
}
