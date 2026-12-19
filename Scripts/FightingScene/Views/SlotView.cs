using System.Collections.Generic;
using System.Threading;
using PokerKing.Core;
using PokerKing.FightingSceneNS.Logic;
using PokerKing.Models;
using PokerKing.Services.Assets;
using PokerKing.Services.Localization;
using PokerKing.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Displays a single battle slot.
    /// UI elements
    ///   background uses artwork S11 through S35.
    ///   nameText and introText use localized strings.
    ///   playerTipText shows a temporary hint for the local side.
    ///   selfCardArea and enemyCardArea can use faction-colored images.
    ///   Hide both bet controls when Reinforce begins.
    ///   chipsText corresponds to the shared S_Chips label.
    ///       During Lure, show the local proposal as it changes.
    ///       From Reinforce onward, show the combined pot.
    /// </summary>
    public class SlotView : MonoBehaviour
    {
        public int SlotIndex;

        [SerializeField] private Image background;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text introText;
        [SerializeField] private TMP_Text chipsText;        // Shared S_Chips numeric label
        [SerializeField] private TMP_Text playerTipText;
        [SerializeField] private Transform selfCardArea;
        [SerializeField] private Transform enemyCardArea;

        [Header("Card Area Backgrounds (染色用，可选)")]
        [SerializeField] private Image selfCardAreaBackground;
        [SerializeField] private Image enemyCardAreaBackground;

        [Header("Betting")]
        [SerializeField] private Button betDecreaseButton;
        [SerializeField] private Button betIncreaseButton;

        [Header("Chips icon (旁 chipsText 展示阵营/底池状态)")]
        [SerializeField] private Image chipImage;

        [Header("Deploy/Lure: 选中己方放牌区的外框（纯展示，可与点击区域分离）")]
        [SerializeField] private GameObject slotPcCardsFrame;

        /// <summary>Use the optional selection button or fall back to P_cards_in_slot.</summary>
        [SerializeField] private Button placementZoneButtonOverride;

        [Header("Cards in slot (optional — 可与 HandView 共用同一 Card Prefab)")]
        [SerializeField] private CardView cardPrefab;

        /// <summary>Click the local placement area to toggle the selected slot.</summary>
        public event System.Action<int> OnPlacementZoneClicked;
        /// <summary>Double-click a removable card to return it to the hand.</summary>
        public event System.Action<int, CardView> OnDeploySelfCardDoubleClicked;

        /// <summary>Move one betting tier down or up.</summary>
        public event System.Action<int, int> OnBetAdjust;

        private SlotModel _model;
        private int _displayedBet;
        private int _displayedPot;
        /// <summary>Show the local bet in Lure and the pot otherwise.</summary>
        private bool _chipUiShowsBetOnly = true;

        private CancellationTokenSource _loadCts;
        private int _loadToken;

        private CancellationTokenSource _chipLoadCts;
        private int _chipLoadToken;

        private UnityEngine.Events.UnityAction _placementClickHandler;
        private Button _placementClickButton;

        /// <summary>Both placement backgrounds use alpha 107 out of 255.</summary>
        private const float CardAreaBackgroundAlpha = 107f / 255f;

        private void Awake()
        {
            if (background == null) background = GetComponent<Image>();
            if (nameText == null) nameText = transform.Find<TMP_Text>("S_name");
            if (introText == null) introText = transform.Find<TMP_Text>("S_Intro");
            if (chipsText == null) chipsText = transform.Find<TMP_Text>("S_Chips");
            if (playerTipText == null) playerTipText = transform.Find<TMP_Text>("P_Tips");
            if (selfCardArea == null) selfCardArea = transform.Find("P_cards_in_slot");
            if (enemyCardArea == null) enemyCardArea = transform.Find("E_cards_in_slot");
            if (selfCardAreaBackground == null && selfCardArea != null) selfCardAreaBackground = selfCardArea.GetComponent<Image>();
            if (enemyCardAreaBackground == null && enemyCardArea != null) enemyCardAreaBackground = enemyCardArea.GetComponent<Image>();
            if (betDecreaseButton == null) betDecreaseButton = transform.Find<Button>("BetDecrease");
            if (betIncreaseButton == null) betIncreaseButton = transform.Find<Button>("BetIncrease");

            slotPcCardsFrame = ResolvePlacementFrameGameObject();
            if (chipImage == null) chipImage = transform.Find("chipImage")?.GetComponent<Image>();

            betDecreaseButton.SafeBind(() => OnBetAdjust?.Invoke(SlotIndex, -1));
            betIncreaseButton.SafeBind(() => OnBetAdjust?.Invoke(SlotIndex, +1));

            HookPlacementZoneClick();
            SetPlacementFrameVisible(false);
        }

        /// <summary>Resolve the selection frame by prefab name and keep it outside the card container.</summary>
        private GameObject ResolvePlacementFrameGameObject()
        {
            if (slotPcCardsFrame != null) return slotPcCardsFrame;
            string[] names = { "Slot_PCardsFrame", "P_Cards_Frame", "PCards_Frame", "P_CardsFrame" };
            foreach (var n in names)
            {
                var t = transform.Find(n);
                if (t != null) return t.gameObject;
            }

            return null;
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnDestroy()
        {
            CancelOngoingLoad();
            CancelChipLoad();
            OnBetAdjust = null;
            OnPlacementZoneClicked = null;
            OnDeploySelfCardDoubleClicked = null;
            UnhookPlacementZoneClick();
        }

        public void Bind(SlotModel slot)
        {
            _model = slot;
            if (slot == null) return;
            ApplyBackgroundAsync(slot.ImageKey);
            ApplyTexts(slot);
        }

        /// <summary>Update the proposed local stake during Lure.</summary>
        public void UpdateSelfBet(int amount)
        {
            _displayedBet = amount;
            RefreshChipsText();
        }

        /// <summary>Refresh the pot from Reinforce onward.</summary>
        public void UpdatePot(int pot)
        {
            _displayedPot = pot;
            RefreshChipsText();
        }

        /// <summary>
        /// Use the phase to choose the label. An empty pot alone cannot identify Lure.
        /// </summary>
        public void SetChipDisplayMode(bool showBetOnlyForSelf)
        {
            _chipUiShowsBetOnly = showBetOnlyForSelf;
            RefreshChipsText();
        }

        /// <summary>
        /// Rebuild both card areas from SlotModel after cards move between containers.
        /// </summary>
        public void RefreshCards(Faction selfFaction, SlotModel slot, BattlePhase uiPhase, bool deployPlacementSelected,
            CardSceneSortUtility.Mode sortMode, CardView prefabOverride = null)
        {
            var prefab = prefabOverride != null ? prefabOverride : cardPrefab;
            if (slot == null || prefab == null) return;

            SetPlacementFrameVisible((uiPhase == BattlePhase.Lure || uiPhase == BattlePhase.Deploy)
                                     && deployPlacementSelected);

            ClearSpawnedCardViews(selfCardArea);
            ClearSpawnedCardViews(enemyCardArea);

            var selfCards = new List<CardModel>(slot.GetCards(selfFaction));
            selfCards.Sort((a, b) => CardSceneSortUtility.Compare(a, b, sortMode));
            int selfN = selfCards.Count;
            for (int i = 0; i < selfN; i++)
                SpawnCardInSelfArea(selfCards[i], prefab, uiPhase, i, selfN);

            var oppCards = new List<CardModel>(slot.GetCards(Opposite(selfFaction)));
            oppCards.Sort((a, b) => CardSceneSortUtility.Compare(a, b, sortMode));
            var oppVisible = new List<CardModel>();
            foreach (var c in oppCards)
            {
                if (ShouldShowOpponentBoardCard(c, uiPhase))
                    oppVisible.Add(c);
            }

            int oppN = oppVisible.Count;
            for (int i = 0; i < oppN; i++)
                SpawnCardInEnemyArea(oppVisible[i], prefab, uiPhase, i, oppN);
        }

        /// <summary>
        /// Hide opposing plays during Lure and reveal locked cards from Reinforce onward.
        /// Keep new opposing Deploy cards hidden until the settlement reveal.
        /// </summary>
        private static bool ShouldShowOpponentBoardCard(CardModel c, BattlePhase uiPhase)
        {
            if (c == null) return false;
            if (uiPhase == BattlePhase.Lure) return false;
            if (uiPhase == BattlePhase.Settle) return true;
            return c.IsLocked;
        }

        /// <summary>Use the local icon in Lure, the shared pot during play and the winning faction at settlement.</summary>
        public void RefreshChipIcon(BattlePhase uiPhase, Faction selfFaction, SlotModel slot)
        {
            if (chipImage == null || slot == null) return;

            string key = ResolveChipSpriteKey(uiPhase, selfFaction, slot);
            ApplyChipSpriteAsync(key);
        }

        private static string ResolveChipSpriteKey(BattlePhase uiPhase, Faction selfFaction, SlotModel slot)
        {
            if (uiPhase == BattlePhase.Lure)
                return AssetPaths.Chips.For(selfFaction);
            if (uiPhase == BattlePhase.Settle && slot.Winner.HasValue)
                return AssetPaths.Chips.For(slot.Winner.Value);
            return AssetPaths.Chips.SharedPot;
        }

        public void SetPlacementFrameVisible(bool visible)
        {
            if (slotPcCardsFrame != null) slotPcCardsFrame.SetActive(visible);
        }

        private static void ClearSpawnedCardViews(Transform area)
        {
            if (area == null) return;
            for (int i = area.childCount - 1; i >= 0; i--)
            {
                var ch = area.GetChild(i);
                if (ch != null && ch.GetComponent<CardView>() != null)
                    Destroy(ch.gameObject);
            }
        }

        private void SpawnCardInSelfArea(CardModel model, CardView prefab, BattlePhase uiPhase, int stackIndex,
            int totalInArea)
        {
            if (selfCardArea == null || model == null || prefab == null) return;
            var view = Instantiate(prefab, selfCardArea);
            view.Bind(model);
            CardRowLayoutUtility.Apply(view, stackIndex, totalInArea, selfCardArea as RectTransform);

            var cg = view.GetComponent<CanvasGroup>() ?? view.gameObject.AddComponent<CanvasGroup>();
            bool handInteract = uiPhase == BattlePhase.Lure || uiPhase == BattlePhase.Deploy;
            cg.blocksRaycasts = handInteract;

            // Allow returns during Lure and restrict them to unlocked cards in Deploy.
            bool canDoubleToReturn = uiPhase == BattlePhase.Lure
                                     || (uiPhase == BattlePhase.Deploy && !model.IsLocked);
            if (canDoubleToReturn)
                view.OnDoubleClick += v => OnDeploySelfCardDoubleClicked?.Invoke(SlotIndex, v);

            bool hoverEnlarge = uiPhase == BattlePhase.Lure
                                || (uiPhase == BattlePhase.Deploy && !model.IsLocked);
            view.SetHoverScaleEnabled(hoverEnlarge);
        }

        private void SpawnCardInEnemyArea(CardModel model, CardView prefab, BattlePhase uiPhase, int stackIndex,
            int totalInArea)
        {
            if (enemyCardArea == null || model == null || prefab == null) return;
            var view = Instantiate(prefab, enemyCardArea);
            view.Bind(model);
            CardRowLayoutUtility.Apply(view, stackIndex, totalInArea, enemyCardArea as RectTransform);

            var cg = view.GetComponent<CanvasGroup>() ?? view.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
        }

        private static Faction Opposite(Faction f)
            => f == Faction.Regulator ? Faction.Liberator : Faction.Regulator;

        private void RefreshChipsText()
        {
            if (chipsText == null) return;
            chipsText.text = (_chipUiShowsBetOnly ? _displayedBet : _displayedPot).ToString();
        }

        /// <summary>Show betting controls only when betting is available.</summary>
        public void SetBetButtonsActive(bool active)
        {
            if (betDecreaseButton != null) betDecreaseButton.gameObject.SetActive(active);
            if (betIncreaseButton != null) betIncreaseButton.gameObject.SetActive(active);
        }

        /// <summary>Apply faction colors at 107/255 opacity.</summary>
        public void ApplyFactionColors(Faction selfFaction, Faction enemyFaction)
        {
            void Apply(Image img, Faction fac)
            {
                if (img == null) return;
                var c = FactionColors.CardAreaFor(fac);
                c.a = CardAreaBackgroundAlpha;
                img.color = c;
            }
            Apply(selfCardAreaBackground, selfFaction);
            Apply(enemyCardAreaBackground, enemyFaction);
        }

        public Transform GetCardArea(bool isSelf)
            => isSelf ? selfCardArea : enemyCardArea;

        // Internal helpers

        private void OnLocaleChanged(UnityEngine.Localization.Locale _)
        {
            if (_model != null) ApplyTexts(_model);
        }

        private async void ApplyBackgroundAsync(string imageKey)
        {
            if (background == null || string.IsNullOrEmpty(imageKey)) return;
            CancelOngoingLoad();
            _loadCts = new CancellationTokenSource();
            int myToken = ++_loadToken;
            var ct = _loadCts.Token;

            var assets = ServiceLocator.Get<IAssetService>();
            if (assets == null) return;
            try
            {
                var sprite = await assets.LoadSpriteAsync(AssetPaths.Slots.ForImageKey(imageKey), ct);
                if (this == null) return;
                if (myToken != _loadToken) return;
                if (ct.IsCancellationRequested) return;
                if (sprite != null) background.sprite = sprite;
            }
            catch (System.OperationCanceledException) { }
        }

        private void CancelOngoingLoad()
        {
            if (_loadCts == null) return;
            try { _loadCts.Cancel(); } catch { /* ignored */ }
            _loadCts.Dispose();
            _loadCts = null;
        }

        /// <summary>
        /// Keep the click target active even while the selection frame is hidden.
        /// Prefer the override, then a button on P_cards_in_slot, its image, or the legacy frame button.
        /// </summary>
        private void HookPlacementZoneClick()
        {
            if (_placementClickHandler != null) return;

            var btn = ResolvePlacementClickButton();
            if (btn == null) return;

            _placementClickButton = btn;
            _placementClickHandler = () => OnPlacementZoneClicked?.Invoke(SlotIndex);
            btn.onClick.AddListener(_placementClickHandler);
        }

        private Button ResolvePlacementClickButton()
        {
            if (placementZoneButtonOverride != null) return placementZoneButtonOverride;

            if (selfCardArea != null)
            {
                var b = selfCardArea.GetComponent<Button>();
                if (b != null) return b;
                var img = selfCardArea.GetComponent<Image>();
                if (img != null)
                {
                    img.raycastTarget = true;
                    b = selfCardArea.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.targetGraphic = img;
                    return b;
                }
            }

            if (slotPcCardsFrame != null)
            {
                var b = slotPcCardsFrame.GetComponent<Button>();
                if (b != null) return b;
                b = slotPcCardsFrame.GetComponentInChildren<Button>(true);
                if (b != null) return b;
            }

            return null;
        }

        private void UnhookPlacementZoneClick()
        {
            if (_placementClickHandler == null) return;
            if (_placementClickButton != null)
                _placementClickButton.onClick.RemoveListener(_placementClickHandler);
            _placementClickHandler = null;
            _placementClickButton = null;
        }

        private void CancelChipLoad()
        {
            if (_chipLoadCts == null) return;
            try { _chipLoadCts.Cancel(); } catch { /* ignored */ }
            _chipLoadCts.Dispose();
            _chipLoadCts = null;
        }

        private async void ApplyChipSpriteAsync(string addressKey)
        {
            if (chipImage == null || string.IsNullOrEmpty(addressKey)) return;
            CancelChipLoad();
            _chipLoadCts = new CancellationTokenSource();
            int myToken = ++_chipLoadToken;
            var ct = _chipLoadCts.Token;

            var assets = ServiceLocator.Get<IAssetService>();
            if (assets == null) return;
            try
            {
                var sprite = await assets.LoadSpriteAsync(addressKey, ct);
                if (this == null) return;
                if (myToken != _chipLoadToken) return;
                if (ct.IsCancellationRequested) return;
                if (sprite != null) chipImage.sprite = sprite;
            }
            catch (System.OperationCanceledException) { }
        }

        private void ApplyTexts(SlotModel slot)
        {
            var loc = ServiceLocator.Get<ILocalizationService>();
            if (loc == null || string.IsNullOrEmpty(slot.LocalizationCode)) return;
            if (nameText != null)
                nameText.text = loc.Get(LocalizationKeys.Tables.Slots, LocalizationKeys.Slots.Name(slot.LocalizationCode));
            if (introText != null)
                introText.text = loc.Get(LocalizationKeys.Tables.Slots, LocalizationKeys.Slots.Rule(slot.LocalizationCode));
        }
    }
}
