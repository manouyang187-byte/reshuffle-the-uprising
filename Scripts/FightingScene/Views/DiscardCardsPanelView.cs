using System.Collections.Generic;
using PokerKing.FightingSceneNS.Logic;
using PokerKing.Models;
using PokerKing.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// The discard panel serves two flows.
    ///   Select a skill cost by double-clicking cards and confirming.
    ///   Trim a hand over twelve cards during the timed discard phase.
    ///
    /// Interaction flow
    ///   HandView forwards a double-click through the binder to AddCard.
    ///     Temporarily move the card view into this panel's cardArea.
    ///   Double-click again to return the view to its original hand container.
    ///   Confirmation tells the controller to apply the discard.
    ///
    /// This view manages selection only. The controller owns the model.
    /// </summary>
    public class DiscardCardsPanelView : PanelBase
    {
        [SerializeField] private Transform cardArea;
        [SerializeField] private Button confirmButton;

        public Transform CardArea => cardArea;
        public IReadOnlyCollection<CardView> SelectedCards => _selected;

        public event System.Action OnConfirmClicked;

        private readonly List<CardView> _selected = new List<CardView>();
        private Transform _originalHandContainer;

        private void Awake()
        {
            if (cardArea == null) cardArea = transform.Find("CardArea") ?? transform;
            if (confirmButton == null) confirmButton = transform.Find<Button>("ConfirmButton");
            confirmButton.SafeBind(() => OnConfirmClicked?.Invoke());
        }

        private void OnDestroy()
        {
            OnConfirmClicked = null;
        }

        /// <summary>
        /// Remember the hand container so RemoveCard can restore the view.
        /// The binder supplies HandView.Container during setup.
        /// </summary>
        public void SetHandContainer(Transform handContainer) => _originalHandContainer = handContainer;

        /// <summary>Move the view into the panel without modifying the model.</summary>
        public bool AddCard(CardView view)
        {
            if (view == null) return false;
            if (_selected.Contains(view)) return false;
            view.transform.SetParent(cardArea, false);
            _selected.Add(view);
            return true;
        }

        /// <summary>Restore the view to the hand.</summary>
        public bool RemoveCard(CardView view)
        {
            if (view == null) return false;
            if (!_selected.Remove(view)) return false;
            if (_originalHandContainer != null)
            {
                view.transform.SetParent(_originalHandContainer, false);
            }
            return true;
        }

        /// <summary>Clear the selection and restore every card to the hand.</summary>
        public void ClearSelection()
        {
            for (int i = _selected.Count - 1; i >= 0; i--) RemoveCard(_selected[i]);
            _selected.Clear();
        }

        /// <summary>Check whether this card is currently selected.</summary>
        public bool Contains(CardView view) => _selected.Contains(view);

        /// <summary>Reorder the selected views without changing the model.</summary>
        public void ApplySceneSort(CardSceneSortUtility.Mode mode)
        {
            if (cardArea == null || _selected.Count <= 1) return;

            _selected.Sort((a, b) => CardSceneSortUtility.Compare(a.Model, b.Model, mode));
            const float dx = 52f;
            for (int i = 0; i < _selected.Count; i++)
            {
                var cv = _selected[i];
                if (cv == null) continue;
                cv.transform.SetParent(cardArea, false);
                var rt = cv.GetComponent<RectTransform>();
                if (rt != null)
                    rt.anchoredPosition = new Vector2(i * dx, 0f);
                cv.transform.SetSiblingIndex(i);
            }
        }

        protected override void OnHide()
        {
            // Return remaining views to the hand when the panel closes.
            ClearSelection();
        }
    }
}
