using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act2
{
    /// <summary>
    /// 2-3 Grand Rally: score only the most common suit across both sides.
    /// Break frequency ties in order of hearts, spades, diamonds, then clubs.
    /// </summary>
    public class GrandRallyRule : ISlotRule
    {
        public string RuleId => "2-3_GrandRally";
        public ActNumber Act => ActNumber.Act2;
        public bool IsFixed => false;
        public string LocalizationCode => "BC";
        public string ImageKey => "S23";

        private static readonly Dictionary<CardSuit, int> SuitPriority = new Dictionary<CardSuit, int>
        {
            { CardSuit.Heart,   4 },
            { CardSuit.Spade,   3 },
            { CardSuit.Diamond, 2 },
            { CardSuit.Club,    1 }
        };

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            var counts = new Dictionary<CardSuit, int>();
            void Tally(IEnumerable<CardModel> cs)
            {
                foreach (var c in cs)
                {
                    if (c.IsJoker) continue;
                    counts.TryGetValue(c.Suit, out var n);
                    counts[c.Suit] = n + 1;
                }
            }
            Tally(slot.RegulatorCards); Tally(slot.LiberatorCards);

            CardSuit? main = null;
            int bestCount = 0, bestPriority = 0;
            foreach (var kv in counts)
            {
                int prio = SuitPriority.TryGetValue(kv.Key, out var p) ? p : 0;
                if (kv.Value > bestCount || (kv.Value == bestCount && prio > bestPriority))
                {
                    bestCount = kv.Value;
                    bestPriority = prio;
                    main = kv.Key;
                }
            }
            if (main == null) return null;

            int Sum(List<CardModel> cs)
            { int s = 0; foreach (var c in cs) if (c.Suit == main.Value) s += c.EffectivePoint; return s; }
            int x = Sum(slot.RegulatorCards), r = Sum(slot.LiberatorCards);
            if (x == r) return null;
            return x > r ? Faction.Regulator : Faction.Liberator;
        }
    }
}
