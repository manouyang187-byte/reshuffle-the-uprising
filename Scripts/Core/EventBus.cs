using System;
using System.Collections.Generic;
using UnityEngine;

namespace PokerKing.Core
{
    /// <summary>
    /// Global event bus for strongly typed IGameEvent messages.
    /// Controllers and views exchange events without direct references.
    /// </summary>
    public interface IGameEvent { }

    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : IGameEvent
        {
            if (handler == null) return;
            var type = typeof(T);
            if (_handlers.TryGetValue(type, out var existing))
            {
                _handlers[type] = Delegate.Combine(existing, handler);
            }
            else
            {
                _handlers[type] = handler;
            }
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : IGameEvent
        {
            if (handler == null) return;
            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var existing)) return;

            var newDelegate = Delegate.Remove(existing, handler);
            if (newDelegate == null) _handlers.Remove(type);
            else _handlers[type] = newDelegate;
        }

        public static void Publish<T>(T evt) where T : IGameEvent
        {
            if (!_handlers.TryGetValue(typeof(T), out var del)) return;
            try
            {
                ((Action<T>)del)?.Invoke(evt);
            }
            catch (Exception e)
            {
                Debug.LogError($"[EventBus] Handler exception for {typeof(T).Name}: {e}");
            }
        }

        /// <summary>
        /// Remove all subscriptions during shutdown or test teardown.
        /// </summary>
        public static void Clear() => _handlers.Clear();
    }
}
