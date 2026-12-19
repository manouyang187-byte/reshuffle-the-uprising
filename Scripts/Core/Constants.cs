namespace PokerKing.Core
{
    /// <summary>
    /// Shared scene names, local preferences, PlayFab keys and Photon room properties.
    /// </summary>
    public static class Constants
    {
        // Scene names
        public const string SceneLogin = "LoginScene";
        public const string SceneLobby = "LobbyScene";
        public const string SceneFighting = "FightingScene";

        // Local PlayerPrefs keys
        public const string PrefsCustomId = "pk_custom_id";
        public const string PrefsRememberLogin = "pk_remember_login";
        public const string PrefsLanguage = "pk_language";
        public const string PrefsLastCharacterX = "pk_last_char_x";
        public const string PrefsLastCharacterR = "pk_last_char_r";

        // PlayFab UserData / TitleData Keys
        public const string PlayFabKeyChips = "Chips";
        public const string PlayFabKeyLevel = "Level";
        public const string PlayFabKeyExp = "Exp";
        public const string PlayFabKeyAvatarId = "AvatarId";
        public const string PlayFabKeyEmail = "Email";

        // Chip economy
        public const int EntryChipsCost = 60;
        public const int HandCardLimit = 12;
        public const int SlotMinBet = 6;
        public const int SlotMaxBetAct1 = 12;
        public const int SlotMaxBetAct2 = 20;

        // Each act starts at the first betting tier.
        // The buttons move one tier at a time and stop at either end.
        public static readonly int[] BetTiersAct1 = { 6, 10, 12 };
        public static readonly int[] BetTiersAct2 = { 6, 10, 12, 16, 20 };
        public static readonly int[] BetTiersAct3 = { 6, 10, 12, 16, 20 };

        public static int[] GetBetTiers(Models.ActNumber act) => act switch
        {
            Models.ActNumber.Act1 => BetTiersAct1,
            Models.ActNumber.Act2 => BetTiersAct2,
            _ => BetTiersAct3
        };

        // Phase durations in seconds
        public const float PhaseLureSeconds = 40f;
        public const float PhaseReinforceSeconds = 25f;
        public const float PhaseDeploySeconds = 60f;
        /// <summary>Keep the revealed cards and results visible before paying out.</summary>
        public const float PhaseSettlementSeconds = 10f;

        // Cards dealt per act
        public const int DealCountAct1 = 5;
        public const int DealCountAct2 = 5;
        public const int DealCountAct3 = 5;

        // Photon
        public const string PhotonRoomPropAct = "act";
        public const string PhotonRoomPropPhase = "phase";
        public const string PhotonRoomPropMasterFaction = "mFac";   // Master client's faction as an integer
        public const string PhotonRoomPropAct3Mode      = "a3m";    // 0 for Throwback (R), 1 for Tinder (X)
        public const byte PhotonMaxPlayers = 2;
    }
}
