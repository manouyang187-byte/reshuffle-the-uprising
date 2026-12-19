using PokerKing.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.LoginSceneNS.Views
{
    /// <summary>
    /// Place this view beside EnBtn and CnBtn under Canvas/SinginPanel.
    /// Forward button events to the controller. ILocalizationService applies the change.
    /// </summary>
    public class LanguageSwitchView : MonoBehaviour
    {
        [SerializeField] private Button enButton;
        [SerializeField] private Button cnButton;

        public event System.Action OnEnClicked;
        public event System.Action OnCnClicked;

        private void Awake()
        {
            if (enButton == null) enButton = transform.Find<Button>("EnBtn");
            if (cnButton == null) cnButton = transform.Find<Button>("CnBtn");
            enButton.SafeBind(() => OnEnClicked?.Invoke());
            cnButton.SafeBind(() => OnCnClicked?.Invoke());
        }
    }
}
