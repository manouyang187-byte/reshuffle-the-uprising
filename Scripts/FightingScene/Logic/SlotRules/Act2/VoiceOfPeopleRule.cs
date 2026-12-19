using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act2
{
    /// <summary>2-2 Voice of the People: only values up to seven count. Higher total wins.</summary>
    public class VoiceOfPeopleRule : ISlotRule
    {
        public string RuleId => "2-2_VoiceOfPeople";
        public ActNumber Act => ActNumber.Act2;
        public bool IsFixed => false;
        public string LocalizationCode => "BB";
        public string ImageKey => "S22";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int Sum(List<CardModel> cs)
            { int s = 0; foreach (var c in cs) if (c.EffectivePoint <= 7) s += c.EffectivePoint; return s; }
            int x = Sum(slot.RegulatorCards), r = Sum(slot.LiberatorCards);
            if (x == r) return null;
            return x > r ? Faction.Regulator : Faction.Liberator;
        }
    }
}
