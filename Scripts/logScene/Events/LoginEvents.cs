using PokerKing.Core;

namespace PokerKing.LoginSceneNS.Events
{
    /// <summary>Authentication succeeded and lobby preparation can begin.</summary>
    public struct LoginSucceededEvent : IGameEvent
    {
        public string PlayFabId;
        public string DisplayName;
    }

    /// <summary>Authentication failed due to input or connectivity.</summary>
    public struct LoginFailedEvent : IGameEvent
    {
        public string Reason;
    }

    /// <summary>Registration result.</summary>
    public struct RegisterResultEvent : IGameEvent
    {
        public bool Success;
        public string Message;
    }
}
