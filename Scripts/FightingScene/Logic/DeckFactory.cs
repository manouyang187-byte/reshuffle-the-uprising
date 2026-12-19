using System;
using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic
{
    /// <summary>
    /// Build a deck of 52 standard cards plus two jokers.
    /// Use the supplied seed for a repeatable shuffle.
    /// </summary>
    public static class DeckFactory
    {
        public static Queue<CardModel> CreateShuffledDeck(int seed, Faction selfFaction)
        {
            var list = new List<CardModel>(54);
            var suits = new[] { CardSuit.Spade, CardSuit.Heart, CardSuit.Diamond, CardSuit.Club };
            int uid = 0;
            foreach (var s in suits)
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    list.Add(new CardModel
                    {
                        Uid = $"{(int)s}-{rank}-{uid++}",
                        Suit = s,
                        Rank = (CardRank)rank
                    });
                }
            }

            // Both factions include both jokers in their local deck.
            list.Add(new CardModel { Uid = $"jx-{uid++}", Suit = CardSuit.JokerX, Rank = CardRank.Joker });
            list.Add(new CardModel { Uid = $"jr-{uid++}", Suit = CardSuit.JokerR, Rank = CardRank.Joker });

            // Fisher-Yates shuffle
            var rng = new System.Random(seed);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return new Queue<CardModel>(list);
        }

        /// <summary>Draw up to the requested number of cards.</summary>
        public static List<CardModel> Draw(Queue<CardModel> deck, int n)
        {
            var ret = new List<CardModel>(n);
            for (int i = 0; i < n && deck.Count > 0; i++) ret.Add(deck.Dequeue());
            return ret;
        }
    }
}
