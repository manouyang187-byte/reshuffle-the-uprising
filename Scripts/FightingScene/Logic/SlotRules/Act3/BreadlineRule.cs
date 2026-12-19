using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act3
{
    /// <summary>
    /// 3-5 Breadline: more cards win, but a total over twenty reduces the count to zero.
    /// </summary>
    public class BreadlineRule : ISlotRule
    {
        public string RuleId => "3-5_Breadline";
        public ActNumber Act => ActNumber.Act3;
        public bool IsFixed => false;
        public string LocalizationCode => "CE";
        public string ImageKey => "S35";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int Count(List<CardModel> cs)
            {
                int sum = 0; foreach (var c in cs) sum += c.EffectivePoint;
                return sum > 20 ? 0 : cs.Count;
            }
            int x = Count(slot.RegulatorCards), r = Count(slot.LiberatorCards);
            if (x == r) return null;
            return x > r ? Faction.Regulator : Faction.Liberator;
        }
    }
}
