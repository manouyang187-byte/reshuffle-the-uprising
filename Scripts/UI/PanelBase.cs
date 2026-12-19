using UnityEngine;

namespace PokerKing.UI
{
    /// <summary>
    /// Common panel visibility and lifecycle hooks.
    /// Derived views can cache child component references in Awake.
    /// </summary>
    public abstract class PanelBase : MonoBehaviour
    {
        public bool IsShown { get; private set; }

        public virtual void Show()
        {
            if (IsShown) return;
            IsShown = true;
            gameObject.SetActive(true);
            OnShow();
        }

        public virtual void Hide()
        {
            if (!IsShown) return;
            IsShown = false;
            OnHide();
            gameObject.SetActive(false);
        }

        public void Toggle() { if (IsShown) Hide(); else Show(); }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
    }
}
