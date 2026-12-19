using System.Collections;
using System.Collections.Generic;
using PokerKing.FightingSceneNS.Logic;
using PokerKing.Models;
using PokerKing.UI;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Create hand views as needed and lay them out in the selected display order.
    /// </summary>
    public class HandView : MonoBehaviour
    {
        [SerializeField] private Transform cardContainer;
        [SerializeField] private CardView cardPrefab;

        /// <summary>The binder supplies a deal origin from BattleView, usually near the canvas center.</summary>
        private RectTransform _dealSpawnAnchor;

        private Coroutine _dealRoutine;

        public Transform Container => cardContainer;
        public CardView CardPrefab => cardPrefab;
        public IReadOnlyDictionary<string, CardView> SpawnedCards => _spawned;

        public event System.Action<CardView> OnCardClicked;
        public event System.Action<CardView> OnCardDoubleClicked;

        private readonly Dictionary<string, CardView> _spawned = new Dictionary<string, CardView>();

        private void Awake()
        {
            if (cardContainer == null) cardContainer = transform.Find("CardsInHand") ?? transform;
        }

        private void OnDestroy()
        {
            OnCardClicked = null;
            OnCardDoubleClicked = null;
        }

        public void SetDealSpawnAnchor(RectTransform anchor) => _dealSpawnAnchor = anchor;

        public void Refresh(List<CardModel> hand, CardSceneSortUtility.Mode sortMode = CardSceneSortUtility.Mode.BySuit)
        {
            var newIds = new List<string>();
            var alive = new HashSet<string>();
            foreach (var c in hand) alive.Add(c.Uid);
            var toRemove = new List<string>();
            foreach (var kv in _spawned)
                if (!alive.Contains(kv.Key)) toRemove.Add(kv.Key);
            foreach (var k in toRemove)
            {
                if (_spawned[k] != null) Destroy(_spawned[k].gameObject);
                _spawned.Remove(k);
            }

            foreach (var c in hand)
            {
                if (_spawned.ContainsKey(c.Uid)) continue;
                if (cardPrefab == null) continue;
                var view = Instantiate(cardPrefab, cardContainer);
                view.Bind(c);
                view.OnClick += ForwardClick;
                view.OnDoubleClick += ForwardDoubleClick;
                _spawned[c.Uid] = view;
                newIds.Add(c.Uid);
            }

            SortVisualChildren(sortMode);
            RelayoutHandStrip();

            if (newIds.Count > 0 && _dealSpawnAnchor != null && cardContainer != null)
            {
                if (_dealRoutine != null) StopCoroutine(_dealRoutine);
                _dealRoutine = StartCoroutine(CoDealNewCards(newIds));
            }
        }

        /// <summary>Enable hover enlargement only while cards are playable in Lure or Deploy.</summary>
        public void ApplyHoverPolicy(bool enableHoverScaleOnHandCards)
        {
            foreach (var kv in _spawned)
            {
                if (kv.Value != null)
                    kv.Value.SetHoverScaleEnabled(enableHoverScaleOnHandCards);
            }
        }

        private void SortVisualChildren(CardSceneSortUtility.Mode sortMode)
        {
            var list = new List<CardView>(_spawned.Count);
            foreach (var kv in _spawned)
            {
                if (kv.Value != null && kv.Value.Model != null)
                    list.Add(kv.Value);
            }

            if (list.Count <= 1) return;

            list.Sort((a, b) => CardSceneSortUtility.Compare(a.Model, b.Model, sortMode));
            for (int i = 0; i < list.Count; i++)
                list[i].transform.SetSiblingIndex(i);
        }

        /// <summary>Use sibling order and the same row overlap as the slot areas.</summary>
        private void RelayoutHandStrip()
        {
            if (cardContainer == null) return;
            int n = cardContainer.childCount;
            if (n == 0) return;

            var areaRt = cardContainer as RectTransform;
            for (int i = 0; i < n; i++)
            {
                var ch = cardContainer.GetChild(i);
                var cv = ch.GetComponent<CardView>();
                if (cv == null) continue;
                CardRowLayoutUtility.Apply(cv, i, n, areaRt);
                ch.SetSiblingIndex(i);
            }
        }

        private IEnumerator CoDealNewCards(List<string> newUids)
        {
            var handRt = cardContainer as RectTransform;
            if (handRt == null)
            {
                _dealRoutine = null;
                yield break;
            }

            Vector2 dealPos = UiMotion.WorldToRectLocal(handRt,
                _dealSpawnAnchor.TransformPoint(_dealSpawnAnchor.rect.center));

            var targets = new Dictionary<string, Vector2>();
            foreach (var uid in newUids)
            {
                if (!_spawned.TryGetValue(uid, out var cv) || cv == null) continue;
                var rt = cv.GetComponent<RectTransform>();
                if (rt == null) continue;
                targets[uid] = rt.anchoredPosition;
                rt.anchoredPosition = dealPos;
                var cg = cv.GetComponent<CanvasGroup>() ?? cv.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
            }

            yield return null;

            foreach (var uid in newUids)
            {
                if (!_spawned.TryGetValue(uid, out var cv) || cv == null) continue;
                var rt = cv.GetComponent<RectTransform>();
                if (rt == null || !targets.TryGetValue(uid, out var target)) continue;
                var cg = cv.GetComponent<CanvasGroup>();
                StartCoroutine(CoAnimateOneDeal(rt, cg, dealPos, target));
                yield return new WaitForSeconds(0.055f);
            }

            _dealRoutine = null;
        }

        private static IEnumerator CoAnimateOneDeal(RectTransform rt, CanvasGroup cg, Vector2 from, Vector2 to)
        {
            const float d = 0.42f;
            float e = 0f;
            while (e < d)
            {
                e += Time.deltaTime;
                float u = UiMotion.EaseOutCubic(e / d);
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, u);
                if (cg != null) cg.alpha = u;
                yield return null;
            }

            rt.anchoredPosition = to;
            if (cg != null) cg.alpha = 1f;
        }

        /// <summary>Temporarily move a view to another container without changing the hand.</summary>
        public void Reparent(CardView view, Transform newParent)
        {
            if (view == null || newParent == null) return;
            view.transform.SetParent(newParent, false);
        }

        private void ForwardClick(CardView v) => OnCardClicked?.Invoke(v);
        private void ForwardDoubleClick(CardView v) => OnCardDoubleClicked?.Invoke(v);
    }
}
