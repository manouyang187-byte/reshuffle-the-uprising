using System.Threading;
using PokerKing.Core;
using PokerKing.Models;
using PokerKing.Services.Assets;
using PokerKing.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Shared player and opponent panel, distinguished by isSelf.
    ///
    /// Shared elements
    ///   background uses the faction color.
    ///   skillButton accepts input only on the local panel.
    ///   portrait shows the character image.
    ///   nameText shows the nickname.
    ///   chipsIcon loads the appropriate X_chips or R_chips asset asynchronously.
    ///   chipsText shows the remaining balance.
    ///
    /// Local panel only
    ///   - endTurnButton
    ///
    /// Opponent panel only
    ///   statusText shows whether the opponent has finished acting.
    ///   handCountButton and handCountText display the opponent's hand size.
    ///       Show the card tracker on pointer entry and hide it on exit.
    /// </summary>
    public class PlayerInfoView : MonoBehaviour
    {
        [SerializeField] private bool isSelf = true;

        [Header("Common")]
        [SerializeField] private Image background;
        [SerializeField] private Button skillButton;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image chipsIcon;
        [SerializeField] private TMP_Text chipsText;

        [Header("Self only")]
        [SerializeField] private Button endTurnButton;

        [Header("Enemy only")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button handCountButton;
        [SerializeField] private TMP_Text handCountText;

        public bool IsSelf => isSelf;

        public event System.Action OnSkillClicked;
        public event System.Action OnEndTurnClicked;
        /// <summary>Request the tracker when the pointer enters the discard control.</summary>
        public event System.Action OnDiscardZoneHoverEnter;
        public event System.Action OnDiscardZoneHoverExit;

        private CancellationTokenSource _chipsIconCts;

        private void Awake()
        {
            // ----- Common -----
            if (background == null)  background = transform.Find<Image>(isSelf ? "P_background" : "E_background");
            if (skillButton == null) skillButton = transform.Find<Button>(isSelf ? "P_skill" : "E_skill");
            if (portrait == null)    portrait = transform.Find<Image>("PlayerImage");
            if (nameText == null)    nameText = transform.Find<TMP_Text>(isSelf ? "PlayerName" : "EnemyName");
            if (chipsIcon == null)   chipsIcon = transform.Find<Image>("ChipsIcon");
            if (chipsText == null)   chipsText = transform.Find<TMP_Text>(isSelf ? "MoneyInfo" : "E_MoneyInfo");

            skillButton.SafeBind(() => OnSkillClicked?.Invoke());
            // Disable input on the opponent's skill icon.
            if (!isSelf && skillButton != null) skillButton.interactable = false;

            if (isSelf)
            {
                if (endTurnButton == null) endTurnButton = transform.Find<Button>("EndTurnButton");
                endTurnButton.SafeBind(() => OnEndTurnClicked?.Invoke());
            }
            else
            {
                if (statusText == null)       statusText = transform.Find<TMP_Text>("StatusText");
                if (handCountButton == null)  handCountButton = transform.Find<Button>("E_CardsNumAndEndTurn")
                                                                 ?? transform.Find<Button>("DiscardZoneButton");
                if (handCountText == null)
                {
                    handCountText = transform.Find<TMP_Text>("E_CardsNumAndEndTurn/E_cardsCount")
                                    ?? transform.Find<TMP_Text>("E_cardsCount");
                }
                AttachHoverHandler();
            }
        }

        private void OnDestroy()
        {
            CancelChipsIconLoad();
            OnSkillClicked = null;
            OnEndTurnClicked = null;
            OnDiscardZoneHoverEnter = null;
            OnDiscardZoneHoverExit = null;
        }

        // State binding

        public void Bind(BattleSideState state)
        {
            if (state == null) return;
            if (nameText != null) nameText.text = state.DisplayName ?? string.Empty;
            if (chipsText != null) chipsText.text = state.Chips.ToString();
        }

        public void SetEndTurnInteractable(bool v)
        {
            if (endTurnButton != null) endTurnButton.interactable = v;
        }

        public void SetSkillButtonInteractable(bool v)
        {
            if (skillButton != null && isSelf) skillButton.interactable = v;
        }

        public void SetSkillButtonHighlighted(bool highlighted)
        {
            if (skillButton == null) return;
            var img = skillButton.GetComponent<Image>();
            if (img != null) img.color = highlighted ? new Color(1f, 0.85f, 0.4f, 1f) : Color.white;
        }

        /// <summary>Dim the opponent's skill icon after use.</summary>
        public void MarkEnemySkillUsed(bool used)
        {
            if (skillButton == null || isSelf) return;
            var img = skillButton.GetComponent<Image>();
            if (img == null) return;
            var c = img.color;
            img.color = new Color(c.r, c.g, c.b, used ? 0.4f : 1f);
        }

        public void SetEnemyTurnStatusText(string text)
        {
            if (statusText != null) statusText.text = text ?? string.Empty;
        }

        public void SetHandCount(int count)
        {
            if (handCountText != null) handCountText.text = count.ToString();
        }

        // Faction colors and chip icons

        public void ApplyFactionColor(Faction faction)
        {
            if (background != null) background.color = FactionColors.InfoBackgroundFor(faction);
            LoadChipsIconAsync(faction);
        }

        private async void LoadChipsIconAsync(Faction faction)
        {
            if (chipsIcon == null) return;
            CancelChipsIconLoad();
            _chipsIconCts = new CancellationTokenSource();
            var ct = _chipsIconCts.Token;

            var assets = ServiceLocator.Get<IAssetService>();
            if (assets == null) return;
            try
            {
                var sprite = await assets.LoadSpriteAsync(AssetPaths.Chips.For(faction), ct);
                if (this == null) return;
                if (ct.IsCancellationRequested) return;
                if (sprite != null) chipsIcon.sprite = sprite;
            }
            catch (System.OperationCanceledException) { }
        }

        private void CancelChipsIconLoad()
        {
            if (_chipsIconCts == null) return;
            try { _chipsIconCts.Cancel(); } catch { /* ignored */ }
            _chipsIconCts.Dispose();
            _chipsIconCts = null;
        }

        // Discard tracker hover events

        private void AttachHoverHandler()
        {
            if (handCountButton == null) return;
            var trigger = handCountButton.gameObject.GetComponent<HoverTrigger>()
                          ?? handCountButton.gameObject.AddComponent<HoverTrigger>();
            trigger.OnHoverEnter -= ForwardHoverEnter;
            trigger.OnHoverExit -= ForwardHoverExit;
            trigger.OnHoverEnter += ForwardHoverEnter;
            trigger.OnHoverExit += ForwardHoverExit;
        }

        private void ForwardHoverEnter() => OnDiscardZoneHoverEnter?.Invoke();
        private void ForwardHoverExit() => OnDiscardZoneHoverExit?.Invoke();

        /// <summary>Forward pointer events within this view.</summary>
        public class HoverTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public event System.Action OnHoverEnter;
            public event System.Action OnHoverExit;
            public void OnPointerEnter(PointerEventData eventData) => OnHoverEnter?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnHoverExit?.Invoke();
            private void OnDestroy() { OnHoverEnter = null; OnHoverExit = null; }
        }
    }
}
