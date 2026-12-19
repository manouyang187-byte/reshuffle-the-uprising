using System.Threading;
using PokerKing.Core;
using PokerKing.Models;
using PokerKing.Services.Assets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Card face artwork encodes both suit and rank.
    /// Supports clicks, double-clicks and optional hover enlargement.
    /// </summary>
    public class CardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public CardModel Model { get; private set; }
        public event System.Action<CardView> OnClick;
        public event System.Action<CardView> OnDoubleClick;

        [SerializeField] private Image artwork;

        private RectTransform _rt;
        private CanvasGroup _canvasGroup;

        private CancellationTokenSource _bindCts;
        private int _bindToken;

        private float _lastClickTime;
        private const float DoubleClickWindow = 0.3f;

        private Vector3 _baseScale = Vector3.one;
        private bool _hoverScaleEnabled;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            if (artwork == null) artwork = GetComponent<Image>();
            _baseScale = _rt.localScale;
        }

        /// <summary>Scale playable hand cards to 1.2 on hover, then restore their size.</summary>
        public void SetHoverScaleEnabled(bool enabled)
        {
            _hoverScaleEnabled = enabled;
            if (!_hoverScaleEnabled)
                SetVisualScale(_baseScale);
        }

        private void SetVisualScale(Vector3 s)
        {
            if (_rt != null) _rt.localScale = s;
        }

        private void OnDestroy()
        {
            CancelOngoingLoad();
            OnClick = null;
            OnDoubleClick = null;
        }

        public async void Bind(CardModel model)
        {
            Model = model;
            if (model == null) return;

            CancelOngoingLoad();
            _bindCts = new CancellationTokenSource();
            int myToken = ++_bindToken;
            var ct = _bindCts.Token;

            var assets = ServiceLocator.Get<IAssetService>();
            if (assets == null || artwork == null) return;

            string path = model.IsRevealed
                ? AssetPaths.Cards.ForCard(model.Suit, model.Rank)
                : AssetPaths.Cards.Back;

            try
            {
                var sprite = await assets.LoadSpriteAsync(path, ct);
                if (this == null) return;
                if (myToken != _bindToken) return;
                if (ct.IsCancellationRequested) return;
                if (sprite != null) artwork.sprite = sprite;
            }
            catch (System.OperationCanceledException) { }
        }

        /// <summary>Switch between the face and back when a hidden reinforcement is revealed.</summary>
        public void SetRevealed(bool revealed)
        {
            if (Model == null || Model.IsRevealed == revealed) return;
            Model.IsRevealed = revealed;
            Bind(Model);
        }

        private void CancelOngoingLoad()
        {
            if (_bindCts == null) return;
            try { _bindCts.Cancel(); } catch { /* ignored */ }
            _bindCts.Dispose();
            _bindCts = null;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            float now = Time.realtimeSinceStartup;
            if (now - _lastClickTime <= DoubleClickWindow)
            {
                _lastClickTime = 0f;
                OnDoubleClick?.Invoke(this);
            }
            else
            {
                _lastClickTime = now;
                OnClick?.Invoke(this);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_hoverScaleEnabled) return;
            SetVisualScale(_baseScale * 1.2f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetVisualScale(_baseScale);
        }
    }
}
