using System;
using System.Collections.Generic;

namespace PokerKing.Models
{
    /// <summary>
    /// Mutable state for one side, including its hand, chips, character and effects.
    /// Keep separate side states and exchange selected fields through Photon.
    ///
    /// BattleSettler applies two groups of callbacks before reviewing slots.
    ///   PreSettleEffectsThisAct expires after the current payout.
    ///   PreSettleEffectsPersistent carries effects such as the duke's penalty across acts.
    /// </summary>
    [Serializable]
    public class BattleSideState
    {
        public string PlayFabId;
        public string DisplayName;
        public Faction Faction;
        public string CharacterId;
        public bool CharacterSkillUsed;

        public int Chips;
        public List<CardModel> Hand = new List<CardModel>();
        public bool HasEndedTurn;

        // Skill effect queues
        // Run each group in registration order before resolving slots.
        // Callbacks can override card values or change other battle state.
        [NonSerialized]
        public List<Action<BattleModel>> PreSettleEffectsThisAct = new List<Action<BattleModel>>();
        [NonSerialized]
        public List<Action<BattleModel>> PreSettleEffectsPersistent = new List<Action<BattleModel>>();

        // Persistent flags
        /// <summary>The duke forfeits fixed slots from the activation act onward.</summary>
        public bool IgnoresFixedSlot;
    }

    /// <summary>
    /// BattleController owns the match state. The master drives phase changes.
    /// </summary>
    [Serializable]
    public class BattleModel
    {
        public ActNumber CurrentAct = ActNumber.Act1;
        public BattlePhase CurrentPhase = BattlePhase.None;
        public float PhaseTimerSeconds;

        public BattleSideState Self;
        public BattleSideState Opponent;
        public List<SlotModel> Slots = new List<SlotModel>(3);

        public List<CardModel> ReinforceChoiceA = new List<CardModel>();
        public List<CardModel> ReinforceChoiceB = new List<CardModel>();

        public Queue<CardModel> Deck = new Queue<CardModel>();

        /// <summary>Track plays, discards and joker locations for the card panel.</summary>
        [System.NonSerialized]
        public DiscardPileTracker DiscardPile = new DiscardPileTracker();

        /// <summary>Opponent hand size received over Photon during online play.</summary>
        [System.NonSerialized]
        public int OpponentHandCount;

        /// <summary>Opponent activity in the current phase.</summary>
        [System.NonSerialized]
        public OpponentTurnStatus OpponentTurnStatus = OpponentTurnStatus.Waiting;

        public BattleSideState GetSide(Faction faction)
            => Self != null && Self.Faction == faction ? Self : Opponent;

        public BattleSideState GetOpponentOf(Faction faction)
            => Self != null && Self.Faction == faction ? Opponent : Self;

        /// <summary>
        /// Clear temporary point changes at the end of the act.
        /// </summary>
        public void ClearAllPointOverrides()
        {
            foreach (var s in Slots)
            {
                foreach (var c in s.RegulatorCards) c.PointOverride = null;
                foreach (var c in s.LiberatorCards) c.PointOverride = null;
            }
            if (Self?.Hand != null) foreach (var c in Self.Hand) c.PointOverride = null;
            if (Opponent?.Hand != null) foreach (var c in Opponent.Hand) c.PointOverride = null;
        }
    }
}
