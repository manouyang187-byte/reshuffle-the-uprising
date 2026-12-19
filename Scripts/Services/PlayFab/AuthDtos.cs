using System;

namespace PokerKing.Services.PlayFab
{
    /// <summary>
    /// Shared result for successful and failed PlayFab sign-in attempts.
    /// </summary>
    public class AuthResult
    {
        public bool Success;
        public string PlayFabId;
        public string SessionTicket;
        public string DisplayName;
        public bool IsNewlyCreated;     // Whether this request created the account
        public string ErrorMessage;

        public static AuthResult Ok(string playFabId, string ticket, string displayName, bool isNew)
            => new AuthResult { Success = true, PlayFabId = playFabId, SessionTicket = ticket, DisplayName = displayName, IsNewlyCreated = isNew };

        public static AuthResult Fail(string err)
            => new AuthResult { Success = false, ErrorMessage = err };
    }

    /// <summary>Registration request.</summary>
    public class RegisterRequest
    {
        public string Email;
        public string Username;
        public string Password;
    }

    /// <summary>Email and password sign-in request.</summary>
    public class EmailLoginRequest
    {
        public string Email;
        public string Password;
        public bool RememberMe = true; // Remember sign-in by default.
    }
}
