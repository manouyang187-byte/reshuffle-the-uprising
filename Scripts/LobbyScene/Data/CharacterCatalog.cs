using System.Collections.Generic;
using PokerKing.Models;

namespace PokerKing.LobbyScene.Data
{
    /// <summary>
    /// Hard-coded roster that could later move to ScriptableObjects or Title Data.
    /// Ids match CharTable keys and ShortIds match portrait filenames.
    /// Characters follow story order.
    ///   X: General, Banker, Bishop, Duke, Prince.
    ///   R: Peasant, Worker, Scholar, Rebel, Expat.
    /// </summary>
    public static class CharacterCatalog
    {
        public static readonly List<CharacterModel> Regulators = new List<CharacterModel>
        {
            new CharacterModel { Id = "X_General", ShortId = "X1", Faction = Faction.Regulator },
            new CharacterModel { Id = "X_Banker",  ShortId = "X2", Faction = Faction.Regulator },
            new CharacterModel { Id = "X_Bishop",  ShortId = "X3", Faction = Faction.Regulator },
            new CharacterModel { Id = "X_Duke",    ShortId = "X4", Faction = Faction.Regulator },
            new CharacterModel { Id = "X_Prince",  ShortId = "X5", Faction = Faction.Regulator },
        };

        public static readonly List<CharacterModel> Liberators = new List<CharacterModel>
        {
            new CharacterModel { Id = "R_Peasant", ShortId = "R1", Faction = Faction.Liberator },
            new CharacterModel { Id = "R_Worker",  ShortId = "R2", Faction = Faction.Liberator },
            new CharacterModel { Id = "R_Scholar", ShortId = "R3", Faction = Faction.Liberator },
            new CharacterModel { Id = "R_Rebel",   ShortId = "R4", Faction = Faction.Liberator },
            new CharacterModel { Id = "R_Expat",   ShortId = "R5", Faction = Faction.Liberator },
        };

        public static List<CharacterModel> GetByFaction(Faction f)
            => f == Faction.Regulator ? Regulators : Liberators;

        public static CharacterModel GetById(string id)
        {
            foreach (var c in Regulators) if (c.Id == id) return c;
            foreach (var c in Liberators) if (c.Id == id) return c;
            return null;
        }
    }
}
