using System;

namespace PokerKing.Models
{
    /// <summary>
    /// Character metadata for five regulators and five liberators.
    /// Skill strategies live under FightingScene/Logic/CharacterSkills.
    ///
    /// Identifier conventions
    ///   Id is the stable skill lookup key, such as X_General or R_Peasant.
    ///   ShortId matches the portrait asset name, such as X1 or R5.
    ///   Derive localized labels from the character ID.
    /// </summary>
    [Serializable]
    public class CharacterModel
    {
        public string Id;
        public string ShortId;        // Also used as the portrait filename.
        public Faction Faction;
    }
}
