using System;

namespace PokerKing.Models
{
    /// <summary>
    /// Profile of the signed-in PlayFab player.
    /// Centralize future mutations to support dirty tracking and synchronization.
    /// </summary>
    [Serializable]
    public class PlayerModel
    {
        public string PlayFabId { get; set; }
        public string CustomId  { get; set; }     // Local identifier for automatic login
        public string DisplayName { get; set; }
        public string Email { get; set; }

        public int Chips { get; set; }
        public int Level { get; set; } = 1;
        public int Exp { get; set; }
        public string AvatarId { get; set; }      // Avatar asset ID

        // Last selected characters
        public string LastRegulatorCharacterId { get; set; }
        public string LastLiberatorCharacterId { get; set; }

        public bool HasEnoughEntryFee(int cost) => Chips >= cost;

        public void AddChips(int delta) => Chips = Math.Max(0, Chips + delta);
    }
}
