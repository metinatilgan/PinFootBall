using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using UnityEngine;

namespace PinFootball.Runtime.Auth
{
    public sealed class FirebaseAuthProvider : IAuthProvider, IDisposable
    {
        private const string AppleProviderId = "apple.com";

        private FirebaseAuth _auth;
        private bool _stateHooked;

        public string ProviderName => "Firebase";
        public bool IsAvailable { get; private set; }

        public event Action<AuthUser?> ExternalStateChanged;

        public async Task<AuthResult> SignInAnonymouslyAsync()
        {
            AuthResult init = await EnsureInitializedAsync();
            if (!init.Success)
                return init;

            try
            {
                Firebase.Auth.AuthResult firebaseResult = await _auth.SignInAnonymouslyAsync();
                FirebaseUser user = firebaseResult?.User ?? _auth.CurrentUser;
                if (user == null)
                    return AuthResult.Failed("Firebase sign-in returned no user.");

                return AuthResult.SignedIn(ToAuthUser(user));
            }
            catch (Exception ex)
            {
                return AuthResult.Failed(ex.GetBaseException().Message);
            }
        }

        public async Task<AuthResult> SignInWithCustomTokenAsync(string customToken)
        {
            if (string.IsNullOrEmpty(customToken))
                return AuthResult.Failed("Custom token is empty.");

            AuthResult init = await EnsureInitializedAsync();
            if (!init.Success)
                return init;

            try
            {
                Firebase.Auth.AuthResult firebaseResult = await _auth.SignInWithCustomTokenAsync(customToken);
                FirebaseUser user = firebaseResult?.User ?? _auth.CurrentUser;
                if (user == null)
                    return AuthResult.Failed("Firebase custom-token sign-in returned no user.");

                return AuthResult.SignedIn(ToAuthUser(user));
            }
            catch (Exception ex)
            {
                return AuthResult.Failed(ex.GetBaseException().Message);
            }
        }

        public async Task<LinkResult> LinkWithAppleAsync(string idToken, string rawNonce)
        {
            if (string.IsNullOrEmpty(idToken))
                return LinkResult.Failed(LinkProvider.Apple, "Apple ID token is empty.");

            AuthResult init = await EnsureInitializedAsync();
            if (!init.Success)
                return LinkResult.Failed(LinkProvider.Apple, init.Error);

            FirebaseUser user = _auth?.CurrentUser;
            if (user == null)
                return LinkResult.Failed(LinkProvider.Apple, "No signed-in user to link.");

            try
            {
                Credential credential = OAuthProvider.GetCredential(AppleProviderId, idToken, rawNonce ?? string.Empty, string.Empty);
                return await LinkCredentialAsync(user, credential, LinkProvider.Apple);
            }
            catch (Exception ex)
            {
                return LinkResult.Failed(LinkProvider.Apple, ex.GetBaseException().Message);
            }
        }

        public async Task<LinkResult> LinkWithGameCenterAsync()
        {
            AuthResult init = await EnsureInitializedAsync();
            if (!init.Success)
                return LinkResult.Failed(LinkProvider.GameCenter, init.Error);

            FirebaseUser user = _auth?.CurrentUser;
            if (user == null)
                return LinkResult.Failed(LinkProvider.GameCenter, "No signed-in user to link.");

#pragma warning disable 618 // UnityEngine.Social is deprecated but the only cross-platform entry point shipped with the engine; replace when we add a native GKLocalPlayer bridge.
            if (!Social.localUser.authenticated)
            {
                bool authed = await AuthenticateGameCenterAsync();
                if (!authed)
                    return LinkResult.Failed(LinkProvider.GameCenter, "Game Center authentication failed or cancelled.");
            }
#pragma warning restore 618

            try
            {
                Credential credential = await GameCenterAuthProvider.GetCredentialAsync();
                if (credential == null)
                    return LinkResult.Failed(LinkProvider.GameCenter, "Game Center returned no credential.");

                return await LinkCredentialAsync(user, credential, LinkProvider.GameCenter);
            }
            catch (Exception ex)
            {
                return LinkResult.Failed(LinkProvider.GameCenter, ex.GetBaseException().Message);
            }
        }

        public async Task<AuthResult> DeleteAccountAsync()
        {
            FirebaseUser user = _auth?.CurrentUser;
            if (user == null)
                return AuthResult.Failed("No signed-in Firebase user to delete.");

            try
            {
                await user.DeleteAsync();
                return AuthResult.SignedIn(default);
            }
            catch (Exception ex)
            {
                return AuthResult.Failed(ex.GetBaseException().Message);
            }
        }

        public void SignOut()
        {
            _auth?.SignOut();
        }

        public void Dispose()
        {
            if (_stateHooked && _auth != null)
            {
                _auth.StateChanged -= HandleStateChanged;
                _stateHooked = false;
            }
        }

        private async Task<LinkResult> LinkCredentialAsync(FirebaseUser user, Credential credential, LinkProvider provider)
        {
            Firebase.Auth.AuthResult firebaseResult = await user.LinkWithCredentialAsync(credential);
            FirebaseUser linked = firebaseResult?.User ?? _auth.CurrentUser;
            if (linked == null)
                return LinkResult.Failed(provider, "Linking returned no user.");

            return LinkResult.Linked(ToAuthUser(linked), provider);
        }

        private static Task<bool> AuthenticateGameCenterAsync()
        {
            var tcs = new TaskCompletionSource<bool>();
#pragma warning disable 618
            Social.localUser.Authenticate(success => tcs.TrySetResult(success));
#pragma warning restore 618
            return tcs.Task;
        }

        private async Task<AuthResult> EnsureInitializedAsync()
        {
            if (_auth != null)
                return AuthResult.SignedIn(default);

            try
            {
                DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (status != DependencyStatus.Available)
                {
                    IsAvailable = false;
                    return AuthResult.Failed($"Firebase dependencies unavailable: {status}");
                }

                FirebaseAuth auth = FirebaseAuth.DefaultInstance;
                if (auth == null)
                {
                    IsAvailable = false;
                    return AuthResult.Failed("FirebaseAuth.DefaultInstance is null.");
                }

                _auth = auth;
                _auth.StateChanged += HandleStateChanged;
                _stateHooked = true;
                IsAvailable = true;
                return AuthResult.SignedIn(default);
            }
            catch (Exception ex)
            {
                IsAvailable = false;
                return AuthResult.Failed(ex.GetBaseException().Message);
            }
        }

        private void HandleStateChanged(object sender, EventArgs e)
        {
            FirebaseUser current = _auth?.CurrentUser;
            AuthUser? snapshot = current != null ? ToAuthUser(current) : (AuthUser?)null;
            ExternalStateChanged?.Invoke(snapshot);
        }

        private AuthUser ToAuthUser(FirebaseUser user)
        {
            string displayName = string.IsNullOrEmpty(user.DisplayName) ? "Guest" : user.DisplayName;
            return new AuthUser(user.UserId, displayName, user.IsAnonymous, ProviderName);
        }
    }
}
