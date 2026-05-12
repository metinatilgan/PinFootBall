using System;
using System.Threading.Tasks;
using UnityEngine;

namespace PinFootball.Runtime.Auth
{
    public sealed class LocalGuestAuthProvider : IAuthProvider
    {
        private const string LocalUserIdKey = "PinFootball.Auth.LocalUserId";
        private const string UnsupportedMessage = "Account linking and custom tokens require a Firebase-backed session.";

        public string ProviderName => "Local Guest";
        public bool IsAvailable => true;

        public event Action<AuthUser?> ExternalStateChanged
        {
            add { }
            remove { }
        }

        public Task<AuthResult> SignInAnonymouslyAsync()
        {
            string userId = PlayerPrefs.GetString(LocalUserIdKey, string.Empty);
            if (string.IsNullOrEmpty(userId))
            {
                userId = "local-" + Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(LocalUserIdKey, userId);
                PlayerPrefs.Save();
            }

            var user = new AuthUser(userId, "Guest", true, ProviderName);
            return Task.FromResult(AuthResult.SignedIn(user));
        }

        public Task<AuthResult> SignInWithCustomTokenAsync(string customToken)
        {
            return Task.FromResult(AuthResult.Failed(UnsupportedMessage));
        }

        public Task<LinkResult> LinkWithAppleAsync(string idToken, string rawNonce)
        {
            return Task.FromResult(LinkResult.Failed(LinkProvider.Apple, UnsupportedMessage));
        }

        public Task<LinkResult> LinkWithGameCenterAsync()
        {
            return Task.FromResult(LinkResult.Failed(LinkProvider.GameCenter, UnsupportedMessage));
        }

        public Task<AuthResult> DeleteAccountAsync()
        {
            PlayerPrefs.DeleteKey(LocalUserIdKey);
            PlayerPrefs.Save();
            return Task.FromResult(AuthResult.SignedIn(default));
        }

        public void SignOut()
        {
        }
    }
}
