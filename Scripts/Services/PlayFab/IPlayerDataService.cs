using System;
using PokerKing.Models;

namespace PokerKing.Services.PlayFab
{
    /// <summary>
    /// Read and write profile data and the PlayFab chip balance.
    /// </summary>
    public interface IPlayerDataService
    {
        /// <summary>Cached profile populated after login.</summary>
        PlayerModel Current { get; }

        /// <summary>Fetch user data and virtual currency balances.</summary>
        void FetchProfile(string playFabId, Action<PlayerModel> onSuccess, Action<string> onError);

        /// <summary>Write selected user data fields.</summary>
        void UpdateUserData(System.Collections.Generic.Dictionary<string, string> data, Action onSuccess, Action<string> onError);

        /// <summary>Credit a positive delta or debit a negative one. Report failures through onError.</summary>
        void ModifyChips(int delta, Action<int> onNewChips, Action<string> onError);

        /// <summary>Clear the cached profile on sign-out.</summary>
        void ClearCachedProfile();
    }
}
