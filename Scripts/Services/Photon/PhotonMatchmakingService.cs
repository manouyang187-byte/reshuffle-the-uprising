using System;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using PokerKing.Core;
using UnityEngine;

namespace PokerKing.Services.Photon
{
    /// <summary>
    /// Match two players in a random PUN room.
    /// Attach to the persistent GameManager so the connection survives scene changes.
    /// </summary>
    public class PhotonMatchmakingService : MonoBehaviour, IMatchmakingService, IConnectionCallbacks, IMatchmakingCallbacks, IInRoomCallbacks
    {
        public bool IsConnected => PhotonNetwork.IsConnected;
        public bool IsInRoom => PhotonNetwork.InRoom;

        public event Action OnConnectedToMaster;
        public event Action<string> OnDisconnected;
        public event Action OnMatchStarted;
        public event Action OnOpponentJoined;
        public event Action<string> OnMatchFailed;

        private bool _matchmakingRequested;

        private void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
        private void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

        public void Connect(string nickname)
        {
            PhotonNetwork.NickName = string.IsNullOrEmpty(nickname) ? "Player" : nickname;
            PhotonNetwork.AutomaticallySyncScene = true;

            if (PhotonNetwork.IsConnected)
            {
                OnConnectedToMaster?.Invoke();
                return;
            }
            PhotonNetwork.ConnectUsingSettings();
        }

        public void StartMatchmaking()
        {
            if (!PhotonNetwork.IsConnected)
            {
                OnMatchFailed?.Invoke("NotConnected");
                return;
            }

            _matchmakingRequested = true;
            PhotonNetwork.JoinRandomRoom();
        }

        public void CancelMatchmaking()
        {
            _matchmakingRequested = false;
            if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
        }

        public void Disconnect()
        {
            _matchmakingRequested = false;
            if (PhotonNetwork.IsConnected) PhotonNetwork.Disconnect();
        }

        // ============== Callbacks ==============

        void IConnectionCallbacks.OnConnected() { }
        void IConnectionCallbacks.OnConnectedToMaster() => OnConnectedToMaster?.Invoke();
        void IConnectionCallbacks.OnDisconnected(DisconnectCause cause)
        {
            _matchmakingRequested = false;
            OnDisconnected?.Invoke(cause.ToString());
        }
        void IConnectionCallbacks.OnRegionListReceived(RegionHandler regionHandler) { }
        void IConnectionCallbacks.OnCustomAuthenticationResponse(System.Collections.Generic.Dictionary<string, object> data) { }
        void IConnectionCallbacks.OnCustomAuthenticationFailed(string debugMessage)
            => OnMatchFailed?.Invoke($"Auth failed: {debugMessage}");

        void IMatchmakingCallbacks.OnFriendListUpdate(System.Collections.Generic.List<FriendInfo> friendList) { }
        void IMatchmakingCallbacks.OnCreatedRoom() { }
        void IMatchmakingCallbacks.OnCreateRoomFailed(short returnCode, string message)
            => OnMatchFailed?.Invoke($"CreateRoom failed: {message}");

        void IMatchmakingCallbacks.OnJoinedRoom() => OnMatchStarted?.Invoke();

        void IMatchmakingCallbacks.OnJoinRoomFailed(short returnCode, string message)
            => OnMatchFailed?.Invoke($"JoinRoom failed: {message}");

        void IMatchmakingCallbacks.OnJoinRandomFailed(short returnCode, string message)
        {
            if (!_matchmakingRequested) return;
            // Create a room when no existing room is available.
            // Store the randomly chosen master faction in room properties so the peer can infer its side.
            int masterFaction = UnityEngine.Random.value < 0.5f
                ? (int)PokerKing.Models.Faction.Regulator
                : (int)PokerKing.Models.Faction.Liberator;

            var options = new RoomOptions
            {
                MaxPlayers = Constants.PhotonMaxPlayers,
                IsVisible = true,
                IsOpen = true,
                CustomRoomProperties = new Hashtable
                {
                    { Constants.PhotonRoomPropAct, (int)PokerKing.Models.ActNumber.Act1 },
                    { Constants.PhotonRoomPropPhase, (int)PokerKing.Models.BattlePhase.None },
                    { Constants.PhotonRoomPropMasterFaction, masterFaction }
                },
                CustomRoomPropertiesForLobby = new[] { Constants.PhotonRoomPropAct, Constants.PhotonRoomPropPhase }
            };
            PhotonNetwork.CreateRoom(null, options);
        }

        void IMatchmakingCallbacks.OnLeftRoom() { }

        void IInRoomCallbacks.OnPlayerEnteredRoom(Player newPlayer)
        {
            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount >= 2)
            {
                OnOpponentJoined?.Invoke();
            }
        }

        void IInRoomCallbacks.OnPlayerLeftRoom(Player otherPlayer)
            => OnMatchFailed?.Invoke("OpponentLeft");

        void IInRoomCallbacks.OnRoomPropertiesUpdate(Hashtable propertiesThatChanged) { }
        void IInRoomCallbacks.OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps) { }
        void IInRoomCallbacks.OnMasterClientSwitched(Player newMasterClient) { }
    }
}
