namespace PokerKing.Services.Persistence
{
    /// <summary>
    /// Local storage abstraction for preferences or file-backed saves.
    /// Store the custom ID and remember-login flag for automatic login.
    /// </summary>
    public interface IPersistenceService
    {
        bool HasKey(string key);
        string GetString(string key, string defaultValue = null);
        int    GetInt(string key, int defaultValue = 0);
        bool   GetBool(string key, bool defaultValue = false);

        void SetString(string key, string value);
        void SetInt(string key, int value);
        void SetBool(string key, bool value);

        void DeleteKey(string key);
        void Save();
    }
}
