using PokerKing.Services.Assets;
using PokerKing.Services.Audio;
using PokerKing.Services.Localization;
using PokerKing.Services.Persistence;
using PokerKing.Services.PlayFab;
using PokerKing.Services.Photon;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PokerKing.Core
{
    /// <summary>
    /// Registers persistent services and exposes the shared scene loader.
    /// Attach to a root object in LoginScene so it survives scene changes.
    ///
    /// Service initialization order matters.
    ///   Register persistence first so localization can read saved preferences.
    ///   Register asset loading before views request resources.
    ///   Localization restores the saved language during initialization.
    ///   Audio, PlayFab and Photon can then start independently.
    ///
    /// Cleanup follows two lifetime boundaries.
    ///   On scene unload, release the asset service's cached handles.
    ///   On exit, dispose services and clear the event bus and service registry.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameManager : Singleton<GameManager>
    {
        [Header("Bootstrap")]
        [SerializeField] private bool autoBootstrapServices = true;
        [SerializeField] private bool releaseAssetsOnSceneUnload = true;

        public SceneLoader SceneLoader { get; private set; }

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();
            SceneLoader = gameObject.AddComponent<SceneLoader>();

            if (autoBootstrapServices)
            {
                BootstrapServices();
            }

            if (releaseAssetsOnSceneUnload)
            {
                SceneManager.sceneUnloaded += OnSceneUnloaded;
            }
        }

        /// <summary>
        /// Register new services here.
        /// To use Resources instead of Addressables, replace the asset registration below.
        ///     ServiceLocator.Register&lt;IAssetService&gt;(new ResourcesAssetService());
        /// </summary>
        private void BootstrapServices()
        {
            ServiceLocator.Register<IPersistenceService>(new PlayerPrefsPersistenceService());
            ServiceLocator.Register<IAssetService>(new AddressablesAssetService());
            ServiceLocator.Register<ILocalizationService>(new LocalizationService());
            ServiceLocator.Register<IAudioService>(gameObject.AddComponent<AudioService>());
            ServiceLocator.Register<IAuthService>(new PlayFabAuthService());
            ServiceLocator.Register<IPlayerDataService>(new PlayFabPlayerDataService());
            ServiceLocator.Register<IMatchmakingService>(gameObject.AddComponent<PhotonMatchmakingService>());

            Debug.Log("[GameManager] Services bootstrapped.");
        }

        private void OnSceneUnloaded(Scene scene)
        {
            // Release every handle owned by this service on scene unload.
            // Other Addressables references can keep shared assets alive.
            // Use targeted releases if assets must remain cached between scenes.
            if (ServiceLocator.TryGet<IAssetService>(out var assets))
            {
                assets.ReleaseAll();
            }
        }

        protected override void OnApplicationQuit()
        {
            base.OnApplicationQuit();
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            DisposeAllServices();
            EventBus.Clear();
            ServiceLocator.Clear();
        }

        private static void DisposeAllServices()
        {
            // Dispose higher-level services before their dependencies.
            if (ServiceLocator.TryGet<IMatchmakingService>(out var match) && match is System.IDisposable d1) d1.Dispose();
            if (ServiceLocator.TryGet<IAuthService>(out var auth) && auth is System.IDisposable d2) d2.Dispose();
            if (ServiceLocator.TryGet<IPlayerDataService>(out var pd) && pd is System.IDisposable d3) d3.Dispose();
            if (ServiceLocator.TryGet<IAudioService>(out var au) && au is System.IDisposable d4) d4.Dispose();
            if (ServiceLocator.TryGet<ILocalizationService>(out var loc)) loc.Dispose();
            if (ServiceLocator.TryGet<IAssetService>(out var assets)) assets.Dispose();
            if (ServiceLocator.TryGet<IPersistenceService>(out var ps) && ps is System.IDisposable d5) d5.Dispose();
        }
    }
}
