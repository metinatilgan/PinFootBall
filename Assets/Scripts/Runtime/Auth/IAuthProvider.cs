using System;
using System.Threading.Tasks;

namespace PinFootball.Runtime.Auth
{
    public interface IAuthProvider
    {
        string ProviderName { get; }
        bool IsAvailable { get; }
        Task<AuthResult> SignInAnonymouslyAsync();
        Task<AuthResult> SignInWithCustomTokenAsync(string customToken);
        Task<LinkResult> LinkWithAppleAsync(string idToken, string rawNonce);
        Task<LinkResult> LinkWithGameCenterAsync();
        Task<AuthResult> DeleteAccountAsync();
        void SignOut();
        event Action<AuthUser?> ExternalStateChanged;
    }
}
