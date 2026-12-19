using PokerKing.Models;

namespace PokerKing.Services.Assets
{
    /// <summary>
    /// Centralized Addressables keys.
    /// Simplified addresses use filenames without folders or extensions.
    /// Examples
    ///     Assets/GameAssets/Resource/W_managed/outgame/C_resource/X1.jpg  →  Address: "X1"
    ///     Assets/GameAssets/Resource/W_managed/Ingame/Cards/cardClubs5.png →  Address: "cardClubs5"
    ///     Assets/GameAssets/Resource/W_managed/Ingame/S_resource/S11.png  →  Address: "S11"
    ///
    /// Adjust the root constants if addresses begin to include folders again.
    /// </summary>
    public static class AssetPaths
    {
        // Character portraits X1 through X5 and R1 through R5
        public static class Characters
        {
            public static string Portrait(string characterShortId)
                => string.IsNullOrEmpty(characterShortId) ? null : characterShortId;
        }

        // Card artwork
        public static class Cards
        {
            public const string Back   = "Card_back";
            public const string JokerX = "X_Card";
            public const string JokerR = "R_Card";

            /// <summary>Build a key from suit and rank, with dedicated keys for jokers.</summary>
            public static string ForCard(CardSuit suit, CardRank rank)
            {
                if (suit == CardSuit.JokerX) return JokerX;
                if (suit == CardSuit.JokerR) return JokerR;

                string suitName = suit switch
                {
                    CardSuit.Spade   => "Spades",
                    CardSuit.Heart   => "Hearts",
                    CardSuit.Diamond => "Diamonds",
                    CardSuit.Club    => "Clubs",
                    _ => null
                };
                if (suitName == null) return null;

                string rankName = rank switch
                {
                    CardRank.Ace   => "A",
                    CardRank.Jack  => "J",
                    CardRank.Queen => "Q",
                    CardRank.King  => "K",
                    _ => ((int)rank).ToString()
                };
                return $"card{suitName}{rankName}";
            }
        }

        // Slot backgrounds S11 through S35
        public static class Slots
        {
            public static string ForImageKey(string imageKey)
                => string.IsNullOrEmpty(imageKey) ? null : imageKey;
        }

        // Faction chip icons X_chips and R_chips
        public static class Chips
        {
            public const string X = "X_chips";
            public const string R = "R_chips";
            /// <summary>Shared pot icon after reconciliation.</summary>
            public const string SharedPot = "S_chips";

            public static string For(Faction faction)
                => faction == Faction.Regulator ? X : R;
        }
    }
}
