using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act3
{
    /// <summary>
    /// 3-4 Twisted Statute applies suit-specific changes at settlement.
    ///   Subtract five from spades with a floor of zero, set hearts to three, zero the highest club and halve diamonds.
    /// </summary>
    public class TwistedStatuteRule : ISlotRule
    {
        public string RuleId => "3-4_TwistedStatute";
        public ActNumber Act => ActNumber.Act3;
        public bool IsFixed => false;
        public string LocalizationCode => "CD";
        public string ImageKey => "S34";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int maxClubPt = -1;
            void TrackMaxClub(IEnumerable<CardModel> cs)
            {
                foreach (var c in cs)
                {
                    if (c.Suit != CardSuit.Club) continue;
                    if (c.EffectivePoint > maxClubPt) maxClubPt = c.EffectivePoint;
                }
            }
            TrackMaxClub(slot.RegulatorCards);
            TrackMaxClub(slot.LiberatorCards);

            int Score(List<CardModel> cs)
            {
                int total = 0;
                foreach (var c in cs)
                {
                    int v = c.EffectivePoint;
                    switch (c.Suit)
                    {
                        case CardSuit.Spade:   v = System.Math.Max(0, v - 5); break;
                        case CardSuit.Heart:   v = 3; break;
                        case CardSuit.Club:
                            if (maxClubPt >= 0 && v == maxClubPt) v = 0;
                            break;
                        case CardSuit.Diamond: v = v / 2; break;
                    }
                    total += v;
                }
                return total;
            }
            int x = Score(slot.RegulatorCards), r = Score(slot.LiberatorCards);
            if (x == r) return null;
            return x > r ? Faction.Regulator : Faction.Liberator;
        }
    }
}
