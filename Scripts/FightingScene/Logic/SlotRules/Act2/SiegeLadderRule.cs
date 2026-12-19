using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act2
{
    /// <summary>
    /// 2-1 Siege Ladder: X forms triples or pairs and R forms runs. Both can play singles.
    /// Triples outrank runs and pairs, which tie in tier and outrank singles.
    /// Use localization code BE and artwork S25.
    /// </summary>
    public class SiegeLadderRule : ISlotRule
    {
        public string RuleId => "2-1_SiegeLadder";
        public ActNumber Act => ActNumber.Act2;
        public bool IsFixed => false;
        public string LocalizationCode => "BE";
        public string ImageKey => "S25";

        private const int TierTriple = 3;
        private const int TierStraightOrPair = 2;
        private const int TierSingle = 1;

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            var (xTier, xPts) = EvaluateRegulator(slot.RegulatorCards);
            var (rTier, rPts) = EvaluateLiberator(slot.LiberatorCards);
            if (xTier != rTier) return xTier > rTier ? Faction.Regulator : Faction.Liberator;
            if (xPts != rPts) return xPts > rPts ? Faction.Regulator : Faction.Liberator;
            return null;
        }

        private static (int tier, int points) EvaluateRegulator(List<CardModel> cards)
        {
            if (cards == null || cards.Count == 0) return (0, 0);
            var groups = GroupByPoint(cards);
            int bestTriple = -1, bestTripleSum = 0;
            int bestPair = -1, bestPairSum = 0;
            foreach (var kv in groups)
            {
                if (kv.Value.Count >= 3 && kv.Key > bestTriple)
                {
                    bestTriple = kv.Key;
                    bestTripleSum = kv.Key * 3;
                }
                if (kv.Value.Count >= 2 && kv.Key > bestPair)
                {
                    bestPair = kv.Key;
                    bestPairSum = kv.Key * 2;
                }
            }
            if (bestTriple > 0) return (TierTriple, bestTripleSum);
            if (bestPair > 0) return (TierStraightOrPair, bestPairSum);
            return (TierSingle, MaxPoint(cards));
        }

        private static (int tier, int points) EvaluateLiberator(List<CardModel> cards)
        {
            if (cards == null || cards.Count == 0) return (0, 0);
            var straight = FindLongestStraight(cards);
            if (straight.Count >= 3)
            {
                int sum = 0;
                foreach (var p in straight) sum += p;
                return (TierStraightOrPair, sum);
            }
            return (TierSingle, MaxPoint(cards));
        }

        private static Dictionary<int, List<CardModel>> GroupByPoint(List<CardModel> cards)
        {
            var dict = new Dictionary<int, List<CardModel>>();
            foreach (var c in cards)
            {
                int p = c.EffectivePoint;
                if (!dict.TryGetValue(p, out var list)) dict[p] = list = new List<CardModel>();
                list.Add(c);
            }
            return dict;
        }

        private static int MaxPoint(List<CardModel> cards)
        {
            int m = 0;
            foreach (var c in cards) if (c.EffectivePoint > m) m = c.EffectivePoint;
            return m;
        }

        private static List<int> FindLongestStraight(List<CardModel> cards)
        {
            var distinct = new HashSet<int>();
            foreach (var c in cards) distinct.Add(c.EffectivePoint);
            var sorted = new List<int>(distinct);
            sorted.Sort();
            List<int> best = new List<int>(), cur = new List<int>();
            for (int i = 0; i < sorted.Count; i++)
            {
                if (cur.Count == 0 || sorted[i] == cur[cur.Count - 1] + 1) cur.Add(sorted[i]);
                else { if (cur.Count > best.Count) best = new List<int>(cur); cur.Clear(); cur.Add(sorted[i]); }
            }
            if (cur.Count > best.Count) best = cur;
            return best;
        }
    }
}
