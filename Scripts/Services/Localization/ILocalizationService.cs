using System;

namespace PokerKing.Services.Localization
{
    /// <summary>
    /// English and Chinese localization interface for Unity Localization.
    /// Dispose removes subscriptions to static events at shutdown.
    /// </summary>
    public interface ILocalizationService : IDisposable
    {
        /// <summary>Current locale code, such as zh-CN or en-US.</summary>
        string CurrentLanguage { get; }

        /// <summary>Fires when the language changes.</summary>
        event Action<string> OnLanguageChanged;

        /// <summary>Select Chinese.</summary>
        void SwitchToChinese();

        /// <summary>Select English.</summary>
        void SwitchToEnglish();

        /// <summary>Look up a localized string synchronously for static text.</summary>
        string Get(string tableKey, string entryKey);
    }
}
