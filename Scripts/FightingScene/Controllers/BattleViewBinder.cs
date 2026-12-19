using System.Collections;
using System.Collections.Generic;
using PokerKing.Core;
using PokerKing.FightingSceneNS.Events;
using PokerKing.FightingSceneNS.Logic;
using PokerKing.FightingSceneNS.Views;
using PokerKing.Models;
using PokerKing.Services.Localization;
using PokerKing.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PokerKing.FightingSceneNS.Controllers
{
    /// <summary>
    /// Connects the battle view and controller through the event bus.
    /// Translates UI input into controller calls and model events into view updates.
    ///
    /// Discard panel visibility
    ///   Open for overflow or skill card selection. Slot-only skills use the board.
    /// </summary>
    public class BattleViewBinder : MonoBehaviour
    {
        private static readonly Color ColorActOdd = new Color(0f, 0f, 0f, 1f);
        private static readonly Color ColorActTwo = new Color(0x74 / 255f, 0x23 / 255f, 0x23 / 255f, 1f);

        [SerializeField] private BattleView view;
        [SerializeField] private BattleController controller;

        private Faction _selfFaction = Faction.Regulator;
        private Faction _enemyFaction = Faction.Liberator;

        /// <summary>Show proposed bets during Lure and pots in other phases.</summary>
        private BattlePhase _uiBattlePhase = BattlePhase.None;

        /// <summary>Sort all visible card areas by suit initially.</summary>
        private CardSceneSortUtility.Mode _cardSortMode = CardSceneSortUtility.Mode.BySuit;

        // Combine forced discard and skill selection in one panel.
        private bool _isInDiscardPhase;
        private bool _isSkillDiscardPanelMode;

        private EventTrigger _deployBackdropClearTrigger;

        [Header("Card motion (optional overlay under Canvas)")]
        [SerializeField] private RectTransform cardMotionOverlay;
        [SerializeField] private float cardFlyDuration = 0.38f;

        private RectTransform _lazyMotionOverlay;

        private void Awake()
        {
            if (view == null) view = FindObjectOfType<BattleView>(true);
            if (controller == null) controller = FindObjectOfType<BattleController>(true);
            if (cardMotionOverlay == null && view != null)
                cardMotionOverlay = view.CardMotionOverlay;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<BattleSetupCompletedEvent>(OnBattleSetup);
            EventBus.Subscribe<HandUpdatedEvent>(OnHandUpdated);
            EventBus.Subscribe<SlotUpdatedEvent>(OnSlotUpdated);
            EventBus.Subscribe<TimerTickEvent>(OnTimerTick);
            EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);
            EventBus.Subscribe<ReinforceChoiceReadyEvent>(OnReinforceReady);
            EventBus.Subscribe<ActIntroEvent>(OnActIntro);
            EventBus.Subscribe<ActChoiceEvent>(OnActChoice);
            EventBus.Subscribe<SkillModeChangedEvent>(OnSkillModeChanged);
            EventBus.Subscribe<SkillAvailabilityEvent>(OnSkillAvailability);
            EventBus.Subscribe<OpponentTurnStatusEvent>(OnOpponentTurnStatus);
            EventBus.Subscribe<OpponentHandCountEvent>(OnOpponentHandCount);
            EventBus.Subscribe<DeckCountChangedEvent>(OnDeckCountChanged);
            EventBus.Subscribe<JokerStatusChangedEvent>(OnJokerStatusChanged);
            EventBus.Subscribe<DiscardRecordedEvent>(OnDiscardRecorded);
            EventBus.Subscribe<BattleWalletSyncedEvent>(OnBattleWalletSynced);
            EventBus.Subscribe<SettlementEvent>(OnSettlementWallet);
            EventBus.Subscribe<ReinforceGiftToOpponentVisualEvent>(OnReinforceGiftToOpponentVisual);

            if (view != null)
            {
                if (view.SelfInfoView != null)
                {
                    view.SelfInfoView.OnEndTurnClicked += HandleEndTurn;
                    view.SelfInfoView.OnSkillClicked += HandleSkillClicked;
                }
                if (view.EnemyInfoView != null)
                {
                    view.EnemyInfoView.OnDiscardZoneHoverEnter += HandleDiscardZoneHoverEnter;
                    view.EnemyInfoView.OnDiscardZoneHoverExit += HandleDiscardZoneHoverExit;
                }
                if (view.HandView != null)
                {
                    view.HandView.OnCardDoubleClicked += HandleHandCardDoubleClicked;
                    view.HandView.OnCardClicked += HandleHandCardClicked;
                }
                foreach (var slot in view.SlotViews)
                {
                    slot.OnBetAdjust += HandleBetAdjust;
                    slot.OnPlacementZoneClicked += HandlePlacementZoneClicked;
                    slot.OnDeploySelfCardDoubleClicked += HandleDeploySelfCardDoubleClicked;
                }
                if (view.SortBySuitButton != null)
                    view.SortBySuitButton.onClick.AddListener(HandleSortBySuitClicked);
                if (view.SortByRankButton != null)
                    view.SortByRankButton.onClick.AddListener(HandleSortByRankClicked);
                if (view.DiscardPanel != null)
                {
                    if (view.HandView != null) view.DiscardPanel.SetHandContainer(view.HandView.Container);
                    view.DiscardPanel.OnConfirmClicked += HandleDiscardConfirm;
                }
                if (view.ChoseCardPanel != null) view.ChoseCardPanel.OnCardPicked += HandleReinforceCardPicked;
                if (view.ActBeginPanel != null)
                {
                    view.ActBeginPanel.OnOvertimeClicked += HandleOvertimeClicked;
                    view.ActBeginPanel.OnEndGameClicked += HandleEndGameClicked;
                }
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BattleSetupCompletedEvent>(OnBattleSetup);
            EventBus.Unsubscribe<HandUpdatedEvent>(OnHandUpdated);
            EventBus.Unsubscribe<SlotUpdatedEvent>(OnSlotUpdated);
            EventBus.Unsubscribe<TimerTickEvent>(OnTimerTick);
            EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
            EventBus.Unsubscribe<ReinforceChoiceReadyEvent>(OnReinforceReady);
            EventBus.Unsubscribe<ActIntroEvent>(OnActIntro);
            EventBus.Unsubscribe<ActChoiceEvent>(OnActChoice);
            EventBus.Unsubscribe<SkillModeChangedEvent>(OnSkillModeChanged);
            EventBus.Unsubscribe<SkillAvailabilityEvent>(OnSkillAvailability);
            EventBus.Unsubscribe<OpponentTurnStatusEvent>(OnOpponentTurnStatus);
            EventBus.Unsubscribe<OpponentHandCountEvent>(OnOpponentHandCount);
            EventBus.Unsubscribe<DeckCountChangedEvent>(OnDeckCountChanged);
            EventBus.Unsubscribe<JokerStatusChangedEvent>(OnJokerStatusChanged);
            EventBus.Unsubscribe<DiscardRecordedEvent>(OnDiscardRecorded);
            EventBus.Unsubscribe<BattleWalletSyncedEvent>(OnBattleWalletSynced);
            EventBus.Unsubscribe<SettlementEvent>(OnSettlementWallet);
            EventBus.Unsubscribe<ReinforceGiftToOpponentVisualEvent>(OnReinforceGiftToOpponentVisual);

            if (view != null)
            {
                if (view.SelfInfoView != null)
                {
                    view.SelfInfoView.OnEndTurnClicked -= HandleEndTurn;
                    view.SelfInfoView.OnSkillClicked -= HandleSkillClicked;
                }
                if (view.EnemyInfoView != null)
                {
                    view.EnemyInfoView.OnDiscardZoneHoverEnter -= HandleDiscardZoneHoverEnter;
                    view.EnemyInfoView.OnDiscardZoneHoverExit -= HandleDiscardZoneHoverExit;
                }
                if (view.HandView != null)
                {
                    view.HandView.OnCardDoubleClicked -= HandleHandCardDoubleClicked;
                    view.HandView.OnCardClicked -= HandleHandCardClicked;
                }
                foreach (var slot in view.SlotViews)
                {
                    slot.OnBetAdjust -= HandleBetAdjust;
                    slot.OnPlacementZoneClicked -= HandlePlacementZoneClicked;
                    slot.OnDeploySelfCardDoubleClicked -= HandleDeploySelfCardDoubleClicked;
                }
                if (view.SortBySuitButton != null)
                    view.SortBySuitButton.onClick.RemoveListener(HandleSortBySuitClicked);
                if (view.SortByRankButton != null)
                    view.SortByRankButton.onClick.RemoveListener(HandleSortByRankClicked);
                if (view.DiscardPanel != null) view.DiscardPanel.OnConfirmClicked -= HandleDiscardConfirm;
                if (view.ChoseCardPanel != null) view.ChoseCardPanel.OnCardPicked -= HandleReinforceCardPicked;
                if (view.ActBeginPanel != null)
                {
                    view.ActBeginPanel.OnOvertimeClicked -= HandleOvertimeClicked;
                    view.ActBeginPanel.OnEndGameClicked -= HandleEndGameClicked;
                }
            }
        }

        // ============ Event Bus → View ============

        private void OnBattleSetup(BattleSetupCompletedEvent e)
        {
            _selfFaction = e.SelfFaction;
            _enemyFaction = e.EnemyFaction;
            ApplyFactionColors();
            RefreshBattleWalletUi();
            if (controller?.Battle != null)
                _uiBattlePhase = controller.Battle.CurrentPhase;
            RefreshAllSlotsVisuals();
            RefreshBoardPlacementHighlight();
            if (view?.CardsPanel != null && controller?.Battle?.DiscardPile != null)
                view.CardsPanel.SetTracker(controller.Battle.DiscardPile);
            EnsureDeployBackdropClearHook();
            if (view?.HandView != null && controller != null)
            {
                view.HandView.SetDealSpawnAnchor(view.CardDealSpawnAnchor);
                view.HandView.ApplyHoverPolicy(controller.ShouldEnableHandCardHoverEffects());
            }
        }

        private void ApplyFactionColors()
        {
            if (view == null) return;
            view.SelfInfoView?.ApplyFactionColor(_selfFaction);
            view.EnemyInfoView?.ApplyFactionColor(_enemyFaction);
            foreach (var s in view.SlotViews) s.ApplyFactionColors(_selfFaction, _enemyFaction);
        }

        private void OnHandUpdated(HandUpdatedEvent e)
        {
            if (controller?.Battle == null) return;
            if (e.Side == controller.Battle.Self.Faction && view?.HandView != null)
            {
                view.HandView.Refresh(e.Hand, _cardSortMode);
                view.HandView.ApplyHoverPolicy(controller.ShouldEnableHandCardHoverEffects());
            }
        }

        private void OnSlotUpdated(SlotUpdatedEvent e)
        {
            if (view == null || e.Slot == null || controller?.Battle == null) return;
            for (int i = 0; i < view.SlotViews.Count; i++)
            {
                if (controller.Battle.Slots[i] != e.Slot) continue;
                ApplySlotVisual(view.SlotViews[i], controller.Battle.Slots[i], i);
                return;
            }
        }

        /// <summary>Highlight the selected placement area during Lure or Deploy.</summary>
        private bool IsBoardPlacementSelectionVisible(int slotIndex)
        {
            if (controller?.Battle == null) return false;
            var ph = controller.Battle.CurrentPhase;
            if (ph != BattlePhase.Lure && ph != BattlePhase.Deploy) return false;
            return controller.SelectedBoardSlotIndex.HasValue && controller.SelectedBoardSlotIndex.Value == slotIndex;
        }

        /// <summary>Refresh one slot's chip label and cards.</summary>
        private void ApplySlotVisual(SlotView sv, SlotModel slotModel, int slotIndex)
        {
            if (sv == null || slotModel == null || controller?.Battle == null) return;
            sv.Bind(slotModel);
            var ph = controller.Battle.CurrentPhase;
            bool showBetOnly = ph == BattlePhase.Lure;
            sv.SetChipDisplayMode(showBetOnly);
            sv.UpdateSelfBet(slotModel.GetBet(controller.Battle.Self.Faction));
            sv.UpdatePot(slotModel.Pot);

            sv.RefreshChipIcon(ph, controller.Battle.Self.Faction, slotModel);

            bool deploySel = IsBoardPlacementSelectionVisible(slotIndex);
            sv.RefreshCards(controller.Battle.Self.Faction, slotModel, ph, deploySel, _cardSortMode,
                view.HandView != null ? view.HandView.CardPrefab : null);
        }

        /// <summary>Refresh all slots when the display mode changes.</summary>
        private void RefreshAllSlotsVisuals()
        {
            if (controller?.Battle == null || view == null) return;
            for (int i = 0; i < view.SlotViews.Count && i < controller.Battle.Slots.Count; i++)
                ApplySlotVisual(view.SlotViews[i], controller.Battle.Slots[i], i);
        }

        /// <summary>Update only the selection border and reuse the card instances.</summary>
        private void RefreshBoardPlacementHighlight()
        {
            if (controller?.Battle == null || view == null) return;
            for (int i = 0; i < view.SlotViews.Count && i < controller.Battle.Slots.Count; i++)
                view.SlotViews[i].SetPlacementFrameVisible(IsBoardPlacementSelectionVisible(i));
        }

        private RectTransform ResolveMotionOverlay()
        {
            if (cardMotionOverlay != null) return cardMotionOverlay;
            if (_lazyMotionOverlay != null) return _lazyMotionOverlay;
            if (view == null) return null;
            var canvas = view.GetComponentInParent<Canvas>();
            if (canvas == null) return view.transform as RectTransform;
            var go = new GameObject("CardMotionOverlay", typeof(RectTransform));
            _lazyMotionOverlay = go.GetComponent<RectTransform>();
            _lazyMotionOverlay.SetParent(canvas.transform, false);
            _lazyMotionOverlay.anchorMin = Vector2.zero;
            _lazyMotionOverlay.anchorMax = Vector2.one;
            _lazyMotionOverlay.offsetMin = Vector2.zero;
            _lazyMotionOverlay.offsetMax = Vector2.zero;
            _lazyMotionOverlay.SetAsLastSibling();
            return _lazyMotionOverlay;
        }

        private void EnsureDeployBackdropClearHook()
        {
            if (_deployBackdropClearTrigger != null || view?.GameBackground == null) return;
            var go = view.GameBackground.gameObject;
            _deployBackdropClearTrigger = go.GetComponent<EventTrigger>();
            if (_deployBackdropClearTrigger == null)
                _deployBackdropClearTrigger = go.AddComponent<EventTrigger>();
            if (_deployBackdropClearTrigger.triggers.Count > 0) return;

            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener(_ => OnDeployBackdropClicked());
            _deployBackdropClearTrigger.triggers.Add(entry);
        }

        private void OnDeployBackdropClicked()
        {
            var ph = controller?.Battle?.CurrentPhase;
            if (ph != BattlePhase.Lure && ph != BattlePhase.Deploy) return;
            if (controller != null && controller.TryCancelAwaitingSkillBoardSlotPick())
            {
                RefreshBoardPlacementHighlight();
                return;
            }
            controller?.ClearSelectedBoardSlot();
            RefreshBoardPlacementHighlight();
        }

        private void OnTimerTick(TimerTickEvent e) => view?.HudView?.SetTimer(e.RemainingSeconds);

        private void OnPhaseChanged(PhaseChangedEvent e)
        {
            _uiBattlePhase = e.NewPhase;

            // Background color
            if (view?.GameBackground != null)
                view.GameBackground.color = e.Act == ActNumber.Act2 ? ColorActTwo : ColorActOdd;

            // Allow players to end Lure, Reinforce, Deploy or the settlement review early.
            bool canEndTurn = e.NewPhase == BattlePhase.Lure
                              || e.NewPhase == BattlePhase.Reinforce
                              || e.NewPhase == BattlePhase.Deploy
                              || (e.NewPhase == BattlePhase.Settle && e.DurationSeconds > 0f);
            view?.SelfInfoView?.SetEndTurnInteractable(canEndTurn);

            if (view?.GameBackground != null)
                view.GameBackground.raycastTarget = e.NewPhase == BattlePhase.Lure || e.NewPhase == BattlePhase.Deploy;

            if (e.NewPhase == BattlePhase.Settle && e.DurationSeconds > 0f)
                controller?.RevealAllCardsOnBoardForSettlementUi();

            EnsureDeployBackdropClearHook();

            // Bet controls
            if (view != null)
                foreach (var s in view.SlotViews) s.SetBetButtonsActive(e.SelfCanBet);

            // 4. ChoseCardPanel
            if (view?.ChoseCardPanel != null && e.NewPhase != BattlePhase.Reinforce)
                view.ChoseCardPanel.Hide();

            // Combine both reasons to show the discard panel.
            _isInDiscardPhase = (e.NewPhase == BattlePhase.Discard);
            RefreshDiscardPanelVisibility();

            // Refresh all cards and switch between bet and pot labels.
            RefreshAllSlotsVisuals();
            RefreshBoardPlacementHighlight();

            if (view?.HandView != null && controller?.Battle != null)
                view.HandView.ApplyHoverPolicy(controller.ShouldEnableHandCardHoverEffects());
        }

        private void OnReinforceReady(ReinforceChoiceReadyEvent e)
        {
            if (view?.ChoseCardPanel == null) return;
            view.ChoseCardPanel.Setup(e.Area1Cards, e.Area2Cards);
            view.ChoseCardPanel.ApplySceneSort(_cardSortMode);
            view.ChoseCardPanel.Show();
        }

        private void OnActIntro(ActIntroEvent e)
            => view?.ActBeginPanel?.ShowActIntro(e.Act, e.IsAct3Tinder);

        private void OnActChoice(ActChoiceEvent e)
            => view?.ActBeginPanel?.ShowActChoice(e.SelfIsWinner);

        private void OnSkillModeChanged(SkillModeChangedEvent e)
        {
            _isSkillDiscardPanelMode = e.Open && !e.AwaitingBoardSlotPick;
            view?.SelfInfoView?.SetSkillButtonHighlighted(e.Open);
            RefreshDiscardPanelVisibility();
        }

        private void OnSkillAvailability(SkillAvailabilityEvent e)
            => view?.SelfInfoView?.SetSkillButtonInteractable(e.CanActivate);

        private void OnOpponentTurnStatus(OpponentTurnStatusEvent e)
        {
            if (view?.EnemyInfoView == null) return;
            var loc = ServiceLocator.Get<ILocalizationService>();
            string key = e.Status == OpponentTurnStatus.ActionComplete
                ? LocalizationKeys.Ingame.StatusOpponentDone
                : LocalizationKeys.Ingame.StatusWaitingOpponent;
            string text = loc != null ? loc.Get(LocalizationKeys.Tables.Ingame, key) : key;
            view.EnemyInfoView.SetEnemyTurnStatusText(text);
        }

        private void OnOpponentHandCount(OpponentHandCountEvent e)
            => view?.EnemyInfoView?.SetHandCount(e.Count);

        private void OnDeckCountChanged(DeckCountChangedEvent e)
            => view?.CardsPanel?.UpdateActAndDeck(e.Act, e.DeckRemaining);

        private void OnJokerStatusChanged(JokerStatusChangedEvent e)
            => view?.CardsPanel?.RefreshXRInfo();

        private void OnDiscardRecorded(DiscardRecordedEvent e)
            => view?.CardsPanel?.RefreshOneRank(e.Rank);

        private void OnBattleWalletSynced(BattleWalletSyncedEvent _) => RefreshBattleWalletUi();

        private void OnSettlementWallet(SettlementEvent _) => RefreshBattleWalletUi();

        private void OnReinforceGiftToOpponentVisual(ReinforceGiftToOpponentVisualEvent e)
        {
            if (e.Cards == null || e.Cards.Count == 0) return;
            StartCoroutine(CoFlyReinforceGiftsAway(e.Cards));
        }

    /// <summary>Refresh player balances after a charge, snapshot or payout.</summary>
        private void RefreshBattleWalletUi()
        {
            if (controller?.Battle == null || view == null) return;
            view.SelfInfoView?.Bind(controller.Battle.Self);
            if (controller.Battle.Opponent != null)
                view.EnemyInfoView?.Bind(controller.Battle.Opponent);
        }

        private void HandleDiscardZoneHoverEnter() => view?.CardsPanel?.Show();
        private void HandleDiscardZoneHoverExit() => view?.CardsPanel?.Hide();

        private void RefreshDiscardPanelVisibility()
        {
            if (view?.DiscardPanel == null) return;
            bool shouldShow = _isInDiscardPhase || _isSkillDiscardPanelMode;
            if (shouldShow)
            {
                view.DiscardPanel.Show();
                view.DiscardPanel.ApplySceneSort(_cardSortMode);
            }
            else view.DiscardPanel.Hide();
        }

        // ============ View → Controller ============

        private void HandleEndTurn() => controller?.EndTurn();

        private void HandleSkillClicked() => controller?.ToggleSkillActivation();

        private void HandleSortBySuitClicked()
        {
            _cardSortMode = CardSceneSortUtility.Mode.BySuit;
            RefreshAllCardLayoutsFromSortButtons();
        }

        private void HandleSortByRankClicked()
        {
            _cardSortMode = CardSceneSortUtility.Mode.ByRank;
            RefreshAllCardLayoutsFromSortButtons();
        }

        /// <summary>Reorder visible cards without changing the model's hand order.</summary>
        private void RefreshAllCardLayoutsFromSortButtons()
        {
            if (controller?.Battle?.Self?.Hand != null && view?.HandView != null)
                view.HandView.Refresh(controller.Battle.Self.Hand, _cardSortMode);
            RefreshAllSlotsVisuals();
            view?.DiscardPanel?.ApplySceneSort(_cardSortMode);
            view?.ChoseCardPanel?.ApplySceneSort(_cardSortMode);
            if (controller?.Battle != null && view?.HandView != null)
                view.HandView.ApplyHoverPolicy(controller.ShouldEnableHandCardHoverEffects());
        }

        private void HandleHandCardClicked(CardView card)
        {
            if (controller?.Battle == null || card?.Model == null) return;
            var ph = controller.Battle.CurrentPhase;
            if (ph != BattlePhase.Lure && ph != BattlePhase.Deploy) return;
            if (!controller.SelectedBoardSlotIndex.HasValue) return;
            StartCoroutine(CoFlyHandCardToSlot(card));
        }

        private void HandlePlacementZoneClicked(int slotIndex)
        {
            if (controller == null) return;
            if (controller.TrySubmitSkillTargetSlot(slotIndex))
            {
                RefreshBattleWalletUi();
                RefreshAllSlotsVisuals();
                RefreshBoardPlacementHighlight();
                return;
            }
            controller.ToggleSelectedBoardSlot(slotIndex);
            RefreshBoardPlacementHighlight();
        }

        private void HandleDeploySelfCardDoubleClicked(int slotIndex, CardView card)
        {
            if (controller == null || card?.Model == null) return;
            StartCoroutine(CoFlySlotCardBackToHand(slotIndex, card));
        }

        private void HandleBetAdjust(int slotIndex, int delta) => controller?.AdjustSlotBet(slotIndex, delta);

        private void HandleHandCardDoubleClicked(CardView card)
        {
            if (view?.DiscardPanel == null || !view.DiscardPanel.IsShown || card == null) return;
            if (view.DiscardPanel.Contains(card))
                StartCoroutine(CoFlyDiscardCardBackToHand(card));
            else
                StartCoroutine(CoFlyHandCardToDiscard(card));
        }

        private void HandleDiscardConfirm()
        {
            if (controller == null || view?.DiscardPanel == null) return;
            var marked = view.DiscardPanel.SelectedCards;
            var models = new System.Collections.Generic.List<CardModel>(marked.Count);
            foreach (var v in marked) if (v?.Model != null) models.Add(v.Model);
            controller.ConfirmDiscard(models);
        }

        private void HandleReinforceCardPicked(int areaIndex, CardView picked)
        {
            if (controller == null || picked?.Model == null) return;
            StartCoroutine(CoFlyReinforcePickToHand(areaIndex, picked));
        }

        private void HandleOvertimeClicked()
        {
            view?.ActBeginPanel?.Hide();
            controller?.RequestOvertime();
        }

        private void HandleEndGameClicked()
        {
            view?.ActBeginPanel?.Hide();
            controller?.EndBattle();
        }

        private static void CopyGhostLayoutFrom(RectTransform ghost, RectTransform reference)
        {
            if (ghost == null || reference == null) return;
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f);
            ghost.pivot = reference.pivot;
            ghost.sizeDelta = reference.rect.size;
            ghost.localScale = reference.localScale;
        }

        private IEnumerator CoFlyHandCardToSlot(CardView card)
        {
            int slotIdx = controller.SelectedBoardSlotIndex ?? -1;
            var overlay = ResolveMotionOverlay();
            var prefab = view.HandView.CardPrefab;
            var rt = card.GetComponent<RectTransform>();

            if (slotIdx < 0 || overlay == null || prefab == null || rt == null
                || slotIdx >= view.SlotViews.Count)
            {
                if (controller.TryPlaceCardAtSelectedSlot(card.Model))
                    RefreshBoardPlacementHighlight();
                yield break;
            }

            Vector2 start = UiMotion.WorldToRectLocal(overlay, rt.position);
            var slotRt = view.SlotViews[slotIdx].GetCardArea(true) as RectTransform;
            Vector2 end = slotRt != null
                ? UiMotion.WorldToRectLocal(overlay, slotRt.TransformPoint(slotRt.rect.center))
                : Vector2.zero;

            var oc = card.GetComponent<CanvasGroup>() ?? card.gameObject.AddComponent<CanvasGroup>();
            float prevA = oc.alpha;
            oc.alpha = 0f;
            oc.blocksRaycasts = false;

            var ghost = Instantiate(prefab, overlay);
            var gr = ghost.GetComponent<RectTransform>();
            ghost.Bind(card.Model);
            CopyGhostLayoutFrom(gr, rt);
            gr.anchoredPosition = start;

            yield return UiMotion.CoAnchoredMove(gr, start, end, cardFlyDuration, UiMotion.EaseInOutCubic, null);

            Destroy(ghost.gameObject);

            if (controller.SelectedBoardSlotIndex.HasValue
                && controller.TryPlaceCardAtSelectedSlot(card.Model))
                RefreshBoardPlacementHighlight();
            else
            {
                oc.alpha = prevA;
                oc.blocksRaycasts = true;
            }
        }

        private IEnumerator CoFlySlotCardBackToHand(int slotIndex, CardView card)
        {
            var overlay = ResolveMotionOverlay();
            var prefab = view.HandView.CardPrefab;
            var model = card.Model;
            var rt = card.GetComponent<RectTransform>();

            if (overlay == null || prefab == null || rt == null || view.HandView.Container == null)
            {
                controller.TryReturnSelfCardFromSlotToHand(model, slotIndex);
                yield break;
            }

            Vector2 start = UiMotion.WorldToRectLocal(overlay, rt.position);

            var oc = card.GetComponent<CanvasGroup>() ?? card.gameObject.AddComponent<CanvasGroup>();
            oc.alpha = 0f;

            var ghost = Instantiate(prefab, overlay);
            var gr = ghost.GetComponent<RectTransform>();
            ghost.Bind(model);
            CopyGhostLayoutFrom(gr, rt);
            gr.anchoredPosition = start;

            if (!controller.TryReturnSelfCardFromSlotToHand(model, slotIndex))
            {
                oc.alpha = 1f;
                Destroy(ghost.gameObject);
                yield break;
            }

            view.HandView.Refresh(controller.Battle.Self.Hand, _cardSortMode);

            if (!view.HandView.SpawnedCards.TryGetValue(model.Uid, out var handCv) || handCv == null)
            {
                Destroy(ghost.gameObject);
                yield break;
            }

            var endRt = handCv.GetComponent<RectTransform>();
            Vector2 end = UiMotion.WorldToRectLocal(overlay, endRt.position);

            var hcg = handCv.GetComponent<CanvasGroup>() ?? handCv.gameObject.AddComponent<CanvasGroup>();
            hcg.alpha = 0f;

            yield return UiMotion.CoAnchoredMove(gr, start, end, cardFlyDuration, UiMotion.EaseOutCubic, null);

            Destroy(ghost.gameObject);
            hcg.alpha = 1f;
        }

        private IEnumerator CoFlyHandCardToDiscard(CardView card)
        {
            var overlay = ResolveMotionOverlay();
            if (overlay == null || view.HandView.CardPrefab == null) yield break;

            var crt = card.GetComponent<RectTransform>();
            Vector2 start = UiMotion.WorldToRectLocal(overlay, crt.position);

            if (!view.DiscardPanel.AddCard(card))
            {
                view.DiscardPanel.ApplySceneSort(_cardSortMode);
                yield break;
            }

            view.DiscardPanel.ApplySceneSort(_cardSortMode);
            Vector2 end = UiMotion.WorldToRectLocal(overlay, crt.position);

            var cg = card.GetComponent<CanvasGroup>() ?? card.gameObject.AddComponent<CanvasGroup>();
            float pa = cg.alpha;
            cg.alpha = 0f;

            var ghost = Instantiate(view.HandView.CardPrefab, overlay);
            var gr = ghost.GetComponent<RectTransform>();
            ghost.Bind(card.Model);
            CopyGhostLayoutFrom(gr, crt);
            gr.anchoredPosition = start;

            yield return UiMotion.CoAnchoredMove(gr, start, end, cardFlyDuration * 0.88f, UiMotion.EaseOutCubic, null);

            Destroy(ghost.gameObject);
            cg.alpha = pa;
        }

        private IEnumerator CoFlyDiscardCardBackToHand(CardView card)
        {
            if (controller?.Battle?.Self?.Hand == null) yield break;

            var overlay = ResolveMotionOverlay();
            if (overlay == null || view.HandView.CardPrefab == null)
            {
                if (view.DiscardPanel.RemoveCard(card))
                    view.HandView.Refresh(controller.Battle.Self.Hand, _cardSortMode);
                yield break;
            }

            Vector2 start = UiMotion.WorldToRectLocal(overlay, card.GetComponent<RectTransform>().position);
            if (!view.DiscardPanel.RemoveCard(card)) yield break;

            view.HandView.Refresh(controller.Battle.Self.Hand, _cardSortMode);

            if (!view.HandView.SpawnedCards.TryGetValue(card.Model.Uid, out var handCv) || handCv == null)
                yield break;

            var rt = handCv.GetComponent<RectTransform>();
            Vector2 end = UiMotion.WorldToRectLocal(overlay, rt.position);

            var hcg = handCv.GetComponent<CanvasGroup>() ?? handCv.gameObject.AddComponent<CanvasGroup>();
            hcg.alpha = 0f;

            var ghost = Instantiate(view.HandView.CardPrefab, overlay);
            var gr = ghost.GetComponent<RectTransform>();
            ghost.Bind(card.Model);
            CopyGhostLayoutFrom(gr, rt);
            gr.anchoredPosition = start;

            yield return UiMotion.CoAnchoredMove(gr, start, end, cardFlyDuration * 0.92f, UiMotion.EaseOutCubic, null);

            Destroy(ghost.gameObject);
            hcg.alpha = 1f;
        }

        private IEnumerator CoFlyReinforcePickToHand(int areaIndex, CardView picked)
        {
            var overlay = ResolveMotionOverlay();
            var prefab = view.HandView.CardPrefab;
            var model = picked.Model;
            var prt = picked.GetComponent<RectTransform>();

            if (overlay == null || prefab == null || prt == null || view.HandView.Container == null)
            {
                controller.OnReinforcePick(areaIndex, model);
                Destroy(picked.gameObject);
                yield break;
            }

            Vector2 start = UiMotion.WorldToRectLocal(overlay, prt.position);

            var pcg = picked.GetComponent<CanvasGroup>() ?? picked.gameObject.AddComponent<CanvasGroup>();
            pcg.alpha = 0f;
            pcg.blocksRaycasts = false;

            controller.OnReinforcePick(areaIndex, model);

            view.HandView.Refresh(controller.Battle.Self.Hand, _cardSortMode);

            if (!view.HandView.SpawnedCards.TryGetValue(model.Uid, out var handCv) || handCv == null)
            {
                Destroy(picked.gameObject);
                yield break;
            }

            var endRt = handCv.GetComponent<RectTransform>();
            Vector2 end = UiMotion.WorldToRectLocal(overlay, endRt.position);

            var hcg = handCv.GetComponent<CanvasGroup>() ?? handCv.gameObject.AddComponent<CanvasGroup>();
            hcg.alpha = 0f;

            var ghost = Instantiate(prefab, overlay);
            var gr = ghost.GetComponent<RectTransform>();
            ghost.Bind(model);
            CopyGhostLayoutFrom(gr, prt);
            gr.anchoredPosition = start;

            yield return UiMotion.CoAnchoredMove(gr, start, end, cardFlyDuration, UiMotion.EaseInOutCubic, null);

            Destroy(ghost.gameObject);
            Destroy(picked.gameObject);
            hcg.alpha = 1f;
        }

        private CardView FindCardViewInReinforcePanel(CardModel m)
        {
            if (view?.ChoseCardPanel == null || m == null) return null;
            foreach (var cv in view.ChoseCardPanel.GetComponentsInChildren<CardView>(true))
            {
                if (cv.Model != null && cv.Model.Uid == m.Uid)
                    return cv;
            }

            return null;
        }

        private IEnumerator CoFlyReinforceGiftsAway(System.Collections.Generic.List<CardModel> models)
        {
            var overlay = ResolveMotionOverlay();
            if (overlay == null || view.HandView.CardPrefab == null) yield break;

            Vector2 apex = new Vector2(0f, overlay.rect.yMax - 28f);

            foreach (var m in models)
            {
                var src = FindCardViewInReinforcePanel(m);
                Vector2 start = src != null
                    ? UiMotion.WorldToRectLocal(overlay, src.GetComponent<RectTransform>().position)
                    : Vector2.zero;

                var ghost = Instantiate(view.HandView.CardPrefab, overlay);
                var gr = ghost.GetComponent<RectTransform>();
                ghost.Bind(m);
                if (src != null) CopyGhostLayoutFrom(gr, src.GetComponent<RectTransform>());
                gr.anchoredPosition = start;

                StartCoroutine(CoGiftFlyAndVanish(gr, apex, cardFlyDuration + 0.22f));
                yield return new WaitForSeconds(0.065f);
            }
        }

        private IEnumerator CoGiftFlyAndVanish(RectTransform gr, Vector2 end, float dur)
        {
            Vector2 start = gr.anchoredPosition;
            Vector3 s0 = gr.localScale;
            Vector3 s1 = s0 * 0.28f;
            float e = 0f;
            while (e < dur)
            {
                e += Time.deltaTime;
                float u = UiMotion.EaseInOutCubic(Mathf.Clamp01(e / dur));
                gr.anchoredPosition = Vector2.LerpUnclamped(start, end, u);
                gr.localScale = Vector3.LerpUnclamped(s0, s1, u);
                yield return null;
            }

            if (gr != null) Destroy(gr.gameObject);
        }
    }
}
