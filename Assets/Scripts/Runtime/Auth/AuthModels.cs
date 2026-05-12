namespace PinFootball.Runtime.Auth
{
    public enum AuthState
    {
        SignedOut,
        SigningIn,
        SignedIn,
        Failed
    }

    public enum LinkProvider
    {
        Apple,
        GameCenter
    }

    public readonly struct AuthUser
    {
        public AuthUser(string userId, string displayName, bool isAnonymous, string provider)
        {
            UserId = userId;
            DisplayName = displayName;
            IsAnonymous = isAnonymous;
            Provider = provider;
        }

        public string UserId { get; }
        public string DisplayName { get; }
        public bool IsAnonymous { get; }
        public string Provider { get; }
    }

    public readonly struct AuthResult
    {
        private AuthResult(bool success, AuthUser user, string error)
        {
            Success = success;
            User = user;
            Error = error;
        }

        public bool Success { get; }
        public AuthUser User { get; }
        public string Error { get; }

        public static AuthResult SignedIn(AuthUser user) => new AuthResult(true, user, string.Empty);
        public static AuthResult Failed(string error) => new AuthResult(false, default, error);
    }

    public readonly struct LinkResult
    {
        private LinkResult(bool success, AuthUser user, LinkProvider provider, string error)
        {
            Success = success;
            User = user;
            Provider = provider;
            Error = error;
        }

        public bool Success { get; }
        public AuthUser User { get; }
        public LinkProvider Provider { get; }
        public string Error { get; }

        public static LinkResult Linked(AuthUser user, LinkProvider provider) => new LinkResult(true, user, provider, string.Empty);
        public static LinkResult Failed(LinkProvider provider, string error) => new LinkResult(false, default, provider, error);
    }
}
