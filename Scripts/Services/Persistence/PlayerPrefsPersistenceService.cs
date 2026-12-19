using UnityEngine;

namespace PokerKing.Services.Persistence
{
    /// <summary>
    /// PlayerPrefs implementation of local persistence.
    /// Register a different implementation to change the storage format.
    /// </summary>
    public class PlayerPrefsPersistenceService : IPersistenceService
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);

        public string GetString(string key, string defaultValue = null)
            => PlayerPrefs.GetString(key, defaultValue ?? string.Empty);

        public int GetInt(string key, int defaultValue = 0)
            => PlayerPrefs.GetInt(key, defaultValue);

        public bool GetBool(string key, bool defaultValue = false)
            => PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;

        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value ?? string.Empty);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public void SetBool(string key, bool value) => PlayerPrefs.SetInt(key, value ? 1 : 0);

        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void Save() => PlayerPrefs.Save();
    }
}
