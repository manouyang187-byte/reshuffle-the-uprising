using PokerKing.Core;
using PokerKing.LobbyScene.Events;
using PokerKing.LobbyScene.Views;
using PokerKing.Services.Photon;
using PokerKing.Services.PlayFab;
using UnityEngine;

namespace PokerKing.LobbyScene.Controllers
{
    /// <summary>
    /// Lobby controller on the launcher object.
    /// Responsibilities
    ///   Display the current profile at startup.
    ///   Check available chips, connect to Photon and join a random room.
    ///   Toggle the character panel.
    ///   Enter FightingScene when the match is ready.
    ///   On sign-out, disconnect Photon, log out of PlayFab, clear local data and return to LoginScene.
    /// Pair named subscriptions with cleanup in OnDestroy.
    /// </summary>
    public class LobbyController : MonoBehaviour
    {
        [SerializeField] private LobbyView lobbyView;

        private IPlayerDataService _playerData;
        private IMatchmakingService _match;
        private IAuthService _auth;
        private CharacterSelectionController _characterController;

        private bool _matching;
        private bool _busySignOut;

        private void Awake()
        {
            if (lobbyView == null) lobbyView = FindObjectOfType<LobbyView>(true);
        }

        private void Start()
        {
            _playerData = ServiceLocator.Get<IPlayerDataService>();
            _match = ServiceLocator.Get<IMatchmakingService>();
            _auth = ServiceLocator.Get<IAuthService>();

            BindViewEvents();
            BindMatchEvents();

            var player = _playerData?.Current;
            if (player != null)
            {
                lobbyView.ProfileView?.Bind(player);
                _characterController = new CharacterSelectionController(lobbyView.CharacterSelectionView, player);
                EventBus.Publish(new PlayerProfileLoadedEvent { Player = player });
            }
            else
            {
                Debug.LogWarning("[LobbyController] PlayerData.Current 为空，可能未登录或拉取失败。");
            }
        }

        private void OnDestroy()
        {
            UnbindViewEvents();
            UnbindMatchEvents();

            // Detach the character selection handlers.
            _characterController?.Dispose();
            _characterController = null;
        }

        // ============== UI ==============

        private void BindViewEvents()
        {
            if (lobbyView == null) return;
            lobbyView.OnMatchClicked += HandleMatchClicked;
            lobbyView.OnCharacterChoiceClicked += HandleCharacterClicked;
            lobbyView.OnSettingClicked += HandleSettingClicked;
            lobbyView.OnRulesClicked += HandleRulesClicked;
            lobbyView.OnInfoClicked += HandleInfoClicked;
            lobbyView.OnSignOutClicked += HandleSignOutClicked;
        }

        private void UnbindViewEvents()
        {
            if (lobbyView == null) return;
            lobbyView.OnMatchClicked -= HandleMatchClicked;
            lobbyView.OnCharacterChoiceClicked -= HandleCharacterClicked;
            lobbyView.OnSettingClicked -= HandleSettingClicked;
            lobbyView.OnRulesClicked -= HandleRulesClicked;
            lobbyView.OnInfoClicked -= HandleInfoClicked;
            lobbyView.OnSignOutClicked -= HandleSignOutClicked;
        }

        private void HandleSettingClicked() => Debug.Log("[Lobby] Setting clicked");
        private void HandleRulesClicked() => Debug.Log("[Lobby] Rules clicked");
        private void HandleInfoClicked() => Debug.Log("[Lobby] Info clicked");

        private void HandleSignOutClicked()
        {
            if (_busySignOut) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.SceneLoader == null || gm.SceneLoader.IsLoading)
            {
                Debug.LogWarning("[LobbyController] 无法注销：SceneLoader 未就绪。");
                return;
            }

            _busySignOut = true;
            _matching = false;

            lobbyView?.HideMatchPanel();
            lobbyView?.SetMatchInteractable(true);

            UnbindMatchEvents();
            _match?.CancelMatchmaking();
            _match?.Disconnect();

            _auth?.Logout();
            _playerData?.ClearCachedProfile();

            gm.SceneLoader.LoadScene(Constants.SceneLogin);
        }

        private void HandleCharacterClicked()
        {
            var panel = lobbyView.CharacterSelectionView;
            if (panel != null) panel.Toggle();
        }

        private void HandleMatchClicked()
        {
            if (_matching) return;
            var player = _playerData?.Current;
            if (player == null)
            {
                Debug.LogWarning("玩家数据未就绪");
                return;
            }
            if (!player.HasEnoughEntryFee(Constants.EntryChipsCost))
            {
                EventBus.Publish(new MatchStatusEvent
                {
                    Status = MatchStatusEvent.Phase.Failed,
                    Message = $"筹码不足（需要{Constants.EntryChipsCost}）"
                });
                return;
            }

            _matching = true;
            lobbyView.SetMatchInteractable(false);
            lobbyView.ShowMatchPanel();
            EventBus.Publish(new MatchStatusEvent { Status = MatchStatusEvent.Phase.Searching });

            if (_match.IsConnected)
            {
                _match.StartMatchmaking();
            }
            else
            {
                _match.Connect(player.DisplayName);
            }
        }

        // ============== Match ==============

        private void BindMatchEvents()
        {
            _match.OnConnectedToMaster += OnConnectedToMaster;
            _match.OnMatchStarted += OnMatchStarted;
            _match.OnOpponentJoined += OnOpponentJoined;
            _match.OnMatchFailed += OnMatchFailed;
            _match.OnDisconnected += OnDisconnected;
        }

        private void UnbindMatchEvents()
        {
            if (_match == null) return;
            _match.OnConnectedToMaster -= OnConnectedToMaster;
            _match.OnMatchStarted -= OnMatchStarted;
            _match.OnOpponentJoined -= OnOpponentJoined;
            _match.OnMatchFailed -= OnMatchFailed;
            _match.OnDisconnected -= OnDisconnected;
        }

        private void OnConnectedToMaster()
        {
            if (_matching) _match.StartMatchmaking();
        }

        private void OnMatchStarted()
        {
            EventBus.Publish(new MatchStatusEvent { Status = MatchStatusEvent.Phase.Searching, Message = "等待对手..." });
        }

        private void OnOpponentJoined()
        {
            EventBus.Publish(new MatchStatusEvent { Status = MatchStatusEvent.Phase.Found });
            if (Photon.Pun.PhotonNetwork.IsMasterClient)
            {
                Photon.Pun.PhotonNetwork.LoadLevel(Constants.SceneFighting);
            }
        }

        private void OnMatchFailed(string reason)
        {
            _matching = false;
            lobbyView.SetMatchInteractable(true);
            lobbyView.HideMatchPanel();
            EventBus.Publish(new MatchStatusEvent { Status = MatchStatusEvent.Phase.Failed, Message = reason });
        }

        private void OnDisconnected(string cause)
        {
            _matching = false;
            lobbyView.SetMatchInteractable(true);
            lobbyView.HideMatchPanel();
            EventBus.Publish(new MatchStatusEvent { Status = MatchStatusEvent.Phase.Cancelled, Message = cause });
        }

        public string GetSelectedCharacterId(PokerKing.Models.Faction f)
        {
            if (_characterController == null) return null;
            return f == PokerKing.Models.Faction.Regulator
                ? _characterController.CurrentRegulator.Id
                : _characterController.CurrentLiberator.Id;
        }
    }
}
