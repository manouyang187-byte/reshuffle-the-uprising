using PokerKing.Core;
using PokerKing.LoginSceneNS.Events;
using PokerKing.LoginSceneNS.Views;
using PokerKing.Services.PlayFab;
using UnityEngine;

namespace PokerKing.LoginSceneNS.Controllers
{
    /// <summary>
    /// Coordinates the login scene from the Playfablog object.
    /// Responsibilities
    ///   Try automatic login at startup and continue to the lobby on success.
    ///   Display the login form if no credential is available.
    ///   Handle sign-in and registration requests.
    ///   Switch between LoginView and SignUpView.
    /// Resolve service interfaces so backend implementations can be replaced.
    /// </summary>
    public class LoginController : MonoBehaviour
    {
        [Header("Views")]
        [SerializeField] private LoginView loginView;
        [SerializeField] private SignUpView signUpView;
        [SerializeField] private LanguageSwitchView languageSwitchView;

        private IAuthService _auth;
        private IPlayerDataService _playerData;
        private bool _busy;

        private void Awake()
        {
            // Find views when Inspector references are missing.
            if (loginView == null) loginView = FindObjectOfType<LoginView>(true);
            if (signUpView == null) signUpView = FindObjectOfType<SignUpView>(true);
            if (languageSwitchView == null) languageSwitchView = FindObjectOfType<LanguageSwitchView>(true);
        }

        private void Start()
        {
            _auth = ServiceLocator.Get<IAuthService>();
            _playerData = ServiceLocator.Get<IPlayerDataService>();

            BindViewEvents();

            // Try the stored login first.
            TryAutoLogin();
        }

        private void OnDestroy() => UnbindViewEvents();

        // ============== Auto Login ==============

        private void TryAutoLogin()
        {
            if (_auth == null || !_auth.HasPersistedCredential)
            {
                // Prompt for credentials when none are stored.
                ShowLoginPanel();
                return;
            }

            SetBusy(true);
            _auth.TryAutoLogin(result =>
            {
                if (result.Success)
                {
                    OnLoginSuccess(result);
                }
                else
                {
                    Debug.LogWarning($"[LoginController] 自动登录失败：{result.ErrorMessage}");
                    SetBusy(false);
                    ShowLoginPanel();
                }
            });
        }

        // ============== UI Event Handlers ==============

        private void BindViewEvents()
        {
            if (loginView != null)
            {
                loginView.OnLoginClicked += HandleLoginClicked;
                loginView.OnGotoSignUpClicked += HandleGotoSignUpClicked;
            }
            if (signUpView != null)
            {
                signUpView.OnSubmitClicked += HandleSignUpSubmit;
                signUpView.OnBackClicked += ShowLoginPanel;
            }
            if (languageSwitchView != null)
            {
                languageSwitchView.OnEnClicked += HandleSwitchToEnglish;
                languageSwitchView.OnCnClicked += HandleSwitchToChinese;
            }
        }

        private void UnbindViewEvents()
        {
            if (loginView != null)
            {
                loginView.OnLoginClicked -= HandleLoginClicked;
                loginView.OnGotoSignUpClicked -= HandleGotoSignUpClicked;
            }
            if (signUpView != null)
            {
                signUpView.OnSubmitClicked -= HandleSignUpSubmit;
                signUpView.OnBackClicked -= ShowLoginPanel;
            }
            if (languageSwitchView != null)
            {
                languageSwitchView.OnEnClicked -= HandleSwitchToEnglish;
                languageSwitchView.OnCnClicked -= HandleSwitchToChinese;
            }
        }

        private void HandleLoginClicked()
        {
            if (_busy || loginView == null) return;
            var account = loginView.Account;
            var password = loginView.Password;
            if (string.IsNullOrEmpty(account) || string.IsNullOrEmpty(password))
            {
                loginView.ShowError("请输入账号和密码 / Enter account and password");
                return;
            }

            SetBusy(true);
            loginView.ShowError(string.Empty);

            _auth.LoginWithEmail(new EmailLoginRequest
            {
                Email = account,
                Password = password,
                RememberMe = true
            },
            result =>
            {
                if (result.Success) OnLoginSuccess(result);
                else
                {
                    SetBusy(false);
                    loginView.ShowError(result.ErrorMessage);
                    EventBus.Publish(new LoginFailedEvent { Reason = result.ErrorMessage });
                }
            });
        }

        private void HandleGotoSignUpClicked() => ShowSignUpPanel();

        private void HandleSignUpSubmit()
        {
            if (_busy || signUpView == null) return;
            var email = signUpView.Email;
            var name = signUpView.UserName;
            var pw = signUpView.Password;
            var pw2 = signUpView.PasswordRepeat;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(name)
                || string.IsNullOrEmpty(pw) || string.IsNullOrEmpty(pw2))
            {
                signUpView.ShowError("请填写全部字段 / Fill in all fields");
                return;
            }
            if (pw != pw2)
            {
                signUpView.ShowError("两次密码不一致 / Passwords do not match");
                return;
            }

            SetBusy(true);
            signUpView.ShowError(string.Empty);

            _auth.Register(new RegisterRequest
            {
                Email = email,
                Username = name,
                Password = pw
            },
            result =>
            {
                SetBusy(false);
                EventBus.Publish(new RegisterResultEvent
                {
                    Success = result.Success,
                    Message = result.ErrorMessage
                });
                if (result.Success)
                {
                    signUpView.ShowError("注册成功 / Registered, please log in");
                    ShowLoginPanel();
                }
                else
                {
                    signUpView.ShowError(result.ErrorMessage);
                }
            });
        }

        private void HandleSwitchToEnglish()
        {
            var loc = ServiceLocator.Get<Services.Localization.ILocalizationService>();
            loc?.SwitchToEnglish();
        }

        private void HandleSwitchToChinese()
        {
            var loc = ServiceLocator.Get<Services.Localization.ILocalizationService>();
            loc?.SwitchToChinese();
        }

        // ============== Flow ==============

        private void OnLoginSuccess(AuthResult result)
        {
            EventBus.Publish(new LoginSucceededEvent
            {
                PlayFabId = result.PlayFabId,
                DisplayName = result.DisplayName
            });

            // Request the profile before opening the lobby.
            _playerData.FetchProfile(result.PlayFabId,
                _ => GotoLobby(),
                err =>
                {
                    Debug.LogWarning($"[LoginController] FetchProfile 失败: {err}");
                    GotoLobby();
                });
        }

        private void GotoLobby()
        {
            SetBusy(false);
            GameManager.Instance.SceneLoader.LoadScene(Constants.SceneLobby);
        }

        // ============== UI States ==============

        private void ShowLoginPanel()
        {
            if (loginView != null) loginView.Show();
            if (signUpView != null) signUpView.Hide();
        }

        private void ShowSignUpPanel()
        {
            if (loginView != null) loginView.Hide();
            if (signUpView != null) signUpView.Show();
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            loginView?.SetInteractable(!busy);
            signUpView?.SetInteractable(!busy);
        }
    }
}
