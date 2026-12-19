using PokerKing.Core;
using PokerKing.Services.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace PokerKing.UI
{
    /// <summary>
    /// Bind a TMP_Text component to table and entry names in the Inspector.
    /// Resolve the text without a separate LocalizedString asset reference.
    ///
    /// Setup
    ///   Attach the binder to a TMP_Text object.
    ///   Supply a table such as LoginTable and an entry such as Text_login_LoginBtn.
    ///   Refresh on entry to Play mode and on language changes.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public class LocalizedTextBinder : MonoBehaviour
    {
        [SerializeField] private string table = LocalizationKeys.Tables.Login;
        [SerializeField] private string entry;

        private TMP_Text _text;

        public string Table
        {
            get => table;
            set { table = value; Refresh(); }
        }

        public string Entry
        {
            get => entry;
            set { entry = value; Refresh(); }
        }

        public void SetKey(string tableName, string entryKey)
        {
            table = tableName;
            entry = entryKey;
            Refresh();
        }

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(Locale locale) => Refresh();

        public void Refresh()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            if (_text == null || string.IsNullOrEmpty(table) || string.IsNullOrEmpty(entry)) return;

            var loc = ServiceLocator.Get<ILocalizationService>();
            _text.text = loc != null ? loc.Get(table, entry) : entry;
        }
    }
}
