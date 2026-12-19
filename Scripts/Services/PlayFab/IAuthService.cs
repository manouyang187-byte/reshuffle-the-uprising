using System;

namespace PokerKing.Services.PlayFab
{
    /// <summary>
    /// Registration, sign-in and automatic login operations.
    /// Controllers use this interface independently of PlayFab details.
    /// </summary>
    public interface IAuthService
    {
        bool IsLoggedIn { get; }
        string CurrentPlayFabId { get; }

        /// <summary>Whether a saved custom ID is available for automatic sign-in.</summary>
        bool HasPersistedCredential { get; }

        /// <summary>Sign in silently with a stored ID or report missing credentials.</summary>
        void TryAutoLogin(Action<AuthResult> callback);

        /// <summary>Sign in by email and optionally remember a custom ID.</summary>
        void LoginWithEmail(EmailLoginRequest request, Action<AuthResult> callback);

        /// <summary>Register by email. The caller must start a separate login after success.</summary>
        void Register(RegisterRequest request, Action<AuthResult> callback);

        /// <summary>Sign out and clear the saved custom ID.</summary>
        void Logout();
    }
}
