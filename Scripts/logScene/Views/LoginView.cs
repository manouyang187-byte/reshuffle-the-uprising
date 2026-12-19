using PokerKing.Core;
using PokerKing.Services.Localization;
using PokerKing.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace PokerKing.LoginSceneNS.Views
{
    /// <summary>
    /// Binds and displays the login form.
    /// Expose user input to LoginController through events.
    /// Scene path Canvas/LoginPanel/LoginItems.
    ///
    /// Localization
    ///   Use LocalizedTextBinder for static button labels.
    ///   Refresh input placeholders when the language changes.
    /// </summary>
    public class LoginView : PanelBase
    {
        [Header("Bindings (auto-resolve if empty)")]
        [SerializeField] private TMP_InputField inputName;
        [SerializeField] private TMP_InputField inputPassword;
        [SerializeField] private Button logButton;
        [SerializeField] private Button toSignInButton;
        [SerializeField] private TMP_Text errorText;

        public string Account => inputName != null ? inputName.text : string.Empty;
        public string Password => inputPassword != null ? inputPassword.text : string.Empty;

        public event System.Action OnLoginClicked;
        public event System.Action OnGotoSignUpClicked;

        private void Awake()
        {
            if (inputName == null)       inputName = transform.Find<TMP_InputField>("LoginItems/InputName");
            if (inputPassword == null)   inputPassword = transform.Find<TMP_InputField>("LoginItems/InputPassPort");
            if (logButton == null)       logButton = transform.Find<Button>("LoginItems/LogButton");
            if (toSignInButton == null)  toSignInButton = transform.Find<Button>("LoginItems/ToSigninButton");

            logButton.SafeBind(() => OnLoginClicked?.Invoke());
            toSignInButton.SafeBind(() => OnGotoSignUpClicked?.Invoke());
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            RefreshLocalization();
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        public void SetInteractable(bool interactable)
        {
            if (logButton != null) logButton.interactable = interactable;
            if (toSignInButton != null) toSignInButton.interactable = interactable;
            if (inputName != null) inputName.interactable = interactable;
            if (inputPassword != null) inputPassword.interactable = interactable;
        }

        public void ShowError(string msg)
        {
            if (errorText == null) { Debug.LogWarning(msg); return; }
            errorText.text = msg;
            errorText.gameObject.SetActive(!string.IsNullOrEmpty(msg));
        }

        public void ClearInputs()
        {
            if (inputName != null) inputName.text = string.Empty;
            if (inputPassword != null) inputPassword.text = string.Empty;
        }

        // Internal helpers

        private void OnLocaleChanged(UnityEngine.Localization.Locale _) => RefreshLocalization();

        private void RefreshLocalization()
        {
            var loc = ServiceLocator.Get<ILocalizationService>();
            if (loc == null) return;

            SetPlaceholder(inputName, loc.Get(LocalizationKeys.Tables.Login, LocalizationKeys.Login.InputName));
            SetPlaceholder(inputPassword, loc.Get(LocalizationKeys.Tables.Login, LocalizationKeys.Login.InputPassport));
        }

        private static void SetPlaceholder(TMP_InputField field, string text)
        {
            if (field == null) return;
            var placeholder = field.placeholder as TMP_Text;
            if (placeholder != null) placeholder.text = text;
        }
    }
}
