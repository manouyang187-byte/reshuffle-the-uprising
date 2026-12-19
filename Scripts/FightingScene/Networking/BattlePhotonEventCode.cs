namespace PokerKing.FightingSceneNS.Networking
{
    /// <summary>Shared PUN event codes used by both battle controllers.</summary>
    public static class BattlePhotonEventCode
    {
        public const byte AdvancePhase = 101;
        public const byte SlotsGenerated = 102;
        public const byte ReinforceUnpicked = 103;
        public const byte Act3Mode = 104;
        public const byte BetSnapshot = 105;
        public const byte OpponentEndBattle = 106;
        public const byte HandCount = 107;
        public const byte OpponentEndTurn = 108;
        public const byte DiscardRecord = 109;
        public const byte JokerInHand = 110;
        public const byte RequestOvertime = 111;
        public const byte LurePlace = 112;
        public const byte DiscardUndo = 113;
        /// <summary>Remove a mirrored card when the opponent retracts a Lure play.</summary>
        public const byte LureUnplace = 114;
    }
}
