using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act1
{
    /// <summary>
    /// 1-2 Guns and Bread.
    ///   X scores even ranks and R scores odd ranks.
    ///   A winning X gains two per club. A winning R gains two per diamond.
    /// </summary>
    public class GunsAndBreadRule : ISlotRule
    {
        public string RuleId => "1-2_GunsAndBread";
        public ActNumber Act => ActNumber.Act1;
        public bool IsFixed => false;
        public string LocalizationCode => "AB";
        public string ImageKey => "S12";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int xPts = 0, xClubs = 0, rPts = 0, rDiamonds = 0;
            foreach (var c in slot.RegulatorCards)
            {
                if (c.IsEven) xPts += c.EffectivePoint;
                if (c.Suit == CardSuit.Club) xClubs++;
            }
            foreach (var c in slot.LiberatorCards)
            {
                if (c.IsOdd) rPts += c.EffectivePoint;
                if (c.Suit == CardSuit.Diamond) rDiamonds++;
            }
            if (xPts == rPts) return null;
            var winner = xPts > rPts ? Faction.Regulator : Faction.Liberator;
            if (winner == Faction.Regulator) ctx.ExtraPotForRegulator += xClubs * 2;
            else ctx.ExtraPotForLiberator += rDiamonds * 2;
            return winner;
        }
    }
}
