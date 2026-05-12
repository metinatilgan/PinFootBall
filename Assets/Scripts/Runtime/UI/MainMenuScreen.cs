using System.Collections;
using PinFootball.Core;
using PinFootball.Runtime.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace PinFootball.UI
{
    public class MainMenuScreen : MonoBehaviour
    {
        private const string DeleteLabelDefault = "Delete Account";
        private const string DeleteLabelConfirm = "Tap to Confirm";
        private const float DeleteConfirmWindowSeconds = 4f;

        private static readonly string[] Formations =
        {
            "4-4-2",
            "4-3-3",
            "3-5-2",
            "4-2-3-1",
            "5-3-2",
            "3-4-3"
        };

        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text authStatusLabel;
        [SerializeField] private Button signInButton;
        [SerializeField] private Text formationLabel;
        [SerializeField] private Button nextFormationButton;
        [SerializeField] private Button singlePlayerButton;
        [SerializeField] private Button sameDeviceButton;
        [SerializeField] private Button networkButton;
        [SerializeField] private Button signOutButton;
        [SerializeField] private Button deleteAccountButton;
        [SerializeField] private Button linkAppleButton;
        [SerializeField] private Button storeButton;

        private int _formationIndex;
        private GameManager _gameManager;
        private AuthManager _authManager;
        private Coroutine _deleteConfirmRoutine;
        private bool _deletePending;
        private bool _deleteInFlight;
        private bool _linkInFlight;
        private string _lastLinkError = string.Empty;

        private void Start()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager != null)
                _gameManager.OnStateChanged += HandleStateChanged;

            _authManager = AuthManager.Instance;
            if (_authManager != null)
                _authManager.OnAuthChanged += HandleAuthChanged;

            WireButtons();
            UpdateFormationLabel();
            UpdateAuthStatus();
            RefreshVisibility();
        }

        private void OnDestroy()
        {
            if (_gameManager != null)
                _gameManager.OnStateChanged -= HandleStateChanged;
            if (_authManager != null)
                _authManager.OnAuthChanged -= HandleAuthChanged;

            UnwireButtons();
        }

        public void Configure(
            GameObject rootPanel,
            Text title,
            Text authStatus,
            Button signIn,
            Text formation,
            Button nextFormation,
            Button singlePlayer,
            Button sameDevice,
            Button network,
            Button signOut,
            Button deleteAccount,
            Button linkApple,
            Button store)
        {
            panel = rootPanel;
            titleLabel = title;
            authStatusLabel = authStatus;
            signInButton = signIn;
            formationLabel = formation;
            nextFormationButton = nextFormation;
            singlePlayerButton = singlePlayer;
            sameDeviceButton = sameDevice;
            networkButton = network;
            signOutButton = signOut;
            deleteAccountButton = deleteAccount;
            linkAppleButton = linkApple;
            storeButton = store;
            _authManager = AuthManager.Instance;
            WireButtons();
            UpdateFormationLabel();
            UpdateAuthStatus();
            RefreshVisibility();
        }

        private void WireButtons()
        {
            UnwireButtons();

            if (nextFormationButton != null) nextFormationButton.onClick.AddListener(NextFormation);
            if (signInButton != null) signInButton.onClick.AddListener(SignIn);
            if (singlePlayerButton != null) singlePlayerButton.onClick.AddListener(StartSinglePlayer);
            if (sameDeviceButton != null) sameDeviceButton.onClick.AddListener(StartSameDevice);
            if (signOutButton != null) signOutButton.onClick.AddListener(SignOut);
            if (deleteAccountButton != null) deleteAccountButton.onClick.AddListener(DeleteAccount);
            if (linkAppleButton != null) linkAppleButton.onClick.AddListener(LinkApple);
            if (storeButton != null) storeButton.onClick.AddListener(OpenStore);
            if (networkButton != null)
            {
                networkButton.interactable = false;
                var colors = networkButton.colors;
                colors.disabledColor = new Color(0.32f, 0.32f, 0.32f, 0.72f);
                networkButton.colors = colors;
            }
        }

        private void UnwireButtons()
        {
            if (nextFormationButton != null) nextFormationButton.onClick.RemoveListener(NextFormation);
            if (signInButton != null) signInButton.onClick.RemoveListener(SignIn);
            if (singlePlayerButton != null) singlePlayerButton.onClick.RemoveListener(StartSinglePlayer);
            if (sameDeviceButton != null) sameDeviceButton.onClick.RemoveListener(StartSameDevice);
            if (signOutButton != null) signOutButton.onClick.RemoveListener(SignOut);
            if (deleteAccountButton != null) deleteAccountButton.onClick.RemoveListener(DeleteAccount);
            if (linkAppleButton != null) linkAppleButton.onClick.RemoveListener(LinkApple);
            if (storeButton != null) storeButton.onClick.RemoveListener(OpenStore);
        }

        private void NextFormation()
        {
            _formationIndex = (_formationIndex + 1) % Formations.Length;
            UpdateFormationLabel();
        }

        private void SignIn()
        {
            _authManager = AuthManager.Instance ?? _authManager;
            if (_authManager != null)
                _ = _authManager.SignInAnonymouslyAsync();
        }

        private void SignOut()
        {
            CancelPendingDelete();
            _authManager = AuthManager.Instance ?? _authManager;
            _authManager?.SignOut();
        }

        private void DeleteAccount()
        {
            _authManager = AuthManager.Instance ?? _authManager;
            if (_authManager == null || _deleteInFlight)
                return;

            if (!_deletePending)
            {
                _deletePending = true;
                SetButtonLabel(deleteAccountButton, DeleteLabelConfirm);
                if (_deleteConfirmRoutine != null) StopCoroutine(_deleteConfirmRoutine);
                _deleteConfirmRoutine = StartCoroutine(ResetDeleteConfirmAfterDelay());
                return;
            }

            CancelPendingDelete();
            _ = RunDeleteAccountAsync();
        }

        private void OpenStore()
        {
            StoreScreen store = PinFootball.Core.GameBootstrap.StoreScreenInstance;
            if (store != null)
                store.Open();
        }

        private void LinkApple()
        {
            _authManager = AuthManager.Instance ?? _authManager;
            if (_authManager == null || _linkInFlight || _deleteInFlight)
                return;

            CancelPendingDelete();
            _ = RunLinkAppleAsync();
        }

        private async System.Threading.Tasks.Task RunLinkAppleAsync()
        {
            _linkInFlight = true;
            _lastLinkError = string.Empty;
            UpdateAuthStatus();
            try
            {
                LinkResult result = await _authManager.LinkWithAppleNativeAsync();
                if (!result.Success)
                    _lastLinkError = string.IsNullOrEmpty(result.Error) ? "Apple link failed." : result.Error;
            }
            catch (System.Exception ex)
            {
                _lastLinkError = ex.GetBaseException().Message;
            }
            finally
            {
                _linkInFlight = false;
                UpdateAuthStatus();
            }
        }

        private async System.Threading.Tasks.Task RunDeleteAccountAsync()
        {
            _deleteInFlight = true;
            UpdateAuthStatus();
            try
            {
                await _authManager.DeleteAccountAsync();
            }
            finally
            {
                _deleteInFlight = false;
                UpdateAuthStatus();
            }
        }

        private IEnumerator ResetDeleteConfirmAfterDelay()
        {
            yield return new WaitForSecondsRealtime(DeleteConfirmWindowSeconds);
            CancelPendingDelete();
        }

        private void CancelPendingDelete()
        {
            if (_deleteConfirmRoutine != null)
            {
                StopCoroutine(_deleteConfirmRoutine);
                _deleteConfirmRoutine = null;
            }
            if (_deletePending)
            {
                _deletePending = false;
                SetButtonLabel(deleteAccountButton, DeleteLabelDefault);
            }
        }

        private void StartSinglePlayer()
        {
            (GameManager.Instance ?? _gameManager)?.StartMatch(GameMode.SinglePlayer, Formations[_formationIndex]);
        }

        private void StartSameDevice()
        {
            (GameManager.Instance ?? _gameManager)?.StartMatch(GameMode.SameDeviceMultiplayer, Formations[_formationIndex]);
        }

        private void HandleStateChanged(GameState state)
        {
            RefreshVisibility();
            if (titleLabel == null) return;

            titleLabel.text = state == GameState.GameOver ? "Match Finished" : "Pin Football";
        }

        private void HandleAuthChanged(AuthState state, AuthUser user)
        {
            if (state != AuthState.SignedIn)
                CancelPendingDelete();
            if (state == AuthState.SignedIn && !user.IsAnonymous)
                _lastLinkError = string.Empty;
            UpdateAuthStatus();
        }

        private void RefreshVisibility()
        {
            GameState state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.MainMenu;
            SetVisible(state == GameState.MainMenu || state == GameState.GameOver);
        }

        private void UpdateFormationLabel()
        {
            if (formationLabel != null)
                formationLabel.text = $"Formation: {Formations[_formationIndex]}";
        }

        private void UpdateAuthStatus()
        {
            _authManager = AuthManager.Instance ?? _authManager;

            bool signedIn = _authManager != null && _authManager.IsSignedIn;
            bool isAnonymous = signedIn && _authManager.CurrentUser.IsAnonymous;
            bool busy = _deleteInFlight || _linkInFlight;

            SetInteractable(signOutButton, signedIn && !busy);
            SetInteractable(deleteAccountButton, signedIn && !busy);
            SetInteractable(linkAppleButton, signedIn && isAnonymous && _authManager.IsFirebaseBacked && !busy);

            if (authStatusLabel == null)
                return;

            if (_authManager == null)
            {
                authStatusLabel.text = "Guest";
                SetButtonLabel(signInButton, "Sign In");
                return;
            }

            if (_linkInFlight)
            {
                authStatusLabel.text = "Linking with Apple...";
                SetButtonLabel(signInButton, "Wait");
                return;
            }

            if (_deleteInFlight)
            {
                authStatusLabel.text = "Deleting account...";
                SetButtonLabel(signInButton, "Wait");
                return;
            }

            if (!string.IsNullOrEmpty(_lastLinkError))
            {
                authStatusLabel.text = $"Apple link failed: {_lastLinkError}";
                SetButtonLabel(signInButton, _authManager.State == AuthState.SignedIn ? "Refresh" : "Sign In");
                return;
            }

            switch (_authManager.State)
            {
                case AuthState.SigningIn:
                    authStatusLabel.text = "Signing in...";
                    SetButtonLabel(signInButton, "Wait");
                    break;
                case AuthState.SignedIn:
                    if (!_authManager.IsFirebaseBacked)
                        authStatusLabel.text = "Guest profile ready";
                    else if (isAnonymous)
                        authStatusLabel.text = "Signed in with Firebase (anonymous)";
                    else
                        authStatusLabel.text = $"Linked: {_authManager.CurrentUser.DisplayName}";
                    SetButtonLabel(signInButton, "Refresh");
                    break;
                case AuthState.Failed:
                    authStatusLabel.text = "Sign-in unavailable";
                    SetButtonLabel(signInButton, "Retry");
                    break;
                default:
                    authStatusLabel.text = "Guest";
                    SetButtonLabel(signInButton, "Sign In");
                    break;
            }
        }

        private static void SetButtonLabel(Button button, string label)
        {
            if (button == null) return;
            Text text = button.GetComponentInChildren<Text>();
            if (text != null) text.text = label;
        }

        private static void SetInteractable(Button button, bool interactable)
        {
            if (button == null) return;
            button.interactable = interactable;
            var colors = button.colors;
            colors.disabledColor = new Color(0.32f, 0.32f, 0.32f, 0.72f);
            button.colors = colors;
        }

        private void SetVisible(bool visible)
        {
            if (panel != null) panel.SetActive(visible);
        }
    }
}
