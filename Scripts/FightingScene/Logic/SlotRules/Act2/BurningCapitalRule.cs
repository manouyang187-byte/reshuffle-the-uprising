using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act2
{
    /// <summary>
    /// 2-4 Burning Capital: X counts spades and R counts hearts.
    /// The winner gains two additional chips per diamond or club on the board.
    /// </summary>
    public class BurningCapitalRule : ISlotRule
    {
        public string RuleId => "2-4_BurningCapital";
        public ActNumber Act => ActNumber.Act2;
        public bool IsFixed => false;
        public string LocalizationCode => "BD";
        public string ImageKey => "S24";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int xPts = 0, rPts = 0, xDiamonds = 0, rClubs = 0, allDiamondClubs = 0;
            foreach (var c in slot.RegulatorCards)
            {
                if (c.Suit == CardSuit.Spade) xPts += c.EffectivePoint;
                if (c.Suit == CardSuit.Diamond) { xDiamonds++; allDiamondClubs++; }
                if (c.Suit == CardSuit.Club) allDiamondClubs++;
            }
            foreach (var c in slot.LiberatorCards)
            {
                if (c.Suit == CardSuit.Heart) rPts += c.EffectivePoint;
                if (c.Suit == CardSuit.Club) { rClubs++; allDiamondClubs++; }
                if (c.Suit == CardSuit.Diamond) allDiamondClubs++;
            }
            if (xPts == rPts) return null;
            var winner = xPts > rPts ? Faction.Regulator : Faction.Liberator;
            int extra = allDiamondClubs * 2 + (winner == Faction.Regulator ? xDiamonds * 2 : rClubs * 2);
            if (winner == Faction.Regulator) ctx.ExtraPotForRegulator += extra;
            else ctx.ExtraPotForLiberator += extra;
            return winner;
        }
    }
}
