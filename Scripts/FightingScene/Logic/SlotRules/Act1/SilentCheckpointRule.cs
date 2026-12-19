using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act1
{
    /// <summary>
    /// 1-1 Silent Checkpoint (fixed): combine both sides' points.
    ///   X wins at 15 through 25 or above 35. R wins otherwise.
    /// </summary>
    public class SilentCheckpointRule : ISlotRule
    {
        public string RuleId => "1-1_SilentCheckpoint";
        public ActNumber Act => ActNumber.Act1;
        public bool IsFixed => true;
        public string LocalizationCode => "AA";
        public string ImageKey => "S11";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int total = 0;
            foreach (var c in slot.RegulatorCards) total += c.EffectivePoint;
            foreach (var c in slot.LiberatorCards) total += c.EffectivePoint;

            bool xWin = (total >= 15 && total <= 25) || total > 35;
            bool rWin = total < 15 || (total >= 26 && total <= 35);
            if (xWin && !rWin) return Faction.Regulator;
            if (rWin && !xWin) return Faction.Liberator;
            return null;
        }
    }
}
