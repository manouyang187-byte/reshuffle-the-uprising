using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act1
{
    /// <summary>
    /// 1-3 Assassination: score fifteen per face card minus the opposing spade total.
    /// </summary>
    public class AssassinationRule : ISlotRule
    {
        public string RuleId => "1-3_Assassination";
        public ActNumber Act => ActNumber.Act1;
        public bool IsFixed => false;
        public string LocalizationCode => "AC";
        public string ImageKey => "S13";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int xScore = ScoreFor(slot, Faction.Regulator);
            int rScore = ScoreFor(slot, Faction.Liberator);
            if (xScore == rScore) return null;
            return xScore > rScore ? Faction.Regulator : Faction.Liberator;
        }

        private static int ScoreFor(SlotModel slot, Faction self)
        {
            var selfCards = slot.GetCards(self);
            var oppCards = slot.GetCards(self == Faction.Regulator ? Faction.Liberator : Faction.Regulator);
            int faceCount = 0;
            foreach (var c in selfCards) if (c.IsFaceCard) faceCount++;
            int oppSpadeSum = 0;
            foreach (var c in oppCards) if (c.Suit == CardSuit.Spade) oppSpadeSum += c.EffectivePoint;
            return 15 * faceCount - oppSpadeSum;
        }
    }
}
