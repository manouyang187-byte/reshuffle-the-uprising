using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.SlotRules.Act1
{
    /// <summary>
    /// 1-5 Gunpowder Plot: each ten points forms a bomb. The remainder is the fuse.
    ///   More bombs win, then the shorter fuse. An exact tie favors X.
    /// </summary>
    public class GunpowderPlotRule : ISlotRule
    {
        public string RuleId => "1-5_GunpowderPlot";
        public ActNumber Act => ActNumber.Act1;
        public bool IsFixed => false;
        public string LocalizationCode => "AE";
        public string ImageKey => "S15";

        public Faction? Resolve(SlotModel slot, ResolveContext ctx)
        {
            int x = 0, r = 0;
            foreach (var c in slot.RegulatorCards) x += c.EffectivePoint;
            foreach (var c in slot.LiberatorCards) r += c.EffectivePoint;
            int xBomb = x / 10, xFuse = x % 10, rBomb = r / 10, rFuse = r % 10;
            if (xBomb != rBomb) return xBomb > rBomb ? Faction.Regulator : Faction.Liberator;
            if (xFuse != rFuse) return xFuse < rFuse ? Faction.Regulator : Faction.Liberator;
            return Faction.Regulator;
        }
    }
}
