using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act2
{
    /// <summary>
    /// 2-5 Regicide (fixed): X starts at 13 and halves each additional card. R scores normally.
    /// Use localization code BA and artwork S21.
    /// </summary>
    public class RegicideRule : ISlotRule
    {
        public string RuleId => "2-5_Regicide";
        public ActNumber Act => ActNumber.Act2;
        public bool IsFixed => true;
        public string LocalizationCode => "BA";
        public string ImageKey => "S21";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int x = 13;
            foreach (var c in slot.RegulatorCards) x += c.EffectivePoint / 2;
            int r = 0;
            foreach (var c in slot.LiberatorCards) r += c.EffectivePoint;
            if (x == r) return null;
            return x > r ? Faction.Regulator : Faction.Liberator;
        }
    }
}
