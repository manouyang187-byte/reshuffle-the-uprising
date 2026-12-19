using System;

namespace PokerKing.Models
{
    /// <summary>
    /// Card rank and suit used by slot rules.
    /// IsRevealed controls the hidden reinforcement choice.
    ///
    /// PointOverride / EffectivePoint：
    ///   Skills can change settlement points without modifying the rank.
    ///   Rules can read EffectivePoint until BattleSettler clears the overrides.
    /// </summary>
    [Serializable]
    public class CardModel
    {
        public string Uid;
        public CardSuit Suit;
        public CardRank Rank;
        public bool IsRevealed = true;
        public bool IsLocked = false;     // Locked Lure cards are candidates for the rebel's effect.

        /// <summary>Use RawPoint when no override is set.</summary>
        public int? PointOverride;

        public int RawPoint => Rank == CardRank.Joker ? 0 : (int)Rank;

        /// <summary>Prefer the temporary value over the original points.</summary>
        public int EffectivePoint => PointOverride ?? RawPoint;

        public bool IsJoker => Suit == CardSuit.JokerX || Suit == CardSuit.JokerR;
        public bool IsFaceCard => Rank == CardRank.Jack || Rank == CardRank.Queen || Rank == CardRank.King;
        public bool IsOdd => RawPoint % 2 == 1;
        public bool IsEven => RawPoint > 0 && RawPoint % 2 == 0;

        public CardModel Clone()
        {
            return new CardModel
            {
                Uid = Uid,
                Suit = Suit,
                Rank = Rank,
                IsRevealed = IsRevealed,
                IsLocked = IsLocked,
                PointOverride = PointOverride
            };
        }

        public override string ToString() => IsJoker ? Suit.ToString() : $"{Suit}-{Rank}";
    }
}
