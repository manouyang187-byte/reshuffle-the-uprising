using System;
using PokerKing.Core;
using PokerKing.Services.Persistence;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace PokerKing.Services.Localization
{
    /// <summary>
    /// Adapter for Unity Localization.
    /// Initialization and lifetime
    ///   Wait for the localization initialization operation.
    ///   Restore the last language saved in PlayerPrefs.
    ///   Set SelectedLocale to refresh localized components and bound labels.
    ///   Get performs a synchronous lookup. Platforms requiring asynchronous lookup need another path.
    ///   Dispose unregisters the static localization callbacks.
    ///
    /// Prefer saved settings, then system language, then English.
    /// </summary>
    public class LocalizationService : ILocalizationService
    {
        public const string CodeChinese = "zh";
        public const string CodeEnglish = "en";

        public string CurrentLanguage { get; private set; } = CodeEnglish;

        public event Action<string> OnLanguageChanged;

        private Action<AsyncOperationHandle<LocalizationSettings>> _initCompletedHandler;
        private bool _disposed;

        public LocalizationService()
        {
            // Retain the callback so Dispose can unsubscribe.
            _initCompletedHandler = _ => ApplyInitialLanguage();

            var op = LocalizationSettings.InitializationOperation;
            if (op.IsDone) ApplyInitialLanguage();
            else op.Completed += _initCompletedHandler;

            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            // Remove static subscriptions so the settings object can release this service.
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;

            try
            {
                var op = LocalizationSettings.InitializationOperation;
                if (op.IsValid() && _initCompletedHandler != null)
                {
                    op.Completed -= _initCompletedHandler;
                }
            }
            catch { /* The initialization handle may already be released. */ }

            _initCompletedHandler = null;
            OnLanguageChanged = null;
        }

        public void SwitchToChinese() => ApplyLanguage(CodeChinese, persist: true);
        public void SwitchToEnglish() => ApplyLanguage(CodeEnglish, persist: true);

        public string Get(string tableKey, string entryKey)
        {
            if (string.IsNullOrEmpty(tableKey) || string.IsNullOrEmpty(entryKey))
                return entryKey;
            try
            {
                return LocalizationSettings.StringDatabase.GetLocalizedString(tableKey, entryKey);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning($"[Localization] Get({tableKey},{entryKey}) failed: {e.Message}");
                return entryKey;
            }
        }

        // Internal helpers

        private void ApplyInitialLanguage()
        {
            if (_disposed) return;
            string preferred;
            var persistence = ServiceLocator.Get<IPersistenceService>();
            if (persistence != null && persistence.HasKey(Constants.PrefsLanguage))
            {
                preferred = persistence.GetString(Constants.PrefsLanguage);
            }
            else
            {
                preferred = UnityEngine.Application.systemLanguage == UnityEngine.SystemLanguage.ChineseSimplified
                            || UnityEngine.Application.systemLanguage == UnityEngine.SystemLanguage.Chinese
                            || UnityEngine.Application.systemLanguage == UnityEngine.SystemLanguage.ChineseTraditional
                            ? CodeChinese : CodeEnglish;
            }
            ApplyLanguage(preferred, persist: false);
        }

        private void ApplyLanguage(string twoLetterCode, bool persist)
        {
            if (_disposed) return;

            var locale = ResolveLocale(twoLetterCode);
            if (locale == null)
            {
                UnityEngine.Debug.LogWarning($"[Localization] 找不到匹配 {twoLetterCode} 的 Locale，请在 Localization Settings 中确认已添加。");
                return;
            }

            if (LocalizationSettings.SelectedLocale != locale)
            {
                LocalizationSettings.SelectedLocale = locale;
            }

            CurrentLanguage = locale.Identifier.Code;
            if (persist)
            {
                var p = ServiceLocator.Get<IPersistenceService>();
                if (p != null)
                {
                    p.SetString(Constants.PrefsLanguage, twoLetterCode);
                    p.Save();
                }
            }
            OnLanguageChanged?.Invoke(CurrentLanguage);
        }

        private static Locale ResolveLocale(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var list = LocalizationSettings.AvailableLocales?.Locales;
            if (list == null) return null;

            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i].Identifier.Code;
                if (string.Equals(c, code, StringComparison.OrdinalIgnoreCase)) return list[i];
            }
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i].Identifier.Code ?? string.Empty;
                if (c.StartsWith(code, StringComparison.OrdinalIgnoreCase)) return list[i];
            }
            return null;
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            if (_disposed || locale == null) return;
            CurrentLanguage = locale.Identifier.Code;
            OnLanguageChanged?.Invoke(CurrentLanguage);
        }
    }
}
