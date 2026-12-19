using System;

namespace PokerKing.Models
{
    /// <summary>
    /// Tracks played and discarded cards.
    /// Count by rank, suit and faction. Track the two jokers separately.
    ///
    /// Record a card when a player
    ///   places it during Lure or Deploy, or
    ///   discards it to activate a skill or meet the hand limit.
    ///
    /// The tracker treats plays and discards as public information.
    /// BattleController mirrors the peer's records through Photon events.
    /// </summary>
    [Serializable]
    public class DiscardPileTracker
    {
        // [rank 1..13][suit 0..3][faction 0..1]
        // Suit indices match CardSuit: spades, hearts, diamonds, clubs.
        // faction: 0=Regulator, 1=Liberator
        private readonly int[,,] _counts = new int[14, 4, 2];

        public JokerStatus JokerXStatus { get; private set; } = JokerStatus.NotAppeared;
        public JokerStatus JokerRStatus { get; private set; } = JokerStatus.NotAppeared;

        /// <summary>Notify the tracker UI to refresh the affected rank.</summary>
        public event Action<CardModel, Faction> OnRecorded;
        public event Action OnJokerStatusChanged;

        /// <summary>
        /// Record a played or discarded card.
        /// Jokers change status to Used without entering the rank counts.
        /// </summary>
        public void Record(CardModel card, Faction owner)
        {
            if (card == null) return;
            if (card.IsJoker)
            {
                if (card.Suit == CardSuit.JokerX) JokerXStatus = JokerStatus.Used;
                else if (card.Suit == CardSuit.JokerR) JokerRStatus = JokerStatus.Used;
                OnJokerStatusChanged?.Invoke();
                OnRecorded?.Invoke(card, owner);
                return;
            }
            int rank = (int)card.Rank;
            int suit = (int)card.Suit;
            if (rank < 1 || rank > 13 || suit < 0 || suit > 3) return;
            _counts[rank, suit, (int)owner]++;
            OnRecorded?.Invoke(card, owner);
        }

        /// <summary>
        /// Undo a previous <see cref="Record"/> when a card returns to hand.
        /// Compare the acting faction with the viewer to restore a joker to the correct hand.
        /// </summary>
        public bool TryUndoRecord(CardModel card, Faction actingPlayerFaction, Faction viewerSelfFaction)
        {
            if (card == null) return false;
            if (card.IsJoker)
                return TryUndoJokerFromBoard(card.Suit, actingPlayerFaction == viewerSelfFaction);

            int rank = (int)card.Rank;
            int suit = (int)card.Suit;
            if (rank < 1 || rank > 13 || suit < 0 || suit > 3) return false;
            int f = (int)actingPlayerFaction;
            if (_counts[rank, suit, f] <= 0) return false;
            _counts[rank, suit, f]--;
            OnRecorded?.Invoke(card, actingPlayerFaction);
            return true;
        }

        private bool TryUndoJokerFromBoard(CardSuit jokerSuit, bool returnsToLocalSelfHand)
        {
            if (jokerSuit == CardSuit.JokerX)
            {
                if (JokerXStatus != JokerStatus.Used) return false;
                JokerXStatus = returnsToLocalSelfHand ? JokerStatus.Self : JokerStatus.Opponent;
            }
            else if (jokerSuit == CardSuit.JokerR)
            {
                if (JokerRStatus != JokerStatus.Used) return false;
                JokerRStatus = returnsToLocalSelfHand ? JokerStatus.Self : JokerStatus.Opponent;
            }
            else return false;

            OnJokerStatusChanged?.Invoke();
            return true;
        }

        /// <summary>Track the destination of a newly dealt joker.</summary>
        public void MarkJokerInHand(CardSuit jokerSuit, bool toSelf)
        {
            var status = toSelf ? JokerStatus.Self : JokerStatus.Opponent;
            if (jokerSuit == CardSuit.JokerX) JokerXStatus = status;
            else if (jokerSuit == CardSuit.JokerR) JokerRStatus = status;
            else return;
            OnJokerStatusChanged?.Invoke();
        }

        public int CountByFaction(int rank, CardSuit suit, Faction faction)
        {
            if (rank < 1 || rank > 13) return 0;
            return _counts[rank, (int)suit, (int)faction];
        }

        public int CountTotal(int rank, CardSuit suit)
        {
            if (rank < 1 || rank > 13) return 0;
            return _counts[rank, (int)suit, 0] + _counts[rank, (int)suit, 1];
        }

        public void Reset()
        {
            Array.Clear(_counts, 0, _counts.Length);
            JokerXStatus = JokerStatus.NotAppeared;
            JokerRStatus = JokerStatus.NotAppeared;
            OnJokerStatusChanged?.Invoke();
        }
    }
}
