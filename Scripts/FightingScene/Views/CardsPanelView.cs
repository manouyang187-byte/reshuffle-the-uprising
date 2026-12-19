using PokerKing.Core;
using PokerKing.Models;
using PokerKing.Services.Localization;
using PokerKing.UI;
using TMPro;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Show the tracker while hovering over the opponent's hand count.
    ///
    /// Panel layout
    ///   allInfoText shows the localized act and remaining deck size.
    ///   xrInfoText shows the status of the two jokers.
    ///   atoKArea holds thirteen rank rows.
    /// </summary>
    public class CardsPanelView : PanelBase
    {
        [SerializeField] private TMP_Text allInfoText;
        [SerializeField] private TMP_Text xrInfoText;
        [SerializeField] private Transform atoKArea;
        [SerializeField] private AtoKItemView atoKPrefab;

        private readonly AtoKItemView[] _items = new AtoKItemView[14]; // 1..13
        private DiscardPileTracker _trackerCache;
        private ActNumber _actCache = ActNumber.Act1;
        private int _deckCountCache;

        private void Awake()
        {
            if (allInfoText == null) allInfoText = transform.Find("All_infoText")?.GetComponent<TMP_Text>();
            if (xrInfoText == null) xrInfoText = transform.Find("XRInfo")?.GetComponent<TMP_Text>();
            if (atoKArea == null) atoKArea = transform.Find("A_to_K_Area");
            EnsureItemsSpawned();
        }

        private void EnsureItemsSpawned()
        {
            if (atoKArea == null || atoKPrefab == null) return;
            if (_items[1] != null) return; // already spawned
            for (int rank = 1; rank <= 13; rank++)
            {
                var item = Instantiate(atoKPrefab, atoKArea);
                item.SetRank(rank);
                _items[rank] = item;
            }
        }

        // Data updates

        public void SetTracker(DiscardPileTracker tracker)
        {
            _trackerCache = tracker;
            RefreshAllItems();
            RefreshXRInfo();
        }

        public void UpdateActAndDeck(ActNumber act, int deckCount)
        {
            _actCache = act;
            _deckCountCache = deckCount;
            RefreshAllInfo();
        }

        /// <summary>Refresh the affected rank after a tracker notification.</summary>
        public void RefreshOneRank(int rank)
        {
            if (rank < 1 || rank > 13 || _items[rank] == null) return;
            _items[rank].Refresh(_trackerCache);
        }

        public void RefreshAllItems()
        {
            for (int i = 1; i <= 13; i++) _items[i]?.Refresh(_trackerCache);
        }

        public void RefreshXRInfo()
        {
            if (xrInfoText == null) return;
            var loc = ServiceLocator.Get<ILocalizationService>();
            string xLabel = loc?.Get(LocalizationKeys.Tables.Ingame, LocalizationKeys.Ingame.LabelJokerX) ?? "X";
            string rLabel = loc?.Get(LocalizationKeys.Tables.Ingame, LocalizationKeys.Ingame.LabelJokerR) ?? "R";
            string xStatus = JokerStatusToText(_trackerCache?.JokerXStatus ?? JokerStatus.NotAppeared, loc);
            string rStatus = JokerStatusToText(_trackerCache?.JokerRStatus ?? JokerStatus.NotAppeared, loc);
            xrInfoText.text = $"{xLabel}: {xStatus}    {rLabel}: {rStatus}";
        }

        // Internal helpers

        private void RefreshAllInfo()
        {
            if (allInfoText == null) return;
            var loc = ServiceLocator.Get<ILocalizationService>();
            string actName = loc?.Get(LocalizationKeys.Tables.Ingame, LocalizationKeys.Ingame.ActShortName(_actCache))
                             ?? _actCache.ToString();
            string deckLabel = loc?.Get(LocalizationKeys.Tables.Ingame, LocalizationKeys.Ingame.LabelDeck)
                               ?? "Deck";
            allInfoText.text = $"{actName}  {deckLabel}：{_deckCountCache}";
        }

        private static string JokerStatusToText(JokerStatus status, ILocalizationService loc)
        {
            string key = status switch
            {
                JokerStatus.Self     => LocalizationKeys.Ingame.JokerSelf,
                JokerStatus.Opponent => LocalizationKeys.Ingame.JokerOpponent,
                JokerStatus.Used     => LocalizationKeys.Ingame.JokerUsed,
                _                    => LocalizationKeys.Ingame.JokerNotAppeared
            };
            return loc?.Get(LocalizationKeys.Tables.Ingame, key) ?? status.ToString();
        }

        protected override void OnShow()
        {
            // Refresh all ranks on open to catch missed changes.
            RefreshAllInfo();
            RefreshXRInfo();
            RefreshAllItems();
        }
    }
}
