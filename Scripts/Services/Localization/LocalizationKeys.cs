namespace PokerKing.Services.Localization
{
    /// <summary>
    /// Central registry of localization tables and entry keys.
    /// Keep these names aligned with SharedTableData in Assets/GameAssets/Locations/Tables.
    /// Constants let the compiler catch invalid member references.
    ///
    /// Adding an entry
    ///   Add the key and both translations in the table editor.
    ///   Declare the corresponding constant here.
    ///   Resolve the table and key through ILocalizationService.Get in the view or controller.
    /// </summary>
    public static class LocalizationKeys
    {
        public static class Tables
        {
            public const string Login   = "LoginTable";
            public const string Lobby   = "LobbyTable";
            public const string Ingame  = "IngameTable";
            public const string Slots   = "SlotsTable";
            public const string Char    = "CharTable";
            public const string Tips    = "TipsTable";
        }

        // ---------------- Login ----------------
        public static class Login
        {
            public const string GameTitle      = "Text_login_GameTitle";
            public const string LoginBtn       = "Text_login_LoginBtn";
            public const string CreateAccount  = "Text_login_CreateAccountBtn";
            public const string InputName      = "Text_login_InputName";
            public const string InputPassport  = "Text_login_InputPassport";
            public const string InputEmail     = "Text_login_InputEmail";
            public const string ConfirmPassport= "Text_login_ComfirmPassport";
            public const string SignUpBtn      = "Text_login_SignUpBtn";
            public const string BackBtn        = "Text_login_BackBtn";
        }

        // ---------------- Lobby ----------------
        public static class Lobby
        {
            public const string Begin    = "BeginBtn";
            public const string CharChoose = "CharChooseBtn";
            public const string Setting  = "SettingBtn";
            public const string Rules    = "RulesBtn";
            public const string Version  = "VersionBtn";
        }

        // ---------------- Ingame ----------------
        public static class Ingame
        {
            public const string EndTurn      = "Btn_Endturn";
            public const string Confirm      = "Btn_Confirm";
            public const string EndGame      = "Btn_EndGame";
            public const string Overtime     = "Btn_Overtime";
            public const string Select       = "Btn_Select";
            public const string Discard      = "Btn_Discard";
            public const string StatusWaiting= "Status_Waiting";
            public const string StatusVerdict= "Status_Verdict";
            public const string Act1Title    = "Act_I_Title";
            public const string Act2Title    = "Act_II_Title";
            public const string Act3Title    = "Act_III_Title";
            public const string PhaseBait    = "Phase_Bait";
            public const string PhaseReinforce = "Phase_Reinforce";
            public const string PhaseDeploy  = "Phase_Deploy";

            // Opponent status labels
            public const string StatusWaitingOpponent = "Status_WaitingOpponent"; // Waiting for the opponent
            public const string StatusOpponentDone    = "Status_OpponentDone";    // Opponent finished

            // Discard tracker panel
            public const string LabelDeck             = "Label_Deck";             // Draw pile
            public const string JokerNotAppeared      = "Joker_NotAppeared";      // Unseen
            public const string JokerSelf             = "Joker_Self";             // Local side
            public const string JokerOpponent         = "Joker_Opponent";         // Opponent
            public const string JokerUsed             = "Joker_Used";             // Used
            public const string LabelJokerX           = "Label_JokerX";           // X
            public const string LabelJokerR           = "Label_JokerR";           // R

            // Short act label for the tracker header
            public static string ActShortName(Models.ActNumber act) => act switch
            {
                Models.ActNumber.Act1 => Act1Title,
                Models.ActNumber.Act2 => Act2Title,
                _ => Act3Title
            };
        }

        // ---------------- Slots ----------------
        // Slot_AA identifies rule 1-1. The first letter selects the act and the second selects the rule.
        public static class Slots
        {
            public const string Act1Name = "Act_1_Name";
            public const string Act2Name = "Act_2_Name";
            public const string Act3Name = "Act_3_Name";

            public static string Name(string code)  => $"Slot_{code}_Name";
            public static string Rule(string code)  => $"Slot_{code}_Rule";
            public static string Story(string code) => $"Slot_{code}_Story";
        }

        // ---------------- Characters ----------------
        // Character keys combine the faction prefix, field name and short character name.
        public static class Characters
        {
            public static string Name(string charId)       => CharKeyPrefix(charId) + "Name_"      + CharShortName(charId);
            public static string Skill(string charId)      => CharKeyPrefix(charId) + "Skill_"     + CharShortName(charId);
            public static string SkillIntro(string charId) => CharKeyPrefix(charId) + "SkillIntro_"+ CharShortName(charId);

            private static string CharKeyPrefix(string charId)
                => charId != null && charId.StartsWith("X") ? "X" : "R";

            // "X_General" → "General"； "R_Peasant" → "Peasant"
            private static string CharShortName(string charId)
            {
                if (string.IsNullOrEmpty(charId)) return string.Empty;
                int idx = charId.IndexOf('_');
                return idx >= 0 ? charId.Substring(idx + 1) : charId;
            }
        }
    }
}
