using PokerKing.Core;
using PokerKing.Services.Localization;
using PokerKing.UI;
using TMPro;
using UnityEngine;

namespace PokerKing.LobbyScene.Views
{
    /// <summary>
    /// MatchPanel contains a header, elapsed timer and localized tip.
    ///   Count elapsed seconds from Show and refresh the display each frame.
    ///   Select a localized TipsTable entry every ten seconds.
    /// Pause updates while hidden.
    /// </summary>
    public class MatchPanelView : PanelBase
    {
        [Header("Bindings (auto-resolve if empty)")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text tipText;

        [Header("Tips")]
        [Tooltip("TipsTable 中所有可用 Entry Key。运行时按随机顺序展示，每 10 秒切换一次。")]
        [SerializeField]
        private string[] tipKeys = new[]
        {
            "Tip_1", "Tip_2", "Tip_3", "Tip_4", "Tip_5"
        };

        [SerializeField] private float tipRotateSeconds = 10f;

        private float _elapsed;
        private float _nextTipAt;
        private int _lastTipIndex = -1;

        private void Awake()
        {
            // Resolve Timer and Tip by name if references are missing.
            if (timerText == null)
            {
                timerText = transform.Find<TMP_Text>("Timer")
                            ?? FindByIndex(1);
            }
            if (tipText == null)
            {
                tipText = transform.Find<TMP_Text>("Tip")
                          ?? FindByIndex(2);
            }
        }

        protected override void OnShow()
        {
            _elapsed = 0f;
            _nextTipAt = 0f;
            _lastTipIndex = -1;
            UpdateTimer();
            UpdateTip(forceImmediate: true);
        }

        protected override void OnHide()
        {
            // The next Show resets the counter.
        }

        private void Update()
        {
            if (!IsShown) return;
            _elapsed += Time.unscaledDeltaTime;
            UpdateTimer();
            if (_elapsed >= _nextTipAt) UpdateTip(forceImmediate: false);
        }

        // Internal helpers

        private void UpdateTimer()
        {
            if (timerText == null) return;
            int total = Mathf.FloorToInt(_elapsed);
            int min = total / 60;
            int sec = total % 60;
            timerText.text = $"{min:00}:{sec:00}";
        }

        private void UpdateTip(bool forceImmediate)
        {
            if (tipText == null || tipKeys == null || tipKeys.Length == 0) return;

            // Avoid showing the same tip twice in a row.
            int idx = tipKeys.Length == 1 ? 0 : NextIndexExcluding(_lastTipIndex, tipKeys.Length);
            _lastTipIndex = idx;

            var loc = ServiceLocator.Get<ILocalizationService>();
            tipText.text = loc != null
                ? loc.Get(LocalizationKeys.Tables.Tips, tipKeys[idx])
                : tipKeys[idx];

            _nextTipAt = _elapsed + tipRotateSeconds;
            if (forceImmediate) _nextTipAt = _elapsed + tipRotateSeconds; // Reserved for future use.
        }

        private static int NextIndexExcluding(int previous, int length)
        {
            int next = Random.Range(0, length);
            if (next == previous) next = (next + 1) % length;
            return next;
        }

        // Fall back to the second and third text components for the timer and tip.
        private TMP_Text FindByIndex(int index)
        {
            int count = 0;
            foreach (Transform child in transform)
            {
                var t = child.GetComponent<TMP_Text>();
                if (t == null) continue;
                if (count == index) return t;
                count++;
            }
            return null;
        }
    }
}
