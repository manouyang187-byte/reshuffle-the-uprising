using System.Collections.Generic;
using PokerKing.Core;
using PokerKing.Models;

namespace PokerKing.FightingSceneNS.Events
{
    /// <summary>Battle phase transition.</summary>
    public struct PhaseChangedEvent : IGameEvent
    {
        public BattlePhase NewPhase;
        public ActNumber Act;
        public float DurationSeconds;
        /// <summary>Whether the local player may adjust bets.</summary>
        public bool SelfCanBet;
    }

    /// <summary>Per-frame countdown for the UI.</summary>
    public struct TimerTickEvent : IGameEvent { public float RemainingSeconds; }

    /// <summary>Hand contents changed.</summary>
    public struct HandUpdatedEvent : IGameEvent
    {
        public Faction Side;
        public List<CardModel> Hand;
    }

    /// <summary>Slot cards or stakes changed.</summary>
    public struct SlotUpdatedEvent : IGameEvent { public SlotModel Slot; }

    /// <summary>Refresh player balances after reconciliation or receipt of a bet snapshot.</summary>
    public struct BattleWalletSyncedEvent : IGameEvent { }

    /// <summary>Results for the current act.</summary>
    public struct SettlementEvent : IGameEvent
    {
        public ActNumber Act;
        public Logic.BattleSettler.SettleResult Result;
    }

    /// <summary>The match has ended.</summary>
    public struct BattleEndedEvent : IGameEvent
    {
        public Faction? Winner;
        public int FinalChips;
    }

    /// <summary>Both reinforcement choices are ready.</summary>
    public struct ReinforceChoiceReadyEvent : IGameEvent
    {
        public List<CardModel> Area1Cards;
        public List<CardModel> Area2Cards;
    }

    /// <summary>Animate the unselected cards moving to the opponent.</summary>
    public struct ReinforceGiftToOpponentVisualEvent : IGameEvent
    {
        public List<CardModel> Cards;
    }

    /// <summary>Both factions are known and the view can apply their colors.</summary>
    public struct BattleSetupCompletedEvent : IGameEvent
    {
        public Faction SelfFaction;
        public Faction EnemyFaction;
    }

    /// <summary>Show the bilingual act title.</summary>
    public struct ActIntroEvent : IGameEvent
    {
        public ActNumber Act;
        public bool IsAct3Tinder;     // True for regulator overtime in Act III.
    }

    /// <summary>The Act II winner chooses overtime or the end of the match.</summary>
    public struct ActChoiceEvent : IGameEvent
    {
        public bool SelfIsWinner;
    }

    /// <summary>
    /// Highlight the skill button while selection is open.
    /// When <see cref="AwaitingBoardSlotPick"/> is true, wait for a slot click.
    /// Otherwise show the discard panel if cards are required.
    /// </summary>
    public struct SkillModeChangedEvent : IGameEvent
    {
        public bool Open;
        public string CharacterId;
        public int RequiredDiscardCount;
        /// <summary>True for a slot-only skill.</summary>
        public bool AwaitingBoardSlotPick;
    }

    /// <summary>Refresh the skill button's availability.</summary>
    public struct SkillAvailabilityEvent : IGameEvent
    {
        public bool CanActivate;
        public string CharacterId;
    }

    /// <summary>The opponent is waiting or has completed the turn.</summary>
    public struct OpponentTurnStatusEvent : IGameEvent
    {
        public OpponentTurnStatus Status;
    }

    /// <summary>Update the displayed opponent hand size.</summary>
    public struct OpponentHandCountEvent : IGameEvent
    {
        public int Count;
    }

    /// <summary>Update the remaining deck size after a deal or draw.</summary>
    public struct DeckCountChangedEvent : IGameEvent
    {
        public ActNumber Act;
        public int DeckRemaining;
    }

    /// <summary>A joker moved to a hand or was played.</summary>
    public struct JokerStatusChangedEvent : IGameEvent
    {
        public JokerStatus JokerXStatus;
        public JokerStatus JokerRStatus;
    }

    /// <summary>Refresh the corresponding rank in the card tracker.</summary>
    public struct DiscardRecordedEvent : IGameEvent
    {
        public int Rank;     // Ranks run from 1 to 13. Jokers use a separate status event.
        public CardSuit Suit;
        public Faction Owner;
    }
}
