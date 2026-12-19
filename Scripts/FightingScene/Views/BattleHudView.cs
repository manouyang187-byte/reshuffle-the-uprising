using PokerKing.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Top-right battle controls, countdown and connection indicator.
    /// Scene references under GameElementsPanel include Allbuttons, Timer and Wifilmage.
    /// </summary>
    public class BattleHudView : MonoBehaviour
    {
        [SerializeField] private Button rulesButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button musicButton;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Image wifiIcon;

        public event System.Action OnRulesClicked;
        public event System.Action OnSettingsClicked;
        public event System.Action OnMusicClicked;

        private void Awake()
        {
            if (rulesButton == null)    rulesButton = transform.Find<Button>("GameElementsPanel/Allbuttons/RulesButton");
            if (settingsButton == null) settingsButton = transform.Find<Button>("GameElementsPanel/Allbuttons/SettingsButton");
            if (musicButton == null)    musicButton = transform.Find<Button>("GameElementsPanel/Allbuttons/MusicButton");
            if (timerText == null)      timerText = transform.Find<TMP_Text>("Timer/Text");
            if (wifiIcon == null)       wifiIcon = transform.Find<Image>("Wifilmage");

            rulesButton.SafeBind(() => OnRulesClicked?.Invoke());
            settingsButton.SafeBind(() => OnSettingsClicked?.Invoke());
            musicButton.SafeBind(() => OnMusicClicked?.Invoke());
        }

        public void SetTimer(float seconds)
        {
            if (timerText == null) return;
            timerText.text = seconds <= 0 ? "0" : Mathf.CeilToInt(seconds).ToString();
        }
    }
}
