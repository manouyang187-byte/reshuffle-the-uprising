using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Logic.CharacterSkills
{
    /// <summary>
    /// One implementation per playable character.
    /// Skills use SkillContext to modify battle and slot state.
    ///
    /// Three members guide the selection UI.
    ///   RequiredDiscardCount specifies the cost in hand cards.
    ///   NeedsTargetSlot indicates whether the player must choose a slot.
    ///   ValidateContext checks the selected cards and target before execution.
    ///                    Reject invalid choices before changing the battle state.
    /// </summary>
    public interface ICharacterSkill
    {
        string CharacterId { get; }
        Faction Faction { get; }

        /// <summary>Phase in which the skill is available.</summary>
        BattlePhase TriggerPhase { get; }

        /// <summary>Whether the skill is limited to one use per match.</summary>
        bool IsOnceOnly { get; }

        /// <summary>Number of cards to discard, or zero for a free skill.</summary>
        int RequiredDiscardCount { get; }

        /// <summary>Whether the skill targets a slot.</summary>
        bool NeedsTargetSlot { get; }

        /// <summary>Check phase and usage limits.</summary>
        bool CanUse(SkillContext ctx);

        /// <summary>Validate the selected cards and slot before execution.</summary>
        bool ValidateContext(SkillContext ctx);

        /// <summary>Apply the effect atomically so failure leaves state unchanged.</summary>
        bool Execute(SkillContext ctx);
    }

    /// <summary>The controller builds this context when a skill starts.</summary>
    public class SkillContext
    {
        public BattleModel Battle;
        public BattleSideState Self;
        public BattleSideState Opponent;
        public BattlePhase Phase;

        // Targets selected in the UI
        public CardModel SelectedCard;          // Single card, such as the banker's target
        public System.Collections.Generic.List<CardModel> SelectedCards
            = new System.Collections.Generic.List<CardModel>(); // Multiple cards, such as the prince's J, Q and K
        public SlotModel TargetSlot;            // Target slot for a board effect
    }
}
