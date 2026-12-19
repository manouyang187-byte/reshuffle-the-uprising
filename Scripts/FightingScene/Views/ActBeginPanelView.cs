using System.Collections;
using PokerKing.Models;
using PokerKing.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Fade the bilingual title from full opacity to 190/255 over five seconds, then hide it.
    /// After Act II only the winner sees the overtime and finish buttons.
    /// </summary>
    public class ActBeginPanelView : PanelBase
    {
        [SerializeField] private TMP_Text englishText;
        [SerializeField] private TMP_Text chineseText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button overtimeButton;
        [SerializeField] private Button endGameButton;
        [SerializeField] private CanvasGroup canvasGroup;

        public event System.Action OnOvertimeClicked;
        public event System.Action OnEndGameClicked;

        private Coroutine _introFadeRoutine;

        private void Awake()
        {
            if (englishText == null) englishText = transform.Find<TMP_Text>("EnText");
            if (chineseText == null) chineseText = transform.Find<TMP_Text>("ZhText");
            if (statusText == null) statusText = transform.Find<TMP_Text>("StatusText");
            if (overtimeButton == null) overtimeButton = transform.Find<Button>("OvertimeButton");
            if (endGameButton == null) endGameButton = transform.Find<Button>("EndGameButton");
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

            overtimeButton.SafeBind(() => OnOvertimeClicked?.Invoke());
            endGameButton.SafeBind(() => OnEndGameClicked?.Invoke());
        }

        private void OnDestroy()
        {
            StopIntroFade();
            OnOvertimeClicked = null;
            OnEndGameClicked = null;
        }

        /// <summary>Stop the intro coroutine when the binder hides the panel.</summary>
        public new void Hide()
        {
            StopIntroFade();
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            base.Hide();
        }

        /// <summary>Show only the act titles during the five-second fade.</summary>
        public void ShowActIntro(ActNumber act, bool isAct3Tinder)
        {
            StopIntroFade();

            ApplyActTexts(act, isAct3Tinder);
            SetTitlesVisible(true);
            SetStatusVisible(false);
            SetButtonsActive(false);

            if (canvasGroup != null) canvasGroup.alpha = 1f;

            Show();

            _introFadeRoutine = StartCoroutine(IntroFadeAndHideCoroutine(5f, 190f / 255f));
        }

        /// <summary>Show the decision controls to the winner and a waiting message to the peer.</summary>
        public void ShowActChoice(bool isWinnerSelf)
        {
            StopIntroFade();

            SetTitlesVisible(false);
            SetStatusVisible(true);
            SetButtonsActive(isWinnerSelf);

            if (canvasGroup != null) canvasGroup.alpha = 1f;

            if (!isWinnerSelf)
            {
                if (statusText != null)
                    statusText.text = "Awaiting the new King's verdict\n等待新王裁决";
            }
            else
            {
                if (statusText != null)
                    statusText.text = "Will you become the new King?\n是否成为新王";
                if (overtimeButton != null) overtimeButton.interactable = true;
                if (endGameButton != null) endGameButton.interactable = true;
            }

            Show();
        }

        private void StopIntroFade()
        {
            if (_introFadeRoutine != null)
            {
                StopCoroutine(_introFadeRoutine);
                _introFadeRoutine = null;
            }
        }

        private IEnumerator IntroFadeAndHideCoroutine(float durationSeconds, float endAlpha)
        {
            float startAlpha = 1f;
            float t = 0f;
            while (t < durationSeconds && IsShown)
            {
                t += Time.deltaTime;
                float a = Mathf.Lerp(startAlpha, endAlpha, Mathf.Clamp01(t / durationSeconds));
                if (canvasGroup != null) canvasGroup.alpha = a;
                yield return null;
            }
            if (canvasGroup != null) canvasGroup.alpha = endAlpha;
            Hide();
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            _introFadeRoutine = null;
        }

        private void ApplyActTexts(ActNumber act, bool isAct3Tinder)
        {
            string en, zh;
            switch (act)
            {
                case ActNumber.Act1:
                    en = "Act I: Flashover"; zh = "第一幕：前夜"; break;
                case ActNumber.Act2:
                    en = "Act II: Overthrow"; zh = "第二幕：业火"; break;
                default:
                    if (isAct3Tinder)
                    { en = "Act III: Tinder"; zh = "第三幕：火种"; }
                    else
                    { en = "Act III: Throwback"; zh = "第三幕：祸种"; }
                    break;
            }
            if (englishText != null) englishText.text = en;
            if (chineseText != null) chineseText.text = zh;
        }

        private void SetTitlesVisible(bool visible)
        {
            if (englishText != null) englishText.gameObject.SetActive(visible);
            if (chineseText != null) chineseText.gameObject.SetActive(visible);
        }

        private void SetStatusVisible(bool visible)
        {
            if (statusText != null) statusText.gameObject.SetActive(visible);
        }

        private void SetButtonsActive(bool active)
        {
            if (overtimeButton != null) overtimeButton.gameObject.SetActive(active);
            if (endGameButton != null) endGameButton.gameObject.SetActive(active);
        }
    }
}
