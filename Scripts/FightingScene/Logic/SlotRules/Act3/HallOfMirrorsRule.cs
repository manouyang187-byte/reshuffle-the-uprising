using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act3
{
    /// <summary>3-2 Hall of Mirrors: subtract each card value from fourteen to reverse the ranks.</summary>
    public class HallOfMirrorsRule : ISlotRule
    {
        public string RuleId => "3-2_HallOfMirrors";
        public ActNumber Act => ActNumber.Act3;
        public bool IsFixed => false;
        public string LocalizationCode => "CB";
        public string ImageKey => "S32";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int Mirror(List<CardModel> cs)
            { int s = 0; foreach (var c in cs) s += 14 - c.EffectivePoint; return s; }
            int x = Mirror(slot.RegulatorCards), r = Mirror(slot.LiberatorCards);
            if (x == r) return null;
            return x > r ? Faction.Regulator : Faction.Liberator;
        }
    }
}
