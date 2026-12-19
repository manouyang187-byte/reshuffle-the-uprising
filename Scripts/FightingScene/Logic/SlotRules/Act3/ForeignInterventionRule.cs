using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act3
{
    /// <summary>
    /// 3-1 Foreign Intervention (fixed).
    /// At a combined thirty or more, the higher total takes the entire pot.
    /// Below thirty, the lower total wins and both sides receive half.
    /// </summary>
    public class ForeignInterventionRule : ISlotRule
    {
        public string RuleId => "3-1_ForeignIntervention";
        public ActNumber Act => ActNumber.Act3;
        public bool IsFixed => true;
        public string LocalizationCode => "CA";
        public string ImageKey => "S31";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int x = 0, r = 0;
            foreach (var c in slot.RegulatorCards) x += c.EffectivePoint;
            foreach (var c in slot.LiberatorCards) r += c.EffectivePoint;
            int total = x + r;
            if (total >= 30)
            {
                if (x == r) return null;
                return x > r ? Faction.Regulator : Faction.Liberator;
            }

            if (x == r) return null;
            var winner = x < r ? Faction.Regulator : Faction.Liberator;
            int half = slot.Pot / 2;
            if (winner == Faction.Regulator)
                ctx.ExtraPotForRegulator += half - slot.Pot;
            else
                ctx.ExtraPotForLiberator += half - slot.Pot;
            ctx.PotShareForLoser = half;
            return winner;
        }
    }
}
