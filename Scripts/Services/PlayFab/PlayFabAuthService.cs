using System;
using PlayFab;
using PlayFab.ClientModels;
using PokerKing.Core;
using PokerKing.Services.Persistence;
using UnityEngine;

namespace PokerKing.Services.PlayFab
{
    /// <summary>
    /// PlayFab authentication adapter.
    /// Account flow
    ///   Register with RegisterPlayFabUser before signing in with LoginWithEmailAddress.
    ///   When remember-login is enabled, associate a local custom ID after email authentication.
    ///     Save the linked ID in PlayerPrefs for the next LoginWithCustomID request.
    ///   A successful automatic login lets the player continue without entering a password.
    /// </summary>
    public class PlayFabAuthService : IAuthService
    {
        public bool IsLoggedIn { get; private set; }
        public string CurrentPlayFabId { get; private set; }
        public string CurrentSessionTicket { get; private set; }

        private IPersistenceService Persistence => ServiceLocator.Get<IPersistenceService>();

        public bool HasPersistedCredential
            => Persistence != null
               && Persistence.GetBool(Constants.PrefsRememberLogin)
               && !string.IsNullOrEmpty(Persistence.GetString(Constants.PrefsCustomId));

        public void TryAutoLogin(Action<AuthResult> callback)
        {
            if (!HasPersistedCredential)
            {
                callback?.Invoke(AuthResult.Fail("NoPersistedCredential"));
                return;
            }

            var customId = Persistence.GetString(Constants.PrefsCustomId);
            var req = new LoginWithCustomIDRequest
            {
                CustomId = customId,
                CreateAccount = false,
                InfoRequestParameters = BuildInfoRequest()
            };

            PlayFabClientAPI.LoginWithCustomID(req,
                result => OnLoginSuccess(result, callback),
                err => callback?.Invoke(AuthResult.Fail(err.GenerateErrorReport())));
        }

        public void LoginWithEmail(EmailLoginRequest request, Action<AuthResult> callback)
        {
            if (request == null || string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            {
                callback?.Invoke(AuthResult.Fail("InvalidEmailOrPassword"));
                return;
            }

            var req = new LoginWithEmailAddressRequest
            {
                Email = request.Email,
                Password = request.Password,
                InfoRequestParameters = BuildInfoRequest()
            };

            PlayFabClientAPI.LoginWithEmailAddress(req,
                result =>
                {
                    OnLoginSuccess(result, ar =>
                    {
                        if (ar.Success && request.RememberMe)
                        {
                            // Link and save the custom ID after successful authentication.
                            EnsureCustomIdLinked();
                        }
                        callback?.Invoke(ar);
                    });
                },
                err => callback?.Invoke(AuthResult.Fail(err.GenerateErrorReport())));
        }

        public void Register(RegisterRequest request, Action<AuthResult> callback)
        {
            if (request == null
                || string.IsNullOrEmpty(request.Email)
                || string.IsNullOrEmpty(request.Username)
                || string.IsNullOrEmpty(request.Password))
            {
                callback?.Invoke(AuthResult.Fail("InvalidRegisterInput"));
                return;
            }

            var req = new RegisterPlayFabUserRequest
            {
                Email = request.Email,
                Username = request.Username,
                Password = request.Password,
                DisplayName = request.Username,
                RequireBothUsernameAndEmail = true
            };

            PlayFabClientAPI.RegisterPlayFabUser(req,
                result => callback?.Invoke(AuthResult.Ok(result.PlayFabId, result.SessionTicket, request.Username, true)),
                err => callback?.Invoke(AuthResult.Fail(err.GenerateErrorReport())));
        }

        public void Logout()
        {
            IsLoggedIn = false;
            CurrentPlayFabId = null;
            CurrentSessionTicket = null;
            PlayFabClientAPI.ForgetAllCredentials();

            if (Persistence != null)
            {
                Persistence.DeleteKey(Constants.PrefsCustomId);
                Persistence.SetBool(Constants.PrefsRememberLogin, false);
                Persistence.Save();
            }
        }

        // Internal helpers

        private void OnLoginSuccess(LoginResult result, Action<AuthResult> callback)
        {
            IsLoggedIn = true;
            CurrentPlayFabId = result.PlayFabId;
            CurrentSessionTicket = result.SessionTicket;

            var displayName = result.InfoResultPayload?.PlayerProfile?.DisplayName
                              ?? result.InfoResultPayload?.AccountInfo?.TitleInfo?.DisplayName
                              ?? "Player";

            callback?.Invoke(AuthResult.Ok(result.PlayFabId, result.SessionTicket, displayName, result.NewlyCreated));
        }

        /// <summary>
        /// Generate, link and save a custom ID when none exists locally.
        /// </summary>
        private void EnsureCustomIdLinked()
        {
            if (Persistence == null) return;

            var customId = Persistence.GetString(Constants.PrefsCustomId);
            if (string.IsNullOrEmpty(customId))
            {
                customId = Guid.NewGuid().ToString("N");
                PlayFabClientAPI.LinkCustomID(new LinkCustomIDRequest
                {
                    CustomId = customId,
                    ForceLink = false
                },
                _ =>
                {
                    Persistence.SetString(Constants.PrefsCustomId, customId);
                    Persistence.SetBool(Constants.PrefsRememberLogin, true);
                    Persistence.Save();
                },
                err => Debug.LogWarning($"[PlayFabAuth] LinkCustomID 失败: {err.GenerateErrorReport()}"));
            }
            else
            {
                Persistence.SetBool(Constants.PrefsRememberLogin, true);
                Persistence.Save();
            }
        }

        private static GetPlayerCombinedInfoRequestParams BuildInfoRequest()
        {
            return new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true,
                GetUserAccountInfo = true,
                GetUserData = true,
                GetUserVirtualCurrency = true
            };
        }
    }
}
