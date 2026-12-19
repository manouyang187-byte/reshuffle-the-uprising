using PokerKing.Core;
using PokerKing.Models;

namespace PokerKing.LobbyScene.Events
{
    /// <summary>The player profile is ready.</summary>
    public struct PlayerProfileLoadedEvent : IGameEvent
    {
        public PlayerModel Player;
    }

    /// <summary>A character selection changed for one faction.</summary>
    public struct CharacterSelectedEvent : IGameEvent
    {
        public Faction Faction;
        public string CharacterId;
    }

    /// <summary>Matchmaking status changed.</summary>
    public struct MatchStatusEvent : IGameEvent
    {
        public enum Phase { Searching, Found, Cancelled, Failed }
        public Phase Status;
        public string Message;
    }
}
