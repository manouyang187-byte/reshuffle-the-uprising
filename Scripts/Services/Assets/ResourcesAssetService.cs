using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PokerKing.Services.Assets
{
    /// <summary>
    /// Fallback loader using Resources.Load.
    ///
    /// Task.FromResult adapts a synchronous load to the shared interface.
    /// Use this implementation for simple prototypes or offline testing.
    ///
    /// The source folder must be named Resources.
    /// </summary>
    public class ResourcesAssetService : IAssetService
    {
        private readonly Dictionary<string, Object> _cache = new Dictionary<string, Object>();

        public Task<Sprite> LoadSpriteAsync(string path, CancellationToken ct = default) => LoadAsync<Sprite>(path, ct);

        public Task<AudioClip> LoadAudioClipAsync(string path, CancellationToken ct = default) => LoadAsync<AudioClip>(path, ct);

        public Task<T> LoadAsync<T>(string path, CancellationToken ct = default) where T : Object
        {
            if (string.IsNullOrEmpty(path)) return Task.FromResult<T>(null);
            ct.ThrowIfCancellationRequested();

            var key = $"{typeof(T).Name}:{path}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return Task.FromResult(cached as T);

            var asset = Resources.Load<T>(path);
            if (asset == null)
            {
                Debug.LogWarning($"[Assets] Resources.Load<{typeof(T).Name}>(\"{path}\") 返回 null。请确认文件存在于 Resources 文件夹下。");
                return Task.FromResult<T>(null);
            }
            _cache[key] = asset;
            return Task.FromResult(asset);
        }

        public void Release(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            var keysToRemove = new List<string>();
            foreach (var kv in _cache)
            {
                if (kv.Key.EndsWith(":" + path)) keysToRemove.Add(kv.Key);
            }
            foreach (var k in keysToRemove) _cache.Remove(k);
        }

        public void ReleaseAll()
        {
            _cache.Clear();
            Resources.UnloadUnusedAssets();
        }

        public void Dispose() => ReleaseAll();
    }
}
