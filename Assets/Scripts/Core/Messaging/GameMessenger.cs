using System;
using System.Buffers;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HaremSeeker.Core.Messaging
{
    /// <summary>
    /// Zero-alloc, re-entrancy-safe, weak-reference-capable pub/sub hub inspired by ZBase.Foundation.PubSub.
    /// </summary>
    public static class GameMessenger
    {
        private readonly struct ScopeKey : IEquatable<ScopeKey>
        {
            public readonly Type ScopeType;
            public readonly object ScopeValue;

            public ScopeKey(Type scopeType, object scopeValue)
            {
                ScopeType = scopeType;
                ScopeValue = scopeValue;
            }

            public bool Equals(ScopeKey other)
            {
                return ScopeType == other.ScopeType && Equals(ScopeValue, other.ScopeValue);
            }

            public override bool Equals(object obj)
            {
                return obj is ScopeKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    var typeHash = ScopeType != null ? ScopeType.GetHashCode() : 0;
                    var valueHash = ScopeValue != null ? ScopeValue.GetHashCode() : 0;
                    return (typeHash * 397) ^ valueHash;
                }
            }
        }

        private static readonly object _lock = new object();
        private static readonly Dictionary<ScopeKey, Messenger> _scopes = new Dictionary<ScopeKey, Messenger>();
        private static Messenger _global;

        public static Messenger Global
        {
            get
            {
                var existing = Volatile.Read(ref _global);
                if (existing != null) return existing;

                lock (_lock)
                {
                    if (_global == null)
                    {
                        _global = new Messenger();
                    }
                    return _global;
                }
            }
        }

        private static ScopeKey CreateScopeKey<TScope>(TScope scope)
        {
            if (scope is UnityEngine.Object unityObj)
            {
                return new ScopeKey(typeof(UnityObjectRef), UnityObjectRef.From(unityObj));
            }
            return new ScopeKey(typeof(TScope), scope);
        }

        public static Messenger Scope<TScope>(TScope scope)
        {
            var key = CreateScopeKey(scope);
            lock (_lock)
            {
                if (!_scopes.TryGetValue(key, out var messenger))
                {
                    messenger = new Messenger();
                    _scopes[key] = messenger;
                }
                return messenger;
            }
        }

        public static Messenger UnityScope(UnityEngine.Object obj)
        {
            return Scope(UnityObjectRef.From(obj));
        }

        public static void ClearScope(UnityEngine.Object obj)
        {
            ClearScope(UnityObjectRef.From(obj));
        }

        public static void ClearScope<TScope>(TScope scope)
        {
            var key = CreateScopeKey(scope);
            Messenger messenger = null;
            lock (_lock)
            {
                if (_scopes.TryGetValue(key, out messenger))
                {
                    _scopes.Remove(key);
                }
            }
            messenger?.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetForTest()
        {
            Messenger oldGlobal;
            List<Messenger> oldScopes = null;
            lock (_lock)
            {
                oldGlobal = _global;
                _global = null;
                if (_scopes.Count > 0)
                {
                    oldScopes = new List<Messenger>(_scopes.Values);
                    _scopes.Clear();
                }
            }

            oldGlobal?.Clear();
            if (oldScopes != null)
            {
                for (var i = 0; i < oldScopes.Count; i++)
                {
                    oldScopes[i]?.Clear();
                }
            }
        }
    }

    public readonly struct CachedPublisher<TMessage> where TMessage : IMessage
    {
        private readonly MessageBroker<TMessage> _broker;

        internal CachedPublisher(MessageBroker<TMessage> broker)
        {
            _broker = broker;
        }

        public bool IsValid => _broker != null;

        public void Publish(TMessage message)
        {
            _broker?.Publish(message);
        }

        public UniTask PublishAsync(TMessage message, CancellationToken ct = default)
        {
            return _broker != null ? _broker.PublishAsync(message, ct) : UniTask.CompletedTask;
        }
    }

    public sealed class Messenger
    {
        private readonly object _lock = new object();
        private readonly Dictionary<Type, IBroker> _brokers = new Dictionary<Type, IBroker>();

        public ISubscription Subscribe<TMessage>(
            Action<TMessage> handler,
            int order = 0,
            CancellationToken ct = default) where TMessage : IMessage
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            return GetOrCreateBroker<TMessage>().Subscribe(handler, order, ct);
        }

        public ISubscription Subscribe<TMessage, TState>(
            TState state,
            Action<TState, TMessage> handler,
            int order = 0,
            CancellationToken ct = default)
            where TMessage : IMessage
            where TState : class
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            return GetOrCreateBroker<TMessage>().Subscribe(state, handler, order, ct);
        }

        public ISubscription SubscribeAsync<TMessage>(
            Func<TMessage, UniTask> handler,
            int order = 0,
            CancellationToken ct = default) where TMessage : IMessage
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            return GetOrCreateBroker<TMessage>().SubscribeAsync(handler, order, ct);
        }

        public void Publish<TMessage>(TMessage message) where TMessage : IMessage
        {
            var broker = TryGetBroker<TMessage>();
            broker?.Publish(message);
        }

        public UniTask PublishAsync<TMessage>(
            TMessage message,
            CancellationToken ct = default) where TMessage : IMessage
        {
            if (ct.IsCancellationRequested) return UniTask.CompletedTask;
            var broker = TryGetBroker<TMessage>();
            return broker != null ? broker.PublishAsync(message, ct) : UniTask.CompletedTask;
        }

        public CachedPublisher<TMessage> Cache<TMessage>() where TMessage : IMessage
        {
            return new CachedPublisher<TMessage>(GetOrCreateBroker<TMessage>());
        }

        public void Clear()
        {
            List<IBroker> brokers = null;
            lock (_lock)
            {
                if (_brokers.Count > 0)
                {
                    brokers = new List<IBroker>(_brokers.Values);
                    _brokers.Clear();
                }
            }

            if (brokers == null) return;
            for (var i = 0; i < brokers.Count; i++)
            {
                brokers[i]?.Clear();
            }
        }

        private MessageBroker<TMessage> TryGetBroker<TMessage>() where TMessage : IMessage
        {
            lock (_lock)
            {
                return _brokers.TryGetValue(typeof(TMessage), out var broker)
                    ? (MessageBroker<TMessage>)broker
                    : null;
            }
        }

        private MessageBroker<TMessage> GetOrCreateBroker<TMessage>() where TMessage : IMessage
        {
            var type = typeof(TMessage);
            lock (_lock)
            {
                if (_brokers.TryGetValue(type, out var existing))
                {
                    return (MessageBroker<TMessage>)existing;
                }

                var created = new MessageBroker<TMessage>();
                _brokers[type] = created;
                return created;
            }
        }
    }

    internal interface IBroker
    {
        void Clear();
    }

    internal sealed class MessageBroker<TMessage> : IBroker where TMessage : IMessage
    {
        private static readonly Action<object> DisposeOnCancelCallback = DisposeSubscriptionFromCallback;

        private static class StatefulAdapter<TState> where TState : class
        {
            public static readonly Func<object, Delegate, TMessage, bool> Invoke = InvokeCore;

            private static bool InvokeCore(object weakRefObj, Delegate handlerObj, TMessage message)
            {
                var weakRef = (WeakReference<TState>)weakRefObj;
                if (!weakRef.TryGetTarget(out var state) || state == null)
                {
                    return false;
                }

                if (state is UnityEngine.Object unityObj && unityObj == null)
                {
                    return false;
                }

                ((Action<TState, TMessage>)handlerObj).Invoke(state, message);
                return true;
            }
        }

        private sealed class Subscription : ISubscription
        {
            private readonly MessageBroker<TMessage> _broker;
            public readonly long Id;
            private int _active;
            private CancellationTokenRegistration _ctr;

            private Subscription()
            {
                _active = 0;
            }

            public static readonly Subscription Inactive = new Subscription();

            public Subscription(MessageBroker<TMessage> broker, long id)
            {
                _broker = broker;
                Id = id;
                _active = 1;
            }

            public bool IsActive => Volatile.Read(ref _active) == 1;

            public void AttachRegistration(CancellationTokenRegistration ctr)
            {
                if (IsActive)
                {
                    _ctr = ctr;
                    if (!IsActive)
                    {
                        _ctr.Dispose();
                        _ctr = default;
                    }
                }
                else
                {
                    ctr.Dispose();
                }
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _active, 0) != 1) return;

                var ctr = _ctr;
                _ctr = default;
                ctr.Dispose();

                _broker?.RemoveById(Id);
            }

            public void DeactivateOnly()
            {
                if (Interlocked.Exchange(ref _active, 0) != 1) return;

                var ctr = _ctr;
                _ctr = default;
                ctr.Dispose();
            }
        }

        private readonly struct HandlerEntry
        {
            public readonly long Id;
            public readonly int Order;
            public readonly Subscription Subscription;
            public readonly Action<TMessage> SyncHandler;
            public readonly Func<TMessage, UniTask> AsyncHandler;
            public readonly object WeakTarget;
            public readonly Delegate StateHandler;
            public readonly Func<object, Delegate, TMessage, bool> WeakInvoker;

            public HandlerEntry(
                long id,
                int order,
                Subscription subscription,
                Action<TMessage> syncHandler,
                Func<TMessage, UniTask> asyncHandler,
                object weakTarget,
                Delegate stateHandler,
                Func<object, Delegate, TMessage, bool> weakInvoker)
            {
                Id = id;
                Order = order;
                Subscription = subscription;
                SyncHandler = syncHandler;
                AsyncHandler = asyncHandler;
                WeakTarget = weakTarget;
                StateHandler = stateHandler;
                WeakInvoker = weakInvoker;
            }
        }

        private readonly object _lock = new object();
        private readonly List<HandlerEntry> _entries = new List<HandlerEntry>();
        private long _nextId;

        public ISubscription Subscribe(Action<TMessage> handler, int order, CancellationToken ct)
        {
            if (ct.IsCancellationRequested) return Subscription.Inactive;

            var subscription = AddEntry(order, handler, null, null, null, null);
            RegisterCancellation(subscription, ct);
            return subscription;
        }

        public ISubscription Subscribe<TState>(TState state, Action<TState, TMessage> handler, int order, CancellationToken ct)
            where TState : class
        {
            if (ct.IsCancellationRequested) return Subscription.Inactive;

            var weakRef = new WeakReference<TState>(state);
            var subscription = AddEntry(order, null, null, weakRef, handler, StatefulAdapter<TState>.Invoke);
            RegisterCancellation(subscription, ct);
            return subscription;
        }

        public ISubscription SubscribeAsync(Func<TMessage, UniTask> handler, int order, CancellationToken ct)
        {
            if (ct.IsCancellationRequested) return Subscription.Inactive;

            var subscription = AddEntry(order, null, handler, null, null, null);
            RegisterCancellation(subscription, ct);
            return subscription;
        }

        public void Publish(TMessage message)
        {
            int count;
            HandlerEntry[] buffer;
            lock (_lock)
            {
                count = _entries.Count;
                if (count == 0) return;

                buffer = ArrayPool<HandlerEntry>.Shared.Rent(count);
                for (var i = 0; i < count; i++)
                {
                    buffer[i] = _entries[i];
                }
            }

            try
            {
                for (var i = 0; i < count; i++)
                {
                    var entry = buffer[i];
                    if (!entry.Subscription.IsActive) continue;

                    if (entry.SyncHandler != null)
                    {
                        entry.SyncHandler(message);
                    }
                    else if (entry.WeakInvoker != null)
                    {
                        if (!entry.WeakInvoker(entry.WeakTarget, entry.StateHandler, message))
                        {
                            entry.Subscription.Dispose();
                        }
                    }
                }
            }
            finally
            {
                Array.Clear(buffer, 0, count);
                ArrayPool<HandlerEntry>.Shared.Return(buffer);
            }
        }

        public async UniTask PublishAsync(TMessage message, CancellationToken ct = default)
        {
            if (ct.IsCancellationRequested) return;

            int count;
            HandlerEntry[] buffer;
            lock (_lock)
            {
                count = _entries.Count;
                if (count == 0) return;

                buffer = ArrayPool<HandlerEntry>.Shared.Rent(count);
                for (var i = 0; i < count; i++)
                {
                    buffer[i] = _entries[i];
                }
            }

            try
            {
                for (var i = 0; i < count; i++)
                {
                    if (ct.IsCancellationRequested) break;

                    var entry = buffer[i];
                    if (!entry.Subscription.IsActive) continue;

                    if (entry.AsyncHandler != null)
                    {
                        await entry.AsyncHandler(message);
                    }
                    else if (entry.SyncHandler != null)
                    {
                        entry.SyncHandler(message);
                    }
                    else if (entry.WeakInvoker != null)
                    {
                        if (!entry.WeakInvoker(entry.WeakTarget, entry.StateHandler, message))
                        {
                            entry.Subscription.Dispose();
                        }
                    }
                }
            }
            finally
            {
                Array.Clear(buffer, 0, count);
                ArrayPool<HandlerEntry>.Shared.Return(buffer);
            }
        }

        public void Clear()
        {
            List<Subscription> toDispose = null;
            lock (_lock)
            {
                if (_entries.Count > 0)
                {
                    toDispose = new List<Subscription>(_entries.Count);
                    for (var i = 0; i < _entries.Count; i++)
                    {
                        toDispose.Add(_entries[i].Subscription);
                    }
                    _entries.Clear();
                }
            }

            if (toDispose == null) return;
            for (var i = 0; i < toDispose.Count; i++)
            {
                toDispose[i].DeactivateOnly();
            }
        }

        private Subscription AddEntry(
            int order,
            Action<TMessage> syncHandler,
            Func<TMessage, UniTask> asyncHandler,
            object weakTarget,
            Delegate stateHandler,
            Func<object, Delegate, TMessage, bool> weakInvoker)
        {
            lock (_lock)
            {
                var id = ++_nextId;
                var subscription = new Subscription(this, id);
                var entry = new HandlerEntry(id, order, subscription, syncHandler, asyncHandler, weakTarget, stateHandler, weakInvoker);

                var insertIndex = _entries.Count;
                while (insertIndex > 0)
                {
                    var prev = _entries[insertIndex - 1];
                    if (prev.Order < order || (prev.Order == order && prev.Id < id))
                    {
                        break;
                    }
                    insertIndex--;
                }

                _entries.Insert(insertIndex, entry);
                return subscription;
            }
        }

        private void RemoveById(long id)
        {
            lock (_lock)
            {
                for (var i = 0; i < _entries.Count; i++)
                {
                    if (_entries[i].Id == id)
                    {
                        _entries.RemoveAt(i);
                        return;
                    }
                }
            }
        }

        private static void RegisterCancellation(Subscription subscription, CancellationToken ct)
        {
            if (!ct.CanBeCanceled) return;
            var ctr = ct.Register(DisposeOnCancelCallback, subscription);
            subscription.AttachRegistration(ctr);
        }

        private static void DisposeSubscriptionFromCallback(object state)
        {
            ((Subscription)state).Dispose();
        }
    }
}
