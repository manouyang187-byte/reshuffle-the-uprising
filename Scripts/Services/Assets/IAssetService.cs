using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PokerKing.Services.Assets
{
    /// <summary>
    /// Task-based asset loading interface.
    /// Callers await results rather than blocking the main thread.
    ///
    /// Implementation contract
    ///   Dispose cached handles at shutdown.
    ///   Reuse cached assets for repeated requests to the same path.
    ///   Respect cancellation where possible and let views discard stale results.
    /// </summary>
    public interface IAssetService : IDisposable
    {
        Task<Sprite> LoadSpriteAsync(string path, CancellationToken ct = default);
        Task<AudioClip> LoadAudioClipAsync(string path, CancellationToken ct = default);
        Task<T> LoadAsync<T>(string path, CancellationToken ct = default) where T : UnityEngine.Object;

        /// <summary>Release one cached asset reference.</summary>
        void Release(string path);

        /// <summary>Clear all cached assets at scene unload or exit.</summary>
        void ReleaseAll();
    }
}
