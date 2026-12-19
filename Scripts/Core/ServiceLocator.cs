using System;
using System.Collections.Generic;
using UnityEngine;

namespace PokerKing.Core
{
    /// <summary>
    /// Central registry for services such as PlayFab, Photon and localization.
    /// Controllers resolve interfaces so tests can substitute implementations.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _services[typeof(T)] = service;
        }

        public static void Unregister<T>() where T : class
        {
            _services.Remove(typeof(T));
        }

        public static T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var svc)) return svc as T;
            Debug.LogError($"[ServiceLocator] 未注册服务 {typeof(T).Name}");
            return null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out var svc))
            {
                service = svc as T;
                return service != null;
            }
            service = null;
            return false;
        }

        public static void Clear() => _services.Clear();
    }
}
