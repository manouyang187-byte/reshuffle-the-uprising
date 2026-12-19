using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Collects child views for BattleViewBinder subscriptions.
    /// Expose GameBackground for act-specific colors.
    /// </summary>
    public class BattleView : MonoBehaviour
    {
        [Header("Background")]
        [SerializeField] private Image gameBackground;

        [Header("Player Info")]
        [SerializeField] private PlayerInfoView selfInfoView;
        [SerializeField] private PlayerInfoView enemyInfoView;

        [Header("Hand & Slots")]
        [SerializeField] private HandView handView;
        [SerializeField] private List<SlotView> slotViews = new List<SlotView>(3);

        [Header("HUD")]
        [SerializeField] private BattleHudView hudView;

        [Header("Phase Panels")]
        [SerializeField] private DiscardCardsPanelView discardPanel;
        [SerializeField] private ChoseCardPanelView choseCardPanel;
        [SerializeField] private ActBeginPanelView actBeginPanel;
        [SerializeField] private CardsPanelView cardsPanel;

        [Header("Card layout")]
        [SerializeField] private Button sortBySuitButton;
        [SerializeField] private Button sortByRankButton;

        [Header("Card motion")]
        [SerializeField] private RectTransform cardMotionOverlay;
        /// <summary>Use the canvas center if no deal origin is assigned.</summary>
        [SerializeField] private RectTransform cardDealSpawnAnchor;

        public Image GameBackground => gameBackground;
        public PlayerInfoView SelfInfoView => selfInfoView;
        public PlayerInfoView EnemyInfoView => enemyInfoView;
        public HandView HandView => handView;
        public List<SlotView> SlotViews => slotViews;
        public BattleHudView HudView => hudView;
        public DiscardCardsPanelView DiscardPanel => discardPanel;
        public ChoseCardPanelView ChoseCardPanel => choseCardPanel;
        public ActBeginPanelView ActBeginPanel => actBeginPanel;
        public CardsPanelView CardsPanel => cardsPanel;

        public Button SortBySuitButton => sortBySuitButton;
        public Button SortByRankButton => sortByRankButton;

        public RectTransform CardMotionOverlay => cardMotionOverlay;
        public RectTransform CardDealSpawnAnchor => cardDealSpawnAnchor;

        private void Awake()
        {
            if (gameBackground == null) gameBackground = transform.Find("GameBackground")?.GetComponent<Image>();
            if (selfInfoView == null)  selfInfoView = transform.Find("InfoErea/PlayerInfo")?.GetComponent<PlayerInfoView>();
            if (enemyInfoView == null) enemyInfoView = transform.Find("InfoErea/EnemyInfo")?.GetComponent<PlayerInfoView>();
            if (handView == null)      handView = transform.Find("PlayerHand")?.GetComponent<HandView>();
            if (hudView == null)       hudView = GetComponentInChildren<BattleHudView>(true);
            if (discardPanel == null)  discardPanel = GetComponentInChildren<DiscardCardsPanelView>(true);
            if (choseCardPanel == null)choseCardPanel = GetComponentInChildren<ChoseCardPanelView>(true);
            if (actBeginPanel == null) actBeginPanel = GetComponentInChildren<ActBeginPanelView>(true);
            if (cardsPanel == null)    cardsPanel = GetComponentInChildren<CardsPanelView>(true);

            if (slotViews.Count == 0)
            {
                var slotErea = transform.Find("SlotErea");
                if (slotErea != null)
                {
                    int idx = 0;
                    foreach (Transform child in slotErea)
                    {
                        var sv = child.GetComponent<SlotView>();
                        if (sv == null) continue;
                        sv.SlotIndex = idx++;
                        slotViews.Add(sv);
                    }
                }
            }

            // Hide interaction panels initially.
            if (discardPanel != null) discardPanel.Hide();
            if (choseCardPanel != null) choseCardPanel.Hide();
            if (actBeginPanel != null) actBeginPanel.Hide();
            if (cardsPanel != null) cardsPanel.Hide();
        }
    }
}
