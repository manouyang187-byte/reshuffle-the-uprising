using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act1
{
    /// <summary>
    /// 1-4 Corrupt Council: add the gaps between the top two and bottom two values.
    ///   X wins when the combined gap exceeds five.
    ///   R wins at five or below.
    ///   R also wins with fewer than two cards in play.
    /// </summary>
    public class CorruptCouncilRule : ISlotRule
    {
        public string RuleId => "1-4_CorruptCouncil";
        public ActNumber Act => ActNumber.Act1;
        public bool IsFixed => false;
        public string LocalizationCode => "AD";
        public string ImageKey => "S14";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            var pts = new List<int>();
            foreach (var c in slot.RegulatorCards) pts.Add(c.EffectivePoint);
            foreach (var c in slot.LiberatorCards) pts.Add(c.EffectivePoint);
            if (pts.Count < 2) return Faction.Liberator;
            pts.Sort();
            int max = pts[pts.Count - 1];
            int max2 = pts[pts.Count - 2];
            int min = pts[0];
            int min2 = pts[1];
            int gap = (max - max2) + (min2 - min);
            return gap > 5 ? Faction.Regulator : Faction.Liberator;
        }
    }
}
