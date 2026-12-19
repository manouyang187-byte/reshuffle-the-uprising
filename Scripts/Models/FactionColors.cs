using UnityEngine;

namespace PokerKing.Models
{
    /// <summary>
    /// Faction colors for card areas and player panels.
    /// R stays red and X stays blue regardless of the local perspective.
    /// SlotView and PlayerInfoView apply the palette once both factions are known.
    /// </summary>
    public static class FactionColors
    {
        // Liberators (R)
        public static readonly Color LiberatorCardArea = Hex(0xC72424); // Slot placement area
        public static readonly Color LiberatorInfo     = Hex(0xA13939); // Player panel background

        // Regulators (X)
        public static readonly Color RegulatorCardArea = Hex(0x0780FF);
        public static readonly Color RegulatorInfo     = Hex(0x3760FF);

        public static Color CardAreaFor(Faction f)
            => f == Faction.Regulator ? RegulatorCardArea : LiberatorCardArea;

        public static Color InfoBackgroundFor(Faction f)
            => f == Faction.Regulator ? RegulatorInfo : LiberatorInfo;

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f,
                             ((rgb >> 8) & 0xFF) / 255f,
                             (rgb & 0xFF) / 255f, 1f);
        }
    }
}
