using System;
using System.Collections.Generic;
using PlayFab;
using PlayFab.ClientModels;
using PokerKing.Core;
using PokerKing.Models;

namespace PokerKing.Services.PlayFab
{
    /// <summary>
    /// PlayFab player data adapter.
    /// Configure virtual currency CH in the PlayFab title before using chips.
    /// </summary>
    public class PlayFabPlayerDataService : IPlayerDataService
    {
        private const string ChipsCurrencyCode = "CH";

        public PlayerModel Current { get; private set; }

        public void FetchProfile(string playFabId, Action<PlayerModel> onSuccess, Action<string> onError)
        {
            PlayFabClientAPI.GetPlayerCombinedInfo(new GetPlayerCombinedInfoRequest
            {
                PlayFabId = playFabId,
                InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                {
                    GetPlayerProfile = true,
                    GetUserAccountInfo = true,
                    GetUserData = true,
                    GetUserVirtualCurrency = true
                }
            },
            result =>
            {
                var payload = result.InfoResultPayload;
                var model = new PlayerModel
                {
                    PlayFabId   = playFabId,
                    DisplayName = payload?.PlayerProfile?.DisplayName
                                  ?? payload?.AccountInfo?.TitleInfo?.DisplayName
                                  ?? "Player",
                    Email = payload?.AccountInfo?.PrivateInfo?.Email,
                    Chips = payload != null && payload.UserVirtualCurrency != null
                            && payload.UserVirtualCurrency.TryGetValue(ChipsCurrencyCode, out var c) ? c : 0
                };

                if (payload?.UserData != null)
                {
                    if (payload.UserData.TryGetValue(Constants.PlayFabKeyLevel, out var lv) && int.TryParse(lv.Value, out var lvi))
                        model.Level = lvi;
                    if (payload.UserData.TryGetValue(Constants.PlayFabKeyExp, out var ex) && int.TryParse(ex.Value, out var exi))
                        model.Exp = exi;
                    if (payload.UserData.TryGetValue(Constants.PlayFabKeyAvatarId, out var av))
                        model.AvatarId = av.Value;
                }

                Current = model;
                onSuccess?.Invoke(model);
            },
            err => onError?.Invoke(err.GenerateErrorReport()));
        }

        public void UpdateUserData(Dictionary<string, string> data, Action onSuccess, Action<string> onError)
        {
            if (data == null || data.Count == 0)
            {
                onSuccess?.Invoke();
                return;
            }
            PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest { Data = data },
                _ => onSuccess?.Invoke(),
                err => onError?.Invoke(err.GenerateErrorReport()));
        }

        public void ModifyChips(int delta, Action<int> onNewChips, Action<string> onError)
        {
            if (delta == 0)
            {
                onNewChips?.Invoke(Current?.Chips ?? 0);
                return;
            }

            // A trusted backend should verify balance changes.
            // The prototype calls the client currency APIs directly.
            if (delta > 0)
            {
                PlayFabClientAPI.AddUserVirtualCurrency(new AddUserVirtualCurrencyRequest
                {
                    VirtualCurrency = ChipsCurrencyCode,
                    Amount = delta
                },
                r => { if (Current != null) Current.Chips = r.Balance; onNewChips?.Invoke(r.Balance); },
                err => onError?.Invoke(err.GenerateErrorReport()));
            }
            else
            {
                PlayFabClientAPI.SubtractUserVirtualCurrency(new SubtractUserVirtualCurrencyRequest
                {
                    VirtualCurrency = ChipsCurrencyCode,
                    Amount = -delta
                },
                r => { if (Current != null) Current.Chips = r.Balance; onNewChips?.Invoke(r.Balance); },
                err => onError?.Invoke(err.GenerateErrorReport()));
            }
        }

        public void ClearCachedProfile()
        {
            Current = null;
        }
    }
}
