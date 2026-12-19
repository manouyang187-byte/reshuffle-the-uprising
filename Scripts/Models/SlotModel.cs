using System;
using System.Collections.Generic;

namespace PokerKing.Models
{
    /// <summary>
    /// State for one slot, including its rule, cards and pot.
    /// ISlotRule implementations determine the outcome separately.
    ///
    /// Asset identifiers
    ///   LocalizationCode selects the SlotsTable name, rule and story keys.
    ///   ImageKey selects a background asset from S11 through S35.
    /// </summary>
    [Serializable]
    public class SlotModel
    {
        public string RuleId;
        public string LocalizationCode;
        public string ImageKey;
        public bool IsFixed;

        public List<CardModel> RegulatorCards = new List<CardModel>();
        public List<CardModel> LiberatorCards = new List<CardModel>();

        public int RegulatorBet;
        public int LiberatorBet;
        public int Pot;

        public Faction? Winner;

        /// <summary>Transient payout adjustment recorded during rule evaluation.</summary>
        [System.NonSerialized]
        public int PendingSettlementExtraPot;

        /// <summary>Loser's share of the slot, used alongside <see cref="PendingSettlementExtraPot"/>.</summary>
        [System.NonSerialized]
        public int PendingPotShareForLoser;

        public List<CardModel> GetCards(Faction faction)
            => faction == Faction.Regulator ? RegulatorCards : LiberatorCards;

        public int GetBet(Faction faction)
            => faction == Faction.Regulator ? RegulatorBet : LiberatorBet;

        public void SetBet(Faction faction, int amount)
        {
            if (faction == Faction.Regulator) RegulatorBet = amount;
            else LiberatorBet = amount;
        }
    }
}
