using System.Collections.Generic;
using PokerKing.FightingSceneNS.Logic;
using PokerKing.Models;
using PokerKing.UI;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Offer two reinforcement choices.
    ///   Area 1 offers two face-up cards.
    ///   Area 2 offers one face-up card and one face-down card.
    ///
    /// Keep one card per area and pass the other to the opponent at phase end.
    /// Reveal a hidden selection before adding it to the hand.
    /// </summary>
    public class ChoseCardPanelView : PanelBase
    {
        [SerializeField] private Transform area1;
        [SerializeField] private Transform area2;
        [SerializeField] private CardView cardPrefab;

        /// <summary>Report area 0 or 1 and the selected view to the binder for animation and cleanup.</summary>
        public event System.Action<int, CardView> OnCardPicked;

        private readonly List<CardView> _area1Cards = new List<CardView>();
        private readonly List<CardView> _area2Cards = new List<CardView>();
        private readonly bool[] _areaPicked = new bool[2];

        private void Awake()
        {
            if (area1 == null) area1 = transform.Find("Area1");
            if (area2 == null) area2 = transform.Find("Area2");
        }

        private void OnDestroy()
        {
            OnCardPicked = null;
        }

        /// <summary>
        /// Populate both choice areas when Reinforce begins.
        /// The last card of the second pair starts face down.
        /// </summary>
        public void Setup(List<CardModel> area1Cards, List<CardModel> area2Cards)
        {
            ClearArea(_area1Cards);
            ClearArea(_area2Cards);
            _areaPicked[0] = false;
            _areaPicked[1] = false;

            SpawnInto(_area1Cards, area1, area1Cards, areaIndex: 0);
            SpawnInto(_area2Cards, area2, area2Cards, areaIndex: 1);
        }

        /// <summary>Apply the current sort mode to both groups.</summary>
        public void ApplySceneSort(CardSceneSortUtility.Mode mode)
        {
            SortBucket(area1, _area1Cards, mode);
            SortBucket(area2, _area2Cards, mode);
        }

        /// <summary>Close the panel and return the two unselected cards for transfer.</summary>
        public (CardModel area1Unpicked, CardModel area2Unpicked) CollectUnpicked()
        {
            CardModel u1 = null, u2 = null;
            foreach (var v in _area1Cards) if (v != null) u1 = v.Model;
            foreach (var v in _area2Cards) if (v != null) u2 = v.Model;
            return (u1, u2);
        }

        protected override void OnHide()
        {
            ClearArea(_area1Cards);
            ClearArea(_area2Cards);
        }

        // Internal helpers

        private void SpawnInto(List<CardView> bucket, Transform parent, List<CardModel> models, int areaIndex)
        {
            if (parent == null || cardPrefab == null) return;
            if (models == null) return;
            foreach (var m in models)
            {
                var view = Instantiate(cardPrefab, parent);
                view.Bind(m);
                int captureArea = areaIndex;
                view.OnClick += v => HandlePick(captureArea, v);
                bucket.Add(view);
            }
        }

        private void HandlePick(int areaIndex, CardView picked)
        {
            if (areaIndex < 0 || areaIndex > 1) return;
            if (_areaPicked[areaIndex]) return; // Block another pick from the same area.
            if (picked == null || picked.Model == null) return;

            // Reveal the selected card.
            if (!picked.Model.IsRevealed) picked.SetRevealed(true);

            _areaPicked[areaIndex] = true;
            OnCardPicked?.Invoke(areaIndex, picked);

            var bucket = areaIndex == 0 ? _area1Cards : _area2Cards;
            bucket.Remove(picked);

            foreach (var v in bucket)
            {
                if (v == null) continue;
                var btn = v.GetComponent<UnityEngine.UI.Button>();
                if (btn != null) btn.interactable = false;
                // Disable EventTrigger because CardView has no Button.
                var cg = v.GetComponent<CanvasGroup>() ?? v.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
            }
        }

        private static void SortBucket(Transform parent, List<CardView> bucket, CardSceneSortUtility.Mode mode)
        {
            if (parent == null || bucket == null || bucket.Count <= 1) return;
            bucket.Sort((a, b) => CardSceneSortUtility.Compare(a.Model, b.Model, mode));
            const float dx = 54f;
            for (int i = 0; i < bucket.Count; i++)
            {
                var cv = bucket[i];
                if (cv == null) continue;
                cv.transform.SetParent(parent, false);
                var rt = cv.GetComponent<RectTransform>();
                if (rt != null)
                    rt.anchoredPosition = new Vector2(i * dx, 0f);
                cv.transform.SetSiblingIndex(i);
            }
        }

        private static void ClearArea(List<CardView> bucket)
        {
            foreach (var v in bucket)
            {
                if (v != null) Destroy(v.gameObject);
            }
            bucket.Clear();
        }
    }
}
