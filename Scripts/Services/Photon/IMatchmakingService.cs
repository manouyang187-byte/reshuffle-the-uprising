using System;

namespace PokerKing.Services.Photon
{
    /// <summary>
    /// Expose game-level matchmaking events over Photon Realtime and PUN.
    /// </summary>
    public interface IMatchmakingService
    {
        bool IsConnected { get; }
        bool IsInRoom { get; }

        event Action OnConnectedToMaster;
        event Action<string> OnDisconnected;
        event Action OnMatchStarted;          // The client joined a room and is waiting for a peer.
        event Action OnOpponentJoined;        // The opponent joined and the battle scene can load.
        event Action<string> OnMatchFailed;   // Matchmaking failure reason

        /// <summary>Connect to Photon using the AppId configured in PhotonServerSettings.</summary>
        void Connect(string nickname);

        /// <summary>Join a random room or create one when none is available.</summary>
        void StartMatchmaking();

        /// <summary>Cancel matchmaking or leave the current room.</summary>
        void CancelMatchmaking();

        /// <summary>Disconnect from Photon.</summary>
        void Disconnect();
    }
}
