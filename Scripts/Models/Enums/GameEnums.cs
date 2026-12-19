namespace PokerKing.Models
{
    /// <summary>Faction codes used throughout the game.</summary>
    public enum Faction
    {
        Regulator = 0,   // X: regulators
        Liberator = 1    // R: liberators
    }

    /// <summary>Card suits</summary>
    public enum CardSuit
    {
        Spade   = 0, // Spades
        Heart   = 1, // Hearts
        Diamond = 2, // Diamonds
        Club    = 3, // Clubs
        JokerX  = 4, // Regulator joker
        JokerR  = 5  // Liberator joker
    }

    /// <summary>Ace is 1, jack 11, queen 12 and king 13. Jokers are separate.</summary>
    public enum CardRank
    {
        Ace   = 1,
        Two   = 2, Three = 3, Four = 4, Five = 5, Six = 6, Seven = 7,
        Eight = 8, Nine  = 9, Ten  = 10,
        Jack  = 11, Queen = 12, King = 13,
        Joker = 0
    }

    /// <summary>The three acts.</summary>
    public enum ActNumber { Act1 = 1, Act2 = 2, Act3 = 3 }

    /// <summary>Battle phases.</summary>
    public enum BattlePhase
    {
        None       = 0,
        Lure       = 1, // Lure
        Reinforce  = 2, // Reinforce
        Deploy     = 3, // Deploy
        Discard    = 4, // Discard for hand overflow or a skill cost
        Settle     = 5, // Settlement
        ActChoice  = 6, // The Act II winner chooses whether to play overtime.
        GameOver   = 7
    }

    /// <summary>Authentication methods.</summary>
    public enum LoginMethod
    {
        EmailPassword = 0,
        CustomId      = 1, // Locally stored custom ID for automatic sign-in
        Guest         = 2
    }

    /// <summary>Current location of the X and R jokers.</summary>
    public enum JokerStatus
    {
        NotAppeared = 0,   // Unseen in the draw pile
        Self        = 1,   // Local hand
        Opponent    = 2,   // Opponent's hand
        Used        = 3    // Played on the board
    }

    /// <summary>Opponent activity in the current phase.</summary>
    public enum OpponentTurnStatus
    {
        Waiting        = 0, // Waiting for the opponent
        ActionComplete = 1  // Opponent finished
    }
}
