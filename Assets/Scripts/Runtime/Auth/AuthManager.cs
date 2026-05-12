using System;
using System.Threading.Tasks;
using UnityEngine;

namespace PinFootball.Runtime.Auth
{
    public class AuthManager : MonoBehaviour
    {
        public static AuthManager Instance { get; private set; }

        [SerializeField] private bool autoSignIn = true;
        [SerializeField] private bool useLocalFallback = true;

        private IAuthProvider _provider;
        private Task<AuthUser> _signInTask;

        public AuthState State { get; private set; } = AuthState.SignedOut;
        public AuthUser CurrentUser { get; private set; }
        public string LastError { get; private set; } = string.Empty;
        public string ProviderName => _provider?.ProviderName ?? "None";
        public bool IsFirebaseBacked => string.Equals(ProviderName, "Firebase", StringComparison.Ordinal);
        public bool IsSignedIn => State == AuthState.SignedIn && !string.IsNullOrEmpty(CurrentUser.UserId);

        public event Action<AuthState, AuthUser> OnAuthChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SetProvider(new FirebaseAuthProvider());
        }

        private void Start()
        {
            if (autoSignIn)
                _ = SignInAnonymouslyAsync();
        }

        private void OnDestroy()
        {
            ClearProvider();
            if (Instance == this)
                Instance = null;
        }

        public Task<AuthUser> SignInAnonymouslyAsync()
        {
            if (IsSignedIn)
                return Task.FromResult(CurrentUser);
            if (State == AuthState.SigningIn && _signInTask != null)
                return _signInTask;

            _signInTask = SignInAnonymouslyInternalAsync();
            return _signInTask;
        }

        private async Task<AuthUser> SignInAnonymouslyInternalAsync()
        {
            try
            {
                SetState(AuthState.SigningIn, CurrentUser, string.Empty);

                AuthResult result = await TrySignInAsync(_provider);

                if (result.Success && !string.IsNullOrEmpty(result.User.UserId))
                {
                    SetState(AuthState.SignedIn, result.User, string.Empty);
                    return CurrentUser;
                }

                if (_provider is FirebaseAuthProvider && useLocalFallback)
                {
                    string firebaseError = string.IsNullOrEmpty(result.Error) ? "Firebase unavailable." : result.Error;
                    SwitchToLocalFallback();
                    AuthResult fallback = await TrySignInAsync(_provider);
                    SetState(fallback.Success ? AuthState.SignedIn : AuthState.Failed, fallback.User, firebaseError);
                }
                else
                {
                    SetState(AuthState.Failed, default, result.Error);
                }

                return CurrentUser;
            }
            finally
            {
                _signInTask = null;
            }
        }

        public async Task<AuthUser> SignInWithCustomTokenAsync(string customToken)
        {
            if (string.IsNullOrEmpty(customToken))
            {
                SetState(AuthState.Failed, default, "Custom token is empty.");
                return CurrentUser;
            }

            SetState(AuthState.SigningIn, CurrentUser, string.Empty);
            AuthResult result;
            try
            {
                result = await _provider.SignInWithCustomTokenAsync(customToken);
            }
            catch (Exception ex)
            {
                result = AuthResult.Failed(ex.GetBaseException().Message);
            }

            if (result.Success && !string.IsNullOrEmpty(result.User.UserId))
                SetState(AuthState.SignedIn, result.User, string.Empty);
            else
                SetState(AuthState.Failed, default, result.Error);

            return CurrentUser;
        }

        public Task<LinkResult> LinkWithAppleAsync(string idToken, string rawNonce)
        {
            return LinkAsync(p => p.LinkWithAppleAsync(idToken, rawNonce), LinkProvider.Apple);
        }

        public async Task<LinkResult> LinkWithAppleNativeAsync()
        {
            if (!IsSignedIn)
                return LinkResult.Failed(LinkProvider.Apple, "Sign in before linking an Apple account.");

            AppleSignInBridge.AppleCredential credential;
            try
            {
                credential = await AppleSignInBridge.RequestAsync();
            }
            catch (Exception ex)
            {
                return LinkResult.Failed(LinkProvider.Apple, ex.GetBaseException().Message);
            }

            return await LinkWithAppleAsync(credential.IdToken, credential.RawNonce);
        }

        public Task<LinkResult> LinkWithGameCenterAsync()
        {
            return LinkAsync(p => p.LinkWithGameCenterAsync(), LinkProvider.GameCenter);
        }

        private async Task<LinkResult> LinkAsync(Func<IAuthProvider, Task<LinkResult>> request, LinkProvider provider)
        {
            if (_provider == null)
                return LinkResult.Failed(provider, "No auth provider available.");

            if (!IsSignedIn)
                return LinkResult.Failed(provider, "Sign in before linking an account.");

            LinkResult result;
            try
            {
                result = await request(_provider);
            }
            catch (Exception ex)
            {
                result = LinkResult.Failed(provider, ex.GetBaseException().Message);
            }

            if (result.Success && !string.IsNullOrEmpty(result.User.UserId))
            {
                SetState(AuthState.SignedIn, result.User, string.Empty);
            }
            else
            {
                LastError = result.Error ?? string.Empty;
                OnAuthChanged?.Invoke(State, CurrentUser);
            }

            return result;
        }

        public async Task<bool> DeleteAccountAsync()
        {
            if (_provider == null)
                return false;

            AuthResult result;
            try
            {
                result = await _provider.DeleteAccountAsync();
            }
            catch (Exception ex)
            {
                result = AuthResult.Failed(ex.GetBaseException().Message);
            }

            if (result.Success)
            {
                SetState(AuthState.SignedOut, default, string.Empty);
                return true;
            }

            LastError = result.Error ?? string.Empty;
            OnAuthChanged?.Invoke(State, CurrentUser);
            return false;
        }

        public void SignOut()
        {
            _signInTask = null;
            _provider?.SignOut();
            SetState(AuthState.SignedOut, default, string.Empty);
        }

        private void SwitchToLocalFallback()
        {
            ClearProvider();
            SetProvider(new LocalGuestAuthProvider());
        }

        private void SetProvider(IAuthProvider provider)
        {
            _provider = provider;
            if (_provider != null)
                _provider.ExternalStateChanged += HandleExternalStateChanged;
        }

        private void ClearProvider()
        {
            if (_provider == null) return;
            _provider.ExternalStateChanged -= HandleExternalStateChanged;
            (_provider as IDisposable)?.Dispose();
            _provider = null;
        }

        private void HandleExternalStateChanged(AuthUser? user)
        {
            if (user.HasValue && !string.IsNullOrEmpty(user.Value.UserId))
            {
                if (State != AuthState.SignedIn || !string.Equals(CurrentUser.UserId, user.Value.UserId, StringComparison.Ordinal))
                    SetState(AuthState.SignedIn, user.Value, string.Empty);
            }
            else if (State == AuthState.SignedIn)
            {
                SetState(AuthState.SignedOut, default, string.Empty);
            }
        }

        private static async Task<AuthResult> TrySignInAsync(IAuthProvider provider)
        {
            try
            {
                return await provider.SignInAnonymouslyAsync();
            }
            catch (Exception ex)
            {
                return AuthResult.Failed(ex.GetBaseException().Message);
            }
        }

        private void SetState(AuthState state, AuthUser user, string error)
        {
            State = state;
            CurrentUser = user;
            LastError = error ?? string.Empty;
            OnAuthChanged?.Invoke(State, CurrentUser);
        }
    }
}
