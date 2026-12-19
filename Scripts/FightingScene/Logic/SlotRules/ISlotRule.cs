using System.Collections.Generic;
using PokerKing.Models;
using PokerKing.Services.Localization;

namespace PokerKing.FightingSceneNS.Logic.SlotRules
{
    /// <summary>
    /// One implementation determines the outcome of each slot type.
    /// The battle system looks up registered rules by RuleId.
    /// </summary>
    public interface ISlotRule
    {
        string RuleId { get; }
        ActNumber Act { get; }
        bool IsFixed { get; }              // Whether this slot is guaranteed to appear in its act.

        /// <summary>SlotsTable code for localized name, rules and story entries.</summary>
        string LocalizationCode { get; }

        /// <summary>Artwork key without an extension, such as S11.</summary>
        string ImageKey { get; }

        /// <summary>
        /// Return the winning faction or null for an unresolved slot.
        /// Write payout adjustments to ResolveContext.
        /// </summary>
        Faction? Resolve(SlotModel slot, ResolveContext ctx);
    }

    /// <summary>Build localization keys directly from a rule.</summary>
    public static class SlotRuleExtensions
    {
        public static string NameKey(this ISlotRule rule) => LocalizationKeys.Slots.Name(rule.LocalizationCode);
        public static string RuleKey(this ISlotRule rule) => LocalizationKeys.Slots.Rule(rule.LocalizationCode);
        public static string StoryKey(this ISlotRule rule) => LocalizationKeys.Slots.Story(rule.LocalizationCode);
    }

    /// <summary>Faction states and helper methods shared during evaluation.</summary>
    public class ResolveContext
    {
        public BattleSideState Regulator;
        public BattleSideState Liberator;
        public ActNumber Act;

        /// <summary>Extra chips awarded by a rule, such as two per club.</summary>
        public int ExtraPotForRegulator;
        public int ExtraPotForLiberator;

        /// <summary>
        /// The losing side's share of the pot under special rules such as 3-1.
        /// </summary>
        public int PotShareForLoser;

        public IEnumerable<CardModel> AllCardsOn(SlotModel slot)
        {
            foreach (var c in slot.RegulatorCards) yield return c;
            foreach (var c in slot.LiberatorCards) yield return c;
        }
    }
}
