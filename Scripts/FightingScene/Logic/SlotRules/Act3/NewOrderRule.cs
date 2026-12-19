using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act3
{
    /// <summary>
    /// 3-3 New Order reverses Silent Checkpoint.
    ///   X wins below 15 or from 26 through 35. R wins otherwise.
    /// </summary>
    public class NewOrderRule : ISlotRule
    {
        public string RuleId => "3-3_NewOrder";
        public ActNumber Act => ActNumber.Act3;
        public bool IsFixed => false;
        public string LocalizationCode => "CC";
        public string ImageKey => "S33";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int total = 0;
            foreach (var c in slot.RegulatorCards) total += c.EffectivePoint;
            foreach (var c in slot.LiberatorCards) total += c.EffectivePoint;
            bool xWin = (total < 15) || (total >= 26 && total <= 35);
            bool rWin = (total >= 15 && total <= 25) || total > 35;
            if (xWin && !rWin) return Faction.Regulator;
            if (rWin && !xWin) return Faction.Liberator;
            return null;
        }
    }
}
