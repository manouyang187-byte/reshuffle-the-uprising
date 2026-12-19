using UnityEngine;

namespace PokerKing.Core
{
    /// <summary>
    /// Base class for a singleton that survives scene changes.
    /// Resolve the instance lazily when the scene has no assigned instance.
    /// </summary>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;
        private static readonly object _lock = new object();
        private static bool _applicationIsQuitting;

        public static T Instance
        {
            get
            {
                if (_applicationIsQuitting) return null;

                lock (_lock)
                {
                    if (_instance != null) return _instance;

                    _instance = FindObjectOfType<T>();
                    if (_instance != null) return _instance;

                    var go = new GameObject($"[Singleton] {typeof(T).Name}");
                    _instance = go.AddComponent<T>();
                    DontDestroyOnLoad(go);
                    return _instance;
                }
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this as T;
            // Detach child objects before calling DontDestroyOnLoad on the root.
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }

            DontDestroyOnLoad(gameObject);
            OnSingletonAwake();
        }

        protected virtual void OnSingletonAwake() { }

        protected virtual void OnApplicationQuit()
        {
            _applicationIsQuitting = true;
        }
    }
}
