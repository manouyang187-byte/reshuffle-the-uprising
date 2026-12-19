using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic
{
    /// <summary>
    /// Sort cards for display without changing the battle model.
    /// </summary>
    public static class CardSceneSortUtility
    {
        public enum Mode
        {
            BySuit,
            ByRank
        }

        /// <summary>Suit order is spades, hearts, diamonds, clubs, then jokers. Rank sorting breaks ties by suit.</summary>
        public static int Compare(CardModel a, CardModel b, Mode mode)
        {
            if (ReferenceEquals(a, b)) return 0;
            if (a == null) return -1;
            if (b == null) return 1;

            return mode == Mode.BySuit ? CompareBySuitThenRank(a, b) : CompareByRankThenSuit(a, b);
        }

        private static int CompareBySuitThenRank(CardModel a, CardModel b)
        {
            if (a.IsJoker && b.IsJoker) return ((int)a.Suit).CompareTo((int)b.Suit);
            if (a.IsJoker) return 1;
            if (b.IsJoker) return -1;

            int s = ((int)a.Suit).CompareTo((int)b.Suit);
            if (s != 0) return s;
            return a.RawPoint.CompareTo(b.RawPoint);
        }

        private static int CompareByRankThenSuit(CardModel a, CardModel b)
        {
            if (a.IsJoker && b.IsJoker) return ((int)a.Suit).CompareTo((int)b.Suit);
            if (a.IsJoker) return 1;
            if (b.IsJoker) return -1;

            int rp = a.RawPoint.CompareTo(b.RawPoint);
            if (rp != 0) return rp;
            return ((int)a.Suit).CompareTo((int)b.Suit);
        }
    }
}
