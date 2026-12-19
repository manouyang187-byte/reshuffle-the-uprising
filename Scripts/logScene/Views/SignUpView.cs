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
    /// Registration view under Canvas/SinginPanel/SinginItems.
    /// Use LocalizedTextBinder for buttons and refresh placeholders here as in LoginView.
    /// </summary>
    public class SignUpView : PanelBase
    {
        [SerializeField] private TMP_InputField inputEmail;
        [SerializeField] private TMP_InputField inputName;
        [SerializeField] private TMP_InputField inputPassword;
        [SerializeField] private TMP_InputField inputPasswordRepeat;
        [SerializeField] private Button submitButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text errorText;

        public string Email => inputEmail != null ? inputEmail.text : string.Empty;
        public string UserName => inputName != null ? inputName.text : string.Empty;
        public string Password => inputPassword != null ? inputPassword.text : string.Empty;
        public string PasswordRepeat => inputPasswordRepeat != null ? inputPasswordRepeat.text : string.Empty;

        public event System.Action OnSubmitClicked;
        public event System.Action OnBackClicked;

        private void Awake()
        {
            if (inputEmail == null)         inputEmail = transform.Find<TMP_InputField>("SinginItems/SetEmail");
            if (inputName == null)          inputName = transform.Find<TMP_InputField>("SinginItems/SetName");
            if (inputPassword == null)      inputPassword = transform.Find<TMP_InputField>("SinginItems/SetPassPort");
            if (inputPasswordRepeat == null)inputPasswordRepeat = transform.Find<TMP_InputField>("SinginItems/RepeatPassPort");

            if (submitButton == null) submitButton = transform.Find<Button>("SinginItems/Btns/SubmitButton");
            if (backButton == null)   backButton = transform.Find<Button>("SinginItems/Btns/BackButton");

            submitButton.SafeBind(() => OnSubmitClicked?.Invoke());
            backButton.SafeBind(() => OnBackClicked?.Invoke());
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

        public void SetInteractable(bool v)
        {
            if (submitButton != null) submitButton.interactable = v;
            if (backButton != null) backButton.interactable = v;
        }

        public void ShowError(string msg)
        {
            if (errorText == null) { Debug.LogWarning(msg); return; }
            errorText.text = msg;
            errorText.gameObject.SetActive(!string.IsNullOrEmpty(msg));
        }

        // Internal helpers

        private void OnLocaleChanged(UnityEngine.Localization.Locale _) => RefreshLocalization();

        private void RefreshLocalization()
        {
            var loc = ServiceLocator.Get<ILocalizationService>();
            if (loc == null) return;
            SetPlaceholder(inputEmail, loc.Get(LocalizationKeys.Tables.Login, LocalizationKeys.Login.InputEmail));
            SetPlaceholder(inputName, loc.Get(LocalizationKeys.Tables.Login, LocalizationKeys.Login.InputName));
            SetPlaceholder(inputPassword, loc.Get(LocalizationKeys.Tables.Login, LocalizationKeys.Login.InputPassport));
            SetPlaceholder(inputPasswordRepeat, loc.Get(LocalizationKeys.Tables.Login, LocalizationKeys.Login.ConfirmPassport));
        }

        private static void SetPlaceholder(TMP_InputField field, string text)
        {
            if (field == null) return;
            var placeholder = field.placeholder as TMP_Text;
            if (placeholder != null) placeholder.text = text;
        }
    }
}
