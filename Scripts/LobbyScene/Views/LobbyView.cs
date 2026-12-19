using PokerKing.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.LobbyScene.Views
{
    /// <summary>
    /// Groups the lobby buttons, player profile, character picker and matchmaking panel.
    /// </summary>
    public class LobbyView : MonoBehaviour
    {
        [Header("Buttons (Btns/...)")]
        [SerializeField] private Button matchButton;
        [SerializeField] private Button charChoiceButton;
        [SerializeField] private Button settingButton;
        [SerializeField] private Button rulesButton;
        [SerializeField] private Button infoButton;
        [SerializeField] private Button signOutButton;

        [Header("Sub Views")]
        [SerializeField] private PlayerProfileView playerProfileView;
        [SerializeField] private CharacterSelectionView characterSelectionView;
        [SerializeField] private MatchPanelView matchPanelView;

        public PlayerProfileView ProfileView => playerProfileView;
        public CharacterSelectionView CharacterSelectionView => characterSelectionView;
        public MatchPanelView MatchPanelView => matchPanelView;

        public event System.Action OnMatchClicked;
        public event System.Action OnCharacterChoiceClicked;
        public event System.Action OnSettingClicked;
        public event System.Action OnRulesClicked;
        public event System.Action OnInfoClicked;
        public event System.Action OnSignOutClicked;

        private void Awake()
        {
            if (matchButton == null)       matchButton = transform.Find<Button>("Btns/MatchButton");
            if (charChoiceButton == null)  charChoiceButton = transform.Find<Button>("Btns/C_ChoiceBtn");
            if (settingButton == null)     settingButton = transform.Find<Button>("Btns/SettingBtn");
            if (rulesButton == null)       rulesButton = transform.Find<Button>("Btns/RulesBtn");
            if (infoButton == null)        infoButton = transform.Find<Button>("Btns/InfoBtn");
            if (signOutButton == null)     signOutButton = transform.Find<Button>("Btns/SignoutBtn");

            if (playerProfileView == null) playerProfileView = GetComponentInChildren<PlayerProfileView>(true);
            if (characterSelectionView == null) characterSelectionView = GetComponentInChildren<CharacterSelectionView>(true);
            if (matchPanelView == null) matchPanelView = GetComponentInChildren<MatchPanelView>(true);

            matchButton.SafeBind(() => OnMatchClicked?.Invoke());
            charChoiceButton.SafeBind(() => OnCharacterChoiceClicked?.Invoke());
            settingButton.SafeBind(() => OnSettingClicked?.Invoke());
            rulesButton.SafeBind(() => OnRulesClicked?.Invoke());
            infoButton.SafeBind(() => OnInfoClicked?.Invoke());
            signOutButton.SafeBind(() => OnSignOutClicked?.Invoke());

            if (characterSelectionView != null) characterSelectionView.Hide();
            if (matchPanelView != null) matchPanelView.Hide();
        }

        public void SetMatchInteractable(bool v)
        {
            if (matchButton != null) matchButton.interactable = v;
        }

        public void ShowMatchPanel()
        {
            if (matchPanelView != null) matchPanelView.Show();
        }

        public void HideMatchPanel()
        {
            if (matchPanelView != null) matchPanelView.Hide();
        }
    }
}
